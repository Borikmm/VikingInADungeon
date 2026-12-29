'use strict';
// Offline export uses the comparison's actual particle generator. Never sample
// a screen bitmap or rasterize a title, an icon, a card or a label into a VFX.
const ForgePaint=(()=>{
 const art=RewardFX.artwork,m=art.colors,tau=Math.PI*2;
 function surface(w,h=w){
  const canvas=document.createElement('canvas');
  canvas.width=w;canvas.height=h;
  const c=canvas.getContext('2d',{willReadFrequently:true});
  c.lineCap=c.lineJoin='round';return c;
 }
 const serialize=c=>c.canvas.toDataURL('image/png').split(',')[1];
 const tiles={
  'glow-sky':c=>art.halo(c,0,0,118,118,m.sky),
  'glow-hot':c=>art.halo(c,0,0,118,118,m.hot),
  'glow-heat':c=>art.halo(c,0,0,118,118,m.aura),
  star:c=>art.star(c,0,0,49,m),
  rays:c=>art.glowRays(c,0,0,114,0,m.hot,1),
  beam(c){
   const g=c.createLinearGradient(0,-114,0,113);g.addColorStop(0,m.hot+'00');g.addColorStop(1,m.hot+'bf');
   c.fillStyle=g;c.beginPath();c.moveTo(0,113);c.lineTo(-26,-114);c.lineTo(26,-114);c.fill();
  },
  ember(c){
   art.halo(c,0,0,77,114,m.aura,.91);
   art.line(c,[[0,-59],[0,59]],m.hot,19);art.line(c,[[0,-50],[0,-25]],m.core,10);
  },
  spark(c){
   art.halo(c,0,-64,51,51,m.aura);
   art.line(c,[[0,103],[0,-64]],m.hot,13);art.line(c,[[0,-64],[7,-62]],m.core,11);
  },
  flash:c=>art.halo(c,0,0,119,15,m.core),
  shock(c){
   for(let i=0;i<18;i++){
    const a=i/18*tau+.16*Math.sin(i*1.75),r=72+40*art.noise(i);
    art.line(c,[[Math.cos(a)*57,Math.sin(a)*57],[Math.cos(a)*r,Math.sin(a)*r]],m.hot,2+i%3);
   }
  },
  ring:c=>art.arc(c,0,0,107,0,tau,m.core,5,1),
  sweep:c=>art.streak(c,-110,-110,220,220,.5,m,1),
  arc(c){
   const pts=Array.from({length:24},(_,i)=>{const a=i/24*1.6-.8,r=94+5*Math.sin(2*a);return [r*Math.cos(a),r*Math.sin(a)]});
   art.arc(c,0,0,94,-.8,.94,m.aura,4,.43);art.glowLine(c,pts,m,2.4,.91);art.star(c,...pts.at(-1),9,m);
  },
  trail(c){
   for(let i=0;i<11;i++)art.line(c,[[75-i*16,0],[59-i*16,0]],m.hot,(1-i/11)*11+3,1-i/11);
   art.halo(c,75,0,42,42,m.aura);art.star(c,75,0,18,m);
  },
  edge:c=>art.glowLine(c,[[-106,0],[106,0]],m,4)
 };
 function textures(){
  const files={},rects={},atlas=surface(1024);
  Object.entries(tiles).forEach(([id,paint],i)=>{
   const c=surface(248),x=4+i%4*256,y=4+Math.floor(i/4)*256;
   c.translate(124,124);paint(c);
   files[id]=serialize(c);atlas.drawImage(c.canvas,x,y);
   rects[id]={file:`PNG/${id}.png`,rect:[x,y,248,248],pivot:id==='beam'?[.5,.956]:id==='trail'?[.8024,.5]:id==='spark'?[.5,.2419]:[.5,.5]};
  });
  return {files,rects,atlas:serialize(atlas),palette:m};
 }
 const round=n=>Math.round(n*1e5)/1e5;
 function particles(b,seed){
  const rows=[];
  for(let i=0;i<b.count;i++){
   const k=seed*3+i*8,a=art.noise(k+2)*tau,s=(80+art.noise(k+3)*238)*b.scale;
   rows.push([.35+.95*art.noise(k+1),Math.cos(a)*s,Math.sin(a)*s*.78+b.vy,(.5+art.noise(k)*1.5)*b.scale,i%4===0?1:0].map(round));
  }
  return rows;
 }
 function sheet(clip,side){
  const b=clip.burst,r=clip.ring;
  const fps=30,duration=r?r.duration:1.3,frameCount=Math.ceil(fps*duration);
  const columns=8,rows=Math.ceil(frameCount/columns),size=240;
  const seed=b?b.seeds[side]:0;
  const data=b?particles(b,seed):null;
  // The full trajectory, including gravity, fits in a square centred on the emitter.
  let reach=r?Math.ceil(r.radius*2.7+6):0;
  if(b)for(const [life,vx,vy] of data){
   const extreme=Math.min(life,Math.max(0,-vy/(270*b.scale)));
   for(const t of [0,life,extreme]){
    reach=Math.max(reach,Math.ceil(Math.max(Math.abs(vx*t),Math.abs(vy*t+135*b.scale*t*t))+28*b.scale));
   }
  }
  const scale=(size-8)/(2*reach);
  const c=surface(columns*size,rows*size);
  for(let f=0;f<frameCount;f++){
   const x=f%columns*size,y=Math.floor(f/columns)*size,t=f/fps;
   c.save();c.translate(x+size/2,y+size/2);c.scale(scale,scale);
   if(b)art.sparks(c,0,0,t,m,b.scale,b.count,seed,b.vy);
   else art.ringBurst(c,0,0,r.radius,t/duration,m,r.strength);
   c.restore();
  }
  const info={size:[columns*size,rows*size],cell:[size,size],columns,frameCount,fps,duration,logicalSize:round(size/scale),pivot:[.5,.5],loop:false};
  if(b)info.particles={seed,gravity:270*b.scale,columns:['seconds','vx','vy','radius','isStar'],values:data};
  return {image:serialize(c),info};
 }
 // Evaluate the approved curves for one item at a time. The input ramp here is
 // the real hover ramp, not the slightly longer automatic preview.
 function tracks(id){
  const fps=60,rows=[];
  const shapes={
   shade:['alpha'],header:['y','alpha'],actions:['leftX','rightX','alpha'],axes:['leftDeg','rightDeg'],
   arrival:['y','sx','sy','degrees','alpha'],lift:['y','scale'],press:['y','scale'],confirm:['y','scale','othersAlpha'],
   crest:['y'],icon:['scale','defaultDeg','speedDeg','splitDeg'],wings:['leftDeg','rightDeg'],
   stars:['scale','deg'],cta:['scale']
  };
  if(!shapes[id])return null;
  const node=()=>({style:{},classList:{contains:()=>false}});
  const a={idx:0,small:false,identity:'Call',art:node(),crest:node(),wings:[node()],stars:[node()],cta:node()};
  const view={shade:node(),title:node(),actions:[{...node(),matches:s=>s==='.roll'}],axes:[{node:node(),x:0,y:0}]};
  const smooth=x=>{x=Math.max(0,Math.min(1,x));return x*x*(3-2*x)};
  const second=s=>parseFloat(s.split(' ')[1]);
  RewardFX.isolate(id);
  for(let i=0;i<=fps*4;i++){
   const t=i/fps,age=t-.18,land=age-.35;
   const focus=smooth((t-1.6)/.15)*(1-smooth((t-2.85)/.17)),hover=t>=1.6&&t<2.85?t-1.6:99;
   const pressed=t>=2.7&&t<2.85?1:0,win=Number(t>=2.85);
   a.pickedAt=Math.max(0,t-2.85);
   const p=art.framePose(a,0,3,0,age,focus,win,pressed);
   const deg=s=>parseFloat(s.style.rotate);
   const angle=identity=>{a.identity=identity;art.animateParts(a,t,0,focus,hover,win,land);return deg(a.art)};
   const normal=angle('Call'),speed=angle('speed'),split=angle('Split');
   art.header(view,t,m,0,-1);
   const tilt=Number(a.wings[0].style.transform.match(/rotate\(([^d]+)deg\)/)[1]);
   const left=Number.parseFloat(view.actions[0].style.translate);
   const frame={
    shade:[view.shade.style.opacity],header:[second(view.title.style.translate),view.title.style.opacity],
    axes:[deg(view.axes[0].node),-deg(view.axes[0].node)],actions:[left,-left,view.actions[0].style.opacity],
    arrival:[p.dy,p.sx,p.sy,p.angle*360/tau,p.alpha],lift:[p.dy,p.sx],press:[p.dy,p.sx],
    confirm:[p.dy,p.sx,1-.49*smooth(a.pickedAt/.4)],crest:[a.bob],
    wings:[tilt,-tilt],stars:[Number(a.stars[0].style.scale),deg(a.stars[0])],
    icon:[Number(a.art.style.scale),normal,speed,split],cta:[Number(a.cta.style.scale)]
   }[id];
   if(frame.some(n=>!Number.isFinite(n)))throw Error('Invalid curve '+id);
   rows.push(frame.map(round));
  }
  RewardFX.isolate();
  return {fps,columns:shapes[id],seconds:{open:0,firstDrop:.18,land:.53,focus:1.6,press:2.7,confirm:2.85,end:4},values:rows};
 }
 return {textures,sheet,tracks};
})();
