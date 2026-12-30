// Artist export -> Unity world coordinates. Run from project root with sharp installed.
'use strict';
const fs = require('node:fs');
const {randomUUID} = require('node:crypto');
const sharp = require('sharp');
const source = 'docs/concepts/BossMotion/';
const output = 'Assets/Resources/Saga/Motion';
const read = file => JSON.parse(fs.readFileSync(source + file + '.json', 'utf8'));
const actors = read('Kit/Actors/manifest');
const fire = read('Fire/Kit/Actors/manifest');
const arena = read('Fire/Kit/Arena/manifest');
const effects = read('Kit/Effects/manifest');
const flames = read('Fire/Kit/Effects/manifest');
const hud = read('Fire/Kit/Hud/manifest');
const emitters = read('Fire/Kit/Arena/motion').emitters;

function meta(file, settings) {
    if (fs.existsSync(file + '.meta')) return;
    fs.writeFileSync(file + '.meta', 'fileFormatVersion: 2\nguid: ' + randomUUID().replaceAll('-', '') + '\n' + settings);
}
fs.mkdirSync(output, { recursive: true });
meta(output, 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n');
const importer = fs.readFileSync(output + '/../Menu.png.meta', 'utf8').split('TextureImporter:')[1]
    .replace('nPOTScale: 1','nPOTScale: 0').replace('alphaUsage: 0', 'alphaUsage: 1')
    .replace('alphaIsTransparency: 0', 'alphaIsTransparency: 1').replace('compressionQuality: 90', 'compressionQuality: 84');

const assets = [];
function add(sheet, dir, o, name, scale, size) {
    const [w, h] = o.size || o.atlas;
    const rects = o.frames || [[0,0,w,h,0]];
    const [x,y] = o.pivot || o.pivotPx || [w/2,h/2];
    let [width,height] = size || o.display || [rects[0][2], rects[0][3]];
    assets.push({ sheet, path: source + dir + '/' + o.file, name, scale,
        width, height, pivotX:x*width/rects[0][2], pivotY:y*height/rects[0][3],
        blend: +!!(o.blend && o.blend !== 'normal'), span:o.span || 0,
        interval:o.sampleInterval || 0, frames:rects.map(([x,y,w,h,t])=>({x,y,w,h,t})) });
}

for (const rig of ['Warden','Jarl']) {
    for (const o of actors.rigs[rig].layers) add('Actors', 'Kit/Actors', o, rig + '/' + o.key, .74);
}
for (const o of actors.props) add('Actors','Kit/Actors',o,o.key,.62,o.drawSize);
for (const o of fire.sprites.slice(21)) add('Actors','Fire/Kit/Actors',o,o.key,.53);
for (const o of hud.entries.filter(o=>!['Caption','Star'].includes(o.id))) {
    add('Actors','Fire/Kit/Hud',o,o.id,.46,o.atlas.map(n=>n/3));
}
for (const [prefix,manifest] of [['', effects],['Fire/', flames]]) {
    for (const o of manifest.entries) {
        const size = o.frames[0].slice(2,4).map(n=>n/o.pixelsPerUnit);
        add(prefix?'Inferno':'Impacts', prefix+'Kit/Effects',o,prefix+o.id,
            o.frames.length===1 ? Math.min(1,1.5/o.pixelsPerUnit) : .52/o.pixelsPerUnit, size);
    }
}
for (const o of arena.entries) {
    if (['Throne','Board'].includes(o.id)) continue;
    const scale = o.id==='Hall' ? .92 : o.group==='Floor' ? .54 : o.id==='Flame' ? .28 :
        o.id==='Dusk' ? 1 : Math.min(1,1.45/o.pixelsPerUnit);
    add('Hall','Fire/Kit/Arena',o,o.id,scale);
}
const index = new Map(assets.map((a,i)=>[a.name,i]));
if (index.size!==assets.length) throw Error('Duplicate sprite name');

// No trimming. Padding and cover both ends of a bone, even when its centre is stretched.
const edge=2048, pad=2;
function place(items,ratio) {
    const boxes = items.flatMap(a=>a.frames.map(f=>{
        f.width=Math.max(2, Math.round(f.w*a.scale*ratio));
        f.height=Math.max(2, Math.round(f.h*a.scale*ratio));
        return f;
    })).sort((a,b)=>b.height-a.height || b.width-a.width);
    const shelves=[];
    let y=0;
    for(const f of boxes){
        const w=f.width+2*pad,h=f.height+2*pad;
        let row=shelves.find(s=>s.x+w<=edge && s.h>=h);
        if (!row) {
            if(y+h>edge || w>edge)return false;
            row={x:0,y,h};shelves.push(row);y+=h;
        }
        f.left=row.x+pad; f.top=row.y+pad;row.x+=w;
    }
    return true;
}
async function pack(sheet) {
    const items = assets.filter(a=>a.sheet===sheet);
    let scale=1;
    while(!place(items,scale))scale*=.98;
    console.log(sheet, items.length, 'assets', items.reduce((n,a)=>n+a.frames.length,0),'frames, ratio',scale);
    const layers=[];
    for(const a of items){
        const image=await sharp(a.path).ensureAlpha().raw().toBuffer({resolveWithObject:true});
        const raw={width:image.info.width,height:image.info.height,channels:4};
        for(const f of a.frames){
            const data=await sharp(image.data,{raw}).extract({left:f.x,top:f.y,width:f.w,height:f.h})
                .resize(f.width,f.height,{fit:'fill'}).raw().toBuffer();
            layers.push({input:data,raw:{width:f.width,height:f.height,channels:4},left:f.left,top:f.top});
        }
    }
    const path=output+'/'+sheet+'.png';
    await sharp({create:{width:edge,height:edge,channels:4,background:'#00000000'}}).composite(layers).png().toFile(path);
    meta(path,'TextureImporter:'+importer);
}

function poses() {
    const clips=[];
    const file=i=>('0'+i).slice(-2);
    for(const n of [1,2,4,6,7,8,12,15,18]){
        const rows=read('Kit/Actors/Poses/'+file(n));
        const name=actors.clips[n-1].boss;
        const layers=actors.rigs[name].layers;
        const frames=rows.map(({bossRoot:[a,b,c,d,x,y],opacity,boss},i)=>{
            // Resolve world motion from the live path. Retain the wind-up and impact recoil.
            let dx=x-rows[0].bossRoot[4],dy=y-rows[0].bossRoot[5];
            if(n===12 && i>=43){
                const k=Math.min(1,(i-43)/19);
                dx=(1-k)*(rows[43].bossRoot[4]-rows[0].bossRoot[4]);
                dy=(1-k)*(rows[43].bossRoot[5]-rows[0].bossRoot[5]);
            }
            if(n===18){dx=x-rows[126].bossRoot[4];dy=y-rows[126].bossRoot[5];}
            const result=[];
            for(const [j,m] of boss.entries()){
                if(!m)continue;
                const [u,v,w,h,l,t,len=0]=m;
                result.push([index.get(name+'/'+layers[j].key), a*u+c*v,b*u+d*v,a*w+c*h,b*w+d*h,
                    dx+a*l+c*t,16+dy+b*l+d*t,opacity,len,1]);
            }
            return result;
        });
        clips.push([n,frames]);
    }
    for(const n of [1,2,3,4,6,7,8,9,10,12,13]){
        const {samples}=read('Fire/Kit/Timeline/'+file(n));
        const rows=read('Fire/Kit/Actors/Poses/'+file(n));
        const frames=rows.map((r,i)=>{
            const [b,,bp,,twin,face]=samples[i];
            const result=[];
            for(const [j,a,u,c,d,x,y,alpha,len,role] of r){
                if(![1,2,3,6,7].includes(role))continue;
                let [ox,oy]=b;
                if(role===2) ox=bp[0];
                if(role===3 && twin){
                    // The Crown is a real second enemy after the split. Remove the demo slot.
                    ox=twin[0];oy=twin[1]-16;
                }
                const mirror=face===1?-1:1;
                result.push([index.get(fire.sprites[j].key),a*mirror,u,c*mirror,d,(x-ox)*mirror,y-oy,alpha,len,role]);
            }
            return result;
        });
        clips.push([100+n,frames]);
    }
    return clips;
}

// Little endian, see BossAtlas.cs. Preserve event times and quantize only the matrix rows.
function write() {
    const buffer=Buffer.alloc(10_000_000);
    let p=0;
    const u8=n=>p=buffer.writeUInt8(n,p);
    const u16=n=>p=buffer.writeUInt16LE(n,p);
    const i16=n=>p=buffer.writeInt16LE(Math.round(n),p);
    const real=n=>p=buffer.writeFloatLE(n,p);
    function word(s) {u8(s.length);p+=buffer.write(s,p);}
    u16(assets.length);
    for(const a of assets){
        word(a.name);word(a.sheet);
        for(const n of [a.width,a.height,a.pivotX,a.pivotY,a.interval])real(n);
        u8(a.blend);u8(a.span);u16(a.frames.length);
        for(const f of a.frames){u16(f.left);u16(edge-f.top-f.height);u16(f.width);u16(f.height);real(f.t);}
    }
    const clips=poses();
    u8(clips.length);
    for(const [id,frames] of clips){
        u8(id);u16(frames.length);
        for(const rows of frames){
            u8(rows.length);
            for(const [sprite,a,b,c,d,x,y,alpha,len,role] of rows){
                if(sprite===undefined)throw Error('Missing sprite in '+id);
                u16(sprite);u8(role);u8(Math.round(alpha*255));
                for(const n of [a,b,c,d])i16(n*4096);
                i16(x*16);i16(y*16);u16(Math.round(len*16));
            }
        }
    }
    for(const key of ['drops','embers','flames','links','chips','flash','shards']){
        const rows=emitters[key];
        u16(rows.length);u8(rows[0].length);
        for(const row of rows)for(const n of row)real(typeof n==='string'?index.get(n):n);
    }
    const path=output+'/Motion.bytes';
    console.log('Motion',p,'bytes');
    fs.writeFileSync(path,buffer.subarray(0,p));
    meta(path,'TextScriptImporter:\n  externalObjects: {}\n');
}

(async()=>{
    for(const name of ['Actors','Impacts','Inferno','Hall'])await pack(name);
    write();
})().catch(err=>{console.error(err);process.exitCode=1;});
