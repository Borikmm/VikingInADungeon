'use strict';
// Rebuild the isolated FX from the GD-16 preview. The preview sources stay unchanged.
const fs = require('node:fs');
const path = require('node:path');
const {createHash} = require('node:crypto');
const sha = filename => createHash('sha256').update(fs.readFileSync(filename)).digest('hex');
const assert = require('node:assert/strict');
const sharp = require('sharp');
const { chromium } = require('playwright');
const source = path.resolve(__dirname, '../..');
const output = name => path.join(__dirname, name);
const read = file => fs.readFileSync(path.join(source, file));
function expose(file, marker, injected) {
  const script = read(file).toString();
  assert.ok(script.includes(marker), file + ' changed. Check the export bindings.');
  return script.replace(marker, injected + '\n' + marker);
}

// Load the renderer on an isolated page. Static line work is split at the same
// anchors used by signals.js. The large motions call the preview functions.
function setup(){
  const {oval,poly,hex,light,slash,burst,mist,ring,local,out,smooth,pi}=fx;
  const {spray,flame,crack}=fireParts;
  const p=[0,0],entries=[];
  function group(group) {
    return function(id,label,anchor,layer,radius,draw,duration=0,scale=2,blend='normal'){
      entries.push({group,id,label,anchor,layer,radius,draw,duration,scale,blend});
    };
  }
  const marks=group('Markers'), impacts=group('Impact'), fire=group('Fire');
  const glow=(put,id,label,anchor,layer,r,color)=>
    put(id,label,anchor,layer,r+6,c=>light(c,p,r,color),0,2,'add');

  marks('Target','Красный гекс','центр угрозы','warning',78,c=>{
    hex(c,p,.945,'#a41623c9','#200e1d',6);hex(c,p,.92,'transparent','#ff4a38',5);
  });
  marks('WarningPulse','Пульсация контура','центр угрозы','warning',72,c=>hex(c,p,.836,'transparent','#ffb467',1.65),0,3);
  function cross(c,w){
    for(const [color,width] of [['#540e16',8],['#fff2c4',4.4]])
      for(const s of [-1,1])poly(c,[[-w,s*w],[w,-s*w]],null,color,width);
  }
  marks('Cross','Крест','центр угрозы','warning',24,c=>cross(c,15),0,4);
  marks('CrossSmall','Крест под героем','под центром на 24','warning',19,c=>cross(c,9),0,4);
  marks('AimRing','Прицел','цель прыжка или волны','warning',54,c=>oval(c,0,0,45,45*.77,null,'#ffcf4c',3),0,3);
  marks('AimTick','Риска прицела','центр риски','warning',14,c=>poly(c,[[0,-8],[0,8]],null,'#fff3ba',3.4),0,5);
  marks('AimIcon','Знак прыжка','слева от цели на 43 и ниже на 15','warning',23,c=>{
    oval(c,0,0,15,15,'#471223','#ffe9ad',2.4);
    poly(c,[[-8,4],[-7,-1],[-3,-7],[2,-7],[7,2]],null,'#fff2be',2.4);
    poly(c,[[1,4],[9,9],[10,-1]],'#ffdb67');
  },0,4);
  marks('Chevron','Направление луча','между соседями, вправо','warning',18,c=>{
    poly(c,[[-8,-10],[3,0],[-8,10]],null,'#68131a',7);
    poly(c,[[-8,-10],[3,0],[-8,10]],null,'#ffdf78',3);
  },0,4);
  marks('Crack','Тлеющий след','центр плиты','ash',66,c=>crack(c,p,0),0,3);
  marks('Cinder','Уголёк трещины','частица','ash',5,c=>oval(c,0,0,1.9,1.4,'#ffc844'),0,8);
  glow(marks,'CrackLight','Свет из трещины','ниже центра на 3','ash',32,'#ec5816');
  marks('BrokenTile','Провал при приземлении','плита-ловушка','ground',66,c=>hex(c,p,.83,'#251422'));
  marks('Pinned','Обездвиживание','центр клетки Владыки','ground',76,c=>{
    hex(c,p,.89,'#482156a6','#f8c166',3);
    for(const sign of [-1,1])local(c,[sign*46,7],()=>{
      poly(c,[[-4,3],[-4,-30],[4,-30],[4,3]],'#a8b8da','#171323',2);
      poly(c,[[-9,-26],[-9,-36],[9,-36],[9,-26]],'#fbc35e','#251623',3);
    },.4*sign);
  });
  marks('HeroCell','Метка героя','центр гекса героя','ground',76,c=>hex(c,p,.92,'transparent','#99f9e3',3));

  impacts('ImpactRing','Кольцо на отмеченной плите','центр гекса','ground',71,(c,t)=>ring(c,p,11+out(t/.31)*48,1-t/.28),.28);
  impacts('LandingRing','Волна приземления','место приземления','ground',174,(c,t)=>ring(c,p,29+out(t/.53)*136,1-t/.48),.48);
  impacts('Shock','Волна при гибели','опора погибшей цели','over',126,(c,t)=>ring(c,p,20+out(t/.6)*95,1-t/.6),.60);
  impacts('Dust','Пыль','место шага, приземления или гибели','ground',108,(c,t)=>mist(c,p,t,false),.67);
  impacts('Hit','Вспышка','точка контакта','over',228,(c,t)=>burst(c,p,t,false),.70);
  impacts('Burst','Крупные искры','точка разрушения','over',500,(c,t)=>burst(c,p,t,false,1,true),.94,1.5);
  impacts('StoneChip','Отдельный осколок','точка вращения','over',19,c=>{
    poly(c,[[-11,-2],[-1,-13],[9,-4],[7,6],[-3,7]],'#3c3345','#140e18',2.1);
    poly(c,[[-11,-2],[-1,-13],[9,-4],[-3,-6]],'#ffb040');
  },0,5);
  impacts('Spray','Осколки плиты','плита-ловушка','over',190,(c,t)=>spray(c,p,t),.75);
  impacts('AxeArc','Замах Владыки','над опорой на 84','over',180,(c,t)=>{
    const u=t/.45;slash(c,p,124,-.56-3.78*u,2.38,23,false,Math.sin(pi*u));
  },.45);
  for(const [id,r] of [['HeroArc',84],['FinalArc',119]]){
    impacts(id,id==='HeroArc'?'Дуга удара героя':'Последний взмах','между действующими фигурами','over',168,(c,t)=>{
      const u=t/.42;slash(c,p,r,-2.61+u*4.49,2.44,15,false,Math.sin(pi*u));
    },.42);
  }
  glow(impacts,'SoulLight','Свет при разделении','над опорой Короны на 82','over',132,'#fdb71c');

  // Use two half-caps for the endpoints. Only the middle rectangle stretches in X.
  for(const [id,tip] of [['Ray',false],['RayTip',true]]){
    fire(id,tip?'Конец луча':'Ствол луча',tip?'центр торца, вправо':'центр отрезка','beam',74,c=>{
      c.beginPath();c.rect(tip?0:-64,-28,tip?26:128,56);c.clip();
      for(const [w,color] of [[48,'#ff410b8c'],[29,'#ff7007'],[15,'#ffdb3b'],[7,'#fffde0']])
        poly(c,[[-100,0],[tip?0:100,0]],null,color,w+.01);
    },0,4);
  }
  glow(fire,'RayLight','Зарево от луча','центр гекса','ground',66,'#ff6900');
  glow(fire,'FlameLight','Свет под огнём','вверх на 27 с масштабом языка','ground',69,'#ff6111');
  for(let seed=0;seed<21;seed++)
    fire('Flame'+seed,'Огненный выброс '+seed,'точка пути или центр гекса','ground',121,
      (c,t)=>flame(c,p,t,1,seed),.58);
  window.entries=entries;
  return entries.map(x=>x.id);
}

