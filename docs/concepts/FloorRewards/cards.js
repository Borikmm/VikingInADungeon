'use strict';
// Values for the read-only preview. No rolls, inventory access or persistent state.
const versions=[
 ['forge','Кузница','Крупные медальоны и одинаковое положение эффекта на всех картах.'],
 ['ash','Иггдрасиль','Награды на ветвях древа. Краткое описание на светлом пергаменте.'],
 ['flags','Знамёна','Цвет и число звёзд передают редкость. Печать указывает на путь.'],
 ['ledger','Книга саг','Награды читаются по строкам. Для сравнения посмотри на соседние эффекты.'],
 ['aurora','Северное сияние','Выбери строку слева и прочти подробности справа. Подтверди кнопкой «Выбрать».']
];
const rankNames=['','Обычная','Необычная','Редкая','Эпическая','Легендарная'];
const rarity={Обычный:1,Необычный:2,Редкий:3,Эпический:4,Легендарный:5};
const asset='../TalentTree/Ash/PNG/';
const paths=Object.fromEntries(window.TALENTS.paths.map(p=>[p.id,p]));
const types={Berserker:'Урон',Guardian:'Защита',Thrower:'Дальность',Sniper:'Урон',Scout:'Стрелы'};
const traits={Berserker:'red',Guardian:'blue',Thrower:'green',Sniper:'violet',Scout:'jade'};
const roman=['','I','II','III','IV'];
const skills=Object.fromEntries(window.TALENTS.talents.map(s=>[s.id,s]));
function talent(id,n=1){
 const t=skills[id],rank=t.ranks[n-1],basic=t.ranks.some(r=>r.id!==rank.id);
 const owner=t.path==='None'?'Общие':paths[t.path].name;
 const badge=t.path==='None'?'../../../Assets/Resources/Saga/CommonTalent.png':asset+'portraits/'+t.path+'.png';
 const duration=rank.duration?.replace(/^Уровень \d\/\d\s*·?\s*/,'');
 return {id:rank.id,name:t.name+(basic?' '+roman[n]:''),level:rarity[rank.rarity],icon:asset+'talents/'+id+'.png',
   kind:'Талант',owner,badge,trait:traits[t.path]||'common',effect:rank.effect,description:rank.description,
   rank:t.ranks.length>1?[n,t.ranks.length]:null,footer:duration||'',warning:rank.warning};
}
function pathCard(id){
 const p=paths[id];
 return {id,name:p.name,level:0,path:true,owner:types[id],trait:traits[id],icon:asset+'portraits/'+id+'.png',
   effect:p.effect,description:p.description,warning:p.warning};
}
const oneTime='../TalentBar/Forge/PNG/talents/';
const other={
 strike:['Натиск',1,'Урон','orange','+3 к первой атаке','Первое убийство врага восстановит тебе 1 ед. здоровья.','На следующий этаж'],
 dash:['Рывок',1,'Ловкость','green','Два шага подряд','Нажми «Рывок» слева. После первого шага враги пропустят ход.','На следующий этаж'],
 ward:['Оберег',1,'Защита','blue','+2 к броне','Получишь синие сердца на один этаж. Их не может быть больше, чем красных.','На следующий этаж'],
 heart:['Закалка',2,'Здоровье','red','+1 сердце','Ты получишь красное сердце. Запас здоровья тоже вырастет на 1.','До конца вылазки'],
 edge:['Заточка',2,'Урон','orange','+1 к урону','Удары и броски топора станут сильнее.','До конца вылазки','edge-axe'],
 roger:['Сила Роджера',4,'Помощник','violet','Здоровье +1, урон +1','Роджер станет сильнее. Зови его на каждом этаже.','До конца вылазки'],
 heal:['Большое лечение',2,'Здоровье','red','Лечение +3','Верни красные сердца до своего максимума.','Сразу','heart'],
 heal4:['Сильное лечение',3,'Здоровье','red','Лечение +4','Верни красные сердца до своего максимума.','Сразу','heart']
};
function getCard(key){
 if(Array.isArray(key))return talent(...key);
 if(paths[key])return pathCard(key);
 if(skills[key])return talent(key);
 const [name,level,owner,trait,effect,description,footer,sprite]=other[key];
 const once=['strike','dash','ward'].includes(key);
 return {id:key,name,level,owner,trait,effect,description,footer,icon:(once?oneTime:asset+'upgrades/')+(sprite||key)+'.png',kind:once?'Разовые':''};
}
const deals=[
 {title:'3 таланта · этаж 10',floor:10,field:'Guardian',items:[['riposte',2],'Gather','speed']},
 {title:'3 разовые · этаж 1',floor:1,field:'Field',items:['strike','dash','ward']},
 {title:'4 с Роджером · этаж 19',floor:19,field:'Guardian',items:['Cover','Pierce','dash','roger']},
 {title:'5 с лечением · этаж 10',floor:10,field:'Wounded',heal:true,items:['Grit','Chase','Wall','heal','dash'],next:['Push','Split','Gather','ward','strike']},
 {title:'6 с Роджером · этаж 10',floor:10,field:'Field',items:['Wall','Split','Push','Chase','dash','roger'],next:['Gather','Intercept','Stock','heart','strike','roger']},
 {title:'Пути Викинга · этаж 4',floor:4,field:'Field',path:'Топор получит +1 к урону. У Метателя — только при броске.',items:['Berserker','Guardian','Thrower']},
 {title:'Пути Лучника · этаж 4',floor:4,field:'Archer',path:'Лук получит +1 к урону',items:['Sniper','Scout']},
 {title:'После сотого · этаж 101',floor:101,field:'Guardian',rest:'Спуск восстановит 50% здоровья',items:['edge','heart','Wall','Gather','heal4']}
];
