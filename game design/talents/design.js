'use strict';

// Раскладка группирует связки. Линии не задают порядок прокачки.
const layouts = {
  Berserker: [['fury','guard'], ['Crowd','Grit'], ['Press','Overflow'], ['Giant','Hunger']],
  Guardian: [['riposte','bastion'], ['Thorns','Dent'], ['Skin','Chime'], ['Lure','Call']],
  Thrower: [['swing','agility'], ['Pin','Rest'], ['Chips','Bounce'], ['ReturnHit','Hook']],
  None: [['Intercept','Split','Stock','Charge'], ['Roll','Wall','Chase','Disarm'],
         ['Push','Barrel','speed'], ['Pierce','Breath','Gather'], ['Finish','Cover','Retreat'],
         ['CheatDeath','Thor']]
};

const classes = ['Обычный','Необычный','Редкий','Эпический','Легендарный'];
const allTalents = vikingCatalog.talents;
const growth = {Giant:'к здоровью', Hunger:'к урону'};

// GD-17. Отдельный макет до внедрения в игру. Не попадает в каталог, раздачу или книгу.
const legacyPlans = {
  HuntSeal: {
    name:'Печать охоты', rarity:'Эпический', power:2, effect:'Удар по отмеченному врагу',
    description:n=>'Печать отмечает врага, у которого в начале боя больше всего здоровья. Когда вы убиваете другого врага оружием, отмеченный получает '+n+' урона.',
    duration:'До 3 ударов за этаж'
  },
  ThunderRing: {
    name:'Громовой круг', rarity:'Эпический', power:2, effect:'Молнии за движение',
    description:n=>'Шагните на три разные клетки. Молнии нанесут по '+n+' урона двум ближайшим врагам. Атаки сохраняют шаги. После разряда круг начинается заново.',
    duration:'До 2 разрядов за этаж'
  },
  SmokeTrail: {
    name:'Дымный след', rarity:'Редкий', power:1, effect:'Защита при отступлении',
    description:n=>'После шага на прошлой клетке до конца ответа врагов остаётся дым. Первая стрела лучника или выстрел мага через него наносит на '+n+' урона меньше. Затем дым исчезает.',
    duration:'До 3 перехватов за этаж'
  },
  ReturnBanner: {
    name:'Знамя возвращения', rarity:'Легендарный', power:3, effect:'Лечение у знамени',
    description:n=>'После трёх ваших убийств загорается знамя на стартовой клетке. Вернитесь к нему до конца боя, чтобы восстановить '+n+' ед. здоровья.',
    duration:'1 лечение за этаж'
  },
  FlameLegacy: {
    name:'Наследие пламени', rarity:'Легендарный', power:3, effect:'Огненные ловушки',
    description:n=>'Первые два врага, убитые вашим оружием, оставляют тлеющие трещины. Вступивший на трещину враг и его соседи получают по '+n+' урона. Союзники в безопасности. Взрыв не создаёт ловушек.',
    duration:'До 2 ловушек на 3 хода за этаж'
  }
};

function legacyDescription(id, rank) {
  const plan=legacyPlans[id];
  return plan.description(BigInt(plan.power)*BigInt(rank));
}

function forecast(id, rank, kills) {
  const {step, cap, power} = ExpeditionData.feats[id][rank-1];
  const bonus = Math.min(cap, Math.floor(kills/step)*power);
  return {bonus, left: bonus === cap ? 0 : step - kills % step};
}

function growthLimit(id, index, kills) {
  const {step, cap, power} = ExpeditionData.feats[id][index];
  return Math.max(60, kills, step * Math.ceil(cap/power));
}

const byId = Object.fromEntries(allTalents.map(t=>[t.id,t]));
const paths = Object.fromEntries(vikingCatalog.paths.map(t=>[t.id,t]));

function buildState() {
  const ranks = new Map();
  let path = null;
  function blocker(t) {
    if (path && t.path !== 'None' && t.path !== path) return path;
    if (t.excluded.includes(path)) return path;
    if (t.group) return allTalents.find(x=>x.id !== t.id && x.group === t.group && ranks.has(x.id))?.id;
    return null;
  }
  function set(id, rank) {
    const t = byId[id];
    if (!t || !Number.isInteger(rank) || rank < 0 || rank > t.ranks.length) return false;
    if (rank === 0) return ranks.delete(id);
    if (blocker(t)) return false;
    if (t.path !== 'None') path = t.path;
    ranks.set(id, rank);
    return true;
  }
  function choose(id) {
    if (!paths[id] || (path && path !== id)) return false;
    path = id;
    return true;
  }
  function leave() {
    for (const id of ranks.keys()) if (byId[id].path !== 'None') ranks.delete(id);
    path = null;
  }
  return {ranks, get path(){return path}, blocker, set, choose, leave,
    reset(){leave();ranks.clear();}};
}
