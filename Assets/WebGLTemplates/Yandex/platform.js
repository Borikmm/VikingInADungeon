(() => {
    "use strict";

    const canvas = document.getElementById("unity-canvas");
    const loading = document.getElementById("loading");
    const supportedLanguages = ["ru"];
    let sdk;
    let send;
    let gameReady = false;
    let readyReported = false;
    let platformPaused = false;
    let lostFocus = false;
    let adPending = false;
    let paused = document.hidden;

    function updatePause() {
        const next = document.hidden || platformPaused || lostFocus || adPending;
        canvas.style.pointerEvents = next ? "none" : "auto";
        if (next !== paused) {
            paused = next;
            if (send) {
                send("OnWebPause", paused);
            }
        }
    }

    function reportReady() {
        if (sdk && gameReady && !readyReported) {
            readyReported = true;
            sdk.features.LoadingAPI.ready();
        }
    }

    function menuReady() {
        gameReady = true;
        loading.hidden = true;
        reportReady();
    }

    function canOfferHeal() {
        return !!(send && sdk && sdk.adv && typeof sdk.adv.showRewardedVideo === "function" &&
            gameReady && !adPending && !paused);
    }

    function offerHeal() {
        if (adPending) {
            return;
        }
        if (!canOfferHeal()) {
            if (send) {
                send("OnWebRewardClosed", false);
            }
            return;
        }

        let earned = false;
        let settled = false;
        function finish(success) {
            if (settled) {
                return;
            }
            settled = true;
            adPending = false;
            updatePause();
            send("OnWebRewardClosed", success && earned);
        }

        adPending = true;
        updatePause();
        try {
            const result = sdk.adv.showRewardedVideo({
                callbacks: {
                    onRewarded: () => { earned = true; },
                    onClose: () => finish(true),
                    onError: () => finish(false)
                }
            });
            if (result && typeof result.catch === "function") {
                result.catch(() => finish(false));
            }
        } catch {
            finish(false);
        }
    }

    window.VikingPlatform = {
        bind(callback) {
            send = callback;
            return paused;
        },
        menuReady,
        canOfferHeal,
        offerHeal
    };

    window.addEventListener("blur", () => { lostFocus = true; updatePause(); });
    window.addEventListener("focus", () => { lostFocus = false; updatePause(); });
    // An embedded frame may regain the pointer without a separate window focus event.
    window.addEventListener("pointerdown", () => { lostFocus = false; updatePause(); }, true);
    document.addEventListener("visibilitychange", updatePause);
    updatePause();

    async function initSDK() {
        try {
            const api = await window.YaGames.init();
            const language = api.environment.i18n.lang;
            document.documentElement.lang = supportedLanguages.includes(language) ? language : "ru";
            api.on("game_api_pause", () => { platformPaused = true; updatePause(); });
            api.on("game_api_resume", () => { platformPaused = false; updatePause(); });
            sdk = api;
            reportReady();
        } catch (error) {
            console.warn("Яндекс Игры недоступны. Игра продолжится без рекламы.", error);
        }
    }

    const local = /^(localhost|127(?:\.\d+){3}|\[::1\]|192\.168\.\d+\.\d+|10(?:\.\d+){3})$/.test(location.hostname);
    if (!local || new URLSearchParams(location.search).get("sdk") === "1") {
        const script = document.createElement("script");
        script.src = "/sdk.js";
        script.async = true;
        script.onload = initSDK;
        document.head.appendChild(script);
    }
})();
