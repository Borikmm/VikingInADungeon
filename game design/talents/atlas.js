'use strict';
const $=s=>document.querySelector(s);
const viewport=$('#viewport'), world=$('#world'), panel=$('#panel'), inside=$('#inside');
const mobile=matchMedia('(max-width: 860px)');
const phone=matchMedia('(max-width: 739px) and (orientation: portrait)');
const build=buildState(), roman=['I','II','III','IV','V','VI'];
const legacyRanks=new Map();
const legacyNumerals=[...roman,'VII','VIII','IX','X'];
const legacyRank=n=>legacyNumerals[n-1]||n;
let legacyPreview='1';
const position=new Map(), samples={Giant:0,Hunger:0};
let focus='Giant', preview=1, section='paths', showBuild=false, toastTimer;
const esc=text=>String(text).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const list=Object.keys(paths);
const width=1060, pageHeight=680, second=850;
let sharedHeight=pageHeight,legacyTop,legacyHeight;
const centerX=i=>190+i*340;
const groupMates=t=>allTalents.filter(x=>x.id!==t.id && t.group && x.group===t.group);
const title=id=>paths[id]?.name || byId[id]?.name || legacyPlans[id]?.name || 'Викинг';
const sectionOf=id=>legacyPlans[id]?'legacy':byId[id]?.path==='None'?'shared':'paths';
const coords=(x,y)=>'style="left:'+x+'px;top:'+y+'px"';
const tier=r=>classes.indexOf(r.rarity)+1;