function sheet(id) {
  const {draw, radius, duration, scale, ...meta}=entries.find(x=>x.id===id);
  const surface=(w,h)=>{const a=document.createElement('canvas');a.width=w;a.height=h;return a};
  const r=Math.ceil(radius*scale), width=2*r, canvas=surface(width,width);
  const c=canvas.getContext('2d',{willReadFrequently:true});
  c.lineCap=c.lineJoin='round'; c.imageSmoothingQuality='high';
  const count=duration?Math.ceil(duration*30):1;
  let left=r,right=r,top=r,bottom=r;
  const frames=[];
  for(let n=0;n<count;n++){
    const t=duration?(n+.5)*duration/count:0;
    c.clearRect(0,0,width,width);
    c.save();c.translate(r,r);c.scale(scale,scale);draw(c,t);c.restore();
    const d=c.getImageData(0,0,width,width).data;
    let visible=false;
    for(let i=3;i<d.length;i+=4) if(d[i]) {
      const px=i>>2, x=px%width,y=Math.floor(px/width);
      left=Math.min(left,x);right=Math.max(right,x);top=Math.min(top,y);bottom=Math.max(bottom,y);
      visible=true;
    }
    if(!visible) continue;
    frames.push({time:t,canvas:canvas.toDataURL()});
  }
  if(!frames.length || Math.min(left,top,width-right-1,width-bottom-1)<1)
    throw Error('Empty frame or clipping in '+id+': '+[left,top,right,bottom,width]);
  const inset=5;
  left-=inset;top-=inset;
  const w=Math.ceil((right+1+inset-left)/4)*4,h=Math.ceil((bottom+1+inset-top)/4)*4;
  const n=frames.length;
  const columns=Array.from({length:n},(_,i)=>i+1).sort((a,b)=>
    Math.max(a*w,Math.ceil(n/a)*h)-Math.max(b*w,Math.ceil(n/b)*h))[0];
  const rows=Math.ceil(n/columns);
  const result=surface(columns*w,rows*h);
  const ctx=result.getContext('2d');
  if(Math.max(result.width,result.height)>4096)throw Error(id+' exceeds 4096');
  const round=x=>Number(x.toFixed(7));
  const rects=[];
  return (async()=>{
    for(const [index,frame] of frames.entries()) {
      const x=index%columns*w,y=Math.floor(index/columns)*h;
      const image=new Image();image.src=frame.canvas;await image.decode();
      ctx.drawImage(image,left,top,w,h,x,y,w,h);
      rects.push([x,y,w,h,round(frame.time)]);
    }
    return {
      data:result.toDataURL().split(',')[1],
      entry:{...meta,file:meta.group+'/'+id+'.png', pixelsPerUnit:scale,
        duration,columns,rows,pivotPx:[r-left,r-top],
        unityPivot:[round((r-left)/w),round(1-(r-top)/h)],
        atlas:[result.width,result.height],sampleInterval:round(duration/count),frames:rects}
    };
  })();
}

