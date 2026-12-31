'use strict';
// node --test "game design/talents/check.cjs"
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const readBook = require('./test-book.cjs');
const read = file=>fs.readFileSync(path.join(__dirname,file),'utf8');
const files=['catalog.js','design.js','equipment.js','art.js'];
const {byId,layouts,paths,allTalents,forecast,buildState,ExpeditionData,legacy,legacyGlyph,legacyDescription} =
  vm.runInNewContext(files.map(read).join('\n')+
    '\n;({byId,layouts,paths,allTalents,forecast,buildState,ExpeditionData,legacy,legacyGlyph,legacyDescription})');
const ids=Object.keys(byId);

test('GD-17 · пять талантов с независимым ростом силы',()=>{
  const rows=[
    ['HuntSeal','Печать охоты','Эпический',2],
    ['ThunderRing','Громовой круг','Эпический',2],
    ['SmokeTrail','Дымный след','Редкий',1],
    ['ReturnBanner','Знамя возвращения','Легендарный',3],
    ['FlameLegacy','Наследие пламени','Легендарный',3]
  ];
  assert.deepEqual(Object.keys(legacy),rows.map(([id])=>id));
  const run=buildState(),icons=new Set();
  for(const [id,name,rarity,power] of rows){
    const plan=legacy[id];
    assert.equal(byId[id].name,name);
    assert.equal(plan.rarity,rarity);
    assert.ok(plan.duration&&plan.effect);
    assert.ok(run.set(id,101));
    for(const n of [1,10,101])assert.ok(legacyDescription(id,n).includes(String(n*power)));
    const svg=legacyGlyph(id);
    assert.ok(svg.includes('<path')&&!svg.includes('undefined'));
    icons.add(svg);
  }
  assert.equal(icons.size,5);
  assert.equal(run.ranks.size,5);
});

test('Каждый талант встречается один раз, с описаниями рангов и иконкой',()=>{
  assert.equal(ids.length,allTalents.length);
  assert.equal(Object.keys(paths).length,3);
  assert.equal(ids.length,48);
  assert.deepEqual(['CheatDeath','Thor'].map(id=>byId[id].icon),[48,49]);
  assert.equal(byId.Thor.ranks[0].weight,0);
  assert.equal(byId.CheatDeath.ranks.length,3);
  for(const name of ['i-cheat-death','i-thunder']){
    assert.ok(fs.statSync(path.join(__dirname,'../../docs/concepts/VikingTemple/Art',name+'.png')).size>0);
  }
  assert.deepEqual(['Giant','Hunger','Lure','Call'].map(id=>byId[id].icon),[44,45,46,47]);
  for(const id of ['guard','fury','Press'])assert.equal(byId[id].ranks.length,4);
  for(const id of ['bastion','Roll','Overflow'])assert.equal(byId[id].ranks.length,3);
  assert.deepEqual([...Object.values(layouts).flat(2),...Object.keys(legacy)].sort(),[...ids].sort());
  for(const [key,rows] of Object.entries(layouts)){
    assert.equal(rows.flat().length,key==='None'?19:8);
    for(const id of rows.flat()){
      const t=byId[id];
      assert.equal(t.path,key);
      assert.ok(Number.isInteger(t.icon) && t.icon>=0 && t.icon<50);
      assert.ok(t.ranks.length);
      t.ranks.forEach(r=>assert.ok(r.effect && r.description && r.duration,id));
    }
  }
  for(const file of ['Saga/Talents.png','Saga/TraineesPortraits.png','Saga/CommonTalent.png',
    'Fonts/Nunito-900.ttf','Fonts/Ponomr/Ponomar-Regular.ttf']){
    assert.ok(fs.statSync(path.join(__dirname,'../../Assets/Resources',file)).size>0);
  }
  for(const script of files.concat('atlas.js'))assert.ok(read('index.html').includes('src="'+script+'"'));
  new vm.Script(read('atlas.js'));
});

test('Толкнуть доступен на каждом пути, на всех четырёх рангах ход сохраняется',()=>{
  const talent=byId.Push;
  assert.equal(talent.path,'None');
  assert.equal(talent.icon,26);
  assert.equal(talent.ranks.length,4);
  for(const [i,row] of talent.ranks.entries()){
    assert.match(row.description,/Не тратит ход\./);
    assert.equal(row.duration,i<2?'1 раз за этаж':'2 раза за этаж');
  }
  for(const path of Object.keys(paths)){
    const run=buildState();
    assert.ok(run.choose(path));
    assert.ok(run.set('Push',4));
  }
});

test('Каждый ранг доступен отдельно, за пределы рангов выйти нельзя',()=>{
  for(const talent of allTalents){
    const b=buildState(),id=talent.id;
    for(let i=1;i<=talent.ranks.length;i++){
      assert.ok(b.set(id,i));
      assert.equal(b.ranks.get(id),i);
    }
    assert.equal(b.set(id,talent.ranks.length+1),!!legacy[id]);
    assert.ok(b.set(id,0));
    assert.equal(b.ranks.size,0);
  }
});

