'use strict';
(()=>{
 const {pi,tau,clamp,mix,smooth,out,rand,cell,add,lerp,gold,blue,local,poly,oval,light,txt,hex,crystal,star,slash,ring,burst,pop,target,danger,mist}=fx;
 const rocks=[[2,1],[3,3],[7,5],[8,2]];
 const same=(a,b)=>a[0]===b[0]&&a[1]===b[1];
 function pathAt(pts,k){
  if(pts.length<2)return pts[0];
  const u=clamp(k)*(pts.length-1),idx=Math.min(Math.floor(u),pts.length-2);return lerp(pts[idx],pts[idx+1],u-idx);
 }
 function sample(c,i,m,t){
  const ice=m.ice,k=m.kind,col=ice?blue:gold;
  let b=cell(m.boss),h=cell(m.hero),hp=m.hp,armor=m.phase===2?(ice?4:2):0;
  let label='',shake=0,dead=0,warning=false,damageMarker,active,hideRocks=[],effects=[],ground=[],before=[];
  const pose={t,face:Math.sign(h[0]-b[0])||-1,fire:0,run:0,stride:0,lean:0,wind:0,swing:0,reach:0,cast:0,shield:0,plates:armor};
  const hero={t,hit:0,run:0,stride:0,block:0,ready:0};
  const step=(a,b)=>smooth((t-a)/(b-a)),pulse=(a,b,d,e)=>step(a,b)*(1-step(d,e));
  function dodge(start,end,from,to){
   const f=clamp((t-start)/(end-start));
   h=lerp(from,to,smooth(f));h[1]-=11*Math.sin(f*pi);
   hero.run=Math.sin(f*pi);hero.stride=f;
   ground.push(()=>mist(c,from,t-start,ice,.7));
  }
  function impact(point,dt,hit,scale=1,guarded=false){
   if(dt<0)return;
   shake=Math.max(shake,scale*7*(1-clamp(dt/.23))**2);
   effects.push(()=>burst(c,point,dt,ice,scale));
   if(hit){
    const p=add(point,0,point[1]>h[1]-20?-93:-47);
    hero.hit=(guarded?.42:1)*Math.sin(clamp(dt/.39)**.55*pi);
    effects.push(()=>pop(c,p,dt,guarded?'БЛОК':'−'+m.damage,guarded?'#b8fcff':'#fff1c7',guarded?18:32));
   }
  }
  if(k!=='ram'){
   const at=m.strike,dt=t-at,dir=pose.face;
   const dest=cell(m.hero),aim=add(dest,-10*dir,-48),melee=k==='slash'||k==='fury'||k==='shield';
   if(m.zone){
    warning=t<at;
    const points=m.zone.map(cell);
    if(warning){
     ground.push(()=>target(c,points,t-.13,m.damage,b,false));
     damageMarker=add(dest,0,42);
    }
    if(m.evade)dodge(.88,1.31,dest,cell(m.evade));
    const heavy=k==='fury';
    if(t<.88)label=heavy?'Красным отмечена область замаха':'Страж запомнил клетку героя';
    else if(t<at)label=m.evade?'Герой уходит с отмеченной клетки':'Герой остаётся в зоне удара';
    else if(!m.evade)label=heavy?'Один удар по всей области':'Щит бьёт по отмеченной клетке';
    else label=heavy?'Удар прошёл мимо':'Промах · один щит разбит, Страж делает шаг';
    for(let n=0;n<points.length;n++){
     const v=points[n],u=dt-(heavy?Math.abs(n-1)*.056:0);
     if(u<0)continue;
     ground.push(()=>{
      local(c,v,()=>{
       const f=out(u/.32);
       hex(c,[0,0],.93,'#ffb93d85','#fff2ab',3);
       for(let q=0;q<7;q++){
        let angle=q*tau/7;
        local(c,[0,0],()=>{const r=(26+rand(q+3)*30)*f;
         poly(c,[[0,2],[r*.53,-4],[r*.48,2],[r,-2],[r*.46,9],[r*.39,3]],'#431b13','#ffdc6b',.9);
        },angle);
       }
      },0,1-smooth((u-.34)/.55));
      ring(c,v,20+out(u/.48)*73,1-u/.48);
      mist(c,v,u,false,.74);
     });
     if(!same(v,dest))effects.push(()=>burst(c,v,u,false,.77));
    }
   }
   if(k==='shield'){
    const up=pulse(.03,.44,at+.15,at+.48);
    pose.shield=up*(.68+.32*pulse(at-.27,at,at+.08,at+.32));
    pose.lean=up*.13-pulse(at-.23,at,at+.05,at+.37)*.47;
    const stepTo=m.evade?step(at+.38,at+.91):0;
    b=lerp(b,dest,-.14*up+.43*pulse(at-.22,at,at+.08,at+.32)+stepTo);
    pose.run=Math.sin(pi*stepTo);pose.stride=stepTo;
    if(m.evade&&dt>.07){armor=1;effects.push(()=>{burst(c,add(cell(m.boss),-40,-94),dt-.07,false,1.16,true);pop(c,add(cell(m.boss),0,-118),dt-.07,'−1 щит','#ffe39b',20)})}
    if(m.evade&&dt>.07&&dt<.76)effects.push(()=>{
     const u=(dt-.07)/.69;
     for(let j=0;j<3;j++){
      const delta=(j-1)*96*u;
      local(c,add(cell(m.boss),delta-41,-82-168*u*(1-u)+99*u),()=>{
       c.beginPath();c.moveTo(0,0);c.arc(0,0,35,0,2.1);c.closePath();c.clip();c.drawImage(i.shield,-32,-32,64,64);
      },j*2.1+u*(j-1.6)*4,1-smooth((u-.5)/.5));
     }
    });
    if(dt<.15&&dt>-.29)before.push(()=>{
     for(let q=0;q<4;q++)local(c,add(b,-28,-90+19*q),()=>poly(c,[[0,-4],[-82,0],[0,4]],'#fff099'),0,.8*(1-Math.abs(dt)/.32));
    });
    impact(m.evade?dest:aim,dt,!m.evade,1.15);
   }else if(melee){
    const rage=k==='fury',wind=rage?.21:at-.58,launch=at-(rage?.29:.21);
    pose.wind=pulse(wind,Math.min(wind+.42,launch),launch,at-.018);
    pose.swing=pulse(launch,at,at+.083,at+.53);
    pose.lean=.14*pose.wind-.25*pose.swing;
    pose.reach=pose.swing;
    const dash=pulse(launch,at-.04,at+.086,at+.52);
    b=lerp(b,dest,(rage?.584:.171)*dash-.09*pose.wind);
    if(rage)b[1]-=31*Math.sin(pi*clamp((t-launch)/.315));
    const a=clamp((t-launch)/(.15+at-launch));
    if(a>0&&a<1)effects.push(()=>local(c,add(b,dir*22,-81),()=>{
     c.scale(dir,1);
     slash(c,[0,0],rage?133:85,-2.36+3.46*out(a*.87),Math.min(2.85,a*5),rage?39:19,ice,1-smooth((a-.6)/.4));
    }));
    if(!rage)label=ice?'Секира остаётся у Ярла':'Один удар по соседней клетке';
    if(ice&&k==='slash'){
     pose.cast=0;pose.wind=pulse(.15,.55,.615,.83);
     pose.reach=pose.swing*.78;pose.swing*=.86;
     ground.push(()=>{
      if(dt<0||dt>.5)return;
      ring(c,dest,20+out(dt/.46)*61,1-dt/.46,true);
      for(let f=0;f<7;f++){
       const u=(dt-.018*f)/.39;
       if(u<=0||u>=1)continue;
       const at=add(dest,f*20-59,12+Math.sin(f*2.7)*11);
       crystal(c,at,43*Math.sin(u*pi),20*Math.sin(u*pi),-2+f*.115);
      }
     });
    }
    impact(m.evade?dest:aim,dt,!m.evade,rage?1.31:.87);
   }else if(k==='axe'){
    pose.wind=pulse(.16,.51,.51,.7);pose.loose=t>=.66&&t<1.6;
    pose.lean=pose.wind*.17-.23*pulse(.51,.68,.78,1.01)+.17*pulse(1.47,1.62,1.67,1.95);
    pose.reach=pulse(.5,.65,1.57,1.8);
    const hand=add(b,dir*57,-72);
    const flight=q=>{const back=q>at;const f=clamp(back?(q-at)/(1.6-at):(q-.66)/(at-.66));
     const p=lerp(back?aim:hand,back?hand:aim,f);
     return add(p,0,-Math.sin(f*pi)*(back?-33:69));
    };
    if(pose.loose)effects.push(()=>{
     const pos=flight(t);
     for(let j=12;j>0;j--){
      const v=flight(t-.008*j);
      local(c,v,()=>oval(c,0,0,22-j,11-j*.65,'#ff9023'),0,(13-j)*.05);
     }
     light(c,pos,55,'#ff8700',.7);
     local(c,pos,()=>{paintAxe(c,i);slash(c,[0,0],53,2.1,3.8,9,false,.94)},(t-.66)*-22);
    });
    if(t>=1.6)effects.push(()=>burst(c,hand,t-1.6,false,.45));
    impact(aim,dt,true,.89);
    label=t<1.1?'Бросок с дистанции':'Топор возвращается в том же ходу';
   }else{
    pose.cast=pulse(.18,.66,.89,1.26);pose.lean=-.11*pose.cast;pose.fire=pose.cast;
    const hand=add(b,dir*58,-59),u=clamp((t-.67)/(at-.67));
    const tip=lerp(hand,aim,u);const angle=Math.atan2(aim[1]-hand[1],aim[0]-hand[0]);
    if(t<at)effects.push(()=>{
     const a=step(.24,.68);
     light(c,tip,64,'#008cf9',a);
     local(c,tip,()=>{
      for(let j=0;j<13;j++){
       const z=rand(j+1),len=110*z*u;
       poly(c,[[0,0],[-len,4+z*13],[-len*.44,2]],j%2?'#7decff':'#e6ffff');
       crystal(c,[-len,Math.sin(j*78+t*15)*15],11*(1-z),6,-.29*j);
      }
      crystal(c,[0,0],68*a,27*a,0);
     },angle,a);
    });
    impact(aim,dt,true,1.15);label='Осколок летит в героя · секира остаётся в руке';
   }
   pose.fire=Math.max(pose.fire,warning?.84:.2);
  }else{
   for(let j=0;j<m.runs.length;j++){
    const r=m.runs[j],u=t-r.start,dt=t-r.impact;
    if(u<0)continue;
    const base=cell(r.boss),dest=cell(r.halt),old=cell(r.hero),victim=r.evade?cell(r.evade):old;
    const tiles=r.track.map(cell),end=cell(r.tip);
    const wave=r.result==='wave',shatter=r.result==='rock',blocked=r.result==='block',hit=r.result==='hit'||blocked||wave;
    const now=j===m.runs.length-1||t<m.runs[j+1].start;
    const face=Math.sign(old[0]-base[0])||(m.runs.length===2?1:-1);
    const path=[base,...tiles.slice(0,r.result==='empty'?tiles.length:hit||r.result==='stop'?tiles.length-2:tiles.length-1)];
    const wind=smooth((u-.28)/.76)*(1-smooth((u-1.44)/.28)),go=clamp((u-1.44)/.61),run=Math.sin(pi*go)**.5;
    const sc=go**1.45;
    const speed=out((u-1.41)/.23)*(1-smooth((dt+.04)/.28));
    if(now){
     active=r;warning=dt<0;pose.face=face;b=wave?base:pathAt(path,sc);h=old;
     if(r.evade)dodge(r.start+.92,r.start+1.36,old,victim);
     pose.run=wave?0:run;pose.stride=go*2.35;
     pose.fire=.42+.56*wind;
     pose.lean=-wind*.16-speed*.39+.23*Math.sin(pi*clamp(dt/.47));
     pose.nod=-wind*.12;
     if(wave)pose.cast=smooth((u-1.13)/.37)*(1-smooth(dt/.3));
     hero.ready=wind;
     hero.block=blocked?smooth((u-.87)/.31)*(1-smooth((dt-.15)/.47)):0;
     if(!wave){
      const offset=14*wind-(hit?18:shatter?13:0)*speed+(hit||shatter?9:0)*Math.sin(pi*clamp(dt/.25));
      b=add(b,-face*offset,-Math.abs(Math.sin(go*pi*4))*6*run);
     }
     const ordinal=m.runs.length>1?(j===0?'Первый таран':'Второй таран'):'Таран';
     label=wave?'«Пригвоздить» · Ярл остаётся на месте':u<.91?ordinal+' · ход героя':u<1.45?(r.evade?'Шаг в сторону · метка остаётся':blocked?'Герой выставляет щит':'Герой остаётся на пути'):dt<0?ordinal+' · разгон':
     ({hit:'Удар · Ярл остановился перед героем',block:'Удар заблокирован · глыба цела',empty:'Промах · Ярл доходит до конца полосы',stop:'«Приманка» II останавливает таран',rock:m.phase===2?'Три пластины разбиты · здоровье сохранено':'Разбитая глыба отнимает 20 здоровья'})[r.result];
     if(warning){
      ground.push(()=>target(c,tiles,u-.06,m.damage,base));
      damageMarker=add(old,0,39);
      if(rocks.some(p=>same(p,r.tip)))ground.push(()=>ring(c,end,50+Math.sin(10*t)*3,.88));
     }
     if(r.result==='stop'&&u>1.13)ground.push(()=>local(c,old,()=>{c.scale(1,.75);c.drawImage(i.shield,-40,-49,80,80)},-.3));
     if(wave){
      ground.push(()=>{hex(c,base,.9,'#4e074699','#ffe287',3);for(let n=-1;n<=1;n+=2)local(c,add(base,34*n,-5),()=>{poly(c,[[-5,0],[-4,-27],[4,-27],[5,0]],'#646988','#131521',2);poly(c,[[-8,-24],[-6,-32],[8,-35],[8,-22]],'#f6be4c','#281836',2)},n*.42)});
      if(go>0)for(let q=0;q<19;q++){
       const f=q/18,v=pathAt([base,...tiles],f);
       const age=u-1.44-f*.85;
       if(age<0||age>.48)continue;
       effects.push(()=>local(c,v,()=>{
        const z=out(age/.13)*(1-smooth((age-.19)/.29));
        light(c,[0,-12],48,'#45cbff',z*.86);
        crystal(c,[0,-27*z],69*z,32*z,-pi/2+face*.41);
       }));
      }
     }else if(go>0){
      for(let z=0;z<12;z++){
       const age=u-1.44-.048*z;
       if(age<0||age>.55)continue;
       const p=pathAt(path,(z/12)**1.45);
       ground.push(()=>mist(c,p,age,true,.65));
       if(z%2===0)ground.push(()=>crystal(c,add(p,0,-7),23*(1-age/.56),13,-1.7));
      }
      before.push(()=>local(c,b,()=>{
       c.scale(face,1);
       for(let v=0;v<10;v++){const y=-18-v*10;
        poly(c,[[6,y-3],[-(62+rand(v)*129)*run,y+7],[10,y+3]],v%2?'#6fdcff':'#f3ffff');
       }
       light(c,[22,-62],70,'#0fa6ff',.35);
      },0,run));
     }
     if(hit)impact(add(old,-face*23,-54),dt,true,blocked?1.25:1,blocked);
    }
    if(dt>=0){
     if(shatter){
      hideRocks.push(r.tip);
      const n=armor;armor=Math.max(0,armor-3);if(!n)hp=Math.max(0,hp-20);
      shake=Math.max(shake,12*(1-clamp(dt/.32))**2);
      effects.push(()=>{
       burst(c,add(end,0,-14),dt,true,1.38,true);
       mist(c,end,dt,true,1.4);
       if(n>0)burst(c,add(dest,0,-79),dt,true,.85,true);
       pop(c,add(end,0,-49),dt,n?'−3 пластины':'−20',n?'#91f7ff':'#ffe19a',n?19:31);
      });
      ground.push(()=>ring(c,end,23+out(dt/.51)*105,1-dt/.51,true));
      if(!hp){
       dead=out(dt/.58);label='Обе глыбы разбиты · Ярл повержен';
       effects.push(()=>{burst(c,add(dest,0,-116),dt,true,1.34,true);mist(c,dest,dt,true,1.3)});
      }
     }else if(now&&r.result==='stop')impact(old,dt,false,.95);
    }
   }
   pose.plates=armor;
  }
  return {b,h,pose,hero,ground,before,effects,damageMarker,active,armor,hp,shake,dead,warning,hideRocks,label};
 }
 window.sampleBoss=sample;
 window.rockCells=rocks;
})();
