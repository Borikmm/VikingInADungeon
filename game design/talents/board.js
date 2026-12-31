'use strict';

// Оформление из тех же атласов, что у SagaArt, FieldArt и HubArt.
const BattleBoard=(()=>{
  const outfits=['Trainees','Hird','Jarls','Frost','Dragon','Asgard'];
  const selectedFigure=()=>['','Berserker','Guardian','Thrower'].indexOf(build.path||'');
  function sprite(file, index, across=1,down=1, cls=''){
    const px=across===1?0:(index%across)*100/(across-1);
    const py=down===1?0:Math.floor(index/across)*100/(down-1);
    return `<i class="art ${cls}" aria-hidden="true" style="background-image:url('../../Assets/Resources/Saga/${file}.png');background-position:${px}% ${py}%;background-size:${100*across}% ${100*down}%"></i>`;
  }
  function portrait(n){return sprite(outfits[n]+'Portraits',selectedFigure(),3,2)}
  function axe(n){return n>0&&n<5?sprite('ForgeAxes',n-1,2,2):sprite('Arsenal',n,3,2)}
  function item(id){return sprite('HubGoods',['coin','slot',null,'bomb','immunity','power','armor','bag'].indexOf(id),4,4)}
  function companion(type){return sprite('Companions',({bjorn:0,archer:1,prisoner:1,roger:2,hound:3})[type],2,2)}
  const typeNames={
    abyss:'Провал',rock:'Скала',crate:'Ящик',runePower:'Руна силы',runeShield:'Руна щита',
    ice:'Лёд',horn:'Рог',chain:'Цепь',barrel:'Бочка',forge:'Кузница',exit:'Лестница после зачистки',
    heart:'Сердце',bjorn:'Бьёрн',prisoner:'Пленник',roger:'Роджер',hero:'Викинг'
  };
  function piece(p,skin,floor) {
    const t=p.type;
    if(t==='hero')return sprite(outfits[skin],selectedFigure(),3,2);
    if(p.helper || ['bjorn','archerAlly','roger','hound','prisoner'].includes(t))return companion(t);
    if(t==='boss'||t==='glacier'){
      const asset=t==='glacier'?'Art/rock'+p.variant:p.role==='axe'?'Fire/Kit/Hud/IconAxe':
        p.role==='crown'?'Fire/Kit/Hud/IconCrown':floor===20?'Art/warden':floor===50?'Art/jarl':'Fire/Art/lord';
      return '<img class="art" alt="" src="../../docs/concepts/BossMotion/'+asset+'.png">';
    }
    const row=['tank','brute','killer','warrior','archer','mage'].indexOf(t);
    if(row!==-1)return sprite(row<3?'Bulwarks':'Raiders',row%3*3+Math.max(0,p.rank-1),3,3);
    const land=['crate','runePower','runeShield','rock'].indexOf(t);
    if(land!==-1)return sprite('Landscape',land,2,2);
    const relic=['barrel','ice','horn','chandelier','chain','fire'].indexOf(t);
    if(relic!==-1)return sprite('FieldRelics',relic,4,2);
    if(t==='forge')return sprite('Shops',0,2,2);
    if(t==='exit')return sprite('Objects',2,3,3);
    if(t==='heart')return sprite('Objects',8,3,3);
    return '';
  }
  function key(c){return c.x+','+c.y}
  function at(cell,other){return cell.x===other.x&&cell.y===other.y}
  const indexOrder=(a,b)=>a.y-b.y||a.x-b.x;
  const protectedBy=(field,p)=>field.trial?.kind==='Bearer' && field.trial.carrier &&
    field.enemies.includes(field.trial.carrier) && Floors.distance(field.trial.carrier,p)===1;
  // Соседство пересчитывается после перемещения или удаления знаменосца.
  function mitigated(field,p,damage){
    return protectedBy(field,p)?Math.ceil(damage*(100-field.trial.shield)/100):damage;
  }
  function hunterRoute(field){
    const trial=field.trial;
    if(trial?.kind!=='Hunt'||!trial.carrier||!field.enemies.includes(trial.carrier))return [];
    const walls=new Set([...field.enemies,...field.objects.filter(o=>o.type!=='horn'),field.ally]
      .filter(Boolean).map(key));
    const queue=[[trial.carrier]];
    for(let i=0;i<queue.length;i++){
      const path=queue[i], last=path.at(-1);
      if(Floors.distance(last,field.player)<=1)return path.slice(1,1+trial.steps);
      for(const next of Floors.neighbors(last).sort(indexOrder)){
        if(walls.has(key(next)))continue;
        walls.add(key(next));
        queue.push([...path,next]);
      }
    }
    return [];
  }
  // Эффекты читают тот же снимок, что и прямой удар. Они не тратят заряды при просмотре.
  function legacyAction(model,stats,c){
    const deep=stats.deep, field=model.field;
    const marked=deep.HuntSeal?.left?model.marked:null;
    const ring=deep.ThunderRing, banner=deep.ReturnBanner, fire=deep.FlameLegacy;
    const targets=c.free && ring?.left && ring.needed===1 ? [...field.enemies]
      .sort((a,b)=>Floors.distance(c,a)-Floors.distance(c,b)||indexOrder(a,b)).slice(0,ring.targets)
      .map(e=>({enemy:e,damage:mitigated(field,e,ring.power)})):[];
    const seal=c.piece?.enemy && marked && !at(c,marked)?mitigated(field,marked,deep.HuntSeal.power):0;
    const crack=c.piece?.enemy && fire?.left?fire:null;
    return {marked,seal,targets,crack,banner};
  }
  // Дальность с текущей позиции. Здесь нет смены фаз, ходов или расхода эффектов.
  function targets(enemy,cell){
    if(at(enemy,cell))return false;
    const dx=Math.abs(cell.x-enemy.x),dy=Math.abs(cell.y-enemy.y);
    const d=Floors.distance(enemy,cell);
    if(enemy.boneRange && d>1)return d<=enemy.boneRange;
    if(enemy.type==='hound')return d<=enemy.range;
    if(enemy.type==='archer'){
      const dz=(cell.y-Math.floor(cell.x/2))-(enemy.y-Math.floor(enemy.x/2));
      return d<=waveData.tuning['archer.range'] && (!dx || !dz || cell.x-enemy.x+dz===0);
    }
    if(enemy.type==='mage'){
      const r=waveData.tuning['mag.range'];
      return d===1||(!dx&&dy<=r)||(!dy&&dx%2===0&&dx<=r);
    }
    return d===1;
  }
  // Снимок перед действием спутника. При просмотре расход не записывается.
  function allyAction(field){
    const ally=field.ally;
    if(!ally)return null;
    const archer=ally.type==='archer'?Stats.archerStats(ally.damage,ally.arrows):null;
    const targets=field.enemies.filter(e=>e.hp>0).map(e=>({enemy:e,distance:Floors.distance(ally,e)}))
      .sort((a,b)=>a.distance-b.distance||a.enemy.hp-b.enemy.hp);
    const knife=!!archer&&(!archer.arrows||targets[0]?.distance===1);
    const power=knife?archer.knife:ally.damage;
    const reach=archer&&!knife?archer.range:1;
    const prior={...archer,knifeActive:knife,power,arrowsAfter:archer?.arrows};
    for(const {enemy,distance} of targets){
      if(distance<=reach)return {...prior,action:'attack',target:enemy,
        arrowsAfter:archer&&!knife?archer.arrows-1:archer?.arrows};
      const walls=new Set([ally,field.player,field.exit,...field.objects,...field.enemies].filter(Boolean).map(key));
      const queue=[{cell:ally}];
      for(let i=0;i<queue.length;i++){
        const {cell,step}=queue[i];
        if(Floors.distance(cell,enemy)===1)return {...prior,action:'step',step,target:enemy};
        for(const next of Floors.neighbors(cell)){
          if(walls.has(key(next)))continue;
          walls.add(key(next));
          queue.push({cell:next,step:step||next});
        }
      }
    }
    return {...prior,action:'wait'};
  }

  function analyze(field,name='Викинг'){
    const preview=field.boss?BossPreview.preview(field):null;
    const hero={...field.player,type:'hero',name};
    const pieces=[...field.objects,...field.enemies.map(p=>({...p,enemy:true})),hero];
    if(field.ally)pieces.push({...field.ally,helper:true,turn:allyAction(field)});
    const cells=[];
    const marked=field.floor>100?[...field.enemies].sort((a,b)=>b.hp-a.hp||indexOrder(a,b))[0]:null;
    const route=hunterRoute(field), trial=field.trial;
    for(let y=field.height-1;y>=0;y--)for(let x=0;x<field.width;x++){
      const c={x,y};
      c.parts=pieces.filter(p=>at(p,c));
      c.piece=c.parts.at(-1);
      c.exit=!field.boss && field.exit && at(field.exit,c);
      c.decor=field.decor?.find(p=>at(p,c));
      c.blocked=c.parts.some(p=>['rock','abyss','barrel','chain','forge','glacier'].includes(p.type));
      c.warning=preview?.areas.find(area=>at(area,c));
      c.ember=preview?.trail.some(t=>at(t,c));
      c.rain=trial?.rain?.some(t=>at(t,c));
      c.huntStep=route.findIndex(t=>at(t,c))+1;
      c.carrier=trial?.carrier && at(trial.carrier,c);
      c.protected=!!c.piece?.enemy && protectedBy(field,c);
      c.threats=preview?(c.warning?[c.warning.source]:[]):c.blocked?[]:field.enemies.filter(e=>targets(e,c));
      c.adjacent=Floors.distance(c,hero)===1;
      c.free=c.adjacent && !c.blocked && !c.piece?.enemy && !(preview&&c.piece?.helper) &&
        (c.piece?.helper || !['prisoner','bjorn','roger'].includes(c.piece?.type));
      cells.push(c);
    }
    return {cells,hero,field,marked,route};
  }
  function description(c){
    const parts=c.parts.map(p=>(p.rare?'Редкий · ':'')+(p.name||typeNames[p.type]||p.type)+
      (p.rank?' '+roman[p.rank-1]:'')+(p.paired?' · пара':''));
    if(c.warning)parts.push(c.warning.source.name+' · удар на '+c.warning.power);
    else if(c.ember)parts.push('Тлеющий след');
    if(c.exit)parts.push(typeNames.exit);
    if(c.rain)parts.push('Огненный дождь');
    if(c.protected)parts.push('Под защитой знамени');
    if(c.huntStep)parts.push('Охота · шаг '+c.huntStep);
    return parts.join(' · ')||'Свободная клетка';
  }
  // Для выбранной клетки геометрия поля имеет приоритет над ручным примером в «Условиях в бою».
  function against(model,stats,enemy){
    const hero=model.hero, distance=Floors.distance(hero,enemy);
    const axial=c=>c.y-Math.floor(c.x/2);
    const obstacles=model.field.objects.filter(o=>['rock','crate'].includes(o.type)&&Floors.distance(o,enemy)===1);
    const behind=obstacles.some(o=>(o.x-enemy.x)*distance===enemy.x-hero.x &&
      (axial(o)-axial(enemy))*distance===axial(enemy)-axial(hero));
    const wall=behind||stats.wallRank>=3&&obstacles.length ? stats.wallPower : 0;
    const target=enemy.type==='boss'?stats.targetBonus(enemy.hp>=enemy.maxHp):0;
    const melee=stats.melee-stats.wall+wall+target;
    return {melee:mitigated(model.field,enemy,melee),
      thrown:mitigated(model.field,enemy,stats.throw-stats.wall+wall+target),wall,behind};
  }
  function cryTargets(model,cry){
    if(!cry)return [];
    const free=model.cells.filter(c=>c.adjacent&&!c.blocked&&!c.piece).length;
    const distance=e=>Floors.distance(e,model.hero);
    return model.field.enemies.filter(e=>!['boss','hound','roger'].includes(e.type)&&distance(e)>1&&distance(e)<=cry.range)
      .sort((a,b)=>distance(a)-distance(b)||a.y-b.y||a.x-b.x).slice(0,Math.min(free,cry.targets));
  }
  // Все три способа подбора проверяют место до удаления пары. Предпросмотр не меняет поле.
  function collect(model,stats,rune,accepted=true){
    if(!accepted || !rune || !(stats.runes[rune.type]<stats.runes.capacity))return null;
    const removed=rune.paired?model.field.objects.filter(o=>o.paired):[rune];
    return {rune,removed};
  }
  function hookAt(model,stats,axe){
    if(!stats.ranks.Hook)return null;
    const nearby=model.field.objects.filter(o=>Floors.distance(o,axe)<=1)
      .sort((a,b)=>Floors.distance(a,axe)-Floors.distance(b,axe));
    for(const obj of nearby){
      const picked=collect(model,stats,obj);
      if(picked)return picked;
    }
    return null;
  }
  function gatherAt(model,stats,cell){
    const nearby=model.field.objects.filter(o=>!at(o,cell)&&Floors.distance(o,cell)<=stats.gatherRange);
    const choices=['crate','runePower','runeShield'].includes(cell.piece?.type)?[]:
      nearby.map(o=>collect(model,stats,o)).filter(Boolean);
    const crates=stats.gatherCrates?nearby.filter(o=>o.type==='crate').length:0;
    return {rune:!!choices.length,paired:choices.some(r=>r.removed.length>1),crates};
  }
  function outcome(stats,warning,cell){
    if(warning.stopped)return 'Таран не дойдёт до клетки.';
    const hit=stats.receive(warning.power,'melee',Floors.distance(warning.source,cell));
    return warning.source.name+' · '+warning.power+' → −'+hit.red+' ОЗ'+(hit.blue?', −'+hit.blue+' брони':'')+
      (hit.blocked?', блок '+hit.blocked:'')+'.';
  }

  function summary(model,stats,id){
    const c=model.cells.find(t=>key(t)===id);
    const free=model.cells.filter(t=>t.free);
    const exposed=free.filter(t=>t.rain||t.threats.length);
    const danger=model.cells.find(t=>t.piece?.type==='hero').threats;
    const info=`<b>Вариантов шага · ${free.length}</b> · под угрозой ${exposed.length} · угрожают герою ${danger.length}`;
    const preview=model.field.preview;
    if(preview&&!c){
      const onHero=preview.areas.find(a=>at(a,model.hero));
      const hit=onHero?outcome(stats,onHero,model.hero):'Герой вне удара.';
      return '<strong>'+esc(preview.name)+' · безопасных шагов '+(free.length-exposed.length)+' из '+free.length+'</strong>'+
        '<span>'+hit+' '+esc(preview.note||'Выберите клетку, чтобы проверить удар или уклонение.')+'</span>';
    }
    const fits=kind=>model.field.enemies.filter(e=>e.hp+(e.armor||0)<=against(model,stats,e)[kind]).length;
    const pulled=cryTargets(model,stats.cry);
    if(!c)return `<strong>${info}</strong><span>Одного удара хватит на ${fits('melee')} из ${model.field.enemies.length}${stats.canThrow?', броска — на '+fits('thrown'):''}. Выберите цель для расчёта.</span>`;
    const p=c.piece;
    let text='';
    if(p?.enemy){
      const kind=p.type==='mage'?'magic':p.type==='archer'?'ranged':'melee';
      const warning=preview?.areas.find(a=>at(a.source,p)&&at(a,model.hero));
      const power=preview?warning&&!warning.stopped?warning.power:0:p.damage;
      const hit=stats.receive(power,kind,Floors.distance(c,model.hero));
      const {melee,wall,behind}=against(model,stats,p);
      const actual=Math.max(0,melee-(p.armor||p.absorb||0));
      const spill=stats.splitDamage(p.hp+(p.armor||0),'melee',behind,melee);
      text=`ОЗ ${p.hp} · до героя ${Floors.distance(c,model.hero)} кл. · первый удар топором −${actual}`;
      if(wall)text+=' · «Удар о стену» +'+wall;
      if(pulled.some(t=>at(t,p)))text+=' · клич притянет'+(stats.cry.stun?' и оглушит':'');
      if(stats.pressRank&&actual<p.hp&&model.field.enemies.length>1)text+=' · если взмах убьёт вторую цель, «Дожим» +'+stats.pressDamage(actual)+
        (stats.pressRank===3&&actual+stats.pressDamage(actual)<p.hp?' и оглушение':'');
      if(spill)text+=' · «Раскол» до '+spill;
      if(p.plates)text+=' · '+(model.field.floor===20?'щитов':'пластин')+' останется '+(p.plates-1);
      if(preview&&stats.canThrow)text+=' · бросок −'+Math.max(0,against(model,stats,p).thrown-(p.absorb||0));
      text+=power?`. Удар врага на ${power} → −${hit.red} ОЗ`+(hit.blue?', −'+hit.blue+' брони':''):'. Герой вне удара этой цели.';
      if(hit.afterGrit>stats.grit)text+=' · после удара «Задор» +'+hit.afterGrit;
      if(hit.skipsTurn)text+=' · оглушён, пропускает ход';
      if(hit.absorbed)text+=' · дым поглотит '+hit.absorbed;
      if(c.protected)text+=' · защита знамени −'+model.field.trial.shield+'%';
      if(c.carrier)text+=' · '+model.field.trial.name;
      if(hit.blocked)text+=' · блок '+hit.blocked;
      const reply=hit.counter+(Floors.distance(c,model.hero)===1?hit.thorns:0);
      if(reply)text+=' · в ответ '+reply;
      if(hit.saved)text+=' · «Обман смерти» вернёт '+hit.afterHp+' ОЗ и защитит до хода героя · снова на этаже '+hit.conditions.cheatReadyFloor;
      const thunder=stats.thunder(p);
      if(thunder.used)text+=' · «Гнев Тора» −'+thunder.damage+' ОЗ без расхода хода, останется зарядов '+thunder.left;
      if(stats.thor&&p.type==='boss')text+=' · «Гнев Тора» не действует на босса';
      if(p.phase&&!p.role)text+=' · пороги фаз '+p.phase.shield+' / '+p.phase.fury+(p.phase.split?' / '+p.phase.split:'');
      if(p.chargedDamage)text+=' · после замаха '+p.chargedDamage;
      if(p.firstShots)text+=' · первых выстрелов '+p.firstShots;
      if(p.steps)text+=' · шагов '+p.steps;
      if(p.armor)text+=' · броня '+p.armor;
      if(p.leech)text+=' · лечение '+p.leech;
      if(p.boneRange)text+=' · бросок кости до '+p.boneRange+' кл.';
      if(p.type==='hound')text+=' · зона прицеливания до рывка';
      if(p.push)text+=' · толчок '+p.push+' кл.';
    }else if(p?.helper){
      const turn=p.turn;
      text='Уровень '+p.level+' · ОЗ '+p.hp+' · урон '+turn.power+' · броня '+p.armor+
        ' · следующий призыв на этаже '+(model.field.floor+p.cooldown)+'.';
      if(p.type==='archer')text+=' Стрела '+p.damage+' на 2–'+turn.range+' кл. · нож '+turn.knife+
        ' в упор · стрелы '+turn.arrows+'/'+turn.limit+'.';
      if(turn.action==='attack')text+=' Атака по клетке '+key(turn.target)+
        (turn.arrowsAfter<turn.arrows?' · останется стрел '+turn.arrowsAfter:'')+'.';
      if(turn.action==='step')text+=' Один шаг к цели на клетке '+key(turn.target)+'.';
    }else if(p?.type==='glacier')text='Преграждает путь. Отойдите в сторону после предупреждения о таране.';
    else if(preview)text=(c.free?'Можно шагнуть. ':'')+(c.warning?outcome(stats,c.warning,c):'Клетка безопасна.');
    else if(p?.type==='hero')text=info;
    else if(p?.type==='chain')text='Урон до защиты · '+p.damage+'. Красным отмечена область падения. Клеток в зоне · '+p.area.length+'.';
    else if(p?.type==='barrel')text='После удара катится до '+p.range+' кл. Перекрывает проход.';
    else if(p?.type==='ice')text='После ухода героя лёд расколется в конце хода. Урон · '+p.damage+'.';
    else if(p?.paired)text=collect(model,stats,p)?'При подборе вторая руна погаснет. При отказе останутся обе.':'Запас полон. Обе руны останутся на поле.';
    else if(c.blocked)text='Клетка перекрыта.';
    else text=(c.free?'Можно шагнуть. ':'')+(c.threats.length?'В зоне атаки — '+c.threats.map(e=>e.name).join(', '):'С текущих позиций под прямым ударом не находится.');
    if(c.free&&stats.gatherRange){
      const {rune,paired,crates}=gatherAt(model,stats,c);
      if(rune||crates)text+=' Дальний сбор при свободном запасе — '+
        [rune?'одна руна на выбор':'',crates?'ящиков с подбором рун: '+crates:''].filter(Boolean).join(' и ')+'.';
      if(paired)text+=' При выборе огненной руны вторая погаснет.';
    }
    const hook=hookAt(model,stats,c);
    if(c.rain){
      const damage=model.field.trial.power;
      text+=' · Дождь после действия · '+damage+' урона'+(c.free||p?.type==='hero'?
        ', герой потеряет '+stats.take(damage,'hazard')+' ОЗ.':'.');
    }
    if(stats.endless){
      const {marked,seal,targets,crack,banner}=legacyAction(model,stats,c);
      if(marked && at(c,marked))text+=' Цель печати · осталось '+stats.deep.HuntSeal.left+'.';
      if(seal)text+=' За убийство оружием печать нанесёт '+seal+' урона цели на '+key(marked)+'.';
      if(crack)text+=' При убийстве оружием останется трещина на '+crack.turns+' хода · урон '+crack.power+'.';
      if(targets.length)text+=' Молнии за шаг на новую клетку · '+targets.map(t=>key(t.enemy)+' −'+t.damage).join(' и ')+'.';
      if(p?.type==='hero' && banner?.left)text+=' Знамя · '+(banner.needed?'осталось убийств '+banner.needed:'при возвращении +'+banner.heal+' ОЗ')+'.';
    }
    if(hook)text+=' «Крюк» с этой клетки подберёт '+(hook.rune.type==='runePower'?'руну удара':'руну щита')+
      (hook.removed.length>1?', вторая погаснет.':'.');
    return `<strong>${esc(description(c))} <small>${c.x}, ${c.y}</small></strong><span>${text}</span>`;
  }

  function draw(model,skin,stats,opt){
    const {cells,field}=model, active=cells.find(c=>key(c)===opt.selected);
    return cells.map(c=>{
      const p=c.piece,t=p?.type,hero=t==='hero',n=key(c), abyss=t==='abyss';
      const target=active?.piece?.enemy?targets(active.piece,c):c.threats.length;
      const danger=field.preview?!!c.warning:c.rain||!c.blocked && target && (opt.threats||active?.piece?.enemy);
      const classes=['hex',t||'',hero?'player':'',p?.helper?'friend':'',p?.enemy?'foe':'',
        danger?'danger':'',p?.rare?'rare':'',active===c?'current':'',c.free&&opt.steps?'step':'',
        active?.piece?.area?.some(a=>at(a,c))?'blast':''].join(' ');
      const meter=opt.labels&&(hero||p?.enemy||p?.helper);
      const hp=hero?stats.currentHp:p?.hp, damage=hero?stats.melee:p?.helper?p.turn.power:p?.damage;
      const bow=p?.helper&&t==='archer';
      const badge=!p?.helper?'':t==='bjorn'?'◇ '+p.armor:t==='roger'?['I','II','III','IV','V'][p.level-1]:
        '↑'.repeat(p.turn.arrows)+'<span>'+'↑'.repeat(p.turn.limit-p.turn.arrows)+'</span>';
      const marked=stats.deep?.HuntSeal?.left && model.marked && at(model.marked,c);
      const name=description(c)+(hp?' · здоровье '+hp+' · урон '+damage:'')+
        (t==='chain'?' · урон до защиты '+p.damage:'')+
        (marked?' · Печать охоты':'')+(c.carrier?' · '+field.trial.name:'');
      const marker=c.rain?6:c.carrier?(field.trial.kind==='Hunt'?7:5):c.protected?5:null;
      const left=(51+75*c.x)/8.52,top=(72+86.6*(7.5-c.y-(c.x%2)*.5))/7.73;
      const ground=!abyss&&c.decor?sprite('DungeonDecor',c.decor.variant,3,2,'deco'):'';
      const entity=p&&!abyss?piece(p,skin,field.floor):c.exit&&opt.exit?piece({type:'exit'}):'';
      return `<button type="button" class="${classes}" data-cell="${n}" style="left:${left}%;top:${top}%;z-index:${20-c.y}"
        title="${esc(name)} (${n})" aria-label="${esc(name)} (${n})"><i class="tile"></i>${ground}<i class="tint"></i>
        ${entity?'<i class="figure">'+entity+'</i>':''}
        ${marker!==null?sprite('Legacy',marker,8,1,'deep-pin'+(c.protected?' protected':'')):''}
        ${marked?sprite('Legacy',0,8,1,'deep-pin seal'):hero&&stats.deep?.ReturnBanner?.left?sprite('Legacy',3,8,1,'deep-pin seal'):''}
        ${c.huntStep?'<i class="boss-plates">› '+c.huntStep+'</i>':''}
        ${c.warning?'<i class="boss-hit">'+c.warning.marker+' '+c.warning.power+'</i>':c.ember?'<i class="ember">◆</i>':''}
        ${p?.plates?'<i class="boss-plates">◇ '+p.plates+'</i>':''}
        ${p?.rare||p?.paired?'<i class="mark">'+(p.rare?'◆':'∞')+'</i>':''}
        ${meter&&badge?'<i class="boss-plates ally-extra">'+badge+'</i>':''}
        ${meter?'<i class="meter"><b>♥ '+hp+'</b><b>'+(bow&&!p.turn.knifeActive?'➶':'⚔')+' '+damage+'</b></i>':''}
        ${opt.coords?'<i class="coords">'+n+'</i>':''}</button>`;
    }).join('');
  }
  return {draw,analyze,summary,against,legacyAction,hunterRoute,allyAction,cryTargets,collect,hookAt,gatherAt,targets,key,portrait,axe,companion,item,sprite,outfits};
})();
