'use strict';
const fs=require('node:fs'),path=require('node:path'),{pathToFileURL}=require('node:url');
const {chromium}=require('playwright'),assert=require('node:assert/strict');
const kit=path.resolve(__dirname,'..').replaceAll('\\','/')+'/';
const base=path.resolve(kit,'../..').replaceAll('\\','/')+'/';
const save=(name,data)=>fs.writeFileSync(kit+name,JSON.stringify(data,null,2)+'\n');
const atlas=JSON.parse(fs.readFileSync(kit+'Atlas.json','utf8'));
const linkGeometry=JSON.parse(fs.readFileSync(base+'../TalentTree/Ash/Layout.json','utf8')).links;
async function record(page){
 const layout=await page.evaluate(async()=>{
  const geometry={canvas:[1600,900],origin:'top-left',units:'logical px',rect:'x y width height',reference:[1920,1080],
   fonts:{heading:'Ponomar Regular',labels:'Nunito 900',minimum:15},
   zOrder:['scene','shade','header','flag / compact','field','sparks','medal','art','tier','name','effect','description','notes','select','kind','scope','actions'],
   tones:colors.slice(1),raritySource:"RunReward.Rarity + 1 (IsPath: zero stars, use owner colour)",kindText,owners:pathLabels,ownerColors:{...traits,None:'common'},categories,
   interaction:{hover:{y:-5,brightness:1.07,glow:'#ffd65fdd'},focus:{outline:'#ffecab',width:3,offset:5},press:{y:2,brightness:1.18},chosen:{y:-3,glow:'#61fbbc',hueShiftButton:95},others:{saturate:.55,brightness:.62}},
   grid:{gap:28,fourGap:16,compactGap:17,smallRows:[[3,2],[3,3]],regular:[0,160,1600,694],withHeal:[0,145,1600,672]},
   window:{},examples:{},cards:{},sprites:parts.layers,offers:[]};
  const get=(el,origin=document.body)=>{
   const a=el.getBoundingClientRect(),b=origin.getBoundingClientRect();
   return [a.x-b.x,a.y-b.y,a.width,a.height].map(v=>Math.round(v*100)/100);
  };
  const labels=['illustration','rail','crest','art','mark-kind','quality','mark-scope','name','effect','description','notes','cta'];
  for(const [d,mode]of [[0,'four'],[6,'six'],[7,'five-with-heal'],[8,'three'],[10,'viking'],[11,'archer'],[9,'five'],[12,'three-with-heal']]){
   state.deal=d;reset();await settled();
   const deck=[...document.querySelectorAll('.reward')],el=deck[0];
   for(const cls of ['floor','banner','roll','inspect','heal']){
    const node=document.querySelector('.'+cls);
    if(cls==='banner'&&scenario().heal){geometry.window.bannerWithHeal=get(node);continue}
    if(node)geometry.window[cls]=get(node);
   }
   geometry.examples[mode]=deck.map(card=>get(card));
   if(['four','six','three','viking','archer'].includes(mode))geometry.cards[mode]=Object.fromEntries(labels.flatMap(k=>{
    const child=el.querySelector('.'+k);
    if(!child)return [];
    return [[k,{box:get(child,el),font:parseFloat(getComputedStyle(child).fontSize)}]];
   }));
  }
  state.inspect=true;draw();geometry.window.back=get(document.querySelector('.back'));
  state.deal=0;reset();
  function add(key,rank){
   const t=kitCard(key,1);
   geometry.offers.push({id:t.path?t.id.toLowerCase():t.id,...(rank?{rank}:{}),type:t.type,
    icon:t.sourceId,...(t.id==='edge'?{bow:'upgrades/edge-bow'}:{}),scope:t.scope,
    badge:t.owner,material:t.trait});
  }
  Object.keys(paths).forEach(id=>add(id));
  Object.keys(pickup).forEach(id=>add(id));
  for(const s of Object.values(skills))s.ranks.forEach((r,i)=>add([s.id,i+1],i+1));
  return geometry;
 });
 layout.links=linkGeometry;
 layout.linkRule={space:[1030,550],base:'wood',inactive:'amber',active:'mint',visibleIn:'UI-06'};
 return layout;
}