test('Все упорядоченные пары, выбор пути, снятие блокировок и сброс',()=>{
  const groups=[['Hook','ReturnHit'],['Lure','Call'],['Pierce','Breath','Gather'],['Finish','Cover','Retreat']];
  for(const a of allTalents)for(const b of allTalents){
    if(a===b)continue;
    const run=buildState();
    run.set(a.id,1);
    const conflict=(a.path!=='None' && b.path!=='None' && a.path!==b.path) ||
      groups.some(row=>row.includes(a.id)&&row.includes(b.id)) ||
      (a.path==='Thrower' && b.id==='Split');
    assert.equal(run.set(b.id,1),!conflict,a.id+' → '+b.id);
    assert.ok(run.ranks.has(a.id));
    run.reset();
    assert.equal(run.path,null);
    assert.ok(run.set(b.id,1));
  }
  for(const group of groups)for(const id of group){
    const run=buildState();
    run.set(id,1);
    run.set(id,0);
    for(const other of group)assert.ok(!run.blocker(byId[other]));
  }
});

test('Ранний Раскол сохраняется без возможности улучшения. Отскок доступен',()=>{
  const run=buildState();
  assert.ok(run.set('Split',2));
  assert.ok(run.choose('Thrower'));
  assert.ok(run.set('Bounce',3));
  assert.ok(!run.set('Split',3));
  assert.equal(run.ranks.get('Split'),2);
  assert.ok(!run.choose('Guardian'));
  run.leave();
  assert.ok(!run.ranks.has('Bounce'));
  assert.equal(run.ranks.get('Split'),2);
  assert.ok(run.set('Split',3));
});

test('Пороги, перенос убийств и пределы. Два таланта работают вместе',()=>{
  const run=buildState();
  assert.ok(run.set('Giant',3) && run.set('Hunger',2));
  for (const [id,rows] of Object.entries({Giant:[[10,2],[8,4],[6,6]],Hunger:[[24,2],[18,3]]})){
    assert.equal(ExpeditionData.feats[id].length,rows.length);
    rows.forEach(([step,cap],i)=>{
      for(let k=0;k<=820;k++){
        const {bonus,left}=forecast(id,i+1,k);
        assert.equal(bonus,Math.min(cap,Math.floor(k/step)));
        assert.equal(left,bonus===cap?0:step-k%step);
        if(i>0)assert.ok(bonus>=forecast(id,i,k).bonus);
      }
    });
  }
  // Этажи 6–19, здоровье после 5-го, урон после 6-го.
  const enemies=[5,5,6,5,6,7,7,8,7,8,9,9,10,8];
  const cumulative=enemies.map((_,i)=>enemies.slice(0,i+1).reduce((a,b)=>a+b));
  assert.equal(cumulative.at(-1),100);
  assert.equal(cumulative.at(-1)-cumulative[4],73);
  assert.equal(cumulative.at(-1)-cumulative[9],36);
  const unlock=(id,offset,n)=>6+cumulative.findIndex(k=>forecast(id,1,k-offset).bonus>=n);
  assert.deepEqual([1,2].map(n=>unlock('Giant',0,n)),[7,9]);
  assert.deepEqual([1,2].map(n=>unlock('Hunger',5,n)),[11,14]);
});

test('Обновление из Excel не меняет ни один ранг в свежей выгрузке Unity',()=>{
  const book=readBook();
  const scripts=['catalog.js','equipment.js','design.js','rank-text.js','tuning.js'];
  const refreshed=vm.runInNewContext(scripts.map(read).join('\n')+'\n;Tuning.apply(book,{});allTalents',{book});
  assert.equal(refreshed.length,allTalents.length);
  const mismatches=[];
  for(const t of refreshed){
    assert.equal(book.ranks[t.id].length,t.ranks.length,t.id);
    assert.equal(byId[t.id].name,t.name,t.id);
    t.ranks.forEach((row,i)=>{
      const expected=byId[t.id].ranks[i];
      for(const field of ['effect','description','duration','rarity','weight']){
        if (row[field]!==expected[field]) mismatches.push({id:t.id,rank:i+1,field,game:expected[field],excel:row[field]});
      }
    });
  }
  assert.deepEqual(mismatches,[]);

  // Связанные числа в одном шаблоне должны менять свои параметры и только свой ранг.
  const sandbox=vm.runInNewContext([...scripts,'stats.js'].map(read).join('\n')+
    '\n;({Tuning,Stats})');
  const draft=sandbox.Tuning.draft(book);
  for(const [id,index,fields,edited] of [
    ['guard',3,['berserker.guard4','berserker.hits4'],[2,4]],
    ['fury',2,['berserker.pull3','berserker.range3'],[3,4]],
    ['Grit',1,['feat.Grit.2.power','feat.Grit.cap2'],[2,7]],
    ['Gather',2,['feat.Gather.3.power'],[3]]
  ]){
    const row=book.ranks[id][index], key=row.fields.find(k=>book.fields[k].kind==='template');
    const template=row.template.replace(/\{(\d)\}/g,(_,n)=>edited[+n]);
    draft.editText(id,index,key,template);
    assert.ok(!draft.invalid(key),id);
    fields.forEach((field,i)=>assert.equal(draft.current(field),edited[i],field));
  }
  sandbox.Tuning.apply(book,draft.changes());
  const s=sandbox.Stats.compute({path:'Berserker',ranks:{guard:4,fury:3,Grit:2,Gather:3},conditions:{heartsLost:5}});
  assert.deepEqual([s.guardLeft,s.take(2),s.cry.targets,s.cry.range,s.grit,s.gatherRange],[4,2,3,4,7,3]);
  const unchanged=sandbox.Stats.compute({path:'Berserker',ranks:{guard:1,fury:1,Grit:1,Gather:1},conditions:{heartsLost:5}});
  assert.deepEqual([unchanged.guardLeft,unchanged.take(2),unchanged.cry.targets,unchanged.cry.range,unchanged.grit,unchanged.gatherRange],
    [1,3,1,2,4,1]);
});
