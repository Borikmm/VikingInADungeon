"use strict";
// Render UI-04 from the individual PNG layers. Browser mockup only.
const ForgeBar=(()=>{
  const base=new URL('PNG/',document.currentScript.src);
  const ids=['fury','guard','Charge','Split','Stock','Grit','Press','speed','Pierce','Breath','Gather','Finish','Cover','Retreat','Intercept','Roll','Wall','Chase','Disarm','Thorns'];
  const atlas={};
  const layers=['frame/shadow','frame/rim','frame/body','frame/keyline','frame/head','frame/hatch','frame/corner','frame/knot','frame/foot','frame/rule','slot/shadow','slot/shine','slot/shine-spent','slot/rim-hover','slot/star','counter/shadow','counter/plus'];
  for(const s of ['normal','ready','spent'])for(const p of ['slot/rim-','slot/well-','slot/line-','counter/rim-','counter/face-'])layers.push(p+s);
  const ready=Promise.all([...layers,...ids.map(i=>'talents/'+i)].map(key=>{
    const img=new Image();
    img.src=new URL(key+'.png',base).href;
    atlas[key]={img};
    return img.decode().then(()=>{atlas[key].rect=[0,0,img.width,img.height]});
  }).concat(document.fonts.load('900 34px Nunito')));
  function box(count,available=448){
    if(!count)return {height:0,slots:[]};
    const cols=Math.ceil(Math.sqrt(count)),rows=Math.ceil(count/cols);
    const pitch=Math.min(92,280/cols),step=Math.min(92,pitch===56?60:pitch,(available-78-9)/rows);
    const scale=Math.min(1,pitch/92,step/92);
    const slots=Array.from({length:count},(_,i)=>{
      const row=Math.floor(i/cols),n=Math.min(cols,count-cols*row);
      return [156+(i%cols-(n-1)/2)*pitch,62+(row+.5)*step];
    });
    return {height:Math.ceil(78+rows*step),slots,scale};
  }
  function draw(canvas,{count=8,early=false,hover=-1,available=448,values}={}){
    const {height:h,slots,scale}=box(count,available);
    const w=312, border=10;
    canvas.width=(w+border*2)*2;canvas.height=h?(h+2*border)*2:0;
    if(!h)return;
    const c=canvas.getContext('2d');
    c.scale(2,2);
    c.translate(border,border);
    const image=(id,x,y,w,h)=>{
      const {img,rect}=atlas[id];
      c.drawImage(img,...rect,x,y,w??rect[2]/2,h??rect[3]/2);
    };
    function sliced(id,x,y,ww,hh,l,t=l){
      const {img,rect:[u,v,sw,sh]}=atlas[id];
      const sx=[u,u+2*l,u+sw-2*l,u+sw],sy=[v,v+2*t,v+sh-2*t,v+sh];
      const dx=[x,x+l,x+ww-l,x+ww],dy=[y,y+t,y+hh-t,y+hh];
      for(let j=0;j<3;j++)for(let k=0;k<3;k++){
        if(dy[j]===dy[j+1])continue;
        c.drawImage(img,sx[k],sy[j],sx[k+1]-sx[k],sy[j+1]-sy[j],dx[k],dy[j],dx[k+1]-dx[k],dy[j+1]-dy[j]);
      }
    }
    function text(value,x,y,size,color,stroke=false){
      c.font=`900 ${size}px Nunito`;c.fillStyle=color;c.textAlign='center';
      if(stroke){c.lineJoin='round';c.lineWidth=3.5;c.strokeStyle='#081323';c.strokeText(value,x,y+size*.35)}
      c.fillText(value,x,y+size*.35);
    }
    sliced('frame/shadow',-3,2,w+6,h+6,32);
    for(const id of ['rim','body','keyline'])sliced('frame/'+id,-3,-3,w+6,h+6,32);
    sliced('frame/head',12,12,w-24,43,17,0);
    c.save();c.clip(new Path2D('M12 27L27 12H285L300 27V55H12Z'));
    for(let i=12;i<w-12;i+=12)for(let j=12;j<55;j+=12)image('frame/hatch',i,j);
    c.restore();
    for(const x of [0,w])for(const y of [0,h]){
      c.save();c.translate(x,y);c.scale(x?-1:1,y?-1:1);image('frame/corner',0,0);c.restore();
    }
    sliced('frame/rule',13,53,w-26,8,5,0);
    image('frame/knot',25,22);image('frame/knot',251,22);
    image('frame/foot',126,h-19);
    text(count===1?'Ярость II':'Таланты',156,33,34,'#ffffed',true);
    const counters=values||(early?[null,1,null,1,1,null,2,null]:['+',0,'+',1,1,'+',2,null]);
    slots.forEach(([x,y],i)=>{
      const val=counters[i]??null, on=val==='+', exhausted=val===0;
      const state=on?'ready':exhausted?'spent':'normal';
      c.save();c.translate(x,y);c.scale(scale,scale);
      for(const id of ['shadow','rim-'+(hover===i?'hover':state),'well-'+state,'line-'+state,exhausted?'shine-spent':'shine'])image('slot/'+id,-42,-42);
      const half=(val===null?58:54)/.91/2, d=val===null?0:-3;
      c.globalAlpha=exhausted ? .54 : 1;
      image('talents/'+ids[i],d-half,d-half,2*half,2*half);c.globalAlpha=1;
      if(val!==null){
        c.save();c.translate(26,25);c.scale(17.8/18,17.8/18);
        for(const id of ['shadow','rim-'+state,'face-'+state])image('counter/'+id,-21,-21);
        if(on)image('counter/plus',-11,-11);
        else text(val,0,-.25,String(val).length>1?19.5:26.5,exhausted?'#081323':'#3e1609');
        c.restore();
      }
      if(on||hover===i){
        const k=hover===i?1:.64/1.12;
        image('slot/star',-26-10*k,-32-12*k,20*k,24*k);
      }
      c.restore();
    });
  }
  return {draw,ready,box,atlas};
})();
