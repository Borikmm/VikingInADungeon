'use strict';
// Capture the original animated transforms, export the painted parts once,
// then play back their matrices without the original drawing functions.
const fs=require('node:fs'),path=require('node:path');
const {chromium}=require('playwright');
const source=path.resolve(__dirname,'../..');
const read=f=>fs.readFileSync(path.resolve(source,f),'utf8');
const png=f=>'data:image/png;base64,'+fs.readFileSync(path.resolve(source,f),'base64');
const write=(file,data)=>{
 const dest=path.join(__dirname,file);
 fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,data);
};
async function main(){
 const browser=await chromium.launch({channel:process.env.BROWSER||'msedge',args:['--disable-gpu']});
 try{
  const page=await browser.newPage();
  const inject=content=>page.addScriptTag({content});
  for(const name of ['../effects','../rig','../hero','actor','score','Kit/Actors/replay'])await inject(read(name+'.js'));
  // Keep the stage's draw order. World effects belong to a separate pass.
  await inject("for(const k of ['light','burst','pop','mist','ring','slash'])fx[k]=()=>{};");
  await inject(read('stage.js').replace('window.Battle={sample,camera,draw};',
   'window.Battle={sample,actors,shade}; shade=(...args)=>window.Battle.shade(...args);'));
  const common=JSON.parse(read('../Kit/Actors/manifest.json')).rigs;
  const shared=[...common.Hero.layers,...common.Thrower.layers].map(l=>({...l,key:l.file.slice(0,-4),file:'../../../Kit/Actors/'+l.file}));
  const src={lord:png('Art/lord.png')};
  for(const id of ['hero','heroAxe','thrower'])src[id]=png('../Art/'+id+'.png');
  const files=Object.fromEntries(shared.map(l=>[l.file,png(path.join(__dirname,l.file))]));
  const result=await page.evaluate(extract,{src,files,shared});
  const verify=process.argv.includes('--check');
  function accept(file,data){
   if(!verify)return write(file,data);
   const disk=fs.readFileSync(path.join(__dirname,file));
   const ok=typeof data==='string'?disk.toString('utf8').replaceAll('\r\n','\n')===data:disk.equals(data);
   if(!ok)throw Error('Stale export '+file);
  }
  for(const [file,data] of Object.entries(result.textures))accept(file,Buffer.from(data.split(',')[1],'base64'));
  for(const {file,rows} of result.tracks)accept(file,rows);
  accept('manifest.json',JSON.stringify(result.manifest,null,2)+'\n');
  if(!verify)write('Parts.webp',Buffer.from(result.overview.split(',')[1],'base64'));
  console.log(verify?'Checked':'Exported',Object.keys(result.textures).length,'local PNG +',shared.length,'shared.',result.stats);
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});

