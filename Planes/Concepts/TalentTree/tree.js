'use strict';
const {styles,byId,branch,heroes,pathsOf,skills,primary,baseRank,state:S,status,stat,active,list,shownName,icon,pathKey}=Game;
const atlases={};
const sources={portrait:'TraineesPortraits',symbols:'Symbols',talent:'Talents',objects:'Objects',companions:'Companions'};
function paintIcons(container){
  for(const canvas of container.querySelectorAll('canvas[data-art]')){
   const [key,id,cols,rows]=canvas.dataset.art.split(' ');
   const img=atlases[sources[key]],w=img.naturalWidth/cols,h=img.naturalHeight/rows;
   const box=canvas.parentElement;
   const side=Math.max(32,Math.round(box.offsetWidth*1.35));
   canvas.width=canvas.height=side;
   const c=canvas.getContext('2d');
   c.imageSmoothingEnabled=true;c.imageSmoothingQuality='high';
   c.drawImage(img,id%cols*w,Math.floor(id/cols)*h,w,h,0,0,side,side);
  }
}

const $=id=>document.getElementById(id);
const theme=()=>styles[S.style][0];
const chapters={paths:'Таланты пути',shared:'Общие',boosts:'Усиления',active:'В вылазке'};
const runLabel=['I','II','III','IV'];
const escapeText=value=>String(value??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
const accent=v=>escapeText(v).replace(/([+−]?\d+(?:–\d+)?(?:-й)?)/g,'<b>$1</b>');
const claim=()=>`<span class="claim">${glyph('check')}</span>`;
function chapterBar(){
 return `<nav class="sections" aria-label="Разделы древа">${Object.entries(chapters).map(([k,label])=>`<button data-section="${k}" aria-pressed="${S.section===k}">${glyph(k)}${label}${k==='active'?`<em>${active().length}</em>`:''}</button>`).join('')}</nav>`;
}
function headerBar(){
 const [n,max]=stat();
 return `<header class="gamebar"><button class="back" data-action="back">${glyph('back')}Назад</button>
 <div class="game-title">${decoration()}<h1>Древо умений</h1>${decoration()}</div>
 <button class="discovered" data-id="${heroes[S.hero].id}" aria-label="Герой и открытия"><img src="../BattleHud/Forge/Blanks/Tree.png" alt=""><div><span>Открыто <strong>${n}</strong> / ${max}</span><div class="meter"><i style="width:${n/max*100}%"></i></div></div></button></header>`;
}
function rankLine(t){
 const s=status(t);if(!s.known||t.branch||t.root)return '';
 if(t.upgrade)return s.count?`<span class="amount">×${s.count}</span>`:'';
 const max=t.ranks.length;
 if(max===1)return '';
 return `<span class="pips" aria-label="Ранг ${s.count} из ${max}">${run(max,i=>`<i class="${i<s.count?'full':''}"></i>`)}</span>`;
}
function node(t,x,y,size=''){
 const s=status(t),label=shownName(t),chosen=S.id===t.id;
 return `<button class="node ${size} ${s.active?'on':s.known?'memory':'locked'}" data-id="${t.id}" aria-pressed="${chosen}"
   style="left:${x}px;top:${y}px" aria-label="${escapeText(label)}${s.active?', в этой вылазке':''}">
   <span class="coin"><span class="disk">${icon(t)}</span>${s.active?claim():''}</span>
   <span class="node-info"><span>${s.known?escapeText(label):'Закрыто'}</span>${rankLine(t)}</span>
 </button>`;
}
function branchButton(t,extra=''){
 const s=status(t),chosen=S.path===t.id,actual=chosen&&S.section==='paths';
 return `<button class="branch ${s.known?pathKey(t):'sealed'} ${extra}" data-branch="${t.id}" aria-pressed="${actual}">
  <span class="portrait-frame">${icon(t)}</span><span class="branch-name">${s.known?escapeText(t.name):'Закрыто'}</span>
  ${s.active?claim():''}</button>`;
}
function pathsBar(){
 return `<nav class="branches" aria-label="Просмотр путей">${pathsOf(S.hero).map(p=>branchButton(p)).join('')}</nav>`;
}
function focusMedal(x,y){
 const t=branch[S.path],s=status(t);
 return `<button class="focus-medal ${s.known?pathKey(t):'sealed'}" style="left:${x}px;top:${y}px" data-id="${t.id}" aria-pressed="${t.id===S.id}" aria-label="${shownName(t)}"><span>${icon(t)}</span><b>${s.known?t.name:'Закрыто'}</b></button>`;
}
function rails(area,nodes,points){
 const main=area==='forge';
 let bg='';
 const circuit=(d,on)=>{
   const tint=on?'#63ffce':main?'#c7934b':'#9e6125';
   return P(d,'none',main?'#050d1b':'#6d381a55',main?12:7)+P(d,'none',tint,main?5.5:3)+P(d,'none',on?'#e1fff5':'#ffd78a',1.25);
 };
 if(main){
   const spine=nodes.length===6?1030/3:515;
   const lane=pathsOf(S.hero).length;
   const startX=1030*(pathsOf(S.hero).findIndex(p=>p.id===S.path)+.5)/lane;
   const rows=[...new Set(points.map(a=>a[1]))];
   const lit=nodes.some(t=>status(t).active);
   bg+=circuit(`M${startX} 14V27H${spine}V${rows.at(-1)-95}`,lit);
   for(const y of rows){
     const pts=points.filter(p=>p[1]===y),at=y-95;
     for(const [x]of pts)bg+=circuit(`M${spine} ${at}H${x}V${y}`,false);
     for(const [x]of pts)if(status(nodes[points.findIndex(p=>p[0]===x&&p[1]===y)]).active)bg+=circuit(`M${spine} ${at}H${x}V${y}`,true);
     bg+=diamond(spine,at,11,gold,edge,2)+diamond(spine,at,5,ref('jade'));
   }
   bg+=diamond(spine,27,9,gold,edge,2)+diamond(startX,15,7,gold,edge,1.7);
 }
 return bg;
}
function landscapeLayout(nodes){
 const n=nodes.length,mid=n===2,ash=theme()==='ash';
 if(ash){
  const pos=mid?[[221,249],[809,249]]:n===6?[[176,169],[372,86],[658,86],[854,169],[228,383],[802,383]]:
   [[109,141],[327,84],[703,84],[921,141],[121,344],[337,408],[693,408],[909,344]];
  let wire=worldtree();
  pos.forEach(([x,y],i)=>{
    const on=status(nodes[i]).active;
    const d=`M515 266C${515+(x-515)*.38} ${y<240?174:366} ${x} ${y<240?y+89:y-84} ${x} ${y}`;
    wire+=P(d,'none','#100f0a',12)+P(d,'none','#925525',8)+P(d,'none',on?'#84f5b5':'#f0b857',3);
  });
  return svg(1030,550,wire,'branch-art')+focusMedal(515,250)+nodes.map((t,i)=>node(t,...pos[i],'orb')).join('');
 }
 const cx=425,cy=302;
 const pos=mid?[[168,288],[682,288]]:n===6?[[187,146],[425,70],[663,146],[173,422],[425,532],[677,422]]:
 [[131,152],[324,71],[526,71],[719,152],[750,368],[566,515],[284,515],[100,368]];
 let b=compass(cx,cy,254,.35)+compass(cx,cy,115,.72);
 pos.forEach(([x,y],i)=>{
   const on=status(nodes[i]).active,tx=cx+(x-cx)*.6,ty=cy+(y-cy)*.6;
   const d=`M${cx} ${cy}L${tx} ${ty}L${x} ${y}`;
   b+=P(d,'none','#0f1737',7)+P(d,'none',on?'#74fff7':'#9bb2f4',2.8);
   b+=shine(tx,ty,7,on?'#94ffff':'#e5e3ff');
 });
 return svg(850,653,b,'branch-art')+focusMedal(cx,cy-10)+nodes.map((t,i)=>node(t,...pos[i],'crystal')).join('');
}
function bookLayout(nodes){
 const n=nodes.length,rows=Math.ceil(n/2),step=Math.min(131,510/rows);
 let b=compass(94,267,90,.18);
 const pos=nodes.map((_,i)=>[i<rows?394:775,267+(i%rows-(rows-1)/2)*step]);
 for(let j=0;j<2;j++){
   const x=j===0?201:582;
   const ys=pos.slice(j*rows,(j+1)*rows).map(a=>a[1]);
   const d=j===0?`M91 267H${x}`:`M91 267V${ys[0]-63}H${x}V${ys.at(-1)}`;
   b+=P(d,'none','#986322',3)+P(`M${x} ${ys[0]}V${ys.at(-1)}`,'none','#986322',3);
   ys.forEach(y=>{b+=P(`M${x} ${y}h45`,'none','#965b25',3)+diamond(x,y,6,'#a24a19','#713615',1.1)});
 }
 return svg(974,535,b,'branch-art')+focusMedal(94,254)+nodes.map((t,i)=>node(t,...pos[i],'entry')).join('');
}
function forgeLayout(nodes){
 const cols=Math.min(4,Math.ceil(nodes.length/(nodes.length>4?2:1)));
 const points=nodes.map((_,i)=>[(i%cols+.5)*1030/cols,nodes.length<=4?246:i<cols?149:397]);
 return svg(1030,550,rails('forge',nodes,points),'branch-art')+nodes.map((t,i)=>node(t,...points[i],'socket')).join('');
}
function tapestries(){
 const branches=pathsOf(S.hero);
 return `<div class="tapestries">${branches.map(t=>{
   const known=status(t).known,clr=known?pathKey(t):'plate';
   const items=skills(t.id),cols=2,w=branches.length===2?497:332;
   const step=items.length>6?124:items.length>2?158:177;
   const y0=items.length>6?185:items.length>2?218:332;
   const pos=items.map((_,i)=>[w*(i%cols+.5)/cols,y0+Math.floor(i/cols)*step]);
   const rail=pos.map(([x,y],i)=>P(`M${w/2} 94V${y}H${x}`,'none',status(items[i]).active?'#a1f7ce':'#ffce87',2.8)).join('');
   return `<div class="fabric ${S.path===t.id?'read':''}" style="width:${w}px">${ribbon(w,678,clr)}
     ${svg(w,678,rail,'branch-art')}${branchButton(t,'standard')}
     ${items.map((v,i)=>node(v,...pos[i],'medal')).join('')}</div>`;
 }).join('')}</div>`;
}
function collection(nodes){
 if(!nodes.length)return `<div class="empty">${glyph('active')}<b>Пока нет талантов</b><span>Выбирай карты после боя.</span><button data-section="paths">К путям</button></div>`;
 const cols=nodes.length>6?4:nodes.length>4?3:nodes.length;
 const rows=Math.ceil(nodes.length/cols);
 const w=theme()==='book'?953:theme()==='stars'?842:1016;
 const h=theme()==='stars'?596:theme()==='book'?479:497;
 const step=Math.min(215,h/rows);
 const positions=nodes.map((_,i)=>{
   const k=Math.floor(i/cols),size=Math.min(cols,nodes.length-k*cols);
   return [w/2+((i%cols)-(size-1)/2)*w/cols,h/2+(k-(rows-1)/2)*step-(rows>2?21:15)];
 });
 return `<div class="collection" style="width:${w}px;height:${h}px">${nodes.map((t,i)=>node(t,...positions[i],nodes.length>8?'small':'socket')).join('')}</div>`;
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
 const mode=theme();
 let trim='';
 if(mode==='forge')trim=panel(478,742,'night');
 if(mode==='ash')trim=panel(478,742,'teal');
 if(mode==='stars')trim=panel(478,742,'ice','steel');
 if(mode==='banners')trim=panel(478,742,'bark');
 const opts=baseRank(t)&&s.known?`<div class="ranks">${run(max,i=>`<button data-rank="${i+1}" ${i>=s.seen?'disabled':''} aria-label="Ранг ${i+1}" aria-pressed="${rank===i+1}">${i<s.seen?runLabel[i]:glyph('lock')}</button>`)}</div>`:'';
 const levels=s.known&&max>1&&!opts?`<span class="rank-view">${s.active?'Уровень':'База'} ${rank} / ${max}</span>`:'';
 const burst=run(24,i=>rot(i*15,P(`M-3 -67L0 -${i%2?109:125}L3 -67Z`,i%2?'#fabe4a57':'#fff79a70')));
 const cuts=(card.description||'').length>94||String(footer).length>45?'long':'';
 return `<aside class="details ${cuts}" aria-label="Описание">${trim}
   <div class="detail-body">
   <div class="family"><i></i>${family}<i></i></div>
   <div class="relic">${svg(260,260,G(130,130,burst)+C(130,130,115,ref('glow'))+(mode==='stars'?compass(130,130,112,.7):''),'rays')}
      <span class="coin"><span class="disk">${icon(t)}</span></span></div>
   <h2 class="${caption.length>14?'lengthy':''}">${escapeText(caption)}</h2>
   <div class="status ${selectedHere?'live':''}">${selectedHere?glyph('check'):isUnseen?glyph('lock'):''}${flag}${levels}</div>
   ${opts||joiner()}
   <div class="reading"><h3>${accent(card.effect)}</h3><p>${accent(card.description)}</p></div>
   <div class="footnote ${card.warning?'warn':''}">${glyph('hour')}<span>${accent(footer)}</span></div>
   </div></aside>`;
}
function draw(){
 const m=theme(),nodes=list(),std=S.section==='paths';
 let background=m==='stars'?starscape():m==='book'?paperBackground():'';
 const border=m==='forge'?panel(1030,550,'night','gold',true,26):'';
 const multi=m==='banners'&&std;
 const design=multi?tapestries():`<div class="map">${border}${!std?collection(nodes):m==='book'?bookLayout(nodes):m==='ash'||m==='stars'?landscapeLayout(nodes):forgeLayout(nodes)}</div>${pathsBar()}`;
 return `${defs()}${background}${headerBar()}<div class="left-pane">${design}${chapterBar()}</div>${details()}`;
}
function render(){
 const game=$('game');
 game.className='game '+theme();
 game.innerHTML=draw();
 const selected=styles[S.style];
 $('full').href=`Scenes/0${S.style+1}-${selected[0]}.png`;
 $('profile').value=S.profile;
 $('hero').value=String(S.hero);
 $('subtitle').textContent=selected[2];
 for(const tab of document.querySelectorAll('[data-style]'))tab.setAttribute('aria-pressed',String(+tab.dataset.style===S.style));
 $('previous').hidden=true;
 $('stage').hidden=false;
 $('grid').hidden=true;
 $('compare').textContent='Все пять';
 $('controls').hidden=false;
 // Measure the icon boxes only after the stage is visible again.
 paintIcons(game);
 scaleStage();
}
function selectStyle(i){
 S.style=i;
 render();
}
function section(id){
 S.section=id;
 S.id=id==='paths'?S.path:(list().find(t=>status(t).active)||list()[0]||heroes[S.hero]).id;
 S.rank=0;
}
function input(button){
 const {id,branch:route,section:chapter,rank,action,style}=button.dataset;
 if(action==='back'){comparison();return}
 if(style!==undefined){selectStyle(+style);return}
 if(action==='original'){showOriginal();return}
 if(rank!==undefined)S.rank=Number(rank);
 else if(route){
    S.path=route;section('paths');
 }else if(chapter){
    section(chapter);
 }else if(id){
    S.id=id;S.rank=0;
    const t=byId[id];
    if(t.path&&t.path!=='None')S.path=t.path;
 }else return;
 render();
 const match=button.dataset;
 const key=['section','branch','id','rank'].find(key=>match[key]);
 if(key&&button.matches('button'))document.querySelector(`[data-${key}="${match[key]}"]`)?.focus({preventScroll:true});
}
function scaleStage(){
 const box=$('stage');if(!box.hidden)$('game').style.transform=`scale(${box.clientWidth/1600})`;
}
function comparison(){
 $('stage').hidden=true;$('grid').hidden=false;$('previous').hidden=true;
 $('compare').textContent='К дереву';$('controls').hidden=true;
 for(const el of document.querySelectorAll('[data-style]'))el.setAttribute('aria-pressed','false');
 $('subtitle').textContent='Один талант в пяти разных деревьях. Выбери макет, чтобы открыть его.';
}
function showOriginal(){
 $('stage').hidden=true;$('grid').hidden=true;$('previous').hidden=false;
 $('compare').textContent='Все пять';$('controls').hidden=true;
 $('subtitle').textContent='Игровой кадр из проверки YG-23. У тестового героя иной прогресс.';
 for(const el of document.querySelectorAll('[data-style]'))el.setAttribute('aria-pressed','false');
}
const query=new URLSearchParams(location.search);
const capture=query.has('capture');
if(capture)document.body.classList.add('capture');
$('switcher').innerHTML=styles.map((t,i)=>`<button data-style="${i}"><b>${i+1}</b>${t[1]}</button>`).join('');
if(!capture)$('grid').innerHTML=styles.map((t,i)=>`<button data-style="${i}"><img loading="lazy" src="Scenes/0${i+1}-${t[0]}.png" alt=""><span>${i+1} · ${t[1]}</span></button>`).join('')+'<button data-action="original"><img src="Before.png" alt=""><span>Исходный экран</span></button>';
document.addEventListener('click',e=>{const b=e.target.closest('button');if(b)input(b)});
$('compare').onclick=()=>$('grid').hidden?comparison():render();
for(const selector of ['hero','profile']){
 $(selector).onchange=()=>{
   Game.reset(Number($('hero').value),$('profile').value);
   render();
 };
}
document.addEventListener('keydown',e=>{
 if(e.ctrlKey||e.altKey||e.metaKey||e.target.matches('select,input'))return;
 if(/^[1-5]$/.test(e.key))selectStyle(+e.key-1);
 if(e.key==='0')showOriginal();
 if(e.key==='Escape')$('stage').hidden?render():comparison();
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){
   const next=(S.style+(e.key==='ArrowRight'?1:4))%5;
   selectStyle(next);e.preventDefault();
 }
});
new ResizeObserver(scaleStage).observe($('stage'));
const ready=(async()=>{
  const assets=['Dungeon','Tavern','Talents','TraineesPortraits','Objects','Symbols','Companions'].map(id=>'../../../Assets/Resources/Saga/'+id+'.png');
  assets.push('../BattleHud/Forge/Blanks/Tree.png');
  await Promise.all([...assets.map(src=>{let i=new Image();i.src=src;atlases[src.split('/').pop().split('.')[0]]=i;return i.decode()}),document.fonts.load('900 32px Nunito','Древо'),document.fonts.load('400 42px Ponomar','Древо')]);
  const index=Number(query.get('style'))-1;
  selectStyle(styles[index]?index:0);
  if(query.has('compare'))comparison();
  await document.fonts.ready;
  await new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)));
})();
