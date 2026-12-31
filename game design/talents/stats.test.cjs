'use strict';
// node --test "game design/talents/stats.test.cjs"
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = ['catalog','design','equipment','stats']
  .map(name => fs.readFileSync(path.join(__dirname,name+'.js'),'utf8')).join('\n');
const {Stats,allTalents,ExpeditionData} = vm.runInNewContext(source + '\n;({Stats,allTalents,ExpeditionData})');
const run = Stats.compute;
const stats = s => [s.hp,s.melee,s.throw,s.fist,s.range,s.ward];

test('Обман смерти учитывает максимум красных сердец, защиту до хода и прежний этаж готовности',()=>{
  const gear={temple:3}, bonuses={heart:6,armor:2};
  const hero=(rank,floor,conditions={})=>run({gear,bonuses,floor,currentHp:2,ranks:{CheatDeath:rank},conditions});
  for (const [rank,hearts,ready] of [[1,1,65],[2,3,63],[3,5,63]]) {
    const s=hero(rank,60);
    assert.equal(s.hp,9);
    assert.equal(s.receive(2).saved,false);
    const hit=s.receive(999);
    assert.deepEqual([hit.blue,hit.afterHp,hit.saved,hit.conditions.cheatReadyFloor],[2,hearts,true,ready]);
    const protectedHero=run({gear,floor:60,bonuses,ranks:{CheatDeath:rank},currentHp:hearts,conditions:hit.conditions});
    assert.equal(protectedHero.receive(999).afterHp,hearts);
    assert.equal(protectedHero.receive(999,'ranged').blue,0);
    const next={...hit.conditions,cheatProtected:false};
    assert.equal(hero(rank,60,next).receive(999).afterHp,0);
    assert.equal(hero(3,ready-1,next).receive(999).afterHp,0);
    assert.equal(hero(3,ready,next).receive(999).afterHp,5);
  }
  assert.equal(run({gear:{temple:2},ranks:{CheatDeath:3}}).receive(999).afterHp,0);
});

test('Гнев Тора не тратится на босса, предел за этаж и остаток за вылазку независимы',()=>{
  const tank={type:'tank',armor:20};
  for(const [temple,limit] of [[4,3],[5,5]]){
    const s=(floor,conditions)=>run({floor,gear:{temple,axe:5},path:'Berserker',bonuses:{edge:6},conditions});
    const hit=s(19).thunder(tank);
    assert.deepEqual([hit.used,hit.damage,hit.left],[true,25,limit-1]);
    const restored=JSON.parse(JSON.stringify(hit.conditions));
    assert.equal(s(19,restored).thunder(tank).used,false);
    assert.equal(s(21,restored).thor.left,limit-1);
    for(const floor of [20,50,100]){
      const immune=s(floor,restored).thunder({type:'boss'});
      assert.deepEqual([immune.used,immune.damage,immune.left],[false,0,limit-1]);
    }
    assert.equal(s(101,restored).thunder(tank).left,limit-2);
    assert.equal(s(101,{thorSpent:limit}).thunder(tank).used,false);
  }
  assert.equal(run({gear:{temple:3},ranks:{Thor:1}}).thunder(tank).used,false);
});

test('Базовые характеристики путей и открытие броска', () => {
  assert.deepEqual(stats(run()), [3,1,2,1,2,0]);
  assert.equal(run({floor:3}).canThrow, false);
  assert.equal(run({floor:3,conditions:{throwUnlocked:true}}).canThrow, true);
  assert.equal(run({floor:4}).canThrow, true);
  assert.deepEqual(stats(run({floor:5,path:'Berserker'})), [6,2,3,1,2,0]);
  assert.deepEqual(stats(run({floor:5,path:'Guardian'})), [5,1,2,1,2,0]);
  assert.deepEqual(stats(run({floor:5,path:'Thrower'})), [3,1,3,1,3,0]);
  assert.equal(run({floor:5,path:'Thrower'}).blocks, 0);
});

