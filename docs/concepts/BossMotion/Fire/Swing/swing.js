'use strict';
// A single isolated study for Fire/01, the phase I strike. Coordinates are
// relative to the boss's hex, measured in the original 1920 x 1080 artwork.
// Nothing here is loaded by the game or either reference player.
window.strikeStudy=({book,poses,images,art,base})=>{
 const {pi,clamp,smooth,local,oval,light,cell,add,mix,poly,out,rand}=fx;
 const {cos,sin,hypot,atan2}=Math;
 const index=Object.fromEntries(book.sprites.map((s,i)=>[s.key,i]));
 const B=cell([5,4]),H=cell([4,4]);
 const zone=HexFire.stripe([4,4],2,[5,4]);
 const J=(p,x,y,a)=>[p[0]+x*cos(a)-y*sin(a),p[1]+x*sin(a)+y*cos(a)];
 const source=poses.map(row=>row.filter(v=>v[9]===1).map(v=>{
    const a=v.slice();a[5]-=B[0];a[6]-=B[1];return a;
 }));
 const neutral=Object.fromEntries(source[0].map(r=>[book.sprites[r[0]].key,r]));
 const origin=neutral['Lord/Cuirass'].slice(5,7);
 const S=.208;
 // Nonuniform Hermite curves. The wrist leads the steel on the way down.
 // Time relative to release, fist x/y, haft angle, lean, hip x/y, counter-arm.
 const keys=[
   [-.33,-54,-58, .00, .000,  0, 0,  0],
   [-.26,-57,-54,-.14,-.045, -2, 4, -.1],
   [-.19,-70,-69,-.58, .015,  1, 0, .34],
   [-.11,-68,-111,-.49,.129,  4,-3, .72],
   [-.042,-55,-124,-.082,.182, 5,-4, .45],
   [ .000,-52,-126, .078,.154, 4,-4, .26],
   [ .043,-69,-118, .014,.043,-1,-3, .1],
   [ .087,-93,-85,-.568,-.155,-7, 0, .45],
   [ .124,-92,-52,-1.34,-.275,-11,5, .92],
   [ .150,-79,-29,-1.92,-.328,-13,9,1.12],
   [ .170,-73,-23,-2.07,-.338,-12,10,1.17],
   [ .207,-76,-30,-1.90,-.278,-9,6,.93],
   [ .257,-77,-42,-1.61,-.213,-7,4,.58],
   [ .340,-62,-59,-.76,-.065,-3,2,.19],
   [ .427,-50,-65, .103,.053,2,-2,-.12],
   [ .515,-55,-57,-.042,-.015,0,1,.05],
   [ .633,-54,-58, .000,.000,0,0,0]
 ];
 // Monotone tangents preserve the extremal poses. No repeated impact frames.
 function sample(t){
   let i=1;
   while(i<keys.length-1&&t>keys[i][0])i++;
   const p=keys[i-1],q=keys[i],dt=q[0]-p[0],x=clamp((t-p[0])/dt);
   const v=(j,k)=>(keys[j][k]-keys[j-1][k])/(keys[j][0]-keys[j-1][0]);
   function tangent(j,k){
     if(!j||j===keys.length-1)return 0;
     const a=v(j,k),b=v(j+1,k);
     return a*b>0?2*a*b/(a+b):0;
   }
   return p.map((a,k)=>mix(a,q[k],x*x*(3-2*x))+
     dt*x*(1-x)*((1-x)*tangent(i-1,k)-x*tangent(i,k)));
 }
 function blade(t){
   const [,x,y,r]=sample(t);
   return J([x,y],-10.9,-39,r);
 }
 function figure(t,breath){
   const [,x,y,r,lean,hx,hy,balance]=sample(t);
   const rows=[],wrist=[x,y],hip=[.21+hx,-26.85+hy+breath];
   const place=(name,p,angle,alpha=1,w=S,h=w,len=0)=>{
     const a=cos(angle),b=sin(angle);
     rows.push([index[name],a*w,b*w,-b*h,a*h,p[0],p[1],alpha,len,1]);
   };
   const joint=(x,y)=>J(hip,(x-506)*S,(y-639)*S,lean);
   const bone=(key,p,q)=>{
      const x=q[0]-p[0],y=q[1]-p[1];
      place(key,p,atan2(y,x),1,S,S,hypot(x,y)/S);
   };
   const piece=(name,p,angle)=>place('Lord/'+name,p,angle);
   const head=joint(495,343),lag=sample(t-.041)[4],flutter=lag-lean;
   const neck=lean*.49+lag*.32-.035*sin(8*t);
   piece('CapeLining',hip,lean*.7+lag*.3);
   for(const name of ['LeftCape','RightCape']){
      const row=neutral['Lord/'+name];
      const p=J(hip,row[5]-origin[0],row[6]-origin[1],lean);
      piece(name,p,lean+flutter*1.14+.025*sin(t*9));
   }
   for(const [name,sign] of [['Left',-1],['Right',1]]){
      const shoe=neutral['Lord/'+name+'Boot'].slice(5,7);
      const heel=sign>0?Math.max(0,-lean-.11)*22:0;
      bone('Lord/'+name+'Leg',add(hip,sign*22,0),add(shoe,0,-6-heel));
      piece(name+'Boot',add(shoe,0,-heel),heel*-.039);
   }
   piece('CuirassBacking',hip,lean);
   piece('Cuirass',hip,lean);
   // Solve the elbow from the shoulder and the closed hand, keeping the weapon
   // pivot exactly on the fist and preserving the circular ends of both bones.
   function arm(far,hand,angle){
      const folder=far?'CastingArm/':'AxeArm/',shoulder=far?joint(652,404):joint(385,421);
      const dx=hand[0]-shoulder[0],dy=hand[1]-shoulder[1],d=hypot(dx,dy);
      const length=far?26:34,sign=far?1:-1;
      const bend=sign*Math.sqrt(Math.max(5,length*length-.25*d*d));
      const elbow=add(shoulder,.5*dx-dy*bend/d,.5*dy+dx*bend/d);
      bone(folder+'Upper',shoulder,elbow);
      const edge=far?6:4.7;
      bone(folder+'Side',add(shoulder,-edge,0),add(elbow,-edge,0));
      bone(folder+'Seam',add(shoulder,edge,.3),add(elbow,edge-.3,0));
      bone(folder+'Forearm',elbow,hand);
      const ex=elbow[0]-hand[0],ey=elbow[1]-hand[1];
      place(folder+'Bracer',hand,atan2(ey,ex),1,(hypot(ex,ey)+5.6)/130,far?.275:.218);
      place(folder+'Fist',hand,angle);
   }
   arm(true,joint(666+69*balance,611-56*balance),lean+.14*balance);
   piece('Pauldrons',hip,lean);
   for(const name of ['LeftHorn','RightHorn','MaskBacking','Helmet','ColdVisor']){
      const ref=neutral['Lord/'+name],pivot=neutral['Lord/Helmet'];
      piece(name,J(head,ref[5]-pivot[5],ref[6]-pivot[6],neck),neck);
   }
   piece('Clasps',hip,lean);
   piece('Axe',wrist,r);
   const charge=smooth((t+.26)/.22)*(1-smooth((t-.15)/.134));
   for(const [name,dx,dy,w] of [['Edge',-165,-121,161],['Tip',37,-230,134],['Rune',-53,-187,56]]){
     place('Light/'+name,J(wrist,dx*S,dy*S,r),r,.35+.37*charge+.04*sin(t*8),w*S/192);
   }
   arm(false,wrist,.7*r+.3*lean);
   return rows;
 }
 // The moving ribbon uses sub-frame points on the same blade trajectory.
 // Only light trails behind the edge. The weapon and armour stay crisp.
 function trail(c,t){
   if(t<.012||t>.255)return;
   const amp=smooth((t-.012)/.066)*(1-smooth((t-.154)/.101));
   const tail=Math.max(.006,t-.122),tip=Math.min(.155,t);
   if(tail>=tip)return;
   const spine=[];
   for(let j=0;j<=28;j++){
     const x=j/28,z=mix(tail,tip,x),p=blade(z),p0=blade(z-.001),p1=blade(z+.001);
     const a=atan2(p1[1]-p0[1],p1[0]-p0[0])+pi*.5;
     spine.push([p,a,Math.pow(sin(x*pi),.77)*(.67+.44*x)]);
   }
   for(const [w,offset,col,alpha] of [[22,0,'#ff4400',.32],[15,1,'#ff660a',.84],
     [9,3,'#ffbe24',.97],[4.4,6,'#fffada',1],[1.3,21,'#ffd966',.95],[1.2,-19,'#ff8420',.76]]){
     const bank=sign=>spine.map(([p,a,d])=>J(p,offset+sign*d*w,0,a));
     local(c,[0,0],()=>poly(c,bank(-1).concat(bank(1).reverse()),col),0,amp*alpha);
   }
 }
 const oldPose=t=>source[Math.floor(((t<0?1.53:2.67)+t)*30+1e-8)];
 function panel(c,modern,t,loop,width,height,compare){
   const contact=modern?.15:.29,age=t-contact,phase=(t+.33)*2*pi/loop;
   const frameTime=modern?t:Math.floor((2.67+t)*30+1e-8)/30-2.67;
   const dt=modern?age:frameTime-contact;
   const clock=1.5+t;
   const recoil=age<0?0:smooth(age/.046)*(1-smooth((age-.049)/.23));
   const m={attacks:[{kind:'cut',src:[5,4],stripe:zone,start:-.45-contact,at:0}],steps:[]};
   const zoom=width/(compare?368:439);
   c.save();c.beginPath();c.rect(0,0,width,height);c.clip();
   c.translate(width/2,height/2);c.scale(zoom,zoom);
   c.translate(51,48);
   c.imageSmoothingEnabled=true;c.imageSmoothingQuality='high';
   c.lineJoin='round';c.lineCap='round';
   const field=(cb)=>local(c,[-B[0],-B[1]],cb);
   field(()=>{
     c.drawImage(art.board,...base);
     // Carry the embers through the loop seam, then bring back the warning.
     const lead=compare?26/60:19/60;
     const fade=smooth((t+lead)/.083);
     if(t+lead<.083) local(c,[0,0],()=>FireSignals(c,m,age+loop,{ashes:zone,h:H}),0,1-fade);
     local(c,[0,0],()=>FireSignals(c,m,age,{ashes:age<0?[]:zone,h:H}),0,fade);
   });
   // The same floor, light, target and stance are used on both sides.
   const g=c.createRadialGradient(-52,-36,45,-52,-36,254);
   g.addColorStop(0,'#0e061600');g.addColorStop(1,'#0a061874');
   c.fillStyle=g;c.fillRect(-332,-303,560,550);
   for(const [x,y,r] of [[0,12,74],[H[0]-B[0],H[1]-B[1]+13,57]]){
     const g=c.createRadialGradient(0,0,0,0,0,r);
     g.addColorStop(0,'#080612df');g.addColorStop(.63,'#0c0819a1');g.addColorStop(1,'#0e061600');
     local(c,[x,y],()=>{c.scale(1,.32);oval(c,0,0,r,r,g)});
   }
   if(modern)trail(c,t);
   const rows=modern?figure(t,.95*sin(phase)):oldPose(t);
   const bladeIndex=rows.findIndex(r=>r[0]===index['Lord/Axe']);
   FireActors.draw(c,book,images,rows.slice(0,bladeIndex));
   const hero=[H[0]-B[0],H[1]-B[1]+16];
   local(c,add(hero,-8-9*recoil,0),()=>{
     c.scale(.89,.89);
     drawHero(c,art,{t:phase/3.1,ready:.35,hit:recoil});
   });
   // Short shutter restricted to the cutting edge. No frame blending of the
   // character, the hero, the floor, text or the final opaque weapon sprite.
   if(modern&&t>.014&&t<.162){
     for(let j=7;j>=1;j--){
       const [,x,y,r]=sample(t-j*.00072);
       local(c,[x,y],()=>{
         c.scale(S,S);const axe=book.sprites[index['Lord/Axe']];
         c.drawImage(images[axe.file],0,0,axe.size[0],353,
           -axe.pivot[0],-axe.pivot[1],axe.size[0],353);
       },r,.024+(7-j)*.006);
     }
   }
   FireActors.draw(c,book,images,rows.slice(bladeIndex));
   if(!modern&&dt>-.32&&dt<.13&&t>=0){
      const u=clamp((dt+.32)/.45);
      fx.slash(c,[0,-68],124,-.56-3.78*u,2.38,23,false,sin(pi*u));
   }
   if(age>=0){
     const p=add(hero,-4,-57);
     fx.burst(c,p,age,false,.69);
     fx.pop(c,add(hero,-62,-103),age*1.72,'−2','#fff4ba',22);
     if(modern&&age<.34){
       const strength=1-smooth(age/.33);
       light(c,[-112,-9],56,'#ff7609',.64*strength*strength);
       for(let j=0;j<12;j++){
         const a=-2.54+rand(j+1)*2.34,v=206+rand(j+6)*206,k=age*v;
         const x=-114+cos(a)*k,y=-5+sin(a)*k+age*age*376;
         local(c,[x,y],()=>poly(c,[[0,-1.3],[5,0],[0,1.3],[-13*strength,0]],j%3?'#ffc458':'#fffad3'),a,strength);
       }
     }
   }
   c.restore();
 }
 return (canvas,frame,compare)=>{
   const count=compare?85:60;
   const c=canvas.getContext('2d',{alpha:false});
   const n=frame%count,t=(n-(compare?26:19))/60;
   const w=compare?canvas.width/2:canvas.width,h=canvas.height;
   c.fillStyle='#15101a';c.fillRect(0,0,canvas.width,h);
   for(const modern of compare?[false,true]:[true]){
     c.save();
     if(compare&&modern)c.translate(w,0);
     panel(c,modern,t,count/60,w,h,compare);
     if(compare){
       const wash=c.createLinearGradient(0,0,0,118);
       wash.addColorStop(0,'#100e1af5');wash.addColorStop(1,'#100e1a00');
       c.fillStyle=wash;c.fillRect(0,0,w,118);
       c.fillStyle=modern?'#ffc662':'#ddd8df';
       c.font='900 30px Nunito, sans-serif';c.textBaseline='middle';
       c.fillText(modern?'Новый удар':'Исходный удар',32,46);
       c.textAlign='right';c.font='900 22px Nunito, sans-serif';c.fillStyle='#fff4dc';
       c.fillText((modern?'150':'290')+' мс до попадания',w-32,46);
     }
     c.restore();
   }
   if(compare){c.fillStyle='#19111e';c.fillRect(w-2,0,4,h)}
 };
};
