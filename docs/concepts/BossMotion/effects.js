'use strict';
window.fx=(()=>{
 const pi=Math.PI,tau=2*pi,clamp=x=>Math.max(0,Math.min(x,1)),mix=(a,b,t)=>a+(b-a)*t,smooth=t=>(t=clamp(t),t*t*(3-2*t)),out=t=>1-(1-clamp(t))**3;
 const rand=n=>{let v=Math.sin(n*129.321+31.7)*28143.77;return v-Math.floor(v)};
 const cell=([x,y])=>[441.745946+103.650811*x,856.503657-89.317647*(y+(x%2)*.5)];
 const add=(a,x,y)=>[a[0]+x,a[1]+y],lerp=(a,b,t)=>[mix(a[0],b[0],t),mix(a[1],b[1],t)];
 const gold=['#fff5b0','#ffb627','#ff500e','#aa2013'],blue=['#ffffff','#93faff','#2bbeff','#0c52b4'];
 function local(c,[x,y],fn,rot=0,alpha=1){
  if(alpha<=0)return;
  c.save();c.globalAlpha*=clamp(alpha);c.translate(x,y);if(rot)c.rotate(rot);fn();c.restore();
 }
 function poly(c,pts,fill,edge,w=1){
  c.beginPath();for(const p of pts)c.lineTo(...p);if(fill){c.closePath();c.fillStyle=fill;c.fill()}
  if(edge){c.strokeStyle=edge;c.lineWidth=w;c.stroke()}
 }
 function oval(c,x,y,rx,ry,col,edge='',w=1){
  c.beginPath();c.ellipse(x,y,Math.max(.01,rx),Math.max(.01,ry),0,0,tau);
  if(col){c.fillStyle=col;c.fill()}if(edge){c.strokeStyle=edge;c.lineWidth=w;c.stroke()}
 }
 function light(c,p,r,color,a=1){
  if(r<=0||a<=0)return;
  local(c,p,()=>{
   c.globalCompositeOperation='lighter';
   let g=c.createRadialGradient(0,0,0,0,0,r);
   g.addColorStop(0,'#ffffff');g.addColorStop(.21,color);g.addColorStop(1,color+'00');
   c.fillStyle=g;c.fillRect(-r,-r,r*2,r*2);
  },0,a);
 }
 function txt(c,text,x,y,sz,col,edge='#1c1020',sw=3,anchor='center'){
  c.font='900 '+sz+'px Nunito, "Segoe UI", sans-serif';c.textAlign=anchor;c.textBaseline='middle';
  if(sw){c.strokeStyle=edge;c.lineWidth=sw;c.strokeText(text,x,y)}
  c.fillStyle=col;c.fillText(text,x,y);
 }
 function hex(c,p,k,fill,stroke,width=2){
  const pts=[[69,0],[34.5,-44.66],[-34.5,-44.66],[-69,0],[-34.5,44.66],[34.5,44.66]].map(v=>add(p,v[0]*k,v[1]*k));poly(c,pts,fill,stroke,width);
 }
 function crystal(c,pt,l,w,a){
  local(c,pt,()=>{
   const base=[-l*.44,-w*.16],tip=[l*.61,0];
   poly(c,[base,[-l*.26,-w*.63],tip,[-l*.12,w*.55],[-l*.4,w*.35]],'#237ccd','#073866',Math.min(2,w*.11));
   poly(c,[base,[-l*.25,-w*.57],tip], '#cffaff');
   poly(c,[[0,0],tip,[-l*.12,w*.47]],'#64e3ff');
   poly(c,[[-l*.33,-w*.18],[0,0],tip,[-l*.15,-w*.18]],'#fff');
  },a);
 }
 function star(c,p,r,color){
  poly(c,[[0,-r],[.14*r,-r*.17],[.8*r,0],[r*.14,r*.15],[0,r],[-r*.14,r*.15],[-r*.8,0],[-r*.14,-r*.17]].map(a=>add(p,...a)),color);
 }
 function slash(c,p,r,angle,arc,width,cold,a){
  if(a<=0||arc<.02)return;
  const col=cold?blue:gold;
  local(c,p,()=>{
   for(const [size,weight,fill] of [[1.05,1.8,col[2]+'72'],[1,1,col[1]],[1,.52,col[0]],[1.098,.13,col[0]]]){
    let pts=[],rev=[];
    for(let i=0;i<=28;i++){
     let k=i/28,theta=angle+arc*(k-1),dist=size*r;
     const pt=d=>[Math.cos(theta)*d,Math.sin(theta)*d*.83];
     pts.push(pt(dist));rev.unshift(pt(dist-weight*width*Math.sin(k*pi)*(.28+k)));
    }
    poly(c,pts.concat(rev),fill);
   }
   const head=[Math.cos(angle)*r,Math.sin(angle)*r*.83];
   light(c,head,width*2,col[2],.83);star(c,head,width*1.1,'#fff');
  },0,a);
 }
 function ring(c,p,r,a,cold=false){
  if(a<=0)return;
  const col=cold?blue:gold;
  local(c,p,()=>{
   oval(c,0,0,r,r*.61,col[2]+'26',col[2],4);
   oval(c,0,0,r-2,(r-2)*.61,'',col[0],2.2);
  },0,a);
 }
 function burst(c,p,t,cold=false,size=1,crash=false){
  if(t<0||t>.94)return;
  const col=cold?blue:gold;
  const k=out(t/.31);
  local(c,p,()=>{
   c.scale(size,size);
   if(t<.25){
    light(c,[0,0],45+56*k,col[2],(1-k)*1.25);
    for(let j=0;j<12;j++){
     let angle=(j+.2)*tau/12;const radius=(31+rand(j)*51)*(.52+k*.65);
     local(c,[0,0],()=>poly(c,[[0,-10],[radius,0],[0,9]],j%3?col[0]:col[1]),angle,1-smooth(t/.23));
    }
    star(c,[0,0],48*(1-t/.25),'#fff');
   }
   for(let j=0;j<(crash?48:25);j++){
    const u=rand(j+19),v=rand(j*7+6),theta=j*2.398;
    const time=t/(.35+u*(crash?.62:.35));if(time>=1)continue;
    const x=Math.cos(theta)*(78+133*v)*t,y=Math.sin(theta)*(94+163*u)*t-162*t+397*t*t;
    const r=(crash?4:2)+(crash?17:8)*v;
    local(c,[x,y],()=>{
     if(cold&&j%3!==0)crystal(c,[0,0],r*1.58,r*.94,theta+time*5);
     else if(j%4===0)star(c,[0,0],r*.86,col[0]);
     else local(c,[0,0],()=>poly(c,[[r,0],[-r*.5,r*.31],[-r*.75,-r*.14]],col[j%4]),theta+time*3);
    },0,1-smooth((time-.54)/.45));
   }
  });
 }
 function pop(c,p,t,label,color='#ffda65',size=27){
  if(t<0||t>1.02)return;
  const z=.42+out(t/.112)*.58+Math.sin(clamp(t/.28)*pi)*.25;
  local(c,add(p,0,-12-29*out(t/.52)-12*t),()=>{
   c.scale(z,z);txt(c,label,0,1.2,size,color,'#25131c',size*.18);
  },0,1-smooth((t-.62)/.37));
 }
 function target(c,points,s,damage,from,directed=true){
  if(s<0)return;
  for(let i=0;i<points.length;i++){
   const k=s-i*.065;if(k<0)continue;
   const beat=.5+.5*Math.sin(k*10);
   local(c,points[i],()=>{
    const g=c.createRadialGradient(0,0,2,0,0,57);
    g.addColorStop(0,'#ec4312be');g.addColorStop(.88,'#ed170cee');g.addColorStop(1,'#981121');
    hex(c,[0,0],.965,g,'#781322',4);
    hex(c,[0,0],.91,null,'#ffb347',2.2);
    hex(c,[0,0],.77+.095*beat,null,'#fff2bf',1.8);
    if(!directed){
     oval(c,0,0,16,12,'','#ffe0b9',3);oval(c,0,0,5,4,'#ffecb7');
    }
   },0,smooth(k/.15));
   if(directed){
    const pre=i?points[i-1]:from,p=points[i],angle=Math.atan2(p[1]-pre[1],p[0]-pre[0]);
    local(c,lerp(pre,p,.72+.058*Math.sin(s*9)),()=>{
     for(let j=0;j<=1;j++){
      const x=-j*12;
      poly(c,[[x-9,-14],[x+4,0],[x-9,14],[x-2,14],[x+11,0],[x-2,-14]],'#fff2ad','#a62813',1.6);
     }
    },angle,smooth(k/.16));
   }
  }
 }
 function danger(c,p,dmg,t){
  local(c,add(p,0,-Math.sin(t*7)*2),()=>{
   poly(c,[[-29,-15],[20,-15],[30,0],[20,15],[-29,15],[-35,0]],'#a41720','#44121d',3);
   poly(c,[[-28,-13],[19,-13],[27,0],[19,13],[-28,13],[-32,0]],'#bb1b16','#ffc266',1.1);
   txt(c,'−'+dmg,0,1,22,'#fff4d5','#5f1516',2);
  },0,smooth(t/.17));
 }
 function mist(c,p,t,ice,scale=1){
  for(let j=0;j<15;j++){
   let age=t-rand(35+j)*.11;if(age<0||age>.56)continue;
   let dx=(rand(j)-.5)*133*out(age/.56),dy=rand(j+20)*27-13-25*age;
   const r=(4+17*out(age/.36))*(.5+rand(j+52)*.7);
   local(c,p,()=>{c.scale(scale,scale);oval(c,dx,dy,r,r*.64,ice?'#d7faff':'#f6c683')},0,.53*(1-age/.56));
  }
 }
 return {pi,tau,clamp,mix,smooth,out,rand,cell,add,lerp,gold,blue,local,poly,oval,light,txt,hex,crystal,star,slash,ring,burst,pop,target,danger,mist};
})();
