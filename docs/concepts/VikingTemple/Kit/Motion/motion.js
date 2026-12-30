'use strict';
const byId = id => document.getElementById(id);
const seek = byId('seek');
const mode = byId('mode');
const target = byId('target');
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let spec = JSON.parse(byId('preset').textContent);
let clips = [];
let frame, lastTime, cursor;
const show = (id, value) => byId(id).setAttribute('visibility', value ? 'visible' : 'hidden');

function sprite(node, src, x, y, width, height, fit = 'none') {
  node.setAttribute('href', src);
  node.setAttribute('preserveAspectRatio', fit);
  for (const [k,v] of Object.entries({x,y,width,height})) node.setAttribute(k,v);
}

function temple(id, item) {
  const {base:[x,y], height, widthFactor, ground, fit} = spec.building;
  const h = height * item.size;
  const w = h * widthFactor;
  const [shadow, facade] = byId(id).children;
  const gw = h * ground.widthFactor, gh = h * ground.heightFactor;
  sprite(shadow, ground.asset, x-gw/2, y+ground.offsetY-gh/2, gw, gh);
  sprite(facade, item.art, x-w/2, y-h, w, h, fit);
}

function createClip(track) {
  const node = byId(track.id);
  node.style.transformOrigin = track.pivot.map(n => n+'px').join(' ');
  // An absent property continues interpolating between its own adjacent keys.
  const keyframes = track.keys.map(key => {
    const k = {offset:key.at, easing:'cubic-bezier('+track.bezier.join(',')+')'};
    if ('scale' in key) k.transform = 'scale('+key.scale+')';
    if ('opacity' in key) k.opacity = key.opacity;
    if ('brightness' in key) k.filter = 'brightness('+key.brightness+')';
    return k;
  });
  const animation = node.animate(keyframes, {duration:track.durationMs,delay:track.startMs,fill:'both'});
  animation.pause();
  return animation;
}

function prepare() {
  const level = Number(target.value);
  const next = spec.items[level];
  const {dx,dy,blur,color,opacity} = spec.building.shadow;
  for (const [key,val] of Object.entries({dx,dy,stdDeviation:blur,'flood-color':color,'flood-opacity':opacity})) {
    byId('drop').setAttribute(key,val);
  }
  byId('hub').setAttribute('href',spec.hub);
  byId('shade').setAttribute('fill',spec.shade);
  byId('money').textContent = next.wallet[0];
  byId('gemsCount').textContent = next.wallet[1];
  byId('result').setAttribute('href',next.window);
  temple('old',spec.items[level-1]);
  temple('raise',next);
  for (const [id,fx] of [['light',spec.effects.glow],['scatter',spec.effects.sparks]]) {
    const [x,y] = fx.center;
    const [w,h] = fx.size;
    sprite(byId(id),fx.asset,x-w/2,y-h/2,w,h);
  }
  clips.forEach(c => c.cancel());
  clips = spec.tracks.map(createClip);
  const track = spec.tracks.find(t => t.id === mode.value);
  seek.max = track ? track.startMs + track.durationMs : spec.durationMs;
  const zoom = mode.value === 'raise' ? 'translate(960 540) scale(2.5) translate(-960 -607)'
    : 'translate(960 540) scale(1.52) translate(-960 -705)';
  byId('actors').setAttribute('transform',track ? zoom : '');
}

function draw(ms) {
  cursor = Math.max(0, Math.min(ms, Number(seek.max)));
  seek.value = cursor;
  const scene = mode.value === 'all';
  const after = scene && cursor >= spec.durationMs;
  const before = cursor < spec.swapMs;
  const active = id => !after && (scene || mode.value === id);
  show('square',scene && !after);
  show('result',after);
  show('old',active('raise') && before);
  show('raise',active('raise') && !before);
  show('light',active('light') && !before);
  show('scatter',active('scatter') && !before);
  clips.forEach(c => {c.currentTime = cursor;});
  let label = after ? 'Окно храма' : before ? 'Прежний облик' : 'Новый облик';
  if (!scene) label = mode.selectedOptions[0].textContent;
  byId('phase').textContent = label;
  byId('time').textContent = Number(cursor.toFixed(1)).toLocaleString('ru-RU')+' / '+Number(seek.max).toLocaleString('ru-RU')+' мс';
}

function pause() {
  cancelAnimationFrame(frame);
  frame = lastTime = undefined;
  byId('play').textContent = 'Пуск';
}

function advance(now) {
  const next = cursor + (now-(lastTime ?? now)) * Number(byId('speed').value);
  lastTime = now;
  const end = Number(seek.max);
  if (next >= end && !byId('loop').checked) {
    draw(end);
    pause();
    return;
  }
  // Hold the final frame briefly between repetitions, outside the actual clip.
  draw(next >= end + 650 ? 0 : next);
  cursor = next >= end + 650 ? 0 : next;
  frame = requestAnimationFrame(advance);
}

function play(fromStart) {
  pause();
  if (fromStart || cursor >= Number(seek.max)) draw(0);
  byId('play').textContent = 'Пауза';
  frame = requestAnimationFrame(advance);
}

function refresh() {
  pause();
  prepare();
  const track = spec.tracks.find(t => t.id === mode.value) || spec.tracks[0];
  draw(reduce.matches && mode.value === 'all' ? spec.durationMs : track.startMs + track.durationMs * track.keys[1].at);
}

byId('restart').onclick = () => play(true);
byId('play').onclick = () => frame === undefined ? play(false) : pause();
byId('load').onclick = () => byId('file').click();
byId('file').onchange = async event => {
  const file = event.target.files[0];
  if (!file) return;
  const previous = spec;
  try {
    const incoming = JSON.parse(await file.text());
    if (incoming.id !== 'UI-08' || incoming.items.length !== 6 ||
        incoming.tracks.map(t=>t.id).join() !== 'raise,light,scatter') throw Error('UI-08');
    spec = incoming;
    refresh();
    byId('status').textContent = 'Загружен '+file.name;
  } catch {
    spec = previous;
    refresh();
    byId('status').textContent = 'Не удалось прочитать параметры UI-08.';
  }
  event.target.value = '';
};
seek.oninput = () => { pause(); draw(Number(seek.value)); };
mode.onchange = target.onchange = refresh;
document.addEventListener('visibilitychange',() => {if (document.hidden) pause();});
refresh();
