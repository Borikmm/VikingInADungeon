'use strict';
// Both rigs face left in local space. Only rotations at joints and rigid pieces.
(function(){
 const tau=2*Math.PI;
 function at(c,x,y,angle,fn){
  c.save();c.translate(x,y);c.rotate(angle);fn();c.restore();
 }
 const cutouts=new Map();
 function part(c,img,d,pivotX=0,pivotY=0,a=0){
  if(!cutouts.has(d))cutouts.set(d,new Path2D(d));
  c.save();c.translate(pivotX,pivotY);c.rotate(a);c.translate(-pivotX,-pivotY);
  c.clip(cutouts.get(d));c.drawImage(img,0,0);c.restore();
 }
 function shape(c,d,fill,w=0,edge='#130e12'){
  const p=new Path2D(d);c.fillStyle=fill;c.fill(p);
  if(w){c.lineWidth=w;c.strokeStyle=edge;c.stroke(p)}
 }
 function line(c,x,y,u,v,col,w){
  c.strokeStyle=col;c.lineWidth=w;c.beginPath();c.moveTo(x,y);c.lineTo(u,v);c.stroke();
 }
 function flare(c,x,y,r,color,strength){
  c.save();c.globalAlpha*=strength;c.globalCompositeOperation='lighter';
  const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,'#fff');g.addColorStop(.24,color);g.addColorStop(1,color+'00');
  c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);c.restore();
 }
 function wardenAxe(c,i){
  // Origin at leading hand. A long handle with bronze ferrules and a visible butt.
  line(c,-49,-38,179,128,'#090e10',38);line(c,-49,-38,179,128,'#96421a',24);
  line(c,-47,-46,177,116,'#e68833',6);
  for(let n=0;n<10;n++){
   const x=-34+n*22;
   line(c,x-4,x*.73+11,x+6,x*.73-11,n%4===0?'#ffe09c':'#56210e',n%4===0?10:4);
  }
  at(c,-151,-238,0,()=>part(c,i.warden,'M0 33H128L126 79L173 117L172 187L136 201L106 216L82 201L53 280H0Z'));
  at(c,178,128,.6,()=>shape(c,'M-16 -19L13 -18L21 -4L13 19L-16 19Z','#ee9c3d',7));
 }
 function jarlAxe(c,i){
  at(c,-249,-494,0,()=>{
   part(c,i.jarl,'M15 180L193 139L277 170L353 233L343 280L288 325L265 329L271 416L205 439L193 337L169 331L168 504L27 456Z');
   line(c,233,419,253,535,'#090c13',65);
   line(c,233,419,253,535,'#c38d55',41);
   for(let p=0;p<4;p++)line(c,219+5*p,452+26*p,254+5*p,430+26*p,'#422a1b',10);
   part(c,i.jarl,'M215 530L273 520L312 683L337 738L324 807L276 795L255 746L249 681Z');
  });
 }
