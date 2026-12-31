'use strict';

// Срез одного этажа. Правила из MSManager, FlatHexGrid, RunFloors, Allies и FieldEvents.
// Номер раскладки локальный. У Unity помимо сетки есть глобальный Random и история забега.
const Floors = (() => {
  const {waves, stats, tuning: t, events, allies, names} = waveData;
  const width = 11, height = 8, size = width * height, start = 3;
  const bosses = {20:'boss', 50:'frost', 100:'fire'};
  const objectNames = {abyss:'Бездна', rock:'Скала', glacier:'Ледяная глыба', crate:'Ящик', runePower:'Руна удара',
    runeShield:'Руна щита', ice:'Тонкий лёд', horn:'Боевой рог', chain:'Цепь люстры',
    barrel:'Бочка', forge:'Кузница', bjorn:names.bjorn, prisoner:'Пленный лучник', roger:names.roger};
  const options = [
    ['abyss','Пропасти','С 5-го этажа. С 10-го остаются три прохода, с 15-го два.'],
    ['rock','Скалы','С 4-го этажа, если уже собрано три находки.'],
    ['crate','Ящики','С 2-го этажа. Первый ящик стоит в одном шаге.'],
    ['runes','Руны','По одной на нечётных этажах с 3-го, кроме этажей с парой.'],
    ['pair','Парные руны','С '+t['field.pairStart']+'-го через каждые '+t['field.pairEvery']+' этажей, если разрешены руны.'],
    ['barrel','Бочки','До двух бочек. На '+t['ach.FieldBarrel.floor']+'-м первая гарантирована.'],
    ['ice','Тонкий лёд','С '+t['ach.FieldIce.floor']+'-го этажа. В первый раз гарантирован.'],
    ['horn','Боевой рог','После убийства двух врагов одним замахом Берсерка с '+t['ach.FieldHorn.floor']+'-го этажа. Делит шанс появления со льдом и люстрой.'],
    ['chain','Люстра','С '+t['ach.FieldChandelier.floor']+'-го этажа. Урон растёт вместе с добавкой к здоровью врагов.'],
    ['forge','Кузница','После квеста «Искры летят» с '+events.forge[0]+'-го этажа.'],
    ['rare','Редкие враги','С '+t['rare.first']+'-го этажа. До '+t['rare.max']+' за волну.'],
    ['bjorn','Бьёрн','Встреча с викингом в окружении четырёх врагов.'],
    ['prisoner','Пленный лучник','Встреча с пленником и цепным псом.'],
    ['roger','Роджер','При встрече без кости Роджер сражается против героя.'],
    ['bone','Кость ярла','С костью встреча с Роджером мирная.',false],
    ['decor','Декор','Рисунки на свободных клетках не меняют пути и состав волны.']
  ].map(([id,name,description,enabled=true]) => ({id,name,description,default:enabled}));
  const defaults = Object.fromEntries(options.map(o => [o.id,o.default]));

  // В игре нечётный столбец поднят на полклетки. Нумерация снизу вверх.
  const cells = Array.from({length:size}, (_,i) => ({x:i%width,y:Math.floor(i/width)}));
  const ids = cells.map((_,i) => i);
  const id = ({x,y}) => y * width + x;
  const position = i => ({...cells[i]});
  function distance(a,b) {
    const dx = b.x-a.x, dz = b.y-Math.floor(b.x/2) - a.y+Math.floor(a.x/2);
    return (Math.abs(dx)+Math.abs(dz)+Math.abs(dx+dz))/2;
  }
  const fromStart = cells.map(cell => distance(cells[start],cell));
  const adjacent = cells.map(({x,y}) => {
    const up = y + (x & 1);
    return [[x,y+1],[x,y-1],[x-1,up],[x+1,up],[x-1,up-1],[x+1,up-1]]
      .filter(([a,b]) => a>=0 && a<width && b>=0 && b<height).map(([a,b]) => b*width+a);
  });
  const neighbors = cell => adjacent[id(cell)].map(position);

  // Совместимый с System.Random(int) поток чисел для геометрии и отдельного плана находок.
  function random(seed) {
    const max = 2147483647;
    const a = new Int32Array(56);
    let m = 161803398 - Math.min(max,Math.abs(seed|0)), k = 1;
    a[55] = m;
    for (let i=1;i<55;i++) {
      const j = (21*i)%55;
      a[j] = k;
      k = (m-k)|0;
      if (k<0) k += max;
      m = a[j];
    }
    for (let pass=0;pass<4;pass++) {
      for (let i=1;i<=55;i++) {
        a[i] -= a[1+(i+30)%55];
        if (a[i]<0) a[i] += max;
      }
    }
    let i=0, j=21;
    return limit => {
      i = (i%55)+1;
      j = (j%55)+1;
      let n = (a[i]-a[j])|0;
      if (n === max) n--;
      if (n<0) n += max;
      a[i] = n;
      return Math.floor(n*(1/max)*limit);
    };
  }
  const pick = (list,rng) => list[rng(list.length)];
  const draw = (list,rng) => list.splice(rng(list.length),1)[0];
  const shuffle = (list,rng) => list.map(cell=>[cell,rng(2147483647)])
    .sort((a,b)=>a[1]-b[1]).map(([cell])=>cell);

  // Боссы всегда одни. После 100-го повторяется только состав, прибавки рассчитываются заново.
  const wave = floor => floor <= 100 ? floor : 91 + (floor-101)%9;
  const enemyCount = floor => bosses[floor] ? 1 : waves[wave(floor)][0];
  const cumulative = [0];
  for (let f=1; f<=109; f++) cumulative.push(cumulative[f-1]+enemyCount(f));
  function killsBefore(floor) {
    if (floor <= 101) return cumulative[floor-1];
    const n = floor-101;
    return cumulative[100+n%9] + Math.floor(n/9)*(cumulative[109]-cumulative[100]);
  }

  function roster(floor) {
    const [count,ii,iii,tank,archer,mage,killer,brute,tank2,archer2] = waves[wave(floor)];
    const soldiers = count - [tank,archer,mage,killer,brute,tank2,archer2].filter(Boolean).length;
    const list = [];
    function add(type,rank) {
      if (rank) list.push({type,rank});
    }
    add('archer',archer);
    if (floor<=100) add('archer',archer2);
    add('mage',mage);
    for (let remaining=soldiers;remaining>0;remaining--) {
      add('warrior', remaining<=iii ? 3 : remaining<=iii+ii ? 2 : 1);
    }
    if (floor>100) add('warrior',archer2);
    add('killer',killer);
    add('tank',tank);
    add('tank',tank2);
    add('brute',brute);
    return list;
  }

  function healthBonus(floor) {
    if (floor<=20) return 0;
    if (floor<=100) return waves[floor][10];
    return Math.max(0,waves[99][10]-2)+Math.floor((floor-101)/3);
  }

  function lampDamage(floor) {
    // Передышка после Владыки снижает здоровье врагов, сохраняя силу люстры с 99-го этажа.
    const bonus = Math.max(0,healthBonus(floor),floor>100 ? healthBonus(99) : 0);
    const percent = Math.max(0,Math.min(100,t['field.lampHpPercent']));
    return t['field.lampDamage']+Math.floor(bonus*percent/100);
  }

  function enemy(floor,type,rank) {
    const key = type === 'boss' ? bosses[floor] : type;
    const special = type === 'boss' || type === 'hound';
    const code = type === 'roger' ? 'warrior.2' : (type === 'mage' ? 'mag' : type)+'.'+rank;
    let [hp,damage] = stats[special ? key : code];
    if (!special && floor>20) {
      const row = waves[Math.min(99,floor)];
      hp += healthBonus(floor);
      damage += floor>100 ? Math.max(0,row[11]-2)+Math.floor((floor-101)/20) : row[11];
    }
    const unit = {name:names[key],type,rank,hp,damage,rare:false};
    if (type === 'boss') {
      unit.maxHp = hp;
      unit.phase = Object.fromEntries(Object.entries(t).filter(([id])=>id.startsWith(key+'.'))
        .map(([id,value])=>[id.slice(key.length+1),value]));
    }
    if (type === 'hound') Object.assign(unit,{range:t['hound.range'],splash:t['hound.splash']});
    if (type === 'archer') unit.range = t['archer.range'];
    if (type === 'mage') unit.range = t['mag.range'];
    if (type === 'brute') unit.chargedDamage = damage*t['brute.factor'];
    if (type === 'killer') unit.steps = t['killer.steps'];
    return unit;
  }

  function promote(unit) {
    unit.rare = true;
    unit.hp += t['rare.health'];
    if (unit.type === 'killer') unit.steps += t['rare.extraStep'];
    if (unit.type === 'tank') unit.armor = t['rare.armour'];
    if (unit.type === 'warrior') unit.boneRange = t['rare.boneRange'];
    if (unit.type === 'mage') unit.leech = t['rare.leech'];
    if (unit.type === 'archer') unit.firstShots = 2;
    if (unit.type === 'brute') unit.push = 1;
  }

  // Добавление любой непроходимой клетки должно оставлять всю остальную землю связной.
  function canBlock(blocked,candidate) {
    const seen = new Uint8Array(size);
    const queue = [start];
    seen[start] = 1;
    for (let i=0; i<queue.length; i++) {
      for (const n of adjacent[queue[i]]) {
        if (n !== candidate && !seen[n] && !blocked.has(n)) {
          seen[n] = 1;
          queue.push(n);
        }
      }
    }
    return queue.length === size-blocked.size-1;
  }

  function chasm(board) {
    const {floor,options:o,exit,grid,place,blocked} = board;
    if (floor<5 || !o.abyss) return;
    const groups = floor<10 ? 2 : floor<15 ? 3 : 4;
    const limit = Math.floor(size * (groups===4 ? .28 : .20));
    const clusterSize = () => groups + 1 + grid(2);
    let budget = 0;
    for (let i=0;i<groups && budget<limit;i++) budget = Math.min(limit,budget+clusterSize());
    const available = new Set(ids.filter(i => i!==id(exit) && fromStart[i]>1));
    function dig(i) {
      if (blocked.size>=budget || !available.delete(i) || !canBlock(blocked,i)) return false;
      place(i,'abyss');
      return true;
    }
    if (groups>=3) {
      const row = 3+grid(height-5);
      const bridges = [1+grid(3),7+grid(3)];
      if (groups===3) bridges.push(5);
      for (let x=0;x<width;x++) {
        if (bridges.includes(x)) {
          for (let y=row-1;y<=row+1;y++) available.delete(y*width+x);
        } else dig(row*width+x);
      }
    }
    while (available.size && blocked.size<budget) {
      const front = [pick([...available],grid)];
      let remaining = clusterSize();
      while (front.length && remaining && blocked.size<budget) {
        const i = draw(front,grid);
        if (!dig(i)) continue;
        remaining--;
        for (const n of adjacent[i]) if (available.has(n) && !front.includes(n)) front.push(n);
      }
    }
  }

  function chooseMeeting({floor,options:o,gear,rng}) {
    if (floor>100 || o.fresh) return null;
    function available(kind) {
      const [first,last,limit] = events[kind];
      return o[kind==='archer'?'prisoner':kind] && kind!==gear.ally && first<=floor && floor<=last &&
        (!limit || (o.meetings?.[kind] || 0)<limit);
    }
    const forge = available('forge') && rng(100)<events.forge[4];
    if (forge && events.forge[5]) return 'forge';
    if (floor>=t['rescue.first'] && rng(100)<t['rescue.chance']) {
      let total = 0, choice = null;
      for (const kind of ['bjorn','archer','roger']) {
        const weight = events[kind][3];
        if (!available(kind) || weight<=0) continue;
        total += weight;
        if (rng(total)<weight) choice = kind;
      }
      if (choice) return choice;
    }
    return forge ? 'forge' : null;
  }

  function encounter(board) {
    const {floor,rng,options:o,free,blocked,place,spawn} = board;
    const kind = chooseMeeting(board);
    if (!kind || kind==='forge') return kind;
    for (const centre of shuffle([...free].filter(i => fromStart[i]>=5),rng)) {
      const ring = shuffle(adjacent[centre].filter(i=>free.has(i)),rng);
      if (ring.length<4 || !canBlock(blocked,centre) ||
          !ring.some(i => adjacent[i].some(n => ring.includes(n)))) continue;
      if (kind==='roger' && !o.bone) {
        spawn(centre,enemy(floor,'roger',0),true);
        return 'hostileRoger';
      }
      if (kind==='bjorn') {
        place(centre,'bjorn',{hp:t['rescue.vikingHealth'],damage:t['rescue.vikingDamage']});
        for (const cell of ring.slice(0,4)) {
          spawn(cell,enemy(floor,pick(['warrior','tank','killer'],rng),1+rng(3)),true);
        }
      } else if (kind==='archer') {
        place(centre,'prisoner');
        spawn(ring[0],enemy(floor,'hound',0),true);
      } else place(centre,'roger');
      return kind;
    }
    return null;
  }

  function spawnWave({floor,options:o,enemies,free,spawn,grid,rng}) {
    let rare = 0;
    for (const {type,rank} of roster(floor)) {
      const ranged = type==='archer' || type==='mage';
      const candidates = [...free].filter(i => fromStart[i]>=(ranged ? 4 : 3));
      const distant = candidates.filter(i => fromStart[i]>=4);
      const nearest = Math.min(...candidates.map(i=>fromStart[i]));
      const pool = (!enemies.length && !ranged) || !distant.length
        ? candidates.filter(i => fromStart[i]===nearest) : distant;
      if (!pool.length) throw new Error('Волна не помещается на поле.');
      const unit = enemy(floor,type,rank);
      if (o.rare && floor>=t['rare.first'] && rare<t['rare.max'] && rng(100)<t['rare.chance']) {
        promote(unit);
        rare++;
      }
      spawn(pick(pool,grid),unit);
    }
  }

  // Поиск предметов не использует случайные числа сетки и волны.
  function landscape({floor,options:o,free,blocked,loot,place}) {
    if (floor<2) return;
    function nearBridge(i) {
      const {x,y} = cells[i];
      if (!x || x===width-1) return false;
      for (let r=y-1; r<=y+1; r++) {
        const tile = r*width+x;
        if (!blocked.has(tile) && blocked.has(tile-1) && blocked.has(tile+1)) return true;
      }
      return false;
    }
    let available = [...free].filter(i=>!nearBridge(i));
    function tryPlace(kind,min,max) {
      const choices = available.filter(i=>fromStart[i]>=min && fromStart[i]<=max &&
        (kind==='rock' || cells[i].y>0));
      while (choices.length) {
        const cell = draw(choices,loot);
        if (!canBlock(blocked,cell)) continue;
        place(cell,kind);
        available = available.filter(i=>distance(cells[i],cells[cell])>=2);
        return true;
      }
      return false;
    }
    if (o.crate && !tryPlace('crate',floor===2?1:2,floor===2?1:4)) tryPlace('crate',1,size);
    if (o.runes && floor%2) tryPlace(loot(2)?'runeShield':'runePower',2,6);
    if (o.rock && floor>=4) {
      const count = floor<10 ? 3 : floor<15 ? 2 : 1;
      for (let i=0;i<count;i++) if (!tryPlace('rock',2,size)) break;
    }
  }

  function decorate({free,floor,options:o,decor}) {
    if (!o.decor) return;
    const rng = random(floor*53+size);
    let choices = [...free];
    for (let i=0;i<6 && choices.length;i++) {
      const cell = pick(choices,rng);
      choices = choices.filter(n => distance(cells[cell],cells[n])>=3);
      decor.push({...cells[cell],variant:(floor%6+i*5)%6,flip:!!rng(2)});
    }
  }

  // Связная область люстры начинается с соседа цепи, предпочтительно занятого врагом.
  function lampArea({blocked,exit,rng,enemies},chain) {
    const taken = new Set([...blocked,id(exit),chain]);
    const candidates = shuffle(adjacent[chain].filter(i=>!taken.has(i)),rng);
    const first = candidates.find(i=>enemies.some(e=>id(e)===i)) ?? candidates[0];
    if (first===undefined) return [];
    const front = [first], area = [], count = 1+rng(6);
    while (area.length<count && front.length) {
      const tile = draw(front,rng);
      taken.add(tile);
      area.push(position(tile));
      for (const next of adjacent[tile]) if (!taken.has(next) && !front.includes(next)) front.push(next);
    }
    return area;
  }

  function field(board,meeting) {
    const {floor,options:o,rng,objects,free,blocked,danger,place} = board;
    function take(kind,interior=false,away=null) {
      const choices = shuffle([...free].filter(i => {
        const {x,y} = cells[i];
        return !danger.has(i) && (!interior || (x>0 && x<width-1 && y>0 && y<height-3));
      }),rng);
      // Как в FieldLayout.Take, разделяем пару и стараемся поставить предметы в трёх шагах.
      function score(i) {
        const near = away && distance(cells[i],away)<2 ? 100 : 0;
        const tie = away && fromStart[i]===fromStart[id(away)] ? 20 : 0;
        return near+tie+Math.abs(fromStart[i]-3);
      }
      choices.sort((a,b)=>score(a)-score(b));
      const cell = choices.find(i=>kind==='horn' || canBlock(blocked,i));
      if (cell===undefined) return null;
      const data = {};
      if (kind==='chain') {
        data.area = lampArea(board,cell);
        if (!data.area.length) return null;
        data.area.forEach(c => danger.add(id(c)));
        data.damage = lampDamage(floor);
      }
      if (kind==='ice') data.damage = t['field.iceDamage'];
      if (kind==='barrel') data.range = t['field.barrelRange'];
      return place(cell,kind,data);
    }
    if (meeting==='forge') take('forge');
    const firstPair = t['field.pairStart'], gap = t['field.pairEvery'];
    if (o.runes && o.pair && floor>=firstPair && gap>0 && (floor-firstPair)%gap===0) {
      const first = objects.find(obj=>obj.type.startsWith('rune')) || take('runePower');
      const second = first && take('runeShield',false,first);
      if (second) {
        const near = fromStart[id(first)] < fromStart[id(second)];
        for (const [rune,shield] of [[first,near],[second,!near]]) {
          rune.type = shield ? 'runeShield' : 'runePower';
          rune.name = objectNames[rune.type];
          rune.paired = true;
        }
      }
    }
    if (!meeting || meeting==='hostileRoger') {
      const ice = t['ach.FieldIce.floor'], lamp = t['ach.FieldChandelier.floor'];
      let roll = rng(100);
      const hits = key => (roll-=t['field.'+key+'Chance'])<0;
      if (o.ice && floor>=ice && floor!==lamp && (floor===ice || hits('ice'))) take('ice',true);
      else if (o.chain && floor>=lamp && (floor===lamp || hits('lamp'))) take('chain',true);
      else if (o.horn && !o.fresh && floor>=t['ach.FieldHorn.floor'] && hits('horn')) take('horn',true);
    }
    const barrel = t['ach.FieldBarrel.floor'], chance = t['field.barrelChance'];
    if (o.barrel && (!o.fresh || floor>=barrel) && (floor===barrel || rng(100)<chance)) {
      const first = take('barrel');
      if (first && rng(100)<chance) take('barrel',false,first);
    }
  }

  function summon({gear,options:o,rng,free}) {
    const type = gear.ally, index = ['bjorn','archer','roger'].indexOf(type);
    if (o.fresh || index<0) return null;
    const pool = [...free].filter(i=>fromStart[i]===2);
    const tile = pick(pool.length ? pool : [...free].filter(i=>fromStart[i]===1),rng);
    if (tile===undefined) return null;
    free.delete(tile);
    const level = Math.max(1,Math.min(5,Math.trunc(gear.allyLevel)||1));
    const [health,power,armor,cooldown] = allies['ally.'+index+'.'+level];
    const upgrades = type==='roger' ? Math.max(0,Math.trunc(gear.rogerUpgrades)||0) : 0;
    return {...cells[tile],type,name:names[type==='archer'?'allyArcher':type],level,
      hp:health+upgrades*t['roger.hp'],damage:power+upgrades*t['roger.damage'],
      armor,cooldown,range:type==='archer'?t['rescue.archerRange']:1,
      ...(type==='archer'?{arrows:Math.max(0,Math.min(t['rescue.archerArrows'],
        Math.trunc(gear.allyArrows??t['rescue.archerArrows'])))}:{})};
  }

  // Срез перед выбранным ходом. Выбор испытания не расходует генератор самой расстановки.
  function trial(board,seed) {
    const {floor,options,enemies,objects} = board;
    const interval = t['deep.trialEvery'];
    if (floor <= 100 || (floor-100)%interval) return null;
    const kind = ['Bearer','Rain','Hunt'][((floor-100)/interval-1)%3];
    const carrier = enemies.filter(e=>e.type==='warrior' && !e.extra)
      .sort((a,b)=>a.rare-b.rare || id(a)-id(b))[0];
    if (kind === 'Bearer') return {kind,carrier,name:'Знаменосец',shield:t['deep.shield']};
    const period = t[kind==='Hunt'?'deep.huntEvery':'deep.rainEvery'];
    const turn = Math.max(1,Math.trunc(options.trialTurn || (kind==='Hunt'?period:period+1)));
    if (kind==='Hunt') return {kind,carrier,name:'Великая охота',period,turn,steps:turn%period?1:2};

    const rain = [], power = enemy(floor,'warrior',3).damage;
    if (turn>1 && (turn-1)%period===0) {
      const rng = random(seed^turn);
      const blocked = new Set(objects.filter(o=>['rock','abyss','barrel','chain','forge','crate','bjorn','prisoner','roger'].includes(o.type)).map(id));
      const occupied = enemies.map(id);
      const exits = adjacent[start].filter(i=>!blocked.has(i)&&!occupied.includes(i));
      const safe = exits.length ? pick(exits,rng) : start;
      const pool = ids.filter(i=>i!==safe && i!==start && !blocked.has(i));
      if (safe!==start) rain.push(position(start));
      const targets = occupied.filter(i=>pool.includes(i));
      if (targets.length && rain.length<t['deep.rainCells']) {
        const target = pick(targets,rng);
        rain.push(position(target));
        pool.splice(pool.indexOf(target),1);
      }
      while (pool.length && rain.length<t['deep.rainCells']) rain.push(position(draw(pool,rng)));
    }
    return {kind,name:'Огненный дождь',power,period,turn,rain};
  }

  function generate(floor,seed=1,settings={},gear=settings.gear || {}) {
    if (!Number.isInteger(floor) || floor<1 || floor>2147483647) throw new RangeError('Неверный номер этажа.');
    const options = {...defaults,...settings};
    const gridSeed = (Math.imul(floor,0x45d9f3b) ^ seed) & 0x7fffffff;
    const grid = random(gridSeed), loot = random(gridSeed ^ 0x2165), rng = random(gridSeed ^ 0x57ab918);
    const exit = {x:1+2*rng(5), y:height-1}, player = position(start);
    const free = new Set(ids.filter(i=>i!==start && i!==id(exit)));
    const blocked = new Set(), danger = new Set(), enemies = [], objects = [], decor = [];
    function place(i,type,data={}) {
      free.delete(i);
      if (type!=='horn') blocked.add(i);
      const obj = {...cells[i],type,name:objectNames[type],...data};
      objects.push(obj);
      return obj;
    }
    function spawn(i,unit,extra=false) {
      free.delete(i);
      enemies.push(Object.assign(unit,cells[i],{extra}));
    }
    const board = {floor,options,gear,grid,loot,rng,exit,free,blocked,danger,enemies,objects,decor,place,spawn};
    const boss = !!bosses[floor];
    let meeting = null;
    if (boss) {
      spawn(4*width+5,enemy(floor,'boss',0));
      if (floor===50) {
        [[2,1],[3,3],[7,5],[8,2]].forEach(([x,y],variant)=>{
          place(id({x,y}),'glacier',{variant});
        });
      }
    }
    else {
      chasm(board);
      meeting = encounter(board);
      spawnWave(board);
      landscape(board);
      decorate(board);
      field(board,meeting);
    }
    const ally = summon(board);
    return {floor,seed,gridSeed,width,height,player,exit,boss,meeting,ally,enemies,objects,trial:trial(board,gridSeed),
      decor:decor.filter(cell=>free.has(id(cell)) && !danger.has(id(cell)))};
  }

  return {generate,options,enemyCount,killsBefore,distance,neighbors};
})();
