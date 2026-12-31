'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const {readFileSync} = require('node:fs');
const {join} = require('node:path');
const {runInThisContext} = require('node:vm');

const scripts = ['waves.js','floors.js'].map(file => readFileSync(join(__dirname,file),'utf8'));
const load = ()=>runInThisContext('(()=>{\n'+scripts.join('\n')+'\nreturn {Floors,waveData};})()');
const {Floors,waveData} = load();
const {generate,distance,neighbors,enemyCount,killsBefore} = Floors;
const off = Object.fromEntries(Floors.options.map(o=>[o.id,false]));
const id = ({x,y})=>11*y+x;
const objects = (map,type)=>map.objects.filter(o=>o.type===type);
const pits = map=>objects(map,'abyss').map(id);
const range = n=>Array.from({length:n},(_,i)=>i);

test('Соседи и расстояния всех пар клеток на сетке с поднятыми нечётными столбцами',()=>{
  const cells = range(88).map(i=>({x:i%11,y:Math.floor(i/11)}));
  for (const a of cells) {
    const adjacent = [];
    for (const b of cells) {
      const dx = Math.abs(b.x-a.x);
      const dy = Math.abs(2*(b.y-a.y)+(b.x%2)-(a.x%2));
      const d = Math.max(dx,(dx+dy)/2);
      assert.equal(distance(a,b),d);
      if (d===1) adjacent.push(id(b));
    }
    assert.deepEqual(neighbors(a).map(id).sort((a,b)=>a-b),adjacent);
  }
});

test('Контрольный результат FlatHexGrid.cs с seed сетки 1391645024, лестницей (5,7) и тремя стрелками в начале списка',()=>{
  const m = generate(19,1,{fresh:true,pair:false});
  assert.equal(m.gridSeed,1391645024);
  assert.deepEqual(m.exit,{x:5,y:7});
  assert.deepEqual(pits(m).sort((a,b)=>a-b),[9,10,19,20,21,44,45,46,48,49,50,51,53,54,60,61,66,67,69,70,72,77,78,79]);
  assert.deepEqual(m.enemies.map(id),[40,74,34,55,64,86,29,38]);
  assert.deepEqual(m.objects.filter(o=>['crate','runeShield','rock'].includes(o.type)).map(id),[11,18,27]);
  assert.deepEqual(m,generate(19,1,{fresh:true,pair:false}));
  assert.notDeepEqual(pits(m),pits(generate(19,2)));
  for (const n of [0,-1,1.3,NaN,Infinity,2147483648]) assert.throws(()=>generate(n),RangeError);
});

test('Основные волны, накопленные победы, прибавки и цикл после сотого',()=>{
  const early = [1,2,3,4,4,5,5,6,5,6,7,7,8,7,8,9,9,10,8];
  const cycle = [10,11,9,10,11,10,11,12,10];
  const counts = {};
  let total = 0;
  for (let f=1;f<=149;f++) {
    const boss = [20,50,100].includes(f);
    const expected = boss ? 1 : f<20 ? early[f-1] : f<=99 ? 7+Math.floor((f-21)/25)+f%3 : cycle[(f-101)%9];
    assert.equal(killsBefore(f),total);
    assert.equal(enemyCount(f),expected);
    const map = generate(f,42,off);
    assert.equal(map.enemies.length,expected);
    assert.equal(map.objects.length,f===50?4:0);
    assert.ok(!map.decor.length && !map.ally && !map.meeting);
    total += expected;
    if (boss) continue;
    const hpBonus = f>100 ? 6+Math.floor((f-101)/3) : f<=20 ? 0 : 1+Math.floor((f-21)/10);
    const raised = [32,36,40,42,44,60,64,66,68,72,76,78,80,84,88,90,92,96].includes(f);
    const damageBonus = f>100 ? Math.floor((f-101)/20) : (f>=45)+(f>=75)+raised;
    for (const e of map.enemies) {
      if (f<20) counts[e.type] = (counts[e.type]||0)+1;
      const [hp,damage] = waveData.stats[(e.type==='mage'?'mag':e.type)+'.'+e.rank];
      assert.equal(e.hp,hp+hpBonus);
      assert.equal(e.damage,damage+damageBonus);
    }
    if (f>100) assert.ok(map.enemies.filter(e=>e.type==='archer').length<=1);
  }
  assert.deepEqual(counts,{warrior:52,tank:15,archer:18,mage:10,killer:13,brute:6});
  assert.deepEqual([20,21,50,51,100,101,110].map(killsBefore),[114,115,350,351,824,825,919]);
  assert.equal(killsBefore(9000101),825+94000000);
});

