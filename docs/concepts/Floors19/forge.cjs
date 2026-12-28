// Four grades below the unaltered gold-and-purple Starfall. All grips align with
// the same hand, including the off-centre heads of the two cheaper axes.
const fs = require('node:fs');
const path = require('node:path');
const { Resvg } = require(path.resolve('Logs/SagaGraphics/node_modules/@resvg/resvg-js'));
const ink='#1c1020';
const p = (d,fill='none',weight=2.8,line=ink) => '<path d="'+d+'" stroke="'+line+'" stroke-width="'+weight+'" fill="'+fill+'"/>';
const detail = (d,c,w=1.6) => p(d,'none',w,c);
const g = (transform,svg) => '<g transform="'+transform+'">'+svg+'</g>';
const twin = svg => svg+g('translate(96 0) scale(-1 1)',svg);
const glint = (x,y,s) => g('translate('+x+' '+y+') scale('+s+')',p('M0-5L1-1 5 0 1 1 0 5-1 1-5 0-1-1Z','#fff',0));
const grad = (id,a,b,c) => '<linearGradient id="'+id+'" x1=".2" y1="0" x2=".82" y2="1"><stop stop-color="'+a+'"/><stop offset=".55" stop-color="'+b+'"/><stop offset="1" stop-color="'+c+'"/></linearGradient>';
const defs=grad('steel','#dfebf7','#5b83a6','#253551')+grad('edge','#ffffff','#b0eaff','#6793b9')
  +grad('wood','#e79042','#913e20','#521f19')+grad('brass','#ffeda3','#e59a27','#9b4e23')
  +grad('ice','#faffff','#62e0ff','#1a65d1')+grad('deep','#2973bd','#11357c','#120f30')
  +grad('lava','#ffef7a','#ff5a0e','#aa0518')+grad('rock','#572e38','#331928','#180e21')
  +grad('ruby','#ffd953','#f8280b','#8b0714');
const [steel,edge,wood,brass,ice,deep,lava,rock,ruby]=['steel','edge','wood','brass','ice','deep','lava','rock','ruby'].map(k=>'url(#'+k+')');
function write(name,w,h,vw,vh,content) {
    const svg='<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+vw+' '+vh+'" stroke-linecap="round" stroke-linejoin="round"><defs>'+defs+'</defs>'+content+'</svg>';
    fs.writeFileSync('Assets/Resources/Saga/'+name+'.png',new Resvg(svg).render().asPng());
}

function haft(tier){
    const grip=[wood,wood,deep,rock][tier];
    const trim=[steel,brass,ice,brass][tier];
    let bottom=tier<2?p('M41 109H55V118L52 122H44L41 118Z',trim,2.1)+detail('M43 112H51','#fff9da')
      :p('M48 124L38 113 40 104 48 101 56 104 58 113Z',trim,2.1)
       +p('M48 119L42 112 48 106 54 112Z',tier===3?ruby:deep,1.4)+detail('M45 112L48 109','#fff9da');
    let bindings='';
    for(let i=0;i<5;i++){
        bindings+=g('translate(0 '+(71+i*7)+')',p('M42 0L54-5 55 2 41 7Z',grip,1.4)+
            detail('M44 1L52-2',tier===2?'#8fe7ff':tier===3?'#fe6333':'#dc8b55',1.2));
    }
    return p('M43 9L53 9 54 116 42 116Z',grip)+detail('M46 15V75','#ffd08e',1.2)+bindings+
      p('M40 60H56V67H40ZM40 102H56V108H40Z',trim,2.2)+detail('M42 62H52M42 104H51','#fff8ce',1.1)+bottom;
}

const pick = haft(0)
    + p('M39 17H56Q70 19 77 9Q91 32 74 53L65 57Q68 35 50 38H38L33 41H26V16L32 14Z',steel,3.2)
    + p('M77 10Q91 32 74 53L65 57Q75 37 70 17Z',edge,1.9)
    + p('M39 13L42 9H54L57 13V42H39Z',steel,2.3)
    + p('M43 16L53 16V35H43Z','#273c5b',1.1)
    + p('M48 21L52 26 48 31 44 26Z',edge,1.2)
    + detail('M29 19V31M42 13H52M77 19L79 25','#f4f9ff',2)
    + detail('M61 21L66 20M60 26L64 25','#243654');

const thunder = haft(1)
    + p('M9 34L22 14 42 20H56L78 7 76 17 85 12Q94 40 67 62L59 64Q74 37 51 41L37 39 22 33Z',steel,3.6)
    + p('M9 34L23 14 27 17 23 30Z',edge,1.6)
    + p('M85 12Q94 40 67 62L59 64Q74 51 79 21Z',edge,1.8)
    + p('M57 25L72 15 69 26 79 24 65 43 68 31 58 34Z',brass,1.7)
    + p('M22 18L36 24V32L22 28Z',brass,1.7)
    + p('M36 17L48 6 59 17 60 41 48 53 35 41Z',brass)
    + p('M39 21L48 13 56 21V38L48 46 39 38Z','#303345',1.7)
    + p('M50 17L41 31 47 30 44 41 55 25 49 26Z','#ffd447',1.1)
    + detail('M75 48L78 45M84 23V32M39 17L45 12','#fff6c1',1.6)
    + glint(39,18,.75);

