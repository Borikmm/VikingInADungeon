'use strict';
const svg=(w,h,body,cls='',box=`0 0 ${w} ${h}`)=>`<svg class="${cls}" aria-hidden="true" viewBox="${box}" preserveAspectRatio="none" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`;
const P=(d,fill='none',s='none',width=0,more='')=>`<path d="${d}" fill="${fill}" stroke="${s}" stroke-width="${width}" ${more}/>`;
const G=(x,y,b,k=1,l=k)=>`<g transform="translate(${x} ${y}) scale(${k} ${l})">${b}</g>`;
const C=(x,y,r,fill,s='none',width=0)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${s}" stroke-width="${width}"/>`;
const rot=(angle,body)=>`<g transform="rotate(${angle})">${body}</g>`;
const tint=(a,body)=>`<g opacity="${a}">${body}</g>`;
const diamond=(x,y,r,fill,outline='#180e15',s=1.5)=>P(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,fill,outline,s);
const shine=(x,y,r=8,color='#fff9dd')=>G(x,y,P('M0 -12Q1 -1 10 0Q1 1 0 12Q-1 1 -10 0Q-1 -1 0 -12Z',color),r/10);
const ref=id=>`url(#reward-${id})`;
const gold=ref('gold'),steel=ref('steel'),edge='#180f15',ink='#0a1322';
const run=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
const mirror=(w,s)=>s+G(w,0,s,-1,1);
function seeded(n){return ()=>((n=(n*16807)%2147483647)/2147483647)}
const paints={
 grey:['f4f3dc','b0bcc5','66748a','354557','192a41'],
 green:['d7ffa7','76eb85','20a66b','076546','073534'],
 blue:['c3f4ff','69cdff','3089dd','20489d','102651'],
 violet:['ffe2ff','e296ff','ad4aed','6a269c','321953'],
 red:['fff3ac','ff995b','eb4834','a11625','541525'],
 jade:['d1fff5','57e3cd','15a29e','0a655f','073938']
};
const hues=['','grey','green','blue','violet','red'];
const hue=t=>t.path?t.trait:hues[t.level];
const swatch=t=>paints[hue(t)].map(c=>'#'+c);
const gradients={
 gold:'fff9c9 ffd95f c77618 9d4e14 f9b937 fff0a8',
 copper:'ffdf97 dc9443 944422 66311b e9a445',
 steel:'f1fbff 8dacc2 466079 25354d 8faabb d2e5e3',
 frost:'fffdec a7faff 51cbdc 4682ac e1fdff',
 amber:'ffef93 ffcd44 f5aa25 dc7614',teal:'3cb383 167254 0b4b42 0b342f',
 dark:'263953 1c2b43 101c34 0c1527',night:'132945 0a162b 061322',
 velvet:'f1552d b02816 740e14 4d1119',pine:'276651 10432f 06362b 072620',
 cover:'8c4327 512114 391910 623418',vellum:'e2a861 ffdf96 fff1c5 f6d78e d79951',
 page:'e4ad68 ffe5aa fff2cc ffe7af efbc73',sapphire:'214574 142551 0a1c42 08152d',
 arctic:'071836 153961 188597 9ad992 306478 0e2048',
 glacier:'d9fffa 8df8ef 49cee0 3590bf',sand:'fff5c7 ffdb71 db9134',wood:'3b170e c56e2b 78371b 341913 713820',
 emerald:'bcffd3 5ce8b3 128e6a 2dcd96'
};
function defs(){
 let defs='';
 function linear(id,colors,horiz=false){
   defs+=`<linearGradient id="reward-${id}" x2="${horiz?1:0}" y2="${horiz?0:1}">`+colors.map((c,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="#${c}"/>`).join('')+'</linearGradient>';
 }
 for(const [id,p] of Object.entries(gradients))linear(id,p.split(' '));
 for(const [id,p] of Object.entries(paints)){
   linear('tone-'+id,p.slice(1));linear('flag-'+id,[p[3],p[2],p[3],p[2],p[3]],true);
   linear('dusk-'+id,[p[3],p[4],'0b1528']);
   linear('glint-'+id,[p[0],p[1],p[2],p[3],p[1]]);
 }
 for(const [key,color]of [['fire','ffbb43'],['mint','48e2aa'],['light','fffddc'],['ice','6acfff']]){
   defs+=`<radialGradient id="reward-${key}"><stop stop-color="#${color}" stop-opacity=".85"/><stop offset=".34" stop-color="#${color}" stop-opacity=".35"/><stop offset="1" stop-color="#${color}" stop-opacity="0"/></radialGradient>`;
 }
 defs+=`<linearGradient id="reward-curtain" x2="0" y2="1"><stop stop-color="#4fb8ff" stop-opacity="0"/><stop offset=".52" stop-color="#63cbee" stop-opacity=".15"/><stop offset=".83" stop-color="#30eecc" stop-opacity=".92"/><stop offset="1" stop-color="#d5fa96" stop-opacity=".15"/></linearGradient>
 <pattern id="reward-weave" width="36" height="44" patternUnits="userSpaceOnUse"><path d="M0 22L18 0L36 22L18 44ZM11 22L18 12L25 22L18 32Z" stroke="#fff9cd" fill="none" opacity=".092" stroke-width="1.7"/></pattern>
 <pattern id="reward-grain" width="49" height="67" patternUnits="userSpaceOnUse">${run(21,i=>P(`M${19*i%48} ${23*i%67}h${1+i%7}`,'none','#692905',.6,'opacity=".19"'))}</pattern>
 <pattern id="reward-metal" width="12" height="12" patternUnits="userSpaceOnUse">${P('M-1 1L1 -1M-1 13L13 -1M11 13L13 11','none','#f8f6df',1.5,'opacity=".046"')}</pattern>`;
 return `<svg width="0" height="0" class="defs"><defs>${defs}</defs></svg>`;
}
function bevel(w,h,c=16,m=0){
 return `M${m+c} ${m}H${w-m-c}L${w-m} ${m+c}V${h-m-c}L${w-m-c} ${h-m}H${m+c}L${m} ${h-m-c}V${m+c}Z`;
}
const rivet=(x,y,r=5,col=gold)=>C(x,y,r,col,edge,1.5)+C(x-1,y-1,r*.48,'#fff5ba');
function coin(x,y,r,bg=ref('teal'),metal=gold){
 return C(x,y,r,metal,edge,3)+C(x,y,r*.84,bg,edge,2)+C(x-r*.16,y-r*.42,r*.19,'#fff6b8');
}
const star=()=>P('M12 1L15 8L23 9L17 15L19 23L12 19L5 23L7 15L1 9L9 8Z',gold,'#391d13',1.25)+P('M12 3L12 14L3 10L10 9Z','#fffbc1');
function stars(n){
 return svg(26*n,26,run(n,i=>G(26*i+1,1,star())),'stars');
}
function sigil(name){
 const d={
  check:'M9 24L19 35L40 12',back:'M40 24H8L23 9M8 24L23 39',arrow:'M10 24H39L27 12M39 24L27 36',
  clock:'M12 5H36M12 43H36M15 5Q15 17 24 24Q33 17 33 5M15 43Q15 31 24 24Q33 31 33 43',
  rank:'M8 34L24 22L40 34M8 21L24 9L40 21',warn:'M4 40L24 6L44 40Z M24 19V26M24 33V34',
  return:'M37 18A15 15 0 1 0 39 29M38 5V19H25',ok:'M17 25L22 30L33 17M24 3L43 12V32L24 45L5 32V12Z'
 }[name];
 let icon='';
 if(name==='eye')icon=P('M2 24Q24 -7 46 24Q24 55 2 24Z','#fff6da','#ffc341',3)+C(24,24,12,ref('emerald'),ink,2.4)+C(24,24,6,ink)+C(28,18,3.8,'#fff');
 else if(name==='roll')icon=rot(0,G(24,24,rot(-14,P('M-17 -12L-11 -18H12L18 -12V12L12 18H-11L-17 12Z',ref('amber'),edge,2.2)+C(-8,-8,3.6,edge)+C(0,0,3.6,edge)+C(8,8,3.6,edge))))+P('M38 3L45 4L43 10','none','#ffda7a',2);
 else if(name==='video')icon=P('M6 9H41V39H6Z',ref('amber'),edge,2)+P('M19 15L35 24L19 33Z',ink);
 else icon=P(d,'none','currentColor',name==='check'?6:4);
 return svg(48,48,icon,'sigil '+name);
}
function flare(x,y,r,col){
 return G(x,y,tint(.35,run(28,i=>rot(i*360/28,P(`M-3 -18L0 -${i%2?r:r*.78}L3 -18Z`,col)))));
}
function axe(){
 return P('M-7 81L-5 -54H6L7 81Z',ref('wood'),edge,4)+P('M-7 20L7 28M-7 35L7 43M-7 50L7 58','none','#ffc25c',3)+P('M-10 -25H10V-2H-10ZM-10 73H10V84H-10Z',gold,edge,3)+
   mirror(0,P('M-4 -46Q-21 -43 -39 -57Q-59 -34 -44 -8Q-28 -27 -4 -24Z',steel,edge,4)+P('M-39 -55Q-48 -35 -37 -15L-44 -9Q-57 -32 -39 -55Z','#e7fbff','#314967',1.6)+P('M-28 -41L-35 -31L-24 -27L-17 -37Z',gold,edge,1.5))+
   P('M-11 -53L0 -60L11 -53V-20L0 -14L-11 -20Z',gold,edge,3)+diamond(0,-38,7,'#f4542a',edge,2);
}
function filigree(w,h){
 const corner=P('M1 50V17L17 1H59L49 10H23L10 23V42ZM16 36V24L25 15H43L35 22H28L22 28Z',gold,edge,2)+diamond(12,12,5,'#fff8c5',edge,1);
 const top=mirror(w,G(6,6,corner));
 return top+G(0,h,top,1,-1);
}
function sprig(len,color='#86c683'){
 let b=P(`M-4 0Q${len*.5} 2 ${len} -32`,'none','#a7752b',4);
 b+=run(8,i=>{
    const f=i/8,x=len*f,y=-32*f*f,s=1.18-f*.44;
    return G(x,y,rot(-f*22,P('M0 0Q-9 -16 -2 -29Q13 -15 0 0Z',i%3?color:'#c7d878','#1d3524',1.6)+P('M0 0L-1 -22','none','#fcea86',1.3)),s,i%2?s:-s*.8);
 });
 return b+diamond(len,-32,7,gold,edge,1.6);
}

function insignia(kind,t){
 const [pale,light,base,shade,deep]=swatch(t),metal=kind===4?ref('frost'):gold;
 const disk=C(150,110,92,metal,edge,5)+C(150,110,83,deep,ink,3)+C(150,110,78,ref('tone-'+hue(t)),'#191419',3)+C(150,112,71,ref(kind===4?'ice':'light'));
 const rings=C(150,110,87,'none',ink,2.4)+C(150,110,80,'none',pale,2,'') ;
 const bolts=G(150,110,run(8,i=>rot(22.5+45*i,rivet(0,-87,4))));
 let b='';
 if(kind===0){
   b=G(150,105,rot(-62,G(0,-36,axe())),1.33)+G(150,105,rot(62,G(0,-36,axe())),1.33)+disk+rings+bolts;
   b+=mirror(300,G(35,110,diamond(0,0,15,gold,edge,3)+diamond(0,0,9,light,edge,2)));
 }else if(kind===1){
   const limb=P('M99 181C45 169 34 71 87 28Q57 69 70 84Q48 62 44 31L40 63Q18 49 24 11Q9 45 26 70L56 97Q43 107 17 86Q23 106 64 123L90 175Z',ref('copper'),'#301908',3);
   b=mirror(300,limb)+disk+rings+mirror(300,G(164,199,rot(-31,sprig(90)),1.2))+
      diamond(150,202,15,gold,edge,3)+diamond(150,202,9,ref('emerald'),edge,2);
 }else if(kind===2){
   const wing=P('M90 73Q30 69 4 25Q-2 62 35 86L13 81Q24 108 58 116L39 117Q59 138 89 137Z',gold,edge,4)+P('M86 83Q33 74 14 48Q40 82 86 91M83 106Q53 104 37 94L81 117Z',pale,edge,2);
   b=mirror(300,wing)+C(150,110,104,ref('fire'))+disk+bolts;
 }else if(kind===3){
   b=disk+bolts+G(150,110,run(8,i=>rot(45*i,diamond(0,-91,6,shade,edge,1))));
 }else{
   b=C(150,110,108,'none',pale,1.3)+G(150,110,run(16,i=>rot(i*22.5,P('M-10 -81L0 -107L10 -81Z',i%2?pale:light,'#183c64',1.8))))+disk+rings;
   b+=mirror(300,diamond(30,110,18,ref('frost'),ink,2)+diamond(30,110,11,light,ink,2));
 }
 return svg(300,220,b+shine(91,44,12),'mount');
}
function skyLayer(w,h,seed=5){
 const rnd=seeded(seed);
 let b=P(`M0 0H${w}V${h}H0Z`,ref('arctic'));
 for(let i=0;i<5;i++){
   const y=h*(.25+i*.065);
   b+=tint(.46-i*.053,P(`M0 ${y-h*.08} C${w*.3} ${y+h*.35} ${w*.53} ${y-h*.27} ${w} ${y}V0H0Z`,ref('curtain')));
 }
 b+=run(102,i=>{const x=rnd()*w,y=rnd()*h*.62;return i%14===0?shine(x,y,4+4*rnd()):C(x,y,rnd()+.6,'#ebffff')});
 for(let i=0;i<3;i++){
   let x=0;
   while(x<w+80){
     const y=h*(.56+.105*i-rnd()*.23),l=w*(.12+rnd()*.13);
     b+=P(`M${x-l} ${h}L${x} ${y}L${x+l} ${h}Z`,['#426690','#203f69','#0c2442'][i])+
       P(`M${x-l*.52} ${y+(h-y)*.52}L${x} ${y}L${x+l*.27} ${y+(h-y)*.27}L${x+4} ${y+12}l-9 12 -5 -4Z`,['#bde6e7','#84b8cd','#315278'][i]);
     x+=l*.5;
   }
 }
 b+=run(Math.round(w/14),i=>G(i*14,h,P('M-5 0V-12H-28L-14 -34H-24L-7 -61H-17L0 -100L17 -61H7L24 -34H15L27 -12H5V0Z','#061729'),.16+.75*rnd()));
 return b;
}
function heroArt(t,kind,idx){
 const [pale,light,base,shade,deep]=swatch(t);
 const rnd=seeded(10+idx);
 let b='';
 if(kind===4){
    b=skyLayer(760,280,14+idx);
    b+=G(380,140,C(0,0,130,'none','#a9fbf9',1)+tint(.56,run(48,i=>rot(i*7.5,P(`M0 -130v${i%4?5:12}`,'none','#e0ffff',1.6)))));
    return svg(760,280,b,'view');
 }
 if(kind===3)return '';
 if(kind===0){
   b=P('M4 0H426V206L215 252L4 206Z',ref('dusk-'+hue(t)))+tint(.26,P('M4 0H426V206L215 252L4 206Z',ref('weave')));
   b+=mirror(430,tint(.42,P('M10 208V122H40V79H58V132H81V171H108V182H138V229Z',ink)+run(5,i=>P(`M${22+i*16} ${158+i%2*13}v17`,'none',light,4))));
   b+=P('M8 209L215 252L422 209','none',gold,4);
 }else if(kind===1){
   b=P('M3 109Q10 51 84 47Q151 43 215 4Q279 43 346 47Q420 51 427 109V226Q215 283 3 226Z',ref('dusk-'+hue(t)));
   b+=mirror(430,G(208,54,rot(12,sprig(164,'#6bac6c')),1.09));
   b+=tint(.45,run(15,i=>G(10+i*29,226,P('M-18 0L-8 -22H-14L-5 -43H-10L0 -79L10 -43H5L14 -22H8L18 0Z','#021b23'),.6+rnd()*1.64)));
   b+=P('M5 226Q215 283 425 226','none',gold,4);
 }else{
   b=mirror(430,tint(.6,P('M16 28L119 208L7 330Z',shade)+P('M16 28L119 208','none',pale,3)));
   b+=G(215,142,C(0,0,124,'none',light,1.5)+run(40,i=>rot(i*9,diamond(0,-116,4,pale,'none',0))));
 }
 b+=flare(215,133,173,pale)+C(215,128,124,ref('light'));
 const sparks=t.level>=4?7:3;
 b+=run(sparks,i=>{const x=(i%2?406:24)+(i%2?-1:1)*rnd()*100,y=78+rnd()*120;return C(x,y,12,ref('fire'))+shine(x,y,3+rnd()*5)});
 return svg(430,265,b,'view');
}
function frame(kind,t,wide=false){
 const h=670,w=430,[pale,light,base,shade,deep]=swatch(t),color=hue(t);
 const a=ref('glint-'+color);
 let b='';
 if(kind===0){
    b=P(bevel(w,h,32,3),gold,ink,6)+P(bevel(w,h,28,9),ref('dark'),edge,3)+P(bevel(w,h,22,14),ref('metal'),a,2.4);
    b+=filigree(w,h);
    b+=mirror(w,P('M4 102L16 117V213L4 228Z',a,edge,2)+rivet(9,124,4)+rivet(9,205,4)+P('M4 516L16 531V581L4 596Z',a,edge,2));
    b+=P('M110 660H320','none',a,3)+diamond(215,660,8,gold,edge,2);
 }else if(kind===1){
    const path='M7 111Q7 56 65 48Q156 38 215 5Q274 38 365 48Q423 56 423 111V606Q423 639 394 648Q286 647 215 666Q144 647 36 648Q7 639 7 606Z';
    b=P(path,ref('page'),'#122714',13)+P(path,ref('grain'),gold,7)+P(path,'none','#8d4a0d',1.5);
    b+=mirror(w,G(17,649,rot(-13,sprig(87,'#79b462')))+G(28,608,rot(-59,sprig(66,'#639754'))));
    b+=mirror(w,P('M20 276V534L35 562','none','#ac6b25',2)+diamond(20,300,6,ref('copper'))+diamond(20,492,5,ref('copper')));
    b+=diamond(215,659,12,gold,edge,2)+diamond(215,659,8,ref('emerald'),edge,2);
 }else if(kind===2){
    const standard='M11 20H419V600L215 665L11 600Z';
    b=P(standard,ref('flag-'+color),edge,7)+P(standard,ref('weave'),gold,4);
    b+=P('M23 32H407V591L215 651L23 591Z','none',pale,2,'stroke-dasharray="6 6"');
    b+=P('M31 299L215 262L399 299V578L215 638L31 578Z',deep,gold,2.3)+P('M31 299L215 262L399 299V578L215 638L31 578Z',ref('metal'));
    b+=G(0,5,P('M1 6H429V24H1Z',gold,edge,3)+mirror(w,P('M55 0H88V27L71 40L55 27Z',ref('wood'),edge,2)+rivet(71,17,6)+rivet(12,15,10)));
    b+=diamond(215,635,14,gold,edge,2)+diamond(215,635,8,base,edge,2);
 }
 return svg(w,h,b,'frame');
}

function slab(w,h,color='dark',rim=gold,curve=17,ornate=true){
 let s=P(bevel(w,h,curve,3),rim,edge,5.5)+P(bevel(w,h,curve-3,8),ref(color),edge,2.4)+P(bevel(w,h,curve-5,11),'none','#fffcce',1.8,'opacity=".34"');
 if(ornate)s+=filigree(w,h);
 return svg(w,h,s,'plate');
}
function heading(kind){
 const w=904;
 let b='';
 if(kind===3){
   b=P('M65 19Q242 8 452 20Q662 8 839 19L856 131Q654 117 452 135Q250 117 48 131Z',ref('vellum'),edge,6);
   b+=mirror(w,P('M59 16L84 26L71 120L37 132Q8 130 27 93L13 48Q3 10 59 16Z',ref('cover'),gold,4)+P('M87 33L50 35L41 49M79 108L46 109L38 89','none',gold,4)+diamond(59,69,11,gold,edge,2));
   b+=P('M111 31Q271 22 452 33Q633 22 793 31M91 115Q276 107 452 121Q628 107 813 115','none','#a56a31',2);
 }else if(kind===1){
   const vine=G(58,118,rot(-13,sprig(112,'#4eaf73')),1.04);
   b=P('M98 54Q232 9 452 11Q672 9 806 54L769 125Q639 95 452 138Q265 95 135 125Z',ref('pine'),edge,9);
   b+=P('M98 54Q232 9 452 11Q672 9 806 54L769 125Q639 95 452 138Q265 95 135 125Z','none',gold,4);
   b+=mirror(w,vine+G(44,18,rot(37,sprig(92,'#77c36d')))+coin(118,67,30)+diamond(118,67,17,ref('emerald'),edge,3)+shine(109,55,7));
 }else if(kind===2){
   b=mirror(w,P('M10 24L204 30L215 140L10 122L53 72Z',ref('velvet'),edge,6)+P('M28 34L129 41M27 114L124 117','none',gold,4));
   const path='M105 11Q452 33 799 11L784 121Q452 145 120 121Z';
   b+=P(path,ref('velvet'),edge,10)+P(path,ref('weave'),gold,5);
   b+=mirror(w,G(99,59,rot(33,axe()),.95));
 }else if(kind===4){
   b=P('M22 46L204 31L283 9H621L700 31L882 46L744 108H598L543 136H361L306 108H160Z',ref('sapphire'),ref('frost'),4);
   b+=mirror(w,diamond(144,58,43,ref('frost'),ink,3)+diamond(144,58,33,'#153e62',ink,2)+shine(144,58,27,'#c7ffff')+
   P('M64 63L121 98H213L228 112H293','none',ref('frost'),3));
 }else{
   b=mirror(w,P('M19 48H264V105H98Z',gold,edge,4)+P('M47 58H187V94H99Z',ref('teal'),edge,3));
   b+=G(106,6,P(bevel(692,124,32,1),gold,edge,6)+P(bevel(692,124,27,7),ref('dark'),edge,2)+P(bevel(692,124,23,11),ref('metal'),'#c29146',1.3));
   b+=mirror(w,G(102,66,rot(37,axe()),.91)+rivet(186,34,5)+rivet(186,99,5));
 }
 return svg(w,145,b,'title-art');
}
function branchCrown(){
 const b=mirror(1600,G(80,159,rot(-14,sprig(298,'#4c8656')),1.4));
 const rnd=seeded(71);
 return svg(1600,370,P('M-25 168Q540 40 822 147Q1271 226 1650 92','none','#321f12',18)+P('M-25 164Q540 36 822 143Q1271 222 1650 88','none','#9c672a',6)+b+run(32,i=>{let x=rnd()*1560+20,y=rnd()*160+55;return C(x,y,22,ref('fire'))+shine(x,y,4)}),'crown');
}
function ctaPlate(kind){
 const bg=['amber','teal','amber','teal','glacier'][kind],r=kind===4?ref('frost'):gold;
 return svg(262,65,P(bevel(262,65,21,2),r,edge,4.5)+P(bevel(262,65,16,6),ref(bg),edge,1.9)+P('M15 20L25 10H237L247 20','none','#fff4bd',2,'opacity=".61"')+mirror(262,diamond(26,32,6,kind===4?'#d7ffff':gold,edge,1.5)),'cta-plate');
}
function scrollwork(w,h){
 const rnd=seeded(76);
 const bands=run(4,i=>G(6,87+i*(h-174)/3,P('M0 -16H62L73 0L62 16H0Z',ref('cover'),edge,3)+rivet(53,0,6)));
 const path=bevel(w,h,24,3);
 return svg(w,h,P(path,ref('cover'),edge,6)+P(bevel(w,h,23,11),'none',gold,2)+P(bevel(w,h,15,20),ref('vellum'),edge,4)+P(bevel(w,h,13,22),ref('grain'),'#ab6e2d',3)+
   run(74,i=>C(31+rnd()*(w-62),28+rnd()*(h-56),rnd()*3,'#90500a33'))+mirror(w,bands)+filigree(w,h),'folio');
}
function plateMark(kind){
 return svg(230,37,P('M4 19H60L75 4H94L83 15H76L64 26H16Z M226 19H170L155 4H136L147 15H154L166 26H214Z',gold,edge,2)+diamond(115,17,14,gold,edge,2)+diamond(115,17,7,kind===4?ref('frost'):ref('emerald'),edge,2),'mark');
}
