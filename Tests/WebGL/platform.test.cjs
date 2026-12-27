const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const vm = require("node:vm");

test("the WebGL loading gauge follows Unity progress and reports startup failure", () => {
    const html = fs.readFileSync(path.resolve(__dirname, "../../Assets/WebGLTemplates/Yandex/index.html"), "utf8");
    const script = html.match(/<script>([\s\S]*?)<\/script>/)[1].replace(/\{\{\{[^}]+\}\}\}/g, "0");
    const fields = {};
    for (const id of ["loading", "caption", "progress", "percentage"]) {
        fields[id] = {
            classList: new Set(),
            setAttribute(key, value) { this[key] = value; },
            removeAttribute(key) { delete this[key]; }
        };
    }
    let update, loader;
    const document = {
        getElementById: id => fields[id],
        addEventListener() {},
        createElement: () => ({}),
        head: { appendChild(element) { loader = element; } }
    };
    vm.runInNewContext(script, {
        window: {}, document,
        createUnityInstance(canvas, options, report) {
            update = report;
            return Promise.resolve();
        }
    });
    loader.onload();
    for (const [value, expected] of [[0, 0], [.51, 51], [.47, 51], [.999, 99], [1, 100]]) {
        update(value);
        assert.equal(fields.percentage.textContent, expected + "%");
        assert.equal(fields.loading["aria-valuenow"], expected);
        assert.equal(fields.progress.width, 456 * expected / 100);
        assert.ok(!fields.loading.hidden, "only menuReady can uncover the canvas");
    }
    loader.onerror();
    assert.ok(fields.loading.classList.has("failed"));
    assert.match(fields.caption.textContent, /Не удалось загрузить игру/);
});

function start(hostname = "game.example", search = "") {
    const listeners = {};
    const calls = [];
    const canvas = { style: {} };
    const loading = { hidden: false };
    const library = {};
    const on = (name, fn) => { listeners[name] = fn; };
    let sdkAsset;
    let ad;
    let ready = 0;
    let languagesRead = 0;
    const sdk = {
        environment: { i18n: { get lang() { languagesRead++; return "en"; } } },
        features: { LoadingAPI: { ready() { ready++; } } },
        adv: { showRewardedVideo({ callbacks }) { ad = callbacks; } },
        on
    };

    const document = {
        hidden: false,
        documentElement: {},
        getElementById: name => name === "loading" ? loading : canvas,
        head: { appendChild(script) { sdkAsset = script; } },
        createElement: () => ({}),
        addEventListener: on
    };
    const window = {
        YaGames: { init: async () => sdk },
        addEventListener: on
    };
    const context = vm.createContext({
        document, window, location: { hostname, search }, URLSearchParams, console,
        mergeInto: Object.assign,
        LibraryManager: { library },
        FS: { syncfs: (populate, done) => { assert.equal(populate, false); done(sdk.diskError); } },
        UTF8ToString: value => value,
        SendMessage(object, method, result) {
            assert.equal(object, "BootStrap");
            calls.push([method, result]);
        }
    });
    for (const filename of ["WebGLTemplates/Yandex/platform.js", "Plugins/WebGL/YandexGame.jslib"]) {
        vm.runInContext(fs.readFileSync(path.resolve(__dirname, "../../Assets", filename), "utf8"), context);
    }
    return {
        canvas, loading, document, listeners, calls, sdk, sdkAsset, library,
        get ready() { return ready; },
        get ad() { return ad; },
        get languagesRead() { return languagesRead; }
    };
}

test("local launch never requests the SDK and keeps advertising hidden", () => {
    const run = start("127.0.0.1");
    assert.equal(run.sdkAsset, undefined);
    assert.equal(run.library.VikingBind("BootStrap"), 0);
    run.library.VikingMenuReady();
    assert.equal(run.loading.hidden, true);
    assert.equal(run.library.VikingCanOfferHeal(), 0);
    assert.equal(run.ready, 0);
});

