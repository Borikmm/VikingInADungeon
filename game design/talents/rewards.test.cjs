'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const scripts = ['catalog','design','waves','floors','equipment','stats','rewards'];
const source = scripts.map(name => fs.readFileSync(path.join(__dirname,name+'.js'),'utf8')).join('\n');
const {Rewards,Floors,Stats,buildState,paths,byId,ExpeditionData,classes} = vm.runInNewContext(source +
  '\n;({Rewards,Floors,Stats,buildState,paths,byId,ExpeditionData,classes})');
const {values,cards} = ExpeditionData;

test('На входе учитываются только пройденные этажи, путь и боссы не дают обычной карты',()=>{
  const cases = [[1,0],[4,3],[5,3],[6,4],[20,18],[21,18],[22,19],[50,47],[51,47],
    [60,56],[100,96],[101,96],[102,97],[110,105]];
  for (const [floor,expected] of cases) {
    const run = Rewards.generate(floor,42,{path:'Berserker'});
    assert.equal(Rewards.count(floor),expected);
    assert.equal(run.count,expected);
    assert.equal(run.history.filter(e=>e.kind!=='path').length,expected);
    assert.equal(run.path,floor>4 ? 'Berserker' : null);
    for (const row of run.history) {
      assert.ok(row.floor<floor && ![20,50,100].includes(row.floor));
      assert.equal(row.kind==='path',row.floor===4);
    }
  }
  for (const f of [0,2.1,NaN,Infinity]) assert.throws(()=>Rewards.generate(f,1));
});

test('Тот же номер варианта сохраняет префикс вылазки, включая раздачи',()=>{
  const short = Rewards.generate(60,'abc');
  const long = Rewards.generate(143,'abc');
  assert.deepEqual(short.history,long.history.slice(0,short.history.length));
  assert.deepEqual(short,Rewards.generate(60,'abc'));
  assert.notDeepEqual(short.history,Rewards.generate(60,'xyz').history);
  const choices = new Set(Array.from({length:48},(_,i)=>Rewards.generate(5,i).path));
  assert.deepEqual([...choices].sort(),Object.keys(paths).sort());
});

test('Все предложения имеют актуальный ранг, вес и редкость, выбор совместим с картой',()=>{
  const chosen = new Set();
  for (const path of Object.keys(paths)) {
    for (let seed=1;seed<=12;seed++) {
      const run = Rewards.generate(114,seed,{path,gear:{skin:1,quests:1}});
      const build = buildState();
      const prior = {};
      for (const row of run.history) {
        const f = row.floor;
        const opts = row.offers;
        assert.equal(new Set(opts.map(c=>c.id)).size,opts.length);
        assert.ok(opts.some(c=>c.id===row.id && c.rank===row.rank));
        if (row.kind==='path') {
          assert.equal(row.rarity,null);
          assert.equal(row.id,path);
          assert.equal(opts.length,3);
          assert.ok(build.choose(row.id));
          continue;
        }
        assert.equal(opts.length,f>20 ? 4 : 3);
        if (f===5) assert.ok(opts.every(c=>c.kind==='talent'));
        if (f>100) assert.equal(opts.slice(0,2).map(c=>c.id).join(','),'edge,heart');
        for (const c of opts) {
          if (c.kind==='talent') {
            const t = byId[c.id];
            assert.ok(!build.blocker(t));
            assert.ok(t.path==='None' || t.path===build.path);
            assert.equal(c.rank,(build.ranks.get(c.id)||0)+1);
            assert.equal(c.weight,t.ranks[t.icon>=50?0:c.rank-1].weight);
            assert.equal(c.rarity,t.ranks[t.icon>=50?0:c.rank-1].rarity);
            if (t.group===1) assert.ok(f>=9);
            if (t.group===2) assert.ok(f>=17);
            if (c.id==='Barrel') assert.ok(f>=values['ach.FieldBarrel.floor']);
            if (c.id==='speed') assert.ok(f>=5);
          } else {
            const tier = cards[c.id].tier;
            assert.equal(c.rarity,classes[tier-1]);
            const base = values['draw.'+['common','unusual','rare','epic','legendary'][tier-1]];
            const factor = values['draw.'+c.id] ?? 100;
            assert.equal(c.weight,Math.max(1,Math.floor(base*factor/100)));
            if (c.id.startsWith('heal')) {
              assert.ok(row.missing > (f>100 ? Math.ceil(row.maxHp/2) : 0));
              assert.equal(c.id,f>20 ? 'heal4' : [6,10,14,18].includes(f) ? 'heal3' : 'heal2');
            }
            if (['edge','heart','armor'].includes(c.id)) {
              assert.equal(c.rank,(prior[c.id]||0)+1);
              if (f<=100 || c.id==='armor') assert.ok(c.rank<=values['reward.'+c.id+'Cap']);
            }
            if (['armor','ward'].includes(c.id)) assert.ok((prior.armor||0)<row.maxHp);
          }
        }
        if (row.kind==='talent') assert.ok(build.set(row.id,row.rank));
        else prior[row.id] = (prior[row.id]||0)+1;
        chosen.add(row.id);
      }
      assert.deepEqual(Object.entries(run.ranks),[...build.ranks].map(([id,n])=>[id,n]));
      for (const id of ['heart','edge','armor','roger']) assert.equal(run.bonuses[id],prior[id]||0);
    }
  }
  for (const id of ['Giant','Hunger','Lure','Call','Hook','ReturnHit']) assert.ok(chosen.has(id),id);
});

