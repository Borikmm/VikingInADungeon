'use strict';

// Independent design study. No game state, persistence or network calls.
const byId = id => document.getElementById(id);
const artRoot = '../../Assets/Resources/Saga/';
const atlas = {
  thrower: ['Paths',1536,1024,1028,24,469,477],
  hero: ['Paths',1536,1024,503,12,483,489],
  archer: ['Cast',1536,1024,543,20,403,450],
  skeleton: ['Cast',1536,1024,1095,36,394,434],
  mage: ['Cast',1536,1024,573,537,364,442],
  tank: ['Tank',1254,1254,0,0,1254,1254],
  red: ['HubGoods',1024,1024,0,512,256,256],
  blue: ['HubGoods',1024,1024,256,512,256,256],
  armor: ['HubGoods',1024,1024,512,256,256,256],
  axe: ['Symbols',1024,512,256,0,256,256],
  boot: ['Symbols',1024,512,0,0,256,256],
  shield: ['Symbols',1024,512,256,256,256,256],
  sword: ['Symbols',1024,512,0,256,256,256],
  knife: ['Symbols',1024,512,512,256,256,256]
};

function art(name) {
  const [file,w,h,x,y,width,height] = atlas[name];
  return `<svg class="art" viewBox="${x} ${y} ${width} ${height}" aria-hidden="true">
    <image href="${artRoot}${file}.png" width="${w}" height="${h}"/>
  </svg>`;
}

const skills = [
  [
    ['axe','Пробой','+2 к урону, если у врага все сердца.'],
    ['armor','Второе дыхание','Потерял красное сердце? Получи одно синее.'],
    ['red','Дальний сбор','Шагни на клетку рядом с руной, чтобы забрать её.']
  ],
  [
    ['knife','Добивание','+2 к урону, если враг ранен.'],
    ['shield','Заслон','Разбили последнее синее сердце? Следующий удар врага слабее на 1.'],
    ['boot','Отход','Подобрал руну? Можешь шагнуть ещё раз до хода врагов.']
  ]
];

const pages = {
  builds: ['Два умения на вылазку',
    'Выбери по карте в каждом ряду. Умения доступны всем классам и срабатывают раз за этаж.',
    'Умение можно взять вместо обычной награды. Выбери по карте в каждом ряду или попробуй готовую пару.'],
  runes: ['Как работают руны',
    'Шагни на руну. Она сработает сама, когда наступит подходящий момент.',
    'Можно нести по две руны каждого вида. Остаток переходит на следующий этаж, даже к боссу.'],
  plates: ['Две плиты, одна руна',
    'Выбери короткий путь к защите или рискни сердцем ради сильного удара.',
    'Пара плит заменит одну руну на 11-м этаже и затем через каждые 10 этажей. При полном запасе обе останутся гореть.'],
  hook: ['Что вернётся с топором?',
    'Метатель уже бросил топор. Нажми «Ждать» и сравни два приёма одного класса.',
    'Один приём на выбор. Он срабатывает раз за бой. «Обратный бросок» можно предложить после 5-го этажа, «Крюк» — после 52-го.'],
  forge: ['Обмен в кузнице',
    'Отдай две одинаковые руны за одну другого вида. Обмен можно пропустить.',
    'С 60-го этажа, один обмен за визит в хаб. Если обе ячейки заняты, кузнец ничего не заберёт.']
};
const tactics = [
  ['Сильный удар по целой цели и ещё один по раненой. Береги их для крепких врагов.',
    'Сначала убери целого врага. Для защиты от ответа понадобится синее сердце из другой награды.',
    'Забери руну, отойди от мага и сохрани сильный удар для целого врага.'],
  ['Первое ранение даёт синее сердце. Ответь усиленным ударом по раненому врагу.',
    'Первое ранение создаёт броню. Когда она сломается, следующий удар станет слабее.',
    'Синее сердце поможет дойти до руны, а дополнительный шаг — вернуться в укрытие.'],
  ['Рискни сердцем у мага. Руна и «Добивание» вместе дадут 6 урона по раненой цели.',
    'Ищи руну щита издалека. Она поможет дольше сохранить синее сердце для «Заслона».',
    'Подбери руну с соседней клетки и вернись за пределы выстрела до хода мага.']
];
const labels = ['Два танка', 'Три удара', 'Маг и руна'];
const kinds = ['red', 'blue', 'green'];
const chosen = [0,0];
let page, example = 0, state;

