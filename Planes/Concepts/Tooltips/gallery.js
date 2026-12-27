"use strict";
const Demo = (() => {
  const $=s=>document.getElementById(s);
  const {styles,entries,build,svg}=Hints;
  const query = new URLSearchParams(location.search);
  let style=Math.max(0,Math.min(4,(parseInt(query.get('style'),10)||1)-1));
  let entry=Math.max(0,entries.findIndex(e=>e.id===query.get('card')));
  let skill=entry||1,width=0,zoom=false,early=false;
  const toggle=(btn,pressed)=>btn.setAttribute('aria-pressed',String(pressed));
  const buttons=[];
  const on=(id,fn)=>$(id).addEventListener('click',fn);
  function focus(e){
    const stroke='#261609',light='#fff9bb';
    let selected='';
    if(!e.rows){
      selected=Ink.circle(e.x,e.y,41,'none',stroke,6)+Ink.circle(e.x,e.y,40,'none','#ffcc43',3.3)+
        Ink.star(e.x-28,e.y-28,10);
    }else{
      selected=Ink.path('M242 238H299L323 281L298 327H206','none',light,3)+Ink.star(298,238,8);
    }
    const cx=e.x+(e.rows?10:17),cy=e.y+(e.rows?16:13);
    const cursor=Ink.path('M0 0L3 34L11 25L19 39L26 35L18 22L30 21Z','#fff8de','#110c0a',3.5)+
      Ink.path('M5 10L20 18L13 18L6 25Z','#ffdf77');
    return selected+`<g id="cursor">${Ink.at(cx,cy,cursor)}</g>`;
  }
  function show(){
    const e=(early?Hints.opening:entries)[entry],b=build(style,e,width);
    $('battle').hidden=early;$('opening').hidden=!early;
    $('overlay').innerHTML=svg(Ink.at(b.x,b.y,b.art)+focus(e),0,0,1920,1080);
    buttons.forEach((v,i)=>toggle(v,i===style));
    $('width').value=b.w;
    $('size').value=`${b.w} × ${b.h}`;
    $('skill').value=String(skill);
    $('skill').classList.toggle('active',!!entry);
    toggle($('hit'),!early&&entry===0);
    toggle($('start'),early&&entry===0);
    toggle($('zoom'),zoom);
    $('zoom').textContent=zoom?'Всё поле':'Крупно';
    const scale=zoom?Math.min(1.7,1860/(b.x+b.w+35),1020/(b.h+b.top+116)):1;
    const top=zoom?Math.max(0,Math.min(b.y-b.top-34,1080-1080/scale)):0;
    const f=$('field');
    f.style.width=f.style.height=scale*100+'%';
    f.style.top=-top*scale*100/1080+'%';
    f.style.left='0';
    const panel=f.parentElement;
    panel.style.aspectRatio='16/9';
    if(zoom && window.innerWidth<650){
      // Portrait detail view keeps the entire card in frame without bitmap magnification.
      const viewW=b.w+82,viewH=b.h+b.top+62;
      panel.style.aspectRatio=viewW+'/'+viewH;
      f.style.width=192000/viewW+'%'; f.style.height=108000/viewH+'%';
      f.style.left=-(b.x-44)/viewW*100+'%';f.style.top=-(b.y-b.top-25)/viewH*100+'%';
    }
    f.dataset.active=e.id;
  }
  function select(index){
    entry=index;
    if(index)skill=index;
    show();
  }
  function setStyle(i){style=i;show()}
  function setWidth(w){width=w;show()}
  styles.forEach(({name},i)=>{
    const b=document.createElement('button');
    b.innerHTML=`<b>${i+1}</b>${name}`;b.onclick=()=>setStyle(i);
    $('variants').append(b);buttons.push(b);
  });
  entries.forEach((e,i)=>{
    const b=document.createElement('button');
    b.setAttribute('aria-label',e.name);
    const w=i?84:77;
    b.style.left=(e.x-w/2)/19.2+'%';b.style.top=(e.y-42)/10.8+'%';
    b.style.width=w/19.2+'%';b.style.height=84/10.8+'%';
    b.onpointerenter=ev=>{if(ev.pointerType==='mouse')select(i)};
    b.onclick=()=>select(i);
    $('targets').append(b);
    if(i)$('skill').add(new Option(e.name,String(i)));
  });
  $('skill').onchange=ev=>select(+ev.target.value);
  $('skill').onpointerdown=()=>{if(!entry)select(skill)};
  $('skill').onfocus=()=>{if(!entry)select(skill)};
  $('width').oninput=e=>setWidth(+e.target.value);
  function setOpening(flag){early=flag;select(0)}
  on('hit',()=>setOpening(false));on('start',()=>setOpening(true));on('zoom',()=>{zoom=!zoom;show()});on('auto',()=>setWidth(0));
  document.addEventListener('keydown',e=>{
    if(e.ctrlKey||e.altKey||e.metaKey||e.target.tagName==='SELECT')return;
    if(/^[1-5]$/.test(e.key))setStyle(+e.key-1);
    if(e.code==='Space'){e.preventDefault();select(entry?0:skill)}
  });
  if(query.has('export'))document.body.classList.add('export');
  const ready=Promise.all([document.fonts.load('900 32px Nunito','Ярость'),document.fonts.load('400 40px Ponomar','Удар топором'),$('battle').decode(),$('opening').decode()]).then(show);
  window.addEventListener('resize',()=>{if(zoom)show()});
  return {ready,setStyle,select,setWidth,setOpening};
})();
