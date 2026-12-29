'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = ['catalog','design','equipment','rank-text'].map(name =>
  fs.readFileSync(path.join(__dirname, name + '.js'), 'utf8')).join('\n');
const {RankText, byId, allTalents, ExpeditionData} = vm.runInNewContext(source +
  '\n;({RankText, byId, allTalents, ExpeditionData})');
const {values, feats} = ExpeditionData;
const render = (id, index, row, overrides) =>
  ({...RankText.format(byId[id], index, row, {...values, ...overrides})});

test('Без книги остаётся утверждённая подпись', () => {
  for (const t of allTalents) t.ranks.forEach(({effect, description, duration}, i) => {
    assert.deepEqual(render(t.id, i), {effect, description, duration});
  });
  assert.throws(() => render('guard', 4, {}), /Отсутствует ранг/);
});

test('Для каждого ранга совпадают подписи, периоды и ограничения из выгрузки', () => {
  const templates = {
    guard:'В начале этажа снижай урон от ударов врагов на {0}. Защищено ударов — {1}.',
    riposte:'Если враг отнимет красное сердце, ты ударишь в ответ. Босс получит {0} урона.',
    Split:'Когда оружие убивает врага, лишний урон получает враг прямо за ним.\nМаксимум — {0} урона.',
    Stock:'Разбив ящик, ты получишь {3}.',
    Push:'Ты можешь оттолкнуть соседнего врага на {2}. В бездне он погибнет.\nУрон — {0}.'
  };
  for (const t of allTalents) t.ranks.forEach(({effect, description, duration}, i) => {
    const template = t.id === 'bastion' && i === 1
      ? 'Щит поглотит до {0} урона от каждого удара. Упавший щит можно поднять снова.' : templates[t.id];
    const row = {...feats[t.id]?.[i], template};
    assert.deepEqual(render(t.id, i, row), {effect, description, duration}, t.id + ' ' + (i + 1));
  });
});

test('Правка силы и лимита подставляется во все маркеры, рукописные числа и переносы сохраняются', () => {
  const row = Object.freeze({power:7, uses:4, template:'1 ход. {0} + {0}\nВсего {1}.', effect:'Свой заголовок'});
  const original = {...byId.Split.ranks[0]};
  assert.deepEqual(render('Split', 0, row), {
    effect:'Свой заголовок', description:'1 ход. 7 + 7\nВсего 4.', duration:'4 раза за этаж'
  });
  assert.deepEqual({...byId.Split.ranks[0]}, original);
  const pin = render('Pin', 1, {power:3, uses:0, template:'На 1 ход.'});
  assert.equal(pin.description, 'На 1 ход.');
  assert.equal(pin.duration, 'Без ограничений');
});

test('Русские формы брони и числа срабатываний, включая вторую десятку и границы Feats', () => {
  for (const [amount, hearts, times] of [
    [0, 'синих сердец', 'Без ограничений'], [1, 'синее сердце', '1 раз за этаж'],
    [2, 'синих сердца', '2 раза за этаж'], [4, 'синих сердца', '4 раза за этаж'],
    [5, 'синих сердец', '5 раз за этаж'], [11, 'синих сердец', '11 раз за этаж'],
    [12, 'синих сердец', '12 раз за этаж'], [14, 'синих сердец', '14 раз за этаж'],
    [21, 'синее сердце', '21 раз за этаж'], [22, 'синих сердца', '22 раза за этаж']
  ]) {
    const out = render('Breath', 0, {power:amount, uses:amount, template:'{3}'});
    assert.equal(out.description, amount + ' ' + hearts);
    assert.equal(out.duration, times);
  }
  const capped = render('Breath', 1, {power:1000, uses:101, template:'{0}/{1}'});
  assert.equal(capped.description, '999/100');
  assert.equal(capped.duration, '100 раз за этаж');
  assert.equal(render('Pierce', 2, {power:-1, uses:-1, template:'{0}/{1}'}).description, '0/0');
});