function reset() {
  state = { hp:5, blue:0, red:0, ward:0, used:[false,false], attacks:0, step:0, hits:[4,4],
    nextBlock:false, choice:null, zone:false, message:'', effect:null };
  if (page === 'hook' && example===2) state.red=2;
  if (page === 'forge') {
    state.red = example === 1 ? 0 : 2;
    state.blue = example === 0 ? 0 : 2;
  }
  render();
}

function load() {
  const id = location.hash.slice(1);
  page = Object.hasOwn(pages,id) ? id : 'builds';
  example = page === 'builds' ? Math.max(0,chosen[0]) : 0;
  document.querySelectorAll('nav a').forEach(link => {
    if (link.hash === '#' + page) link.setAttribute('aria-current','page');
    else link.removeAttribute('aria-current');
  });
  const [title,sub,purpose] = pages[page];
  byId('intro').innerHTML = `<div class="badge">${page === 'runes' ? 'Уже в игре' : 'Макет для обсуждения'}</div>
    <h1>${title}</h1><p>${sub}</p>`;
  byId('purpose').innerHTML = `<strong>${page === 'runes' ? 'Запас' : 'Предложение'}</strong> · ${purpose}`;
  reset();
}

function option(key, value, caption, selected) {
  return `<button data-${key}="${value}" aria-pressed="${selected}">${caption}</button>`;
}

function skillRows() {
  return skills.map((row,tier) => `<section>
    <div class="section-label">После ${tier === 0 ? 9 : 17}-го этажа</div>
    <div class="row">${row.map(([icon,name,line],i) => {
      const current = i === chosen[tier];
      return `<button class="ability ${kinds[i]}" data-skill="${tier}-${i}" aria-pressed="${current}">
        ${art(icon)}<b>${name}</b><span>${line}</span>
        ${current ? '<span aria-hidden="true" class="check">✓</span>' : ''}</button>`;
    }).join('')}</div>
  </section>`).join('') + `<div class="presets">
    ${['Урон','Защита','Манёвр'].map((name,i) => option('pair',i,name,chosen.every(n => n===i))).join('')}${option('pair',-1,'Без умений',chosen.every(n => n===-1))}</div>`;
}

function info(icon,title,copy) {
  return `<article class="info">${art(icon)}<div><h2>${title}</h2><p class="note">${copy}</p></div></article>`;
}

function explain() {
  if (page === 'builds') return skillRows();
  if (page === 'runes') return info('red','Руна удара',
    'Следующая атака оружием нанесёт <strong>на 2 урона больше</strong>. Кулак Викинга руну не тратит.') +
    info('blue','Руна щита',
      'Следующий удар врага <strong>слабее на 1</strong>. Если щит Стража остановит весь урон, руна останется.') +
    '<p class="note">Руны лежат на полу и в ящиках. В примере нажми на руну или выбери её под полем. Попробуй оба цвета.</p>';
  if (page === 'plates') return info('blue','Ближняя плита',
    'Один шаг. Руна щита поглотит удар скелета. Ты сохранишь все сердца, но танка придётся ударить дважды.') +
    info('red','Дальняя плита',
      'Два шага. Скелет успеет ранить тебя по пути. Зато руна удара поможет убить танка с одного удара.') +
    '<p class="note"><strong>Зачем выбирать?</strong> Когда осталось одно сердце, безопаснее взять щит. Когда важна скорость, пригодится урон.</p>';
  if (page === 'hook') return info('axe','Обратный бросок',
    'На обратном пути топор задевает ближайшего к тебе врага на линии броска. Тот теряет <strong>одно сердце</strong>.') +
    info('red','Крюк',
      'Топор подхватывает <strong>одну руну</strong> со своей или соседней клетки. Если запас полон, руна остаётся на месте.') +
    '<p class="note"><strong>Что выбрать?</strong> Добить скелета сейчас или притянуть руну через врага и усилить следующую атаку?</p>';
  return info('red','Нужен сильный удар',
    'Есть две синие руны, а впереди крепкий враг. Обменяй обе на красную и нанеси <strong>4 урона вместо 2</strong>.') +
    info('blue','Осталось мало сердец',
      'Отдай две красные руны за одну синюю. Следующий удар врага станет <strong>слабее на 1</strong>.') +
    '<p class="note"><strong>Зачем обмен?</strong> Лишние находки можно превратить в то, чего не хватало. Цена выбора — один потерянный заряд.</p>';
}

