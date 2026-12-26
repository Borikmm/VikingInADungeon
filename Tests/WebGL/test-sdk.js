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
            getPlayer: async () => ({ setData: async () => {} }),
            adv: { showRewardedVideo }
        })
    };
})();
