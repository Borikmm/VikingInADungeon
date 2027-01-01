const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const vm = require("node:vm");
const scripts = ["locales.js", "cloud.js", "platform.js"].map(file =>
    fs.readFileSync(path.resolve(__dirname, "../../Assets/WebGLTemplates/Yandex", file), "utf8"));

const game = (gold, tokens = [], floor = 37) => JSON.stringify({
    newGame: false, "almanac.boss": true, "guide.throw": true,
    pack: JSON.stringify({ Gold: gold, PurchaseReceipts: tokens, HubName: "Ледяная гавань",
        Journey: { Passage: { Floor: floor }, Checkpoint: JSON.stringify({ Floor: floor, Enemy: [1, 4] }), Gems: 12 } })
});
const files = (gold, tokens) => ({ gameInfo: game(gold, tokens), achievements: '{"A":1}',
    achievementsOpen: '{"A":true}', rewards: '{"T":true}' });
const snapshot = (gold, tokens) => ({ schema: 1, id: crypto.randomUUID(), parent: "", at: Date.now(), files: files(gold, tokens) });
const goldOf = record => JSON.parse(JSON.parse(record.gameInfo).pack).Gold;
function storage() {
    const data = new Map();
    return { getItem: k => data.get(k) || null, setItem: (k, v) => data.set(k, v), removeItem: k => data.delete(k) };
}
function server(start) {
    return {
        saved: start, writes: [], reads: 0, name: "alice",
        getUniqueID() { return this.name; },
        isAuthorized() { return this.name !== "guest"; },
        async getData(keys) {
            assert.deepEqual([...keys], ["vikingSave"]);
            this.reads++;
            if (this.failRead) throw Error("offline");
            return this.saved ? { vikingSave: structuredClone(this.saved) } : {};
        },
        async setData(data, immediate) {
            assert.equal(immediate, true);
            if (this.failWrite) throw Error("offline");
            if (this.wait) await this.wait;
            this.saved = structuredClone(data.vikingSave);
            this.writes.push(this.saved);
            if (this.lostReply) throw Error("lost reply");
        }
    };
}
async function boot(player, { local = {}, guest = {}, device = storage(), session = storage(), selection = "server",
    language = "ru" } = {}) {
    const controls = {}, events = {}, timers = new Map();
    const on = (name, fn) => { events[name] = fn; };
    const window = { localStorage: device, sessionStorage: session, addEventListener: on };
    const document = { documentElement: {}, addEventListener: on, getElementById(key) {
        return controls[key] ??= { style: {}, setAttribute() {}, classList: { contains() { return false; } }, showModal() {
            controls.requested = true;
            controls["save-" + selection].onclick();
        }, close() {} };
    }};
    const context = vm.createContext({ window, document, TextEncoder, crypto, queueMicrotask, URLSearchParams,
        location: { hostname: "localhost", search: "?lang=" + language },
        setTimeout(fn, ms) { timers.set(fn, ms); return fn; }, clearTimeout(fn) { timers.delete(fn); } });
    for (const script of scripts) vm.runInContext(script, context);
    const cloud = window.VikingCloud;
    await cloud.open({ getPlayer: async () => player });
    const text = cloud.restore(JSON.stringify({ local, guest }));
    await Promise.resolve();
    return { cloud, selected: text ? JSON.parse(text) : local, controls, events, timers };
}

test("existing account replaces all four files, fresh account imports a guest only once per device", async () => {
    const guest = files(40), device = storage(), account = server(snapshot(700));
    const a = await boot(account, { guest, device });
    assert.deepEqual(a.selected, account.saved.files);
    const next = server();
    next.name = "bob";
    const b = await boot(next, { guest, device });
    assert.notEqual(a.cloud.slot(), b.cloud.slot());
    assert.deepEqual(b.selected, guest);
    assert.ok(await b.cloud.flush());
    assert.deepEqual(next.saved.files, guest);
    next.name = "carl";
    next.saved = null;
    const c = await boot(next, { guest, device });
    assert.deepEqual(c.selected, {});
    assert.equal(await c.cloud.flush(), false);
    assert.equal(goldOf(account.saved.files), 700);
});

test("guest and failed first read never overwrite remote data or consume a receipt", async () => {
    for (const guest of [true, false]) {
        const player = server(snapshot(100));
        if (guest) player.name = "guest";
        else player.failRead = true;
        const { cloud } = await boot(player, { guest: files(77) });
        assert.equal(cloud.slot(), "");
        cloud.changed("gameInfo", game(600, ["paid"]));
        assert.equal(await cloud.flush("paid"), false);
        assert.equal(cloud.canPay(), false);
        assert.equal(player.writes.length, 0);
    }
});

test("new profile waits for all files and groups quest, checkpoint and wallet in one revision", async () => {
    const player = server();
    const { cloud } = await boot(player);
    for (const [key, value] of Object.entries(files(10))) cloud.changed(key, value);
    cloud.changed("gameInfo", game(500, ["paid"]));
    assert.equal(await cloud.flush("other"), false);
    assert.ok(await cloud.flush("paid"));
    assert.deepEqual(player.saved.files, files(500, ["paid"]));
    assert.equal(player.writes.length, 1);
    const b = await boot(player);
    b.cloud.changed("gameInfo", game(300, ["paid"], 38));
    await b.cloud.flush();
    const a = await boot(player, { local: files(500, ["paid"]) });
    assert.equal(a.selected.gameInfo, game(300, ["paid"], 38));
    assert.ok(await a.cloud.flush("paid"));
    assert.equal(player.writes.length, 2);
});

