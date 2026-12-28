'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');

function model(){
  const source=['catalog','design','equipment','stats','rank-text','tuning']
    .map(name=>fs.readFileSync(path.join(__dirname,name+'.js'),'utf8')).join('\n');
  return vm.runInNewContext(source+'\n;({Tuning,Stats,byId,forecast,ExpeditionData})');
}
function sample(){
  return {
    values:{'berserker.fury':1,'draw.epic':7},
    ranks:{
      Pierce:[{fields:['damage','uses','tier'],power:2,uses:1,rarity:3,template:'Урон {0}'}],
      fury:[1,2].map(()=>({fields:['berserker.fury'],rarity:3})),
      Giant:[{fields:['step','power','cap'],step:10,cap:2,power:1,rarity:3}],
      Call:[{fields:['block'],power:0,uses:1,rarity:3}],
      Lure:[{fields:['magic'],arrows:1,magic:0,barrier:0,rarity:3}]
    },
    fields:{
      damage:{kind:'power',min:0,max:999,value:2},uses:{kind:'uses',min:0,max:100,value:1},
      tier:{kind:'rarity',min:1,max:5,value:3},'berserker.fury':{kind:'value',value:1,min:1,max:20},
      step:{kind:'step',value:10},power:{kind:'power',value:1},cap:{kind:'cap',value:2},
      magic:{kind:'magic',value:0},block:{kind:'power',value:0}
    }
  };
}

test('Сила, частота, редкость и связанный коэффициент работают до записи и после отмены',()=>{
  const {Tuning,Stats,byId,ExpeditionData}=model(),book=sample();
  const attack=()=>Stats.compute({path:'Berserker',floor:60,ranks:{fury:2,Pierce:1},conditions:{wounded:true,full:true}}).melee;
  Tuning.apply(book,{});
  const base=attack();
  Tuning.apply(book,{damage:7,uses:0,tier:4,'berserker.fury':3});
  const {description,duration,rarity,weight}=byId.Pierce.ranks[0];
  assert.deepEqual([description,duration,rarity,weight],['Урон 7','Без ограничений','Эпический',7]);
  assert.equal(ExpeditionData.feats.Pierce[0].uses,0);
  assert.match(byId.fury.ranks[0].effect,/\+3/);
  assert.match(byId.fury.ranks[1].effect,/\+6/);
  assert.equal(attack()-base,9);
  Tuning.apply(book,{});
  assert.equal(attack(),base);
  assert.equal(ExpeditionData.feats.Pierce[0].uses,1);
});

test('Черновик объединяет независимые изменения и помечает конкурирующие значения',()=>{
  const {Tuning}=model(),book=sample();
  const a=Tuning.draft(book);
  a.set('damage',5);
  a.set('uses',0);
  a.set('tier',4);
  a.set('berserker.fury',3);
  assert.equal(a.owners['berserker.fury'].length,2);
  book.fields.damage.value=4;
  book.fields.tier.value=4;
  const b=Tuning.draft(book,a.edits);
  assert.ok(b.conflict('damage')&&!b.conflict('uses'));
  assert.ok(!b.edits.tier);
  b.set('damage',5);
  assert.ok(!b.conflict('damage'));
  for(const n of ['',-1,1000,1.5]){
    b.set('damage',n);
    assert.ok(b.invalid('damage'));
    assert.equal(b.changes().damage,undefined);
  }
  b.set('damage',4);
  assert.ok(!b.edits.damage);
  assert.equal(b.changes().uses,0);
});

test('Пороги и размер прибавки, перехват магии и блоки меняют симуляцию',()=>{
  const {Tuning,Stats,forecast}=model();
  Tuning.apply(sample(),{step:5,power:2,cap:7,magic:1,block:2});
  assert.equal(forecast('Giant',1,11).bonus,4);
  assert.equal(forecast('Giant',1,11).left,4);
  assert.equal(forecast('Giant',1,20).bonus,7);
  const base={path:'Guardian',floor:60};
  assert.equal(Stats.compute({...base,ranks:{Call:1,bastion:2}}).maxBlocks,4);
  const shot=Stats.compute({...base,ranks:{Lure:1},conditions:{shieldDown:true,lure:true}});
  assert.equal(shot.receive(4,'magic').incoming,0);
});
