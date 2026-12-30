'use strict';
(async()=>{
 const $=s=>document.querySelector(s),ctx=$('canvas').getContext('2d',{alpha:false});
 const {images,zip,sounds}=JSON.parse($('#input').textContent);$('#input').remove();
 const stream=new Blob([Uint8Array.from(atob(zip),x=>x.charCodeAt(0))]).stream().pipeThrough(new DecompressionStream('gzip'));
 const kit=await new Response(stream).json();
 await Promise.all(Object.values(images).flatMap(group=>Object.entries(group).map(async([name,src])=>{
   const img=new Image();img.src=src;await img.decode();group[name]=img;
 })));
 await document.fonts.load('900 29px Nunito');
 const reel=FireKit(kit,images);
 let index=0,frame=0,last=null,elapsed=0,run=false,loop=false,sound=false,raf;
 const fps=kit.timeline.fps,scene=()=>kit.tracks[index],pad=x=>String(x).padStart(2,'0');
 const visible={arena:true,marks:true,actors:true,fx:true,hud:true,close:false},audio=new Set();
 const pressed=(e,on)=>e.setAttribute('aria-pressed',String(on));
 function playback(on){
   run=on;last=null;cancelAnimationFrame(raf);$('#play').textContent=run?'Пауза':'Пуск';
   if(run)raf=requestAnimationFrame(tick);
   else mute();
 }
 function mute(){for(const voice of audio)voice.pause();audio.clear()}
 function draw(){
   const track=scene(),n=track.frames;
   const state=reel.draw(ctx,index,frame,visible);
   $('#scrub').value=frame;$('#time').value='Кадр '+(frame+1)+' / '+n+'  ·  '+(frame/fps).toFixed(2)+' с';
   $('#title').textContent=track.captions.filter(item=>item.at<=frame/fps).at(-1).text;
   return state;
 }
 function select(k){
   index=(k+kit.tracks.length)%kit.tracks.length;
   frame=0;elapsed=0;last=null;mute();
   $('#scrub').max=scene().frames-1;
   $('#list').childNodes.forEach((b,j)=>pressed(b,j===index));
   draw();
 }
 function seek(n){
   playback(false);frame=Math.min(Math.max(0,n),scene().frames-1);
   elapsed=frame/fps;draw();
 }
 function tick(stamp){
   if(!run)return;
   const old=elapsed;
   if(last!==null)elapsed+=Math.min(.13,(stamp-last)/1000)*Number($('#speed').value);
   last=stamp;
   if(sound)for(const e of scene().sounds)if(old<e.time&&elapsed>=e.time){
      const voice=new Audio(sounds[e.name]);audio.add(voice);
      voice.volume=e.gain;voice.playbackRate=e.rate;voice.onended=()=>audio.delete(voice);
      voice.play().catch(()=>audio.delete(voice));
   }
   if(elapsed>=scene().duration)select(index+(loop?0:1));
   else if(frame!==Math.floor(elapsed*fps)){frame=Math.floor(elapsed*fps);draw()}
   raf=requestAnimationFrame(tick);
 }
 kit.tracks.forEach((m,k)=>{
   const b=document.createElement('button'),n=document.createElement('span');
   n.textContent=pad(k+1);b.append(n,m.title);b.onclick=()=>{select(k);playback(true)};$('#list').append(b);
 });
 for(const [key,name] of Object.entries({arena:'Арена',marks:'Разметка',actors:'Фигуры',fx:'Эффекты',hud:'Интерфейс',close:'Крупно'})){
   const b=key==='close'?$('#close'):document.createElement('button');
   b.textContent=name;pressed(b,visible[key]);b.dataset.layer=key;
   b.onclick=()=>{visible[key]=!visible[key];pressed(b,visible[key]);draw()};
   if(key!=='close')$('#layers').append(b);
 }
 $('#play').onclick=$('canvas').onclick=()=>playback(!run);
 $('#prev').onclick=()=>seek(frame-1);$('#next').onclick=()=>seek(frame+1);
 $('#scrub').oninput=e=>seek(Number(e.target.value));
 $('#loop').onclick=()=>pressed($('#loop'),loop=!loop);
 $('#sound').onclick=()=>{pressed($('#sound'),sound=!sound);if(!sound)mute()};
 document.addEventListener('keydown',e=>{
   if(e.target.matches('select,input,button'))return;
   if(e.code==='Space'){e.preventDefault();playback(!run)}
   if(e.code==='ArrowRight')seek(frame+1);
   if(e.code==='ArrowLeft')seek(frame-1);
 });
 select(0);$('#wait').hidden=true;
 window.layers={kit,reel,draw,select,seek,visible};
 playback(!matchMedia('(prefers-reduced-motion: reduce)').matches&&!location.search.includes('still'));
})().catch(err=>{document.querySelector('#wait').textContent='Ошибка сборки. '+err.message;console.error(err)});