test('Доспехи, оружие, достижения и цена слота взяты из баланса', () => {
  const {skins,axes,temple} = Stats.gear;
  assert.equal(temple.length, 5);
  assert.ok(Number.isInteger(ExpeditionData.values['shop.bag3']) && ExpeditionData.values['shop.bag3']>0);
  const fromBook=key=>[0,...[1,2,3,4,5].map(i=>ExpeditionData.values[key(i)])];
  assert.deepEqual(Array.from(skins,s=>s.bonus), fromBook(i=>'shop.skin'+i+'.bonus'));
  assert.deepEqual(Array.from(axes,s=>s.life), fromBook(i=>'shop.axe'+i+'.life'));
  for (const items of [skins,axes]) assert.deepEqual(Array.from(items,s=>s.gems),[0,0,0,5,10,20]);
  for (const skin of skins) for (const axe of axes) {
    const gear = {skin:skin.id, axe:axe.id, quests:2, temple:5};
    assert.deepEqual(stats(run({gear})), [5+skin.bonus,1+axe.bonus,2+axe.bonus,1,2,0]);
  }
  const a = Stats.defaults();
  a.bag.push('bomb');
  assert.equal(Stats.defaults().bag.length, 0);
});

test('Боссы, предельная заточка и лечение в бесконечном режиме', () => {
  const bonuses = {heart:15,edge:16,armor:15};
  for (const floor of [20,50,100]) {
    const s = run({floor,bonuses,path:'Guardian',ranks:{riposte:2}});
    assert.equal(s.boss, true);
    assert.deepEqual(stats(s), [15,13,15,1,2,6]);
    assert.equal(s.reflection, 4);
    assert.equal(s.killHeal, 0);
    assert.equal(run({floor:floor+1}).entryHeal, 3);
  }
  assert.deepEqual(stats(run({floor:101,bonuses})), [18,17,18,1,2,6]);
  assert.equal(run({floor:102}).entryHeal, 2);
  assert.equal(run({floor:140}).killHeal, 1);
  assert.equal(run({floor:141,path:'Berserker'}).killHeal, 4);
  assert.equal(run({floor:181,bonuses:{strike:1}}).firstKillHeal, 4);
  assert.equal(run({floor:200}).boss, false);
});

test('Берсерк. Прирост за убийства независим от предела карт и действует по обеим целям', () => {
  const input = {floor:19,path:'Berserker',ranks:new Map([['Giant',3],['Hunger',2]]),
    bonuses:{heart:10,edge:8}, kills:new Map([['Giant',35],['Hunger',17]])};
  const s = run(input);
  assert.deepEqual(stats(s), [21,10,11,1,2,0]);
  const max = run({...input, floor:20, kills:{Giant:500,Hunger:500}});
  assert.deepEqual(stats(max), [22,17,19,1,2,0]);
  assert.equal(max.melee2, 17);
});

test('Пробой по первой цели, стена отдельно, Заряд общий, Задор только на взмах', () => {
  const input = {floor:9,path:'Berserker',
    ranks:{fury:2,Grit:3,Pierce:1,Finish:1,Charge:4,Wall:4},
    conditions:{heartsLost:5,charge:true,full:true,wall2:true}};
  const s = run(input);
  assert.deepEqual([s.melee,s.melee2,s.throw,s.fist], [13,16,9,1]);
  const clash = run({...input,conditions:{full:true,injured:true}});
  assert.equal(clash.melee, 4);
  assert.ok(clash.warnings.length);
  const target = run({...input,conditions:{injured:true,wall:true}});
  assert.deepEqual([target.melee,target.melee2,target.throw], [9,2,10]);
});

test('Урон Берсерку удваивается до Стойкости, Тесноты, рун, Заслона и брони', () => {
  const input = {floor:12,path:'Berserker',ranks:{guard:3,Crowd:4,Cover:2},
    bonuses:{armor:2},conditions:{crowd:true,runeShield:true,cover:true}};
  const s = run(input);
  assert.equal(s.take(5), 2);
  assert.equal(s.receive(5).blue, 2);
  assert.equal(Stats.hit(input,5,'ranged'), 2);
  assert.equal(s.take(2), 0);
  assert.equal(run({...input,conditions:{spentGuard:2}}).take(3), 4);
  assert.equal(s.take(1000), s.hp);
});

