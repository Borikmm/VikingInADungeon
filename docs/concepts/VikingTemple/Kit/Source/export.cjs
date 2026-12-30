'use strict';
// Run with Node.js, sharp and Playwright. No installation inside the Unity project.
const fs=require('node:fs'),path=require('node:path'),{pathToFileURL}=require('node:url');
const assert=require('node:assert/strict');
const sharp=require('sharp'),{chromium}=require('playwright');
const kit=path.resolve(__dirname,'..'),base=path.resolve(kit,'..');
const file=rel=>path.join(kit,rel);
function save(rel,bytes){
 const p=file(rel);
 fs.mkdirSync(path.dirname(p),{recursive:true});
 fs.writeFileSync(p,bytes);
}
const json=(name,data)=>save(name,JSON.stringify(data,null,2)+'\n');
const sprites={};
let page;
async function draw(id,w,h,body,box=[0,0,w,h],scale=1){
 assert(!sprites[id],id);
 const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${w*scale}" height="${h*scale}" viewBox="${box.join(' ')}">${body}</svg>\n`;
 const meta={png:`PNG/${id}.png`,svg:`SVG/${id}.svg`,width:w*scale,height:h*scale,scale,box};
 save(meta.svg,svg);
 save(meta.png,await sharp(Buffer.from(svg)).png({palette:false}).toBuffer());
 sprites[id]=meta;
}
async function capture(){
 await page.goto(pathToFileURL(path.join(base,'index.html')).href);
 await page.evaluate(()=>document.fonts.ready);
 await page.addStyleTag({content:'main{width:100%;padding:0;max-width:none} header,footer{display:none} #viewport{border-radius:0}'});
 const parts=await page.evaluate(()=>{
  scene='hub';render();
  stage.querySelector('[data-act="open"]').remove();
  return {
   glow:defs()+ring(320,320,320,'@light'),
   ground:defs()+'<ellipse cx="180" cy="32" rx="180" ry="32" fill="url(#shade)"/>',
   sparks:a(12,i=>star(288+Math.cos(i*Math.PI/6)*263,260+Math.sin(i*Math.PI/6)*232,13+7*(i%2),'#fff79d')),
   spark:star(20,22,20,'#fff79d')
  };
 });
 await draw('fx/glow',640,640,parts.glow);
 await draw('fx/sparks',576,520,parts.sparks);
 await draw('fx/spark',40,44,parts.spark);
 await draw('fx/ground',360,64,parts.ground);
 const shot=await page.locator('#stage').screenshot();
 save('Reference/Hub.webp',await sharp(shot).webp({quality:96}).toBuffer());
 await page.evaluate(()=>{scene='temple';setLevel(3)});
}
async function reference(){
 for(let n=0;n<6;n++){
  await page.evaluate(n=>{scene='temple';setLevel(n)},n);
  await page.evaluate(async()=>{await Promise.all([...new Set([...stage.querySelectorAll('image')].map(e=>e.getAttribute('href')))].map(src=>{let i=new Image();i.src=src;return i.decode()}))});
  const shot=await page.locator('#stage').screenshot();
  save('Reference/Level'+n+'.webp',await sharp(shot).webp({quality:94}).toBuffer());
 }
 await page.evaluate(()=>setLevel(3));
}

