'use strict';
// Make a replacement pose block in Builds. No texture, meta or runtime file is written.
// The same coordinate conversion and int16 quantisation as Tests/pack-boss-motion.cjs.
const {fs,path,root,output,read,text,json,game,names,uri}=require('./sources.cjs');
const vm=require('node:vm'),assert=require('node:assert/strict');
const {chromium}=require('playwright');
const videoSource=path.join(game,'Saga/Motion/Motion.bytes');
function parse(data){
 let p=0;
 const byte=()=>data.readUInt8(p++),short=()=>{p+=2;return data.readUInt16LE(p-2)};
 function word(){const n=byte();p+=n;return data.toString('utf8',p-n,p)}
 const index=new Map(),assets=short();
 for(let i=0;i<assets;i++){
    const name=word();word();index.set(name,i);p+=22;
    const count=short();p+=12*count;
 }
 const begin=p,clips=byte(),sizes=[];
 for(let i=0;i<clips;i++){
   const id=byte(),n=short(),offset=p;
   let entries=0;
   for(let j=0;j<n;j++){
     const count=byte();
     entries+=count;
     for(let k=0;k<count;k++){
       assert(short()<assets,'sprite index');
       assert([1,2,3,6,7].includes(byte()),'role');
       p+=15;
     }
   }
   sizes.push({id,n,entries,offset,end:p});
 }
 const end=p;
 for(let j=0;j<7;j++){
    const rows=short(),cols=byte();p+=rows*cols*4;
 }
 assert.equal(p,data.length);
 assert.equal(clips,20);
 return {index,begin,end,sizes};
}
async function north(page){
 for(const f of ['effects','moves','scene','rig','hero','Swift/North/motion'])
    await page.addScriptTag({content:text(f+'.js')});
 const src=text('Kit/Actors/export.cjs');
 const a=src.indexOf('async function extract(art)'),b=src.indexOf(' const sheet=context(1830,1350)');
 assert(a>0&&b>a,'FX-01 exporter changed');
 const extract=vm.runInNewContext('('+src.slice(a,b)+'return motion.map(item=>item.frames);})');
 const images=Object.fromEntries(names.map(k=>[k,uri('Art/'+k+'.png')]));
 return page.evaluate(extract,images);
}
async function samplePoses(){
 const browser=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
 try{
   const pn=await browser.newPage();
   const n=await north(pn);await pn.close();
   assert.equal(n.length,18);
   console.log('Northern tracks:',n.length);
   const pf=await browser.newPage();
   const f=await require('./Fire/motion.cjs').poses(pf);await pf.close();
   assert.equal(f.length,13);
   console.log('Fire tracks:',f.length);
   return {north:n,lord:f};
 }finally{await browser.close()}
}
module.exports={samplePoses};

async function main(){
   const data=read(videoSource),manifest=parse(data);
   const {north,lord}=await samplePoses();
   const encode=require(path.join(root,'Tests/boss-motion-poses.cjs'));
   const block=encode(manifest.index,north,lord,json);
   const bytes=Buffer.concat([data.subarray(0,manifest.begin),block,data.subarray(manifest.end)]);
   const current=parse(bytes);
   assert(bytes.subarray(0,current.begin).equals(data.subarray(0,manifest.begin)));
   assert(bytes.subarray(current.end).equals(data.subarray(manifest.end)));
   const report=current.sizes.map(({id,n,entries,offset,end},i)=>{
     const old=manifest.sizes[i];assert.equal(id,old.id);assert.equal(n,old.n);
     const changed=!data.subarray(old.offset,old.end).equals(bytes.subarray(offset,end));
     return {id,frames:n,entries,changed};
   });
   const stats={original:data.length,bytes:bytes.length,clips:report.length,
     frames:report.reduce((r,c)=>r+c.frames,0),entries:report.reduce((r,c)=>r+c.entries,0),
     newTextures:0,changed:report.filter(c=>c.changed).map(c=>c.id)};
   assert(stats.bytes<=data.length*1.01,'Unexpected data growth');
   if(process.argv.includes('--check') || process.argv.includes('--source-only')){
     assert(data.equals(bytes),'Installed motion differs from FX-03 source');
     console.log('Round trip matches existing motion data byte for byte.');
     return;
   }
   const dest=path.join(output,'Motion.bytes');
   fs.writeFileSync(dest,bytes);assert(read(dest).equals(bytes));
   fs.writeFileSync(path.join(output,'audit.json'),JSON.stringify({stats,report},null,2)+'\n');
   console.log(JSON.stringify(stats));
}
if(require.main===module)main().catch(e=>{console.error(e);process.exitCode=1});
