'use strict';

const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const read = file => fs.readFileSync(path.join(__dirname, file), 'utf8');
const study = vm.createContext({});
for (const file of ['relics.js', 'common.js', 'paths.js', 'field.js']) {
  vm.runInContext(read(file), study, { filename: file });
}
const { common, paths, field, relics } = vm.runInContext('({common, paths, field, relics})', study);
// Only read the artwork dictionary. The browser entry point needs a real DOM.
const atlasSource = read('preview.js').match(/const atlas\s*=\s*(\{[\s\S]*?\});/)[1];
const atlas = vm.runInContext(`(${atlasSource})`, study);
const art = new Set([...Object.keys(relics), ...Object.keys(atlas)]);

// Each string lists remaining HP of the hero, then surviving enemies in scene order.
// The columns mean neither talent, second only, first only, both. Field choices use
// the first and second action instead. Missing enemies must be removed from play.
const outcomes = {
  line:       ['5/2', '5/1', '5/2', '5'],
  supply:     ['4/1', '4/1', '5/1', '5'],
  tumble:     ['5/4', '5/4', '3/1/2', '3/1'],
  ambush:     ['4/2', '4/2', '4', '5'],
  guardian:   [['7/2', '7/1', '7/1', '7'], ['6/4', '6/4', '7/6', '7/4']],
  berserker:  [['6/1', '6/1', '7/1', '8'], ['7/1', '7/1', '8', '8']],
  thrower:    [['3/3', '3/3', '5/3', '5/3'], ['5/2/1', '5/1/1', '5/1', '5']],
  sniper:     [['5', '5', '5', '5'], ['3/6', '4/6', '4/6', '5/6']],
  scout:      [['4/1', '4', '5/1', '5'], ['5/1', '5', '5/1', '5']],
  barrel:     ['4', '5'],
  ice:        ['5', '2'],
  horn:       ['6', '4'],
  chandelier: ['3', '4']
};
const pages = [...common, ...paths, ...field];
const combinations = [[false, false], [false, true], [true, false], [true, true]];

function checkCell([x, y]) {
  assert.ok(Number.isInteger(x) && x >= 0 && x <= 4, `column ${x}`);
  assert.ok(Number.isInteger(y) && y >= -1 && y <= 1, `row ${y}`);
}

function checkFrame(frame, index, frames) {
  const { units, action, focus, danger = [], ice, line, stat } = frame;
  assert.ok(line && stat);
  assert.equal(Boolean(action), index < frames.length - 1);
  assert.equal(Boolean(focus), Boolean(action));
  if (focus) checkCell(focus);
  if (ice) checkCell(ice);
  danger.forEach(checkCell);
  assert.equal(units[0][0], 'me');
  const ids = new Set(), occupied = new Set();
  for (const [id, icon, x, y, hp] of units) {
    checkCell([x, y]);
    assert.ok(art.has(icon), `unknown unit art ${icon}`);
    assert.ok(!ids.has(id), `duplicate unit ${id}`);
    assert.ok(!occupied.has(`${x},${y}`), `collision at ${x},${y}`);
    ids.add(id);
    occupied.add(`${x},${y}`);
    if (id === 'me' || hp !== undefined) assert.ok(Number.isInteger(hp) && hp > 0);
  }
}

test('all pages have unique ids and expected results, all paths have six talents', () => {
  assert.deepEqual(pages.map(page => page.id).sort(), Object.keys(outcomes).sort());
  for (const page of paths) {
    const talents = [...page.base.split(' · '), ...page.pairs.flatMap(pair => pair.cards.map(card => card[1]))];
    assert.equal(page.pairs.length, 2);
    assert.equal(new Set(talents).size, 6);
  }
});

for (const page of pages) {
  const scenarios = page.pairs || [page];
  scenarios.forEach((scenario, i) => test([page.id, scenario.name].filter(Boolean).join(' / '), () => {
    assert.ok(art.has(page.icon), `unknown page art ${page.icon}`);
    assert.equal(scenario.cards.length, 2);
    for (const [icon] of scenario.cards) assert.ok(art.has(icon), `unknown card art ${icon}`);
    const choices = field.includes(page) ? [[true], [false]] : combinations;
    const runs = choices.map(args => scenario.run(...args));
    const hp = runs.map(frames => {
      assert.ok(frames.length >= 2 && frames.length <= 3);
      frames.forEach(checkFrame);
      return frames.at(-1).units.filter(unit => unit[4] !== undefined).map(unit => unit[4]).join('/');
    });
    const expected = outcomes[page.id];
    assert.deepEqual(hp, page.pairs ? expected[i] : expected);

    // Some combinations change ammunition, armour or timing without changing HP.
    const results = runs.map(frames => frames.at(-1).stat);
    if (page.id === 'sniper' && i === 0) {
      assert.deepEqual(runs.map(frames => frames.length), [3, 3, 2, 2]);
      assert.deepEqual(results.map(s => s.includes('5/5')), [false, true, false, true]);
    }
    if (page.id === 'scout' && i === 1) {
      assert.deepEqual(results.map(s => s.includes('5/5')), [false, false, true, true]);
    }
    if ((page.id === 'berserker' && i === 1) || (page.id === 'thrower' && i === 0)) {
      assert.deepEqual(results.map(s => s.includes('+1')), [false, false, false, true]);
    }
    const state = frames => frames.map(({ units, stat }) => [units, stat]);
    // Either talent may require a setup. Removing either from a full pair must
    // alter at least one frame, even when comparing only one without the other
    // would leave the hero in the same position.
    for (const alternative of runs.slice(0, -1)) {
      assert.notDeepEqual(state(alternative), state(runs.at(-1)));
    }
  }));
}
