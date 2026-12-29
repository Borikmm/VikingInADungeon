"use strict";

const fs = require("node:fs");
const path = require("node:path");
const { execFile } = require("node:child_process");

function workbook(input, done) {
    const windows = process.platform === "win32";
    const args = [...(windows ? ["-3"] : []), "-B", "-X", "utf8", path.join(__dirname, "workbook.py")];
    const child = execFile(windows ? "py" : "python3", args,
        { timeout: 15000, windowsHide: true, maxBuffer: 4 * 1024 * 1024 }, (err, output) => {
            if (err) return done(500, { error: "Не удалось открыть книги. Проверьте Python 3 и доступ к Excel." });
            try {
                const result = JSON.parse(output);
                done(result.error ? 409 : 200, result);
            } catch {
                done(500, { error: "Некорректный ответ редактора." });
            }
        });
    child.stdin.on("error", () => {}); // The callback above reports an unavailable Python process.
    child.stdin.end(input);
}

module.exports = function editor(port, html, run = workbook) {
    const client = fs.readFileSync(path.join(__dirname, "editor.js"), "utf8");
    const page = html.replace("</head>", '<script src="/copy-editor.js"></script></head>')
        .replace("document.head.appendChild(loader);", "window.VikingCopy.ready.finally(() => document.head.appendChild(loader));");
    if (!page.includes("VikingCopy.ready") || !page.includes('src="/copy-editor.js"')) {
        throw new Error("Проверьте шаблон локальной сборки.");
    }
    const host = "127.0.0.1:" + port;
    let writing = false;
    return (url, request, response) => {
        if (request.headers.host !== host) {
            response.writeHead(403).end();
            return true;
        }
        const headers = { "Cache-Control": "no-store", "Cross-Origin-Resource-Policy": "same-origin" };
        if (url === "/" || url === "/index.html" || url === "/copy-editor.js") {
            if (!["GET", "HEAD"].includes(request.method)) response.writeHead(405).end();
            else {
                const js = url.endsWith(".js");
                response.writeHead(200, { ...headers, "Content-Type": (js ? "text/javascript" : "text/html") + "; charset=utf-8",
                    "Content-Security-Policy": "frame-ancestors 'none'" }).end(js ? client : page);
            }
            return true;
        }
        if (url !== "/copy-editor") return false;
        function send(status, value) {
            response.writeHead(status, { ...headers, "Content-Type": "application/json; charset=utf-8" })
                .end(JSON.stringify(value));
        }
        if (request.method !== "POST" || request.headers.origin !== "http://" + host ||
            request.headers["content-type"] !== "application/json" || request.headers["x-viking-editor"] !== "1") {
            send(403, { error: "Только для локальной версии разработчика." });
            return true;
        }
        const chunks = [];
        let size = 0;
        request.on("data", chunk => {
            size += chunk.length;
            if (size <= 65536) chunks.push(chunk);
        });
        request.on("end", () => {
            if (size > 65536) return send(413, { error: "Запрос слишком длинный." });
            if (writing) return send(409, { error: "Книга занята, повторите через секунду." });
            writing = true;
            run(Buffer.concat(chunks), (status, value) => {
                writing = false;
                send(status, value);
            });
        });
        return true;
    };
};
