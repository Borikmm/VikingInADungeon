// This local preview serves only the concept and the specific art it references.
const http = require("node:http");
const fs = require("node:fs");
const path = require("node:path");

const port = Number(process.argv[2] || 8162);
const assets = path.resolve(__dirname, "../../../Assets/Resources");
const files = new Map([
    ["/", "index.html"], ["/index.html", "index.html"],
    ["/styles.css", "styles.css"], ["/preview.js", "preview.js"],
    ["/Assets/Resources/Fonts/Ponomr/Ponomar-Regular.ttf", path.join(assets, "Fonts/Ponomr/Ponomar-Regular.ttf")]
]);
for (const name of ["Objects", "Cast", "Paths", "Dungeon", "Landscape"]) {
    files.set("/Assets/Resources/Saga/" + name + ".png", path.join(assets, "Saga", name + ".png"));
}

const types = { ".html": "text/html; charset=utf-8", ".css": "text/css", ".js": "text/javascript", ".ttf": "font/ttf", ".png": "image/png" };
http.createServer((request, response) => {
    const file = files.get(request.url.split("?")[0]);
    if (!file || !["GET", "HEAD"].includes(request.method)) {
        response.writeHead(404).end();
        return;
    }
    const filename = path.resolve(__dirname, file);
    fs.stat(filename, (error, info) => {
        if (error || !info.isFile()) {
            response.writeHead(404).end();
            return;
        }
        response.writeHead(200, {
            "Content-Type": types[path.extname(filename)], "Content-Length": info.size,
            "Cache-Control": "no-store", "X-Content-Type-Options": "nosniff"
        });
        if (request.method === "HEAD") return response.end();
        fs.createReadStream(filename).pipe(response);
    });
}).listen(port, "127.0.0.1", () => console.log("http://127.0.0.1:" + port + "/"));
