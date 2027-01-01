const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const vm = require("node:vm");
const generated = {};
vm.runInNewContext(fs.readFileSync(path.resolve(__dirname, "../../Assets/WebGLTemplates/Yandex/locales.js"), "utf8"),
    { window: generated });
const locales = generated.VikingLocales;

async function loadTemplate(width, height, ratio, language = "ru") {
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
    const rect = { width, height };
    fields["unity-canvas"] = { getBoundingClientRect: () => rect };
    const module = {};
    let update, loader, initialRatio;
    const window = { devicePixelRatio: ratio, VikingPlatform: {
        ready: Promise.resolve(), text: key => locales[language][key]
    } };
    const document = {
        getElementById: id => fields[id],
        addEventListener() {},
        createElement: () => ({}),
        head: { appendChild(element) { loader = element; } }
    };
    vm.runInNewContext(script, {
        window, document,
        createUnityInstance(canvas, options, report) {
            update = report;
            initialRatio = module.devicePixelRatio = options.devicePixelRatio;
            return Promise.resolve({ Module: module });
        }
    });
    await loader.onload();
    await Promise.resolve();
    return {
        fields, update, loader, initialRatio, module,
        resize(width, height) { Object.assign(rect, { width, height }); },
        changeDensity(value) { window.devicePixelRatio = value; }
    };
}

test("the WebGL loading gauge follows Unity progress and reports startup failure", async () => {
    const { fields, update, loader } = await loadTemplate(1280, 720, 1);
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
    const english = await loadTemplate(1280, 720, 1, "en");
    english.loader.onerror();
    assert.equal(english.fields.caption.textContent, locales.en["web.loadError"]);
});

test("high-density canvases gain detail up to Full HD without reducing large displays", async () => {
    for (const [width, height, dpr, expected] of [
        [640, 360, 3, 3], [640, 360, 4, 3], [800, 450, 3, 2.4],
        [1280, 720, 3, 2], [1920, 1080, 2, 2], [2560, 1440, 1, 1],
        [640, 360, 1.25, 1.25], [0, 0, 3, 2], [640, 360, undefined, 1]
    ]) {
        const run = await loadTemplate(width, height, dpr);
        assert.equal(run.initialRatio, expected);
        assert.equal(run.module.devicePixelRatio, expected);
    }
});

test("the render budget tracks the fitted canvas and repeated DPI changes without a reload", async () => {
    const run = await loadTemplate(640, 360, 3);
    run.resize(1280, 720);
    assert.equal(run.module.devicePixelRatio, 2);
    run.changeDensity(1.5);
    assert.equal(run.module.devicePixelRatio, 1.5);
    run.resize(640, 360);
    run.changeDensity(3);
    assert.equal(run.module.devicePixelRatio, 3);
});

function storage() {
    const data = new Map();
    return { getItem: key => data.get(key) ?? null, setItem: (key, value) => data.set(key, value),
        removeItem: key => data.delete(key) };
}

