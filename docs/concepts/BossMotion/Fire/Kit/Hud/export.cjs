'use strict';
// Capture the authored HUD one layer at a time in its own local coordinates.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {chromium}=require('playwright');
const sharp=require('sharp');
const dir=__dirname,fire=path.resolve(dir,'../..');
const read=f=>fs.readFileSync(path.join(fire,f),'utf8');
const png=f=>'data:image/png;base64,'+fs.readFileSync(path.join(fire,f)).toString('base64');
const check=process.argv.includes('--check');
function put(name,data){
 const file=path.join(dir,name);
 if(check&&typeof data==='string')assert.equal(fs.readFileSync(file,'utf8').replace(/\r\n/g,'\n'),data,name+' differs from source');
 else if(check)assert(fs.readFileSync(file).equals(Buffer.from(data)),name+' differs from source');
 else fs.writeFileSync(file,data);
}
async function main(){
 const engine=await chromium.launch({channel:process.env.FX_BROWSER||'msedge',args:['--disable-gpu']});
 try{
  const page=await engine.newPage();
  const code=read('stage.js')
    .replace('function pane(c,x,y,w,h,body,stroke,r=13){','function pane(c,x,y,w,h,body,stroke,r=13){if(!capturePane(x,y,w,h))return;')
    .replace('if(type===\'lord\')c.drawImage','if(captureIcon()&&type===\'lord\')c.drawImage')
    .replace('if(type===\'axe\')local','if(captureIcon()&&type===\'axe\')local')
    .replace('if(type===\'crown\'){','if(captureIcon()&&type===\'crown\'){')
    .replace('},0,hp?1:.71);','},0,1);')
    .replace('for(const sign of [-1,1])star','if(captureStar())for(const sign of [-1,1])star')
    .replace('window.Battle={sample,camera,draw};','window.exportHud=hud;');
  await page.addScriptTag({content:read('../effects.js')});
  await page.addScriptTag({content:read('actor.js')});
  await page.addScriptTag({content:'window.HexFire={};fx.txt=()=>{};'+code});
  const result=await page.evaluate(async src=>{
    const i={lord:new Image()};i.lord.src=src;await i.lord.decode();
    const canvas=document.createElement('canvas'),c=canvas.getContext('2d'),layers=[];
    const scale=3,pad=3;
    function take(id,role,rect,border,source,dead=false){
      const [x,y,w,h]=rect;
      const base=role==='crown'?495:27;
      canvas.width=(w+pad*2)*scale;canvas.height=(h+pad*2)*scale;
      c.lineJoin='round';c.lineCap='round';c.imageSmoothingQuality='high';
      c.scale(scale,scale);c.translate(pad-x-base,pad-y-22);
      let active=false;
      window.capturePane=(u,v)=>{
        if(u===0&&v===0)active=!active;
        if(!role)return source==='phase'?u===1508:source==='caption'&&v===923;
        return active===('crown'!==role)&&u===x&&v===y&&source!=='icon';
      };
      window.captureIcon=()=>source==='icon'&&active===('crown'!==role);
      window.captureStar=()=>source==='star';
      const state={hp:360,phase:1,label:'',pair:role!=='lord',axeGone:dead,crownGone:dead};
      exportHud(c,i,{pair:[30,30],title:''},0,state);
      layers.push({id,file:id+'.png',role:role||'reference',type:source,rect,atlas:[canvas.width,canvas.height],
        pad:pad*scale,pixelsPerUnit:scale,unityPivot:[.5,.5],border: Array(4).fill(border?(border+pad)*scale:0),
        data:canvas.toDataURL('image/png').split(',')[1]});
    }
    for(const [role,id,dead] of [['lord','Gold',false],['crown','Amber',false],['axe','Spent',true]]){
      take(id+'Base',role,[0,0,458,90],16,'base',dead);
      take(id+'Socket',role,[10,9,72,72],12,'socket',dead);
      take(id+'Track',role,[97,48,344,30],8,'track',dead);
      if(!dead)take(id+'Fill',role,[100,51,338,24],6,'fill');
    }
    for(const role of ['lord','axe','crown'])take('Icon'+role[0].toUpperCase()+role.slice(1),role,[11,10,70,70],0,'icon');
    take('Phase',null,[1508-27,0,385,90],16,'phase');
    take('Caption',null,[960-342-27,923-22,684,135],19,'caption');
    take('Star',null,[960-342+29-12-27,987-12-22,24,24],0,'star');
    return layers;
  },png('Art/lord.png'));
  const assets=[],tiles=[];
  const book={schema:1,canvas:[1920,1080],coordinates:'top left, x right y down',slots:{lord:[27,22],axe:[27,22],crown:[495,22],reference:[27,22]},
    label:{origin:[96,26],alignment:'left',size:29},amount:{origin:[268,63],alignment:'center',size:22},
    inactiveAlpha:.71,fillMask:[100,51,338,24],entries:assets};
  for(const [j,item] of result.entries()){
    const {data,...entry}=item;
    const source=Buffer.from(data,'base64'),meta=await sharp(source).metadata();
    assert.deepEqual([meta.width,meta.height],entry.atlas);
    const alpha=await sharp(source).extractChannel(3).raw().toBuffer();
    assert(alpha.some(v=>v>240)&&alpha[0]===0&&alpha.at(-1)===0,entry.id);
    const pixels=await sharp(source).png({compressionLevel:9}).toBuffer();
    put(entry.file,pixels);assets.push(entry);
    const tile=await sharp(source).resize(410,94,{fit:'inside'}).png().toBuffer({resolveWithObject:true});
    const left=470*(j%3),top=150*Math.floor(j/3);
    tiles.push({input:tile.data,left:left+Math.round((470-tile.info.width)/2),top:top+Math.round((110-tile.info.height)/2)});
    tiles.push({input:Buffer.from('<svg width="470" height="36"><text x="235" y="23" text-anchor="middle" fill="#eddbb6" font-family="Segoe UI" font-size="18">'+entry.id+'</text></svg>'),left,top:top+108});
  }
  put('manifest.json',JSON.stringify(book,null,2)+'\n');
  if(!check)await sharp({create:{width:1410,height:150*Math.ceil(assets.length/3),channels:3,background:'#191b28'}}).composite(tiles).webp({quality:95}).toFile(path.join(dir,'Overview.webp'));
  console.log(assets.length,'HUD sprites',check?'verified':'written');
 }finally{await engine.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
