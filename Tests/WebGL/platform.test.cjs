const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const vm = require("node:vm");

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
