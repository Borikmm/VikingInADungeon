'use strict';
(()=>{
 const {pi,clamp,smooth,rand,mix,lerp,cell,add,local,poly,oval,light,txt,hex,crystal,star,danger}=fx;
 const names=['Страж подземелья','Ледяной ярл'],phases=[['Преследование','Защита','Ярость'],['Ледокол','Ледяной панцирь','Ледяное бешенство']];
 function info(m){return {name:names[+m.ice],phase:['I','II','III'][m.phase-1]+' · '+phases[+m.ice][m.phase-1]}}
 function plate(c,x,y,w,h,body,edge,r=10,sw=3){
  poly(c,[[x+r,y],[x+w-r,y],[x+w,y+r],[x+w,y+h-r],[x+w-r,y+h],[x+r,y+h],[x,y+h-r],[x,y+r]],body,edge,sw);
 }
 function overlays(c,i,m,t,s,full){
  const ice=m.ice,{name,phase}=info(m),col=ice?'#8deaff':'#ffd46b';
  if(!full){
   const shade=c.createLinearGradient(0,0,0,1080);
   [[0,'#100d17ef'],[.19,'#110e1a00'],[.77,'#0c0b1600'],[1,'#0b0b16ed']].forEach(([n,k])=>shade.addColorStop(n,k));
   c.fillStyle=shade;c.fillRect(0,0,1920,1080);
  }
  const shade=ice?'#082a41f7':'#42191af7';
  local(c,[full?34:44,full?24:40],()=>{
   if(full)c.scale(.86,.86);
   plate(c,0,0,522,108,'#131322f5','#2a1719',16,8);
   plate(c,0,0,522,108,shade,col,16,3);
   plate(c,10,9,91,90,'#141521',col,11,2);
   c.save();c.beginPath();c.rect(12,10,86,87);c.clip();
   if(ice)c.drawImage(i.jarl,342,36,340,344,11,8,90,90);
   else c.drawImage(i.warden,168,0,200,194,12,10,89,87);
   c.restore();
   txt(c,name,120,31,34,'#fff3d4','#1a0d16',3,'left');
   const max=ice?135:55;
   plate(c,119,57,382,32,'#160d17','#eab970',6,2);
   const v=374*s.hp/max;
   if(v>0){
    const g=c.createLinearGradient(0,61,0,85);
    g.addColorStop(0,'#ffb35a');g.addColorStop(.28,'#f64323');g.addColorStop(1,'#91152b');
    plate(c,123,61,v,24,g,'',4);
   }
   txt(c,s.hp+' / '+max,308,73,23,'#fffde1','#210f16',3);
  });
  local(c,[full?1886:1876,full?24:40],()=>{
   if(full)c.scale(.86,.86);
   plate(c,-414,0,414,108,shade,col,16);
   txt(c,'ЭТАЖ  '+m.floor,-207,30,26,col);
   txt(c,phase,-207,73,phase.length>20?29:33,'#fff3dc');
  });
  if(m.phase===2){
   const amount=ice?4:2;
   local(c,full?[35,122]:[47,156],()=>{
    for(let n=0;n<amount;n++){
     const x=27+n*49;
     local(c,[x,25],()=>{
      oval(c,0,0,23,23,'#100d19e0',n<s.armor?col:'#997d6e',2);
      if(ice)crystal(c,[0,0],34,20,-pi/2);
      else c.drawImage(i.shield,-17,-17,34,34);
     },0,n<s.armor?1:.32);
    }
    const a=amount*49+16;
    plate(c,a,6,194,38,'#100d19df','#b79768',10,1.5);
    txt(c,(ice?'ПЛАСТИНЫ  ':'ЩИТЫ  ')+s.armor+' / '+amount,a+97,26,22,'#fff0c1');
   });
  }
  local(c,[960,full?950:936],()=>{
   const h=m.ice?'#12293bf7':'#2e1720f7';
   c.font='900 30px Nunito';
   const width=Math.max(c.measureText(s.label).width+100,790);
   plate(c,-width/2,-15,width,125,h,'#120d19',18,8);
   plate(c,-width/2,-15,width,125,h,col,18,3);
   star(c,[-width/2+26,45],10,col);star(c,[width/2-26,45],10,col);
   txt(c,m.title,0,22,44,col,'#110c16',4);
   txt(c,s.label,0,77,30,'#fff3d8','#160d19',2);
  });
 }
 function groundShadow(c,p,w){
  local(c,p,()=>{
   const g=c.createRadialGradient(0,0,2,0,0,w);
   g.addColorStop(0,'#160e16b3');g.addColorStop(.75,'#160e1670');g.addColorStop(1,'#160e1600');
   c.scale(1,.38);oval(c,0,0,w,w,g);
  });
 }
 function climate(c,m,t,dead){
  const ice=m.ice,rage=m.phase===3;
  const n=ice?(rage?202:104):(rage?102:47);
  for(let j=0;j<n;j++){
   const k=rand(7*j+211),v=rand(j+6),x=(rand(j)*2010+(ice?(rage?203:35)*t*(.2+v):Math.sin(4*t+j)*9)+2000)%2010-45;
   const y=(rand(50+j)*1110+(ice?1:-1)*t*(ice&&rage?144:82)*(.34+k)+11100)%1110-15;
   if(x>452&&x<1468&&y>178&&y<857&&j%3)continue;
   c.globalAlpha=(ice?.8:.89)*(.72+Math.sin(j+t*4)*.26)*(1-dead);
   if(ice){
    if(rage)poly(c,[[x-9,y-7],[x,y]],null,'#ffffff',1.8*k+1);
    else oval(c,x,y,1+2*v,1+2*v,'#ffffff');
   }else star(c,[x,y],2+5*k,'#ffec90');
  }
  c.globalAlpha=1;
  if(!ice)for(const x of [252,1668])light(c,[x,884],159+12*Math.sin(t*7),'#ff7010',.38+.09*Math.sin(t*6));
 }
 function camera(m,t,full){
  if(full)return {x:960,y:540,z:1};
  const cells=[m.boss,m.hero,...(m.zone||[]),...(m.evade?[m.evade]:[])];
  if(m.runs)for(const r of m.runs)cells.push(...r.track,...(r.evade?[r.evade]:[]));
  const xy=cells.map(cell),xs=xy.map(v=>v[0]),ys=xy.map(v=>v[1]),X=Math.min(...xs),Y=Math.min(...ys);
  const w=Math.max(...xs)-X,h=Math.max(...ys)-Y;
  const z=Math.min(m.kind==='slash'?3.19:2.94,1510/(w+230),792/(h+249));
  const scale=z*(.976+.024*smooth(t/m.duration));
  const y=Y+h/2-41;
  return {x:X+w/2,y:Math.max(542/scale,Math.min(1080-542/scale,y)),z:scale};
 }
 function draw(c,i,m,t,opts={}){
  const s=sampleBoss(c,i,m,t);
  const full=opts.full,shake=opts.still?0:s.shake;
  const ice=m.ice,cam=camera(m,t,full);
  if(opts.wide){cam.x=mix(cam.x,960,opts.wide);cam.y=mix(cam.y,540,opts.wide);cam.z=mix(cam.z,1,opts.wide)}
  c.save();
  c.scale(c.canvas.width/1920,c.canvas.height/1080);
  c.lineJoin='round';c.lineCap='round';c.imageSmoothingEnabled=true;c.imageSmoothingQuality='high';
  c.fillStyle='#141021';c.fillRect(0,0,1920,1080);
  c.save();
  c.translate(960+Math.sin(t*151)*shake,540+Math.cos(t*109)*shake);
  c.scale(cam.z,cam.z);c.translate(-cam.x,-cam.y);
  const key=ice?'ice':'gate';
  c.drawImage(i[key],0,0,1920,1080);
  if(!full)c.drawImage(i[key+'-board2x'],354,121.5,1212,790);
  climate(c,m,t,s.dead);
  const cover=(s.warning?.23:.1);
  c.fillStyle=`rgba(12,12,27,${cover})`;c.fillRect(0,0,1920,1080);
  if(!full){
   let g=c.createRadialGradient(cam.x,cam.y,112/cam.z,cam.x,cam.y,1000/cam.z);
   g.addColorStop(.18,'#130e1a00');g.addColorStop(1,'#0a0b1c88');
   c.fillStyle=g;c.fillRect(0,0,1920,1080);
  }
  for(const draw of s.ground)draw();
  if(ice)rockCells.forEach((v,n)=>{
   if(s.hideRocks.some(p=>String(p)===String(v)))return;
   const p=cell(v),live=s.active&&String(v)===String(s.active.tip)&&s.warning;
   groundShadow(c,add(p,0,19),48);
   local(c,p,()=>{
    if(live){c.shadowColor='#ff4212';c.shadowBlur=15}
    c.drawImage(i['rock'+n],-45,-50,90,90);
    if(live){
     const y=-58+Math.sin(t*9)*3;
     poly(c,[[-14,y-10],[14,y-10],[0,y+3]],'#fff280','#991d17',3);
    }
   });
  });
  const {h,b,pose,hero}=s;
  groundShadow(c,add(h,0,12),59);if(!s.dead)groundShadow(c,add(b,0,8),70);
  if(!s.warning||s.active?.evade||m.evade){
   const k=s.warning&&((m.evade&&t<.98)||(s.active&&t-s.active.start<1.01))?0:.96;
   if(k)hex(c,h,.91,null,'#ffbf2c',4);
  }
  for(const f of s.before)f();
  // Preserve cell anchors for markers. Offset the silhouettes when viewed in a single column.
  const stacked=smooth(1-Math.abs(b[0]-h[0])/100)*smooth((149-Math.abs(b[1]-h[1]))/40);
  const side=m.kind==='ram'&&m.runs.length===2?-1:1;
  const foot=add(b,33*side*stacked,15);
  local(c,foot,()=>{
   if(s.dead)c.translate(0,27*s.dead);
   if(m.phase===3)light(c,[0,-52],106,ice?'#207ffa':'#ff4500',.44+.11*Math.sin(t*9));
   paintBoss(c,i,ice,pose);
  },s.dead*.6,1-s.dead);
  const face=stacked>.35?side:Math.sign(b[0]-h[0])||1;
  const heroFoot=add(h,-33*side*stacked-face*8*hero.hit,17);
  local(c,heroFoot,()=>{c.scale(face*.91,.91);if(s.active?.result==='wave')paintThrower(c,i,hero);else drawHero(c,i,hero)});
  for(const f of s.effects)f();
  if(s.dead){
   const u=clamp((t-4.1)/1.12);
   for(let j=0;j<5;j++){
    const sx=[373,410,461,514,571][j],sy=[113,68,16,24,76][j];
    const x=(j-2)*(10+129*u),y=-118-370*u*(1-u)+169*u;
    local(c,add(foot,x,y),()=>{c.drawImage(i.jarl,sx,sy,62,136,-9,-18,18,37)},(j-2)*u*3.1,1-smooth((u-.59)/.4));
   }
  }
  if(s.damageMarker)danger(c,s.damageMarker,m.damage,t-(s.active?.start||0));
  c.restore();
  if(opts.hud!==false)overlays(c,i,m,t,s,full);
  c.restore();
  return s;
 }
 window.Battle={draw,info,camera};
})();
