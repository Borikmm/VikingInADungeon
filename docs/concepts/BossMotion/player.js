'use strict';
(()=>{
 const q=s=>document.querySelector(s),c=q('canvas').getContext('2d',{alpha:false});
 const demo=window.fireScene;
 const images={},voices={},audioNames=[...new Set(clips.flatMap(m=>m.cues.map(n=>n.name)))];
 let index=0,now=0,live=false,last=0,full=false,loop=false,sound=false,raf;
 const current=()=>clips[index],pressed=(id,b)=>q(id)?.setAttribute('aria-pressed',String(b));
 function render(){
  const m=current();
  const data=Battle.draw(c,images,m,now,{full});
  q('#seek').value=now*1000;q('#time').value=now.toFixed(2)+' / '+m.duration.toFixed(2)+' с';
  return data;
 }
 function select(id){
  index=(id+clips.length)%clips.length;now=0;last=0;
  const m=current(),ice=m.ice;
  document.body.classList.toggle('ice',ice);
  q('#seek').max=m.duration*1000;
  q('#arena').textContent=demo?.arena||(ice?'Замёрзший драккар':'Зал запертых врат');
  q('#clip').textContent=(index+1)+' / '+clips.length+'   ·   '+m.title;
  q('#list').innerHTML=clips.map((item,k)=>item.ice===ice?`<button data-index="${k}" aria-pressed="${k===index}"><span class="num">${String(k+1).padStart(2,'0')}</span>${item.title}</button>`:'').join('');
  const chapters=[...document.querySelectorAll('[data-first]')];
  for(const [k,item] of chapters.entries()){
   item.setAttribute('aria-pressed',String(index>=+item.dataset.first&&index<+(chapters[k+1]?.dataset.first??clips.length)));
  }
  render();
 }
 function tick(frame){
  if(!live)return;
  const dt=last?Math.min(.1,(frame-last)/1000):0;last=frame;
  const previous=now;now+=dt*Number(q('#speed').value);
  if(sound)for(const e of current().cues){
   if(e.time>previous&&e.time<=now){
    const audio=voices[e.name];audio.currentTime=0;audio.volume=e.gain;audio.playbackRate=e.rate;
    audio.play().catch(()=>{});
   }
  }
  if(now>=current().duration){select(index+(loop?0:1));last=frame}
  else render();
  raf=requestAnimationFrame(tick);
 }
 function play(b){
  live=b;last=0;cancelAnimationFrame(raf);q('#play').textContent=b?'Пауза':'Пуск';
  if(live)raf=requestAnimationFrame(tick);
  else for(const audio of Object.values(voices))audio.pause();
 }
 const pauseAt=t=>{play(false);now=Math.max(0,Math.min(current().duration,t));render()};
 const jump=(k)=>{select(k);play(true)};
 async function load(){
  const names=demo?Object.keys(demo.art):['warden','jarl','thrower','shield','hero','heroAxe','rock0','rock1','rock2','rock3','gate','ice','gate-board2x','ice-board2x'];
  await Promise.all(names.map(async n=>{
   const src=demo?.art[n]||'Art/'+n+(/^(gate|ice)/.test(n)?'.webp':'.png');
   const img=new Image();img.src=window.offline?.[src]||src;await img.decode();images[n]=img;
  }));
  await document.fonts.load('900 32px Nunito');
  select(0);q('#wait').hidden=true;
  q('#play').onclick=q('canvas').onclick=()=>play(!live);
  q('#restart').onclick=()=>jump(index);
  q('#seek').oninput=e=>pauseAt(+e.target.value/1000);
  q('#prev').onclick=()=>pauseAt(now-1/30);
  q('#next').onclick=()=>pauseAt(now+1/30);
  q('#zoom').onclick=()=>{full=!full;pressed('#zoom',full);render()};
  q('#loop').onclick=()=>{loop=!loop;pressed('#loop',loop)};
  q('#sound').onclick=()=>{
   sound=!sound;pressed('#sound',sound);
   if(sound&&!Object.keys(voices).length)for(const n of audioNames){
    const path=(demo?'../':'')+'../../../Assets/Resources/Music/Saga/'+n+'.wav';
    voices[n]=new Audio(window.offline?.[path]||path);
   }
   if(!sound)for(const audio of Object.values(voices))audio.pause();
  };
  q('#expand').onclick=()=>q('#screen').requestFullscreen();
  document.addEventListener('click',e=>{
   const b=e.target.closest('button');
   if(b?.dataset.index!==undefined)jump(+b.dataset.index);
   if(b?.dataset.first!==undefined)jump(+b.dataset.first);
  });
  document.addEventListener('keydown',e=>{
   if(e.target.matches('select,input'))return;
   if(e.code==='Space'){e.preventDefault();play(!live)}
   if(e.key==='ArrowRight')jump(index+1);
   if(e.key==='ArrowLeft')jump(index-1);
  });
  window.reel={frame(k,t,overview=false,hud=true,wide=0){
   if(live)play(false);
   const s=Battle.draw(c,images,clips[k],t,{full:overview,hud,wide});
   return {b:s.b,h:s.h,armor:s.armor,hp:s.hp,label:s.label,broken:s.hideRocks};
  },images,canvas:c.canvas};
  if(!location.search.includes('still')&&!matchMedia('(prefers-reduced-motion: reduce)').matches)play(true);
  else play(false);
 }
 load().catch(e=>{q('#wait').textContent='Не удалось открыть ресурсы. Распакуйте комплект целиком.';console.error(e)});
})();
