'use strict';
// node render.cjs  (Node, Playwright, Edge, FFmpeg). Only the first axe strike.
// The original poses are read unchanged. No writes into Kit, Assets or the player.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
const assert=require('node:assert/strict');
const {chromium}=require('playwright');
const here=f=>path.resolve(__dirname,f);
const read=f=>fs.readFileSync(here(f)),json=f=>JSON.parse(read(f));
const uri=(file,mime='image/png')=>'data:'+mime+';base64,'+read(file).toString('base64');
const game='../../../../../Assets/Resources/';
const ff=process.env.FFMPEG||'ffmpeg';
const dirs=['../../effects.js','../../hero.js','../score.js','../signals.js','../Kit/Actors/replay.js','swing.js'];
const book=json('../Kit/Actors/manifest.json'),poses=json('../Kit/Actors/Poses/01.json');
const files=new Set(poses.flatMap(row=>row.filter(v=>v[9]===1).map(v=>book.sprites[v[0]].file)));
const data={book,poses,images:Object.fromEntries([...files].map(f=>[f,uri('../Kit/Actors/'+f)])),
  art:{board:uri('../Kit/Arena/Floor/Board.png'),hero:uri('../../Art/hero.png'),heroAxe:uri('../../Art/heroAxe.png')},
  base:json('../Kit/Arena/manifest.json').boardRect};
const verify=process.argv.includes('--inspect');
const out=process.env.STRIKE_CHECK||here('../../../../../Builds/BossMotion/Swing');
fs.mkdirSync(out,{recursive:true});
function ffmpeg(args,bytes){
 const run=cp.spawnSync(ff,['-loglevel','error','-y',...args],{input:bytes,maxBuffer:64000000,windowsHide:true});
 if(run.error)throw run.error;
 assert.equal(run.status,0,String(run.stderr));return run.stdout;
}
async function main(){
 const browser=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
 try{
   const p=await browser.newPage();
   const errors=[];
   p.on('pageerror',err=>errors.push(err.message));
   await p.setContent('<style>@font-face{font-family:Nunito;font-weight:900;src:url('+uri(game+'Fonts/Nunito-900.ttf','font/ttf')+')}</style>');
   for(const file of dirs)await p.addScriptTag({path:here(file)});
   await p.evaluate(async data=>{
     for(const m of [data.images,data.art])await Promise.all(Object.entries(m).map(async([k,v])=>{
       const a=new Image();a.src=v;await a.decode();m[k]=a;
     }));
     await document.fonts.load('900 30px Nunito');
     window.paint=strikeStudy(data);
   },data);
   if(verify){
     for(const compare of [false,true]){
       const pic=await p.evaluate(compare=>{
         const overview=document.createElement('canvas'),s=document.createElement('canvas');
         const ctx=overview.getContext('2d');
         const ns=compare?[26,32,35,43]:[0,6,9,13,16,19,21,23,25,26,27,28,29,31,34,38,43,47,51,58];
         s.width=compare?1600:1280;s.height=compare?836:900;
         const w=compare?812:360,h=Math.round(w*s.height/s.width),cols=compare?2:4;
         overview.width=w*cols;overview.height=h*Math.ceil(ns.length/cols);
         ns.forEach((n,j)=>{
           paint(s,n,compare);
           const x=j%cols*w,y=Math.floor(j/cols)*h;
           ctx.drawImage(s,x,y,w,h);
           ctx.fillStyle='#ffcb48';ctx.font='16px sans-serif';ctx.fillText(String(n),x+8,y+h-8);
         });
         return overview.toDataURL('image/jpeg',.92).split(',')[1];
       },compare);
       fs.writeFileSync(path.join(out,compare?'swing-pair.jpg':'swing-poses.jpg'),Buffer.from(pic,'base64'));
     }
   }else for(const compare of [false,true]){
     const frames=compare?85:60;
     const pics=await p.evaluate(async({compare,frames})=>{
       const c=document.createElement('canvas');c.width=compare?1600:1280;c.height=compare?836:900;
       const result=[];
       for(let n=0;n<frames;n++){
         paint(c,n,compare);result.push(c.toDataURL('image/jpeg',.985).split(',')[1]);
       }
       return result;
     },{compare,frames});
     assert.equal(new Set(pics).size,frames);
     const cycle=Buffer.concat(pics.map(s=>Buffer.from(s,'base64')));
     const dest=path.join(out,compare?'Compare.mp4':'Strike.mp4');
     const repeat=compare?4:5;
     const args=['-f','image2pipe','-framerate','60','-vcodec','mjpeg','-i','pipe:0'];
     if(!compare){
       for(const sound of ['AxeCast','BuildHammer'])args.push('-i',here(game+'Music/Saga/'+sound+'.wav'));
       args.push('-filter_complex','[1:a]aresample=48000,adelay=337:all=1,volume=0.46[whoosh];'+
         '[2:a]aresample=48000,adelay=450:all=1,volume=0.55[impact];'+
         '[whoosh][impact]amix=inputs=2:normalize=0,apad,atrim=end=1,afade=t=out:st=0.83:d=0.16,aloop=loop=4:size=48000[sound]',
         '-map','0:v','-map','[sound]','-c:a','aac','-b:a','160k');
     }
     // Keep the side-by-side demo under a 720p60 pixel budget on laptops.
     if(compare)args.push('-tune','fastdecode');
     const scale=compare?'1280:668:flags=lanczos:':'';
     args.push('-c:v','libx264','-preset','fast','-threads','4','-g',String(frames),'-crf',compare?'17':'15',
       '-vf','scale='+scale+'in_range=full:out_range=tv:out_color_matrix=bt709,setsar=1,format=yuv420p',
       '-color_primaries','bt709','-colorspace','bt709','-color_trc','bt709','-movflags','+faststart',dest);
     ffmpeg(args,Buffer.concat(Array(repeat).fill(cycle)));
     const checks=ffmpeg(['-i',dest,'-map','0:v','-vf','scale=480:-2','-f','framemd5','-']).toString();
     assert(checks.includes('1/60'));
     const hashes=checks.trim().split('\n').filter(l=>!l.startsWith('#')).map(l=>l.split(',').pop().trim());
     assert.equal(hashes.length,frames*repeat);
     assert(!hashes.some((v,i)=>v===hashes[i-1]));
     console.log(path.basename(dest),hashes.length,'frames decoded, 60 fps, no duplicate adjacent frames');
   }
   assert.deepEqual(errors,[]);
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
