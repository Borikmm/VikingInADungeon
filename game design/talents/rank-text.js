'use strict';

// Подстановки Excel связывают текст и параметры. Дословные числа остаются частью текста.
const RankText = (() => {
  const few = n => n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14);
  const clamp = (n, min, max) => Math.min(max, Math.max(min, n));

  // В DataBook.Format при неверном номере аргумента используется исходная строка C#.
  function fill(template, fallback, ...args) {
    let valid = true;
    const text = (template || fallback).replace(/{{|}}|{(\d+)}|[{}]/g, (token, n) => {
      if (token === '{{' || token === '}}') return token[0];
      if (+n < args.length) return args[+n];
      valid = false;
      return '';
    });
    return valid ? text : fallback.replace(/{(\d+)}/g, (_, n) => args[+n]);
  }

  function ward(amount, texts) {
    if (amount % 10 === 1 && amount % 100 !== 11)
      return fill(texts['feat.wardOne'], '{0} синее сердце', amount);
    return few(amount) ? fill(texts['feat.wardFew'], '{0} синих сердца', amount)
      : fill(texts['feat.wardMany'], '{0} синих сердец', amount);
  }

  // Те же коэффициенты нужны в обе стороны. Например, у «Отпора»
  // из итогового урона сначала вычитается урон без таланта.
  const cards = {
    fury:   ['25', 'Раз за этаж'],
    guard:  ['42', 'Защита в начале боя'],
    swing:  ['31', '+{0} к урону'],
    riposte:['28', 'В ответ — {0} урона'],
    bastion:['45', 'Блоков щитом — {0}'],
    agility:['69', 'Каждый {0}-й ход'],
    speed:  ['69', 'Каждый {0}-й ход']
  };
  function binding(id, rank, kind, token, row, values) {
    const texts = row.texts || {};
    const value = (key, fallback = 1) => Number(values[key] ?? fallback);
    function param(key, factor = 1, offset = 0, fallback = 1) {
      const n = value(key, fallback);
      const amount = (id === 'speed' || id === 'agility') ? Math.max(n, 1) : n;
      return {key, factor, offset, text:String(offset + factor * amount)};
    }
    const effect = kind === 'effect';
    if (cards[id]) {
      switch (id) {
        case 'fury': return !effect && param('berserker.' + (token === '{0}' ? 'pull' : 'range') + rank);
        case 'swing': return effect && param('thrower.throw', rank);
        case 'guard': return !effect && param('berserker.' + (token === '{0}' ? 'guard' : 'hits') + rank);
        case 'riposte': return param('guardian.riposte', rank,
          effect ? value('guardian.counter') : value('guardian.bossCounter', 2));
        case 'bastion': return effect ? param('guardian.strength', 1, 0, 2)
          : rank === 2 && param('guardian.block', 1, 0, 2);
        case 'agility': return effect && param('thrower.interval' + rank, 1, 0, row.power ?? 6 - rank);
        case 'speed': return effect && param(rank === 1 ? 'speed.interval' : 'speed.interval2', 1, 0, row.power ?? 5 - rank);
      }
    }
    if (effect) return null;
    const growth = id === 'Giant' || id === 'Hunger';
    const power = clamp(row.power ?? 0, id === 'Push' ? -1 : 0, 999);
    switch (token) {
      case '{0}': return power === -1
        ? {text:texts['feat.half'] || 'половина твоего здоровья, минимум 1'}
        : {kind:'power', text:String(power)};
      case '{1}': return id === 'Grit' ? param('feat.Grit.cap' + rank)
        : growth ? {kind:'step', text:String(row.step)}
        : {kind:'uses', text:String(clamp(row.uses ?? 0, 0, 100))};
      case '{2}': return growth ? {kind:'cap', text:String(row.cap)}
        : {text:rank >= 3 ? texts['feat.pushTwo'] || '1–2 клетки' : texts['feat.pushOne'] || '1 клетку'};
      case '{3}': return {kind:'power', text:ward(power, texts)};
    }
  }

  function format(talent, index, row, values = {}) {
    const {id, ranks} = talent;
    const original = ranks[index], rank = index + 1;
    if (!original || !Number.isInteger(index)) throw new RangeError('Отсутствует ранг ' + id + ' ' + rank);
    if (!row) {
      const {effect, description, duration} = original;
      return {effect, description, duration};
    }

    const texts = row.texts || {};
    const label = (n, fallback, ...args) => {
      const template = texts['VikingRewardsManager.' + n];
      return args.length ? fill(template, fallback, ...args) : template || fallback;
    };
    const part = (kind, token) => binding(id, rank, kind, token, row, values);
    let description = row.template || original.description;
    if (!cards[id]) {
      const uses = clamp(row.uses ?? 0, 0, 100);
      description = description.replace(/\{[0-3]\}/g, token => part('template', token).text);
      let duration = uses === 0 ? texts['feat.permanent'] || 'Без ограничений'
        : few(uses) ? fill(texts['feat.limitFew'], '{0} раза за этаж', uses)
        : fill(texts['feat.limit'], '{0} раз за этаж', uses);
      if (id === 'CheatDeath') {
        const n = values['feat.CheatDeath.cooldown'+rank];
        duration = n%10===1 && n%100!==11 ? fill(texts['Temple.CooldownOne'], 'Перезарядка — {0} этаж', n)
          : few(n) ? fill(texts['Temple.CooldownFew'], 'Перезарядка — {0} этажа', n)
          : fill(texts['Temple.Cooldown'], 'Перезарядка — {0} этажей', n);
      }
      if (id === 'Thor') {
        duration = fill(texts['Temple.ThorLimit'], 'За вылазку — {0}, за этаж — {1}', values['temple.thor4'], uses);
      }
      if (id === 'FlameLegacy')
        duration = fill(texts['Deep.Duration'], 'До {0} ловушек на {1} хода за этаж', uses, values['deep.crack']);
      return {effect:row.effect || texts['feat.' + id + '.effect'] || original.effect, description, duration};
    }

    const [code, fallback] = cards[id];
    const short = row.effect || label(code, fallback);
    const bonus = part('effect', '{0}');
    const effect = bonus ? fill(short, fallback, bonus.text) : short;
    const detail = part('template', '{0}');
    if (detail) {
      const defaults = {
        guard:'В начале этажа снижай урон от ударов врагов на {0}. Защищено ударов — {1}.',
        fury:'Без траты хода притяни врагов на соседние клетки. Целей до {0}, дальность — {1} кл.' + (rank === 4 ? ' Притянутые враги оглушены.' : ''),
        riposte:'Если враг отнимет красное сердце, ты ударишь в ответ. Босс получит {0} урона.',
        bastion:'Щит поглотит до {0} урона от каждого удара. Упавший щит можно поднять снова.'
      };
      description = id === 'guard' || id === 'fury'
        ? fill(row.template, defaults[id], detail.text, part('template', '{1}').text)
        : fill(row.template, defaults[id], detail.text);
    }
    const duration = ['guard','fury','bastion','speed','agility'].includes(id)
      ? label(71, 'Уровень {0}/{1} · {2}', rank, ranks.length, label('02', 'До конца вылазки'))
      : label(40, 'Уровень {0}/2', rank);
    return {effect, description, duration};
  }

  return {format, binding, ward};
})();