test('Урон растёт до замаха на 80-м этаже, соседние волны сохраняют прежнюю силу',()=>{
  for(const [floor,arrow] of [[79,5],[80,6],[81,5]]){
    const map=generate(floor,42,off);
    assert.equal(map.enemies.find(e=>e.type==='archer'&&e.rank===3).damage,arrow);
    if(floor===80)assert.equal(map.enemies.find(e=>e.type==='brute'&&e.rank===3).chargedDamage,14);
  }
});

test('Урон люстры растёт с добавкой ОЗ и сохраняется при входе в Бездонное подземелье',()=>{
  for (const [floor,seed,damage] of [[18,1,2],[31,7,3],[51,12,4],[71,2,6],[99,8,7],
    [101,3,7],[102,7,7],[109,9,7],[110,7,8],[141,5,14],[1001,4,207],[2147483647,1,479604664]]) {
    const [chain] = objects(generate(floor,seed),'chain');
    assert.equal(chain.damage,damage,'Этаж '+floor);
  }
});

test('Урон люстры учитывает настройки книги и ограничивает процент диапазоном 0–100',()=>{
  const {Floors:copy,waveData:data} = load();
  data.tuning['field.lampDamage'] = 3;
  data.waves[99][10] = 9;
  for (const [percent,damage] of [[-1,3],[0,3],[50,7],[100,12],[101,12]]) {
    data.tuning['field.lampHpPercent'] = percent;
    assert.equal(objects(copy.generate(102,7),'chain')[0].damage,damage);
  }
  data.waves[31][10] = -1;
  assert.equal(objects(copy.generate(31,7),'chain')[0].damage,3);
});

test('Боссы занимают центр арены без обычной волны и встреч',()=>{
  for (const [f,hp,damage,shield,fury,armor] of [[20,55,1,40,15,2],[50,135,2,90,40,4],[100,360,2,240,120,undefined]]) {
    const m = generate(f,77);
    assert.ok(m.boss && !m.meeting);
    assert.deepEqual(Array.from(m.objects,o=>[o.x,o.y,o.type]), f===50 ?
      [[2,1,'glacier'],[3,3,'glacier'],[7,5,'glacier'],[8,2,'glacier']] : []);
    assert.equal(generate(f,77,{decor:false}).decor.length,0);
    assert.equal(m.enemies.length,1);
    const [b] = m.enemies;
    assert.deepEqual([b.type,b.x,b.y,b.hp,b.damage,b.rare],['boss',5,4,hp,damage,false]);
    assert.deepEqual([b.phase.shield,b.phase.fury,b.phase.armor],[shield,fury,armor]);
  }
});

function checkBridge(map,holes) {
  const dry = (x,y)=>!holes.includes(11*y+x);
  const middle = map.floor<15;
  assert.ok([3,4,5].some(y=>{
    const bridges = range(11).filter(x=>dry(x,y));
    return bridges.length===(middle ? 3 : 2) && (!middle || bridges.includes(5)) &&
      [1,2,3].includes(bridges[0]) && [7,8,9].includes(bridges.at(-1)) &&
      bridges.every(x=>dry(x,y-1) && dry(x,y+1));
  }));
}

function checkConnected(m) {
  const walls = new Set(m.objects.filter(o=>o.type!=='horn').map(id));
  const seen = new Set([id(m.player)]);
  const queue = [m.player];
  for (const cell of queue) {
    for (const next of neighbors(cell)) {
      if (walls.has(id(next)) || seen.has(id(next))) continue;
      seen.add(id(next));
      queue.push(next);
    }
  }
  assert.equal(seen.size+walls.size,88);
}

