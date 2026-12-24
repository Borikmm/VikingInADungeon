'use strict';

// Independent design study. No game state, persistence or network calls.
const $ = selector => document.querySelector(selector);
const artRoot = '../../Assets/Resources/Saga/';
const atlas = {
  guardianFace: ['Paths',1536,1024,532,526,465,470],
  berserkFace: ['Paths',1536,1024,26,526,460,470],
  throwerFace: ['Paths',1536,1024,1046,526,460,470],
  berserk: ['Paths',1536,1024,58,8,420,490],
  thrower: ['Paths',1536,1024,1028,24,469,477],
  guardian: ['Paths',1536,1024,503,12,483,489],
  viking: ['Cast',1536,1024,15,28,472,448],
  archer: ['Cast',1536,1024,543,20,403,450],
  skeleton: ['Cast',1536,1024,1095,36,394,434],
  bowman: ['Cast',1536,1024,17,539,450,439],
  mage: ['Cast',1536,1024,573,537,364,442],
  brute: ['Brute',1254,1254,0,0,1254,1254],
  tank: ['Tank',1254,1254,0,0,1254,1254],
  heart: ['HubGoods',1024,1024,0,256,256,256],
  red: ['HubGoods',1024,1024,0,512,256,256],
  blue: ['HubGoods',1024,1024,256,512,256,256],
  armor: ['HubGoods',1024,1024,512,256,256,256],
  redAxe: ['HubGoods',1024,1024,256,768,256,256],
  blueAxe: ['HubGoods',1024,1024,0,768,256,256],
  bag: ['HubGoods',1024,1024,768,256,256,256],
  gem: ['HubGoods',1024,1024,512,512,256,256],
  axe: ['Symbols',1024,512,256,0,256,256],
  fly: ['Symbols',1024,512,512,0,256,256],
  boot: ['Symbols',1024,512,0,0,256,256],
  hourglass: ['Symbols',1024,512,768,0,256,256],
  shield: ['Symbols',1024,512,256,256,256,256],
  sword: ['Symbols',1024,512,0,256,256,256],
  bow: ['Symbols',1024,512,768,256,256,256],
  knife: ['Symbols',1024,512,512,256,256,256]
};

function art(name) {
  if (relics[name]) return `<svg class="art" viewBox="0 0 100 100" aria-hidden="true">${relics[name]}</svg>`;
  const [file,w,h,x,y,width,height] = atlas[name];
  return `<svg class="art" viewBox="${x} ${y} ${width} ${height}" aria-hidden="true">
    <image href="${artRoot}${file}.png" width="${w}" height="${h}"/>
  </svg>`;
}

const groups = [
  ['Общие умения',common], ['Таланты путей',paths], ['На поле боя',field]
];
const pages = groups.flatMap(([label,entries],kind)=>entries.map(page=>({...page,label,kind})));
const humans = ['viking','guardian','berserk','thrower','archer'];
const foeNames = {skeleton:'Скелет',tank:'Скелет-танк',mage:'Маг',brute:'Громила',bowman:'Лучник-скелет'};
const pad = n => String(n).padStart(2,'0');
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
let current = -1;
let pair = 0;
let active = [true,true];
let step = 0;
let frames = [];
let lastAction = -Infinity;

$('nav').innerHTML = groups.map(([name,items])=>`<section><h2>${name}</h2>${items.map(item=>
  `<a href="#${item.id}" aria-label="${item.short||item.title}" title="${item.title}">${art(item.icon)}<span>${item.short||item.title}</span></a>`).join('')}</section>`).join('');
const links = [...document.querySelectorAll('nav a')];
const selected = () => pages[current].pairs?.[pair] || pages[current];

