'use strict';
// Preserve authored contact times independently from the 30 Hz pose samples.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const src=f=>path.join(__dirname,'../..',f);
const check=process.argv.includes('--check'),fps=30;
function save(name,bytes){
 const file=path.join(__dirname,name);
 if(check)assert.equal(fs.readFileSync(file,'utf8').replace(/\r\n/g,'\n'),bytes,'Stale timeline '+name);
 else fs.writeFileSync(file,bytes);
}
global.window={};
require(src('../effects.js'));global.fx=window.fx;
require(src('score.js'));global.HexFire=window.HexFire;
require(src('stage.js'));
const {clips,Battle}=window,{cell,smooth,add,lerp}=fx;
const round=n=>Math.round(n*1e5)/1e5,frame=t=>Math.ceil(t*fps-1e-8);
const index={schema:1,canvas:[1920,1080],fps,cellMap:Array.from({length:88},(_,k)=>cell([k%11,Math.floor(k/11)]).map(round)),
 coordinates:'reference pixels, x right y down',axes:'0 up, then clockwise',sceneNumberBase:1,
 fields:['b','h','bp','hp','twin','face','air','spawn','phase','bars','view','shake'],
 durations:{step:.36,flight:.60,hitRecovery:.45,horn:.89,throne:.81,fade:.57,releaseAxe:1.17,turnCrown:.31},clips:[]};
let samples=0,attacks=0,audio=0;
function roots(m,t){
 const s=Battle.sample(m,t),{b,h,hero,pose,spawn,air,pair}=s;
 const shift=34*smooth(1-Math.abs(b[0]-h[0])/100)*smooth((159-Math.abs(b[1]-h[1]))/55);
 const bp=add(b,shift+(pair?31*spawn:0),16-135*air-(pair?9*spawn:0));
 const hp=add(h,-shift+pose.face*(hero.hit*10-(hero.chop||0)*13),16);
 const twin=pair?lerp(bp,add(cell(m.twin),-13,30),spawn):null;
 const bars=pair?[s.axeGone?0:m.pair[0],s.crownGone?0:m.pair[1]]:[s.hp];
 assert.equal(bars.reduce((sum,v)=>sum+v,0),s.hp);
 const cam=Battle.camera(m,t,false);
 const row=[b,h,bp,hp,twin,pose.face,air,spawn,s.phase,bars,[cam.x,cam.y,cam.z],s.shake];
 for(const p of row.flat())assert(p===null||Number.isFinite(p));
 return row.map(p=>p===null?null:Array.isArray(p)?p.map(round):round(p));
}
function edges(a){
 // Hold before releasing the pose into an attack. No timing here consumes a game turn.
 const lead={cut:.29,jump:.64,wave:.88,rays:0,echo:0}[a.kind];
 const ready={cut:.44,jump:.62,wave:.46,rays:.36,echo:.18}[a.kind];
 assert(a.start+ready<a.at-lead);
 return {warning:round(a.start),holdFrom:round(a.start+ready),resume:round(a.at-lead),
   contact:a.at,sample:frame(a.at)};
}
for(const [k,m] of clips.entries()){
 const no=String(k+1).padStart(2,'0'),n=frame(m.duration),file=no+'.json';
 const track={schema:1,no:k+1,title:m.title,duration:m.duration,frames:n,
   initial:{lord:m.boss,hero:m.hero,heroRig:m.pinned?'thrower':'hero',hp:m.hp,ashes:m.ash||[],parts:m.split?null:m.pair||null},
   steps:m.steps,attacks:m.attacks.map(a=>({...a,markers:edges(a)})),
   change:m.change||null,split:m.split?{time:m.change.at,health:m.pair,crown:m.twin}:null,
   deaths:m.deaths||[],damage:m.damage,sounds:m.cues,captions:m.labels};
 const pops=[];
 for(const a of m.attacks)if(a.trap)pops.push({at:a.at,atCell:a.dest,offset:[37,-135],value:25,role:'lord',size:35});
 if(m.change)pops.push({at:m.change.at,anchor:'bp',offset:[58,-91],value:m.hp-m.change.after,role:'lord',size:27});
 for(const e of m.damage){
   const both=m.attacks.some(a=>a.trap&&a.at===e.at);
   pops.push({at:e.at,atCell:e.p,offset:both?[-75,-70]:[-37,-95],value:e.value,role:'hero',size:e.value?30:24});
 }
 track.pops=pops;
 for(const e of track.sounds){
   assert(fs.existsSync(src('../../../../Assets/Resources/Music/Saga/'+e.name+'.wav')),e.name);
   assert(e.time>=0&&e.time<m.duration&&e.gain>0&&e.rate>0);
 }
 const rows=Array.from({length:n},(_,j)=>roots(m,j/fps));
 index.clips.push({no:k+1,file,title:m.title,duration:m.duration,frames:n,pose:'../Actors/Poses/'+file});
 const props=JSON.stringify(track,null,2);
 save(file,props.slice(0,-2)+',\n  "samples": [\n'+rows.map(row=>'    '+JSON.stringify(row)).join(',\n')+'\n  ]\n}\n');
 samples+=n;attacks+=m.attacks.length;audio+=m.cues.length;
}
assert.equal(samples,2053);assert.equal(attacks,20);
save('manifest.json',JSON.stringify(index,null,2)+'\n');
console.log(index.clips.length,'clips /',samples,'pose anchors /',attacks,'attacks /',audio,'sound cues. OK');
