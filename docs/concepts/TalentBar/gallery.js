"use strict";
const Gallery = (() => {
  const $ = id=>document.getElementById(id);
  const {styles,build,svg} = TalentPanels;
  const query = new URLSearchParams(location.search);
  const poster=query.has('poster');
  if(poster) document.body.classList.add('poster');
  let style=Math.max(-1,Math.min(4,(Number.parseInt(query.get('style')??'1',10)||0)-1));
  let early=query.has('opening'), count=8, comparing=poster||query.has('compare');
  const current={name:'Как сейчас',desc:'Исходная панель из игры. Тот же герой и те же таланты.'};
  const modes=[current,...styles];
  const toggle=(node,on)=>node.setAttribute('aria-pressed',String(on));
  const images={battle:'../Tooltips/Reference/Battle.png',opening:'../Tooltips/Reference/Opening.png',clean:'../AttackPanel/Battle/00-original.png'};
  const states=[1,8,20];
  const menu=modes.map((entry,j)=>{
    const btn=document.createElement('button');
    btn.innerHTML=(j?`<b>${j}</b>`:'')+entry.name;
    btn.onclick=()=>select(j-1);
    $('variants').append(btn);
    return btn;
  });
  const image=src=>{
    const v=new Image();
    v.src=src;
    return v.decode();
  };
  const assets=Promise.all([...Object.values(images).map(image),document.fonts.load('900 34px Nunito')]);
  const art=(data,prefix)=>svg(data).replaceAll('id="',`id="${prefix}-`).replaceAll('url(#',`url(#${prefix}-`);
  const percent=(n,max)=>n*100/max+'%';
  function panel(mode,key,focus) {
    const data=build(mode,early,count,focus);
    return `<div class="art" style="left:${percent(data.x-12,1920)};top:${percent(data.y-10,1080)};width:${percent(data.w+24,1920)}">${art(data,key)}</div>`;
  }
  function frame(mode,key) {
    const base=early?images.opening:images.battle;
    // The bare strip of Dungeon behind the old HUD comes from another native capture.
    const ui=mode===-1?'':`<img class="clean" src="${images.clean}" alt="">`+panel(mode,key,-1);
    return `<div class="scene"><img src="${base}" alt="">${ui}</div>`;
  }
  function highlight(j) {
    if(style>=0)for(const id of ['stage','detail']){
      const el=$(id).querySelector('.art');
      if(el)el.innerHTML=art(build(style,early,count,j),id);
    }
    if(j<0){$('hint').replaceChildren();return}
    const e=(early?Hints.opening:Hints.entries)[j+1];
    const y=positions()[j].y;
    // Keep the pointer level with the icon even for the bottom row of shields.
    const tip=Math.min(y,610), b=Hints.build(0,{...e,y:tip},0);
    $('hint').innerHTML=Hints.svg(Ink.at(b.x,b.y+y-tip,b.art),0,0,1920,1080);
  }
  function positions() {
    if(style<0) return Hints.entries.slice(1).map(e=>({x:e.x,y:e.y,w:84,h:84}));
    const b=build(style,early,count);
    return b.slots.map(({cx,cy,scale})=>({
      x:b.x+cx+(style===4?10*scale:0),y:b.y+cy,
      w:[90,95,89,70,102][style]*scale,h:[90,95,87,70,82][style]*scale
    }));
  }
  function targets(key) {
    const scene=$(key).querySelector('.scene');
    if(count===20)return;
    positions().forEach(({x,y,w,h},i)=>{
      const btn=document.createElement('button');
      btn.className='hit';
      btn.style.cssText=`left:${percent(x-w/2,1920)};top:${percent(y-h/2,1080)};width:${percent(w,1920)};height:${percent(h,1080)}`;
      btn.setAttribute('aria-label',Hints.entries[i+1].name);
      if(key==='detail')btn.tabIndex=-1;
      btn.onpointerenter=ev=>{if(ev.pointerType==='mouse')highlight(i)};
      btn.onpointerleave=ev=>{if(ev.pointerType==='mouse')highlight(-1)};
      btn.onfocus=()=>highlight(i);
      btn.onblur=()=>highlight(-1);
      btn.onclick=()=>highlight(i);
      scene.append(btn);
    });
  }
  function render() {
    $('preview').hidden=comparing;
    $('sheet').hidden=!comparing;
    $('hint').replaceChildren();
    $('compare').querySelector('span').textContent=comparing?'К бою':'Все пять рядом';
    toggle($('compare'),comparing);
    menu.forEach((v,j)=>toggle(v,!comparing&&j-1===style));
    toggle($('opening'),early);
    toggle($('battle'),!early);
    Array.from($('amount').children).forEach((btn,i)=>{
      btn.disabled=style===-1&&!comparing&&states[i]!==8;
      toggle(btn,count===states[i]);
    });
    $('tip').textContent=comparing?'Нажми на вариант, чтобы увидеть его в бою.':
      count===20?'Проверка плотности сетки. Дополнительные значки взяты из игрового атласа.':
      count===1?'Для одного таланта в заголовке появляется его название.':
      'Наведи на талант, чтобы увидеть подсказку. Клавиши 1–5 меняют вариант.';
    if(comparing) {
      $('sheet').replaceChildren();
      styles.forEach(({name},i)=>{
        const btn=document.createElement('button');
        btn.className='choice';
        btn.innerHTML=`<strong><b>${i+1}</b>${name}</strong><div class="crop">${frame(i,'c'+i)}</div>`;
        btn.onclick=()=>select(i);
        $('sheet').append(btn);
      });
    }else{
      if(style<0)count=8;
      const item=modes[style+1];
      $('name').textContent=(style>=0?`${style+1} · `:'')+item.name;
      $('description').textContent=item.desc;
      $('live').href=style<0?(early?images.opening:images.battle):`Scenes/${item.id}.png`;
      $('live').textContent=style<0?'Открыть кадр ↗':'В другом бою ↗';
      for(const key of ['stage','detail']){
        $(key).innerHTML=frame(style,key);
        targets(key);
      }
    }
  }
  function select(index){
    style=index;
    if(style<0)count=8;
    comparing=false;
    render();
  }
  $('compare').onclick=()=>{
    comparing=!comparing;
    if(!comparing&&style===-1)count=8;
    render();
  };
  $('opening').onclick=()=>{early=true;render()};
  $('battle').onclick=()=>{early=false;render()};
  Array.from($('amount').children).forEach((btn,j)=>btn.onclick=()=>{count=states[j];render()});
  document.addEventListener('keydown',e=>{
    if(e.ctrlKey||e.altKey||e.metaKey)return;
    if(/^[0-5]$/.test(e.key))select(+e.key-1);
    if(e.key==='ArrowRight')select((style+1)%5);
    if(e.key==='ArrowLeft')select(style<1?4:style-1);
    if(e.key==='Escape'){
      if(comparing)select(style);else highlight(-1);
    }
  });
  const ready=assets.then(()=>{render();return Promise.all(Array.from(document.images,img=>img.decode()))});
  return {ready,select};
})();