async function extract({src,files,shared}){
 const check=(v,msg)=>{if(!v)throw Error(msg)};
 const load=async table=>{
  const out={};
  await Promise.all(Object.entries(table).map(async ([name,url])=>{
   const img=out[name]=new Image();img.src=url;await img.decode();
  }));
  return out;
 };
 const context=(w,h=w)=>{
  const canvas=document.createElement('canvas');canvas.width=w;canvas.height=h;
  const c=canvas.getContext('2d',{willReadFrequently:true});c.lineCap='round';c.lineJoin='round';
  return c;
 };
 const images=await load(src),empty=context(1),scratch=context(1280);
 const roles=['shadow','lord','axe','crown','hero','thrower','droppedAxe','flyingHorn'];
 const manifest={schema:1,canvas:[1920,1080],fps:30,axes:'right,down',roles,
  row:['sprite','a','b','c','d','x','y','alpha','length','role'],sprites:[],clips:[]};
 const textures={},tracks=[],ids=new Map(),paintOps=new Set(['fill','stroke','fillRect','drawImage']);
 const fixed=(n,p=5)=>+n.toFixed(p);
 const register=entry=>{
  ids.set(entry.key,manifest.sprites.length);
  manifest.sprites.push(entry);
 };
 const routines={paintLord:'lord',paintFireAxe:'droppedAxe',paintFireHorn:'flyingHorn',drawHero:'hero',paintThrower:'thrower'};
 let jobs=null;
 function watch(obj,name,role){
  const paint=obj[name];
  obj[name]=(c,...args)=>{
   if(!jobs)return paint(c,...args);
   const s=args[1];
   if(role==='lord'&&s.dead>=1)return;
   jobs.push({role:role==='lord'?s.kind:role,state:s,args,paint,root:c.getTransform(),alpha:c.globalAlpha});
  };
 }
 watch(Battle,'shade','shadow');
 for(const [name,role] of Object.entries(routines))watch(window,name,role);
 // Group fills, strokes and clipped images in actor.js by their physical pivots.
 // Each branch checks the number of submitted operations against the source.
 function plan({role,state:s}){
  let n=0;
  const list=[];
  function part(key,count=1,x=0,y=0,type='piece'){
   list.push({key,start:n,end:n+count,x,y,type});n+=count;
  }
  const limb=(key,k=2)=>part(key,k,0,0,'limb');
  const glow=name=>part('Light/'+name,1,0,0,'glow');
  const spark=(count,hot)=>{
   for(let j=0;j<count;j++)part('Light/'+(hot?'Flare':j%2?'Ember':'Cinder'),1,0,0,'spark');
  };
  function arm(id,far){
   limb(id+'/Upper');limb(id+'/Side',1);limb(id+'/Seam',1);limb(id+'/Forearm');
   part(id+'/Bracer',3);
   part(id+'/Fist',1,...(far?[666,623]:[245,490]));
  }
  function axe(){
   part('Lord/Axe',11,245,490);
   glow('Edge');glow('Tip');glow('Rune');
  }
  const horn=side=>part(side<0?'Lord/LeftHorn':'Lord/RightHorn',1,side<0?398:649,205);
  if(role==='flyingHorn')horn(s);
  else if(role==='droppedAxe')axe();
  else if(role==='thrower'){
   part('Thrower/Legs',1,240,470);part('Thrower/Torso',1,254,365);
  }else if(role==='hero'){
   limb('Hero/RightLeg');part('Hero/RightBoot',1,367,482);
   limb('Hero/LeftLeg');part('Hero/LeftBoot',1,367,482);
   part('Hero/AxeArm',3,357,286);part('Hero/Axe');part('Hero/Grip',1,436,265);
   part('Hero/CoatBacking',4,180,302);part('Hero/SideArmour',1,344,383);
   part('Hero/Belt',3,192,314);part('Hero/Coat',1,265,332);part('Hero/Head',1,263,208);
   const recoil=s.hit*(1-.65*s.block);
   if(recoil>.35||Math.sin(s.t*2.52)>.994)part('Hero/Blink',2,281,122);
   if(recoil>.35)part('Hero/Jaw',1,312,177);
   limb('Hero/ShieldUpper',3);limb('Hero/ShieldLower',3);
   if(s.block>.05)part('Hero/Bands',6);
   part('Hero/Pauldron',2,160,194);part('Hero/Shield',1,125,312);
  }else{
   const sun=role==='crown',whole=role==='lord',hot=whole&&s.phase===3;
   const neck=(key,count)=>part('Lord/'+key,count,495,343);
   if(sun)glow('CrownAura');
   part('Lord/CapeLining',2,506,639);part('Lord/LeftCape',4,354,517);part('Lord/RightCape',1,655,402);
   if(sun)part('Crown/Mantle',5,506,639);
   if(!sun){
    limb('Lord/LeftLeg');part('Lord/LeftBoot',1,367,812);
    limb('Lord/RightLeg');part('Lord/RightBoot',1,667,812);
   }
   part('Lord/CuirassBacking',2,506,639);part('Lord/Cuirass',1,506,639);
   if(hot)for(let k=0;k<4;k++){glow('Fire');part('Lord/Flame',4)}
   arm('CastingArm',true);part('Lord/Pauldrons',1,506,639);
   if(sun||s.cast>0){glow('Casting');spark(5,true)}
   if(hot||sun){
    glow(sun?'Halo':'Heat');
    if(hot)part('Lord/Plume',3,518,195);
    for(let k=0;k<5;k++)part(sun?'Crown/Flame':'Lord/Flame',4);
    spark(7,sun);
   }
   if(whole&&s.phase===1)horn(-1);
   if(whole&&s.phase<3)horn(1);
   neck('MaskBacking',2);
   if(!whole||s.phase>1)neck('LeftStump',3);
   if(!whole||s.phase===3)neck('RightStump',3);
   neck('Helmet',1);
   if(whole&&s.phase===1)neck('ColdVisor',2);
   else{
    glow(sun?'GoldenEye':'BurningEye');glow(sun?'GoldenEye':'BurningEye');
    if(hot||sun){neck('VisorGlint',1);glow('Brow')}
   }
   part('Lord/Clasps',1,506,639);
   if(!sun&&!s.loose)axe();
   arm('AxeArm',false);
   if(sun){glow('Palm');glow('Sunlight')}
   if(sun||(whole&&s.cast)){
    glow('Crown');
    for(let j=0;j<3;j++){part('Crown/Ray',3);glow('Ray')}
    part('Crown/Diadem',3);part('Crown/Ruby',2);
   }
  }
  return {list,count:n};
 }
 function trace(job,c=empty,only=null){
  const {list,count}=plan(job);
  let op=0,index=0,start,end;
  const proxy=new Proxy(c,{
   set(c,k,v){if(only===null||k!=='globalAlpha')c[k]=v;return true},
   get(c,k){
    if(k==='moveTo')return (x,y)=>{start=[x,y];c.moveTo(x,y)};
    if(k==='lineTo')return (x,y)=>{end=[x,y];c.lineTo(x,y)};
    if(!paintOps.has(k))return typeof c[k]==='function'?c[k].bind(c):c[k];
    return (...args)=>{
     const p=list[index],n=op++;
     check(p,job.role+' unexpected paint '+n);
     if(n===p.start){
      let m=c.getTransform().translate(p.x,p.y);
      if(p.type==='glow'){
       check(k==='fillRect'&&args[2]===args[3],p.key+' gradient changed');
       const [x,y,d]=args;
       m=m.translate(x+d/2,y+d/2).scale(d/384);
      }
      if(p.type==='limb'||p.type==='spark'){
       check(k==='stroke',p.key+' missing bone');
       const dx=end[0]-start[0],dy=end[1]-start[1],scale=p.type==='spark'?c.lineWidth/40:1;
       m=m.translate(...start).rotate(Math.atan2(dy,dx)*180/Math.PI).scale(scale);
       p.length=Math.hypot(dx,dy)/scale;
      }
      p.transform=m;p.alpha=c.globalAlpha;
     }
     if(n+1===p.end)index++;
     if(p!==list[only])return;
     if(p.key==='Lord/LeftHorn'||p.key==='Lord/RightHorn'){
      // Keep neighbouring atlas pixels out of the horn as it flies free.
      const contour=p.key==='Lord/LeftHorn'?'M330 116H480V290H349L330 248Z':'M540 112H760V289H681L639 254H540Z';
      c.save();c.clip(new Path2D(contour));c.drawImage(...args);c.restore();
     }else if(p.length!=null){
      c.save();c.setTransform(p.transform);
      if(p.type==='spark')c.lineWidth=40;
      c.beginPath();c.moveTo(0,0);c.lineTo(100,0);c.stroke();c.restore();
     }else c[k](...args);
    };
   }
  });
  job.paint(proxy,...job.args);
  check(op===count&&list.length===index,job.role+' paint count changed '+op+' / '+count);
  return list;
 }
 function emit(job,p,index){
  const origin=640,pad=3,c=scratch;
  c.resetTransform();c.clearRect(0,0,1280,1280);c.translate(origin,origin);
  if(job.role==='shadow')job.paint(c,[0,0],160);
  else{
   // Invert the single-layer pose. This preserves the atlas scale of the
   // extracted mask and strips the actor's current lean, facing and opacity.
   const inv=p.transform.inverse();
   c.transform(inv.a,inv.b,inv.c,inv.d,inv.e,inv.f);
   trace(job,c,index);
  }
  const bytes=c.getImageData(0,0,1280,1280).data;
  let left=1280,right=0,top=1280,bottom=0;
  for(let i=3;i<bytes.length;i+=4){
   if(!bytes[i])continue;
   const pixel=i>>2,x=pixel%1280,y=Math.floor(pixel/1280);
   left=Math.min(x,left);right=Math.max(x,right);top=Math.min(y,top);bottom=Math.max(y,bottom);
  }
  check(right>left&&bottom>top&&left>0&&top>0&&right<1279&&bottom<1279,'Empty or clipped '+p.key);
  left=Math.min(left,origin)-pad;right=Math.max(right,origin)+pad;
  top=Math.min(top,origin)-pad;bottom=Math.max(bottom,origin)+pad;
  const w=right-left+1,h=bottom-top+1,out=context(w,h);
  out.drawImage(c.canvas,-left,-top);
  const x=origin-left,y=origin-top,file=p.key+'.png';
  textures[file]=out.canvas.toDataURL();
  register({key:p.key,file,size:[w,h],pivot:[x,y],pivotUnity:[fixed(x/w),fixed(1-y/h)],
   ...(p.length==null?{}:{span:100}),...(p.type==='glow'?{blend:'lighter'}:{})});
 }
 function frame(clip,time){
  jobs=[];
  Battle.actors(empty,images,clip,time,Battle.sample(clip,time));
  const queue=jobs; jobs=null;
  const rows=[];
  for(const job of queue){
   let layers;
   if(job.role==='shadow'){
    const [[x,y],r]=job.args;
    layers=[{key:'Lord/Shadow',transform:new DOMMatrix().translate(x,y).scale(r/160),alpha:1}];
   }else layers=trace(job);
   for(const [index,p] of layers.entries()){
    if(!ids.has(p.key))emit(job,p,index);
    const v=job.root.multiply(p.transform);
    const row=[ids.get(p.key),...[v.a,v.b,v.c,v.d].map(n=>fixed(n)),fixed(v.e,3),fixed(v.f,3),
     fixed(job.alpha*p.alpha,5),fixed(p.length||0,3),roles.indexOf(job.role)];
    check(row.every(Number.isFinite)&&row[9]>=0&&row[7]>=0&&row[7]<=1,p.key+' bad pose');
    rows.push(row);
   }
  }
  return rows;
 }
 for(const sprite of shared)register(sprite);
 for(const [j,m] of clips.entries()){
  const file='Poses/'+String(j+1).padStart(2,'0')+'.json';
  const n=Math.ceil(m.duration*30);
  const lines=Array.from({length:n},(_,k)=>JSON.stringify(frame(m,k/30)));
  tracks.push({file,rows:'[\n'+lines.join(',\n')+'\n]\n'});
  manifest.clips.push({file,title:m.title,duration:m.duration,frames:n});
 }
 const loaded=await load({...textures,...files});
 for(const {file,size:[w,h]} of manifest.sprites){
  check(loaded[file].width===w&&loaded[file].height===h,'Bad sprite size '+file);
 }
 const stats={frames:0,checked:0,alpha:0,rgb:0};
 const w=800,h=830,left=520,top=73,scale=1;
 const ref=context(w,h),test=context(w,h);
 for(const [i,m] of clips.entries()){
  const records=JSON.parse(tracks[i].rows);
  for(const [j,rows] of records.entries()){
   stats.frames++;
   for(const c of [ref,test]){
    c.resetTransform();c.clearRect(0,0,w,h);c.imageSmoothingQuality="high";c.scale(scale,scale);c.translate(-left,-top);
   }
   FireActors.draw(test,manifest,loaded,rows);
   const t=j/30;
   Battle.actors(ref,images,m,t,Battle.sample(m,t));
   const a=ref.getImageData(0,0,w,h).data,b=test.getImageData(0,0,w,h).data;
   let mass=0,alpha=0,rgb=0;
   for(let j=0;j<a.length;j+=4){
    const u=a[j+3],v=b[j+3];
    mass+=u;alpha+=Math.abs(u-v);
    for(let k=j;k<j+3;k++)rgb+=Math.abs(a[k]*u-b[k]*v);
   }
   if(fixed(alpha/mass)>stats.alpha){stats.worst=[i+1,j];}
   stats.alpha=Math.max(stats.alpha,fixed(alpha/mass));
   stats.rgb=Math.max(stats.rgb,fixed(rgb/(mass*3*255)));
   check(mass>50000,'Empty pose '+m.title);
   stats.checked++;
  }
 }
 check(stats.frames===2053,'Wrong frame count '+stats.frames);
 check(stats.alpha<.07&&stats.rgb<.09,'Assembly discrepancy '+JSON.stringify(stats));
 const board=context(1940,1830);
 function label(text,x,y,size,ink,align='left'){
  board.textBaseline='middle';board.textAlign=align;
  board.fillStyle=ink;board.font='bold '+size+'px Segoe UI';board.fillText(text,x,y);
 }
 function plate(x,y,w,h,fill='#232836'){
  board.beginPath();board.roundRect(x,y,w,h,11);board.fillStyle=fill;board.fill();
 }
 board.fillStyle='#11131e';board.fillRect(0,0,1940,1830);
 label('ВЛАДЫКА ПЛАМЕНИ',28,44,38,'#ffecbd');
 label('100 ЭТАЖ    /    13 ЭПИЗОДОВ    /    2053 КАДРА',1910,44,22,'#ffb25d','right');
 // Every example at the top is assembled only from exported parts.
 const samples=[
  ['I   Пробуждение',0,24,'lord'],['II   Огненная корона',2,206,'lord'],
  ['III   Рагнарёк',7,27,'lord'],['Секира',9,23,'axe'],['Корона',9,132,'crown']
 ];
 for(const [j,[title,clip,n,role]] of samples.entries()){
  const x=22+380*j,rows=JSON.parse(tracks[clip].rows)[n],focus=roles.indexOf(role);
  let minX=Infinity,minY=Infinity,maxX=-Infinity,maxY=-Infinity;
  for(const [id,a,b,c,d,tx,ty,alpha,len,actor] of rows){
   const {key,pivot:[px,py],size:[w,h],span}=manifest.sprites[id];
   if(actor!==focus||key.startsWith('Light/'))continue;
   for(const u of [-px,w-px+(span?len-span:0)])for(const v of [-py,h-py]){
    const x=tx+u*a+v*c,y=ty+u*b+v*d;
    minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);
   }
  }
  const scale=Math.min(337/(maxX-minX),250/(maxY-minY));
  board.save();plate(x,87,368,320,'#282434');board.clip();board.imageSmoothingQuality='high';
  board.translate(x+184,222);board.scale(scale,scale);board.translate(-(minX+maxX)/2,-(minY+maxY)/2);
  FireActors.draw(board,manifest,loaded,rows,role);board.restore();
  label(title,x+184,377,23,'#ffd695','center');
 }
 const groups=[
  ['КОРПУС, СНАРЯЖЕНИЕ И ФАЗЫ',['Lord']],
  ['РУКА С СЕКИРОЙ И СВОБОДНАЯ РУКА',['AxeArm','CastingArm']],
  ['КОРОНА, ПЛАМЯ И СВЕЧЕНИЕ',['Crown','Light']],
  ['ОБЩИЕ ДЕТАЛИ ВИКИНГА И МЕТАТЕЛЯ',['Hero','Thrower']]
 ];
 let y=445;
 for(const [name,keys] of groups){
  const layers=keys.flatMap(name=>manifest.sprites.filter(s=>s.key.startsWith(name+'/')));
  label(name+'    /    '+layers.length,24,y,20,'#ffc075');y+=27;
  for(const [i,l] of layers.entries()){
   const x=21+(i%12)*159,top=y+Math.floor(i/12)*159;
   plate(x,top,150,149);
   const [w,h]=l.size,fit=Math.min(130/w,104/h,2);
   board.save();board.translate(x+75-w*fit/2,top+59-h*fit/2);
   board.drawImage(loaded[l.file],0,0,w*fit,h*fit);
   board.translate(l.pivot[0]*fit,l.pivot[1]*fit);
   board.fillStyle='#ed3c73';board.strokeStyle='#fff';board.lineWidth=1.5;
   board.beginPath();board.arc(0,0,3.8,0,Math.PI*2);board.fill();board.stroke();board.restore();
   label(l.key,x+75,top+130,14,'#fcead9','center');
  }
  y+=Math.ceil(layers.length/12)*159+27;
 }
 label('Розовая точка показывает опору спрайта. Масштаб миниатюр различается.',25,1804,18,'#d7c6ba');
 const overview=board.canvas.toDataURL('image/webp',.94);
 return {textures,tracks,manifest,overview,stats};
}