function start(hostname = "game.example", search = "", {
    portal = "en", localStorage = storage(), sessionStorage = storage(), extraLocales = {}
} = {}) {
    const listeners = {};
    const calls = [];
    const fields = {};
    function element(id) {
        return fields[id] ??= { style: {}, hidden: false, classList: { contains() { return false; } },
            toggleAttribute(key, enabled) { if (enabled) this[key] = ""; else delete this[key]; },
            setAttribute(key, value) { this[key] = value; } };
    }
    const canvas = element("unity-canvas");
    const loading = element("loading");
    const library = {};
    const on = (name, fn) => { listeners[name] = fn; };
    let sdkAsset;
    let ad;
    let ready = 0;
    let languagesRead = 0;
    const sdk = {
        getPlayer: async () => {
            sdk.languageAtCloudOpen = document.documentElement.lang;
            return { getUniqueID: () => "alice", isAuthorized: () => !sdk.guest, getData: async () => ({}) };
        },
        environment: { i18n: { get lang() { languagesRead++; return portal; } } },
        features: { LoadingAPI: { ready() { ready++; } } },
        adv: { showRewardedVideo({ callbacks }) { ad = callbacks; } },
        on
    };

    const document = {
        hidden: false,
        documentElement: {},
        getElementById: element,
        head: { appendChild(script) { sdkAsset = script; } },
        createElement: () => ({}),
        addEventListener: on
    };
    const location = new URL("https://" + hostname + "/" + search);
    location.reload = () => { sdk.reloaded = true; };
    const window = {
        localStorage, sessionStorage,
        VikingLocales: { ...locales, ...extraLocales },
        history: { replaceState(state, title, url) { location.href = url.href; } },
        YaGames: { init: async () => sdk },
        addEventListener: on
    };
    const context = vm.createContext({
        document, window, location,
        URL, URLSearchParams, console, TextEncoder, crypto, queueMicrotask, clearTimeout,
        setTimeout: (callback, ms) => ms >= 1800 ? setTimeout(callback, ms).unref() : setTimeout(callback, ms),
        mergeInto: Object.assign,
        LibraryManager: { library },
        FS: { syncfs: (populate, done) => { assert.equal(populate, false); done(sdk.diskError); } },
        UTF8ToString: value => value,
        lengthBytesUTF8: Buffer.byteLength, _malloc: size => Buffer.alloc(size, 255),
        stringToUTF8(value, bytes, size) {
            assert.equal(size, Buffer.byteLength(value) + 1);
            bytes.write(value);
            bytes[size - 1] = 0;
        },
        SendMessage(object, method, result) {
            assert.equal(object, "BootStrap");
            calls.push([method, result]);
        }
    });
    for (const filename of ["WebGLTemplates/Yandex/cloud.js", "WebGLTemplates/Yandex/platform.js", "Plugins/WebGL/YandexGame.jslib"]) {
        vm.runInContext(fs.readFileSync(path.resolve(__dirname, "../../Assets", filename), "utf8"), context);
    }
    if (sdkAsset) {
        const load = sdkAsset.onload;
        sdkAsset.onload = () => { load(); return window.VikingPlatform.ready; };
    }
    return {
        canvas, loading, document, listeners, calls, sdk, sdkAsset, library, cloud: window.VikingCloud, location,
        language() { return library.VikingLanguage().toString("utf8").replace(/\0$/, ""); },
        get ready() { return ready; },
        get ad() { return ad; },
        get languagesRead() { return languagesRead; }
    };
}

test("the cloud status moves out of the tutorial dialogue only during the lesson", () => {
    const run = start("127.0.0.1");
    const status = run.document.getElementById("save-state");
    run.library.VikingTutorial(1);
    assert.ok("data-tutorial" in status);
    run.library.VikingTutorial(0);
    assert.ok(!("data-tutorial" in status));
});

test("local launch never requests the SDK and keeps advertising hidden", () => {
    const run = start("127.0.0.1");
    assert.equal(run.sdkAsset, undefined);
    assert.equal(run.language(), "ru");
    assert.equal(run.document.title, locales.ru["web.title"]);
    assert.equal(run.library.VikingBind("BootStrap"), 0);
    run.library.VikingMenuReady();
    assert.equal(run.loading.hidden, true);
    assert.equal(run.library.VikingCanOfferHeal(), 0);
    assert.equal(run.ready, 0);
});

test("the portal sets the locale before cloud selection and Unity, including language variants and fallback", async () => {
    const extraLocales = { "pt-BR": { ...locales.en, "web.title": "Teste", "web.loading": "Carregando" } };
    for (const [portal, expected] of [["ru-RU", "ru"], ["en-US", "en"], ["xx", "en"], ["pt_BR", "pt-BR"]]) {
        const run = start("game.example", "?lang=ru", { portal, extraLocales });
        await run.sdkAsset.onload();
        const labels = { ...locales, ...extraLocales }[expected];
        assert.equal(run.languagesRead, 1);
        assert.equal(run.sdk.languageAtCloudOpen, expected);
        assert.equal(run.language(), expected);
        assert.equal(run.document.title, labels["web.title"]);
        assert.equal(run.canvas["aria-label"], labels["web.title"]);
        assert.equal(run.loading["aria-label"], labels["web.loading"]);
        assert.equal(run.document.getElementById("caption").textContent, labels["web.loading"]);
        assert.equal(run.document.getElementById("save-title").textContent, labels["web.saveTitle"]);
    }
});

test("switching from a local preview saves only the language, drops the override and reloads with the same account", async () => {
    const localStorage = storage();
    localStorage.setItem("viking.profile.1.guest-import", "unrelated");
    const run = start("localhost", "?sdk=1&account=alice&lang=en", { localStorage, portal: "ru" });
    await run.sdkAsset.onload();
    assert.equal(run.language(), "en");
    run.library.VikingBind("BootStrap");
    run.library.VikingSwitchLanguage("not-available");
    run.library.VikingSwitchLanguage("en");
    assert.equal(run.sdk.reloaded, undefined);
    run.library.VikingSwitchLanguage("ru");
    await flush();
    assert.equal(run.language(), "ru");
    assert.equal(run.sdk.reloaded, true);
    assert.equal(run.location.search, "?sdk=1&account=alice");
    assert.equal(localStorage.getItem("viking.language"), "ru");
    assert.equal(localStorage.getItem("viking.profile.1.guest-import"), "unrelated");
    const next = start("localhost", run.location.search, { localStorage, portal: "en" });
    await next.sdkAsset.onload();
    assert.equal(next.languagesRead, 1);
    assert.equal(next.sdk.languageAtCloudOpen, "ru");
    assert.equal(next.language(), "ru");
    assert.equal(start("localhost", "?lang=en", { localStorage }).language(), "en");
    assert.equal(start("localhost", "?lang=ru").language(), "ru");
});

