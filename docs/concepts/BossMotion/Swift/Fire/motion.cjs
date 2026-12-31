'use strict';
// Apply changes only to the in-memory FX-03 player and pose exporter.
// Missing anchors are reported early if a later author revises the FX-02 source.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../../Fire');
const read=f=>fs.readFileSync(path.resolve(root,f),'utf8').replace(/\r\n/g,'\n');
const choreography=fs.readFileSync(path.join(__dirname,'choreography.js'),'utf8');
function adapt(file,raw){
 const name=path.basename(file).replace(/\.js$/,'');
 if(!['actor','stage','signals'].includes(name))return raw;
 let src=raw.replace(/\r\n/g,'\n');
 function patch(a,b){
   let changed=false;
   src=src.replace(a,()=>{changed=true;return b});
   if(!changed)throw Error('Missing Fire/'+name+' anchor '+a);
 }
 if(name==='actor'){
   patch('r,angle,far){','r,angle,far,ik=0){');
   patch('const ex=x+.34*(u-x)+r*.14,ey=y+.51*(v-y)+r*.35;',
     'const [ex,ey]=FireSwift.elbow(x,y,u,v,r,far,ik);');
   patch('function cape(c,a,s){','function cape(c,a,s,move){');
   patch('const flutter=Math.sin(5.5*s.t)*.035-.29*s.air+.13*s.swing;',
     'const sway=Math.sin(5.5*s.t)*.035-.29*s.air+.13*s.swing;\n  const flutter=move?fx.mix(sway,move.flutter,move.w):sway;');
   patch('function boots(c,a,s){','function boots(c,a,s,move){');
   patch('line(c,x-side*38,644+rise,x,787-69*flight,ink,125);',`
   const heel=side>0&&move?Math.max(0,-move.a-.11)*22*move.w:0;
   const hip=x-side*38+(move?.x||0),height=644+rise+(move?move.y*move.w:0);
   line(c,hip,height,x,787-69*flight-heel/S,ink,125);`);
   patch('line(c,x-side*38,644+rise,x,787-69*flight,', 'line(c,hip,height,x,787-69*flight-heel/S,');
   patch('812-flight*(side<0?86:46),flight*side*.31','812-flight*(side<0?86:46)-heel/S,flight*side*.31-.039*heel');
   patch(/  const lean=[^\n]+\n  const dy=[^\n]+\n  at\(c,x,y\+dy,lean,\(\)=>\{/,`
  const aim=s.channel||0,echo=s.echo||0;
  let lean=.115*wind-.24*swing-.13*crouch+.08*air+.23*hit-.22*dead-.104*aim-.17*echo;
  let dy=106*crouch+bob-23*air+123*dead+19*aim+35*echo;
  const magic=sun?.52+.48*cast:cast;
  let fist=[663+magic*130+12*wind-42*air,624-339*magic+37*swing-66*air-62*aim];
  let angle=-.045*Math.sin(t*3)-.08*wind+.07*swing+.09*hit+.3*dead;
  const dir=-s.face*s.axis;
  const tilt=.292+Math.atan2(Math.sin(dir*2),Math.cos(dir*2))/2;
  const lift=wind*(1-swing);
  let rotation=lift*(tilt-lean)-1.77*swing+.33*air-.22*crouch+hit*.17-.63*echo;
  let grip=[245-118*lift-102*swing-14*air+48*hit,490-253*lift+100*swing-124*air+16*crouch+80*echo];
  const move=s.cut&&!sun?FireSwift.body(s,lean,dy,angle,...fist,rotation,grip):null;
  if(move)({a:lean,y:dy,fist,angle,rotation,grip}=move);
  const xBody=x+(move?.x||0);
  at(c,xBody,y+dy,lean,()=>{`);
   patch('cape(c,a,s);','cape(c,a,s,move);');
   patch('if(!sun)boots(c,a,s);','if(!sun)boots(c,a,s,move);');
   patch('at(c,x,y+dy,lean,()=>{','at(c,xBody,y+dy,lean,()=>{');
   patch(/   const magic=sun[^\n]+\n   const fist=[^\n]+\n   arm\(c,a,652[^\n]+/,
     '   arm(c,a,652,404,...fist,132,-magic*2.15+(move?.counter||0),true,move?.w);');
   patch(/   const angle=-\.045[^\n]+\n/,'');
   patch(/   const dir=-s\.face[\s\S]*?   if\(!sun&&!s\.loose\)/,'   if(!sun&&!s.loose)');
   patch('arm(c,a,385,421,...grip,105,rotation*.63,false);',
     'arm(c,a,385,421,...grip,105,rotation*(.63+.07*(move?.w||0)),false,move?.w);');
   return choreography+'\n'+src;
 }
 if(name==='stage'){
   // No duplicated wind-up on the second strip. A second jump warning
   // overlaps the landing, so blend compression and the next crouch.
   patch('pose.swing=pulse(a.at-.29,a.at,a.at+.073,a.at+.44);',
     'pose.swing=pulse(a.at-.29,a.at,a.at,a.at+.44);');
   patch('pose.crouch=pulse(a.start+.08,a.start+.62,a.at-.64,a.at-.5)+pulse(a.at-.065,a.at+.05,a.at+.09,a.at+.39)*.84;',`
         const lift=pulse(a.start+.015,a.start+.47,a.at-.64,a.at-.505);
         const brace=pulse(a.at-.073,a.at+.047,a.at+.047,a.at+.34)*.84;
         const push=.105*pulse(a.at+.19,a.at+.32,a.at+.32,a.at+.49);
         pose.crouch=(pose.crouch||0)+lift+brace-push;`);
   patch('pose.swing=pulse(a.at-.88,a.at-.64,a.at-.54,a.at-.05);',
     'pose.swing=pulse(a.at-.88,a.at-.64,a.at-.64,a.at-.21)-.069*pulse(a.at-.30,a.at-.20,a.at-.20,a.at-.05);');
   patch('if(a.rays){\n       const w=a.rotation*pi/3;',`
     if(a.echo?.length&&pair){
       pose.echo=pulse(a.at-.172,a.at+.025,a.at+.025,a.at+.31)
          -.32*pulse(a.at-.36,a.at-.175,a.at-.175,a.at);
     }
     if(a.rays){
       const w=a.rotation*pi/3;
       const channel=pulse(a.at-.12,a.at+.03,a.at+.03,a.at+.275)
          -.37*pulse(a.at-.29,a.at-.13,a.at-.13,a.at);
       pose.channel=(pose.channel||0)+channel;`);
   patch('pose.hit=1-smooth(d/.45)','pose.hit=smooth(d/.069)*(1-smooth((d-.069)/.325))');
   patch('pose.hit=d<0?0:1-smooth(d/.44);',`
     pose.hit=smooth(d/.069)*(1-smooth((d-.069)/.256))
        -.096*pulse(t-d+.187,t-d+.305,t-d+.305,t-d+.44);`);
   patch('pose.phase=phase;',`pose.phase=phase;
   pose.cut=FireSwift.strike(m,t,pose.face);`);
   patch('queue(bp,b[1]+18+air*330,()=>{\n     paintLord(c,i,{...pose,kind:',`queue(bp,b[1]+18+air*330,()=>{
     FireSwift.trail(c,pose.cut,pair&&spawn>.35,pose.face);
     paintLord(c,i,{...pose,channel:pair?0:pose.channel,cast:pair?0:pose.cast||0,kind:`);
   patch('paintLord(c,i,{...pose,wind:0,swing:0,kind:', 'paintLord(c,i,{...pose,wind:0,swing:0,cut:null,echo:0,kind:');
   // The asset packer normalizes its recorded facing before live placement.
   // Do this correction only in the demo camera, after sampling for export.
   patch('actors(c,i,m,t,s);',`
   for(const action of m.attacks){
     if(action.kind==='jump'&&t>=action.start){
       s.pose.face=Math.sign(action.target[0]-action.src[0])||-1;
     }
   }
   actors(c,i,m,t,s);`);
   patch('const face=Math.sign(b[0]-h[0])||1;', 'const face=-dir;');
   patch('const s=sample(m,t),cam=camera(m,t,opts.full),shake=opts.still?0:s.shake;',
     'const s=sample(m,t),cam=camera(m,t,opts.full),shake=opts.still?0:s.shake*.62;');
   patch('Math.sin(t*129)*shake,540+Math.cos(t*107)*shake','Math.sin(t*49)*shake,540+Math.cos(t*37)*shake');
   patch(/   for\(const a of m\.attacks\)\{\n     const d=t-a\.at;\n     if\(a\.stripe[\s\S]*?(?=   for\(const e of m\.damage\)burst)/,'');
   patch('const f=clamp(dt/.4),r=smooth((dt-.84)/.33);',`
     const f=clamp(dt/.4),r=smooth((dt-.755)/.415);
     const rebound=dt<.4?0:Math.sin(clamp((dt-.4)/.355)*2*pi)*Math.exp(-7*(dt-.4));`);
   patch('(65*f*f)*(1-r)','(65*f*f-17*rebound)*(1-r)');
   patch('local(c,axe,()=>paintFireAxe(c,i),-1.03*f*(1-r));',
     'local(c,axe,()=>paintFireAxe(c,i),(-1.03*f+.22*rebound)*(1-r));');
   patch('const side=m.hp===241?-1:1,u=clamp(dt/.89);',
     'const side=m.hp===241?-1:1,fall=clamp(dt/1.12);');
   patch('side*(28+153*u),-130-287*u*(1-u)+140*u*u','side*(28+178*fall),-130-360*fall*(1-fall)+216*fall*fall');
   patch('side*5*u,1-smooth((u-.62)/.38)','side*6.2*fall,1-smooth((fall-.58)/.42)');
 }
 if(name==='signals'){
   // Rays flash immediately on the full declared line. Only the glint moves.
   patch("poly(c,[start,tip],null,color,.01+w*f);",`poly(c,[start,tip],null,color,.01+w*f);
           const spark=lerp(start,tip,out(dt/.267));
           light(c,spark,39,'#ffb01c',.84*f);star(c,spark,11*f,'#fffada');`);
   patch('const end=cell(a.target);',`const end=cell(a.target);
       const wave=clamp((dt+.62)/.62),focus=lerp(origin,end,wave);
       light(c,focus,40,'#ff7014',.85*Math.sin(pi*wave));`);
   patch('const p=cell(a.dest);',`const p=cell(a.dest);
       const recoil=1-smooth(dt/.21);
       if(recoil>0)light(c,add(p,0,-13),98,'#ff6e19',.75*recoil);`);
 }
 return src;
}
module.exports=adapt;

// Extract matrices with the existing exporter in a clean Playwright page.
// Keep its physical pivots and draw order. Only numbers leave the page.
// There is no PNG extraction, decoding, rendering or file write in this pass.
adapt.poses=async function poses(page){
 const inject=content=>page.addScriptTag({content});
 for(const name of ['../effects','../rig','../hero','actor','score'])await inject(adapt(name,read(name+'.js')));
 await inject("for(const k of ['light','burst','pop','mist','ring','slash'])fx[k]=()=>{};FireSwift.trail=()=>{};");
 await inject(adapt('stage',read('stage.js')).replace('window.Battle={sample,camera,draw};',
   'window.Battle={sample,actors,shade}; shade=(...args)=>window.Battle.shade(...args);'));
 const source=read('Kit/Actors/export.cjs');
 const segment=(from,to)=>{
   const a=source.indexOf(from),b=source.indexOf(to,a);
   if(a<0||b<=a)throw Error('Missing Fire/Kit/Actors exporter anchor '+from);
   return source.slice(a,b);
 };
 const library=segment(' const roles=[',' function emit(job,')+
   segment(' function frame(clip,time){',' for(const sprite of shared)')
     .replace('if(!ids.has(p.key))emit(job,p,index);',"check(ids.has(p.key),'New sprite '+p.key);");
 await inject(`window.swiftCapture=book=>{
   const check=(v,msg)=>{if(!v)throw Error(msg)};
   const images={},empty=document.createElement('canvas').getContext('2d');
   ${library}
   for(const sprite of book.sprites)register(sprite);
   check(clips.length===book.clips.length,'Unexpected clip count');
   check(roles.join()===book.roles.join(),'Changed roles');
   return clips.map((m,i)=>{
     check(book.clips[i].title===m.title,'Changed episode '+i);
     return JSON.stringify(Array.from({length:book.clips[i].frames},(_,n)=>frame(m,n/30)));
   });
 };`);
 const tracks=await page.evaluate(book=>swiftCapture(book),JSON.parse(read('Kit/Actors/manifest.json')));
 return tracks.map(t=>JSON.parse(t));
};
