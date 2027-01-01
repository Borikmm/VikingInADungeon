(() => {
    "use strict";

    const canvas = document.getElementById("unity-canvas");
    const loading = document.getElementById("loading");
    const cloud = window.VikingCloud;
    const local = /^(localhost|127(?:\.\d+){3}|\[::1\]|192\.168\.\d+\.\d+|10(?:\.\d+){3})$/.test(location.hostname);
    const query = new URLSearchParams(location.search);
    const locales = window.VikingLocales;
    const supportedLanguages = Object.keys(locales);
    const languageKey = "viking.language";
    const requestedLanguage = local && matchLanguage(query.get("lang"));
    const preferredLanguage = requestedLanguage || savedLanguage();
    let language;
    let sdk;
    let send;
    let gameReady = false;
    let readyReported = false;
    let platformPaused = false;
    let lostFocus = false;
    let adPending = false;
    let checkingOut = false;
    let switchingProfile = false;
    let paused = document.hidden;

    function matchLanguage(code) {
        if (typeof code !== "string" || !code) return;
        const normalize = value => value.toLowerCase().replace(/_/g, "-");
        const tag = normalize(code);
        return supportedLanguages.find(item => normalize(item) === tag) ||
            supportedLanguages.find(item => normalize(item) === tag.split("-")[0]);
    }

    // Language is a browser preference, never part of a cloud save or wallet.
    function savedLanguage() {
        for (const storage of ["sessionStorage", "localStorage"]) {
            try {
                const code = matchLanguage(window[storage].getItem(languageKey));
                if (code) return code;
            } catch { /* Storage can be blocked in an iframe. */ }
        }
    }

    function text(key, ...values) {
        const pattern = locales[language][key] ?? locales.en[key] ?? locales.ru[key] ?? key;
        return pattern.replace(/\{(\d+)\}/g, (token, n) => values[n] ?? token);
    }

    function applyLanguage(code) {
        language = code;
        document.documentElement.lang = code;
        document.title = text("web.title");
        canvas.setAttribute("aria-label", document.title);
        loading.setAttribute("aria-label", text("web.loading"));
        document.getElementById("caption").textContent =
            text(loading.classList.contains("failed") ? "web.loadError" : "web.loading");
        document.getElementById("save-title").textContent = text("web.saveTitle");
    }

    async function switchLanguage(code) {
        const next = matchLanguage(code);
        if (!next || next === language || switchingProfile || checkingOut || adPending) return;
        switchingProfile = true;
        updatePause();
        try {
            // Save Unity's local files before reloading the main menu, including guest progress.
            if (syncLocal) await cloud.within(syncLocal());
            try {
                window.localStorage.setItem(languageKey, next);
                try { window.sessionStorage.removeItem(languageKey); } catch { /* Optional fallback. */ }
            } catch {
                window.sessionStorage.setItem(languageKey, next);
            }
            if (requestedLanguage) {
                // A local preview URL can set the initial language, but must not undo the switch.
                const url = new URL(location.href);
                url.searchParams.delete("lang");
                window.history.replaceState(window.history.state, "", url);
            }
            applyLanguage(next);
            location.reload();
        } catch (error) {
            switchingProfile = false;
            updatePause();
            console.warn("Could not save the selected language", error);
        }
    }

    function updatePause() {
        const next = document.hidden || platformPaused || lostFocus || adPending || checkingOut || switchingProfile;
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
            if (!cloud.canPay()) throw Error("Profile unavailable");
            const api = await payments();
            const rows = await api.getCatalog();
            products = rows.filter(p => valid(p.id) && typeof p.price === "string" && p.price.trim())
                .map(p => ({ id: p.id, price: p.price, currencyImage: p.getPriceCurrencyImage("medium") }));
            known = new Set(products.map(p => p.id));
        } catch {
            known.clear();
        }
        send("OnWebCatalog", JSON.stringify({ products }));
    }

    // Both the Unity files and the remote profile must contain the receipt.
    function grant(api, { productID, purchaseToken }) {
        if (!cloud.canPay() || !valid(productID) || !purchaseToken || typeof purchaseToken !== "string") return Promise.resolve(false);
        if (!grants.has(purchaseToken)) {
            let resolve;
            const result = new Promise(finish => { resolve = finish; });
            grants.set(purchaseToken, { api, productID, result, resolve });
            send("OnWebGrant", JSON.stringify({ id: productID, token: purchaseToken }));
            return result;
        }
        return grants.get(purchaseToken).result;
    }

    async function saved(token, success) {
        const grant = grants.get(token);
        if (!grant || grant.answered) return;
        grant.answered = true;
        if (success) {
            try {
                success = await cloud.within(cloud.flush(token));
                if (success) await cloud.within(grant.api.consumePurchase(token));
            }
            catch { success = false; } // Still pending. Retry on the next launch.
        }
        grants.delete(token);
        grant.resolve(success);
    }

    async function recover() {
        if (!send || !sdk || !cloud.canPay() || !(sdk.payments || sdk.getPayments)) return;
        try {
            const api = await payments();
            for (const receipt of await api.getPurchases()) await grant(api, receipt);
        } catch { /* offline, leave purchases pending */ }
    }

    async function purchase(id) {
        if (checkingOut) return;
        if (paused || !cloud.canPay() || !known.has(id)) {
            send("OnWebPurchase", false);
            return;
        }
        checkingOut = true;
        updatePause();
        let delivered = false;
        try {
            const api = await payments();
            if (!await cloud.within(cloud.flush(null, true))) throw Error("Profile unavailable");
            const receipt = await api.purchase({ id });
            if (receipt.productID === id) delivered = await grant(api, receipt);
        } catch { /* cancelled or offline */ }
        checkingOut = false;
        updatePause();
        send("OnWebPurchase", delivered);
    }

    // Numeric, descending order, zero decimal places in the Yandex Games console.
    let lastPost = 0;
    const allowed = method => sdk.isAvailableMethod("leaderboards." + method);

    function ranking(board, minimum) {
        let confirmed, pending, syncing, lastPage;
        async function sync() {
            if (!pending || !sdk?.leaderboards || cloud.isGuest() || switchingProfile) return;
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

        function publish(score, hero) {
            if (!Number.isSafeInteger(score) || score < minimum) return;
            if (pending && pending.score > score) return;
            pending = { score, extraData: hero === 1 ? "archer" : "viking" };
            return sync();
        }

        async function legends(request, login) {
            const reply = data => send("OnWebLegends", JSON.stringify({ request, ...data }));
            if (!sdk?.leaderboards) return reply({ status: "offline" });
            try {
                if (login) {
                    try {
                        await sdk.auth.openAuthDialog();
                        // The guest may already be in the hub. Restart the normal boot
                        // sequence rather than binding the old scene to another wallet.
                        switchingProfile = true;
                        updatePause();
                        try { await cloud.within(syncLocal()); }
                        catch {
                            cloud.stop(text("web.guestError"));
                            return;
                        }
                        location.reload();
                        return;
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

        return { publish, legends, sync };
    }

    const rankings = [ranking("legends", 100), ranking("legendsGold", 1)];
    function publish(score, hero, gold) {
        if (!Number.isSafeInteger(score) || score < 100) return;
        rankings[0].publish(score, hero);
        rankings[1].publish(gold, hero);
    }
    function legends(request, login, gold) {
        return rankings[gold ? 1 : 0].legends(request, login);
    }

    let syncLocal;
    window.VikingPlatform = {
        ready: null,
        get language() { return language; },
        text,
        switchLanguage,
        pauseForReload() {
            switchingProfile = true;
            updatePause();
        },
        bind(callback, sync) {
            send = callback;
            syncLocal = sync;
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
            await cloud.within(new Promise((resolve, reject) => {
                const script = document.createElement("script");
                script.src = "/sdk.js";
                script.async = true;
                script.onload = resolve;
                script.onerror = reject;
                document.head.appendChild(script);
            }));
            const api = await cloud.within(window.YaGames.init());
            const portalLanguage = api.environment.i18n.lang;
            applyLanguage(preferredLanguage || matchLanguage(portalLanguage) || "en");
            api.on("game_api_pause", () => { platformPaused = true; updatePause(); });
            api.on("game_api_resume", () => { platformPaused = false; updatePause(); });
            await cloud.open(api);
            sdk = api;
            reportReady();
            for (const ranking of rankings) ranking.sync();
        } catch (error) {
            cloud.unavailable();
            console.warn("Яндекс Игры недоступны. Игра продолжится без рекламы.", error);
        }
    }

    applyLanguage(preferredLanguage || "ru");
    window.VikingPlatform.ready = !local || query.get("sdk") === "1"
        ? initSDK() : Promise.resolve();
})();
