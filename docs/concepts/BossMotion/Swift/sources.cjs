'use strict';
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../../../..'),base=path.resolve(__dirname,'..');
const output=path.join(root,'Builds/BossMotion/Swift');
const read=f=>fs.readFileSync(path.resolve(base,f));
const text=f=>read(f).toString('utf8').replace(/\r\n/g,'\n');
const json=f=>JSON.parse(text(f+'.json'));
const uri=(file,mime='image/png')=>'data:'+mime+';base64,'+read(file).toString('base64');
const game=path.join(root,'Assets/Resources');
const names=['warden','jarl','shield','hero','heroAxe','thrower','rock0','rock1','rock2','rock3'];
function reelSource(){
 const adapt=require('./Fire/motion.cjs');
 const north=['moves','hero','rig','effects','scene','Swift/North/motion','render'];
 const fire=['actor','score','arena','signals','stage'];
 const js=north.map(k=>text(k+'.js')).concat('window.northReel={draw:Battle.draw,clips};',
   fire.map(k=>adapt(k+'.js',text('Fire/'+k+'.js'))),
   'window.fireReel={draw:Battle.draw,clips};',text('Swift/clock.js'));
 return js.join('\n;\n');
}
function art(){
 const pics=Object.fromEntries(names.map(k=>[k,uri('Art/'+k+'.png')]));
 for(const n of ['gate','ice']){
   pics[n]=uri('Art/'+n+'.webp','image/webp');
   pics[n+'-board2x']=uri('Art/'+n+'-board2x.webp','image/webp');
 }
 for(const n of ['lord','Hall','Throne'])pics[n]=uri('Fire/Art/'+n+'.png');
 return pics;
}
function demos(){
 const context={};context.window=context;
 const run=f=>require('node:vm').runInNewContext(text(f+'.js'),context);
 run('moves');const north=context.clips;
 run('Fire/score');return north.concat(context.clips);
}
const groups=[[0,6],[6,18],[18,31]];
fs.mkdirSync(output,{recursive:true});
module.exports={fs,path,root,base,output,read,text,json,uri,game,names,reelSource,art,demos,groups};
