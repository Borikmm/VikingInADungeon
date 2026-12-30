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

    const pending = new Map();
    const payments = {
        async getCatalog() {
            return [
                { id: "gold_200", price: "20 YAN" },
                { id: "gold_500", price: "40 YAN" },
                { id: "gems_10", price: "50 YAN" },
                { id: "gems_25", price: "100 YAN" }
            ];
        },
        async getPurchases() { return Array.from(pending.values()); },
        async consumePurchase(token) { pending.delete(token); },
        purchase({ id }) {
            return new Promise((resolve, reject) => {
                const overlay = document.createElement("div");
                overlay.style.cssText = "position:fixed;inset:0;display:grid;place-content:center;gap:12px;background:#021611ea;color:white;font:22px sans-serif;text-align:center;z-index:10";
                overlay.textContent = "Проверка покупки без оплаты · " + id;
                document.body.appendChild(overlay);
                button(overlay, "Зачислить", () => {
                    overlay.remove();
                    const purchaseToken = "test-" + Date.now();
                    const receipt = { productID: id, purchaseToken };
                    pending.set(purchaseToken, receipt);
                    resolve(receipt);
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
            environment: { i18n: { lang: "ru" } },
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
            vikingFixture: true,
            leaderboards,
            isAvailableMethod: async () => true,
            getPlayer: async () => ({ setData: async () => {} }),
            adv: { showRewardedVideo }
        })
    };
})();
