// The six floor engravings and the expedition seal. Run with Node from the project root.
const fs = require('node:fs');
const path = require('node:path');
const { Resvg } = require(path.resolve('Logs/SagaGraphics/node_modules/@resvg/resvg-js'));
const p = (d,fill='none',stroke='#311317',w=3) => '<path d="'+d+'" stroke="'+stroke+'" stroke-width="'+w+'" fill="'+fill+'"/>';
const g = (transform,svg) => '<g transform="'+transform+'">'+svg+'</g>';
const twin = svg => svg+g('translate(128 0) scale(-1 1)',svg);
const grad = (id,a,b,c) => '<linearGradient id="'+id+'" x2="0" y2="1"><stop stop-color="'+a+'"/><stop offset=".55" stop-color="'+b+'"/><stop offset="1" stop-color="'+c+'"/></linearGradient>';
const gold='url(#gold)',bone='url(#bone)',fire='url(#fire)',blood='url(#blood)',ink='#230e19';
const defs = grad('gold','#fff6a0','#fca630','#96401b') + grad('bone','#ffdaa0','#ec7130','#a41f20')
  + grad('fire','#ff9355','#f73720','#b1072a') + grad('blood','#a91029','#730e2b','#420b21');
function write(name,w,h,vw,vh,content) {
    const svg='<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+vw+' '+vh+'" stroke-linecap="round" stroke-linejoin="round"><defs>'+defs+'</defs>'+content+'</svg>';
    fs.writeFileSync('Assets/Resources/Saga/'+name+'.png',new Resvg(svg).render().asPng());
}

// Warm outlines remain legible on a dark plate. The broken helm echoes the guard's riveted cap.
const horns = twin(
    p('M37 56Q-2 47 7 8Q16 30 39 27Z',bone,ink,4)
  + p('M11 24Q16 37 34 39L33 47Q19 42 11 24Z','#cc4232','none')
  + p('M18 29L24 36 22 30','none','#fff0b0',1.8)
  + p('M22 48Q24 32 32 25L40 28 31 54Z',gold,ink,3));
const jaw = p('M33 59L95 59 100 80 94 93 86 96 83 112 74 115 64 118 54 115 44 112 42 96 32 92 28 79Z',blood,ink,5)
  + p('M31 49H97L97 73 91 81 96 88 82 92 78 108 69 110 64 112 58 110 50 108 46 92 32 88 36 81 31 73Z',fire,ink,3.8)
  + twin(p('M35 86L40 82 49 90 44 87Z','#ffb253','none')
    + p('M54 111L54 99M40 89L47 91 51 98','none',ink,3.3)
    + p('M43 57Q31 65 38 76Q44 85 55 79L60 71Z',ink,ink,2)
    + p('M39 71L50 75 54 74Q44 80 39 71Z','#ff781b','none')
    + p('M52 96L58 96','none','#ffb657',2))
  + p('M64 115V101M58 90L64 80 70 90 64 88Z',ink,ink,3);
const helm = p('M26 50C26 27 42 14 64 14C86 14 102 27 102 50Z',blood,ink,4)
  + twin(p('M32 43Q38 22 59 20L54 42Z',fire,'none')
    + p('M37 34Q45 26 52 25','none','#ffb350',3)
    + p('M28 37L24 46 25 58 39 58 62 70 64 45Z',blood,ink,3.7)
    + p('M27 44L42 45 58 53V61L41 52 27 51Z',fire,'none')
    + p('M28 43L42 44 54 49','none','#ffab5d',2)
    + p('M33 45L36 48 33 51 30 48Z',gold,ink,1.3))
  + p('M58 15L65 14 62 23 68 27 63 35 71 30 75 43 63 60 54 44Z',gold,ink,3.5)
  + p('M51 47L64 37 77 47 64 70Z',gold,ink,3.5)
  + p('M58 48L64 43 70 48 64 59Z',blood,ink,1.7)
  + p('M60 48L64 45 63 51Z','#ffc255','none');