test('Ранняя покупка «Раскола» переживает смену пути. Применение заменяет предыдущую сборку',()=>{
  const run = Array.from({length:48},(_,seed)=>Rewards.generate(30,seed,{path:'Thrower'}))
    .find(r=>r.ranks.Split);
  assert.ok(run && run.firstTaken.Split<4);
  assert.ok(run.history.every(r=>r.floor<4 || !r.offers.some(c=>c.id==='Split')));
  const build = buildState();
  build.set('guard',2);
  Rewards.apply(run,build);
  assert.equal(build.path,'Thrower');
  assert.deepEqual(Object.fromEntries(build.ranks),{...run.ranks});
  Rewards.apply(Rewards.generate(1,1),build);
  assert.equal(build.path,null);
  assert.equal(build.ranks.size,0);
});

test('Бонусы храма и прошлого босса, шестая карта Роджера, обновление без повтора',()=>{
  const runs = Array.from({length:30},(_,seed)=>Rewards.generate(72,seed,{
    bossReward:true,barrelUnlocked:true,gear:{temple:2,ally:'roger'}
  }));
  let rerolls = 0;
  for (const run of runs) {
    const redraws = run.history.filter(row=>row.redraws?.length);
    assert.ok(redraws.length<=1);
    assert.deepEqual(run.rerolls,redraws.map(row=>row.floor));
    rerolls += redraws.length;
    for (const row of run.history) {
      if (row.kind==='path') continue;
      assert.equal(row.offers.length,6);
      assert.equal(row.offers.at(-1).id,'roger');
      if (row.redraws.length && row.floor<20) {
        const removed = new Set(row.redraws[0].slice(0,-1).map(c=>c.id));
        assert.ok(row.offers.every(c=>!removed.has(c.id)));
      }
    }
    assert.equal(run.bonuses.roger,run.history.filter(row=>row.id==='roger').length);
  }
  assert.ok(rerolls>0);
  assert.ok(runs.some(r=>r.history.some(row=>row.floor<7 && row.offers.some(c=>c.id==='Barrel'))));
});

test('Стартовые дары не заменяют награды и сохраняются после применения сборки и перехода за сотый этаж',()=>{
  for (const temple of [0,1,2,3,4,5]) {
    const gear={temple};
    const gifts=temple===5 ? {Thor:1,CheatDeath:1} : temple===4 ? {Thor:1} : {};
    for (const f of [1,60,101,105]) {
      const run=Rewards.generate(f,23,{gear});
      assert.deepEqual({...run.starting},gifts);
      assert.equal(run.count,Rewards.count(f));
      assert.equal(run.history.length,run.count+Number(f>4));
      assert.equal(run.rerollLimit,temple===5?2:temple>=2?1:0);
      const applied=Rewards.apply(run,buildState());
      assert.deepEqual(Object.fromEntries(applied.ranks),{...run.ranks});
      for (const rows of run.history) for (const c of rows.offers) {
        assert.notEqual(c.id,'Thor');
        if (c.id==='CheatDeath') {
          assert.ok(temple>=3 && c.rank>(gifts.CheatDeath||0));
          assert.equal(c.rarity,classes[4]);
        }
      }
    }
  }
});

