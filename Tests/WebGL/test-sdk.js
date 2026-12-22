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
            adv: { showRewardedVideo }
        })
    };
})();
