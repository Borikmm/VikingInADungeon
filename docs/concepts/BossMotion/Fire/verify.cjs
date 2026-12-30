'use strict';
// Check only the authored GD-16 examples. There is no runtime combat simulation here.
const assert=require('node:assert/strict');
global.window={};
require('./score.js');
const {clips}=window;
const eq=assert.deepEqual;
const same=(p,q)=>String(p)===String(q);
const has=(tiles,p)=>tiles.some(v=>same(v,p));
const keys=tiles=>Array.from(new Set(tiles.map(String))).sort();
const index=([x,y])=>11*y+x;
const board=Array.from({length:88},(_,n)=>[n%11,Math.floor(n/11)]);
const dist=([x,y],[a,b])=>Math.max(Math.abs(x-a),Math.abs(y-b+(x%2-a%2)/2)+Math.abs(x-a)/2);
const adjacent=p=>board.filter(v=>dist(v,p)===1);
const closest=(cells,to)=>cells.sort((p,q)=>dist(p,to)-dist(q,to)||index(p)-index(q))[0];
// Independent direction check using doubled vertical coordinates.
const dir=[[0,2],[1,1],[1,-1],[0,-2],[-1,-1],[-1,1]];
const offset=([x,y],[a,b])=>[a-x,2*(b-y)+a%2-x%2];
const ray=(p,d)=>board.filter(q=>!same(q,p)&&same(offset(p,q),dir[d%6].map(k=>k*dist(p,q))))
 .sort((v,w)=>dist(v,p)-dist(w,p));

eq(clips.length,13);
eq(clips[0].hero,[3,0]);eq(clips[0].boss,[5,4]);eq(clips[0].hp,360);
assert(clips[0].steps[0].at<clips[0].attacks[0].start);
eq(clips.filter(m=>m.change).map(m=>[m.hp,m.change.after]),[[241,240],[121,120],[68,53]]);
const expected=['cut','','cut jump rays rays','jump jump jump','jump','wave','','cut cut jump','','cut rays rays','rays rays','cut echo',''];
let attacks=0,steps=0;
for(const [i,m] of clips.entries()){
 const at=t=>m.steps.filter(s=>s.at<=t).at(-1)?.to||m.hero;
 const dead=(role,t)=>m.deaths?.some(d=>d.at<=t&&(d.role===role||d.role==='both'));
 const sounds=(name,t)=>m.cues.filter(c=>c.name===name&&c.time===t).length;
 eq(m.attacks.map(a=>a.kind).join(' '),expected[i],m.title);
 assert(m.cues.every((c,j)=>c.time>=0&&c.time<m.duration&&(!j||m.cues[j-1].time<=c.time)));
 if(m.pair){
  const hp=m.change?.after??m.hp;
  eq(m.pair[0]+m.pair[1],hp);assert(m.pair.every(n=>n>0&&n<=30));
  if(m.split){
   eq(m.pair,[Math.ceil(hp/2),Math.floor(hp/2)]);
   eq(m.twin,closest(adjacent(m.boss).filter(p=>!same(p,m.hero)),m.hero));
  }
  assert(m.attacks.every(a=>!a.target));
 }
 let h=m.hero,b=m.boss,ash=[...(m.ash||[])],prev;
 for(const s of m.steps){
  steps++;eq(s.from,h);eq(dist(h,s.to),1);assert(has(board,s.to));
  const boss=m.attacks.filter(a=>a.dest&&a.at<s.at).at(-1)?.dest||m.boss;
  assert(!same(boss,s.to)&&(!m.twin||!same(m.twin,s.to)));h=s.to;
 }
 const hits=[];
 for(const a of m.attacks){
  attacks++;
  const {start,at:impact,hero,victim,src,kind}=a;
  assert(start>=(prev?.at||0)&&start<impact&&impact<m.duration);
  eq(hero,at(start));eq(victim,at(impact));
  eq(src,kind==='rays'&&m.twin?m.twin:b);
  const rays=a.rays?.flat()||[],echo=a.echo||[],stripe=a.stripe||[];
  const cells=keys([...rays,...echo,...stripe,...(a.target?[a.target]:[])]);
  eq(keys(a.zone),cells);eq(a.zone.length,cells.length);
  assert(adjacent(hero).some(p=>!has(a.zone,p)&&!same(p,b)&&(!m.twin||!same(p,m.twin))),m.title+' no exit');
  if(kind==='cut'){
   const tips=[a.axis,a.axis+3].map(d=>ray(hero,d)[0]);
   eq(keys(stripe),keys([hero,...tips].filter(p=>p&&!same(p,b))));
   if(prev?.kind==='cut'){assert.notEqual(a.axis,prev.axis);eq(start,prev.at)}
   ash.push(...stripe);
  }else{
   eq(keys(echo),keys(ash));eq(echo.length,keys(ash).length);ash=[];
   if(a.target){
    eq(a.target,hero);
    const direct=same(hero,victim);
    eq(a.dest,m.pinned?b:direct?closest(adjacent(hero),b):hero);
    eq(a.trap,!m.pinned&&!direct&&has(echo,hero));
    eq(sounds('BossPain',impact+.05),+a.trap);
    if(direct){const next=m.attacks[m.attacks.indexOf(a)+1];eq(next.start,impact);eq(next.echo,[])}
    b=a.dest;
   }else if(a.rays){
    eq(a.rays,[0,2,4].map(d=>ray(src,d+a.rotation)));
    if(prev?.rays){eq(start,prev.at);eq(a.rotation,prev.rotation+1)}
    else if(dir.some((_,d)=>has(ray(src,d),hero)))assert(has(rays,hero),m.title+' first wave misses axis');
   }
  }
  const crown=!dead('crown',impact)&&has(rays,victim);
  const direct=a.target&&same(a.target,victim);
  const axe=!dead('axe',impact)&&(has(echo,victim)||has(stripe,victim));
  if(crown||direct||axe){
   const block=i===3&&!prev;
   hits.push({at:impact,p:victim,value:block?0:direct?3:2,source:crown?'crown':direct?'target':'axe'});
  }
  prev=a;
 }
 eq(m.damage,hits,m.title);
 eq(m.cues.filter(c=>['ShieldBlock','Hurt'].includes(c.name)).map(c=>[c.time,c.name]),
    hits.map(d=>[d.at,d.value?'Hurt':'ShieldBlock']));
 eq(m.cues.filter(c=>c.name==='BossFall').length,Number(!!m.final));
}
eq(clips.filter(m=>m.attacks.some(a=>a.trap)).map(m=>m.hp-25),[187,149,79]);
eq(clips[7].attacks[2].echo.length,5);
const joint=clips[9].attacks[1],solo=clips[10].attacks[0];
assert(has(joint.echo,joint.victim)&&has(joint.rays.flat(),joint.victim));
assert(has(solo.echo,solo.victim)&&!has(solo.rays.flat(),solo.victim));
assert(clips[10].deaths[0].at>solo.start&&clips[10].deaths[0].at<solo.at);
eq(clips.slice(10).map(m=>m.deaths[0].role),['axe','crown','both']);
console.log(clips.length,'clips /',attacks,'attacks /',steps,'steps. GD-16 OK');
