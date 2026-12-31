// Serve only packaged WebGL files from the selected release directory.
const fs = require("node:fs");
const http = require("node:http");
const path = require("node:path");

const flags = process.argv.slice(3);
if (flags.some(flag => !["--candidate", "--test-sdk"].includes(flag))) {
    throw new Error("Usage: node Tests/WebGL/preview.cjs PORT [--candidate] [--test-sdk]");
}
const root = path.resolve(__dirname, "../../Builds", flags.includes("--candidate") ? "Candidate36" : "Yandex");
const html = fs.readFileSync(path.join(root, "index.html"), "utf8");
const files = new Set(["index.html", "platform.js", ...html.match(/Build\/[A-Za-z0-9_.-]+/g)]);
const port = Number(process.argv[2] || 8147);
const mock = flags.includes("--test-sdk");

http.createServer((request, response) => {
    const url = request.url.split("?")[0];
    const name = url === "/" ? "index.html" : url.slice(1);
    const stub = mock && name === "sdk.js";
    if ((!files.has(name) && !stub) || !["GET", "HEAD"].includes(request.method)) {
        response.writeHead(404).end();
        return;
    }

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
}).listen(port, "127.0.0.1", () => console.log(`http://127.0.0.1:${port}/`));
