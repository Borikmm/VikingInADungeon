'use strict';
// Rebuild an offline viewer entirely from exported layers and track files.
const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../../../..');
const read=f=>fs.readFileSync(path.resolve(__dirname,f));
const get=f=>JSON.parse(read(f)),src=f=>read(f).toString('utf8');
const dest=path.join(root,'Builds/BossMotion/FireKit.html');
const uri=(file,mime)=>'data:'+mime+';base64,'+read(file).toString('base64');
const data={},images={},sounds={};
for(const name of ['Actors','Arena','Effects','Hud','Timeline']){
 const id=name.toLowerCase(),group=get(name+'/manifest.json');
 data[id]=group;if(name==='Timeline')continue;
 images[id]={};
 for(const item of group.entries||group.sprites){
   const f=name+'/'+item.file,key=id==='actors'?item.file:item.id;
   const pixels=read(f);
   assert.equal(pixels.toString('ascii',1,4),'PNG',f);
   assert.deepEqual([pixels.readUInt32BE(16),pixels.readUInt32BE(20)],item.atlas||item.size,f);
   assert(!images[id][key],key);
   images[id][key]=uri(f,'image/png');
 }
}
data.motion=get('Arena/motion.json');
data.poses=data.actors.clips.map(m=>get('Actors/'+m.file));
data.tracks=data.timeline.clips.map(m=>get('Timeline/'+m.file));
const soundPath=path.join(root,'Assets/Resources/Music/Saga');
let count=0;
for(const [k,track] of data.tracks.entries()){
 const poses=data.poses[k],fx=data.effects.shots[k];
 assert.equal(track.title,data.actors.clips[k].title);
 assert.equal(track.title,fx.title);
 for(const rows of [poses,track.samples,data.motion.clips[k].frames])assert.equal(rows.length,track.frames);
 for(const sample of track.samples){
   assert.equal(sample.length,data.timeline.fields.length);
   assert(sample[9].length===2?Array.isArray(sample[4])&&sample[4].length===2:sample[4]===null);
 }
 for(const frame of poses){
    assert(frame.length>0);
    for(const row of frame){
      assert(data.actors.sprites[row[0]]&&data.actors.roles[row[9]]);
      assert(row.length===10&&row.every(Number.isFinite));
    }
 }
 for(const cue of track.sounds)sounds[cue.name]??=uri(path.join(soundPath,cue.name+'.wav'),'audio/wav');
 for(const e of fx.events)assert(data.effects.entries.some(x=>x.id===e.id)&&e.at<e.end&&e.at>=0);
 count+=poses.length;
}
assert.equal(count,2053);
const zip=zlib.gzipSync(Buffer.from(JSON.stringify(data)),{level:8}).toString('base64');
const source=src('Viewer/page.htm').replace('/* STYLE */',()=>src('Viewer/style.css').replace('../../../../../../Assets/Resources/Fonts/Nunito-900.ttf',uri(path.join(root,'Assets/Resources/Fonts/Nunito-900.ttf'),'font/ttf')))
 .replace('/* BUNDLE */',()=>['Actors/replay.js','Arena/replay.js','replay.js','Viewer/player.js'].map(src).join('\n;\n'))
 .replace('/* INPUT */',()=>JSON.stringify({images,sounds,zip}));
fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,source);
console.log('Verified',count,'frames and',Object.values(images).reduce((n,g)=>n+Object.keys(g).length,0),'sprite sources.',dest,fs.statSync(dest).size);
