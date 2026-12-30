"use strict";
const assert = require("node:assert/strict");
const { execFile } = require("node:child_process");
const fs = require("node:fs");
const http = require("node:http");
const os = require("node:os");
const path = require("node:path");
const test = require("node:test");
const editor = require("./preview.cjs");

// Serve the real editor and Python handler against disposable workbook copies.
// The small canvas stands in for the Unity bridge, which is tested separately.
test("F editor preserves a drag, saves text and style, reloads and resets", async t => {
    let chromium;
    try { ({ chromium } = require("playwright-core")); }
    catch { return t.skip("Set NODE_PATH to the directory containing playwright-core"); }
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "viking-copy-test-"));
    t.after(() => {
        if (path.dirname(root) === path.resolve(os.tmpdir()) && path.basename(root).startsWith("viking-copy-test-"))
            fs.rmSync(root, { recursive: true, force: true });
    });
    for (const book of ["Баланс.xlsx", "Тексты.xlsx"]) {
        fs.copyFileSync(path.resolve(__dirname, "../../../Assets/Resources/Баланс", book), path.join(root, book));
    }
    function run(bytes, done) {
        const windows = process.platform === "win32";
        const code = [
            "import json,sys,workbook",
            "folder=workbook.Path(sys.argv[1])",
            "print(json.dumps(workbook.handle(json.load(sys.stdin),folder,folder/'backup'),ensure_ascii=False))"
        ].join(";");
        const child = execFile(windows ? "py" : "python3",
            [...(windows ? ["-3"] : []), "-B", "-X", "utf8", "-c", code, root],
            { cwd: __dirname, windowsHide: true, maxBuffer: 4194304 }, (err, output) => {
                if (err) return done(500, { error: err.message });
                done(200, JSON.parse(output));
            });
        child.stdin.end(bytes);
    }
    const pageSource = `<head></head><body style="margin:0;background:#151e32">
        <canvas tabindex="0" id="unity-canvas" style="width:100%;height:100%"></canvas>
        <script>
        // document.head.appendChild(loader);
        document.addEventListener("keydown", e => {
            if (e.code !== "KeyF") return;
            VikingCopy.begin((method, value) => {
                const key = "EnemyAlmanac.19";
                if (method === "PickCopy") VikingCopy.picked(key, JSON.parse(VikingCopy.values())[key].text, 34, "#FFF5DB");
                if (method === "FinishCopy") window.result = value ? JSON.parse(value) : null;
            });
        });
        </script></body>`;
    const server = http.createServer((req, res) => {
        if (!route(req.url, req, res)) res.writeHead(404).end();
    });
    await new Promise(resolve => server.listen(0, "127.0.0.1", resolve));
    const { port } = server.address();
    const route = editor(port, pageSource, run);
    const browser = await chromium.launch({ channel: "chrome", headless: true });
    t.after(async () => { await browser.close(); server.close(); });
    const page = await browser.newPage({ viewport: { width: 1100, height: 755 } });
    const field = page.getByLabel("Текст в Excel");
    const size = page.getByLabel("Размер шрифта", { exact: true });
    const hex = page.getByLabel("Цвет текста");
    const save = page.getByRole("button", { name: "Сохранить" });
    const dialog = page.getByRole("dialog");
    const open = async () => {
        await page.goto("http://127.0.0.1:" + port);
        await page.evaluate(() => window.VikingCopy.ready);
        await page.keyboard.press("f");
        await page.mouse.click(180, 90);
        await dialog.waitFor();
    };
    await open();
    const rect = await field.boundingBox();
    await page.mouse.move(rect.x + 14, rect.y + 16);
    await page.mouse.down();
    await page.mouse.move(8, 8, { steps: 6 });
    await page.mouse.up();
    assert.ok(await dialog.isVisible());
    await page.mouse.click(8, 8);
    assert.ok(await dialog.isVisible());
    const revised = (await field.inputValue()) + "!";
    await field.fill(revised);
    await size.fill("7");
    await save.click();
    assert.match(await page.getByRole("status").innerText(), /8 до 144/);
    await size.fill("42");
    await hex.fill("#19af4c");
    assert.equal(await page.getByLabel("Палитра").inputValue(), "#19af4c");
    await save.click();
    await dialog.waitFor({ state: "detached" });
    assert.deepEqual(await page.evaluate(() => window.result), {
        key: "EnemyAlmanac.19", text: revised, display: revised, size: 42, color: "#19AF4C"
    });
    await open();
    assert.equal(await size.inputValue(), "42");
    assert.equal(await hex.inputValue(), "#19AF4C");
    assert.equal(await field.inputValue(), revised);
    await page.getByLabel("Автоматический размер").click();
    await page.getByLabel("Автоматический цвет").click();
    await save.click();
    await dialog.waitFor({ state: "detached" });
    await page.setViewportSize({ width: 375, height: 668 });
    await open();
    assert.equal(await size.inputValue(), "");
    assert.equal(await hex.inputValue(), "");
    assert.ok(await dialog.evaluate(el => el.scrollWidth <= el.clientWidth));
    await page.keyboard.press("Escape");
    await dialog.waitFor({ state: "detached" });
    assert.equal(await page.evaluate(() => window.result), null);
});
