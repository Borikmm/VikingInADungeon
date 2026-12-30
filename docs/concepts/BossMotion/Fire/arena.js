'use strict';
(() => {
 const {clamp,smooth,rand,mix,local,cell,poly,oval,light,hex,burst,star}=fx;
 let stones;
 function tiles(){
   // Pre-render the matte basalt at twice the board resolution. No attack tint is baked in.
   const canvas=document.createElement('canvas');canvas.width=2424;canvas.height=1580;
   const c=canvas.getContext('2d');c.scale(2,2);c.translate(-354,-121.5);c.lineJoin='round';
   for(let y=0;y<8;y++)for(let x=0;x<11;x++){
     const n=1+x+y*11;
     local(c,cell([x,y]),()=>{
       hex(c,[0,1],1,'#11101c','#100f17',3);
       hex(c,[0,0],.975,'#36374a');
       poly(c,[[-66,0],[-34,-43],[33,-43],[66,0],[59,0],[30,-36],[-30,-36],[-60,0]],'#82859a');
       poly(c,[[66,0],[34,43],[0,43],[12,37],[59,0]],'#4e4b59');
       poly(c,[[-34,-42],[15,-42],[5,-40],[-31,-39],[-45,-25]],'#adb0bc');
       const fill=c.createLinearGradient(-18,-35,12,43);
       fill.addColorStop(0,'#616173');fill.addColorStop(1,'#404052');
       hex(c,[0,0],.89,fill);
       c.save();c.clip();c.fillStyle='rgba(25,26,43,'+rand(n)*.21+')';c.fillRect(-65,-42,130,84);
       for(let j=0;j<288;j++){
         const k=703*n+j*3,px=rand(k)*122-61,py=rand(k+.5)*82-41;
         c.fillStyle=j%3?'#1f1b3222':'#b4cde517';c.fillRect(px,py,rand(k+5)*3+.25,rand(k+17)*1.5+.34);
       }
       for(let j=0;j<9;j++){
         const px=rand(923*n+j)*128-64,py=rand(n*123+j)*84-42;
         poly(c,[[px,py],[px+3+13*rand(n+j),py-4],[px-1,py+3]],j%3?'#d1daff0b':'#13121b20');
       }
       c.restore();
     });
   }
   return canvas;
 }
 function chains(c,side,fall,snap,t){
   local(c,[960,0],()=>{
     c.scale(side,1);
     for(let j=0;j<=31;j++){
       const f=j/31,x=66+f*670+fall*97*(1-f);
       const y=96-54*f+Math.sin(f*Math.PI)*(33+7*fall)+fall*7*(1-f);
       const z=clamp(snap*1.35-.08*rand(j));
       const dy=z*z*(63+309*Math.sin(f*Math.PI)+rand(j)*32),dx=z*(j<14?-32:38)*Math.sin(f*Math.PI);
       local(c,[x+dx,y+dy],()=>{
         const h=j%2?4:9;
         for(const [w,color,off] of [[11,'#100d17',0],[6,'#774431',0],[3,'#ecad52',-2],[1,'#fff2b0',-3]]){
           c.beginPath();c.roundRect(-16,-h+off,32,h*2,h);c.lineWidth=w;c.strokeStyle=color;c.stroke();
         }
       },-.08+.16*Math.cos(Math.PI*f)+z*(rand(j*53)-.5)*16,1-smooth((z-.4)/.6));
     }
     if(snap>0)burst(c,[374,91],snap*1.14,false,1);
   });
 }
 function throne(c,i,fall,time){
   for(const side of [-1,1]){
     local(c,[960+side*fall*88,83+fall*12],()=>{
       c.beginPath();c.rect(side<0?-161:0,-100,161,190);c.clip();
       c.drawImage(i.Throne,-148,-75,296,145);
     },side*fall*.68);
   }
   if(time>=0){
     burst(c,[960,72],time,false,1.31,true);
     for(let j=0;j<28;j++){
       const u=clamp((time-rand(j)*.12)/.74);
       const x=960+(rand(j*43)-.5)*(90+420*u),y=76-265*u*(1-u)*rand(j+1)+57*u*u;
       local(c,[x,y],()=>poly(c,[[-15,-4],[-3,-14],[16,8],[-9,7]],j%4?'#494456':'#ad6827','#16101a',3),4*u+j,1-smooth((u-.76)/.24));
     }
   }
 }
 function environment(c,i,t,state){
   const {heat,fall,snap,throneTime}=state;
   c.drawImage(i.Hall,0,0,1920,1080);
   for(const side of [-1,1]){
     local(c,[960,0],()=>{
       c.scale(side,1);
       const lava=c.createLinearGradient(652,0,817,0);
       lava.addColorStop(0,'#ff630000');lava.addColorStop(.53,'#ff5d00aa');lava.addColorStop(1,'#ffe82200');
       c.save();c.globalCompositeOperation='lighter';c.globalAlpha=.13+.33*heat+.075*Math.sin(t*5);
       c.fillStyle=lava;c.fillRect(652,80,170,998);c.restore();
       for(let j=0;j<82;j++){
         const x=686+rand(17+j)*76,y=160+(rand(j*6)*775+t*(60+80*rand(14+j)))%777;
         const p=.45+.55*Math.sin(j+t*4);
         local(c,[x,y],()=>oval(c,0,0,1+rand(3*j)*3,2+rand(j)*13,'#fff07b'),.11,(.16+.44*heat)*p);
       }
       for(let j=0;j<65+65*heat;j++){
         const k=rand(6*j+3.1), u=(t*(.13+.28*k)+rand(j*13))%1;
         const x=657+rand(j)*198+Math.sin(t*3+j)*12,y=1090-971*u;
         const p=Math.sin(Math.PI*u);
         local(c,[x,y],()=>{star(c,[0,0],1.6+6*k,j%3?'#ffcd54':'#fff7dd')},.14,p*(.59+.19*heat));
       }
       for(let j=0;j<6;j++)light(c,[730,169+j*160],118+17*Math.sin(j+t*4),'#ff5900',(.14+.15*heat)*(1-snap));
       for(let j=0;j<10;j++){
         const u=(t*.86+rand(8+j)*3)%1;
         const h=(33+rand(j)*66)*heat*Math.sin(Math.PI*u);
         const x=682+12*rand(39*j),y=266+j*67;
         if(h>1){
           poly(c,[[x+14,y],[x,y-9],[x-8,y-28],[x-18,y-h],[x+5,y-h*.51],[x+19,y-h*.83],[x+28,y-20]],'#ff7906ce');
           poly(c,[[x+16,y-3],[x+7,y-14],[x+4,y-h*.6],[x+20,y-25]],'#ffe970');
         }
       }
     });
     chains(c,side,fall,snap,t);
   }
   throne(c,i,fall,throneTime);
   if(snap>0){c.fillStyle='rgba(10,12,32,'+(.78*snap)+')';c.fillRect(0,0,1920,1080)}
   c.drawImage(stones??=tiles(),354,121.5,1212,790);
 }
 window.FireArena=environment;
})();