async function verify(entry) {
  const {data,info}=await sharp(output(entry.file)).ensureAlpha().raw().toBuffer({resolveWithObject:true});
  assert.deepEqual([info.width,info.height],entry.atlas);
  const [px,py]=entry.pivotPx;
  for(const [x,y,w,h] of entry.frames) {
    assert(px>=0 && px<=w && py>=0 && py<=h);
    assert(x>=0 && y>=0 && x+w<=info.width && y+h<=info.height);
    let peak=0;
    for(let j=0;j<h;j++) for(let i=0;i<w;i++){
      const a=data[((j+y)*info.width+i+x)*4+3];
      if(i<4||j<4||i>=w-4||j>=h-4)assert.equal(a,0,entry.id+' padding');
      peak=Math.max(peak,a);
    }
    assert(peak>0,entry.id+' empty');
  }
}

async function overview(entries) {
  const sections=[['Markers','Метки и следы','#ffe6ba'],['Impact','Удары и разделение','#ffd273'],['Fire','Лучи и выбросы огня','#ff9563']];
  const canvas=document.createElement('canvas'), cols=8, width=190, height=152;
  canvas.width=cols*width+64;
  canvas.height=sections.reduce((s,[id])=>s+76+height*Math.ceil(entries.filter(x=>x.group===id).length/cols),144);
  const c=canvas.getContext('2d');
  c.fillStyle='#0c101c';c.fillRect(0,0,canvas.width,canvas.height);
  c.fillStyle='#fff4de';c.font='700 36px Segoe UI';c.fillText('Владыка пламени    /    Эффекты',40,62);
  c.fillStyle='#8c9fb4';c.font='600 19px Segoe UI';
  c.fillText('Цифра в углу показывает число кадров на листе. Свет, следы, указатели и частицы накладываются отдельно.',40,98);
  let base=112;
  for(const [id,title,tint] of sections){
    const group=entries.filter(e=>e.group===id);
    c.textAlign='left'; c.fillStyle=tint;c.font='700 25px Segoe UI';
    c.fillText(title,40,base+49);base+=76;
    for(const [i,e] of group.entries()){
      const left=32+i%cols*width,top=base+Math.floor(i/cols)*height;
      c.fillStyle='#1b263b';c.beginPath();c.roundRect(left+5,top,width-10,height-10,15);c.fill();
      const img=new Image();img.src=e.url;await img.decode();
      let [x,y,w,h]=e.frames[Math.floor(e.frames.length*(/Burst|Hit/.test(e.id)?.14:e.id.startsWith('Flame')?.23:.53))];
      if(/Burst|Hit/.test(e.id)){
        const [px,py]=e.pivotPx;
        const radius=Math.min(px,w-px,py,h-py,106*e.pixelsPerUnit);
        x+=px-radius;y+=py-radius;w=h=2*radius;
      }
      const m=Math.min((width-32)/w,(height-56)/h,1);
      c.drawImage(img,x,y,w,h,left+width/2-m*w/2,top+57-m*h/2,m*w,m*h);
      c.fillStyle='#cdd7e8';c.font='600 16px Segoe UI';c.textAlign='center';c.fillText(e.id,left+width/2,top+128);
      if(e.frames.length>1){
        c.fillStyle=tint;c.font='600 14px Segoe UI';c.textAlign='right';c.fillText(e.frames.length,left+width-18,top+22);
      }
    }
    base+=Math.ceil(group.length/cols)*height;
  }
  return canvas.toDataURL().split(',')[1];
}

