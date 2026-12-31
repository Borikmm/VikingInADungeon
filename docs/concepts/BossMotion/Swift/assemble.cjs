'use strict';
const {fs,path,text,output,uri,art,game,reelSource,demos}=require('./sources.cjs');
const time=require('./clock.js'),sounds={},shots=demos();
const tracks=shots.map((m,i)=>{
 const map=time.timeline(m,i>=18);
 for(const cue of m.cues)sounds[cue.name]??=uri(path.join(game,'Music/Saga',cue.name+'.wav'),'audio/wav');
 return {floor:m.floor||100,title:m.title,duration:map.duration,keys:map.keys,
     contacts:map.hits.map(t=>[t,+map.real(t).toFixed(6)])};
});
const source=text('Swift/player.htm').replace('../../../../Assets/Resources/Fonts/Nunito-900.ttf',()=>uri(path.join(game,'Fonts/Nunito-900.ttf'),'font/ttf'))
 .replace('DATA_JSON',()=>JSON.stringify({images:art(),sounds}))
 .replace('REEL_CODE',()=>reelSource()).replace('PLAYER_CODE',()=>text('Swift/player.js'));
const file=path.join(output,'Bosses.html');
fs.writeFileSync(file,source);
fs.writeFileSync(path.join(output,'Timing.json'),JSON.stringify({unit:'s',columns:['source','display'],spec:time.spec,tracks},null,2)+'\n');
console.log(file,fs.statSync(file).size,'bytes,',tracks.length,'scenes,',tracks.reduce((n,t)=>n+t.duration,0).toFixed(2),'seconds');
