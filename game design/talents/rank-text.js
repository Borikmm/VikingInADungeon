'use strict';

// Вход — строка текущего ранга из книги и общий словарь чисел. Каталог остаётся
// источником готовых подписей. В готовом тексте не ищем числа для замены.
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

  // Feats.Info подставляет четыре конкретных маркера, не форматирует произвольные числа.
  function feat(id, rank, original, row, texts) {
    const power = clamp(row.power ?? 0, id === 'Push' ? -1 : 0, 999);
    const uses = clamp(row.uses ?? 0, 0, 100);
    const strength = power === -1 ? texts['feat.half'] || 'половина твоего здоровья, минимум 1' : power;
    const distance = rank >= 3 ? texts['feat.pushTwo'] || '1–2 клетки' : texts['feat.pushOne'] || '1 клетку';
    const growth = id === 'Giant' || id === 'Hunger';
    const description = (row.template || original.description)
      .replaceAll('{0}', () => strength).replaceAll('{1}', () => growth ? row.step : uses)
      .replaceAll('{2}', () => growth ? row.cap : distance).replaceAll('{3}', () => ward(power, texts));
    const duration = uses === 0 ? texts['feat.permanent'] || 'Без ограничений'
      : few(uses) ? fill(texts['feat.limitFew'], '{0} раза за этаж', uses)
      : fill(texts['feat.limit'], '{0} раз за этаж', uses);
    return {effect:row.effect || texts['feat.' + id + '.effect'] || original.effect, description, duration};
  }

  // VikingRewardsManager.Attack, Support и SpeedInfo используют общие параметры пути.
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
    const value = (key, fallback = 1) => Number(values[key] ?? fallback);
    let effect, description = row.template || original.description;
    const ranked = () => label(71, 'Уровень {0}/{1} · {2}', rank, ranks.length, label('02', 'До конца вылазки'));
    let duration = label(id === 'guard' ? 56 : 40, 'Уровень {0}/2', rank);
    switch (id) {
      case 'fury':
        effect = label(25, '+{0} к урону', rank * value('berserker.fury'));
        break;
      case 'guard':
        effect = label(42, 'Первый удар слабее');
        description = fill(row.template, 'На каждом этаже первый удар врага нанесёт тебе на {0} урона меньше.',
          rank * value('berserker.guard'));
        break;
      case 'riposte': {
        const bonus = rank * value('guardian.riposte');
        effect = label(28, 'В ответ — {0} урона', value('guardian.counter') + bonus);
        description = fill(row.template, 'Если враг отнимет красное сердце, ты ударишь в ответ. Босс получит {0} урона.',
          value('guardian.bossCounter', 2) + bonus);
        break;
      }
      case 'bastion':
        effect = label(45, 'Блоков щитом — {0}', value('guardian.strength', 2));
        duration = ranked();
        if (rank === 2) description = fill(row.template,
          'Щит поглотит до {0} урона от каждого удара. Упавший щит можно поднять снова.', value('guardian.block', 2));
        break;
      case 'swing':
        effect = label(31, '+{0} к урону', rank * value('thrower.throw'));
        break;
      case 'agility':
      case 'speed': {
        const period = id === 'agility' ? value('thrower.interval' + rank, row.power ?? 6 - rank)
          : value(rank === 1 ? 'speed.interval' : 'speed.interval2', row.power ?? 5 - rank);
        effect = label(69, 'Каждый {0}-й ход', Math.max(1, period));
        duration = ranked();
        break;
      }
      default:
        return feat(id, rank, original, row, texts);
    }
    return {effect, description, duration};
  }

  return {format};
})();
