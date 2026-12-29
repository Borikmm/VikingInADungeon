'use strict';
const fs=require('node:fs'),path=require('node:path');
const assert=require('node:assert/strict');
const {pathToFileURL}=require('node:url');
const {chromium}=require('playwright');
const kit=path.resolve(__dirname,'..'),file=name=>path.resolve(kit,name);
const read=name=>JSON.parse(fs.readFileSync(file(name),'utf8'));
const manifest=read('Effects.json');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  const page=await browser.newPage({viewport:{width:1366,height:768}});
  const failures=[];
  page.on('pageerror',err=>failures.push(err.message));
  page.on('requestfailed',r=>failures.push(r.url()));
  await page.goto(pathToFileURL(file('index.html')).href+'?still');
  await page.evaluate(()=>forgeReady);
  const clipFiles=manifest.clips.map(c=>read(c.file));
  const allSheets=clipFiles.flatMap(c=>c.sheets.map(s=>({...s,file:path.posix.join('Clips',s.file)})));
  const textures=Object.values(manifest.atlas.textures);
  assert.equal(clipFiles.length,38);assert.equal(new Set(clipFiles.map(c=>c.id)).size,38);
  assert.equal(textures.length,15);assert.equal(allSheets.length,15);
  assert.deepEqual(await page.evaluate(()=>ForgeKit.clips.map(c=>c.id)),clipFiles.map(c=>c.id));
  const layout=read(manifest.layout);
  assert.equal(layout.sprites.header.parts.filter(p=>p.id==='heading/axe').length,2);
  for(const s of Object.values(manifest.sourceParts)){
   if(typeof s==='string'&&s.startsWith('../../'))assert.ok(fs.existsSync(file(s)),s);
  }
  for(const [i,c] of clipFiles.entries()){
   assert.equal(manifest.clips[i].id,c.id);
   for(const name of c.textures)assert.ok(manifest.atlas.textures[name]);
   assert.ok(c.preview.start<c.preview.at&&c.preview.at<c.preview.end);
   if(c.track){
    assert.equal(c.track.values.length,c.track.fps*c.track.seconds.end+1);
    for(const row of c.track.values)assert.ok(row.length===c.track.columns.length&&row.every(Number.isFinite));
   }
   for(const s of c.sheets)if(s.particles)assert.equal(s.particles.values.length,c.burst.count);
  }
  // Data URLs let the browser inspect the alpha channel locally without a server.
  const data=name=>'data:image/png;base64,'+fs.readFileSync(file(name)).toString('base64');
  const sheets=[...textures.map(t=>({...t,size:[248,248]})),...allSheets];
  for(const item of sheets){
   const test=await page.evaluate(async({src,item})=>{
    const img=new Image();img.src=src;await img.decode();
    const canvas=document.createElement('canvas');
    const w=canvas.width=img.width,h=canvas.height=img.height;
    const c=canvas.getContext('2d');c.drawImage(img,0,0);
    const pixels=c.getImageData(0,0,w,h).data;
    const [a,b]=item.cell||[w,h];
    let border=0,total=0;
    for(let i=3;i<pixels.length;i+=4){
     if(!pixels[i])continue;
     const k=(i-3)/4,x=k%w%a,y=Math.floor(k/w)%b;
     if(!x||!y||x===a-1||y===b-1)border=Math.max(border,pixels[i]);
     total++;
    }
    return {size:[w,h],total,border};
   },{src:data(item.file),item});
   assert.deepEqual(test.size,item.size);
   assert.ok(test.total>0,item.file+' empty');
   assert.ok(test.border<=1,item.file+' clipped '+test.border);
  }
  const diff=await page.evaluate(async({sheet,tiles})=>{
   const read=async src=>{
    const img=new Image();img.src=src;await img.decode();
    const c=document.createElement('canvas');c.width=img.width;c.height=img.height;
    const g=c.getContext('2d',{willReadFrequently:true});g.drawImage(img,0,0);return g;
   };
   const atlas=await read(sheet);
   const mismatches=[];
   for(const tile of tiles){
    const c=await read(tile.src);
    const a=atlas.getImageData(...tile.rect).data,b=c.getImageData(0,0,248,248).data;
    if(a.some((v,i)=>Math.abs(v-b[i])>1))mismatches.push(tile.file);
   }
   return mismatches;
  },{sheet:data(manifest.atlas.file),tiles:textures.map(t=>({...t,src:data(t.file)}))});
  assert.deepEqual(diff,[]);
  for(const clip of clipFiles){
   const result=await page.evaluate(async id=>{
    document.querySelector(`[data-clip="${id}"]`).click();
    await settled();
    const count=el=>{
     const d=el.getContext('2d').getImageData(0,0,1600,900).data;
     let n=0;
     for(let i=3;i<d.length;i+=4)if(d[i])n++;
     return n;
    };
    return {time:rewardMotion.time,caption:$('caption').textContent,
     pixels:[...document.querySelectorAll('#game canvas')].reduce((n,c)=>n+count(c),0),
     urls:[...$('files').querySelectorAll('a')].map(a=>a.href)};
   },clip.id);
   assert.equal(result.caption,clip.name);assert.equal(result.time,clip.preview.at);
   if(clip.textures.length)assert.ok(result.pixels>0,clip.id+' invisible');
   else assert.equal(result.pixels,0,clip.id+' unexpected particles');
   for(const url of result.urls)assert.ok(fs.existsSync(new URL(url)),url);
  }
  await page.locator('#whole').click();
  for(let i=0;i<await page.locator('#deal option').count();i++){
   await page.selectOption('#deal',String(i));
   const review=await page.evaluate(async()=>{
    const n=hand().length;
    for(const m of document.querySelectorAll('#markers button')){
     m.click();await settled();
     if(document.querySelectorAll('.reward').length!==n)return 'missing cards';
     if([...document.querySelectorAll('.reward')].some(b=>!b.style.transform||b.style.transform.includes('NaN')))return 'bad pose';
    }
    if(state.choice!==0||Math.abs(rewardMotion.time-5.01)>.0001)return 'bad confirmation';
    return 'ok';
   });
   assert.equal(review,'ok','deal '+i+' '+review);
  }
  await page.locator('#solo').click();assert.ok(await page.locator('#stage.lights').count());
  await page.locator('#whole').click();
  await page.locator('#rate').selectOption('.25');
  await page.locator('#play').click();
  await page.waitForFunction(()=>rewardMotion.time>1.8);
  await page.locator('#play').click();
  const t=await page.evaluate(()=>rewardMotion.time);
  await page.waitForTimeout(100);assert.equal(await page.evaluate(()=>rewardMotion.time),t);
  assert.deepEqual(failures,[]);
  console.log('Verified 38 layers, 15 textures, atlas, 15 sheets, 12 deals x 6 stages, player and local links.');
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
