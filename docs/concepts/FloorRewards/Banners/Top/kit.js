'use strict';
// Renderer for the approved variant. The parent controller owns input and example hands.
const artRoot='Banners/Top/PNG/';
const urlFor=id=>artRoot+id+'.png';
const imageFor=(id,cls='')=>`<img class="${cls}" data-sprite="${id}" alt="" src="${urlFor(id)}" draggable="false">`;
const colors=['','grey','green','blue','violet','red'];
const hue=t=>t.path?t.trait:colors[t.level];
const gold='gold',ref=k=>k,defs=()=>'';
function layers(key,cls,tone='',material=''){
 const {size:[w,h],parts:list}=parts.layers[key];
 const items=list.map(({id,box:[x,y,a,b],mirror})=>{
   const name=id.replace('{tone}',tone).replace('{mat}',material);
   const coords=`left:${100*x/w}%;top:${100*y/h}%;width:${100*a/w}%;height:${100*b/h}%`;
   return `<img class="piece${mirror?' reverse':''}" style="${coords}" data-sprite="${name}" alt="" src="${urlFor(name)}" draggable="false">`;
 });
 return `<span class="slices ${cls}" data-stack="${key}">${items.join('')}</span>`;
}
function heading(){return layers('header','title-art')}
function frame(kind,t){return layers('flag','frame',hue(t))}
function insignia(kind,t){return layers('medal','mount',hue(t))}
function heroArt(t,kind,idx){
 const n=t.level>=4?7:3;
 return layers('field','view',hue(t))+imageFor('sparks/'+n+'-'+(idx+1),'sparks');
}
function slab(w,h,color){
 return w===487?layers('compact','plate',color.slice(5)):layers('action','plate','',color);
}
function ctaPlate(){return layers('select','cta-plate')}
function sigil(name){return imageFor('glyph/'+name,'sigil '+name)}
function plateMark(){return imageFor('tier/path','mark')}
function stars(count){return `<span class="stars">${imageFor('tier/star').repeat(count)}</span>`}

const talentArt=new Map(Object.values(skills).flatMap(t=>t.ranks.map(r=>[r.id,t])));
const pathLabels={Berserker:'Путь Берсерка',Guardian:'Путь Стража',Thrower:'Путь Метателя',Sniper:'Путь Снайпера',Scout:'Путь Следопыта',None:'Общие'};
const kindText={talent:'Талант',once:'Разовая',boost:'Усиление',path:'Путь'};
const categories={Здоровье:'category/heart',Урон:'category/axes',Защита:'category/shield',Ловкость:'category/wing',Помощник:'upgrades/roger',Сокровища:'once/gold',Дальность:'category/range',Стрелы:'category/arrows'};
const extras={
 heal2:['Лечение',1,'Здоровье','red','До 2 сердец','Верни потерянное здоровье.','Сразу','heart'],
 heal3:other.heal,
 armor:['Доспех',4,'Защита','blue','+1 к броне','Синее сердце вернётся в начале каждого этажа.','До конца вылазки','armor'],
 gold:['Сокровища',1,'Сокровища','common','+12 золота','Потрать золото в хабе после поражения.','Сразу'],
 power:['Сила',2,'Урон','orange','+2 к урону','Усиливает атаки на 3 хода.','Сразу']
};
Object.assign(other,extras);
const pickup={
 dash:'once/dash',ward:'once/ward',strike:'once/strike',gold:'once/gold',power:'once/power',
 heal2:'upgrades/heart',heal3:'upgrades/heart',heal4:'upgrades/heart',
 heart:'upgrades/heart',edge:'upgrades/edge-axe',roger:'upgrades/roger',armor:'upgrades/armor'
};
const upgrades=new Set(['edge','heart','armor','roger']);
function kitCard(key,pos){
 if(pos===0&&!scenario().path&&swap.value)key=JSON.parse(swap.value);
 if(key==='heal')key='heal3';
 const t=getCard(key),s=talentArt.get(t.id);
 const type=t.path?'path':s?'talent':upgrades.has(t.id)?'boost':'once';
 const owner=s?pathLabels[s.path]:t.owner;
 const scope=s?'portraits/'+(s.path==='None'?'Common':s.path):categories[t.owner];
 const icon=s?'talents/'+s.id:t.path?'portraits/'+t.id:
    t.id==='edge'&&scenario().field==='Archer'?'upgrades/edge-bow':pickup[t.id];
 if(t.id==='gold')t.effect='+'+scenario().floor+' золота';
 if(icon==='upgrades/edge-bow')t.description='Выстрелы из лука станут сильнее.';
 if(!icon||!scope)throw new Error('Missing artwork: '+t.id);
 return {...t,type,sourceId:icon,icon:urlFor(icon),owner,scope,badge:s?urlFor(scope):''};
}
function kitTags(t){
 const style=t.path?'common':t.type,icon=t.badge?'emblem':'token category';
 return `<span class="badge-group">
  <span class="mark-kind ${t.type}">${layers('kind','plaque','',style)}${imageFor('type/'+t.type,'token')}<span>${kindText[t.type]}</span></span>
  <span class="mark-scope ${t.badge?'belongs':'category'}">${layers('scope','plaque','',t.trait)}
   ${t.badge?`<span class="owner-seal">${imageFor('label/portrait','seal-edge')}${imageFor(t.scope,icon)}</span>`:imageFor(t.scope,icon)}
   <span>${t.owner}</span></span></span>`;
}