async function build(){
  const browser=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
  try {
    const page=await browser.newPage();
    const load=content=>page.addScriptTag({content});
    await load(read('../effects.js').toString());
    await load(read('score.js').toString());
    // Isolate cinders and glow so they can be animated independently of the plate.
    await load('window.rawFX=fx;window.fx={...fx,oval(){},light(){}};');
    await load(expose('signals.js','window.FireSignals=', 'window.fireParts={spray,flame,crack};'));
    await load('window.fx=rawFX;');
    const ids=await page.evaluate(setup);
    const entries=[];
    for(const id of ids) {
      const {entry,data}=await page.evaluate(sheet,id);
      fs.mkdirSync(output(entry.group),{recursive:true});
      await sharp(Buffer.from(data,'base64')).png({compressionLevel:9}).toFile(output(entry.file));
      entry.sha256=sha(output(entry.file)); await verify(entry);entries.push(entry);
      console.log(id,entry.frames.length,entry.atlas.join(' x '));
    }
    const manifest={schema:1,canvas:[1920,1080],coordinates:'top-left, x right, y down',
      frameFields:['x','y','width','height','sampleTimeSec'],order:'row-major',entries,shots:timeline(entries)};
    fs.writeFileSync(output('manifest.json'),JSON.stringify(manifest,null,2)+'\n');
    const preview=await page.evaluate(overview,entries.map(e=>({...e,
      url:'data:image/png;base64,'+fs.readFileSync(output(e.file)).toString('base64')
    })));
    await sharp(Buffer.from(preview,'base64')).webp({quality:95}).toFile(output('Overview.webp'));
    return manifest;
  } finally {await browser.close()}
}

// Read scene data in a separate JS context. No player, audio or runtime files are started.
function cueSource(){
  const vm=require('node:vm');
  const scope=vm.createContext({});
  scope.window=scope;
  for(const name of ['../effects.js','score.js','stage.js'])
    vm.runInContext(read(name).toString(),scope,{filename:name});
  return scope;
}