function openPage(index,replace=false) {
  if(index<0 || index>=pages.length || current===index) return;
  const old = current;
  current=index;
  const page=pages[index];
  if (replace) history.replaceState(null,'','#'+page.id);
  if (old>=0) links[old].removeAttribute('aria-current');
  const link=links[index];
  link.setAttribute('aria-current','page');
  const nav=$('nav');
  const y=link.getBoundingClientRect().top-nav.getBoundingClientRect().top;
  if (y<28 || y+link.offsetHeight>nav.clientHeight-12) {
    nav.scrollBy({top:y-nav.clientHeight/2+link.offsetHeight/2,behavior:reduced.matches?'instant':'smooth'});
  }
  $('#count').innerHTML=`<b>${pad(index+1)}</b> / ${pad(pages.length)}`;
  $('#prev').disabled=!index;
  $('#next').disabled=index===pages.length-1;
  $('#group').textContent=page.label;
  document.title=page.title+' · Совет кланов';
  pair=0;
  const isField=page.kind===2;
  const path=page.kind===1;
  $('#paper').innerHTML=`
    <h1 id="heading">${page.title}</h1>
    <p class="lead">${page.lead}</p>
    <div id="spread">
      <div class="choices">
        ${path?`<div class="pair" role="group" aria-label="Связки талантов">${page.pairs.map((entry,i)=>
          `<button data-pair="${i}" aria-pressed="${!i}">${entry.name}</button>`).join('')}</div>`:''}
        <div class="label">${isField?'Выбери действие':path?'Два новых таланта':'Умения для всех путей'}<i></i>
          ${isField?'':`<button class="quiet" id="all"></button>`}</div>
        <div id="cards" role="group" aria-label="${isField?'Варианты':'Эффекты'}"></div>
        <div class="footnote">
          ${path?`Каждый новый талант срабатывает раз за этаж.<br>Уже в игре <b>${page.base}</b>`:isField?'Выбери карту, затем разыграй ход.':'Каждое умение срабатывает раз за этаж.'}</div>
      </div>
      <section class="arena" aria-label="Пример боя">
        <div class="round"><span id="progress"></span><span id="stat"></span></div>
        <div class="canvas"><div id="board"></div></div>
        <div class="outcome">
          <p aria-live="polite" id="event"></p>
          <div class="controls">
            <button type="button" class="go" id="advance"></button>
            <button type="button" id="again" aria-label="Сначала" title="Сначала"><svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linejoin="round" stroke-linecap="round"><path d="M4 10a8.3 8.3 0 1 1 .8 6M4 4v6h6"/></svg></button>
          </div>
        </div>
      </section>
    </div>
    <footer><span class="diamond"></span><strong>Зачем это нужно</strong><p id="why"></p></footer>`;
  $('#advance').onclick=advance;
  $('#again').onclick=restart;
  if(!isField) $('#all').onclick=()=>{active=Array(2).fill(!active.every(Boolean));sync();};
  for (const button of document.querySelectorAll('[data-pair]')) button.onclick=()=>{
    if (pair===+button.dataset.pair) return;
    pair=+button.dataset.pair;
    setup();
  };
  setup();
  if (old>=0 && !reduced.matches) {
    const paper=$('#paper');
    paper.getAnimations().forEach(anim=>anim.cancel());
    paper.animate([{opacity:.15,transform:`translateY(${index>old?24:-24}px)`},{opacity:1,transform:'translateY(0)'}],
      {duration:310,easing:'cubic-bezier(.15,.7,.2,1)'});
  }
  if (old>=0) window.scrollTo({top:0,behavior:'instant'});
}

function setup() {
  const page=pages[current], plan=selected();
  for (const b of document.querySelectorAll('[data-pair]')) b.setAttribute('aria-pressed',+b.dataset.pair===pair);
  active=[true,page.kind!==2];
  $('#cards').innerHTML=plan.cards.map(([icon,name,line],i)=>`
    <button class="card" data-index="${i}">
      <span class="medal">${art(icon)}</span>
      <span class="copy"><strong>${name}</strong><span>${line}</span></span>
      <span class="toggle" aria-hidden="true"></span>
    </button>`).join('');
  for(const button of document.querySelectorAll('[data-index]')) button.onclick=()=>{
    const i=+button.dataset.index;
    if(page.kind===2) active=[i===0,i===1];
    else active[i]=!active[i];
    sync();
  };
  $('#why').textContent=plan.why;
  sync();
}
function sync() {
  for(const button of document.querySelectorAll('[data-index]')) button.setAttribute('aria-pressed',active[+button.dataset.index]);
  if ($('#all')) $('#all').textContent=active.every(Boolean)?'Отключить оба':'Включить оба';
  frames=selected().run(...active);
  restart();
}
function restart(){
  step=0;
  lastAction=-Infinity;
  paint();
}
function advance(){
  if(performance.now()-lastAction<280) return;
  lastAction=performance.now();
  if(step>=frames.length-1){ restart(); return; }
  step++;
  paint(frames[step-1]);
}