const swap=document.getElementById('swap');
function swapMenu(){
 const select=(value,text)=>swap.add(new Option(text,JSON.stringify(value)));
 swap.add(new Option('Из раздачи',''));
 for(const key of Object.keys(pickup))select(key,other[key][0]);
 for(const s of Object.values(skills)){
  s.ranks.forEach((r,i)=>select([s.id,i+1],`${s.name} · ${i+1}/${s.ranks.length}`));
 }
}
swapMenu();
window.bannerStudy=(()=>{
 let index=0;
 const tabs=[['ready','В сборе','Слой с текстом и каждый значок можно менять отдельно.'],
  ['print','Без текста','Карты, кнопки и знаки без надписей.'],
  ['empty','Только рамки','Рамки и подложки без значков, меток и текста.']];
 const samples=[...window.bannerStudy.samples,deals[5],deals[6],
  {title:'Доспех и лечение',floor:8,field:'Wounded',heal:true,items:['armor','ward','heal2']},
  {title:'Сокровища и Сила',floor:42,field:'Field',items:['dash','strike','ward','gold','power']},
  {title:'Лучник · Заточка',floor:19,field:'Archer',items:['ambush','Breath','edge','armor']}];
 const options={text:'Текст',icons:'Значки',tags:'Метки',tier:'Редкость',medal:'Медальон',light:'Сияние',trim:'Рамки',cloth:'Ткань',cta:'Кнопки'};
 const partBar=document.getElementById('parts');
 partBar.innerHTML=Object.entries(options).map(([id,title])=>`<label><input type="checkbox" checked value="${id}">${title}</label>`).join('');
 function filter(){
   for(const input of partBar.querySelectorAll('input'))$('game').classList.toggle('no-'+input.value,!input.checked);
 }
 partBar.onchange=()=>{index=-1;for(const btn of $('styles').children)btn.setAttribute('aria-pressed','false');filter();$('hint').textContent='Состав слоёв задан вручную.'};
 document.getElementById('restore').onclick=()=>selectStyle(0);
 document.getElementById('deal').addEventListener('change',()=>{swap.value=''});
 document.getElementById('reset').addEventListener('click',()=>{swap.value='';choose(0)});
 swap.onchange=()=>{state.choice=null;state.inspect=false;state.focus=0;show('stage')};
 function choose(n){
  index=n;
  const off=n===1?['text']:n===2?['text','icons','tags','tier','light']:[];
  for(const input of partBar.querySelectorAll('input'))input.checked=!off.includes(input.value);
 }
 function toggleOriginal(){
  const controls=$('filters');
  controls.hidden=!controls.hidden;
  $('before').setAttribute('aria-expanded',String(!controls.hidden));
 }
 function decorate(cards){
  const game=$('game');
  game.classList.add('badges','mode-top');
  $('large').href='Banners/Top/States.png';$('large').textContent='Состояния';
  swap.disabled=!!scenario().path||chosen()||state.inspect;
  if(!state.inspect&&!chosen()&&!state.healed)$('hint').textContent=tabs[index]?.[2]||'Состав слоёв задан вручную.';
  if(state.inspect)return;
  for(const button of game.querySelectorAll('.reward')){
   const t=cards[button.dataset.pick];
   button.dataset.id=t.id;
   button.querySelector('.art').dataset.sprite=t.sourceId;
   button.querySelector('.origin').outerHTML=kitTags(t);
   button.setAttribute('aria-label',`${kindText[t.type]}. ${t.owner}. ${button.getAttribute('aria-label')}`);
   if(button.matches('.tall')){
    button.querySelector('.name').insertAdjacentHTML('afterbegin',layers('name','name-ribbon',hue(t)));
   }
   const check=button.querySelector('.claimed .check');
   if(check){check.src=urlFor('glyph/taken');check.dataset.sprite='glyph/taken'}
  }
  filter();
 }
 return {get index(){return index},set index(n){choose(n)},samples,tabs,getCard:kitCard,decorate,toggleOriginal};
})();
