'use strict';
const svg=(w,h,body,cls='art')=>`<svg class="${cls}" aria-hidden="true" viewBox="0 0 ${w} ${h}" preserveAspectRatio="none" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`;
const P=(d,fill='none',s='none',width=0,more='')=>`<path d="${d}" fill="${fill}" stroke="${s}" stroke-width="${width}" ${more}/>`;
const G=(x,y,b,k=1,l=k)=>`<g transform="translate(${x} ${y}) scale(${k} ${l})">${b}</g>`;
const C=(x,y,r,fill,s='none',width=0)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${s}" stroke-width="${width}"/>`;
const rot=(angle,body)=>`<g transform="rotate(${angle})">${body}</g>`;
const diamond=(x,y,r,fill,outline='#180e15',s=1.5)=>P(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,fill,outline,s);
const shine=(x,y,r=8,color='#fff9dd')=>G(x,y,P('M0 -12Q1 -1 10 0Q1 1 0 12Q-1 1 -10 0Q-1 -1 0 -12Z',color),r/10);
const ref=id=>`url(#tree-${id})`;
const gold=ref('gold'),steel=ref('steel'),edge='#110e17';
const run=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
function seeded(n){return ()=>((n=(n*16807)%2147483647)/2147483647)}
function defs(){
 const palettes={
  gold:'ffffcb ffda5d bf5d0c ffda54 fff2ae', steel:'f0fcff 92eafa 4275ae 75cdff e7ffff',
  plate:'364f78 172d4e 10192f',night:'1a2a46 101c34 091123',teal:'134843 0a2b31 081e26',ice:'324068 1c2351 091630',
  bark:'764322 442014 200f12',amber:'ffed92 ffc64e f69014',reed:'627c38 2a5834 103930',
  red:'ff7652 b92b28 76131a',blue:'57bbff 215eb7 0e357c',green:'74d15a 258649 0b512d',indigo:'aa88ff 6349ad 362369',pine:'47dacc 0e867d 06504b',
  jade:'b8ffd6 34edc2 199488 50ffd8',paper:'e7b469 fce3ac f6d79a eac38b',
  sky:'101336 182753 16426a 126477 12213d',veil:'11548d 5efadf 40ffce',leaf:'fef2a2 e7ad4a a86719',
  spine:'d08e4a 8e471c 552f19',plank:'4c2318 844126 4f2317',cover:'e09b49 9a491d 612412'
 };
 let body=Object.entries(palettes).map(([id,t])=>{
   const colors=t.split(' ');
   return `<linearGradient id="tree-${id}" x2="0" y2="1">${colors.map((v,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="#${v}"/>`).join('')}</linearGradient>`;
 }).join('');
 body+=`<linearGradient id="tree-aurora" x2="0" y2="1"><stop stop-color="#695cea" stop-opacity="0"/><stop offset=".48" stop-color="#72cdff" stop-opacity=".1"/><stop offset=".93" stop-color="#49ffdb" stop-opacity=".78"/><stop offset="1" stop-color="#40ffbf" stop-opacity=".1"/></linearGradient>
 <radialGradient id="tree-glow"><stop stop-color="#fffab4" stop-opacity=".95"/><stop offset=".19" stop-color="#ffce5c" stop-opacity=".32"/><stop offset="1" stop-color="#e68517" stop-opacity="0"/></radialGradient>
 <radialGradient id="tree-pool"><stop stop-color="#568259" stop-opacity=".5"/><stop offset="1" stop-color="#061a23" stop-opacity="0"/></radialGradient>
 <pattern id="tree-hatch" width="13" height="13" patternUnits="userSpaceOnUse"><path d="M-1 1L1 -1M-1 14L14 -1M12 14L14 12" stroke="white" opacity=".038" stroke-width="2"/></pattern>
 <pattern id="tree-weave" width="40" height="50" patternUnits="userSpaceOnUse"><path d="M0 25L20 0L40 25L20 50ZM11 25L20 12L29 25L20 38Z" stroke="#ffe8a6" fill="none" opacity=".07" stroke-width="1.7"/></pattern>`;
 return `<svg class="defs" aria-hidden="true" width="0" height="0"><defs>${body}</defs></svg>`;
}
function glyph(name){
 const d={
  back:'M37 24H8m15-14L8 24l15 14',check:'M7 25l11 11L41 12',
  paths:'M24 39V19M9 10V20L24 31L39 20V10M17 8L24 15L31 8',
  shared:'M5 26L14 15L25 26L34 15L43 26M5 26L14 37L24 26L34 37L43 26M24 5L31 12L24 19L17 12Z',
  boosts:'M8 35L24 22L40 35M8 22L24 9L40 22M24 23V42',
  active:'M6 9L24 4L42 9V24Q40 35 24 44Q8 35 6 24ZM15 23L22 30L34 17',
  hour:'M9 5H39M9 43H39M13 5Q12 17 24 23Q36 17 35 5M13 43Q12 31 24 24Q36 31 35 43',
  lock:'M13 21V15C13 0 35 0 35 15V21M8 21H40V42H8ZM24 29V34',
  close:'M12 12L36 36M12 36L36 12', left:'M29 9L14 24L29 39',right:'M19 9L34 24L19 39'
 }[name];
 return svg(48,48,P(d,'none','currentColor',name==='check'?7:4.6),'glyph');
}
function bevel(w,h,b=0,c=18){
 const r=Math.max(3,c-b*.54);
 return `M${b+r} ${b}H${w-b-r}L${w-b} ${b+r}V${h-b-r}L${w-b-r} ${h-b}H${b+r}L${b} ${h-b-r}V${b+r}Z`;
}
function corner(f){
 const d='M1 46V16L16 1H51L43 9H20L9 20V38Z M15 33V23L23 15H35L28 22H23V27Z';
 return P(d,f,edge,1.8)+diamond(11,11,5,'#fffada',edge,1);
}
function panel(w,h,fill='night',rim='gold',detail=true,r=20){
 const a=ref(rim),s=bevel(w,h,3,r);
 let shape=P(s,a,edge,5.5)+P(bevel(w,h,8,r),ref(fill),edge,2.8)+P(bevel(w,h,10,r),ref('hatch'))+P(bevel(w,h,13,r),'none',rim==='steel'?'#86acda':'#c49553',1.25,'opacity=".68"');
 if(detail){
  const k=corner(a);
  shape+=G(7,7,k)+G(w-7,h-7,k,-1,-1)+G(w-7,7,k,-1,1)+G(7,h-7,k,1,-1);
 }
 return svg(w,h,shape,'plate');
}
function decoration(){
 const wing=P('M0 18H69L80 8H100L91 17H81L73 24H22Z',gold,edge,2.2)+P('M38 31H80L87 25H100L92 36H53Z',gold,edge,2.2);
 return svg(270,46,G(4,0,wing)+G(266,0,wing,-1,1)+diamond(135,22,18,gold,edge,2.6)+diamond(135,22,10,ref('red'))+shine(131,18,4),'deco');
}
function joiner(){
 return svg(340,20,P('M4 10H143M197 10H336','none','currentColor',2)+diamond(170,10,9,'currentColor','none',0)+diamond(151,10,3.8,'currentColor','none',0)+diamond(189,10,3.8,'currentColor','none',0),'joiner');
}
function crest(){
 const stroke='M12 40L42 10L63 31L48 46L31 29L15 45L40 70L70 40L40 10L10 40L40 70L54 56';
 return svg(80,80,P(stroke,'none','#271406',10)+P(stroke,'none',gold,5.3),'crest');
}

function starscape(){
 const random=seeded(9128);
 let ink=P('M0 0H1600V900H0Z',ref('sky'));
 for(let i=0;i<5;i++){
   const y=390-55*i;
   ink+=`<g opacity="${.27-i*.025}">`+P(`M-80 ${y-130} Q${394-i*45} ${y+105} 750 ${y-50} T1680 ${y-45}L1680 -280H-80Z`,ref('aurora'))+'</g>';
 }
 ink+=run(435,i=>{
   const x=random()*1600,y=random()*730;
   return i%27===0?shine(x,y,3+random()*5,'#c7ebff'):C(x,y,random()*1.7+.3,i%4===0?'#99b1ee70':'#eff8ff99');
 });
 for(let i=0;i<3;i++){
   let x=-20,s=745+i*57;
   const body=['#285586','#15375d','#0d2044'][i],bright=['#87b6d2','#4884b0','#255583'][i];
   while(x<1650){
     const y=s-random()*130-22,w=80+random()*143;
     ink+=P(`M${x-w} ${s}L${x} ${y}L${x+w} ${s}V930H${x-w}Z`,body);
     ink+=P(`M${x-w} ${s}L${x} ${y}l${-w*.1} ${(s-y)*.51} -9 -6 -21 25 3 -14Z`,bright);
     x+=w*.75;
   }
 }
 for(let i=0;i<70;i++){
   const h=46+random()*125;
   ink+=G(random()*1600,875+random()*40,P('M-3 0V-16H-35L-17 -43H-27L-10 -67H-20L0 -110L20 -67H10L27 -43H17L35 -16H3V0Z','#07152d'),h/110);
 }
 return svg(1600,900,ink,'backart');
}
function compass(x,y,r,opacity=.45){
 const col='#80d6fc';
 let b=C(0,0,r,'none',col,1.2)+C(0,0,r-10,'none',col,1)+C(0,0,r*.72,'none',col,1.5);
 b+=run(96,i=>rot(i*3.75,P(`M0 ${-r}v${i%4?5:13}`,'none',col,i%4?1:2)));
 b+=run(8,i=>rot(i*45,P(`M0 ${i%2?-r*.75:-r*.99}L-35 0L35 0Z`,'#4279af33',col,1.5)));
 return `<g opacity="${opacity}">${G(x,y,b)}</g>`;
}
function worldtree(){
 const random=seeded(97);
 const leaf=(x,y,k,a,f)=>G(x,y,rot(a,P('M0 0Q-25 -5 -8 -34Q10 -17 0 0Z',f,'#021d20',1)+P('M0 0L-7 -26','none','#fce98055',1.4)),k);
 let b=C(515,259,510,ref('pool'))+`<g opacity=".22">${C(515,272,223,'none','#edc262',1.5)+C(515,272,230,'none','#edc262',1.1)}</g>`;
 const trunk='M515 552C479 458 543 384 493 333S455 205 504 154Q551 93 516 2';
 b+=P(trunk,'none','#041c20',56)+P(trunk,'none','#845125',47)+P(trunk,'none','#40291f',34);
 for(let flip=0;flip<2;flip++){
   let a='';
   const pipes=[
    'M502 358Q458 251 395 245T236 169Q202 135 87 130',
    'M527 318C394 211 542 159 323 89',
    'M511 345C400 306 387 358 261 334S139 346 84 393',
    'M522 440C403 368 419 475 271 426Q212 403 99 485',
    'M512 398C484 244 604 170 460 53',
    'M482 291Q341 231 277 263T93 235',
    'M526 328C502 186 346 196 186 188Q102 179 56 119',
    'M538 538C489 492 428 538 344 496T102 528',
    'M532 555Q442 501 366 536T135 534'
   ];
   for(const [i,d]of pipes.entries()){
     const k=[21,16,13,16,14,9,7,9,5][i];
     if(i===2||i===6)continue;
     a+=P(d,'none','#081c1b',k+4)+P(d,'none','#905627',k)+P(d,'none','#3a2a19',k*.64)+P(d,'none','#dfaa4f',Math.max(.8,k*.105));
   }
   for(let i=0;i<134;i++){
    const x=18+random()*485,y=random()**1.65*191;
    const tone=['#20573b','#317445','#548641','#174336','#629848','#365825','#ac9146'][i%7];
    a+=leaf(x,y,.4+random()*.82,random()*150-80,tone);
   }
   for(let i=0;i<36;i++)a+=leaf(39+random()*435,514+random()*65,.4+random()*.86,random()*130-55,i%3?'#1f573f':'#649151');
   b+=flip?G(1030,0,a,-1,1):a;
 }
 b+=run(74,i=>{const x=20+random()*990,y=5+random()*527;return i%5?C(x,y,random()*2+.7,'#ffec8aa8'):C(x,y,27,ref('glow'))+shine(x,y,4)});
 return b;
}
function paperBackground(){
 const random=seeded(108);
 const page=P('M0 64L12 39Q199 8 406 29L494 47V734Q288 687 8 731Z','#874323',edge,4)+
   run(4,i=>G(3*i,-5*i,P('M6 57Q141 27 322 34Q401 32 483 55L486 715Q275 679 11 716Z',i===3?ref('paper'):'#e9be7f','#834422',2)));
 let book=P(bevel(1544,766,3,18),ref('cover'),'#2a0f0b',6)+G(6,5,page,2.053,1.025)+G(1537,5,page,-1.03,1.025);
 book+=run(430,i=>C(50+random()*1440,60+random()*647,.6+random()*2,i%5?'#67350c0d':'#fff4c537'));
 book+=P('M1024 46V714','none','#56230f',12)+P('M1026 46V714','none','#ad632c',3);
 for(let i=0;i<10;i++){
   const y=84+i*65;
   book+=C(991,y,9,'#4e2314')+C(1056,y,9,'#4e2314');
   const d=`M991 ${y}q32 -24 65 0`;
   book+=P(d,'none','#51261a',11)+P(d,'none',gold,6)+P(d,'none','#ffe5a0',1.4);
 }
 return svg(1544,766,book,'book-bg');
}
function ribbon(w,h,tone){
 const d=`M10 19H${w-10}V${h-55}L${w/2} ${h-5}L10 ${h-55}Z`;
 const inner=`M20 31H${w-20}V${h-62}L${w/2} ${h-17}L20 ${h-62}Z`;
 const arm=`M38 10H${w-38}V37H38Z`;
 const peg=C(22,20,19,gold,'#210f0e',4)+diamond(22,20,12,'#623115','#140b13',2)+diamond(22,20,6,gold);
 let b=P(d,ref(tone),'#26100e',8)+P(d,ref('weave'),'#ffcb64',3)+P(inner,'none','#ffcf77',1.6)+P(arm,ref('bark'),edge,3);
 b+=P(`M15 20H${w-15}`,'none','#341610',20)+P(`M15 13H${w-15}V27H15Z`,gold,edge,2)+peg+G(w,0,peg,-1,1);
 b+=diamond(w/2,h-32,14,gold,'#361710',2)+diamond(w/2,h-32,7,'#91480a');
 return svg(w,h,b,'banner-bg');
}
