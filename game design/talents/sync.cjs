'use strict';
// The Unity export belongs to docs/Talents24. Only read data, never evaluate its script.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const from = path.resolve(__dirname, '../../docs/Talents24/talents.js');
const to = path.join(__dirname, 'catalog.js');

function snapshot() {
  const raw = fs.readFileSync(from, 'utf8');
  assert.match(raw, /^\s*window\.TALENTS\s*=/);
  const data = JSON.parse(raw.slice(raw.indexOf('=') + 1).replace(/;\s*$/, ''));
  const paths = data.paths.filter(p => p.hero === 'Викинг');
  const talents = data.talents.filter(t => t.path === 'None' || paths.some(p => p.id === t.path))
    .map(({id, name, icon, path, group, excluded, requirement, ranks}) => ({
      id, name, icon, path, group, excluded, requirement,
      ranks: ranks.map(({effect, description, duration,rarity,weight}) => ({effect, description, duration,rarity,weight}))
    }));
  return '// Снимок для локальной карты. Обновление через node "game design/talents/sync.cjs" --write\n' +
    'const vikingCatalog = ' + JSON.stringify({paths, talents}, null, 2) + ';\n';
}

if (process.argv[2] === '--write') fs.writeFileSync(to, snapshot());
else if (process.argv[2] !== '--check') throw new Error('Укажите --check или --write');
if (fs.readFileSync(to, 'utf8').replace(/\r\n/g, '\n') !== snapshot()) {
  throw new Error('Карта отстаёт от справочника. Проверьте выгрузку и выполните sync.cjs --write.');
}
console.log('Данные карты совпадают с выгрузкой Викинга и общих талантов.');
