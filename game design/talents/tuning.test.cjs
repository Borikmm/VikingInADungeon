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

function wording(t,id,i,kind,raw,key=id+'.'+kind){
  const rank=t.ranks[id][i];
  rank.fields.push(key);
  rank[kind]=raw;
  t.fields[key]={kind,value:raw,max:kind==='name'?80:1000};
  return key;
}

test('Видимый текст, игровой шаблон и числа связаны в обоих направлениях',()=>{
  const {Tuning,byId}=model(),book=sample();
  const key=wording(book,'Pierce',0,'template','Урон {0}, за этаж {1}.');
  const name=wording(book,'Pierce',0,'name','Пробой');
  const effect=wording(book,'Pierce',0,'effect','Удар');
  const d=Tuning.draft(book);
  const edit=(k,v)=>d.editText('Pierce',0,k,v);
  edit(key,'Урон 7, за этаж 2.');
  assert.deepEqual({...d.changes()},{damage:7,uses:2});
  edit(key,'Если враг цел, +7.\nЗа этаж 2.');
  edit(name,'Пронзающий удар');
  edit(effect,'Сила 12');
  edit(effect,'Сила 17');
  assert.equal(d.current(key),'Если враг цел, +{0}.\nЗа этаж {1}.');
  d.set('damage',5);
  Tuning.apply(book,d.changes());
  assert.equal(d.view('Pierce',0,key).text,'Если враг цел, +5.\nЗа этаж 2.');
  assert.equal(byId.Pierce.name,'Пронзающий удар');
  assert.equal(byId.Pierce.ranks[0].effect,'Сила 17');
  assert.equal(byId.Pierce.ranks[0].description,d.view('Pierce',0,key).text);
  Tuning.apply(book,{});
  assert.equal(byId.Pierce.name,'Пробой');
  assert.equal(byId.Pierce.ranks[0].description,'Урон 2, за этаж 1.');
});

test('Шаг, сила и предел не путаются при равных значениях. Ошибка не меняет ни одного числа',()=>{
  const {Tuning}=model(),book=sample();
  const k=wording(book,'Giant',0,'template','За {1} убийств +{0}, предел {2}.');
  for(const key of ['step','power','cap'])Object.assign(book.fields[key],{min:1,max:999});
  const d=Tuning.draft(book);
  const edit=s=>d.editText('Giant',0,k,s);
  edit('За 8 убийств +2, предел 2.');
  assert.deepEqual({...d.changes()},{step:8,power:2});
  for(const text of ['За 12 убийств +3, предел .','За 7 убийств +4, предел 1000.',
    'За 2 убийства +2,5, предел 2.','За 2 убийства −2, предел 3.', 'За 8 убийств +2, предел 2. Ещё 3']){
    edit(text);
    assert.ok(d.invalid(k),text);
    assert.deepEqual({...d.changes()},{step:8,power:2});
    const restored=Tuning.draft(book,JSON.parse(JSON.stringify(d.edits)));
    assert.equal(restored.view('Giant',0,k).text,text);
    assert.ok(restored.invalid(k));
  }
  edit('За 8 убийств +2, предел 3.');
  assert.equal(d.invalid(k),false);
  assert.deepEqual({...d.changes()},{step:8,power:2,cap:3});
});

test('Общие ранги и базовый урон учитываются при вводе итоговой цифры',()=>{
  const {Tuning,byId}=model(),book=sample();
  book.values['guardian.counter']=1;
  book.values['guardian.bossCounter']=2;
  book.values['guardian.riposte']=1;
  book.fields['guardian.riposte']={kind:'value',value:1,min:1,max:20};
  book.ranks.riposte=[0,1].map(()=>({fields:['guardian.riposte'],rarity:3}));
  for(const i of [0,1]){
    wording(book,'riposte',i,'effect','Ответ — {0}');
    wording(book,'riposte',i,'template','Босс получит {0}.','boss'+i);
  }
  const d=Tuning.draft(book);
  d.editText('riposte',1,'riposte.effect','В ответ — 6');
  assert.ok(d.invalid('riposte.effect'));
  d.editText('riposte',1,'riposte.effect','В ответ — 7');
  assert.equal(d.current('guardian.riposte'),3);
  assert.equal(d.view('riposte',1,'boss1').text,'Босс получит 8.');
  assert.equal(d.view('riposte',0,'riposte.effect').text,'В ответ — 4');
  d.editText('riposte',1,'boss1','Босс получит 10.');
  Tuning.apply(book,d.changes());
  assert.equal(byId.riposte.ranks[0].effect,'В ответ — 5');
  assert.equal(byId.riposte.ranks[1].effect,'В ответ — 9');
});

test('Синие сердца склоняются, фиксированный ход и дальность не меняют силу',()=>{
  const {Tuning}=model(),book=sample();
  const k=wording(book,'Pierce',0,'template','За удар {3}.');
  book.ranks.Roll=[{fields:['damage'],power:2}];
  const roll=wording(book,'Roll',0,'template','До {0} врагов. На 1 ход.');
  book.ranks.Push=[{fields:['damage'],power:2}];
  const push=wording(book,'Push',0,'template','На {2}. Урон {0}.');
  const d=Tuning.draft(book);
  d.editText('Pierce',0,k,'За удар 5 синих сердца.');
  assert.equal(d.view('Pierce',0,k).text,'За удар 5 синих сердец.');
  d.editText('Roll',0,roll,'До 2 врагов. На 3 хода.');
  assert.ok(d.invalid(roll));
  d.editText('Push',0,push,'На 2 клетки. Урон 6.');
  assert.ok(d.invalid(push));
  assert.equal(d.current('damage'),5);
  d.editText('Push',0,push,'На 1 клетку. Урон 6.');
  assert.equal(d.current('damage'),6);
});

test('Текстовый черновик сохраняется, проверяется и обнаруживает конфликт с Excel',()=>{
  const {Tuning}=model(),book=sample();
  const k=wording(book,'Pierce',0,'name','Пробой');
  const d=Tuning.draft(book);
  for(const bad of [' ', '<b>Удар</b>', '{0}', 'а'.repeat(81),'Имя\nслово']){
    d.editText('Pierce',0,k,bad);
    assert.ok(d.invalid(k),bad);
  }
  d.editText('Pierce',0,k,'«Удар» & сила');
  book.fields[k].value='Новое имя из книги';
  const restored=Tuning.draft(book,JSON.parse(JSON.stringify(d.edits)));
  assert.ok(restored.conflict(k));
  restored.set(k,restored.current(k));
  assert.equal(restored.changes()[k],'«Удар» & сила');
  assert.ok(!restored.conflict(k));
});
