'use strict';

const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const read=name=>fs.readFileSync(path.join(__dirname,name),'utf8');
const scripts=['catalog','equipment','design','waves','floors','stats','rewards','board'];
const source=scripts.map(n=>read(n+'.js')).join('\n');
const {BattleBoard:B,Stats,Rewards,Floors,buildState,allTalents,classes,ExpeditionData,waveData} =
  vm.runInNewContext(source+'\n;({BattleBoard,Stats,Rewards,Floors,buildState,allTalents,classes,ExpeditionData,waveData})');

test('Порядок загрузки, веса и редкости всех рангов из игры',()=>{
  const included=[...read('index.html').matchAll(/<script defer src="(.+?)\.js"/g)].map(m=>m[1]);
  assert.deepEqual(included.filter(n=>scripts.includes(n)),scripts);
  for(const name of included)new vm.Script(read(name+'.js'));
  const keys=['common','unusual','rare','epic','legendary'];
  let ranks=0;
  for(const card of allTalents)for(const r of card.ranks){
    const i=classes.indexOf(r.rarity);
    assert.ok(i>=0);
    assert.equal(r.weight,card.id==='Thor'?0:ExpeditionData.values['draw.'+keys[i]]);
    ranks++;
  }
  assert.equal(ranks,132);
});

test('Отображение волн, расстановка без объектов, цели и характеристики на любом обычном этаже',()=>{
  const off=Object.fromEntries(Floors.options.map(o=>[o.id,false]));
  const s=Stats.compute({floor:60});
  for(const f of [1,5,20,50,59,60,100,101,120,150,10001]){
    const field=Floors.generate(f,42,off);
    const model=B.analyze(field);
    assert.equal(model.cells.length,88);
    assert.equal(field.objects.length,0);
    assert.equal(field.enemies.length,Floors.enemyCount(f));
    assert.equal(model.cells.filter(c=>c.piece?.type==='hero').length,1);
    assert.ok(!B.summary(model,s,'').includes('undefined'));
  }
  const pos={x:3,y:2};
  const range=waveData.tuning['archer.range'];
  const ray=n=>({x:pos.x+n,y:pos.y+Math.floor((pos.x+n)/2)-Math.floor(pos.x/2)});
  assert.ok(B.targets({...pos,type:'archer'},ray(range)));
  assert.ok(!B.targets({...pos,type:'archer'},ray(range+1)));
  assert.ok(!B.targets({...pos,type:'archer'},{x:5,y:2}));
  assert.ok(B.targets({...pos,type:'mage'},{x:5,y:2}));
  assert.ok(!B.targets({...pos,type:'mage'},{x:6,y:4}));
  assert.ok(B.targets({...pos,type:'warrior',boneRange:3},{x:5,y:2}));
});

test('Геометрия поля определяет цели клича, стену и область сбора после шага',()=>{
  const adjacent={x:3,y:1,type:'warrior'}, near={x:3,y:2,type:'archer'}, far={x:3,y:3,type:'warrior'};
  const enemies=[far,{x:4,y:2,type:'boss'},{x:2,y:2,type:'hound'},adjacent,near];
  const field={player:{x:3,y:0},width:11,height:8,objects:[],enemies};
  const cry=Stats.compute({path:'Berserker',ranks:{fury:4}}).cry;
  const model=B.analyze(field);
  assert.deepEqual(Array.from(B.cryTargets(model,cry)),[near,far]);
  assert.deepEqual(Array.from(B.cryTargets(model,{...cry,range:2})),[near]);
  field.objects=[{x:2,y:1,type:'rock'},{x:4,y:1,type:'crate'}];
  assert.deepEqual([1,2,3,4].map(Wall=>B.against(model,Stats.compute({ranks:{Wall}}),adjacent).wall),[0,0,4,5]);
  field.enemies=[];
  field.objects=[{x:3,y:2,type:'crate'},{x:3,y:3,type:'crate'},{x:3,y:4,type:'crate'},{x:4,y:3,type:'runePower'}];
  assert.equal(B.against(model,Stats.compute({ranks:{Wall:2}}),adjacent).wall,3);
  assert.deepEqual([1,2,3].map(Gather=>({...B.gatherAt(model,Stats.compute({ranks:{Gather}}),adjacent)})),
    [{rune:false,paired:false,crates:0},{rune:true,paired:false,crates:0},{rune:true,paired:false,crates:2}]);
});

test('Снежные глыбы не занимают клетку и не появляются под фигурой',()=>{
  const field=Floors.generate(50,42);
  const model=B.analyze(field);
  assert.ok(field.decor.every(o=>o.snow&&model.cells.some(c=>B.key(c)===B.key(o)&&!c.piece&&!c.blocked)));
  const withAlly=Array.from({length:50},(_,seed)=>Floors.generate(50,seed,{}, {ally:'bjorn'}));
  assert.ok(withAlly.every(f=>!f.decor.some(o=>B.key(o)===B.key(f.ally))));
});

test('Пара снимается целиком только при успешном подборе, включая Крюк и Дальний сбор',()=>{
  const first={x:3,y:2,type:'runePower',paired:true},second={x:3,y:3,type:'runeShield',paired:true};
  const model=B.analyze({width:11,height:8,player:{x:3,y:0},objects:[first,second],enemies:[]});
  for (const temple of [0,1,2,3,4,5]) {
    const state={gear:{temple},path:'Thrower',ranks:{Hook:1,Gather:2}};
    const s=Stats.compute(state), step={x:3,y:1};
    assert.equal(B.collect(model,s,first,false),null);
    assert.equal(B.collect(model,s,first).removed.length,2);
    assert.ok(B.gatherAt(model,s,step).paired);
    assert.equal(B.hookAt(model,s,first).removed.length,2);
    const full=Stats.compute({...state,conditions:{runePower:s.runes.capacity,runeShield:s.runes.capacity}});
    assert.equal(B.collect(model,full,first),null);
    assert.equal(B.gatherAt(model,full,step).rune,false);
    assert.equal(B.hookAt(model,full,first),null);
    assert.equal(model.field.objects.length,2);
  }
});

test('Постраничный расчёт воспроизводит полную историю и ту же сборку',()=>{
  const full=Rewards.generate(4213,8);
  for(const filter of ['all','regular','talent']){
    const subset=full.history.filter(row=>filter==='all'||row.kind===filter);
    const part=Rewards.generate(4213,8,{page:{filter,start:30,size:30}});
    assert.deepEqual(part.history,subset.slice(30,60));
    assert.equal(part.rows,subset.length);
    assert.deepEqual(part.bonuses,full.bonuses);
    const b=Rewards.apply(part,buildState());
    assert.equal(b.path,full.path);
    assert.deepEqual(Array.from(b.ranks,([id,rank])=>[id,rank]),Object.entries(full.ranks));
  }
});
