'use strict';
// UI-06 and UI-07. Run with --check to reproduce the atlases in memory only.
// Dynamic text, icons, rank and ownership always come from Unity, never from the mock profiles.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {randomUUID, createHash} = require('node:crypto');
const sharp = require('sharp');
const {Resvg} = require('@resvg/resvg-js');
const kit = path.resolve(__dirname, '..');
const concepts = path.resolve(kit, '../../..');
const tree = path.join(concepts, 'TalentTree/Ash');
const resources = path.resolve(concepts, '../../Assets/Resources/Saga');
const checking = process.argv.includes('--check');
const read = file => fs.readFileSync(file, 'utf8').replaceAll('\r', '');
const data = (folder, filename) => JSON.parse(read(path.join(folder, filename)).replace(/^\uFEFF/, ''));
const background = {r: 0, g: 0, b: 0, alpha: 0};
const merge = (width, height, layers) => sharp({create: {width, height, channels: 4, background}})
    .composite(layers).png().toBuffer();

const sheets = new Map();
let queue = [];

async function sprite(key, source, scale = 1, border = [0, 0, 0, 0]) {
    const image = sharp(source).ensureAlpha();
    const meta = await image.metadata();
    const pixels = value => Math.max(1, Math.round(value * scale));
    const width = pixels(meta.width), height = pixels(meta.height);
    const input = await image.resize(width, height, {fit: 'fill'}).png().toBuffer();
    queue.push({name: key.replaceAll('/', '_'), input, width, height,
        border: border.map(value => Math.round(value * scale))});
}

// Split every intersecting free region, then discard regions contained in larger ones.
function split(free, x, y, w, h) {
    return free.flatMap(c => {
        if (x >= c.x + c.w || x + w <= c.x || y >= c.y + c.h || y + h <= c.y) return [c];
        const regions = [];
        if (x > c.x) regions.push({...c, w: x - c.x});
        if (x + w < c.x + c.w) regions.push({...c, x: x + w, w: c.x + c.w - x - w});
        if (y > c.y) regions.push({...c, h: y - c.y});
        if (y + h < c.y + c.h) regions.push({...c, y: y + h, h: c.y + c.h - y - h});
        return regions;
    }).filter((c, i, all) => !all.some((other, j) => i !== j &&
        c.x >= other.x && c.y >= other.y && c.x + c.w <= other.x + other.w &&
        c.y + c.h <= other.y + other.h && (c.w * c.h < other.w * other.h || i > j)));
}

function metadata(file, pieces, sheetHeight) {
    // Match the existing multiple-sprite importer. Borders come from the original LTRB values.
    const template = read(path.join(resources, 'BattleHud.png.meta'));
    const guid = fs.existsSync(file) ? read(file).match(/^guid: (\w+)/m)[1] : randomUUID().replaceAll('-', '');
    let table = '', entries = '', footer = '    nameFileIdTable:\n';
    pieces.sort((a, b) => a.name.localeCompare(b.name, 'en')).forEach((piece, i) => {
        const {name, width, height, left, top, border: [l, t, r, b]} = piece;
        const id = 21300000 + i * 2;
        table += '  - first:\n      213: ' + id + '\n    second: ' + name + '\n';
        entries += `    - serializedVersion: 2
      name: ${name}
      rect:
        serializedVersion: 2
        x: ${left}
        y: ${sheetHeight - top - height}
        width: ${width}
        height: ${height}
      alignment: 0
      pivot: {x: 0.5, y: 0.5}
      border: {x: ${l}, y: ${b}, z: ${r}, w: ${t}}
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: ${createHash('sha256').update(guid + name).digest('hex').slice(0, 32)}
      internalID: ${id}
      vertices: []
      edges: []
      weights: []
`;
        footer += '      ' + name + ': ' + id + '\n';
    });

    const header = template.slice(0, template.indexOf('  - first:')).replace(/^guid: \w+/m, 'guid: ' + guid);
    const settings = template.slice(template.indexOf('  externalObjects:'),
        template.indexOf('    - serializedVersion: 2\n      name:'))
        .replace('spritePixelsToUnits: 200', 'spritePixelsToUnits: 100')
        .replace('alphaIsTransparency: 1', 'alphaIsTransparency: 0');
    assert(header.includes('TextureImporter:') && settings.includes('spriteSheet:'));
    return header + table + settings + entries + footer;
}

