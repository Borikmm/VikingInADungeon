'use strict';
// Reference compositor using only the exported layers. No source artwork or original scene scripts.
window.FireKit=(kit,images)=>{
 const {actors,arena,motion,effects,hud,timeline,poses,tracks}=kit;
 const hall=FireKitArena(arena,motion,images.arena),board=hall.assemble();
 const keyed=group=>Object.fromEntries(group.entries.map(e=>[e.id,e]));
 const fx=keyed(effects),ui=keyed(hud);
 const {PI,sin,cos,min,max}=Math;
 const clamp=x=>max(0,min(1,x)),smooth=x=>(x=clamp(x),x*x*(3-2*x)),out=x=>1-(1-clamp(x))**3;
 const add=([x,y],[u,v])=>[x+u,y+v],mix=([x,y],[u,v],k)=>[x+(u-x)*k,y+(v-y)*k];
 const rand=n=>{const x=sin(n*129.321+31.7)*28143.77;return x-Math.floor(x)};
 const order={ash:0,warning:1,beam:2,ground:3,over:4,front:5};
 const pass=e=>e.z===0?0:e.z>=4?100+e.z:(e.attack??20)*4+e.z;
 const events=effects.shots.map(shot=>shot.events.filter(e=>!e.alternativeTo).map(e=>({...e,
   z:order[e.layer||fx[e.id].layer]})).sort((a,b)=>pass(a)-pass(b)));
 function txt(c,value,x,y,sz,colour,outline=3,align='center'){
   c.font='900 '+sz+'px Nunito, sans-serif';c.textAlign=align;c.textBaseline='middle';
   c.strokeStyle='#110e1b';c.lineWidth=outline;c.strokeText(value,x,y);
   c.fillStyle=colour;c.fillText(value,x,y);
 }
 function status(c,s){
   function sprite(id,x,y,ratio=1){
     const d=ui[id],pad=d.pad/d.pixelsPerUnit;
     const [a,b,w,h]=d.rect;
     c.save();
     if(ratio<1){c.beginPath();c.rect(x+a-pad,y+b-pad,w*ratio+pad,h+2*pad);c.clip()}
     c.drawImage(images.hud[id],x+a-pad,y+b-pad,w+2*pad,h+2*pad);
     c.restore();
   }
   const dual=s.bars.length===2;
   s.bars.forEach((value,k)=>{
     const type=dual?k?'Crown':'Axe':'Lord',maxHp=dual?30:360;
     const colour=value?k?'Amber':'Gold':'Spent',[x,y]=k?hud.slots.crown:hud.slots.lord;
     c.save();if(!value)c.globalAlpha=hud.inactiveAlpha;
     sprite(colour+'Base',x,y);sprite(colour+'Socket',x,y);sprite('Icon'+type,x,y);
     sprite(colour+'Track',x,y);if(value)sprite(colour+'Fill',x,y,value/maxHp);
     txt(c,dual?(k?'Корона':'Секира'):'Владыка пламени',x+96,y+26,29,value?'#fff4dc':'#94858b',3,'left');
     txt(c,value+' / '+maxHp,x+268,y+63,22,'#fff4dc');
     c.restore();
   });
   sprite('Phase',...hud.slots.reference);
   txt(c,'ЭТАЖ  100',1700,48,22,'#ffd07b');
   txt(c,dual?'III · Раскол души':['','I · Пробуждение','II · Огненная корона','III · Рагнарёк'][s.phase],1700,84,29,'#fff4dc');
 }
 function draw(c,k,n,show){
   const track=tracks[k],s=Object.fromEntries(timeline.fields.map((key,j)=>[key,track.samples[n][j]]));
   const t=n/timeline.fps;
   const point=value=>typeof value==='string'?s[value]:timeline.cellMap[11*value[1]+value[0]];
   const cam=show.close?s.view:[960,540,1];
   c.save();c.scale(c.canvas.width/1920,c.canvas.height/1080);
   c.lineJoin='round';c.lineCap='round';c.imageSmoothingQuality='high';
   c.fillStyle='#161a24';c.fillRect(0,0,1920,1080);
   c.save();c.translate(960,540);c.scale(cam[2],cam[2]);c.translate(-cam[0],-cam[1]);
   if(show.arena)hall.paint(c,motion.clips[k].frames[n],board);
   function paint(e){
     const {id}=e,d=fx[id],age=t-e.at;
     const f=d.duration?d.frames.find(frame=>Math.abs(frame[4]-age)<=d.sampleInterval*.5002):d.frames[0];
     if(!f)return;
     const [x,y,w,h]=f;
     let p=point(e.anchor),theta=0,sx=e.scale??1,sy=sx,alpha=1;
     const u=t-(e.warningStart??e.at);
     if(!p)throw Error('Missing anchor '+e.anchor+' for '+id+' / '+t);
     function stamp(pt,angle=theta,width=sx,height=sy){
       if(alpha<=0||width===0||height===0)return;
       c.save();c.translate(...pt);c.rotate(angle);
       c.globalAlpha=clamp(alpha);if(d.blend==='add')c.globalCompositeOperation='lighter';
       c.scale(width/d.pixelsPerUnit,height/d.pixelsPerUnit);
       c.drawImage(images.effects[id],x,y,w,h,-d.pivotPx[0],-d.pivotPx[1],w,h);
       c.restore();
     }
     if(e.from&&e.progress!==undefined)p=mix(point(e.from),p,e.progress);
     if(e.offset)p=add(p,e.offset);
     if(e.fade==='trap'||id==='BrokenTile')alpha=1-smooth(age/.48);
     if(e.mirror&&s.face>0)sx*=-1;
     if(['Target','Cross','CrossSmall','WarningPulse'].includes(id))alpha=.38+.62*smooth(u/.15);
     const radius=54-19*clamp(u/.77)+3*sin(u*9);
     switch(id){
       case 'WarningPulse':sx=sy=1+.018*sin(u*8)/.836;break;
       case 'AimRing':sx=sy=radius/45;break;
       case 'AimTick':
         for(let j=0;j<4;j++){
           const a=j*PI/2,r=radius*(j%2?.77:1);
           stamp(add(p,[-sin(a)*r,cos(a)*r]),a);
         }return;
       case 'Chevron':{
         const q=point(e.from);theta=Math.atan2(p[1]-q[1],p[0]-q[0]);p=mix(q,p,.58+sin(u*7+e.index*.1)*.07);break;
       }
       case 'Cinder':
         for(let j=0;j<9;j++)stamp(add(p,[rand(j+1)*79-40,13-((rand(j)+t*.65)%1)*36]));return;
       case 'CrackLight':alpha*=.45+.21*sin(t*7+(e.fade==='trap'?0:p[0]));break;
       case 'SoulLight':alpha=sin(PI*s.spawn)*.9;break;
       case 'FlameLight':alpha=.58*out(age/.105)*(1-smooth((age-.13)/.45));break;
       case 'RayLight':alpha=.85*(1-smooth(age/.45));break;
       case 'Ray':
       case 'RayTip':{
         const from=mix(point(e.from),point(e.first),e.firstFraction);
         theta=Math.atan2(p[1]-from[1],p[0]-from[0]);sy=1-smooth(age/.38);
         if(id==='RayTip'){stamp(from,theta+PI,sy,sy);stamp(p,theta,sy,sy);return}
         sx=Math.hypot(p[0]-from[0],p[1]-from[1])/128;p=mix(from,p,.5);break;
       }
     }
     stamp(p);
   }
   const active=events[k].filter(e=>e.at<=t&&t<e.end&&
    (e.z<2||e.id==='HeroCell'||e.id==='Pinned'?show.marks:show.fx));
   for(const e of active)if(e.z<4)paint(e);
   if(show.actors)FireActors.draw(c,actors,images.actors,poses[k][n]);
   for(const e of active)if(e.z>=4)paint(e);
   if(show.hud)for(const e of track.pops){
     const age=t-e.at;if(age<0||age>=1)continue;
     const pos=add(point(e.atCell||e.anchor),e.offset);
     c.save();c.translate(pos[0],pos[1]-12-29*out(age/.52)-12*age);
     const z=.42+out(age/.112)*.58+sin(clamp(age/.28)*PI)*.25;
     c.scale(z,z);c.globalAlpha=1-smooth((age-.62)/.37);
     txt(c,e.value?'−'+e.value:'Блок',0,1.2,e.size,e.role==='lord'?'#ffdc5b':e.value?'#fff08b':'#9dfff9',e.size*.18);
     c.restore();
   }
   c.restore();if(show.hud)status(c,s);c.restore();
   return s;
 }
 return {draw,board};
};
