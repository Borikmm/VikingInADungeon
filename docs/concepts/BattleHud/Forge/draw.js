"use strict";
// Preview only. Coordinates start at the upper left corner of the 1920 × 1080 reference frame.
const ForgeHud=(()=>{
  const base=new URL('./',document.currentScript.src);
  const individual=new URLSearchParams(location.search).has('png');
  const sprites={},cream='#fff9df',ink='#080f21',yellow='#ffcf51',brown='#451a0f';
  const surface=document.createElement('canvas').getContext('2d');
  const decode=async src=>{
    const img=new Image();
    img.src=new URL(src,base);
    await img.decode();
    return img;
  };
  const ready=(async()=>{
    const atlas=individual?null:await decode('BattleHud.png');
    await Promise.all(Object.entries(HudSprites).map(async ([id,[coords,border]])=>{
      const img=atlas||await decode('PNG/'+id+'.png');
      sprites[id]={img,rect:atlas?coords:[0,0,img.width,img.height],border};
    }));
    await Promise.all(Object.entries(HudExternal).map(async ([id,src])=>{
      const img=await decode(src);
      sprites[id]={img,rect:[0,0,img.width,img.height]};
    }));
    await document.fonts.load('900 36px Nunito','Этаж 5');
  })();
  const paths={
    Berserker:['Берсерк','path/berserker'],
    Guardian:['Страж','path/guardian'],
    Thrower:['Метатель','path/thrower'],
    Viking:['Викинг','frame/enamel'],
    Archer:['Лучник','frame/enamel'],
    Scout:['Следопыт','frame/enamel'],
    Sniper:['Снайпер','frame/enamel']
  };
  const anchors={
    health:[0,0,580,150],path:[15,150,228,70],tree:[287,185],floor:[828,12,264,95],
    turn:[1127,11,377,104],report:[601,12,204,95],help:[1542,10,108,94],menu:[1677,12,219,91],
    quests:[1566,145,335,784]
  };
  const goals=[
    {title:['Победи 12','врагов','с топором'],max:12,gold:10,tone:'jade',color:'#59e2b9'},
    {title:['Выбери 2','таланта'],max:2,gold:50,tone:'azure',color:'#7bcbff'},
    {title:['Задень','двоих','топором'],max:1,gold:10,tone:'ember',color:'#ff8d64'}
  ];
  function measure(value,size){
    surface.font=`900 ${size}px Nunito`;
    surface.textAlign='left';
    const m=surface.measureText(String(value));
    return {width:m.actualBoundingBoxLeft+m.actualBoundingBoxRight,left:m.actualBoundingBoxLeft};
  }
  function compose({path='Berserker',floor=5,mode='ready',remaining=3,report=false,progress=[0,0,0]}={}){
    const layers=[];
    let group='';
    function put(id,x,y,w,h,placement='box'){
      const [,,width,height]=HudSprites[id][0];
      w??=width/2;h??=height/2;
      if(placement==='center'){x-=w/2;y-=h/2}
      layers.push({group,id,box:[x,y,w,h],...(placement==='flip'?{flip:'xy'}:{})});
    }
    const mid=(id,x,y,factor=1)=>{
      const [,,w,h]=HudSprites[id][0];
      put(id,x,y,w*factor/2,h*factor/2,'center');
    };
    function word(key,value,x,y,size,color=cream,stroke=3,limit=0,baseline=false){
      const metric=measure(value,size);
      if(limit&&metric.width>limit)size=Math.floor(size*limit/metric.width*2)/2;
      layers.push({group,key,value:String(value),centerX:x,baseline:baseline?y:y+size*.35,size,color,stroke,limit});
    }
    function plate([x,y,w,h],face,cap=true,rim='gold'){
      const layer=id=>put(id,x-4,y-4,w+8,h+12);
      layer('frame/shadow');layer('frame/rim-'+rim);layer(face);
      layers.push({group,id:'frame/hatch',tile:[x+8,y+8,w-16,h-16],cut:15});
      layer('frame/keyline');
      if(cap){
        put('frame/corner',x,y);
        put('frame/corner',x+w-48,y+h-38,48,38,'flip');
      }
    }
    group='Health';
    for(const id of ['outer','rim','inset'])put('health/'+id,...anchors.health);
    for(const id of ['portrait-edge','portrait-rim'])mid('health/'+id,78,75);
    mid('frame/spark',34,24,.7);
    group='ClassName';
    const [title,pathFace]=paths[path];
    plate(anchors.path,pathFace);
    mid('path/helmet',55,185,43/61);
    word('path',title,152,185,32,cream,3.4,140);
    group='Tree';
    for(const id of ['shadow','rim','face','rune'])mid('path/tree-'+id,...anchors.tree);
    mid('path/gem-blue',268,178);mid('path/gem-green',306,178);mid('path/gem-red',287,166);
    group='Floor';
    plate(anchors.floor,'frame/steel');
    // Center both parts of the visible inscription together.
    const a=measure('Этаж',36).width, b=measure(floor,48).width, gap=12;
    const center=anchors.floor[0]+anchors.floor[2]/2;
    word('floorLabel','Этаж',center-(gap+b)/2,74.5,36,cream,3,0,true);
    word('floorNumber',floor,center+(a+gap)/2,74.5,48,yellow,3,0,true);
    if(report){
      group='FieldReport';
      plate(anchors.report,'frame/steel');
      mid('buttons/crystal',637,59.5,.74);
      word('event1','Редкий',715,45,24,yellow,2,98);
      word('event2','враг',715,70,24,yellow,2,98);
      mid('buttons/question',780,59,.49);
    }
    if(mode!=='off'){
      group='DoubleTurn';
      const [x,y,w,h]=anchors.turn, waiting=mode==='waiting', extra=mode==='bonus';
      const rim=extra?'cyan':'gold';
      const face=waiting?'frame/enamel':extra?'turn/mint':'turn/gold';
      plate(anchors.turn,face,false,rim);
      const cx=x+56,cy=y+h/2-1;
      for(const id of ['shadow','rim-'+rim,'face-'+mode,'gloss'])mid('turn/'+id,cx,cy);
      const mx=x+(105+w-20)/2;
      if(waiting){
        mid('turn/hourglass',cx,cy-1);
        word('title','Двойной ход',mx,cy-17,31,cream,3.75,249);
        word('remainingLabel','Осталось ходов',mx-23,cy+18,21,'#ffe393',2.8,194);
        mid('turn/counter',x+w-39,cy+17);
        word('remaining',remaining,x+w-39,cy+16,29,brown,0,29);
      }else{
        mid(extra?'turn/plus-one':'turn/times-two',cx,cy-1);
        word('action',extra?'Ещё ход!':'Ходи дважды!',mx,cy,extra?41:37,'#221417',0,251);
        mid('turn/rule',mx,cy+30);mid('turn/diamond',mx,cy+30);
        mid('frame/spark',cx-28,cy-29);mid('frame/spark',x+w-18,y+16,.7);
      }
    }
    group='Help';
    plate(anchors.help,'frame/enamel');
    mid('buttons/question',1596,55,.93);
    mid('frame/spark',1560,26,.66);
    group='Pause';
    plate(anchors.menu,'frame/steel');
    mid('buttons/menu',1724,57);
    word('menu','Меню',1809,57,34,cream,2.4,115);
    group='QuestPanel';
    const [qx,qy,qw,qh]=anchors.quests;
    for(const id of ['shadow','rim','body','keyline'])put('quest/'+id,qx-4,qy-4,qw+8,qh+12);
    put('quest/rail',qx+28,qy+104,279,8);
    group='Quests';
    const tx=qx+17.5,ty=qy+17;
    plate([tx,ty,300,78],'frame/enamel');
    mid('buttons/scroll',tx+51,ty+39,.63);
    word('quests','Квесты',tx+158,ty+38,38,cream,3,148);
    mid('buttons/arrows',tx+257,ty+39,.69);
    goals.forEach(({title,max,gold,tone,color},j)=>{
      group='Goal'+j;
      const x=qx+16.5,y=qy+121+j*216;
      for(const id of ['shadow','face',tone])put('quest/card-'+id,x-4,y-4,310,215);
      put('quest/corner',x,y);
      layers.push({id:'quest/corner',group,box:[x+246,y,56,56],flip:'x'});
      mid('quest/slot-'+tone,x+57,y+56);
      if(j===1)mid('buttons/scroll',x+57,y+56,.79);
      else {
        mid('quest/axe',x+57,y+56);
        mid('frame/spark',x+37,y+39,.56);
        mid('frame/spark',x+80,y+68,.47);
      }
      title.forEach((s,k)=>word('goal'+j+'Line'+k,s,x+196,y+55+(k-(title.length-1)/2)*28,27.5,cream,2,182));
      const amount=Math.max(0,Math.min(progress[j]||0,max));
      word('progress'+j,amount+'/'+max,x+63,y+122,32,color,2.4,92);
      put('quest/track',x+120,y+111,159,22);
      if(amount)layers.push({id:'quest/fill-'+tone,group,box:[x+124,y+116,151,12],fraction:amount/max});
      put('quest/reward',x+23,y+147,256,40);
      layers.push({group,id:'quest/coin',box:[x+61,y+148,36,36]});
      word('reward'+j,'+'+gold+' золота',x+175,y+166,24,'#ffce57',1.5,148);
    });
    return layers;
  }
  function draw(c,layers){
    c.textAlign='left';c.lineJoin='round';c.textBaseline='alphabetic';
    for(const item of layers){
      if(item.key){
        const {value,size,stroke,centerX,baseline,color}=item;
        const metrics=measure(value,size);
        const x=centerX-metrics.width/2+metrics.left;
        c.font=`900 ${size}px Nunito`;
        if(stroke){c.lineWidth=stroke;c.strokeStyle=ink;c.strokeText(value,x,baseline)}
        c.fillStyle=color;c.fillText(value,x,baseline);
        continue;
      }
      const {img,rect,border}=sprites[item.id];
      c.save();
      if(item.tile){
        const [x,y,w,h]=item.tile,a=item.cut;
        const path=new Path2D(`M${x+a} ${y}h${w-2*a}l${a} ${a}v${h-2*a}l${-a} ${a}h${2*a-w}l${-a} ${-a}v${2*a-h}Z`);
        c.clip(path);
        for(let i=0;i<w;i+=12)for(let j=0;j<h;j+=12)c.drawImage(img,...rect,x+i,y+j,12,12);
        c.restore();continue;
      }
      const [x,y,w,h]=item.box;
      c.translate(x,y);
      if(item.flip){
        const both=item.flip==='xy';
        c.translate(w,both?h:0);c.scale(-1,both?-1:1);
      }
      if(item.fraction!==undefined){
        c.beginPath();c.rect(0,0,w*item.fraction,h);c.clip();
      }
      if(!border)c.drawImage(img,...rect,0,0,w,h);
      else{
        const [l,b,r,t]=border,[u,v,sw,sh]=rect;
        const sx=[u,u+l,u+sw-r,u+sw],sy=[v,v+t,v+sh-b,v+sh];
        const dx=[0,l/2,w-r/2,w],dy=[0,t/2,h-b/2,h];
        for(let j=0;j<3;j++)for(let i=0;i<3;i++){
          if(dx[i+1]<=dx[i]||dy[j+1]<=dy[j])continue;
          c.drawImage(img,sx[i],sy[j],sx[i+1]-sx[i],sy[j+1]-sy[j],dx[i],dy[j],dx[i+1]-dx[i],dy[j+1]-dy[j]);
        }
      }
      c.restore();
    }
  }
  function render(canvas,config={}){
    const c=canvas.getContext('2d');
    c.setTransform(2,0,0,2,0,0);
    c.clearRect(0,0,1920,1080);
    const layers=compose(config);
    draw(c,layers);
    return layers;
  }
  return {ready,anchors,paths,compose,draw,measure,render};
})();