test('У «Толкнуть» дальность зависит от ранга, половина здоровья от значения −1', () => {
  const row = {template:'{2}, {0}', power:-1, uses:2};
  assert.equal(render('Push', 1, row).description, '1 клетку, половина твоего здоровья, минимум 1');
  assert.equal(render('Push', 2, {...row, power:8}).description, '1–2 клетки, 8');
  const texts = {'feat.half':'пол-ОЗ','feat.pushTwo':'вдаль','feat.limitFew':'до {0} раз','feat.Push.effect':'Толчок'};
  assert.deepEqual(render('Push', 3, {...row, texts}), {
    effect:'Толчок', description:'вдаль, пол-ОЗ', duration:'до 2 раз'
  });
});

test('Изменения общих параметров применяются к каждому рангу по формулам VikingRewardsManager', () => {
  const v = {'berserker.pull2':4, 'berserker.range2':5, 'berserker.guard2':3, 'berserker.hits2':2, 'thrower.throw':5, 'guardian.counter':2,
    'guardian.bossCounter':7, 'guardian.riposte':3, 'guardian.strength':6, 'guardian.block':4};
  assert.equal(render('fury', 1, {template:'{0} целей, дальность {1}.'}, v).description, '4 целей, дальность 5.');
  assert.equal(render('Grit', 1, {template:'Сила {0}, максимум {1}.', power:2, uses:0}, {'feat.Grit.cap2':7}).description,
    'Сила 2, максимум 7.');
  assert.equal(render('swing', 1, {}, v).effect, '+10 к урону');
  assert.equal(render('guard', 1, {template:'Ударов: {1}. Снижение: {0}.'}, v).description, 'Ударов: 2. Снижение: 3.');
  assert.deepEqual(render('riposte', 1, {template:'По боссу {0}.'}, v), {
    effect:'В ответ — 8 урона', description:'По боссу 13.', duration:'Уровень 2/2'
  });
  assert.equal(render('bastion', 0, {template:'Щит поглотит 1.'}, v).description, 'Щит поглотит 1.');
  assert.deepEqual(render('bastion', 1, {template:'До {0}.'}, v), {
    effect:'Блоков щитом — 6', description:'До 4.', duration:'Уровень 2/3 · До конца вылазки'
  });
});

test('У каждого ранга двойного хода свой период и общий нижний предел', () => {
  const v = {'speed.interval':7, 'speed.interval2':6, 'thrower.interval1':4, 'thrower.interval2':3,
    'thrower.interval3':2, 'thrower.interval4':0};
  for (const [id, periods] of [['speed', [7,6]], ['agility', [4,3,2,1]]]) periods.forEach((period, i) => {
    const out = render(id, i, {template:'Действуй дважды.'}, v);
    assert.equal(out.effect, 'Каждый ' + period + '-й ход');
    assert.equal(out.duration, 'Уровень ' + (i + 1) + '/' + periods.length + ' · До конца вылазки');
  });
});

test('Форматируемые строки используют порядок аргументов из книги и исходный текст при ошибке', () => {
  const texts = {'VikingRewardsManager.71':'{{{0}}} · {2} · максимум {1}', 'VikingRewardsManager.02':'Вылазка'};
  assert.equal(render('agility', 1, {texts}).duration, '{2} · Вылазка · максимум 4');
  for (const template of ['{2}', 'Незакрытая {0']) {
    const text = render('guard', 1, {template}, {'berserker.guard2':3, 'berserker.hits2':2});
    assert.equal(text.description, 'В начале этажа снижай урон от ударов врагов на 3. Защищено ударов — 2.');
  }
});

test('Числа из разных схем Excel подставляются в нужном порядке', () => {
  for (const id of ['Giant', 'Hunger']) {
    const row = {power:2, step:8, cap:12, template:'За {1} убийств +{0}, всего до {2}.'};
    assert.equal(render(id, 1, row).description, 'За 8 убийств +2, всего до 12.');
    assert.equal(render(id, 1, row).duration, 'Без ограничений');
  }
  for (const id of ['Call', 'Roll']) {
    const row = {power:2, uses:3, template:'Сила {0}, применений {1}.'};
    assert.equal(render(id, 2, row).description, 'Сила 2, применений 3.');
    assert.equal(render(id, 2, row).duration, '3 раза за этаж');
  }
  assert.equal(render('bastion', 2, {template:'Весь урон.'}).description, 'Весь урон.');
});
