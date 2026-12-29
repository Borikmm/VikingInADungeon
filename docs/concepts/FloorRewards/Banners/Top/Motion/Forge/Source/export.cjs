'use strict';
// Run with Node.js, Playwright and a local Edge installation. Outputs stay under Forge/.
const fs=require('node:fs'),path=require('node:path');
const {pathToFileURL}=require('node:url');
const {chromium}=require('playwright');
const root=path.resolve(__dirname,'..');
function write(file,content){
 const target=path.resolve(root,file);
 if(!target.startsWith(root+path.sep))throw Error(file);
 fs.mkdirSync(path.dirname(target),{recursive:true});
 fs.writeFileSync(target,content);
}
const png=(name,data)=>write(name,Buffer.from(data,'base64'));
const json=(name,data)=>write(name,JSON.stringify(data,null,2)
 .replace(/\[\n\s+([-0-9.,\n\s]+?)\n\s+\]/g,(_,v)=>'['+v.replace(/\s+/g,'')+']')+'\n');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  const page=await browser.newPage();
  const errors=[];
  page.on('pageerror',err=>errors.push(err.message));
  await page.goto(pathToFileURL(path.resolve(root,'../index.html')).href+'?capture&variant=1');
  await page.evaluate(()=>ready);
  for(const name of ['library.js','paint.js'])await page.addScriptTag({path:path.resolve(__dirname,name)});
  const {files,rects,atlas,palette}=await page.evaluate(()=>ForgePaint.textures());
  for(const [name,bytes] of Object.entries(files))png(`PNG/${name}.png`,bytes);
  png('Atlas.png',atlas);
  const clips=await page.evaluate(()=>ForgeKit.clips);
  const entries=[];
  for(const clip of clips){
   for(const name of clip.textures)if(!rects[name])throw Error(name);
   const track=await page.evaluate(id=>ForgePaint.tracks(id),clip.id);
   if(track)clip.track=track;
   clip.sheets=[];
   for(const side of clip.burst?[0,1]:clip.ring?[0]:[]){
    const {info,image}=await page.evaluate(([c,i])=>ForgePaint.sheet(c,i),[clip,side]);
    const file='Sheets/'+clip.id+(clip.burst?(side?'-R':'-L'):'')+'.png';
    png(file,image);clip.sheets.push({file:'../'+file,...info});
   }
   const {id,name,group,anchor,preview}=clip;
   const file=`Clips/${id}.json`;
   entries.push({id,name,group,anchor,preview,file});
   json(file,clip);
  }
  if(errors.length)throw Error(errors.join('\n'));
  json('Effects.json',{
   name:'UI-07 · Искры кузни',status:'approved-preview',layout:'../../Layout.json',
   origin:'top-left',units:'1600x900',time:'seconds',angularUnit:'degrees unless Rad',
   atlas:{file:'Atlas.png',size:[1024,1024],pixelFormat:'RGBA8',alpha:'straight',padding:4,textures:rects},
   palette,order:['field','shade','back','cards','header','front','controls'],
   sourceParts:{lookup:'../../Layout.json',png:'../../PNG/',fileExtension:'png',
    groups:{heading:'header',wings:['medal/wing','wing/{tone}'],disc:'medal',compact:'compact',label:'kind',button:'select'},
    axe:'../../PNG/heading/axe.png',star:'../../PNG/tier/star.png',check:'../../PNG/glyph/taken.png',
    normal:'../../Blanks/Select/normal.png',hover:'../../Blanks/Select/hover.png',press:'../../Blanks/Select/press.png',
    chosen:'../../Blanks/Select/taken.png',muted:'../../Blanks/Select/muted.png',
    icon:'offers[].icon',wingsPivot:[[.88,.5],[.12,.5]],raycast:false},
   masks:{label:'exclude mark-kind box',medal:'relative to moving centre',tallY:[-78,70],compactY:[-46,46],button:'cta rect'},
   anchors:{axes:[[100,65],[804,65]],medal:'cx,cy,width',medalEffectScale:'medal.width * 0.288 / 69',
    edge:'x,y relative to card top-left',button:'x,y,width,height'},
   rim:{wide:[[12,20],[421,20],[421,600],[216.5,665],[12,600]],
    narrow:[[12,20],[356,20],[356,600],[184,665],[12,600]],
    compact:[[25,4],[462,4],[483,25],[483,293],[462,314],[25,314],[4,293],[4,25]],closed:true},
   grid:[{cards:[2,3],size:[433,670],gap:28,medal:[216.5,158,228],cta:[92.5,564,248,61]},
    {cards:[4],size:[368,670],gap:16,medal:[184,158,218],cta:[60,564,248,61]},
    {cards:[5,6],size:[487,320],gap:17,medal:[95,78.5,127],cta:[254,243,207,51]}],
   compact:{travel:.62,burstScale:.62,crestBob:.55,showPole:false},
   timeline:{start:0,firstDrop:.18,stagger:.145,flight:.35,land:.53,realConfirmation:.16,
    movie:{length:7,secondFocus:1.98,firstFocus:3.47,press:4.68,confirm:4.85}},
   clips:entries
  });
  console.log(entries.length+' clips, '+Object.keys(files).length+' textures');
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
