'use strict';
module.exports=({art,stack,sprite})=>{
 const {P,C,G,ref,bevel,mirror,rivet,rot,run,axe,gold,ink,edge,diamond,star,shine,flare,tint,paints,sigil,seeded,plateMark,typeIcon,kits,scopeIcon,palette}=art;
 const unbox=svg=>svg.replace(/^<svg[^>]*>/,'').replace(/<\/svg>$/,'');
 const box=(w,h)=>[0,0,w,h];
 const pane=(w,h,fill,extra='')=>`<rect width="${w}" height="${h}" fill="${fill}" ${extra}/>`;
 const twice=(group,id,x,y,w,h,body,canvasWidth)=>{
  group(id,[x,y,w,h],body);
  group(id,[canvasWidth-x-w,y,w,h],null,{flip:true});
 };
 // Window, with an independent left tail and axe reflected on the right.
 const header=stack('header',904,145);
 const band='M105 11Q452 33 799 11L784 121Q452 145 120 121Z';
 twice(header,'heading/tail',5,18,215,127,P('M10 24L204 30L215 140L10 122L53 72Z',ref('velvet'),edge,6)+P('M28 34L129 41M27 114L124 117','none',gold,4),904);
 header('heading/cloth',[98,4,708,136],P(band,ref('velvet'),edge,10));
 header('heading/weave',[98,4,708,136],P(band,ref('weave')));
 header('heading/edge',[98,4,708,136],P(band,'none',gold,5));
 twice(header,'heading/axe',25,-10,150,150,G(99,59,rot(33,axe()),.95),904);
 sprite('window/shade',800,450,`<defs><radialGradient id="veil" cx="50%" cy="46%" r="52%" gradientTransform="translate(-.18 -.18) scale(1.36 1.4)"><stop stop-color="#31191d" stop-opacity=".812"/><stop offset=".81" stop-color="#110d19" stop-opacity=".863"/></radialGradient></defs>`+pane(800,450,'url(#veil)'),{scale:1});
 // Tall flag. Each field uses its own original coordinate space.
 const flag=stack('flag',430,670);
 const standard='M11 20H419V600L215 665L11 600Z';
 const bib='M31 299L215 262L399 299V578L215 638L31 578Z';
 flag('cloth/{tone}',box(430,670),t=>P(standard,ref('flag-'+t)));
 flag('surface/weave',box(430,670),P(standard,ref('weave')));
 flag('trim/outer',box(430,670),P(standard,'none',edge,7)+P(standard,'none',gold,4));
 flag('stitch/{tone}',box(430,670),(t,[pale])=>P('M23 32H407V591L215 651L23 591Z','none',pale,2,'stroke-dasharray="6 6"'));
 flag('body/{tone}',[28,259,374,382],(t,p)=>P(bib,p[4]));
 flag('trim/text',[28,259,374,382],P(bib,'none',gold,2.3));
 flag('surface/hatch',[28,259,374,382],P(bib,ref('metal')));
 flag('trim/pole',[0,8,430,25],G(0,5,P('M1 6H429V24H1Z',gold,edge,3)),{border:[5,6,5,6]});
 twice(flag,'trim/loop',52,2,39,47,G(0,5,P('M55 0H88V27L71 40L55 27Z',ref('wood'),edge,2)),430);
 twice(flag,'trim/pin',62,13,18,18,rivet(71,22,6),430);
 twice(flag,'trim/end',0,8,24,24,rivet(12,20,10),430);
 flag('trim/socket',[198,618,34,34],diamond(215,635,14,gold,edge,2));
 flag('jewel/{tone}',[204,624,22,22],(t,p)=>diamond(215,635,8,p[2],edge,2));
 const shades={grey:'#314564',green:'#06513c',blue:'#194590',red:'#941729',violet:'#632491',jade:'#105866'};
 const belt=stack('name',400,61);
 const beltPath='M0 0H400L388 30.5L400 61H0L12 30.5Z';
 belt('name/{tone}',box(400,61),t=>P(beltPath,shades[t]));
 belt('name/end',[0,0,131,61],`<defs><linearGradient id="fade"><stop stop-color="#090e23" stop-opacity=".7"/><stop offset="1" stop-color="#090e23" stop-opacity="0"/></linearGradient></defs>`+P('M0 0H131V61H0L12 30.5Z','url(#fade)'));
 belt('name/end',[269,0,131,61],null,{flip:true});
 belt('rule/name',[0,0,400,3],pane(400,3,'#ffc965'));
 belt('rule/name',[0,58,400,3]);
 sprite('rule/summary',433,1,pane(433,1,'#bc965c','opacity=".55"'));
 sprite('rule/section',260,18,mirror(260,P('M0 9H110L118 5','none',gold,2)+diamond(112,9,3,gold))+diamond(130,9,8,gold)+diamond(130,9,4,ref('velvet')));
 // Illustration behind the main icon.
 const field=stack('field',430,265);
 field('fold/{tone}',box(430,265),(t,[pale,,,shade])=>mirror(430,tint(.6,P('M16 28L119 208L7 330Z',shade)+P('M16 28L119 208','none',pale,3))));
 field('halo/{tone}',[88,15,254,254],(t,[pale,light])=>G(215,142,C(0,0,124,'none',light,1.5)+run(40,i=>rot(i*9,diamond(0,-116,4,pale,'none',0)))));
 field('rays/{tone}',box(430,265),(t,[pale])=>flare(215,133,173,pale));
 field('light/bloom',[89,2,252,252],C(215,128,124,ref('light')));
 for(const i of [0,1,2,3]){
  const rnd=seeded(10+i);
  const sparks=Array.from({length:7},(_,n)=>{
   const x=(n%2?406:24)+(n%2?-1:1)*rnd()*100,y=78+rnd()*120;
   return C(x,y,12,ref('fire'))+shine(x,y,3+rnd()*5);
  });
  for(const count of [3,7])sprite(`sparks/${count}-${i+1}`,430,265,sparks.slice(0,count).join(''));
 }
 sprite('light/spark',26,26,C(13,13,12,ref('fire'))+shine(13,13,8));
 const crest=stack('medal',300,220);
 twice(crest,'medal/wing',0,20,94,122,P('M90 73Q30 69 4 25Q-2 62 35 86L13 81Q24 108 58 116L39 117Q59 138 89 137Z',gold,edge,4),300);
 crest('wing/{tone}',[11,44,80,78],(t,[pale])=>P('M86 83Q33 74 14 48Q40 82 86 91M83 106Q53 104 37 94L81 117Z',pale,edge,2));
 crest('wing/{tone}',[209,44,80,78],null,{flip:true});
 crest('medal/aura',[44,4,212,212],C(150,110,104,ref('fire')));
 crest('medal/ring',[54,14,192,192],C(150,110,92,gold,edge,5));
 crest('center/{tone}',[64,24,172,172],(t,p)=>C(150,110,83,p[4],ink,3)+C(150,110,78,ref('tone-'+t),'#191419',3));
 crest('medal/light',[77,39,146,146],C(150,112,71,ref('light')));
 crest('medal/bolts',[56,16,188,188],G(150,110,run(8,i=>rot(22.5+45*i,rivet(0,-87,4)))));
 crest('medal/glint',[76,28,30,32],shine(91,44,12));

 // Horizontal cards and the control faces.
 const compact=stack('compact',487,317);
 const cBox=box(487,317),slice={border:[35,35,35,35]};
 compact('compact/rim-{tone}',cBox,t=>P(bevel(487,317,22,3),ref('glint-'+t),edge,5.5),slice);
 compact('compact/fill-{tone}',cBox,t=>P(bevel(487,317,19,8),ref('dusk-'+t),edge,2.4),slice);
 compact('compact/line',cBox,P(bevel(487,317,17,11),'none','#fffcce',1.8,'opacity=".34"'),slice);
 compact('compact/stitch',cBox,`<rect x="14" y="14" width="459" height="289" rx="15" fill="none" stroke="#ffe0ad" stroke-opacity=".53" stroke-width="2" stroke-dasharray="6 6"/>`);
 const action=stack('action',310,86),bevelSlice={border:[28,28,28,28]};
 action('button/rim',box(310,86),P(bevel(310,86,19,3),gold,edge,5.5),bevelSlice);
 for(const key of ['dark','teal'])sprite('button/'+key,310,86,P(bevel(310,86,16,8),ref(key),edge,2.4),bevelSlice);
 action('button/{mat}',box(310,86));
 action('button/bevel',box(310,86),P(bevel(310,86,14,11),'none','#fffcce',1.8,'opacity=".34"'),bevelSlice);
 const button=stack('select',262,65);
 button('select/rim',box(262,65),P(bevel(262,65,21,2),gold,edge,4.5),{border:[25,25,25,25]});
 button('select/fill',box(262,65),P(bevel(262,65,16,6),ref('amber'),edge,1.9),{border:[25,25,25,25]});
 button('select/highlight',[12,7,238,16],P('M15 20L25 10H237L247 20','none','#fff4bd',2,'opacity=".61"'),{border:[17,3,17,3]});
 twice(button,'select/stud',18,24,16,16,diamond(26,32,6,gold,edge,1.5),262);
 // Type and ownership can be changed independently of the flag.
 const colors={...palette,...Object.fromEntries(Object.entries(kits).map(([k,v])=>[k,v.slice(-2)]))};
 for(const [id,p] of Object.entries(colors)){
  const kind=!!kits[id],w=kind?188:232,c=kind?15:11;
  sprite('label/'+id,w,44,P(bevel(w,44,c-2,5),'url(#tag-'+id+')',edge,1.8),{border:[21,21,21,21]});
  sprite('folds/'+id,41,34,P('M16 11L-13 9L-4 23L-13 37L24 35Z',p[1],edge,2.5)+P('M-7 12L9 13M-7 34H10','none',gold,2),{x:-15,y:6});
 }
 sprite('label/pin',12,12,diamond(6,6,4,gold,edge,1.35));
 for(const [kind,w,c] of [['kind',188,15],['scope',232,11]]){
   const text=stack(kind,w,44);
   twice(text,'folds/{mat}',-15,6,41,34,null,w);
   text('label/'+kind+'-rim',box(w,44),P(bevel(w,44,c,2),gold,edge,3.8),{border:[21,21,21,21]});
   text('label/{mat}',box(w,44));
   text('label/shine',[c+5,6,w-2*(c+5),2]);
   text('label/pin',[w-19,16,12,12]);
 }
 sprite('label/shine',140,2,pane(140,2,'#fffad4','opacity=".4"'));
 sprite('label/portrait',56,56,C(28,28,27,'#1a2035','#f6c661',2)+C(28,28,25,'none','#1f1205',2));
 sprite('tier/strip',235,31,pane(235,31,'#070814','rx="7" opacity=".53"'),{border:[8,8,8,8]});
 sprite('tier/star',26,26,G(1,1,star()),{scale:4});
 sprite('tier/path',230,37,unbox(plateMark(2)));
 for(const key of Object.keys(kits))sprite('type/'+key,42,42,unbox(typeIcon(key)),{scale:3});
 sprite('type/path',42,42,P('M10 38V4M10 5Q17 0 25 6L39 6L33 13L38 20Q30 24 22 20L10 19',gold,edge,3)+P('M13 8L22 8L30 10L28 16H13Z',ref('velvet')));
 for(const [key,owner] of Object.entries({heart:'Здоровье',axes:'Урон',shield:'Защита',wing:'Ловкость'}))sprite('category/'+key,42,42,unbox(scopeIcon({owner})),{scale:3});
 sprite('category/range',42,42,P('M22 4A17 17 0 1 0 38 21M21 11A10 10 0 1 0 31 21','none',gold,3.5)+P('M20 22L37 5M27 5H37V15','none','#fffbd4',4));
 const arrow=P('M0 16V-12M-4 15L0 11L4 15','none','#fff1ac',3)+P('M-6 -9L0 -20L6 -9Z',gold,ink,1.3);
 sprite('category/arrows',42,42,G(20,21,rot(37,run(2,i=>G(12*i-6,0,arrow)))));
 for(const [key,color] of Object.entries({check:'#78ffce',back:'#fff5da',clock:'#ffdfa2',rank:'#a7efff',warn:'#ffab97',return:'#ffe8b7',roll:'',eye:'',video:''})){
  sprite('glyph/'+key,48,48,unbox(sigil(key)).replaceAll('currentColor',color),{scale:3});
 }
 sprite('glyph/taken',48,48,unbox(sigil('check')).replaceAll('currentColor','#3e1a09'));
};
