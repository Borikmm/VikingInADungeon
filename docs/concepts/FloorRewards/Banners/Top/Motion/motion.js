'use strict';
// The same window, examples and click logic as the approved banner kit.
window.rewardMotion=(()=>{
 const kit=window.bannerStudy,params=new URLSearchParams(location.search);
 const fixed=params.has('capture')||document.body.hasAttribute('data-forge-kit'),reduced=matchMedia('(prefers-reduced-motion: reduce)');
 const tabs=[
  ['forge','Искры кузни','Знамёна падают по очереди. При выборе от краёв разлетаются искры.'],
  ['north','Северные руны','Сияние проходит за окном. Вокруг значка вращаются два кольца.'],
  ['storm','Гром Тора','Знамёна раскрываются веером. Заряд идёт от секир к выбранной карте.']
 ];
 const samples=[
  {title:'Страж · 3 таланта',field:'Guardian',floor:15,items:[['Call',3],'speed','Split']},
  {title:'Берсерк · 3 таланта',field:'Wounded',floor:12,items:[['Giant',3],['Hunger',2],'Charge']},
  {title:'Страж · 4 таланта',field:'Guardian',floor:18,items:[['Lure',2],['Call',2],'speed',['Split',4]]},
  ...[0,6,7,10,11,8,2,9,14].map(i=>kit.samples[i])
 ];
 const selectTime=4.85,duration=7;
 let kind=document.body.hasAttribute('data-forge-kit')?0:Math.max(0,Math.min(2,Math.trunc(+params.get('variant')||1)-1));
 let view,time=0,previous,readyForMotion=false,selectedAt=null;
 let auto=fixed||params.has('demo'),paused=!fixed&&reduced.matches,rendering=false;
 let target=-1,enteredAt=-1,oldTarget=-1,leftAt=-1,pressed=-1;
 const smooth=x=>{x=Math.max(0,Math.min(1,x));return x*x*(3-2*x)};
 function buttons(){
  document.body.dataset.theme=String(kind);
  document.body.classList.toggle('demonstrating',auto);
  $('demo').setAttribute('aria-pressed',String(auto));
  $('pause').setAttribute('aria-pressed',String(paused));
  $('pause').textContent=paused?'Продолжить':'Пауза';
  $('large').href=`Banners/Top/Motion/0${kind+1}-${tabs[kind][0]}.mp4`;
  $('large').textContent='Видео · '+(kind+1);
  if(!state.inspect&&(!chosen()||auto))$('hint').textContent=auto?
    'Автопоказ · Наведение на вторую карту, затем выбор первой.':tabs[kind][2];
 }
 function restart(){
  time=paused?2:0;previous=undefined;selectedAt=null;
  target=oldTarget=pressed=-1;enteredAt=leftAt=-1;
 }
 function point(index){
  if(index===target)return;
  oldTarget=target;leftAt=time;target=index;enteredAt=time;
 }
 function interaction(i){
  if(auto){
   const start=i===1?1.98:3.47,stop=i===1?3.30:selectTime;
   const hit=i<=1&&time>=start&&time<stop;
   const focus=i>1?0:smooth((time-start)/.19)*(1-smooth((time-stop)/.18));
   return {focus,hover:hit?time-start:99,pressed:i===0?smooth((time-4.68)/.13)*(1-smooth((time-selectTime)/.09)):0};
  }
  const hit=i===target&&!chosen(),fadeOut=i===oldTarget?1-smooth((time-leftAt)/.17):0;
  const focus=paused?Number(hit):hit?smooth((time-enteredAt)/.15):fadeOut;
  return {focus,hover:hit&&!paused?time-enteredAt:99,pressed:Number(i===pressed)};
 }
 function paint(){
  if(!view)return;
  const age=selectedAt===null?-1:paused?1.3:Math.max(0,time-selectedAt);
  RewardFX.draw(view,kind,time,view.panels.map(a=>interaction(a.idx)),state.choice??-1,age);
 }
 function decorate(cards){
  kit.decorate(cards);
  if(!rendering){
   if(chosen()){
    selectedAt=time;pressed=-1;
    point(-1);
   }else restart();
  }
  view=RewardFX.build($('game'),cards);
  buttons();paint();
 }
 function seek(t){
  if(state.inspect)return;
  time=Math.max(0,t);
  const choice=time>=selectTime?0:null;
  selectedAt=choice===null?null:selectTime;
  if(state.choice!==choice){
   state.choice=choice;state.focus=0;
   rendering=true;
   try{draw()}finally{rendering=false}
  }else paint();
 }
 function replay(){
  state.choice=null;state.inspect=false;state.focus=0;
  restart();show('stage');
 }
 function frame(now){
  if(readyForMotion&&!paused&&view&&!document.hidden){
   const dt=previous===undefined?0:Math.min(.15,(now-previous)/1000);
   if(auto)seek((time+dt)%duration);
   else{time+=dt;paint()}
  }
  previous=now;
  requestAnimationFrame(frame);
 }
 window.bannerStudy={tabs,samples,getCard:kit.getCard,decorate,toggleOriginal:replay,
  get index(){return kind},
  set index(n){kind=n;state.choice=null;state.focus=0;restart()}
 };
 const game=document.getElementById('game');
 const panel=e=>e.target.closest('.reward:enabled');
 function track(e){
  if(auto||!view||chosen())return;
  const node=panel(e);point(node?Number(node.dataset.pick):-1);
  if(paused)paint();
 }
 game.addEventListener('pointerover',track);
 game.addEventListener('pointerleave',()=>{point(-1);pressed=-1;if(paused)paint()});
 game.addEventListener('focusin',track);
 game.addEventListener('focusout',()=>{point(-1);if(paused)paint()});
 game.addEventListener('pointerdown',e=>{if(panel(e)&&!auto)pressed=+panel(e).dataset.pick});
 for(const type of ['pointerup','pointercancel'])document.addEventListener(type,()=>{pressed=-1});
 document.addEventListener('click',e=>{
  if(!auto)return;
  if(e.target.closest('#game .reward')){e.stopImmediatePropagation();e.preventDefault();return}
  if(e.target.closest('#game .action,#reset')){auto=false;buttons()}
 },true);
 document.getElementById('pause').onclick=()=>{
  paused=!paused;previous=undefined;
  if(paused&&reduced.matches&&time<1.6){time=1.6;paint()}
  buttons();
 };
 document.getElementById('demo').onclick=()=>{auto=!auto;paused=false;replay()};
 document.addEventListener('visibilitychange',()=>{previous=undefined});
 reduced.addEventListener('change',e=>{if(!fixed&&e.matches){paused=true;auto=false;replay()}});
 window.addEventListener('load',async()=>{
  await ready;
  if(!fixed){readyForMotion=true;requestAnimationFrame(frame)}
 });
 return {seek,get time(){return time},get duration(){return duration}};
})();
