const { test } = require('node:test');
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const { once } = require('node:events');
const { resolve } = require('node:path');
const server = require('./serve.cjs');
const source = readFileSync(resolve(__dirname,'talents.js'), 'utf8');
const { paths, talents } = JSON.parse(source.replace(/^window\.TALENTS = /, '').replace(/;\s*$/, ''));

test('Все герои, пути, общие таланты, ранги и значки взяты из игры', () => {
  const count = id => talents.filter(t => t.path === id).length;
  assert.deepEqual(paths.map(p => [p.hero, p.id, count(p.id)]), [
    ['Викинг', 'Berserker', 6], ['Викинг', 'Guardian', 6], ['Викинг', 'Thrower', 8],
    ['Лучник', 'Sniper', 2], ['Лучник', 'Scout', 2]
  ]);
  assert.equal(count('None'), 17);
  assert.equal(talents.length, 41);
  assert.equal(new Set(talents.map(t => t.id)).size, 41);
  assert.equal(new Set(talents.map(t => t.icon)).size, 41);
  assert.equal(talents.flatMap(t => t.ranks).length, 121);
  for (const t of talents) {
    assert.ok(t.name && t.requirement && t.icon >= 0 && t.icon <= 40);
    assert.ok(t.ranks.length > 0 && t.ranks.length <= 4);
    for (const rank of t.ranks) {
      assert.ok(rank.effect && rank.description && rank.technical && rank.rarity && rank.weight > 0, t.id);
      assert.doesNotMatch(JSON.stringify(Object.values(rank)), /[{}<>]|undefined/);
    }
  }
});

test('Отскок принадлежит Метателю, Раскол перестаёт выпадать после выбора пути', () => {
  assert.equal(talents.find(t => t.id === 'Bounce').path, 'Thrower');
  assert.deepEqual(talents.find(t => t.id === 'Split').excluded, ['Thrower']);
  for (const [group, count] of [[1, 3], [2, 3], [3, 2]]) {
    assert.equal(talents.filter(t => t.group === group).length, count);
  }
});

test('Сервер открывает только справочник, его шрифты и графику', async t => {
  const app = server().listen(0, '127.0.0.1');
  await once(app, 'listening');
  t.after(() => app.close());
  const get = path => fetch('http://127.0.0.1:' + app.address().port + path);
  for (const path of ['/', '/tree.js', '/talents.js', '/style.css', '/Assets/Resources/Saga/Talents.png']) {
    const res = await get(path);
    assert.equal(res.status, 200);
    await res.arrayBuffer();
  }
  for (const path of ['/serve.cjs','/Assets/Resources/Scripts/Campaign.cs','/../.git/config','/README.md']) {
    assert.equal((await get(path)).status, 404);
  }
});
