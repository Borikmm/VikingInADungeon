'use strict';
// Reference playback from exported PNGs and motion.json only. No player globals required.
window.FireKitArena=(manifest,motion,images)=>{
 const byId=Object.fromEntries(manifest.entries.map(e=>[e.id,e]));
 const {sin,cos,PI}=Math;
 const clamp=x=>Math.min(1,Math.max(0,x));
 const smooth=x=>{x=clamp(x);return x*x*(3-2*x)};
 function assemble(){
   const canvas=document.createElement('canvas');
   [canvas.width,canvas.height]=byId.Board.atlas;
   const c=canvas.getContext('2d');
   for(const tile of manifest.grid)c.drawImage(images[tile.id],...tile.offsetPx);
   return canvas;
 }
 function paint(c,frame,board=images.Board){
   const [t,,heat,fall,snap,throneTime]=frame;
   const {drops,embers,flames,links,chips,flash,shards}=motion.emitters;
   // Position, angle, opacity and width/height of a frame including transparent padding.
   function draw(id,x,y,angle=0,alpha=1,w,h,frameIndex=0){
     if(alpha<=0)return;
     const e=byId[id],[sx,sy,sw,sh]=e.frames[frameIndex];
     w??=e.display[0];h??=e.display[1];
     c.save();c.translate(x,y);
     if(angle)c.rotate(angle);
     c.globalAlpha*=clamp(alpha);
     if(e.blend==='additive')c.globalCompositeOperation='lighter';
     c.drawImage(images[id],sx,sy,sw,sh,-w*e.pivotPx[0]/sw,-h*e.pivotPx[1]/sh,w,h);
     c.restore();
   }
   function impact(x,y,time,crash=false){
     if(time<0||time>.94)return;
     c.save();c.translate(x,y);
     if(crash)c.scale(1.31,1.31);
     if(time<.25){
       const k=1-(1-clamp(time/.31))**3,r=45+56*k;
       draw('FlashGlow',0,0,0,(1-k)*1.25,2*r,2*r);
       for(const [id,a,radius] of flash)draw(id,0,0,a,1-smooth(time/.23),radius*(.52+.65*k),20);
       const size=96*(1-time/.25);
       draw('FlashStar',0,0,0,1,size,size);
     }
     for(const [j,a,u,v] of shards){
       if(!crash&&j>=25)break;
       const q=time/(.35+u*(crash?.62:.35));if(q>=1)continue;
       const dx=cos(a)*(78+133*v)*time,dy=sin(a)*(94+163*u)*time-162*time+397*time*time;
       const r=(crash?4:2)+(crash?17:8)*v,opacity=1-smooth((q-.54)/.45);
       if(j%4===0)draw('ShardStar',dx,dy,0,opacity,r*1.72,r*1.72);
       else draw('Shard'+j%4,dx,dy,a+q*3,opacity,r*2,r*2);
     }
     c.restore();
   }
   c.save();c.imageSmoothingQuality='high';
   draw('Hall',0,0);
   for(const side of [-1,1]){
     c.save();c.translate(960,0);c.scale(side,1);
     draw('LavaBand',652,80,0,.13+.33*heat+.075*sin(t*5));
     for(const [j,x,pos,speed,rx,ry] of drops){
       draw('Drop',x,160+(pos+t*speed)%777,.11,(.16+.44*heat)*(.45+.55*sin(j+4*t)),rx*2,ry*2);
     }
     for(const [j,x,speed,offset,r,id] of embers){
       if(j>=65+65*heat)break;
       const u=(t*speed+offset)%1;
       draw(id,x+sin(3*t+j)*12,1090-971*u,.14,sin(PI*u)*(.59+.19*heat),r*2,r*2);
     }
     for(let j=0;j<6;j++){
       const d=2*(118+17*sin(j+t*4));
       draw('LavaGlow',730,169+j*160,0,(.14+.15*heat)*(1-snap),d,d);
     }
     for(const [x,y,offset,max] of flames){
       const h=max*heat*sin(PI*((t*.86+offset)%1));
       if(h>1)draw('Flame',x,y,0,1,undefined,undefined,Math.round(h)-1);
     }
     for(const [j,f,phi,delay,scatter,twist] of links){
       const z=clamp(snap*1.35-delay);
       const x=66+f*670+fall*97*(1-f)+z*(j<14?-32:38)*phi;
       const y=96-54*f+phi*(33+7*fall)+fall*7*(1-f)+z*z*(63+309*phi+scatter);
       draw(j%2?'LinkNarrow':'LinkWide',x,y,-.08+.16*cos(PI*f)+z*twist,1-smooth((z-.4)/.6));
     }
     if(snap>0)impact(374,91,snap*1.14);
     c.restore();
   }
   for(const side of [-1,1])draw(side<0?'ThroneLeft':'ThroneRight',960+side*fall*88,83+fall*12,side*fall*.68);
   if(throneTime>=0){
     impact(960,72,throneTime,true);
     for(const [j,id,delay,dx,dy] of chips){
       const u=clamp((throneTime-delay)/.74);
       draw(id,960+dx*(90+420*u),76-dy*u*(1-u)+57*u*u,4*u+j,1-smooth((u-.76)/.24));
     }
   }
   if(snap>0)draw('Dusk',0,0,0,.78*snap);
   c.drawImage(board,...manifest.boardRect);
   c.restore();
 }
 return {assemble,paint};
};
