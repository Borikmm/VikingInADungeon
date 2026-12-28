'use strict';

// Раскладка группирует связки. Линии не задают порядок прокачки.
const layouts = {
  Berserker: [['fury','guard'], ['Crowd','Grit'], ['Press','Overflow'], ['Giant','Hunger']],
  Guardian: [['riposte','bastion'], ['Thorns','Dent'], ['Skin','Chime'], ['Lure','Call']],
  Thrower: [['swing','agility'], ['Pin','Rest'], ['Chips','Bounce'], ['ReturnHit','Hook']],
  None: [['Intercept','Split','Stock','Charge'], ['Roll','Wall','Chase','Disarm'],
         ['Push','Barrel','speed'], ['Pierce','Breath','Gather'], ['Finish','Cover','Retreat']]
};

const growth = {
  Giant: {name:'Кровь великана', step:[10,8,6], power:[1,1,1], cap:[2,4,6], unit:'к здоровью'},
  Hunger: {name:'Голод секиры', step:[24,18], power:[1,1], cap:[2,3], unit:'к урону'}
};

function forecast(id, rank, kills) {
  const {step, cap} = growth[id];
  const limit = cap[rank-1], every = step[rank-1];
  const bonus = Math.min(limit, Math.floor(kills/every)*growth[id].power[rank-1]);
  return {bonus, left: bonus === limit ? 0 : every - kills % every};
}

function growthTalent(id) {
  const {name, step, cap} = growth[id];
  return {id, name, path:'Berserker', group:0, excluded:[], planned:true,
    requirement:'После выбора пути', ranks:step.map((n,i) => ({
      effect:(id==='Giant'?'+1 сердце':'+1 к урону') + ' за каждые ' + n + ' убийств' + (n===24?'а':''),
      description: id === 'Giant'
        ? 'Получаешь полное красное сердце. Максимум здоровья растёт до конца вылазки.'
        : 'Удар и бросок топора становятся сильнее до конца вылазки. Бонус действует на обе цели взмаха.',
      duration:'Предел на этом ранге +' + cap[i]
    }))};
}

function shieldTalent(id, name, levels) {
  return {id, name, path:'Guardian', group:4, excluded:[], planned:true,
    requirement:'После выбора пути', ranks:levels.map(([effect, description, duration]) =>
      ({effect,description,duration}))};
}

const additions = [
  growthTalent('Giant'), growthTalent('Hunger'),
  shieldTalent('Lure', 'Приманка', [
    ['Щит ловит стрелы', 'После каждого блока падает щит. С «Оплотом» первый падает после первого блока, второй после второго. Оба ловят стрелы лучников. Враги могут пройти по ним.', 'До конца вылазки'],
    ['Щит перекрывает путь', 'После каждого блока падает отдельный щит. Каждый из них перехватывает стрелы лучников и выстрелы магов. Враг не может пройти через его клетку.', 'До конца вылазки']
  ]),
  shieldTalent('Call', 'Зов щита', [
    ['Возврат за убийство','Убей врага, пока щит лежит на земле, и щит вернётся к тебе.', '1 раз за этаж'],
    ['Два возврата','Когда убиваешь врага, упавший щит возвращается к тебе.', '2 раза за этаж'],
    ['Ещё один блок','Убийство возвращает упавший щит. Теперь у щита на один блок больше. Вместе с «Оплотом» он выдержит три удара.', '2 возврата за этаж']
  ])
];

// Числа для автономного просмотра. В редакторе их заменяют данные из книги.
const shieldRules = {
  Lure:[{arrows:1,magic:0,barrier:0},{arrows:1,magic:1,barrier:1}],
  Call:[{power:0,uses:1},{power:0,uses:2},{power:1,uses:2}]
};

// Временная редкость только для четырёх предложений GD. У остальных значения из наград.
const classes = ['Обычный','Необычный','Редкий','Эпический','Легендарный'];
for (const t of additions) t.ranks.forEach((r,i)=>{
  r.rarity=classes[2+i];
  r.weight=[32,7,1][i];
});
const allTalents = [...vikingCatalog.talents, ...additions];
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
