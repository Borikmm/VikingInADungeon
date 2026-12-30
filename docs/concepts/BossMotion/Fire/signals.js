'use strict';
(() => {
 const {clamp,out,smooth,rand,mix,add,lerp,cell,poly,oval,light,local,star,hex,burst,ring,mist,pi}=fx;
 const {includes,unique}=HexFire;
 function crack(c,p,t){
   local(c,p,()=>{
     const flicker=.45+.21*Math.sin(t*7+p[0]);
     for(const pts of [[[-53,8],[-29,3],[-15,9],[7,-7],[28,-2],[46,-17]],[[-15,9],[-6,18],[-13,29]],[[7,-7],[2,-16],[11,-30]]]){
       poly(c,pts,null,'#201220',7);poly(c,pts,null,'#f16919',3.3);poly(c,pts,null,'#ffde6e',1.45);
     }
     for(let j=0;j<9;j++){
       const u=(rand(j)+t*.65)%1;
       oval(c,rand(j+1)*79-40,13-u*36,1.9,1.4,'#ffc844');
     }
     light(c,[0,3],32,'#ec5816',flicker);
   });
 }
 function warning(c,p,t,occupied){
   const f=.5+.5*Math.sin(8*t);
   hex(c,p,.945,'#a41623c9','#200e1d',6);
   hex(c,p,.92,'transparent','#ff4a38',5);
   hex(c,p,.818+f*.036,'transparent','#ffb467',1.65);
   local(c,add(p,0,occupied?24:0),()=>{
     const w=occupied?9:15;
     for(const [color,width] of [['#540e16',8],['#fff2c4',4.4]]){
       for(const s of [-1,1])poly(c,[[-w,s*w],[w,-s*w]],null,color,width);
     }
   });
 }
 function aim(c,p,t){
   const radius=54-19*clamp(t/.77)+3*Math.sin(t*9);
   oval(c,...p,radius,.77*radius,null,'#ffcf4c',3);
   for(let j=0;j<4;j++)local(c,p,()=>{
     const d=radius*(j%2?.77:1);
     poly(c,[[0,d-8],[0,d+8]],null,'#fff3ba',3.4);
   },j*pi/2);
   local(c,add(p,-43,15),()=>{
     oval(c,0,0,15,15,'#471223','#ffe9ad',2.4);
     poly(c,[[-8,4],[-7,-1],[-3,-7],[2,-7],[7,2]],null,'#fff2be',2.4);
     poly(c,[[1,4],[9,9],[10,-1]],'#ffdb67');
   });
 }
 function flame(c,p,age,size,seed){
   if(age<0||age>.62)return;
   const amp=out(age/.105)*(1-smooth((age-.13)/.45));
   if(!amp)return;
   local(c,p,()=>{
     c.scale(size,size);
     for(let j=0;j<7;j++){
       const r=rand(seed*19+j),h=(38+r*75)*amp,x=(j-3)*10;
       local(c,[x,10-8*rand(j)],()=>{
         const bend=5+9*Math.sin(age*17+j);
         poly(c,[[-15,3],[-14,-h*.35],[bend,-h],[10,-.58*h],[16,0],[4,7]],j%2?'#ff5009':'#ff9220');
         poly(c,[[-9,0],[bend*.55,-h*.74],[8,2]],'#ffed72');
         poly(c,[[-6,0],[4,-h*.43],[5,0]],'#fffbe5');
       });
     }
     light(c,[0,-27],69,'#ff6111',.58);
   },0,amp);
 }
 function spray(c,p,dt){
   const k=clamp(dt/.75);
   for(let j=0;j<22;j++){
     const v=rand(7*j+2),a=j*2.39,x=Math.cos(a)*k*(75+85*v),y=Math.sin(a)*k*82-390*k*(1-k)*v+56*k*k;
     local(c,add(p,x,y),()=>{
       c.scale(.41+v,.41+v);
       poly(c,[[-11,-2],[-1,-13],[9,-4],[7,6],[-3,7]],'#3c3345','#140e18',2.1);
       poly(c,[[-11,-2],[-1,-13],[9,-4],[-3,-6]],'#ffb040');
     },j+9*k,1-smooth((k-.44)/.56));
   }
 }
 function layers(c,m,t,s){
   const over=[],{h,phase}=s;
   const ashes=s.ashes;
   for(const p of ashes)crack(c,cell(p),t);
   for(const a of m.attacks){
     const dt=t-a.at,age=t-a.start;
     if(age<0||dt>1)continue;
     const origin=cell(a.src),zone=unique([...(a.stripe||[]),...(!s.axeGone?a.echo||[]:[]),...(a.rays||[]).flat(),...(a.target?[a.target]:[])]);
     if(dt<0){
       for(const v of zone){
         const p=cell(v);
         local(c,p,()=>warning(c,[0,0],age,Math.hypot(p[0]-h[0],p[1]-h[1])<42),0,.38+.62*smooth(age/.15));
       }
       if(a.target)aim(c,cell(a.target),age);
     }
     if(a.rays){
       for(const branch of a.rays){
         if(!branch.length)continue;
         const tip=cell(branch.at(-1)),start=lerp(origin,cell(branch[0]),.41);
         if(dt<0){
           for(let j=0;j<branch.length;j++){
             const p=cell(branch[j]),q=j?cell(branch[j-1]):origin;
             local(c,lerp(q,p,.58+Math.sin(age*7+.1*j)*.07),()=>{
               poly(c,[[-8,-10],[3,0],[-8,10]],null,'#68131a',7);
               poly(c,[[-8,-10],[3,0],[-8,10]],null,'#ffdf78',3);
             },Math.atan2(p[1]-q[1],p[0]-q[0]));
           }
         }else if(dt<.38){
           const f=1-smooth(dt/.38);
           for(const [w,color] of [[48,'#ff410b8c'],[29,'#ff7007'],[15,'#ffdb3b'],[7,'#fffde0']])poly(c,[start,tip],null,color,.01+w*f);
         }
       }
     }
     if(a.kind==='wave'&&dt>-.65){
       const end=cell(a.target);
       for(let j=0;j<21;j++)flame(c,lerp(origin,end,j/20),dt+.62-j*.031,.65,j);
     }
     if(dt<0)continue;
     for(const [j,v] of zone.entries()){
       const p=cell(v),onRay=a.rays&&includes(a.rays.flat(),v);
       ring(c,p,11+out(dt/.31)*48,1-dt/.28);
       if(onRay)light(c,p,66,'#ff6900',.85*(1-smooth(dt/.45)));
       flame(c,p,dt,onRay?.58:a.stripe?.82:1.04,j);
       burst(c,add(p,0,-13),dt,false,onRay?.45:.76);
     }
     if(a.kind==='jump'){
       const p=cell(a.dest);
       ring(c,p,29+out(dt/.53)*136,1-dt/.48);
       mist(c,p,dt,false,1.26);
       if(a.trap){
         local(c,p,()=>{hex(c,[0,0],.83,'#251422');crack(c,[0,0],t)},0,1-smooth(dt/.48));
         over.push(()=>{spray(c,p,dt);burst(c,p,dt,false,1.26,true);fx.pop(c,add(p,37,-135),dt,'−25','#ffdc5b',35)});
       }
     }
   }
   if(m.pinned){
     const p=cell(m.boss);
     hex(c,p,.89,'#482156a6','#f8c166',3);
     for(const sign of [-1,1])local(c,add(p,sign*46,7),()=>{
       poly(c,[[-4,3],[-4,-30],[4,-30],[4,3]],'#a8b8da','#171323',2);
       poly(c,[[-9,-26],[-9,-36],[9,-36],[9,-26]],'#fbc35e','#251623',3);
     },.4*sign);
   }
   hex(c,h,.92,'transparent','#99f9e3',3);
   for(const e of m.steps)mist(c,cell(e.from),t-e.at,false,.54);
   return over;
 }
 window.FireSignals=layers;
})();