test("Game Ready waits for both menu and SDK in either order and fires once", async () => {
    for (const sdkFirst of [true, false]) {
        const run = start("localhost", "?sdk=1");
        assert.equal(run.sdkAsset.src, "/sdk.js");
        run.library.VikingBind("BootStrap");
        if (sdkFirst) {
            await run.sdkAsset.onload();
        } else {
            run.library.VikingMenuReady();
        }
        assert.equal(run.ready, 0);
        assert.equal(run.library.VikingCanOfferHeal(), 0);
        if (sdkFirst) {
            run.library.VikingMenuReady();
        } else {
            await run.sdkAsset.onload();
        }
        run.library.VikingMenuReady();
        assert.equal(run.ready, 1);
        assert.equal(run.languagesRead, 1);
        assert.equal(run.document.documentElement.lang, "ru");
        assert.equal(run.library.VikingCanOfferHeal(), 1);
    }
});

test("platform pause, focus and visibility are independent", async () => {
    const run = start();
    await run.sdkAsset.onload();
    run.listeners.game_api_pause();
    assert.equal(run.library.VikingBind("BootStrap"), 1);
    run.listeners.blur();
    run.listeners.game_api_resume();
    assert.equal(run.canvas.style.pointerEvents, "none");
    run.document.hidden = true;
    run.listeners.visibilitychange();
    run.listeners.focus();
    assert.deepEqual(run.calls, []);
    run.document.hidden = false;
    run.listeners.visibilitychange();
    run.listeners.blur();
    run.listeners.pointerdown();
    assert.deepEqual(run.calls, [["OnWebPause", "0"], ["OnWebPause", "1"], ["OnWebPause", "0"]]);
    assert.equal(run.canvas.style.pointerEvents, "auto");
});

test("a completed ad awards only after onRewarded and close, exactly once", async () => {
    const run = start();
    await run.sdkAsset.onload();
    run.library.VikingBind("BootStrap");
    run.library.VikingMenuReady();
    run.library.VikingOfferHeal();
    const ad = run.ad;
    assert.equal(run.library.VikingCanOfferHeal(), 0);
    run.library.VikingOfferHeal();
    assert.equal(ad, run.ad);
    run.listeners.game_api_pause();
    ad.onRewarded();
    ad.onRewarded();
    assert.deepEqual(run.calls, [["OnWebPause", "1"]]);
    ad.onClose();
    ad.onClose();
    ad.onError();
    assert.deepEqual(run.calls, [["OnWebPause", "1"], ["OnWebRewardClosed", "1"]]);
    assert.equal(run.library.VikingCanOfferHeal(), 0);
    run.listeners.game_api_resume();
    assert.equal(run.library.VikingCanOfferHeal(), 1);
});

test("closing early, a callback error, a throw or a rejected call do not award", async () => {
    for (const failure of ["early", "error", "throw", "rejection"]) {
        const run = start();
        await run.sdkAsset.onload();
        run.library.VikingBind("BootStrap");
        run.library.VikingMenuReady();
        if (failure === "throw") {
            run.sdk.adv.showRewardedVideo = () => { throw new Error("unavailable"); };
        } else if (failure === "rejection") {
            run.sdk.adv.showRewardedVideo = () => Promise.reject(new Error("unavailable"));
        }

        run.library.VikingOfferHeal();
        if (failure === "early") {
            run.ad.onClose(true);
            run.ad.onRewarded();
        } else if (failure === "error") {
            run.ad.onError();
            run.ad.onClose();
        }
        await Promise.resolve();
        assert.deepEqual(run.calls, [
            ["OnWebPause", "1"], ["OnWebPause", "0"], ["OnWebRewardClosed", "0"]
        ]);
        assert.equal(run.library.VikingCanOfferHeal(), 1);
    }
});