async function blanks(page){
 // Lay out the same individual PNGs on a transparent surface at double resolution.
 const list=await page.evaluate(()=>{
  const data=[];
  const place=(html,x,y,w,h)=>`<span style="position:absolute;left:${x}px;top:${y}px;width:${w}px;height:${h}px">${html}</span>`;
  function add(id,w,h,body,filter='none'){
   data.push({id,w,h,body:`<div style="width:${w}px;height:${h}px;position:relative;transform-origin:0 0;transform:scale(2);filter:${filter}">${body}</div>`});
  }
  for(const tone of parts.tones){
   const medal=layers('medal','',tone),flag=layers('flag','',tone);
   const compact=layers('compact','',tone),belt=layers('name','',tone);
   add('Flag/'+tone,430,670,flag);
   add('Medal/'+tone,300,220,medal);
   add('Ribbon/'+tone,400,61,belt);
   add('Tall/'+tone,433,670,place(flag,0,0,433,670)+place(layers('field','',tone),17.32,24,398.36,265)+place(medal,102.5,74.4,228,167.2)+place(belt,17.32,277,398.36,61)+place(layers('select',''),92.5,564,248,61));
   add('Compact/'+tone,487,320,compact+place(medal,31.5,32,127,93)+place(imageFor('rule/summary','slices'),27,157,433,1)+place(layers('select',''),254,243,207,51));
  }
  add('Header',904,155,place(layers('header',''),0,10,904,145));
  for(const k of Object.keys(kindText))add('Type/'+k,220,44,place(layers('kind','','',k==='path'?'common':k),16,0,188,44));
  for(const m of [...new Set([...Object.values(traits),'common','orange'])]){
   add('Scope/'+m,264,44,place(layers('scope','','',m),16,0,232,44));
  }
  for(const m of ['dark','teal'])add('Action/'+m,310,86,layers('action','','',m));
  for(const [k,f] of Object.entries({normal:'none',hover:'brightness(1.07)',press:'brightness(1.18)',taken:'hue-rotate(95deg)',muted:'saturate(.55) brightness(.62)'})){
   add('Select/'+k,262,65,layers('select',''),f);
  }
  document.querySelector('main').hidden=true;
  document.body.style.cssText='background:none;min-height:0';
  const stage=document.createElement('div');stage.id='blank';document.body.append(stage);
  return data;
 });
 const boxes={};
 for(const {id,w,h,body}of list){
  const filename=kit+'Blanks/'+id+'.png';
  fs.mkdirSync(path.dirname(filename),{recursive:true});
  await page.evaluate(async ({body,w,h})=>{
   const el=$('blank');el.style=`width:${w*2}px;height:${h*2}px;overflow:hidden`;el.innerHTML=body;
   await Promise.all([...el.querySelectorAll('img')].map(img=>img.decode()));
  },{body,w,h});
  await page.locator('#blank').screenshot({omitBackground:true,path:filename});
  boxes[id]=[w*2,h*2];
 }
 return boxes;
}

