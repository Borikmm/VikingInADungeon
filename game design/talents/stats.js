'use strict';

// Снимок характеристик. Условия задают состояние перед действием.
// Все варианты удара читают один снимок, не расходуя щиты и заряды.
const Stats = (() => {
  const {gear, values:v, feats} = ExpeditionData;
  const supplies = Object.fromEntries(gear.items.map(item => [item.id, item]));
  const count = (n, max=Number.MAX_SAFE_INTEGER) =>
    Number.isFinite(+n) ? Math.min(max, Math.max(0, Math.trunc(+n))) : 0;
  const read = (object, key) => typeof object?.get === 'function' ? object.get(key) : object?.[key];

  function defaults() {
    return {skin:0, axe:0, slots:1, bag:[], beer:false, quests:0, temple:0, ally:'', allyLevel:1};
  }

  function limits(floor) {
    return {edge:floor > 100 ? Infinity : v['reward.edgeCap'],
      heart:floor > 100 ? Infinity : v['reward.heartCap'], armor:v['reward.armorCap']};
  }

  function pathHealth(path) {
    return path === 'Berserker' ? v['berserker.health'] : path === 'Guardian' ? v['guardian.health'] : 0;
  }

  // Общая формула для истории наград и снимка. Карты уже ограничены по номеру этажа.
  function maxHealth(g={}, path, heartRanks=0, giantBonus=0) {
    const skin = gear.skins[count(g.skin, gear.skins.length-1)];
    return v['viking.health'] + skin.bonus + count(g.quests, 2) + pathHealth(path) +
      count(heartRanks) + (path === 'Berserker' ? count(giantBonus) : 0);
  }

  function loadout(input, warnings) {
    const g = {...defaults(), ...input};
    g.skin = count(g.skin, gear.skins.length-1);
    g.axe = count(g.axe, gear.axes.length-1);
    g.temple = count(g.temple, gear.temple.length);
    g.quests = count(g.quests, 2);
    g.allyLevel = count(g.allyLevel, 5) || 1;
    g.slots = count(g.slots, 3) || 1;
    const bag = [];
    for (const id of Array.isArray(g.bag) ? g.bag : []) {
      if (!id) continue;
      if (!Object.hasOwn(supplies, id)) warnings.push('Неизвестный предмет в рюкзаке.');
      else if (bag.length >= g.slots) warnings.push('В рюкзаке нет места для «' + supplies[id].name + '».');
      else bag.push(id);
    }
    return {...g, bag};
  }

  function gifts(temple) {
    const ranks = {};
    if (temple >= 4) ranks.Thor = 1;
    if (temple >= 5) ranks.CheatDeath = 1;
    return ranks;
  }

  function learned(input, path, temple, warnings, floor) {
    const ranks = gifts(temple), groups = new Set();
    for (const t of allTalents) {
      const rank = count(read(input, t.id), legacy[t.id] ? 2147483647 : t.ranks.length);
      if (!rank) continue;
      if (legacy[t.id] && floor <= 100) {
        warnings.push('«' + t.name + '» доступен только с 101-го этажа. В кампании эффект отключён.');
        continue;
      }
      if (t.id === 'Thor' && temple < 4 || t.id === 'CheatDeath' && temple < 3) {
        warnings.push('Для «' + t.name + '» нужен храм ' + (t.id === 'Thor' ? 'IV' : 'III') + ' уровня.');
        continue;
      }
      // «Раскол», выбранный до пути Метателя, остаётся в сборке.
      if (t.path !== 'None' && t.path !== path || t.group && groups.has(t.group)) {
        warnings.push('Сборка исключает «' + t.name + '». Его эффект пропущен.');
        continue;
      }
      if (t.group) groups.add(t.group);
      ranks[t.id] = rank;
    }
    return ranks;
  }

  function archerStats(damage, remaining) {
    const limit = v['rescue.archerArrows'];
    return {knife:Math.ceil(damage/2),range:v['rescue.archerRange'],limit,
      arrows:remaining == null ? limit : count(remaining,limit)};
  }

  function rogerPreview(level, upgrades) {
    const ally = companion({ally:'roger',allyLevel:count(level,5)||1}, count(upgrades));
    const health = v['reward.rogerHealth'], attack = v['reward.rogerPower'];
    const args = [ally.hp,ally.hp+health,health,ally.damage,ally.damage+attack,attack];
    return ExpeditionData.cards.roger.effect.replace(/\{(\d+)\}/g, (_,index) => args[index]);
  }

  function companion(g, upgrades) {
    const selected = gear.allies.find(a => a.id === g.ally);
    if (!selected) return null;
    const level = g.allyLevel;
    const result = {id:selected.id, name:selected.name, level, ...selected.levels[level-1]};
    if (selected.id === 'archer') Object.assign(result,archerStats(result.damage,g.allyArrows));
    if (selected.id === 'roger') {
      result.hp += upgrades * v['reward.rogerHealth'];
      result.damage += upgrades * v['reward.rogerPower'];
    }
    return result;
  }

  function compute(input={}) {
    const warnings = [], effects = [], details = [], situation = [];
    const info = (name, value) => details.push({name, value:String(value)});
    function flag(id, name, available=true) {
      if (!available) return false;
      const active = !!read(input.conditions, id);
      situation.push({id, name, active});
      return active;
    }
    function counter(id, name, max) {
      const value = count(read(input.conditions, id), max);
      if (max > 0) situation.push({id, name, value, max});
      return value;
    }
    const floor = count(input.floor) || 1;
    const boss = [20, 50, 100].includes(floor), endless = floor > 100;
    const path = Object.hasOwn(paths, input.path) ? input.path : null;
    const berserker = path === 'Berserker', guardian = path === 'Guardian', thrower = path === 'Thrower';
    const g = loadout(input.gear, warnings), b = input.bonuses || {};
    const rank = learned(input.ranks, path, g.temple, warnings, floor);
    const power = id => legacy[id] && rank[id] ? Math.min(2147483647, feats[id][0].power * rank[id]) :
      feats[id]?.[rank[id]-1]?.power ?? 0;
    const skin = gear.skins[g.skin], axe = gear.axes[g.axe];
    const ally = companion(g, count(b.roger));
    const cap = limits(floor);
    if ([b.ward, b.strike, b.dash].filter(Boolean).length > 1) {
      warnings.push('В игре на этаж можно взять только одно усиление из трёх — «Оберег», «Рывок» или «Натиск». Здесь показана их сумма.');
    }
    if (b.roger && g.ally !== 'roger') warnings.push('«Сила Роджера» работает только с Роджером в отряде.');
    const edge = count(b.edge, cap.edge), hearts = count(b.heart, cap.heart);
    if (b.edge > cap.edge || b.heart > cap.heart) {
      warnings.push('До 100-го этажа включительно действуют пределы заточки и закалки.');
    }
    const growthBonus = {};
    for (const id of ['Giant', 'Hunger']) {
      const kills = count(read(input.kills, id));
      growthBonus[id] = rank[id] ? forecast(id, rank[id], kills).bonus : 0;
    }
    const hp = maxHealth(g, path, hearts, growthBonus.Giant);
    const currentHp = Math.max(1, count(input.currentHp ?? hp, hp));
    const killHeal = endless ? (1 + Math.floor((floor-101)/40)) * (berserker ? 2 : 1) : 0;
    const entryHeal = [21, 51, 101].includes(floor) ? hp : endless ? Math.ceil(hp/2) : 0;
    const deep = {};
    for (const id of Object.keys(legacy)) {
      if (!rank[id]) continue;
      const limit = feats[id][0].uses, title = byId[id].name;
      const used = counter('used'+id, title+' · потрачено за этаж', limit);
      deep[id] = {limit, used, left:limit-used, power:power(id), rank:rank[id]};
      info(title, 'Сила '+power(id)+' · осталось '+(limit-used)+'/'+limit);
    }
    if (deep.ThunderRing?.left) {
      const ring = deep.ThunderRing;
      ring.steps = counter('ringSteps','Громовой круг · разных клеток',v['deep.runes']-1);
      ring.needed = v['deep.runes'] - ring.steps;
      ring.targets = v['deep.targets'];
      info('До разряда', ring.needed+' новых клеток · целей до '+ring.targets);
    }
    if (deep.ReturnBanner?.left) {
      const banner = deep.ReturnBanner;
      banner.kills = counter('bannerKills','Знамя возвращения · побеждено героем',v['deep.kills']);
      banner.needed = v['deep.kills'] - banner.kills;
      banner.heal = banner.needed ? 0 : Math.min(banner.power, hp-currentHp);
      info('У знамени', banner.needed ? 'Осталось победить '+banner.needed : 'Лечение +'+banner.heal+' ОЗ');
    }
    if (deep.FlameLegacy) deep.FlameLegacy.turns = v['deep.crack'];
    const smoke = flag('smoke','Выстрел проходит через дым',!!deep.SmokeTrail?.left);
    const canThrow = floor >= v['throw.floor'] || g.quests > 0 || !!g.throwUnlocked ||
      flag('throwUnlocked', 'Бросок уже открыт в прошлой вылазке');
    const range = thrower ? 3 : 2;
    const fist = v['viking.fist'];
    const push = power('Push') < 0 ? Math.max(1, Math.floor(currentHp/2)) : power('Push');

    // HitPower. Урон по цели, пока она ещё не применила свою защиту.
    const runes = {capacity:v['rune.capacity']};
    runes.runePower = counter('runePower','Руны удара',runes.capacity);
    runes.runeShield = counter('runeShield','Руны щита',runes.capacity);
    const rune = runes.runePower ? v['rune.power'] : 0;
    const shieldRune = runes.runeShield ? v['rune.shield'] : 0;
    // У каждой копии своя галочка. Повторный приём силы увеличивает срок, а не урон.
    function doses(id, title) {
      const copies = g.bag.filter(item => item === id).length;
      let used = 0;
      for (let n=1; n<=copies; n++) {
        if (flag(n === 1 ? id : id+n, title + (copies > 1 ? ' №' + n : ''))) used++;
      }
      return used;
    }
    const powerTurns = (doses('power', 'Выпито зелье силы') + Number(!!b.power)) * v['potion.power'];
    const empowered = powerTurns ? supplies.power.bonus : 0;
    const immuneTurns = doses('immunity', 'Действует бессмертие') * supplies.immunity.bonus;
    const strike = b.strike && !flag('spentStrike', 'Первый удар уже нанесён') ? v['reward.strike'] : 0;
    const firstKillHeal = killHeal + (b.strike ? v['reward.strikeHeal'] : 0);
    const gritCap = rank.Grit ? v['feat.Grit.cap' + rank.Grit] : 0;
    const heartsLost = counter('heartsLost', 'Красных сердец потеряно после взмаха · Задор', gritCap);
    const grit = Math.min(gritCap, heartsLost * power('Grit'));
    const cry = rank.fury && !flag('spentCry','Боевой клич уже использован') ? {
      range:v['berserker.range' + rank.fury], targets:v['berserker.pull' + rank.fury], stun:rank.fury === 4
    } : null;
    const charge = flag('charge', 'Готов «Заряд» после потери синего сердца', !!rank.Charge) ? power('Charge') : 0;
    const pathPower = berserker || thrower ? v['path.weapon'] : 0;
    const swing = (rank.swing || 0) * v['thrower.throw'];
    const baseHit = v[boss ? 'viking.bossMelee' : 'viking.melee'];
    const baseThrow = v[boss ? 'viking.bossThrow' : 'viking.throw'];
    const common = axe.bonus + edge + growthBonus.Hunger + rune + empowered + strike + charge;
    const meleeBase = baseHit + common + (thrower ? 0 : pathPower) + grit;
    const throwBase = baseThrow + common + pathPower + swing;
    const full = flag('full', 'У цели все сердца · Пробой', !!rank.Pierce);
    const injured = flag('injured', 'Цель ранена · Добивание', !!rank.Finish);
    if (full && injured) warnings.push('Выбраны два состояния цели. Учтён только «Пробой».');
    const target = full ? power('Pierce') : injured ? power('Finish') : 0;
    const behind = flag('wall', 'За целью скала или ящик', !!rank.Wall);
    const behind2 = flag('wall2', 'За второй целью скала или ящик', !!rank.Wall && berserker);
    const side = flag('side', 'Сбоку от цели скала или ящик', rank.Wall >= 3);
    const side2 = flag('side2', 'Сбоку от второй цели скала или ящик', rank.Wall >= 3 && berserker);
    const wall = behind || side ? power('Wall') : 0;
    const wall2 = behind2 || side2 ? power('Wall') : 0;
    const dent = flag('dent', 'На цели есть «Вмятина»', !!rank.Dent) ? power('Dent') : 0;
    const melee = meleeBase + target + wall + dent;
    const thrown = throwBase + target + wall + dent;
    const melee2 = berserker ? meleeBase + wall2 : 0;

    // RunBuild.Descend и BattleSkills.Armor. Пиво даёт запас сверх обычного предела.
    const wardCapacity = count(b.armor, Math.min(hp, cap.armor));
    const beer = g.beer && !flag('beerSpent', 'Сердца за пиво уже потеряны') ? 2 : 0;
    const wardBonus = b.ward ? v['reward.ward'] : 0;
    const startWard = Math.min(hp, wardCapacity + wardBonus) + beer;
    const exhausted = flag('wardSpent', 'Синие сердца уже потеряны', startWard > 0);
    let ward = exhausted ? 0 : startWard;
    const wardLimit = hp + (exhausted ? 0 : beer);
    const added = [];
    function addWard(name, amount) {
      const before = ward;
      if (ward < hp) ward = Math.min(wardLimit, ward + amount);
      if (ward > before) added.push(name + ' +' + (ward-before));
    }
    const armor = doses('armor', 'Выпито зелье брони');
    for (let i=0; i<armor; i++) addWard('Броня', supplies.armor.bonus);
    for (const [id, label] of Object.entries({
      Stock:'Разбит ящик', Breath:'Получена броня после раны', Overflow:'Лишнее лечение за двойное убийство',
      Rest:'Ожидание без врага рядом'
    })) {
      if (flag(id, label + ' · ' + byId[id].name, !!rank[id])) addWard(byId[id].name, power(id));
    }
    if (b.armor > wardCapacity) warnings.push('Постоянная броня ограничена здоровьем и пределом карты «Доспех».');

    const lureRule = feats.Lure[rank.Lure-1], callRule = feats.Call[rank.Call-1];
    const maxBlocks = guardian ? (rank.bastion ? v['guardian.strength'] : 1) + (callRule?.power || 0) : 0;
    const dropped = flag('shieldDown', 'Все блоки потрачены, щит на земле', guardian);
    let spent = 0;
    for (let i=1; !dropped && i<maxBlocks; i++) {
      const key = i===1 ? 'blockUsed' : i===2 ? 'secondBlockUsed' : 'blockUsed'+i;
      if (!flag(key, 'Потрачен блок №' + i)) break;
      spent++;
    }
    const called = flag('call', 'Убийство вернуло щит · Зов щита', dropped && !!rank.Call);
    const pickedUp = flag('Skin', 'Поднят щит · Стальная кожа', !!rank.Skin && !called);
    if (rank.Skin && (called || pickedUp)) addWard(byId.Skin.name, power('Skin'));
    const blocks = dropped && !called ? 0 : maxBlocks - spent;
    const groundShields = rank.Lure ? maxBlocks - blocks : Number(guardian && !blocks);
    const blockPower = !guardian ? 0 : rank.bastion === 3 ? Infinity : rank.bastion === 2 ? v['guardian.block'] : 1;
    const baseCounter = v[boss ? 'guardian.bossCounter' : 'guardian.counter'];
    const reflection = guardian ? baseCounter +
      (rank.riposte || 0) * v['guardian.riposte'] : 0;
    const lure = flag('lure', 'Снаряд проходит через упавший щит', !!rank.Lure && blocks < maxBlocks);
    const silence = flag('disarm', 'Выстрел уже сбит', !!rank.Disarm);
    const stunned = flag('stunned', 'Лучник или маг оглушён рядом с героем после переката', rank.Roll >= 2);
    const guardHits = rank.guard ? v['berserker.hits' + rank.guard] : 0;
    const guardLeft = guardHits - counter('spentGuard', 'Ударов уже принято · Стойкость', guardHits);
    const guard = guardLeft ? v['berserker.guard' + rank.guard] : 0;
    const crowd = flag('crowd', 'Рядом два врага или больше', !!rank.Crowd) ? power('Crowd') : 0;
    const cover = flag('cover', 'После потери брони готов «Заслон»', !!rank.Cover) ? power('Cover') : 0;
    let cheat, thor;
    if (rank.CheatDeath) {
      const cooldown = v['feat.CheatDeath.cooldown'+rank.CheatDeath];
      // Текущий ранг определяет только следующую перезарядку. Начатый отсчёт сохраняется.
      const readyFloor = counter('cheatReadyFloor','Обман смерти · этаж готовности',1000000+Math.max(
        ...feats.CheatDeath.map((_,i)=>v['feat.CheatDeath.cooldown'+(i+1)])));
      const protectedNow = flag('cheatProtected','После спасения · ход героя ещё не начался');
      const hearts = Math.min(hp,rank.CheatDeath === 1 ? power('CheatDeath') : Math.ceil(hp*power('CheatDeath')/100));
      cheat = {readyFloor,protectedNow,hearts,cooldown,ready:floor >= readyFloor && !protectedNow};
      info(byId.CheatDeath.name, (protectedNow ? 'Защита до своего хода' :
        cheat.ready ? 'Готов' : 'Снова на этаже '+readyFloor)+' · вернёт '+hearts+' ОЗ · перезарядка '+cooldown+' эт.');
    }
    if (rank.Thor) {
      const limit = v[g.temple >= 5 ? 'temple.thor5' : 'temple.thor4'];
      const spent = counter('thorSpent','Гнев Тора · потрачено за вылазку',limit);
      const last = spent ? counter('thorFloor','Гнев Тора · этаж последнего удара',1000000) : 0;
      const left = limit-spent, perFloor = feats.Thor[0].uses;
      const usedHere = last !== floor ? 0 : perFloor === 1 ? 1 :
        Math.max(1,counter('thorHere','Гнев Тора · применений на этом этаже',Math.min(spent,perFloor)));
      const ready = !!left && usedHere < perFloor && !boss;
      thor = {left,limit,ready,usedHere,damage:power('Thor')};
      info(byId.Thor.name, 'Осталось '+left+'/'+limit+' · '+
        (boss ? 'Босс недоступен' : !left ? 'Заряды исчерпаны' : !ready ? 'Уже применён на этаже' :
          thor.damage+' урона без расхода хода'));
    }
    function thunder(target) {
      const used = !!(thor?.ready && target && target.type !== 'boss');
      return {used,damage:used ? thor.damage : 0,left:(thor?.left || 0)-Number(used),
        conditions:used ? {thorSpent:thor.limit-thor.left+1,thorFloor:floor,thorHere:thor.usedHere+1} : {}};
    }

    const chimeLimit = rank.Chime ? feats.Chime[rank.Chime-1].uses : 0;
    const chimeUsed = counter('chimeUsed','Звон стали · ответов за этаж',chimeLimit);
    const chimeDamage = baseCounter + power('Chime');
    // RunBuild.ApplyDefense и Player.ReceiveAsync. «Второе дыхание»
    // выдаёт броню только после раны, оба ответа Стража независимы.
    function receive(damage, kind='melee', distance=1, throughSmoke=smoke) {
      const ranged = kind === 'ranged' || kind === 'magic';
      const skipsTurn = stunned && ranged && distance === 1;
      const usedDisarm = ranged && silence && !skipsTurn;
      const stopped = skipsTurn || usedDisarm || (ranged && lure && !!(kind === 'ranged' ? lureRule.arrows : lureRule.magic));
      const absorbed = !stopped && ranged && throughSmoke && deep.SmokeTrail?.left ?
        Math.min(count(damage),deep.SmokeTrail.power) : 0;
      const incoming = immuneTurns || stopped || cheat?.protectedNow ? 0 :
        (count(damage)-absorbed) * (berserker ? v['berserker.penalty'] : 1);
      const hazard = kind === 'hazard';
      let left = Math.max(0, incoming - (hazard ? 0 : guard) - crowd);
      const blocked = blocks ? Math.min(left, blockPower) : 0;
      left = Math.max(0, left - blocked - shieldRune - cover);
      const blue = Math.min(ward, left);
      const saved = !!cheat?.ready && left-blue >= currentHp;
      const afterHp = saved ? cheat.hearts : Math.max(0,currentHp-(left-blue));
      const red = Math.max(0,currentHp-afterHp);
      const broke = blue > 0 && blue === ward;
      const chime = !!(!hazard && afterHp && guardian && chimeUsed < chimeLimit && (broke || rank.Chime === 4 && blue));
      const counter = (chime ? chimeDamage : 0) + (!hazard && afterHp && red ? reflection : 0);
      const thorns = !hazard && afterHp && blocked && !ranged ? power('Thorns') : 0;
      const afterWard = red && afterHp ? Math.min(hp, power('Breath')) : ward-blue;
      return {incoming, red, blue, afterGuard:guardLeft - Number(!hazard && guardLeft > 0 && incoming > 0),
        chime, absorbed, conditions:{...(saved ? {cheatReadyFloor:floor+cheat.cooldown,cheatProtected:true} : {}),
          ...(absorbed ? {usedSmokeTrail:deep.SmokeTrail.used+1,smoke:false} : {}),
          ...(chime ? {chimeUsed:chimeUsed+1} : {})},
        afterGrit:Math.min(gritCap, grit + red * power('Grit')), blocked, counter, thorns, saved, afterHp, afterWard, skipsTurn, usedDisarm,
        afterBlocks:blocks - Number(blocked > 0), dent:!!(blocked && rank.Dent),
        cover:!!(broke && rank.Cover), charge:!!(blue && rank.Charge)};
    }
    const take = (damage, kind, distance) => receive(damage, kind, distance).red;

    // Отдельные попадания не усиливают прямой урон оружия.
    // Для «Раскола» предполагается, что за целью есть живой враг и удар не заблокирован.
    function splitDamage(enemyHp, kind='melee', back = kind === 'second' ? behind2 : behind, direct) {
      if (enemyHp <= 0 || back) return 0;
      direct ??= kind === 'throw' ? thrown : kind === 'second' ? melee2 : melee;
      return Math.min(power('Split'), Math.max(0, direct - count(enemyHp)));
    }
    function pressDamage(actual) {
      return rank.Press === 4 ? count(actual) : power('Press');
    }
    const speed = rank.speed ? v[rank.speed === 1 ? 'speed.interval' : 'speed.interval2'] : 0;
    const agility = rank.agility ? v['thrower.interval' + rank.agility] : 0;
    const extras = {};
    for (const [id, n] of Object.entries(rank)) {
      const t = byId[id], r = legacy[id] || t.ranks[n-1];
      if (feats[id]) extras[id] = legacy[id] ? {...feats[id][0],power:power(id)} : {...feats[id][n-1]};
      const summary = (legacy[id] ? legacyDescription(id,n) : r.description).replace(/\s+/g,' ');
      const label = ['I','II','III','IV','V','VI','VII','VIII','IX','X'][n-1] || String(n);
      effects.push(t.name + (legacy[id] ? ' ∞ ' : ' ') + label + ' · ' + r.effect + '. ' + summary + ' ' + r.duration);
    }
    if (speed && agility) effects.push('Оба счётчика ходов работают вместе. Совпадение даёт одно добавочное действие.');
    if (rank.Roll >= 2 && rank.Disarm) effects.push('Оглушённый лучник или маг пропускает ход. Заряд «Сбить прицел» сохраняется.');
    if (called) effects.push('«Зов щита» засчитывается как подбор для «Стальной кожи» и квеста сбора двух щитов.');
    if (rank.Chase && rank.Retreat) effects.push('При одновременном убийстве и сборе руны приоритет у «Погони».');
    if (rank.Split && thrower) effects.push('Ранний «Раскол» сохраняется без новых рангов. Он срабатывает до «Отскока».');
    if (rank.Chips && rank.Bounce) effects.push('После разрушения ящика сначала летят щепки, затем срабатывает «Отскок».');
    if (berserker) effects.push('Убийство двоих взмахом возвращает до ' + v['berserker.heal'] + ' сердец.');
    if (thrower) effects.push('Действие «Ждать» возвращает брошенный топор.');
    if (b.dash) effects.push('«Рывок» даёт два шага без ответа между ними.');
    if (b.strike) effects.push('«Натиск» лечит за первое убийство на ' + v['reward.strikeHeal'] + '.');
    if (powerTurns) effects.push('Сила · ходов до окончания ' + powerTurns + '. Повторное зелье продлевает действие.');
    if (immuneTurns) effects.push('Бессмертие · ходов до окончания ' + immuneTurns + '. Удары не тратят щит и броню.');
    if (g.bag.includes('bomb')) effects.push('Бомба наносит ' + supplies.bomb.bonus + ' урона цели и соседям. Радиус ' + v['bomb.radius'] + '.');
    if (g.temple) effects.push(...gear.temple.slice(0, g.temple));

    function parts(entries) {
      return entries.filter(([,n]) => n > 0).map(([label,n]) => label + ' +' + n).join(' · ');
    }
    info('Здоровье', parts([['Викинг',v['viking.health']], [skin.name,skin.bonus], ['Достижения',g.quests],
      [paths[path]?.name,pathHealth(path)], ['Закалка',hearts], ['Кровь великана',growthBonus.Giant]]));
    info(boss ? 'Основа на боссе' : 'Основа оружия', 'Удар ' + baseHit + ' · бросок ' + baseThrow);
    const both = parts([[axe.name,axe.bonus], ['Заточка',edge], [paths[path]?.name,thrower ? 0 : pathPower],
      ['Голод секиры',growthBonus.Hunger], ['Руна',rune], ['Сила',empowered], ['Натиск',strike],
      ['Заряд',charge]]);
    if (both) info('Удар и бросок', both);
    if (rank.Grit) info('Только взмах', 'Задор +' + grit + ' из +' + gritCap);
    if (cry) info('Боевой клич', 'Целей до ' + cry.targets + ' · дальность ' + cry.range + ' кл.' +
      (cry.stun ? ' · оглушение притянутых' : '') + ' · без траты хода');
    if (rank.Gather) info('Дальний сбор', 'Радиус ' + power('Gather') + ' кл. · одна руна' +
      (rank.Gather === 3 ? ' и все ящики с подбором рун' : ''));
    if (thrower) info('Только бросок', parts([['Метатель',pathPower], ['Размах',swing]]));
    if (!canThrow) info('Бросок закрыт', 'Откроется на этаже ' + v['throw.floor']);
    if (target || wall || dent) info('По первой цели', parts([[full ? 'Пробой' : 'Добивание',target],
      ['Удар о стену',wall], ['Вмятина',dent]]));
    if (berserker) info('Вторая цель', 'Удар ' + melee2 + (wall2 ? ' · Удар о стену +' + wall2 : ''));
    if (rank.Press) info('Дожим', rank.Press === 4 ? 'Повторяет урон взмаха по выжившей цели'
      : 'Ещё ' + power('Press') + ' по выжившей цели взмаха' + (rank.Press === 3 ? ' · оглушение' : ''));
    if (rank.Split) info('Раскол', 'Лишний урон по врагу за целью, до ' + power('Split'));
    if (rank.Bounce) info('Отскок', power('Bounce') + ' по одному соседу цели броска');
    if (rank.Chips) info('Щепки', 'По ' + power('Chips') + ' двум соседям ящика');
    if (rank.ReturnHit) info('На возврате', power('ReturnHit') + ' ближайшему врагу на пути топора');
    if (rank.Barrel) info('Бочка', power('Barrel') + ' первому врагу на пути');
    if (rank.Intercept) info('Перехват', power('Intercept') + ' при первом сближении');
    if (rank.Push) {
      const {uses} = extras.Push, title = byId.Push.name;
      const left = uses - counter('usedPush', title + ' · потрачено за этаж', uses);
      const charges = !uses ? 'Без ограничений' : left ? 'Заряды ' + left + ' → ' + (left-1) : 'Заряды исчерпаны';
      info(title, charges + ' · без расхода хода · урон ' + push + (power('Push') < 0 ? ' при здоровье ' + currentHp : ''));
    }
    if (startWard || ward) info('Синие сердца', [parts([['Доспех',wardCapacity],
      ['Оберег',startWard-beer-wardCapacity], ['Пиво',beer]]), exhausted ? 'запас потрачен' : '', ...added].filter(Boolean).join(' · '));
    if (rank.Roll) {
      const {uses, power} = feats.Roll[rank.Roll-1];
      info('Перекат', 'Врагов в ряд · ' + power + ' · за этаж ' + (uses || 'без ограничений') +
        (rank.Roll >= 2 ? ' · оглушение соседних лучников и магов на 1 ход' : ''));
    }
    if (guardian) info('Щит', 'Блоки ' + blocks + '/' + maxBlocks +
      (blockPower === Infinity ? ' · полное поглощение' : ' · поглощение за блок ' + blockPower) + ' · ответ ' + reflection);
    if (rank.Lure) {
      const shots = [lureRule.arrows && 'стрелы', lureRule.magic && 'магию'].filter(Boolean).join(' и ');
      info('Щитов на земле', groundShields + (lureRule.barrier ? ' · преграждают путь' : ' · проход открыт'));
      info('Приманка', shots ? 'Перехватывает ' + shots : 'Пропускает снаряды');
    }
    if (rank.Call) info('Зов щита', callRule.uses ? 'Возвратов за этаж ' + callRule.uses : 'Возврат без ограничений');
    if (rank.Thorns) info('Шипы', power('Thorns') + ' соседу при блоке');
    if (rank.Chime) info('Звон стали', 'За потерю ' + (rank.Chime === 4 ? 'любого' : 'последнего') +
      ' синего сердца · отдельный ответ ' + chimeDamage + ' · осталось ' + (chimeLimit-chimeUsed));
    if (berserker) info('Получаемый урон', '×' + v['berserker.penalty'] +
      (guard ? ' · Стойкость −' + guard + ' · осталось ударов ' + guardLeft : '') + (crowd ? ' · Теснота −' + crowd : ''));
    if (shieldRune || cover) info('До брони', [shieldRune ? 'Руна щита −' + shieldRune : '',
      cover ? 'Заслон −' + cover : ''].filter(Boolean).join(' · '));
    if (ally) info(ally.name + ' · ур. ' + ally.level, 'Здоровье ' + ally.hp + ' · атака ' + ally.damage +
      (ally.armor ? ' · броня ' + ally.armor : '') + ' · интервал призыва ' + ally.cooldown);
    if (ally?.id === 'archer') info('Лучник', 'Нож ' + ally.knife + ' · стрелы ' + ally.arrows + '/' + ally.limit +
      ' · дальность 2–' + ally.range);
    if (ally?.id === 'roger') info('Следующая карта «Сила Роджера»', rogerPreview(ally.level,b.roger));
    if (entryHeal) info('Лечение при спуске', entryHeal === hp ? 'Полное' : 'До ' + entryHeal);
    if (killHeal) info('Лечение за убийство', '+' + killHeal);

    return {floor, path, boss, endless, hp, currentHp, melee, melee2, throw:thrown, fist, canThrow, range,
      targetBonus:healthy=>power(healthy?'Pierce':'Finish')-target,
      ward, wardCapacity, startWard, wardLimit, blocks, maxBlocks, blockPower, reflection, push,
      guardLeft, grit, cry, pressDamage, pressRank:rank.Press, wall, wallPower:power('Wall'), wallRank:rank.Wall,
      gatherRange:power('Gather'), gatherCrates:rank.Gather === 3, groundShields, splitDamage, powerTurns, immuneTurns,
      killHeal, firstKillHeal, entryHeal, agility, speed, ally, extras, growthBonus,
      ranks:rank,cheat,thor,thunder,runes,deep,details, effects, situation, warnings, receive, take};
  }

  return {compute, defaults, limits, maxHealth, gifts, gear, archerStats, rogerPreview, hit:(input, damage, kind) => compute(input).take(damage, kind)};
})();
