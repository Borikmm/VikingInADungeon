"use strict";

// Unity may wrap individual words in TMP colour tags or substitute values from the current run.
function copyMatches(rows, key, shown) {
    const clean = s => s.replace(/<[^>]+>/g, "").replace(/\s+/g, " ").trim();
    const text = clean(shown);
    if (!text) return [];
    const result = [];
    for (const [id, row] of Object.entries(rows)) {
        const sample = clean(row.text);
        if (!sample) continue;
        const tokens = sample.match(/\{\d+[^}]*\}/g) || [];
        const args = new Map();
        let score = sample === text ? 4 : 0;
        if (!score && tokens.length) {
            // Search literal fragments in order. Never execute a workbook string as a pattern.
            const parts = sample.split(/\{\d+[^}]*\}/);
            if (!text.startsWith(parts[0]) || !text.endsWith(parts.at(-1)) || !parts.join("").trim()) continue;
            let position = parts[0].length;
            const valid = tokens.every((token, i) => {
                const end = i === tokens.length - 1 ? text.length - parts.at(-1).length :
                    parts[i + 1] ? text.indexOf(parts[i + 1], position) : -1;
                if (end < position) return false;
                const arg = text.slice(position, end);
                if (args.has(token) && args.get(token) !== arg) return false;
                args.set(token, arg);
                position = end + parts[i + 1].length;
                return true;
            });
            if (valid) score = 3;
        }
        if (!score && sample.length >= 5 && text.includes(sample)) score = 1;
        if (id === key) score = 5;
        if (score) result.push({ id, row, score, display: value => {
            if (shown.includes(row.text)) return shown.replace(row.text, () => value);
            if (args.size && score >= 3) return value.replace(/\{\d+[^}]*\}/g, token => args.get(token));
            return score >= 4 ? value : shown;
        } });
    }
    const best = Math.max(0, ...result.map(m => m.score));
    return result.filter(m => m.score === best);
}

