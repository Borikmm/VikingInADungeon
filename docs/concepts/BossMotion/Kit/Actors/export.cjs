'use strict';
// Re-run the approved canvas routines with one paint group enabled at a time.
// The source art, clipping paths and per-frame joint transforms stay in one place.
const fs=require('node:fs'),path=require('node:path');
const {chromium}=require('playwright');
const source=path.resolve(__dirname,'../..');
const files=['warden','jarl','shield','hero','heroAxe','thrower','rock0','rock1','rock2','rock3'];
async function main(){
 const browser=await chromium.launch({channel:process.env.BROWSER||'msedge',args:['--disable-gpu']});
 try{
  const page=await browser.newPage();
  for(const name of ['effects','moves','scene','rig','hero'])await page.addScriptTag({path:path.join(source,name+'.js')});
  const art=Object.fromEntries(files.map(n=>[n,'data:image/png;base64,'+fs.readFileSync(path.join(source,'Art',n+'.png'),'base64')]));
  const result=await page.evaluate(extract,art);
  const write=(file,data)=>{
   const dest=path.join(__dirname,file);
   fs.mkdirSync(path.dirname(dest),{recursive:true});
   fs.writeFileSync(dest,data);
  };
  for(const [file,data] of Object.entries(result.png))write(file,Buffer.from(data.split(',')[1],'base64'));
  for(const {file,frames} of result.motion)write(file,'[\n'+frames.map(row=>JSON.stringify(row)).join(',\n')+'\n]\n');
  write('Parts.webp',Buffer.from(result.sheet.split(',')[1],'base64'));
  write('manifest.json',JSON.stringify(result.manifest,null,2)+'\n');
  console.log(Object.keys(result.png).length,'PNG /',result.motion.length,'clips /',result.motion.reduce((n,t)=>n+t.frames.length,0),'poses / max error',result.error);
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});

