'use strict';
// A single timing table for the preview and the proposed YG-31 adapter.
// Wind-up: [source, display]. Play: [source delta, display delta] pairs.
// Source seconds stay the unit of contact, audio, travel, particles and poses.
(()=>{
 const spec={
   melee:[null,[.41,.19],[.21,.15],[.59,.34]],
   shield:[[.72,.36],[.32,.16],[.84,.43]],
   fury:[[.77,.40],[.31,.18],[.88,.45]],
   throw:[null,[.48,.25],[.38,.22],[.56,.28],[.34,.21]],
   shard:[null,[.49,.25],[.46,.25],[.59,.33]],
   ram:[[.72,.36],[.61,.35],[.23,.14]],
   iceWave:[[.72,.36],[.85,.49],[.51,.27]],
   strip:[[.44,.33],[.29,.15],[.44,.365],[.25,.12]],
   jump:[[.62,.345],[.64,.345],[.72,.39]],
   wave:[[.46,.285],[.88,.475],[.71,.385]],
   rays:[[.36,.22],[.72,.385]],
   echo:[[.18,.12],[.72,.385]],
   lordPhase:[null,[.10,.065],[1.04,.71]],
   phase:[null,[.07,.05],[.42,.26]],
   split:[null,[1.20,.80]],
   spent:[null,[.74,.44]],
   lordDeath:[null,[1.94,1.42]],
   iceDeath:[null,[1.12,.70]],
   death:[null,[.83,.51]],
   step:[null,[.29,.175],[.05,.04]],
   rock:[null,[.64,.385]],
   break:[null,[.56,.35]],
   hurt:[null,[.22,.145]],
   block:[null,[.22,.145]]
 };
 const round=x=>Math.round(x*1e6)/1e6;
 function timeline(m,fire){
   const parts=[];
   const add=(start,span,real,priority=1)=>{
     if(span>0)parts.push({a:round(start),b:round(start+span),r:real/span,priority});
   };
   function prepare(name,start){
     const wind=spec[name][0];
     if(wind)add(start,...wind,2);
   }
   function action(name,start,limit=Infinity){
     let at=start;
     for(const [src,live] of spec[name].slice(1)){
       const len=Math.min(src,limit-at);
       add(at,len,live*(len/src),4);
       at+=src;
     }
   }
   const hits=[];
   if(!fire){
     const kind=m.kind;
     if(m.runs){
       for(const [j,r] of m.runs.entries()){
         const wave=r.result==='wave',key=wave?'iceWave':'ram';
         prepare(key,r.start);
         add(r.start+.72,wave?.48:.72,wave?.44:.58);
         action(key,r.start+(wave?1.2:1.44),m.runs[j+1]?.start);
         hits.push(r.impact);
       }
       if(m.runs.length===2&&m.runs[1].result==='rock')action('iceDeath',4.1);
     }else{
       const act=({axe:'throw',slash:'melee'})[kind]||kind;
       const start=({slash:.28,axe:.18,shard:.18,shield:1.51,fury:1.61})[kind];
       const wind=spec[act][0]?.[0]||0;
       prepare(act,0);
       add(wind,start-wind,({slash:.16,axe:.10,shard:.10,shield:.65,fury:.63})[kind]);
       action(act,start);
       hits.push(m.strike);
     }
   }else{
     for(const a of m.attacks){
       const act=({cut:'strip'})[a.kind]||a.kind;
       const lead=({cut:.29,jump:.64,wave:.88,rays:0,echo:0})[a.kind];
       prepare(act,a.start);
       if(lead) add(a.at-lead,lead,spec[act][1][1],5);
       action(act,a.at-lead);
       hits.push(a.at);
     }
     if(m.change){
       action(m.split?'split':'lordPhase',m.change.at-.10);
       hits.push(m.change.at);
     }
     for(const d of m.deaths||[]){
       action(m.final?'lordDeath':'spent',d.at);
       hits.push(d.at);
     }
   }
   // Overlapping contacts and next-turn telegraphs share one clock. Preserve
   // the outgoing swing through its contact. A second ram starts at contact.
   const cuts=[...new Set([0,m.duration,...parts.flatMap(p=>[p.a,p.b])])]
     .filter(t=>t>=0&&t<=m.duration).sort((a,b)=>a-b);
   const times=[[0,0]];
   for(let j=1;j<cuts.length;j++){
     const a=cuts[j-1],b=cuts[j];
     const current=parts.filter(p=>p.a<=a&&p.b>=b).sort((x,y)=>y.priority-x.priority)[0];
     const pace=current?.r??(fire?.68:.645);
     times.push([b,round(times[j-1][1]+(b-a)*pace)]);
   }
   function map(t,from){
     if(t<=0)return 0;
     for(let j=1;j<times.length;j++){
       const a=times[j-1],b=times[j];
       if(t===b[from])return b[1-from];
       if(t<b[from])return a[1-from]+(b[1-from]-a[1-from])*(t-a[from])/(b[from]-a[from]);
     }
     return times.at(-1)[1-from];
   }
   return {duration:times.at(-1)[1],keys:times,hits:hits.sort((a,b)=>a-b),
           scene:t=>map(t,1),real:t=>map(t,0)};
 }
 const api={spec,timeline};
 if(typeof module!=='undefined')module.exports=api;
 else window.BossTime=api;
})();
