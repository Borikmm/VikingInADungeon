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
    let checkingOut = false;
    let paused = document.hidden;

    function updatePause() {
        const next = document.hidden || platformPaused || lostFocus || adPending || checkingOut;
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
            recover();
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

    let shop;
    let known = new Set();
    const grants = new Map();

    function payments() {
        if (!sdk) return Promise.reject();
        if (!shop) {
            shop = Promise.resolve().then(() => sdk.payments || sdk.getPayments({ signed: false }))
                .catch(error => { shop = null; throw error; });
        }
        return shop;
    }

    function valid(id) {
        return typeof id === "string" && /^(gold|gems)_[1-9][0-9]{0,8}$/.test(id);
    }

    async function catalog() {
        let products = [];
        try {
            const api = await payments();
            const rows = await api.getCatalog();
            products = rows.filter(p => valid(p.id) && typeof p.price === "string" && p.price.trim())
                .map(p => ({ id: p.id, price: p.price }));
            known = new Set(products.map(p => p.id));
        } catch {
            known.clear();
        }
        send("OnWebCatalog", JSON.stringify({ products }));
    }

    // The local save contains both the new balance and the receipt. Consume only
    // after Unity confirms that this exact transaction reached IndexedDB.
    function grant(api, { productID, purchaseToken }) {
        if (!valid(productID) || !purchaseToken || typeof purchaseToken !== "string") return Promise.resolve(false);
        if (!grants.has(purchaseToken)) {
            let resolve;
            const result = new Promise(finish => { resolve = finish; });
            grants.set(purchaseToken, { api, productID, result, resolve });
            send("OnWebGrant", JSON.stringify({ id: productID, token: purchaseToken }));
            return result;
        }
        return grants.get(purchaseToken).result;
    }

    async function saved(token, success, gold, gems) {
        const grant = grants.get(token);
        if (!grant || grant.answered) return;
        grant.answered = true;
        if (success) {
            try {
                const player = await sdk.getPlayer();
                await player.setData({ vikingPurchase: { productID: grant.productID, gold, gems } }, true);
                await grant.api.consumePurchase(token);
            }
            catch { /* still pending, next launch will retry without a second credit */ }
        }
        grants.delete(token);
        grant.resolve(success);
    }

    async function recover() {
        if (!send || !sdk || !(sdk.payments || sdk.getPayments)) return;
        try {
            const api = await payments();
            for (const receipt of await api.getPurchases()) await grant(api, receipt);
        } catch { /* offline, leave purchases pending */ }
    }

    async function purchase(id) {
        if (checkingOut) return;
        if (paused || !known.has(id)) {
            send("OnWebPurchase", false);
            return;
        }
        checkingOut = true;
        updatePause();
        let delivered = false;
        try {
            const api = await payments();
            const receipt = await api.purchase({ id });
            if (receipt.productID === id) delivered = await grant(api, receipt);
        } catch { /* cancelled or offline */ }
        checkingOut = false;
        updatePause();
        send("OnWebPurchase", delivered);
    }

    // Numeric, descending order, zero decimal places in the Yandex Games console.
    let lastPost = 0;
    const trial = () => local && sdk && sdk.vikingFixture === true;
    const allowed = method => sdk.isAvailableMethod("leaderboards." + method);

    function ranking(board, minimum) {
        let confirmed, pending, syncing, lastPage;
        async function sync() {
            if (!pending || !sdk?.leaderboards) return;
            if (syncing) return syncing;
            syncing = (async () => {
                if (!await allowed("setScore") || !await allowed("getPlayerEntry")) return;
                if (!confirmed) {
                    try {
                        confirmed = await sdk.leaderboards.getPlayerEntry(board);
                    } catch (error) {
                        if (error?.code !== "LEADERBOARD_PLAYER_NOT_PRESENT") throw error;
                        confirmed = { score: 0 };
                    }
                }
                while (pending) {
                    const item = pending;
                    if (confirmed.score > item.score || (confirmed.score === item.score &&
                        confirmed.extraData === item.extraData)) {
                        pending = null;
                        continue;
                    }
                    while (Date.now() - lastPost < 1050) {
                        await new Promise(resolve => setTimeout(resolve, 1050 + lastPost - Date.now()));
                    }
                    if (pending !== item) continue;
                    lastPost = Date.now();
                    await sdk.leaderboards.setScore(board, item.score, item.extraData);
                    confirmed = item;
                    lastPage = null;
                    if (pending === item) pending = null;
                }
            })().catch(() => {
                // Keep the durable local best. Retry at the next record or visit to the temple.
                confirmed = null;
            }).finally(() => { syncing = null; });
            return syncing;
        }

        function publish(score, hero, developer) {
            if ((developer && !trial()) || !Number.isSafeInteger(score) || score < minimum) return;
            if (pending && pending.score > score) return;
            pending = { score, extraData: hero === 1 ? "archer" : "viking" };
            return sync();
        }

        async function legends(request, login, developer) {
            const reply = data => send("OnWebLegends", JSON.stringify({ request, ...data }));
            if (!sdk?.leaderboards || (developer && !trial())) return reply({ status: "offline" });
            try {
                if (login) {
                    try {
                        await sdk.auth.openAuthDialog();
                        for (const ranking of rankings) ranking.reset();
                    } catch { return reply({ status: "guest" }); }
                }
                await sync();
                const authorized = await allowed("getPlayerEntry");
                if (lastPage && lastPage.authorized === authorized && Date.now() - lastPage.time < 15000) {
                    return reply(lastPage.data);
                }
                const result = await sdk.leaderboards.getEntries(board, {
                    quantityTop: 20, includeUser: authorized, quantityAround: 10
                });
                const entries = result.entries.filter(row => row.rank > 0 && row.score >= minimum &&
                    Number.isSafeInteger(row.score) && (board === "legendsGold" || row.score <= 2147483647)).map(row => ({
                    rank: row.rank, score: row.score, hero: row.extraData === "archer" ? 1 :
                        row.extraData === "viking" ? 0 : -1,
                    name: (row.player?.publicName || "").replace(/[\r\n\t]/g, " ").trim().slice(0, 60)
                })).sort((a, b) => a.rank - b.rank);
                const data = { status: authorized ? (pending ? "retry" : "ok") : "guest",
                    rank: authorized ? result.userRank || 0 : 0, entries };
                lastPage = { time: Date.now(), authorized, data };
                reply(data);
            } catch { reply({ status: "error" }); }
        }

        return { publish, legends, sync, reset() { confirmed = lastPage = null; } };
    }

    const rankings = [ranking("legends", 100), ranking("legendsGold", 1)];
    function publish(score, hero, developer, gold) {
        if (!Number.isSafeInteger(score) || score < 100) return;
        rankings[0].publish(score, hero, developer);
        rankings[1].publish(gold, hero, developer);
    }
    function legends(request, login, developer, gold) {
        return rankings[gold ? 1 : 0].legends(request, login, developer);
    }

    window.VikingPlatform = {
        bind(callback) {
            send = callback;
            return paused;
        },
        menuReady,
        canOfferHeal,
        offerHeal,
        publish,
        legends,
        catalog,
        purchase,
        saved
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
            for (const ranking of rankings) ranking.sync();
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