test('Стойкость расходуется по числу попаданий. Задор зависит только от потерянных красных сердец', () => {
  const base = {floor:9,path:'Berserker',ranks:{guard:4,Grit:1}};
  assert.deepEqual([0,1,2,3].map(spentGuard=>run({...base,conditions:{spentGuard}}).take(2)),[1,1,1,4]);
  const s = run({...base,bonuses:{armor:2}});
  assert.equal(s.receive(1).afterGuard,2);
  assert.equal(s.receive(2).afterGrit,0);
  assert.equal(s.receive(3).afterGrit,1);
  assert.deepEqual([2,4,6].map(heartsLost=>run({...base,conditions:{heartsLost}}).grit),[2,4,4]);
  for (const [Grit,cap] of [[1,4],[2,6],[3,10]]) {
    const charged = run({...base,ranks:{Grit},conditions:{heartsLost:30}});
    assert.deepEqual([charged.melee,charged.melee2,charged.throw],[2+cap,2+cap,3]);
  }
});

test('Боевой клич сохраняет урон оружия. Дожим IV повторяет только фактический урон', () => {
  for (const [fury,targets,range] of [[1,1,2],[2,2,2],[3,2,3],[4,2,3]]) {
    const base = {floor:9,path:'Berserker',ranks:{fury,Press:fury}};
    const s = run(base);
    assert.deepEqual([s.cry.targets,s.cry.range,s.cry.stun],[targets,range,fury===4]);
    assert.deepEqual([s.melee,s.throw,s.pressDamage(5)],[2,3,fury===4?5:fury]);
    assert.equal(run({...base,conditions:{spentCry:true}}).cry,null);
  }
});

test('Стену сбоку учитывают III и IV. Несколько преград дают один бонус', () => {
  const damage = conditions=>[1,2,3,4].map(Wall=>run({ranks:{Wall},bonuses:{edge:4},conditions}).melee);
  assert.deepEqual(damage({side:true}),[5,5,9,10]);
  assert.deepEqual(damage({side:true,wall:true}),[7,8,9,10]);
});

test('Синие сердца, пиво, расходники и броня после раны', () => {
  const gear = {slots:3,beer:true,bag:['armor','immunity','power']};
  const s = run({gear,bonuses:{armor:2,ward:1},conditions:{armor:true}});
  assert.deepEqual([s.hp,s.ward,s.wardCapacity], [3,5,2]);
  assert.equal(s.take(6), 1);
  assert.equal(run({gear,conditions:{immunity:true}}).take(200), 0);
  const after = run({gear,ranks:{Breath:2},conditions:{wardSpent:true}}).receive(1);
  assert.deepEqual([after.red,after.blue,after.afterWard], [1,0,1]);
  const mortal = run({gear:{temple:5}}).receive(20);
  assert.deepEqual([mortal.afterHp,mortal.saved], [1,true]);
  assert.equal(run({gear:{temple:5},conditions:{cheatReadyFloor:6}}).receive(20).afterHp, 0);
  for (const [path,id,rank,expected] of [
    [null,'Stock',3,Math.min(3,ExpeditionData.feats.Stock[2].power)], [null,'Breath',2,1], ['Berserker','Overflow',4,2],
    ['Guardian','Skin',4,3], ['Thrower','Rest',3,3]
  ]) {
    assert.equal(run({path,ranks:{[id]:rank},conditions:{[id]:true}}).ward, expected);
  }
});

test('Бонусы предметов требуют применения. «Сила» продлевается, а её урон не суммируется', () => {
  const gear = {slots:3,bag:['power','power','armor']};
  assert.deepEqual(stats(run({gear})), [3,1,2,1,2,0]);
  const s = run({gear,bonuses:{power:1,strike:1},conditions:{power:true,armor:true,runePower:true}});
  assert.deepEqual(stats(s), [3,8,9,1,2,3]);
  assert.equal(s.warnings.length, 0);
  assert.deepEqual(Array.from(Stats.gear.items, item=>item.id), ['bomb','immunity','power','armor']);
  assert.equal(run({gear:{slots:2,bag:['obsolete','bomb']}}).warnings.length, 1);
  assert.equal(run({gear:{slots:1,bag:['bomb','armor']},conditions:{armor:true}}).ward, 0);
  assert.equal(run({conditions:{power:true}}).melee, 1);
});

