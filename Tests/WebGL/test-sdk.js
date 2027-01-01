// Local integration fixture only. This file must never be packaged with the game.
(() => {
    "use strict";
    const events = {};
    const button = (parent, label, action) => {
        const element = document.createElement("button");
        element.style.cssText = "background:#162827;color:#fff4cf;border:1px solid #ffc556;padding:12px;font:18px sans-serif;cursor:pointer;";
        element.textContent = label;
        element.onclick = action;
        parent.appendChild(element);
        return element;
    };
    const panel = document.createElement("div");
    panel.style.cssText = "position:fixed;left:2px;bottom:2px;z-index:5";
    document.body.appendChild(panel);
    let paused = false;
    const state = button(panel, "Тест SDK", () => {
        paused = !paused;
        events[paused ? "game_api_pause" : "game_api_resume"]();
        state.textContent = paused ? "Тест · продолжить" : "Тест · пауза";
    });
    state.disabled = true;

    function showRewardedVideo({ callbacks }) {
        const overlay = document.createElement("div");
        overlay.style.cssText = "position:fixed;inset:0;display:grid;place-content:center;gap:12px;background:#021611ea;color:white;font:22px sans-serif;text-align:center;z-index:10";
        overlay.textContent = "Проверка событий SDK без рекламы";
        document.body.appendChild(overlay);
        const resolve = (reward) => {
            overlay.remove();
            if (reward) callbacks.onRewarded();
            callbacks.onClose();
        };
        button(overlay, "Завершить с наградой", () => resolve(true));
        button(overlay, "Закрыть досрочно", () => resolve(false));
    }

    // Give the local SDK a currency of its own. Never substitute this image in the player.
    const currency = new Promise(resolve => {
        const icon = document.createElement("canvas");
        icon.width = icon.height = 64;
        const pen = icon.getContext("2d");
        pen.fillStyle = "#ffda71";
        pen.beginPath();
        pen.arc(32, 32, 30, 0, Math.PI * 2);
        pen.fill();
        pen.fillStyle = "#4b2517";
        pen.textAlign = "center";
        pen.font = "bold 44px sans-serif";
        pen.fillText("T", 32, 48);
        icon.toBlob(blob => resolve(URL.createObjectURL(blob)));
    });
    const options = new URLSearchParams(location.search);
    let account = options.get("account") || "alice";
    let replay = options.has("receipt");

    async function request(account, method, params) {
        const response = await fetch("/test-sdk", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ account, method, ...params })
        });
        if (!response.ok) throw new Error(`Test SDK ${method}: ${response.status}`);
        return response.json();
    }

    // Keep an old Player bound to its original account even if the user later signs in.
    function player(id) {
        return {
            getUniqueID: () => id,
            isAuthorized: () => id !== "guest",
            getData: async keys => id === "guest" ? {} : request(id, "getData", { keys }),
            async setData(data) { await request(id, "setData", { data }); }
        };
    }

    async function openAuthDialog() {
        if (account !== "guest") return;
        const url = new URL(location.href);
        url.searchParams.set("account", "alice");
        history.replaceState(null, "", url);
        account = "alice";
    }

    if (options.has("frames")) {
        const sample = button(panel, "Замерить кадры", () => {
            sample.disabled = true;
            const times = [];
            function frame(now) {
                times.push(now);
                if (times.length <= 301) return requestAnimationFrame(frame);
                const gaps = times.slice(1).map((t, i) => t - times[i]).sort((a, b) => a - b);
                const rate = (1000 * gaps.length / (now - times[0])).toFixed(1);
                sample.textContent = rate + " FPS · p95 " + gaps[285].toFixed(1) + " мс · >50 мс " +
                    gaps.filter(gap => gap > 50).length;
                sample.disabled = false;
            }
            sample.textContent = "Идёт замер…";
            requestAnimationFrame(frame);
        });
    }
    const payments = {
        async getCatalog() {
            const image = await currency;
            return [
                { id: "gold_200", price: "20 TST" },
                { id: "gold_500", price: "40 TST" },
                { id: "gems_10", price: "50 TST" },
                { id: "gems_25", price: "100 TST" }
            ].map(item => ({ ...item, getPriceCurrencyImage: () => image }));
        },
        async getPurchases() {
            if (account === "guest") return [];
            const orders = await request(account, "getPurchases", { replay });
            replay = false;
            return orders;
        },
        async consumePurchase(token) { await request(account, "consumePurchase", { token }); },
        purchase({ id }) {
            const buyer = account;
            return new Promise((resolve, reject) => {
                const overlay = document.createElement("div");
                overlay.style.cssText = "position:fixed;inset:0;display:grid;place-content:center;gap:12px;background:#021611ea;color:white;font:22px sans-serif;text-align:center;z-index:10";
                overlay.textContent = "Проверка покупки без оплаты · " + id;
                document.body.appendChild(overlay);
                button(overlay, "Зачислить", () => {
                    overlay.remove();
                    resolve(request(buyer, "purchase", { id }));
                });
                button(overlay, "Отмена", () => { overlay.remove(); reject(new Error("cancelled")); });
            });
        }
    };

    // Only the local preview uses these deterministic players, including a tie and a hidden name.
    const names = ["Ингрид", "Седой волк", "Фрейя", "Хельга", "Ярл", "Эйнар", "Ульф", "Валькирия", "Сигурд", "Айла"];
    const heroes = Array.from({ length: 41 }, (_, i) => ({
        score: 140 - i, extraData: i % 3 ? "archer" : "viking",
        player: { publicName: i === 6 ? "" : names[i % names.length] + (i >= 10 ? " " + (i + 1) : "") }
    }));
    const mineByName = new Map();
    const leaderboards = {
        async getPlayerEntry(name) {
            const mine = mineByName.get(name);
            if (!mine) throw { code: "LEADERBOARD_PLAYER_NOT_PRESENT" };
            return mine;
        },
        async setScore(name, score, extraData) {
            mineByName.set(name, { score, extraData, player: { publicName: "Легенда" } });
        },
        async getEntries(name, options) {
            const mine = mineByName.get(name);
            const rows = name === "legendsGold"
                ? heroes.map((row, i) => ({...row, score: 455 + (i * 13 % 41) * 497}))
                : [...heroes];
            if (mine) rows.push(mine);
            rows.sort((a, b) => b.score - a.score);
            const userRank = rows.indexOf(mine) + 1;
            return { userRank, entries: rows.map((row, i) => ({ ...row, rank: i + 1 }))
                .filter(row => row.rank <= options.quantityTop ||
                    options.includeUser && Math.abs(row.rank - userRank) <= options.quantityAround) };
        }
    };

    window.YaGames = {
        init: async () => ({
            environment: { i18n: { lang: options.get("sdkLang") || "ru" } },
            on(name, callback) { events[name] = callback; },
            features: {
                LoadingAPI: {
                    ready() {
                        state.disabled = false;
                        state.textContent = "Тест · пауза";
                    }
                }
            },
            payments,
            leaderboards,
            auth: { openAuthDialog },
            isAvailableMethod: async method => account !== "guest" ||
                !["leaderboards.getPlayerEntry", "leaderboards.setScore"].includes(method),
            getPlayer: async () => player(account),
            adv: { showRewardedVideo }
        })
    };
})();
