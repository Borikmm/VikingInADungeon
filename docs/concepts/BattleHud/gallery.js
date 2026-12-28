"use strict";
const $=id=>document.getElementById(id);
const query=new URLSearchParams(location.search);
const {styles}=BattleArt;
const requested=Number(query.get('style')??1);
let current=Number.isInteger(requested)&&requested>=0&&requested<=styles.length?requested-1:0;
let mode=1,comparing=query.has('compare');
if(query.has('capture'))document.body.classList.add('capture');
const toggle=(e,v)=>e.setAttribute('aria-pressed',String(v));
const tabs=['Как сейчас',...styles.map(t=>t.title)].map((s,k)=>{
  const b=document.createElement('button');
  b.innerHTML=k?`<b>${k}</b>${s}`:s;
  b.onclick=()=>select(k-1);
  $('tabs').appendChild(b);return b;
});
const modes=Array.from(document.querySelectorAll('.modes button'));
modes.forEach((b,k)=>b.onclick=()=>{mode=k;show()});
function select(i){
  current=i;
  if(i===-1&&mode===2)mode=1;
  comparing=false;
  show();
}
function row(i){
  const [x,y,w,h]=styles[i].speed;
  const [fx,fy,fw,fh]=styles[i].floor;
  const fragment=BattleArt.defs()+Ink.at(0,0,BattleArt.hero(i,'Берсерк'))+
   Ink.at(380+(480-w)/2-x,176-h/2-y,BattleArt.turn(i,mode))+
   Ink.at(910+(254-fw)/2-fx,176-fh/2-fy,BattleArt.floor(i))+
   Ink.at(1260-1596,119,BattleArt.help(i))+Ink.at(1362-1677,119,BattleArt.menu(i))+
   Ink.at(1622,137,BattleArt.questButton(i));
  return `<svg viewBox="-4 100 1946 154" xmlns="http://www.w3.org/2000/svg" stroke-linecap="round" stroke-linejoin="round" text-rendering="geometricPrecision">${fragment.replaceAll('id="',`id="row${i}-`).replaceAll('url(#',`url(#row${i}-`)}</svg>`;
}
function show(){
  $('scene').hidden=comparing;
  $('all').hidden=!comparing;
  $('compare').textContent=comparing?'К бою':'Все пять рядом';
  tabs.forEach((btn,i)=>toggle(btn,!comparing&&i-1===current));
  modes.forEach((btn,i)=>toggle(btn,i===mode));
  modes[2].disabled=!comparing&&current<0;
  $('shot').hidden=comparing;
  if(comparing){
    $('all').replaceChildren();
    styles.forEach((t,i)=>{
      const tile=document.createElement('button');
      tile.innerHTML=`<strong><b>${i+1}</b>${t.title}</strong>`+row(i);
      tile.onclick=()=>select(i);
      toggle(tile,current===i);
      $('all').append(tile);
    });
    $('caption').textContent='Нажми на строку, чтобы увидеть панели на своих местах в бою.';
    return;
  }
  $('redesign').hidden=current===-1;
  const battle=mode===0?'Opening':'Battle';
  $('battle').src=`../Tooltips/Reference/${battle}.png`;
  if(current<0){
    $('caption').textContent='Исходный интерфейс WebGL до примерки новых панелей.';
    $('shot').href=$('battle').src;
    $('shot').textContent='Кадр 1920 × 1080';
    return;
  }
  ForgeBar.draw($('bar'),{early:mode===0});
  $('hud').innerHTML=BattleArt.svg(current,mode);
  $('caption').textContent=styles[current].desc+' · '+(mode===2?'Пример дополнительного действия':'Клавиши 1–5 меняют вариант');
  $('shot').href=`Scenes/${styles[current].id}.png`;
  $('shot').textContent='Ходи дважды! · 1920 × 1080';
}
$('compare').onclick=()=>{
  comparing=!comparing;
  if(!comparing&&current<0&&mode===2)current=0;
  show();
};
document.addEventListener('keydown',e=>{
  if(e.ctrlKey||e.altKey||e.metaKey)return;
  if(/^[0-5]$/.test(e.key))select(+e.key-1);
  if(e.key==='ArrowRight')select((current+1)%5);
  if(e.key==='ArrowLeft')select(current<1?4:current-1);
  if(e.key==='Escape'&&comparing)select(current);
});
const ready=Promise.all([ForgeBar.ready,document.fonts.load('900 38px Nunito'),...Array.from(document.images,img=>img.decode())]).then(()=>{
 show();return $('battle').decode();
});
