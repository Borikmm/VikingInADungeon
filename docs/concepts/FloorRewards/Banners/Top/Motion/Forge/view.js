'use strict';
window.forgeReady=(async()=>{
 await ready;
 const {clips,groups}=ForgeKit,root='Banners/Top/Motion/Forge/';
 const clipMap=new Map(clips.map(c=>[c.id,c]));
 const keys=[...document.querySelectorAll('#markers button')];
 const baseRange={start:0,at:1.75,end:rewardMotion.duration};
 let range=baseRange,clip=null,running=false,now=0,last=null;
 const reduced=matchMedia('(prefers-reduced-motion: reduce)');
 const groupsHost=$('layers');
 for(const [index,group] of groups.entries()){
  const section=document.createElement('details');
  const list=clips.filter(c=>c.group===group);
  section.innerHTML=`<summary>${group}<span>${list.length}</span></summary>`;
  for(const item of list){
   const b=document.createElement('button');
   b.dataset.clip=item.id;
   b.innerHTML=`<i>${String(clips.indexOf(item)+1).padStart(2,'0')}</i>${item.name}`;
   section.append(b);
  }
  section.open=index===1;
  groupsHost.append(section);
 }
 const link=(href,label)=>`<a href="${root+href}" target="_blank" rel="noopener">${label}</a>`;
 function info(){
  const compact=hand().length>=5,paths=!!scenario().path;
  const absent=(clip?.id==='pole'&&compact)||(clip?.id==='stars'&&paths);
  $('caption').textContent=clip?clip.name:'Искры кузни в сборе';
  $('description').textContent=absent?(compact?'У компактных карт нет перекладины. Выберите пример с тремя картами.':'У карт пути нет звёзд. Выберите пример с талантами.'):
   clip?clip.description:'Выберите отдельный слой справа или остановите показ на одном из шести опорных кадров.';
  $('solo').disabled=absent||!!clip&&!clip.textures.length;
  if($('solo').disabled)lights(false);
  const links=clip?[link(`Clips/${clip.id}.json`,'Параметры')]:[link('Effects.json','Параметры'),link('Atlas.png','Атлас'),link('../01-forge.mp4','Видео')];
  if(clip?.burst)links.push(link(`Sheets/${clip.id}-L.png`,'Левый лист'),link(`Sheets/${clip.id}-R.png`,'Правый лист'));
  if(clip?.ring)links.push(link(`Sheets/${clip.id}.png`,'Кадры'));
  if(clip?.textures.length)links.push(link('Atlas.png','Атлас'));
  $('files').innerHTML=links.join('');
  $('seek').min=range.start;$('seek').max=range.end;
  $('whole').setAttribute('aria-pressed',String(!clip));
  for(const b of groupsHost.querySelectorAll('button')){
   const active=b.dataset.clip===clip?.id;
   b.setAttribute('aria-pressed',String(active));
   if(active)b.closest('details').open=true;
  }
 }
 function lights(show){
  $('stage').classList.toggle('lights',show);$('solo').setAttribute('aria-pressed',String(show));
 }
 function play(enabled){
  running=enabled;last=null;
  $('play').setAttribute('aria-label',running?'Пауза':'Воспроизвести');
  $('play').innerHTML='<svg viewBox="0 0 16 16" aria-hidden="true"><path d="'+(running?'M3 2h4v12H3zm6 0h4v12H9z':'M4 1l11 7-11 7z')+'"/></svg>';
 }
 function seek(t){
  now=Math.min(range.end,Math.max(range.start,t));
  rewardMotion.seek(now);
  $('seek').value=now;
  $('seek').style.setProperty('--pos',(now-range.start)/(range.end-range.start)*100+'%');
  $('time').textContent=now.toFixed(2).replace('.',',')+' с';
  const i=now<1.46?0:now<1.98?1:now<4.68?2:now<4.85?3:now<5.01?4:5;
  keys.forEach((b,j)=>b.classList.toggle('active',i===j));
 }
 function choose(id='',start){
  clip=clipMap.get(id)||null;range=clip?.preview||baseRange;
  RewardFX.isolate(clip?.id);
  info();seek(start??(running?range.start:range.at));
 }
 function loop(t){
  if(running&&!document.hidden){
   const dt=last===null?0:Math.min(.16,(t-last)*.001)*Number($('rate').value);
   seek(now+dt>range.end?range.start:now+dt);
  }
  last=t;requestAnimationFrame(loop);
 }
 $('play').onclick=()=>play(!running);
 $('whole').onclick=()=>{lights(false);choose()};
 $('solo').onclick=()=>lights(!$('stage').classList.contains('lights'));
 $('seek').oninput=e=>{play(false);seek(+e.target.value)};
 $('deal').addEventListener('change',()=>{info();seek(now)});
 for(const b of keys)b.onclick=()=>{lights(false);play(false);choose('',+b.dataset.go)};
 groupsHost.addEventListener('click',e=>{
  const btn=e.target.closest('button');
  if(btn)choose(btn.dataset.clip);
 });
 document.addEventListener('keydown',e=>{
  if(e.ctrlKey||e.altKey||e.metaKey)return;
  // Keep the shared controller's card shortcuts out of this read-only player.
  if(['1','2','3','0','Escape','ArrowLeft','ArrowRight','ArrowUp','ArrowDown'].includes(e.key))e.stopImmediatePropagation();
  if(e.key==='Escape'){lights(false);choose()}
  if(e.code==='Space'&&!e.target.closest('button,summary,select,input,a')){e.preventDefault();play(!running)}
 },true);
 new ResizeObserver(()=>document.documentElement.style.setProperty('--panel-size',document.querySelector('.preview').offsetHeight+'px')).observe(document.querySelector('.preview'));
 document.addEventListener('visibilitychange',()=>{last=null});
 reduced.addEventListener('change',e=>{if(e.matches)play(false)});
 lights(false);play(!reduced.matches&&!query.has('still'));choose(query.get('layer')||'');
 requestAnimationFrame(loop);
})();
