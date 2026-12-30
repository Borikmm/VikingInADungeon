'use strict';
// Recreate the FX-02 arena sprites, sampled cues, and the proof sheet from the approved mock-up.
const fs=require('node:fs'),path=require('node:path');
const assert=require('node:assert/strict');
const {createHash}=require('node:crypto');
const {chromium}=require('playwright');
const sharp=require('sharp');
const dest=p=>path.join(__dirname,p),read=p=>fs.readFileSync(dest(p));
const write=(p,body)=>{fs.mkdirSync(path.dirname(dest(p)),{recursive:true});fs.writeFileSync(dest(p),body)};
const artUri=p=>'data:image/png;base64,'+read(p).toString('base64');
const hash=p=>createHash('sha256').update(read(p)).digest('hex');
const sources=['../../../effects.js','../../score.js','../../stage.js','../../arena.js','replay.js'];

async function generate(art){
 const {cell,rand,oval,star,light,poly,gold}=fx;
 const entries=[],grid=[],files={},fps=30;
 function canvas(w,h){
   const el=document.createElement('canvas');el.width=w;el.height=h;
   const c=el.getContext('2d');c.lineJoin='round';c.lineCap='round';return c;
 }
 function check(ok,msg){if(!ok)throw new Error(msg)}
 function entry(group,id,label,img,pivotPx,display,blend='normal',columns=1,rows=1){
   const atlas=[img.width,img.height],w=img.width/columns,h=img.height/rows;
   const file=group==='Source'?'../../Art/'+id+'.png':group+'/'+id+'.png';
   const frames=Array.from({length:rows*columns},(_,j)=>[(j%columns)*w,Math.floor(j/columns)*h,w,h,0]);
   entries.push({group,id,label,file,blend,atlas,display,pivotPx,pixelsPerUnitXY:[w/display[0],h/display[1]],
     unityPivot:[pivotPx[0]/w,1-pivotPx[1]/h],pixelsPerUnit:w/display[0],columns,rows,frames});
   if(group!=='Source')files[file]=img.toDataURL('image/png').split(',')[1];
 }
 async function load(name){
   const img=new Image();img.src=art[name];await img.decode();return img;
 }
 const hall=await load('Hall'),throne=await load('Throne');
 entry('Source','Hall','Зал с лавой',hall,[0,0],[1920,1080]);
 const half=throne.width/2,pivotY=75/145*throne.height;
 entry('Source','Throne','Трон целиком',throne,[half,pivotY],[296,145]);
 for(const side of ['Left','Right']){
   const left=side==='Left',c=canvas(half,throne.height);
   c.drawImage(throne,left?0:-half,0);
   entry('Throne','Throne'+side,left?'Трон слева':'Трон справа',c.canvas,[left?half:0,pivotY],[148,145]);
 }
 // Reuse the board's native, fractional pixel offsets. Rebuilding the grid does not resample cells.
 const board=FireTiles(),boardRect=[354,121.5,1212,790];
 entry('Floor','Board','Сетка 11 × 8',board,[0,0],boardRect.slice(2));
 for(let n=1;n<=88;n++){
   const xy=[(n-1)%11,Math.floor((n-1)/11)],center=cell(xy);
   const id='Tile'+String(n).padStart(2,'0');
   const [u,v]=center.map((value,j)=>(value-boardRect[j])*2);
   const offsetPx=[Math.floor(u)-144,Math.floor(v)-98];
   const layer=FireTiles(n,...offsetPx);
   entry('Floor',id,'Базальт '+xy,layer,[u-offsetPx[0],v-offsetPx[1]],[144,98]);
   grid.push({id,xy,center,offsetPx});
 }
 function sprite(group,id,label,w,h,ppu,draw,blend='normal',x=w/2,y=h/2){
   const c=canvas(w*ppu,h*ppu);c.scale(ppu,ppu);c.translate(x,y);
   draw(c);entry(group,id,label,c.canvas,[x*ppu,y*ppu],[w,h],blend);
 }
 for(const h of [9,4]){
   sprite('Throne',h===9?'LinkWide':'LinkNarrow',h===9?'Звено анфас':'Звено ребром',46,32,4,c=>{
     for(const [w,color,off] of [[11,'#100d17',0],[6,'#774431',0],[3,'#ecad52',-2],[1,'#fff2b0',-3]]){
       c.beginPath();c.roundRect(-16,-h+off,32,h*2,h);c.lineWidth=w;c.strokeStyle=color;c.stroke();
     }
   });
 }
 for(const [id,col,label] of [['StoneChip','#494456','Базальт'],['GoldChip','#ad6827','Позолота']]){
   sprite('Throne',id,label,38,34,4,c=>poly(c,[[-15,-4],[-3,-14],[16,8],[-9,7]],col,'#16101a',3));
 }
 sprite('Lava','LavaBand','Столб света',170,998,1,c=>{
   const g=c.createLinearGradient(0,0,165,0);
   g.addColorStop(0,'#ff630000');g.addColorStop(.53,'#ff5d00aa');g.addColorStop(1,'#ffe82200');
   c.fillStyle=g;c.fillRect(0,0,170,998);
 },'additive',0,0);
 sprite('Lava','LavaGlow','Отсвет лавы',272,272,1,c=>light(c,[0,0],136,'#ff5900'),'additive');
 sprite('Lava','Drop','Капля',16,60,2,c=>oval(c,0,0,8,30,'#fff07b'));
 sprite('Lava','StarGold','Золотая искра',24,24,3,c=>star(c,[0,0],12,'#ffcd54'));
 sprite('Lava','StarWhite','Светлая искра',24,24,3,c=>star(c,[0,0],12,'#fff7dd'));
 sprite('Lava','Dusk','Угасание',2,2,1,c=>{c.fillStyle='#0a0c20';c.fillRect(0,0,2,2)},'normal',0,0);
 Object.assign(entries.at(-1),{display:[1920,1080],pixelsPerUnit:2/1920,pixelsPerUnitXY:[2/1920,2/1080]});
 const sheet=canvas(14*104,11*320);
 for(let j=0;j<154;j++){
   const h=j+1;
   sheet.save();sheet.translate((j%14)*104+42,Math.floor(j/14)*320+314);sheet.scale(2,2);
   poly(sheet,[[14,0],[0,-9],[-8,-28],[-18,-h],[5,-h*.51],[19,-h*.83],[28,-20]],'#ff7906ce');
   poly(sheet,[[16,-3],[7,-14],[4,-h*.6],[20,-25]],'#ffe970');
   sheet.restore();
 }
 entry('Lava','Flame','Язык лавы',sheet.canvas,[42,314],[52,160],'normal',14,11);
 entries.at(-1).frameSelector='round(height) - 1, height > 1';
 sprite('Impact','FlashGlow','Вспышка',208,208,1,c=>light(c,[0,0],104,gold[2]),'additive');
 sprite('Impact','FlashStar','Ядро',96,96,2,c=>star(c,[0,0],48,'#fff'));
 sprite('Impact','ShardStar','Отблеск осколка',40,40,2,c=>star(c,[0,0],20,gold[0]));
 for(let j=0;j<2;j++){
   sprite('Impact','Ray'+j,'Луч '+(j+1),100,20,3,c=>poly(c,[[0,-10],[100,0],[0,9]],gold[j]),'normal',0,10);
 }
 for(let j=1;j<=3;j++){
   sprite('Impact','Shard'+j,'Осколок '+j,40,40,3,c=>poly(c,[[20,0],[-10,6.2],[-15,-2.8]],gold[j]));
 }
 const seq=(n,fn)=>Array.from({length:n},(_,j)=>fn(j));
 const emitters={
   drops:seq(82,j=>[j,686+rand(17+j)*76,rand(j*6)*775,60+80*rand(14+j),1+rand(3*j)*3,2+rand(j)*13]),
   embers:seq(166,j=>{
     const k=rand(6*j+3.1);return [j,657+rand(j)*198,.13+.28*k,rand(j*13),1.6+6*k,j%3?'StarGold':'StarWhite'];
   }),
   flames:seq(10,j=>[682+12*rand(39*j),266+j*67,rand(8+j)*3,33+rand(j)*66]),
   links:seq(32,j=>[j,j/31,Math.sin(j/31*Math.PI),.08*rand(j),rand(j)*32,(rand(j*53)-.5)*16]),
   chips:seq(28,j=>[j,j%4?'StoneChip':'GoldChip',rand(j)*.12,rand(j*43)-.5,265*rand(j+1)]),
   flash:seq(12,j=>[j%3?'Ray0':'Ray1',(j+.2)*Math.PI*2/12,31+rand(j)*51]),
   shards:seq(48,j=>[j,j*2.398,rand(j+19),rand(j*7+6)])
 };
 const motion={fps,fields:['time','phase','heat','fall','snap','throneTime'],emitters,clips:[]};
 const index=clips.map((m,k)=>{
   const number=k+1,frames=Math.ceil(m.duration*fps),title=m.title,duration=m.duration;
   const rows=seq(frames,i=>{
     const t=i/fps,{phase,heat,fall,snap,throneTime}=Battle.sample(m,t);
     const row=[t,phase,heat,fall,snap,throneTime];check(row.every(Number.isFinite),'Bad frame '+number+' / '+i);
     return row;
   });
   motion.clips.push({number,frames:rows});
   return {number,title,duration,frames};
 });
 const manifest={schema:1,canvas:[1920,1080],coordinates:'top-left, x right, y down',fps,
   frameFields:['x','y','width','height','sampleTimeSec'],order:'row-major',boardRect,
   poses:'motion.json',player:'replay.js',entries,grid,clips:index};
 return {manifest,motion,files};
}
async function verify({manifest,motion,urls}){
 const imgs={};
 function check(ok,msg){if(!ok)throw new Error(msg)}
 function context(w,h){
   const el=document.createElement('canvas');el.width=w;el.height=h;
   const c=el.getContext('2d',{willReadFrequently:true});c.lineJoin='round';c.lineCap='round';c.imageSmoothingQuality='high';return c;
 }
 let count=0;
 for(const e of manifest.entries){
   const i=new Image();i.src=urls[e.id];await i.decode();imgs[e.id]=i;
   check(i.width===e.atlas[0]&&i.height===e.atlas[1],e.id+' size');
   const c=context(i.width,i.height);c.drawImage(i,0,0);
   for(const [x,y,w,h] of e.frames){
     const data=c.getImageData(x,y,w,h).data;
     check(data.some((a,j)=>j%4===3&&a>5),'Empty frame '+e.id+' '+[x,y]);
     if(e.id.startsWith('Tile')){
       for(let d=0;d<w*h;d++)if(data[4*d+3]&&(d<w||d>=w*(h-1)||!(d%w)||d%w===w-1))throw Error('Clipped '+e.id);
     }
     count++;
   }
 }
 const {assemble,paint}=FireKitArena(manifest,motion,imgs);
 const reconstructed=assemble();
 function compare(a,b,x=0,y=0,w=a.canvas.width,h=a.canvas.height){
   const aa=a.getImageData(x,y,w,h).data,bb=b.getImageData(x,y,w,h).data;
   let sum=0;
   for(let j=0;j<aa.length;j++)sum+=Math.abs(aa[j]-bb[j]);
   return sum/aa.length;
 }
 const whole=context(...manifest.entries.find(e=>e.id==='Board').atlas);
 whole.drawImage(imgs.Board,0,0);
 const gridMAE=compare(whole,reconstructed.getContext('2d'));
 check(gridMAE<.5,'Grid reconstruction error '+gridMAE);
 const source=context(1920,1080),result=context(1920,1080);
 let comparisons=0,maxMAE=0,maxThroneMAE=0,maxLavaMAE=0;
 const nameToClip=[1,3,7,13],selected=[0,2.38,2,3.8];
 const sheet=context(1792,1470);
 sheet.fillStyle='#111320';sheet.fillRect(0,0,1792,1470);
 function label(str,x,y,size,color='#ffcd75',align='left'){
   sheet.textAlign=align;sheet.font='bold '+size+'px Segoe UI';sheet.fillStyle=color;sheet.fillText(str,x,y);
 }
 label('СЕРДЦЕ РАГНАРЁКА',30,54,34);
 label('ЭТАЖ 100    /    СЛОИ АРЕНЫ',1762,51,20,'#d9d4db','right');
 for(const [i,scene] of motion.clips.entries()){
   const m=clips[i],frames=scene.frames;
   check(m.title===manifest.clips[i].title&&frames.length===manifest.clips[i].frames,'Scene '+i);
   for(const [j,row] of frames.entries()){
     const t=j/manifest.fps,s=Battle.sample(m,t);
     check(motion.fields.every((name,index)=>Math.abs((index?s[name]:t)-row[index])<1e-8),'Sample '+j);
     if(j%45!==0&&j!==frames.length-1&&!((m.transition||m.final)&&j%6===0))continue;
     source.clearRect(0,0,1920,1080);result.clearRect(0,0,1920,1080);
     FireArena(source,imgs,t,s);paint(result,row,reconstructed);
     maxMAE=Math.max(maxMAE,compare(source,result));
     maxThroneMAE=Math.max(maxThroneMAE,compare(source,result,660,0,600,151));
     maxLavaMAE=Math.max(maxLavaMAE,compare(source,result,100,100,225,845));
     comparisons++;
   }
 }
 for(const [j,number] of nameToClip.entries()){
   const row=motion.clips[number-1].frames[Math.round(selected[j]*30)];
   const x=30+(j%2)*874,y=96+Math.floor(j/2)*531;
   label(['I    Пробуждение','II    Огненная корона','III    Рагнарёк','Победа    /    цепи оборваны'][j],x,y,22,'#fff0ce');
   result.clearRect(0,0,1920,1080);paint(result,row,reconstructed);
   sheet.drawImage(result.canvas,x,y+13,858,483);
 }
 label('ДЕТАЛИ И ЭФФЕКТЫ',30,1171,22);
 const examples=[
   ['Hall','Зал'],['Board','Сетка'],['Tile04','Базальт'],['ThroneLeft','Левая часть'],['ThroneRight','Правая часть'],
   ['LinkWide','Звено'],['LinkNarrow','Ребро'],['StoneChip','Обломок'],['GoldChip','Позолота'],['LavaBand','Зарево'],
   ['LavaGlow','Свет'],['Drop','Капля'],['StarGold','Искра'],['StarWhite','Искра'],['Flame','Лава',82],
   ['FlashGlow','Вспышка'],['FlashStar','Ядро'],['Ray0','Луч'],['Shard2','Осколок'],['Dusk','Сумерки']
 ];
 for(const [j,[id,name,k=0]] of examples.entries()){
   const e=manifest.entries.find(e=>e.id===id);
   const [sx,sy,sw,sh]=e.frames[k],x=30+j%10*174,y=1191+130*Math.floor(j/10);
   sheet.fillStyle='#28283a';sheet.beginPath();sheet.roundRect(x,y,166,121,8);sheet.fill();
   let w=sw,h=sh;
   if(id==='LavaBand'||id==='Dusk'){w=108;h=66}
   const scale=Math.min(142/w,76/h);
   sheet.drawImage(imgs[id],sx,sy,sw,sh,x+83-w*scale/2,y+46-h*scale/2,w*scale,h*scale);
   label(name,x+83,y+108,16,'#ede7e5','center');
 }
 const verification={sprites:manifest.entries.length,frames:count,samples:motion.clips.reduce((s,m)=>s+m.frames.length,0),
   comparisons,gridMAE,maxMAE,maxThroneMAE,maxLavaMAE};
 check(maxMAE<1&&maxThroneMAE<4&&maxLavaMAE<4,'Replay mismatch '+JSON.stringify(verification));
 return {verification,sheet:sheet.canvas.toDataURL('image/webp',.94).split(',')[1]};
}

