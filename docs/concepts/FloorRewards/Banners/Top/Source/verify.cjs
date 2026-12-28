'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {PNG}=require('pngjs'),{pathToFileURL}=require('node:url'),{chromium}=require('playwright');
const kit=path.resolve(__dirname,'..').replaceAll('\\','/')+'/';
const raw=f=>fs.readFileSync(kit+f),json=f=>JSON.parse(raw(f)),png=f=>PNG.sync.read(raw(f));
const {sprites,pages}=json('Atlas.json'),layout=json('Layout.json');
function files(){
 const sheets=Object.fromEntries(pages.map(p=>[p.file,png(p.file)]));
 let vectors=0,packed=0,slices=0;
 function checkImage(id,img,w,h){
  assert.deepEqual([img.width,img.height],[w,h],id);
  let min=255,max=0;
  for(let i=3;i<img.data.length;i+=4){min=Math.min(min,img.data[i]);max=Math.max(max,img.data[i])}
  assert(max>0&&(min<255||id==='rule/name'),id+' empty or opaque');
 }
 for(const [id,a] of Object.entries(sprites)){
   const img=png('PNG/'+id+'.png');
   checkImage(id,img,a.w,a.h);
   if(a.svg){
    const svg=raw('SVG/'+id+'.svg').toString();
    assert(svg.includes('<svg')&&!/<text[ >]/.test(svg),id);
    vectors++;
   }
   if(a.borderLTRB){
    const [l,t,r,b]=a.borderLTRB;
    assert(l+r<a.w&&t+b<a.h&&Math.min(l,t,r,b)>=0,id);slices++;
   }
   if(!a.atlas)continue;
   const page=sheets[a.atlas],[x,y,w,h]=a.rect;
   assert.deepEqual(a.unityRect,[x,page.height-y-h,w,h]);
   assert(x>=4&&y>=4&&x+w+4<=page.width&&y+h+4<=page.height,id);
   const area=new PNG({width:w,height:h});
   PNG.bitblt(page,area,x,y,w,h,0,0);
   assert(area.data.equals(img.data),id);
   packed++;
 }
 assert.equal(packed,pages.reduce((s,page)=>s+page.count,0));
 for(const [id,[w,h]] of Object.entries(layout.blankPixels))checkImage(id,png('Blanks/'+id+'.png'),w,h);
 for(const [size,lines] of Object.entries(layout.links)){
  assert.equal(+size,lines.length);
  for(const {rect,prefix,anchor,cubic}of lines){
   assert.deepEqual(anchor,cubic.at(-1),prefix);
   for(const suffix of ['wood','mint','amber']){
    const id=prefix+'-'+suffix,a=sprites[id];
    assert.deepEqual([a.w,a.h],rect.slice(2).map(n=>n*a.pixelsPerUnit),id);
    assert(raw('PNG/'+id+'.png').equals(raw('../../../TalentTree/Ash/PNG/'+id+'.png')),id);
   }
  }
 }
 for(const o of layout.offers){
  for(const id of [o.icon,o.scope,o.bow,'type/'+o.type,'label/'+o.material].filter(Boolean))assert(sprites[id],id);
 }
 console.log({sprites:Object.keys(sprites).length,vectors,packed,slices,blanks:Object.keys(layout.blankPixels).length,offers:layout.offers.length});
}
async function test(){
 files();
 if(process.argv.includes('--files'))return;
 const browser=await chromium.launch({channel:'msedge',headless:true});
 const page=await browser.newPage({viewport:{width:1600,height:900},deviceScaleFactor:1});
 const errors=[];
 page.on('requestfailed',r=>errors.push(r.url()));
 page.on('pageerror',e=>errors.push(e.message));
 const viewport=(width,height)=>page.setViewportSize({width,height});
 const open=async(q='')=>{await page.goto(pathToFileURL(kit+'index.html').href+q);await page.evaluate(()=>ready)};
 try{
  {
await viewport(1600,900);await open('?capture');await page.mouse.move(0,0);
 const report=await page.evaluate(async()=>{
  const results={deals:0,buttons:0,probes:0,min:100},errors=[],seen=new Set(),ids=new Set(),all=new Map();
  const fail=(...values)=>errors.push(values);
  const rect=el=>el.getBoundingClientRect();
  const overlaps=(a,b)=>Math.min(a.right,b.right)-Math.max(a.left,b.left)>.9&&Math.min(a.bottom,b.bottom)-Math.max(a.top,b.top)>.9;
  const hit=(el,btn)=>{const a=rect(el);return document.elementFromPoint(a.x+a.width/2,a.y+a.height/2)?.closest('button')===btn};
  function verify(el,t){
   const key=state.deal+' '+t.id,btn=rect(el);
   seen.add(t.sourceId);ids.add(t.id);
   if(btn.left<0||btn.right>1600||btn.top<0||btn.bottom>900)fail(key,'outside');
   const parts=['.mark-kind','.mark-scope','.name','.quality','.notes','.cta','.effect','.description','.art'].map(s=>el.querySelector(s));
   for(const a of parts){
    const rb=rect(a),text=a.textContent.trim();
    if(!hit(a,el))fail(key,'hit '+a.className);
    if(a.matches('.mark-kind,.mark-scope')){
     for(const b of parts)if(b!==a&&overlaps(rb,rect(b)))fail(key,a.className+' vs '+b.className);
     const label=rect(a.lastElementChild);
     if(rb.left<btn.left||rb.right>btn.right||rb.right-label.right<4||label.left<rb.left)fail(key,'tag clip',text);
    }
    if(!text||!a.matches('.effect,.description,.name,.notes'))continue;
    const px=parseFloat(getComputedStyle(a).fontSize);
    results.min=Math.min(px,results.min);
    if(a.scrollWidth>a.clientWidth+1||a.scrollHeight>a.clientHeight+Math.ceil(px*.14))fail(key,'overflow',text,px,a.scrollWidth-a.clientWidth,a.scrollHeight-a.clientHeight);
    const range=document.createRange();range.selectNodeContents(a);const r=range.getBoundingClientRect();
    if(r.left<btn.left||r.right>btn.right||r.top<rb.top-4||r.bottom>rb.bottom+5)fail(key,'outside text',text,px,rb.top-r.top,r.bottom-rb.bottom);
   }
   if(el.querySelectorAll('.stars img').length!==t.level)fail(key,'stars');
   if(t.path!==true&&t.type==='path')fail(key,'type');
   if(el.querySelector('.mark-kind').textContent.trim()!==kindText[t.type])fail(key,'kind');
   for(const img of el.querySelectorAll('img'))if(!img.complete||!img.naturalWidth)fail(key,'missing '+img.src);
   all.set(t.id,{type:t.type,art:t.sourceId,owner:t.owner,key:t.scope});
  }
  for(let d=0;d<bannerStudy.samples.length;d++)for(let r=0;r<=(bannerStudy.samples[d].next?1:0);r++){
   Object.assign(state,{deal:d,rolled:!!r,focus:0,choice:null,inspect:false,healed:false});selectStyle(0);await settled();
   results.deals++;
   const cards=hand();
   const banner=rect(document.querySelector('.banner'));
   for(const mark of document.querySelectorAll('.mark-kind'))if(overlaps(banner,rect(mark)))fail(d,'banner vs label');
   for(const action of document.querySelectorAll('.action'))if(!hit(action,action))fail(d,'action '+action.innerText);
   for(const card of document.querySelectorAll('.reward')){
    verify(card,cards[card.dataset.pick]);results.buttons++;
   }
  }
  const opts=[...swap.options].slice(1);
  // All ranks and all rewards in a four-card and six-card hand.
  for(const d of [0,6]){
   state.deal=d;reset();
   for(const opt of opts){
    swap.value=opt.value;
    draw();
    const card=document.querySelector('.reward');
    await Promise.all([...card.querySelectorAll('img')].map(i=>i.decode()));
    verify(card,hand()[0]);results.probes++;
   }
  }
  return {...results,ids:ids.size,art:seen.size,problems:errors.length,examples:errors.slice(0,10)};
 });
 console.log(JSON.stringify(report));
 assert(!report.problems,'layout');
  }
  {
await viewport(1440,930);await open();page.setDefaultTimeout(7500);
 const b=s=>page.locator(s),click=s=>b(s).first().click(),current=()=>page.evaluate(()=>({...state,items:hand().map(t=>t.id)}));
 assert.equal(await b('#game svg').count(),0);
 await click('#before');assert(await b('#filters').isVisible());
 assert.equal(await b('#swap option').count(),1+layout.offers.filter(o=>o.type!=='path').length);
 await b('#swap').selectOption({label:'Заточка'});assert.equal((await current()).items[0],'edge');
 await click('#parts input[value="icons"]');assert.equal(await b('.art').first().isVisible(),false);
 await click('#restore');assert(await b('.art').first().isVisible());
 for(const key of ['text','icons','tags','tier','medal','light','trim','cloth','cta']){
  await click('#parts input[value="'+key+'"]');
  assert(await b('#game').evaluate((el,key)=>el.classList.contains('no-'+key),key));
  await click('#parts input[value="'+key+'"]');
 }
 await click('#reset');assert.equal((await current()).items[0],'riposte2');
 await click('#before');assert(!(await b('#filters').isVisible()));
 await page.keyboard.press('2');assert(await b('#game.no-text').count());
 await page.keyboard.press('3');assert(!(await b('.mark-kind').first().isVisible()));
 await page.keyboard.press('1');assert(await b('.mark-kind').first().isVisible());
 await click('.inspect');assert.equal(await b('.reward').count(),0);assert(await b('.back').isVisible());
 await click('.back');assert.equal((await current()).items[0],'riposte2');
 await click('.reward');
 assert.equal((await current()).choice,0);assert.equal(await b('.claimed').count(),1);assert.equal(await b('button.reward:disabled').count(),4);
 await click('.undo');assert.equal((await current()).choice,null);
 await b('#deal').selectOption('6');const full=await current();
 await click('.roll');assert.notDeepEqual((await current()).items,full.items);assert.equal((await current()).items.at(-1),'roger');assert.equal(await b('.roll').count(),0);
 await click('.inspect');await page.keyboard.press('Escape');
 assert.equal((await current()).inspect,false);assert.equal((await current()).rolled,true);
 await click('#reset');assert.deepEqual((await current()).items,full.items);
 await b('#deal').selectOption('7');
 const health=await current();await click('.heal');assert.equal(await b('.heal').count(),0);
 assert.deepEqual((await current()).items,health.items);assert((await current()).healed);
 await b('#deal').selectOption('10');assert.equal(await b('.stars').count(),0);assert.equal(await b('.notes.warn').count(),1);assert(await b('#swap').isDisabled());
 await b('#deal').selectOption('11');assert.equal(await b('.reward').count(),2);
 await b('#deal').selectOption('1');await click('#reset');
 await page.keyboard.press('ArrowRight');await page.keyboard.press('Enter');assert.equal((await current()).choice,1);
 await page.keyboard.press('Escape');
 const img=await b('.tall').first().boundingBox(),stage=await b('#stage').boundingBox();
 await page.mouse.move(img.x+100,img.y+100);await page.mouse.down();await page.mouse.move(stage.x+3,stage.y+stage.height*.66,{steps:5});await page.mouse.up();
 assert.equal((await current()).choice,null);assert(await b('.offers').isVisible());
 await page.mouse.click(stage.x+3,stage.y+stage.height*.66);assert.equal((await current()).choice,null);assert(await b('.offers').isVisible());
 for(const [w,h]of [[1920,1080],[1366,768],[1024,768],[768,460],[390,844],[320,580]]){
  await viewport(w,h);
  for(const first of [true,false]){
   await click('#before');
   await page.waitForFunction(()=>Math.abs($('stage').clientWidth-$('game').getBoundingClientRect().width)<2);
   const sw=await page.evaluate(()=>document.documentElement.scrollWidth);assert(sw<=w+1,'overflow '+w+' '+sw);
  }
 }
 console.log('Layer controls, states, selection, background, keyboard, inspect, reroll and scaling OK');
  }
  {
await viewport(1920,1080);await open('?capture');await page.mouse.move(0,0);
 for(const [d,file]of [[0,'Assembly'],[6,'Compact'],[11,'Paths'],[5,'Trio']]){
  await page.evaluate(async d=>{state.deal=d;reset();await settled();await settled()},d);
  const target=png(file+'.png');
  const actual=PNG.sync.read(await page.screenshot());
  let error=0;
  for(let i=0;i<actual.data.length;i++)error+=Math.abs(target.data[i]-actual.data[i]);
  const avg=error/actual.data.length;
  assert(avg<.2,`${file} changed (mean difference ${avg})`);
  console.log(file,avg);
 }
  }
 }finally{await browser.close()}
 assert.deepEqual(errors,[]);
}
test().catch(err=>{console.error(err);process.exit(1)});
