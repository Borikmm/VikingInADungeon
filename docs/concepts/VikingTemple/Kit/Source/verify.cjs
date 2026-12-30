'use strict';
const fs=require('node:fs'),path=require('node:path'),{pathToFileURL}=require('node:url');
const assert=require('node:assert/strict');
const sharp=require('sharp'),{chromium}=require('playwright');
const kit=path.resolve(__dirname,'..'),file=name=>path.resolve(kit,name);
const read=name=>JSON.parse(fs.readFileSync(file(name)));
const {sprites,sets}=read('Sprites.json');
const compose=require('./assemble.js');
async function files(){
 let count=0;
 for(const [id,s] of Object.entries(sprites)){
  if(s.svg){
   const src=fs.readFileSync(file(s.svg),'utf8');
   assert(!/<(?:text|image)\b/.test(src),s.svg);
   for(const [,key] of src.matchAll(/url\(#(.*?)\)/g))assert(src.includes('id="'+key+'"'),id);
  }
  const m=await sharp(file(s.png)).metadata();
  assert(m.width===s.width&&m.height===s.height,id);
  if(s.previewOnly)continue;
  assert(m.hasAlpha,id);count++;
 }
 const atlas=read('Atlas/Atlas.json');
 let slices=0;
 for(const pg of atlas.pages){
  const pixels=await sharp(file('Atlas/'+pg.png)).ensureAlpha().raw().toBuffer();
  for(const [id,v] of Object.entries(pg.entries)){
   const [x,y,w,h]=v.topLeft,buf=await sharp(file(sprites[id].png)).ensureAlpha().raw().toBuffer();
   assert.deepEqual(v.unity,[x,pg.height-y-h,w,h]);
   assert(x>=atlas.padding&&y>=atlas.padding&&x+w+atlas.padding<=pg.width&&y+h+atlas.padding<=pg.height,id);
   for(let l=0;l<h;l++){
    const i=((y+l)*pg.width+x)*4;
    assert(buf.subarray(l*w*4,(l+1)*w*4).equals(pixels.subarray(i,i+w*4)),id+' row '+l);
   }
   slices++;
  }
 }
 console.log(count,'sprites,',Object.keys(sets).length,'frames,',slices,'RGBA-exact slices');
}
async function browserTests(browser){
 const page=await browser.newPage({viewport:{width:1920,height:1080},reducedMotion:'reduce'});
 const errors=[];
 page.on('pageerror',err=>errors.push(err.message));
 page.on('requestfailed',r=>errors.push(r.url().slice(0,200)));
 page.on('console',m=>{if(m.type()==='error')errors.push(m.text().slice(0,200))});
 const open=async url=>{
  await page.goto(pathToFileURL(file(url)).href);
  await page.evaluate(()=>document.fonts.ready);
 };
 await open('index.html');
 const catalog=await page.evaluate(()=>catalog);
 assert.deepEqual(catalog.sprites,sprites);
 assert.deepEqual(read('Layout.json').views.level3,compose(catalog,3));
 for(let n=0;n<6;n++)for(const split of [true,false]){
  for(const mode of ['window','hub','hint','confirm','message']){
   const {layers,hits}=compose(catalog,n,n,mode,split);
   for(const l of layers){
    if(l.id)assert(l.rect.every(Number.isFinite),l.id);
    else assert(l.center.every(Number.isFinite),l.sample);
   }
   if(mode==='window'){
    assert.equal(hits.filter(h=>h.action.startsWith('preview')).length,n);
    assert.equal(layers.filter(l=>l.id==='mark/lock').length,5-n+Math.max(0,4-n));
   }
  }
 }
 await page.click('#catalog summary');
 await page.locator('#grid img').first().waitFor({state:'attached',timeout:4000});
 await page.evaluate(()=>Promise.all([...document.images].map(i=>i.decode())));
 assert.equal(await page.locator('#grid img').count(),Object.keys(sprites).length-1);
 await page.click('#catalog summary');
 await page.addStyleTag({content:'body{width:1920px}header,.line,footer,details{display:none!important}#scene{border-radius:0}'});
 const shot=async()=>{
  await page.evaluate(()=>Promise.all([...new Set([...document.querySelectorAll('svg image')].map(e=>e.getAttribute('href')))].map(src=>{let img=new Image();img.src=src;return img.decode()})));
  const buffer=await page.locator('svg').screenshot();
  return sharp(buffer).removeAlpha().raw().toBuffer();
 };
 const expected=[];
 for(let n=0;n<6;n++){
  await page.evaluate(n=>document.querySelector(`[data-n="${n}"]`).click(),n);
  expected.push(await shot());
 }
 for(const v of ['hub','message','hint','confirm']){
  await page.evaluate(v=>{document.querySelector('[data-n="3"]').click();mode.value=v;draw()},v);
  await shot();
 }
 await page.evaluate(()=>{q('#reset').click();q('#split').click();q('#hits').click();q('[value="text"]').click()});
 assert.equal(await page.locator('svg text').count(),0);
 assert(await page.locator('svg image[data-id^="blanks/"]').count()>0);
 assert(await page.locator('svg rect').count()>0);
 await open('../index.html');
 await page.addStyleTag({content:'main{width:100%;padding:0;max-width:none} header,footer{display:none} #viewport{border-radius:0}'});
 const err=[];
 for(let i=0;i<6;i++){
  await page.evaluate(i=>setLevel(i),i);
  const a=expected[i],b=await shot();
  assert.equal(a.length,b.length);
  let d=0;
  for(let j=0;j<a.length;j++)d+=Math.abs(a[j]-b[j]);
  const mean=d/a.length;err.push(+mean.toFixed(3));assert(mean<4,'average channel difference '+mean);
 }
 console.log('Mean RGB difference from original, levels 0–5, on 0–255 scale',err);
 await page.evaluate(()=>setLevel(3));
 const current=()=>page.evaluate(()=>[level,dialog,+document.querySelector('[data-facade][visibility=visible]').getAttribute('data-facade')]);
 for(const n of [1,2,4,5,1]){
  await page.locator(`[data-stone="${n}"]`).hover();
  assert.deepEqual(await current(),[3,0,n<=3?n:3]);
 }
 await page.mouse.move(1,1);
 assert.deepEqual(await current(),[3,0,3]);
 await page.evaluate(()=>setLevel(0));
 const act=k=>page.locator(`[data-act="${k}"]`).click();
 for(let i=1;i<=5;i++){
  if(i===3){
   await page.locator('#death-info').hover();
   assert.equal(await page.locator('#death-tip').getAttribute('visibility'),'visible');
   await page.locator('#death-info').click();
   assert.deepEqual(await current(),[2,0,2]);
  }
  await act('gift-'+i);
  await page.mouse.move(950,510);await page.mouse.down();await page.mouse.move(30,40);await page.mouse.up();
  assert.deepEqual(await current(),[i-1,i,i-1]);
  await act('dialog-no');await act('gift-'+i);await act('dialog-buy');
  assert.deepEqual(await current(),[i,0,i]);
 }
 assert.deepEqual(await page.evaluate(()=>walletValues()),[1700,7]);
 await open('Motion/index.html');
 for(const target of ['1','2','3','4','5']){
  await page.selectOption('#target',target);
  await page.evaluate(()=>{const s=document.querySelector('#seek');s.value=650;s.dispatchEvent(new Event('input',{bubbles:true}))});
  assert.equal(await page.locator('#raise image').last().getAttribute('href'),`../../Art/sun${target}.png`);
 }
 assert.deepEqual(errors,[]);
 console.log('Layer viewer, original interactions, 5 purchases and motion targets OK');
}
(async()=>{
 await files();
 const browser=await chromium.launch({channel:process.env.BROWSER_CHANNEL||'msedge',headless:true,args:['--disable-gpu']});
 try{await browserTests(browser)}finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
