'use strict';
// GD-16. The original 887×887 atlas cell faces left. Each joint rotates around
// a point in that cell. The public origin is on the floor between the boots.
(()=>{
 const S=.208, pi=Math.PI, ink='#120e18', amber='#ffc151';
 const paths=new Map();
 function path(d){
  if(!paths.has(d))paths.set(d,new Path2D(d));
  return paths.get(d);
 }
 function at(c,x,y,angle,paint){
  c.save();c.translate(x,y);c.rotate(angle);paint();c.restore();
 }
 function cut(c,a,d){
  c.save();c.clip(path(d));c.drawImage(a,0,0);c.restore();
 }
 function part(c,a,d,x,y,angle){
  at(c,x,y,angle,()=>{c.translate(-x,-y);cut(c,a,d)});
 }
 function fill(c,d,col,w=0,edge=ink){
  c.fillStyle=col;c.fill(path(d));
  if(w){c.strokeStyle=edge;c.lineWidth=w;c.stroke(path(d))}
 }
 function line(c,x,y,u,v,col,w){
  c.strokeStyle=col;c.lineWidth=w;c.beginPath();c.moveTo(x,y);c.lineTo(u,v);c.stroke();
 }
 function glow(c,x,y,r,col,opacity){
  c.save();c.globalAlpha*=opacity;c.globalCompositeOperation='lighter';
  const g=c.createRadialGradient(x,y,0,x,y,r);
  g.addColorStop(0,'#ffffce');g.addColorStop(.21,col);g.addColorStop(1,col+'00');
  c.fillStyle=g;c.fillRect(x-r,y-r,2*r,2*r);c.restore();
 }
 // Reinstate the missing section of the haft under the separately posed fingers.
 function axe(c,a,t=0,charge=0){
  at(c,-245,-490,0,()=>{
   line(c,221,407,276,570,ink,65);line(c,221,407,276,570,'#ac4214',43);
   for(let j=0;j<7;j++)line(c,209+8*j,426+j*23,246+8*j,401+j*23,amber,14);
   cut(c,a,'M0 128H336L330 220L357 296L328 379L281 426L266 369L255 374L269 433L221 444L179 435L163 369L141 392L182 543H0Z');
   cut(c,a,'M250 539L294 511L324 590L373 748L343 767L286 702L239 549Z');
   glow(c,80,369,161,'#ff4404',.36+.07*Math.sin(7*t)+.34*charge);
   glow(c,282,260,134,'#ff6501',.33+.09*Math.sin(9*t)+.36*charge);
   glow(c,192,303,56,'#ff3201',.42+.4*charge);
  });
 }
 const leftHorn='M322 175Q382 85 476 148L449 176L411 222L405 203L392 233L416 263L383 293L325 273Z';
 const rightHorn='M543 195Q592 110 657 123Q747 134 755 218L755 302L640 303L642 242L688 241L668 216L641 232L622 248L561 235L548 216Z';
 function horn(c,a,side){
  cut(c,a,side<0?leftHorn:rightHorn);
 }
 function sparks(c,x,y,t,n,bright){
  for(let j=0;j<n;j++){
   const f=(t*(.84+.04*j)+j*.372)%1;
   const u=x+139*Math.sin(j*40)+19*Math.sin(f*9+j),v=y-205*f;
   const s=bright?'#fffccd':j%2?'#ff8b22':'#ffe477';
   line(c,u,v,u+3,v-(9+j%3*8)*Math.sin(f*pi),s,6+3*Math.sin(f*pi));
  }
 }
 function flame(c,x,y,d,t,bright){
  const f=Math.sin(9*t+x),r=Math.cos(7*t+x);
  at(c,x,y,f*.1,()=>{
   c.scale(d,d*(1+.11*r));
   fill(c,'M-41 0Q-66 -41 -36 -90Q-34 -58 -20 -71Q10 -116 -14 -159Q34 -136 25 -63Q44 -71 43 -100Q61 -48 32 -9L3 15Z',
    bright?'#ffde76':'#ff4216',7,bright?'#ffb535':'#a52613');
   fill(c,'M-20 1Q-41 -33 -14 -50Q9 -69 12 -111Q35 -78 19 -49Q21 -29 34 -43L21 -6Z',bright?'#ffffdd':'#ffd444');
   fill(c,'M-11 0Q-11 -29 8 -40L12 -3Z','#fffbea');
  });
 }
 function mask(c,a,s){
  const {phase:p,t,kind}=s,split=kind!=='lord',sun=kind==='crown',hot=!split&&p===3;
  const pulse=.5+.5*Math.sin(7*t);
  if(hot||sun){
   glow(c,514,175,288,sun?'#ffe477':'#ff4104',.7);
   if(hot)at(c,518,195,.04*Math.sin(t*7),()=>{
    c.translate(-518,-195);
    fill(c,'M481 205Q513 154 550 145Q620 69 716 117Q663 140 715 193Q636 161 597 201L534 225Z','#ff6910',12);
    cut(c,a,'M441 0H803V183L730 191Q658 70 550 193L540 171L515 198L469 171Z');
   });
   for(let j=0;j<5;j++)flame(c,435+41*j,217+(j%2)*12,.91+.2*Math.sin(j),t+j,sun);
   sparks(c,519,181,t,7,sun);
  }
  if(!split&&p===1)horn(c,a,-1);
  if(!split&&p<3)horn(c,a,1);
  fill(c,'M414 247L395 211L437 161L465 204L504 182L557 165L617 211L603 252L588 297L438 305Z','#32232b',17);
  if(p>1||split){
   fill(c,'M408 232L377 195L409 202L420 171L450 204L432 251Z','#692621',12);
   fill(c,'M388 203L410 212L419 189L429 207L410 228Z','#fe9029');
  }
  if(p===3||split){
   fill(c,'M561 246L573 189L597 201L630 183L625 215L650 237L590 260Z','#79211c',13);
   fill(c,'M583 226L582 206L598 218L618 200L610 220L628 235L604 230L589 247Z','#ff9623');
  }
  cut(c,a,'M406 268L416 219L447 182L462 193L483 178L529 123L527 199L547 162L551 211L566 229L620 245L618 277L621 304L582 342L473 398L414 374L419 312Z');
  if(p===1&&!split){
   fill(c,'M422 255L450 272L448 294L422 278ZM470 279L524 249L514 278L479 293Z','#392833',5);
  }else{
   const color=sun?'#fff885':'#ff3202';
   glow(c,437,274,55,color,.49+pulse*.21);glow(c,497,271,73,color,.55+pulse*.25);
   if(hot||sun){
    line(c,482,278,520,259,'#fffada',9);
    glow(c,452,230,63,'#ff6a17',.6);
   }
  }
 }
 // A gauntlet and the two links of a bent elbow. The forearm follows the fist.
 function arm(c,a,x,y,u,v,r,angle,far){
  const ex=x+.34*(u-x)+r*.14,ey=y+.51*(v-y)+r*.35;
  const distance=Math.hypot(u-ex,v-ey);
  line(c,x,y,ex,ey,ink,r*1.14);line(c,x,y,ex,ey,'#3b2530',r*.92);
  line(c,x-r*.22,y,ex-r*.21,ey,'#5e3a32',r*.33);
  line(c,x+r*.23,y,ex+r*.19,ey,'#9b3118',r*.10);
  line(c,ex,ey,u,v,ink,r*1.12);line(c,ex,ey,u,v,'#3f333d',r*.93);
  at(c,u,v,Math.atan2(ey-v,ex-u),()=>{
   const len=distance+r*.25;
   c.scale(len/130,r/100);
   fill(c,'M19 -37L99 -56L134 -19L125 39L39 49Z','#54414a',10);
   c.rotate(pi/2);c.translate(-692,-635);
   cut(c,a,'M627 522L699 479L767 536L737 625L636 574Z');
  });
  at(c,u,v,angle,()=>{
   if(far){
    c.translate(-666,-623);
    cut(c,a,'M606 626L625 579L684 585L727 616L708 665L662 671L612 650Z');
   }else{
    c.translate(-245,-490);
    cut(c,a,'M181 472L211 444L269 433L299 439L301 495L282 523L237 539L210 542Z');
   }
  });
 }
 function cape(c,a,s){
  const flutter=Math.sin(5.5*s.t)*.035-.29*s.air+.13*s.swing;
  fill(c,'M395 393L682 366L778 716L555 768L513 822L448 739L290 766L309 583Z','#601a21',20);
  at(c,354,517,flutter,()=>{
   c.translate(-354,-517);
   fill(c,'M363 411L425 465L364 654L248 729L213 616L310 504Z','#6e1723',15);
   fill(c,'M343 479L309 582L303 555L250 649L296 526Z','#aa291f');
   cut(c,a,'M80 700L190 578L252 537L263 575L271 612L306 694L331 736L286 779L267 821L187 835H95Z M341 550L403 530L349 638Z');
  });
  part(c,a,'M604 405L750 388L870 494L881 838L748 846L712 787L697 669L757 560L746 493L687 478Z',655,402,flutter);
  if(s.kind==='crown'){
   fill(c,'M335 440L394 402L692 392L784 576L762 732L696 692L628 768L517 863L410 756L272 803L302 614Z','#b9601e',16);
   fill(c,'M343 436L606 396L693 407L770 568L696 662L653 604L621 713L528 826L428 735L301 777L369 615Z','#ffcd65',10,'#fff9c1');
   fill(c,'M333 591L366 548L344 708L418 605L386 711L312 757Z M705 491L736 582L698 637L667 581Z M472 644L618 581L548 783Z','#fffbe0');
  }
 }
 function boots(c,a,s){
  const rise=104*s.crouch,flight=s.air;
  for(const [x,side,d] of [
   [367,-1,'M272 859L293 784L310 784L359 753L371 720L361 689L390 649L448 679L455 853Z'],
   [667,1,'M561 860L590 790L599 765L584 735L566 702L597 648L699 674L711 778L760 855Z']
  ]){
   line(c,x-side*38,644+rise,x,787-69*flight,ink,125);
   line(c,x-side*38,644+rise,x,787-69*flight,'#4e3641',91);
   at(c,x+side*22*s.crouch,812-flight*(side<0?86:46),flight*side*.31,()=>{
    c.translate(-x,-812);cut(c,a,d);
   });
  }
 }
 function body(c,a,s){
  const {t,phase,kind,wind,swing,crouch,air,cast,hit,dead}=s;
  const sun=kind==='crown',hot=kind==='lord'&&phase===3;
  const x=506,y=639,bob=Math.sin(t*4.6)*6;
  const lean=.115*wind-.24*swing-.13*crouch+.08*air+.23*hit-.22*dead;
  const dy=106*crouch+bob-23*air+123*dead;
  at(c,x,y+dy,lean,()=>{
   c.translate(-x,-y);c.translate(0,395);
   c.scale(1,1-.28*crouch-.4*dead-.13*Math.abs(lean));c.translate(0,-395);
   cape(c,a,s);
  });
  if(!sun)boots(c,a,s);
  at(c,x,y+dy,lean,()=>{
   c.translate(-x,-y);
   fill(c,'M331 456L385 337L522 296L690 347L647 510L620 666L546 709L479 767L338 638Z','#291d2c',19);
   cut(c,a,'M378 355L476 304L627 268L641 324L629 389L628 487L647 507L618 554L632 621L589 663L548 739L539 780L490 792L443 766L440 670L379 636L356 644L397 545L398 498L367 453Z');
   if(hot){
    for(const [u,v] of [[437,491],[572,474],[603,631],[395,625]]){
     glow(c,u,v,87,'#ff5509',.58+.22*Math.sin(8*t+u));
     flame(c,u,v,.40+.09*Math.cos(t*7+u),t,false);
    }
   }
   // The free hand channels the three rays. The crown half has no axe.
   const magic=sun?.52+.48*cast:cast;
   const fist=[663+magic*130+12*wind-42*air,624-339*magic+37*swing-66*air];
   arm(c,a,652,404,...fist,132,-magic*2.15,true);
   cut(c,a,'M574 356L644 273L774 292L825 420L725 392L666 427L609 411Z M312 412L344 319L384 323L376 305L437 343L412 418L348 420Z');
   if(magic>0){
    glow(c,fist[0]+23,fist[1]-46,158,'#ffe05a',magic*.9);
    sparks(c,fist[0]+13,fist[1]-47,t,5,true);
   }
   const angle=-.045*Math.sin(t*3)-.08*wind+.07*swing+.09*hit+.3*dead;
   at(c,495,343,angle,()=>{c.translate(-495,-343);mask(c,a,s)});
   cut(c,a,'M358 402L403 363L445 379L463 405L514 406L558 361L602 350L627 395L598 447L549 446L487 475L410 445L379 438Z');
   // The blade follows the chosen hex axis in world space even when mirrored.
   const dir=-s.face*s.axis;
   const tilt=.292+Math.atan2(Math.sin(dir*2),Math.cos(dir*2))/2;
   const lift=wind*(1-swing);
   const rotation=lift*(tilt-lean)-1.77*swing+.33*air-.22*crouch+hit*.17;
   const grip=[245-118*lift-102*swing-14*air+48*hit,490-253*lift+100*swing-124*air+16*crouch];
   if(!sun&&!s.loose)at(c,...grip,rotation,()=>{
    if(kind==='axe')c.scale(1.15,1.15);
    axe(c,a,t,lift);
   });
   if(sun){grip[0]=201-67*cast;grip[1]=471-203*cast}
   arm(c,a,385,421,...grip,105,rotation*.63,false);
   if(sun)glow(c,grip[0]-19,grip[1]-41,127,'#fdb943',.62+.31*cast);
  });
 }
 function crown(c,x,y,s){
  const alpha=s.kind==='crown'?1:s.cast;
  if(!alpha)return;
  at(c,x,y+6*Math.sin(5*s.t),0,()=>{
   c.globalAlpha*=alpha;
   glow(c,0,0,227,'#ff9b06',.74);
   c.save();c.scale(1,.7);c.rotate(s.turn);
   for(let j=0;j<3;j++){
    c.rotate(2*pi/3);
    fill(c,'M-43 -80L0 -211L43 -80L0 -50Z','#ff9e14',13);
    fill(c,'M-20 -97L0 -186L19 -97L0 -80Z','#fffde8');
    glow(c,0,-184,50,'#fa9300',.87);
   }
   c.restore();
   fill(c,'M-134 -32L-55 13L0 -71L55 13L134 -32L102 52Q0 91 -102 52Z','#ffbc29',15);
   fill(c,'M-114 -14L-51 26L0 -50L54 26L113 -14L91 24L0 40L-91 24Z','#fffbd3');
   fill(c,'M0 4L24 36L0 65L-24 36Z','#f24114',8);
  });
 }
 window.paintLord=(c,i,state)=>{
  const s={t:0,face:-1,phase:1,kind:'lord',wind:0,swing:0,crouch:0,air:0,
   cast:0,hit:0,turn:0,axis:0,loose:false,dead:0,...state};
  if(s.dead>=1)return;
  const sun=s.kind==='crown',scale=s.kind==='lord'?S:.163;
  c.save();c.lineJoin='round';c.lineCap='round';c.scale(scale,scale);
  c.globalAlpha*=1-s.dead;
  if(sun){
   c.translate(0,-37+18*Math.sin(s.t*4));
   glow(c,0,-406,529,'#ffc946',.58);
  }
  at(c,0,0,0,()=>{
   c.scale(-s.face,1);c.translate(-505,-845);
   body(c,i.lord,s);
  });
  if(sun)glow(c,0,-323,347,'#ffed91',.38);
  if(s.kind!=='axe')crown(c,0,sun?-789:-800,s);
  c.restore();
 };
 window.paintFireAxe=(c,i)=>{
  c.save();c.lineCap='round';c.scale(S,S);axe(c,i.lord);c.restore();
 };
 window.paintFireHorn=(c,i,side)=>{
  c.save();c.scale(S,S);c.translate(side<0?-398:-649,-205);
  horn(c,i.lord,side);c.restore();
 };
})();