async function boards(page){
 await page.addStyleTag({content:`
 .kitboard{width:1920px;padding:38px 56px 44px;background:radial-gradient(ellipse at 30% 0%,#283e57,transparent 70%),#0a1422;color:#fff4d8}
 .topline,.legend{display:flex;align-items:center;gap:22px}
 .topline{padding-bottom:18px;border-bottom:1px solid #e1ba7259;margin-bottom:26px}
 .topline img{width:63px;height:63px}.topline strong{font:400 58px/1 Ponomar;color:#ffe9bb}
 .topline span{font-size:30px;color:#ffc350}.topline b{font-size:23px;margin-left:auto;color:#b1d5e0}
 .demo-row{display:flex;gap:14px;justify-content:space-between}
 #game.sample{width:auto;height:auto;position:relative;transform:none;overflow:visible;background:transparent}
 .kitboard .caption{font-size:27px;color:#ffdd91;display:flex;align-items:center;justify-content:center;gap:8px;margin-bottom:20px}
 .kitboard .caption i{display:grid;place-items:center;color:#142532;font-style:normal;width:37px;height:37px;font-size:23px;background:linear-gradient(#ffeb9c,#f7ae3e);border-radius:8px}
 .sample .tall{filter:drop-shadow(0 8px 7px #0007)}
 .sample .brilliant .art{animation:none}
 .kitboard .legend{border-top:1px solid #e1ba7259;margin-top:24px;padding-top:24px;justify-content:space-between}
 .kitboard .legend article{display:flex;gap:10px;align-items:center;font-size:24px;color:#c5e1ed}
 .kitboard .legend img{width:65px;height:65px;object-fit:contain}
 .kitboard .legend .wide img{width:172px}
 .kitboard .demo .reward:enabled:hover{transform:none;filter:none}
 .demo.focus .reward{transform:translateY(-5px);filter:drop-shadow(0 0 7px #ffd65fdd) brightness(1.07);outline:3px solid #ffecab;outline-offset:5px;border-radius:18px}
 .demo.press .reward{transform:translateY(2px);filter:brightness(1.18)}
 .demo.claim .reward{transform:translateY(-3px);filter:drop-shadow(0 0 8px #61fbbc)}
 .demo.off .reward{filter:saturate(.55) brightness(.62)}
 .kitboard .demo.early .name-ribbon,.kitboard .demo.early .frame img[data-sprite^="body/"],.kitboard .demo.early .frame img[data-sprite^="trim/text"],.kitboard .demo.early .frame img[data-sprite^="surface/hatch"]{visibility:hidden}
 .kitboard .sample .reward{pointer-events:none}
 `});
 for(const type of ['Layers','States']){
  await page.evaluate(async type=>{
   state.deal=5;reset();await settled();
   const first=document.querySelector('.reward').outerHTML;
   state.choice=0;draw();await settled();
   const chosen=document.querySelector('.picked').outerHTML;
   const layers=type==='Layers';
   const headline=layers?'Сборка карточки':'Состояния карточки';
   const states=layers?[['Ткань и перекладина','early no-medal no-cta no-text no-tier no-tags no-light no-icons'],['Рамки и медальон','no-text no-tier no-icons no-tags no-light'],['Значки и метки','no-text'],['Готовая награда','']]:
     [['Наведение и фокус','focus'],['Нажатие','press'],['Выбрано','claim'],['Другие карты','off']];
   const strip=states.map(([title,cls],i)=>`<article class="demo ${cls}"><div class="caption">${layers?`<i>${i+1}</i>`:''}${title}</div>${cls==='claim'?chosen:first}</article>`).join('');
   const labels=layers?[['type/talent','Талант'],['type/once','Разовая'],['type/boost','Усиление'],['portraits/Common','Общие'],['portraits/Guardian','Путь Стража'],['tier/star','Редкость'],['glyph/clock','Срок']]:
     [['glyph/eye','Осмотр'],['glyph/roll','Переброс'],['glyph/video','Бонус'],['glyph/rank','Уровень'],['glyph/warn','Предупреждение'],['glyph/check','Выбор']];
   const demo=document.createElement('section');
   demo.className='kitboard';
   $('game').id='backup';
   demo.innerHTML=`<div class="topline">${imageFor('type/talent')}<strong>Знамёна</strong><span>${headline}</span><b>Тип сверху &nbsp;·&nbsp; UI-07</b></div>
    <div id="game" class="sample demo-row flags badges mode-top">${strip}</div>
    <div class="legend">${labels.map(([key,title])=>`<article>${imageFor(key)}${title}</article>`).join('')}</div>`;
   document.body.prepend(demo);
   await Promise.all([...demo.querySelectorAll('img')].map(img=>img.decode()));
  },type);
  await page.locator('.kitboard').screenshot({path:kit+type+'.png'});
  await page.evaluate(()=>{document.querySelector('.kitboard').remove();$('backup').id='game'});
 }
}