const splinters = twin(p('M13 68L8 78 18 73Z',fire,ink,2.4)+p('M24 96L12 103 20 89Z',fire,ink,2.4)
  + p('M36 112L30 118 32 108Z',gold,ink,2));
write('DefeatSkull',256,256,128,128,splinters+horns+jaw+helm);

const edge='#6e4a35',light='#ffe2a2',dark='#895932',gray='#b3a17e',shadow='#613819';
const stone = (d,c=gray,w=2.7)=>p(d,c,edge,w);
const stroke=(d,c=light,w=2.5)=>p(d,'none',c,w);
const grass = (x,y,s)=>g('translate('+x+' '+y+') scale('+s+')',
     stone('M0 0Q-7-13-17-16Q-6-18-1-11L-3-25Q5-20 6-10Q13-18 20-16L9-5 7 0Z','#83953e')
     +stroke('M0-20L3-6M11-11L6-4','#c8cf66',2));
const pebble = (x,y,s)=>g('translate('+x+' '+y+') scale('+s+')',
    stone('M-16-2L-10-10 4-13 13-9 16-3 10 2-10 2Z')
    +stroke('M-10-8L2-10 7-8')+stroke('M-13-2L2-1 12-4','#806354'));
const fossils = stone('M13 32L29 21 55 12 86 14 112 33 97 48 68 50 45 46 27 49Z','#c59058')
  +stroke('M20 31L56 15 85 17 104 31M47 36L36 30 61 19 89 32 72 42 52 32 62 27 71 31')
  +stroke('M21 37L46 42 64 48 95 45 107 34M44 36L34 31 61 21 87 33 72 44 50 33 62 29 70 33',dark,2.5);
const tuft=grass(43,38,1.23)+grass(80,42,.83)+pebble(65,46,1.2)+pebble(31,47,.65)+pebble(100,47,.5);
const pot=stone('M31 36L49 39 65 28 74 34 87 19 84 39 70 48 45 48Z','#ad512d')
    +stone('M28 26L37 15 65 17 57 29 54 24 48 33Z','#d17940')
    +stroke('M37 19L57 20M34 23L50 26M52 44L68 44 79 36')
    +stone('M90 39L102 36 111 42 94 47Z','#d17940');
const shell=stone('M48 50C24 50 21 18 54 12 85 6 103 35 73 43L62 47Z','#d7ad71')
    +stroke('M50 46C26 40 39 14 65 17 93 21 83 39 62 40 43 41 45 25 62 25Q75 25 68 32L60 31',light,5)
    +stroke('M50 48C26 42 39 16 65 19 93 23 83 41 62 42 43 43 45 27 62 27Q75 27 68 34L60 33M32 28L37 31M45 16L50 21M66 14L64 18M82 21L76 23',dark)
    +pebble(96,44,.68);
const shroom=(x,y,s)=>g('translate('+x+' '+y+')scale('+s+')',stone('M-6 0L-4-18 2-18 6-2Z',light)
    +stone('M-17-13Q-18-23-6-28Q10-33 16-16Q16-9-17-13Z','#aa542b')
    +stroke('M-10-21Q-7-25 0-25M6-20L8-20','#ffd482',3.3));
const fungi=grass(29,48,.71)+shroom(54,47,1.27)+shroom(87,49,.92)+pebble(41,49,.55);
const leaves = stone('M21 35L46 31 27 16Q57 15 63 36L56 41Z','#8d9237')
    +stone('M60 44Q66 17 101 13Q98 35 70 44Z','#ae7538')
    +stroke('M40 22L57 35M73 36L92 21M73 28L81 30','#f6c965')+pebble(58,49,.72)+pebble(97,46,.42);
const base='<ellipse cx="64" cy="44" rx="50" ry="9" fill="'+shadow+'" opacity=".28"/>';
write('DungeonDecor',384,128,384,128,[tuft,fossils,pot,shell,fungi,leaves].map((s,i)=>
  g('translate('+i%3*128+' '+Math.floor(i/3)*64+')',base+s)).join(''));
