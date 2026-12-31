'use strict';

const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const read=name=>fs.readFileSync(path.join(__dirname,name),'utf8');
const scripts=['catalog','equipment','design','waves','floors','boss-preview','stats','rewards','board'];
const source=scripts.map(n=>read(n+'.js')).join('\n');
const {BattleBoard:B,Stats,Rewards,Floors,BossPreview,buildState,allTalents,classes,ExpeditionData,waveData} =
  vm.runInNewContext(source+'\n;({BattleBoard,Stats,Rewards,Floors,BossPreview,buildState,allTalents,classes,ExpeditionData,waveData})',
    {esc:String,roman:['I','II','III'],build:{}});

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
  assert.equal(ranks,137);
});

test('Отображение волн, расстановка без объектов, цели и характеристики на любом обычном этаже',()=>{
  const off=Object.fromEntries(Floors.options.map(o=>[o.id,false]));
  const s=Stats.compute({floor:60});
  for(const f of [1,5,20,50,59,60,100,101,120,150,10001]){
    const field=Floors.generate(f,42,off);
    const model=B.analyze(field);
    assert.equal(model.cells.length,88);
    assert.equal(field.objects.length,f===50?4:0);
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

test('На 102-м этаже цепь показывает силу люстры до защиты и выделяет всю зону падения',()=>{
  for(const key of ['field.lampDamage','field.lampHpPercent']){
    assert.equal(ExpeditionData.values[key],waveData.tuning[key]);
  }
  const field=Floors.generate(102,7), chain=field.objects.find(o=>o.type==='chain');
  const model=B.analyze(field), stats=Stats.compute({floor:102}), selected=B.key(chain);
  const html=B.draw(model,0,stats,{selected});
  assert.match(B.summary(model,stats,selected),/Урон до защиты · 7\./);
  assert.match(html,/aria-label="Цепь люстры · урон до защиты 7 /);
  assert.equal((html.match(/\bblast\b/g)||[]).length,chain.area.length);
});

test('Особые испытания используют реальный этаж, не меняют волну и оставляют путь для отступления',()=>{
  const off=Object.fromEntries(Floors.options.map(o=>[o.id,false]));
  for(const [floor,trial] of [[99,null],[100,null],[101,null],[105,null],[110,'Bearer'],[120,'Rain'],
    [121,null],[130,'Hunt'],[140,'Bearer'],[150,'Rain'],[200,'Bearer'],[1001,null]]){
    const field=Floors.generate(floor,42,off);
    assert.equal(field.trial?.kind||null,trial);
    assert.equal(field.enemies.length,Floors.enemyCount(floor));
    if(!trial)continue;
    const model=B.analyze(field);
    if(trial==='Rain'){
      const turn3=Floors.generate(floor,42,{...off,trialTurn:3});
      assert.deepEqual(turn3.enemies,field.enemies);
      assert.equal(turn3.trial.rain.length,0);
      assert.equal(new Set(field.trial.rain.map(B.key)).size,3);
      assert.ok(model.cells.some(c=>c.free&&!c.rain));
      assert.ok(field.trial.rain.some(c=>B.key(c)===B.key(field.player)));
      assert.equal(field.trial.power,waveData.stats['warrior.3'][1]+Math.floor((floor-101)/20));
      continue;
    }
    assert.equal(field.trial.carrier.type,'warrior');
    if(trial==='Hunt'){
      assert.equal(field.trial.steps,2);
      assert.equal(B.hunterRoute(Floors.generate(floor,42,{...off,trialTurn:1})).length,1);
      assert.equal(model.route.length,2);
    }
  }
});

test('Знамя защищает только соседей, печать и молнии разрешают равенство по индексу клетки',()=>{
  const field=Floors.generate(110,1), a={type:'warrior',hp:30,x:3,y:2}, b={...a,x:2,y:2};
  field.objects=[];
  field.enemies=[a,b];
  field.trial.carrier=a;
  const model=B.analyze(field);
  const s=Stats.compute({floor:110,bonuses:{edge:7},ranks:{HuntSeal:10,FlameLegacy:11,ThunderRing:20},conditions:{ringSteps:2}});
  assert.equal(B.against(model,s,a).melee,8);
  assert.equal(B.against(model,s,b).melee,6);
  assert.equal(model.marked,b);
  const chosen=model.cells.find(c=>B.key(c)===B.key(a));
  const action=B.legacyAction(model,s,chosen);
  assert.equal(action.seal,15);
  assert.equal(action.crack.power,33);
  const step=model.cells.find(c=>c.x===3&&c.y===1);
  assert.equal(B.legacyAction(model,s,step).targets.length,2);
  field.enemies=[b];
  assert.equal(B.against(model,s,b).melee,8);
  assert.equal(B.legacyAction(model,s,step).targets.length,1);
});

test('Все уровни спутников используют цены из книги. Карта Роджера показывает оба результата',()=>{
  assert.equal(ExpeditionData.values['gold.runPercent'],80);
  const prices=[[285,2],[550,3],[1200,4],[2500,5]];
  for(const ally of ExpeditionData.gear.allies){
    assert.deepEqual(Array.from(ally.levels.slice(1),v=>[v.gold,v.gems]),prices);
  }
  assert.equal(Stats.rogerPreview(3,4),'Здоровье 7 → 8 (+1)\nАтака 7 → 8 (+1)');
  const ally=Stats.compute({gear:{ally:'roger',allyLevel:3},bonuses:{roger:4}}).ally;
  assert.deepEqual([ally.level,ally.hp,ally.damage],[3,7,7]);
  const clean=Stats.compute({gear:{ally:'roger',allyLevel:3}}).ally;
  assert.deepEqual([clean.level,clean.hp,clean.damage],[3,3,3]);
});

test('Прогноз Лучника не тратит стрелы. Нож, последний выстрел и шаг совпадают с боем',()=>{
  const gear={ally:'archer',allyLevel:3};
  const archer=Floors.generate(31,83,{},gear).ally;
  assert.equal(archer.arrows,3);
  assert.equal(Floors.generate(31,83,{},{...gear,allyArrows:0}).ally.arrows,0);
  for(let level=1;level<=5;level++){
    const ally=Stats.compute({gear:{...gear,allyLevel:level}}).ally;
    assert.deepEqual([ally.knife,ally.limit,ally.range],[level+1,3,3]);
  }
  const field={player:{x:1,y:0},ally:{...archer,x:3,y:1},objects:[],enemies:[]};
  const foe={x:3,y:2,type:'warrior',hp:30};
  field.enemies=[foe];
  let turn=B.allyAction(field);
  assert.deepEqual([turn.action,turn.power,turn.arrowsAfter],['attack',4,3]);
  for(const distance of [2,3]){
    foe.y=1+distance;
    field.ally.arrows=1;
    const weak={...foe,hp:3};
    field.enemies=[foe,weak];
    turn=B.allyAction(field);
    assert.equal(turn.target,weak);
    assert.deepEqual([turn.action,turn.power,turn.arrowsAfter,field.ally.arrows],['attack',7,0,1]);
  }
  for(const [arrows,distance] of [[0,2],[0,3],[3,4]]){
    field.ally.arrows=arrows;
    field.enemies=[{...foe,y:1+distance}];
    turn=B.allyAction(field);
    assert.deepEqual([turn.action,turn.arrowsAfter,Floors.distance(turn.step,field.ally)],['step',arrows,1]);
  }
  field.ally.arrows=0;
  field.enemies=[{...foe,y:2}];
  turn=B.allyAction(field);
  assert.deepEqual([turn.action,turn.power,turn.arrowsAfter],['attack',4,0]);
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

test('Ледяные глыбы перекрывают четыре клетки до размещения спутника даже без декора',()=>{
  const field=Floors.generate(50,42,{decor:false});
  const model=B.analyze(field);
  assert.equal(model.cells.filter(c=>!c.blocked).length,84);
  assert.ok(field.objects.every(o=>o.type==='glacier'&&model.cells.some(c=>B.key(c)===B.key(o)&&c.blocked)));
  const withAlly=Array.from({length:50},(_,seed)=>Floors.generate(50,seed,{}, {ally:'bjorn'}));
  assert.ok(withAlly.every(f=>!f.objects.some(o=>B.key(o)===B.key(f.ally))));
});

test('Предупреждения, урон и раскол души совпадают со сценариями PlayMode',()=>{
  function scenario(floor,opt){
    const field=Floors.generate(floor,42);
    const preview=BossPreview.preview(field,opt);
    const model=B.analyze(field);
    assert.ok(model.cells.some(c=>c.free&&!c.warning));
    const stats=Stats.compute({floor,path:'Berserker'});
    assert.doesNotMatch(B.summary(model,stats,''),/undefined|NaN/);
    assert.doesNotMatch(B.summary(model,stats,B.key(field.enemies[0])),/undefined|NaN/);
    assert.equal(new Set(preview.areas.map(B.key)).size,preview.areas.length);
    return {field,preview,model};
  }
  const gate=scenario(20,{hp:36});
  assert.equal(gate.field.enemies[0].plates,2);
  assert.equal(gate.preview.areas[0].power,2);
  assert.equal(gate.preview.areas.length,1);
  assert.equal(scenario(20,{hp:15}).preview.action,'fury');
  const jarl=scenario(50,{hp:90,boss:{x:5,y:3},hero:{x:3,y:1}});
  assert.equal(B.key(jarl.preview.rock),'2,1');
  assert.equal(jarl.preview.areas[0].power,4);
  assert.equal(jarl.field.enemies[0].absorb,10);
  assert.equal(scenario(50,{broken:15,hp:40}).preview.areas[0].power,5);
  const lord=scenario(100,{hp:240,hero:{x:4,y:4}});
  assert.deepEqual(Array.from(lord.preview.areas,B.key).sort(),['4,3','4,4','4,5']);
  const echo=scenario(100,{hp:120,action:'jump',hero:{x:4,y:4}});
  assert.equal(echo.preview.areas.find(c=>B.key(c)==='4,4').power,3);
  assert.equal(echo.preview.areas.filter(c=>c.power===2).length,4);
  const split=scenario(100,{hp:53,action:'echo'}).field;
  assert.deepEqual(Array.from(split.enemies,c=>c.hp),[27,26]);
  assert.equal(scenario(100,{hp:1}).field.enemies.length,1);
  for(const hp of [360,240,120,60,1]){
    for(const [action] of scenario(100,{hp}).preview.moves){
      for(const hero of [{x:0,y:0},{x:0,y:7},{x:10,y:0},{x:10,y:7}])scenario(100,{hp,hero,action});
    }
  }
});

test('Щиты, остаток пластин и частичный урон по обеим частям для каждого пути Викинга',()=>{
  for(const path of ['Guardian','Berserker','Thrower']){
    for(const [floor,hp] of [[20,40],[50,90],[100,53]]){
      const ranks=path==='Thrower'?{Pierce:1}:{Finish:1};
      const stats=Stats.compute({floor,path,ranks,bonuses:{edge:6}});
      const field=Floors.generate(floor,42);
      BossPreview.preview(field,{hp,hero:{x:5,y:4},boss:{x:4,y:4}});
      const model=B.analyze(field);
      assert.equal(B.key(model.hero),'5,4');
      assert.equal(B.key(field.enemies[0]),'4,4');
      for(const enemy of field.enemies){
        const damage=B.against(model,stats,enemy).melee;
        const actual=Math.max(0,damage-(enemy.absorb||0));
        const summary=B.summary(model,stats,B.key(enemy));
        assert.ok(summary.includes('удар топором −'+actual),path+' '+floor);
        assert.equal(actual,floor===20?0:floor===50?Math.max(0,damage-10):damage);
      }
    }
  }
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
