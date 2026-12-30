'use strict';
const q=s=>document.querySelector(s), mode=q('#mode'),svg=q('svg');
const labels={base:'Фон',frame:'Корпус',arch:'Арка',temple:'Храм',levels:'Уровни',heading:'Шапка',rows:'Строки',icons:'Значки',status:'Покупка',overlay:'Доп. окно',text:'Текст'};
q('#toggles').innerHTML=Object.entries(labels).map(([id,title])=>`<label><input type="checkbox" value="${id}" checked> ${title}</label>`).join('');
q('#levels').innerHTML=['0','I','II','III','IV','V'].map((n,i)=>`<button data-n="${i}">${n}</button>`).join('');
const defs=`<defs>
 <filter id="heavy" x="-35%" y="-35%" width="170%" height="180%"><feDropShadow dx="0" dy="6" stdDeviation="3" flood-color="#170808" flood-opacity=".82"/></filter>
 <filter id="small" x="-30%" y="-30%" width="165%" height="165%"><feDropShadow dx="0" dy="3" stdDeviation="2.5" flood-color="#05040f" flood-opacity=".9"/></filter>
</defs>`;
let n=3;
function paint(l){
 if(!l.id){
  const [x,y]=l.center;
  return `<text x="${x}" y="${y+l.size*.342}" class="${l.font||''}" style="font-size:${l.size}px" fill="${l.color}" stroke="${l.stroke||'none'}" stroke-width="${l.sw||0}" stroke-linejoin="round" paint-order="stroke" text-anchor="${l.anchor||'middle'}">${l.sample}</text>`;
 }
 const [x,y,w,h]=l.rect;
 const fx=l.shadow?`filter="url(#${l.shadow})"`:'';
 const m=l.mirror?`transform="translate(${x*2+w} 0) scale(-1 1)"`:'';
 return `<image data-id="${l.id}" href="${catalog.sprites[l.id].png}" x="${x}" y="${y}" width="${w}" height="${h}" preserveAspectRatio="${l.fit||'xMidYMid meet'}" ${fx} ${m}/>`;
}
function draw(){
 if(n===5&&mode.value==='confirm')mode.value='window';
 mode.querySelector('[value=confirm]').disabled=n===5;
 for(const b of q('#levels').children)b.setAttribute('aria-pressed',+b.dataset.n===n);
 const hidden=new Set([...document.querySelectorAll('#toggles input:not(:checked)')].map(e=>e.value));
 let {layers,hits}=compose(catalog,n,n,mode.value,q('#split').checked);
 layers=layers.filter(l=>!hidden.has(l.group)&&(l.id||!hidden.has('text')));
 svg.innerHTML=defs+layers.map(paint).join('')+(q('#hits').checked?hits.map(({action,rect:[x,y,w,h]})=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" stroke="#38f4da" stroke-width="3" fill="#33fac126"><title>${action}</title></rect>`).join(''):'');
 q('output').textContent=`Видимых слоёв ${layers.length}. Для проверки наведения и покупки откройте интерактивный макет.`;
}
q('#levels').onclick=e=>{if(e.target.dataset.n!=null){n=+e.target.dataset.n;draw()}};
q('#reset').onclick=()=>{
 n=3;mode.value='window';q('#split').checked=true;q('#hits').checked=false;
 for(const input of document.querySelectorAll('#toggles input'))input.checked=true;
 draw();
};
document.addEventListener('change',draw);
q('#catalog').ontoggle=()=>{
 if(!q('#catalog').open||q('#grid').children.length)return;
 q('#grid').innerHTML=Object.entries(catalog.sprites).filter(([,v])=>!v.previewOnly).sort(([a],[b])=>a.localeCompare(b)).map(([id,v])=>`<figure><img alt="" src="${v.png}"><figcaption>${id}<br>${v.width} × ${v.height}<br><a href="${v.png}">PNG</a>${v.svg?`<a href="${v.svg}">SVG</a>`:''}</figcaption></figure>`).join('');
};
draw();
