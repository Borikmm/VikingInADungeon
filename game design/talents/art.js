'use strict';

const strokes = {
  save:'M4 3h12l5 5v13H3V3ZM7 3v6h9V3m-9 18v-8h10v8M13 5v2',
  tune:'M3 6h4m4 0h10M3 12h10m4 0h4M3 18h4m4 0h10M7 4h4v4H7zm6 6h4v4h-4zm-6 6h4v4H7z',
  armor:'M7 3 2 6l1 6 3-1-1 9q7 2 14 0l-1-9 3 1 1-6-5-3-5 5zM8 11l4 4 4-4M12 15v5',
  hex:'M12 2 21 7v10l-9 5-9-5V7zM3 7l9 5 9-5m-9 5v10M8 5l8 5',
  dice:'M3 3h18v18H3zM7 7h.5M17 7h.5M12 12h.5M7 17h.5M17 17h.5',
  shuffle:'M3 6h3c6 0 6 12 12 12h3m-3-3 3 3-3 3M3 18h3q2 0 4-3m4-6q2-3 4-3h3m-3-3 3 3-3 3',
  list:'M8 6h13M8 12h13M8 18h13M3 6h1M3 12h1M3 18h1',
  eye:'M2 12Q12-3 22 12 12 27 2 12ZM9 12a3 3 0 1 0 6 0 3 3 0 0 0-6 0',
  branch:'M12 5v4m-7 6v-3h14v3m-7-6v8 M9 2h6v5H9zM2 16h6v5H2zm14 0h6v5h-6zM9 17h6v5H9z',
  shared:'m12 2 6 10-6 10-6-10zM5 5l-3 7 3 7M19 5l3 7-3 7',
  bag:'M4 10Q4 6 8 6h8q4 0 4 4v9q0 2-2 2H6q-2 0-2-2zM9 6V3h6v3M4 11q8 4 16 0M12 12v4',
  undo:'M3 10a9 9 0 1 1 2 8M3 4v6h6',
  plus:'M12 5v14M5 12h14', minus:'M5 12h14', close:'M5 5l14 14m0-14L5 19',
  fit:'M4 9V4h5m6 0h5v5m0 6v5h-5m-6 0H4v-5M9 12h6m-3-3v6',
  drag:'M12 2v20M2 12h20M9 5l3-3 3 3m0 14-3 3-3-3M5 9l-3 3 3 3m14 0 3-3-3-3',
  mouse:'M5 9a7 7 0 1 1 14 0v6a7 7 0 0 1-14 0zM12 6v4',
  lock:'M5 10h14v11H5zM8 10V7a4 4 0 1 1 8 0v3M12 14v3',
  check:'m4 12 5 5L20 6', next:'m9 6 6 6-6 6', clock:'M12 3a9 9 0 1 0 .01 0M12 7v5l4 2',
  link:'m9 15 6-6m-9 2-2 2a5 5 0 0 0 7 7l2-2m-2-12 2-2a5 5 0 0 1 7 7l-2 2'
};
function icon(id) {
  return '<svg class="symbol" aria-hidden="true" viewBox="0 0 24 24"><path d="'+strokes[id]+'"/></svg>';
}

const heartShape='M50 32C24 -2 -9 36 16 61L50 90 84 61C109 36 76 -2 50 32Z';
const shieldShape='M50 10 87 23Q87 72 50 92 13 72 13 23Z';
const artwork = {
  Giant:'<path fill="url(#ruby)" d="'+heartShape+'"/><path d="M15 44q1-18 17-17" stroke="white" fill="none" stroke-linecap="round"/><path fill="url(#gold)" d="m18 72 32-19 32 19v13L50 68 18 85Z"/><path fill="#fff5c3" d="M69 4h13v11h12v13H82v12H69V28H57V15h12Z"/>',
  Hunger:'<path fill="url(#ruby)" d="M74 14Q96 33 82 59L72 74 40 87Q54 69 40 49L22 27Q46 40 48 7L61 29Z"/><path fill="#ad4e2f" d="m9 83 51-65 11 8-50 67Z"/><path fill="url(#gold)" d="m40 14 37 31 16-1q-5 25-32 31l-4-17-31-27Z"/><path fill="url(#steel)" d="M89 47Q80 66 59 69l-6-21 7-14Z"/><path fill="#ffef98" d="m85 4 4 12 9 4-9 4-4 12-4-12-10-4 10-4Z" stroke="none"/>',
  Lure:'<path fill="url(#gold)" d="'+shieldShape+'"/><path fill="url(#blue)" d="M50 23 76 31Q73 62 50 78 27 62 24 31Z"/><path fill="#ffe59a" d="m7 17 13 1L35 33 24 44 8 30Z"/><path fill="#fff" d="M17 25 43 47l2-10 15 29-31-10 9-4-26-21Z"/><path fill="white" stroke="none" d="m64 27 3 16 13-6-9 12 15 6-17 1 4 17-12-16-4-11Z"/>',
  Call:'<path d="M47 48Q26 25 3 27q1 23 24 34L8 59q5 14 29 16M55 48q20-23 42-21Q95 50 73 61l19-2Q86 73 63 75" fill="url(#steel)"/><path fill="url(#gold)" d="m50 16 25 12q-1 35-25 51Q26 63 25 28Z"/><path fill="url(#blue)" d="M50 28 65 34Q64 53 50 66 36 53 35 34Z"/><path fill="#ffcb46" d="M8 66Q32 95 69 76l-7-9 30-2-12 29-5-10Q28 104 8 66Z"/>'
};
function artDefs() {
  const fills={gold:['#fffdd0','#ffc23f','#d45606'],blue:['#81fbff','#3197ff','#1633a4'],
    steel:['#ffffff','#d2ffff','#6297d2'],ruby:['#ff8840','#ff322e','#9d0030']};
  return '<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>'+
    Object.entries(fills).map(([id,f])=>'<linearGradient id="'+id+'" x2="0.3" y2="1"><stop stop-color="'+
      f[0]+'"/><stop offset=".53" stop-color="'+f[1]+'"/><stop offset="1" stop-color="'+f[2]+'"/></linearGradient>').join('')+
    '</defs></svg>';
}
function glyph(t) {
  if (artwork[t.id]) return '<svg viewBox="0 0 100 100" class="glyph" aria-hidden="true" stroke="#29100e" stroke-linejoin="round" stroke-width="4.3">'+artwork[t.id]+'</svg>';
  return '<i aria-hidden="true" class="glyph" style="background-position:'+((t.icon%8)*100/7)+'% '+(Math.floor(t.icon/8)*20)+'%"></i>';
}
function face(path) {
  return '<i class="face" aria-hidden="true" style="background-position:'+({Berserker:'50% 0', Guardian:'100% 0', Thrower:'0 100%'})[path]+'"></i>';
}

