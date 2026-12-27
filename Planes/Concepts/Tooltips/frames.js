"use strict";

// Geometry is in 1920 × 1080 reference units. The decorative parts stay at their native
// size. Only the connecting sides, rails and surface fills change when the box grows.
const Ink = (() => {
  const edge = '#190f11', gold = 'url(#rim)', lit = '#fff3b1';
  const at = (x,y,content,sx=1,sy=sx) =>
    `<g transform="translate(${x} ${y}) scale(${sx} ${sy})">${content}</g>`;
  const path = (d,fill='none',stroke='none',width=0,more='') =>
    `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${width}" ${more}/>`;
  const line = (d,stroke,w=2,opacity=1,more='') => path(d,'none',stroke,w,`opacity="${opacity}" ${more}`);
  const circle = (x,y,r,f,s='none',b=0) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" stroke="${s}" stroke-width="${b}"/>`;
  const box = (x,y,w,h,r=0) => r
    ? `M${x+r} ${y}h${w-r*2}q${r} 0 ${r} ${r}v${h-r*2}q0 ${r} ${-r} ${r}h${-w+r*2}q${-r} 0 ${-r} ${-r}v${-h+r*2}q0 ${-r} ${r} ${-r}Z`
    : `M${x} ${y}h${w}v${h}h${-w}Z`;
  const cut = (x,y,w,h,c=12) =>
    `M${x+c} ${y}h${w-2*c}l${c} ${c}v${h-2*c}l${-c} ${c}h${-w+2*c}l${-c} ${-c}v${-h+2*c}Z`;
  const tile = (x,y,w,h,r,f,s='none',b=0) => path(box(x,y,w,h,r),f,s,b);
  const rhombus = (x,y,r,f,s='none',w=0) => path(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,f,s,w);
  const rivet = (x,y,r=5,f=gold) => circle(x,y+1,r+1.6,'#160d0a')+
    circle(x,y,r,f,'#240f0c',1.8)+circle(x-1,y-1.6,r*.35,'#ffffcb');
  const star = (x,y,r=9) => at(x,y,path('M0 -12Q1 -1 10 0Q1 1 0 12Q-1 1 -10 0Q-1 -1 0 -12Z','#fffcec'),r/10);
  const icon = (id,x,y,s) => at(x,y,`<g transform="translate(-64 -64)">${VikingArt[id]}</g>`,s/128);
  const grad = (id,value,horizontal=false) => {
    const colors=value.split(' ');
    const stops = colors.map((s,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="#${s}"/>`).join('');
    return `<linearGradient id="${id}" x2="${horizontal?1:0}" y2="${horizontal?0:1}">${stops}</linearGradient>`;
  };
  const fills = {
    rim:'fffbbe ffd954 ba6311 ffcb49 ffeb93', yellow:'fff796 ffc638 e99418',
    panel:'202c46 141b2e 0b1220', garnet:'f26c38 a52416 670b15',
    banner:'ff8053 d33926 99142a 750f24', marine:'0e5362 0a3344 062431 071d2b',
    mint:'24c598 0c805e 07513d', amber:'ffcd54 e18d22 984218',
    sheet:'c0833a ffe5ab fff0c6 fff0c6 fce0a7 cb9048',
    roll:'76401f fcc979 fff0bc ffdf90 b57439 71381a', seal:'ff7842 c42f21 8c0f1b',
    silver:'fcffff b3eaff 568fbd 304377 8cddff e2ffff', frost:'145586 0c2e55 081735',
    cyan:'ddffff 7feafd 24aace', glacier:'c6fcff 2ca8df 115889',
    hide:'502722 341818 231014', timber:'da8140 964421 6e2818 4e1f13',
    bronze:'ffdb88 e39044 a34b26 743114 ffb646', cord:'d69b50 833410 4c1b0c'
  };
  function defs(){
    return `<defs>${VikingArt.defs}${Object.entries(fills).map(([k,v])=>grad(k,v)).join('')}
      ${grad('vellum','be7b38 ffe5b0 fff0c6 fff2cc ffe7af b67335',true)}
      <pattern id="form" width="12" height="12" patternUnits="userSpaceOnUse">
       <path d="M-1 1L1 -1M-1 13L13 -1M11 13L13 11" stroke="#fff" opacity=".025" stroke-width="2"/>
      </pattern>
      <pattern id="runic" width="38" height="38" patternUnits="userSpaceOnUse">
       <path d="M0 19L19 0L38 19L19 38Z M19 12L26 19L19 26L12 19Z" fill="none" stroke="#ffeca1" stroke-width="1.5" opacity=".06"/>
      </pattern>
      <pattern id="grain" width="173" height="33" patternUnits="userSpaceOnUse">
        <path d="M0 6C40 6 46 12 70 8S114 2 173 6 M0 17Q18 19 43 15T129 19L173 17 M25 26Q47 27 60 24M72 30C104 23 104 31 159 27" fill="none" stroke="#1b0704" stroke-width="2.6" opacity=".21"/>
        <path d="M11 11H39M98 22Q128 26 156 19M74 8L88 6" fill="none" stroke="#ffcc79" opacity=".24" stroke-width="1.6"/>
      </pattern>
      <pattern id="fibre" width="73" height="41" patternUnits="userSpaceOnUse">
        <path d="M5 8L9 6 M60 25L66 22 M38 12L39 10M13 34L14 34M32 27L35 25M49 32L54 29" stroke="#ad7036" stroke-width="1.5" opacity=".14"/>
      </pattern>
      </defs>`;
  }
  // Mirrored pieces are moved as a unit. The centre never scales a corner.
  const sides=(w,piece)=>piece+at(w,0,piece,-1,1);
  const corners=(w,h,piece)=>sides(w,piece+at(0,h,piece,1,-1));
  function knot(x,y,c,size=1){
    return at(x,y,line('M-16 0L-6 -10L6 2L14 -6L20 0L9 11L-8 -6M16 0L6 10L-6 -2L-14 6L-20 0L-9 -11L8 6',c,2.4),size);
  }
  function divider(w,y,c,margin=28,detail=true){
    const len=(w/2)-margin-13;
    return at(w/2,y,line(`M${-len-13} 0h${len}M13 0h${len}`,c,2,.75)+
      (detail?rhombus(0,0,6,c)+rhombus(-13,0,2.6,c)+rhombus(13,0,2.6,c):''));
  }
  function tab(x,y,size,art,style){
    const r=size/2;
    let back;
    if(style===0){
      const shape=cut(-r,-r,size,size,r*.43);
      back=at(0,3,path(shape,edge,edge,5))+path(shape,gold,edge,3.8)+
           path(cut(-r+5,-r+5,size-10,size-10,r*.36),'url(#garnet)',edge,2.7)+
           path(cut(-r+9,-r+9,size-18,size-18,r*.32),'none','#ffb76a',1,'opacity=".68"');
    }else if(style===1){
      back=circle(0,3,r+2,edge)+circle(0,0,r,gold,edge,3.6)+circle(0,0,r-6,'url(#frost)',edge,2.6)+circle(0,0,r-10,'none','#549dc9',1.7);
    }else if(style===2){
      const ring=Array.from({length:28},(_,i)=>{
        let a=i*Math.PI/14,rad=r+(i%2?0:3);
        return (i?'L':'M')+Math.round(rad*Math.cos(a))+' '+Math.round(rad*Math.sin(a));
      }).join('')+'Z';
      back=path(ring,'url(#seal)','#671620',3)+circle(0,0,r-5,'#730d18','#ff9d59',2.4);
    }else if(style===3){
      back=rhombus(0,3,r*1.14,edge,edge,5)+rhombus(0,0,r*1.14,'url(#silver)','#071830',3.3)+
        rhombus(0,0,r*.93,'url(#frost)','#081532',2.8)+rhombus(0,0,r*.83,'none','#75eaff',1.5);
    }else{
      const shield=`M${-r} ${-r*.89}Q0 ${-r*1.2} ${r} ${-r*.89}V0Q${r} ${r*.61} 0 ${r*1.1}Q${-r} ${r*.61} ${-r} 0Z`;
      back=at(0,4,path(shield,edge,edge,4))+path(shield,'url(#bronze)',edge,4)+
        at(0,0,path(shield,'url(#mint)',edge,3.5),.83);
    }
    return at(x,y,back+icon(art,0,style===4?-2:0,size*(style===3 ? .66 : .77)));
  }
  function pointer(style,y){
    const metal=[gold,gold,'#e4ad64','url(#silver)','url(#bronze)'][style];
    const inside=['#182238','#0c3f4e','#ffebbc','#103a66','#45211a'][style];
    const dark=['#0a0a11','#1d0f09','#532614','#05132a','#1c0c07'][style];
    return at(0,y,path('M3 -22L-21 0L3 22Z',metal,dark,4.2)+path('M2 -17L-16 0L2 17Z',metal)+
      path('M14 -18L-9 0L14 18Z',inside)+rhombus(-2,0,3.7,style===2?'#9c3924':lit));
  }
  function forge(w,h,art){
    const shape=cut(0,0,w,h,26);
    return at(0,6,path(shape,edge,'#0e0708',7))+
      path(shape,gold,'#0d0a0b',5)+path(cut(7,7,w-14,h-14,22),'url(#panel)','#080b12',4)+
      path(cut(12,12,w-24,h-24,18),'none','#53647b',1.5)+
      path(`M13 30L30 13H${w-30}L${w-13} 30V93H13Z`,'#263653')+
      path(`M13 30L30 13H${w-30}L${w-13} 30V93H13Z`,'url(#form)')+
      line(`M23 92H${w-23}`,'#090d17',5)+line(`M23 91H${w-23}`,'#d99b37',2.3)+
      corners(w,h,path('M8 28L28 8H57L49 16H31L16 31V43L8 51Z',gold,edge,2))+
      tab(59,51,70,art,0)+star(34,21,6)+knot(w-54,52,'#ffc450',.85);
  }
  function banners(w,h){
    const shape=box(0,0,w,h,31);
    const fold=path('M32 27L-13 22L-3 49L-14 76L36 68Z','url(#banner)',edge,4)+
      path('M10 61L29 69L18 81Z','#670c1c',edge,3);
    return at(0,6,path(shape,edge,edge,7))+path(shape,gold,edge,5)+
      tile(7,7,w-14,h-14,25,'url(#marine)',edge,3.5)+
      tile(11,11,w-22,h-22,20,'none','#5bafaa',1.6)+
      sides(w,fold)+tile(13,4,w-26,74,16,'#501427',edge,4)+
      tile(13,0,w-26,73,16,'url(#banner)',edge,4)+
      tile(18,5,w-36,63,12,'none','#ffb657',2)+
      sides(w,rhombus(39,37,8,'#ffc84f','#6c1316',2)+rhombus(39,35,3.5,'#fff6b8'))+
      sides(w,at(28,h-27,rhombus(0,0,8,'url(#yellow)',edge,2.5)+rhombus(0,-1,3,lit)));
  }
  function saga(w,h,art){
    const roll=path(`M4 5H${w-4}V30H4Z`,'url(#timber)','#4c230e',4)+
      sides(w,tile(-13,0,22,35,7,'url(#bronze)','#35180c',3)+tile(1,2,10,31,3,gold,'#542407',2))+
      tile(15,-3,w-30,39,9,'url(#roll)','#582213',4)+
      line(`M25 5H${w-25}`,'#fff9df',3,.78)+
      sides(w,path('M36 -4H54L51 13L54 36H36L33 13Z','url(#seal)','#581711',2.6)+line('M40 1L39 19','#ffb774',2));
    return tile(5,14,w-10,h-24,3,'#5b260f',edge,6)+
      tile(4,21,w-8,h-43,3,'url(#vellum)','#62260c',4)+
      tile(6,23,w-12,h-46,2,'url(#fibre)')+
      tile(18,32,w-36,h-64,1,'none','#bb7841',2)+
      tile(23,31,w-46,h-62,1,'none','#e1aa67',1.3)+
      sides(w,rhombus(21,h/2,7,'#b56236'))+
      roll+at(0,h-1,roll,1,-1)+tab(71,86,67,art,2)+knot(w-64,85,'#ab5930',.85);
  }
  function ice(w,h,art){
    const shape=cut(0,0,w,h,35);
    const jewel=path('M6 38L37 5H65L41 17L21 37L9 74Z','url(#silver)','#041730',2.6)+
      path('M13 36L35 14L30 31Z','url(#glacier)','#1266a4',1.6)+
      line('M8 82V66L19 42L39 22L64 10H90','#77e4ff',1.8)+star(26,26,6);
    const wing=path('M17 25L101 12L81 35L93 36L71 53L77 57L39 66Z','url(#silver)','#00132d',3.3)+
       path('M32 36L80 23L61 40L42 46Z M41 52L69 44L56 54L41 58Z','#198ed2');
    return at(0,6,path(shape,'#07162c','#051326',7))+
      path(shape,'url(#silver)','#041329',4.5)+path(cut(7,7,w-14,h-14,31),'url(#frost)','#092344',3)+
      path(cut(13,13,w-26,h-26,27),'none','#66c5f8',1.7)+
      path(cut(15,15,w-30,h-30,27),'url(#runic)')+
      corners(w,h,jewel)+at(w/2,-34,wing+at(0,0,wing,-1,1))+
      tab(w/2,10,76,art,3)+star(w/2+17,-14,8);
  }
  function hall(w,h,art){
    const body=cut(0,0,w,h,19);
    const corner=path('M-3 23L20 -3H66L52 11H28L11 29V51L-3 64Z','url(#bronze)',edge,3.3)+
      rivet(19,15,4)+rivet(8,38,3.7);
    const plank=cut(12,7,w-24,84,12);
    return at(0,6,path(body,'#1b0807','#160905',8))+
      path(body,'url(#timber)',edge,5)+path(body,'url(#grain)')+
      path(cut(11,8,w-22,h-22,14),'url(#hide)','#200d04',4)+
      path(cut(18,17,w-36,h-37,10),'none','#d28b44',2.3,'stroke-dasharray="6 7" opacity=".8"')+
      at(0,3,path(plank,edge,edge,5))+path(plank,'url(#timber)',edge,4)+
      path(plank,'url(#grain)')+line(`M26 11H${w-26}`,'#ffb964',3,.8)+
      line(`M19 48H${w-19}`,'#401608',2,.6)+line(`M19 51H${w-19}`,'#ffb76c',1.5,.4)+
      corners(w,h,corner)+tab(73,49,82,art,4)+rivet(w-39,48,6);
  }
  const frames=[forge,banners,saga,ice,hall];
  function surface(style,w,h,art,y){
    return `<g id="frame">${frames[style](w,h,art)}${pointer(style,y)}</g>`;
  }
  return {at,path,line,circle,cut,box,tile,rhombus,rivet,star,icon,knot,divider,tab,defs,surface,sides,gold,edge,lit};
})();
