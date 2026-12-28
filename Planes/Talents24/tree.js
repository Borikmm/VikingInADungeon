(() => {
  'use strict';
  const { paths, talents } = window.TALENTS;
  const byId = id => document.getElementById(id);
  const tree = byId('tree');
  const panel = byId('details');
  const nav = byId('paths');
  const query = byId('query');
  const mobile = matchMedia('(max-width: 860px)');
  const pathOf = id => paths.find(path => path.id === id);
  const firstIn = id => talents.find(t => t.path === id);
  const portraits = { Berserker: 1, Guardian: 2, Thrower: 3, Sniper: 4, Scout: 5 };
  const roman = ['I', 'II', 'III', 'IV'];
  const normalize = value => value.toLocaleLowerCase('ru').replaceAll('ё', 'е').trim();
  const search = new Map(talents.map(t => [t.id, normalize([t.name, t.id, pathOf(t.path)?.name ?? 'общие',
    ...t.ranks.flatMap(r => [r.effect, r.description, r.technical])].join(' '))]));
  let path, talent, rank;
  function element(tag, style, text) {
    const node = document.createElement(tag);
    if (style) node.className = style;
    if (text) node.textContent = text;
    return node;
  }
  function button(style, text, click) {
    const btn = element('button', style, text);
    btn.addEventListener('click', click);
    return btn;
  }
  function sprite(t) {
    const icon = element('i', 'icon');
    icon.style.setProperty('--x', t.icon % 8);
    icon.style.setProperty('--y', Math.floor(t.icon / 8));
    icon.setAttribute('aria-hidden', 'true');
    return icon;
  }
  function highlight(node, text) {
    for (const token of text.split(/([+−]?\d+(?:–\d+)?(?:-й)?)/)) {
      if (token) node.append(/\d/.test(token) ? element('strong', '', token) : token);
    }
  }

  for (const p of paths) {
    const tab = button('path', '', () => {
      query.value = '';
      select(p, firstIn(p.id), 1);
      drawTree();
    });
    tab.dataset.path = p.id;
    tab.setAttribute('aria-label', p.hero + ' · ' + p.name);
    const portrait = element('i', 'portrait');
    const index = portraits[p.id];
    portrait.style.backgroundPosition = [0, 50, 100][index % 3] + '% ' + (index < 3 ? 0 : 100) + '%';
    const label = element('span', 'caption');
    label.append(element('small', '', p.hero), element('b', '', p.name));
    tab.append(portrait, label);
    nav.append(tab);
  }

  function node(t) {
    const btn = button('node', '', () => {
      select(pathOf(t.path) || path, t, 1);
      if (mobile.matches) {
        panel.querySelector('h2').focus({ preventScroll: true });
        panel.scrollIntoView({ block: 'start' });
      } else if (panel.getBoundingClientRect().top < 0) panel.scrollIntoView({ block: 'start' });
    });
    btn.dataset.id = t.id;
    btn.setAttribute('aria-label', t.name);
    const ring = element('span', 'ring');
    ring.append(sprite(t));
    const pips = element('span', 'pips');
    pips.setAttribute('aria-label', 'Максимальный ранг ' + t.ranks.length);
    for (const r of t.ranks) pips.append(element('i'));
    btn.append(ring, element('span', 'name', t.name), pips);
    if (t.excluded.includes(path.id)) btn.append(element('span', 'limited', 'До выбора пути'));
    return btn;
  }
  function branch(title, items, note = '') {
    if (!items.length) return;
    const branch = element('section', 'branch');
    const heading = element('h3', '', title);
    if (note) heading.append(element('span', 'note', note));
    const nodes = element('div', 'nodes');
    nodes.style.setProperty('--count', items.length);
    nodes.append(...items.map(node));
    branch.append(heading, nodes);
    tree.append(branch);
  }
  function drawTree() {
    tree.replaceChildren();
    const term = normalize(query.value);
    if (term) {
      const results = talents.filter(t => search.get(t.id).includes(term));
      const count = element('h2', 'results', 'Найдено талантов · ' + results.length);
      count.setAttribute('role', 'status');
      tree.append(count, button('reset', 'Очистить поиск', () => {
        query.value = '';
        drawTree();
        query.focus();
      }));
      for (const p of paths) branch(p.hero + ' · ' + p.name, results.filter(t => t.path === p.id));
      branch('Общие таланты', results.filter(t => t.path === 'None'));
    } else {
      const intro = element('div', 'intro');
      const heading = element('div', 'path-title');
      heading.append(element('h2', '', path.name), element('span', 'bonus', path.effect));
      intro.append(heading, element('p', '', path.description));
      if (path.warning) intro.append(element('p', 'warning', path.warning));
      tree.append(intro);
      const group = (p, g) => talents.filter(t => t.path === p && t.group === g);
      branch('Таланты пути', group(path.id, 0));
      branch('Возврат топора', group(path.id, 3), 'один из двух');
      const shared = group('None', 0);
      branch('Общие таланты', shared.slice(0, 6), 'для обоих героев');
      branch('', shared.slice(6));
      branch('С 9-го этажа', group('None', 1), 'один из трёх');
      branch('С 17-го этажа', group('None', 2), 'один из трёх');
    }
    markActive();
  }

  function markActive() {
    for (const tab of nav.children) tab.setAttribute('aria-pressed', tab.dataset.path === path.id);
    for (const btn of tree.querySelectorAll('.node')) {
      const active = btn.dataset.id === talent.id;
      btn.setAttribute('aria-pressed', active);
      [...btn.querySelectorAll('.pips i')].forEach((pip, i) => pip.classList.toggle('filled', active && i < rank));
    }
  }
  function details() {
    const card = talent.ranks[rank - 1];
    const open = panel.querySelector('details')?.open || false;
    const fragment = byId('card').content.cloneNode(true);
    const field = name => fragment.querySelector('.' + name);
    field('back').onclick = () => {
      const target = tree.querySelector('[aria-pressed=true]') || query;
      target.focus({ preventScroll: true });
      target.scrollIntoView({ block: 'center' });
    };
    field('crest').append(sprite(talent));
    panel.dataset.rarity = card.rarity;
    field('rarity').textContent = card.rarity;
    fragment.querySelector('h2').textContent = talent.name;
    field('origin').textContent = talent.path === 'None' ? 'Общий талант' : path.hero + ' · ' + path.name;
    talent.ranks.forEach((item, index) => {
      const value = index + 1;
      const btn = button('rank', roman[index] || value, () => {
        select(path, talent, value);
        panel.querySelector('[aria-pressed=true]').focus({ preventScroll: true });
      });
      btn.setAttribute('aria-label', 'Ранг ' + value);
      btn.setAttribute('aria-pressed', value === rank);
      field('rank-bar').append(btn);
    });
    field('effect').textContent = card.effect;
    highlight(field('description'), card.description);
    if (!card.duration.startsWith('Уровень')) field('duration').textContent = card.duration;
    const requirement = field('conditions');
    requirement.textContent = talent.requirement;
    for (const excluded of talent.excluded) {
      const except = element('span', 'warning',
        'После выбора пути «' + pathOf(excluded).name + '» этот талант больше не выпадает. Уже полученный ранг сохраняется.');
      requirement.append(except);
    }
    highlight(field('technical'), card.technical);
    field('weight').textContent = 'Вес в подборе талантов — ' + card.weight + '. Шанс зависит от остальных доступных карт.';
    fragment.querySelector('details').open = open;
    panel.replaceChildren(fragment);
    panel.scrollTop = 0;
  }
  function select(p, t, value) {
    path = p;
    talent = t;
    rank = value;
    markActive();
    details();
    const hash = '#' + [p.id, t.id, value].join('/');
    if (location.hash !== hash) history.replaceState(null, '', hash);
    document.title = t.name + ' · ' + p.name + ' · Древо талантов';
  }
  function restore() {
    const [branch, id, value] = location.hash.slice(1).split('/');
    const t = talents.find(t => t.id === id);
    const p = pathOf(t?.path) || pathOf(branch) || paths[0];
    const item = t || firstIn(p.id);
    const level = Number(value);
    select(p, item, Number.isInteger(level) && level > 0 && level <= item.ranks.length ? level : 1);
    drawTree();
  }
  query.addEventListener('input', drawTree);
  document.addEventListener('keydown', e => {
    if (e.key === '/' && e.target !== query && !e.ctrlKey && !e.metaKey) {
      e.preventDefault();
      query.focus();
    }
    if (e.key === 'Escape' && query.value) {
      query.value = '';
      drawTree();
    }
  });
  window.addEventListener('hashchange', restore);
  restore();
})();