test('Каждая копия расходника используется независимо, несовместимые награды отмечены', () => {
  const gear = {slots:3,bag:['armor','armor','armor'],skin:5};
  const conditions = {armor:true,armor2:true,armor3:true,immunity:true,immunity2:true,power:true,power2:true};
  assert.equal(run({gear,conditions}).ward, 9);
  const mixed = run({gear:{slots:3,bag:['immunity','immunity','armor']},conditions});
  assert.deepEqual([mixed.ward,mixed.powerTurns,mixed.immuneTurns], [3,0,6]);
  const double = run({gear:{slots:2,bag:['power','power']},conditions});
  assert.deepEqual([double.melee,double.throw,double.powerTurns], [3,4,6]);
  assert.equal(run({bonuses:{ward:1,dash:1}}).warnings.length, 1);
  assert.equal(run({bonuses:{roger:3}}).warnings.length, 1);
});

test('Страж. Один блок за удар. Шипы отдельно, Звон и ответ за рану складываются', () => {
  const s = run({path:'Guardian', ranks:{bastion:2,Thorns:4,riposte:2,Dent:3,Chime:4},
    bonuses:{armor:1},conditions:{dent:true}});
  assert.deepEqual([s.blocks,s.blockPower,s.reflection,s.melee,s.throw], [2,2,3,4,5]);
  const hit = s.receive(3,'melee');
  assert.deepEqual([hit.red,hit.blue,hit.blocked,hit.afterBlocks,hit.thorns,hit.counter], [0,1,2,1,2,4]);
  assert.equal(s.receive(4,'ranged').counter, 7);
  assert.equal(s.receive(4,'ranged').thorns, 0);
  assert.equal(s.receive(1).counter, 0);
  assert.equal(s.receive(100).counter, 0);
  assert.equal(s.receive(100).thorns, 0);
  assert.equal(s.blocks, 2);
});

test('Звон стали не зависит от Отпора, срабатывает на неполной потере брони только с IV ранга', () => {
  const receive = (Chime, chimeUsed=0, floor=8) => run({path:'Guardian', floor, ranks:{Chime,riposte:2},
    bonuses:{armor:3},conditions:{chimeUsed}}).receive;
  assert.equal(receive(3)(3).counter,0);
  assert.equal(receive(4)(3).counter,4);
  assert.equal(receive(4)(3).conditions.chimeUsed,1);
  assert.equal(receive(4,3)(5).counter,3);
  assert.equal(receive(4,0,20)(5).counter,9);
});
test('Страж. Приманка ловит нужный снаряд только с упавшим щитом. Зов III добавляет блок', () => {
  const input = {path:'Guardian',ranks:{Lure:1,bastion:1},conditions:{lure:true,blockUsed:true}};
  const s = run(input);
  assert.equal(s.take(2,'ranged'), 0);
  assert.equal(s.take(2,'magic'), 1);
  assert.equal(s.take(2,'melee'), 1);
  assert.equal(run({...input,conditions:{lure:true}}).take(2,'ranged'), 1);
  assert.equal(run({...input,ranks:{Lure:2,bastion:1}}).take(2,'magic'), 0);
  assert.equal(run({path:'Guardian',ranks:{Call:3}}).blocks, 2);
  assert.equal(run({path:'Guardian',ranks:{Call:3,bastion:2}}).blocks, 3);
  assert.equal(run({path:'Guardian',ranks:{Call:3,Lure:2}}).warnings.length, 1);
});

test('Упавшие щиты Приманки и возврат щита за убийство у Зова', () => {
  const path = 'Guardian';
  const lure = {path,ranks:{Lure:2,bastion:2}};
  assert.equal(run({...lure,conditions:{blockUsed:true}}).groundShields, 1);
  assert.equal(run({...lure,conditions:{shieldDown:true}}).groundShields, 2);
  const call = {path,ranks:{Call:3,bastion:2}};
  assert.equal(run({...call,conditions:{blockUsed:true,secondBlockUsed:true}}).blocks, 1);
  assert.equal(run({...call,conditions:{shieldDown:true}}).blocks, 0);
  assert.equal(run({...call,conditions:{shieldDown:true,call:true}}).blocks, 3);
});

test('Метатель. Размах влияет только на бросок, вторичные попадания не усиливают прямой урон', () => {
  const s = run({floor:12,path:'Thrower',ranks:{swing:2,agility:4,speed:2,Split:1,Chips:3,Bounce:3,ReturnHit:1}});
  assert.deepEqual(stats(s), [3,1,5,1,3,0]);
  assert.deepEqual([s.extras.Split.power,s.extras.Chips.power,s.extras.Bounce.power,s.extras.ReturnHit.power], [2,3,3,1]);
  assert.deepEqual([s.speed,s.agility], [3,2]);
  assert.equal(s.warnings.length, 0);
});