async function pack(key, size) {
    let free = [{x: 0, y: 0, w: size, h: size}];
    const packed = [], remainder = [];
    queue.sort((a, b) => Math.max(b.width, b.height) - Math.max(a.width, a.height));
    for (const piece of queue) {
        const w = piece.width + 4, h = piece.height + 4;
        const waste = slot => Math.min(slot.w - w, slot.h - h);
        const slot = free.filter(c => c.w >= w && c.h >= h).sort((a, b) => waste(a) - waste(b))[0];
        if (!slot) {
            remainder.push(piece);
            continue;
        }
        free = split(free, slot.x, slot.y, w, h);
        packed.push({...piece, left: slot.x + 2, top: slot.y + 2});
    }
    queue = remainder;
    const height = Math.ceil(Math.max(...packed.map(p => p.top + p.height + 2)) / 4) * 4;
    const file = path.join(resources, key + '.png');
    const raw = await merge(size, height, packed.map(({input, left, top}) => ({input, left, top})));
    const bytes = await sharp(raw).png({palette: true, colours: 256, dither: 0, effort: 5}).toBuffer();
    sheets.set(file, {bytes, meta: metadata(file + '.meta', packed, height)});
    console.log(key, size + 'x' + height, packed.length, 'sprites', bytes.length, 'bytes');
}

async function group(key, ids, width, height) {
    const layers = await Promise.all(ids.map(async id => ({
        input: await sharp(path.join(tree, 'PNG', id.replace('!', '') + '.png'))
            .flop(id.startsWith('!')).resize(width, height, {fit: 'fill'}).png().toBuffer()
    })));
    await sprite(key, await merge(width, height, layers));
}

// Keep moving parts separate. Only flatten layers that share the same transform.
async function movingParts(layout) {
    async function paint(key, parts, [x, y, w, h], tone, scale) {
        const layers = await Promise.all(parts.map(async ({id, box: [left, top, width, height], mirror}) => ({
            input: await sharp(path.join(kit, 'PNG', id.replace('{tone}', tone) + '.png'))
                .flop(Boolean(mirror)).resize(width * 2, height * 2, {fit: 'fill'}).png().toBuffer(),
            left: (left - x) * 2, top: (top - y) * 2
        })));
        await sprite(key, await merge(w * 2, h * 2, layers), scale);
    }

    const {header, compact, medal} = layout.sprites;
    await paint('Header', header.parts.filter(p => p.id !== 'heading/axe'), [0, -10, 904, 155], '', .55);
    await sprite('heading/axe', path.join(kit, 'PNG/heading/axe.png'), .55);
    // The five rarity tones omit the Scout's jade path. Use every flag in the manifest.
    const tones = Object.keys(layout.blankPixels).filter(key => key.startsWith('Flag/')).map(key => key.slice(5));
    for (const tone of tones) {
        await paint('Compact/' + tone, [...compact.parts, {id: 'rule/summary', box: [27, 157, 433, 1]}],
            [0, 0, 487, 320], tone, .48);
        await paint('Medal/' + tone, medal.parts.filter(p => !p.id.includes('wing')), [44, 4, 212, 212], tone, .38);
        await paint('Wing/' + tone, medal.parts.filter(p => p.id.includes('wing') && !p.mirror),
            [0, 20, 94, 122], tone, .38);
    }

    // One UI mesh uses a 4×4 grid of effects, including the original 4 px gutters.
    const atlas = path.join(kit, 'Motion/Forge/Atlas.png');
    const bytes = await sharp(atlas).resize(512, 512).png({palette: true, colours: 256, dither: 0}).toBuffer();
    const file = path.join(resources, 'RewardFire.png');
    const rect = {name: 'RewardFire', width: 512, height: 512, left: 0, top: 0, border: [0, 0, 0, 0]};
    sheets.set(file, {bytes, meta: metadata(file + '.meta', [rect], 512)});
    console.log('RewardFire 512x512', bytes.length, 'bytes');
}