const flush = () => new Promise(resolve => setImmediate(resolve));
async function shopSession(pending = []) {
    const run = start();
    const consumed = [];
    const writes = [];
    run.sdk.getPlayer = async () => ({
        async setData(data, flush) {
            assert.equal(flush, true);
            if (run.sdk.cloudError) throw run.sdk.cloudError;
            writes.push(JSON.parse(JSON.stringify(data)));
        }
    });
    run.sdk.payments = {
        async getCatalog() {
            return [
                { id: "gold_500", price: "39 YAN" },
                { id: "gems_35", price: "199 YAN" },
                { id: "gems_0", price: "1 YAN" },
                { id: "gold_5coins", price: "1 YAN" },
                { id: "axe_9", price: "9 YAN" },
                { id: "gold_9999999999", price: "9 YAN" }
            ];
        },
        async purchase({ id }) { return { productID: id, purchaseToken: "receipt" }; },
        async getPurchases() { return pending; },
        async consumePurchase(token) { consumed.push(token); }
    };
    run.library.VikingBind("BootStrap");
    await run.sdkAsset.onload();
    run.library.VikingMenuReady();
    run.library.VikingCatalog();
    await flush();
    return { ...run, writes, consumed };
}

test("checkout lists only currency packs and waits for durable credit before consumption", async () => {
    const { library, calls, writes, consumed } = await shopSession();
    assert.deepEqual(JSON.parse(calls.shift()[1]).products,
        [{ id: "gold_500", price: "39 YAN" }, { id: "gems_35", price: "199 YAN" }]);
    library.VikingPurchase("gems_35");
    library.VikingPurchase("gems_35");
    await flush();
    assert.equal(library.VikingCanOfferHeal(), 0);
    assert.deepEqual(calls, [["OnWebPause", "1"], ["OnWebGrant", JSON.stringify({ id: "gems_35", token: "receipt" })]]);
    assert.deepEqual(consumed, []);
    library.VikingSaved("receipt", 1, 21, 44);
    library.VikingSaved("receipt", 1, 21, 44);
    await flush();
    assert.deepEqual(writes, [{ vikingPurchase: { productID: "gems_35", gold: 21, gems: 44 } }]);
    assert.deepEqual(consumed, ["receipt"]);
    assert.deepEqual(calls.slice(-2), [["OnWebPause", "0"], ["OnWebPurchase", "1"]]);
});

test("cancelled or unlisted purchases grant nothing and resume input", async () => {
    const { sdk, library, calls, consumed } = await shopSession();
    sdk.payments.purchase = async () => { throw new Error("cancelled"); };
    library.VikingPurchase("gold_123");
    library.VikingPurchase("gold_500");
    await flush();
    assert.equal(calls.some(([name]) => name === "OnWebGrant"), false);
    assert.equal(calls.filter(([name, ok]) => name === "OnWebPurchase" && ok === "0").length, 2);
    assert.deepEqual(consumed, []);
    assert.equal(library.VikingCanOfferHeal(), 1);
});

test("unprocessed purchases replay on load and storage errors leave them pending", async () => {
    const pending = ["ignored", "failed", "restored"].map((purchaseToken, i) =>
        ({ productID: i === 0 ? "bundle" : "gold_500", purchaseToken }));
    const { sdk, library, calls, consumed } = await shopSession(pending);
    sdk.diskError = new Error("offline");
    library.VikingSaved("failed", 1);
    await flush();
    assert.deepEqual(consumed, []);
    sdk.diskError = null;
    library.VikingSaved("restored", 1);
    await flush();
    assert.deepEqual(consumed, ["restored"]);
    assert.deepEqual(calls.filter(([name]) => name === "OnWebGrant").map(x => JSON.parse(x[1]).token),
        ["failed", "restored"]);
});

test("a failed SDK write does not consume an order that is already in local storage", async () => {
    const { sdk, library, consumed, writes } = await shopSession([{ productID: "gold_500", purchaseToken: "offline" }]);
    sdk.cloudError = new Error("offline");
    library.VikingSaved("offline", 1, 510, 5);
    await flush();
    assert.deepEqual(writes, []);
    assert.deepEqual(consumed, []);
});