// A flat-topped field. Odd columns are offset down by half a cell.
function position(x,y) {
  return `left:${1.5+x*15.25}%;top:${y*25+(x%2)*12.5}%`;
}

function piece(name,x,y,extra='',action='',title='',cap='') {
  const inside = art(name) + (cap ? '<em>'+cap+'</em>' : '');
  const attr = `class="place piece ${extra}" style="${position(x,y)}"`;
  return action ? `<button ${attr} data-act="${action}" aria-label="${title}">${inside}</button>`
    : `<div ${attr}>${inside}</div>`;
}

function scene(content, tones = {}) {
  let tiles = '';
  for (let x=0; x<6; x++) {
    for (let y=0; y<(x%2 ? 3 : 4); y++) {
      const tone = tones[x+','+y] || ((x===0 || x===5) ? 'dim' : '');
      tiles += `<div class="place tile ${tone}" style="${position(x,y)}"></div>`;
    }
  }
  const [x,y,text] = state.effect || [];
  const hit = text ? `<b class="place piece hit" style="${position(x,y)}">${text}</b>` : '';
  return `<div class="board">${tiles}${content}${hit}</div>`;
}

function stats() {
  const heart = '<i class="heart">♥</i>', ward = '<i class="heart ward">♥</i>';
  const damage = page==='hook' && !state.step ? 'Топор на поле' : art('sword')+(2+2*Number(state.red>0));
  const power = page === 'forge' ? 'Кузница' : damage;
  return `<div class="stats">
    <span>${page==='forge' ? 'Запас рун' : heart.repeat(state.hp)+ward.repeat(state.ward)}</span>
    <span>${power} ${art('red')} ${state.red} ${art('blue')} ${state.blue}</span>
  </div>`;
}

function act(key, caption) {
  return `<button class="go" data-act="${key}">${caption}</button>`;
}
const resetButton = '<button class="again" data-act="reset" title="Начать заново" aria-label="Начать заново">↻</button>';

function demo(board,defaultMessage,buttons) {
  byId('battle').innerHTML = stats()+board;
  byId('event').innerHTML = '<div>'+(state.message || defaultMessage)+'</div>';
  byId('controls').innerHTML = (buttons || act('reset','Ещё раз'))+(buttons ? resetButton : '');
}

function flags(tier,number) {
  return chosen[tier] === number && !state.used[tier];
}
function bonus(i) {
  const tier = state.hits[i] === (i===0?4:6) ? 0 : 1;
  return flags(tier,0) ? tier : -1;
}

function tanks() {
  let content = piece('hero',2,2,'hero');
  let buttons = '';
  const tones = {};
  state.hits.forEach((hp,i) => {
    if (!hp) return;
    const rank = i===0 ? 'II' : 'III';
    const cap = rank+' <i>♥</i> '+hp+'/'+(i===0?4:6);
    content += piece('tank',i?3:1,1,i?'':'mirror','hit'+i,'Ударить танка '+rank,cap);
    const tier = bonus(i);
    const preview = tier===-1 ? 2 : 4;
    buttons += act('hit'+i, 'Танк '+rank+' · −'+preview);
    if (tier!==-1) tones[i?'3,1':'1,1'] = 'target';
  });
  demo(scene(content,tones),'У тебя <b>2 урона</b>. Один танк цел, второй уже ранен. Сколько атак потребуется, чтобы победить обоих?',buttons);
}

function hitTank(i) {
  const tier = bonus(i);
  const damage = tier===-1 ? 2 : 4;
  if (tier!==-1) state.used[tier] = true;
  const hp = state.hits[i];
  state.hits[i] = Math.max(0,hp-damage);
  state.attacks++;
  state.effect = [i?3:1,1,'−'+Math.min(damage,hp)];
  const cause = tier===-1 ? 'Обычный удар' : skills[tier][0][1]+' · +2';
  const after = state.hits.some(Boolean)
    ? (state.hits[i] ? 'У танка осталось '+state.hits[i]+' сердца.' : 'Танк повержен. Ударь второго.')
    : (state.attacks===4 ? 'На обоих ушло 4 атаки.' : 'Победа за '+state.attacks+' атаки вместо 4.');
  state.message = '<b>'+cause+'.</b> '+after;
}

