// Run against an unpacked release with Playwright, Edge and the local test SDK.
const assert = require("node:assert/strict");
const { chromium } = require("playwright");
const path = require("node:path");
const fs = require("node:fs");
const createPreview = require("./preview.cjs");

async function run() {
    const target = path.resolve(process.argv[2] || "Builds/Candidate38");
    const logs = path.resolve(process.argv[3] || "Logs/yg38/languages");
    fs.mkdirSync(logs, { recursive: true });
    const server = createPreview(target, true);
    await new Promise(resolve => server.listen(0, "127.0.0.1", resolve));
    const origin = "http://127.0.0.1:" + server.address().port;
    let browser, page;
    const errors = [];
    const shot = name => page.screenshot({ path: path.join(logs, name + ".png") });
    async function menu(language) {
        await page.waitForFunction(() => document.getElementById("loading")?.hidden, null, { timeout: 90000 });
        assert.equal(await page.locator("html").getAttribute("lang"), language);
        await page.waitForTimeout(900);
        await shot("menu-" + language);
    }
    // Express Unity buttons and tutorial tiles in the same 1280x720 canvas coordinates at both sizes.
    async function tap(x, y, delay = 0) {
        const rect = await page.locator("#unity-canvas").boundingBox();
        await page.mouse.click(rect.x + rect.width * x / 1280, rect.y + rect.height * y / 720, { delay: 120 });
        if (delay) await page.waitForTimeout(delay);
    }
    try {
        browser = await chromium.launch({
            channel: "msedge", headless: true,
            args: ["--enable-unsafe-swiftshader", "--use-angle=swiftshader", "--enable-webgl"]
        });
        page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
        page.on("pageerror", e => errors.push(e.message));
        page.on("console", m => {
            if (m.type() === "error" || /Exception:|was not found in the .*font|EntryPointNotFound/.test(m.text()))
                errors.push(m.text().slice(0, 300));
        });
        await page.goto(origin + "/?sdk=1&account=english&sdkLang=en", { timeout: 90000 });
        await menu("en");
        const profile = await page.evaluate(() => window.VikingCloud.slot());
        assert.ok(profile);
        await tap(640, 381);
        const tutorial = page.locator("#save-state[data-tutorial]");
        await tutorial.waitFor({ state: "attached" });
        await page.waitForTimeout(1700);
        await tap(640, 660, 850);
        await tap(640, 660, 1200);
        for (const y of [500, 435, 362]) await tap(640, y, 1250);
        await tap(640, 285, 600);
        await page.locator("#save-state.saved[data-tutorial]").waitFor({ state: "visible", timeout: 5000 });
        const notice = await tutorial.boundingBox();
        assert.ok(notice && notice.x + notice.width < 330, "cloud status overlaps the tutorial dialogue");
        assert.match(await tutorial.textContent(), /Saved to cloud/);
        await shot("axe-en");
        await tap(1153, 50);
        await tutorial.waitFor({ state: "detached" });
        await page.waitForTimeout(3000);
        await page.setViewportSize({ width: 844, height: 390 });
        await page.waitForTimeout(1000);
        await shot("floor-en");
        await tap(1195, 37, 900);
        await tap(640, 535, 3300);
        await Promise.all([page.waitForNavigation({ timeout: 30000 }), tap(115, 55)]);
        await menu("ru");
        assert.equal(await page.evaluate(() => window.VikingCloud.slot()), profile);
        await tap(640, 381, 4000);
        assert.equal(await tutorial.count(), 0, "switching language restarted the tutorial");
        await shot("floor-ru");
        assert.deepEqual(errors, []);
        console.log("WebGL passed: English SDK, cloud notice, small viewport, language switch and same profile.");
    } catch (error) {
        if (page) await shot("failure").catch(() => {});
        throw error;
    } finally {
        if (browser) await browser.close();
        server.close();
    }
}

run().catch(error => { console.error(error); process.exitCode = 1; });
