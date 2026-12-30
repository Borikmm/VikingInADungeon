'use strict';
// FX-03. Reuse the original articulated Lord, all phase variants and the
// approved Fire/Swing trajectory. Work in the actor's 887 px source space.
window.FireSwift=(()=>{
 const {clamp,smooth,mix}=fx;
 const {sin,cos,hypot,sqrt,max,min,PI}=Math;
 const scale=.208;
 // Real seconds from release, grip x/y relative to the cell, world angle,
 // lean, hip x/y, counter-arm. World coordinates here assume facing left.
 const keys=[
   [-.330,-54,-58, .000, .000,  0, 0,  0],
   [-.260,-57,-54,-.140,-.045, -2, 4,-.1],
   [-.190,-70,-69,-.580, .015,  1, 0,.34],
   [-.110,-68,-111,-.49, .129,  4,-3,.72],
   [-.042,-55,-124,-.082,.182,  5,-4,.45],
   [ .000,-52,-126, .078,.154,  4,-4,.26],
   [ .043,-69,-118, .014,.043, -1,-3, .1],
   [ .087,-93,-85,-.568,-.155, -7, 0,.45],
   [ .124,-92,-52,-1.34,-.275,-11, 5,.92],
   [ .150,-79,-29,-1.92,-.328,-13, 9,1.12],
   [ .170,-73,-23,-2.07,-.338,-12,10,1.17],
   [ .207,-76,-30,-1.90,-.278,-9,6,.93],
   [ .257,-77,-42,-1.61,-.213,-7,4,.58],
   [ .340,-62,-59,-.76,-.065,-3,2,.19],
   [ .427,-50,-65,.103,.053,2,-2,-.12],
   [ .515,-55,-57,-.042,-.015,0,1,.05],
   [ .633,-54,-58, .000,.000,0,0,0]
 ];
 // Hermite tangents are immutable. Compute once, not once per trail vertex.
 const slopes=keys.map((p,j)=>p.map((v,k)=>{
   if(!j||j===keys.length-1)return 0;
   const a=(v-keys[j-1][k])/(p[0]-keys[j-1][0]);
   const b=(keys[j+1][k]-v)/(keys[j+1][0]-p[0]);
   return a*b>0?2*a*b/(a+b):0;
 }));
 function sample(t,out,n=8){
   let i=1;
   while(i<keys.length-1&&t>keys[i][0])i++;
   const p=keys[i-1],q=keys[i],dt=q[0]-p[0],x=clamp((t-p[0])/dt);
   const s=x*x*(3-2*x),v=dt*x*(1-x);
   out[0]=t;
   for(let k=1;k<n;k++)out[k]=mix(p[k],q[k],s)+v*((1-x)*slopes[i-1][k]-x*slopes[i][k]);
   return out;
 }
 const scratch=new Float64Array(8);
 function move(a,t,face){
   const u=t-a.start,d=t-a.at;
   const clock=d<-.29?min(0,.33*(u/.44-1)):d<0?.15*(1+d/.29):.15+d*(.365/.44);
   const v=sample(clock,[]);
   const lag=sample(clock-.041,scratch,5)[4];
   const hold=a.at-.29-(a.start+.44);
   const tension=hold>0?sin(PI*clamp((u-.44)/hold))**2:0;
   const axis=-face*a.axis*PI/3;
   // The axis cue lives in the warning. Return to the same release pose
   // before each swing and keep moving very slightly while awaiting a turn.
   v[3]+=tension*(.214+.5*Math.atan2(sin(2*axis),cos(2*axis)));
   v[2]+=tension*(1.9*sin(10*u)-1);
   return {v,lag,weight:smooth(u/.11)*(1-smooth((d-.425)/.145)),clock};
 }
 function strike(m,t,face){
   let pose=null;
   for(const a of m.attacks){
     if(a.kind!=='cut'||t<a.start||t>=a.at+.57)continue;
     const next=move(a,t,face);
     if(!pose){pose=next;continue}
     // Phase III starts a second warning at precisely the first contact.
     // Finish the first rebound while raising for the new axis, never snap back.
     const r=smooth((t-a.start-.095)/.27);
     for(let k=1;k<8;k++)pose.v[k]=mix(pose.v[k],next.v[k],r);
     pose.lag=mix(pose.lag,next.lag,r);
     pose.weight=max(pose.weight,next.weight);
     if(r>=1)pose.clock=next.clock;
   }
   return pose;
 }
 function body(s,lean,dy,angle,fistX,fistY,rotation,grip){
   const q=s.cut,w=q.weight;
   const [,wx,wy,r,tilt,hx,hy,balance]=q.v;
   const a=mix(lean,tilt,w),x=hx*w/scale;
   const y=mix(dy,hy/scale+4.5*sin(4.6*s.t),w);
   const dx=wx/scale-1-x,dy2=(wy-16)/scale+206-y;
   const u=506+dx*cos(a)+dy2*sin(a),v=639-dx*sin(a)+dy2*cos(a);
   return {x,y,a,w,grip:[mix(grip[0],u,w),mix(grip[1],v,w)],
     rotation:mix(rotation,r-a,w),angle:mix(angle,-.51*a+.32*q.lag-.035*sin(8*q.clock),w),
     fist:[mix(fistX,666+69*balance,w),mix(fistY,611-56*balance,w)],counter:.14*balance*w,
     flutter:1.14*(q.lag-a)+.025*sin(q.clock*9)};
 }
 function elbow(x,y,u,v,r,far,w){
   const dx=u-x,dy=v-y;
   let ex=x+.34*dx+r*.14,ey=y+.51*dy+r*.35;
   if(w>0){
     const length=(far?26:34)/scale,d=max(.01,hypot(dx,dy));
     const bend=(far?1:-1)*sqrt(max(5/(scale*scale),length*length-.25*d*d));
     ex=mix(ex,x+.5*dx-dy*bend/d,w);
     ey=mix(ey,y+.5*dy+dx*bend/d,w);
   }
   return [ex,ey];
 }
 // One fixed buffer for all trails. Each bank is a tapered ribbon through
 // points on the actual blade centre, independent of the playback frame rate.
 const N=16,path=new Float64Array((N+1)*5);
 const banks=[[22,0,'#ff4400',.32],[15,1,'#ff660a',.84],[9,3,'#ffbe24',.97],
   [4.4,6,'#fffada',1],[1.3,21,'#ffd966',.95],[1.2,-19,'#ff8420',.76]];
 function trail(c,q,small,face){
   if(!q||q.clock<=.012||q.clock>=.255)return;
   const t=q.clock,amp=smooth((t-.012)/.066)*(1-smooth((t-.154)/.101));
   const tail=max(.006,t-.122),tip=min(.155,t),s=small?.163/.208:1,head=small?1.15:1;
   for(let j=0;j<=N;j++){
     const x=j/N,k=j*5,v=sample(mix(tail,tip,x),scratch,4);
     path[k]=v[1]+head*(-10.9*cos(v[3])+39*sin(v[3]));
     path[k+1]=v[2]-16+head*(-10.9*sin(v[3])-39*cos(v[3]));
     path[k+4]=max(0,sin(x*PI))**.77*(.67+.44*x);
   }
   for(let k=0;k<=N*5;k+=5){
     const j=max(k-5,0),l=min(k+5,5*N),x=path[l]-path[j],y=path[l+1]-path[j+1];
     const inv=1/max(.001,hypot(x,y));
     path[k+2]=-y*inv;path[k+3]=x*inv;
   }
   c.save();c.scale(-face*s,s);
   const opacity=c.globalAlpha*amp;
   for(const [w,offset,col,alpha] of banks){
     c.globalAlpha=opacity*alpha;c.fillStyle=col;c.beginPath();
     for(let j=0;j<2*N+2;j++){
       const k=(j<=N?j:2*N+1-j)*5,d=offset+(j<=N?-1:1)*path[k+4]*w;
       c.lineTo(path[k]+d*path[k+2],path[k+1]+d*path[k+3]);
     }
     c.closePath();c.fill();
   }
   c.restore();
 }
 return {strike,body,elbow,trail};
})();
