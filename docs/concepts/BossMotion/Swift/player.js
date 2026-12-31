'use strict';
(async()=>{
 const $=s=>document.querySelector(s),ctx=$('canvas').getContext('2d',{alpha:false});
 const {images,sounds}=JSON.parse($('#data').textContent);$('#data').remove();
 const all=[...northReel.clips,...fireReel.clips].map((m,k)=>{
   const map=BossTime.timeline(m,k>=18);
   const contacts=map.hits.map(map.real);
   return {m,map,contacts,cues:m.cues.map(c=>({...c,at:map.real(c.time)})),
       draw:k>=18?fireReel.draw:northReel.draw,group:k>=18?2:k>=6?1:0};
 });
 await Promise.all(Object.entries(images).map(async([name,val])=>{
   const img=new Image();img.src=val;await img.decode();images[name]=img;
 }));
 await document.fonts.load('900 24px Nunito');
 const voices=new Map(),press=(el,b)=>el.setAttribute('aria-pressed',String(b));
 let k=0,t=0,last,live=false,raf,loop=false,sound=false,wide=false;
 const active=()=>all[k];
 function draw(c,j,seconds,full=false,hud=true){
   const o=all[j];
   return o.draw(c,images,o.m,o.map.scene(seconds),{full,hud,still:true});
 }
 function display(){
   draw(ctx,k,t,wide);
   $('#time').textContent=t.toFixed(2)+' / '+active().map.duration.toFixed(2)+' с';
   $('#seek').value=t;
 }
 function silence(){for(const v of voices.values())v.pause()}
 function play(b){
   cancelAnimationFrame(raf);live=b;last=null;
   if(b){if(t>=active().map.duration)t=0;raf=requestAnimationFrame(tick)}
   else silence();
   $('#play').textContent=b?'Пауза':'Пуск';
 }
 function tick(stamp){
   if(!live)return;
   const before=t;
   t+=(last===null?0:Math.min(.10,(stamp-last)/1000))*Number($('#speed').value);last=stamp;
   if(sound)for(const e of active().cues){
     if(e.at>before&&e.at<=t){
       if(!voices.has(e.name))voices.set(e.name,new Audio(sounds[e.name]));
       const a=voices.get(e.name);a.currentTime=0;a.volume=e.gain;a.playbackRate=e.rate;
       a.play().catch(()=>{});
     }
   }
   if(t>=active().map.duration){choose(loop?k:k+1,true);return}
   display();raf=requestAnimationFrame(tick);
 }
 function choose(j,run){
   play(false);k=(j+all.length)%all.length;t=0;
   const {group,m,map,contacts}=active();
   const floor=[20,50,100][group],first=[0,6,18][group],size=[6,12,13][group];
   document.body.dataset.floor=floor;
   $('#title').textContent=m.title;
   $('#counter').textContent=(k-first+1)+' / '+size;
   $('#boss').textContent=['Страж подземелья','Ледяной ярл','Владыка пламени'][group];
   $('#seek').max=map.duration;
   $('#hits').replaceChildren(...contacts.map(s=>{
     const mark=document.createElement('i');mark.style.left=(100*s/map.duration)+'%';return mark;
   }));
   document.querySelectorAll('nav button').forEach((el,i)=>press(el,i===group));
   const list=$('#list');
   if(list.dataset.group!==String(group)){
     list.dataset.group=group;
     list.replaceChildren(...all.slice(first,first+size).map((v,n)=>{
       const b=document.createElement('button'),num=document.createElement('span');
       b.dataset.go=first+n;num.textContent=String(n+1).padStart(2,'0');b.append(num,v.m.title);
       return b;
     }));
   }
   for(const b of list.children)press(b,Number(b.dataset.go)===k);
   const side=$('aside'),sel=list.children[k-first];
   const offset=sel.getBoundingClientRect().bottom-side.getBoundingClientRect().bottom;
   if(offset>0)side.scrollTop+=offset+8;
   if(sel.getBoundingClientRect().top<side.getBoundingClientRect().top)side.scrollTop=0;
   display();play(run);
 }
 function seek(s){play(false);t=Math.max(0,Math.min(active().map.duration,s));display()}
 document.addEventListener('click',e=>{const b=e.target.closest('button[data-go]');if(b)choose(+b.dataset.go,true)});
 $('#play').onclick=$('canvas').onclick=()=>play(!live);
 $('#prev').onclick=()=>seek(t-1/60);$('#next').onclick=()=>seek(t+1/60);
 $('#seek').oninput=e=>seek(+e.target.value);
 $('#loop').onclick=()=>press($('#loop'),loop=!loop);
 $('#sound').onclick=()=>{press($('#sound'),sound=!sound);if(!sound)silence()};
 $('#wide').onclick=()=>{press($('#wide'),wide=!wide);display()};
 $('#expand').onclick=()=>$('canvas').requestFullscreen();
 document.addEventListener('visibilitychange',()=>{if(document.hidden)play(false)});
 document.addEventListener('keydown',e=>{
   if(e.target.matches('input,select')||e.repeat)return;
   if(e.code==='Space'){e.preventDefault();play(!live)}
   if(e.code==='ArrowRight')choose(k+1,true);if(e.code==='ArrowLeft')choose(k-1,true);
 });
 window.swift={draw,all,choose,seek};
 choose(0,!location.search.includes('still')&&!matchMedia('(prefers-reduced-motion: reduce)').matches);
})().catch(err=>{document.querySelector('#error').textContent=err.message;console.error(err)});