function landscape() {
  let seed=127;
  const random=()=>(seed=seed*16807%2147483647)/2147483647;
  let sky='', hills='', forest='';
  for(let i=0;i<350;i++){
    const x=random()*1500,y=random()*710;
    sky+='<circle cx="'+x+'" cy="'+y+'" r="'+(random()*1.7+.35)+'" opacity="'+random()*.72+'"/>';
    if(i%18===0) sky+='<path d="M'+x+' '+y+'l2-7 1 7 6 1-6 2-1 6-2-6-6-2Z"/>';
  }
  for (let layer=0;layer<3;layer++){
    const color=['#244161','#142d48','#10253c'][layer];
    let d='M-10 1100',snow='';
    for(let i=-1;i<13;i++){
      const x=i*134, y=450+105*layer-Math.abs(x-760)*.29+random()*140;
      d+=' L'+(x-60)+' '+(y+70)+'l25 -57 8 11 27-44 66 86 17 -16 46 64';
      snow+='<path fill="#6192a5" opacity=".27" d="M'+x+' '+(y-20)+'l-27 44-7-10-25 55 27-31 6 7 23-26-6 44 12-24 19 9Z"/>';
    }
    hills+='<path fill="'+color+'" d="'+d+'V1100Z"/>'+snow;
  }
  for(let k=0;k<3;k++){
    forest+='<g fill="'+['#10293b','#0a1d30','#061322'][k]+'">';
    for(let i=-1;i<88;i++){
      const x=i*18, y=862+96*k-293*Math.pow(Math.abs(x-715)/775,2)+Math.sin(i/8)*56;
      forest+='<use href="#fir" transform="translate('+Math.round(x)+' '+Math.round(y)+') scale('+(random()*1.06+.55+k*.24).toFixed(2)+')"/>';
    }
    forest+='</g>';
  }
  return '<svg viewBox="0 0 1500 1000" preserveAspectRatio="none" xmlns="http://www.w3.org/2000/svg"><defs>'+
    '<linearGradient id="night" x2="0" y2="1"><stop stop-color="#081629"/><stop offset=".46" stop-color="#1b4353"/><stop offset="1" stop-color="#0e2137"/></linearGradient>'+
    '<linearGradient id="mist" x2="0" y2="1"><stop stop-color="#081425" stop-opacity=".05"/><stop offset=".4" stop-color="#051327" stop-opacity=".55"/><stop offset="1" stop-color="#0c1c2a" stop-opacity=".24"/></linearGradient>'+
    '<path id="fir" d="M0-120-14-78-7-82-25-48-13-54-36-14-17-23-44 16-23 11-50 52-28 41-45 75H45L29 37 51 52 21 9 44 16 17-23 32-14 12-57 22-50 7-84 13-77Z"/>'+
    '</defs><rect width="100%" height="100%" fill="url(#night)"/><g fill="#e1faff">'+sky+'</g>'+
    '<path fill="#25dbbf" opacity=".06" d="M0 271Q290 216 626 95T1240 0H890Q342 208 0 149Z"/>'+
    '<path fill="#38dddc" opacity=".06" d="M0 244Q700 0 1045 170T1500 33V0Q1350 150 870 85T0 175Z"/>'+
    hills+'<rect width="100%" height="100%" fill="url(#mist)"/>'+forest+'</svg>';
}