function arm(c,a,b,r,cold){
  const [x,y]=a,[u,v]=b,dist=Math.hypot(u-x,v-y);
  const midX=x+(u-x)*.35+r*.27,midY=y+(v-y)*.44+r*.51;
  const shade=cold?'#143443':'#392831',lit=cold?'#bae1d9':'#cfac79',trim=cold?'#fde9c8':'#ffb63f';
  line(c,x,y,midX,midY,'#0c1015',r*1.14);line(c,x,y,midX,midY,shade,r*.88);
  line(c,midX,midY,u,v,'#0d0e13',r*1.15);line(c,midX,midY,u,v,shade,r*.92);
  const len=Math.hypot(u-midX,v-midY);
  if(len<5||dist<6)return;
  at(c,midX,midY,Math.atan2(v-midY,u-midX),()=>{
   const mat=c.createLinearGradient(0,-r*.5,0,r*.5);
   [[0,lit],[.21,cold?'#91b0b3':'#ad8b70'],[.47,cold?'#578493':'#706059'],[1,shade]].forEach(([k,s])=>mat.addColorStop(k,s));
   const w=len+.16*r;c.save();c.scale(w/100,r/100);
   shape(c,'M-6 -45Q39 -60 89 -36L91 36Q32 61 -6 45Q-22 0 -6 -45Z',mat,9);
   for(const p of [2,72]){
    at(c,p,0,0,()=>{shape(c,'M-8 -49Q10 -58 17 -46L17 39Q8 53 -8 48Q3 0 -8 -49Z',trim,7);});
   }
   shape(c,'M24 0L45 -33L65 0L45 33Z',trim,6);
   shape(c,'M35 0L45 -16L54 0L45 16Z',cold?'#0edfff':'#9e1917',3);
   c.restore();
  });
 }

 function finger(c,size,angle){
  at(c,0,0,angle,()=>{
   c.scale(size,size);
   shape(c,'M-26 -21 Q-3 -38 22 -23L33 8Q28 28 8 29L-20 19Q-34 7 -26 -21','#ffebc5',8);
   line(c,-17,1,-14,19,'#211821',5);line(c,-2,2,1,24,'#211821',5);line(c,12,4,15,20,'#211821',5);
   line(c,-17,-12,0,-17,'#ffffe4',7);
  });
 }
 function guard(c,i,s){
  const a=i.warden,l=s.run*Math.sin(tau*s.stride),h=s.hit,r=s.wind,f=s.swing;
  shape(c,'M210 213L103 377L221 324L293 406L360 303L468 374L401 181Z','#541917',9);
  part(c,a,'M43 426L82 338L146 256L178 247L197 287L158 310L129 390L120 419Z M394 162L430 177L464 192L510 429L450 419L421 358L412 298Z',289,183,-.09*s.run-.026*Math.sin(s.t*6));
  part(c,a,'M80 458L87 415L146 388L145 329L200 296L243 330L218 457Z',202,326,l*.43-r*.08);
  part(c,a,'M340 451L347 394L342 383L379 384L377 355L351 336L379 304L428 319L485 458Z',379,337,-l*.4+h*.13);
  at(c,282,324,s.lean,()=>{
   c.translate(-282,-324+s.bob*3);
   shape(c,'M172 287L202 164L336 137L373 273L353 325L329 312L288 414L246 386L243 314Z','#171519',7);
   shape(c,'M255 276L323 270L312 384L285 431L251 399Z','#922417',9);
   part(c,a,'M188 200L210 152L313 123L360 181L351 215L323 234L318 272L266 306L237 289L224 241Z');
   part(c,a,'M191 10L347 -6L342 87L318 155L262 188L233 190L206 147L207 101L176 37Z',271,165,s.nod);
   at(c,271,165,s.nod,()=>{
    flare(c,-15,-54,23,'#ff4014',.36+s.fire*.63);flare(c,-46,-48,18,'#ff2700',.29+s.fire*.65);
   });
   const hand=[151-41*s.reach-32*r-14*f,238-139*r+52*f-30*s.reach];
   const angle=1.05*r-1.08*f+.26*s.run+.12*h;
   const rear=[hand[0]+(156-68*r)*Math.cos(angle+.62),hand[1]+(156-68*r)*Math.sin(angle+.62)];
   arm(c,[215,206],hand,41,false);
   if(!s.loose)at(c,...hand,angle,()=>wardenAxe(c,i));
   at(c,...hand,0,()=>finger(c,.88,angle+.64));
   const fist=s.shield>0?[260-176*s.shield,288-45*s.shield]:s.loose?[331,287]:rear;
   arm(c,[383,177],fist,59,false);
   part(c,a,'M307 159L353 89L408 80L465 153L453 186L377 181L362 195Z',379,154,.16*r-.22*s.reach);
   at(c,...fist,0,()=>{
    finger(c,1.12,-.15);
    if(s.shield>0){const k=Math.min(1,s.shield*3);c.scale(k,k);c.drawImage(i.shield,-147,-147,294,294)}
   });
   if(!s.loose&&s.shield===0){
    // Grip spacing tracks the rotated haft.
    line(c,fist[0]-13,fist[1]-13,fist[0]+1,fist[1]-17,'#fffbdd',5);
   }
  });
 }
 function jarl(c,i,s){
  const a=i.jarl,l=s.run*Math.sin(tau*s.stride),r=s.wind,f=s.swing;
  shape(c,'M481 337Q330 398 210 723L318 766L455 713L521 787L751 723L726 409Z','#0a2e36',17);
  part(c,a,'M156 789L217 654L242 590L268 580L250 735L179 796Z M315 530L517 339L730 333L807 454L868 741L734 838L682 785L634 692L587 625L466 674L380 613L328 664Z',545,392,-.21*s.run-.035*Math.sin(s.t*4));
  part(c,a,'M264 856L281 811L349 721L328 696L386 648L428 680L446 858Z',393,693,l*.46-.10*r);
  part(c,a,'M549 865L552 788L574 747L546 703L601 644L668 679L658 754L715 851Z',592,689,-l*.45+.09*r);
  at(c,496,682,s.lean,()=>{
   c.translate(-496,-682+s.bob*6);
   shape(c,'M353 456L425 329L571 336L699 501L567 714L359 729L303 534Z','#0a1c24',23);
   part(c,a,'M261 421L291 320L377 296L524 258L638 243L768 287L801 433L717 454L609 463L610 555L596 587L651 650L557 618L540 758L478 783L424 739L410 620L315 661L371 590L396 552L394 465Z');
   at(c,453,328,s.nod,()=>{
    c.translate(-453,-328);
    part(c,a,'M347 234L337 113L421 7L651 5L705 102L640 214L595 263L605 298L476 382L384 366L363 309Z');
    flare(c,463,272,44,'#05dcff',.51+s.fire*.49);flare(c,408,279,31,'#03bbfc',.4+s.fire*.58);
   });
   const hand=[251-30*r-84*s.reach+18*f,493-178*r+91*f-85*s.reach+39*s.run];
   arm(c,[370,410],hand,87,true);
   const p=s.run*.31+.80*r-1.49*f-.21*s.reach;
   at(c,...hand,p,()=>jarlAxe(c,i));
   at(c,...hand,p*.38,()=>{
    c.translate(-250,-490);
    part(c,a,'M190 473L205 439L280 431L319 477L300 527L211 540Z');
   });
   // The empty hand opens across the chest to cast. The axe stays in the other hand.
   const h=[666-431*s.cast,601-198*s.cast+61*l];
   arm(c,[662,414],h,109,true);
   at(c,...h,-.22*s.cast,()=>{
    c.translate(-652,-602);
    part(c,a,'M605 570L671 552L713 582L688 653L635 647L591 617Z');
   });
   if(s.cast>0)flare(c,h[0]-49,h[1],146,'#15eaff',s.cast*.91);
   if(s.plates){
    for(let k=0;k<s.plates;k++){
     at(c,341+k*87,456+Math.sin(k*1.04)*54,-.22+k*.13,()=>{
      shape(c,'M-42 -68L3 -89L47 -59L50 40L0 105L-49 42Z','#1876b7',11,'#081c34');
      shape(c,'M-42 -68L3 -89L47 -59L9 -28L0 105L-49 42Z','#70dffb',5,'#e6ffff');
      shape(c,'M-39 -45L9 -28L0 97Z','#3394d8');
      shape(c,'M3 -80L31 -57L-7 -50Z','#fff');
     });
    }
   }
  });
 }
 window.paintBoss=(c,images,ice,state)=>{
  const s={run:0,stride:0,hit:0,wind:0,swing:0,shield:0,reach:0,lean:0,fire:0,cast:0,plates:0,nod:0,...state};
  s.bob=Math.sin(s.t*4.6)*.95+Math.abs(Math.sin(tau*s.stride))*s.run*2;
  s.nod+=Math.sin(s.t*4.6)*.012+.06*s.wind+.06*s.swing;
  c.save();c.lineJoin='round';c.lineCap='round';
  c.scale(-s.face,1);
  if(ice){c.scale(.176,.176);c.translate(-495,-854);jarl(c,images,s)}
  else{c.scale(.313,.313);c.translate(-280,-451);guard(c,images,s)}
  c.restore();
 };
 window.paintThrower=(c,i,s)=>{
  c.save();c.scale(.244,.244);c.translate(-240,-470);
  part(c,i.thrower,'M90 477L114 347L383 348L430 477Z');
  at(c,254,365,-.31*s.hit+.053*s.ready,()=>{
   c.translate(-254,-365+6*Math.sin(5.2*s.t)+14*s.hit);
   part(c,i.thrower,'M0 0H469V338L392 354L361 367L302 401L266 376L234 399L110 368L0 327Z');
  });
  c.restore();
 };
 window.paintAxe=(c,i)=>{c.save();c.scale(.254,.254);c.translate(2,3);wardenAxe(c,i);c.restore()};
})();