const center = (x,y) => [10+(x+(y ? .5 : 0))*16.7,51+y*25.8];
const position = (x,y) => {
  const [left,top]=center(x,y);
  return `left:${left}%;top:${top}%`;
};
const at = (pos,x,y) => pos && pos[0]===x && pos[1]===y;
function tiles(frame) {
  let html='';
  for(let y=-1;y<=1;y++) for(let x=0;x<5;x++) {
    const classes=['hex'];
    if(frame.danger?.some(cell=>at(cell,x,y))) classes.push('danger');
    if(at(frame.ice,x,y)) classes.push('frozen');
    if(frame.units.some(([,type,u,v])=>humans.includes(type)&&u===x&&v===y)) classes.push('ally');
    if(at(frame.focus,x,y)) classes.push('target');
    html+=`<div class="${classes.join(' ')}" style="${position(x,y)}"></div>`;
  }
  return html;
}

function piece(unit,ghost=false) {
  const [key,name,x,y,hp,power]=unit;
  const hero=humans.includes(name);
  const title=foeNames[name] || (hero ?'Герой':'');
  const label=hp==null?'':`<strong><i>♥</i>${hp}${power!=null?`<span>${typeof power==='number'?art('sword'):''}${power}</span>`:''}</strong>`;
  return `<div class="piece ${y===-1?'back':''} ${title?'actor':''} ${hero?'player':''} ${ghost?'ghost':''}" data-unit="${key}" style="${position(x,y)};z-index:${5-y}" title="${title}">${art(name)}${label}</div>`;
}

// Animate only the changed pieces. Both moves in a corridor share a timeline.
function animate(frame,previous) {
  const board=$('#board');
  const unitNode=id=>board.querySelector(`[data-unit="${id}"]`);
  const now=new Map(frame.units.map(u=>[u[0],u]));
  const before=new Map(previous.units.map(u=>[u[0],u]));
  const ease={duration:390,easing:'cubic-bezier(.2,.62,.23,1)',fill:'both'};
  const delta=(start,end,fraction=1)=>{
    const [x,y]=center(...start),[u,v]=center(...end);
    return `translate(${(x-u)*fraction*board.clientWidth/100}px,${(y-v)*fraction*board.clientHeight/100}px)`;
  };
  const still=(key,old)=>now.has(key)&&at(now.get(key).slice(2),old[2],old[3]);
  const roll=before.has('barrel')&&!now.has('barrel')&&before.get('far');
  const hang=before.has('chain')&&!now.has('chain');
  const hero=before.get('me');
  const flying=hero[1]==='thrower' && previous.focus[0]!==hero[2];
  const recalling=hero[1]==='thrower'&&!flying;
  const axeCell=recalling ? frames[0].focus : null;
  const shot=hero[1]==='archer' && previous.focus[0]!==hero[2] && still('me',hero);
  if (flying || recalling || shot) {
    const start=recalling?axeCell:hero.slice(2);
    const end=recalling?hero.slice(2):previous.focus;
    const missile=document.createElement('div');
    missile.className='missile';
    missile.style.cssText=position(...start);
    missile.innerHTML=art(shot?'arrow':'axe');
    board.append(missile);
    missile.animate([{transform:'none'},{transform:delta(end,start)+(shot?'':' rotate(510deg)'),offset:.92},
      {transform:delta(end,start),opacity:0}],{...ease,easing:'linear',duration:285});
  }
  if(previous.ice){
    const frost=document.createElement('div');
    frost.className='missile';
    frost.style.cssText=position(...previous.ice);
    frost.innerHTML=art('ice');
    board.append(frost);
    frost.animate([{opacity:0},{opacity:1,transform:'scale(1.7)'},{opacity:0,transform:'scale(2.5)'}],{...ease,delay:140,duration:540});
  }
  if(hang) {
    board.insertAdjacentHTML('beforeend',piece(['fall','chandelier',2,0]));
    unitNode('fall').animate([{transform:'translateY(-120%)'},{transform:'translateY(0)',opacity:1,offset:.55},
      {transform:'scale(1.3)',opacity:0}],{...ease,duration:670});
  }
  for(const [key,old] of before) {
    const next=now.get(key);
    const el=unitNode(key);
    const [,artName,x,y,hp]=old;
    const target=next?next.slice(2):[x,y];
    const moved=next&&!still(key,old);
    const life=hp!=null?(next?.[4]??0)-hp:0;
    if(moved) el.animate([{transform:delta([x,y],target)},{transform:'translate(0,0)'}],ease);
    if(roll&&key==='barrel') el.animate([{transform:'none'},{transform:delta(roll.slice(2),[x,y])+' rotate(430deg)',opacity:0}],ease);
    else if(!next) el.animate([{transform:'scale(1)'},{transform:'scale(1.08)',offset:.3},{transform:'scale(.3) rotate(25deg)',opacity:0}],
      {...ease,delay:roll||hang||flying||shot?275:110});
    else if(life<0) el.querySelector('.art').animate([{filter:'brightness(2)'},{transform:'translateX(7%)'},{transform:'translateX(-4%)'},{transform:'none'}],{...ease,fill:'none',delay:140});
    else if(!moved&&humans.includes(artName)&&previous.focus&&!at(previous.focus,x,y)) {
      el.animate([{transform:'none'},{transform:delta(previous.focus,[x,y],.17)},{transform:'none'}],{...ease,fill:'none'});
    }
    if(life) {
      const fx=document.createElement('span');
      fx.className='float '+(life>0?'plus':'');
      fx.textContent=(life>0?'+':'−')+Math.abs(life);
      fx.style.cssText=position(...target)+';animation-delay:'+(moved||roll||hang||shot||flying?320:130)+'ms';
      board.append(fx);
    }
  }
}