const fang = haft(2)
    + p('M4 20L19 9 15 22 25 16 24 27 41 19 54 22 68 16 70 7 77 16 84 7 91 28 88 46 74 65 72 43 60 38 46 46 27 38 11 47 16 34Z',deep,3.1)
    + p('M84 8L91 28 88 46 74 65 77 41 81 31 76 24Z',ice,2)
    + p('M19 9L15 22 20 24 26 34 11 47 16 34 4 20Z',ice,2)
    + p('M57 25L70 8 69 21 78 19 72 29 78 35 63 32Z',ice,2)
    + p('M20 24L28 17 33 23 43 21 34 35Z',ice,1.8)
    + p('M48 4L55 16 68 12 61 36 53 47 48 58 42 47 31 37 27 12 41 17Z',edge,2.5)
    + p('M31 19L46 25 48 34 40 34ZM65 19L50 25 48 34 56 34Z',deep,1.4)
    + p('M48 15L56 30 48 47 40 30Z',ice,1.8)
    + detail('M45 28L48 21 49 31M81 40L80 49 86 37M11 20L15 16M38 40L42 44','#f9ffff',1.8)
    + glint(54,27,1.12)+glint(82,17,.85)+glint(17,35,.6);

const inferno = haft(3)
    + twin(p('M46 19L34 16 26 7 22 24 11 10Q-4 40 18 62L17 43 27 56 28 44 41 39Z',rock,3.1)
      +p('M11 10Q-4 40 18 62L17 43 12 32 17 22Z',lava,1.7)
      +p('M26 9L21 23 27 31 15 27 26 48 26 37 38 34Z',ruby,1.7)
      +detail('M9 23L8 30 12 43M24 25L31 32 23 31','#ffcf4c',1.7)
      +p('M22 38L34 40 44 36 41 47 31 52 33 46Z',brass,1.4))
    + p('M48 6L54 19Q64 16 69 6Q70 21 60 28L64 39 56 39 59 48 48 60 37 48 40 39 32 39 36 28Q26 21 27 6Q31 15 42 19Z',rock,2.6)
    + twin(p('M28 8L43 22 39 25Z',brass,1.4)
        +p('M34 28L45 31 46 38 39 34Z','#ffcb32',1.2)
        +p('M39 40L45 45 42 50Z','#ffeba4',1.2))
    + p('M48 15L54 23 48 33 42 23Z',ruby,1.65)
    + p('M48 38L56 44 48 56 40 44Z',lava,1.8)
    + detail('M45 44L48 42M45 23L48 19','#ffffa0',1.6)
    + glint(48,46,.93)+glint(17,33,.73)+glint(78,20,.61);
write('ForgeAxes',384,512,192,256,[pick,thunder,fang,inferno].map((s,i)=>
  g('translate('+i%2*96+' '+Math.floor(i/2)*128+')',s)).join(''));

function bow(tier){
    const limb=tier===0?p('M18 5L25 7 24 15Q43 30 44 52L35 53Q35 36 17 21Z',steel)
      +p('M18 5L25 7 24 15 28 19 21 23 17 20Z',edge,1.8)
      +detail('M26 25Q36 36 37 44','#99dfff',1.6)
      :p('M14 4L26 12 24 19 34 26 48 16 45 30 55 25 48 42 42 51 34 51Q32 37 16 24Z',steel,2.6)
      +p('M23 18L25 11 16 5 15 19 21 25Z',brass,1.9)
      +p('M44 23L31 34 38 34 36 47 49 32 42 33Z','#ffcc3b',1.5)
      +detail('M39 31L43 27M23 26L29 32','#fff0b0',1.7);
    const half=limb+p('M32 47H46V54H32Z',tier===0?edge:brass,2.2)
      +detail('M34 49H41','#ffedb9',1.3);
    const string=tier===0?'M18 8L7 64 18 120':'M15 7L5 64 15 121';
    return detail(string,ink,3.6)+detail(string,'#fff2be',1.2)+half+
        g('translate(0 128)scale(1 -1)',half)+p('M34 54H44V74H34Z',wood,2.3)
        +detail('M36 57L42 60M36 62L42 65M36 67L42 70',tier===0?'#ffaa68':'#ffc540',1.6);
}
write('Bows',512,512,128,128,bow(0)+g('translate(64 0)',bow(1)));
