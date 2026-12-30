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

// Игра экспортирует одну строку на растущий талант. Ранг меняет силу, число зарядов постоянно.
const legacy = Object.fromEntries(allTalents.filter(t=>t.icon>=50 && t.icon<=54).map(t=>[t.id,t.ranks[0]]));
function legacyDescription(id, rank) {
  const {template, power, uses}=ExpeditionData.feats[id][0];
  return template.replaceAll('{0}',String(Math.min(2147483647,power*Number(rank)))).replaceAll('{1}',String(uses));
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
    if (!t || !Number.isInteger(rank) || rank < 0 || rank > (legacy[id] ? 2147483647 : t.ranks.length)) return false;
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
