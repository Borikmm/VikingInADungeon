'use strict';
// FX-03. Load after effects.js, moves.js and scene.js. Both Battle.draw and
// the pose exporter call sampleBoss at a continuous time on the original clock.
(()=>{
 const base=window.sampleBoss;
 const {pi,clamp,smooth,mix,cell,lerp,add,local,light,crystal,poly,slash,burst}=fx;
 const {sin,cos,hypot}=Math;
 // Each control has its own velocity. Non-uniform monotone Hermite tangents
 // stop a wrist at its turnaround without holding the whole rig on a frame.
 function controls(rows){
   const times=rows.map(r=>r[0]);
   const slopes=rows.map((r,j)=>r.map((v,k)=>{
     if(j===0||j===rows.length-1)return 0;
     const a=(v-rows[j-1][k])/(times[j]-times[j-1]);
     const b=(rows[j+1][k]-v)/(times[j+1]-times[j]);
     return a*b>0?2*a*b/(a+b):0;
   }));
   return (t,p)=>{
     let i=1;
     while(i<times.length-1&&t>times[i])i++;
     const dt=times[i]-times[i-1],s=clamp((t-times[i-1])/dt);
     const f=s*s*(3-2*s),u=dt*s*(1-s)*(1-s),v=-dt*s*s*(1-s);
     const a=rows[i-1],b=rows[i],l=slopes[i-1],r=slopes[i];
     for(let k=1;k<a.length;k++)p[k]=mix(a[k],b[k],f)+l[k]*u+r[k]*v;
     return p;
   };
 }
 const rest=t=>[t,0,0,0,0,0,0,0];
 // t, wind, swing, reach, torso, neck, fraction of lunge, rise in pixels.
 const chop=controls([
   rest(.28),[.39,.10,.08,-.12,-.06,.02,.025,1],
   [.56,.89,.02,-.08,.14,-.066,-.075,-2],
   [.69,1.08,0,.03,.17,-.083,-.085,-3],
   [.749,.94,.085,.32,.052,-.057,-.04,-4],
   [.83,.33,.57,1.18,-.18,.026,.097,-4],
   [.9,0,1.03,1,-.28,.031,.171,2],
   [.932,0,1.09,.92,-.288,.018,.17,4],
   [1.046,.06,.77,.78,-.187,-.036,.104,1],
   [1.229,.09,-.03,.18,.018,.012,.009,-1],
   [1.333,.02,.04,.05,-.009,.014,-.006,.4],rest(1.47)
 ]);
 const cleave=controls([
   rest(.13),[.33,.16,.13,-.11,-.074,.039,.037,3],
   [.578,.97,.01,.04,.179,-.065,-.076,-3],
   [.77,1.16,0,.08,.23,-.09,-.07,-2],
   [1.15,1.124,.016,.06,.203,-.072,-.063,-.5],
   [1.61,1.16,0,.08,.23,-.09,-.07,-2],
   [1.688,1.06,.037,.39,.135,-.074,-.028,-11],
   [1.788,.67,.324,1.11,-.086,-.013,.228,-29],
   [1.871,.126,.837,1.19,-.284,.055,.527,-13],
   [1.92,0,1.052,1.05,-.346,.044,.584,0],
   [1.961,.03,1.14,.91,-.371,.008,.578,3],
   [2.089,.021,.816,.96,-.236,-.038,.425,1],
   [2.365,.04,.261,.31,-.047,.005,.054,-1.7],
   [2.506,.066,-.06,.05,.058,-.014,-.024,-.9],
   [2.656,0,.014,.028,-.02,.024,.004,.58],rest(2.799)
 ]);
 const iceAxe=controls([
   rest(.28),[.407,.31,.05,-.08,-.034,.022,.021,1.9],
   [.573,1.07,0,.08,.164,-.083,-.06,-3],
   [.69,1.18,0,.03,.192,-.068,-.079,-4],
   [.75,1.04,.045,.36,.076,-.049,-.018,-3],
   [.838,.29,.45,.96,-.159,.008,.124,-1],
   [.9,0,.86,.81,-.239,.031,.171,2.4],
   [.934,0,.939,.71,-.25,.018,.161,3.8],
   [1.039,.02,.716,.53,-.147,-.046,.083,1.4],
   [1.205,.09,.04,.11,.014,.016,-.006,-1],
   [1.308,.034,-.04,.038,.026,.02,-.011,-.5],rest(1.476)
 ]);
 // The helper tracks below reuse the last two columns for shield or casting hand.
 const bash=controls([
   rest(0),[.23,.13,0,-.17,.029,-.021,-.08,.27],
   [.58,.24,.055,-.29,.194,-.068,-.147,.752],
   [.72,.18,.018,-.22,.154,-.054,-.138,.69],
   [1.141,.135,.021,-.208,.128,-.032,-.124,.67],
   [1.51,.18,.018,-.22,.154,-.054,-.138,.69],
   [1.609,.246,.059,-.23,.182,-.057,-.107,.638],
   [1.758,.35,.184,-.114,-.179,-.015,.176,.915],
   [1.83,.245,.21,.115,-.34,.057,.29,1.034],
   [1.862,.188,.207,.158,-.368,.044,.273,1.076],
   [1.976,.077,.057,.088,-.181,-.024,.072,.881],
   [2.108,.109,.024,-.06,.102,-.043,-.092,.59],
   [2.301,.097,.019,-.034,.036,.012,-.015,.174],rest(2.482)
 ]);
 const toss=controls([
   rest(.18),[.345,.646,.026,-.036,.113,-.035,0,0],
   [.515,1.071,.024,.072,.222,-.08,0,0],
   [.609,.455,.198,.691,.027,-.03,0,0],
   [.66,0,.38,1,-.13,.027,0,0],
   [.727,0,.532,1.131,-.258,.032,0,0],
   [.943,0,.184,.517,-.123,-.012,0,0],
   [1.192,.134,.081,.109,.106,-.025,0,0],
   [1.491,.213,.256,.736,-.015,-.012,0,0],
   [1.6,0,.38,1,-.13,.027,0,0],
   [1.684,.125,.11,.786,.056,-.043,0,0],
   [1.8,.207,.028,.058,.099,-.036,0,0],rest(1.94)
 ]);
 const cast=controls([
   rest(.18),[.318,.153,.037,-.06,.043,-.036,0,.153],
   [.522,.24,.01,-.19,.126,-.051,0,.643],
   [.618,.116,.079,.031,-.052,-.016,0,.949],
   [.67,.078,.099,.117,-.134,.034,0,1.04],
   [.718,.049,.09,.095,-.096,.014,0,.913],
   [.948,.186,.026,-.046,.042,-.03,0,.665],
   [1.225,.101,.027,.063,.029,.019,0,.078],rest(1.493)
 ]);
 const put=(pose,p)=>{
   pose.wind=p[1];pose.swing=p[2];pose.reach=p[3];pose.lean=p[4];pose.nod=p[5];
 };
 // Project the exact grip and blade centre used in rig.js into board space.
 // Reuse two work arrays as the ribbon samples a short segment of the path.
 const q=[],p=[],blade=[];
 function grip(m,s,t,d,point){
   const bob=sin(t*4.6)*.95,ice=m.ice;
   const handX=ice?251-30*s[1]-84*s[3]+18*s[2]:151-41*s[3]-32*s[1]-14*s[2];
   const handY=ice?493-178*s[1]+91*s[2]-85*s[3]:238-139*s[1]+52*s[2]-30*s[3];
   const a=s[4],ca=cos(a),sa=sin(a),scale=ice?.176:.313;
   const x=handX-(ice?496:282),y=handY-(ice?682:324)+bob*(ice?6:3);
   point[0]=d[0]+scale*((ice?1:2)+ca*x-sa*y);
   point[1]=d[1]+15+scale*((ice?-172:-127)+sa*x+ca*y);
   return point;
 }
 function projected(m,t,path,b,h){
   const a=path(t,q);
   const roll=m.ice?.80*a[1]-1.49*a[2]-.21*a[3]:1.05*a[1]-1.08*a[2];
   grip(m,a,t,b,blade);
   const rot=a[4]+roll,dx=m.ice?-13:-27,dy=m.ice?-40:-36;
   blade[0]+=cos(rot)*dx-sin(rot)*dy+(h[0]-b[0])*a[6];
   blade[1]+=sin(rot)*dx+cos(rot)*dy+(h[1]-b[1])*a[6]+a[7];
   return blade;
 }
 const n=20;
 const x=new Float64Array(n+1),y=new Float64Array(n+1);
 function ribbon(c,m,t,path,b,h){
   const ice=m.ice,heavy=m.kind==='fury',age=t-m.strike;
   const span=heavy?.277:.201;
   if(age<=-span||age>=.164)return;
   const f=smooth((age+span)/.092)*(1-smooth((age-.029)/.135));
   const tail=Math.max(m.strike-span,t-span),tip=Math.min(m.strike+.021,t);
   for(let j=0;j<=n;j++){
     const v=projected(m,mix(tail,tip,j/n),path,b,h);
     x[j]=v[0];y[j]=v[1];
   }
   function band(w,offset,color,a){
     c.globalAlpha=f*a;
     c.beginPath();
     for(const side of [1,-1])for(let i=0;i<=n;i++){
       const j=side===1?i:n-i,k=j/n,hi=j===n?j:j+1,lo=j===0?0:j-1;
       const dx=x[hi]-x[lo],dy=y[hi]-y[lo],len=hypot(dx,dy)||1;
       const r=(offset+side*w*sin(k*pi)*(.6+k))*(heavy?1.52:1)/len;
       c.lineTo(x[j]-r*dy,y[j]+r*dx);
     }
     c.closePath();c.fillStyle=color;c.fill();
   }
   c.save();
   band(20,0,ice?'#058eff':'#ff4500',.41);
   band(13,0,ice?'#30c8ff':'#ff881a',.91);
   band(8,2,ice?'#a1f4ff':'#ffc84f',1);
   band(3.2,4,ice?'#fff':'#fffbe1',1);
   band(1.2,19,ice?'#b9ffff':'#ffe076',.91);
   c.restore();
 }
 function melee(c,m,t,s){
   const heavy=m.kind==='fury',age=t-m.strike;
   const path=heavy?cleave:m.ice?iceAxe:chop;
   const b=cell(m.boss),h=cell(m.hero);
   path(t,p);put(s.pose,p);
   s.b[0]=mix(b[0],h[0],p[6]);
   s.b[1]=mix(b[1],h[1],p[6])+p[7];
   // In FX-01 slash follows the two delayed side impacts, before the hit flash.
   // Replace just that layer. The flashes and the hero's response stay live.
   const release=m.strike-(heavy?.29:.21),u=(t-release)/(.15+m.strike-release);
   if(u>0&&u<1){
     const idx=heavy&&age>=.056?2:0;
     s.effects.splice(idx,1);
   }
   if(age>-(heavy?.277:.201)&&age<.164)s.before.push(()=>ribbon(c,m,t,path,b,h));
   s.pose.fire=Math.min(1,s.pose.fire+.38*smooth((age+.28)/.18)*(1-smooth(age/.29)));
 }
 // Motion matching for the released weapon. The same turn angle is used for
 // takeoff and catch. Three complete turns avoid an angular snap at the grip.
 const flights=new WeakMap();
 function flight(m,t){
   let path=flights.get(m);
   if(!path){
     const b=cell(m.boss);
     path={start:grip(m,toss(.66,q),.66,b,[]),end:grip(m,toss(1.6,q),1.6,b,[]),
       hit:add(cell(m.hero),0,-34)};
     flights.set(m,path);
   }
   const back=t>m.strike,{start,end,hit}=path;
   const f=clamp(back?(t-m.strike)/.56:(t-.66)/.38);
   const from=back?hit:start,to=back?end:hit;
   return {x:mix(from[0],to[0],f),y:mix(from[1],to[1],f)+(back?33:-63)*sin(pi*f),
     angle:-.5404-6*pi*(t-.66)/.94};
 }
 function throwAxe(c,i,m,t,s){
   put(s.pose,toss(t,p));
   if(t>=1.6)s.effects[0]=()=>{
     const end=flight(m,1.6);
     burst(c,[end.x,end.y],t-1.6,false,.45);
   };
   if(!s.pose.loose)return;
   const v=s.axeFlight=flight(m,t);
   s.effects[0]=()=>{
     for(let j=10;j>0;j--){
       const stamp=t-.0095*j;
       if(stamp<.66)continue;
       const pt=flight(m,stamp),pulse=1-j/11;
       light(c,[pt.x,pt.y],16+23*pulse,'#ff6303',pulse*.57);
     }
     light(c,[v.x,v.y],51,'#ff8b16',.57);
     local(c,[v.x,v.y],()=>{
       c.scale(.313/.254,.313/.254);c.translate(-2,-3);paintAxe(c,i);
       slash(c,[0,0],49,-1.84,3.8,7,false,.91);
     },v.angle);
   };
 }
 function shard(c,m,t,s){
   cast(t,p);put(s.pose,p);
   s.pose.cast=p[7];s.pose.fire=Math.max(.2,p[7]);
   if(t<.23||t>=m.strike)return;
   const u=clamp((t-.67)/.46),power=smooth((t-.23)/.44);
   const launch=Math.min(t,.67),arm=cast(launch,q),lean=arm[4];
   const a=666-431*arm[7]-496,b=601-198*arm[7]-682+sin(launch*4.6)*5.7;
   const hand=add(cell(m.boss),.176*(1+cos(lean)*a-sin(lean)*b)-8,
      15+.176*(-172+sin(lean)*a+cos(lean)*b));
   const hit=add(cell(m.hero),0,-34),tip=lerp(hand,hit,u);
   const angle=Math.atan2(hit[1]-hand[1],hit[0]-hand[0]);
   s.effects[0]=()=>{
     light(c,hand,55,'#24cdff',power*(1-smooth((t-.67)/.18))*.75);
     local(c,tip,()=>{
       const l=Math.min(112,Math.hypot(hit[0]-hand[0],hit[1]-hand[1])*u);
       if(l>0){
         poly(c,[[0,-11],[-l*.38,-7],[-l,0],[-l*.48,5],[0,11]],'#1b9dffcc');
         poly(c,[[0,-5],[-l*.86,1],[-16,6]],'#dfffff');
         for(let j=0;j<7;j++){
           const f=(j+1)/8;
           crystal(c,[-f*l,sin(j*2.7+t*16)*15*u],(15-8*f)*u,5*u,-j*.47+t*4);
         }
       }
       light(c,[0,0],63,'#1695ff',.91);
       crystal(c,[0,0],68*power,27*power,0);
     },angle,power);
   };
 }
 // The warning stays on the cells calculated by the original scene. The
 // death/armour state is never inferred from timing of the rig.
 function charge(c,m,t,s){
   const r=s.active;if(!r)return;
   const a=t-r.start,dt=t-r.impact,pose=s.pose;
   const iceWave=r.result==='wave',miss=r.result==='empty';
   const brace=smooth((a-.06)/.66)*(1-smooth((a-1.44)/.28));
   const kick=smooth((a-1.44)/.19)*(1-smooth((dt-.004)/.272));
   const rebound=sin(pi*clamp(dt/.267))*(miss?.29:1);
   const roll=sin(pi*clamp((dt-.25)/.29));
   const last=m.runs.indexOf(r);
   const prev=last?m.runs[last-1]:null;
   const settle=prev?(1-smooth(a/.29)):0;
   pose.nod=-.093*brace+.112*kick-.14*rebound+.025*roll;
   pose.wind=.241*brace+.17*kick-.063*rebound;
   pose.reach=.152*brace+.508*kick-.195*rebound;
   pose.swing=.037*brace+.144*kick-.068*rebound;
   pose.fire=.36+.55*brace+.164*kick;
   if(iceWave){
     pose.run=0;pose.stride=0;
     pose.cast=smooth((a-.11)/.61)*(1-smooth((dt+.09)/.46));
     pose.lean=brace*.102-.226*kick+.087*rebound;
     pose.nod+=.063*pose.cast;
     return;
   }
   const progress=clamp((a-1.44)/.61),run=sin(pi*progress);
   const face=pose.face,base=cell(r.boss),goal=cell(r.halt);
   // Preserve the actual target and do not lurch across it at the moment of
   // collision. The ending gait relaxes into a recoil on the planted foot.
   const where=smooth(progress);
   const drive=(miss?0:r.result==='rock'?10:15)*kick;
   const offset=face*(drive-14*brace-(miss?0:8)*rebound+roll*2);
   // Modify the same anchor used by the pre-existing streak closures.
   s.b[0]=mix(base[0],goal[0],where)+offset;
   s.b[1]=mix(base[1],goal[1],where)-run*(4+4*sin(4*pi*progress)**2);
   pose.run=run;pose.stride=progress*2;
   pose.lean=-.139*brace-.376*kick+.239*rebound-.049*roll;
   if(prev){
     const incoming=prev.result==='empty'?0:10;
     const previousFace=Math.sign(prev.hero[0]-prev.boss[0])||1;
     s.b[0]+=previousFace*incoming*settle;
     pose.lean-=.376*settle;
     pose.swing+=.144*settle;pose.reach+=.508*settle;
     pose.wind+=.17*settle;pose.nod+=.112*settle;
   }
 }
 window.sampleBoss=(c,i,m,t)=>{
   const s=base(c,i,m,t);
   switch(m.kind){
    case 'slash':
    case 'fury':melee(c,m,t,s);break;
    case 'shield':{
      bash(t,p);put(s.pose,p);
      const step=m.evade?smooth((t-m.strike-.38)/.53):0;
      const b=cell(m.boss),h=cell(m.hero);
      s.b[0]=mix(b[0],h[0],p[6]+step);
      s.b[1]=mix(b[1],h[1],p[6]+step);
      s.pose.shield=p[7];
      break;
    }
    case 'axe':throwAxe(c,i,m,t,s);break;
    case 'shard':shard(c,m,t,s);break;
    case 'ram':charge(c,m,t,s);break;
   }
   // The camera is shared with the old renderer. Limit the impulse when the
   // action clock is faster, so a minor hit cannot obscure the strike itself.
   s.shake*=.31;
   return s;
 };
})();
