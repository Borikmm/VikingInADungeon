'use strict';
(()=>{
  const lab=$('#lab'), B=BattleBoard, catalog=Stats.gear;
  const seed=()=>Math.floor(1+Math.random()*999999);
  const controlDefaults=Object.fromEntries(Floors.options.map(o=>[o.id,o.default]));
  const state={
    fight:{},
    gear:Stats.defaults(),conditions:{},bonuses:{},floor:60,layout:seed(),roll:seed(),forced:'',remaining:0,find:'',
    objects:{...controlDefaults,fresh:false},display:{threats:false,steps:false,labels:true,coords:false,exit:false}
  };
  let mode='tree',sectionView='map',selected='',previewRun,model,undo,historyPage=0,requestId=0,
      historyFilter='all',previewKey='',panelState={},zoomed=false;
  const storage='viking-gd03';
  const values=ExpeditionData.values;
  const forms=new Intl.PluralRules('ru');
  const amount=(n,one,few,many)=>n+' '+({one,few,many})[forms.select(n)];
  const talentCount=n=>amount(n,'талант','таланта','талантов');
  const rankCount=n=>amount(n,'ранг','ранга','рангов');
  const subNames={edge:'Заточка',heart:'Закалка',armor:'Доспех',roger:'Сила Роджера',power:'Сила',ward:'Оберег',dash:'Рывок',strike:'Натиск'};
  const names={labels:'Здоровье и урон',steps:'Соседние шаги',coords:'Координаты',threats:'Зоны атак',exit:'Будущая лестница'};
  const loadout=()=>state.objects.fresh?{...state.gear,ally:''}:state.gear;
  const data=()=>({floor:state.floor,ranks:Object.fromEntries(build.ranks),path:build.path,kills:{...samples},
    gear:loadout(),bonuses:state.bonuses,conditions:state.conditions,currentHp:state.remaining||undefined});
  const getStats=()=>Stats.compute(data());
  function save(){
    try{localStorage.setItem(storage,JSON.stringify({state,path:build.path,ranks:Object.fromEntries(build.ranks),samples}))}catch{}
  }
  function restore(r){
    build.reset();
    if(r.ranks.Split)build.set('Split',r.ranks.Split);
    if(r.path)build.choose(r.path);
    for(const [id,n] of Object.entries(r.ranks))if(id!=='Split')build.set(id,n);
    Object.assign(samples,r.kills||r.samples);
  }
  try{
    const prev=JSON.parse(localStorage.getItem(storage));
    if(prev?.state && prev.ranks){
      for(const field of Object.keys(state)){
        if(typeof state[field]==='object')Object.assign(state[field],prev.state[field]);
        else if(typeof state[field]===typeof prev.state[field])state[field]=prev.state[field];
      }
      state.objects=Object.fromEntries(Object.keys(state.objects).filter(k=>k==='fresh'||k in controlDefaults)
        .map(k=>[k,state.objects[k]]));
      if(!(state.find in controlDefaults))state.find='';
      restore(prev);
    }
  }catch{build.reset()}
  function live(s=getStats()){
    $('#reset').disabled=!build.path&&!build.ranks.size&&!state.remaining&&
      !Object.values(state.bonuses).some(Boolean)&&!Object.values(state.conditions).some(Boolean);
    $('#live').innerHTML=`<span class="hp">♥ ${s.currentHp===s.hp?s.hp:s.currentHp+'/'+s.hp}</span><span>⚔ ${s.melee}</span><span>Бросок ${s.canThrow?s.throw:'—'}</span><span>Этаж ${state.floor}</span>`;
    save();
  }
  window.resetExtras=()=>{state.bonuses={};state.conditions={};state.remaining=0};
  window.onAtlasChange=()=>live();
  window.onBalanceChange=()=>{
    previewKey='';
    if(mode==='tree')live();
    else draw();
  };
  function tree(){
    mode='tree';
    document.title='Древо талантов · Викинг в подземелье';
    lab.hidden=true;
    document.body.classList.remove('in-lab');
    for(const id of ['#equipment','#simulate'])$(id).setAttribute('aria-pressed','false');
    live();
    requestAnimationFrame(()=>camera());
  }
  for(const id of ['#branches','#common','#build'])$(id).addEventListener('click',()=>{if(mode!=='tree')tree()},true);
  function open(which){
    mode=which;
    document.title=(mode==='simulate'?'Симуляция этажа':'Снаряжение')+' · Викинг в подземелье';
    panel.classList.remove('open');
    document.body.classList.add('in-lab');
    lab.hidden=false;
    for(const id of document.querySelectorAll('nav button'))id.setAttribute('aria-pressed',id.id===mode);
    draw(true);
  }
  $('#simulate').onclick=()=>open('simulate');
  $('#equipment').onclick=$('#live').onclick=()=>open('equipment');
  function button(id,text,cls='soft',sym=''){
    return `<button data-do="${id}" class="${cls}">${sym?icon(sym):''}${text}</button>`;
  }
  function option(value,text,selected){
    return `<option value="${esc(value)}" ${value===selected?'selected':''}>${esc(text)}</option>`;
  }
  function select(key,label,opts,value){
    return `<label class="entry"><span>${label}</span><select data-prop="${key}">${opts.map(([id,n])=>option(id,n,value)).join('')}</select></label>`;
  }
  function check(key,name,value,tip=''){
    return `<label class="toggle" title="${esc(tip)}"><input type="checkbox" data-prop="${key}" ${value?'checked':''}><i></i><span>${esc(name)}</span></label>`;
  }
  function numeric(key,name,value,min,max,stepper=false){
    return `<label class="entry"><span>${esc(name)}</span><span class="stepper">
      ${stepper?button('dec:'+key,'','','minus'):''}
      <input aria-label="${esc(name)}" inputmode="numeric" type="number" min="${min}" max="${max}" data-prop="${key}" value="${value||0}">
      ${stepper?button('inc:'+key,'','','plus'):''}</span></label>`;
  }
  function disclosure(id,name,content,expanded=false){
    return `<details data-folder="${id}" ${(panelState[id]??expanded)?'open':''}><summary>${name}</summary><div>${content}</div></details>`;
  }
  function pathLabel(path){return path?title(path):'Без пути'}
  function indicators(s){
    return `<div class="vitals">
      ${[['♥',s.currentHp===s.hp?s.hp:s.currentHp+'/'+s.hp,'Здоровье'],['⚔',s.melee,'Удар'],['➶',s.canThrow?s.throw:'—','Бросок'],['♥',s.ward,'Броня']]
      .map(([symbol,value,label])=>`<div><b><i>${symbol}</i>${value}</b><span>${label}</span></div>`).join('')}</div>`;
  }
  function statLines(rows){
    return rows.map(([n,v])=>`<div class="line"><span>${esc(n)}</span><b>${esc(v)}</b></div>`).join('');
  }
  function breakdown(s){
    const inputs=numeric('remaining','Осталось ОЗ',s.currentHp,1,s.hp,true)+
      (state.remaining?button('heal','Полное здоровье','bare wide','plus'):'')+
      s.situation.map(q=>q.max ? numeric('conditions.'+q.id,q.name,q.value,0,q.max,true)
        : check('conditions.'+q.id,q.name,q.active)).join('');
    const bonus=Object.keys(subNames).map(id=>['dash','strike','power','ward'].includes(id)
      ?check('bonuses.'+id,subNames[id],state.bonuses[id])
      :numeric('bonuses.'+id,subNames[id],state.bonuses[id],0,
        id==='armor'?values['reward.armorCap']:id==='roger'||state.floor>100?1000000:values['reward.'+id+'Cap'],true)).join('');
    const kills=Object.keys(growth).filter(id=>build.ranks.has(id))
      .map(id=>numeric('kills.'+id,byId[id].name,samples[id],0,100000000,true)).join('');
    return `${s.warnings.map(x=>'<p class="caution">'+esc(x)+'</p>').join('')}
      ${disclosure('ordinary','Усиления и награды',bonus)}
      ${kills?disclosure('kills','Убийства с выбора',kills,true):''}
      ${inputs?disclosure('situation','Условия в бою',inputs,mode==='equipment'):''}
      ${disclosure('math','Из чего складывается урон',statLines(s.details.map(x=>[x.name,x.value]))+
        s.effects.map(x=>'<p>'+esc(x)+'</p>').join(''))}`;
  }
  function identity(s,full=false){
    const g=state.gear;
    return `<div class="identity">${B.portrait(g.skin)}<div><h2>${pathLabel(build.path)}</h2>
      <span>${talentCount(Object.keys(s.ranks).length)} · ${rankCount(Object.values(s.ranks).reduce((a,b)=>a+b,0))}</span></div></div>
      ${indicators(s)}
      ${statLines(s.details.filter(d=>d.name===byId.Thor?.name||d.name===byId.CheatDeath?.name).map(d=>[d.name,d.value]))}
      <div class="gearline">${B.axe(g.axe)} ${catalog.axes[g.axe].name} · ${catalog.skins[g.skin].name}</div>
      ${state.objects.fresh&&g.ally?'<p class="caution">На первом заходе спутник не призывается.</p>':''}
      ${s.maxBlocks?statLines([['Щит',s.blocks+' × '+s.blockPower],['Ответный удар',s.reflection]]):''}
      ${full?statLines([['Дальность броска',s.canThrow?s.range+' кл.':'—'],['Кулак',s.fist],['Предел синих сердец',s.wardLimit]]):''}`;
  }
  function floorControls(){
    const f=state.floor;
    return `<div class="floor-select">${numeric('floor','Этаж',f,1,1000000,true)}
    <div class="milestones">${[1,20,50,60,100,120,150].map(n=>button('floor:'+n,n,f===n?'on':'')).join('')}</div></div>`;
  }
  function wardrobe(s){
    const g=state.gear;
    const shelf=(key,label,rows,visual,unit)=>`<section class="shelf"><h3>${label}</h3>
      <div class="shelfgrid">${rows.map(a=>`<button data-do="${key}:${a.id}" aria-pressed="${g[key]===a.id}"
      title="${esc(a.description||a.name)}${a.life?' · Прочность '+a.life:''}">${visual(a.id)}
      <span>${a.name}</span><b>${a.bonus?'+'+a.bonus+' '+unit:'Базовый'}</b>
      ${a.price?'<small>'+a.price+' зол.'+(a.gems?' + '+a.gems+' сам.':'')+'</small>':''}</button>`).join('')}</div></section>`;
    const slots=Array.from({length:g.slots},(_,i)=>`<div class="bagrow">${B.item(g.bag[i]||'slot')}
      ${select('bag.'+i,'Ячейка '+(i+1),[['','Пусто'],...catalog.items.map(x=>[x.id,x.name])],g.bag[i])}</div>`).join('');
    const levels=n=>Array.from({length:n},(_,i)=>[i+1,(i+1)+' ур.']);
    const ally=catalog.allies.find(a=>a.id===g.ally);
    const next=ally?.levels[g.allyLevel];
    const limit=values['rescue.archerArrows'];
    return `<div class="outfit gridbox">
      <section class="rail left" data-scroll="kit">
        <h2>Подготовка</h2>${floorControls()}
        <h3>Рюкзак</h3>${select('gear.slots','Ячеек',[[1,'1'],[2,'2'],[3,'3']],g.slots)}${slots}
        ${check('gear.beer','Пиво из таверны',g.beer)}
        ${g.bag.some(Boolean)?disclosure('items','Взятые припасы',catalog.items.filter(x=>g.bag.includes(x.id))
          .map(x=>'<p><b>'+esc(x.name)+'</b> · '+esc(x.description)+'</p>').join('')+'<p>Для применения зелий отметьте их в условиях боя.</p>',true):''}
        <h3>Спутник</h3>${select('gear.ally','В отряде',[['','Никого'],...catalog.allies.map(x=>[x.id,x.name])],g.ally)}
        ${ally?select('gear.allyLevel','Уровень',levels(ally.levels.length),g.allyLevel)+'<p>'+esc(ally.description)+'</p>':''}
        ${next?'<p>Повышение · '+next.gold+' зол. + '+next.gems+' сам.</p>':ally?'<p>Высший уровень</p>':''}
        ${ally?.id==='archer'?numeric('gear.allyArrows','Осталось стрел',g.allyArrows??limit,0,limit,true):''}
        <h3>Бонусы профиля</h3>
        ${select('gear.quests','За квесты',[[0,'Нет'],[1,'+1 сердце'],[2,'+2 сердца']],g.quests)}
        ${select('gear.temple','Храм',[[0,'Закрыт'],...levels(5)],g.temple)}
        ${g.temple?disclosure('gifts','Активные дары',catalog.temple.slice(0,g.temple).map((v,i)=>'<p>'+roman[i]+' · '+esc(v)+'</p>').join('')):''}
        ${button('reset-gear','Снять снаряжение','soft wide','undo')}
      </section>
      <section class="outfit-main" data-scroll="outfit">
        <div class="section-top"><h2>Снаряжение</h2>${button('sim','На этаж '+state.floor,'soft','hex')}</div>
        ${shelf('skin','Доспехи',catalog.skins,B.portrait,'ОЗ')}
        ${shelf('axe','Топор',catalog.axes,B.axe,'к урону')}
        <p>Выбранные вещи, таланты и усиления сохраняются при смене этажа.</p>
        <p>За добычу в вылазке начисляется ${values['gold.runPercent']}% базового золота. Дробная часть переходит к следующей награде.</p>
      </section>
      <section class="rail right" data-scroll="hero">
        ${identity(s,true)}${button('tree','К талантам','soft wide','branch')}${breakdown(s)}
      </section></div>`;
  }

  function rollHistory(){
    const {gear,forced,roll,floor,objects}=state;
    const key=JSON.stringify([gear,forced,roll,floor,objects.fresh]);
    const large=floor>10000;
    if(!previewKey.startsWith(key))historyPage=0;
    const token=large?key+'-'+historyPage+'-'+historyFilter:key;
    if(token===previewKey)return;
    previewKey=token;
    const request=++requestId;
    const config={path:forced||null,gear:loadout(),bossReward:!objects.fresh,barrelUnlocked:!objects.fresh};
    if(!large){
      previewRun=Rewards.generate(floor,roll,config);
      return;
    }
    previewRun=null;
    config.page={start:30*historyPage,size:30,filter:historyFilter};
    const sequence=Rewards.iterate(floor,roll,config);
    function tick(){
      if(request!==requestId)return;
      const step=sequence.next();
      if(step.done){
        previewRun=step.value;
        if(mode==='simulate')draw();
        return;
      }
      if($('#calculated'))$('#calculated').textContent=step.value;
      setTimeout(tick,0);
    }
    setTimeout(tick,0);
  }
  let placing='';
  function fightControls(field){
    const b=field.preview, enemy=field.enemies[0], opt=state.fight;
    const phase=b.split?4:b.phase;
    const mode=(key,label)=>button('place:'+key,label,placing===key?'on':'soft');
    const ice=field.floor===50?
      '<div class="glacier-controls">'+['2, 1','3, 3','7, 5','8, 2'].map((where,i)=>
        button('glacier:'+i,where,(opt.broken||0)&(1<<i)?'soft':'on')).join('')+'</div>'+
        '<p>Нажмите координаты, чтобы разбить или вернуть глыбу.</p>':'';
    const trail=field.floor===100&&['second','echo','jump','trail'].includes(b.action);
    return `<section class="rail left" data-scroll="controls">
      <h2>Параметры</h2>${floorControls()}
      <h3>${field.floor===100?waveData.names.fire:enemy.name}</h3>
      ${select('fight.phase','Фаза',b.names.map((n,i)=>[i+1,roman[Math.min(i,2)]+' · '+n]),phase)}
      ${numeric('fight.hp','Осталось ОЗ',b.hp,1,b.levels[0],true)}
      ${b.maxArmor?numeric('fight.plates',field.floor===20?'Щиты':'Пластины',enemy.plates,0,b.maxArmor,true):''}
      ${select('fight.action','Приём',b.moves,b.action)}
      ${['jump','chase','ram'].includes(b.action)?check('fight.rooted','Пригвоздить',opt.rooted):''}
      <div class="filters">${mode('hero','Герой')}${mode('boss','Босс')}${trail?mode('anchor','След'):''}</div>
      <p>${placing?'Укажите клетку на поле.':'Выберите фигуру для перестановки. Нажмите клетку без выбора, чтобы проверить урон.'}</p>
      ${ice}
      ${button('reset-boss','На исходные позиции','soft wide','undo')}
      <h3>Отображение</h3>
      <div class="toggles">${['labels','steps','coords'].map(k=>check('display.'+k,names[k],state.display[k])).join('')}</div>
    </section>`;
  }
  function trialControls(){
    const t=model.field.trial;
    if(!t)return '';
    const rule=t.kind==='Bearer'?'Соседи воина под знаменем получают на '+t.shield+'% меньше урона. Синие щиты показывают защиту.':
      t.kind==='Hunt'?'На этом ходу охотник может пройти '+t.steps+' кл. Маршрут показан до движения других врагов.':
      t.rain.length?'После действия огонь ударит по отмеченным клеткам. Урон · '+t.power+'.':
      'Метки появятся в конце каждого '+t.period+'-го хода.';
    return '<h3>'+t.name+'</h3>'+(t.turn?numeric('conditions.trialTurn','Ход',t.turn,1,1000000,true):'')+'<p>'+rule+'</p>';
  }
  function controls(){
    if(model.field.boss)return fightControls(model.field);
    const {objects,display}=state;
    const targets=Floors.options.filter(o=>!['bone','decor'].includes(o.id)).map(o=>[o.id,o.name]);
    return `<section class="rail left" data-scroll="controls">
      <h2>Параметры</h2>${floorControls()}
      ${trialControls()}
      ${numeric('layout','Код поля',state.layout,1,2147483647)}
      ${button('roll-field','Новая расстановка','soft wide','shuffle')}
      ${disclosure('search','Найти расстановку',
        select('find','С объектом',[['','Выберите'],...targets],state.find)+
        button('find','Подобрать поле','soft wide','eye')+
        '<p>Поиск среди 200 вариантов без изменения правил этажа.</p>',!!state.find)}
      <h3>Отображение</h3>
      <div class="toggles">${Object.entries(display).map(([k,v])=>check('display.'+k,names[k],v)).join('')}</div>
      <h3>Объекты и встречи</h3>
      ${select('fresh','Профиль',[[0,'Открытый'],[1,'С начала']],Number(objects.fresh))}
      <div class="mini-actions">${button('vanilla','По игре')}${button('clear-field','Без объектов')}</div>
      <p>Галочка разрешает появление с учётом этажа, места и шанса.</p>
      <div class="toggles">${Floors.options.map(o=>check('objects.'+o.id,o.name,objects[o.id],o.description)).join('')}</div>
    </section>`;
  }
  function makeField(n){
    if(state.fight.floor!==state.floor){
      state.fight={floor:state.floor};
      delete state.conditions.trialTurn;
      placing='';
    }
    const field=Floors.generate(state.floor,n,{...state.objects,trialTurn:state.conditions.trialTurn},
      {...state.gear,rogerUpgrades:state.bonuses.roger});
    if(field.boss)BossPreview.preview(field,state.fight);
    return field;
  }
  function findField(){
    const kind=state.find;
    if(!kind){toast('Выберите объект для поиска');return}
    if(!state.objects[kind]){toast('Сначала разрешите этот объект в настройках');return}
    if(model.field.boss){toast('На арене босса эти объекты не появляются');return}
    for(let i=1;i<=200;i++){
      const code=1+(state.layout+i-1)%2147483647;
      const field=makeField(code);
      let found;
      if(kind==='rare')found=field.enemies.find(e=>e.rare);
      else if(kind==='roger')found=[...field.objects,...field.enemies].find(o=>o.type===kind);
      else if(kind==='runes')found=field.objects.find(o=>o.type.startsWith('rune'));
      else if(kind==='pair')found=field.objects.find(o=>o.paired);
      else found=field.objects.find(o=>o.type===kind);
      if(!found)continue;
      state.layout=code;
      selected=B.key(found);
      sectionView='map';
      draw();
      toast('Найдено поле с кодом '+code);
      $('.scene').scrollIntoView({block:'nearest'});
      return;
    }
    toast('За 200 попыток не найдено. Проверьте этаж и открытые механики.');
  }
  function draft(){
    const r=previewRun;
    if(!r)return '<h3>Наград · '+Rewards.count(state.floor)+'</h3><p>Расчёт истории. Пройдено этажей <b id="calculated">0</b> из '+(state.floor-1)+'.</p>';
    const tally=Object.keys(r.ranks).length, ranks=Object.values(r.ranks).reduce((a,b)=>a+b,0);
    const player=Stats.compute({...data(),path:r.path,ranks:r.ranks,kills:r.kills,bonuses:r.bonuses,conditions:{},currentHp:undefined});
    return `<div class="draft">
      <div class="row"><h3>Случайная сборка</h3>${button('roll-talents','', 'iconbtn','shuffle')}</div>
      <div class="numbers"><div><b>${r.count}</b>Награды</div><div><b>${tally}</b>Таланты</div><div><b>${ranks}</b>Ранги</div></div>
      <div class="draftpath">${face(r.path)}<span>${r.path?title(r.path):'Путь не выбран'}<small>${r.path?'Отдельный выбор за 4-й этаж':'После 4-го этажа'}</small></span></div>
      <div class="compare">${player.hp} ОЗ · удар ${player.melee} · бросок ${player.canThrow?player.throw:'—'}</div>
      ${button('history',sectionView==='history'?'Вернуться к полю':'Показать выбор игрока','soft wide','list')}
      ${button('apply','Применить сборку','primary wide','check')}
      ${undo?button('undo','Вернуть предыдущую','bare wide','undo'):''}
      ${disclosure('draft','Настроить раздачу',
        select('forced','Путь',[['','Случайный'],...list.map(k=>[k,title(k)])],state.forced)+
        numeric('roll','Код раздачи',state.roll,1,2147483647))}
    </div>`;
  }
  function historyView(){
    const r=previewRun;
    const rows=r.history.filter(a=>historyFilter==='all'||a.kind===historyFilter);
    const perPage=30, last=Math.max(0,Math.ceil((r.rows??rows.length)/perPage)-1);
    historyPage=Math.min(last,Math.max(0,historyPage));
    function caption(c){
      return esc(c.name)+(c.kind==='talent'?' '+legacyRank(c.rank):c.rank>1?' ×'+c.rank:'');
    }
    function offer(o){
      const effect=o.id==='roger'?'<small>'+esc(Stats.rogerPreview(state.gear.allyLevel,o.rank-1)).replace(/\n/g,'<br>')+'</small>':'';
      return `<span class="offer" data-tier="${tier(o)}" title="${o.rarity||'Путь'}">${caption(o)}${effect}</span>`;
    }
    return `<section class="history">
      <div class="section-top"><h2>Выбор игрока</h2>${button('history','К полю','soft','hex')}</div>
      <p>На входе на ${state.floor}-й этаж · ${amount(r.count,'награда','награды','наград')}${r.path?' и выбор пути':''}. Раскройте строку, чтобы увидеть всю раздачу.</p>
      ${Object.keys(r.starting).length?'<p>Дары в начале вылазки · '+Object.keys(r.starting).map(id=>esc(byId[id].name)+' I').join(', ')+'</p>':''}
      ${r.rerollLimit?'<p>Перебросы · '+r.rerolls.length+' из '+r.rerollLimit+'</p>':''}
      <div class="filters">${Object.entries({all:'Всё',talent:'Таланты',regular:'Обычные награды'}).map(([k,n])=>button('filter:'+k,n,k===historyFilter?'on':'')).join('')}</div>
      <div class="rows" data-scroll="history">
      ${(r.progress?rows:rows.slice(historyPage*perPage,(historyPage+1)*perPage)).map(row=>{
        const art=row.kind==='path'?face(row.id):row.kind==='talent'?glyph(byId[row.id]):icon('bag');
        return `<details class="record" data-folder="log${row.floor}" ${panelState['log'+row.floor]?'open':''}>
          <summary><span>Этаж ${row.floor}</span>${art}<b>${caption(row)}</b>
          <span class="reward" data-tier="${tier(row)}">${row.rarity||'Путь'}</span></summary>
          <div>${(row.redraws||[]).map((cards,i)=>'<p>До переброса № '+(i+1)+'</p>'+cards.map(offer).join('')).join('')}
          <p>Варианты выбора</p>${row.offers.map(offer).join('')}</div></details>`;
      }).join('')||'<p>Нет выборов на этом этапе.</p>'}
      </div>
      <div class="paging">${button('page:0','«')}${button('page:'+Math.max(0,historyPage-1),'Назад')}<span>${historyPage+1} / ${last+1}</span>${button('page:'+Math.min(last,historyPage+1),'Далее')}${button('page:'+last,'»')}</div>
    </section>`;
  }
  function sim(s){
    const f=state.floor;
    rollHistory();
    model=B.analyze(makeField(state.layout),title(build.path));
    const field=model.field;
    const status=field.boss?'Босс':f>100?'Бесконечный · волна '+(91+(f-101)%9):'Кампания';
    const enemies=field.enemies.map(enemy=>`<button class="enemyline" data-do="enemy:${B.key(enemy)}">
      <span>${enemy.rare?'◆ ':''}${enemy.name} ${roman[enemy.rank-1]||''}</span><b>♥ ${enemy.hp} · ⚔ ${enemy.damage}</b></button>`).join('');
    return `<div class="simulation gridbox">${controls()}
      ${sectionView==='history'&&previewRun?historyView():`<section class="scene ${zoomed?'big':''}">
        <div class="scene-head"><div><h2>Этаж ${f}</h2><span>${status} · врагов ${field.enemies.length}</span></div>
          ${button('expand',zoomed?'Свернуть':'Поле','soft','fit')}</div>
        <div class="window ${f===20?'arena-gate':f===50?'arena-ship':f===100?'arena-fire':''}"><div id="board">${B.draw(model,state.gear.skin,s,{...state.display,selected})}</div></div>
        <div id="inspect">${B.summary(model,s,selected)}</div>
      </section>`}
      <section class="rail right" data-scroll="report">
        <div class="row"><h3>Текущая сборка</h3>${button('kit','Вещи','bare','armor')}</div>
        ${identity(s)}${draft()}${disclosure('foes','Противники · '+field.enemies.length,enemies)}
        ${breakdown(s)}
      </section>
    </div>`;
  }
  function draw(fresh=false){
    if(mode==='tree')return;
    const oldFocus=document.activeElement?.dataset.prop;
    const scroll={};
    if(!fresh)for(const el of lab.querySelectorAll('[data-scroll]'))scroll[el.dataset.scroll]=el.scrollTop;
    for(const el of lab.querySelectorAll('details'))panelState[el.dataset.folder]=el.open;
    const s=getStats();
    lab.innerHTML=mode==='simulate'?sim(s):wardrobe(s);
    for(const el of lab.querySelectorAll('[data-scroll]'))el.scrollTop=scroll[el.dataset.scroll]||0;
    if(!fresh && oldFocus)lab.querySelector('[data-prop="'+oldFocus+'"]')?.focus({preventScroll:true});
    const reroll=lab.querySelector('[data-do="roll-talents"]');
    if(reroll){reroll.title='Другая случайная сборка';reroll.setAttribute('aria-label',reroll.title)}
    if(fresh)lab.scrollTop=0;
    live(s);
  }
  function change(input,val){
    const key=input.dataset.prop;
    let v=val;
    if(input.type==='number'){
      if(val===''){draw();return}
      v=clamp(Math.trunc(Number(val)||0),Number(input.min),Number(input.max));
    }
    const [root,prop]=key.split('.');
    if(root==='fight'){
      const b=model.field.preview;
      const opt=state.fight;
      if(prop==='phase')opt.hp=b.levels[Number(v)-1];
      else opt[prop]=v;
      if(['phase','hp'].includes(prop)){
        const phase=b.levels.filter(limit=>opt.hp<=limit).length;
        if(phase!==(b.split?4:b.phase)||prop==='phase'){
          delete opt.plates;
          delete opt.action;
        }
      }
      placing='';
      selected='';
    }else if(root==='fresh')state.objects.fresh=Boolean(Number(v));
    else if(root==='kills')samples[prop]=v;
    else if(root==='bag')state.gear.bag[Number(prop)]=v;
    else if(prop){
      const numeric=root==='gear'&&!['ally','beer'].includes(prop);
      state[root][prop]=numeric?Number(v):v;
    }else state[root]=v;
    if(prop==='slots')state.gear.bag.length=state.gear.slots;
    if(prop==='ally'||root==='floor')delete state.gear.allyArrows;
    if(root==='floor')state.conditions.cheatProtected=false;
    if(prop==='thorSpent'&&!v)state.conditions.thorFloor=0;
    if(root==='conditions'&&v&&['full','injured'].includes(prop))state.conditions[prop==='full'?'injured':'full']=false;
    if(root==='bonuses'&&v&&['ward','dash','power','strike'].includes(prop)){
      for(const other of ['ward','dash','power','strike'])if(other!==prop)state.bonuses[other]=0;
    }
    if(['layout','objects','floor','fresh'].includes(root))selected='';
    draw();
  }

  lab.addEventListener('change',e=>{
    const i=e.target;
    if(i.dataset.prop)change(i,i.type==='checkbox'?i.checked:i.value);
  });
  lab.addEventListener('keydown',e=>{
    if(e.key==='Enter'&&e.target.type==='number')e.target.blur();
  });
  function focusCell(id){
    if(placing&&model.field.boss){
      const cell=model.cells.find(c=>B.key(c)===id);
      if(cell.blocked || (cell.piece&&!(placing==='anchor'&&cell.piece.type==='hero'))){
        toast('Укажите свободную клетку');
        return;
      }
      state.fight[placing]={x:cell.x,y:cell.y};
      placing=selected='';
      draw();
      return;
    }
    selected=selected===id?'':id;
    const s=getStats();
    $('#board').innerHTML=B.draw(model,state.gear.skin,s,{...state.display,selected});
    $('#inspect').innerHTML=B.summary(model,s,selected);
  }
  lab.addEventListener('click',e=>{
    const cell=e.target.closest('[data-cell]');
    if(cell){focusCell(cell.dataset.cell);return}
    const btn=e.target.closest('[data-do]');
    if(!btn)return;
    const [act,k]=btn.dataset.do.split(':');
    switch(act){
      case 'reset-boss':state.fight={};selected=placing='';break;
      case 'place':placing=placing===k?'':k;selected='';sectionView='map';break;
      case 'glacier':{
        const opt=state.fight;
        const spot=['2,1','3,3','7,5','8,2'][Number(k)];
        if((opt.broken||0)&(1<<k)&&model.cells.find(c=>B.key(c)===spot).piece){
          toast('Клетка занята');return;
        }
        opt.broken=(opt.broken||0)^(1<<k);
        placing=selected='';
        break;
      }
      case 'sim':open('simulate');return;
      case 'kit':open('equipment');return;
      case 'tree':tree();$('#branches').click();return;
      case 'inc':case 'dec':{
        e.preventDefault();
        const i=btn.closest('.stepper').querySelector('input');
        change(i,Number(i.value)+(act==='inc'?1:-1));return;
      }
      case 'skin':case 'axe':state.gear[act]=Number(k);break;
      case 'heal':state.remaining=0;break;
      case 'find':findField();return;
      case 'reset-gear':{
        const {quests,temple}=state.gear;
        state.gear={...Stats.defaults(),quests,temple};break;
      }
      case 'floor':state.floor=Number(k);delete state.gear.allyArrows;state.conditions.cheatProtected=false;selected='';break;
      case 'roll-field':state.layout=seed();selected='';sectionView='map';break;
      case 'roll-talents':state.roll=seed();break;
      case 'vanilla':state.objects={...controlDefaults,fresh:state.objects.fresh};selected='';break;
      case 'clear-field':for(const id of Object.keys(controlDefaults))state.objects[id]=false;
        selected='';break;
      case 'expand':zoomed=!zoomed;break;
      case 'history':sectionView=sectionView==='history'?'map':'history';break;
      case 'enemy':sectionView='map';selected=k;break;
      case 'apply':
        undo=data();
        Rewards.apply(previewRun,build);
        state.conditions={};state.remaining=0;
        state.bonuses={...previewRun.bonuses};
        Object.assign(samples,previewRun.kills);
        inspect(Object.keys(previewRun.ranks)[0]||previewRun.path||'Intercept',false);
        sectionView='map';
        toast('Сборка применена · '+amount(previewRun.count,'награда','награды','наград'));
        break;
      case 'undo':
        if(!undo)return;
        restore(undo);state.bonuses=undo.bonuses;state.conditions=undo.conditions;state.remaining=undo.currentHp||0;undo=null;
        inspect(Object.keys(Object.fromEntries(build.ranks))[0]||build.path||'Intercept',false);
        toast('Сборка восстановлена');break;
      case 'filter':historyFilter=k;historyPage=0;break;
      case 'page':historyPage=Number(k);break;
    }
    draw();
    if(['page','filter','roll-talents'].includes(act)&&$('.rows'))$('.rows').scrollTop=0;
    if(['enemy','apply','history','expand'].includes(act))lab.querySelector('.scene,.history')?.scrollIntoView({block:'nearest'});
  });
  document.addEventListener('keydown',e=>{
    if(mode==='simulate' && e.key==='Escape'){
      sectionView='map';zoomed=false;selected='';draw();
    }
  });
  render(false);
  if(location.hash==='#simulation')open('simulate');
})();
