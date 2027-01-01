const assert = require("node:assert/strict");
const { once } = require("node:events");
const path = require("node:path");
const test = require("node:test");
const vm = require("node:vm");
const createPreview = require("./preview.cjs");

// Use the checked-in launch template. These SDK tests do not require a Unity build.
async function preview(t, mock = true) {
    const root = path.resolve(__dirname, "../../Assets/WebGLTemplates/Yandex");
    const server = createPreview(root, mock).listen(0, "127.0.0.1");
    t.after(() => server.close());
    await once(server, "listening");
    return "http://127.0.0.1:" + server.address().port;
}

// Load the actual browser fixture in a fresh JS context with no shared browser storage.
async function tab(origin, query = "") {
    const buttons = new Map();
    const location = new URL("/?sdk=1" + query, origin);
    const window = {};
    const document = {
        body: { appendChild() {} },
        createElement: () => ({
            style: {}, remove() {},
            appendChild(child) { buttons.set(child.textContent, child); },
            getContext: () => ({ beginPath() {}, arc() {}, fill() {}, fillText() {} }),
            toBlob(callback) { callback(new Blob()); }
        })
    };
    const script = await fetch(origin + "/sdk.js");
    assert.equal(script.status, 200);
    vm.runInNewContext(await script.text(), {
        document, window, location, URL, URLSearchParams,
        history: { replaceState(state, title, url) { location.href = url.href; } },
        fetch: (url, init) => fetch(origin + url, { ...init, headers: { ...init.headers, Origin: origin } })
    });
    const sdk = await window.YaGames.init();
    return { sdk, player: await sdk.getPlayer(), location, click: label => buttons.get(label).onclick() };
}

test("only an opted-in localhost preview accepts same-origin JSON test requests", async t => {
    const plain = await preview(t, false);
    const mock = await preview(t);
    assert.equal((await fetch(plain + "/sdk.js")).status, 404);
    assert.equal((await fetch(plain + "/test-sdk", { method: "POST" })).status, 404);
    assert.equal((await fetch(mock + "/test-sdk")).status, 404);
    for (const [origin, type] of [[plain, "application/json"], [mock, "text/plain"]]) {
        const response = await fetch(mock + "/test-sdk", {
            method: "POST", headers: { Origin: origin, "Content-Type": type },
            body: JSON.stringify({ account: "alice", method: "setData", data: { gold: 500 } })
        });
        assert.equal(response.status, 403);
    }
    assert.deepEqual(await (await tab(mock)).player.getData(), {});
});

test("the preview serves the generated languages and can mimic another portal language", async t => {
    const plain = await preview(t, false);
    const response = await fetch(plain + "/locales.js");
    assert.equal(response.status, 200);
    const window = {};
    vm.runInNewContext(await response.text(), { window });
    assert.equal(window.VikingLocales.en["web.loading"], "Loading");
    assert.equal(window.VikingLocales.ru["web.loading"], "Загрузка");
    const origin = await preview(t);
    assert.equal((await tab(origin)).sdk.environment.i18n.lang, "ru");
    assert.equal((await tab(origin, "&sdkLang=de")).sdk.environment.i18n.lang, "de");
});

test("cloud data follows the account across tabs and browsers until the preview stops", async t => {
    const origin = await preview(t);
    const a = await tab(origin);
    const b = await tab(origin, "&account=alice");
    assert.equal(a.player.getUniqueID(), "alice");
    assert.equal(a.player.isAuthorized(), true);
    await a.player.setData({ run: { floor: 100 }, gold: 500 }, true);
    await b.player.setData({ gold: 350 }, true);
    assert.deepEqual(await a.player.getData(["gold", "missing"]), { gold: 350 });
    await assert.rejects(a.player.setData({ run: "Ж".repeat(102400) }, true), /413/);
    assert.deepEqual(await (await tab(origin)).player.getData(), { run: { floor: 100 }, gold: 350 });
    assert.deepEqual(await (await tab(origin, "&account=bob")).player.getData(), {});
    assert.deepEqual(await (await tab(await preview(t))).player.getData(), {});
});

test("a guest can browse rankings and explicitly sign in without rebinding the old Player", async t => {
    const origin = await preview(t);
    await (await tab(origin)).player.setData({ floor: 120 }, true);
    const { sdk, player, location } = await tab(origin, "&account=guest");
    assert.equal(player.isAuthorized(), false);
    assert.equal(await sdk.isAvailableMethod("leaderboards.getEntries"), true);
    assert.equal(await sdk.isAvailableMethod("leaderboards.getPlayerEntry"), false);
    assert.equal((await player.getData()).floor, undefined);
    await sdk.auth.openAuthDialog();
    assert.equal(location.searchParams.get("account"), "alice");
    assert.equal(await sdk.isAvailableMethod("leaderboards.getPlayerEntry"), true);
    await assert.rejects(player.setData({ floor: 1 }, true));
    const signedIn = await sdk.getPlayer();
    assert.equal(signedIn.isAuthorized(), true);
    assert.equal((await signedIn.getData()).floor, 120);
});

test("unconsumed orders survive page reload and only their owner can consume them", async t => {
    const origin = await preview(t);
    const a = await tab(origin);
    const cancel = a.sdk.payments.purchase({ id: "gold_200" });
    a.click("Отмена");
    await assert.rejects(cancel, /cancelled/);
    const purchase = a.sdk.payments.purchase({ id: "gems_10" });
    a.click("Зачислить");
    const order = await purchase;
    assert.equal(order.productID, "gems_10");
    const b = await tab(origin, "&account=bob");
    assert.deepEqual(await b.sdk.payments.getPurchases(), []);
    await assert.rejects(b.sdk.payments.consumePurchase(order.purchaseToken));
    const second = await tab(origin);
    assert.deepEqual(await second.sdk.payments.getPurchases(), [order]);
    await second.sdk.payments.consumePurchase(order.purchaseToken);
    assert.deepEqual(await a.sdk.payments.getPurchases(), []);
    for (let i = 0; i < 2; i++) {
        const { sdk } = await tab(origin, "&receipt");
        assert.deepEqual(await sdk.payments.getPurchases(), [{ productID: "gold_500", purchaseToken: "test-replay" }]);
        await sdk.payments.consumePurchase("test-replay");
        assert.deepEqual(await sdk.payments.getPurchases(), []);
    }
});
