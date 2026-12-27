"use strict";

// Native SVG mockups on the 1920 × 1080 reference canvas.
const TalentPanels = (() => {
  const x = 15, y = 345, w = 312, mid = w/2;
  const styles = [
    {id:'01-forge',name:'Кузница',desc:'Скошенные ячейки и светлые жетоны в цвет рамки.',top:62,step:92,pitch:92,bottom:16},
    {id:'02-company',name:'Дружина',desc:'Круглые медальоны под лентой. Фон подземелья остаётся виден.',top:65,step:96,pitch:97,bottom:5},
    {id:'03-north',name:'Северный лёд',desc:'Шестиугольники повторяют сетку поля. Заряды видны под значками.',top:69,step:88,pitch:94,bottom:35},
    {id:'04-oak',name:'Резной дуб',desc:'Два коротких ряда в деревянной раме оставляют место для эффектов.',top:58,step:72,pitch:71,bottom:18},
    {id:'05-banner',name:'Знамя',desc:'Две колонны щитов. Числа вынесены вправо от рисунков.',top:65,step:83,pitch:125,bottom:42}
  ];
  // Visible row order in the WebGL captures. null = no counter.
  const values = {opening:[null,1,null,1,1,null,2,null],battle:['+',0,'+',1,1,'+',2,null]};
  const path = (d,fill='none',stroke='none',sw=0,more='')=>
    `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}" ${more}/>`;
  const line = (d,stroke,sw=1,opacity=1,more='')=>path(d,'none',stroke,sw,`opacity="${opacity}" ${more}`);
  const g = (x,y,inside,sx=1,sy=sx)=>`<g transform="translate(${x} ${y}) scale(${sx} ${sy})">${inside}</g>`;
  const rot=(a,inside)=>`<g transform="rotate(${a})">${inside}</g>`;
  const cut=(x,y,w,h,r)=>`M${x+r} ${y}h${w-2*r}l${r} ${r}v${h-2*r}l${-r} ${r}h${-w+2*r}l${-r} ${-r}v${-h+2*r}Z`;
  const circle=(x,y,r,f,s='none',sw=0)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" stroke="${s}" stroke-width="${sw}"/>`;
  const rect=(x,y,w,h,r,f,s='none',sw=0)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${f}" stroke="${s}" stroke-width="${sw}"/>`;
  const rhomb=(x,y,r,f,s,sw)=>path(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,f,s,sw);
  const gold='url(#pGold)',mint='url(#pMint)',silver='url(#pSilver)',bronze='url(#pBronze)';
  const dark='#100c12',edge='#321609',navy='#081323',light='#fff9cf';
  const mirror=(s,width=w)=>s+g(width,0,s,-1,1);
  const corners=(s,height)=>mirror(s+g(0,height,s,1,-1));
  const shine=(x,y,r=1)=>g(x,y,path('M0 -10Q1 -1 8 0Q1 1 0 10Q-1 1 -8 0Q-1 -1 0 -10','#fffde8'),r);
  const pin=(x,y,r=4)=>circle(x,y+1,r+1.5,dark)+circle(x,y,r,gold,edge,1.3)+circle(x-1,y-1,r*.4,'#fffccc');
  const label=(txt,x,y,size,fill,stroke,sw=2.8,more='')=>
    `<text x="${x}" y="${y+size*.35}" font-family="Nunito" font-weight="900" font-size="${size}" text-anchor="middle" fill="${fill}" stroke="${stroke}" stroke-width="${sw}" paint-order="stroke" ${more}>${txt}</text>`;
  const grad=(id,colors,a='x2="0" y2="1"')=>{
    const c=colors.split(' ');
    return `<linearGradient id="p${id}" ${a}>${c.map((v,i)=>`<stop offset="${i/(c.length-1)}" stop-color="#${v}"/>`).join('')}</linearGradient>`;
  };
  const fills = {
    Gold:'ffffc0 ffd24a ffaf20 bc5b0d ffbf32 fff39d',
    Brass:'fff1a1 ffcd44 c46313 863309 cf7618 ffb832',
    Bronze:'ffdf73 f79d35 9c441c 682113 b95419 f7a747',
    Mint:'f4ffe4 7effd0 29f6c6 009e8f 29e4bc b4ffdc',
    Silver:'ffffff a4edff 679fcb 28476d a7e6ff ffffff',
    Steel:'d8deee a9b0c0 50556d 3e485f 8994ae',
    Coin:'ffface ffd655 f4a617',GreenCoin:'d3ffdd 69ffcf 16d8a9',
    Blank:'d3d6e0 a0afc3 7f8ba6',Pale:'ffffe1 ffe9a3 ffb845',
    Night:'26334d 151f35 0b1221',Head:'435377 2c4062 1d2943',
    Well:'070c1e 131e37 283e65',Teal:'001e28 04585b 118279',Off:'070c19 141b29 293244',
    Red:'ff9a51 e64b23 b71a10 750f16',RedSide:'de4721 b5230f 690713',
    Sun:'fffda1 ffd32f ffad18',Blue:'06437b 082445 07162b',Frost:'c6fbff 57dafa 3e97e5 1d4b8c 63e1fc',
    Ice:'4373ab 16345e 0b1c3e',IceWell:'040f29 0d2f60 134678',Snow:'fffffa d3f9ff 9dcaff',
    Oak:'ffc25d c7702b 92411c 65301e 8f431d',Plank:'a65524 76351b 512311',
    Hide:'3a1614 5f2718 9e4923',CutWood:'ffc259 e88a32 813818',
    Sea:'116360 123d41 09232b 061820',Silk:'258f7b 0b594e 073e3b',Jade:'2af5bc 0b9577 095c59',
    Enamel:'065443 06483e 022b31',Jet:'364562 15223d 080f20',Dull:'434c61 29344b 162032'
  };
  const artPaint=s=>s.replace(/id="/g,'id="mark-').replace(/url\(#/g,'url(#mark-');
  function defs(){
    return `<defs>${artPaint(VikingArt.defs)}${Object.entries(fills).map(([id,c])=>grad(id,c)).join('')}
    ${grad('Blade','94481a ffdf66 fffbbc ce7322 ffe785','x2="1" y2=".4"')}
    <pattern id="pHatch" width="12" height="12" patternUnits="userSpaceOnUse"><path d="M-1 1L1 -1M-1 13L13 -1M11 13L13 11" stroke="#fff" opacity=".045" stroke-width="2"/></pattern>
    <pattern id="pGrain" width="141" height="32" patternUnits="userSpaceOnUse">
      <path d="M-1 8Q28 0 63 8T142 8 M-1 16Q20 9 56 18T142 16 M12 24Q33 21 51 24T89 28 M103 25Q119 28 141 24" fill="none" stroke="#2b0d09" stroke-width="1.8" opacity=".34"/>
      <path d="M0 10Q28 4 54 9 M68 20Q112 27 142 18" fill="none" stroke="#ffbf5d" stroke-width="1.4" opacity=".2"/>
    </pattern>
    <pattern id="pWeave" width="34" height="45" patternUnits="userSpaceOnUse"><path d="M0 22L17 0L34 22L17 45Z M10 22L17 13L24 22L17 31Z" fill="none" stroke="#72e1c0" stroke-width="1.3" opacity=".07"/></pattern>
    </defs>`;
  }
  function symbol(id,x,y,side,spent){
    const paths=VikingArt[id];
    const inside=paths?artPaint(paths):`<image href="../Tooltips/Forge/PNG/talents/${id}.png" x="-6.33" y="-6.33" width="140.66" height="140.66"/>`;
    return g(x,y,`<g transform="translate(-64 -64)" opacity="${spent ? .54 : 1}">${inside}</g>`,side/128);
  }
  const knot=(x,y,s)=>g(x,y,line('M-16 0L-6 -10L6 2L14 -6L20 0L9 11L-8 -6M16 0L6 10L-6 -2L-14 6L-20 0L-9 -11L8 6',dark,5)+
    line('M-16 0L-6 -10L6 2L14 -6L20 0L9 11L-8 -6M16 0L6 10L-6 -2L-14 6L-20 0L-9 -11L8 6','#ffce59',2.8),s);
  const mark=(n,px,py,r,style)=>{
    if(n===null)return '';
    const ready=n==='+', zero=n===0;
    const ring=zero?'url(#pSteel)':ready?mint:style===2?silver:gold;
    const bright=style===0||style===3;
    const back=bright?zero?'url(#pBlank)':ready?'url(#pGreenCoin)':style===3?'url(#pPale)':'url(#pCoin)':
      zero?'url(#pDull)':ready?'url(#pJade)':style===2?'url(#pBlue)':style===4?'url(#pRed)':'url(#pJet)';
    const ink=bright?(zero?navy:ready?'#002d31':'#3e1609'):zero?'#e1e6f4':'#fffdf3';
    const rr=18;
    let a=circle(0,1.5,rr+1.8,dark)+circle(0,0,rr,ring,dark,2.1)+circle(0,0,rr-3,back,bright?'#633818':'#0a111c',bright ? .9 : 1.55);
    if(ready) a+=path('M-3 -9H3V-3H9V3H3V9H-3V3H-9V-3H-3Z',ink,bright?'none':'#053535',bright?0:1.1);
    else a+=label(String(n),0,-.25,String(n).length>1?19.5:26.5,ink,bright?'none':'#101326',bright?0:2);
    return g(px,py,a,r/rr);
  };

  function forge(h,title){
    const outside=cut(2,2,308,h-4,21), plate=cut(8,8,296,h-16,17);
    const head='M12 27L27 12H285L300 27V55H12Z';
    const cap=path('M7 25L25 7H56L48 14H29L14 29V40L7 48Z',gold,dark,2);
    return g(0,5,path(outside,dark,dark,7))+path(outside,gold,dark,4.6)+
      path(plate,'url(#pNight)',navy,3.8)+path(cut(11,11,290,h-22,15),'none','#5a6680',1.3)+
      path(head,'url(#pHead)')+path(head,'url(#pHatch)')+corners(cap,h)+
      line('M16 57H296',navy,5)+line('M16 56H296','#ecab3c',2)+
      mirror(knot(43,34,.72))+
      label(title,mid,33,34,'#ffffed',navy,3.5)+
      g(mid,h-11,rhomb(0,0,6,gold,dark,1.6)+mirror(line('M-28 0H-11','#f1b537',1.6),0));
  }
  function company(h,title){
    const tail=path('M11 18L53 24 61 66 8 60 23 40Z','url(#pRedSide)',dark,4)+
      line('M16 22L28 40 14 57','#ffb33a',2.4)+path('M45 47L60 66 76 48Z','#78100c',dark,2.5);
    const wing=path('M8 3Q40 15 65 15L66 48Q40 53 24 39L34 37Q18 32 14 22L26 23Q12 16 8 3Z',gold,edge,2.8)+
      line('M27 24L48 28M34 37L50 37','#8d3c10',2.6);
    const banner='M43 13Q156 -5 269 13V56Q156 45 43 56Z';
    return mirror(tail)+g(0,3,path(banner,dark,dark,6))+path(banner,gold,dark,3.4)+
      path('M48 17Q156 0 264 17V51Q156 40 48 51Z','url(#pRed)',edge,1.8)+
      line('M56 19Q156 4 256 19','#ffb558',2,.8)+mirror(wing)+
      mirror(rhomb(56,32,14,gold,dark,2.5)+rhomb(56,32,8,'url(#pRed)',edge,1.8)+shine(54,28,.43))+
      label(title,mid,29,36,'#fff6bf','#6f160d',4);
  }
  function north(h,title){
    const shape=`M2 68L29 37H69L88 18H224L243 37H283L310 68V${h-40}L276 ${h-11}H192L156 ${h}L120 ${h-11}H36L2 ${h-40}Z`;
    const cap='M18 29L48 9H264L294 29 259 59H53Z';
    const crystal=path('M8 3L34 25 41 1 54 28 62 37 45 58 16 65 23 47 5 38 24 32Z','url(#pFrost)',navy,3.2)+
      path('M8 3L33 33 24 32Z M41 2L38 32 52 28Z M6 38L29 39 23 47Z M17 64L43 50 42 57Z','#d4feff')+
      path('M34 16L52 35 34 56 18 35Z',silver,navy,2.7)+
      path('M34 23L45 35 34 48 24 35Z','#26e6ff','#07315b',2)+
      path('M34 23L34 37 24 35Z','#bffeff')+path('M34 37L45 35 34 48Z','#0064d3');
    return g(0,5,path(shape,navy,dark,6))+path(shape,'url(#pNight)',navy,9)+path(shape,'url(#pBlue)',silver,4)+
      path(shape,'url(#pWeave)')+
      mirror(line(`M9 85V${h-51}l29 31h58`,'#3879b2',2)+rhomb(9,h/2,5,silver,navy,1.5))+
      path(cap,silver,navy,4)+path('M26 30L50 14H262L286 30 257 54H55Z','url(#pIce)',navy,2)+
      line('M66 51H246','#2ed5ff',2)+mirror(crystal+shine(30,30,.6))+
      label(title,mid,33,34,'url(#pSnow)','#021538',3.3)+
      g(mid,h-10,mirror(path('M-25 -5L-9 -6 -3 1Z','url(#pFrost)',navy,1.6),0)+rhomb(0,-2,7,silver,navy,2)+rhomb(0,-2,3,'#00cbff'));
  }
  function oak(h,title){
    const outside=cut(1,13,310,h-15,14);
    const plank='M9 2H303L309 12 304 23 311 44 302 57H10L1 47 6 35 1 15Z';
    const dragon=path('M53 51Q32 47 33 36L24 42 24 33 13 36 17 26 6 20Q16 14 26 16L13 5Q39 4 43 18L55 18 66 29 60 41 53 35 42 35Q44 41 53 41Z',gold,edge,3.3)+
      path('M30 19L49 25 38 29ZM41 22L32 10Q40 12 41 22M51 27L61 29 56 32Z','#7e2a11')+
      circle(46,25,2.3,dark)+line('M18 21L29 24 25 32 34 28','#b45710',2.2);
    return g(0,4,path(outside,edge,dark,7))+path(outside,'url(#pOak)',dark,4)+path(outside,'url(#pGrain)')+
      path(cut(10,45,292,h-57,9),'#321417',edge,4)+
      line(`M15 ${h-9}H297`,'#f49e40',2)+
      mirror(path(`M2 ${h-30}h10v13l7 6h12v10H13L2 ${h-12}Z`,bronze,edge,2)+pin(12,h-11,4))+
      g(0,3,path(plank,dark,dark,5))+path(plank,'url(#pOak)',edge,3.8)+path(plank,'url(#pGrain)')+
      path(cut(41,9,230,41,9),'url(#pPlank)','#46160b',2.5)+path(cut(41,9,230,41,9),'url(#pGrain)')+
      line('M61 11H251M61 48H251','#feaf46',2)+mirror(dragon)+
      label(title,mid,29,33,'#fff5cd','#38110b',4);
  }
  function banner(h,title){
    const cloth=(p)=>`M${18+p} 15H${294-p}V${h-34-p}L156 ${h-p}L${18+p} ${h-34-p}Z`;
    const loop=path('M30 3H52L58 21V46Q41 58 24 46V21Z','url(#pSilk)',dark,3)+
      line('M28 22V42L41 49 54 42V22','#d5a045',2.5)+pin(41,32,6);
    const foot=g(156,h-22,rhomb(0,0,12,gold,navy,2)+rhomb(0,0,6,'#078a78',edge,1.5)+
      mirror(path('M-47 -9L-17 -5 -12 0 -18 3Z',gold,navy,1.2),0));
    return g(0,4,path(cloth(0),dark,dark,7))+path(cloth(0),gold,dark,3.3)+path(cloth(5),'url(#pSea)',navy,2.7)+
      path(cloth(5),'url(#pWeave)')+path(cloth(10),'none','#dfae50',1.7)+
      path('M30 16H282V54Q156 71 30 54Z','url(#pSilk)')+
      rect(6,4,300,13,6,gold,dark,3)+mirror(rhomb(11,10,10,gold,dark,3)+pin(11,10,4)+loop)+
      line('M36 55Q156 69 276 55','#062126',5)+line('M36 54Q156 68 276 54','#efb437',2)+
      label(title,mid,36,32,'#fff3c7','#052b30',3.8)+foot;
  }

  function octagon(v,id,active) {
    const ready=v==='+', muted=v===0;
    const frame=muted?'url(#pSteel)':ready?mint:gold;
    const a=cut(-38,-38,76,76,15);
    const rim=ready?'#74ffdb':muted?'#71809c':'#f9b752';
    const plate=g(0,3,path(a,dark,dark,5))+path(a,active?'#fffbd9':frame,active?'#ffce44':navy,active?4:3)+
      path(cut(-33.5,-33.5,67,67,12),ready?'url(#pTeal)':muted?'url(#pOff)':'url(#pWell)',navy,2.4)+
      path(cut(-30.8,-30.8,61.6,61.6,10),'none',rim,1,'opacity=".53"')+
      line('M-34 -25L-24 -35H7',muted?'#d7e4f6':'#ffffe0',1.8,.72);
    return plate+symbol(id,v===null?0:-3,v===null?0:-3,v===null?58:54,muted)+mark(v,26,25,17.8,0)+
      (ready||active?shine(-26,-32,active?1.12:.64):'');
  }
  function medal(v,id,active) {
    const ready=v==='+', muted=v===0;
    const metal=muted?'url(#pSteel)':ready?mint:gold;
    const center=ready?'url(#pTeal)':muted?'url(#pOff)':'url(#pWell)';
    const ticks=Array.from({length:8},(_,j)=>rot(j*45,path('M-3 -40L0 -43 3 -40 0 -37Z',muted?'#c5ceda':ready?'#d2fff5':'#fff79d',muted?navy:ready?'#027871':'#8c4413',1))).join('');
    return circle(0,4,45,dark)+circle(0,0,43.5,metal,dark,3.8)+circle(0,0,37,center,dark,2.6)+
      circle(0,0,33.8,'none',muted?'#374355':ready?'#36cea4':'#995427',1.5)+
      line('M-32 -23A39.5 39.5 0 0 1 11 -38',muted?'#c6cddd':'#fffbd1',2.2,.9)+ticks+
      symbol(id,v===null?0:-2,v===null?0:-2,57,muted)+mark(v,27,25,18.3,1)+
      (active?circle(0,0,44.5,'none','#fff484',3.3):'')+
      (ready||active?shine(-27,-31,active?1.13:.82):'');
  }
  function hex(v,id,active) {
    const ready=v==='+',muted=v===0;
    const hexagon='M0 -47L40 -23V23L0 47L-40 23V-23Z';
    const metal=muted?'url(#pSteel)':ready?mint:gold;
    const shineColor=muted?'#b8c5dd':ready?'#acffef':'#fffbc1';
    return g(0,2,path(hexagon,dark,navy,5))+
      path(hexagon,metal,active?'#fffdde':navy,active?3.5:2.5)+
      path('M-39 22L-35 18V-20L-39 -22ZM39 -22L35 -20V18L39 22Z',ready?'#02a791':muted?'#617087':'#c96b18')+
      g(0,0,path(hexagon,muted?'url(#pOff)':ready?'url(#pTeal)':'url(#pIceWell)',navy,2.5),.875)+
      g(0,0,path(hexagon,'none',muted?'#37435b':ready?'#49cdbf':'#468dbf',1.6),.80)+
      line('M-37 -23L0 -45 15 -36',shineColor,2)+
      symbol(id,0,v===null?0:-5,v===null?57:55,muted)+
      mark(v,0,33,16.9,2)+(ready||active?shine(0,-44,active?1.04:.75):'');
  }
  function wood(v,id,active) {
    const ready=v==='+',muted=v===0;
    const metal=muted?'url(#pSteel)':ready?mint:'url(#pBrass)';
    return rect(-32,-29,64,64,12,'#150c10',edge,2)+
      rect(-31.5,-31.5,63,63,10,metal,active?light:dark,2.8)+
      rect(-27,-27,54,54,7,ready?'url(#pTeal)':muted?'url(#pOff)':'url(#pHide)',dark,2.7)+
      line('M-27 -25Q-26 -29 -20 -29H15',muted?'#e4e6f4':'#fff3ba',1.9,.8)+
      symbol(id,v===null?0:-2.5,v===null?0:-2.5,v===null?51:47.5,muted)+mark(v,20,19,14.4,3)+
      (ready||active?shine(-26,-24,active?1:.55):'');
  }
  function shield(v,id,active) {
    const ready=v==='+',muted=v===0;
    const metal=muted?'url(#pSteel)':ready?mint:gold;
    const shape='M0 -36L15 -32 38 -32L36 0Q35 24 0 38Q-35 24 -36 0L-38 -32H-15Z';
    return g(0,2,path(shape,dark,dark,5))+path(shape,metal,active?'#fffbd1':navy,3.4)+
      g(0,0,path(shape,muted?'url(#pOff)':ready?'url(#pTeal)':'url(#pWell)',navy,2.6),.86)+
      g(0,0,path(shape,'none',muted?'#546377':ready?'#5cffc5':'#ba8640',1.5),.76)+
      line('M-35 -29H-15L0 -34 15 -29H35',muted?'#c4cbd7':'#fffcc1',1.9)+
      symbol(id,0,-3,53,muted)+mark(v,40,6,17.5,4)+
      (ready||active?shine(-28,-28,active?1:.72):'');
  }
  const shells=[forge,company,north,oak,banner];
  const frames=[octagon,medal,hex,wood,shield];
  function layout(i,items=8) {
    const a=styles[i], single=items===1;
    const counts=single?[1]:items===8?[[3,3,2],[3,3,2],[3,2,3],[4,4],[2,2,2,2]][i]:i===4?[4,4,4,4,4]:[5,5,5,5];
    const compact=items>8;
    const pitch=compact?i===4?62:56:a.pitch;
    const step=compact?i===2?65:i===4?64:60:a.step;
    const scale=compact?[.60,.56,.59,.78,.61][i]:1;
    const slots=[];
    const h=a.top+step*counts.length+a.bottom;
    counts.forEach((cols,r)=>{
      for(let c=0;c<cols;c++){
        const cx=mid+(c-(cols-1)/2)*pitch-(i===4?(compact?5:10):0);
        const cy=a.top+step*(r+.5);
        slots.push({cx,cy,scale});
      }
    });
    return {h,slots};
  }
  const extra=['Pierce','Breath','Gather','Finish','Cover','Retreat','Intercept','Roll','Wall','Chase','Disarm','Thorns'];
  function build(i,early=false,count=8,focus=-1) {
    const {h,slots}=layout(i,count);
    const entries=(early?Hints.opening:Hints.entries).slice(1);
    const state=early?values.opening:values.battle;
    const title=count===1?entries[0].name:'Таланты';
    const shell=shells[i](h,title);
    const content=slots.map(({cx,cy,scale},j)=>{
      const id=entries[j]?.art??extra[j-8];
      const n=j<8?state[j]:null;
      return `<g data-slot="${j}" data-icon="${id}">${g(cx,cy,frames[i](n,id,j===focus),scale)}</g>`;
    }).join('');
    return {x,y,w,h,slots,art:`<g id="shell">${shell}</g><g id="talents">${content}</g>`};
  }
  function svg(b) {
    return `<svg xmlns="http://www.w3.org/2000/svg" width="${b.w+24}" height="${b.h+24}" viewBox="-12 -10 ${b.w+24} ${b.h+24}" stroke-linejoin="round" stroke-linecap="round" text-rendering="geometricPrecision">${defs()}${b.art}</svg>`;
  }
  return {x,y,w,styles,values,layout,build,svg};
})();
