"use strict";
const assert = require("node:assert/strict");
const test = require("node:test");
const http = require("node:http");
const editor = require("./preview.cjs");
const match = require("./editor.js");

test("identical labels need a key or explicit choice, numeric fields alone cannot match", () => {
    const data = { a: { text: "Далее" }, b: { text: "Далее" }, c: { text: "{0}" } };
    assert.deepEqual(match(data, "b", "Далее").map(m => m.id), ["b"]);
    assert.equal(match(data, "", "<b>Далее</b>").length, 2);
    assert.deepEqual(match(data, "", "25"), []);
});

test("pick a template and preserve live values in the preview", () => {
    const data = { a: { text: "+{0} здоровья\n+{1} урона" } };
    const [row] = match(data, "", "+3 здоровья\n+1 урона");
    assert.equal(row.display("Урон +{1}, здоровье +{0}"), "Урон +1, здоровье +3");
    assert.deepEqual(match(data, "", "Здоровье 3"), []);
});

test("only the local editor page can call the workbook service", async t => {
    const server = http.createServer((req, res) => {
        if (!route(req.url, req, res)) res.writeHead(404).end();
    });
    await new Promise(resolve => server.listen(0, "127.0.0.1", resolve));
    t.after(() => server.close());
    const port = server.address().port;
    let calls = 0;
    const route = editor(port, "<head></head>document.head.appendChild(loader);", (bytes, done) => {
        calls++;
        done(200, JSON.parse(bytes.toString()));
    });
    const origin = "http://127.0.0.1:" + port;
    const headers = { origin, "Content-Type": "application/json", "X-Viking-Editor": "1" };
    const post = (extra, body = "{}") => fetch(origin + "/copy-editor", { method: "POST", headers: { ...headers, ...extra }, body });
    assert.match(await (await fetch(origin)).text(), /VikingCopy.ready/);
    assert.equal((await fetch(origin + "/copy-editor")).status, 403);
    assert.equal((await post({ origin: "http://localhost:88" })).status, 403);
    assert.equal((await post({ "X-Viking-Editor": "" })).status, 403);
    assert.equal((await post({}, "x".repeat(65537))).status, 413);
    assert.equal((await post({})).status, 200);
    assert.equal(calls, 1);
});
