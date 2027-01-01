// Optional WebGL acceptance run. Playwright and Edge must be available to Node.
const assert = require("node:assert/strict");
const { chromium } = require("playwright");
const path = require("node:path");
const fs = require("node:fs");
const createPreview = require("./preview.cjs");

async function run() {
    const target = path.resolve(process.argv[2] || "Builds/Candidate37");
    const logs = path.resolve(process.argv[3] || "Logs/yg37/browser");
    fs.mkdirSync(logs, { recursive: true });
    const server = createPreview(target, true);
    await new Promise(resolve => server.listen(0, "127.0.0.1", resolve));
    const origin = "http://127.0.0.1:" + server.address().port;
    let browser;
    const errors = [];
    async function request(account, method, params = {}) {
        const response = await fetch(origin + "/test-sdk", {
            method: "POST", headers: { Origin: origin, "Content-Type": "application/json" },
            body: JSON.stringify({ account, method, ...params })
        });
        assert.ok(response.ok);
        return response.json();
    }

    async function visit(page, query, label) {
        const start = Date.now();
        await page.goto(origin + "/" + query, { timeout: 90000 });
        await page.waitForFunction(() => document.getElementById("loading")?.hidden, null, { timeout: 90000 });
        await page.waitForTimeout(600);
        await page.screenshot({ path: path.join(logs, label + ".png") });
        console.log(label, "menu ready", Date.now() - start, "ms including screenshot delay");
    }

    async function device() {
        const context = await browser.newContext({ viewport: { width: 1280, height: 720 } });
        const page = await context.newPage();
        page.on("pageerror", error => { console.error(error.message); errors.push(error.message); });
        page.on("console", message => {
            if (message.type() === "error" || /Exception:|InvalidOperation|EntryPointNotFound/.test(message.text())) {
                console.error(message.text().slice(0, 400));
                errors.push(message.text().slice(0, 400));
            }
        });
        return page;
    }

    async function settled(account) {
        const limit = Date.now() + 20000;
        while (Date.now() < limit) {
            const orders = await request(account, "getPurchases");
            const { vikingSave } = await request(account, "getData");
            if (vikingSave && !orders.length) {
                const { files } = vikingSave;
                const info = JSON.parse(files.gameInfo);
                for (const key of ["achievements", "achievementsOpen", "rewards"]) {
                    assert.ok(Object.keys(JSON.parse(files[key])).length > 0, key);
                }
                return { files, info, pack: JSON.parse(info.pack || "{}") };
            }
            await new Promise(resolve => setTimeout(resolve, 300));
        }
        throw Error("Missing cloud profile or unconfirmed order for " + account);
    }

    try {
        browser = await chromium.launch({
            channel: "msedge", headless: true,
            args: ["--enable-unsafe-swiftshader", "--use-angle=swiftshader", "--enable-webgl"]
        });
        const a = await device();
        await visit(a, "", "local");
        assert.equal(await a.evaluate(() => window.VikingCloud.slot()), "");
        await visit(a, "?sdk=1&account=guest", "guest");
        assert.equal(await a.evaluate(() => window.VikingCloud.slot()), "");
        const user = "?sdk=1&account=alice&receipt=1";
        await visit(a, user, "first");
        const first = await settled("alice");
        assert.equal(first.pack.Gold, 500);
        assert.deepEqual(first.pack.PurchaseReceipts, ["test-replay"]);
        await visit(a, "?sdk=1&account=bob", "other");
        const other = await settled("bob");
        assert.equal(other.pack.Gold || 0, 0);
        assert.deepEqual(other.pack.PurchaseReceipts || [], []);
        await a.close();

        const b = await device();
        const order = await request("alice", "purchase", { id: "gems_10" });
        await visit(b, user, "second");
        const second = await settled("alice");
        assert.equal(second.pack.Gold, 500);
        assert.equal(second.pack.Journey.Gems, (first.pack.Journey.Gems || 0) + 10);
        assert.deepEqual(second.pack.PurchaseReceipts, ["test-replay", order.purchaseToken]);
        assert.equal(second.files.achievements, first.files.achievements);
        await visit(b, user, "replay");
        const replay = await settled("alice");
        assert.deepEqual(replay.pack.PurchaseReceipts, second.pack.PurchaseReceipts);
        assert.equal(replay.pack.Gold, second.pack.Gold);
        assert.equal(replay.pack.Journey.Gems, second.pack.Journey.Gems);
        // Simulate an offline branch in this disposable context only. A drag
        // or a backdrop click must never decide which balance survives.
        await b.evaluate(() => {
            const key = "viking.profile.1." + window.VikingCloud.slot();
            const state = JSON.parse(localStorage.getItem(key));
            const info = JSON.parse(state.current.files.gameInfo);
            const pack = JSON.parse(info.pack);
            pack.Gold -= 25;
            info.pack = JSON.stringify(pack);
            state.current.files.gameInfo = JSON.stringify(info);
            state.current.id = crypto.randomUUID();
            state.current.at = Date.now();
            state.current.parent = state.base = crypto.randomUUID();
            state.attempted = "";
            localStorage.setItem(key, JSON.stringify(state));
        });
        await b.setViewportSize({ width: 720, height: 360 });
        await b.goto(origin + "/?sdk=1&account=alice&sdkLang=en");
        const dialog = b.locator("#save-choice");
        await dialog.waitFor();
        if (fs.existsSync(path.join(target, "locales.js"))) {
            assert.equal(await b.locator("#save-title").textContent(), "Choose a save");
            assert.match(await b.locator("#save-device").textContent(), /On this device/);
            assert.match(await b.locator("#save-server").textContent(), /In the cloud/);
            assert.ok(await dialog.evaluate(el => el.scrollWidth <= el.clientWidth));
        }
        await b.screenshot({ path: path.join(logs, "conflict.png") });
        await b.locator("#save-device").hover();
        await b.mouse.down();
        await b.mouse.move(3, 5);
        await b.mouse.up();
        await b.mouse.click(3, 5);
        assert.ok(await dialog.isVisible());
        await b.locator("#save-server").click();
        await b.waitForFunction(() => document.getElementById("loading")?.hidden, null, { timeout: 90000 });
        const resolved = await settled("alice");
        assert.equal(resolved.pack.Gold, 500);
        assert.equal(resolved.pack.Journey.Gems, second.pack.Journey.Gems);
        assert.deepEqual(errors, []);
        console.log("WebGL passed: local, guest, alice, bob, fresh browser, two receipts, repeated delivery, conflict.");
    } finally {
        if (browser) await browser.close();
        server.close();
    }
}

run().catch(error => { console.error(error); process.exitCode = 1; });
