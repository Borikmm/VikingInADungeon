'use strict';
// A single clock drives two transparent passes and the individual sprite layers.
// Coordinates use the same 1600 × 900 space as the reward window.
const RewardFX=(()=>{
const PI=Math.PI,TAU=PI*2,{sin,cos,abs}=Math;
const sat=x=>Math.max(0,Math.min(1,x)),smooth=x=>sat(x)**2*(3-2*sat(x));
const cycle=x=>x-Math.floor(x),ease=x=>1-(1-sat(x))**3;
const noise=n=>cycle(sin(n*72.97+41.77)*43758.5453);
const modes=[
 {core:'#fff5af',hot:'#ffb834',aura:'#ff6215',side:'#ff3611',sky:'#ec4d0d'},
 {core:'#e2fff7',hot:'#66ffe8',aura:'#10cda9',side:'#45bbff',sky:'#087992'},
 {core:'#fff4ff',hot:'#b6caff',aura:'#9561ff',side:'#36caff',sky:'#6f34ff'}
];
// The layer viewer uses exactly the same draw calls as the approved comparison.
let solo='';
const visible=id=>!solo||solo===id;
const blooms=new Map();
function halo(c,x,y,rx,ry,color,opacity=1){
 if(opacity<.004||rx<.1||ry<.1)return;
 let asset=blooms.get(color);
 if(!asset){
  asset=document.createElement('canvas');asset.width=asset.height=128;
  const s=asset.getContext('2d'),g=s.createRadialGradient(64,64,0,64,64,64);
  for(const [u,a]of [[0,'ff'],[.12,'ce'],[.27,'88'],[.55,'36'],[.86,'05'],[1,'00']])g.addColorStop(u,color+a);
  s.fillStyle=g;s.fillRect(0,0,128,128);blooms.set(color,asset);
 }
 const alpha=c.globalAlpha;
 c.globalAlpha=alpha*sat(opacity);c.drawImage(asset,x-rx,y-ry,rx*2,ry*2);c.globalAlpha=alpha;
}
function line(c,points,col,w=1,a=1){
 if(a<=.002||points.length<2)return;
 const old=c.globalAlpha;
 c.globalAlpha=old*sat(a);c.strokeStyle=col;c.lineWidth=w;c.beginPath();c.moveTo(...points[0]);
 for(let i=1;i<points.length;i++)c.lineTo(...points[i]);
 c.stroke();c.globalAlpha=old;
}
function glowLine(c,pts,m,w=2,a=1){
 line(c,pts,m.aura,w*6,.13*a);line(c,pts,m.hot,w*2.7,.32*a);line(c,pts,m.core,w,a);
}
function star(c,x,y,r,m,a=1,angle=0,k=1){
 if(a<.01||r<.2)return;
 c.save();c.globalAlpha*=sat(a);c.translate(x,y);c.rotate(angle);
 halo(c,0,0,r*2.4,r*2.4,m.hot,.75);
 c.scale(r,r*k);c.fillStyle=m.core;c.beginPath();c.moveTo(0,-1.35);
 for(let i=0;i<4;i++){c.quadraticCurveTo(.075,-.075,1.35,0);c.rotate(PI/2)}
 c.fill();c.restore();
}
function arc(c,x,y,r,from,span,col,w,alpha){
 if(alpha<=.001||r<1)return;
 const old=c.globalAlpha;
 c.globalAlpha=old*sat(alpha);c.beginPath();c.arc(x,y,r,from,from+span);c.strokeStyle=col;c.lineWidth=w;c.stroke();c.globalAlpha=old;
}
function gem(c,x,y,r,col,a){
 line(c,[[x,y-r],[x+.74*r,y],[x,y+r],[x-.74*r,y],[x,y-r]],col,1.6,a);
}
// Interpolated noise keeps the plasma arcs alive without abrupt frame changes.
function bolt(c,x,y,X,Y,t,seed,m,amp,alpha,fork=false){
 if(alpha<.025)return;
 const len=Math.hypot(X-x,Y-y),nx=(Y-y)/len,ny=(x-X)/len;
 if(len<5)return;
 const phase=t*9,f=Math.floor(phase),v=smooth(phase-f),points=[];
 const samples=Math.max(6,Math.ceil(len/10));
 for(let i=0;i<=samples;i++){
  const p=i/samples,b=seed*131+i*3;
  const d=amp*(sin(PI*p)**.55)*((noise(b+f)-.5)*(1-v)+(noise(b+f+1)-.5)*v+.38*sin(p*15+t*7+seed));
  points.push([x+(X-x)*p+nx*d,y+(Y-y)*p+ny*d]);
 }
 glowLine(c,points,m,fork?1:2.1,alpha);
 if(!fork)for(let i=1;i<=2;i++){
  const [a,b]=points[Math.floor(samples*(i===1?.37:.64))];
  const shift=Math.min(41,len*.23)*(i===1?1:-1);
  bolt(c,a,b,a+(X-x)*.24+nx*shift,b+(Y-y)*.24+ny*shift,t,seed+7*i,m,amp*.47,alpha*.6,true);
 }
}
function ringBurst(c,x,y,r,t,m,strength){
 if(t<0||t>=1)return;
 const p=ease(t),v=(1-t)**1.85*strength;
 halo(c,x,y,r*(.75+p),r*(.58+p),m.aura,v*.8);
 halo(c,x,y,r*(.4+p*1.6),7+v*5,m.core,v*.97);
 for(let j=0;j<2;j++)arc(c,x,y,r*(.28+1.23*p-j*.16),0,TAU,j?m.hot:m.core,1+v*(j?6:3),v*(j?.52:.94));
 for(let i=0;i<18;i++){
  const a=i/18*TAU+.16*sin(i*1.75),r1=r*(.44+p*1.3),r2=r1+r*(.12+noise(i)*.56)*(1-p*.43);
  line(c,[[x+cos(a)*r1,y+sin(a)*r1],[x+cos(a)*r2,y+sin(a)*r2]],m.hot,1+i%3,v*.89);
 }
}
function sparks(c,x,y,time,m,s,count=30,seed=1,down=0){
 if(time<0||time>1.42)return;
 for(let i=0;i<count;i++){
  const z=seed*3+i*8,life=.35+.95*noise(z+1),q=time/life;
  if(q>1)continue;
  const a=noise(z+2)*TAU,v=(80+noise(z+3)*238)*s,vx=cos(a)*v,vy=sin(a)*v*.78+down;
  const px=x+vx*time,py=y+vy*time+135*s*time*time;
  const k=(1-q)**1.4,d=(.5+noise(z)*1.5)*s;
  line(c,[[px-vx*.055*k,py-(vy+270*s*time)*.055*k],[px,py]],m.hot,d*1.6,k);
  halo(c,px,py,7*s,7*s,m.aura,k);
  if(i%4===0)star(c,px,py,5*s*k,m,k,q*PI);
  else line(c,[[px,py],[px+1,py+.5]],m.core,d*1.35,k);
 }
}
// Paint each curtain in its own local space, with the same gradient across a fold.
function aurora(c,t,m,alpha){
 c.save();c.globalAlpha*=alpha;c.transform(1,0,-.2,1,0,0);
 for(let j=0;j<3;j++){
  const off=t*(.65+j*.14)+j*1.9;
  const a=j===0?m.hot:j===1?m.side:'#b768ff';
  const g=c.createLinearGradient(0,-226,0,5);
  g.addColorStop(0,a+'00');g.addColorStop(.79,a+'46');g.addColorStop(.94,a+'a2');g.addColorStop(1,a+'00');
  c.fillStyle=g;
  for(let x=0;x<1700;x+=4){
   const n=x/1600;
   const y=95+105*j+58*sin(n*6+off)+40*sin(n*12-off)+18*sin(n*27+off);
   c.translate(0,y);
   c.globalAlpha=alpha*(.73+.16*sin(x*.025+off)+.1*sin(x*.08-off));
   c.fillRect(x,-226,4,232);c.translate(0,-y);
  }
 }
 c.restore();
}
function glowRays(c,x,y,r,angle,col,alpha){
 c.save();c.translate(x,y);c.rotate(angle);
 for(let j=0;j<20;j++){
  const h=r*(.48+.52*noise(j+23)),b=h*(.035+.08*noise(j));
  const g=c.createLinearGradient(0,-h,0,0);
  g.addColorStop(0,col+'00');g.addColorStop(1,col+'bf');
  c.globalAlpha=alpha;c.fillStyle=g;c.beginPath();c.moveTo(0,0);c.lineTo(-b,-h);c.lineTo(b,-h);c.fill();c.rotate(TAU/20);
 }
 c.restore();
}
function atmosphere(c,kind,t,m,fade){
 c.save();c.globalCompositeOperation='lighter';c.globalAlpha=fade;
 const beat=.5+.5*sin(t*2.3);
 if(visible('heat'))halo(c,800,48,850,225,m.sky,.45+.13*beat);
 if(kind===1)aurora(c,t,m,.74);
 if(kind===0&&visible('fire'))fire(c,t,m,fade);
 for(const side of [0,1]){
  const x=side*1600;
  if(kind===0){
   if(visible('heat'))halo(c,x,865,335,480,m.sky,.68+beat*.2);
   if(visible('heat'))halo(c,x,904,310,95,m.hot,.47+.22*beat);
   if(visible('rays'))glowRays(c,x,920,450,t*.11+side,m.aura,fade*.25);
  }else if(kind===1){
   halo(c,x,758,220,710,m.side,.38);
   halo(c,x,922,480,250,m.aura,.38);
  }else{
   halo(c,x,520,280,620,m.aura,.47);
   for(let j=0;j<7;j++){
    const u=cycle(t*.1+j*.29+side*.37);
    halo(c,x+(side?-1:1)*86*sin(u*PI),u*1100-90,140,110,m.side,.12*sin(u*PI));
   }
   const z=cycle((t+side*1.7)/3.7);
   if(z<.46)bolt(c,x,100,x+(side?-50:50),660,t,140+side,m,98,.64*sin(z/.46*PI)**3);
  }
 }
 if(visible('embers'))for(let i=0;i<100;i++){
  const speed=.07+.17*noise(i*3),phase=cycle(noise(i+61)+speed*t);
  const x=noise(i+164)*1600+40*sin(phase*5+i),y=kind===1?phase*960-32:926-phase*970;
  const v=sin(PI*phase)**.7*(.54+.4*sin(i+t*2)),d=1+3.4*noise(i+55);
  if(kind===0){
   line(c,[[x,y],[x+3*cos(i+t),y+3*d]],m.hot,d*.62,v);
   halo(c,x,y,3*d,3*d,m.aura,v);
  }else if(i%3===0)gem(c,x,y,2*d,m.hot,v);
  else star(c,x,y,d,m,v,t*.33+i);
 }
 c.restore();
}
// A trail travels by arc length. Wrapping a corner never cuts across the text.
function border(c,a,m,time,focus,taken,age){
 const {w,h,small}=a;
 const v=small?4:12,H=small?h-6:h-70;
 const pts=small?[[25,4],[w-25,4],[w-4,25],[w-4,H-21],[w-25,H],[25,H],[4,H-21],[4,25],[25,4]]:
 [[v,20],[w-v,20],[w-v,H],[w/2,h-5],[v,H],[v,20]];
 const lens=pts.slice(1).map(([x,y],j)=>Math.hypot(x-pts[j][0],y-pts[j][1]));
 const length=lens.reduce((a,b)=>a+b,0);
 function at(u){
  let d=cycle(u)*length;
  for(let i=0;i<lens.length;i++){
   if(d<=lens[i])return pts[i].map((x,j)=>x+(pts[i+1][j]-x)*d/lens[i]);
   d-=lens[i];
  }
  return pts[0];
 }
 const shine=Math.max(focus,taken);
 if(visible('outline')&&shine>.01){
  glowLine(c,pts,m,2.4,shine*.92);
  for(const [x,y] of [pts[0],pts[1],pts[3]]){
   halo(c,x,y,41,39,m.aura,.55*shine);star(c,x,y,shine*(7+3*sin(time*4)),m,shine,time);
  }
 }
 if(!visible('rim'))return;
 const intro=age>=0&&age<1?sin(PI*age):0;
 for(let j=0;j<2;j++){
  const z=j*.5+time*.235+.27*a.idx;
  const power=.3+.65*shine+.5*intro+.05*a.rank;
  const head=at(z);
  for(let i=0;i<11;i++){
   const k=i/11;
   line(c,[at(z-.055*k),at(z-.055*(i+1)/11)],m.hot,(1-k)*4+1,(1-k)*power);
  }
  halo(c,...head,18,18,m.aura,power);
  star(c,...head,(5+5*shine),m,power,time*2);
 }
}
function streak(c,x,y,w,h,t,m,alpha){
 if(t<=0||t>=1)return;
 c.save();c.globalAlpha*=alpha*sin(t*PI);
 c.beginPath();c.roundRect(x,y,w,h,Math.min(h*.4,19));c.clip();
 const tx=x+(w+h+125)*t-h*.5-65;
 const grad=c.createLinearGradient(tx-40,y,tx+32,y+26);
 grad.addColorStop(0,m.core+'00');grad.addColorStop(.4,m.core+'4a');
 grad.addColorStop(.48,'#ffffffdd');grad.addColorStop(.61,m.core+'93');grad.addColorStop(1,m.core+'00');
 c.fillStyle=grad;c.fillRect(x,y,w,h);c.restore();
}
const runes=[
 [[-4,-6],[4,0],[-4,6],[-4,-6]],[[0,-7],[0,7],[0,-1],[5,-6]],
 [[-5,-6],[0,0],[5,-6],[0,0],[0,6]],[[0,-7],[5,-1],[0,7],[-5,0],[0,-7]],
 [[-3,6],[-3,-7],[4,-3],[-3,1]],[[0,7],[0,-7],[-5,-2],[0,-7],[5,-2]],
 [[-4,-6],[4,6],[0,0],[4,-6],[-4,6]],[[0,-7],[-4,-1],[4,0],[0,7]]
];
function runeWheel(c,r,t,m,p){
 c.save();c.rotate(t*.42);
 arc(c,0,0,r,0,TAU,m.hot,1.3,p*.86);
 arc(c,0,0,r-21,0,TAU,m.core,1.1,p*.68);
 for(let i=0;i<22;i++){
  c.rotate(TAU/22);c.save();c.translate(0,-r+10);
  if(i%5===0)star(c,0,0,5,m,p);
  else line(c,runes[i%8],m.core,1.9,p*(.78+.22*sin(i+t*2.7)));
  c.restore();
 }
 c.restore();
 for(let i=0;i<3;i++){
  const a=-t*.8+i*TAU/3;
  arc(c,0,0,r+5,a,.96,m.aura,3,p);
  arc(c,0,0,r+5,a,.8,m.core,1.1,p);
  gem(c,cos(a)*(r+5),sin(a)*(r+5),5,m.hot,p);
 }
}
function forge(c,t,m,p,f){
 if(visible('arcs'))for(let i=0;i<3;i++){
  const a=t*(1.5+i*.35)+TAU*i/3,r=73+7*i+2*sin(t*3);
  const pts=[];
  for(let j=0;j<24;j++){
   const u=j/24,A=a+1.6*u,R=r+5*sin(2*A+t*4+i);
   pts.push([cos(A)*R,sin(A)*R]);
  }
  arc(c,0,0,r,a,.94,m.aura,4,.43*p);
  glowLine(c,pts,m,1.6,p*.84);
  const [x,y]=pts.at(-1);
  star(c,x,y,6+f*4,m,p,t+i);
 }
 if(visible('cinders'))for(let i=0;i<22;i++){
  const u=cycle(noise(i*13)+t*(.45+.32*noise(i)));
  const x=(i%2?1:-1)*(65+noise(17+i)*94+8*sin(i+u*5));
  const y=82-u*148,v=sin(PI*u)**1.35;
  const power=(.48+f*.42)*v*p;
  line(c,[[x,y],[x-3*cos(i+u*5),y+5+noise(i)*10]],m.hot,1.4+noise(i)*2,power);
  halo(c,x,y,9,13,m.aura,power);
 }
}
function fire(c,t,m,fade){
 // Golden flame tips along the lower edge follow the heat in the two corners.
 for(const side of [0,1]){
  c.save();c.translate(side*1600,900);c.scale(side?-1:1,1);
  for(let i=0;i<42;i++){
   const u=cycle(t*(.42+.5*noise(i+9))+noise(i*2)+side*.37);
   const v=sin(u*PI),x=noise(i+1)*234,y=12-u*(204-x*.74);
   const a=fade*v*(1-x/250),r=(1-u)*30+4;
   halo(c,x+18*sin(i+6*u),y,r*1.7,r*2,m.aura,a*.63);
   if(i%3)halo(c,x+12*sin(i+6*u),y+6,r*.7,r*1.3,m.hot,a*.74);
   if(i%5===0)star(c,x+23*u,y-10,7*v,m,a,t,.5);
  }
  c.restore();
 }
}
function storm(c,t,m,p,f){
 for(let i=0;i<3;i++){
  const a=-t*(.9+i*.12)+TAU*i/3;
  const points=[];
  for(let j=0;j<26;j++){
   const u=j/25,d=a+u*1.7,r=76+sin(7*d+t*8)*3+sin(d*39-t*13)*4;
   points.push([cos(d)*r,sin(d)*r]);
  }
  glowLine(c,points,m,1.8,p);
  const [x,y]=points.at(-1);
  halo(c,x,y,15,15,m.side,.9*p);
 }
 for(const s of [-1,1]){
  const y=sin(t*3+s)*45;
  const b=.36+.55*(.5+.5*sin(t*4+s*2))**2;
  bolt(c,s*74,y*.3,s*(151+f*17),-y,t,53+s,m,31,p*b);
  star(c,s*74,y*.3,8,m,b,t);
 }
}
function medallion(c,a,m,kind,t,age,hover,focus,win,impact){
 const k=a.r/69;
 c.save();c.translate(a.mx,a.my+a.bob);c.scale(k,k);
 // Keep light and sparks off the rarity label, the name ribbon and compact text.
 c.beginPath();c.rect(-a.mx/k+8,-(a.small?46:78)/k,2*a.mx/k-16,(a.small?92:148)/k);c.clip();
 const magnitude=.56+.07*a.rank+.36*focus+.25*win;
 const glint=.5+.5*sin(t*3.1+a.idx);
 if(visible('aura'))for(const side of [-1,1]){
  halo(c,side*76,0,72,76,m.aura,.22*magnitude+.1*glint);
  halo(c,side*69,-11,29,39,m.hot,.27*magnitude);
 }
 const clock=t+a.idx*1.51;
 if(kind===0)forge(c,clock,m,magnitude,focus);
 if(kind===1){
  c.save();c.scale(1.17,.73);
  runeWheel(c,103+2*sin(clock*1.8)+4*focus,clock,m,magnitude);
  c.restore();
 }
 if(kind===2)storm(c,clock,m,magnitude,focus);
 const count=4+a.rank*2;
 if(visible('glints'))for(let j=0;j<count;j++){
  const u=cycle(j*.718+t*(.35+.24*noise(j))+a.idx*.235);
  const side=j%2?1:-1;
  const x=side*(78+noise(j+15)*78+15*sin(4*u+j));
  const y=75-153*u+9*sin(j+t);
  const v=sin(u*PI)**1.1;
  if(kind===1&&j%3===0)gem(c,x,y,7*v,m.hot,v);
  else star(c,x,y,(4+noise(j+3)*5+focus*3)*v,m,v,t+j,.85+noise(j));
 }
 const land=age-impact;
 if(visible('ring-land'))ringBurst(c,0,0,80,land/.65,m,.85);
 if(visible('ring-focus'))ringBurst(c,0,0,67,hover/.5,m,.54);
 if(win>0&&visible('ring-take'))ringBurst(c,0,0,111,a.pickedAt/.75,m,1.48);
 c.restore();
}
function framePose(a,i,N,kind,age,focus,win,pressed){
 const n=i-(N-1)/2,d=a.small?.62:1;
 if(!visible('arrival'))age=2;
 if(!visible('lift'))focus=0;
 if(!visible('press'))pressed=0;
 if(!visible('confirm'))win=0;
 let dy=0,dx=0,scale=1,angle=0,sy=1,alpha=1;
 if(kind===0){
  const entry=sat(age/.35);
  const settle=Math.max(0,age-.35);
  dy=-(1-entry**2)*d*288-23*sin(settle*26)*Math.exp(-settle*8);
  sy=1+sin(settle*32)*.066*Math.exp(-settle*9);
  angle=(n||1)*(-.051*(1-entry)+.042*sin(settle*18)*Math.exp(-settle*6));
  alpha=smooth(age/.19);
 }else if(kind===1){
  const entry=smooth(age/.64);
  dy=(1-entry)*151*d;dx=-n*(1-entry)*42;
  scale=.8+.2*entry;angle=.065*n*(1-entry);
  alpha=smooth(age/.45);
 }else{
  const entry=ease(age/.48),settle=Math.max(0,age-.27);
  dx=-n*(1-entry)*a.w*.9;dy=80*(1-entry);
  scale=.54+.46*entry+.052*sin(settle*24)*Math.exp(-settle*8);
  angle=(n||.5)*.23*(1-entry);alpha=smooth(age/.125);
 }
 const hit=win?Math.exp(-a.pickedAt*6)*sin(a.pickedAt*24):0;
 dy+=d*(-8*focus-8*win+4*pressed-9*hit);
 scale+=.021*focus+.022*win-.022*pressed+.058*hit;
 return {dx,dy,angle,sx:scale,sy:scale*sy,alpha};
}
// Read all anchor positions once per deal, in the unscaled coordinates of the kit.
function build(game,cards){
 game.classList.add('playing');
 const title=game.querySelector('.banner'),shade=game.querySelector('.shade');
 if(!title)return null;
 const box=game.getBoundingClientRect(),unit=1600/box.width;
 function bounds(el){
  const b=el.getBoundingClientRect();
  return {x:(b.left-box.left)*unit,y:(b.top-box.top)*unit,w:b.width*unit,h:b.height*unit};
 }
 const axes=[...title.querySelectorAll('[data-sprite="heading/axe"]')].map(node=>{
  const b=bounds(node);return {node,x:b.x+b.w/2,y:b.y+b.h/2};
 });
 const panels=[...game.querySelectorAll('.reward')].map((node,idx)=>{
  const one=s=>node.querySelector(s),all=s=>[...node.querySelectorAll(s)];
  const small=node.matches('.compact'),crest=one('.crest'),art=one('.art'),cta=one('.cta');
  const b=bounds(node),medal=bounds(crest),button=bounds(cta);
  return {...b,node,idx,small,art,crest,cta,rank:cards[idx].level,
   identity:cards[idx].sourceId.split('/').pop(),
   wings:all('.mount [data-sprite="medal/wing"],.mount [data-sprite^="wing/"]'),
   stars:all('.stars img'),r:medal.w*.288,
   mx:medal.x-b.x+medal.w/2,my:medal.y-b.y+medal.h/2,
   button:[button.x-b.x,button.y-b.y,button.w,button.h]};
 });
 function canvas(name){
  const node=document.createElement('canvas');
  node.className=name;node.width=1600;node.height=900;node.setAttribute('aria-hidden','true');
  if(name==='sky')shade.after(node);else game.append(node);
  const c=node.getContext('2d');c.lineJoin='round';c.lineCap='round';return c;
 }
 return {panels,axes,title,shade,sky:canvas('sky'),fx:canvas('magic'),
  actions:[...game.querySelectorAll('.action')]};
}
function header(view,t,m,kind,pick){
 const {sky,fx,axes,title,shade,actions}=view;
 const q=ease(t/.45),drop=-(1-q)*148,land=Math.max(0,t-.26);
 const k=kind===1?.4:1;
 const shift=visible('header')?drop+12*k*sin(land*19)*Math.exp(-land*6):0;
 shade.style.opacity=visible('shade')?smooth(t/.28):1;
 title.style.translate=`0px ${shift}px`;
 title.style.opacity=visible('header')?smooth(t/.18):1;
 for(const a of actions){
  a.style.opacity=visible('actions')?smooth((t-.05)/.32):1;
  a.style.translate=visible('actions')?`${(1-q)*(a.matches('.roll')?-180:a.matches('.heal')?0:180)}px 0`:'none';
 }
 for(const [i,{node,x,y}] of axes.entries()){
  const dir=i?1:-1,spin=72*(1-q)+15*sin(land*17)*Math.exp(-land*5)+3*sin(2*t);
  node.style.rotate=visible('axes')?`${dir*spin}deg`:'0deg';
  const r=y+shift;
  if(visible('axe-light'))halo(sky,x,r,217,162,m.aura,.46+.15*sin(t*3));
  if(kind===1){
   sky.save();sky.translate(x,r);sky.scale(.86,.86);runeWheel(sky,101,t*dir,m,.82);sky.restore();
  }else if(kind===2){
   const u=cycle(t/2.5+i*.5);
   bolt(sky,x,r,x+dir*255,r-47*sin(t*4),t,98+i,m,55,.8*sin(PI*u)**3);
  }
  const gleam=cycle(t*.56+i*.54);
  if(visible('axe-light'))star(fx,x+dir*31,r-35,15*sin(PI*gleam)**4,m,.95,t*.65);
  if(kind===0&&visible('axe-hit'))sparks(fx,x,r,t-.33,m,.83,29,i*37);
  if(pick>0&&visible('echo'))sparks(fx,x,r,pick-.24,m,1.22,38,i*37);
 }
 if(!visible('headline'))return;
 const runner=cycle(t/2.95);
 for(const side of [-1,1]){
  const x=800+side*305*(1-2*runner);
  const y=shift+25;
  halo(fx,x,y,95,11,m.hot,.75*sin(PI*runner));
  star(fx,x,y,8,m,.94*sin(PI*runner),.2);
 }
}
function animateParts(a,t,kind,focus,hover,win,land){
 const theta=t*(kind===1?2:3.2)+a.idx*1.83;
 const wave=sin(theta),kick=hover<1?sin(PI*hover)**2:0;
 const bounce=land<0?0:sin(land*17)*Math.exp(-4.3*land);
 a.bob=visible('crest')?(a.small?.55:1)*((kind===1?4:2.5)*wave-6*bounce-3*focus):0;
 a.crest.style.translate=`0px ${a.bob}px`;
 const f=1+.048*wave+.105*focus+.085*win+.16*bounce;
 a.art.style.scale=visible('icon')?String(f):'1';
 let angle=3*sin(theta*.85)+bounce*12;
 if(a.identity==='speed')angle+=360*smooth((hover-.06)/.96);
 else if(a.identity==='Split')angle+=kick*21*sin(hover*13);
 else angle-=19*kick*cos(hover*6);
 a.art.style.rotate=visible('icon')?`${angle}deg`:'0deg';
 for(const wing of a.wings){
  const right=wing.classList.contains('reverse');
  const tilt=visible('wings')?(right?1:-1)*(3.1*wave-6*focus-12*bounce-9*kick):0;
  const pivot=right?-38:38;
  wing.style.transform=`translateX(${pivot}%) rotate(${tilt}deg) translateX(${-pivot}%)`+(right?' scaleX(-1)':'');
 }
 a.stars.forEach((star,j)=>{
  if(!visible('stars')){star.style.scale='1';star.style.rotate='0deg';return}
  const age=land+.12-j*.082;
  const twinkle=Math.max(0,sin(theta*1.42-j*.8))**5;
  const pop=age>0?Math.exp(-4*age)*sin(20*age):0;
  star.style.scale=String(smooth((age+.12)/.12)*(1+.44*pop+.12*twinkle));
  star.style.rotate=`${-12*pop+6*twinkle}deg`;
 });
 a.cta.style.scale=visible('cta')?String(1+.045*focus+.028*win):'1';
}
function landing(c,a,m,kind,t,land,focus,hover,win){
 const {w,h,small,pickedAt}=a,top=small?8:20;
 const power=small?.62:1;
 for(const side of [-1,1]){
  const x=side<0?15:w-15,spill=side<0?a.mx-70:a.mx+70;
  if(kind===0){
   if(visible('impact'))sparks(c,x,top,land,m,power,41,side*97+a.idx*5,-88);
   if(visible('hover-sparks'))sparks(c,spill,a.my,hover,m,.72*power,21,side*4,-45);
  }else if(kind===1){
   const u=cycle(t*.21+.21*a.idx+side*.13),y=h-65-u*(h-108);
   gem(c,x,y,8+focus*4,m.hot,.9*sin(PI*u));
   halo(c,x,y,28,95,m.aura,sin(PI*u)*.64);
  }else{
   const strength=focus*.8+win+.27*(.5+.5*sin(t*5));
   const b=cycle(t*.57+a.idx*.5+side*.28);
   const y=54+b*(h-177);
   bolt(c,x,y,x,y+105,t,95+a.idx+side,m,15,strength*sin(PI*b));
  }
  if(win){
   const y=small?h-12:h-71;
   if(kind===1){
    for(let i=0;i<11;i++){
     const u=sat((pickedAt-i*.05)/1.07);
     const py=y-(y-30)*u,px=x+side*(17+12*sin(u*11+i*.5));
     const v=sin(u*PI);
     halo(c,px,py,24,39,m.hot,v*.65);
     gem(c,px,py,11*power*v,m.core,v);
     star(c,px,py,5*power*v,m,v,pickedAt);
    }
   }else if(kind===2){
    const p=sat(pickedAt/.68),step=(y-top)/4;
    for(let j=0;j<4;j++){
     const u=sat(4*p-j);
     const v=sat(1.5-2*(p-j*.25));
     bolt(c,x,top+j*step,x,top+(j+u)*step,t,j*7+side,m,23,v);
     star(c,x,top+(j+u)*step,14,m,v*sin(PI*u),t);
    }
    sparks(c,x,y,pickedAt-.57,m,power,31,37+side,-95);
    sparks(c,x,top,pickedAt,m,power,32,55+side,-36);
   }else{
    if(visible('lower-burst'))sparks(c,x,y,pickedAt,m,power*1.45,62,47+side,-178);
    if(visible('upper-burst'))sparks(c,x,top,pickedAt,m,power,42,35+side,-68);
   }
   if(visible('lower-burst'))halo(c,x,y,110,110,m.hot,Math.exp(-3.2*pickedAt));
  }
 }
 if(!small&&visible('pole')){
  streak(c,0,8,w,25,land/.65,m,.85);
  streak(c,0,8,w,25,hover/.65,m,.92);
 }
 if(!visible('shine'))return;
 streak(c,...a.button,hover/.64,m,.57);
 streak(c,...a.button,(land-.17)/.7,m,.49);
 if(win)streak(c,...a.button,pickedAt/.68,m,.9);
}
// Energy travels between the selected banner and the two axes on the title.
function connect(c,view,a,kind,t,m,age,x,y){
 if(age<0||age>1.17)return;
 for(const [i,axe] of view.axes.entries()){
  const left=i?1:-1;
  const x0=x+left*(a.w*.5-17),y0=y+18;
  if(kind===2){
   const v=Math.exp(-2.2*age)*(.88+.12*cos(age*21));
   const px=axe.x-left*18,py=axe.y+69;
   bolt(c,axe.x,axe.y,px,py,t,181+i,m,45,v);
   bolt(c,px,py,x0,y0,t,341+i,m,46,v);
  }else{
   const u=sat(age/.94),p=1-(1-u)**2;
   const path=q=>[x0+(axe.x-x0)*q+left*48*sin(q*PI),
    y0+(axe.y-y0)*q-58*sin(q*PI)+8*sin(q*18)*sin(PI*q)];
   const alpha=sin(PI*u)**.58;
   for(let j=0;j<20;j++){
    const q=sat(p-j*.013);
    line(c,[path(q),path(sat(q-.013))],m.hot,1+3*(1-j/20),alpha*(1-j/20));
   }
   const head=path(p);
   halo(c,...head,47,47,m.aura,alpha);star(c,...head,14,m,alpha,age*4);
   if(kind===1)gem(c,...head,21,m.core,alpha);
  }
 }
}
function draw(view,kind,t,states,selected=-1,pickedAt=-1){
 if(!view)return;
 const m=modes[kind],{panels,sky,fx}=view;
 for(const c of [sky,fx])c.clearRect(0,0,1600,900);
 atmosphere(sky,kind,t,m,smooth(t/.38));
 header(view,t,m,kind,pickedAt);
 const impact=[.35,.55,.28][kind],step=[.145,.125,.11][kind];
 for(const a of panels){
  const i=a.idx,N=panels.length;
  const {focus,hover,pressed}=states[i];
  const age=t-.18-step*(kind===2?abs(i-(N-1)/2):i);
  const land=age-impact;
  const win=selected===i?1:0,dim=visible('confirm')&&selected>=0&&!win?smooth(pickedAt/.4):0;
  a.pickedAt=pickedAt;
  const {dx,dy,angle,sx,sy,alpha}=framePose(a,i,N,kind,age,focus,win,pressed);
  const x=a.x+dx,y=a.y+dy,cx=x+a.w*.5,cy=y+a.h*.5;
  a.node.style.transform=`translate(${dx}px,${dy}px) rotate(${angle}rad) scale(${sx},${sy})`;
  a.node.style.opacity=alpha*(1-.49*dim);
  a.node.style.zIndex=String(win?4:focus>.2?3:1);
  a.node.style.pointerEvents=age<.13?'none':'';
  animateParts(a,t,kind,focus,hover,win,land);
  if(alpha<.001)continue;
  const flare=Math.max(focus,win);
  if(flare&&visible('backlight')){
   halo(sky,cx,cy,a.w*.93,a.h*.94,m.aura,flare*.97);
   glowRays(sky,cx,y+a.my,a.w*1.5,t*.24,m.hot,flare*(win?.68:.33));
  }
  if(kind===2&&!a.small&&land>-.07&&land<.6){
   const axe=view.axes[cx<800?0:1];
   const edge=cx<800?x+20:x+a.w-20;
   bolt(sky,axe.x,axe.y,edge,y+19,t,89+i,m,52,.97*Math.exp(-4.8*abs(land)));
  }
  if(win&&visible('trails'))connect(sky,view,a,kind,t,m,pickedAt,x,y);
  fx.save();
  fx.globalAlpha=alpha*(1-.85*dim);
  fx.translate(cx,cy);fx.rotate(angle);fx.scale(sx,sy);fx.translate(-a.w/2,-a.h/2);
  // Protect both plaque layouts when light travels along the horizontal bar.
  fx.beginPath();
  fx.rect(-180,-200,a.w+360,a.h+440);
  if(a.small)fx.rect(21,-6,147,36);
  else fx.rect(a.w*.5-93,-4,186,45);
  fx.clip('evenodd');
  border(fx,a,m,t,focus,win,land);
  medallion(fx,a,m,kind,t,age,hover,focus,win,impact);
  landing(fx,a,m,kind,t,land,focus,hover,win);
  fx.restore();
 }
}
// Raw artwork for offline strips. The game and the comparison do not import the kit.
const artwork={halo,star,line,glowLine,glowRays,arc,ringBurst,sparks,forge,streak,noise,framePose,animateParts,header,colors:modes[0]};
return {build,draw,artwork,isolate(id=''){solo=id}};
})();