test('На 960 полях нет пересечений и изолированных клеток, соблюдены бюджеты пропастей, мосты и дистанции',()=>{
  const observed = new Set();
  for (const seed of range(8)) for (let f=1;f<=120;f++) {
    const gear = {ally:['','archer','bjorn','roger'][seed%4],allyLevel:seed%5+1};
    const m = generate(f,seed,{bone:seed>=4},gear);
    assert.deepEqual([m.width,m.height,m.player.x,m.player.y,m.exit.x%2,m.exit.y],[11,8,3,0,1,7]);
    const all = [m.player,m.exit,...m.enemies,...m.objects,...m.decor];
    if (m.ally) all.push(m.ally);
    assert.ok(all.every(c=>c.x>=0 && c.x<11 && c.y>=0 && c.y<8));
    assert.equal(all.length,new Set(all.map(id)).size);
    checkConnected(m);
    assert.ok(m.decor.length<=6);
    for (const a of m.decor) assert.ok(m.decor.every(b=>a===b || distance(a,b)>=3));
    if (m.boss) continue;
    const holes = pits(m);
    const groups = f<5 ? 0 : f<10 ? 2 : f<15 ? 3 : 4;
    assert.ok(holes.length>=groups*(groups+1) && holes.length<=groups*(groups+2));
    if (f>=10) checkBridge(m,holes);
    assert.ok(objects(m,'abyss').every(p=>distance(p,m.player)>1));
    assert.equal(m.enemies.filter(e=>!e.extra).length,enemyCount(f));
    const rare = m.enemies.filter(e=>e.rare);
    assert.ok(rare.length<=2 && (!rare.length || f>=21));
    for (const [i,e] of m.enemies.entries()) {
      const near = i===0 && !['archer','mage'].includes(e.type);
      if (!e.extra) assert.ok(distance(e,m.player)>=(near?3:4));
      if (f<=4 && near) assert.equal(distance(e,m.player),3);
    }
    for (const o of m.objects) observed.add(o.type);
    const special = m.objects.filter(o=>['ice','horn','chain'].includes(o.type));
    assert.ok(special.length<=1);
    for (const o of special) {
      assert.ok(o.x>0 && o.x<10 && o.y>0 && o.y<5);
      assert.ok(!m.meeting || m.meeting==='hostileRoger');
      if (o.type!=='chain') continue;
      assert.ok(o.area.length>=1 && o.area.length<=6);
      assert.equal(new Set(o.area.map(id)).size,o.area.length);
      for (const [i,c] of o.area.entries()) {
        assert.ok(![...m.objects,...m.decor,m.exit].some(t=>id(t)===id(c)));
        assert.ok([o,...o.area.slice(0,i)].some(t=>distance(c,t)===1));
      }
    }
  }
  assert.deepEqual([...observed].sort(),['abyss','barrel','bjorn','chain','crate','forge','horn','ice','prisoner','rock','roger','runePower','runeShield']);
});

test('Первая вылазка, обязательные находки, парные руны и отключение объектов',()=>{
  for (let f=1;f<=111;f++) {
    const m = generate(f,41,{fresh:true},{ally:'roger'});
    assert.equal(m.meeting,null);
    assert.ok(!m.ally);
    if (m.boss) continue;
    const count = type=>objects(m,type).length;
    assert.equal(count('horn'),0);
    assert.equal(count('crate'),Number(f>=2));
    if (f===2) assert.equal(distance(m.player,objects(m,'crate')[0]),1);
    assert.equal(count('rock'),f<4?0:f<10?3:f<15?2:1);
    assert.ok(count('barrel')<=2);
    for (const [threshold,type] of [[7,'barrel'],[12,'ice'],[18,'chain']]) {
      if (f<threshold) assert.equal(count(type),0);
      if (f===threshold) assert.ok(count(type)>0);
    }
    const pair = m.objects.filter(o=>o.paired);
    if (f>=11 && f%10===1) {
      assert.equal(pair.length,2);
      const shield = objects(m,'runeShield')[0], power = objects(m,'runePower')[0];
      assert.ok(distance(m.player,shield)<=distance(m.player,power));
    } else assert.equal(pair.length,0);
  }
  const single = generate(11,7,{pair:false});
  assert.equal(single.objects.filter(o=>o.type.startsWith('rune')).length,1);
  assert.ok(!generate(11,7,{runes:false}).objects.some(o=>o.type.startsWith('rune')));
  const clean = generate(11,7,{decor:false,pair:false});
  assert.deepEqual(clean,{...single,decor:[]});
  assert.deepEqual(single.enemies,generate(11,7,{rock:false,crate:false}).enemies);
});