function defense() {
  const guard = state.nextBlock ? 'Заслон' : '';
  const board = scene(piece('hero',2,2,'hero','','',guard)+
    piece('skeleton',3,1,'',state.step<3 ? 'receive' : '','Принять удар','Урон 1'),{'2,2':'target'});
  const tip = chosen[1]===1 && chosen[0]!==1
    ? 'Для «Заслона» нужно синее сердце. Возьми «Второе дыхание» или проверь без него.'
    : 'Щит Стража уже упал. Скелет ударит три раза по 1. Без защиты у тебя останется <b>2 сердца</b>.';
  demo(board,tip,state.step===3 ? '' : act('receive','Принять удар · '+(state.step+1)+' из 3'));
}

function receive() {
  state.step++;
  if (state.nextBlock) {
    state.nextBlock = false;
    state.used[1] = true;
    state.message = '<b>Заслон.</b> Враг бьёт на 1 слабее. Урон равен нулю.';
    state.effect = [2,2,'0'];
  } else if (state.ward>0) {
    state.ward--;
    state.nextBlock = flags(1,1);
    state.message = 'Синее сердце разбито. '+(state.nextBlock ? '<b>Заслон готов.</b>' : 'Красные целы.');
    state.effect = [2,2,'−1'];
  } else {
    state.hp--;
    state.effect = [2,2,'−1'];
    if (flags(0,1)) {
      state.ward++;
      state.used[0] = true;
      state.message = '<b>Второе дыхание.</b> Потерял красное сердце и получил одно синее.';
    } else state.message = 'Удар снял одно красное сердце.';
  }
  if (state.step===3) state.message += ' Осталось <b>'+state.hp+' из 5</b>.';
}
function mage() {
  const tones = state.zone ? {'2,1':'danger','2,2':'danger'} : {};
  if (state.step===0 && !state.zone) tones['2,2']='target';
  const collected = state.red>0;
  let content = piece('mage',2,0,'mage','range','Радиус мага');
  if (!collected) content += piece('red',2,1,'collect');
  content += piece('archer',2,state.y ?? 3,'hero');
  const message = 'Нажми на мага, чтобы увидеть его дальность. Забери руну и попробуй избежать выстрела.';
  let buttons = '';
  if (!state.done) {
    if (state.canLeave) buttons = act('leave','Отойти')+act('stay','Остаться');
    else buttons = act('advance',state.step===0 ? 'Шаг к руне' : 'Встать на руну');
  }
  demo(scene(content,tones),message,buttons);
}

function fire() {
  state.hp--;
  state.effect = [2,state.y,'−1'];
  state.done = !!state.red;
  if (!state.done) {
    state.message = 'Маг попал. <b>−1 сердце.</b> До руны ещё один шаг.';
    return;
  }
  const payoff = flags(1,0) ? 'По раненой цели теперь можно нанести <b>6 урона</b> с «Добиванием».'
    : 'Следующая атака оружием сильнее на 2.';
  state.message = 'Маг попал. Ты потерял '+(state.hp===4?'одно сердце':'два сердца')+'. '+payoff;
}

function advance() {
  state.step++;
  state.y = 3-state.step;
  state.zone = true;
  if (flags(0,2) || state.y===1) {
    state.red++;
    const long = flags(0,2);
    if (long) state.used[0]=true;
    if (flags(1,2)) {
      state.canLeave=true;
      state.message = (long ? '<b>Дальний сбор.</b> Руна у тебя.' : 'Руна у тебя.')+
        ' «Отход» даёт ещё один шаг до выстрела.';
      return;
    }
  }
  fire();
}

function leave() {
  state.used[1]=true;
  state.y++;
  state.canLeave=false;
  if (state.y<=2) {
    fire();
    state.message = 'Одного шага мало. Ты всё ещё под огнём! Попробуй добавить <b>«Дальний сбор»</b>.';
  } else {
    state.message = '<b>Вне прицела!</b> Все сердца целы. Следующий выстрел Лучника нанесёт 4 урона вместо 2.';
    state.done=true;
    state.effect=[2,2,'+2'];
  }
}

function pickup(blue,x,y,action,off=false) {
  return piece(blue?'blue':'red',x,y,'collect'+(off?' still':''),action,blue?'Взять руну щита':'Взять руну удара');
}

