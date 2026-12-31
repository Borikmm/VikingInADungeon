(() => {
    "use strict";

    // Unity can read achievements before BootStrap.Awake. Resolve identity and the
    // remote revision first, then select all four files synchronously in restore().
    const keys = ["gameInfo", "achievements", "achievementsOpen", "rewards"];
    const prefix = "viking.profile.1.";
    const maxBytes = 199000; // Leave room for the previous release's vikingPurchase key.
    const utf8 = new TextEncoder();
    const status = document.getElementById("save-state");
    let player, account, directory = "", cacheKey;
    let current, base = "", attempted = "", files, staged = false;
    let timer, hide, writing, stopped = false, offline = false, initialized = false;
    let lastAttempt = 0, failureDelay = 0;
    let cacheFailed = false;
    let cachedRevision = "", incomplete = false;
    const object = value => value && typeof value === "object" && !Array.isArray(value);
    const id = () => Array.from(crypto.getRandomValues(new Uint8Array(16)),
        n => n.toString(16).padStart(2, "0")).join("");

    function notice(message, transient = false) {
        clearTimeout(hide);
        status.className = transient && !offline ? "saved" : "";
        status.textContent = message;
        status.hidden = !message;
        if (transient) hide = setTimeout(() => { status.hidden = true; }, 1800);
    }

    function compact(text) {
        return text == null ? null : JSON.stringify(JSON.parse(text));
    }

    function pack(data) {
        const info = JSON.parse(data.gameInfo);
        return info?.pack ? JSON.parse(info.pack) : {};
    }

    function valid(snapshot) {
        try {
            if (snapshot?.schema !== 1 || !snapshot.id || typeof snapshot.id !== "string" ||
                typeof snapshot.parent !== "string" || !Number.isSafeInteger(snapshot.at)) return false;
            for (const key of keys) {
                const text = snapshot.files[key];
                if (typeof text !== "string") return false;
                const value = JSON.parse(text);
                if (!object(value)) return false;
                if (key === "gameInfo") {
                    if (typeof value.newGame !== "boolean" || ("pack" in value && !object(JSON.parse(value.pack)))) return false;
                } else if (Object.values(value).some(v => typeof v !== (key === "achievements" ? "number" : "boolean"))) {
                    return false;
                }
            }
            const data = pack(snapshot.files);
            return (!data.PurchaseReceipts || (Array.isArray(data.PurchaseReceipts) &&
                data.PurchaseReceipts.every(token => typeof token === "string"))) &&
                (!data.Journey?.Checkpoint || object(JSON.parse(data.Journey.Checkpoint)));
        } catch { return false; }
    }

    function cache() {
        for (const storage of ["sessionStorage", "localStorage"]) {
            try {
                const state = JSON.parse(window[storage]?.getItem(cacheKey) || "null");
                if (valid(state?.current) && typeof state.base === "string") return state;
            } catch { /* Storage may be disabled in an embedded frame. */ }
        }
    }

    function remember() {
        const value = JSON.stringify({ current, base, attempted });
        try {
            window.localStorage.setItem(cacheKey, value);
            cacheFailed = false;
            try { window.sessionStorage.removeItem(cacheKey); } catch { /* Optional fallback. */ }
        } catch {
            cacheFailed = true;
            try { window.sessionStorage.setItem(cacheKey, value); }
            catch { return; }
        }
        cachedRevision = current.id;
    }

    function receipts(snapshot) {
        return pack(snapshot.files).PurchaseReceipts || [];
    }

    function describe(snapshot) {
        const data = pack(snapshot.files);
        const floor = data.Journey?.Passage?.Floor;
        const place = floor > 0 ? "Этаж " + floor : "Вне вылазки";
        return new Date(snapshot.at).toLocaleString("ru-RU") + "\n" + place +
            "  ·  Золото " + (data.Gold || 0) + "  ·  Самоцветы " + (data.Journey?.Gems || 0);
    }

    // Only the two explicit buttons select a branch. Never merge balances.
    function choose(local, remote) {
        return new Promise(resolve => {
            const dialog = document.getElementById("save-choice");
            const device = document.getElementById("save-device");
            const server = document.getElementById("save-server");
            const safe = receipts(remote).every(token => receipts(local).includes(token));
            device.disabled = !safe;
            document.getElementById("save-explanation").textContent = safe
                ? "Выбери, с какого места продолжить. Оно заменит второе сохранение."
                : "В облаке есть новая покупка. Чтобы сохранить её, продолжи из облака.";
            device.textContent = "На устройстве\n" + describe(local);
            server.textContent = "В облаке\n" + describe(remote);
            dialog.oncancel = e => e.preventDefault();
            function select(snapshot) {
                dialog.close();
                resolve(snapshot);
            }
            device.onclick = () => { if (safe) select(local); };
            server.onclick = () => select(remote);
            dialog.showModal();
        });
    }

    function stop(message) {
        stopped = true;
        clearTimeout(timer);
        notice(message);
        status.style.pointerEvents = "auto";
        status.onclick = () => location.reload();
        window.VikingPlatform?.pauseForReload();
    }

    function changedElsewhere() {
        stop("В другой вкладке или на другом устройстве есть изменения. Нажми для перезагрузки.");
    }

    function sameTab() {
        const other = cache()?.current.id;
        if (other && other !== cachedRevision) changedElsewhere();
        return !stopped;
    }

    function checkPlayer() {
        if (!player.isAuthorized() || player.getUniqueID() !== account) {
            changedElsewhere();
            throw Error("Account changed");
        }
    }

    async function read() {
        checkPlayer();
        const data = await player.getData(["vikingSave"]);
        checkPlayer();
        if (!object(data)) throw Error("Invalid cloud response");
        if (!("vikingSave" in data)) return null;
        if (!valid(data.vikingSave)) throw Error("Unknown or incomplete profile");
        return data.vikingSave;
    }

    function within(promise, ms = 10000) {
        let handle;
        const timeout = new Promise((_, reject) => {
            handle = setTimeout(() => reject(new Error("SDK timeout")), ms);
        });
        return Promise.race([promise, timeout]).finally(() => clearTimeout(handle));
    }

    async function open(sdk) {
        if (!sdk) return;
        try {
            player = await within(sdk.getPlayer());
            if (!player.isAuthorized()) return;
            account = player.getUniqueID();
            if (!account || typeof account !== "string") throw Error("Missing player ID");
            const name = Array.from(utf8.encode(account), n => n.toString(16).padStart(2, "0")).join("");
            const slot = "ya-" + name;
            cacheKey = prefix + slot;
            let remote;
            try { remote = await within(read()); }
            catch { offline = true; }
            const saved = cache();
            if (offline && !saved) throw Error("No verified local copy");
            directory = slot;
            cachedRevision = saved?.current.id || "";
            base = remote?.id || "";
            current = remote;
            if (saved && (offline || !remote || saved.current.id !== saved.base)) {
                if (offline) base = saved.base;
                if (offline || !remote || remote.id === saved.base || remote.id === saved.attempted) {
                    current = saved.current;
                    attempted = saved.attempted || "";
                } else if (remote.id !== saved.current.id) {
                    current = await choose(saved.current, remote);
                    if (current !== remote) current = { ...current, parent: base, id: id(), at: Date.now() };
                }
            }
            if (current && sameTab()) remember();
            if (offline && !stopped) notice("Нет связи с облаком. Прогресс хранится на устройстве.");
        } catch {
            // With no trusted copy, leave the account untouched until the next launch.
            directory = "";
            offline = true;
            notice("Облако недоступно. Гостевой режим. Для повтора обнови страницу.");
        }
    }

    function restore(serialized) {
        const { local, guest } = JSON.parse(serialized);
        let source = local;
        if (directory && current) source = current.files;
        else if (directory && !local.gameInfo && guest.gameInfo) {
            // Never clone a guest's wallet into a second empty account on this device.
            try {
                const key = prefix + "guest-import";
                const owner = window.localStorage.getItem(key);
                if (!owner || owner === directory) {
                    window.localStorage.setItem(key, directory);
                    source = guest;
                }
            } catch { /* Cannot safely claim this guest. Keep the original intact. */ }
        }
        files = {};
        for (const key of keys) {
            try { files[key] = compact(source[key]); }
            catch { files[key] = source[key]; } // Keep Unity's legacy backup/repair path.
        }
        initialized = true;
        if (directory) {
            if (!current) stage();
            else if (current.id !== base || offline) schedule(true);
        }
        return source === local ? "" : JSON.stringify(source);
    }

    function changed(key, text) {
        if (!directory || !initialized || stopped || !keys.includes(key)) return;
        const value = compact(text);
        if (value === files[key]) return;
        files[key] = value;
        stage();
    }

    // A single Unity action may write the wallet and all three quest files.
    function stage() {
        if (staged) return;
        staged = true;
        queueMicrotask(commit);
    }

    function commit() {
        if (!staged || !sameTab()) return;
        staged = false;
        const next = { schema: 1, id: id(), parent: base, at: Date.now(), files: { ...files } };
        incomplete = !valid(next);
        if (incomplete) {
            notice("Сохранение неполное. Запись в облако приостановлена.");
            return;
        }
        const before = current && pack(current.files);
        const after = pack(next.files);
        const urgent = !before || before.Gold !== after.Gold || before.Journey?.Gems !== after.Journey?.Gems ||
            before.Journey?.Passage?.Floor !== after.Journey?.Passage?.Floor ||
            before.Journey?.Hub !== after.Journey?.Hub || before.Journey?.LastBoss !== after.Journey?.LastBoss ||
            before.Journey?.Talents?.length !== after.Journey?.Talents?.length;
        current = next;
        remember();
        if (cacheFailed) notice("Мало места на устройстве. Дождись сохранения в облаке.");
        schedule(urgent || cacheFailed);
    }

    function schedule(urgent) {
        if (stopped || !directory || !current) return;
        if (timer && !urgent) return;
        clearTimeout(timer);
        // Keep ordinary saves below 100 writes per five minutes, even on a busy floor.
        const interval = Math.max(failureDelay, urgent ? 4000 : 10000);
        const delay = Math.max(0, lastAttempt + interval - Date.now());
        timer = setTimeout(() => { timer = null; flush(); }, delay);
    }

    async function send(token) {
        lastAttempt = Date.now();
        const remote = await within(read());
        if (!sameTab()) return;
        const version = remote?.id || "";
        if (version !== base && (!attempted || version !== attempted) && version !== current.id) {
            changedElsewhere();
            return;
        }
        if (token && current.id === base && (!remote || !receipts(remote).includes(token))) {
            changedElsewhere();
            return;
        }
        if (current.id !== base) {
            const snapshot = { ...current, parent: base };
            const data = { vikingSave: snapshot };
            if (utf8.encode(JSON.stringify(data)).length > maxBytes) {
                notice("Сохранение слишком велико для облака. Прогресс хранится на устройстве.");
                offline = true;
                return;
            }
            attempted = snapshot.id;
            remember();
            try { await within(player.setData(data, true)); }
            catch (error) {
                // A timed-out SDK call cannot be cancelled. Sending the next
                // revision now could let the late write roll it back.
                if (error?.message === "SDK timeout") {
                    stop("Яндекс не подтвердил запись. Нажми, чтобы сверить сохранения заново.");
                }
                throw error;
            }
            checkPlayer();
            if (!sameTab()) return;
            base = snapshot.id;
            if (current.id !== base) current = { ...current, parent: base };
            attempted = "";
            remember();
        }
        offline = false;
        failureDelay = 0;
        if (base === current.id) notice("✓ В облаке", true);
        else schedule(false);
    }

    async function flush(token, verify = false) {
        if (!directory || !initialized || stopped) return false;
        commit();
        if (!current || incomplete || (token && !receipts(current).includes(token))) return false;
        clearTimeout(timer);
        timer = null;
        if (writing) {
            await writing;
            if (offline || stopped) return false;
        }
        if (!sameTab()) return false;
        if (current.id !== base || offline || verify || token) {
            if (!writing) {
                const run = () => sameTab() ? send(token) : undefined;
                const op = window.navigator?.locks ? window.navigator.locks.request(cacheKey, run) : run();
                writing = Promise.resolve(op).catch(() => {
                    if (stopped) return;
                    offline = true;
                    failureDelay = Math.min(60000, failureDelay * 2 || 10000);
                    notice("Нет связи с облаком. Прогресс хранится на устройстве.");
                    schedule(false);
                }).finally(() => { writing = null; });
            }
            await writing;
        }
        return !offline && !stopped && base === current.id && (!token || receipts(current).includes(token));
    }

    function background() {
        if (staged || (current && current.id !== base)) flush();
    }

    window.addEventListener("pagehide", background);
    document.addEventListener("visibilitychange", () => { if (document.hidden) background(); });
    window.addEventListener("online", () => { if (offline) flush(); });
    window.addEventListener("storage", event => {
        if (directory && initialized && event.key === cacheKey) sameTab();
    });

    window.VikingCloud = {
        open, within, restore, changed, flush, stop,
        slot: () => directory,
        canPay() {
            if (!directory || !initialized || incomplete || offline || stopped) return false;
            try { checkPlayer(); return sameTab(); }
            catch { return false; }
        },
        isGuest: () => !directory,
        unavailable: () => {
            offline = true;
            notice("Нет связи с Яндексом. Гостевой режим.", true);
        }
    };
})();
