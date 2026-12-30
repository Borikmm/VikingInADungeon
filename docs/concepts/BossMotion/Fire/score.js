'use strict';
// Demonstration cues for GD-16. Times compress the player's turns for playback only.
(() => {
 const key=p=>p.join(','), same=(p,q)=>key(p)===key(q), includes=(a,p)=>a.some(v=>same(v,p));
 const unique=a=>[...new Map(a.map(v=>[key(v),v])).values()];
 const onBoard=([x,y])=>x>=0&&x<11&&y>=0&&y<8;
 function next([x,y],dir){
   const h=x&1;
   return [[x,y+1],[x+1,y+h],[x+1,y+h-1],[x,y-1],[x-1,y+h-1],[x-1,y+h]][dir%6];
 }
 function rays(p,rotation){
   return [0,2,4].map(d=>{
     const list=[];
     for(let q=next(p,d+rotation);onBoard(q);q=next(q,d+rotation))list.push(q);
     return list;
   });
 }
 function stripe(p,axis,boss){
   return [next(p,axis),p,next(p,axis+3)].filter(v=>onBoard(v)&&!same(v,boss));
 }
 const center=[5,4], close=[4,4], twin=[5,3], old=stripe(close,0,center);
 const list=[];
 function shot(title,duration,hp,hero=close,boss=center,zoom=2.06,focus=[925,433]){
   const m={title,duration,hp,hero,boss,focus,zoom,steps:[],attacks:[],labels:[],damage:[],cues:[],ice:false};
   list.push(m);
   let h=hero,b=boss,ashes=[];
   const sound=(time,name,gain=.45,rate=1)=>m.cues.push({time,name,gain,rate});
   const label=(at,text)=>m.labels.push({at,text});
   const walk=(at,to)=>{
     m.steps.push({at,from:h,to});h=to;sound(at+.22,'Step',.51);
   };
   function attack(kind,start,at,options){
     const a={kind,start,at,src:b,hero:h,...options};
     a.zone=unique([...(a.stripe||[]),...(a.echo||[]),...(a.rays||[]).flat(),...(a.target?[a.target]:[])]);
     m.attacks.push(a);
     if(kind==='cut'){
       sound(start+.05,'BossArmor',.43,.82);sound(at-.21,'AxeCast',.6,.76);sound(at,'BuildHammer',.48,.79);
     }else if(kind==='jump'||kind==='wave'){
       sound(start+.05,'Magic',.33,1.18);sound(at-.52,'AxeCast',.5,.74);
       sound(at,'BossStep',.7,.76);sound(at+.015,'Crumble',.43,1.25);
     }else{
       sound(start+.08,'Magic',.43,1.08);sound(at,'Break',.45,.82);
     }
     return a;
   }
   function resolve(a,block=false){
     a.victim=h;
     if(!includes(a.zone,h))return;
     if(m.deaths?.some(d=>d.at<=a.at&&d.role==='axe')&&!includes(a.rays.flat(),h))return;
     const direct=a.target&&same(a.target,h);
     const value=block?0:direct?3:2;
     const source=a.rays&&includes(a.rays.flat(),h)?'crown':direct?'target':'axe';
     m.damage.push({at:a.at,p:h,value,source});sound(a.at,block?'ShieldBlock':'Hurt',.56);
   }
   function cut(start,at,axis,step){
     const tiles=stripe(h,axis,b);
     const a=attack('cut',start,at,{stripe:tiles,axis});
     if(step)walk(...step);
     resolve(a);
     ashes=unique([...ashes,...tiles]);return a;
   }
   function jump(start,at,dest,step,mode='jump'){
     const a=attack(mode==='pin'?'wave':'jump',start,at,{echo:ashes,target:h,dest});
     if(step)walk(...step);
     resolve(a,mode==='block');
     a.trap=mode!=='pin'&&same(dest,a.target)&&includes(ashes,dest)&&!same(h,dest);
     if(a.trap){sound(at+.05,'BossPain',.52);sound(at+.01,'WardBreak',.48,.74)}
     b=dest;ashes=[];return a;
   }
   function crown(start,at,rot,step,src=b,withEcho=false){
     const a=attack('rays',start,at,{src,rays:rays(src,rot),rotation:rot,echo:withEcho?ashes:[]});
     if(step)walk(...step);
     resolve(a);ashes=[];return a;
   }
   function seed(tiles=old){m.ash=tiles;ashes=tiles}
   function change(at,after){
     m.change={at,after};
     sound(at-.29,'AxeCast',.5);sound(at,'BossPain',.54,.9);sound(at+.05,'Crumble',.51);
   }
   function pair(hp){m.pair=hp;m.twin=twin}
   function kill(at,role){
     (m.deaths??=[]).push({at,role});
     sound(at-.25,'AxeCast',.52);sound(at,'WardBreak',.45,.8);
     if(role==='both'){sound(at+.12,'BossFall',.49);sound(at+.45,'Rattle',.55,.72)}
   }
   return {m,label,walk,cut,jump,crown,seed,change,pair,kill,sound,attack,resolve};
 }
 {
   const {label,walk,cut,m}=shot('Раскалённая секира',4.4,360,[3,0],center,1.55,[844,605]);
   m.intro=true;
   label(0,'Сердце Рагнарёка  ·  первым ходит герой');
   walk(.56,[3,1]);cut(1.09,2.96,2);
   label(1.09,'Три креста отмечают будущий удар');label(2.96,'−2  ·  после удара на камень можно вернуться');
 }
 for(const [hp,name,what] of [[241,'Первый рог','Прорези шлема вспыхивают, лава поднимается'],[121,'Падение трона','Второй рог сломан, доспехи горят']]){
   const {m,label,change}=shot(name,3.2,hp);
   m.transition=true;change(.86,hp-1);
   label(0,hp+' → '+(hp-1)+'  ·  удар героя');label(.86,what);
 }
 {
   const {label,cut,walk,jump,crown,m}=shot('Ловушка и две волны',10.6,212);
   label(0,'Шагни в сторону до раскола');cut(.16,1.94,0,[.96,[3,4]]);
   label(1.94,'Встань на след и замани Владыку');walk(2.53,close);
   jump(3.19,5.21,close,[4.02,[5,3]]);
   label(3.19,'Теперь шагни в сторону!');label(5.21,'Ловушка сработала  ·  Владыка теряет 25');
   label(6.39,'Первая волна  ·  выйди между лучами');crown(6.39,8.05,0,[7.22,[5,4]]);
   label(8.05,'Поворот на 60°  ·  ещё один шаг');crown(8.05,9.78,1,[8.91,[4,5]]);
   label(9.78,'Обе волны прошли мимо');m.showRays=true;
 }
 {
   const {label,seed,jump}=shot('Преследование',6.9,297,close,[7,4],1.77,[983,417]);
   seed();label(0,'Щит примет прямой удар');jump(.12,2.02,[5,3],null,'block');
   label(2.02,'Блок  ·  прицел появляется снова');jump(2.02,3.94,[5,3]);
   label(3.94,'−3  ·  следующий прыжок без эха');jump(3.94,5.91,close,[4.7,[3,4]]);
   label(5.91,'Герой ушёл с прицела. Погоня окончена');
 }
 {
   const {seed,jump,label}=shot('Огненное эхо',3.44,174,close,[6,4],1.92,[943,413]);
   seed();jump(.1,2.14,close,[.98,[4,3]]);
   label(0,'На соседней трещине всё ещё опасно');label(2.14,'Эхо наносит 2, ловушка отнимает у Владыки 25');
 }
 {
   const {m,seed,label,jump}=shot('Волна вместо прыжка',3.48,188,close,[7,4],1.93,[995,414]);
   m.pinned=true;seed();jump(.12,2.16,[7,4],[1.04,[3,4]],'pin');
   label(0,'«Пригвоздить» удерживает Владыку на месте');label(2.16,'Волна и эхо прошли мимо. Плита цела');
 }
 {
   const {label,cut,walk,jump}=shot('Двойной раскол',6.86,104,close,[6,4],1.94,[898,405]);
   label(0,'Первый замах  ·  вертикаль');cut(.11,1.7,0,[.86,[3,4]]);
   label(1.7,'Новая ось  ·  второй шаг');cut(1.7,3.22,2,[2.45,[3,3]]);
   label(3.22,'Два следа пересеклись. Вернись на стык');walk(3.68,close);
   label(4.23,'Теперь шагни в сторону!');jump(4.23,5.97,close,[4.96,[5,3]]);
   label(5.97,'Один общий взрыв  ·  −25 один раз');
 }
 {
   const {m,change,seed,label,pair,sound}=shot('Раскол души',4.05,68);
   change(.87,53);pair([27,26]);m.split=true;seed();sound(1.27,'BuildHammer',.45);sound(1.44,'Magic',.49,.78);
   label(0,'68 − 15  ·  герой пересекает порог в 60');label(.87,'Старая атака отменена');label(1.65,'Уничтожь обе части Владыки');
 }
 {
   const {m,label,pair,cut,crown,walk}=shot('Общий удар двух целей',7.54,53,close,center,1.75,[922,463]);
   pair([27,26]);label(0,'Секира отмечает полосу');cut(.12,1.82,0,[.89,[3,4]]);
   label(1.82,'После раскола остаётся безопасный след');walk(2.48,close);
   label(3.1,'Эхо и лучи вспыхнут одновременно');crown(3.1,4.87,1,null,twin,true);
   label(4.87,'На пересечении один удар на 2  ·  лучи повернулись');crown(4.87,6.64,2,[5.75,[3,4]],twin);
   label(6.64,'Вторая волна завершает общий цикл');m.showRays=true;
 }
 {
   const {m,label,pair,kill,crown,seed}=shot('Осталась Корона',4.87,22,[4,5],center,1.84,[920,464]);
   pair([4,18]);seed();label(0,'Эхо и лучи уже отмечены');kill(.94,'axe');
   label(.94,'Секира погасла. Лучи по-прежнему опасны');crown(.06,2.03,0,null,twin,true);
   label(2.03,'Осталась вторая волна');crown(2.03,3.89,1,[2.95,[3,4]],twin);
   label(3.89,'Корона остаётся на своей клетке');m.showRays=true;
 }
 {
   const {label,pair,kill,cut,attack,resolve,walk}=shot('Осталась Секира',5.49,24);
   pair([20,4]);label(0,'Герой разбивает Корону');kill(.81,'crown');
   label(1.22,'Секира продолжает бой без прыжков');cut(1.22,2.65,0,[1.91,[3,4]]);
   label(2.65,'На полу остаётся след');walk(2.96,close);
   const a=attack('echo',3.42,4.81,{echo:old});label(3.42,'Вспыхнет только эхо');
   walk(4.02,[3,4]);resolve(a);label(4.81,'Герой успел отойти');
 }
 {
   const {m,label,pair,kill}=shot('Последний взмах',4.26,14);
   pair([7,7]);kill(1.08,'both');m.final=true;
   label(0,'Обе цели рядом  ·  один взмах');label(1.08,'Обе части повержены');label(2.04,'Цепи обрываются. Пламя угасает');
 }
 // Arrange phase changes in battle order. Each clip starts from its own saved example.
 list.splice(6,0,list.splice(2,1)[0]);
 for(const m of list)m.cues.sort((a,b)=>a.time-b.time);
 window.clips=list;
 window.HexFire={next,unique,onBoard,includes,same,key,rays,stripe};
})();