test('Гарантия наследия совместима с храмом и Роджером, при перебросе меняется только непоказанная часть очереди',()=>{
  const build=buildState(), gear={temple:5,ally:'roger'};
  build.choose('Berserker');
  const state={gear,build,options:{gear},bonuses:{edge:6,heart:6,armor:0,roger:0},maxHp:18,missing:0};
  const deal=prior=>Rewards.deal(105,state,()=>0,prior).offers;
  const initial=deal(), next=deal(initial);
  assert.notEqual(initial[2].id,next[2].id);
  for (const cards of [initial,next]) {
    assert.deepEqual(Array.from(cards,c=>c.id).slice(0,2),['edge','heart']);
    assert.ok(byId[cards[2].id].icon>=50);
    assert.ok(cards.slice(0,5).some(c=>c.rarity===classes[3]));
    assert.equal(cards.length,6);
    assert.equal(cards.at(-1).id,'roger');
    assert.equal(new Set(cards.map(c=>c.id)).size,cards.length);
  }
  state.order=['HuntSeal'];
  assert.equal(deal(next)[2].id,'HuntSeal');
});
test('Наследие открывается с 101-го, пятёрки перебираются без повторов',()=>{
  const rows=Rewards.generate(326,123,{gear:{temple:5}}).history;
  const guaranteed=[];
  for(const row of rows){
    if(row.floor<=100)assert.ok(!row.offers.some(c=>byId[c.id]?.icon>=50));
    else if(row.floor%5===0) {
      const offer=row.offers[2];
      assert.ok(byId[offer.id].icon>=50);
      guaranteed.push(offer.id);
    }
  }
  assert.equal(guaranteed.length,45);
  for(let i=0;i<45;i+=5)assert.equal(new Set(guaranteed.slice(i,i+5)).size,5);
});

test('Храм V сохраняет гарантию на обеих заменах и предлагает следующий ранг спасения',()=>{
  let twice=false, upgrade=false;
  for(let seed=1;seed<=50;seed++){
    const run=Rewards.generate(108,seed,{gear:{temple:5,ally:'roger'}});
    assert.ok(run.rerolls.length<=2);
    twice ||= run.rerolls.length===2;
    let armor=0;
    for(const row of run.history){
      if(row.kind==='path')continue;
      for(const draw of [...row.redraws,row.offers]){
        const main=draw.slice(0,-1);
        if(armor<Math.min(row.maxHp,values['reward.armorCap']))assert.ok(main.some(c=>c.rarity===classes[3]));
        upgrade ||= main.some(c=>c.id==='CheatDeath'&&c.rank===2);
        if(row.floor>100)assert.deepEqual(Array.from(main.slice(0,2),c=>c.id),['edge','heart']);
      }
      if(row.id==='armor')armor++;
    }
  }
  assert.ok(twice && upgrade);
});

test('Счёт каждого таланта идёт с этажа после первого ранга и не сбрасывается боссом',()=>{
  const seen = new Set();
  for (let seed=0;seed<12;seed++) {
    const run = Rewards.generate(121,seed,{path:'Berserker'});
    for (const id of ['Giant','Hunger']) {
      const first = run.history.find(c=>c.id===id);
      let total = 0;
      if (first) {
        seen.add(id);
        for (let f=first.floor+1; f<run.floor; f++) total += Floors.enemyCount(f);
        assert.equal(Rewards.generate(first.floor+1,seed,{path:'Berserker'}).kills[id],0);
      }
      assert.equal(run.kills[id],total);
    }
  }
  assert.equal(seen.size,2);
});

test('Одноэтажные бонусы истекают. На глубине Заточка и Закалка превышают обычные лимиты',()=>{
  const used = new Set();
  for (let f=2;f<=120;f++) {
    const run = Rewards.generate(f,6);
    const previous = run.history.find(c=>c.floor===f-1);
    for (const id of ['ward','strike','dash','power']) {
      assert.equal(run.bonuses[id],Number(previous?.id===id));
      if (run.bonuses[id]) used.add(id);
    }
  }
  assert.ok(used.size>=1);
  const deep = Rewards.generate(250,6);
  assert.ok(deep.bonuses.edge>values['reward.edgeCap']);
  assert.ok(deep.bonuses.heart>values['reward.heartCap']);
});

test('Применение истории сохраняет здоровье, урон, броню и здоровье Роджера из предпросмотра',()=>{
  const gear = {quests:2,skin:3,axe:4,ally:'roger',allyLevel:3,temple:3};
  for (const path of Object.keys(paths)) {
    const options = {path,gear,barrelUnlocked:true,bossReward:true};
    const r = Rewards.generate(60,1,options);
    const build = Rewards.apply(r,buildState());
    const snapshot = Stats.compute({...r,gear});
    const applied = Stats.compute({...r,gear,path:build.path,ranks:build.ranks});
    assert.equal(applied.hp,snapshot.hp);
    assert.equal(applied.melee,snapshot.melee);
    assert.equal(applied.ward,snapshot.ward);
    assert.equal(applied.ally.hp,snapshot.ally.hp);
    assert.equal(applied.warnings.length,0);
    assert.ok(Number.isInteger(applied.hp) && applied.hp>0);
    assert.equal(r.history.filter(row=>row.kind!=='path').length,56);
  }
});