function runes() {
  const blue = example===1;
  let content = piece('archer',state.step===0 ? 1 : 2,2,'hero');
  if (state.step===0) content+=pickup(blue,2,2,'take');
  if (state.step<2 || blue) content+=piece(blue?'skeleton':'tank',3,1,'',state.step===1?'use':'',
      blue?'Принять удар скелета':'Атаковать танка',blue?'Урон 1':'<i>♥</i> 4/4');
  const take = 'Подбери '+(blue?'синюю':'красную')+' руну. Смотри, как изменится запас над полем.';
  const buttons = [act('take','Шаг на руну'),act('use',blue?'Принять удар':'Выстрелить'), ''];
  demo(scene(content,{'2,2':state.step===0 ? 'target':''}),take,buttons[state.step]);
}

function useRune() {
  state.step=2;
  if (state.blue) {
    state.blue--;
    state.effect=[2,2,'0'];
    state.message='<b>1 − 1 = 0.</b> Сердца целы. Руна потрачена, следующий удар снова опасен.';
  } else {
    state.red--;
    state.effect=[3,1,'−4'];
    state.message='<b>2 + 2 = 4.</b> Танк повержен. Руна потрачена, урон снова равен 2.';
  }
}

function plates() {
  const blue = state.choice==='near';
  const taken = state.step>=2;
  const full = example===1;
  if (state.step>=3) {
    const alive = blue && state.step===3;
    let group = piece('hero',2,2,'hero');
    if (alive) group+=piece('tank',3,1,'','','','<i>♥</i> 2/4');
    demo(scene(group), '', alive ? act('attack','Атаковать танка') : '');
    return;
  }
  const hero = state.step===0 ? [1,2] : state.step===1 ? [2,2] : blue ? [2,3] : [3,1];
  let content = piece('hero',...hero,'hero')+piece('skeleton',3,2,'small','','','Урон 1');
  content += piece('tank',4,1,'','','','<i>♥</i> 4/4');
  if (!blue || !taken) content+=pickup(true,2,3,state.step===0?'near':'',taken);
  if (blue || !taken) content+=pickup(false,3,1,state.step===0?'far':'',taken);
  const tones = {'2,3':taken?'dim':'cool','3,1':taken?'dim':'hot','2,2':state.step===1?'target':''};
  const text = full ? 'В запасе две руны щита. Попробуй взять ещё одну, затем выбери красную.'
    : 'Скелет успеет ударить один раз. Что ценнее перед следующим боем — сердце или усиленный удар?';
  let buttons = '';
  if (!state.step) buttons=act('near','Щит · 1 шаг')+act('far','Удар · 2 шага');
  else if (state.step===1) buttons=act('reach','Шаг на красную плиту');
  else buttons=act('attack','Подойти и ударить танка');
  demo(scene(content,tones),text,buttons);
}

function choosePlate(key) {
  if (key==='near' && state.blue===2) {
    state.message='<b>Нет места.</b> Обе плиты горят. Ты можешь выбрать руну удара.';
    return;
  }
  state.choice=key;
  if (key==='near') {
    state.step=2;
    state.message='<b>Урон поглощён.</b> Синяя руна сразу потрачена, красная погасла. Проверим бой с танком.';
    state.effect=[2,3,'0'];
  } else {
    state.step=1;
    const guarded = state.blue>0;
    if (guarded) state.blue--;
    else state.hp--;
    state.effect=[2,2,guarded?'0':'−1'];
    state.message=(guarded?'Сработал щит из запаса.':'Скелет ранил тебя.')+' Ещё шаг до руны удара.';
  }
}

function plateAttack() {
  const strong = state.red>0;
  state.red=0;
  state.step++;
  state.effect=[3,1,strong?'−4':'−2'];
  state.message=strong ? '<b>Одна атака.</b> Танк повержен. Осталось сердец — '+state.hp+'.'
    : state.step===3 ? 'У танка осталось <b>2 сердца</b>. Нужен ещё удар.'
    : '<b>Две атаки.</b> Танк повержен. Все пять сердец целы.';
}

function hook() {
  let content = piece('thrower',2,3,'hero');
  if (!state.step || example!==0) content+=piece('skeleton',2,1,'small','','','<i>♥</i> 1');
  if (!state.step || example!==1) content+=pickup(false,3,0,'');
  if (!state.step) content+=piece('axe',2,0,'collect','return','Вернуть топор');
  else {
    content+=piece('axe',2,3,'returning');
    if (example===1) content+=piece('red',2,3,'caught');
  }
  demo(scene(content,{'2,0':'cool','2,1':'target','2,2':'target'}),
    'Между тобой и топором стоит скелет. Справа от топора лежит руна удара.',
    state.step ? '' : act('return','Ждать · вернуть топор'));
}