// Build unlabelled components from the very same SVG helpers as the approved mock-up.
async function exportVectors(){
 const data=await page.evaluate(()=>{
  const parts=[],sets={};
  const gradients=document.createElementNS('http://www.w3.org/2000/svg','svg');
  gradients.innerHTML=defs();
  function add(name,w,h,body,ox=0,oy=0,scale=2){
   const needed=[...gradients.querySelector('defs').children].filter(el=>body.includes(`url(#${el.id})`)).map(el=>el.outerHTML).join('');
   parts.push([name,w,h,(needed?'<defs>'+needed+'</defs>':'')+body,[ox,oy,w,h],scale]);
  }
  function frame(name,w,h,fill,border,r,th){
   const layers=panel(0,0,w,h,fill,border,r,th).match(/<path[^>]+>/g);
   const fit=w>1000?1:2;
   const box=[w+12,h+16];
   const group=sets[name]={size:[w,h],offset:[-6,-6],layers:[],slice:[r+12,r+16,r+12,r+12]};
   layers.forEach((value,i)=>{
    const part=name+'-'+['shadow','rim','fill','inlay'][i];
    group.layers.push(part);
    add(part,...box,value,-6,-6,fit);
   });
   add('blanks/'+name,...box,layers.join(''),-6,-6,fit);
  }
  frame('window/timber',1806,870,'@oakWood','@gold',47,10);
  frame('window/lining',1758,824,'@frame','@copper',32,6);
  add('window/hatch',1704,815,rect(0,0,1704,815,'@stripes',20),0,0,1);
  add('window/bolt',30,30,stud(15,15,11));
  add('window/rivet',22,22,stud(11,11,7));
  add('window/rail',3,736,rect(0,0,3,736,'@gold'));
  frame('header/banner',690,117,'@red','@gold',26,8);
  add('header/stripes',666,90,path(cut(0,0,666,90,17),'@stripes'));
  const wing=path('M286 -39H475L440 1 472 49H304L289 22Z','@red','#140b16',6)+
    path('M305 -32H458L431 1 457 42H305','none','@gold',4);
  const fold=path('M319 43L347 64V37Z','#401219','#260e14',4);
  add('header/tail',200,112,wing,281,-44);
  add('header/fold',200,112,fold,281,-44);
  frame('header/coins',228,83,'@dark','@gold',24,5);
  frame('header/gems',151,83,'@dark','@gold',24,5);
  for(const [id,w,h,r,c1,c2] of [['till',114,52,8,'#71401d','#35251d'],['stones',95,50,9,'#165e9b','#122753']]){
   const gradient='<defs><linearGradient id="tint" x2="0" y2="1"><stop stop-color="'+c1+'"/><stop offset="1" stop-color="'+c2+'"/></linearGradient></defs>';
   add('header/'+id,w,h,gradient+rect(0,0,w,h,'@tint',r));
  }
  frame('view/label',351,68,'@red','@gold',21,5);
  const arch=sceneArt(0,0,659,753,579,466).match(/<clipPath id="land"><path d="([^"]+)"/)[1];
  function archPart(name,body,clip=false){
   const mask=`<clipPath id="arch"><path d="${arch}"/></clipPath>`;
   add('view/'+name,691,785,clip?mask+`<g clip-path="url(#arch)">${body}</g>`:body,-16,-16,1);
  }
  archPart('back',path(arch,'#1b1319','#140c15',26));
  archPart('rim',path(arch,'#211720','@gold',18));
  archPart('wood',path(arch,'none','#603219',9));
  archPart('mask',path(arch,'#fff'));
  archPart('edge',path(arch,'none','@gold',4));
  archPart('dusk',rect(0,0,659,753,'@horizon',0,'none',0,'opacity=".34"'),true);
  archPart('stars',sparkles(6,44,647,753*.66,28),true);
  archPart('mist',rect(0,549,659,208,'@horizon'),true);
  add('stone/base',84,84,diamond(42,42,38,'#0e0b15','#2e160b',3));
  for(const [name,edge,center] of [['open','@gold','@amber'],['closed','#887978','@dark']]){
   const rim=diamond(42,42,35,edge,'#26160e',2),face=diamond(42,42,29,center,'#371706',2);
   add(`stone/${name}-rim`,84,84,rim);
   add(`stone/${name}-face`,84,84,face);
   add('blanks/stone/'+name,84,84,diamond(42,42,38,'#0e0b15','#2e160b',3)+rim+face);
  }
  add('stone/glow',128,128,ring(64,64,62,'@light'));
  add('stone/focus',88,88,diamond(44,44,40,'none','#fff4ba',4));
  add('stone/glint',18,18,star(9,9,7,'#ffffce'));
  add('mark/lock',42,50,padlock(21,25));
  add('mark/check',50,50,tick(25,25,21));
  add('mark/info',40,40,ring(20,20,17,'@dark','@gold',3));
  add('mark/number',52,52,diamond(26,26,22,'@frame','@gold',3));
  add('mark/glint',36,36,star(18,18,15));
  for(const [state,fill,edge,tint,ringEdge] of [
   ['owned','@owned','#5ea990','@green','#aeda72'],
   ['next','@red','@gold','@level','@gold'],
   ['locked','@locked','#6f6070','@dark','@gold']
  ]){
   for(const h of [139,162]){
    const tall=h===162?'-tall':'';
    frame('row/'+state+tall,956,h,fill,edge,21,state==='next'?7:4);
    if(state==='next')add('row/stripes'+tall,936,h-20,path(cut(0,0,936,h-20,15),'@stripes'));
   }
   add('mark/'+state,116,116,ring(58,58,50,tint,ringEdge,4));
  }
  add('mark/base',116,116,ring(58,58,55,'#14111d','#21130c',2));
  add('mark/edge',116,116,ring(58,58,44,'none','#fce0a55c',1.8));
  for(const [name,w,h] of [['raise',232,57],['buy',379,96]]){
   frame('button/'+name,w,h,'@amber','@gold',20,6);
   add('button/'+name+'-sheen',w,h,path(cut(12,10,w-24,h*.40,9),'#ffffff33'));
  }
  frame('button/cancel',379,96,'@dark','@gold',20,6);
  frame('dialog/purchase',1048,556,'@frame','@gold',48,9);
  frame('dialog/message',870,125,'@dark','@gold',22,6);
  frame('hint/frame',760,422,'@frame','@gold',30,7);
  add('hint/arrow',44,56,path('M3 28l37 -25v50Z','@gold','#271208',3));
  add('hint/head',734,115,path(cut(3,3,728,109,17),'@dark','@copper',2));
  add('hint/rule',668,2,rect(0,0,668,2,'@gold'));
  for(const [name,color] of [['window','#100913a1'],['confirm','#030510ba'],['upgrade','#00091189']])
    add('veil/'+name,8,8,rect(0,0,8,8,color),0,0,1);
  return {parts,sets};
 });
 for(const args of data.parts)await draw(...args);
 return data.sets;
}

