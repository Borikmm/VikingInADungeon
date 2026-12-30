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
        let prefix = "", suffix = "";
        let score = sample === text ? 4 : 0;
        if (!score && tokens.length) {
            // Search literal fragments in order. Never execute a workbook string as a pattern.
            const parts = sample.split(/\{\d+[^}]*\}/);
            const first = text.indexOf(parts[0]);
            const last = text.lastIndexOf(parts.at(-1));
            if (id !== key && (first !== 0 || last + parts.at(-1).length !== text.length || !parts.join("").trim())) continue;
            let position = first + parts[0].length;
            const valid = first >= 0 && last >= position && tokens.every((token, i) => {
                const end = i === tokens.length - 1 ? last :
                    parts[i + 1] ? text.indexOf(parts[i + 1], position) : -1;
                if (end < position) return false;
                const arg = text.slice(position, end);
                if (args.has(token) && args.get(token) !== arg) return false;
                args.set(token, arg);
                position = end + parts[i + 1].length;
                return true;
            });
            if (valid) {
                score = 3;
                prefix = text.slice(0, first);
                suffix = text.slice(position);
            }
            else args.clear();
        }
        if (!score && sample.length >= 5 && text.includes(sample)) score = 1;
        if (id === key) score = 5;
        if (score) result.push({ id, row, score, display: value => {
            if (value === row.text) return shown;
            if (shown.includes(row.text)) return shown.replace(row.text, () => value);
            if (args.size && score >= 3) return prefix + value.replace(/\{\d+[^}]*\}/g, token => args.get(token) ?? token) + suffix;
            if (tokens.length) return shown;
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
    function picked(key, shown, actualSize, actualColor) {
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
        const box = element("section", layer, "", "box-sizing:border-box;width:min(660px,94vw);max-height:96vh;overflow:auto;background:#0b292b;border:2px solid #cd9945;border-radius:16px;box-shadow:0 12px 50px #000b;padding:clamp(12px,3vw,26px);display:grid;gap:12px");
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
        const settings = element("div", box, "", "display:grid;grid-template-columns:repeat(auto-fit,minmax(min(224px,100%),1fr));gap:16px");
        const resetStyle = "padding:6px 12px;background:#153b3e;font:inherit;color:#ffe0a2;cursor:pointer;border:1px solid #7a9c92;border-radius:7px";
        const field = (caption, name) => {
            const group = element("div", settings, "", "display:grid;gap:6px;min-width:0");
            const label = element("label", group, caption, "font-size:15px;font-weight:600");
            label.htmlFor = name;
            return element("div", group, "", "display:flex;gap:7px;min-width:0");
        };
        const sizes = field("Размер шрифта", "copy-size");
        const size = element("input", sizes, "", style);
        size.type = "number";
        size.id = "copy-size";
        size.min = 8;
        size.max = 144;
        size.step = 1;
        size.placeholder = actualSize ? "Авто · " + Math.round(actualSize) : "Авто";
        const autoSize = element("button", sizes, "Авто", resetStyle);
        autoSize.setAttribute("aria-label", "Автоматический размер");
        autoSize.onclick = () => { size.value = ""; };
        const colors = field("Цвет текста", "copy-hex");
        const picker = element("input", colors, "", style + ";width:46px;height:44px;flex-shrink:0;padding:3px;cursor:pointer");
        picker.type = "color";
        picker.setAttribute("aria-label", "Палитра");
        const hex = element("input", colors, "", style + ";font-variant-numeric:tabular-nums");
        hex.id = "copy-hex";
        hex.maxLength = 7;
        const baseColor = /^#[a-f0-9]{6}$/i.test(actualColor) ? actualColor : "#FFFFFF";
        hex.placeholder = "Авто";
        const validHex = () => /^#[a-f0-9]{6}$/i.test(hex.value);
        const syncPicker = () => { picker.value = validHex() ? hex.value : baseColor; };
        hex.oninput = syncPicker;
        picker.oninput = () => { hex.value = picker.value.toUpperCase(); };
        const autoColor = element("button", colors, "Авто", resetStyle);
        autoColor.setAttribute("aria-label", "Автоматический цвет");
        autoColor.onclick = () => { hex.value = ""; syncPicker(); };
        const message = element("div", box, "", "color:#ffe0a2;font-size:14px;min-height:1.4em");
        message.setAttribute("role", "status");
        const actions = element("div", box, "", "display:flex;justify-content:flex-end;gap:10px");
        const button = "font:inherit;font-weight:650;cursor:pointer;color:white;border:1px solid #87a7a5;border-radius:8px;padding:10px 19px;background:#153b3e";
        const cancel = element("button", actions, "Отмена", button);
        const save = element("button", actions, "Сохранить", button + ";background:#107662;border-color:#76dfac");
        let selected;
        function disable(value) {
            for (const control of [input, size, hex, picker, autoSize, autoColor, save]) control.disabled = value;
        }
        function select() {
            selected = matches[choice.selectedIndex - (matches.length > 1 ? 1 : 0)];
            disable(!selected);
            input.value = selected ? selected.row.text : "";
            size.value = selected?.row.size || "";
            hex.value = selected && selected.row.color !== "авто" ? selected.row.color : "";
            syncPicker();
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
            if (!size.validity.valid) {
                message.textContent = "Размер шрифта — целое число от 8 до 144. Для сброса выберите «Авто».";
                size.focus();
                return;
            }
            if (hex.value && !validHex()) {
                message.textContent = "Введите код цвета в виде #RRGGBB или выберите его в палитре.";
                hex.focus();
                return;
            }
            saving = choice.disabled = cancel.disabled = true;
            disable(true);
            message.textContent = "Сохраняю…";
            try {
                const result = await request({ key: id, before: row.text, text: input.value,
                    beforeSize: row.size, beforeColor: row.color, size: Number(size.value), color: hex.value || "авто" });
                const change = { key: id, ...result, display: display(result.text) };
                Object.assign(row, result);
                saving = false;
                finish(change);
            } catch (error) {
                saving = choice.disabled = cancel.disabled = false;
                disable(false);
                message.textContent = error.message;
            }
        };
    }
    return { ready, begin, picked, values: () => rows && JSON.stringify(Object.fromEntries(
        Object.entries(rows).map(([key, { text, size, color }]) => [key, { text, size, color }]))) };
})();
