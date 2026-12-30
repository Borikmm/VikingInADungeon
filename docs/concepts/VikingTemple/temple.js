'use strict';
const $ = s=>document.querySelector(s);
const refs = {coin:'../HubInventory/Banners/Icons/coin.png',gem:'../Tooltips/Forge/PNG/wallet/gem.png'};
const asset = name => window.art?.[name] || refs[name] || 'Art/'+name+(["sun","moon","oak","square","hall"].includes(name)?'.webp':'.png');
const themes=['sun','moon','oak'], themesRu=['Солнечный чертог','Лунный дозор','Золотая роща'];
const gifts=[
 {name:'Щедрая награда',icon:'cards',lines:['После зачистки этажа получаешь','ещё одну карту на выбор.'],price:[500,0]},
 {name:'Новый выбор',icon:'reroll',lines:['Раз за вылазку можно заменить','все карты награды на новые.'],price:[900,2]},
 {name:'Парные руны',icon:'runes',lines:['Вторая огненная руна остаётся на поле.','Можно забрать обе.'],price:[1500,4]},
 {name:'Хранитель',icon:'keeper',lines:['На каждом пятом этаже без босса','появляется хранитель с самоцветом.'],price:[2400,7]},
 {name:'Второй шанс',icon:'life',lines:['Первый смертельный удар за вылазку','оставит одно красное сердце.'],price:[4000,12]}
];
const roman=['0','I','II','III','IV','V'];
let theme=0,level=3,scene='temple',picked=4,dialog=0,boost=false,busy=false,timer,toast='',toastTimer;
const stage=$('#stage');
const skin=()=>themes[theme], ice=()=>theme===1, silver=()=>ice()?'steel':'gold';
const tint=()=>['#ffcf68','#8cf9ff','#a3f9aa'][theme];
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
  gold:['#fff5b0','#ffcb59','#b9631a','#ffda7c','#6a300b'],steel:['#fffaff','#bbd5f9','#5679a8','#dcfaff','#33508a'],
  amber:['#fff4b1','#ffd45a','#eda122','#e88119'],amberInk:['#643300','#311401'],
  red:['#ff8443','#c73019','#a51a15','#62111a'],blue:['#357acc','#24427f','#201e4a'],
  pine:['#418954','#0f553e','#063730','#042119'],oakWood:['#8c4c26','#462315','#351a13'],
  frame:['#372027','#21131d','#190e18'],sea:['#173c56','#121e34','#101424'],
  deep:['#153a31','#0e2527','#081619'],dark:['#202f40','#101622'],
  owned:['#205451','#133237','#14232b'],locked:['#343647','#212335','#1c1725'],
  level:['#f9b851','#be660d','#71310a'],tab:['#343546','#141c36','#0a1028'],
  aqua:['#d4ffff','#7dfafa','#24c4e6','#1275a8'],mint:['#e4ffb2','#98ea57','#51bc4b','#29924d'],
  paper:['#f7d998','#ffeec4','#fad998','#daa160'],green:['#447c49','#204d35','#133526'],
  copper:['#ecaa58','#ae723f','#6c331d'],night:['#0b1939','#173c69','#13244c','#111631']
 };
 const glows={light:'#ffeb92',winter:'#4eeeff',mist:'#fff7db',glow:'#ff9512',verdant:'#d3ff6d',shade:'#110910'};
 return `<defs>${Object.entries(gradients).map(([k,v])=>`<linearGradient id="${k}" x2="0" y2="1">${v.map((c,i)=>`<stop offset="${i/(v.length-1)}" stop-color="${c}"/>`).join('')}</linearGradient>`).join('')}
 ${Object.entries(glows).map(([k,v])=>`<radialGradient id="${k}"><stop stop-color="${v}" stop-opacity=".94"/><stop offset="1" stop-color="${v}" stop-opacity="0"/></radialGradient>`).join('')}
 <linearGradient id="spine" x2="1" y2="0">${['#a5642600','#9c572d60','#4e240baa','#351408','#ffe29c','#71301288','#b1712700'].map((c,i)=>`<stop offset="${i/6}" stop-color="${c}"/>`).join('')}</linearGradient>
 <linearGradient id="horizon" x2="0" y2="1"><stop stop-color="#081120" stop-opacity="0"/><stop offset="1" stop-color="#07142d"/></linearGradient>
 <linearGradient id="edge" x2="1" y2="0"><stop stop-color="#08142e"/><stop offset=".32" stop-color="#08142e" stop-opacity="0"/><stop offset=".68" stop-color="#08142e" stop-opacity="0"/><stop offset="1" stop-color="#08142e"/></linearGradient>
 <pattern id="stripes" width="17" height="17" patternUnits="userSpaceOnUse" patternTransform="rotate(35)"><path d="M1 0V17" stroke="white" opacity=".04" stroke-width="3"/></pattern>
 <pattern id="braid" width="64" height="24" patternUnits="userSpaceOnUse"><path d="M-16 12L0 2 32 22 64 2 80 12M-16 12L0 22 32 2 64 22 80 12" fill="none" stroke="#ffe292" stroke-width="3.3"/></pattern>
 <filter id="shadow" x="-35%" y="-35%" width="170%" height="180%"><feDropShadow dx="0" dy="6" stdDeviation="3" flood-color="#170808" flood-opacity=".82"/></filter>
 <filter id="lightShadow" x="-30%" y="-30%" width="165%" height="165%"><feDropShadow dx="0" dy="3" stdDeviation="2.5" flood-color="#05040f" flood-opacity=".9"/></filter>
 <filter id="paperTexture"><feTurbulence type="fractalNoise" baseFrequency=".67" numOctaves="3" stitchTiles="stitch"/><feColorMatrix type="saturate" values="0"/></filter>
 </defs>`;
}
function diamond(x,y,r,fill='@gold',stroke='#392310',sw=2){
 return path(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,fill,stroke,sw);
}
function star(x,y,r=14,color='#fffab5'){
 return group(`<g transform="scale(${r/20})">${path('M0 -21 Q1 -3 17 0 Q1 2 0 21 Q-2 2 -17 0 Q-2 -3 0 -21',color)}</g>`,x,y);
}
function stud(x,y,r=7){
 return ring(x,y,r+2,'#170e17')+ring(x,y,r,'@'+silver(),'#fff6b3',1)+ring(x-1,y-2,r*.46,'#fffadaaa');
}
function panel(x,y,w,h,fill='@frame',border='@gold',r=20,th=6){
 return path(cut(x,y+5,w,h,r),'#0a0915','#0b0810',7)+
 path(cut(x,y,w,h,r),border,'#150c17',4)+
 path(cut(x+th,y+th,w-2*th,h-2*th,r*.8),fill,'#412110',3)+
 path(cut(x+th+4,y+th+4,w-2*th-8,h-2*th-8,r*.66),'none',border,1.9,'opacity=".68"');
}
function rule(x,y,w,c='@gold'){
 return rect(x-w/2,y-1.6,w,3.2,c)+diamond(x-w/2,y,6,c,'none')+diamond(x+w/2,y,6,c,'none')+diamond(x,y,11,c)+diamond(x,y,5,'#fff7bd','none');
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
 let edge=done?'#aeda72':next?'@gold':'@'+silver();
 let icon=img('i-'+gifts[i-1].icon,x-rad*.86,y-rad*.85,rad*1.72,rad*1.7,'filter="url(#lightShadow)"');
 return ring(x,y,rad+5,'#14111d','#21130c',2)+ring(x,y,rad,done?'@green':next?'@level':'@dark',edge,4)+ring(x,y,rad-6,'none','#fce0a55c',1.8)+icon;
}
function pips(x,y,gap,size){
 return a(5,i=>{
 const px=x+(i-2)*gap,on=i<level;
 return diamond(px,y,size+4,'#0e0b15','#2e160b',3)+diamond(px,y,size+2,on?'@gold':'#a9a8ab','#37231c',2)+diamond(px,y,size-2,on?'@amber':'#182032','#3e1c0c',2)+(on?star(px,y,size*.8):'');
 });
}
function wallet(){
 let [gold,gems]=walletValues();
 const edge='@'+silver();
 let make=(x,w,icon,val,c)=>panel(x,47,w,83,'@dark',edge,24,5)+img(icon,x+10,55,67,67)+text(x+76+(w-86)/2,89,val,38,c);
 return make(51,228,'coin',number(gold),'#ffdf78')+make(294,151,'gem',gems,'#98eeff');
}
function head(){
 const f=['@red','@blue','@pine'][theme],e='@'+silver();
 const wings=a(2,i=>`<g transform="translate(960 87) scale(${i?-1:1} 1)">
 ${path('M286 -39H475L440 1 472 49H304L289 22Z',f,'#140b16',6)}
 ${path('M305 -32H458L431 1 457 42H305','none',e,4)}
 ${path('M319 43L347 64V37Z','#401219','#260e14',4)}</g>`);
 return group(wings+panel(615,28,690,117,f,e,26,8)+
 path(cut(627,41,666,90,17),'@stripes')+a(2,i=>{
 let x=i?1298:622;
 return img('i-'+skin(),x-69,14,138,138,'filter="url(#shadow)"')+star(x-38,33,12);
 })+text(960,82,'Храм викингов',55,'#fff6d8','middle','','#1b0c1a',5))+
 wallet()+hit('close','Закрыть окно храма',img('cross',1751,28,114,114));
}
function button(x,y,w,h,title,small=false){
 const r=20;
 return panel(x,y,w,h,ice()?'@aqua':theme===2?'@mint':'@amber','@'+silver(),r,6)+
 path(cut(x+12,y+10,w-24,h*.40,9),'#ffffff33')+
 text(x+w/2,y+h/2-2,title,small?30:37,ice()?'#06254c':theme===2?'#103817':'#441804')+star(x+w-24,y+12,12);
}
function label(x,y,w,phrase){
 return panel(x-w/2,y-34,w,68,['@red','@blue','@pine'][theme],'@'+silver(),21,5)+text(x,y-1,phrase,33,'#fff7de','middle','','#21101a',4);
}
function sparkles(x,y,w,h,n){
 return a(n,i=>{let px=((i*43+11)%101)/101,py=((i*79+14)%97)/97;
 return star(x+px*w,y+py*h,i%6===1?10:2.5+i%5,i%2?'#fffbd9':'#ffd373')});
}
function building(cx,bottom,height,cls='',lvl=level){
 const size=height*[.70,.78,.85,.9,.95,1][lvl];
 const w=size*1.18;
 return `<g class="${cls}"><ellipse cx="${cx}" cy="${bottom-12}" rx="${size*.59}" ry="${size*.103}" fill="url(#shade)"/>
 ${img(skin()+lvl,cx-w/2,bottom-size,w,size,'filter="url(#shadow)"','xMidYMax meet')}</g>`;
}
function backdrop(){
 return img('hall',0,0,1920,1080,'','none')+rect(0,0,1920,1080,'#100913a1');
}
function sceneArt(x,y,w,h,bottom,height){
 const id='land';
 const arch=theme===0?`M${x} ${y+h-20}V${y+126}Q${x+w*.05} ${y+1} ${x+w*.5} ${y}Q${x+w*.95} ${y+1} ${x+w} ${y+126}V${y+h-20}l-20 20H${x+20}Z`:cut(x,y,w,h,28);
 let cx=x+w/2;
 return `<clipPath id="${id}"><path d="${arch}"/></clipPath>`+
 path(arch,'#1b1319','#140c15',26)+path(arch,'#211720','@gold',18)+path(arch,'none','#603219',9)+
 `<g clip-path="url(#${id})">`+img(skin(),x,y,w,h*1.18,'','none')+
 rect(x,y,w,h,'@horizon',0,'none',0,'opacity=".34"')+
 sparkles(x+6,y+44,w-12,h*.66,28)+building(cx,bottom,height)+
 rect(x,bottom-30,w,y+h-bottom+34,'@horizon')+`</g>`+path(arch,'none','@gold',4);
}