async function exportPaint(){
 const images={
  'view/landscape':'sun.webp','window/tavern':'hall.webp','header/disc':'i-sun.png','header/close':'cross.png',
  'header/coin':'../../HubInventory/Banners/Icons/coin.png','header/gem':'../../Tooltips/Forge/PNG/wallet/gem.png'
 };
 for(let i=0;i<6;i++)images['stages/'+i]=`sun${i}.png`;
 ['cards','reroll','cheat-death','thunder','blessings'].forEach((id,i)=>images['gift/'+(i+1)]=`i-${id}.png`);
 for(const [id,filename] of Object.entries(images)){
  const source=path.resolve(base,'Art',filename);
  const external=filename.startsWith('../')||filename.endsWith('.webp');
  const png=external?'PNG/'+id+'.png':'../Art/'+filename;
  if(external)save(png,await sharp(source).ensureAlpha().png().toBuffer());
  const {width,height}=await sharp(source).metadata();
  sprites[id]={png,width,height,sourcePixels:true};
 }
 const landscape=await sharp(file(sprites['view/landscape'].png)).resize(659,889,{fit:'fill'}).png().toBuffer();
 const mask=await sharp(file(sprites['view/mask'].png)).extend({bottom:120,background:'#00000000'}).png().toBuffer();
 const blank=await sharp({create:{width:691,height:905,channels:4,background:'#00000000'}})
   .composite([{input:landscape,top:16,left:16},{input:mask,blend:'dest-in'}]).png().toBuffer();
 save('PNG/view/sky.png',await sharp(blank).extract({left:0,top:0,width:691,height:785}).png().toBuffer());
 sprites['view/sky']={png:'PNG/view/sky.png',width:691,height:785,scale:1,box:[-16,-16,691,785]};
}
// PNG atlas pages use the native bounds, with four duplicated pixels on each side.
async function atlas(){
 const pages=[],size=2048,pad=4;
 const wanted=Object.keys(sprites).filter(id=>id.startsWith('stages/')||id.startsWith('gift/')||
   /^(header\/(disc|close|coin|gem)$|mark\/|stone\/|fx\/)/.test(id));
 for(const category of ['Stages','Icons']){
  const ids=wanted.filter(id=>id.startsWith('stages/')===(category==='Stages'));
  ids.sort((a,b)=>sprites[b].height-sprites[a].height);
  const pixels=Buffer.alloc(size*size*4),entries={};
  const shelves=[];let total=0;
  for(const id of ids){
   const {width:w,height:t,png}=sprites[id];
   let row=shelves.find(r=>r.x+w+pad*2<=size&&t+pad*2<=r.h);
   if(!row){row={x:0,y:total,h:t+pad*2};shelves.push(row);total+=row.h}
   const {x,y}=row;
   const l=x+pad,top=y+pad;
   const src=await sharp(file(png)).ensureAlpha().raw().toBuffer();
   for(let j=-pad;j<t+pad;j++){
    const sy=Math.max(0,Math.min(t-1,j));
    const dst=((top+j)*size+l)*4,offset=sy*w*4;
    src.copy(pixels,dst,offset,offset+w*4);
    for(let k=1;k<=pad;k++){
     src.copy(pixels,dst-k*4,offset,offset+4);
     src.copy(pixels,dst+(w-1+k)*4,offset+(w-1)*4,offset+w*4);
    }
   }
   entries[id]={topLeft:[l,top,w,t],unity:[l,size-top-t,w,t],pivot:id.startsWith('stages/')?[.5,0]:[.5,.5]};
   row.x+=w+pad*2;
  }
  assert(total<=size,category+' height '+total);
  const png=category+'.png';
  save('Atlas/'+png,await sharp(pixels,{raw:{width:size,height:size,channels:4}}).png().toBuffer());
  pages.push({png,width:size,height:size,entries});
 }
 json('Atlas/Atlas.json',{padding:pad,coordinates:'x,y,width,height. topLeft refers to the upper left, unity to the lower left. Pivot is normalized from the lower left.',pages});
}
async function manifest(sets){
 const compose=require('./assemble.js');
 const gifts=await page.evaluate(()=>gifts);
 const data={sprites,sets,gifts};
 sprites['reference/hub']={png:'Reference/Hub.webp',width:1920,height:1080,previewOnly:true};
 json('Sprites.json',{sprites,sets});
 save('Source/catalog.js','// Generated by export.cjs for offline use.\nconst catalog='+JSON.stringify(data)+';\n');
 const sample=compose(data,3);
 const overlay=mode=>compose(data,3,3,mode).layers.filter(l=>l.group==='overlay');
 const item={canvas:[1920,1080],coordinates:'rect = left, top, width, height in canvas units. Text center = x, y. Read layers back to front. Last hit wins. Examples only, load localized text and prices at runtime.',
  source:'Sprites.json',motion:'Motion/Motion.json',stages:[0,1,2,3,4,5].map(level=>({
   level,window:compose(data,level).layers.find(l=>l.id==='stages/'+level).rect,
   hub:compose(data,level,level,'hub').layers.find(l=>l.id==='stages/'+level).rect
  })),
  profile:{hubBase:[960,775],windowBase:[446.5,796],pivot:[0.5,0],widthFactor:1.18,frameScale:[.7,.78,.85,.9,.95,1]},
  views:{level3:sample,level3LookingAt1:compose(data,3,1).layers.filter(l=>['levels','temple'].includes(l.group)),
  level3Hub:compose(data,3,3,'hub'),rank1:overlay('hint'),message:overlay('message'),confirm4:overlay('confirm'),confirmHits:compose(data,3,3,'confirm').hits,
  lockedTall:compose(data,0).layers.filter(l=>l.id?.startsWith('row/locked-tall')),
  availableTall:compose(data,2).layers.filter(l=>l.id?.startsWith('row/next-tall'))},
  shadows:{heavy:{dx:0,dy:6,blur:3,color:'#170808',alpha:.82},small:{dx:0,dy:3,blur:2.5,color:'#05040f',alpha:.9}},
  fonts:{normal:'Nunito 900',body:'Segoe UI 650 (mock only)',numeral:'Georgia bold (mock only)'},
  input:{stone:[86,86],hover:1.13,press:.93,help:1.25,readOnlyPreview:true,reset:['leave','touchend','blur','cancel','Escape'],lockedPreview:false,swapMs:0,toastMs:1600}
 };
 json('Layout.json',item);
 console.log('Sprites',Object.keys(sprites).length-1,'frames',Object.keys(sets).length,'sample layers',sample.layers.length);
}
async function sampleSheet(){
 await page.goto(pathToFileURL(file('index.html')).href);
 const images=await page.evaluate(()=>{
  function asset(id){return catalog.sprites[id].png}
  const icons=['Щедрая награда','Новый выбор','Обман смерти','Гнев Тора','Мощь храма'];
  function item(id,label){return `<figure><img src="${asset(id)}"><figcaption>${label}</figcaption></figure>`}
  return [
   Array.from({length:6},(_,n)=>item('stages/'+n,['0','I','II','III','IV','V'][n])).join(''),
   icons.map((label,i)=>item('gift/'+(i+1),label)).join(''),
   [['blanks/stone/open','Ромб'],['blanks/stone/closed','Основа'],['mark/lock','Замок'],['mark/check','Получено'],['mark/info','Справка'],['header/disc','Солнце'],['header/close','Выход'],['stone/glow','Ореол'],['fx/spark','Искра'],['fx/sparks','Разлёт']].map(([id,label])=>item(id,label)).join('')
  ];
 });
 await page.setViewportSize({width:1552,height:890});
 await page.setContent(`<meta charset="utf-8"><style>
 @font-face{font-family:Nunito;src:url('../../../../Assets/Resources/Fonts/Nunito-900.ttf');font-weight:900}*{box-sizing:border-box}body{margin:0;padding:24px 40px;background:#19141e;color:#ffeccb;font:900 22px Nunito}
 article{display:flex;justify-content:space-between;align-items:center;margin-bottom:12px}
 b{font-size:33px}small{color:#fac363;letter-spacing:1px}h2{font-size:21px;color:#edb566;margin:22px 0 12px}
 main{display:flex;gap:14px}figure{margin:0;flex:1;background:linear-gradient(20deg,#312331,#272637);border:1px solid #553d3e;border-radius:14px;text-align:center;padding:11px 6px}
 img{width:205px;height:214px;object-fit:contain;object-position:center bottom;filter:drop-shadow(0 5px 5px #14070b88)}
 figcaption{margin-top:5px}.icons img{height:137px}.marks img{width:94px;height:84px;object-position:center}.marks figcaption{font-size:17px}
 </style>
 <article><b>Храм викингов · Солнечный чертог</b><small>UI-08 &nbsp; / &nbsp; Избранные детали</small></article>
 <h2>Здание в хабе и в окне</h2><main>${images[0]}</main>
 <h2>Пять даров</h2><main class="icons">${images[1]}</main>
 <h2>Управление и эффекты</h2><main class="marks">${images[2]}</main>`);
 await page.evaluate(async()=>{await document.fonts.ready;await Promise.all([...document.images].map(i=>i.decode()))});
 const buf=await page.screenshot({fullPage:true});
 save('Reference/Sprites.webp',await sharp(buf).webp({quality:95}).toBuffer());
}
(async()=>{
 const browser=await chromium.launch({channel:process.env.BROWSER_CHANNEL||'msedge',headless:true,args:['--disable-gpu']});
 try{
  page=await browser.newPage({viewport:{width:1920,height:1080}});
  page.on('pageerror',err=>{throw err});
  await capture();
  await reference();
  const sets=await exportVectors();
  await exportPaint();
  await atlas();
  await manifest(sets);
  await sampleSheet();
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
