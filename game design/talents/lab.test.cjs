'use strict';

const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const read=name=>fs.readFileSync(path.join(__dirname,name),'utf8');
const scripts=['catalog','design','waves','floors','equipment','stats','rewards','board'];
const source=scripts.map(n=>read(n+'.js')).join('\n');
const {BattleBoard:B,Stats,Rewards,Floors,buildState,allTalents,classes,ExpeditionData,waveData} =
  vm.runInNewContext(source+'\n;({BattleBoard,Stats,Rewards,Floors,buildState,allTalents,classes,ExpeditionData,waveData})');

test('Порядок загрузки, все реальные веса и редкости, отдельно ранги из плана',()=>{
  const included=[...read('index.html').matchAll(/<script defer src="(.+?)\.js"/g)].map(m=>m[1]);
  assert.deepEqual(included.filter(n=>scripts.includes(n)),scripts);
  for(const name of included)new vm.Script(read(name+'.js'));
  const keys=['common','unusual','rare','epic','legendary'];
  let real=0,proposed=0;
  for(const card of allTalents)for(const r of card.ranks){
    const i=classes.indexOf(r.rarity);
    assert.ok(i>=0);
    assert.equal(r.weight,ExpeditionData.values['draw.'+keys[i]]);
    if(card.planned)proposed++;else real++;
  }
  assert.deepEqual([real,proposed],[113,10]);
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

test('Постраничный расчёт воспроизводит полную историю и ту же сборку',()=>{
  const full=Rewards.generate(4213,8,{planned:true});
  for(const filter of ['all','regular','talent']){
    const subset=full.history.filter(row=>filter==='all'||row.kind===filter);
    const part=Rewards.generate(4213,8,{planned:true,page:{filter,start:30,size:30}});
    assert.deepEqual(part.history,subset.slice(30,60));
    assert.equal(part.rows,subset.length);
    assert.deepEqual(part.bonuses,full.bonuses);
    const b=Rewards.apply(part,buildState());
    assert.equal(b.path,full.path);
    assert.deepEqual(Array.from(b.ranks,([id,rank])=>[id,rank]),Object.entries(full.ranks));
  }
});
