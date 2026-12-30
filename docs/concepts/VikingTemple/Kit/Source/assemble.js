'use strict';
// The same pure function drives the layer viewer and the hand-off layout.
function compose(data,level=3,look=level,mode='window',split=true){
 const {sprites,sets,gifts}=data;
 const layers=[],hits=[];
 let group;
 const put=(id,x,y,w,h,custom={})=>{
  const s=sprites[id];
  if(!s)throw Error(id);
  const target=[x,y,w??s.width/s.scale,h??s.height/s.scale];
  layers.push({group,id,rect:target,...custom});
 };
 function center(id,cx,cy,w,h,opts){
  const s=sprites[id];w??=s.width/s.scale;h??=s.height/s.scale;
  put(id,cx-w/2,cy-h/2,w,h,opts);
 }
 function frame(key,x,y){
  const panel=sets[key];
  for(const id of split?panel.layers:['blanks/'+key])put(id,x+panel.offset[0],y+panel.offset[1]);
 }
 const label=(sample,x,y,size,color='#fff3d4',custom={})=>{
  layers.push({group,sample,center:[x,y],size,color,...custom});
 };
 function hit(action,x,y,w,h){hits.push({action,rect:[x,y,w,h]})}
 function glint(x,y,r){center('mark/glint',x,y,r*2.4,r*2.4)}
 function building(n,x,y,height){
  const h=height*[.70,.78,.85,.90,.95,1][n],w=h*1.18;
  center('fx/ground',x,y-12,w,h*.206);
  put('stages/'+n,x-w/2,y-h,w,h,{fit:'xMidYMax meet',shadow:'heavy',pivot:[.5,0]});
 }
 function amount(x,y,index,size,color){
  const [gold,gems]=gifts[index-1].price;
  const dx=gems?55:0;
  put('header/coin',x-66-dx,y-22,44,44);
  label(number(gold),x-19-dx,y,size,color,{anchor:'start'});
  if(gems){
   put('header/gem',x+29,y-21,39,42);
   label(gems,x+71,y,size,color,{anchor:'start'});
  }
 }
 function button(key,x,y){
  const small=key==='raise',w=small?232:379,h=small?57:96;
  frame('button/'+key,x,y);
  if(key!=='cancel'){
   put('button/'+key+'-sheen',x,y);
   glint(x+w-24,y+12,12);
  }
  label(key==='cancel'?'Отмена':'Улучшить',x+w/2,y+h/2-2,small?30:37,key==='cancel'?'#fff3d4':'#441804');
 }
 function number(n){return String(n).replace(/\B(?=(\d{3})+(?!\d))/g,' ')}
 const roman=['0','I','II','III','IV','V'];
 const [gold,gems]=gifts.slice(0,level).reduce(([g,c],v)=>[g-v.price[0],c-v.price[1]],[11000,32]);
 if(mode==='hub'){
  group='base';
  put('reference/hub',0,0,1920,1080);
  group='temple';
  building(level,960,775,239);
  group='heading';
  put('header/till',96,39);put('header/stones',373,41);
  label(number(gold),153,64,32,'#ffdb68');
  label(gems,421,65,40,'#8de6ff');
  hit('open',774,775,372,66);
  return {layers,hits};
 }
 group='base';
 put('window/tavern',0,0,1920,1080,{fit:'none'});
 put('veil/window',0,0,1920,1080,{fit:'none'});
 group='frame';
 frame('window/timber',57,160);
 frame('window/lining',81,182);
 put('window/hatch',108,186);
 group='arch';
 for(const key of ['back','rim','wood','sky','dusk','stars'])put('view/'+key,101,201);
 group='temple';
 if(look<1||look>level)look=level;
 building(look,446.5,796,466);
 group='arch';
 for(const key of ['mist','edge'])put('view/'+key,101,201);
 group='levels';
 frame('view/label',270.5,243);
 label(`Уровень ${level} из 5`,446,276,33,'#fff7de',{stroke:'#21101a',sw:4});
 for(let n=1;n<=5;n++){
  const x=446+(n-3)*88,y=851,open=n<=level,key=open?'open':'closed';
  if(n===look&&look!==level){
   center('stone/glow',x,y);center('stone/focus',x,y);
  }
  if(split){
   for(const name of ['base',key+'-rim',key+'-face'])center('stone/'+name,x,y);
  }else center('blanks/stone/'+key,x,y);
  if(open){
   label(roman[n],x,y,23,'#512407',{font:'numeral'});
   center('stone/glint',x-10,y-17);
   hit('preview-'+n,x-43,y-43,86,86);
  }else center('mark/lock',x,y);
 }
 label(look!==level?`Облик храма ${roman[look]} уровня`:level===5?'Храм достиг пятого уровня':'Дары храма остаются с тобой навсегда.',446,921,26,'#ffecb6',{stroke:'#20121b',sw:4});
 group='frame';
 for(const x of [797,1805]){
  put('window/rail',x,222);
  for(let k=0;k<5;k++)center('window/rivet',x+2,226+k*182);
 }
 for(let i=1;i<=5;i++){
  const gift=gifts[i-1],tall=i===3,y=[208,359,510,684,835][i-1],h=tall?162:139,mid=y+h/2;
  const state=i<=level?'owned':i===level+1?'next':'locked',extra=tall?'-tall':'';
  group='rows';
  frame('row/'+state+extra,821,y);
  hit('gift-'+i,821,y,956,h);
  if(state==='next'){
   put('row/stripes'+extra,831,y+10);
   glint(840,y+8,15);glint(1761,y+h-14,12);
  }
  label(gift.name,969,mid-(tall?49:36),34,state==='owned'?'#a1f2c9':state==='next'?'#ffeb8b':'#ffe19d',{anchor:'start'});
  gift.lines.forEach((v,k)=>label(v,969,mid+(tall?-11:3)+k*(tall?30:32),26,'#fff4df',{anchor:'start',font:'body'}));
  group='status';
  if(state==='owned'){
   center('mark/check',1638,mid-17);
   label('Получено',1638,mid+25,26,'#a0f7be');
  }else if(state==='next'){
   amount(1638,mid-33,i,29,'#fff6dc');
   button('raise',1522,mid-4);
  }else{
   center('mark/lock',1638,mid-30);
   amount(1638,mid+23,i,30,'#eee1c6');
  }
  group='icons';
  for(const key of ['base',state,'edge'])center('mark/'+key,893,mid);
  center('gift/'+i,893,mid,86,85,{shadow:'small'});
  center('mark/number',858,mid+34);
  label(i,858,mid+34,23,'#ffec9b');
  if(tall){
   center('mark/info',930,mid-34);
   label('?',930,mid-34,23,'#fff1c1');
   hit('talent-info',833,mid-58,121,117);
  }
 }
 group='frame';
 for(const x of [105,1815])for(const y of [207,979])center('window/bolt',x,y);
 group='heading';
 for(const mirror of [false,true])for(const key of ['tail','fold'])put('header/'+key,mirror?479:1241,43,200,112,{mirror});
 frame('header/banner',615,28);
 put('header/stripes',627,41);
 for(const x of [622,1298]){
  center('header/disc',x,83,138,138,{shadow:'heavy'});
  glint(x-38,33,12);
 }
 label('Храм викингов',960,82,55,'#fff6d8',{stroke:'#1b0c1a',sw:5});
 for(const [x,w,id,v,c] of [[51,228,'coin',number(gold),'#ffdf78'],[294,151,'gem',gems,'#98eeff']]){
  frame('header/'+id+'s',x,47);
  put('header/'+id,x+10,55,67,67);
  label(v,x+76+(w-86)/2,89,38,c);
 }
 put('header/close',1751,28,114,114);
 hit('close',1751,28,114,114);
 group='overlay';
 if(mode==='hint'){
  put('hint/arrow',949,563);
  frame('hint/frame',978,380);
  put('hint/head',991,393);
  put('gift/3',1011,400,102,102);
  const left={anchor:'start'},body={anchor:'start',font:'body'};
  label('Обман смерти  ·  I',1130,434,37,'#fff4cd',left);
  label('Легендарный талант',1130,476,26,'#ffbb53',left);
  label('Вместо гибели у тебя останется',1021,553,31,'#fff0ce',body);
  label('одно красное сердце.',1021,594,32,'#ff987d',left);
  label('До начала твоего следующего хода',1021,648,30,'#fff0ce',body);
  label('ты защищён от урона.',1021,687,30,'#fff0ce',body);
  put('hint/rule',1016,722);
  label('Перезарядка — 5 этажей',1358,756,31,'#ffda79');
 }else if(mode==='confirm'&&level<5){
  const i=level+1,g=gifts[level];
  hits.length=0;
  put('veil/confirm',0,0,1920,1080,{fit:'none'});
  frame('dialog/purchase',436,257);
  put('gift/'+i,875,173,170,170,{shadow:'heavy'});
  label('Улучшить храм до уровня '+i+'?',960,393,47);
  label(g.name,960,470,36,'#ffcf68');
  g.lines.forEach((s,k)=>label(s,960,513+k*29-(g.lines.length-2)*14,25,'#fff1d2',{font:'body'}));
  amount(960,623,i,37,'#ffdf86');
  button('buy',563,678);button('cancel',977,678);
  hit('buy',563,678,379,96);hit('cancel',977,678,379,96);
 }else if(mode==='message'){
  frame('dialog/message',525,470);
  label(level?'Этот дар уже действует.':'Сначала нужен уровень 1.',960,531,35);
 }
 return {layers,hits};
}
if(typeof module!=='undefined')module.exports=compose;