test('Толкнуть расходует заряд на каждом ранге и оставляет герою ход', () => {
  const preview = (Push, usedPush=0) => run({ranks:{Push},conditions:{usedPush}});
  const detail = s => s.details.find(d=>d.name==='Толкнуть')?.value;
  assert.equal(detail(preview(0)), undefined);
  for (const [rank, damage, limit] of [[1,0,1],[2,1,1],[3,1,2],[4,1,2]]) {
    const s = preview(rank);
    assert.equal(s.push, damage);
    assert.equal(s.situation.find(c=>c.id==='usedPush').max, limit);
    assert.match(detail(s), /без расхода хода/);
    assert.ok(detail(s).includes('Заряды ' + limit + ' → ' + (limit-1)));
    assert.match(detail(preview(rank,limit)), /Заряды исчерпаны/);
  }
  assert.match(detail(preview(3,1)), /Заряды 1 → 0/);
  assert.equal(run({ranks:{Push:4},currentHp:1}).push, 1);
  assert.equal(run({ranks:{Push:4},bonuses:{heart:9},currentHp:9}).push, 4);
});

test('Раскол переносит только излишек. При стене за первой целью срабатывает на второй', () => {
  const input = {floor:9,path:'Berserker',ranks:{Split:2,Wall:1},bonuses:{edge:2}};
  const normal = run(input);
  assert.equal(normal.splitDamage(4), 0);
  assert.equal(normal.splitDamage(4,'throw'), 1);
  assert.equal(normal.splitDamage(1), 2);
  const wall = run({...input,conditions:{wall:true}});
  assert.equal(wall.splitDamage(1), 0);
  assert.equal(wall.splitDamage(1,'second'), 2);
});

test('Помощник использует свой уровень. Карты Роджера действуют только на него', () => {
  for (const [ally,expected] of [['roger',[8,8,0,1]], ['bjorn',[21,12,3,2]], ['archer',[17,11,0,2]]]) {
    const s = run({gear:{ally,allyLevel:5},bonuses:{roger:3}});
    assert.deepEqual([s.ally.hp,s.ally.damage,s.ally.armor,s.ally.cooldown], expected);
    assert.deepEqual(stats(s), [3,1,2,1,2,0]);
  }
});

test('Наследие работает только за сотым этажом, растёт без предела и сохраняет лимиты',()=>{
  const entries = {HuntSeal:[2,3],ThunderRing:[2,2],SmokeTrail:[1,3],ReturnBanner:[3,1],FlameLegacy:[3,2]};
  for (const [id,[factor,uses]] of Object.entries(entries)) {
    const hero=(rank,floor=101,conditions={})=>run({floor,ranks:{[id]:rank},conditions});
    const before = hero(10,100);
    assert.ok(!before.ranks[id] && before.warnings[0].includes('101'));
    for (const rank of [1,2,10,11,20,2147483647]) {
      const state=hero(rank);
      assert.equal(state.extras[id].power,Math.min(2147483647,factor*rank));
      assert.equal(state.deep[id].left,uses);
      assert.ok(state.effects.some(line=>line.includes('∞ '+(rank===10?'X':rank===1?'I':rank===2?'II':rank))));
      assert.equal(hero(rank,120,{['used'+id]:uses+1}).deep[id].left,0);
    }
  }
  const banner = run({floor:110,currentHp:1,ranks:{ReturnBanner:20},conditions:{bannerKills:3}});
  assert.equal(banner.deep.ReturnBanner.heal,banner.hp-1);
});

test('Дым ослабляет прошедший снаряд до защиты, отмена и лежащий щит сохраняют заряд',()=>{
  const input={floor:121,ranks:{SmokeTrail:11},conditions:{smoke:true}};
  const s=run(input), hit=s.receive(7,'magic');
  assert.equal(hit.absorbed,7);
  assert.equal(hit.incoming,0);
  assert.equal(hit.conditions.usedSmokeTrail,1);
  assert.equal(s.receive(17,'ranged').incoming,6);
  assert.equal(s.receive(17,'melee').incoming,17);
  const stopped=run({...input,ranks:{SmokeTrail:11,Disarm:1},conditions:{smoke:true,disarm:true}});
  assert.equal(stopped.receive(5,'ranged').absorbed,0);
  const shield=run({...input,path:'Guardian',ranks:{SmokeTrail:11,Lure:2},
    conditions:{smoke:true,shieldDown:true,lure:true}});
  assert.equal(shield.receive(7,'magic').absorbed,0);
  const exhausted=run({...input,conditions:{smoke:true,usedSmokeTrail:3}});
  assert.equal(exhausted.receive(17,'ranged').incoming,17);
});

