'use strict';
window.bannerStudy=(()=>{
  const tabs=[
    ['top','Тип сверху','Тип награды закреплён на перекладине. Принадлежность видна под значком.'],
    ['tail','Тип у кнопки','Сверху виден путь или категория. Тип вынесен на нижний край знамени.'],
    ['pair','Две метки рядом','Слева тип награды, справа путь или категория. Обе метки над названием.']
  ];
  const samples=[
    {title:'Страж · здоровье',floor:12,field:'Guardian',items:[['riposte',2],'speed','dash','heart']},
    {title:'Берсерк · урон',floor:11,field:'Wounded',items:['fury','Split','ward','edge']},
    {title:'Метатель · урон',floor:14,field:'Field',items:['Pin','Wall','strike','edge']},
    {title:'Снайпер · здоровье',floor:12,field:'Archer',items:['quiver','Stock','dash','heart']},
    {title:'Следопыт · здоровье',floor:13,field:'Archer',items:['movingShot','Intercept','ward','heart']},
    {title:'Три таланта · как раньше',floor:10,field:'Guardian',items:[['riposte',2],'Gather','speed']},
    {title:'Шесть карт · с Роджером',floor:18,field:'Guardian',items:['Thorns','Split','strike','heart','edge','roger'],next:['Chime','Gather','ward','speed','dash','roger']},
    deals[3],deals[1],deals[7]
  ];
  const kits={
    talent:['Талант','#9fefff','#14689a','#123054'],
    once:['Разовая','#ffdf77','#b84d19','#6a250e'],
    boost:['Усиление','#a3ffb3','#147754','#084338']
  };
  const names={Berserker:'Путь Берсерка',Guardian:'Путь Стража',Thrower:'Путь Метателя',Sniper:'Путь Снайпера',Scout:'Путь Следопыта'};
  const talentPaths=new Map(Object.values(skills).flatMap(t=>t.ranks.map(rank=>[rank.id,t.path])));
  const oneShot=new Set(['strike','dash','ward','heal','heal4']);
  const palette={
    blue:['#4c9efa','#163b87'],green:['#34ae5b','#11512e'],red:['#df5840','#851727'],
    violet:['#ad63da','#521c86'],jade:['#2cb8a4','#045458'],common:['#a66c2e','#5b381d'],orange:['#d06619','#7f3010']
  };
  const iconFor={Здоровье:'heart',Урон:'axes',Защита:'shield',Ловкость:'wing',Помощник:'helper'};
  const readout=card=>{
    const type=talentPaths.has(card.id)?'talent':oneShot.has(card.id)?'once':'boost';
    const owner=names[talentPaths.get(card.id)]||card.owner;
    return {type,owner};
  };
  function typeIcon(type){
    const glow=kits[type][1];
    let art='';
    if(type==='talent'){
      const page=P('M21 13Q13 8 4 9V32Q14 31 21 37Z','#b7edff','#081736',2.4)+
        P('M21 15Q13 8 6 10V27Q15 27 21 33Z','#fff2bc','#382018',1.7)+
        P('M9 16L16 18M9 20L16 22','none','#ac7030',1.7);
      art=mirror(42,page)+G(21,8,shine(0,0,7,'#ffec75'));
    }else if(type==='once'){
      art=P('M23 2L5 25L17 24L12 40L38 15L25 16L32 2Z',gold,edge,2.4)+
         P('M24 5L12 21L21 19L25 11L29 5Z','#ffffce');
    }else{
      art=run(2,i=>G(0,i*13,P('M4 13L21 2L38 13V24L21 13L4 24Z',i?'#62f4ac':glow,'#051c20',2.5)+P('M6 14L21 5L36 14','none','#eeffbb',2)));
    }
    return svg(42,42,art,'token');
  }
  function scopeIcon(card){
    if(card.badge)return pic(card.badge,'emblem');
    const which=iconFor[card.owner];
    if(which==='helper')return pic(card.icon,'emblem helper');
    const icons={
      heart:P('M21 38C15 32 1 24 2 13Q5 -1 21 9Q37 -1 40 13C41 24 29 32 21 38Z','#ff5231','#3d0c0a',2.8)+P('M7 16Q7 9 15 10','none','#ffe5bb',3.6),
      axes:G(21,22,rot(42,axe())+rot(-42,axe()),.285),
      shield:P('M21 2L39 10L35 26L21 40L7 26L3 10Z',gold,edge,2)+P('M21 8L33 13L30 24L21 33L12 24L9 13Z','#59c4ff','#1a3055',2),
      wing:P('M39 4Q26 10 5 10L10 19L18 19L12 23L17 29L24 26L19 32L24 37Q37 27 39 4Z','#d4fff8','#092431',2.4)+P('M14 16L31 12L19 23L30 18L24 28','none','#49bcba',2)
    };
    return svg(42,42,icons[which]||diamond(21,21,16,gold),'token category');
  }
  function plaque(scope,variant){
    const tall=variant!=='pair';
    const width=scope?232:188,h=44;
    const c=scope?11:15;
    const shape=bevel(width,h,c,2);
    const inner=bevel(width,h,c-2,5);
    const envelope=P(shape,gold,edge,3.8)+P(inner,'var(--base)',edge,1.8)+
      P(inner,'var(--gloss)')+P(`M${c+5} 7H${width-c-5}`,'none','#fffad4',1.5,'opacity=".48"');
    const bolt=diamond(width-13,22,4,gold,edge,1.35);
    const folds=variant==='pair'?'':mirror(width,P('M16 11L-13 9L-4 23L-13 37L24 35Z','var(--base)',edge,2.5)+P('M-7 12L9 13M-7 34H10','none',gold,2));
    return svg(width,h,folds+envelope+(tall?bolt:''),'plaque');
  }
  function tags(t,mode){
    const {type,owner}=readout(t);
    const [label]=kits[type];
    const appearance=id=>`--base:${(kits[id]||palette[id]).at(-1)};--gloss:url(#tag-${id})`;
    return `<span class="badge-group">
      <span class="mark-kind ${type}" style="${appearance(type)}">${plaque(false,mode)}${typeIcon(type)}<span>${label}</span></span>
      <span class="mark-scope ${t.badge?'belongs':'category'}" style="${appearance(t.trait)}">${plaque(true,mode)}${scopeIcon(t)}<span>${owner}</span></span>
    </span>`;
  }
  function paletteDefs(){
    const colors={...palette,...Object.fromEntries(Object.entries(kits).map(([k,v])=>[k,v.slice(-2)]))};
    return Object.entries(colors).map(([id,[a,b]])=>`<linearGradient id="tag-${id}" x2="0" y2="1"><stop stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient>`).join('');
  }
  let index=Math.min(2,Math.max(0,Math.trunc(+new URLSearchParams(location.search).get('variant')||1)-1));
  let original=false;
  function decorate(cards){
    const mode=tabs[index][0];
    const game=$('game'),dense=cards.length>4;
    $('before').textContent=original?'Вернуть метки':'Как было';
    $('before').setAttribute('aria-pressed',String(original));
    $('large').href=`Banners/Scenes/0${index+1}-${mode}${dense?'-six':''}.png`;
    $('large').textContent=dense?'Шесть наград · 1920 × 1080':'Четыре награды · 1920 × 1080';
    $('large').hidden=original;
    if(!state.inspect&&!chosen()&&!state.healed){
      $('hint').textContent=original?'Исходный вариант «Знамёна» с теми же картами.':tabs[index][2];
    }
    for(const tab of $('styles').children)tab.setAttribute('aria-pressed',String(!original&&+tab.dataset.style===index));
    if(original||state.inspect)return;
    game.classList.add('badges','mode-'+mode);
    game.querySelector('defs').insertAdjacentHTML('beforeend',paletteDefs());
    for(const button of game.querySelectorAll('.reward')){
      const t=cards[button.dataset.pick];
      const {type,owner}=readout(t);
      button.querySelector('.origin').outerHTML=tags(t,mode);
      button.setAttribute('aria-label',`${kits[type][0]}. ${owner}. ${button.getAttribute('aria-label')}`);
    }
  }
  return {tabs,samples,decorate,art:{kits,palette,typeIcon,scopeIcon,paletteDefs},get index(){return index},set index(n){index=n;original=false},
    toggleOriginal(){original=!original;state.inspect=false;show('stage')}};
})();