async function catalog(page){
 await page.addStyleTag({content:`.booklet{width:1920px;padding:38px 44px;background:linear-gradient(160deg,#20364e,#101929 42%,#101722);color:#eaf1dc}
 .booklet .head{display:flex;align-items:center;gap:21px;padding-bottom:15px;border-bottom:1px solid #c99f494d}
 .booklet .head img{width:68px}.head strong{font:400 62px/1 Ponomar;color:#ffe9bb}.head b{font-size:30px;color:#99f5c2}.head em{font-size:23px;margin-left:auto;font-style:normal;color:#e4b75a}
 .booklet .items{display:grid;grid-template-columns:repeat(var(--cols),minmax(0,1fr));gap:7px}.booklet h2{color:#ffd785;margin:19px 0 9px;font-size:26px;display:flex;gap:23px;align-items:baseline}
 .booklet h2 span{font-size:19px;color:#83bfb6}.booklet article{display:flex;flex-direction:column;justify-content:center;align-items:center;padding:9px 5px 8px;gap:5px;border:1px solid #5b807d42;background:#1b3043;border-radius:12px;min-width:0}
 .booklet article div{display:flex;width:100%;height:var(--height);gap:8px;align-items:center;justify-content:center}.booklet article img{max-width:100%;height:100%;object-fit:contain;min-width:0;max-height:var(--height)}
 .booklet article span{font-size:16px;line-height:20px;text-align:center;white-space:nowrap;letter-spacing:-.3px}.booklet article small{font-size:13px;letter-spacing:0;color:#9ebebc}.booklet .links img{width:31%;height:100%}
 .booklet .links div{background:#0b1824;border-radius:6px;padding:6px}
 .booklet [data-name="button/shadow"],.booklet [data-name$="/shadow"],.booklet [data-name="panel/hatch"],.booklet [data-name="field/veil"],.booklet [data-name="field/inset"]{background:#536867}`});
 const stats=await page.evaluate(async atlas=>{
   const ids=Object.keys(atlas.sprites);
   const item=id=>{
     const [folder,name]=id.split('/');
     const t=folder==='talents'?skills[name]:null;
     return `<article data-name="${id}"><div>${imageFor(id,'example')}</div><span>${t?t.name:name}</span>${t?`<small>${name}</small>`:''}</article>`;
   };
   const rows=[
    ['Окно и заголовок',['window','heading','button'],11,92],
    ['Ткань и швы',['cloth','stitch','surface'],14,120],
    ['Подложка описания и крепления',['body','trim','jewel'],10,88],
    ['Имя и разделители',['name','rule'],10,58],
    ['Подсветка медальона',['fold','halo','rays','light','sparks'],10,76],
    ['Рамка медальона',['medal','center','wing'],9,82],
    ['Компактные карточки',['compact'],7,108],
    ['Тип и принадлежность',['label','folds'],9,56],
    ['Значки меток и редкость',['type','category','tier'],13,64],
    ['Таланты',['talents'],11,95],
    ['Пути и общие таланты',['portraits'],7,106],
    ['Разовые награды и усиления',['once','upgrades'],10,96],
    ['Кнопка выбора и обозначения',['select','glyph'],14,61]
   ];   let v=`<div class="booklet"><div class="head">${imageFor('type/talent','rune')}<strong>Знамёна</strong><b>Детали окна наград</b><em>${ids.length} PNG &nbsp;·&nbsp; ${ids.filter(k=>atlas.sprites[k].svg).length} SVG</em></div>`;
   for(const [caption,groups,n,height]of rows){
      const files=groups.flatMap(g=>ids.filter(id=>id.startsWith(g+'/')));
      v+=`<h2>${caption}<span>${groups.map(g=>`PNG/${g}`).join(' &nbsp; · &nbsp; ')}</span></h2>
      <div class="items" style="--cols:${n};--height:${height}px">${files.map(item).join('')}</div>`;
   }
   const lines=Object.values(atlas.lines).flat();
   v+=`<h2>Соединения<span>PNG/links &nbsp; · &nbsp; дерево, янтарная и мятная линии для каждого узла</span></h2>
     <div class="items links" style="--cols:8;--height:90px">${lines.map(({prefix})=>`<article><div>${['wood','amber','mint'].map(postfix=>imageFor(prefix+'-'+postfix,'example')).join('')}</div><span>${prefix}</span></article>`).join('')}</div></div>`;
   document.querySelector('main').hidden=true;document.body.insertAdjacentHTML('beforeend',v);
   const art=[...document.querySelectorAll('.booklet .example')];
   await Promise.all(art.map(i=>i.decode()));
   return {count:new Set(art.map(i=>i.src)).size,excess:[...document.querySelectorAll('.booklet article')].filter(el=>el.scrollWidth>el.offsetWidth+1).map(e=>e.dataset.name)};
 },{...atlas,lines:linkGeometry});
 console.log('Sheet',stats);assert.equal(stats.count,Object.keys(atlas.sprites).length);assert.deepEqual(stats.excess,[]);
 await page.locator('.booklet').screenshot({path:kit+'Sprites.png'});

}