async function extract(art){
 const load=async src=>{const i=new Image();i.src=src;await i.decode();return i};
 const images={};
 for(const [key,val] of Object.entries(art))images[key]=await load(val);
 const context=(w,h=w)=>{
  const canvas=document.createElement('canvas');canvas.width=w;canvas.height=h;
  const c=canvas.getContext('2d',{willReadFrequently:true});c.lineCap='round';c.lineJoin='round';return c;
 };
 const names=['Warden','Jarl','Hero','Thrower'];
 const round=n=>+n.toFixed(5);
 const matrix=m=>[m.a,m.b,m.c,m.d,m.e,m.f].map(round);
 const check=(state,msg)=>{if(!state)throw Error(msg)};
 const base=new DOMMatrix();
 const render=(who,c,s)=>{
  if(who==='Hero')return drawHero(c,images,s);
  if(who==='Thrower')return paintThrower(c,images,s);
  paintBoss(c,images,who==='Jarl',s);
 };
 // Each element consumes a known set of drawing operations. Dynamic stems carry
 // the distance between joint centres, so their rounded tips do not stretch.
 function parts(who,s){
  let index=0;
  const layers=[];
  function layer(key,count,x=0,y=0,mode='rigid'){
   layers.push({key,start:index,end:index+count,x,y,mode});
   index+=count;
  }
  const skip=n=>index+=n;
  const limb=(n,id)=>layer(id,n,0,0,'limb');
  function arm(id){
   limb(2,id+'Upper');limb(2,id+'Lower');layer(id+'Cuff',10);
  }
  if(who==='Warden'||who==='Jarl'){
   const ice=who==='Jarl';
   layer('CapeLining',2,...(ice?[545,392]:[289,183]));
   layer('Cape',1,...(ice?[545,392]:[289,183]));
   layer('NearLeg',1,...(ice?[393,693]:[202,326]));
   layer('FarLeg',1,...(ice?[592,689]:[379,337]));
   layer('TorsoBacking',2,...(ice?[496,682]:[282,324]));
   if(!ice)layer('Tabard',2,282,324);
   layer('Torso',1,...(ice?[496,682]:[282,324]));
   layer('Head',1,...(ice?[453,328]:[271,165]));
   skip(2); // Additive eyes belong to the separate FX kit.
   arm('WeaponArm');
   if(ice){
    layer('Axe',8,249,494);
    layer('Grip',1,250,490);
    arm('CastingArm');layer('Fist',1,652,602);
    if(s.cast>0)skip(1);
    for(let i=1;i<=s.plates;i++)layer('Plate'+i,6);
   }else{
    if(!s.loose)layer('Axe',16);
    layer('Grip',6);
    arm('ShieldArm');layer('Pauldron',1,379,154);layer('Fist',6);
    if(s.shield>0)layer('Shield',1,0,0,'shield');
    if(!s.loose&&s.shield===0)layer('GripLight',1,0,0,'dot');
   }
  }else if(who==='Hero'){
   limb(2,'RightLeg');layer('RightBoot',1,367,482);
   limb(2,'LeftLeg');layer('LeftBoot',1,367,482);
   layer('AxeArm',3,357,286);layer('Axe',1);layer('Grip',1,436,265);
   layer('CoatBacking',4,180,302);layer('SideArmour',1,344,383);
   layer('Belt',3,192,314);layer('Coat',1,265,332);layer('Head',1,263,208);
   const recoil=s.hit*(1-.65*s.block);
   if(recoil>.35||Math.sin(s.t*2.52)>.994)layer('Blink',2,281,122);
   if(recoil>.35)layer('Jaw',1,312,177);
   limb(3,'ShieldUpper');limb(3,'ShieldLower');
   if(s.block>.05)layer('Bands',6);
   layer('Pauldron',2,160,194);layer('Shield',1,125,312);
  }else{
   layer('Legs',1,240,470);layer('Torso',1,254,365);
  }
  return {layers,count:index};
 }
 const empty=context(1),drawCalls=new Set(['fill','stroke','fillRect','drawImage']);
 function record(who,s,target=empty,only=null){
  const {layers,count}=parts(who,s);
  let op=0,idx=0,start,end;
  const heroGrip='M393 216L421 208H480V306L415 303L399 286L393 257Z';
  const c=new Proxy(target,{
   set(c,k,v){c[k]=v;return true},
   get(c,k){
    if(k==='clip'&&who==='Hero'&&layers[idx]?.key==='Grip'&&only==='Grip')return ()=>c.clip(new Path2D(heroGrip));
    if(k==='moveTo')return (x,y)=>{start=[x,y];c.moveTo(x,y)};
    if(k==='lineTo')return (x,y)=>{end=[x,y];c.lineTo(x,y)};
    if(!drawCalls.has(k))return typeof c[k]==='function'?c[k].bind(c):c[k];
    return (...args)=>{
     const n=op++,p=layers[idx];
     if(!p||n<p.start)return;
     if(p.start===n){
      let m=c.getTransform().translate(p.x,p.y);
      if(p.mode==='limb'||p.mode==='dot'){
       const dx=end[0]-start[0],dy=end[1]-start[1];
       m=m.translate(...start);
       if(p.mode==='limb'){
        p.length=Math.hypot(dx,dy);
        m=m.rotate(Math.atan2(dy,dx)*180/Math.PI);
       }
      }
      if(p.mode==='shield')m=m.scale(294/images.shield.width,294/images.shield.height);
      p.transform=m;
     }
     if(n+1===p.end)idx++;
     if(p.key!==only)return;
     if(who==='Hero'&&p.key==='AxeArm'&&k==='drawImage'){
      // Grip sits in front of the haft and must not also remain in the sleeve.
      c.save();c.clip(new Path2D('M0 0H490V490H0Z '+heroGrip),'evenodd');c.drawImage(...args);c.restore();
     }else if(who==='Jarl'&&p.key==='NearLeg'){
      c.save();c.clip(new Path2D('M337 750L319 796L277 840V868H451V640H315Z'));c.drawImage(...args);c.restore();
     }else if(who==='Jarl'&&(p.key==='Cape'||p.key==='Torso')){
      // Exclude the old fist in the atlas from the two overlapping masks.
      // During casting only the hand attached to CastingArm should be visible.
      const skip=p.key==='Cape'
       ?'M341 423L698 403L741 511L711 593L700 655L640 649L584 615L561 558L391 544L366 583L310 510Z'
       :'M578 589L609 553L690 594L687 648L608 619Z M388 285L528 250L486 358L428 377L399 357Z';
      c.save();c.clip(new Path2D('M0 0H890V890H0Z '+skip),'evenodd');c.drawImage(...args);c.restore();
     }else if(p.mode==='limb'){
      // Repaint round segments on a common 100-pixel centreline.
      const offset=p.transform.inverse().multiply(c.getTransform()).transformPoint(new DOMPoint(...start));
      c.save();c.setTransform(p.transform);c.beginPath();
      c.moveTo(offset.x,offset.y);c.lineTo(offset.x+100,offset.y);c.stroke();c.restore();
     }else c[k](...args);
    };
   }
  });
  render(who,c,s);check(count===op&&layers.length===idx,who+' paint call count changed '+op+' / '+count);
  return layers;
 }
 const manifest={schema:1,canvas:[1920,1080],fps:30,axes:'right,down',matrix:['a','b','c','d','x','y','length?'],rigs:{},props:[],clips:[]};
 const png={},readBack={},motion=[];
 const pad=3,origin=600;
 const scratch=context(1200);
 function emit(file,c,cx,cy){
  const {width:w,height:h}=c.canvas;
  const data=c.getImageData(0,0,w,h).data;
  let left=w,right=0,top=h,bottom=0;
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   if(!data[(y*w+x)*4+3])continue;
   left=Math.min(x,left);right=Math.max(x,right);top=Math.min(y,top);bottom=Math.max(y,bottom);
  }
  check(right>left&&bottom>top&&left>0&&top>0&&right<w-1&&bottom<h-1,'Empty or clipped '+file);
  left=Math.floor(Math.min(left,cx))-pad;right=Math.ceil(Math.max(right,cx))+pad;
  top=Math.floor(Math.min(top,cy))-pad;bottom=Math.ceil(Math.max(bottom,cy))+pad;
  const out=context(right-left+1,bottom-top+1);
  out.drawImage(c.canvas,-left,-top);
  png[file]=out.canvas.toDataURL();
  const pivot=[cx-left,cy-top],size=[out.canvas.width,out.canvas.height];
  return {file,size,pivot,pivotUnity:[round(pivot[0]/size[0]),round(1-pivot[1]/size[1])]};
 }
 const defaultState={t:0,run:0,stride:0,face:-1,shield:0,hit:0,plates:0,block:0,ready:0,cast:0};
 for(const who of names){
  const rig=manifest.rigs[who]={layers:[]};
  const combined={...defaultState,...({Warden:{shield:1},Jarl:{plates:4},Hero:{hit:.7,block:.3}}[who]||{})};
  for(const state of [combined,defaultState]){
   for(const p of record(who,state)){
    if(rig.layers.some(l=>l.key===p.key))continue;
    const file=who+'/'+p.key+'.png';
    scratch.resetTransform();scratch.clearRect(0,0,1200,1200);
    scratch.translate(origin,origin);
    if(p.mode==='shield'){
     scratch.drawImage(images.shield,-images.shield.width/2,-images.shield.height/2);
    }else{
     // Undo reference pose to recover a local texture with the joint at (0,0).
     const inv=p.transform.inverse();
     scratch.transform(inv.a,inv.b,inv.c,inv.d,inv.e,inv.f);
     record(who,state,scratch,p.key);
    }
    const asset=emit(file,scratch,origin,origin);
    rig.layers.push({key:p.key,...asset,...(p.mode==='limb'?{span:100}:{})});
   }
  }
 }
 for(const [n,cell] of rockCells.entries()){
  const key='rock'+n,file='Rocks/'+key+'.png',i=images[key];
  const size=[i.width,i.height],pivot=[i.width/2,round(i.height*50/90)];
  png[file]=art[key];
  manifest.props.push({key,file,cell,size,pivot,pivotUnity:[.5,round(40/90)],drawSize:[90,90]});
 }
 for(const [file,data] of Object.entries(png))readBack[file]=await load(data);
 const a=context(520),b=context(520);
 const errors={};
 function compare(who,state,values){
  for(const c of [a,b]){c.resetTransform();c.clearRect(0,0,520,520)}
  a.translate(260,392);a.scale(1.6,1.6);render(who,a,state);
  for(const [j,l] of manifest.rigs[who].layers.entries()){
   const m=values[j];if(!m)continue;
   b.setTransform(1.6,0,0,1.6,260,392);
   b.transform(...m.slice(0,6));
   const [x,y]=l.pivot,[w,h]=l.size,img=readBack[l.file];
   if(l.span){
    b.drawImage(img,0,0,x,h,-x,-y,x,h);
    b.drawImage(img,x,0,l.span,h,0,-y,m[6],h);
    b.drawImage(img,x+l.span,0,w-x-l.span,h,m[6],-y,w-x-l.span,h);
   }else b.drawImage(img,-x,-y);
  }
  const first=a.getImageData(0,0,520,520).data,second=b.getImageData(0,0,520,520).data;
  let error=0,mass=0;
  // Compare alpha, allowing for antialiasing and the separate glow pass.
  for(let i=3;i<first.length;i+=4){error+=Math.abs(first[i]-second[i]);mass+=first[i]}
  check(mass>50000,'Empty pose '+who);
  errors[who]=Math.max(errors[who]||0,round(error/mass));
 }
 function pose(who,s,verify){
  const layers=record(who,s);
  const values=manifest.rigs[who].layers.map(({key})=>{
   const p=layers.find(l=>l.key===key);if(!p)return null;
   const m=matrix(p.transform);
   if(p.length!=null)m.push(round(p.length));
   check(m.every(Number.isFinite),key+' invalid transform');
   return m;
  });
  if(verify)compare(who,s,values);
  return values;
 }
 for(const who of names)manifest.rigs[who].neutral=pose(who,defaultState,true);
 function at(p){return base.translate(...p)}
 for(const [n,m] of clips.entries()){
  const boss=m.ice?'Jarl':'Warden',hero=m.runs?.[0]?.result==='wave'?'Thrower':'Hero';
  const file='Poses/'+String(n+1).padStart(2,'0')+'.json',frames=[];
  for(let frame=0;frame<=m.duration*30;frame++){
   const t=frame/30,s=sampleBoss(empty,images,m,t);
   const {b,h,dead}=s,{smooth,add,clamp,lerp}=fx;
   const stacked=smooth(1-Math.abs(b[0]-h[0])/100)*smooth((149-Math.abs(b[1]-h[1]))/40);
   const side=m.runs?.length===2?-1:1,face=stacked>.35?side:Math.sign(b[0]-h[0])||1;
   const foot=add(b,33*side*stacked,15);
   const bossRoot=at(foot).rotate(dead*.6*180/Math.PI).translate(0,27*dead);
   const heroRoot=at(add(h,-33*side*stacked-face*8*s.hero.hit,17)).scale(face*.91,.91);
   const verify=frame%7===0;
   const data={bossRoot:matrix(bossRoot),opacity:round(1-dead),boss:pose(boss,s.pose,verify),
    heroRoot:matrix(heroRoot),hero:pose(hero,s.hero,verify),hideRocks:s.hideRocks};
   if(s.pose.loose){
    const dir=s.pose.face,hand=add(b,dir*57,-72),aim=add(h,-10*dir,-48);
    const back=t>m.strike,f=clamp(back?(t-m.strike)/(1.6-m.strike):(t-.66)/(m.strike-.66));
    const pos=add(lerp(back?aim:hand,back?hand:aim,f),0,-Math.sin(f*Math.PI)*(back?-33:69));
    data.axe=matrix(at(pos).rotate((t-.66)*-22*180/Math.PI).scale(.254).translate(2,3));
   }
   if(s.active?.result==='stop'&&t-s.active.start>1.13){
    const im=images.shield;
    data.decoy=matrix(at(fx.cell(s.active.hero)).rotate(-.3*180/Math.PI).scale(1,.75).translate(0,-9).scale(80/im.width,80/im.height));
   }
   frames.push(data);
  }
  manifest.clips.push({file,title:m.title,duration:m.duration,boss,hero,frames:frames.length});
  motion.push({file,frames});
 }
 check(Object.values(errors).every(v=>v<.06),'Excessive silhouette mismatch '+JSON.stringify(errors));
 const sheet=context(1830,1350);
 sheet.fillStyle='#101823';sheet.fillRect(0,0,1830,1350);
 sheet.textAlign='left';sheet.textBaseline='middle';
 const captions=['СТРАЖ ПОДЗЕМЕЛЬЯ','ЛЕДЯНОЙ ЯРЛ','ВИКИНГ','МЕТАТЕЛЬ И ГЛЫБЫ'];
 for(const [j,who] of names.entries()){
  const layers=manifest.rigs[who].layers.concat(who==='Thrower'?manifest.props:[]);
  const top=25+j*353,accent=['#ffbf6a','#99e7ff','#b2cfff','#b7edbd'][j];
  sheet.fillStyle=accent;sheet.font='bold 22px Segoe UI';sheet.textAlign='left';
  sheet.fillText(captions[j],22,top);
  for(const [i,l] of layers.entries()){
   const x=18+(i%10)*180,y=top+24+Math.floor(i/10)*149;
   sheet.fillStyle='#243245';sheet.beginPath();sheet.roundRect(x,y,172,140,8);sheet.fill();
   sheet.textAlign='center';sheet.fillStyle='#f0f3ff';sheet.font='15px Segoe UI';
   sheet.fillText(l.key,x+86,y+122);
   const [w,h]=l.size,scale=Math.min(2,144/w,94/h);
   sheet.save();sheet.translate(x+86-w*scale/2,y+56-h*scale/2);
   sheet.drawImage(readBack[l.file],0,0,w*scale,h*scale);
   sheet.translate(l.pivot[0]*scale,l.pivot[1]*scale);
   sheet.fillStyle='#ff5374';sheet.strokeStyle='#fff';sheet.lineWidth=1.5;
   sheet.beginPath();sheet.arc(0,0,3.8,0,Math.PI*2);sheet.fill();sheet.stroke();sheet.restore();
  }
 }
 sheet.fillStyle='#bccede';sheet.font='19px Segoe UI';sheet.textAlign='left';
 sheet.fillText('Розовая точка отмечает опору каждой детали. Слои персонажа идут от заднего к переднему. Масштаб миниатюр различается.',20,1314);
 return {png,manifest,motion,error:errors,sheet:sheet.canvas.toDataURL('image/webp',.94)};
}
