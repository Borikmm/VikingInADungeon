"use strict";

// Design study only. The unit grid matches the 1920 × 1080 battle display.
const BattleArt = (()=>{
 const {at:g,path:p,line:line,circle:c,cut,box,tile:rect,rhombus:d,rivet,star,icon,knot,sides}=Ink;
 const black='#100e19', navy='#080f21', brown='#451a0f',white='#fff9df';
 const url=id=>`url(#${id})`, gold=url('rim'),sun=url('yellow'),metal=url('silver'),paper=url('paper');
 const styles=[
  {id:'01-forge',title:'Кузница',desc:'Золотая плашка рядом со здоровьем',speed:[595,10,366,104],floor:[989,12,228,94],rim:gold,ink:navy,base:'panel',btn:'enamel',q:'rubyRed'},
  {id:'02-call',title:'Боевой клич',desc:'Алое знамя с крыльями в центре',speed:[838,7,438,110],floor:[597,14,192,87],rim:gold,ink:'#400f0c',base:'ox',btn:'rubyRed',q:'rubyRed'},
  {id:'03-north',title:'Северное сияние',desc:'Ледяной знак справа от этажа',speed:[1127,11,377,104],floor:[828,12,264,95],rim:metal,ink:'#070f32',base:'indigo',btn:'blueIce',q:'iris'},
  {id:'04-scroll',title:'Свиток',desc:'Светлый свиток с печатью по центру',speed:[758,9,404,103],floor:[1193,12,259,92],rim:url('antique'),ink:brown,base:'paper',btn:'paper',q:'paper'},
  {id:'05-saga',title:'Знамёна',desc:'Зелёный клинок с отдельным щитом',speed:[941,9,395,106],floor:[668,9,249,106],rim:gold,ink:'#061e23',base:'pine',btn:'malachite',q:'malachite'}
 ];
 const titles=['Двойной ход','Ходи дважды!','Ещё ход!'];
 const colors={
  enamel:'415985 233a62 142542 0d162b',rubyRed:'ff9250 e43927 b01218 740d16',ox:'8c3229 651a22 36111c',
  signal:'ffffab ffdb44 ffb226 f88a0f',
  indigo:'2f426d 192853 101a44 07162d',blueIce:'559ef3 2567c4 183b85 122250',
  winter:'eaffff 81faff 27d4f1 0da8ea',iris:'aa76ff 7a39c5 4c2493 291355',
  paper:'e5a84e fff2c5 ffe3a1 ffd88f e4a246',antique:'fff2bd e89629 873914 502014 ab4f14 ffcd6c',
  pine:'1f5a53 0a393c 05282b 061c22',malachite:'38cc9c 00836d 006052 053735',
  go:'baffb0 55ffd0 24e9bd 0ea780',
  page:'fff8d2 ffebad ffce70',nightBlue:'3a5379 1b304f 142039'
 };
 const grad=(id,colors)=>{
   const list=colors.split(' ');
   return `<linearGradient id="${id}" x2="0" y2="1">${list.map((v,i)=>`<stop offset="${i/(list.length-1)}" stop-color="#${v}"/>`).join('')}</linearGradient>`;
 };
 const defs=()=>Ink.defs()+'<defs>'+Object.entries(colors).map(([id,v])=>grad(id,v)).join('')+`<pattern id="facet" width="56" height="46" patternUnits="userSpaceOnUse"><path d="M0 0L28 46 56 0ZM0 46L28 0 56 46Z" stroke="#90d5ff" fill="none" stroke-width="1.5" opacity=".1"/></pattern></defs>`;
 const mirror=(s,w)=>s+g(w,0,s,-1,1);
 const metric=document.createElement('canvas').getContext('2d');
 function txt(str,x,y,size,fill=white,stroke=navy,sw=3,max=0){
   metric.font=`900 ${size}px Nunito`;
   if(max)size=Math.min(size,Math.floor(size*max/metric.measureText(String(str)).width));
   return `<text x="${x}" y="${y+size*.35}" text-anchor="middle" font-family="Nunito" font-weight="900" font-size="${size}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}" paint-order="stroke">${str}</text>`;
 }
 const rot=(a,body)=>`<g transform="rotate(${a})">${body}</g>`;
 const stud=(x,y,r=5,f=gold)=>rivet(x,y,r,f);
 const chevrons=(x,y,scale,color,outline)=>g(x,y,p('M-16 -14H-6L7 0 -6 14H-16L-4 0Z M1 -14H11L24 0 11 14H1L13 0Z',color,outline,2.1),scale);
 function question(x,y,size,tone,outline){
   const curve='M-17 -12C-17 -37 18 -37 18 -15C18 -1 0 -4 0 9';
   return g(x,y,line(curve,outline,18)+c(0,26,10,outline)+line(curve,tone,11.8)+c(0,26,6.8,tone),size);
 }
 function tree(x,y,t){
  const rim=t.rim;
  const branch='M0 23V-12M-15 17L0 6 15 17M-17 -3L0 6 17 -3';
  const face=t.id==='04-scroll'?'#66300f':url('pine');
  return g(x,y,c(0,2,40,black,black,3.8)+c(0,0,39,rim,black,3)+c(0,0,34,face,black,2.2)+c(0,0,30.5,'none','#da9a45',1.25)+
   line(branch,black,9)+line(branch,'#ffcf53',5.7)+[[-19,-7,'#6bf9ff'],[19,-7,'#70f6b8'],[0,-19,'#ff6752']].map(([x,y,col])=>c(x,y,7.2,gold,black,1.8)+c(x,y,4.7,col,brown,1.2)+c(x-1.6,y-2,1.6,'white')).join(''));
 }
 function paperEdge(w,h){
   const roll=rect(1,-2,18,h+4,6,url('roll'),brown,2.4)+line('M6 4V'+(h-5),'#fff4c2',2)+
    [6,h-6].map(y=>rect(-1,y-4,22,9,3,gold,brown,2)).join('');
   return mirror(roll,w);
 }
 function shape(i,w,h,b){
   const a=w-2*b,v=h-2*b;
   if(i===1)return `M${b+14} ${b+4}Q${w/2} ${b-3} ${w-b-14} ${b+4}L${w-b} ${b+18}V${h-b-14}L${w-b-12} ${h-b}Q${w/2} ${h-b-6} ${b+12} ${h-b}L${b} ${h-b-14}V${b+18}Z`;
   if(i===2)return `M${b+20} ${b}H${w-b-20}L${w-b} ${h/2} ${w-b-20} ${h-b}H${b+20}L${b} ${h/2}Z`;
   if(i===3)return box(b,b+5,a,v-10,7);
   if(i===4)return `M${b+16} ${b}H${w-b-16}L${w-b} ${b+15}V${h-b-19}L${w-b-16} ${h-b-5}Q${w/2} ${h-b+5} ${b+16} ${h-b-5}L${b} ${h-b-19}V${b+15}Z`;
   return cut(b,b,a,v,Math.max(7,18-b*.53));
 }
 function plate(i,w,h,fill,ornaments=true,rim=null){
   const t=styles[i],m=rim||t.rim,s=shape(i,w,h,0),inside=shape(i,w,h,6);
   let a=g(0,4,p(s,black,black,6))+p(s,m,black,4.5)+p(inside,url(fill),t.ink,3.5)+
    p(inside,url(['form','form','facet','grain','runic'][i]))+
    p(shape(i,w,h,10),'none',i===3?'#ac5725':i===2?'#bdecff':'#fff1c4',1.45,'opacity=".50"');
   if(i===0&&ornaments){
     const cap=p('M5 18L18 5H43L37 11H21L11 21V28L5 34Z',m,navy,1.7);
     a+=cap+g(w,h,cap,-1,-1);
   }
   if(i===1&&ornaments)a+=mirror(stud(14,18,4)+stud(14,h-16,4),w);
   if(i===2)a+=mirror(p(`M19 3L4 ${h/2} 19 ${h-3} 13 ${h/2}Z`,url('winter'),navy,1.3),w);
   if(i===3)a+=paperEdge(w,h);
   if(i===4&&ornaments)a+=mirror(p(`M4 23L21 6H29L11 25V${h-25}L4 ${h-19}Z`,gold,navy,1.8),w);
   return a;
 }
 function seal(x,y,r,fill,outer=gold){
  return g(x,y,c(0,3,r+2,black,black,3)+c(0,0,r,outer,black,3)+c(0,0,r-5,url(fill),black,2.6)+c(0,0,r-9,'none','#fff9c1',1.15,'opacity=".4"')+
    line(`M${-.82*r} ${-.39*r} A${.92*r} ${.92*r} 0 0 1 ${-.19*r} ${-.89*r}`,'#fff6b8',2.2));
 }
 function wing(x,y,scale,flip=false){
   const wing='M-16 14Q-39 24 -61 11L-44 7Q-65 6 -77 -10L-54 -9Q-82 -18 -89 -39Q-50 -21 -16 -25Z';
   return g(x,y,p(wing,gold,brown,3.8)+line('M-54 -9L-22 -8M-44 6L-23 2','#a65311',3)+
     line('M-79 -31Q-43 -17 -19 -20','#fff3ad',2.4),flip?-scale:scale,scale);
 }
 function shard(x,y,s,flip=false){
  return g(x,y,p('M0 0L-18 -35 -3 -20 9 -49 16 -9 36 -20 24 6 39 15 5 24Z',metal,navy,3)+
    p('M2 -1L8 -42 12 -5 28 -12 18 5 29 13 8 15Z',url('winter'),'#143369',1.6)+
    p('M8 -42L12 -5 6 2Z M29 13L9 8 8 15Z','#388cd8'),flip?-s:s,s);
 }

 function turn(i,mode,left=3){
   const t=styles[i],[x,y,w,h]=t.speed;
   const waiting=mode===0,go=mode===1, extra=mode===2;
   const fill=waiting?['enamel','ox','indigo','paper','pine'][i]:go?['signal','rubyRed','blueIce','page','malachite'][i]:['go','malachite','iris','paper','iris'][i];
   const darkText=i===3||i===0&&!waiting;
   const fg=darkText?i===3?brown:'#221417':white;
   const under=darkText?'#fff5b4':t.ink;
   const rim=extra&&i!==3?url('cyan'):t.rim;
   const stroke=darkText?0:3.75, cy=h/2;
   let a=plate(i,w,h,fill,false,rim);
   const cx=[56,63,64,69,55][i],start=[105,116,112,119,108][i];
   let end=w-[20,31,50,32,34][i];
   let medallion=seal(cx,cy-1,42,waiting?'nightBlue':extra?'violet':'rubyRed',rim);
   if(i===1){
     a=mirror(wing(37,cy+3,.72),w)+
       p(`M-20 21L50 20 57 112 -13 103 2 65Z`,url('ruby'),brown,4)+g(w,0,p('M-20 21L50 20 57 112 -13 103 2 65Z',url('ruby'),brown,4),-1,1)+a;
     medallion=seal(cx,cy-1,44,waiting?'ox':extra?'malachite':'signal',gold);
   }
   if(i===2){
     const gem='M0 -48L43 -25V20L0 47L-43 20V-25Z';
     medallion=g(cx,cy,g(0,3,p(gem,navy,black,4))+p(gem,metal,navy,3.8)+
       g(0,0,p(gem,url(extra?'violet':waiting?'indigo':'winter'),navy,3),.87));
     a+=shard(24,62,.85)+shard(w-24,62,.85,true);
   }
   if(i===3){
     const ribbon=p('M-24 13L-31 54 -15 45 -4 57 0 25 7 56 19 43 34 52 24 11Z',url('ruby'),brown,3);
     medallion=g(cx,cy,ribbon)+seal(cx,cy-2,41,extra?'malachite':waiting?'ox':'ruby',url('antique'));
   }
   if(i===4){
     const shield='M0 -48L46 -35V-3Q44 32 0 52Q-44 32 -46 -3V-35Z';
     medallion=g(cx,cy,g(0,3,p(shield,black,black,5))+p(shield,gold,navy,3.5)+
       g(0,0,p(shield,url(waiting?'pine':extra?'violet':'signal'),navy,3),.86));
     a+=chevrons(w-35,cy,.60,gold,navy);
     end-=17;
   }
   a+=medallion;
   if(waiting){
     a+=icon('speed',cx,cy-2,57);
     const mx=(start+end)/2,width=end-start;
     a+=txt(titles[0],mx,cy-18,31,fg,under,stroke,width);
     const n=String(left);
     a+=txt('Осталось ходов',mx-23,cy+17,21,i===3?'#793a12':'#ffe393',under,stroke*.75,width-45);
     a+=g(mx+width/2-19,cy+16,c(0,0,19,sun,black,2)+txt(n,0,-1,29,brown,'none',0,29));
   }else{
     const bright=go&&(i===1||i===2||i===4);
     const value=go?'×2':'+1';
     a+=txt(value,cx,cy-3,go?42:40,bright?navy:lightColor(i),bright?'none':t.ink,bright?0:3,61);
     const mx=(start+end)/2,width=end-start;
     a+=txt(titles[mode],mx,cy-1,go?37:41,fg,under,stroke,width);
     if(i!==3){
       const color=darkText?'#954919':i===2?'#9cf8ff':'#ffda5e';
       a+=g(mx,cy+29,mirror(line(`M-11 0H${-width*.36}`,color,2.4,.95),0)+d(0,0,5.5,color));
     }
     a+=star(cx-28,cy-30,10)+star(w-18,16,7);
   }
   return g(x,y,`<g id="turn">${a}</g>`);
 }
 function lightColor(i){return i===3?'#fff7dd':'#fff7bf'}
 function floor(i){
   const t=styles[i],[x,y,w,h]=t.floor, ivory=i===3;
   const center=w/2;
   let a=plate(i,w,h,t.base);
   const name=ivory?brown:white,number=ivory?'#a2290f':'#ffcf51';
   const shift=i===1?1:0;
   a+=txt('Этаж',center-18,h/2+shift,36,name,ivory?'none':t.ink,ivory?0:3,w-87)+txt(5,center+52,h/2+shift,48,number,ivory?'none':t.ink,ivory?0:3);
   return g(x,y,`<g id="floor">${a}</g>`);
 }
 function help(i){
   const t=styles[i],x=1596,y=57;
   let a;
   if(i===0)a=g(-54,-47,plate(i,108,94,t.btn));
   if(i===1)a=seal(0,0,48,t.q);
   if(i===2)a=g(-59,-46,plate(i,118,92,t.btn))+mirror(shard(-44,3,.52),0);
   if(i===3)a=g(-56,-46,plate(i,112,92,'paper'));
   if(i===4)a=g(-50,-45,plate(i,100,92,t.q));
   a+=question(0,-2,.93,i===3?'#74340d':sun,i===3?'#fff3c2':navy);
   a+=star(i===1?-31:-36,-31,6.6);
   return g(x,y,`<g id="help">${a}</g>`);
 }
 function menu(i){
   const t=styles[i],ivory=i===3;
   const mark=ivory?brown:sun;
   const stroke=ivory?0:2.4;
   const bars=[-11,0,11].map(y=>rect(-16, y-3.5,32,7,3,mark,t.ink,ivory?0:1.6)).join('');
   return g(1677,12,`<g id="menu">${plate(i,219,91,t.base)+g(47,45,bars)+txt('Меню',132,45,34,ivory?brown:white,t.ink,stroke,115)}</g>`);
 }
 function hero(i,name){
   const t=styles[i],ivory=i===3;
   let a=plate(i,228,70,t.btn,true);
   a+=icon('helm',40,35,43);
   a+=txt(name,137,35,32,ivory?brown:white,t.ink,ivory?0:3.4,139);
   return `<g id="path">${g(15,150,a)+tree(287,185,t)}</g>`;
 }
 // Match the health surround without touching the portrait, hearts or either number.
 function health(i){
   const t=styles[i],rim=i===3?url('antique'):t.rim;
   const shape='M74 12H553L571 30V120L553 138H74';
   const band=line(shape,black,13)+line(shape,rim,7)+
   line('M111 19H550L564 33V117L550 131H111',i===2?'#afedff':'#fedb73',1.45,.82);
   return `<g id="health">${band}${c(78,75,68,'none',navy,9)}${c(78,75,68,'none',rim,5.8)}${c(78,75,63,'none','#ffe5a0',1.2)}${star(34,24,7)}</g>`;
 }

 function medal(x,y,k=1){
   const outline='#41150f';
   return g(x,y,p('M-10 4L-13 22 -5 18 -1 23 0 10 5 23 9 18 15 21 9 2Z',url('ruby'),outline,2)+
    c(0,-2,14,gold,outline,2.4)+c(0,-2,10,'#ca4d1c',brown,1.8)+
    p('M0 -12L3 -5L10 -5L5 0L6 7L0 3L-6 7L-5 0L-10 -5L-3 -5Z',sun,brown,1)+star(-7,-12,4),k);
 }
 function lock(x,y,k=1){
   return g(x,y,line('M-8 0V-7C-8 -18 8 -18 8 -7V0',navy,8)+
     line('M-8 0V-7C-8 -18 8 -18 8 -7V0','#ffdd87',4.4)+rect(-13,-3,26,19,4,gold,black,2)+
     c(0,4,3,navy)+line('M0 5V10',navy,3),k);
 }
 function scroll(x,y,scale){
   const a=p('M-34 -21H32Q23 -2 32 21H-34Q-26 0 -34 -21Z',url('paper'),brown,4)+
     mirror(rect(-37,-24,14,48,7,url('roll'),brown,3.8)+line('M-33 -19V14','#ffecb6',2),0)+
     rect(-6,-21,12,43,3,url('rubyRed'),brown,3)+medal(0,4,.86);
   return g(x,y,rot(-23,a),scale);
 }
 const goals=[
  {lines:['Победи 12','врагов','с топором'],count:'0/12',accent:'#59e2b9',body:'pine'},
  {lines:['Выбери 2','таланта'],count:'0/2',accent:'#7bcbff',body:'nightBlue'},
  {lines:['Задень','двоих','топором'],count:'0/1',accent:'#ff8d64',body:'ox'}
 ];
 function questIcon(j,x,y){
   if(j===1)return scroll(x,y,.79);
   return g(x,y,icon('axe',0,2,68)+star(-20,-17,5.6)+star(23,12,4.7));
 }
 function goal(i,j){
   const {lines,count,accent,body}=goals[j];
   const t=styles[i],ivory=i===3,w=302,h=203;
   const ink=ivory?'#4b210c':white;
   const profile=[
     cut(1,1,300,201,15),
     'M2 3H300V179L151 201 2 179Z',
     'M19 1H283L301 19V185L281 202H21L1 185V19Z',
     'M2 4Q68 -2 151 4T300 3L296 26 301 52 298 110 301 172 295 199Q210 205 151 199T4 200L1 177 5 140 1 77Z',
     'M1 1H301V171L284 189 151 202 18 189 1 171Z'
   ][i];
   const bg=ivory?'page':i===0?'panel':i===2?'indigo':body;
   let a=g(0,3,p(profile,black,black,4.2))+p(profile,url(bg),ivory?'#8f421a':i===1||i===4?gold:accent,2.65);
   if(i===2||i===4||i===1)a+=p(profile,url(i===2?'facet':'runic'));
   if(i===0)a+=mirror(p('M2 19L19 2H51L43 9H22L9 22V42L2 50Z',gold,navy,1.3),w);
   if(i===2)a+=mirror(p('M1 69V18L19 1 43 1 12 27Z',metal,navy,1.5),w);
   if(ivory)a+=mirror(stud(14,15,4.3)+stud(14,181,4.3),w);
   const cx=57,cy=56;
   if(i===2)a+=g(cx,cy,p('M0 -44L39 -22V22L0 44L-39 22V-22Z',url(body),accent,2.6));
   else if(i===0)a+=p(cut(17,16,80,80,16),url(body),navy,4)+p(cut(19,18,76,76,14),'none',accent,2);
   else if(i===4)a+=g(cx,cy,p('M-39 -35L0 -43 39 -35 36 7Q34 30 0 46Q-34 30 -36 7Z',url('panel'),gold,2.6));
   else a+=c(cx,cy,40,ivory?'#f4b655':url('panel'),ivory?brown:gold,2.6);
   a+=questIcon(j,cx,cy);
   lines.forEach((s,k)=>{a+=txt(s,196,55+(k-(lines.length-1)/2)*28,27.5,ink,t.ink,ivory?0:2,182)});
   const y=122, track=ivory?'#64361e':'#020b14';
   a+=txt(count,63,y,32,ivory?brown:i===0?accent:white,navy,ivory?0:2.4,92);
   a+=rect(121,y-9,157,18,9,track,ivory?'#8e491b':'#62708b',1.8)+rect(124,y-6,151,12,6,ivory?'#985022':'#071423');
   a+=p(cut(25,149,252,36,9),ivory?'#d69852':'#030d17',ivory?'#914918':'#0a111f',1.5,'opacity=".76"');
   a+=lock(62,166,.75)+medal(100,164,.8)+txt('Медаль',183,166,24,ivory?'#411d0c':'#ffce57',navy,ivory?0:1.5);
   return `<g id="goal-${j}">${a}</g>`;
 }
 function questButton(i){
   const t=styles[i],ivory=i===3;
   return plate(i,300,78,t.btn)+scroll(51,39,.63)+txt('Квесты',158,38,38,ivory?brown:white,t.ink,ivory?0:3,148)+
     chevrons(254,39,.69,ivory?brown:gold,ivory?'#ffe9b7':t.ink);
 }
 function quests(i){
   const t=styles[i],ivory=i===3;
   const outside=cut(0,0,335,784,24);
   let a=g(0,4,p(outside,black,black,6))+p(outside,t.rim,black,4.5)+
     p(cut(6,6,323,772,20),url(['panel','ox','indigo','timber','pine'][i]),t.ink,3.6)+
     p(cut(11,11,313,762,17),'none',ivory?brown:'#e0bd79',1.1,'opacity=".68"');
   if(ivory)a+=p(cut(6,6,323,772,20),url('grain'));
   a+='<g id="quests-button">'+g(17.5,17,questButton(i))+'</g>';
   a+=line('M30 109H305',navy,3)+line('M30 108H305',t.rim,1.8);
   for(let j=0;j<3;j++)a+=g(16.5,121+j*216,goal(i,j));
   return g(1566,145,`<g id="quests">${a}</g>`);
 }
 function art(i,mode=1,left=3,name='Берсерк'){
   return health(i)+hero(i,name)+floor(i)+turn(i,mode,left)+help(i)+menu(i)+quests(i);
 }
 function svg(i,mode=1,left=3,name='Берсерк',prefix='battle'){
   const content=defs()+art(i,mode,left,name);
   return `<svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080" viewBox="0 0 1920 1080" stroke-linecap="round" stroke-linejoin="round" text-rendering="geometricPrecision">${content.replaceAll('id="',`id="${prefix}-`).replaceAll('url(#',`url(#${prefix}-`)}</svg>`;
 }
 return {styles,titles,svg,defs,art,turn,hero,menu,floor,help,quests,questButton,health};
})();