if (typeof module !== "undefined" && module.exports) module.exports = copyMatches;
if (typeof window !== "undefined") window.VikingCopy = (() => {
    let rows, bridge, layer, note, saving = false;
    async function request(data) {
        const response = await fetch("/copy-editor", {
            method: "POST", headers: { "Content-Type": "application/json", "X-Viking-Editor": "1" },
            body: JSON.stringify(data)
        });
        const result = await response.json();
        if (!response.ok) throw new Error(result.error);
        return result;
    }
    const ready = request({}).then(data => { rows = data; }).catch(error => {
        window.addEventListener("load", () => alert(error.message));
        console.error(error.message);
    });
    function element(tag, parent, caption, style = "") {
        const item = document.createElement(tag);
        item.style.cssText = style;
        item.textContent = caption;
        parent.appendChild(item);
        return item;
    }
    function finish(change = null) {
        if (saving || !layer) return;
        layer.remove();
        layer = null;
        bridge("FinishCopy", change ? JSON.stringify(change) : "");
        bridge = null;
        document.getElementById("unity-canvas").focus();
    }
    for (const event of ["keydown", "keyup", "keypress"]) {
        window.addEventListener(event, e => {
            if (!layer || (event === "keyup" && e.code === "KeyF")) return;
            e.stopImmediatePropagation();
            if (event === "keydown" && !e.repeat && (e.key === "Escape" || (e.code === "KeyF" && !layer.querySelector("textarea")))) {
                e.preventDefault();
                finish();
            }
        }, true);
    }
    function begin(send) {
        if (layer || !rows) return false;
        bridge = send;
        layer = element("div", document.body, "", "position:fixed;inset:0;z-index:2147483647;display:grid;place-items:center;cursor:crosshair;font:16px/1.35 system-ui;color:#fff4db;user-select:none");
        note = element("div", layer, "Выберите текст  ·  Esc для выхода", "position:absolute;bottom:2%;padding:8px 18px;border:1px solid #d5a555;border-radius:12px;background:#082a2bef;pointer-events:none");
        layer.onclick = e => {
            if (e.target !== layer) return;
            const box = document.getElementById("unity-canvas").getBoundingClientRect();
            const x = (e.clientX - box.left) / box.width, y = 1 - (e.clientY - box.top) / box.height;
            if (x >= 0 && y >= 0 && x <= 1 && y <= 1) send("PickCopy", JSON.stringify([x, y]));
        };
        return true;
    }
    function picked(key, shown) {
        if (!layer || saving) return;
        const matches = copyMatches(rows, key, shown);
        if (!matches.length) {
            note.textContent = "Здесь нет текста из Excel. Выберите другую надпись или нажмите Esc.";
            return;
        }
        layer.replaceChildren();
        layer.onclick = null;
        layer.style.background = "#001316bb";
        layer.style.cursor = "default";
        const box = element("section", layer, "", "box-sizing:border-box;width:min(610px,94vw);max-height:96vh;overflow:auto;background:#0b292b;border:2px solid #cd9945;border-radius:16px;box-shadow:0 12px 50px #000b;padding:clamp(12px,3vw,26px);display:grid;gap:12px");
        box.setAttribute("role", "dialog");
        box.setAttribute("aria-label", "Текст игры");
        element("strong", box, "Текст игры", "font-size:23px;color:#ffda8b");
        const style = "box-sizing:border-box;min-width:0;width:100%;padding:10px;border:1px solid #7a9c92;border-radius:7px;background:#061b1e;color:white;font:inherit;user-select:text";
        const choice = element("select", box, "", style);
        choice.setAttribute("aria-label", "Строка Excel");
        const detail = m => m.row.book + ".xlsx · " + m.row.sheet + "!" + m.row.cell + " · " + m.id;
        if (matches.length > 1) element("option", choice, "Выберите одну из совпавших строк");
        for (const m of matches) element("option", choice, detail(m));
        const input = element("textarea", box, "", style + ";resize:vertical;min-height:95px;line-height:1.55");
        input.setAttribute("aria-label", "Текст в Excel");
        input.maxLength = 4000;
        input.rows = 5;
        const message = element("div", box, "", "color:#ffe0a2;font-size:14px;min-height:1.4em");
        message.setAttribute("role", "status");
        const actions = element("div", box, "", "display:flex;justify-content:flex-end;gap:10px");
        const button = "font:inherit;font-weight:650;cursor:pointer;color:white;border:1px solid #87a7a5;border-radius:8px;padding:10px 19px;background:#153b3e";
        const cancel = element("button", actions, "Отмена", button);
        const save = element("button", actions, "Сохранить", button + ";background:#107662;border-color:#76dfac");
        let selected;
        function select() {
            selected = matches[choice.selectedIndex - (matches.length > 1 ? 1 : 0)];
            input.disabled = save.disabled = !selected;
            input.value = selected ? selected.row.text : "";
            message.textContent = !selected ? "Уточните, какую строку изменить." :
                input.value.includes("{") ? "Сохраните подстановки в фигурных скобках." : "Перед записью закройте книгу в Excel.";
            if (selected) { input.focus(); input.select(); }
        }
        select();
        choice.onchange = select;
        cancel.onclick = () => finish();
        save.onclick = async () => {
            if (saving || !selected) return;
            const { id, row, display } = selected;
            saving = choice.disabled = save.disabled = cancel.disabled = input.disabled = true;
            message.textContent = "Сохраняю…";
            try {
                const { text } = await request({ key: id, before: row.text, text: input.value });
                const change = { key: id, text, display: display(text) };
                row.text = text;
                saving = false;
                finish(change);
            } catch (error) {
                saving = choice.disabled = save.disabled = cancel.disabled = input.disabled = false;
                message.textContent = error.message;
            }
        };
    }
    return { ready, begin, picked, values: () => rows && JSON.stringify(Object.fromEntries(
        Object.entries(rows).map(([k, row]) => [k, row.text]))) };
})();
