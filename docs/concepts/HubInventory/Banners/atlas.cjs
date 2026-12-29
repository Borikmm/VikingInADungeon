// Run with Node and @resvg/resvg-js, @xmldom/xmldom and pngjs on NODE_PATH.
// This export contains only reusable decoration. Unity draws all captions and current items.
const fs = require('node:fs');
const path = require('node:path');
const { Resvg } = require('@resvg/resvg-js');
const { DOMParser, XMLSerializer } = require('@xmldom/xmldom');
const { PNG } = require('pngjs');
// Power-of-two dimensions keep mipmapped WebGL imports block-compressed.
const atlas = new PNG({width: 2048, height: 2048});
const entries = [];
const read = name => fs.readFileSync(path.join(__dirname, name), 'utf8');
const range = (first, last) => Array.from({length: last - first + 1}, (_, i) => first + i);
const elements = node => Array.from(node.childNodes).filter(item => item.nodeType === 1);

function put(name, svg, scale) {
    const png = PNG.sync.read(new Resvg(svg, {fitTo:{mode:'zoom', value:scale}}).render().asPng());
    entries.push({name, png, w:png.width, h:png.height});
}

function layer(name, layer, indexes, viewBox, zoom = 1.2, omit) {
    const xml = new DOMParser().parseFromString(read('Layers/' + layer + '.svg'), 'image/svg+xml');
    const root = xml.documentElement;
    const children = elements(root);
    for (const i of elements(root).keys()) {
        if (i !== 0 && !indexes.includes(i)) root.removeChild(children[i]);
    }
    if (omit) {
        const node = elements(children[omit[0]])[omit[1]];
        node.parentNode.removeChild(node);
    }
    for (const text of Array.from(root.getElementsByTagName('text'))) text.parentNode.removeChild(text);
    root.setAttribute('viewBox', viewBox.join(' '));
    root.setAttribute('width', viewBox[2]);
    root.setAttribute('height', viewBox[3]);
    put(name, new XMLSerializer().serializeToString(xml), zoom);
}

layer('Gold', 'header', [1,2,3,4,10], [20,17,217,80]);
layer('Gems', 'header', [11,12,13,14,20], [244,17,217,80]);
layer('Banner', 'header', [21], [524,4,552,102], 1.5, [21,7]);
const header = new DOMParser().parseFromString(read('Layers/header.svg'), 'image/svg+xml').documentElement;
const title = elements(header)[21];
for (const [i, child] of elements(title).entries()) if (i !== 7) title.removeChild(child);
put('Pen', '<svg xmlns="http://www.w3.org/2000/svg" width="36" height="36" viewBox="889 37 36 36">' +
    new XMLSerializer().serializeToString(elements(header)[0]) + new XMLSerializer().serializeToString(title) + '</svg>', 2);
layer('Menu', 'header', [23], [1344,16,232,82]);
layer('Notice', 'header', range(24,29), [408,109,784,56]);
for (const [i, name] of ['Forge', 'Armor', 'Supplies', 'Temple', 'Gate'].entries()) {
    const x = [294,1301,395,798,1200][i], y = i < 2 ? 455 : 674, w = [258,258,229,324,228][i];
    layer(name, 'signs', [i + 1], [x - w / 2, y - 30, w, 62]);
}
layer('Skin', 'frames', range(1,10), [19,710,440,178]);
layer('Weapon', 'frames', range(23,32), [467,710,440,178]);
layer('Bag', 'frames', range(43,48), [916,710,390,178]);
layer('Slots', 'frames', range(67,72), [1308,710,274,178]);
layer('Socket', 'frames', range(49,53), [949,761,98,104], 1.5);
for (const [name, file] of Object.entries({Plus:'currency-plus', Help:'help', Diamond:'durability', Empty:'slot'})) {
    put(name, read('SVG/' + file + '.svg'), name === 'Empty' ? 1.5 : 2);
}
const bag = fs.readFileSync(path.join(__dirname, 'Icons/backpack.png')).toString('base64');
put('Pack', '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="152" height="152">' +
    '<image xlink:href="data:image/png;base64,' + bag + '" width="152" height="152"/></svg>', 1);
// Match LessonBook's 1594 × 979 panel at the reference resolution.
layer('Guide', 'guide', [...range(2,6),8,9,11,12], [136,42,1328,816], 1.2);
layer('Shield', 'guide', [7], [511,73,100,104], 1.2);
layer('Selected', 'guide', [15,16,17,18,20], [206,187,230,84]);
layer('Tab', 'guide', range(21,24), [444,187,230,84]);
layer('Row', 'guide', [45,46,47,48,49,53], [207,286,576,104]);
layer('Back', 'guide', range(119,123), [642,734,316,90]);

// Pack with transparent gutters between sprites, aligned to 4 × 4 compression blocks.
const align = size => Math.ceil((size + 12) / 4) * 4;
const skyline = Array(atlas.width).fill(0);
for (const item of entries.slice().sort((a,b) => b.h - a.h)) {
    const w = align(item.w), h = align(item.h);
    let floor = Infinity, start;
    for (let x = 0; x + w <= atlas.width; x += 4) {
        const y = Math.max(...skyline.slice(x, x + w));
        if (y < floor) { start = x; floor = y; }
    }
    if (floor + h > atlas.height) throw new Error('Out of space at ' + item.name);
    skyline.fill(floor + h, start, start + w);
    item.x = start + 6;
    item.y = floor + 6;
    PNG.bitblt(item.png, atlas, 0, 0, item.w, item.h, item.x, item.y);
}
fs.writeFileSync(path.join(__dirname, '../../../../Assets/Resources/Saga/Banners.png'), PNG.sync.write(atlas));
for (const {name, x, y, w, h} of entries) {
    console.log('        new(' + [x, atlas.height-y-h, w, h].join(', ') + '), // ' + name);
}
