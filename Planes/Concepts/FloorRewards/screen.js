'use strict';
const $=s=>document.getElementById(s);
const query=new URLSearchParams(location.search);
const capture=query.has('capture');
const state={style:Math.max(0,Math.min(4,(Number(query.get('style'))||1)-1)),deal:0,rolled:false,healed:false,inspect:false,focus:0,choice:null};
// The labels study reuses the banners and changes only the two tags.
const study=window.bannerStudy;
const tabs=study?.tabs||versions;
if(study)state.style=2;
const tabIndex=()=>study?study.index:state.style;
const scenario=()=>(study?.samples||deals)[state.deal];
const chosen=()=>state.choice!==null;
const hand=()=> (state.rolled?scenario().next:scenario().items).map(study?.getCard||getCard);
const escapeText=v=>String(v||'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
const accent=v=>escapeText(v).replace(/([+−]?\d+(?:[–-]\d+)?(?:-й)?(?:\s+ед\.)?)/g,'<b>$1</b>').replace(/\n/g,' ');
const classFor=t=>`tone-${hue(t)} owner-${t.trait}${t.path?' path':''}${t.level>=4?' brilliant':''}`;
const pic=(src,cls)=>`<img alt="" class="${cls}" src="${src}" draggable="false">`;
function rarityTag(t){
 return t.level?`<span class="quality">${stars(t.level)}<span>${rankNames[t.level]}</span></span>`:`<span class="quality">${plateMark(state.style)}</span>`;
}
function origin(t){
 return `<span class="origin">${t.badge?pic(t.badge,'seal'):''}<span>${t.owner}</span>${t.kind?`<i></i><span>${t.kind}</span>`:''}</span>`;
}
function emblem(t,kind){
 return `<span class="crest">${insignia(kind,t)}${pic(t.icon,'art')}</span>`;
}
function notes(t){
 const end=t.warning||t.footer;
 const rank=t.rank?`<span class="rank">${sigil('rank')}Ур. ${t.rank[0]}/${t.rank[1]}</span>`:'';
 return `<span class="notes ${t.warning?'warn':''}">${rank}${end?`<span class="duration">${sigil(t.warning?'warn':'clock')}${escapeText(end)}</span>`:''}</span>`;
}
function summary(t){
 return `<span class="effect">${accent(t.effect)}</span><span class="description">${accent(t.description)}</span>`;
}
function take(kind,i){
 const done=state.choice===i;
 return `<span class="cta${done?' claimed':''}">${ctaPlate(kind)}<span>${done?sigil('check')+'Выбрано':'Выбрать'}</span></span>`;
}
function cardButton(t,i,cls,body){
 return `<button class="reward ${cls} ${classFor(t)}${state.choice===i?' picked':''}" data-pick="${i}" ${chosen()?'disabled':''} aria-label="${t.name}. ${t.effect}. ${escapeText(t.description)} ${escapeText(t.warning||t.footer)}. Выбрать">${body}</button>`;
}
function tall(t,i){
 const m=state.style;
 return cardButton(t,i,'tall',frame(m,t)+`<span class="illustration">${heroArt(t,m,i)}${emblem(t,m)}</span>
    ${rarityTag(t)}${origin(t)}<span class="name">${escapeText(t.name)}</span>
    ${summary(t)}${notes(t)}${take(m,i)}`);
}
function compact(t,i){
 const m=state.style;
 const fill=['dark','page','dusk-'+hue(t)][m];
 return cardButton(t,i,'compact',slab(487,317,fill,ref('glint-'+hue(t)),22,false)+`
    <span class="rail">${emblem(t,m)}${rarityTag(t)}</span>${origin(t)}
    <span class="name">${escapeText(t.name)}</span>${summary(t)}${notes(t)}${take(m,i)}`);
}
function row(t,i){
 return cardButton(t,i,'entry',`
   <span class="ledger-icon">${emblem(t,3)}</span>
   <span class="identity">${rarityTag(t)}<span class="name">${escapeText(t.name)}</span>${origin(t)}</span>
   <span class="ledger-detail">${summary(t)}</span>
   <span class="actions">${notes(t)}${take(3,i)}</span>`);
}
function starChoice(t,i){
 const current=i===state.focus;
 return `<button class="choice ${classFor(t)}" data-focus="${i}" aria-pressed="${current}" ${chosen()?'disabled':''}>
    ${slab(640,146,current?'sapphire':'night',current?ref('frost'):ref('glint-'+hue(t)),21,false)}
    ${emblem(t,4)}<span class="choice-text">
      ${rarityTag(t)}<span class="name">${escapeText(t.name)}</span><span class="effect">${accent(t.effect)}</span>
    </span>${current?sigil('arrow'):''}</button>`;
}
function starDetail(t,i){
 return `<section class="feature ${classFor(t)}" aria-live="polite">
   ${slab(786,644,'sapphire',ref('frost'),32)}
   <div class="illustration">${heroArt(t,4,i)}${emblem(t,4)}</div>
   ${rarityTag(t)}${origin(t)}<span class="name">${escapeText(t.name)}</span>
   ${summary(t)}${notes(t)}
   <button class="affirm" data-pick="${i}" ${chosen()?'disabled':''}>${take(4,i)}</button>
 </section>`;
}
function offers(cards){
 const n=cards.length;
 if(state.style===4)return `<div class="northern"><div class="roster">${cards.map(starChoice).join('')}</div>${starDetail(cards[state.focus],state.focus)}</div>`;
 if(state.style===3)return `<div class="book">${scrollwork(1500,n>4?696:663)}<div class="sheet">${cards.map(row).join('')}</div></div>`;
 return `<div class="deck">${cards.map(n>4?compact:tall).join('')}</div>`;
}
function action(id,text,glyph,alt=false){
 const mat=state.style===1?'pine':state.style===4?'sapphire':'dark';
 return `<button class="action ${id}" data-act="${id}">${slab(310,86,alt?'teal':mat,state.style===4?ref('frost'):gold,19,false)}${sigil(glyph)}<span>${text}</span></button>`;
}
function gameScreen(){
 const d=scenario(),cards=hand(),n=cards.length,m=state.style;
 const floor=`Этаж ${d.floor} пройден`;
 const message=d.path||floor+(d.rest?' · '+d.rest:'');
 const reroll=!!d.next&&!state.rolled;
 const heal=d.heal&&!state.healed;
 const field=`<div class="scene" style="background-image:url(Reference/${d.field}.png)">
    <div class="floor">Этаж <b>${d.floor}</b></div></div>`;
 const returnButton=action('back','К наградам','eye',true);
 if(state.inspect)return field+returnButton;
 const crown=state.style===1?branchCrown():'';
 const extra=chosen()?`<button data-act="reset" class="undo">${sigil('return')} Вернуть раздачу</button>`:heal?action('heal','+1 сердце за рекламу','video'):'';
 return `${field}<div class="shade"></div>${crown}<div class="banner ${d.path||d.rest?'long':''}">${heading(m)}
   <h2>${d.path?'Выбери свой путь':'Выбери одну награду'}</h2><p>${d.path?'':sigil('check')}${message}</p></div>
   ${!chosen()&&reroll?action('roll','Перебросить','roll'):''}
   ${action('inspect','Осмотр','eye')}
   <div class="offers count${n} ${n>4?'many':''}${heal?' heal-visible':''}">${offers(cards)}</div>${extra}`;
}

const renderMode=()=>!$('grid').hidden?'grid':!$('old').hidden?'old':'stage';
function fit(){
 if(!$('stage').hidden)$('game').style.transform=`scale(${$('stage').clientWidth/1600})`;
}
function fitLabels(scope=$('game')){
 for(const el of scope.querySelectorAll('.name,.effect,.description,.notes,.quality,.origin')){
   el.style.fontSize='';
   let n=parseFloat(getComputedStyle(el).fontSize);
   const multiline=el.matches('.effect,.description');
   while(n>15&&((multiline&&el.scrollHeight>el.clientHeight+Math.ceil(n*.14))||el.scrollWidth>el.clientWidth+1)){
     n-=.5;el.style.fontSize=n+'px';
   }
 }
}
function six(){return state.deal===4}
function reference(){return 'Reference/'+(six()?'Six':'Original')+'.png'}
function picture(id,i){return `Scenes/0${i+1}-${id}${six()?'-six':''}.png`}
function draw(){
 const [id,title,tip]=versions[state.style];
 $('game').className=id+(state.inspect?' inspection':'')+(chosen()?' complete':'');
 $('game').innerHTML=defs()+gameScreen();
 $('deal').value=String(state.deal);
 $('large').href=picture(id,state.style);
 $('large').textContent=(six()?'Шесть карт':'Три таланта')+' · 1920 × 1080';
 $('hint').textContent=state.inspect?'Осмотр игрового кадра. «К наградам» вернёт те же карты.':chosen()?`В примере выбрано «${hand()[state.choice].name}». Прогресс игры не меняется.`:state.healed?'Пример после бонуса. Реклама не запускалась, раздача сохранена.':tip;
 if(study)study.decorate(hand());
 fit();fitLabels();
}
function show(mode){
 for(const id of ['stage','grid','old'])$(id).hidden=mode!==id;
 for(const el of $('styles').children)el.setAttribute('aria-pressed',String(mode==='stage'&&Number(el.dataset.style)===tabIndex()));
 if(!study)$('gallery').textContent=mode==='grid'?'К картам':'Все пять';
 if(!study)$('before').textContent=mode==='old'?'К картам':'В игре сейчас';
 $('reset').parentElement.hidden=mode!=='stage';
 if(mode==='stage'){draw();return}
 if(mode==='grid')gallery();
 $('old').querySelector('img').src=reference();
 $('hint').textContent=mode==='old'?'Игровой кадр YG-24. Этаж 10. '+(six()?'Шесть наград с Роджером.':'Карты Стража и общих талантов.'):'Сравнение на 10-м этаже. '+(six()?'Шесть наград с Роджером.':'Три таланта.')+' Выбери кадр, чтобы вернуться к своему примеру.';
}
function reset(){
 Object.assign(state,{focus:0,rolled:false,healed:false,choice:null,inspect:false});show('stage');
}
function selectStyle(i){
 if(study)study.index=i;
 else state.style=i;
 state.inspect=false;show('stage');
}
function focusCard(index,keyboard=false){
 if(chosen()||state.inspect)return;
 state.focus=index;
 if(state.style===4){
    const cards=hand(),deck=document.querySelector('.roster');
    deck.innerHTML=cards.map(starChoice).join('');
    document.querySelector('.feature').outerHTML=starDetail(cards[index],index);
    fitLabels();
 }
 if(keyboard)document.querySelector(`[data-${state.style===4?'focus':'pick'}="${index}"]`)?.focus({preventScroll:true});
}
function execute(b){
 const {act,style,focus,pick}=b.dataset;
 if(b.disabled)return;
 if(style!==undefined){selectStyle(+style);return}
 if(focus!==undefined){focusCard(+focus,true);return}
 if(pick!==undefined&&!chosen()&&!state.inspect){
   state.choice=state.focus=Number(pick);draw();return;
 }
 switch(act){
   case 'back':case 'inspect':state.inspect=act==='inspect';break;
   case 'roll':if(!scenario().next||state.rolled||chosen())return;state.rolled=true;state.focus=0;break;
   case 'heal':if(!scenario().heal||state.healed||chosen())return;state.healed=true;break;
   case 'reset':reset();return;
   case 'original':show('old');return;
   default:return;
 }
 draw();
}
document.addEventListener('click',e=>{const b=e.target.closest('button');if(b)execute(b)});
document.addEventListener('keydown',e=>{
 if(e.ctrlKey||e.altKey||e.metaKey||e.target.matches('select,input'))return;
 if(/^[1-5]$/.test(e.key)&&+e.key<=tabs.length){selectStyle(+e.key-1);return}
 if(e.key==='0'){$('before').click();return}
 if(e.key==='Escape'){
   if(state.inspect||renderMode()!=='stage'){state.inspect=false;show('stage')}
   else if(chosen())reset();
   return;
 }
 if(renderMode()!=='stage'||state.inspect||chosen())return;
 const k=e.key;
 if(['ArrowRight','ArrowLeft','ArrowUp','ArrowDown'].includes(k)){
   const el=e.target.closest('.reward,.choice'),idx=Number(el?.dataset.focus??el?.dataset.pick??state.focus);
   let step=k==='ArrowRight'||k==='ArrowDown'?1:-1;
   if(hand().length>4&&state.style<3&&['ArrowUp','ArrowDown'].includes(k))step*=3;
   e.preventDefault();focusCard((idx+step+hand().length)%hand().length,true);
 }
 if(k==='Enter'&&state.style===4&&e.target.matches('.choice')){e.preventDefault();document.querySelector('.affirm').click()}
});
$('deal').innerHTML=(study?.samples||deals).map((d,i)=>`<option value="${i}">${d.title}</option>`).join('');
$('deal').onchange=()=>{state.deal=Number($('deal').value);reset()};
if(!study)$('gallery').onclick=()=>show(renderMode()==='grid'?'stage':'grid');
$('before').onclick=study?study.toggleOriginal:()=>show(renderMode()==='old'?'stage':'old');
$('reset').onclick=reset;
$('styles').innerHTML=tabs.map(([,title],i)=>`<button data-style="${i}" aria-pressed="false"><span>${i+1}</span>${title}</button>`).join('');
function gallery(){
  $('grid').innerHTML=versions.map(([id,title],i)=>`<button data-style="${i}"><strong>${i+1} · ${title}</strong><img loading="lazy" src="${picture(id,i)}" alt=""></button>`).join('')+
   '<button data-act="original"><strong>Сейчас в игре</strong><img loading="lazy" src="'+reference()+'"  alt=""></button>';
}
if(capture)document.body.className='capture';
new ResizeObserver(fit).observe($('stage'));
async function settled(){
 await document.fonts.ready;
 await Promise.all([...$('game').querySelectorAll('img')].map(img=>img.decode()));
 await new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)));
}
const ready=(async()=>{
 await Promise.all([document.fonts.load('900 32px Nunito','Этаж'),document.fonts.load('400 42px Ponomar','Этаж'),...['Guardian','Field','Archer','Wounded'].map(v=>{let img=new Image();img.src='Reference/'+v+'.png';return img.decode()})]);
 if(query.has('deal'))state.deal=Math.min((study?.samples||deals).length-1,Math.max(0,+query.get('deal')||0));
 show(!study&&query.has('compare')?'grid':'stage');await settled();
})();