function makeMap(){
  let lines='', nodes='', holes='';
  const line=(d,cls='')=>{lines+=`<path d="${d}" class="${cls}"/>`};
  const joint=(x,y)=>{lines+=`<path class="joint" d="M${x} ${y-6}l6 6-6 6-6-6Z"/>`};
  function node(id,x,y){
    const t=byId[id], plan=legacyPlans[id];
    position.set(id,{x,y});
    holes+='<circle cx="'+x+'" cy="'+y+'" r="41"/>';
    nodes+=`<button class="node ${plan?'None legacy':t.path}" data-id="${id}" ${coords(x,y)}>
      <span class="coin">${plan?legacyGlyph(id)+'<b class="infinity">∞</b>':glyph(t)}<em></em>${growth[id]?'<b class="to-growth" hidden></b>':''}</span>
      <span class="label">${esc(title(id))}</span></button>`;
  }
  function split(x,y){
    nodes+=`<span class="either" ${coords(x,y)}>ИЛИ</span>`;
  }
  nodes+=`<div class="root" style="top:51px"><span>${face('Viking')}</span></div>`;
  line('M530 52H216l-26 26v63M530 52H844l26 26v63M530 52v85');
  [190,530,870].forEach(x=>joint(x,x===530?101:86));
  list.forEach((pid,i)=>{
    const x=centerX(i), p=paths[pid];
    position.set(pid,{x,y:146});
    nodes+=`<button class="banner ${pid}" data-id="${pid}" ${coords(x,146)}>
      <span class="flag"><b>${p.name}</b></span>${face(pid)}<em></em></button>`;
    line('M'+x+' 165V602',pid);
    layouts[pid].forEach(([a,b],row)=>{
      const y=254+row*116;
      line('M'+(x-79)+' '+y+'h158',pid);
      if (byId[a].group) split(x,y);
      else joint(x,y);
      node(a,x-79,y);
      node(b,x+79,y);
    });
  });
  const narrow=phone.matches;
  const commonRows=narrow ? [...layouts.None.slice(0,2).flatMap(row=>[row.slice(0,2),row.slice(2)]),...layouts.None.slice(2)] : layouts.None;
  const sharedY=commonRows.map((row,i)=>second+134+116*i+(narrow?Math.max(0,i-4)*43:0));
  sharedHeight=sharedY.at(-1)-second+86;
  const heading=(y,text)=>{nodes+=`<div class="map-title" ${coords(530,y)}>${text}</div>`};
  heading(second+42,'Общие таланты');
  line('M530 '+(second+68)+'V'+sharedY.at(-1));
  commonRows.forEach((row,i)=>{
    const group=byId[row[0]].group;
    const y=sharedY[i], spacing=narrow?(row.length===2?184:151):i<2?218:246, x0=530-(row.length-1)*spacing/2;
    line('M'+x0+' '+y+'H'+(width-x0));
    if(row.length%2===0)joint(530,y);
    row.forEach((id,j)=>{
      const x=x0+j*spacing;
      node(id,x,y);
      if (group && j) split(x-spacing/2,y);
    });
    if(group) nodes+=`<span class="gate" ${narrow?coords(530,y-68):coords(106,y)}>${group===1?'9':'17'}-й этаж</span>`;
    if(row.includes('Thor')) nodes+=`<span class="gate" ${narrow?coords(530,y-68):coords(106,y)}>Храм</span>`;
  });
  legacyTop=second+sharedHeight+150;
  const plans=Object.keys(legacyPlans), columns=narrow?2:3;
  legacyHeight=narrow?584:474;
  heading(legacyTop+64,'Наследие Владыки');
  nodes+=`<span class="gate" ${coords(530,legacyTop+116)}>План · с награды за 101-й этаж</span>`;
  line('M530 '+(legacyTop+132)+'V'+(legacyTop+211+139*(Math.ceil(plans.length/columns)-1)));
  for(let i=0;i<plans.length;i+=columns){
    const row=plans.slice(i,i+columns),y=legacyTop+211+139*i/columns;
    const spacing=narrow?209:257,x0=530-(row.length-1)*spacing/2;
    line('M'+x0+' '+y+'H'+(width-x0));
    if(row.length%2===0)joint(530,y);
    row.forEach((id,j)=>node(id,x0+j*spacing,y));
  }
  world.innerHTML=`<svg class="lines" width="1060" height="${legacyTop+legacyHeight}" aria-hidden="true">
    <mask id="openings"><rect width="100%" height="100%" fill="white"/>${holes}</mask>
    <g mask="url(#openings)">${lines}</g></svg>${nodes}`;
  $('#jump').innerHTML=list.map(id=>`<button data-jump="${id}">${face(id)}${title(id)}</button>`).join('');
}
function drawMap(){
  world.querySelectorAll('[data-id]').forEach(btn=>{
    const id=btn.dataset.id,t=byId[id],plan=legacyPlans[id];
    const rank=plan?legacyRanks.get(id):build.ranks.get(id);
    const rankText=rank?(plan?legacyRank(rank):roman[rank-1]):'';
    const chosen=t||plan?!!rank:build.path===id;
    const blocker=plan?null:t?build.blocker(t):build.path!==id && build.path;
    btn.classList.toggle('picked',chosen);
    btn.classList.toggle('blocked',!!blocker);
    btn.classList.toggle('focus',id===focus&&!showBuild);
    btn.setAttribute('aria-pressed',chosen);
    const label=title(id)+(rank?', ранг '+rankText:'')+(blocker?', закрыто. Выбрано «'+title(blocker)+'»':'');
    btn.setAttribute('aria-label',label);
    if(plan){
      btn.dataset.tier=tier(plan);
      btn.title=label+' · '+plan.rarity+' · План, с награды за 101-й этаж';
      btn.setAttribute('aria-label',btn.title);
    }else if(t){
      const name=btn.querySelector('.label');
      if(name.textContent!==t.name)name.textContent=t.name;
      const current=t.ranks[(window.balance?.editing&&id===focus&&!showBuild?preview:rank||1)-1];
      btn.dataset.tier=tier(current);
      btn.title=label+' · '+current.rarity;
      btn.setAttribute('aria-label',btn.title);
    }else btn.title=label;
    const mark=blocker?icon('lock'):chosen?icon('check'):'';
    const badge=plan&&rankText.length>8?rankText.slice(0,6)+'…':rankText;
    btn.querySelector('em').innerHTML=mark+badge;
    if(growth[id]){
      const badge=btn.querySelector('.to-growth');
      const left=rank?forecast(id,rank,samples[id]).left:0;
      badge.hidden=!left;
      badge.textContent=left||'';
      if(left)btn.title+=' · До прибавки '+growth[id]+' осталось победить '+left;
    }
  });
  world.querySelectorAll('.lines path:not(.joint)').forEach(line=>{
    line.classList.toggle('dim',!!build.path && list.some(id=>line.classList.contains(id) && build.path!==id));
  });
  $('#total').textContent=build.ranks.size+(legacyRanks.size?' + '+legacyRanks.size+'∞':'');
  $('#build').setAttribute('aria-pressed',showBuild);
  $('#reset').disabled=!build.path && !build.ranks.size && !legacyRanks.size;
}