async function connectionSheet(page){
 await page.addStyleTag({content:`
 #lines{width:1920px;padding:31px 48px 45px;background:linear-gradient(150deg,#1d354a,#0e1728 59%,#10322f)}
 #lines .intro{display:flex;align-items:center;gap:21px;padding-bottom:24px;color:#ffd782;font-size:28px}
 #lines strong{font:400 55px/1 Ponomar;color:#fff4d8}
 #lines .intro span{margin-left:auto;color:#b1d5e0;font-size:23px}
 #lines .maps{display:grid;grid-template-columns:1fr 1fr;gap:18px}
 #lines article{position:relative;overflow:hidden;height:473px;border:1px solid #49566b;background:radial-gradient(ellipse,#163936,#0d1f2c 80%);border-radius:20px}
 #lines h2{color:#ffdc91;position:absolute;top:17px;left:25px;font-size:26px;z-index:3}
 #lines .map{transform-origin:top left;position:absolute;top:33px;left:14px;transform:scale(.85);width:1030px;height:510px}
 #lines .map>img{position:absolute}
 #lines .orb{box-shadow:0 6px 10px #0008,0 0 0 3px #241606;border-radius:100%;background:#213949;border:5px solid #ffc45d;display:grid;place-items:center;position:absolute;transform:translate(-50%,-50%)}
 #lines .orb.active{border-color:#5bf6b9}
 #lines .orb img{width:78%;height:78%;object-fit:contain}
 #lines .orb.hero img{height:100%;width:100%;border-radius:100%}
 #lines .detail{padding:75px 32px 20px}
 #lines .item{display:flex;align-items:center;gap:38px;height:119px;border-top:1px solid #365560}
 #lines .item div{position:relative;width:245px;height:116px}
 #lines .item img{position:absolute;inset:0;width:100%;height:100%;object-fit:contain}
 #lines .item b{font-size:25px;color:#fff1cb;display:block;margin-bottom:5px}
 #lines .item span{font-size:22px;color:#9ebbd6}
 `});
 const tree=JSON.parse(fs.readFileSync(base+'../TalentTree/Ash/Layout.json','utf8'));
 await page.evaluate(async tree=>{
  const node=(x,y,key,active,hero=false)=>`<span class="orb ${active?'active':''} ${hero?'hero':''}" style="left:${x}px;top:${y}px;width:${hero?135:98}px;height:${hero?135:98}px">${imageFor(key)}</span>`;
  const panels=['Sniper','Guardian','Thrower'].map(key=>{
   const ids=tree.paths[key].slots,list=tree.links[ids.length];
   const strokes=list.map(({rect:[x,y,w,h],prefix},i)=>['wood',i%2?'amber':'mint'].map(mat=>`<img alt="" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px" src="${urlFor(prefix+'-'+mat)}">`).join('')).join('');
   return `<article><h2>${paths[key].name} · ${ids.length}</h2><div class="map">${strokes}${node(515,250,'portraits/'+key,false,true)}${list.map(({anchor:[x,y]},i)=>node(x,y,'talents/'+ids[i],i%2===0)).join('')}</div></article>`;
  });
  const samples=[['Основа ветви',['wood']],['Известный или закрытый узел',['wood','amber']],['Действующий талант',['wood','mint']]];
  const detail=samples.map(([label,ids])=>`<div class="item"><div>${ids.map(id=>imageFor('links/6/04-'+id)).join('')}</div><span><b>${label}</b>${ids.join(' + ')}</span></div>`).join('');
  const wrap=document.createElement('section');wrap.id='lines';
  wrap.innerHTML=`<div class="intro"><strong>Связи талантов</strong>Иггдрасиль<span>16 ветвей &nbsp;·&nbsp; 48 отдельных слоёв</span></div><div class="maps">${panels.join('')}<article class="detail"><h2>Слои одной линии</h2>${detail}</article></div>`;
  document.body.prepend(wrap);await Promise.all([...wrap.querySelectorAll('img')].map(img=>img.decode()));
 },tree);
 await page.locator('#lines').screenshot({path:kit+'Links.png'});
 await page.evaluate(()=>$('lines').remove());
}

async function main(){
 const browser=await chromium.launch({channel:'msedge',headless:true});
 const page=await browser.newPage({viewport:{width:1600,height:900},deviceScaleFactor:1});
 const errors=[];
 page.on('requestfailed',r=>errors.push(r.url()));
 page.on('pageerror',e=>errors.push(e.message));
 const open=async()=>{await page.goto(pathToFileURL(kit+'index.html').href+'?capture');await page.evaluate(()=>ready)};
 const targets=process.argv.slice(2);
 const should=id=>!targets.length||targets.includes(id);
 try{
  await open();await page.mouse.move(0,0);
  const layout=await record(page);
  await page.setViewportSize({width:1920,height:1080});
  if(should('frames')){
   for(const [d,name]of [[0,'Assembly'],[6,'Compact'],[11,'Paths'],[5,'Trio']]){
    await page.evaluate(async d=>{state.deal=d;reset();await settled();await settled()},d);
    await page.screenshot({path:kit+name+'.png'});
   }
  }
  if(should('boards'))await boards(page);
  if(should('lines'))await connectionSheet(page);
  if(should('catalog')){await open();await catalog(page)}
  if(should('blanks')){
   await open();
   layout.blankPixels=await blanks(page);
   save('Layout.json',layout);
   console.log('Templates',Object.keys(layout.blankPixels).length,'offers',layout.offers.length);
  }
  assert.deepEqual(errors,[]);
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exit(1)});
