'use strict';
/* Floor, phase, move and coordinates from GD-13…15. Elapsed seconds are only for the preview. */
window.clips=(()=>{
 const entries=[];
 function take(floor,phase,kind,title,boss,hero,opts={}){
  const ice=floor===50;
  const hp=(ice?[0,135,90,40]:[0,55,40,15])[phase];
  const strike=({slash:.9,axe:1.04,shard:1.13,shield:1.83,fury:1.92})[kind];
  const duration=({slash:1.86,axe:2.1,shard:2.05,shield:3.04,fury:2.96,ram:3.05})[kind];
  const damage=ice?kind==='ram'?phase+2:2:kind==='shield'||kind==='fury'?2:1;
  entries.push({floor,ice,phase,kind,title,boss,hero,hp,strike,duration,damage,...opts});
 }
 take(20,1,'slash','Удар топором',[6,3],[5,2]);
 take(20,2,'shield','Щитовой удар',[6,3],[5,2]);
 take(20,2,'shield','Щитовой удар · промах',[6,3],[5,2],{evade:[4,2]});
 take(20,3,'fury','Мощный удар',[6,3],[4,3],{zone:[[4,2],[4,3],[4,4]]});
 take(20,3,'fury','Мощный удар · уход',[6,3],[4,3],{zone:[[4,2],[4,3],[4,4]],evade:[3,3]});
 take(20,3,'axe','Возвратный бросок',[7,3],[3,3]);
 take(50,1,'slash','Удар секирой',[6,3],[5,2]);
 take(50,1,'shard','Ледяной осколок',[7,3],[4,3]);
 const diag=[[6,3],[7,2],[8,2]];
 const ram=(phase,title,result,extra={})=>take(50,phase,'ram',title,[5,3],[7,2],{
  runs:[{start:0,track:diag,result,evade:result==='rock'?[8,3]:null}],...extra
 });
 ram(1,'Ледокол · попадание','hit');
 ram(1,'Ледокол · уклонение','rock');
 ram(1,'Свободная полоса','empty',{boss:[5,5],hero:[5,3],runs:[{start:0,track:[[5,4],[5,3],[5,2]],evade:[4,3],result:'empty'}]});
 ram(2,'Таран в панцире','hit');
 ram(2,'Раскол панциря','rock');
 ram(2,'Таран · полный блок','block');
 ram(2,'Ледяная волна','wave');
 ram(2,'Щит с «Приманкой»','stop',{boss:[6,5],hero:[6,3],runs:[{start:0,track:[[6,4],[6,3],[6,2]],evade:[5,3],result:'stop'}]});
 ram(3,'Двойной таран','hit',{boss:[7,3],hero:[5,3],duration:5.3,runs:[
  {start:0,track:[[6,4],[5,3],[4,3]],evade:[5,2],result:'empty'},
  {start:2.05,track:[[5,2],[6,2]],result:'hit'}
 ]});
 ram(3,'Две глыбы · победа','rock',{boss:[5,3],hero:[3,1],duration:5.65,runs:[
  {start:0,track:[[5,2],[4,2],[3,1],[2,1]],evade:[3,2],result:'rock'},
  {start:2.05,track:[[3,2],[3,3]],evade:[4,2],result:'rock'}
 ]});
 for(const m of entries){
  if(m.kind==='shield')m.zone=[m.hero];
  if(m.runs){
   let b=m.boss,p=m.hero;
   for(const r of m.runs){
    r.boss=b;r.hero=p;r.tip=r.track.at(-1);
    r.impact=r.start+2.05;
    r.halt=r.result==='wave'?b:r.result==='hit'||r.result==='block'||r.result==='stop'?r.track.at(-3)||b:r.result==='rock'?r.track.at(-2):r.tip;
    b=r.halt;p=r.evade||p;
   }
  }
  m.cues=[];
  const sound=(time,name,gain=.42,rate=1)=>m.cues.push({time,name,gain,rate});
  if(m.zone){
   sound(.21,'BossArmor',.42,.84);
   if(m.evade)sound(1.11,'Step');
   sound(m.strike-.24,'AxeCast',.53,.81);
   sound(m.strike,'BossArmor',.53,.81);
   if(m.kind==='shield'&&m.evade)sound(m.strike+.12,'WardBreak');
  }else if(m.kind==='shard')sound(.56,'Magic',.44,1.3);
  else if(!m.runs)sound(m.kind==='axe'?.55:.66,'AxeCast',.58,m.ice?.79:1);
  if(m.kind==='axe'){sound(1.14,'AxeCast',.49,1.14);sound(1.6,'AxeFound',.27,1.5)}
  if(m.strike&&!m.evade)sound(m.strike,'Hurt',.55);
  for(const r of m.runs||[]){
   sound(r.start+.17,'BossArmor',.33,1.13);
   if(r.evade)sound(r.start+1,'Step',.5);
   sound(r.start+1.46,r.result==='wave'?'Magic':'BossStep',.44,1.14);
   sound(r.start+1.67,'AxeCast',.45,.82);
   sound(r.impact,({hit:'Hurt',wave:'Hurt',rock:'WardBreak',block:'ShieldBlock',stop:'ShieldBlock',empty:'BossStep'})[r.result],.64);
   if(r.result==='rock')sound(r.impact+.03,m.phase===2?'BossArmor':'BossPain',.47);
   if(r.result==='rock'&&m.phase===3&&r===m.runs[1])sound(r.impact+.08,'Crumble',.57);
  }
  m.cues.sort((a,b)=>a.time-b.time);
 }
 return entries;
})();
