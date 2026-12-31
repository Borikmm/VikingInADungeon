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
function encode(data,manifest,northPoses,firePoses){
 // Only read the pose converter and byte writer. Never load the asset packer as
 // a module: its top-level routine replaces all four atlases in the project.
 const src=text(path.join(root,'Tests/pack-boss-motion.cjs'));
 const part=(first,last)=>{
    const a=src.indexOf(first),b=src.indexOf(last,a+first.length);
    assert(a>=0&&b>a,'Unexpected packer layout '+first);return src.slice(a,b);
 };
 const poses=part('function poses()','// Little endian');
 const write=part('const clips=poses();','for(const key of [');
 const fields=part('const buffer=Buffer.alloc','    function word(s)');
 const run=vm.runInNewContext('(function(read,index,actors,fire,Buffer){'+poses+fields+write+'return buffer.subarray(0,p);})');
 const source=f=>{
   const k=Number(f.slice(-2))-1;
   if(northPoses&&f.startsWith('Kit/Actors/Poses/'))return northPoses[k];
   if(firePoses&&f.startsWith('Fire/Kit/Actors/Poses/'))return firePoses[k];
   return json(f);
 };
 const block=run(source,manifest.index,json('Kit/Actors/manifest'),json('Fire/Kit/Actors/manifest'),Buffer);
 return Buffer.concat([data.subarray(0,manifest.begin),block,data.subarray(manifest.end)]);
}
async function main(){
 const data=read(videoSource),manifest=parse(data);
 assert(encode(data,manifest).equals(data),'Source pack differs from YG-31. Check the original packer first.');
 console.log('Round trip matches existing motion data byte for byte.');
 if(process.argv.includes('--source-only'))return;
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
   const bytes=encode(data,manifest,n,f),current=parse(bytes);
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
   assert(stats.changed.includes(101)&&stats.changed.includes(1)&&stats.changed.includes(7));
   const dest=path.join(output,'Motion.bytes');
   fs.writeFileSync(dest,bytes);assert(read(dest).equals(bytes));
   fs.writeFileSync(path.join(output,'audit.json'),JSON.stringify({stats,report},null,2)+'\n');
   console.log(JSON.stringify(stats));
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