const round=x=>Number(x.toFixed(7));
function timeline(entries){
  const {clips,fx,HexFire,Battle}=cueSource();
  const {cell}=fx;
  const {includes,unique}=HexFire;
  const lengths=new Map(entries.map(e=>[e.id,e.duration]));
  return clips.map((m,i)=>{
    const events=[];
    const emit=(id,at,anchor,params={},end=at+lengths.get(id))=>{
      assert(lengths.has(id),id);
      end=Math.min(end,m.duration);
      if(end>at)events.push({id,at:round(at),end:round(end),anchor,...params});
    };
    const death=role=>m.deaths?.find(d=>d.role===role||d.role==='both')?.at??m.duration;
    const axeDeath=death('axe');
    emit('HeroCell',0,'h',{},m.duration);
    if(m.pinned)emit('Pinned',0,m.boss,{},m.duration);
    for(const step of m.steps)emit('Dust',step.at,step.from,{scale:.54,reason:'step'});

    function crack(tile,start,end,trap=false) {
      const ext=trap?{fade:'trap',layer:'ground'}:{};
      emit('Crack',start,tile,ext,end);
      emit('Cinder',start,tile,{...ext,count:9},end);
      emit('CrackLight',start,tile,{...ext,offset:[0,3]},end);
    }
    const ash=new Map();
    for(const p of m.ash||[])ash.set(String(p),{p,at:0});
    function finishAsh(at){
      for(const {p,at:start} of ash.values())
        crack(p,start,Math.min(at,axeDeath,m.split?m.change.at:m.duration));
      ash.clear();
    }
    function emitFlame(at,anchor,seed,scale,extra={}){
      assert(seed>=0&&seed<=20);
      emit('Flame'+seed,at,anchor,{scale,...extra});
      emit('FlameLight',at,anchor,{scale,offset:[0,round(-27*scale)],...extra},at+.58);
    }
    // A cross switches size exactly where the moving hero enters/leaves a 42-pixel radius.
    // In these clips the only crossings occur at endpoints of adjacent player steps.
    function crosses(p,start,end,extra){
      const xy=cell(p);
      const near=t=>{
        const [x,y]=Battle.sample(m,t).h;
        return Math.hypot(x-xy[0],y-xy[1])<42;
      };
      let active=near(start),at=start;
      const write=until=>{
        emit(active?'CrossSmall':'Cross',at,p,{...extra,offset:[0,active?24:0],warningStart:start},until);
        at=until;
      };
      for(const step of m.steps){
        let lo=Math.max(start,step.at),hi=Math.min(end,step.at+.36);
        if(hi<=lo || near(hi)===active)continue;
        for(let j=0;j<30;j++){
          const mid=(lo+hi)/2;
          if(near(mid)===active)lo=mid;else hi=mid;
        }
        write((lo+hi)/2);
        active=!active;
      }
      write(end);
    }
    for(const [index,a] of m.attacks.entries()){
      const {at,start,src}=a, attack=index+1;
      const rays=a.rays?.flat()||[];
      const echo=a.echo||[];
      const live=unique([...(a.stripe||[]),...(at<axeDeath?echo:[]),...rays,...(a.target?[a.target]:[])]);
      for(const p of a.zone){
        const onlyEcho=includes(echo,p)&&!includes(rays,p)&&!HexFire.same(a.target||[],p);
        const end=onlyEcho?Math.min(at,axeDeath):at;
        if(end<=start)continue;
        for(const id of ['Target','WarningPulse'])emit(id,start,p,{attack},end);
        crosses(p,start,end,{attack});
      }
      if(a.stripe){
        emit('AxeArc',at-.32,'bp',{offset:[0,-84],mirror:'face>0',attack});
        for(const p of a.stripe)if(!ash.has(String(p)))ash.set(String(p),{p,at});
      }else finishAsh(at);
      if(a.target){
        emit('AimRing',start,a.target,{attack},at);
        emit('AimTick',start,a.target,{attack,count:4},at);
        emit('AimIcon',start,a.target,{attack,offset:[-43,15]},at);
      }
      for(const branch of a.rays||[]){
        if(!branch.length)continue;
        for(const [j,p] of branch.entries())
          emit('Chevron',start,p,{attack,from:j?branch[j-1]:src,index:j},at);
        const v={attack,from:src,first:branch[0],firstFraction:.41};
        emit('Ray',at,branch.at(-1),v,at+.38);
        emit('RayTip',at,branch.at(-1),{...v,count:2},at+.38);
      }
      if(a.kind==='wave')for(let j=0;j<=20;j++)
        emitFlame(at-.62+j*.031,a.target,j,.65,{from:src,progress:j/20,attack});
      for(const [j,p] of live.entries()){
        const onRay=includes(rays,p);
        emit('ImpactRing',at,p,{attack});
        if(onRay)emit('RayLight',at,p,{attack},at+.45);
        emitFlame(at,p,j,onRay?.58:a.stripe?.82:1.04,{attack});
        emit('Hit',at,p,{attack,offset:[0,-13],scale:onRay?.45:.76,layer:'ground',reason:'tile'});
      }
      if(a.kind==='jump'){
        emit('LandingRing',at,a.dest,{attack});
        emit('Dust',at,a.dest,{attack,scale:1.26,reason:'land'});
        if(a.trap) {
          emit('BrokenTile',at,a.dest,{attack},at+.48);
          crack(a.dest,at,at+.48,true);
          emit('Spray',at,a.dest,{attack,layer:'front'});
          emit('StoneChip',at,a.dest,{attack,count:22,alternativeTo:'Spray',layer:'front'},at+.75);
          emit('Burst',at,a.dest,{attack,scale:1.26,layer:'front',reason:'trap'});
        }
      }
    }
    finishAsh(m.duration);
    for(const e of m.damage)emit('Hit',e.at,e.p,{offset:[16,-52],scale:.97,reason:e.value?'hurt':'block'});
    if(m.change||m.deaths){
      const at=m.change?.at??m.deaths[0].at;
      const to=m.deaths?.[0]?.role==='crown'?'twin':'bp';
      emit(m.final?'FinalArc':'HeroArc',at-.3,to,{from:'hp',progress:.46,offset:[0,-70]});
      if(m.change)emit('Hit',at,'bp',{offset:[-21,-73],scale:.96,reason:'change'});
      if(m.transition)emit('Burst',at,'bp',{offset:[m.hp===241?-27:27,-130],scale:.9,reason:'horn'});
      if(m.split){
        emit('Hit',at+.4,'b',{offset:[-55,0],scale:.64,reason:'fall'});
        emit('Burst',at+.18,'b',{offset:[0,-131],scale:1.14,reason:'split'});
        emit('SoulLight',at+.29,'twin',{offset:[0,-82]},at+1.03);
      }
      for(const role of ['axe','crown']){
        const when=death(role);
        if(when===m.duration)continue;
        const anchor=role==='axe'?'bp':'twin';
        emit('Burst',when,anchor,{scale:1.54,offset:[0,-80],reason:'death'});
        emit('Dust',when,anchor,{scale:1.5,layer:'over',reason:'death'});
        emit('Shock',when,anchor,{reason:'death'});
      }
    }
    events.sort((a,b)=>a.at-b.at);
    return {number:i+1,title:m.title,duration:m.duration,events};
  });
}