async function main(){
 const browser=await chromium.launch({channel:process.env.BROWSER_CHANNEL||'msedge',args:['--disable-gpu']});
 try{
   const page=await browser.newPage();
   for(const p of sources){
     let content=read(p).toString('utf8');
     if(p==='../../arena.js'){
       // Only the in-memory copy gets the optional isolated-tile pass.
       for(const [from,to] of [
         ['function tiles(){','function tiles(only=0,x0=0,y0=0){'],
         ['canvas.width=2424;canvas.height=1580;','canvas.width=only?288:2424;canvas.height=only?196:1580;'],
         ['c.scale(2,2);','c.translate(-x0,-y0);c.scale(2,2);'],
         ['const n=1+x+y*11;','const n=1+x+y*11;if(only&&only!==n)continue;'],
         ['window.FireArena=environment;','window.FireTiles=tiles;window.FireArena=environment;']
       ]){
         assert(content.includes(from),'Arena bindings have changed. Check '+from);
         content=content.replace(from,to);
       }
     }
     await page.addScriptTag({content});
   }
   const {manifest,motion,files}=await page.evaluate(generate,{Hall:artUri('../../Art/Hall.png'),Throne:artUri('../../Art/Throne.png')});
   assert.equal(manifest.clips.length,13);
   assert.equal(manifest.grid.length,88);
   assert.equal(new Set(manifest.entries.map(e=>e.id)).size,manifest.entries.length);
   for(const [file,data] of Object.entries(files)){
     // Lossless compression. Keep the two original throne halves in straight alpha.
     const half=/Throne(Left|Right)\.png$/.exec(file);
     const image=half?sharp(read('../../Art/Throne.png')).extract({
       left:half[1]==='Left'?0:887,top:0,width:887,height:887
     }):sharp(Buffer.from(data,'base64'));
     write(file,await image.png({compressionLevel:9,adaptiveFiltering:!!half}).toBuffer());
   }
   write(manifest.poses,JSON.stringify(motion)+'\n');
   for(const e of manifest.entries)e.sha256=hash(e.file);
   manifest.sources=Object.fromEntries([...sources,manifest.poses].map(p=>[p,hash(p)]));
   const urls=Object.fromEntries(manifest.entries.map(e=>[e.id,artUri(e.file)]));
   const {verification,sheet}=await page.evaluate(verify,{manifest,motion:JSON.parse(read(manifest.poses)),urls});
   manifest.verification=verification;
   write('manifest.json',JSON.stringify(manifest,null,2)+'\n');
   write('Overview.webp',Buffer.from(sheet,'base64'));
   console.log(verification);
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
