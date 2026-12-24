// Serve just this design study and its shared game art on the loopback interface.
const { createServer } = require('node:http');
const { readFile } = require('node:fs/promises');
const { extname, resolve } = require('node:path');
const types = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8',
    '.css': 'text/css; charset=utf-8', '.png': 'image/png', '.ttf': 'font/ttf' };
const files = new Map(['index.html', 'preview.js', 'style.css', 'common.js', 'paths.js', 'field.js', 'relics.js'].map(file => ['/' + file, resolve(__dirname, file)]));
for (const name of ['Symbols', 'HubGoods', 'Cast', 'Tank', 'Brute', 'Dungeon', 'Insignia', 'Paths']) {
    const file = '/Assets/Resources/Saga/' + name + '.png';
    files.set(file, resolve(__dirname, '../..' + file));
}
const font = '/Assets/Resources/Fonts/Ponomr/Ponomar-Regular.ttf';
files.set(font, resolve(__dirname, '../..' + font));
const port = Number(process.argv[2] || 8174);
createServer(async (req, res) => {
    const url = req.url.split('?')[0];
    const path = files.get(url === '/' ? '/index.html' : url);
    if (!path || !['HEAD', 'GET'].includes(req.method)) return res.writeHead(404).end();
    try {
        const data = await readFile(path);
        res.writeHead(200, { 'Content-Type': types[extname(path)], 'Content-Length': data.length,
            'Cache-Control': 'no-cache' });
        res.end(req.method === 'HEAD' ? undefined : data);
    } catch {
        res.writeHead(404).end();
    }
}).listen(port, '127.0.0.1', () => console.log('http://127.0.0.1:' + port + '/'));