function category(label) {
  return `<div class="category"><span>${label}</span></div>`;
}
const button=(what,text,symbol,cls='primary')=>`<button data-act="${what}" class="${cls}">${icon(symbol)}${text}</button>`;
function panelHead(id){
  const t=byId[id], path=t?t.path:id;
  const label=t?(path==='None'?'Общий талант':title(path)):'Путь викинга';
  return `${category(label)}
    <div class="halo">${t?'<div class="coin">'+glyph(t)+'</div>':face(path)}</div>
    <h2>${esc(title(id))}</h2>`;
}
function growthLine(id){
  const {bonus,left}=forecast(id,preview,samples[id]);
  const noun=left%10===1 && left%100!==11?'враг':left%10>=2 && left%10<=4 && (left%100<12||left%100>14)?'врага':'врагов';
  return `<b>+${bonus} ${growth[id]}</b><span>${left?'Ещё '+left+' '+noun:'Предел'}</span>`;
}
function buildPanel(){
  const rows=[...build.ranks].map(([id,n])=>`<button class="choice" data-goto="${id}">${glyph(byId[id])}
    <span>${esc(title(id))}</span><b>${roman[n-1]}</b>${icon('next')}</button>`).join('');
  const planned=[...legacyRanks].map(([id,n])=>`<button class="choice" data-goto="${id}">${legacyGlyph(id)}
    <span>${title(id)}</span><b>${legacyRank(n)}</b>${icon('next')}</button>`).join('');
  return `${category('Моя сборка')}<div class="row-title">${face(build.path || 'Viking')}
    <h2>${build.path?title(build.path):'Викинг'}</h2></div>
    <div class="stats"><b>Талантов · ${build.ranks.size}</b><span>Рангов · ${[...build.ranks.values()].reduce((a,b)=>a+b,0)}</span></div>
    <div class="choices">${rows || (planned?'':'<p>Нажми на талант на карте, чтобы добавить его в сборку.</p>')}
    ${planned?'<h3>∞ Наследие Владыки</h3><small>План · вне расчёта симулятора</small>'+planned:''}</div>
    ${build.path?button('leave','Освободить путь','undo','secondary'):''}
    ${build.path?'<small>Снимет таланты пути. Общие останутся.</small>':''}
    ${button('back','К описанию','next','secondary')}`;
}
function pathPanel(id){
  const p=paths[id],chosen=build.path===id;
  return panelHead(id)+`<h3>${p.effect}</h3><p>${p.description}</p>
   ${p.warning?'<p class="warning">'+p.warning+'</p>':''}
   ${id==='Thrower'?'<p>«Раскол» можно взять только до выбора этого пути. Полученный ранг сохраняется.</p>':''}
   <div class="spacer"></div>
   ${build.path?'<small>Освобождая путь, ты снимаешь его таланты. Общие остаются.</small>':''}
   ${build.path?button('leave',chosen?'Освободить путь':'Снять путь «'+title(build.path)+'»','undo','secondary'):
      button('choose','Выбрать путь','check')}`;
}
function description(t,r){
  return `<h3>${esc(r.effect)}</h3><p>${esc(r.description)}</p>
    ${r.duration.startsWith('Уровень')?'':'<div class="duration">'+icon('clock')+esc(r.duration)+'</div>'}
    ${t.path==='None'?'<small>'+esc(t.requirement)+'</small>':''}`;
}
function detail(t){
  const id=t.id, selected=build.ranks.get(id), blocked=build.blocker(t);
  const r=t.ranks[preview-1], locked=!!blocked;
  let info='', action='';
  if (growth[id]){
    info=`<div class="sample">
      <label for="kills">Убийств после выбора <output id="number">${samples[id]}</output></label>
      <input id="kills" type="range" min="0" max="${growthLimit(id,preview-1,samples[id])}" value="${samples[id]}">
      <div id="result">${growthLine(id)}</div>
    </div>`;
  }
  const mates=groupMates(t);
  if(locked){
    const why=selected?'Ранний «Раскол» остаётся. Повышать ранг с Метателем нельзя.':
      id==='Split'?'«Раскол» доступен только до выбора Метателя.':'Выбрано «'+title(blocked)+'». Освободи '+(paths[blocked]?'путь':'талант')+', чтобы сменить выбор.';
    info+=`<p class="warning">${icon('lock')}${esc(why)}</p>`;
    action=selected?button('remove','Снять талант','minus','secondary'):
      `<button class="secondary" data-goto="${blocked}">К выбору «${esc(title(blocked))}» ${icon('next')}</button>`;
  } else {
    if(mates.length)info+=`<p class="warning">${icon('lock')}Исключает ${mates.map(m=>'«'+esc(m.name)+'»').join(' и ')}</p>`;
    action=selected?button('remove','Снять талант','minus','secondary'):button('take','Выбрать талант','plus');
  }
  const ranks=t.ranks.map((rr,i)=>`<button data-rank="${i+1}" data-tier="${tier(rr)}" title="${rr.rarity}" aria-pressed="${preview===i+1}" ${locked&&selected&&!window.balance?.editing?'disabled':''}>${roman[i]}</button>`).join('');
  return panelHead(id)+`<div class="rarity" data-tier="${tier(r)}"><i></i>${r.rarity} <span>Вес ${r.weight}</span></div>
    <div class="rank-line"><span>Ранг</span><div>${ranks}</div></div>
    ${window.balance?.settings(t,preview-1)||''}
    <div class="description">${description(t,r)}</div>
    ${info}<div class="spacer"></div>${action}`;
}
function legacyDetail(id){
  const plan=legacyPlans[id];
  return `${category('План · общий талант')}
    <div class="halo"><div class="coin">${legacyGlyph(id)}</div></div>
    <h2>${plan.name}</h2>
    <div class="rarity" data-tier="${tier(plan)}"><i></i>${plan.rarity} <span>∞ Без предела</span></div>
    <div class="rank-line"><label for="legacyRank">Ранг</label><div>
      <button data-step="-1" aria-label="Уменьшить ранг" ${legacyPreview==='1'?'disabled':''}>${icon('minus')}</button>
      <input id="legacyRank" type="text" inputmode="numeric" pattern="[1-9][0-9]*" value="${legacyPreview}">
      <button data-step="1" aria-label="Повысить ранг">${icon('plus')}</button>
    </div></div>
    <div class="description"><h3>${plan.effect}</h3>
      <p aria-live="polite">${legacyDescription(id,legacyPreview)}</p>
      <div class="duration">${icon('clock')}${plan.duration}</div>
      <small>С награды за 101-й этаж. Каждые пять этажей с 105-го предлагается один из пяти талантов наследия. Можно взять все пять на любом пути.</small>
    </div>
    <small>Макет GD-17. Выбор действует только на карте, без записи в Excel и расчёта в симуляторе.</small>
    <div class="spacer"></div>
    ${legacyRanks.has(id)?button('dropPlan','Снять талант','minus','secondary'):button('takePlan','Выбрать талант','plus')}`;
}
function setLegacyRank(value){
  legacyPreview=value;
  if(legacyRanks.has(focus))legacyRanks.set(focus,value);
  inside.querySelector('.description p').textContent=legacyDescription(focus,value);
  inside.querySelector('[data-step="-1"]').disabled=value==='1';
  drawMap();
}
function render(open=true){
  drawMap();
  const plan=!showBuild&&legacyPlans[focus];
  inside.className=showBuild?'build':plan?'legacy':byId[focus]?.path || focus;
  inside.dataset.tier=plan?tier(plan):showBuild||!byId[focus]?'':tier(byId[focus].ranks[preview-1]);
  inside.innerHTML=showBuild?buildPanel():plan?legacyDetail(focus):byId[focus]?detail(byId[focus]):pathPanel(focus);
  window.balance?.mark();
  if(open)panel.classList.add('open');
  panel.scrollTop=0;
  window.onAtlasChange?.();
}
function inspect(id,open=true){
  showBuild=false;
  focus=id;
  preview=build.ranks.get(id)||1;
  legacyPreview=legacyRanks.get(id)||'1';
  render(open);
}
function pick(id){
  const t=byId[id];
  if(legacyPlans[id]){
    if(!legacyRanks.has(id))legacyRanks.set(id,focus===id?legacyPreview:'1');
    else if(id===focus && !showBuild && (!mobile.matches || panel.classList.contains('open')))legacyRanks.delete(id);
    inspect(id);
    return;
  }
  if(window.balance?.editing){
    inspect(id);
    return;
  }
  if(t && !build.blocker(t)) {
    if (!build.ranks.has(id)) build.set(id,focus===id?preview:1);
    else if(id===focus && !showBuild && (!mobile.matches || panel.classList.contains('open'))) build.set(id,0);
  } else if(paths[id])build.choose(id);
  inspect(id);
}
function toast(text){
  const n=$('#notice');
  n.textContent=text;
  n.classList.add('shown');
  clearTimeout(toastTimer);
  toastTimer=setTimeout(()=>n.classList.remove('shown'),2100);
}