test("an invalid stored language is ignored and a session can keep a switch if local storage is blocked", async () => {
    const localStorage = storage(), sessionStorage = storage();
    localStorage.setItem("viking.language", "removed");
    localStorage.setItem = () => { throw Error("blocked"); };
    const run = start("game.example", "", { portal: "en", localStorage, sessionStorage });
    await run.sdkAsset.onload();
    assert.equal(run.language(), "en");
    run.library.VikingSwitchLanguage("ru");
    await flush();
    assert.equal(run.sdk.reloaded, true);
    const next = start("game.example", "", { portal: "en", localStorage, sessionStorage });
    await next.sdkAsset.onload();
    assert.equal(next.language(), "ru");
    assert.equal(next.sdk.languageAtCloudOpen, "ru");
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
        assert.equal(run.document.documentElement.lang, "en");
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
    const info = tokens => JSON.stringify({ newGame: false, pack: JSON.stringify({
        Gold: 21, Journey: { Gems: 44 }, PurchaseReceipts: tokens
    }) });
    const files = { gameInfo: info([]), achievements: "{}", achievementsOpen: "{}", rewards: "{}" };
    let remote = { vikingSave: { schema: 1, id: "original", at: 1, parent: "", files } };
    run.sdk.getPlayer = async () => ({
        isAuthorized: () => true, getUniqueID: () => "alice", getData: async () => remote,
        async setData(data, flush) {
            assert.equal(flush, true);
            if (run.sdk.cloudError) throw run.sdk.cloudError;
            remote = data;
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
            ].map(row => ({ ...row, getPriceCurrencyImage: size => "https://sdk.example/" + size + ".png" }));
        },
        async purchase({ id }) { return { productID: id, purchaseToken: "receipt" }; },
        async getPurchases() { return pending; },
        async consumePurchase(token) { consumed.push(token); }
    };
    run.library.VikingBind("BootStrap");
    await run.sdkAsset.onload();
    run.cloud.restore(JSON.stringify({ local: {}, guest: {} }));
    const saved = run.library.VikingSaved;
    const receipts = new Set();
    run.library.VikingSaved = (token, success) => {
        if (success) run.cloud.changed("gameInfo", info([...receipts.add(token)]));
        saved(token, success);
    };
    run.library.VikingMenuReady();
    run.library.VikingCatalog();
    await flush();
    return { ...run, writes, consumed };
}

test("checkout lists only currency packs and waits for durable credit before consumption", async () => {
    const { library, calls, writes, consumed } = await shopSession();
    assert.deepEqual(JSON.parse(calls.shift()[1]).products,
        [{ id: "gold_500", price: "39 YAN", currencyImage: "https://sdk.example/medium.png" },
         { id: "gems_35", price: "199 YAN", currencyImage: "https://sdk.example/medium.png" }]);
    library.VikingPurchase("gems_35");
    library.VikingPurchase("gems_35");
    await flush();
    assert.equal(library.VikingCanOfferHeal(), 0);
    assert.deepEqual(calls, [["OnWebPause", "1"], ["OnWebGrant", JSON.stringify({ id: "gems_35", token: "receipt" })]]);
    assert.deepEqual(consumed, []);
    library.VikingSaved("receipt", 1, 21, 44);
    library.VikingSaved("receipt", 1, 21, 44);
    await flush();
    assert.equal(writes.length, 1);
    const { files, parent } = writes[0].vikingSave;
    assert.equal(parent, "original");
    assert.deepEqual(Object.keys(files).sort(), ["achievements", "achievementsOpen", "gameInfo", "rewards"]);
    assert.deepEqual(JSON.parse(JSON.parse(files.gameInfo).pack),
        { Gold: 21, Journey: { Gems: 44 }, PurchaseReceipts: ["receipt"] });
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

async function withLegends(existing, guest = false) {
    const run = start();
    run.sdk.guest = guest;
    run.library.VikingBind("BootStrap");
    await run.sdkAsset.onload();
    run.sdk.isAvailableMethod = async () => true;
    run.submissions = [];
    run.sdk.leaderboards = {
        async getPlayerEntry() {
            if (existing) return existing;
            throw { code: "LEADERBOARD_PLAYER_NOT_PRESENT" };
        },
        async setScore(name, score, hero) {
            run.submissions.push([name, score, hero]);
        },
        async getEntries(name, options) {
            assert.ok(["legends", "legendsGold"].includes(name));
            run.board = name;
            assert.equal(options.quantityTop, 20);
            assert.equal(options.quantityAround, 10);
            run.included = options.includeUser;
            return {
                userRank: 49,
                entries: [49, 1, 50, 20, 47, 48].map(rank => ({
                    player: { uniqueID: "private", publicName: rank === 1 ? undefined : "Игрок " + rank },
                    score: name === "legendsGold" ? 61 - rank : 200 - rank, rank, extraData: rank === 49 ? "archer" : "viking"
                }))
            };
        }
    };
    run.read = async (id, login = 0, gold = 0) => {
        run.library.VikingLegends(id, login, gold);
        await new Promise(resolve => setImmediate(resolve));
        const [method, content] = run.calls.at(-1);
        assert.equal(method, "OnWebLegends");
        const result = JSON.parse(content);
        assert.equal(result.request, id);
        return result;
    };
    return run;
}

test("legends posts only completed records and limits the response to public ranking fields", async () => {
    const run = await withLegends();
    run.library.VikingPublish(99, 1, 0);
    run.library.VikingPublish(120, 0, 0);
    run.library.VikingPublish(151, 1, 0);
    const result = await run.read(17);
    assert.deepEqual(run.submissions, [["legends", 151, "archer"]]);
    assert.equal(result.status, "ok");
    assert.equal(result.rank, 49);
    assert.equal(run.included, true);
    assert.deepEqual(result.entries.map(row => row.rank), [1, 20, 47, 48, 49, 50]);
    assert.equal(result.entries[0].name, "");
    assert.deepEqual(result.entries[4], { rank: 49, name: "Игрок 49", score: 151, hero: 1 });
    assert.ok(!JSON.stringify(result).includes("private"));
    run.library.VikingPublish(100, 1, 0);
    await run.read(18);
    assert.equal(run.submissions.length, 1);
});

test("guest sees leaders and explicit authorization reloads the account before any posting", async () => {
    const run = await withLegends(undefined, true);
    let consent = 0;
    run.sdk.isAvailableMethod = async () => consent > 0;
    run.sdk.auth = { openAuthDialog: async () => { consent++; } };
    run.library.VikingPublish(121, 0, 0);
    const result = await run.read(8);
    assert.equal(result.status, "guest");
    assert.equal(result.rank, 0);
    assert.equal(run.included, false);
    assert.equal(consent, 0);
    assert.equal(run.submissions.length, 0);
    run.library.VikingLegends(9, 1, 0);
    await flush();
    assert.equal(run.sdk.reloaded, true);
    assert.deepEqual(run.submissions, []);
    assert.equal(consent, 1);
});

test("legends never lowers a remote best or overwrites it after an uncertain lookup", async () => {
    const run = await withLegends({ score: 460, extraData: "viking" });
    run.library.VikingPublish(121, 1, 0);
    await run.read(1);
    assert.equal(run.submissions.length, 0);
    const offline = await withLegends();
    offline.sdk.leaderboards.getPlayerEntry = async () => { throw new Error("timeout"); };
    offline.library.VikingPublish(121, 1, 0);
    assert.equal((await offline.read(2)).status, "retry");
    assert.equal(offline.submissions.length, 0);
    offline.sdk.leaderboards.getEntries = async () => { throw new Error("missing board"); };
    offline.sdk.isAvailableMethod = async () => false;
    assert.equal((await offline.read(3)).status, "error");
});

test("gold uses a separate global ranking and cache, even when the floor score did not improve", async () => {
    const run = await withLegends();
    run.sdk.leaderboards.getPlayerEntry = async name => ({score:name === "legends" ? 400 : 12});
    run.library.VikingPublish(110, 0, 53);
    assert.equal((await run.read(1)).entries[0].score, 199);
    assert.equal((await run.read(2, 0, 1)).entries[0].score, 60);
    assert.equal(run.board, "legendsGold");
    assert.equal((await run.read(3)).entries[0].score, 199);
    assert.deepEqual(run.submissions, [["legendsGold", 53, "viking"]]);
});
