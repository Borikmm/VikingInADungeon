'use strict';

// Состояние на входе на этаж. Репетиция раздач не запускает бой и не читает профиль.
const Rewards = (() => {
  const {values, cards} = ExpeditionData;
  const bosses = [20, 50, 100];
  const permanent = ['edge','heart','armor','roger'];
  const temporary = ['ward','strike','dash','power'];
  const heal = {heal2:'reward.heal', heal3:'reward.healLarge', heal4:'reward.healDeep'};
  const tiers = ['common','unusual','rare','epic','legendary'];

  function count(floor) {
    if (!Number.isSafeInteger(floor) || floor < 1) throw new RangeError('Требуется целый этаж от 1');
    return floor - 1 - Number(floor > 4) - bosses.filter(b => b < floor).length;
  }

  // Отдельные последовательности для раздачи, решений и условных ранений.
  function random(seed) {
    let s = 2166136261;
    for (const c of String(seed)) s = Math.imul(s ^ c.charCodeAt(0), 16777619);
    return () => {
      s = (s + 0x6d2b79f5) | 0;
      let n = Math.imul(s ^ (s >>> 15), 1 | s);
      n ^= n + Math.imul(n ^ (n >>> 7), 61 | n);
      return ((n ^ (n >>> 14)) >>> 0) / 4294967296;
    };
  }

  function pick(pool, weight, rng) {
    const weights = pool.map(weight);
    let roll = rng() * weights.reduce((sum,w) => sum + w, 0);
    for (let i=0; i<pool.length; ++i) {
      roll -= weights[i];
      if (roll < 0) return pool[i];
    }
    throw new Error('В раздаче нет карт с положительным весом');
  }

  function regular(id, bonuses) {
    const {name,tier} = cards[id];
    let weight = values['draw.' + tiers[tier-1]];
    if (id === 'armor' || id === 'ward') {
      weight = Math.max(1, Math.floor(weight * values['draw.' + id] / 100));
    }
    return {id,name,kind:'regular',rank:permanent.includes(id) ? bonuses[id] + 1 : 1,
      rarity:classes[tier-1],weight};
  }

  function available(f, build, options) {
    const pool = [];
    for (const t of allTalents) {
      const {id,path,group} = t;
      if (t.planned && !options.planned || path !== 'None' && path !== build.path) continue;
      const current = build.ranks.get(id) || 0;
      if (current >= t.ranks.length || build.blocker(t)) continue;
      if (id === 'speed' && f < 5 || group === 1 && f < 9 || group === 2 && f < 17) continue;
      if (id === 'Barrel' && !options.barrelUnlocked && f < values['ach.FieldBarrel.floor']) continue;
      const {rarity,weight} = t.ranks[current];
      pool.push({id,name:t.name,kind:'talent',rank:current+1,rarity,weight,planned:!!t.planned});
    }
    return pool;
  }

  // VikingRewardsManager.AddUpgrades, TalentOffers.Replace и Deal. Карты берутся без возврата.
  function deal(f, state, rng, rejected = []) {
    const {build, bonuses:b, gear, options, maxHp, missing} = state;
    const limits = Stats.limits(f);
    const count = 3 + Number(f>20 || !!options.bossReward) + Number(gear.temple>0);
    const offers = [], ordinary = [], talents = available(f,build,options);
    const card = id => regular(id,b);
    if (f > 100) {
      offers.push(card('edge'),card('heart'));
    } else {
      if (b.edge < limits.edge) ordinary.push(card('edge'));
      if (b.heart < limits.heart) ordinary.push(card('heart'));
    }
    if (b.armor < Math.min(maxHp, limits.armor)) ordinary.push(card('armor'));
    if (missing > recovery(f,maxHp)) {
      ordinary.push(card(f>20 ? 'heal4' : [6,10,14,18].includes(f) ? 'heal3' : 'heal2'));
    }
    if (b.armor < maxHp) ordinary.push(card('ward'));
    ordinary.push(card('dash'),card('strike'));

    const slots = count - offers.length;
    for (const old of rejected) {
      if (talents.length + ordinary.length <= slots) break;
      const pool = old.kind === 'talent' ? talents : ordinary;
      const index = pool.findIndex(c => c.id === old.id);
      if (index >= 0) pool.splice(index,1);
    }
    for (let i=0; i<slots; i++) {
      const guaranteed = f%5 === 0 && i < 3;
      const talent = talents.length && (!ordinary.length || guaranteed || rng()*100 < values['draw.talent']);
      const pool = talent ? talents : ordinary;
      if (!pool.length) break;
      const drawn = pick(pool,c=>c.weight,rng);
      offers.push(drawn);
      pool.splice(pool.indexOf(drawn),1);
    }
    if (offers.length < count) offers.push(card('gold'));
    if (offers.length < count) offers.push(card('power'));
    if (gear.ally === 'roger') offers.push(card('roger'));
    return {offers,alternatives:talents.length + ordinary.length > 0};
  }

  // Гипотеза о выборе игрока. Редкость уже учтена в раздаче и не умножается повторно.
  // В кампании чаще берём постоянные усиления, при нехватке здоровья предпочитаем лечение.
  function preference(c, state, f) {
    const {missing,maxHp,bonuses} = state;
    if (c.kind === 'talent') return byId[c.id].path === 'None' ? 5 : 8;
    if (heal[c.id]) return missing * 2 >= maxHp ? 16 : 3;
    if (c.id === 'edge' || c.id === 'heart') {
      if (f <= 100) return 9;
      // Ориентир из Tests/Balance/Run.cs, план Front, с учётом уже взятых заточек.
      const n = f - 100;
      const target = values['reward.edgeCap'] + Math.min(n, 7 + Math.floor(n / 3));
      const wanted = bonuses.edge < target ? 'edge' : 'heart';
      return c.id === wanted ? 42 : 5;
    }
    if (c.id === 'armor') return 8;
    if (c.id === 'roger') return 3;
    return 1;
  }

  function recovery(f,hp) {
    return f > 100 ? Math.ceil(hp/2) : 0;
  }

  function health(state) {
    const {build,gear,bonuses,kills} = state;
    const rank = build.ranks.get('Giant');
    const extra = rank ? forecast('Giant',rank,kills.Giant).bonus : 0;
    return Stats.maxHealth(gear,build.path,bonuses.heart,extra);
  }

  // Для больших номеров этажей храним одну страницу предложений и все смены рангов.
  // Контрольные точки дают браузеру отрисовать поле, не меняя последовательность карт.
  function* iterate(floor, seed=1, options={}) {
    const normalCount = count(floor);
    const gear = options.gear || {};
    const draw = random('draw:'+seed), decide = random('pick:'+seed), wounds = random('hurt:'+seed);
    const build = buildState(), history = [], firstTaken = {};
    const bonuses = {edge:0,heart:0,armor:0,roger:0,ward:0,strike:0,dash:0,power:0};
    const kills = {Giant:0,Hunger:0};
    const state = {build,gear,options,bonuses,kills,missing:0};
    const page=options.page, progress=[];
    let rows=0;
    function record(row){
      if (!page) { history.push(row); return; }
      if (row.kind!=='regular') progress.push(row);
      if (page.filter!=='all' && row.kind!==page.filter) return;
      if (rows>=page.start && rows<page.start+page.size) history.push(row);
      rows++;
    }
    let rerollFloor = null;
    for (let f=1; f<floor; f++) {
      if (page && f%4096===0) yield f;
      const enemies = Floors.enemyCount(f);
      for (const id of Object.keys(kills)) if (build.ranks.has(id)) kills[id] += enemies;
      state.maxHp = health(state);
      // Учитываем только возможную недостачу сердец для проверки карт лечения.
      // Условный бой описывает выжившего героя. Это не прогноз успешности вылазки.
      const lost = f === 1 || wounds() < 0.55 ? 0 : 1 + Math.floor(wounds()*Math.min(enemies,3));
      const healed = bonuses.strike * values['reward.strikeHeal'];
      state.missing = Math.min(state.maxHp-1, Math.max(0,state.missing + lost - healed));
      for (const id of temporary) bonuses[id] = 0;
      if (bosses.includes(f)) {
        state.missing = 0;
        continue;
      }
      if (f === 4) {
        const offers = Object.values(paths).map(({id,name})=>({id,name,kind:'path',rank:0,rarity:null}));
        const randomPath = offers[Math.floor(decide()*offers.length)];
        const chosen = options.path ? offers.find(o=>o.id===options.path) : randomPath;
        if (!chosen || !build.choose(chosen.id)) throw new RangeError('Неизвестный путь Викинга');
        record({floor:f,...chosen,offers});
        continue;
      }
      let {offers,alternatives} = deal(f,state,draw);
      let rejected;
      const score = c => preference(c,state,f);
      // При храме II один раз ищем усиление пути, если после выбора класса
      // нет ни его таланта, ни постоянного усиления героя, ни срочного лечения.
      if (gear.temple >= 2 && f>4 && !rerollFloor && alternatives && offers.every(c=>score(c)<=5)) {
        rejected = offers;
        offers = deal(f,state,draw,rejected).offers;
        rerollFloor = f;
      }
      const chosen = pick(offers,score,decide);
      const {id,rank} = chosen;
      record({floor:f,...chosen,offers,rejected,missing:state.missing,maxHp:state.maxHp});
      if (chosen.kind === 'talent') {
        if (!build.set(id,rank)) throw new Error('Нельзя взять талант '+id+' на этаже '+f);
        firstTaken[id] ??= f;
      } else if (permanent.includes(id)) bonuses[id]++;
      else if (temporary.includes(id)) bonuses[id] = 1;
      else if (heal[id]) state.missing = Math.max(0,state.missing - values[heal[id]]);
      state.missing = Math.max(0,state.missing - recovery(f,health(state)));
    }
    return {floor,seed,path:build.path,ranks:Object.fromEntries(build.ranks),kills,bonuses,...(page?{progress,rows}:{}),
      history,firstTaken,rerollFloor,count:normalCount,normalCount};
  }

  function generate(floor,seed,options){
    const run=iterate(floor,seed,options);
    let part=run.next();
    while(!part.done)part=run.next();
    return part.value;
  }

  // Порядок важен. «Раскол», взятый до выбора Метателя, остаётся в сборке.
  function apply(result, build) {
    build.reset();
    for (const row of result.progress||result.history) {
      if (row.kind === 'path') build.choose(row.id);
      if (row.kind === 'talent' && !build.set(row.id,row.rank)) {
        throw new Error('Сборка не соответствует карте талантов');
      }
    }
    return build;
  }

  return {count,generate,iterate,apply};
})();