test('Каждый ранг карты получает описание и устойчив к включению доступных ситуаций', () => {
  for (const t of allTalents) for (let rank=1; rank<=t.ranks.length; rank++) {
    const input = {floor:t.icon >= 50 ? 101 : 19,path:t.path,ranks:{[t.id]:rank},gear:{temple:t.id==='Thor'?4:t.id==='CheatDeath'?3:0}};
    const s = run(input);
    assert.ok(s.effects.some(line => line.includes(t.name)), t.id);
    assert.ok(!s.warnings.length, t.id);
    if (ExpeditionData.feats[t.id]) assert.equal(s.extras[t.id].power, ExpeditionData.feats[t.id][rank-1].power);
    const active = run({...input,conditions:Object.fromEntries(s.situation.map(e=>[e.id,true]))});
    assert.ok(stats(active).every(Number.isFinite), t.id);
    assert.ok(active.take(5) >= 0);
  }
});

test('Оплот III поглощает любой удар за один блок и не защищает без щита', () => {
  const ranks = {bastion:3,Call:3};
  const base = {path:'Guardian',floor:1000,ranks,bonuses:{armor:1}};
  for (const kind of ['melee','ranged','magic']) {
    const hero = run(base);
    const hit = hero.receive(100000,kind);
    assert.equal(hit.blocked,100000);
    assert.equal(hit.afterBlocks,2);
    assert.equal(hit.red+hit.blue,0);
    assert.ok(!hero.details.some(d=>d.value.includes('Infinity')));
    const dropped = run({...base,conditions:{shieldDown:true}}).receive(7,kind);
    assert.equal(dropped.blocked,0);
    assert.equal(dropped.blue,1);
    const returned = run({...base,conditions:{shieldDown:true,call:true}}).receive(7,kind);
    assert.equal(returned.blocked,7);
    assert.equal(returned.afterBlocks,2);
  }
});

test('Перекат ограничен за этаж. Оглушение со II ранга не меняет ближний удар', () => {
  for (const n of [1,2,3]) {
    const hero = run({ranks:{Roll:n},conditions:{stunned:true}});
    assert.equal(hero.extras.Roll.uses,n);
    assert.equal(hero.extras.Roll.power,n===3?2:1);
    assert.equal(hero.take(2,'melee'),2);
    for (const kind of ['ranged','magic']) {
      assert.equal(hero.take(2,kind),n===1?2:0);
      assert.equal(run({ranks:{Roll:n}}).take(2,kind),2);
    }
  }
});

test('Оглушение действует только рядом и сохраняет заряд «Сбить прицел»', () => {
  const hero = run({ranks:{Roll:2, Disarm:1},conditions:{stunned:true,disarm:true}});
  for (const kind of ['ranged','magic']) {
    assert.equal(hero.receive(2,kind,1).skipsTurn,true);
    assert.equal(hero.receive(2,kind,1).usedDisarm,false);
    assert.equal(hero.receive(2,kind,2).skipsTurn,false);
    assert.equal(hero.receive(2,kind,2).usedDisarm,true);
  }
  assert.equal(run({ranks:{Roll:3},conditions:{stunned:true}}).take(2,'magic',2),2);
});

test('«Зов щита» даёт броню «Стальной кожи» один раз за подбор', () => {
  const hero = {path:'Guardian',ranks:{Call:1,Skin:1}};
  const manual = run({...hero,conditions:{Skin:true}});
  assert.ok(manual.ward > 0);
  assert.equal(run({...hero,conditions:{call:true}}).ward,0);
  for (const Skin of [true,false]) {
    const returned = run({...hero,conditions:{call:true,shieldDown:true,Skin}});
    assert.equal(returned.ward,manual.ward);
    assert.equal(returned.blocks,1);
  }
});