inside.addEventListener('input',e=>{
  if(e.target.id==='legacyRank'){
    const raw=e.target.value;
    if(/^[1-9][0-9]*$/.test(raw))setLegacyRank(raw);
    return;
  }
  if(e.target.id!=='kills')return;
  samples[focus]=Number(e.target.value);
  $('#number').value=samples[focus];
  $('#result').innerHTML=growthLine(focus);
  drawMap();
  window.onAtlasChange?.();
});
inside.addEventListener('focusout',e=>{
  if(e.target.id==='legacyRank')e.target.value=legacyPreview;
});
inside.addEventListener('click',e=>{
  const btn=e.target.closest('button');
  if(!btn || btn.closest('.settings'))return;
  const {act,rank,goto,step}=btn.dataset;
  if(step){
    const value=String(BigInt(legacyPreview)+BigInt(step));
    $('#legacyRank').value=value;
    setLegacyRank(value);
    return;
  }
  if(goto){inspect(goto);panTo(goto);return}
  if(rank){
    preview=Number(rank);
    if(build.ranks.has(focus)&&!build.blocker(byId[focus]))build.set(focus,preview);
    const scroll=panel.scrollTop;
    render();
    panel.scrollTop=scroll;
    if(e.detail===0)inside.querySelector('[data-rank="'+rank+'"]').focus({preventScroll:true});
    return;
  }
  if(act==='choose')build.choose(focus);
  if(act==='leave'){build.leave();toast('Путь свободен. Общие таланты сохранены')}
  if(act==='take')build.set(focus,preview);
  if(act==='remove'){build.set(focus,0);preview=1}
  if(act==='takePlan')legacyRanks.set(focus,legacyPreview);
  if(act==='dropPlan'){legacyRanks.delete(focus);legacyPreview='1'}
  if(act==='back')showBuild=false;
  render();
});
$('#build').onclick=()=>{
  showBuild=!(showBuild&&panel.classList.contains('open'));
  render();
};
$('#close').onclick=()=>panel.classList.remove('open');
$('#reset').onclick=()=>{
  build.reset();
  legacyRanks.clear();
  legacyPreview='1';
  Object.assign(samples,{Giant:0,Hunger:0});
  window.resetExtras?.();
  preview=1;
  render(false);
  toast('Сборка сброшена');
};

