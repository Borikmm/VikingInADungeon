'use strict';
// Rebuild the isolated FX from the approved canvas. The preview sources stay unchanged.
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

async function setup(images) {
  const art = {};
  for (const [name, url] of Object.entries(images)) {
    const img = new Image();
    img.src = url;
    await img.decode();
    art[name] = img;
  }
  const { local, cell, add, poly, oval, hex, ring, star, crystal, light, mist, burst, pi, tau, smooth, out } = fx;
  const zero = [0,0], entries = [];
  function register(group, id, label, anchor, layer, radius, draw, duration=0, blend='normal', scale=2) {
    entries.push({group, id, label, anchor, layer, radius, draw, duration, blend, scale});
  }
  const addSet = group => (...args) => register(group, ...args);
  const shared = addSet('Common'), warden = addSet('Warden'), jarl = addSet('Jarl');
  const at = (c, x, y, draw) => local(c, [-x,-y], draw);
  // Read only the requested layer. Isolate other emitters by temporarily skipping nested FX.
  const scene = (c, number, t) => sampleBoss(c, art, clips[number-1], t);
  function glow(addTo, id, title, tint, anchor, layer='over') {
    addTo(id, title, anchor, layer, 64, c => light(c,zero,56,tint), 0,'add',3);
  }

  shared('FootShadow','Контактная тень','опора фигуры','ground',80,c=>groundShadow(c,zero,70));
  // Transparent fill closes the sixth edge for isolated, reusable hex outlines.
  shared('HeroCell','Контур героя','центр гекса','ground',80,c=>hex(c,zero,.91,'transparent','#ffbf2c',4));
  shared('Target','Основа предупреждения','центр гекса','ground',80,c=>{
    fx.target(c,[zero],.5,0,zero,true);
  });
  shared('Pulse','Светлая пульсация','центр гекса','ground',80,c=>hex(c,zero,1,'transparent','#fff2bf',1.8));
  warden('Bullseye','Метка удара','центр гекса','ground',24,c=>{
    oval(c,0,0,16,12,'','#ffe0b9',3); oval(c,0,0,5,4,'#ffecb7');
  },0,'normal',4);
  jarl('Arrow','Шевроны тарана','точка между соседями, вправо','ground',30,c=>{
    for(const x of [0,-12])
      poly(c,[[x-9,-14],[x+4,0],[x-9,14],[x-2,14],[x+11,0],[x-2,-14]],'#fff2ad','#a62813',1.6);
  },0,'normal',4);
  shared('Badge','Подложка урона','центр текста','over',46,c=>fx.danger(c,zero,0,tau/7),0,'normal',4);
  shared('StatusDisc','Диск защиты','центр значка','hud',28,c=>oval(c,0,0,23,23,'#100d19e0','#ffd46b',2),0,'normal',4);
  jarl('PlateDisc','Диск панциря','центр значка','hud',28,c=>oval(c,0,0,23,23,'#100d19e0','#8deaff',2),0,'normal',4);
  shared('EmptyDisc','Потраченная защита','центр значка','hud',28,c=>oval(c,0,0,23,23,'#100d19e0','#997d6e',2),0,'normal',4);
  jarl('PlateIcon','Значок пластины','центр диска','hud',28,c=>crystal(c,zero,34,20,-pi/2),0,'normal',4);

  for (const cold of [false,true]) {
    const put = cold ? jarl : warden;
    const prefix = cold ? 'Ice' : 'Fire';
    put(prefix+'Mist',cold?'Морозная пыль':'Пыль от шага','точка отрыва','ground',108,
      (c,t)=>mist(c,zero,t,cold),.67);
    put(prefix+'Hit',cold?'Ледяное попадание':'Огненное попадание','контакт','over',228,
      (c,t)=>burst(c,zero,t,cold),.70);
    put(prefix+'Break',cold?'Взрыв осколков':'Осколки при потере щита','контакт','over',500,
      (c,t)=>burst(c,zero,t,cold,1,true),.94,'normal',1.5);
    put(prefix+'Arc','Обычный замах','смещение от центра босса по направлению удара на 22 и вверх на 81','over',134,(c,t)=>{
      const s=scene(c,cold?7:1,.69+t);
      c.scale(s.pose.face,1);at(c,s.b[0]+22*s.pose.face,s.b[1]-81,s.effects[0]);
    },.36);
    glow(put,prefix+'Rage','Сияние ярости',cold?'#207ffa':'#ff4500','над опорой на 52','behind');
    const colors=cold?['#05dcff','#03bbfc']:['#ff4014','#ff2700'];
    for (const [n,tint] of colors.entries())
      put(prefix+'Eye'+(n+1),'Сияние глаза '+(n+1),'глаз','head',36,c=>flare(c,0,0,32,tint,1),0,'add');
  }
  warden('FuryArc','Мощный замах','смещение по направлению удара на 22 и вверх на 81','over',225,(c,t)=>{
    const s=sampleBoss(c,art,{...clips[4],zone:null},1.63+t);
    c.scale(s.pose.face,1);at(c,s.b[0]+22*s.pose.face,s.b[1]-81,s.effects[0]);
  },.44);
  warden('FloorCrack','Удар по плите','центр гекса','ground',76,(c,t)=>{
    const s=scene(c,2,1.83+t);
    at(c,...cell(clips[1].hero),s.ground[0]);
  },.89);
  warden('FloorRing','Ударная волна','центр гекса','ground',102,(c,t)=>ring(c,zero,20+out(t/.48)*73,1-t/.48),.48);
  warden('BashLines','Ускорение щита','центр Стража, атака влево','behind',119,c=>{
    const s=scene(c,2,1.83); at(c,...s.b,s.before[0]);
  });
  warden('ShieldPiece','Сектор щита','центр исходного щита','over',41,c=>{
    c.beginPath();c.moveTo(0,0);c.arc(0,0,35,0,2.1);c.closePath();c.clip();c.drawImage(art.shield,-32,-32,64,64);
  },0,'normal',4);
  warden('Spin','Вращение топора','рукоять','over',80,c=>fx.slash(c,zero,53,2.1,3.8,9,false,.94),0,'normal',3);
  warden('Trail','Частица шлейфа топора','на прошлой позиции рукояти','over',26,c=>oval(c,0,0,21,10.35,'#ff9023'),0,'normal',4);
  warden('Ember','Искра в зале','частица','ambient',13,c=>star(c,zero,7,'#ffec90'),0,'normal',6);
  glow(warden,'SpinLight','Ореол топора','#ff8700','рукоять');
  glow(warden,'HallTorch','Свет факела','#ff7010','факел','ambient');

  jarl('MeleeIce','Ряд шипов от секиры','центр гекса','ground',105,(c,t)=>{
    const s=scene(c,7,.90+t);at(c,...cell(clips[6].hero),s.ground[0]);
  },.50);
  jarl('MeleeRing','Кольцо от секиры','центр гекса','ground',88,(c,t)=>ring(c,zero,20+out(t/.46)*61,1-t/.46,true),.46);
  jarl('Shard','Ледяной снаряд','ось вправо','over',49,c=>crystal(c,zero,68,27,0),0,'normal',4);
  jarl('ShardTrail','След осколка','центр снаряда, вправо','over',124,(c,t)=>{
    const m=clips[7],time=.67+t, s=scene(c,8,time);
    const hand=add(s.b, s.pose.face*58,-59),aim=add(cell(m.hero),-10*s.pose.face,-48);
    const tip=fx.lerp(hand,aim,t/.46), angle=Math.atan2(aim[1]-hand[1],aim[0]-hand[0]);
    c.rotate(-angle);at(c,...tip,s.effects[0]);
  },.46);
  glow(jarl,'CastLight','Заряд в ладони','#15eaff','кисть','hand');
  glow(jarl,'ShardLight','Свет снаряда','#008cf9','центр осколка');
  jarl('RockRing','Кольцо цели тарана','центр глыбы','ground',58,c=>ring(c,zero,50,.88));
  for(let n=0;n<4;n++){
    jarl('RockGlow'+n,'Подсветка глыбы '+n,'центр гекса','ground',96,c=>{
      // Move the opaque source outside the canvas. Only its coloured penumbra is captured.
      c.shadowColor='#ff4212';c.shadowBlur=30;c.shadowOffsetX=600;
      c.drawImage(art['rock'+n],-345,-50,90,90);
    });
  }
  jarl('RockArrow','Цель над глыбой','над центром глыбы на 58','over',20,c=>poly(c,[[-14,-10],[14,-10],[0,3]],'#fff280','#991d17',3),0,'normal',4);
  jarl('RockShock','Кольцо разбитой глыбы','центр глыбы','ground',136,(c,t)=>ring(c,zero,23+out(t/.51)*105,1-t/.51,true),.51);
  jarl('Pinned','Пригвоздить','центр гекса Ярла','ground',74,c=>{
    const s=scene(c,15,.5);at(c,...cell(clips[14].boss),s.ground.at(-1));
  });
  jarl('WaveSpike','Шип волны','точка пути, наклон вправо','over',85,(c,t)=>{
    const z=out(t/.13)*(1-smooth((t-.19)/.29));
    crystal(c,[0,-27*z],69*z,32*z,-pi/2+.41);
  },.48);
  glow(jarl,'WaveLight','Свет шипа','#45cbff','над точкой пути на 12');
  jarl('RamLines','Разгон Ярла','центр Ярла, направление вправо','behind',208,(c,t)=>{
    const s=scene(c,9,1.44+t);
    at(c,...s.b,s.before[0]);
  },.61);
  glow(jarl,'RamLight','Свет разгона','#0fa6ff','вперёд на 22 и вверх на 62','behind');
  jarl('RamChip','Ледяной след','над точкой пути на 7','ground',22,c=>crystal(c,zero,23,13,0),0,'normal',4);
  jarl('Snow','Снежинка','частица','ambient',8,c=>oval(c,0,0,3,3,'#ffffff'),0,'normal',8);
  jarl('Blizzard','Метель','частица','ambient',16,c=>poly(c,[[-9,-7],[0,0]],null,'#ffffff',2.8),0,'normal',6);
  for(let n=0;n<5;n++){
    const sx=[373,410,461,514,571][n],sy=[113,68,16,24,76][n];
    jarl('Crown'+(n+1),'Зубец короны '+(n+1),'центр фрагмента','over',24,c=>{
      c.drawImage(art.jarl,sx,sy,62,136,-9,-18,18,37);
    },0,'normal',4);
  }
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
  const sections=[['Common','Общие слои','#efdcb8'],['Warden','Страж подземелья','#ffbb63'],['Jarl','Ледяной ярл','#7fe5ff']];
  const canvas=document.createElement('canvas'), cols=8, width=190, height=152;
  canvas.width=cols*width+64;
  canvas.height=sections.reduce((s,[id])=>s+76+height*Math.ceil(entries.filter(x=>x.group===id).length/cols),144);
  const c=canvas.getContext('2d');
  c.fillStyle='#0c101c';c.fillRect(0,0,canvas.width,canvas.height);
  c.fillStyle='#fff4de';c.font='700 36px Segoe UI';c.fillText('Атаки боссов    /    Эффекты',40,62);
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
      let [x,y,w,h]=e.frames[Math.floor(e.frames.length*(/Break|Hit/.test(e.id)?.14:.53))];
      if(/Break|Hit/.test(e.id)){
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

async function build() {
  const browser=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
  try {
    const page=await browser.newPage();
    const load=content=>page.addScriptTag({content});
    await load(read('moves.js').toString());
    await load(expose('rig.js','window.paintBoss=', 'window.flare=flare;'));
    const effects=read('effects.js').toString()
      .replace('if(directed){','if(false){')
      .replace("hex(c,[0,0],.91,null,","hex(c,[0,0],.91,'transparent',")
      .replace('hex(c,[0,0],.77+.095*beat','if(false)hex(c,[0,0],.77+.095*beat')
      .replace("txt(c,'−'+dmg","if(false)txt(c,'−'+dmg");
    assert.ok(effects.includes('if(false)hex')&&effects.includes('if(false)txt')&&effects.includes('if(false){'));
    await load(effects);
    await load(expose('render.js','window.Battle=', 'window.groundShadow=groundShadow;'));
    // Keep individual layers extractable without baking the ring, glow or mist twice.
    await load('window.originalFX=fx;window.fx={...fx,ring(){},mist(){},light(){},crystal(c,p,l,w,a){if(l!==68)originalFX.crystal(c,p,l,w,a)}};');
    await load(read('scene.js').toString());
    await load('window.fx=originalFX;');
    const images={};
    for (const name of ['shield','jarl','rock0','rock1','rock2','rock3'])images[name]='data:image/png;base64,'+read('Art/'+name+'.png').toString('base64');
    const ids=await page.evaluate(setup,images);
    const entries=[];
    for (const id of ids){
      const {entry,data}=await page.evaluate(sheet,id);
      fs.mkdirSync(output(entry.group),{recursive:true});
      await sharp(Buffer.from(data,'base64')).png({compressionLevel:9}).toFile(output(entry.file));
      entry.sha256=sha(output(entry.file));
      await verify(entry);entries.push(entry);
      console.log(id,entry.frames.length,entry.atlas.join(' x '));
    }
    const manifest={schema:1,canvas:[1920,1080],coordinates:'top-left, x right, y down',
      frameFields:['x','y','width','height','sampleTimeSec'],order:'row-major',entries};
    fs.writeFileSync(output('manifest.json'),JSON.stringify(manifest,null,2)+'\n');
    const preview = await page.evaluate(overview, entries.map(e=>({...e,
      url:'data:image/png;base64,'+fs.readFileSync(output(e.file)).toString('base64')
    })));
    await sharp(Buffer.from(preview,'base64')).webp({quality:95}).toFile(output('Overview.webp'));
    return manifest;
  } finally {await browser.close()}
}

(async()=>{
  const testing=process.argv.includes('--check');
  const manifest=testing ? JSON.parse(fs.readFileSync(output('manifest.json'),'utf8')) : await build();
  if(testing) for(const entry of manifest.entries){
    assert.equal(entry.sha256,sha(output(entry.file)),entry.id);
    await verify(entry);
  }
  const names=new Set(manifest.entries.map(e=>e.id));assert.equal(names.size,manifest.entries.length);
  for(const group of ['Common','Warden','Jarl']){
    const assets=manifest.entries.filter(e=>e.group===group);
    console.log(group,assets.length,'files,',assets.reduce((n,e)=>n+e.frames.length,0),'frames');
  }
})().catch(err=>{console.error(err); process.exitCode=1;});