async function build() {
    await group('tree/wood', ['tree/halo', 'tree/trunk', 'tree/boughs', 'tree/roots', 'tree/leaves-left',
        '!tree/boughs', '!tree/roots', 'tree/leaves-right', 'tree/lights'], 1030, 550);
    await group('panel/background', ['panel/shadow', 'panel/backing', 'panel/hatch',
        'panel/outline', 'panel/keyline'], 478, 742);
    await group('field/background', ['field/surface', 'field/inset', 'field/edge'], 1038, 558);
    for (const [key, spec] of Object.entries(data(tree, 'Atlas.json').sprites)) {
        if (/^(tree|portraits|upgrades|talents)\//.test(key)) continue;
        if (/^(panel|field)\//.test(key) && !['panel/corner', 'field/veil'].includes(key)) continue;
        if (key.startsWith('links/')) {
            // The right side is mirrored in TreeBranches. Each Viking path has eight grouped abilities.
            const [, n, index] = key.match(/^links\/(\d+)\/(\d+)-/);
            if (n === '6' || (n === '8' ? ![1, 2, 5, 6].includes(+index) : index !== '01')) continue;
        }
        const scale = key === 'field/veil' ? .08 : key.startsWith('links/') ? .51 : .57;
        await sprite(key, path.join(tree, 'PNG', key + '.png'), scale, spec.borderLTRB || undefined);
    }
    await pack('AshTree', 2048);
    assert.equal(queue.length, 0, 'Tree atlas overflow');

    const layout = data(kit, 'Layout.json');
    await movingParts(layout);
    for (const key of Object.keys(layout.blankPixels)) {
        if (/^(Tall\/|Compact\/|Medal\/|Header$)/.test(key)) continue;
        const scale = key.startsWith('Flag') ? .47 : .55;
        await sprite(key, path.join(kit, 'Blanks', key + '.png'), scale);
    }
    for (const key of Object.keys(data(kit, 'Atlas.json').sprites)) {
        if (!/^(glyph|type|category|rays|halo|fold)\//.test(key) &&
            !['light/bloom', 'label/portrait', 'tier/path', 'tier/star', 'window/shade'].includes(key)) continue;
        const scale = key === 'window/shade' ? .06 :
            /^(rays|halo|fold)\//.test(key) ? .19 : .62;
        await sprite(key, path.join(kit, 'PNG', key + '.png'), scale);
    }
    const exported = new Set(queue.map(piece => piece.name));
    for (const key of Object.keys(layout.blankPixels).filter(name => name.startsWith('Tall/'))) {
        const tone = key.slice(5);
        for (const id of ['Flag', 'Compact', 'Medal', 'Wing', 'Ribbon', 'rays', 'halo', 'fold']) {
            assert(exported.has(id + '_' + tone), 'Missing card sprite ' + id + '/' + tone);
        }
        if (tone !== 'grey') assert(exported.has('Scope_' + tone), 'Missing path label ' + tone);
    }
    // Existing heart, quest and lesson effects. Render the old vector source without writing obsolete cards.
    const {loot} = require(path.join(concepts, 'Interface10/reward-plates.cjs'));
    const legacy = new Resvg(loot).render().asPng();
    for (const [key, left, top, width, height] of [
        ['Armor', 1232, 665, 222, 222], ['Spark', 978, 904, 165, 165], ['Halo', 1128, 1019, 292, 292]
    ]) {
        await sprite(key, await sharp(legacy).extract({left, top, width, height}).png().toBuffer());
    }
    const marks = queue.filter(piece => /^(glyph|category|type|tier)_/.test(piece.name));
    queue = queue.filter(piece => !marks.includes(piece));
    await pack('RewardStyles', 2048);
    queue.push(...marks);
    await pack('RewardMarks', 1024);
    assert.equal(queue.length, 0, 'Reward atlas overflow');
    for (const [file, {bytes, meta}] of sheets) {
        if (checking) {
            assert(fs.readFileSync(file).equals(bytes), file);
            assert(read(file + '.meta') === meta, file + '.meta');
        } else {
            fs.writeFileSync(file, bytes);
            fs.writeFileSync(file + '.meta', meta);
        }
    }
}

build().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
