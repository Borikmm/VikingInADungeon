// Serve only packaged WebGL files from the selected release directory.
const fs = require("node:fs");
const http = require("node:http");
const path = require("node:path");
const { randomUUID } = require("node:crypto");
const profileLimit = 200 * 1024;

// One process hosts all test accounts. No credentials, profiles or orders are written to disk.
async function testSdk(request, response, accounts) {
    const { host, origin } = request.headers;
    const port = request.socket.localPort;
    if (![`127.0.0.1:${port}`, `localhost:${port}`].includes(host) || origin !== `http://${host}` ||
        request.headers["content-type"]?.split(";")[0] !== "application/json") {
        return response.writeHead(403).end();
    }

    function reply(value) {
        response.writeHead(200, { "Content-Type": "application/json", "Cache-Control": "no-store" });
        response.end(JSON.stringify(value));
    }

    try {
        const chunks = [];
        let size = 0;
        for await (const chunk of request) {
            size += chunk.length;
            // Allow space for the request envelope in addition to the SDK's profile limit.
            if (size > profileLimit + 1024) return response.writeHead(413).end();
            chunks.push(chunk);
        }
        const { account, method, data, keys, id, token, replay } = JSON.parse(Buffer.concat(chunks).toString());
        if (typeof account !== "string" || !/^[a-zA-Z0-9_-]{1,64}$/.test(account) || account === "guest") {
            return response.writeHead(400).end();
        }
        if (!accounts.has(account)) accounts.set(account, { data: {}, pending: new Map() });
        const player = accounts.get(account);
        switch (method) {
            case "getData":
                if (keys === undefined) return reply(player.data);
                if (!Array.isArray(keys) || keys.some(k => typeof k !== "string")) break;
                return reply(Object.fromEntries(keys.filter(k => Object.hasOwn(player.data, k))
                    .map(k => [k, player.data[k]])));
            case "setData": {
                if (!data || typeof data !== "object" || Array.isArray(data)) break;
                const next = { ...player.data, ...data };
                if (Buffer.byteLength(JSON.stringify(next)) > profileLimit) return response.writeHead(413).end();
                player.data = next;
                return reply(null);
            }
            case "getPurchases":
                // Explicitly replay the same receipt once per page load, even if already consumed.
                if (replay === true) {
                    player.pending.set("test-replay", { productID: "gold_500", purchaseToken: "test-replay" });
                }
                return reply([...player.pending.values()]);
            case "purchase": {
                if (!["gold_200", "gold_500", "gems_10", "gems_25"].includes(id)) break;
                const order = { productID: id, purchaseToken: "test-" + randomUUID() };
                player.pending.set(order.purchaseToken, order);
                return reply(order);
            }
            case "consumePurchase":
                if (!player.pending.delete(token)) return response.writeHead(404).end();
                return reply(null);
        }
    } catch { /* Invalid request or interrupted upload. */ }
    response.writeHead(400).end();
}

function createPreview(root, mock = false) {
    const html = fs.readFileSync(path.join(root, "index.html"), "utf8");
    const payload = html.match(/Build\/[A-Za-z0-9_.-]+/g) || [];
    const files = new Set(["index.html", "platform.js", ...payload]);
    if (html.includes("cloud.js")) files.add("cloud.js");
    if (html.includes("locales.js")) files.add("locales.js");
    const accounts = new Map();
    return http.createServer((request, response) => {
        const url = request.url.split("?")[0];
        if (mock && url === "/test-sdk" && request.method === "POST") return testSdk(request, response, accounts);
        const name = url === "/" ? "index.html" : url.slice(1);
        const stub = mock && name === "sdk.js";
        if ((!files.has(name) && !stub) || !["GET", "HEAD"].includes(request.method)) {
            response.writeHead(404).end();
            return;
        }
        serve(request, response, root, name, stub);
    });
}

function serve(request, response, root, name, stub) {
    const type = name.endsWith(".html") ? "text/html; charset=utf-8"
        : /\.js(\.unityweb)?$/.test(name) ? "text/javascript; charset=utf-8"
        : /\.wasm(\.unityweb)?$/.test(name) ? "application/wasm"
        : "application/octet-stream";
    const filename = stub ? path.join(__dirname, "test-sdk.js") : path.join(root, name);
    fs.stat(filename, (error, info) => {
        if (error || !info.isFile()) {
            response.writeHead(404).end();
            return;
        }
        response.setHeader("Content-Type", type);
        response.setHeader("Content-Length", info.size);
        response.setHeader("Cache-Control", "no-store");
        if (name.endsWith(".unityweb")) {
            response.setHeader("Content-Encoding", "gzip");
        }
        if (request.method === "HEAD") {
            response.end();
            return;
        }
        const stream = fs.createReadStream(filename);
        stream.on("error", () => response.destroy());
        stream.pipe(response);
    });
}

if (require.main === module) {
    const flags = process.argv.slice(3);
    const folders = { "--candidate": "Candidate36", "--cloud": "Candidate37", "--localized": "Candidate38" };
    const targets = flags.filter(flag => flag !== "--test-sdk");
    if (targets.length > 1 || targets.some(flag => !Object.hasOwn(folders, flag))) {
        throw new Error("Usage: node Tests/WebGL/preview.cjs PORT [--candidate | --cloud | --localized] [--test-sdk]");
    }
    const folder = folders[targets[0]] || "Yandex";
    const root = path.resolve(__dirname, "../../Builds", folder);
    const server = createPreview(root, flags.includes("--test-sdk"));
    server.listen(Number(process.argv[2] || 8147), "127.0.0.1", () => {
        console.log(`http://127.0.0.1:${server.address().port}/`);
    });
}

module.exports = createPreview;
