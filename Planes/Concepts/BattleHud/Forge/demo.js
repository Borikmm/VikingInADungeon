"use strict";
const $=id=>document.getElementById(id);
const query=new URLSearchParams(location.search);
const pathButtons=[...document.querySelectorAll('[data-path]')];
const modeButtons=[...document.querySelectorAll('[data-mode]')];
if(query.has('capture'))document.body.classList.add('capture');
const levels=value=>Math.max(1,Math.min(100,Math.trunc(Number(value)||1)));
const state={
  path:pathButtons.find(b=>b.dataset.path===query.get('path'))?.dataset.path||'Berserker',
  mode:modeButtons.find(b=>b.dataset.mode===query.get('mode'))?.dataset.mode||'ready',
  floor:levels(query.get('floor')??5),report:query.has('report'),axis:false
};
const pressed=(button,on)=>button.setAttribute('aria-pressed',String(on));
function refresh(change={},keepInput=false){
  Object.assign(state,change);
  if(!keepInput)$('level').value=state.floor;
  $('minus').disabled=state.floor<=1;
  $('plus').disabled=state.floor>=100;
  for(const button of pathButtons)pressed(button,button.dataset.path===state.path);
  for(const button of modeButtons)pressed(button,button.dataset.mode===state.mode);
  for(const key of ['axis','report'])pressed($(key),state[key]);
  $('center').hidden=!state.axis;
  $('hud').setAttribute('aria-label',`${ForgeHud.paths[state.path][0]}, этаж ${state.floor}, ${modeButtons.find(b=>b.dataset.mode===state.mode).textContent}`);
  return ForgeHud.render($('hud'),state);
}
const ready=Promise.all([ForgeBar.ready,ForgeHud.ready,...Array.from(document.images,img=>img.decode())]).then(()=>{
  ForgeBar.draw($('bar'));
  pathButtons.forEach(b=>b.onclick=()=>refresh({path:b.dataset.path}));
  modeButtons.forEach(b=>b.onclick=()=>refresh({mode:b.dataset.mode}));
  for(const key of ['axis','report'])$(key).onclick=()=>refresh({[key]:!state[key]});
  $('level').oninput=e=>{if(e.target.value)refresh({floor:levels(e.target.value)},true)};
  $('level').onchange=e=>refresh({floor:levels(e.target.value)});
  $('level').onkeydown=e=>{if(e.key==='Enter')e.target.blur()};
  for(const [id,delta] of [['plus',1],['minus',-1]])$(id).onclick=()=>refresh({floor:levels(state.floor+delta)});
  return refresh();
});