test("lost response never acknowledges early and reload recognizes an already applied order", async () => {
    const device = storage(), player = server(snapshot(0));
    const run = await boot(player, { device });
    player.lostReply = true;
    run.cloud.changed("gameInfo", game(500, ["paid"]));
    assert.equal(await run.cloud.flush("paid"), false);
    assert.equal(run.cloud.canPay(), false);
    player.lostReply = false;
    const retry = await boot(player, { device });
    assert.equal(retry.controls.requested, undefined);
    assert.ok(await retry.cloud.flush("paid"));
    assert.equal(goldOf(player.saved.files), 500);
    assert.equal(player.writes.length, 1);
});

test("offline reload keeps a pending turn, including when localStorage is full", async () => {
    for (const full of [false, true]) {
        const device = storage(), session = storage(), player = server(snapshot(10));
        const first = await boot(player, { device, session });
        if (full) device.setItem = () => { throw Error("quota"); };
        player.failWrite = true;
        first.cloud.changed("gameInfo", game(500, ["paid"]));
        assert.equal(await first.cloud.flush("paid"), false);
        player.failRead = true;
        const second = await boot(player, { device, session });
        assert.equal(goldOf(second.selected), 500);
        player.failRead = player.failWrite = false;
        assert.ok(await second.cloud.flush());
        assert.equal(goldOf(player.saved.files), 500);
    }
});

test("a stale tab or account switch blocks both checkout and acknowledgment without any edits", async () => {
    for (const swap of [false, true]) {
        const player = server(snapshot(500, ["paid"]));
        const { cloud, controls } = await boot(player);
        if (swap) player.name = "bob";
        else player.saved = snapshot(250, ["paid"]);
        assert.equal(await cloud.flush(null, true), false);
        assert.equal(await cloud.flush("paid"), false);
        assert.equal(controls["unity-canvas"].style.pointerEvents, "none");
        assert.equal(player.writes.length, 0);
    }
});

test("overlapping tabs see each other's pending edits before the server is updated", async () => {
    const player = server(snapshot(10)), device = storage();
    const a = await boot(player, { device });
    const b = await boot(player, { device });
    a.cloud.changed("gameInfo", game(9));
    await Promise.resolve();
    b.cloud.changed("gameInfo", game(8));
    assert.equal(await b.cloud.flush(), false);
    assert.ok(await a.cloud.flush());
    assert.equal(goldOf(player.saved.files), 9);
});

test("two divergent turns require selection and a newer cloud purchase cannot be discarded", async () => {
    for (const paid of [false, true]) {
        const device = storage(), player = server(snapshot(0));
        const run = await boot(player, { device });
        run.cloud.changed("gameInfo", game(200));
        player.saved = snapshot(600, paid ? ["paid"] : []);
        assert.equal(await run.cloud.flush(), false);
        const next = await boot(player, { device, language: paid ? "en" : "ru", selection: paid ? "server" : "device" });
        assert.equal(next.controls.requested, true);
        assert.match(next.controls["save-device"].textContent, paid ? /On this device\n.+\nFloor 37 · Gold 200 · Gems 12/ :
            /На устройстве\n.+\nЭтаж 37 · Золото 200 · Самоцветы 12/);
        assert.match(next.controls["save-server"].textContent, paid ? /In the cloud\n.+\nFloor 37 · Gold 600 · Gems 12/ :
            /В облаке\n.+\nЭтаж 37 · Золото 600 · Самоцветы 12/);
        assert.match(next.controls["save-explanation"].textContent, paid ? /new purchase/ : /продолжить/);
        assert.equal(next.controls["save-device"].disabled, paid);
        assert.equal(goldOf(next.selected), paid ? 600 : 200);
        assert.ok(await next.cloud.flush());
        assert.equal(goldOf(player.saved.files), paid ? 600 : 200);
    }
});

test("a delayed upload cannot clear a newer turn queued during the request", async () => {
    const player = server(snapshot(0)), { cloud } = await boot(player);
    let release;
    player.wait = new Promise(resolve => { release = resolve; });
    cloud.changed("gameInfo", game(50));
    const first = cloud.flush();
    await new Promise(resolve => setImmediate(resolve));
    cloud.changed("gameInfo", game(90));
    const second = cloud.flush();
    release();
    await Promise.all([first, second]);
    assert.deepEqual(player.writes.map(row => goldOf(row.files)), [50, 90]);
    assert.equal(player.writes[1].parent, player.writes[0].id);
});

test("corrupt, incomplete or newer cloud data never becomes a blank upload", async () => {
    for (const snapshotChange of [s => s.schema++, s => delete s.files.rewards, s => s.files.gameInfo = "{"]) {
        const player = server(snapshot(500));
        snapshotChange(player.saved);
        const { cloud } = await boot(player);
        assert.equal(cloud.slot(), "");
        assert.equal(await cloud.flush(), false);
        assert.equal(player.writes.length, 0);
    }
});

test("the byte limit counts UTF-8 bytes and prevents upload or consumption", async () => {
    const player = server(snapshot(0)), { cloud } = await boot(player);
    cloud.changed("gameInfo", game(9, ["я".repeat(100000)]));
    assert.equal(await cloud.flush(), false);
    assert.equal(player.writes.length, 0);
});
