'use strict';
// Run after assemble.cjs. Use local files only. No Unity process or development server.
const {chromium}=require('playwright');
const path=require('node:path'),assert=require('node:assert/strict');
const url=file=>require('node:url').pathToFileURL(path.resolve(__dirname,file)).href+'?still';
async function main(){
 const engine=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu','--allow-file-access-from-files']});
 const errors=[];
 try{
   const context=await engine.newContext({viewport:{width:1440,height:910},reducedMotion:'reduce'});
   const view=await context.newPage(),ref=await context.newPage();
   for(const p of [view,ref]){
     p.on('pageerror',e=>errors.push(e.message));
     p.on('console',e=>{if(e.type()==='error')errors.push(e.text().slice(0,160))});
     p.on('requestfailed',r=>errors.push(r.url().slice(0,160)));
   }
   await view.goto(url('../../../../../Builds/BossMotion/FireKit.html'));
   await view.waitForFunction(()=>window.layers,null,{timeout:25000});
   await ref.goto(url('../index.html'));await ref.waitForFunction(()=>window.reel);
   await view.click('#list button:nth-child(9)');
   await view.click('#play');
   await view.selectOption('#speed','.25');
   await view.click('#loop');
   await view.evaluate(()=>{const e=document.querySelector('#scrub');e.value='68';e.dispatchEvent(new Event('input'))});
   await view.click('#next');assert.equal(await view.inputValue('#scrub'),'69');
   await view.click('#prev');assert.equal(await view.inputValue('#scrub'),'68');
   await view.click('#sound');await view.click('#play');
   await view.waitForFunction(()=>Number(document.querySelector('#scrub').value)>68,null,{timeout:10000});
   await view.click('#play');
   assert(Number(await view.inputValue('#scrub'))>68);
   for(const id of ['arena','marks','actors','fx','hud','close']){
     const b=view.locator('[data-layer="'+id+'"]'),value=await b.getAttribute('aria-pressed');
     await b.click();assert.notEqual(await b.getAttribute('aria-pressed'),value);
     await b.click();assert.equal(await b.getAttribute('aria-pressed'),value);
   }
   await view.setViewportSize({width:390,height:815});
   assert(await view.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
   await view.setViewportSize({width:1440,height:910});
   const counts=await view.evaluate(()=>{
     const canvas=document.createElement('canvas'),ctx=canvas.getContext('2d',{willReadFrequently:true});
     canvas.width=384;canvas.height=216;
     return layers.kit.tracks.map((m,k)=>{
       for(let n=0;n<m.frames;n++){
         const {bars}=layers.reel.draw(ctx,k,n,layers.visible);
         if(bars.some(x=>x<0||!Number.isFinite(x)))throw Error('bars');
         if(k===8&&n===27&&String(bars)!=='27,26')throw Error('split');
         if(k===10&&n===30&&String(bars)!=='0,18')throw Error('axe death');
         if(k===11&&n===25&&String(bars)!=='20,0')throw Error('crown death');
         if(k===12&&n===33&&String(bars)!=='0,0')throw Error('victory');
       }
       return m.frames;
     });
   });
   assert.equal(counts.reduce((x,y)=>x+y),2053);
   // Compare central field and actors at the same sample, excluding captions, HUD and camera shake.
   const collect=(page,source)=>page.evaluate(({source,counts})=>{
     const canvas=document.createElement('canvas');
     canvas.width=480;canvas.height=270;
     const c=canvas.getContext('2d',{willReadFrequently:true}),rows=[];
     for(let k=0;k<counts.length;k++){
       const m=source?clips[k]:layers.kit.tracks[k];
       const stamps=new Set([0,counts[k]-1,Math.floor(counts[k]/2)]);
       for(const e of [...m.attacks,...(m.deaths||[]),...(m.change?[m.change]:[])]){
         for(const d of [-.25,.04,.22])stamps.add(Math.min(counts[k]-1,Math.round((e.at+d)*30)));
       }
       for(const n of stamps){
         if(source)Battle.draw(c,reel.images,m,n/30,{full:true,still:true,hud:false});
         else layers.reel.draw(c,k,n,layers.visible);
         const rgba=c.getImageData(0,30,480,200).data;
         let bytes='';
         for(let j=0;j<rgba.length;j+=148)bytes+=String.fromCharCode(rgba[j],rgba[j+1],rgba[j+2]);
         rows.push(btoa(bytes));
       }
     }
     return rows;
   },{source,counts});
   const before=await collect(ref,true),after=await collect(view,false);
   assert.equal(before.length,after.length);
   const scores=before.map((encoded,k)=>{
      const a=Buffer.from(encoded,'base64'),b=Buffer.from(after[k],'base64');
      return a.reduce((sum,v,index)=>sum+Math.abs(v-b[index]),0)/a.length;
   });
   const peak=Math.max(...scores);
   console.log('13 clips / 2053 frames.',scores.length,'reference samples. RGB mean / worst frame:',(scores.reduce((a,b)=>a+b)/scores.length).toFixed(3),peak.toFixed(3));
   assert(peak<8,'Unexpectedly large changes relative to source. Review PNG and signals.');
   assert.deepEqual(errors,[]);
 }finally{await engine.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
