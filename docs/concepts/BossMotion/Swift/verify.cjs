'use strict';
const {fs,path,output,demos}=require('./sources.cjs');
const {chromium}=require('playwright'),assert=require('node:assert/strict');
const {timeline}=require('./clock.js');
const near=(x,y)=>assert(Math.abs(x-y)<1e-5,x+' != '+y);
function checkTime(){
 let actions=0,frames=0;
 const source=demos();
 assert.equal(source.length,31);
 for(const [k,m] of source.entries()){
   const map=timeline(m,k>=18);
   assert(map.duration<m.duration);
   let previous=-1;
   for(let j=0;j<Math.ceil(map.duration*60);j++){
     const x=map.scene(j/60);
     assert(x>previous);near(map.real(x),j/60);previous=x;frames++;
   }
   for(const t of map.hits.concat(m.cues.map(c=>c.time)))near(map.scene(map.real(t)),t);
   if(m.strike)actions++;
   if(m.runs)actions+=m.runs.length;
   for(const a of m.attacks||[]){
     actions++;
     const length={cut:.29,jump:.64,wave:.88,rays:0,echo:0}[a.kind];
     const target={cut:.15,jump:.345,wave:.475,rays:0,echo:0}[a.kind];
     near(map.real(a.at)-map.real(a.at-length),target);
   }
 }
 assert.equal(actions,40);
 console.log(source.length,'scenes,',actions,'attacks,',frames,'video frames');
}
async function main(){
 checkTime();
 const browser=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
 try{
   const p=await browser.newPage({viewport:{width:1366,height:850}});
   const errors=[];
   p.on('pageerror',e=>errors.push(e.message));
   p.on('requestfailed',q=>errors.push(q.url().slice(0,100)));
   p.on('request',q=>{if(/^https?:/.test(q.url()))errors.push(q.url())});
   await p.goto(require('node:url').pathToFileURL(path.join(output,'Bosses.html')).href+'?still');
   await p.waitForFunction(()=>window.swift!=null,null,{timeout:18000});
   for(const [id,n] of [[6,12],[18,13],[0,6]]){
     await p.click('nav [data-go="'+id+'"]');
     await p.click('#play');
     assert.equal(await p.locator('#list button').count(),n);
   }
   await p.click('#loop');await p.click('#sound');await p.click('#wide');
   await p.selectOption('#speed','.25');await p.click('#play');
   await p.waitForFunction(()=>Number(document.querySelector('#seek').value)>.3);
   await p.click('#play');
   const now=+await p.inputValue('#seek');
   await p.click('#next');near(+await p.inputValue('#seek'),now+1/60);
   await p.click('#prev');near(+await p.inputValue('#seek'),now);
   await p.setViewportSize({width:390,height:844});
   const checks=await p.evaluate(()=>{
     let total=0;
     const c=document.createElement('canvas');c.width=480;c.height=270;
     const g=c.getContext('2d',{alpha:false,willReadFrequently:true});
     for(let k=0;k<swift.all.length;k++){
       const shot=swift.all[k];
       swift.choose(k,false);
       if(document.documentElement.scrollWidth>innerWidth)throw Error('Horizontal scroll in '+k);
       const samples=[0,shot.map.duration,...shot.contacts.flatMap(t=>[t-1/60,t,t+1/60])];
       for(const t of samples){
         const state=swift.draw(g,k,t,false);
         if(!Number.isFinite(state.hp)||!state.b.concat(state.h).every(Number.isFinite))throw Error('Invalid pose '+k);
         const rgba=g.getImageData(0,0,480,270).data;
         if(rgba.every((v,i)=>i%4===3||v<80))throw Error('Empty frame '+k);
         total++;
       }
     }
     return total;
   });
   assert.deepEqual(errors,[]);
   console.log(checks,'visual sample checks. Offline player, controls, 390 px passed.');
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