function recall() {
  state.step=1;
  if (example===0) {
    state.message = '<b>−1 сердце.</b> Скелет повержен. Руна осталась на земле.';
    state.effect = [2,1,'−1'];
  } else if (example===1) {
    state.red++;
    state.message = '<b>Крюк подхватил руну.</b> У скелета осталось сердце. Следующая атака сильнее на 2.';
  } else {
    state.message = '<b>Запас полон.</b> Вернулся только топор. Приём ещё можно применить в этом бою.';
  }
}

function forge() {
  const source = example===1?'blue':'red';
  const dest = example===1?'red':'blue';
  const offer = state.step ? art(dest) : art(source)+art(source)+' ➜ '+art(dest);
  const text = state.step ? 'Готово' : 'Обмен рун';
  const line = example===2 ? 'Оба запаса полны. Кузнец не возьмёт руны. Попробуй другой вариант.'
    : 'Проверь запас сверху. После обмена кузнец сможет помочь снова только в следующий визит.';
  const place = `<div class="exchange"><p>${text}</p>${offer}</div>`;
  demo(place,line,state.step || example===2 ? '' : act('trade','Обменять две руны'));
}

function render() {
  const scenes = {builds:labels,runes:['Руна удара','Руна щита'],plates:['Пустой запас','Две руны щита'],hook:['Обратный бросок','Крюк','Крюк · нет места'],forge:['Защита','Урон','Полный запас']};
  byId('choices').innerHTML = explain();
  if (page==='builds') {
    const tip = tactics[chosen[0]]?.[chosen[1]] || (chosen.every(n => n<0)
      ? 'Сыграй без умений, а затем сравни результат с готовой парой.'
      : 'Выбери ещё одну карту. В каждом ряду можно взять по одному умению.');
    byId('purpose').innerHTML = '<strong>Тактика</strong> · '+tip;
  }
  byId('examples').innerHTML = scenes[page].map((s,i)=>option('example',i,s,example===i)).join('');
  if (page==='plates' && !state.choice && example===1) state.blue=2;
  if (page==='builds') [tanks,defense,mage][example]();
  else ({runes,plates,hook,forge})[page]();
}

function action(key) {
  state.effect=null;
  switch (key) {
    case 'reset': return reset();
    case 'hit0': case 'hit1': hitTank(Number(key[3])); break;
    case 'receive': receive(); break;
    case 'range':
      state.zone = !state.zone;
      if (!state.step) state.message = state.zone
        ? 'Маг бьёт на <b>две клетки</b>. Красные полосы показывают опасную зону.' : '';
      break;
    case 'advance': advance(); break;
    case 'leave': leave(); break;
    case 'stay': fire(); break;
    case 'take':
      state.step=1;
      if (example===1) {
        state.blue=1;
        state.message='Руна щита в запасе. Скелет сейчас ударит на 1.';
      } else {
        state.red=1;
        state.message='Руна удара в запасе. Урон вырос <b>с 2 до 4</b> на одну атаку.';
      }
      break;
    case 'use': useRune(); break;
    case 'near': case 'far': choosePlate(key); break;
    case 'reach':
      state.step=2;
      state.red=1;
      state.message='<b>+2 к урону.</b> Синяя плита погасла. Проверим удар по танку.';
      break;
    case 'attack': plateAttack(); break;
    case 'return': recall(); break;
    case 'trade':
      state.step=1;
      state.red=example===1?1:0;
      state.blue=example===0?1:0;
      state.message='Запас обновлён. До следующего визита обмен закрыт.';
      break;
  }
  render();
}

document.addEventListener('click', event => {
  const button = event.target.closest('button');
  if (!button) return;
  const {skill,pair,example:sceneId,act:key} = button.dataset;
  if (skill) {
    const [tier,id] = skill.split('-').map(Number);
    chosen[tier] = id;
    if (chosen[0]===chosen[1]) example=id;
    reset();
  } else if (pair) {
    if (Number(pair)>=0) example=Number(pair);
    chosen.fill(Number(pair));
    reset();
  } else if (sceneId) {
    example=Number(sceneId);
    reset();
  } else if (key) action(key);
  if (event.detail===0) {
    const attribute = Object.keys(button.dataset)[0];
    const next = document.querySelector(`button[data-${attribute}="${button.dataset[attribute]}"]`) ||
      document.querySelector('#controls button');
    next?.focus({preventScroll:true});
  }
});

window.addEventListener('hashchange',load);
load();
