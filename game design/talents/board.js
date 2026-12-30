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
    if(t==='boss')return floor===20?sprite('Cast',5,3,2):sprite('Lords',floor===50?0:1,2);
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
  function analyze(field,name='Викинг'){
    const hero={...field.player,type:'hero',name};
    const pieces=[...field.objects,...field.enemies.map(p=>({...p,enemy:true})),hero];
    if(field.ally)pieces.push({...field.ally,helper:true});
    const cells=[];
    for(let y=field.height-1;y>=0;y--)for(let x=0;x<field.width;x++){
      const c={x,y};
      c.parts=pieces.filter(p=>at(p,c));
      c.piece=c.parts.at(-1);
      c.exit=!field.boss && field.exit && at(field.exit,c);
      c.decor=field.decor?.find(p=>at(p,c));
      c.blocked=c.parts.some(p=>['rock','abyss','barrel','chain','forge'].includes(p.type));
      c.threats=c.blocked?[]:field.enemies.filter(e=>targets(e,c));
      c.adjacent=Floors.distance(c,hero)===1;
      c.free=c.adjacent && !c.blocked && !c.piece?.enemy &&
        (c.piece?.helper || !['prisoner','bjorn','roger'].includes(c.piece?.type));
      cells.push(c);
    }
    return {cells,hero,field};
  }
  function description(c){
    const parts=c.parts.map(p=>(p.rare?'Редкий · ':'')+(p.name||typeNames[p.type]||p.type)+
      (p.rank?' '+roman[p.rank-1]:'')+(p.paired?' · пара':''));
    if(!c.piece && c.decor?.snow)parts.push('Снежная глыба · декор');
    if(c.exit)parts.push(typeNames.exit);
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
    const melee=stats.melee-stats.wall+wall;
    return {melee,thrown:stats.throw-stats.wall+wall,wall,behind};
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
  function summary(model,stats,id){
    const c=model.cells.find(t=>key(t)===id);
    const free=model.cells.filter(t=>t.free);
    const exposed=free.filter(t=>t.threats.length);
    const danger=model.cells.find(t=>t.piece?.type==='hero').threats;
    const info=`<b>Вариантов шага · ${free.length}</b> · под угрозой ${exposed.length} · угрожают герою ${danger.length}`;
    const fits=kind=>model.field.enemies.filter(e=>e.hp+(e.armor||0)<=against(model,stats,e)[kind]).length;
    const pulled=cryTargets(model,stats.cry);
    if(!c)return `<strong>${info}</strong><span>Одного удара хватит на ${fits('melee')} из ${model.field.enemies.length}${stats.canThrow?', броска — на '+fits('thrown'):''}. Выберите цель для расчёта.</span>`;
    const p=c.piece;
    let text='';
    if(p?.enemy){
      const kind=p.type==='mage'?'magic':p.type==='archer'?'ranged':'melee';
      const hit=stats.receive(p.damage,kind,Floors.distance(c,model.hero));
      const {melee,wall,behind}=against(model,stats,p);
      const actual=Math.max(0,melee-(p.armor||0));
      const spill=stats.splitDamage(p.hp+(p.armor||0),'melee',behind,melee);
      text=`ОЗ ${p.hp} · до героя ${Floors.distance(c,model.hero)} кл. · первый удар топором −${actual}`;
      if(wall)text+=' · «Удар о стену» +'+wall;
      if(pulled.some(t=>at(t,p)))text+=' · клич притянет'+(stats.cry.stun?' и оглушит':'');
      if(stats.pressRank&&actual<p.hp)text+=' · если взмах убьёт вторую цель, «Дожим» +'+stats.pressDamage(actual)+
        (stats.pressRank===3&&actual+stats.pressDamage(actual)<p.hp?' и оглушение':'');
      if(spill)text+=' · «Раскол» до '+spill;
      text+=`. Удар врага на ${p.damage} → −${hit.red} ОЗ`+(hit.blue?', −'+hit.blue+' брони':'');
      if(hit.afterGrit>stats.grit)text+=' · после удара «Задор» +'+hit.afterGrit;
      if(hit.skipsTurn)text+=' · оглушён, пропускает ход';
      if(hit.blocked)text+=' · блок '+hit.blocked;
      if(hit.counter||hit.thorns)text+=' · в ответ '+(hit.counter+hit.thorns);
      if(hit.saved)text+=' · «Обман смерти» вернёт '+hit.afterHp+' ОЗ и защитит до хода героя · снова на этаже '+hit.conditions.cheatReadyFloor;
      const thunder=stats.thunder(p);
      if(thunder.used)text+=' · «Гнев Тора» −'+thunder.damage+' ОЗ без расхода хода, останется зарядов '+thunder.left;
      if(stats.thor&&p.type==='boss')text+=' · «Гнев Тора» не действует на босса';
      if(p.phase)text+=' · пороги фаз '+p.phase.shield+' / '+p.phase.fury;
      if(p.chargedDamage)text+=' · после замаха '+p.chargedDamage;
      if(p.firstShots)text+=' · первых выстрелов '+p.firstShots;
      if(p.steps)text+=' · шагов '+p.steps;
      if(p.armor)text+=' · броня '+p.armor;
      if(p.leech)text+=' · лечение '+p.leech;
      if(p.boneRange)text+=' · бросок кости до '+p.boneRange+' кл.';
      if(p.type==='hound')text+=' · зона прицеливания до рывка';
      if(p.push)text+=' · толчок '+p.push+' кл.';
    }else if(p?.helper){
      text=`Уровень ${p.level} · ОЗ ${p.hp} · урон ${p.damage} · броня ${p.armor}`;
    }else if(p?.type==='hero')text=info;
    else if(p?.type==='chain')text='Красным отмечена область падения. Клеток в зоне · '+p.area.length+' · урон '+p.damage+'.';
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
    if(hook)text+=' «Крюк» с этой клетки подберёт '+(hook.rune.type==='runePower'?'руну удара':'руну щита')+
      (hook.removed.length>1?', вторая погаснет.':'.');
    return `<strong>${esc(description(c))} <small>${c.x}, ${c.y}</small></strong><span>${text}</span>`;
  }

  function draw(model,skin,stats,opt){
    const {cells,field}=model, active=cells.find(c=>key(c)===opt.selected);
    return cells.map(c=>{
      const p=c.piece,t=p?.type,hero=t==='hero',n=key(c), abyss=t==='abyss';
      const target=active?.piece?.enemy?targets(active.piece,c):c.threats.length;
      const danger=!c.blocked && target && (opt.threats||active?.piece?.enemy);
      const classes=['hex',t||'',hero?'player':'',p?.helper?'friend':'',p?.enemy?'foe':'',
        danger?'danger':'',p?.rare?'rare':'',active===c?'current':'',c.free&&opt.steps?'step':'',
        active?.piece?.area?.some(a=>at(a,c))?'blast':''].join(' ');
      const meter=opt.labels&&(hero||p?.enemy||p?.helper);
      const hp=hero?stats.currentHp:p?.hp, damage=hero?stats.melee:p?.damage;
      const name=description(c)+(hp?' · здоровье '+hp+' · урон '+damage:'');
      const left=(51+75*c.x)/8.52,top=(72+86.6*(7.5-c.y-(c.x%2)*.5))/7.73;
      const ground=!abyss&&c.decor&&!c.decor.snow?sprite('DungeonDecor',c.decor.variant,3,2,'deco'):'';
      const entity=p&&!abyss?piece(p,skin,field.floor):c.exit&&opt.exit?piece({type:'exit'}):'';
      return `<button type="button" class="${classes}" data-cell="${n}" style="left:${left}%;top:${top}%;z-index:${20-c.y}"
        title="${esc(name)} (${n})" aria-label="${esc(name)} (${n})"><i class="tile"></i>${ground}<i class="tint"></i>
        ${entity?'<i class="figure">'+entity+'</i>':''}
        ${!p&&c.decor?.snow?'<i class="snow-boulder" aria-hidden="true">❄</i>':''}
        ${p?.rare||p?.paired?'<i class="mark">'+(p.rare?'◆':'∞')+'</i>':''}
        ${meter?'<i class="meter"><b>♥ '+hp+'</b><b>⚔ '+damage+'</b></i>':''}
        ${opt.coords?'<i class="coords">'+n+'</i>':''}</button>`;
    }).join('');
  }
  return {draw,analyze,summary,against,cryTargets,collect,hookAt,gatherAt,targets,key,portrait,axe,companion,item,sprite,outfits};
})();