function row(i,y,book=false){
 const v=gifts[i-1],done=i<=level,next=i===level+1;
 const x=book?126:821,w=book?883:956,h=book?135:144;
 const ink=book?'#452111':'#fff4d7';
 let s='';
 if(book){
  if(next) s+=panel(x-4,y-2,w+10,h+4,'@green','@gold',20,6);
  else {
   s+=rect(x,y,w,h,'#ffffff00')+path(`M${x+12} ${y+h+4}h${w-25}`,'none','#a15e2699',2);
   s+=diamond(x+w*.5,y+h+4,6,'#a76429','none');
  }
 }else{
  s+=panel(x,y,w,h,next?'@red':done?'@owned':'@locked',next?'@gold':done?'#5ea990':'#6f6070',21,next?7:4);
  if(next)s+=path(cut(x+10,y+9,w-20,h-18,15),'@stripes')+star(x+19,y+8,15)+star(x+w-16,y+h-14,12);
 }
 const px=x+76,py=y+h/2;
 s+=marker(px-4,py,i,book?46:50);
 s+=diamond(px-39,py+34,22,book?'@green':'@frame','@gold',3)+text(px-39,py+34,i,23,'#ffec9b');
 let tx=x+(book?140:148);
 let main=next?'#ffeb8b':book?ink:done?'#a1f2c9':'#ffe19d';
 s+=text(tx,py-36,v.name,book?32:34,main,'start');
 s+=a(2,l=>text(tx,py+3+l*32,v.lines[l],book?24.7:26.3,book&&!next?'#4b2916':'#fff4df','start','body'));
 let ax=x+w-(book?123:139);
 if(done){
  s+=tick(ax,py-17,21)+text(ax,py+25,'Получено',26,book?'#285838':'#a0f7be');
 }else if(next){
  s+=amount(ax,py-33,i,29,'#fff6dc')+button(ax-(book?105:116),py-4,book?210:232,57,'Улучшить',true);
 }else{
  s+=img('i-lock',ax-17,py-50,34,41)+amount(ax,py+23,i,30,book?'#633314':'#eee1c6');
 }
 return hit('gift-'+i,`${i}. ${v.name}. ${v.lines.join(' ')} ${done?'Получено':next?'Улучшить':'Закрыто'}`,s);
}
function whorls(x,y,scale=1,ink='@gold'){
 // Mirrored knot ornament, with a central pair of small diamonds.
 let s=diamond(0,0,9,ink,'none');
 s+=a(2,i=>`<g transform="scale(${i?1:-1} 1)">`+
 path('M17 0H142L162 -13 181 0 162 13 121 -13 102 0M44 0L65 -12 85 0 65 12Z','none',ink,3.8)+
 diamond(200,0,7,ink,'none')+'</g>');
 return group(`<g transform="scale(${scale})">${s}</g>`,x,y);
}
function sun(){
 let s=panel(57,160,1806,870,'@oakWood','@gold',47,10);
 s+=panel(81,182,1758,824,'@frame','@copper',32,6);
 s+=rect(108,186,1704,815,'@stripes',20);
 s+=sceneArt(117,217,659,753,804,474);
 s+=label(446,277,351,'Уровень '+level+' из 5');
 s+=pips(446,851,70,21);
 s+=text(446,915,level===5?'Храм достиг пятого уровня':'Дары храма остаются с тобой навсегда.',26,'#ffecb6','middle','','#20121b',4);
 s+=a(2,i=>group(rect(0,0,3,736,'@gold')+a(5,k=>stud(2,k*182+4,7)),i?1805:797,222));
 s+=a(5,k=>row(k+1,210+156*k));

 s+=a(4,i=>stud(i%2?1815:105,i<2?207:979,11));
 return backdrop()+s+head();
}
function icicle(x,y,sz){
 return group(`<g transform="scale(${sz})">`+
 path('M0 0L-17 42 -6 99 10 76 18 42Z','#a0eaff','#101e4d',3)+
 path('M0 0L-7 54 -6 99 15 43Z','#4a91d1')+
 path('M0 4L-12 42 -3 70 0 40Z','#ebffff')+'</g>',x,y);
}
function moon(){
 const v=gifts[picked-1],owned=picked<=level,next=picked===level+1;
 let s=panel(59,157,1802,868,'@sea','@steel',48,10);
 const m='M101 183H1819L1835 208V943H85V208Z';
 s+=`<clipPath id="snow"><path d="${m}"/></clipPath><g clip-path="url(#snow)">`;
 s+=rect(84,181,1752,809,'#08142e')+

 img('moon',378,178,1164,843,'','none')+rect(378,178,1164,843,'@edge')+
 rect(84,684,1752,170,'@horizon')+sparkles(96,185,1730,508,100)+
 building(960,709,497)+'</g>';
 s+=path('M83 762H1837V957L1808 1000H112L83 957Z','@night','@steel',4);
 s+=rect(97,773,1726,193,'@stripes',15);
 s+=group(a(5,i=>icicle(33*i,0,[.72,.44,.28,.59,.22][i])),1665,181)+group(icicle(0,0,.68)+icicle(28,0,.35),110,184);
 // A silk banner gives the level and the five purchased stones a single silhouette.
 let penn='M173 201H565V548L369 684 173 548Z';
 s+=path(penn,'@blue','#091029',14)+path(penn,'@stripes','@steel',5)+
 path('M187 214H551V541L369 666 187 541Z','none','#95e9fa',2)+
 panel(152,206,434,28,'@steel','@steel',10,3)+
 img('i-moon',275,246,188,188,'filter="url(#shadow)"')+star(313,267,11)+
 text(369,472,'Уровень '+level+' из 5',39,'#f4fcff','middle','','#10193c',5)+
 pips(369,542,61,19)+whorls(369,603,.42,'@steel');
 // Detailed information for the selected gift.
 s+=panel(1288,233,502,456,'@night','@steel',35,6);
 s+=path(cut(1304,250,470,422,21),'@stripes');
 s+=whorls(1539,271,.83,'@steel');
 let title=owned?'Получено':next?'Следующий дар':'Дар '+roman[picked]+' уровня';
 s+=text(1539,315,title,29,owned?'#94ffba':'#83f9ff')+text(1539,369,v.name,41,'#fff3d4','middle','','#130f29',4);
 const lines=[
 ['После зачистки этажа','получаешь ещё одну','карту на выбор.'],
 ['Раз за вылазку можно','заменить все карты награды','на новые.'],
 ['Вторая огненная руна','остаётся на поле.','Можно забрать обе.'],
 ['На каждом пятом этаже','без босса появляется','хранитель с самоцветом.'],
 ['Первый смертельный удар','за вылазку оставит тебе','одно красное сердце.']
 ][picked-1];
 s+=a(3,i=>text(1539,433+i*36,lines[i],29,'#e7f2ff','middle','body'));
 if(next)s+=amount(1539,562,picked,33,'#fffaff')+hit('buy','Улучшить',button(1363,596,352,67,'Улучшить'));
 else if(owned)s+=tick(1539,572,28)+text(1539,632,'Дар действует всегда',27,'#b3ffd6');
 else s+=amount(1539,572,picked,33,'#fffaff')+text(1539,630,'Сначала нужен уровень '+(picked-1),26,'#dfe4f8');
 s+=a(5,k=>{
 let i=k+1,x=126+k*338,cx=x+158,sel=i===picked,done=i<=level,active=i===level+1;
 let b=panel(x,747,314,189,sel?'@blue':done?'@owned':'@tab',sel?'@aqua':done?'#78c8bb':'@steel',25,sel?8:4);
 if(sel)b+=path(cut(x+10,757,294,169,16),'none','#bcffff',3)+star(x+27,750,14);
 b+=text(x+42,789,roman[i],27,sel?'#c3fcff':'#e0e9fa','middle','numeral')+marker(cx,766,i,54);
 if(done)b+=tick(x+270,790,18);
 if(!active&&!done)b+=img('i-lock',x+252,768,35,43);
 b+=text(cx,850,gifts[k].name,30,sel?'#b9ffff':'#fff1c8');
 b+=done?text(cx,897,'Получено',26,'#a7f4be'):amount(cx,896,i,28,sel?'#ffffff':'#cbdcf1');
 return hit('gift-'+i,gifts[k].name,b);
 });
 s+=text(960,971,level===5?'Храм достиг пятого уровня':'Дары храма остаются с тобой навсегда.',26,'#c4ddf8');
 return backdrop()+s+head();
}
function branch(x,y,mirror){
 let leaf=path('M0 0 Q28 -44 66 -21Q39 9 0 0Z','@green','#45270d',2)+path('M0 0Q20 -13 55 -20','none','#e5cc64',2.4);
 return group(`<g transform="scale(${mirror?-1:1} 1)">`+
 path('M-3 -8Q95 14 150 72T291 100','none','#43270d',12)+
 path('M-3 -8Q95 14 150 72T291 100','none','@gold',6)+
 a(6,i=>`<g transform="translate(${i*41+8} ${[0,7,25,55,80,96][i]}) rotate(${[1,-14,9,20,-28,-14][i]}) scale(${1.34-i*.07})">${leaf}<g transform="scale(.8 -.88) rotate(-17)">${leaf}</g></g>`)+
 star(113,44,12)+star(208,100,8)+'</g>',x,y);
}
function oak(){
 let s=panel(57,169,1806,839,'@green','@gold',48,10);
 s+=rect(86,186,1748,801,'@braid',23,'none',0,'opacity=".36"');
 s+=path('M101 202Q649 140 1060 219Q1416 150 1816 202L1816 979Q1402 949 1060 1002Q650 946 101 978Z','@paper','#3d210d',11);
 s+=path('M101 202Q649 140 1060 219Q1416 150 1816 202L1816 979Q1402 949 1060 1002Q650 946 101 978Z','none','@gold',5);
 s+=rect(112,222,916,724,'#533215',0,'none',0,'filter="url(#paperTexture)" opacity=".103"');
 s+=rect(1004,224,112,753,'@spine');
 s+=rule(245,253,212,'#a96529')+rule(894,253,191,'#a96529');
 s+=text(573,249,'Дары храма',45,'#4e2916');
 s+=a(5,i=>row(i+1,288+i*132.5,true));
 s+=sceneArt(1095,220,691,718,784,453);
 s+=branch(1076,188,false)+branch(1803,188,true);
 s+=label(1440,276,341,'Уровень '+level+' из 5');
 s+=pips(1440,838,68,21);
 s+=text(1440,899,level===5?'Храм достиг пятого уровня':'Дары храма остаются с тобой навсегда.',26,'#fff3cf','middle','','#231109',4);
 s+=a(3,k=>group(a(2,i=>ring(-29,21*i,10,'#573214')+ring(29,21*i,10,'#573214')+path(`M-29 ${i*21}q30 -12 58 0`,'none','#301a0a',14)+path(`M-29 ${i*21}q30 -12 58 0`,'none','@gold',10)),1060,320+258*k));
 s+=a(4,i=>stud(i%2?1833:87,i<2?204:970,10));
 return backdrop()+s+head();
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
 if(boost)s+=ring(960,688,320,ice()?'@winter':'@light','none',0,'class="shine"');
 s+=hit('open','Открыть Храм викингов',building(960,775,239,boost?'raising':'',busy&&!boost?level-1:level)+rect(774,775,372,66,'transparent'));
 if(boost)s+=`<g class="sparks">`+a(12,i=>star(960+Math.cos(i*Math.PI/6)*263,705+Math.sin(i*Math.PI/6)*232,13+7*(i%2),ice()?'#9ff6ff':'#fff79d'))+'</g>';
 return s;
}
function confirm(){
 let i=dialog,v=gifts[i-1];
 let s=rect(0,0,1920,1080,'#030510ba')+panel(436,257,1048,556,ice()?'@night':theme===2?'@deep':'@frame','@'+silver(),48,9);
 let card=img('i-'+v.icon,875,173,170,170,'filter="url(#shadow)"');
 return s+card+text(960,393,'Улучшить храм до уровня '+i+'?',47)+
 text(960,470,v.name,36,tint())+text(960,521,v.lines.join(' '),25,'#fff1d2','middle','body')+
 amount(960,608,i,37)+
 hit('dialog-buy','Улучшить',button(563,678,379,96,'Улучшить'))+
 hit('dialog-no','Отмена',panel(977,678,379,96,'@dark','@'+silver())+text(1167,726,'Отмена',36));
}
function currentGift(){return Math.min(level+1,5)}
function press(el,val){el.setAttribute('aria-pressed',String(val))}
function render(){
 stage.innerHTML=defs()+(scene==='hub'?hub():[sun,moon,oak][theme]())+(dialog?confirm():'')+
 (toast?`<g pointer-events="none">${panel(525,470,870,125,'@dark','@'+silver())+text(960,531,toast,35)}</g>`:'');
 document.documentElement.style.setProperty('--mark',tint());
 document.querySelectorAll('[data-variant]').forEach(n=>press(n,+n.dataset.variant===theme));
 document.querySelectorAll('[data-scene]').forEach(n=>press(n,n.dataset.scene===scene));
 const levels=$('#levels');
 if(levels.dataset.skin!==String(theme)){
  levels.innerHTML=a(6,i=>`<button data-level="${i}" aria-label="Уровень ${i}"><img src="${asset(skin()+i)}" alt=""><span>${i?'Уровень '+roman[i]:'Начало'}</span></button>`);
  levels.dataset.skin=theme;
 }
 levels.querySelectorAll('button').forEach(n=>press(n,+n.dataset.level===level));
 $('#status').textContent=toast||(dialog?'Подтвердите покупку':`${themesRu[theme]}. Уровень ${level} из 5.`);
}
function clearTimers(){
 clearTimeout(timer);
 clearTimeout(toastTimer);
 busy=boost=false;
 dialog=0;toast='';
}
function setLevel(n){
 clearTimers();
 level=n;
 picked=currentGift();
 render();
}
function buy(){
 if(!dialog||dialog!==level+1||level===5)return;
 level++;dialog=0;picked=currentGift();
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
  picked=currentGift();
 }else if(cmd==='buy'&&picked===level+1){dialog=picked}
 else if(cmd.startsWith('gift-')){
  const i=+cmd.slice(5);
  if(ice())picked=i;
  else if(i===level+1)dialog=i;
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
 else if(d.level!=null)setLevel(+d.level);
 else if(d.scene){clearTimers();scene=d.scene;picked=currentGift();render()}
 else if(d.variant!=null){clearTimers();theme=+d.variant;picked=currentGift();render()}
});
document.addEventListener('keydown',e=>{
 if(e.key==='Escape'){interact(dialog?'dialog-no':'close');return}
 if((e.key===' '||e.key==='Enter')&&e.target.dataset.act){e.preventDefault();interact(e.target.dataset.act)}
});
render();