test('Встречные персонажи добавляются к основной волне, кость меняет исход встречи с Роджером',()=>{
  const examples = {};
  for (let s=0;s<400 && Object.keys(examples).length<4;s++) {
    const m = generate(42,s);
    if (m.meeting) examples[m.meeting] = m;
  }
  assert.deepEqual(Object.keys(examples).sort(),['archer','bjorn','forge','hostileRoger']);
  const extra = m=>m.enemies.filter(e=>e.extra);
  const {archer,bjorn,hostileRoger,forge} = examples;
  assert.equal(objects(forge,'forge').length,1);
  assert.equal(extra(forge).length,0);
  assert.equal(extra(bjorn).length,4);
  assert.ok(extra(bjorn).every(e=>distance(e,objects(bjorn,'bjorn')[0])===1));
  const [hound] = extra(archer);
  assert.deepEqual([hound.type,hound.hp,hound.damage,hound.splash],['hound',50,20,10]);
  assert.equal(distance(hound,objects(archer,'prisoner')[0]),1);
  assert.equal(extra(hostileRoger)[0].type,'roger');
  const peace = generate(42,hostileRoger.seed,{bone:true});
  assert.equal(peace.meeting,'roger');
  assert.equal(extra(peace).length,0);
  assert.equal(id(objects(peace,'roger')[0]),id(extra(hostileRoger)[0]));
});

test('Призванный помощник берёт характеристики своего уровня и не встречается второй раз',()=>{
  for (const [index,type] of ['bjorn','archer','roger'].entries()) for (let level=1;level<=5;level++) {
    const gear = {ally:type,allyLevel:level};
    const m = generate(37,level,{gear});
    const a = m.ally;
    assert.equal(a.type,type);
    assert.ok(distance(a,m.player)<=2);
    assert.deepEqual([a.hp,a.damage,a.armor,a.cooldown],waveData.allies['ally.'+index+'.'+level]);
    assert.notEqual(m.meeting,type);
    if (type==='roger') assert.notEqual(m.meeting,'hostileRoger');
  }
  const roger = generate(44,13,{}, {ally:'roger',allyLevel:2,rogerUpgrades:3}).ally;
  assert.deepEqual([roger.hp,roger.damage],[5,5]);
  for (const f of [5,10,15,25,105]) {
    assert.deepEqual(generate(f,1,{}, {temple:5}).enemies,generate(f,1).enemies);
  }
});

test('Шесть типов редких противников сохраняют урон, получают два ОЗ и особое свойство',()=>{
  const special = {archer:['firstShots',2],mage:['leech',2],warrior:['boneRange',3],
    brute:['push',1],killer:['steps',3],tank:['armor',2]};
  const types = new Set();
  for (let seed=1;seed<=150 && types.size<6;seed++) {
    const regular = generate(95,seed,off);
    const promoted = generate(95,seed,{...off,rare:true});
    for (const [i,e] of promoted.enemies.entries()) {
      const base = regular.enemies[i];
      assert.deepEqual([e.x,e.y,e.type,e.rank,e.damage],[base.x,base.y,base.type,base.rank,base.damage]);
      assert.equal(e.hp,base.hp+(e.rare?2:0));
      if (!e.rare) continue;
      const [property,value] = special[e.type];
      assert.equal(e[property],value);
      types.add(e.type);
    }
  }
  assert.equal(types.size,6);
});
