'use strict';
// Render actual 60 Hz samples offline. Only a small batch crosses the browser
// boundary per iteration. Audio uses the game's original one-shot cues.
const {fs,path,output,game,demos,groups}=require('./sources.cjs');
const assert=require('node:assert/strict'),cp=require('node:child_process'),{once}=require('node:events');
const {chromium}=require('playwright'),{timeline}=require('./clock.js');
const ff=process.env.FFMPEG||'ffmpeg',fps=60,hz=48000;
const url=require('node:url').pathToFileURL(path.join(output,'Bosses.html')).href+'?still';
const scenes=demos().map((m,k)=>{
 const clock=timeline(m,k>=18);
 return {m,k,clock,frames:Math.ceil(clock.duration*fps)};
});
const wav=new Map();
function readSound(name){
 if(!wav.has(name)){
   const buffer=cp.execFileSync(ff,['-loglevel','error','-i',path.join(game,'Music/Saga',name+'.wav'),
      '-ac','1','-ar',String(hz),'-f','f32le','pipe:1'],{windowsHide:true,maxBuffer:16000000});
   wav.set(name,new Float32Array(buffer.buffer,buffer.byteOffset,buffer.length/4));
 }
 return wav.get(name);
}
function sound(items){
 const mix=new Float32Array(items.reduce((n,a)=>a.frames+n,0)*hz/fps);
 let start=0;
 for(const {m,clock,frames} of items){
   const length=frames*hz/fps;
   for(const cue of m.cues){
     const track=readSound(cue.name),off=Math.round(clock.real(cue.time)*hz);
     for(let j=off,i=0;j<length&&i<track.length-1;i+=cue.rate,j++){
       const u=i|0;
       mix[start+j]+=(track[u]+(track[u+1]-track[u])*(i-u))*cue.gain*Math.min(1,(length-j)/1440);
     }
   }
   start+=length;
 }
 let peak=1;for(const x of mix)peak=Math.max(peak,Math.abs(x));
 for(let j=0;j<mix.length;j++)mix[j]*=.88/peak;
 return Buffer.from(mix.buffer);
}
async function render(browser,group){
 const items=scenes.slice(...groups[group]),name=['Warden','Jarl','Lord'][group];
 const file=path.join(output,name+'.mp4'),size=items.reduce((n,a)=>n+a.frames,0);
 const audio=path.join(output,name+'.f32le');
 fs.writeFileSync(audio,sound(items));
 const p=await browser.newPage(),errors=[];
 p.on('pageerror',err=>errors.push(err.message));
 await p.goto(url);await p.waitForFunction(()=>window.swift!=null,null,{timeout:25000});
 await p.evaluate(()=>{const c=document.createElement('canvas');c.width=1152;c.height=648;
    window.exportCtx=c.getContext('2d',{alpha:false,willReadFrequently:true})});
 const encoder=cp.spawn(ff,['-loglevel','error','-y','-f','image2pipe','-framerate','60','-vcodec','mjpeg','-i','pipe:0',
  '-f','f32le','-ar',String(hz),'-ac','1','-i',audio,'-c:a','aac','-b:a','144k',
  '-c:v','libx264','-preset','veryfast','-threads','3','-g','60','-crf','17',
  '-vf','scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p',
  '-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-movflags','+faststart',file],
  {windowsHide:true,stdio:['pipe','ignore','inherit']});
 const done=once(encoder,'close');
 try{
   for(const {k,frames,m} of items){
     for(let n=0;n<frames;n+=10){
       const pics=await p.evaluate(({k,n,end})=>{
         const data=[];for(let i=n;i<end;i++){
           swift.draw(exportCtx,k,i/60);
           data.push(exportCtx.canvas.toDataURL('image/jpeg',.965).split(',')[1]);
         }return data;
       },{k,n,end:Math.min(n+10,frames)});
       for(const pic of pics)if(!encoder.stdin.write(Buffer.from(pic,'base64')))await once(encoder.stdin,'drain');
     }
     console.log(name,k+1,frames,m.title);
   }
   encoder.stdin.end();assert.equal((await done)[0],0);
   assert.deepEqual(errors,[]);
 }finally{if(encoder.exitCode===null)encoder.kill();await p.close();fs.unlinkSync(audio)}
 const checks=cp.execFileSync(ff,['-loglevel','error','-i',file,'-map','0:v','-vf','scale=400:-2','-f','framemd5','-'],
    {windowsHide:true,maxBuffer:4000000}).toString();
 assert(checks.includes('1/60'));
 const hashes=checks.trim().split('\n').filter(l=>!l.startsWith('#')).map(l=>l.split(',').pop().trim());
 assert.equal(hashes.length,size);
 const duplicates=hashes.filter((v,i)=>v===hashes[i-1]).length;
 console.log(name,'60 fps, decoded',size,'adjacent duplicates',duplicates);
}
(async()=>{
 const browser=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
 try{
   const only=process.argv.slice(2).map(Number);
   for(const k of only.length?only:[0,1,2])await render(browser,k);
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