let x=0,y=0,z=1,normal=1;
const clamp=(v,a,b)=>Math.max(a,Math.min(v,b));
function camera(){
  const w=viewport.clientWidth,h=viewport.clientHeight;
  x=clamp(x,Math.min(w-width*z-44,w/2-width*z/2),Math.max(44,w/2-width*z/2));
  y=clamp(y,Math.min(h-(legacyTop+legacyHeight)*z-36,h/2-(legacyTop+legacyHeight/2)*z),Math.max(36,h/2-pageHeight*z/2));
  world.style.transform='translate('+x+'px,'+y+'px) scale('+z+')';
  $('#scale').textContent=Math.round(100*z/normal)+'%';
  const midpoint=(h/2-y)/z;
  section=midpoint>(legacyTop+second+sharedHeight)/2?'legacy':midpoint>(second+pageHeight)/2?'shared':'paths';
  $('#branches').setAttribute('aria-pressed',!$('#lab').hidden?false:section==='paths');
  $('#common').setAttribute('aria-pressed',$('#lab').hidden&&section!=='paths');
  $('#jump').hidden=section!=='paths';
  $('#endlessJump').hidden=section==='paths';
  $('#endlessJump b').textContent=section==='legacy'?'↑':'∞';
  $('#endlessJump span').textContent=section==='legacy'?'К общим':'После 100-го';
  $('.key').hidden=section==='legacy';
}
function zoom(next,px=viewport.clientWidth/2,py=viewport.clientHeight/2){
  const k=clamp(next,.22,2.4)/z;
  x=px-(px-x)*k; y=py-(py-y)*k; z*=k;
  camera();
}
function resetCamera(part=section,fit=false,branch=0){
  const w=viewport.clientWidth,h=viewport.clientHeight;
  const start=part==='paths'?0:part==='legacy'?legacyTop:second;
  const compact=mobile.matches&&w<740;
  const narrow=phone.matches && start>0;
  const contentH=part==='legacy'?legacyHeight:start?sharedHeight:pageHeight;
  const contentW=narrow?458:part==='legacy'?760:width;
  normal=narrow?w/458:Math.min(w/(compact&&part!=='legacy'?356:contentW),h/contentH,1.52);
  z=fit?Math.min(w/contentW,h/contentH,1.52):normal;
  const cx=compact&&!fit?(start===0?centerX(branch):530):530;
  x=w/2-z*cx; y=Math.max(0,(h-z*contentH)/2)-z*start;
  camera();
}
function panTo(id){
  const pos=position.get(id);
  const k=sectionOf(id);
  if(!mobile.matches){resetCamera(k);return}
  resetCamera(k,false,Math.max(0,list.indexOf(byId[id]?.path || id)));
  x=viewport.clientWidth/2-z*pos.x;
  y=viewport.clientHeight*.16-z*pos.y;
  camera();
}
function changePage(part,branch){
  panel.classList.remove('open');
  if(!showBuild && sectionOf(focus)!==part)inspect(part==='shared'?'Intercept':part==='legacy'?'HuntSeal':build.path||'Giant',false);
  resetCamera(part,false,branch);
}
mobile.addEventListener('change',()=>panel.classList.remove('open'));
phone.addEventListener('change',()=>{
  makeMap();drawMap();resetCamera(section,false,Math.max(0,list.indexOf(build.path)));
});
$('#branches').onclick=()=>changePage('paths',Math.max(0,list.indexOf(build.path)));
$('#common').onclick=()=>changePage('shared');
$('#endlessJump').onclick=()=>changePage(section==='legacy'?'shared':'legacy');
$('#jump').onclick=e=>{
  const id=e.target.closest('button')?.dataset.jump;
  if(id)changePage('paths',list.indexOf(id));
};
$('#fit').onclick=()=>resetCamera(section,true);
$('#scale').onclick=()=>resetCamera();
$('#out').onclick=()=>zoom(z/1.2);
$('#in').onclick=()=>zoom(z*1.2);
viewport.addEventListener('wheel',e=>{
  e.preventDefault();
  const r=viewport.getBoundingClientRect();
  const delta=e.deltaMode?e.deltaY*22:e.deltaY;
  zoom(z*Math.exp(-clamp(delta,-200,200)*.0015),e.clientX-r.left,e.clientY-r.top);
},{passive:false});

