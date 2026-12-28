'use strict';
 // The catalogue and profile are the same read-only examples as in the five concepts.
 const {byId,branch,heroes,pathsOf,state:S,baseRank,status,stat,active,list,shownName,pathKey}=Game;
 const $=id=>document.getElementById(id);
 const chapters={paths:'Таланты пути',shared:'Общие',boosts:'Усиления',active:'В вылазке'};
 const run=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
 const runLabel=['I','II','III','IV'];
 const escapeText=value=>String(value??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
 const accent=v=>escapeText(v).replace(/([+−]?\d+(?:–\d+)?(?:-й)?)/g,'<b>$1</b>');
 const img=(path,cls='layer',css='')=>`<img alt="" draggable="false" class="${cls}" style="${css}" src="PNG/${path}.png">`;
 const plate=(fill,rim='gold')=>`<canvas class="slice" data-slice="${fill}"></canvas><canvas class="slice" data-slice="button/rim-${rim}"></canvas>`;
 const glyph=(name,color)=>img('glyph/'+name+'-'+color,'glyph');
 const check=()=>`<span class="claim">${img('badge/circle')}${glyph('check','ink')}</span>`;
 function icon(t){
   if(!status(t).known)return img('glyph/question','mark');
   const key=t.root||t.branch?'portraits/'+(t.root?(S.hero?'Sniper':'Viking'):t.id)
      :t.upgrade?'upgrades/'+(t.id==='edge'?(S.hero?'edge-bow':'edge-axe'):t.id):'talents/'+t.id;
   return img(key,'icon',`--s:${t.root||t.branch?1.08:.87}`);
 }
 function headerBar(){
   const [n,max]=stat();
   return `<header class="gamebar">
     <button class="back" data-action="back">${plate('button/teal')}${glyph('back','gold')}Назад</button>
     <div class="game-title">${img('ornament/title','deco')}<h1>Древо умений</h1>${img('ornament/title','deco')}</div>
     <button class="discovered" data-id="${heroes[S.hero].id}">${plate('button/teal')}${img('glyph/tree','rune')}
      <div><span>Открыто <strong>${n}</strong> / ${max}</span><div class="meter"><i style="width:${n/max*100}%"></i></div></div>
     </button></header>`;
 }
 function chapterBar(){
   return `<nav class="sections" aria-label="Разделы древа">${Object.entries(chapters).map(([k,label])=>{
     const open=S.section===k;
     return `<button data-section="${k}" aria-pressed="${open}">${open?plate('button/amber','amber'):plate('button/teal')}${glyph(k,open?'dark':'gold')}${label}${k==='active'?`<em>${active().length}</em>`:''}</button>`;
   }).join('')}</nav>`;
 }
 function branchButton(t){
   const s=status(t),open=S.path===t.id&&S.section==='paths',key=s.known?pathKey(t):'sealed';
   return `<button class="branch ${key}" data-branch="${t.id}" aria-pressed="${open}">
      ${plate(`path/${key}-${open?'selected':'idle'}`,open?'selected':'gold')}
      <span class="portrait-frame">${icon(t)}</span><span>${s.known?t.name:'Закрыто'}</span>${s.active?check():''}
     </button>`;
 }
 function medal(){
   const t=branch[S.path],s=status(t),key=s.known?pathKey(t):'sealed';
   return `<button style="left:515px;top:250px" class="focus-medal" data-id="${t.id}" aria-label="${shownName(t)}" aria-pressed="${S.id===t.id}">
      ${img('portrait/halo','center halo')}${img('portrait/band','center band')}
      <span>${icon(t)}</span><b style="--sprite:url(PNG/name/path-${key}.png)">${s.known?t.name:'Закрыто'}</b></button>`;
 }
 function rankLine(t){
   const s=status(t);
   if(!s.known)return '';
   if(t.upgrade)return s.count?`<span class="amount">×${s.count}</span>`:'';
   const max=t.ranks.length;
   if(max===1)return '';
   return `<span class="pips" aria-label="Ранг ${s.count} из ${max}">${run(max,i=>img('rank/'+(i<s.count?'filled':'empty'),'pip'))}</span>`;
 }
 function coin(t,shape,face,owned=false){
   const selected=face==='selected'&&shape!=='relic';
   return `<span class="coin">
     ${selected?img('orb/glow','center aureole')+img('orb/pointer','pointer left')+img('orb/pointer','pointer right'):''}
     ${img(shape+'/shadow','layer shadow')}${shape==='relic'?img('relic/band','center band'):''}
     ${img(shape+'/face-'+face)}${img(shape+'/ring-'+face)}
     <span class="disk">${icon(t)}</span>${owned?check():''}</span>`;
 }
 function node(t,x,y,size){
   const s=status(t),read=S.id===t.id,face=s.active?'active':s.known?'known':'locked';
   return `<button class="node ${size} ${face}" data-id="${t.id}" aria-pressed="${read}"
     style="left:${x}px;top:${y}px" aria-label="${shownName(t)}${s.active?', в этой вылазке':''}">
     ${coin(t,size,read?'selected':face,s.active)}
     <span class="node-info"><span>${s.known?escapeText(t.name):'Закрыто'}</span>${rankLine(t)}</span>
    </button>`;
 }
 function link(line,on){
   const [x,y,w,h]=line.rect;
   const box=`left:${x}px;top:${y}px;width:${w}px;height:${h}px`;
   return img(line.prefix+'-wood','wire',box)+img(line.prefix+(on?'-mint':'-amber'),'wire',box);
 }
 function landscape(nodes){
   const lines=connectors[nodes.length];
   const tree=['halo','trunk','boughs','roots','leaves-left','boughs','roots','leaves-right','lights'];
   return tree.map((key,i)=>img('tree/'+key,'layer'+(i===5||i===6?' mirror':''))).join('')+
    lines.map((line,i)=>link(line,status(nodes[i]).active)).join('')+medal()+
    nodes.map((t,i)=>node(t,...lines[i].anchor,'orb')).join('');
 }

function collection(nodes){
 if(!nodes.length)return `<div class="empty">${glyph('active','gold')}<b>Пока нет талантов</b><span>Выбирай карты после боя.</span><button data-section="paths">К путям</button></div>`;
 const cols=nodes.length>6?4:nodes.length>4?3:nodes.length;
 const rows=Math.ceil(nodes.length/cols);
 const w=1016;
 const h=497;
 const step=Math.min(215,h/Math.min(rows,4));
 const positions=nodes.map((_,i)=>{
   const k=Math.floor(i/cols),size=Math.min(cols,nodes.length-k*cols);
   return [w/2+((i%cols)-(size-1)/2)*w/cols,h/2+(k-(Math.min(4,rows)-1)/2)*step-(rows>2?21:15)];
 });
 return `<div class="collection${rows>4?' scrollable':''}" style="width:${w}px;height:${h}px;--rows-height:${step*rows}px">${nodes.map((t,i)=>node(t,...positions[i],nodes.length>8?'small':'socket')).join('')}</div>`;
}

function details(){
 const t=byId[S.id]||heroes[S.hero],s=status(t),isUnseen=!s.known;
 const max=t.ranks?.length||1;
 const rank=isUnseen?1:Math.min(S.rank||s.count||1,max);
 const card=isUnseen?{effect:t.branch?'Путь героя':'Новое умение',description:t.branch?'Выбери этот путь перед пятым этажом, чтобы узнать его особенности.':'Выбери эту карту после боя. Тогда здесь появится её описание.',duration:'Открытия сохраняются'}:t.ranks?t.ranks[rank-1]:t;
 const selectedHere=s.active&&(!baseRank(t)||rank<=s.count);
 const flag=isUnseen?'Неизвестно':selectedHere?'В этой вылазке'+(t.upgrade&&s.count>1?' ×'+s.count:''):'Открыто ранее';
 const caption=shownName(t);
 const family=t.root?'Герой':isUnseen?'Не открыто':t.branch?'Путь героя':t.upgrade||t.id==='speed'?'Усиление':t.path==='None'?'Общий талант':branch[t.path].name;
 const context=t.excluded?.includes(S.path)&&s.known?'После выбора пути «'+branch[S.path].name+'» карта не выпадает.':t.group===3&&s.known?'Один из двух приёмов возврата':t.group===1&&s.known?'С 9-го этажа · один из трёх':t.group===2&&s.known?'С 17-го этажа · один из трёх':'';
 const footer=card.warning||context||(t.root?'Открытия сохраняются':'')||card.duration?.replace(/^Уровень \d\/\d\s*·?\s*/,'')||'До конца вылазки';
 const trim=['shadow','backing','hatch','outline','keyline'].map(k=>img('panel/'+k,'layer '+k)).join('')+
  ['tl','tr','bl','br'].map(id=>img('panel/corner','corner '+id)).join('');
 const opts=baseRank(t)&&s.known?`<div class="ranks">${run(max,i=>`<button data-rank="${i+1}" ${i>=s.seen?'disabled':''} aria-label="Ранг ${i+1}" aria-pressed="${rank===i+1}">${i<s.seen?runLabel[i]:glyph('lock','steel')}</button>`)}</div>`:'';
 const levels=s.known&&max>1&&!opts?`<span class="rank-view">${s.active?'Уровень':'База'} ${rank} / ${max}</span>`:'';

 const cuts=(card.description||'').length>94||String(footer).length>45?'long':'';
 return `<aside class="details ${cuts}" aria-label="Описание">${trim}
   <div class="detail-body">
   <div class="family"><i></i>${family}<i></i></div>
   <div class="relic">${img('relic/rays','rays')}${img('relic/light','rays')}${coin(t,'relic','selected')}</div>
   <h2 class="${caption.length>14?'lengthy':''}">${escapeText(caption)}</h2>
   <div class="status ${selectedHere?'live':''}">${selectedHere?glyph('check','mint'):isUnseen?glyph('lock','steel'):''}${flag}${levels}</div>
   ${opts||img('ornament/joiner','joiner')}
   <div class="reading"><h3>${accent(card.effect)}</h3><p>${accent(card.description)}</p></div>
   <div class="footnote ${card.warning?'warn':''}">${glyph('hour',card.warning?'warn':'gold')}<span>${accent(footer)}</span></div>
   </div></aside>`;
}

// Draw the nine regions on a single 2× canvas to avoid seams at fractional scales.
 const materials=new Map();
 function material(key){
   if(!materials.has(key)){
     const image=new Image();
     image.src=`PNG/${key}.png`;
     materials.set(key,image);
   }
   return materials.get(key);
 }
 function slices(scope){
   const work=[];
   for(const canvas of scope.querySelectorAll('canvas[data-slice]')){
     const source=material(canvas.dataset.slice),b=44;
     const w=canvas.width=2*canvas.parentElement.offsetWidth;
     const h=canvas.height=2*canvas.parentElement.offsetHeight;
     function draw(){
       const xx=[0,b,source.width-b,source.width],yy=[0,b,source.height-b,source.height];
       const u=[0,b,w-b,w],v=[0,b,h-b,h];
       const ctx=canvas.getContext('2d');
       for(let j=0;j<3;j++)for(let i=0;i<3;i++){
         ctx.drawImage(source,xx[i],yy[j],xx[i+1]-xx[i],yy[j+1]-yy[j],
           u[i],v[j],u[i+1]-u[i],v[j+1]-v[j]);
       }
     }
     if(source.complete&&source.naturalWidth)draw();
     else work.push(source.decode().then(draw));
   }
   return Promise.all(work);
 }
 let painted;

function render(){
   const scroll=$('game').querySelector('.scrollable')?.scrollTop||0;
   const nodes=list(),main=S.section==='paths';
   const map=main?landscape(nodes):collection(nodes);
   $('game').innerHTML=headerBar()+`<div class="left-pane">${chapterBar()}
     <div class="field">${['surface','inset','edge'].map(id=>img('field/'+id,'layer '+id)).join('')}</div>
     <div class="map">${map}</div>
     <nav class="branches" aria-label="Просмотр путей">${pathsOf(S.hero).map(branchButton).join('')}</nav>
   </div>`+details();
   const area=$('game').querySelector('.scrollable');
   if(area)area.scrollTop=scroll;
   painted=slices($('game'));
   scaleStage();
 }
 function section(id){
   S.section=id;
   S.id=id==='paths'?S.path:(list().find(t=>status(t).active)||list()[0]||heroes[S.hero]).id;
   S.rank=0;
 }
 function scaleStage(){
   $('game').style.transform=`scale(${$('stage').clientWidth/1600})`;
 }
 function input(b){
   const {branch:route,id,section:chapter,rank,action}=b.dataset;
   if(action==='back'){location.href='../index.html?style=2';return}
   if(rank!==undefined)S.rank=Number(rank);
   else if(route){
     S.path=route;
     section('paths');
   }else if(chapter)section(chapter);
   else if(id){
      S.id=id;S.rank=0;
      const t=byId[id];
      if(t.path&&t.path!=='None')S.path=t.path;
   }else return;
   render();
   const key=['section','branch','id','rank'].find(key=>b.dataset[key]);
   if(key)document.querySelector(`[data-${key}="${b.dataset[key]}"]`)?.focus({preventScroll:true});
 }
 $('game').addEventListener('click',e=>{const b=e.target.closest('button');if(b)input(b)});
 for(const name of ['hero','profile']){
   $(name).onchange=()=>{
     Game.reset(+$('hero').value,$('profile').value);
     render();
   };
 }
 new ResizeObserver(scaleStage).observe($('stage'));
 const query=new URLSearchParams(location.search);
 if(query.has('capture'))document.body.classList.add('capture');
 const ready=(async()=>{
   await Promise.all([document.fonts.load('900 32px Nunito','Древо'),document.fonts.load('400 42px Ponomar','Древо')]);
   render();
   await painted;
   await Promise.all([...document.images].map(img=>img.decode()));
   await new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)));
 })();
