'use strict';
const $ = s=>document.querySelector(s);
const refs = {coin:'../HubInventory/Banners/Icons/coin.png',gem:'../Tooltips/Forge/PNG/wallet/gem.png'};
const asset = name => window.art?.[name] || refs[name] || 'Art/'+name+(["sun","square","hall"].includes(name)?'.webp':'.png');
const gifts = [
 {name:'Щедрая награда', icon:'cards', price:[500,0],
  lines:['В каждой раздаче наград','на одну карту больше.']},
 {name:'Новый выбор', icon:'reroll', price:[900,2],
  lines:['Раз за вылазку можно перебросить','весь набор случайных карт.']},
 {name:'Обман смерти', icon:'cheat-death', price:[1500,4],
  lines:['Открывает талант «Обман смерти».','Он спасает тебя от гибели.','Ищи его среди наград.']},
 {name:'Гнев Тора', icon:'thunder', price:[2400,7],
  lines:['В каждой вылазке можешь трижды','ударить врага молнией.']},
 {name:'Мощь храма', icon:'blessings', price:[4000,12],
  lines:['Усиливает все предыдущие','дары храма.']}
];
const roman=['0','I','II','III','IV','V'];
let level=3,scene='temple',dialog=0,boost=false,busy=false,timer,toast='',toastTimer;
const stage=$('#stage');
const paint=s=>s && s[0]==='@'?`url(#${s.slice(1)})`:s;
const group=(inner,x=0,y=0,attr='')=>`<g transform="translate(${x} ${y})" ${attr}>${inner}</g>`;
const rect=(x,y,w,h,fill,r=0,stroke='none',sw=0,attr='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${paint(fill)}" stroke="${paint(stroke)}" stroke-width="${sw}" ${attr}/>`;
const path=(d,fill,stroke='none',sw=0,attr='')=>`<path d="${d}" fill="${paint(fill)}" stroke="${paint(stroke)}" stroke-width="${sw}" stroke-linejoin="round" ${attr}/>`;
const ring=(x,y,r,fill,stroke='none',sw=0,attr='')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${paint(fill)}" stroke="${paint(stroke)}" stroke-width="${sw}" ${attr}/>`;
const text=(x,y,label,size=34,fill='#fff3d4',anchor='middle',style='',stroke='none',sw=0)=>`<text class="${style}" text-anchor="${anchor}" x="${x}" y="${y+size*.342}" font-size="${size}" fill="${paint(fill)}" stroke="${stroke}" stroke-width="${sw}" paint-order="stroke" stroke-linejoin="round">${label}</text>`;
const img=(name,x,y,w,h,opt='',aspect='xMidYMid meet')=>`<image href="${asset(name)}" x="${x}" y="${y}" width="${w}" height="${h}" preserveAspectRatio="${aspect}" ${opt}/>`;
const hit=(act,label,layer)=>`<g role="button" aria-label="${label}" ${dialog&&!act.startsWith('dialog')||busy?'':`tabindex="0" data-act="${act}"`}>${layer}</g>`;
const a=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('');
const cut=(x,y,w,h,r=22)=>`M${x+r},${y}h${w-2*r}l${r},${r}v${h-2*r}l${-r},${r}h${-w+2*r}l${-r},${-r}v${-h+2*r}Z`;
const number=n=>String(n).replace(/\B(?=(\d{3})+(?!\d))/g,' ');
function walletValues(){
 return gifts.slice(0,level).reduce(([g,c],v)=>[g-v.price[0],c-v.price[1]],[11000,32]);
}
function defs(){
 const gradients={
  gold:['#fff5b0','#ffcb59','#b9631a','#ffda7c','#6a300b'],
  amber:['#fff4b1','#ffd45a','#eda122','#e88119'],
  red:['#ff8443','#c73019','#a51a15','#62111a'],
  oakWood:['#8c4c26','#462315','#351a13'],
  frame:['#372027','#21131d','#190e18'],
  dark:['#202f40','#101622'],
  owned:['#205451','#133237','#14232b'],locked:['#343647','#212335','#1c1725'],
  level:['#f9b851','#be660d','#71310a'],
  green:['#447c49','#204d35','#133526'],
  copper:['#ecaa58','#ae723f','#6c331d']
 };
 const glows={light:'#ffeb92',shade:'#110910'};
 return `<defs>${Object.entries(gradients).map(([k,v])=>`<linearGradient id="${k}" x2="0" y2="1">${v.map((c,i)=>`<stop offset="${i/(v.length-1)}" stop-color="${c}"/>`).join('')}</linearGradient>`).join('')}
 ${Object.entries(glows).map(([k,v])=>`<radialGradient id="${k}"><stop stop-color="${v}" stop-opacity=".94"/><stop offset="1" stop-color="${v}" stop-opacity="0"/></radialGradient>`).join('')}
 <linearGradient id="horizon" x2="0" y2="1"><stop stop-color="#081120" stop-opacity="0"/><stop offset="1" stop-color="#07142d"/></linearGradient>
 <pattern id="stripes" width="17" height="17" patternUnits="userSpaceOnUse" patternTransform="rotate(35)"><path d="M1 0V17" stroke="white" opacity=".04" stroke-width="3"/></pattern>
 <filter id="shadow" x="-35%" y="-35%" width="170%" height="180%"><feDropShadow dx="0" dy="6" stdDeviation="3" flood-color="#170808" flood-opacity=".82"/></filter>
 <filter id="lightShadow" x="-30%" y="-30%" width="165%" height="165%"><feDropShadow dx="0" dy="3" stdDeviation="2.5" flood-color="#05040f" flood-opacity=".9"/></filter>
 </defs>`;
}
function diamond(x,y,r,fill='@gold',stroke='#392310',sw=2){
 return path(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,fill,stroke,sw);
}
function star(x,y,r=14,color='#fffab5'){
 return group(`<g transform="scale(${r/20})">${path('M0 -21 Q1 -3 17 0 Q1 2 0 21 Q-2 2 -17 0 Q-2 -3 0 -21',color)}</g>`,x,y);
}
function stud(x,y,r=7){
 return ring(x,y,r+2,'#170e17')+ring(x,y,r,'@gold','#fff6b3',1)+ring(x-1,y-2,r*.46,'#fffadaaa');
}
function panel(x,y,w,h,fill='@frame',border='@gold',r=20,th=6){
 return path(cut(x,y+5,w,h,r),'#0a0915','#0b0810',7)+
 path(cut(x,y,w,h,r),border,'#150c17',4)+
 path(cut(x+th,y+th,w-2*th,h-2*th,r*.8),fill,'#412110',3)+
 path(cut(x+th+4,y+th+4,w-2*th-8,h-2*th-8,r*.66),'none',border,1.9,'opacity=".68"');
}
function tick(x,y,r){
 return ring(x,y,r,'#123021','#0a160c',4)+ring(x,y,r-2,'@green','#b7ed78',3)+path(`M${x-r*.5} ${y}l${r*.32} ${r*.32} ${r*.68} ${-r*.74}`,'none','#d5ffa1',r*.25,'stroke-linecap="round"');
}
function amount(x,y,i,sz=31,c='#ffdf86'){
 let [n,m]=gifts[i-1].price;
 let d=m?55:0;
 return group(img('coin',-45-d-21,-22,44,44)+text(-19-d,0,number(n),sz,c,'start')+(m?img('gem',29,-21,39,42)+text(71,0,m,sz,c,'start'):''),x,y);
}
function marker(x,y,i,rad=44){
 const done=i<=level,next=i===level+1;
 let edge=done?'#aeda72':next?'@gold':'@gold';
 let icon=img('i-'+gifts[i-1].icon,x-rad*.86,y-rad*.85,rad*1.72,rad*1.7,'filter="url(#lightShadow)"');
 return ring(x,y,rad+5,'#14111d','#21130c',2)+ring(x,y,rad,done?'@green':next?'@level':'@dark',edge,4)+ring(x,y,rad-6,'none','#fce0a55c',1.8)+icon;
}
function wallet(){
 let [gold,gems]=walletValues();
 const edge='@gold';
 let make=(x,w,icon,val,c)=>panel(x,47,w,83,'@dark',edge,24,5)+img(icon,x+10,55,67,67)+text(x+76+(w-86)/2,89,val,38,c);
 return make(51,228,'coin',number(gold),'#ffdf78')+make(294,151,'gem',gems,'#98eeff');
}
function head(){
 const f='@red',e='@gold';
 const wings=a(2,i=>`<g transform="translate(960 87) scale(${i?-1:1} 1)">
 ${path('M286 -39H475L440 1 472 49H304L289 22Z',f,'#140b16',6)}
 ${path('M305 -32H458L431 1 457 42H305','none',e,4)}
 ${path('M319 43L347 64V37Z','#401219','#260e14',4)}</g>`);
 return group(wings+panel(615,28,690,117,f,e,26,8)+
 path(cut(627,41,666,90,17),'@stripes')+a(2,i=>{
 let x=i?1298:622;
 return img('i-sun',x-69,14,138,138,'filter="url(#shadow)"')+star(x-38,33,12);
 })+text(960,82,'Храм викингов',55,'#fff6d8','middle','','#1b0c1a',5))+
 wallet()+hit('close','Закрыть окно храма',img('cross',1751,28,114,114));
}
function button(x,y,w,h,title,small=false){
 const r=20;
 return panel(x,y,w,h,'@amber','@gold',r,6)+
 path(cut(x+12,y+10,w-24,h*.40,9),'#ffffff33')+
 text(x+w/2,y+h/2-2,title,small?30:37,'#441804')+star(x+w-24,y+12,12);
}
function label(x,y,w,phrase){
 return panel(x-w/2,y-34,w,68,'@red','@gold',21,5)+text(x,y-1,phrase,33,'#fff7de','middle','','#21101a',4);
}
function sparkles(x,y,w,h,n){
 return a(n,i=>{let px=((i*43+11)%101)/101,py=((i*79+14)%97)/97;
 return star(x+px*w,y+py*h,i%6===1?10:2.5+i%5,i%2?'#fffbd9':'#ffd373')});
}
function building(cx,bottom,height,cls='',lvl=level){
 const size=height*[.70,.78,.85,.9,.95,1][lvl];
 const w=size*1.18;
 return `<g class="${cls}"><ellipse cx="${cx}" cy="${bottom-12}" rx="${size*.59}" ry="${size*.103}" fill="url(#shade)"/>
 ${img('sun'+lvl,cx-w/2,bottom-size,w,size,'filter="url(#shadow)"','xMidYMax meet')}</g>`;
}
function backdrop(){
 return img('hall',0,0,1920,1080,'','none')+rect(0,0,1920,1080,'#100913a1');
}
function sceneArt(x,y,w,h,bottom,height){
 const id='land';
 const arch=`M${x} ${y+h-20}V${y+126}Q${x+w*.05} ${y+1} ${x+w*.5} ${y}Q${x+w*.95} ${y+1} ${x+w} ${y+126}V${y+h-20}l-20 20H${x+20}Z`;
 let cx=x+w/2;
 return `<clipPath id="${id}"><path d="${arch}"/></clipPath>`+
 path(arch,'#1b1319','#140c15',26)+path(arch,'#211720','@gold',18)+path(arch,'none','#603219',9)+
 `<g clip-path="url(#${id})">`+img('sun',x,y,w,h*1.18,'','none')+
 rect(x,y,w,h,'@horizon',0,'none',0,'opacity=".34"')+
 sparkles(x+6,y+44,w-12,h*.66,28)+
 a(level+1,n=>`<g data-facade="${n}" visibility="${n===level?'visible':'hidden'}">${building(cx,bottom,height,'',n)}</g>`)+
 rect(x,bottom-30,w,y+h-bottom+34,'@horizon')+`</g>`+path(arch,'none','@gold',4);
}

const permanent=()=>level===5?'Храм достиг пятого уровня':'Дары храма остаются с тобой навсегда.';

function padlock(x,y){
 const shackle='M-10 0V-8a10 10 0 0 1 20 0V0';
 return group(path(shackle,'none','#100c14',9)+path(shackle,'none','#e3edf8',5)+
   rect(-15,-5,30,23,'@amber',5,'#30160b',3)+
   rect(-12,-2,24,3,'#fff1a0',1)+ring(0,5,4,'#291724')+
   path('M-2 6H2L4 13H-4Z','#291724'),x,y);
}

function levelStones(){
 return a(5,k=>{
  const n=k+1, x=446+(k-2)*88, y=851, owned=n<=level;
  const interactive=owned&&!dialog;
  const accessible=interactive?`tabindex="0" role="button" aria-label="Посмотреть храм ${roman[n]} уровня"`:
   `role="img" aria-label="Уровень ${roman[n]} ${owned?'открыт':'закрыт'}"`;
  const rim=diamond(x,y,38,'#0e0b15','#2e160b',3)+
   diamond(x,y,35,owned?'@gold':'#887978','#26160e',2)+
   diamond(x,y,29,owned?'@amber':'@dark','#371706',2);
  const mark=owned?text(x,y,roman[n],23,'#512407','middle','numeral')+
   star(x-10,y-17,7,'#ffffce'):padlock(x,y);
  const shine=ring(x,y,62,'@light')+diamond(x,y,40,'none','#fff4ba',4);
  return `<g class="stone ${owned?'open':'locked'}" data-stone="${n}" ${accessible}>
    <g class="halo">${shine}</g>${rim}${mark}
    ${rect(x-43,y-43,86,86,'transparent',10)}</g>`;
 });
}

function row(i,y,h){
 const v=gifts[i-1],done=i<=level,next=i===level+1;
 const x=821,w=956,px=x+72,py=y+h/2;
 let s=panel(x,y,w,h,next?'@red':done?'@owned':'@locked',
  next?'@gold':done?'#5ea990':'#6f6070',21,next?7:4);
 if(next)s+=path(cut(x+10,y+9,w-20,h-18,15),'@stripes')+star(x+19,y+8,15)+star(x+w-16,y+h-14,12);
 const tall=v.lines.length===3;
 s+=text(x+148,py-(tall?49:36),v.name,34,next?'#ffeb8b':done?'#a1f2c9':'#ffe19d','start');
 s+=v.lines.map((line,k)=>text(x+148,py+(tall?-11:3)+k*(tall?30:32),
   line,26,'#fff4df','start','body')).join('');
 const ax=x+w-139;
 if(done){
  s+=tick(ax,py-17,21)+text(ax,py+25,'Получено',26,'#a0f7be');
 }else if(next){
  s+=amount(ax,py-33,i,29,'#fff6dc')+button(ax-116,py-4,232,57,'Улучшить',true);
 }else{
  s+=padlock(ax,py-30)+amount(ax,py+23,i,30,'#eee1c6');
 }
 let badge=marker(px,py,i,50)+diamond(px-35,py+34,22,'@frame','@gold',3)+
  text(px-35,py+34,i,23,'#ffec9b');
 // The help area sits above the row as a separate sibling. It cannot bubble a purchase.
 let help='';
 if(i===3){
  badge+=ring(px+37,py-34,17,'@dark','@gold',3)+text(px+37,py-34,'?',23,'#fff1c1');
  help=`<g id="death-info" role="button" aria-label="Обман смерти, ранг I. Описание" aria-describedby="death-tip" ${dialog?'':'tabindex="0"'}>
   ${badge}${rect(px-60,py-58,121,117,'transparent',9)}</g>`;
 }else s+=badge;
 return hit('gift-'+i,`${i}. ${v.name}. ${v.lines.join(' ')} ${done?'Получено':next?'Улучшить':'Закрыто'}`,s)+help;
}
function talentHint(){
 return `<g id="death-tip" role="tooltip" visibility="hidden" pointer-events="none">
 ${path('M952 591l37 -25v50Z','@gold','#271208',3)}
 ${panel(978,380,760,422,'@frame','@gold',30,7)}
 ${path(cut(994,396,728,109,17),'@dark','@copper',2)}
 ${img('i-cheat-death',1011,400,102,102)}
 ${text(1130,434,'Обман смерти  ·  I',37,'#fff4cd','start')}
 ${text(1130,476,'Легендарный талант',26,'#ffbb53','start')}
 ${text(1021,553,'Вместо гибели у тебя останется',31,'#fff0ce','start','body')}
 ${text(1021,594,'одно красное сердце.',32,'#ff987d','start')}
 ${text(1021,648,'До начала твоего следующего хода',30,'#fff0ce','start','body')}
 ${text(1021,687,'ты защищён от урона.',30,'#fff0ce','start','body')}
 ${rect(1016,722,674,2,'@gold')}
 ${text(1358,756,'Перезарядка — 5 этажей',31,'#ffda79')}</g>`;
}
function sun(){
 let s=panel(57,160,1806,870,'@oakWood','@gold',47,10);
 s+=panel(81,182,1758,824,'@frame','@copper',32,6);
 s+=rect(108,186,1704,815,'@stripes',20);
 s+=sceneArt(117,217,659,753,796,466);
 s+=label(446,277,351,'Уровень '+level+' из 5');
 s+=levelStones();
 s+=`<g id="caption">${text(446,921,permanent(),26,'#ffecb6','middle','','#20121b',4)}</g>`;
 s+=a(2,i=>group(rect(0,0,3,736,'@gold')+a(5,k=>stud(2,k*182+4,7)),i?1805:797,222));
 s+=row(1,208,139)+row(2,359,139)+row(3,510,162)+row(4,684,139)+row(5,835,139);
 s+=a(4,i=>stud(i%2?1815:105,i<2?207:979,11));
 return backdrop()+s+head()+talentHint();
}

function hub(){
 const [g,m]=walletValues();
 // Reuse two matching tiles from the very same Unity hub under the interchangeable facade.
 let s=img('square',0,0,1920,1080);
 s+=`<defs><clipPath id="old"><path d="M851 578H881L921 534H999L1039 578H1069V772H851Z"/></clipPath>
 <clipPath id="left"><rect x="851" y="534" width="109" height="238"/></clipPath>
 <clipPath id="right"><rect x="960" y="534" width="109" height="238"/></clipPath>
 <linearGradient id="till" x2="0" y2="1"><stop stop-color="#71401d"/><stop offset="1" stop-color="#35251d"/></linearGradient>
 <linearGradient id="stones" x2="0" y2="1"><stop stop-color="#165e9b"/><stop offset="1" stop-color="#122753"/></linearGradient></defs>`;
 s+='<g clip-path="url(#old)">'+img('square',-238,0,1920,1080,'clip-path="url(#left)"')+img('square',238,0,1920,1080,'clip-path="url(#right)"')+'</g>';
 s+=`<g clip-path="url(#old)">`+a(3,i=>group(path('M-80 0L-40 -46H40L80 0 40 46H-40Z','#5d280c','none',0,'opacity=".47"'),960,578+91*i))+'</g>';
 s+=rect(96,39,114,52,'@till',8)+text(153,64,number(g),32,'#ffdb68')+rect(373,41,95,50,'@stones',9)+text(421,65,m,40,'#8de6ff');
 if(busy)s+=rect(0,0,1920,1080,'#00091189');
 if(boost)s+=ring(960,688,320,'@light','none',0,'class="shine"');
 s+=hit('open','Открыть Храм викингов',building(960,775,239,boost?'raising':'',busy&&!boost?level-1:level)+rect(774,775,372,66,'transparent'));
 if(boost)s+=`<g class="sparks">`+a(12,i=>star(960+Math.cos(i*Math.PI/6)*263,705+Math.sin(i*Math.PI/6)*232,13+7*(i%2),'#fff79d'))+'</g>';
 return s;
}
function confirm(){
 let i=dialog,v=gifts[i-1];
 let s=rect(0,0,1920,1080,'#030510ba')+panel(436,257,1048,556,'@frame','@gold',48,9);
 let card=img('i-'+v.icon,875,173,170,170,'filter="url(#shadow)"');
 return s+card+text(960,393,'Улучшить храм до уровня '+i+'?',47)+
 text(960,470,v.name,36,'#ffcf68')+v.lines.map((line,k)=>text(960,513+k*29-(v.lines.length-2)*14,line,25,'#fff1d2','middle','body')).join('')+
 amount(960,623,i,37)+
 hit('dialog-buy','Улучшить',button(563,678,379,96,'Улучшить'))+
 hit('dialog-no','Отмена',panel(977,678,379,96,'@dark','@gold')+text(1167,726,'Отмена',36));
}

// Only the already earned artwork is present. Hover never replaces the controls
// under the pointer and never writes to the paid level or the hub facade.
function preview(n){
 if(scene!=='temple'||busy||dialog||n<0||n>level)return;
 stage.querySelectorAll('[data-facade]').forEach(node=>{
  node.setAttribute('visibility',+node.dataset.facade===n?'visible':'hidden');
 });
 stage.querySelectorAll('[data-stone]').forEach(node=>{
  node.classList.toggle('viewing',+node.dataset.stone===n&&n!==level);
 });
 const title=n===level?permanent():`Облик храма ${roman[n]} уровня`;
 $('#caption text').textContent=title;
 $('#status').textContent=n===level?`Текущий уровень ${level} из 5.`:title;
}

function bindPreviews(){
 function bind(el,show,hide){
  el.addEventListener('pointerenter',e=>{if(e.pointerType!=='touch')show()});
  el.addEventListener('pointerdown',e=>{
   if(e.pointerType==='touch')el.setPointerCapture(e.pointerId);
   show();
  });
  el.addEventListener('pointerleave',hide);
  el.addEventListener('pointercancel',hide);
  el.addEventListener('pointerup',e=>{if(e.pointerType!=='mouse')hide()});
  el.addEventListener('focus',()=>{if(el.matches(':focus-visible'))show()});
  el.addEventListener('blur',hide);
  el.addEventListener('keydown',e=>{
   if(e.key===' '||e.key==='Enter'){e.preventDefault();show()}
  });
  el.addEventListener('keyup',e=>{if(e.key===' '||e.key==='Enter')hide()});
 }
 for(const el of stage.querySelectorAll('.stone.open')){
  bind(el,()=>preview(+el.dataset.stone),()=>preview(level));
 }
 const info=$('#death-info');
 bind(info,()=>$('#death-tip').setAttribute('visibility','visible'),
  ()=>$('#death-tip').setAttribute('visibility','hidden'));
}

function render(){
 stage.innerHTML=defs()+(scene==='hub'?hub():sun())+(dialog?confirm():'')+
  (toast?`<g pointer-events="none">${panel(525,470,870,125,'@dark','@gold')+text(960,531,toast,35)}</g>`:'');
 if(scene==='temple'&&!dialog)bindPreviews();
 document.querySelectorAll('[data-scene]').forEach(el=>{
  el.setAttribute('aria-pressed',String(el.dataset.scene===scene));
  el.disabled=!!dialog||busy;
 });
 $('#restart').disabled=!!dialog||busy;
 $('#status').textContent=toast||(dialog?'Подтвердите покупку':`Солнечный чертог. Уровень ${level} из 5.`);
}
function setLevel(n){
 clearTimeout(timer);
 clearTimeout(toastTimer);
 busy=boost=false;
 dialog=0;toast='';
 level=n;
 render();
}
function buy(){
 if(!dialog||dialog!==level+1||level===5)return;
 level++;dialog=0;
 if(matchMedia('(prefers-reduced-motion: reduce)').matches){render();return}
 scene='hub';busy=true;render();
 timer=setTimeout(()=>{
  boost=true;
  render();
  timer=setTimeout(()=>{boost=busy=false;scene='temple';render()},1100);
 },250);
}
function interact(cmd){
 if(busy||!cmd)return;
 if(dialog){
  if(cmd==='dialog-buy')buy();
  if(cmd==='dialog-no'){dialog=0;render()}
  return;
 }
 toast='';clearTimeout(toastTimer);
 if(cmd==='open'||cmd==='close'){
  scene=cmd==='open'?'temple':'hub';
 }else if(cmd.startsWith('gift-')){
  const i=+cmd.slice(5);
  if(i===level+1)dialog=i;
  else{
   toast=i<=level?'Этот дар уже действует.':'Сначала нужен уровень '+(i-1)+'.';
   toastTimer=setTimeout(()=>{toast='';render()},1600);
  }
 }
 render();
}
document.addEventListener('click',ev=>{
 const el=ev.target.closest('button,[data-act]');
 if(!el)return;
 const d=el.dataset;
 if(d.act)interact(d.act);
 else if(d.scene)interact(d.scene==='temple'?'open':'close');
 else if(el.id==='restart')setLevel(0);
});
function endPreview(){
 if(scene==='temple'&&!dialog){
  preview(level);
  $('#death-tip').setAttribute('visibility','hidden');
 }
}
window.addEventListener('blur',endPreview);
document.addEventListener('keydown',e=>{
 if(e.key==='Escape'){
  if(!dialog&&($('.stone.viewing')||$('#death-tip[visibility="visible"]'))){endPreview();return}
  interact(dialog?'dialog-no':'close');return;
 }
 if((e.key===' '||e.key==='Enter')&&e.target.dataset.act){e.preventDefault();interact(e.target.dataset.act)}
});
render();