const pointers=new Map();
let moved=false,origin,initialButton;
function center(){
  const [a,b]=[...pointers.values()];
  return b?{x:(a.x+b.x)/2,y:(a.y+b.y)/2,d:Math.hypot(a.x-b.x,a.y-b.y)}:a;
}
viewport.addEventListener('pointerdown',e=>{
  if(e.button!==0)return;
  if(!pointers.size){
    initialButton=e.target.closest('[data-id]');
    origin={x:e.clientX,y:e.clientY};
    moved=false;
  } else moved=true;
  pointers.set(e.pointerId,{x:e.clientX,y:e.clientY});
  viewport.setPointerCapture(e.pointerId);
});
viewport.addEventListener('pointermove',e=>{
  if(!pointers.has(e.pointerId))return;
  if(!moved && Math.hypot(e.clientX-origin.x,e.clientY-origin.y)<6)return;
  moved=true;
  viewport.classList.add('dragging');
  const before=center();
  pointers.set(e.pointerId,{x:e.clientX,y:e.clientY});
  const after=center();
  x+=after.x-before.x; y+=after.y-before.y;
  if(before.d && after.d){
    const r=viewport.getBoundingClientRect();
    zoom(z*after.d/before.d,after.x-r.left,after.y-r.top);
  } else camera();
});
function endPointer(e){
  if(!pointers.delete(e.pointerId))return;
  if(!pointers.size){
    viewport.classList.remove('dragging');
    if(e.type==='pointerup' && !moved && initialButton &&
      document.elementFromPoint(e.clientX,e.clientY)?.closest('[data-id]')===initialButton)pick(initialButton.dataset.id);
  }
}
for(const type of ['pointerup','pointercancel','lostpointercapture'])viewport.addEventListener(type,endPointer);
world.addEventListener('click',e=>{
  const b=e.target.closest('button');
  if(e.detail===0&&b)pick(b.dataset.id);
});
world.addEventListener('focusin',e=>{
  const id=e.target.dataset.id;
  if(!id||!e.target.matches(':focus-visible'))return;
  const a=e.target.getBoundingClientRect(), b=viewport.getBoundingClientRect();
  if(a.top<b.top||a.bottom>b.bottom||a.left<b.left||a.right>b.right)panTo(id);
});
viewport.onscroll=()=>{viewport.scrollTop=0;viewport.scrollLeft=0};
document.addEventListener('keydown',e=>{
  if(!$('#lab').hidden)return;
  if(e.key==='Escape'){
    if(mobile.matches)panel.classList.remove('open');
    else if(showBuild)inspect(focus);
  }
  if(e.target.matches('input,select,textarea')||e.ctrlKey||e.altKey||e.metaKey)return;
  const shifts={ArrowUp:[0,54],ArrowDown:[0,-54],ArrowLeft:[54,0],ArrowRight:[-54,0]};
  if(shifts[e.key]){
    e.preventDefault();
    x+=shifts[e.key][0];y+=shifts[e.key][1];camera();
  }
  if(e.key==='='||e.key==='+')zoom(z*1.2);
  if(e.key==='-')zoom(z/1.2);
  if(e.key==='0')resetCamera();
});
$('#land').innerHTML=landscape();
document.querySelectorAll('[data-icon]').forEach(n=>n.insertAdjacentHTML('afterbegin',icon(n.dataset.icon)));
makeMap();
render(false);
if(location.hash==='#legacy')changePage('legacy');
new ResizeObserver(()=>resetCamera(section,false,Math.max(0,list.indexOf(build.path)))).observe(viewport);
resetCamera();