function paint(previous) {
  const frame=frames[step], end=!frame.action;
  const combo=end && active.every(Boolean) && pages[current].kind!==2;
  $('#progress').innerHTML=`<span class="dots">${frames.slice(1).map((_,i)=>`<i class="${i<=step?'lit':''}"></i>`).join('')}</span>${combo?'Связка!':end?'Итог':'Ход '+(step+1)}`;
  $('#stat').textContent=frame.stat||'';
  $('#event').textContent=frame.line;
  $('#again').disabled=step===0;
  $('#advance').textContent=end?'Повторить':frame.action;
  $('.arena').classList.toggle('finished',end);
  $('#cards').classList.toggle('combo',combo);
  const live=previous&&!reduced.matches;
  const lost=live?previous.units.filter(u=>!frame.units.some(v=>v[0]===u[0])):[];
  $('#board').innerHTML=tiles(frame)+frame.units.map(u=>piece(u)).join('')+lost.map(u=>piece(u,true)).join('')+
    (frame.focus?`<button class="hitbox" style="${position(...frame.focus)}" aria-label="${frame.action} на поле"><span></span></button>`:'');
  if(frame.focus) $('.hitbox').onclick=advance;
  if(live) animate(frame,previous);
}

function byHash() {
  openPage(Math.max(0,pages.findIndex(page=>page.id===location.hash.slice(1))));
}
function go(by) { openPage(current+by,true); }
$('#prev').onclick=()=>go(-1);
$('#next').onclick=()=>go(1);
window.addEventListener('hashchange',byHash);
window.addEventListener('keydown',e=>{
  if(e.ctrlKey||e.altKey||e.metaKey||e.shiftKey) return;
  const n={ArrowDown:1,ArrowUp:-1,PageDown:1,PageUp:-1,Home:-current,End:pages.length-1-current}[e.key];
  if(n!==undefined){
    e.preventDefault();
    go(n);
    if(e.target.closest('nav')) links[current].focus({preventScroll:true});
  }
});

// Keep normal scrolling for long copy on small screens. In the rail, a physical
// wheel detent advances once. Trackpad inertia must not skip several proposals.
let accumulated=0,lastWheel=-Infinity,lastFlip=-Infinity,previousDelta=0;
window.addEventListener('wheel',e=>{
  if(e.ctrlKey||e.metaKey||e.shiftKey||!e.deltaY||Math.abs(e.deltaX)>Math.abs(e.deltaY)) return;
  if(!e.target.closest('aside')&&document.documentElement.scrollHeight>innerHeight+2) return;
  e.preventDefault();
  const t=performance.now(),delta=e.deltaY*(e.deltaMode===1?32:e.deltaMode===2?innerHeight:1);
  const gap=t-lastWheel,turn=delta*previousDelta<0;
  const tail=gap<100&&Math.abs(delta)<60&&Math.abs(delta)<=Math.abs(previousDelta);
  if(gap>170||turn) accumulated=0;
  lastWheel=t;
  previousDelta=delta;
  if(!turn && (t-lastFlip<235 || (tail && t-lastFlip<560))) return;
  accumulated+=delta;
  if(Math.abs(accumulated)<30) return;
  go(Math.sign(accumulated));
  accumulated=0;
  lastFlip=t;
},{passive:false});
byHash();
