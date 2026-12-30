'use strict';
window.fireScene={arena:'Сердце Рагнарёка',art:{
 Hall:'Art/Hall.png',Throne:'Art/Throne.png',lord:'Art/lord.png',hero:'../Art/hero.png',heroAxe:'../Art/heroAxe.png',thrower:'../Art/thrower.png'
}};
(() => {
 const {clamp,out,smooth,rand,mix,add,lerp,cell,poly,oval,light,local,star,hex,burst,ring,mist,pi,slash,pop,txt}=fx;
 const {includes,unique}=HexFire;
 function sample(m,t){
   const ramp=(a,b)=>smooth((t-a)/(b-a)),pulse=(a,b,d,e)=>ramp(a,b)*(1-ramp(d,e));
   const dt=t-(m.change?.at??100),split=m.split?dt:100;
   const pair=m.pair&&split>=0,spawn=smooth((split-.29)/.74);
   const death=role=>t-(m.deaths?.find(v=>v.role===role||v.role==='both')?.at??100);
   const axeGone=death('axe')>=0,crownGone=death('crown')>=0;
   const snap=m.final?smooth((death('axe')-.43)/1.44):0;
   let h=cell(m.hero),b=cell(m.boss),hp=dt<0?m.hp:m.change.after;
   let ashes=m.ash||[],air=0,shake=0,pose={t,face:-1},hero={t,ready:.33,run:0,stride:0,hit:0,block:0};
   for(const e of m.steps){
     if(t<e.at)continue;
     const u=ramp(e.at,e.at+.36);
     h=lerp(cell(e.from),cell(e.to),u);hero.run=Math.sin(pi*u);hero.stride=u;
   }
   for(const a of m.attacks){
     const u=t-a.start,d=t-a.at;
     if(u<0)continue;
     if(a.kind==='cut'){
       if(d>=0)ashes=unique([...ashes,...a.stripe]);
       if(d<.58){
         pose.wind=pulse(a.start,a.start+.44,a.at-.29,a.at);
         pose.axis=a.axis*pi/3;
         pose.swing=pulse(a.at-.29,a.at,a.at+.073,a.at+.44);
       }
     }
     if(a.target){
       if(d>=0)ashes=[];
       if(a.kind==='jump'){
         const k=clamp(1+d/.6);
         b=lerp(cell(a.src),cell(a.dest),k);
         air=4*k*(1-k);
         pose.air=air;
         pose.crouch=pulse(a.start+.08,a.start+.62,a.at-.64,a.at-.5)+pulse(a.at-.065,a.at+.05,a.at+.09,a.at+.39)*.84;
       }else{
         pose.wind=pulse(a.start,a.start+.46,a.at-.88,a.at-.63);
         pose.swing=pulse(a.at-.88,a.at-.64,a.at-.54,a.at-.05);
       }
       if(a.trap&&d>=0){hp-=25;pose.hit=1-smooth(d/.45)}
     }
     if(a.rays){
       const w=a.rotation*pi/3;
       pose.turn=w-(a.rotation>0&&m.attacks.some(v=>v.rays&&v.at===a.start)?pi/3*(1-smooth(u/.31)):0);
       pose.cast=Math.max(pose.cast||0,pulse(a.start-.01,a.start+.36,a.at+.1,a.at+.56));
     }
     if(d>=0){
       if(a.echo)ashes=[];
       shake=Math.max(shake,(a.trap?13:a.target?9:5)*(1-clamp(d/.29))**2);
     }
   }
   if((m.split&&dt>=0)||axeGone)ashes=[];
   for(const e of m.damage){
     if(!e.value)hero.block=pulse(e.at-.98,e.at-.65,e.at+.15,e.at+.56);
     hero.hit=Math.max(hero.hit,pulse(e.at-.025,e.at+.044,e.at+.085,e.at+.44));
   }
   const phase=hp>240?1:hp>120?2:3;
   const heat=m.transition&&m.hp===241?smooth(dt/1.1):phase===1?0:phase===2?1:1.55;
   const throneTime=m.transition&&m.hp===121?dt:phase===3?10:-10;
   if(m.change||m.deaths){
     const d=m.change?dt:t-m.deaths[0].at;
     pose.hit=d<0?0:1-smooth(d/.44);
     hero.ready=pulse(t-d-.55,t-d-.24,t-d,t-d+.33);
     hero.chop=-.82*smooth((d+.59)/.32)+1.82*smooth((d+.27)/.32)-smooth((d-.08)/.37);
     shake=Math.max(shake,d<0?0:11*(1-clamp(d/.42))**2);
   }
   if(m.pair&&pair)hp=(axeGone?0:m.pair[0])+(crownGone?0:m.pair[1]);
   pose.face=Math.sign(h[0]-b[0])||-1;
   pose.phase=phase;
   return {b,h,hero,pose,hp,phase,ashes,air,shake,heat,throneTime,fall:smooth(throneTime/.81),snap,split,spawn,pair,
     dt,death,axeGone,crownGone,label:m.labels.filter(l=>l.at<=t).at(-1).text};
 }
 function camera(m,t,full){
   if(full)return {x:960,y:540,z:1};
   let amount=1;
   if(m.intro)amount=smooth((t-.36)/1.51);
   if(m.transition)amount=1-smooth((t-.82)/.61);
   if(m.final)amount=1-smooth((t-1.11)/1.05);
   if(m.showRays)amount=1-smooth((t-m.attacks.find(a=>a.rays).start+.55)/.79);
   const leap=m.attacks.some(a=>a.kind==='jump');
   return {x:mix(960,m.focus[0],amount),y:mix(540,leap?426:m.focus[1],amount),z:mix(1,leap?1.69:m.zoom,amount)};
 }
 function shade(c,p,r){
   local(c,p,()=>{c.scale(1,.38);const g=c.createRadialGradient(0,0,0,0,0,r);
     g.addColorStop(0,'#080612dd');g.addColorStop(1,'#0e061600');oval(c,0,0,r,r,g);
   });
 }
 function actors(c,i,m,t,s){
   const {b,h,pose,hero,air,pair,spawn,dt,death}=s,dir=pose.face;
   const aligned=smooth(1-Math.abs(b[0]-h[0])/100)*smooth((159-Math.abs(b[1]-h[1]))/55);
   const bp=add(b,34*aligned+(pair?31*spawn:0),16-135*air-(pair?9*spawn:0));
   const hp=add(h,-34*aligned+dir*hero.hit*10-dir*(hero.chop||0)*13,16);
   const twin=pair?lerp(bp,add(cell(m.twin),-13,30),spawn):null;
   const face=Math.sign(b[0]-h[0])||1;
   if(!s.axeGone)shade(c,add(b,0,8),77-24*air);
   if(twin&&!s.crownGone)shade(c,add(twin,0,-12),64*spawn+.1);
   shade(c,add(h,0,12),64);
   const order=[];
   function queue(p,where,draw){order.push({p,where,draw})}
   queue(hp,hp[1],()=>{
     c.scale(face*.91,.91);
     if(m.pinned)paintThrower(c,i,hero);
     else drawHero(c,i,hero);
   });
   const fade=d=>smooth(d/.57);
   queue(bp,b[1]+18+air*330,()=>{
     paintLord(c,i,{...pose,kind:pair&&spawn>.35?'axe':'lord',dead:fade(death('axe')),loose:pair&&s.split<1.17});
   });
   if(pair&&spawn>0)queue(twin,twin[1],()=>{
     c.globalAlpha*=smooth(spawn*1.7);
     paintLord(c,i,{...pose,wind:0,swing:0,kind:'crown',dead:fade(death('crown'))});
   });
   for(const o of order.sort((a,b)=>a.where-b.where))local(c,o.p,o.draw);
   if(m.split&&dt>=0&&dt<1.17){
     const f=clamp(dt/.4),r=smooth((dt-.84)/.33);
     const hand=add(bp,-48,-70);
     const axe=add(hand,(-12*f+16*Math.sin(pi*f))*(1-r),(65*f*f)*(1-r));
     local(c,axe,()=>paintFireAxe(c,i),-1.03*f*(1-r));
     burst(c,add(b,-55,0),dt-.4,false,.64);
     burst(c,add(b,0,-131),dt-.18,false,1.14,true);
     if(twin)light(c,add(twin,0,-82),132,'#fdb71c',Math.sin(pi*spawn)*.9);
   }
   if(m.transition&&dt>=0&&dt<1.12){
     const side=m.hp===241?-1:1,u=clamp(dt/.89);
     local(c,add(bp,side*(28+153*u),-130-287*u*(1-u)+140*u*u),()=>paintFireHorn(c,i,side),side*5*u,1-smooth((u-.62)/.38));
     burst(c,add(bp,side*27,-130),dt,false,.9,true);
   }
   if(m.change||m.deaths){
     const d=m.change?dt:t-m.deaths[0].at,dest=m.deaths?.[0]?.role==='crown'?twin:bp;
     const p=lerp(hp,dest,.46);
     if(d>-.3&&d<.26){
       const u=clamp((d+.3)/.42);
       slash(c,add(p,0,-70),m.final?119:84,-2.61+u*4.49,2.44,15,false,Math.sin(pi*u));
     }
     if(m.change){
       burst(c,add(bp,-21,-73),d,false,.96);
       pop(c,add(bp,58,-91),d,'−'+(m.hp-m.change.after),'#ffdf67',27);
     }
     for(const [which,p] of [['axe',bp],['crown',twin]]){
       if(p&&death(which)>=0){
         const u=death(which);
         burst(c,add(p,0,-80),u,false,1.54,true);mist(c,p,u,false,1.5);
         ring(c,p,20+out(u/.6)*95,1-u/.6);
       }
     }
   }
   for(const a of m.attacks){
     const d=t-a.at;
     if(a.stripe&&d>-.32&&d<.13){
       const u=clamp((d+.32)/.45);
       local(c,add(bp,0,-84),()=>{
         c.scale(-dir,1);slash(c,[0,0],124,-.56-3.78*u,2.38,23,false,Math.sin(pi*u));
       });
     }
   }
   for(const e of m.damage)burst(c,add(cell(e.p),16,-52),t-e.at,false,.97);
 }
 function pane(c,x,y,w,h,body,stroke,r=13){
   c.beginPath();c.roundRect(x,y,w,h,r);c.fillStyle=body;c.fill();if(stroke){c.lineWidth=2.7;c.strokeStyle=stroke;c.stroke()}
 }
 function hud(c,i,m,t,s){
   const ink='#110e1b',gold='#ffd07b',cream='#fff4dc';
   function bar(x,y,hp,max,name,type){
     const colour=hp?(type==='crown'?'#ffeb98':gold):'#94858b';
     local(c,[x,y],()=>{
       pane(c,0,0,458,90,'#21151af7',colour);
       pane(c,10,9,72,72,ink,colour,9);
       c.save();c.beginPath();c.rect(11,10,70,70);c.clip();
       if(type==='lord')c.drawImage(i.lord,318,114,381,372,11,10,70,70);
       if(type==='axe')local(c,[57,63],()=>{c.scale(.67,.67);paintFireAxe(c,i)},.13);
       if(type==='crown'){
         poly(c,[[19,29],[34,41],[46,19],[58,41],[73,29],[65,61],[27,61]],'#ffc140','#7c3722',3);
         poly(c,[[46,36],[53,48],[46,57],[39,48]],'#eb3e19',cream,2);
       }
       c.restore();
       txt(c,name,96,26,29,hp?cream:colour,ink,3,'left');
       pane(c,97,48,344,30,ink,colour,6);
       if(hp>0){
         const g=c.createLinearGradient(0,51,0,75);
         g.addColorStop(0,type==='crown'?'#ffed7f':'#ffb041');g.addColorStop(.4,type==='crown'?'#ffb334':'#ef4927');g.addColorStop(1,'#821629');
         pane(c,100,51,338*hp/max,24,g,null,4);
       }
       txt(c,hp+' / '+max,268,63,22,cream,ink,3);
     },0,hp?1:.71);
   }
   if(s.pair){
     bar(27,22,s.axeGone?0:m.pair[0],30,'Секира','axe');
     bar(495,22,s.crownGone?0:m.pair[1],30,'Корона','crown');
   }else bar(27,22,s.hp,360,'Владыка пламени','lord');
   pane(c,1508,22,385,90,'#21151af7',gold);
   txt(c,'ЭТАЖ  100',1700,48,22,gold);
   txt(c,s.pair?'III · Раскол души':['','I · Пробуждение','II · Огненная корона','III · Рагнарёк'][s.phase],1700,84,29,cream);
   const title=m.title,label=s.label;
   c.font='900 29px Nunito';
   const w=Math.max(684,c.measureText(label).width+114);
   pane(c,960-w/2,923,w,135,'#170f19f7',gold,16);
   for(const sign of [-1,1])star(c,[960+sign*(w/2-29),987],12,gold);
   txt(c,title,960,963,41,gold,ink,4);txt(c,label,960,1017,29,cream,ink,2);
 }
 function draw(c,i,m,t,opts={}){
   const s=sample(m,t),cam=camera(m,t,opts.full),shake=opts.still?0:s.shake;
   c.save();c.scale(c.canvas.width/1920,c.canvas.height/1080);
   c.lineJoin='round';c.lineCap='round';c.imageSmoothingQuality='high';
   c.fillStyle='#120e17';c.fillRect(0,0,1920,1080);
   c.save();c.translate(960+Math.sin(t*129)*shake,540+Math.cos(t*107)*shake);
   c.scale(cam.z,cam.z);c.translate(-cam.x,-cam.y);
   FireArena(c,i,t,s);
   const over=FireSignals(c,m,t,s);
   actors(c,i,m,t,s);
   for(const f of over)f();
   for(const e of m.damage){
     const stagger=s.ashes.length===0&&m.attacks.some(a=>a.trap&&a.at===e.at);
     pop(c,add(cell(e.p),stagger?-75:-37,stagger?-70:-95),t-e.at,e.value?'−'+e.value:'Блок',e.value?'#fff08b':'#9dfff9',e.value?30:24);
   }
   c.restore();
   if(opts.hud!==false)hud(c,i,m,t,s);
   c.restore();
   return s;
 }
 window.Battle={sample,camera,draw};
})();
