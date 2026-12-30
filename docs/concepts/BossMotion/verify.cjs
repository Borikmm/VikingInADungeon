'use strict';
const fs=require('node:fs');
const path=require('node:path');
const assert=require('node:assert/strict');
const context={};
context.window=context;
for(const name of ['moves','effects','scene'])require('node:vm').runInNewContext(fs.readFileSync(path.join(__dirname,name+'.js'),'utf8'),context);
const {clips,sampleBoss,rockCells,fx}=context;
const dist=([x,y],[a,b])=>{
 const dx=x-a,dy=y-b+(x%2-a%2)*.5;
 return Math.max(Math.abs(dx),Math.abs(dy)+Math.abs(dx)*.5);
};
const same=(a,b)=>a[0]===b[0]&&a[1]===b[1];
const checkPos=(a,b)=>assert(same(a,b),a+' ≠ '+b);
const show=(n,t)=>sampleBoss(null,null,clips[n-1],t);
let frames=0;
assert.equal(clips.length,18);
for(const m of clips){
 const dmg=m.ice?(m.kind==='ram'?2+m.phase:2):(m.zone?2:1);
 assert.equal(m.damage,dmg);
 if(m.kind==='slash')assert.equal(dist(m.boss,m.hero),1);
 if(['axe','shard'].includes(m.kind))assert(dist(m.boss,m.hero)>=2);
 if(m.zone){
  assert(m.zone.some(p=>same(p,m.hero)));
  if(m.evade){assert(!m.zone.some(p=>same(p,m.evade)));assert.equal(dist(m.hero,m.evade),1)}
 }
 for(const r of m.runs||[]){
  assert.equal(dist(r.boss,r.hero),r.track.length-1);
  checkPos(r.track.at(-2),r.hero);
  let prev=r.boss;
  for(const p of r.track){
   assert(p[0]>=0&&p[0]<11&&p[1]>=0&&p[1]<8);
   assert.equal(dist(p,prev),1);prev=p;
  }
  const a=fx.cell(r.track.at(-3)||r.boss),b=fx.cell(r.hero),z=fx.cell(r.tip);
  assert(Math.hypot(a[0]+z[0]-2*b[0],a[1]+z[1]-2*b[1])<.001);
  if(r.evade){
   assert.equal(dist(r.hero,r.evade),1);
   assert(!r.track.some(p=>same(p,r.evade)));
   assert(!rockCells.some(p=>same(p,r.evade)));
  }
  if(r.result==='rock')assert(rockCells.some(p=>same(p,r.tip)));
 }
 for(let frame=0;frame<=m.duration*30;frame++){
  const s=sampleBoss(null,null,m,frame/30);
  assert(s.b.concat(s.h).every(Number.isFinite));
  assert(s.hp>=0&&s.armor>=0&&s.label);
  frames++;
 }
}
assert.equal(show(2,2.9).armor,2);
assert.equal(show(3,2.9).armor,1);
checkPos(show(3,2.9).b,fx.cell([5,2]));
assert.equal(show(6,1.02).pose.loose,true);
assert.equal(show(6,1.67).pose.loose,false);
assert.equal(show(10,2.6).hp,115);
assert.equal(show(13,2.6).armor,1);
assert.equal(show(13,2.6).hp,90);
assert.equal(show(14,2.6).hideRocks.length,0);
assert.equal(show(15,2.6).hideRocks.length,0);
assert.equal(show(15,2.6).armor,4);
checkPos(show(15,1.92).b,fx.cell([5,3]));
checkPos(show(16,2.85).b,fx.cell([6,4]));
assert.equal(show(18,1.95).hp,40);
assert.equal(show(18,2.12).hp,20);
assert.equal(show(18,2.16).warning,true);
assert.equal(show(18,4.14).hp,0);
assert.equal(show(18,4.14).hideRocks.length,2);
assert.equal(show(18,4.14).warning,false);
console.log(clips.length,'clips /',frames,'samples. OK');
