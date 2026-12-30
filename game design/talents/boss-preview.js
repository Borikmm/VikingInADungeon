'use strict';

// Снимок одного объявленного приёма. Выбор клетки показывает исход уклонения,
// но не списывает HP и не запускает следующий ответ босса.
const BossPreview = (() => {
  const {distance,neighbors} = Floors;
  const id = c => 11*c.y+c.x;
  const cell = i => ({x:i%11,y:Math.floor(i/11)});
  const same = (a,b) => !!a && !!b && id(a)===id(b);
  const has = (list,p) => list.some(c=>same(c,p));
  const inside = c => c && c.x>=0 && c.x<11 && c.y>=0 && c.y<8;
  const clamp = (n,min,max) => Math.max(min,Math.min(max,n));
  function step({x,y},d) {
    const up=y+(x&1);
    const [a,b]=[[x,y+1],[x+1,up],[x+1,up-1],[x,y-1],[x-1,up-1],[x-1,up]][d];
    const c={x:a,y:b};
    return inside(c)?c:null;
  }

  function lane(from,to,blocked,exits) {
    const dist=new Map([[id(to),0]]),queue=[to];
    for(let i=0;i<queue.length && !dist.has(id(from));i++){
      for(const c of neighbors(queue[i])){
        if(dist.has(id(c))||has(blocked,c))continue;
        queue.push(c);
        dist.set(id(c),dist.get(id(queue[i]))+1);
      }
    }
    if(!dist.has(id(from)) || same(from,to))return [];
    const path=[];
    let at=from,last=from;
    const sole=c=>exits.length===1 && same(exits[0],c);
    while(!same(at,to)){
      last=at;
      at=neighbors(last).filter(c=>dist.get(id(c))===dist.get(id(last))-1)
        .sort((a,b)=>sole(a)-sole(b)||id(a)-id(b))[0];
      path.push(at);
    }
    if(exits.every(c=>has(path,c)))return [];
    for(let d=0;d<6;d++){
      if(!same(step(last,d),to))continue;
      const next=step(to,d);
      if(next && exits.some(c=>!same(c,next)&&!has(path,c)))path.push(next);
      break;
    }
    return path;
  }

  function swing(boss,hero) {
    const dx=(hero.x-boss.x)*Math.sqrt(3),dy=2*(hero.y-boss.y)+(hero.x&1)-(boss.x&1);
    const sector=(12+Math.round(Math.atan2(dy,dx)*6/Math.PI))%12;
    const dirs=[[0,3],[5,3],[5,2],[1,2,4,5],[4,1],[1,3],[0,3],[0,2],[5,2],[1,2,4,5],[4,1],[0,4]];
    return [hero,...dirs[sector].map(d=>step(hero,d)).filter(c=>c&&!same(c,boss))];
  }

  function preview(field,opt={}) {
    if(!field.boss || field.preview)return field.preview;
    const {floor,objects,enemies,ally}=field;
    const boss=enemies[0],p=boss.phase;
    const hp=clamp(Number(opt.hp)||boss.maxHp,1,boss.maxHp);
    const split=floor===100&&hp<=p.split;
    const phase=hp<=p.fury?3:hp<=p.shield?2:1;
    const levels=[boss.maxHp,p.shield,p.fury,...(p.split?[p.split]:[])];
    const names=floor===20?['Преследование','Защита','Ярость']:
      floor===50?['Ледокол','Панцирь','Бешенство']:['Пробуждение','Корона','Рагнарёк','Раскол души'];
    const b={hp,phase,levels,names,split,maxArmor:phase===2?p.armor||0:0,areas:[],trail:[]};
    field.preview=b;
    if(floor===50)field.objects=objects.filter(o=>!((opt.broken||0)&(1<<o.variant)));
    const occupied=c=>has(field.objects,c)||same(c,ally);
    const newBoss=inside(opt.boss)&&!occupied(opt.boss)?opt.boss:boss;
    if(inside(opt.hero)&&!occupied(opt.hero)&&!same(opt.hero,newBoss))field.player={x:opt.hero.x,y:opt.hero.y};
    const hero=field.player;
    if(!same(newBoss,hero))Object.assign(boss,{x:newBoss.x,y:newBoss.y});
    const free=c=>!occupied(c)&&!has(enemies,c);
    const exits=neighbors(hero).filter(free).sort((a,b)=>id(a)-id(b));
    boss.hp=hp;
    boss.plates=clamp(opt.plates??b.maxArmor,0,b.maxArmor);
    boss.absorb=!boss.plates?0:p.absorb||Infinity;
    boss.damage=phase===1?boss.damage:phase===2?p.tankDamage:p.killerDamage;
    let crown=boss;
    if(split){
      boss.hp=Math.ceil(hp/2);
      boss.maxHp=p.split/2;
      boss.role='axe';
      boss.name='Секира';
      crown=null;
      if(hp>1){
        const choices=Array.from({length:88},(_,i)=>cell(i))
          .filter(c=>free(c)&&!same(c,hero)&&!(exits.length===1&&same(exits[0],c)));
        const pos=choices.sort((a,b)=>distance(a,boss)-distance(b,boss)||
          distance(a,hero)-distance(b,hero)||id(a)-id(b))[0];
        crown={...boss,...pos,hp:Math.floor(hp/2),role:'crown',name:'Корона'};
        enemies.push(crown);
        const index=exits.findIndex(c=>same(c,crown));
        if(index!==-1)exits.splice(index,1);
      }
    }

    const open=zones=>exits.some(c=>!has(zones,c));
    const safe=zones=>{
      if(open(zones))return zones;
      return zones.filter(c=>!same(c,exits[0]||hero));
    };
    function area(source,power,zones,marker='×'){
      for(const c of zones){
        const i=b.areas.findIndex(a=>same(a,c));
        if(i!==-1)b.areas.splice(i,1);
        b.areas.push({x:c.x,y:c.y,source,power,marker});
      }
    }
    const distanceToHero=distance(boss,hero);
    const move=distanceToHero===1?'Удар секирой':floor===50?'Осколок':phase===3?'Бросок':'Сближение';
    const ordinary=['ordinary',move];
    if(floor===20)b.moves=phase===1?[ordinary]:phase===2?[['shield','Щитовой удар'],ordinary]:[['fury','Мощный удар'],ordinary];
    if(floor===50){
      b.moves=[['ram','Таран'],ordinary];
      if(phase===1&&distanceToHero>p.firstRange)b.moves.unshift(['step','Сближение']);
    }
    if(floor===100){
      b.moves=[['strip','Раскол']];
      if(phase===3&&!split)b.moves.push(['second','Второй раскол']);
      b.moves.push(['trail','Тлеющий след']);
      if(!split)b.moves.push(['jump','Прыжок и эхо'],['chase','Преследование']);
      else b.moves.push(['echo',crown?'Эхо и лучи':'Эхо']);
      if(phase>1&&crown)b.moves.push(['rays','Первая волна'],['rotate','Поворот лучей']);
    }
    const [action,name]=b.moves.find(([key])=>key===opt.action)||b.moves[0];
    b.action=action;
    b.name=name;
    const normal=()=>{
      if(distanceToHero===1||floor===50 || phase===3&&distanceToHero>=p.throw)
        area(boss,boss.damage,[hero]);
      else b.note='Страж сделает шаг без удара.';
    };
    if(action==='ordinary')normal();
    if(action==='shield'){
      area(boss,p.shieldDamage,[hero]);
      b.note='При промахе Страж сблизится'+(boss.plates?' и потеряет один щит':'')+'.';
    }
    if(action==='fury'){
      area(boss,p.slamDamage,safe(swing(boss,hero)));
      b.note='Затем обычных атак · '+p.interval+'.';
    }
    if(action==='step')b.note='Ярл пройдёт одну клетку. Первый замах с расстояния до '+p.firstRange+'.';
    if(action==='ram'){
      const path=lane(boss,hero,field.objects,exits);
      b.lane=path;
      if(path.length){
        area(boss,p['ram'+phase],path);
        b.rock=field.objects.find(o=>same(o,path.at(-1)));
        b.note='Таранов в серии · '+p['count'+phase]+', затем обычных атак · '+p.interval+'.';
        if(opt.rooted)b.note='Ледяная волна по всей полосе. Ярл останется на месте.';
        else if(has(path,ally)){
          const stop=path.findIndex(c=>same(c,ally));
          for(const cell of b.areas.slice(stop))cell.stopped=true;
          b.note='Спутник остановит таран перед своей клеткой.';
        }else if(b.rock){
          b.note='Если уйти с полосы, Ярл разобьёт глыбу и потеряет '+
            (boss.plates?'пластин · '+Math.min(boss.plates,p.crashArmor):p.crashDamage+' ОЗ')+'.';
        }
      }else{
        b.note='Нет безопасной полосы. Ярл проведёт обычную атаку.';
        normal();
      }
    }
    if(floor!==100)return b;

    const strip=(target,except=-1)=>[0,1,2].filter(axis=>axis!==except)
      .map(axis=>({axis,cells:[target,step(target,axis),step(target,axis+3)].filter(c=>c&&!has(enemies,c))}))
      .sort((a,b)=>open(b.cells)-open(a.cells)||b.cells.length-a.cells.length||a.axis-b.axis)[0];
    const anchor=inside(opt.anchor)&&!has(enemies,opt.anchor)?opt.anchor:hero;
    const first=strip(action==='strip'?hero:anchor);
    const second=strip(hero,first.axis);
    const double=!split&&phase===3;
    b.anchor=anchor;
    if(action==='strip'||action==='second'){
      if(action==='second')b.trail=safe(first.cells);
      area(boss,boss.damage,safe(action==='strip'?first.cells:second.cells));
      return b;
    }
    if(['trail','jump','echo'].includes(action)){
      b.trail=safe(first.cells);
      if(double)b.trail.push(...safe(second.cells).filter(c=>!has(b.trail,c)));
    }
    if(action==='trail')b.note='Тлеющие клетки безопасны до предупреждения об эхе.';
    if(action==='jump'||action==='chase'){
      const zone=safe([hero,...b.trail]);
      area(boss,p.echoDamage,b.trail.filter(c=>has(zone,c)));
      if(has(zone,hero))area(boss,p.jumpDamage,[hero],'◎');
      if(opt.rooted)b.note='Владыка обездвижен. Ударит волной без приземления.';
      else if(has(b.trail,hero))b.note='Если уйти с прицела, Владыка потеряет '+p.trapDamage+' ОЗ.';
      else b.note='При прямом попадании Владыка сразу прицелится снова.';
    }
    if(['rays','rotate','echo'].includes(action)){
      const rays=offset=>{
        const cells=[];
        for(let d=offset;d<6;d+=2){
          let c=crown;
          while((c=step(c,d)))cells.push(c);
        }
        return cells;
      };
      let beam=[];
      if(crown){
        const choices=[rays(0),rays(1)].sort((left,right)=>open([...right,...b.trail])-open([...left,...b.trail])||
          has(right,hero)-has(left,hero));
        beam=choices[action==='rotate'?1:0];
      }
      const union=safe([...beam,...b.trail]);
      // Write the crown last. A crossing is a single hit owned by the crown.
      area(boss,p.echoDamage,b.trail.filter(c=>has(union,c)));
      if(crown)area(crown,p.rayDamage,beam.filter(c=>has(union,c)));
      if(action==='echo'&&crown)b.note='На пересечении с эхом бьёт только Корона.';
    }
    return b;
  }

  return {preview};
})();