function testTimes(manifest){
  const {entries,shots}=manifest;
  const {clips,Battle,HexFire,fx}=cueSource();
  const ids=new Set(entries.map(e=>e.id)),used=new Set();
  assert.equal(clips.length,13);
  assert.equal(shots.length,clips.length);
  assert.equal(JSON.stringify(timeline(entries)),JSON.stringify(shots),'Outdated GD-16 cues');
  const keys=points=>Array.from(points,String).sort();
  const list=a=>a.map(e=>e.anchor);
  let samples=0,total=0;
  for(const [index,m] of clips.entries()){
    const shot=shots[index],{events}=shot;
    const byId=id=>events.filter(e=>e.id===id);
    total+=events.length;
    for(const [n,e] of events.entries()){
      assert(ids.has(e.id),e.id);used.add(e.id);
      assert(e.at>=0&&e.at<e.end&&e.end<=m.duration,e.id);
      assert(n===0||e.at>=events[n-1].at);
      if(e.attack)assert(m.attacks[e.attack-1],e.id);
      for(const p of [e.anchor,e.from,e.first].filter(Boolean)){
        if(Array.isArray(p))assert(HexFire.onBoard(p),e.id);
        else assert(['h','b','hp','bp','twin'].includes(p),e.id);
      }
    }
    for(const [k,a] of m.attacks.entries()){
      const layer=id=>byId(id).filter(e=>e.attack===k+1);
      const state=Battle.sample(m,a.at);
      const zone=HexFire.unique([...(a.stripe||[]),...(state.axeGone?[]:a.echo||[]),
        ...(a.rays||[]).flat(),...(a.target?[a.target]:[])]);
      assert.deepEqual(keys(list(layer('ImpactRing'))),keys(zone),shot.title);
      assert(layer('ImpactRing').every(e=>e.at===a.at));
      assert.equal(layer('Ray').length,a.rays?.filter(v=>v.length).length||0);
      assert.equal(layer('RayLight').length,a.rays?.flat().length||0);
      assert.equal(layer('LandingRing').length,Number(a.kind==='jump'));
      assert.equal(layer('Spray').length,Number(!!a.trap));
      assert.equal(layer('FlameLight').filter(e=>'progress' in e).length,a.kind==='wave'?21:0);
    }
    assert.equal(byId('Shock').length,m.final?2:m.deaths?.length||0);
    assert.equal(byId('SoulLight').length,+!!m.split);
    assert.equal(byId('Dust').filter(e=>e.reason==='step').length,m.steps.length);
    assert.equal(byId('Hit').filter(e=>['hurt','block'].includes(e.reason)).length,m.damage.length);
    for(let n=0;n<Math.ceil(m.duration*30);n++){
      const t=n/30,s=Battle.sample(m,t);
      const shown=events.filter(e=>e.at<=t&&t<e.end);
      const tiles=id=>list(shown.filter(e=>e.id===id));
      const warning=m.attacks.find(a=>t>=a.start&&t<a.at);
      const danger=warning?.zone.filter(p=>!s.axeGone||HexFire.includes(warning.rays?.flat()||[],p))||[];
      const small=p=>{const [x,y]=fx.cell(p);return Math.hypot(s.h[0]-x,s.h[1]-y)<42};
      const check=(id,a)=>assert.deepEqual(keys(tiles(id)),keys(a),shot.title+' @ '+t+' '+id);
      check('Target',danger);
      check('WarningPulse',danger);
      check('Cross',danger.filter(p=>!small(p)));
      check('CrossSmall',danger.filter(small));
      check('AimRing',warning?.target?[warning.target]:[]);
      check('Chevron',warning?.rays?.flat()||[]);
      const activeAsh=list(shown.filter(e=>e.id==='Crack'&&!e.fade));
      assert.deepEqual(keys(activeAsh),keys(s.ashes),shot.title+' ash @ '+t);
      samples++;
    }
  }
  assert.deepEqual([...used].sort(),[...ids].sort());
  console.log(shots.length,'shots,',samples,'samples,',total,'FX cues OK');
}

(async()=>{
  const testing=process.argv.includes('--check');
  const manifest=testing ? JSON.parse(fs.readFileSync(output('manifest.json'),'utf8')) : await build();
  if(testing) for(const entry of manifest.entries){
    assert.equal(entry.sha256,sha(output(entry.file)),entry.id);
    await verify(entry);
  }
  const names=new Set(manifest.entries.map(e=>e.id));assert.equal(names.size,manifest.entries.length);
  testTimes(manifest);
  for(const group of ['Markers','Impact','Fire']){
    const assets=manifest.entries.filter(e=>e.group===group);
    console.log(group,assets.length,'files,',assets.reduce((n,e)=>n+e.frames.length,0),'frames');
  }
})().catch(err=>{console.error(err); process.exitCode=1;});
