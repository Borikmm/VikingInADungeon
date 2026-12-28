// Локальная выдача справочника и только тех ресурсов игры, которые он использует.
const { createServer } = require('node:http');
const { readFile } = require('node:fs/promises');
const { resolve, extname } = require('node:path');
const types = { '.js': 'text/javascript; charset=utf-8', '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8', '.png': 'image/png', '.ttf': 'font/ttf' };
const files = new Map(['index.html', 'tree.js', 'style.css', 'talents.js'].map(file => ['/' + file, resolve(__dirname, file)]));
for (const name of ['Saga/CommonTalent.png', 'Saga/Talents.png', 'Saga/TraineesPortraits.png',
    'Saga/Dungeon.png', 'Fonts/Ponomr/Ponomar-Regular.ttf', 'Fonts/Nunito-900.ttf']) {
  const request = '/Assets/Resources/' + name;
  files.set(request, resolve(__dirname, '../..' + request));
}
function server() {
  return createServer(async (req, res) => {
    const url = req.url.split('?')[0];
    const path = files.get(url === '/' ? '/index.html' : url);
    if (!path || !['HEAD', 'GET'].includes(req.method)) return res.writeHead(404).end();
    try {
      const data = await readFile(path);
      res.writeHead(200, { 'Content-Type': types[extname(path)], 'Content-Length': data.length,
        'Cache-Control': 'no-cache', 'X-Content-Type-Options': 'nosniff' });
      res.end(req.method === 'HEAD' ? undefined : data);
    } catch {
      res.writeHead(404).end();
    }
  });
}
if (require.main === module) {
  const app = server();
  app.listen(Number(process.argv[2] ?? 8184), '127.0.0.1', () => {
    console.log('http://127.0.0.1:' + app.address().port + '/');
  });
}
module.exports = server;
