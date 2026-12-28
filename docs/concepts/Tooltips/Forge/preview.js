"use strict";
// Локальный макет. Использует PNG по одному, чтобы работать и через file://.
// Сюжеты, палитра и переносы общие с галереей. Все числа рисуются во время показа.
const ForgeDemo = (() => {
  const $ = id => document.getElementById(id);
  const scene = $('scene'), ctx = scene.querySelector('canvas').getContext('2d');
  const {entries, opening, flow} = Hints, palette = Hints.styles[0];
  const parts = {}, query = new URLSearchParams(location.search);
  if (query.has('export')) document.documentElement.classList.add('export');
  const combat = 'axe blade helm throw fist knife bow potion rune'.split(' ');
  const piece = id => (combat.includes(id) ? 'combat/' : 'talents/') + id;
  const keys = new Set([
    ...'shadow rim body keyline head hatch rule corner knot star pointer socket'.split(' ').map(k => 'frame/' + k),
    ...'shadow rim body keyline corner socket divider gem'.split(' ').map(k => 'wallet/' + k),
    ...'on off ready cycle spent count'.split(' ').map(k => 'status/' + k),
    'focus/damage', 'focus/talent', 'damage/total', 'damage/value', 'damage/dots',
    ...entries.map(e => piece(e.art)), ...combat.map(piece),
    ...['swing','ambush','movingShot','strike'].map(piece)
  ]);
  let selected = 'damage', customWidth = 0, loaded = false, early = false;
  function load(key) {
    const img = new Image();
    img.src = 'PNG/' + key + '.png';
    return img.decode().then(() => {parts[key] = {img, rect:[0,0,img.width,img.height]}});
  }
  function draw(key, x, y, w, h) {
    const {img, rect} = parts[key];
    ctx.drawImage(img, ...rect, x, y, w ?? rect[2]/2, h ?? rect[3]/2);
  }
  // Значения отступов здесь в единицах холста. В Forge.json задан Sprite.border в пикселях ×2.
  function slice(key,x,y,w,h,l,b=l,r=l,t=b) {
    const {img,rect:[u,v,sw,sh]} = parts[key];
    const sx=[u,u+2*l,u+sw-2*r,u+sw], sy=[v,v+2*t,v+sh-2*b,v+sh];
    const dx=[x,x+l,x+w-r,x+w], dy=[y,y+t,y+h-b,y+h];
    for(let i=0;i<3;i++) for(let j=0;j<3;j++) {
      if(dx[i+1]>dx[i] && dy[j+1]>dy[j])
        ctx.drawImage(img,sx[i],sy[j],sx[i+1]-sx[i],sy[j+1]-sy[j],dx[i],dy[j],dx[i+1]-dx[i],dy[j+1]-dy[j]);
    }
  }
  function corners(key,w,h) {
    for(const x of [0,w]) for(const y of [0,h]) {
      ctx.save();
      ctx.translate(x,y);
      ctx.scale(x ? -1 : 1,y ? -1 : 1);
      draw(key,0,0);
      ctx.restore();
    }
  }
  function measure(value,size) {
    ctx.font = `900 ${size}px Nunito`;
    return ctx.measureText(String(value).replaceAll('*','')).width;
  }
  function label(value,x,y,size,color,align='center',outline=false) {
    ctx.font=`900 ${size}px Nunito`;
    ctx.textAlign=align;
    ctx.fillStyle=color;
    const baseline=Math.round(y+size*.35);
    if(outline){
      ctx.lineWidth=3;
      ctx.strokeStyle='#111522';
      ctx.lineJoin='round';
      ctx.strokeText(value,x,baseline);
    }
    ctx.fillText(value,x,baseline);
  }
  function glyph(id,x,y,side) {
    // Полезное поле иллюстрации занимает 91% ячейки игрового атласа.
    const key=piece(id), [, ,w,h]=parts[key].rect;
    const scale=side/Math.max(w,h)/(combat.slice(3).includes(id) ? 1 : .91);
    draw(key,x-w*scale/2,y-h*scale/2,w*scale,h*scale);
  }
  function frame(w,h,e,tip) {
    slice('frame/shadow',-4,2,w+8,h+8,36);
    for(const id of ['rim','body','keyline']) slice('frame/'+id,-4,-4,w+8,h+8,36);
    slice('frame/head',13,13,w-26,80,19,0);
    ctx.save();
    ctx.clip(new Path2D(`M13 30L30 13H${w-30}L${w-13} 30V93H13Z`));
    for(let x=12;x<w-13;x+=12) for(let y=12;y<93;y+=12) draw('frame/hatch',x,y);
    ctx.restore();
    slice('frame/rule',20,88,w-40,8,5,0);
    corners('frame/corner',w,h);
    draw('frame/socket',21,10);
    glyph(e.art,59,51,53.9);
    draw('frame/star',28,13.8,12,14.4);
    draw('frame/knot',w-74,40);
    draw('frame/pointer',-24,tip-25);
    const size=Math.min(37,Math.floor(37*(w-197)/measure(e.name,37)));
    label(e.name,110,52,size,palette.title,'left',true);
  }
  function damageData(w,e) {
    if(!e.rows.length) return {h:190};
    const foot=flow(e.note,w-65,22), fixed=214+26*foot.length;
    const pitch=Math.max(38,Math.min(43,Math.floor((760-fixed)/e.rows.length)));
    return {foot,pitch,h:fixed+pitch*e.rows.length};
  }
  function damage(w,e,{foot,pitch}) {
    if(!e.rows.length) {
      label('Нет стрел',w/2,135,29,palette.muted);
      return;
    }
    e.rows.forEach(([name,n,id],i)=>{
      const cy=106+Math.floor(pitch/2)+pitch*i, value=(i&&n>0?'+':'')+n;
      glyph(id,51,cy,36);
      label(name,80,cy,28,palette.fg,'left');
      const end=Math.min(w-98,w-52-measure(value,30));
      for(let x=Math.ceil(92+measure(name,28));x+5<=end;x+=10) draw('damage/dots',x,cy+3);
      label(value,w-38,cy,30,i?palette.bonus:palette.fg,'right');
    });
    const y=115+pitch*e.rows.length, sum=e.rows.reduce((s,r)=>s+r[1],0);
    const extra=Math.max(0,Math.ceil(measure(sum,44)-78));
    slice('damage/total',24,y-2,w-48,65,18,0);
    slice('damage/value',w-155-extra,y-1,130+extra,63,26,0,16);
    label('Итого',48,y+31,32,palette.accent,'left');
    label(sum,w-86-extra/2,y+31,44,'#170e0a');
    foot.forEach((s,i)=>label(s,w/2,y+87+26*i,22,palette.muted));
  }
  function talentData(w,e) {
    const feature=e.text.match(/^\*([^*]+)\.\* (.+)$/);
    const rows=flow(feature ? feature[2] : e.text,w-78,29);
    const start=115+(feature?45:0);
    const status=flow(e.status,w-134,25), y=start+rows.length*37+16;
    return {feature,rows,start,status,y,h:y+status.length*30+50};
  }
  function talent(w,e,{feature,rows,start,status,y}) {
    if(feature) label(feature[1],39,130,32,palette.accent,'left');
    rows.forEach((row,i)=>{
      let x=39;
      row.split('*').forEach((part,j)=>{
        label(part,x,start+16.5+37*i,29,j%2 ? palette.accent : palette.fg,'left');
        x+=measure(part,29);
      });
    });
    const height=24+30*status.length, max=Math.max(...status.map(s=>measure(s,25)));
    const mark=e.cycle?'cycle':e.spent?'spent':e.limited?'count':'ready';
    slice(e.spent?'status/off':'status/on',27,y-1,w-54,height+2,15);
    draw('status/'+mark,(w-max)/2-32,y+height/2-14);
    status.forEach((s,i)=>label(s,w/2+19,y+26+30*i,25,e.spent?palette.muted:palette.bonus));
  }
  function wallet(value) {
    const size=Math.min(41,Math.max(33,Math.floor(41*96/measure(value,41))));
    const w=233+Math.max(0,Math.ceil(measure(value,size)-96));
    ctx.translate(343,831);
    for(const id of ['shadow','rim','body','keyline']) slice('wallet/'+id,0,0,w,88,28);
    corners('wallet/corner',w,84);
    draw('frame/pointer',-24,44-25);
    draw('wallet/socket',20,7);
    draw('wallet/gem',32,17.5,42,49);
    draw('frame/star',29,13,12,14.4);
    draw('wallet/divider',91,15);
    label(value,161+(w-233)/2,43,size,'#85eaff','center',true);
    return [w,88];
  }
  function render(e,width) {
    ctx.setTransform(2,0,0,2,0,0);
    ctx.clearRect(0,0,1920,1080);
    if(!e) return wallet($('gems').value || '0');
    const w=width||palette.widths[e.rows?0:1];
    const info=e.rows ? damageData(w,e) : talentData(w,e);
    const h=info.h, target=e.y-(e.rows?112:Math.round(h/2));
    const Y=h<=564?Math.max(124,Math.min(688-h,target)):Math.max(148,Math.min(910-h,target));
    if(e.rows) {
      draw('focus/damage',204,235);
      draw('frame/star',290,228.4,16,19.2);
    } else {
      draw('focus/talent',e.x-45,e.y-45);
      draw('frame/star',e.x-38,e.y-40);
    }
    ctx.translate(352,Y);
    frame(w,h,e,Math.max(54,Math.min(h-54,e.y-Y)));
    if(e.rows) damage(w,e,info); else talent(w,e,info);
    return [w,h];
  }
  function show(id) {
    selected=id;
    if(!loaded)return;
    if(id==='opening'||id==='damage') early=id==='opening';
    const gems=id==='wallet', source=early?opening:entries;
    const e=gems ? null : source.find(t=>t.id===(id==='opening'?'damage':id));
    const src='../Reference/'+(early?'Opening':'Battle')+'.png';
    if($('battle').getAttribute('src')!==src) $('battle').src=src;
    const [w,h]=render(e,customWidth);
    // Дублируем саму подсказку под полем на узком экране.
    const detail=$('detail'), transform=ctx.getTransform();
    detail.width=2*(w+38);
    detail.height=2*(h+20);
    detail.style.width=Math.round((w+38)*1.3)+'px';
    detail.getContext('2d').drawImage(ctx.canvas,transform.e-52,transform.f-12,detail.width,detail.height,
      0,0,detail.width,detail.height);
    $('size').value=`${w} × ${h}`;
    for(const btn of ['opening','damage','wallet']) $(btn).setAttribute('aria-pressed',String(id===btn));
    $('skill').value=e&&!e.rows?id:'';
    $('width').disabled=gems;
    if(!gems) $('width').value=w;
    return [w,h];
  }
  function target(id,name,x,y,w,h) {
    const btn=document.createElement('button');
    btn.setAttribute('aria-label',name);
    Object.assign(btn.style,{left:(x-w/2)/19.2+'%',top:(y-h/2)/10.8+'%',width:w/19.2+'%',height:h/10.8+'%'});
    btn.onpointerenter=btn.onclick=()=>show(id==='damage'&&early?'opening':id);
    scene.append(btn);
  }
  $('skill').add(new Option('Взятый талант',''));
  $('skill').options[0].disabled=true;
  entries.forEach((e,i)=>{
    target(e.id,e.name,e.x,e.y,i?80:89,i?80:76);
    if(i) $('skill').add(new Option(e.name,e.id));
  });
  target('wallet','Монеты',165,875,297,101);
  for(const id of ['opening','damage','wallet']) $(id).onclick=()=>show(id);
  $('skill').onchange=()=>show($('skill').value);
  $('gems').oninput=()=>{
    $('gems').value=$('gems').value.replace(/\D/g,'').replace(/^0+(?=\d)/,'').slice(0,10);
    show('wallet');
  };
  $('width').oninput=()=>{customWidth=Number($('width').value);show(selected)};
  $('reset').onclick=()=>{customWidth=0;$('gems').value='30';show(selected)};
  const ready=Promise.all([...Array.from(keys,load),document.fonts.load('900 29px Nunito'),$('battle').decode()])
    .then(()=>{
      loaded=true;
      const id=query.get('card');
      show(['opening','wallet',...entries.map(e=>e.id)].includes(id)?id:selected);
    });
  return {ready,show,parts,render};
})();
