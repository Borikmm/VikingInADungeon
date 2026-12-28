// Run from project root with @resvg/resvg-js in Logs/SagaGraphics, like symbols.cjs.
// Paths are authored in 128×128 units. Keep silhouettes readable at 32 px.
const fs = require("node:fs");
const path = require("node:path");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));

const ink = "#241316", white = "#fff9d5", amber = "#ffb52b", navy = "#0b2144";
const gold = "url(#gold)", steel = "url(#steel)", wood = "url(#wood)";
const ice = "url(#ice)", ruby = "url(#ruby)", jade = "url(#jade)", violet = "url(#violet)";
const gradient = (id, top, mid, low, edge) =>
  `<linearGradient id="${id}" x2=".23" y2="1"><stop stop-color="#${top}"/>
    <stop offset=".38" stop-color="#${mid}"/><stop offset=".84" stop-color="#${low}"/>
    <stop offset="1" stop-color="#${edge}"/></linearGradient>`;
const defs = [
  gradient("gold","fffad0","ffcc46","df7416","ffe675"),
  gradient("steel","ffffef","deffff","76a9c8","fff1b1"),
  gradient("wood","ffcc67","de741f","8f3512","cf5b22"),
  gradient("ice","bffbff","41dfff","186bd6","003d98"),
  gradient("ruby","ffaf67","ff4435","bd092a","820d37"),
  gradient("jade","faffb1","6af195","04906f","0e5257"),
  gradient("violet","ffd8ff","c38bff","7831c2","430a5e")
].join("");

function p(d, fill, width = 5, stroke = ink) {
  return `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${width}"/>`;
}
function c(x,y,r,fill,width=5,stroke=ink) {
  return `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" stroke-width="${width}"/>`;
}
const line = (d, color, width) => p(d, "none", width, color);
const mark = (d, color=white) => p(d, color, 0);
const at = (art,x,y,s=1,rot=0) =>
  `<g transform="translate(${x} ${y}) rotate(${rot}) scale(${s}) translate(-64 -64)">${art}</g>`;
const reverse = art => `<g transform="translate(128 0) scale(-1 1)">${art}</g>`;
const spark = p("M64 4 75 48 106 24 87 54 124 64 85 75 106 106 76 84 64 124 51 81 21 106 40 76 4 64 43 51 21 23 52 43Z",gold,3)
  +mark("M64 24 71 56 106 64 72 72 64 101 56 72 23 64 55 55Z");
const gleam = mark("M64 5 77 50 116 64 77 76 64 123 51 76 10 64 51 50Z");
const skull = p("M37 88Q14 88 14 56C14 -5 114 -5 114 56Q114 86 91 88L88 113H40Z", "url(#gold)",7)
  +p("M37 84Q14 80 14 51C14 -4 114 -4 114 51Q114 84 91 84L87 107H41Z","#fff1c8",6)
  +mark("M28 31Q58 2 98 31L72 24 54 25Z")
  +mark("M27 46 57 56Q59 76 40 74Q23 74 27 46M101 46 71 56Q69 76 88 74Q105 74 101 46M64 70 73 87H55Z",ink)
  +line("M55 95V109M73 95V109",ink,6);
const shield = (color=ice) =>
  p("M64 6Q89 22 117 22Q117 93 64 121Q11 93 11 22Q39 22 64 6Z",gold,6)
  +p("M64 22Q84 34 102 34Q99 83 64 103Q29 83 26 34Q44 34 64 22Z",color,4)
  +mark("M64 26 64 96Q33 73 31 38Z","#ffffff42");
const heart = (color=ruby) =>
  p("M64 116Q5 73 7 43C9 9 47 6 64 29 82 5 119 10 121 43Q123 72 64 116Z",color,7)
  +mark("M18 44Q23 17 50 28L33 33 24 48Z")
  +mark("M64 104 77 80 112 47Q108 69 64 104","#40072755");
const rubyRune = p("M39 10H89L118 39V89L89 118H39L10 89V39Z",gold,6)
  +p("M45 24H83L104 45V83L83 104H45L24 83V45Z",ruby,4)
  +p("M31 84 44 71 37 64 43 57 51 65 73 39 94 33 87 56 63 77 70 84 63 91 55 83 42 96Z",white,5);
const axe = p("M27 119Q15 122 13 108L86 12Q97 9 101 21Z",wood,6)
  +line("M30 89 39 97M38 79 47 87",ink,5)
  +p("M54 6Q82 34 119 41Q121 70 89 86Q75 52 29 56Q28 28 54 6Z",steel,6)
  +p("M42 27Q49 15 55 12Q77 34 113 44L107 57Q65 50 42 27Z",gold,3)
  +p("M66 26 79 38 67 51 54 38Z",ice,4)+mark("M87 79 79 68 111 52Z");
const blade = p("M10 104 48 64 62 78 23 118Z",wood,6)
  +p("M38 67 88 17 120 8 111 40 61 90Z",steel,6)
  +mark("M43 66 88 21 113 14 52 76Z")
  +p("M21 54 33 42 86 95 74 107Z M8 101 29 122 35 115 14 94Z",gold);
const boot = (color=wood) =>
  p("M30 12 87 25 77 67Q80 74 98 78Q118 82 118 106H13Z",color,7)
  +p("M27 8 91 22 86 43 21 29Z M11 96H118V112H57L48 106 43 112H11Z",gold,6)
  +line("M31 18 75 29M100 87 89 85",white,4)
  +line("M69 49 81 52M65 61 78 64M63 73 77 75",ink,5);
const wing = p("M109 103Q70 116 50 81Q29 78 28 57Q8 47 5 12Q19 29 82 27Q113 28 109 103Z",steel,6)
  +mark("M11 23Q26 34 83 31L97 42Q60 53 20 40")+line("M28 57 69 58M49 81 76 82",navy,5);
const timer = p("M27 20H101Q101 48 75 64Q103 81 101 109H27Q25 79 53 64Q25 47 27 20Z",steel,7)
  +mark("M39 34H89L64 57Z M35 102 64 76 92 102Z M61 61H67V76H61Z","#d86514")
  +p("M18 6H110V24H18Z M18 104H110V122H18Z",gold,6);
const crate = p("M12 13H116V115H12Z",wood,7)
  +line("M28 48H103M24 79H103","#7d380d",5)
  +p("M14 99 99 14H115V31L31 115H14Z M14 14H32L115 97V115H97L14 32Z",gold)
  +[22,106].map(x=>[22,106].map(y=>c(x,y,5,steel,3)).join("")).join("");
const helm = p("M40 65Q5 63 6 10Q18 33 41 32Z M88 65Q123 63 122 10Q110 33 87 32Z",steel,6)
  +p("M17 74Q16 20 64 20T111 74V99L84 115V85H44V115L17 99Z",ice,7)
  +p("M55 17H73V64H112V86H73V119H55V86H16V64H55Z",gold)
  +c(33,75,5,white,2)+c(95,75,5,white,2)+p("M64 49 79 68 64 87 49 68Z",ruby,4);
const arc = p("M12 96C-1 4 93 -10 107 57L123 47 106 104 64 66 86 65Q62 7 12 96Z",gold,5)
  +mark("M22 50Q60 0 96 52Q54 16 22 50");
const fire = p("M55 121Q-2 108 19 43L38 59Q34 27 68 5Q59 26 86 48L102 30Q132 108 78 121Z",ruby,6)
  +mark("M59 112Q29 94 48 63L62 82Q83 63 63 32Q104 68 78 112Z","#ffdb42");
const motion = mark("M5 42 63 34 51 47ZM15 66 67 56 56 70ZM6 91 56 80 46 94Z","#ffe789");
// The four emblems from the GD-04 mockup use a 100 × 100 view box.
const heartShape='M50 32C24 -2 -9 36 16 61L50 90 84 61C109 36 76 -2 50 32Z';
const shieldShape='M50 10 87 23Q87 72 50 92 13 72 13 23Z';
const additions = {
  Giant:'<path fill="url(#ruby)" d="'+heartShape+'"/><path d="M15 44q1-18 17-17" stroke="white" fill="none" stroke-linecap="round"/><path fill="url(#gold)" d="m18 72 32-19 32 19v13L50 68 18 85Z"/><path fill="#fff5c3" d="M69 4h13v11h12v13H82v12H69V28H57V15h12Z"/>',
  Hunger:'<path fill="url(#ruby)" d="M74 14Q96 33 82 59L72 74 40 87Q54 69 40 49L22 27Q46 40 48 7L61 29Z"/><path fill="#ad4e2f" d="m9 83 51-65 11 8-50 67Z"/><path fill="url(#gold)" d="m40 14 37 31 16-1q-5 25-32 31l-4-17-31-27Z"/><path fill="url(#steel)" d="M89 47Q80 66 59 69l-6-21 7-14Z"/><path fill="#ffef98" d="m85 4 4 12 9 4-9 4-4 12-4-12-10-4 10-4Z" stroke="none"/>',
  Lure:'<path fill="url(#gold)" d="'+shieldShape+'"/><path fill="url(#ice)" d="M50 23 76 31Q73 62 50 78 27 62 24 31Z"/><path fill="#ffe59a" d="m7 17 13 1L35 33 24 44 8 30Z"/><path fill="#fff" d="M17 25 43 47l2-10 15 29-31-10 9-4-26-21Z"/><path fill="white" stroke="none" d="m64 27 3 16 13-6-9 12 15 6-17 1 4 17-12-16-4-11Z"/>',
  Call:'<path d="M47 48Q26 25 3 27q1 23 24 34L8 59q5 14 29 16M55 48q20-23 42-21Q95 50 73 61l19-2Q86 73 63 75" fill="url(#steel)"/><path fill="url(#gold)" d="m50 16 25 12q-1 35-25 51Q26 63 25 28Z"/><path fill="url(#ice)" d="M50 28 65 34Q64 53 50 66 36 53 35 34Z"/><path fill="#ffcb46" d="M8 66Q32 95 69 76l-7-9 30-2-12 29-5-10Q28 104 8 66Z"/>'
};
const pictures = {
  // Common talents
  Pierce: at(shield(ruby),54,73,.83,-18) + at(spark,84,44,.68)
    + p("M9 100 78 40 89 52 24 119Z",wood)
    + p("M44 61 119 9 83 79 67 65 61 85Z",steel)
    + mark("M51 62 111 18 68 65Z") + line("M26 87 39 101M35 80 49 93",gold,6),
  Breath: at(heart(),47,54,.77,-13) + at(shield(),78,76,.8,9)
    + p("M75 57H88V71H102V83H88V97H75V83H61V71H75Z",white,3,navy)
    + at(gleam,97,21,.29),
  Gather: p("M13 17H45V71C45 97 83 97 83 71V64H115V71C115 135 13 135 13 71V17Z",ruby,6)
    + p("M13 14H45V38H13Z M83 61H115V83H83Z",steel)
    + at(rubyRune,84,31,.5,22) + at(gleam,55,60,.23),
  Finish: at(fire,65,67,.98) + at(skull,64,80,.8)
    + at(blade,64,55,.64,135),
  Cover: at(shield(),64,63,1)
    + p("M65 7 50 41 70 54 51 96 88 50 69 36 77 13",navy,4)
    + p("M7 64 63 84 121 64 113 88 63 111 15 89Z",steel)
    + p("M64 71 78 93 64 117 50 93Z",ice,4),
  Retreat: at(rubyRune,37,78,.6,-15) + at(boot(jade),83,58,.7,22)
    + at(gleam,22,28,.31) + mark("M51 115 88 92 86 104 119 88 94 116Z"),
  Intercept: at(skull,38,59,.67,16) + at(spark,64,61,.75)
    + at(blade,90,60,.57,-141)
    + mark("M6 30 24 33 10 17ZM24 27 25 11 38 29Z","#ffc453"),
  Split: at(skull,38,82,.68,-12) + at(skull,88,44,.66,10)
    + p("M8 120 61 53 59 69 122 9 74 85 74 70Z",gold,4)
    + mark("M8 26 31 52 5 42ZM102 83 121 98 107 104Z","#ff8c31"),
  Stock: at(crate,64,78,.73) + p("M9 55 22 36 111 48 117 69Z",wood)
    + at(heart(ice),68,40,.66) + at(gleam,18,29,.31) + at(gleam,109,24,.24),
  Charge: at(heart(ice),64,66,.95) + p("M70 7H106L77 49H108L39 122 51 77H23Z",gold,6)
    + mark("M75 13H95L63 57H88L64 73 69 63H48Z"),
  Roll: at(skull,61,85,.66) + at(arc,65,60,.98,-10)
    + mark("M11 98 24 86 19 109Z M33 92 33 111 24 115Z","#a7ff91"),
  Wall: p("M87 13H116L121 113H80Z",steel,6)
    + line("M88 45H116M84 78H119M103 46V76",navy,5)
    + at(spark,80,61,.76) + at(skull,42,72,.7,-21)
    + mark("M6 16 36 28 12 33ZM9 110 40 115 11 121Z"),
  Chase: at(skull,88,43,.61,14) + at(motion,55,59,.87)
    + at(boot(ruby),55,78,.66,-15) + at(wing,31,59,.44,-5),
  Disarm: c(62,64,49,gold,6) + c(62,64,35,ruby) + c(62,64,17,white)
    + line("M62 6V31M5 64H30M95 64H120M62 97V120",ink,9)
    + line("M62 6V31M5 64H30M95 64H120M62 97V120",white,4)
    + p("M11 102 101 10 118 25 24 119Z",ruby,5),
  // Guardian
  Thorns: Array.from({length:8},(_,i)=>at(p("M48 32 64 5 80 32Z",steel,4),64,64,1,i*45)).join("")
    + c(64,64,41,gold) + c(64,64,30,ice,4)
    + p("M43 75 64 25 85 75 64 88Z",steel) + mark("M48 74 64 38V82Z"),
  Dent: at(shield(),52,78,.77,-23) + at(spark,51,58,.75)
    + p("M65 29 116 99 97 115 47 43Z",wood)
    + p("M17 40 76 6 94 34 33 71Z",steel,6)
    + p("M58 16 77 45 55 60 36 29Z",gold)
    + line("M36 82 59 97 54 79 77 87",white,5),
  Skin: p("M37 13Q62 38 91 13L108 53 98 109 64 121 30 109 20 53Z",steel,6)
    + p("M40 11 19 17 5 46 13 62 44 46Z M88 11 109 17 123 46 115 62 84 46Z",ice)
    + line("M10 42 41 27M118 42 87 27",gold,9)
    + p("M28 89 64 102 100 89 97 108 64 119 31 108Z",gold)
    + at(heart(ice),64,67,.5),
  Chime: at(heart(ice),64,79,.84)
    + c(63,38,13,gold)
    + p("M21 83Q33 73 33 56C33 20 95 20 95 56Q95 74 108 83Z",gold,6)
    + c(64,85,12,gold,4) + p("M21 75H107V87H21Z",steel,4)
    + mark("M46 40 59 36 50 67 40 69Z") + line("M9 56Q4 31 27 16M119 56Q124 31 101 16",white,6),
  // Berserker
  Crowd: at(skull,33,49,.55,18) + at(skull,95,49,.55,-18)
    + at(helm,64,79,.75) + at(gleam,64,17,.25),
  Grit: p("M13 63Q32 82 61 62Q93 35 68 7C135 24 132 99 60 113Q84 99 86 81Q34 118 13 63Z",ruby,6)
    + mark("M100 37Q128 64 86 96Q104 73 100 37Z","#ffdb48")
    + at(axe,54,66,.9,-12) + p("M24 10C21 20 2 34 14 44C28 55 45 41 24 10Z",ruby,4),
  Press: at(skull,37,86,.63,-16) + at(skull,93,82,.57,12)
    + at(spark,90,64,.55) + at(axe,57,46,.76,7)
    + mark("M5 12 38 22 28 31Z M8 40 28 45 14 51Z","#ffdb66"),
  Overflow: p("M21 24H107Q107 76 75 87V102L96 108V119H32V108L53 102V87Q21 76 21 24Z",gold,6)
    + p("M24 43Q31 26 45 49Q62 61 67 43Q80 32 92 42L89 62 63 83 36 65Z",ruby,3)
    + at(heart(),47,36,.54,-15) + at(heart(ice),91,32,.55,13)
    + at(gleam,108,81,.27) + at(gleam,21,84,.36),
  // Thrower
  Pin: at(boot(ruby),63,68,.85)
    + p("M9 106H121V118H9Z",wood)
    + p("M33 16 56 10 74 114 54 93Z",steel)
    + p("M20 16 72 5 76 23 24 35Z",gold)
    + mark("M92 28 112 15 104 36ZM93 49 119 41 115 56Z","#ffe58c"),
  Rest: at(timer,51,60,.79,-10)
    + p("M99 9Q64 57 119 61C61 103 41 14 99 9Z",gold)
    + at(heart(ice),84,87,.67,8) + at(gleam,106,36,.24),
  Chips: at(spark,66,68,.95) + at(crate,59,78,.68,-10)
    + p("M40 40 60 64 57 77 90 67 69 82 79 109 51 86 29 98 46 75Z",ink,2)
    + p("M15 7 41 16 54 47Z M66 32 82 6 94 11Z M89 43 119 19 111 46Z M96 87 120 82 112 103Z",wood,4),
  Bounce: at(skull,58,98,.42)
    + p("M6 37 59 75 87 38 67 32 118 8 116 65 102 51 61 101Z",gold,5)
    + at(axe,39,36,.56,19),
  // Active abilities and mutually exclusive throws
  Push: p("M8 49 30 28H65L79 37V80L61 98H27L8 83Z",wood,6)
    + p("M10 77 34 59 66 66 59 79 36 79 30 95H10Z",gold)
    + p("M28 35 43 25H64L77 39V65L60 69H36L23 58Z",steel)
    + line("M43 27V56M59 28V57",ink,5)
    + p("M77 18 117 63 77 110 79 80 94 63 79 46Z",gold,5),
  Barrel: at(motion,61,63,1)
    + at(p("M26 17H102Q122 65 102 111H26Q6 65 26 17Z",wood,7)
      + line("M50 21Q40 65 50 106M78 21Q88 65 78 106","#673319",5)
      + p("M21 29H107L111 46H17Z M17 82H111L107 99H21Z",steel)
      + c(78,37,4,ink,0) + c(78,91,4,ink,0),74,63,.92,22),
  ReturnHit: at(reverse(arc),65,49,.93,-25)
    + at(reverse(axe),75,82,.72,-6)
    + mark("M27 91 47 103 22 101Z M90 78 119 65 117 77Z","#ffe67d"),
  Hook: p("M83 8 111 9 95 83C83 135 9 131 11 79L10 55 51 79 32 84Q59 108 74 76Z",gold,6)
    + c(93,22,16,steel) + c(93,22,6,ink,0)
    + at(rubyRune,43,54,.57,-14) + at(gleam,18,19,.28),
  // Original attack/support pairs. Each retains its silhouette across ranks.
  fury: fire
    + p("M30 61 59 72 53 84 36 80Z M98 61 69 72 75 84 92 80Z",white,5)
    + p("M44 105 52 92H76L84 105 63 100Z",white,5),
  guard: helm + mark("M10 19 22 32 29 46Z M89 34 77 27 78 42Z")
    + at(gleam,94,24,.3),
  riposte: at(blade,78,54,.81,-7)
    + at(shield(),43,79,.64,-18)
    + p("M62 87Q114 76 94 56L80 75 80 27 123 46 109 51Q130 104 61 108Z",ruby,5),
  bastion: p("M15 13H38V30H52V13H76V30H90V13H113V48L100 61 108 113H20L28 61 15 48Z",steel,6)
    + p("M24 53H104L99 68H29Z",gold)
    + line("M41 37V51M86 37V51M23 91H106",navy,4)
    + at(shield(),64,81,.64) + p("M64 61 74 78 64 95 54 78Z",white,3),
  swing: p("M19 97Q-9 45 39 17L32 7Q97 4 116 68Q82 18 42 42Q16 61 19 97Z",jade,4)
    + p("M118 72Q120 115 50 119L35 105Q76 110 118 72Z",gold,4)
    + at(axe,64,70,.83,15),
  agility: at(axe,47,42,.67,-2) + at(axe,85,47,.66,-2)
    + p("M12 74H48L68 95 48 117H12L33 95Z M60 74H96L116 95 96 117H60L81 95Z",jade,5)
    + mark("M23 80H44L55 90 37 87Z M71 80H93L104 90 85 87Z"),
  ambush: p("M7 57Q17 11 64 7Q111 11 121 57L115 96 90 113 64 122 38 113 13 96Z",jade,6)
    + p("M12 65 64 29 116 65 96 94 64 103 32 94Z",navy,4)
    + p("M19 65Q64 20 109 65Q64 112 19 65Z",white,4)
    + c(64,65,20,gold) + c(64,65,9,ink,0) + at(gleam,77,51,.27),
  quiver: at([35,64,93].map((x,i)=>at(line("M64 23V96",ink,10)
      +line("M64 23V96",amber,5)
      +p("M51 10 64 15 77 10V35L64 44 51 35Z",steel,4),x,52,.85,18*(i-1))).join("")
    + p("M29 52H99L85 121H43Z",violet,6)
    + p("M25 44H103V61H25Z M38 102H90V118H38Z M64 63 80 82 64 100 48 82Z",gold,5),57,65,.92,18),
  movingShot: at(wing,35,58,.53)
    + p("M52 9Q126 62 52 119L69 78V50Z",gold,6)
    + line("M54 13 36 64 54 115",white,4)
    + p("M11 54 39 54 46 58H95L92 46 122 64 92 82 95 70H46L39 75H11L20 64Z",steel,4),
  haste: [0,1].map(i=>at(p("M41 12Q87 0 86 41L78 76H40Q16 36 41 12Z M40 87H78V107Q61 124 40 107Z",i?gold:jade,6)
      +line("M35 33H81M37 51H78",ink,5), i?87:39, i?47:80,.75,i?22:-10)).join("")
    + at(gleam,40,20,.31)+at(gleam,89,103,.29),
  speed: at(wing,35,50,.61,8) + at(reverse(wing),93,50,.61,-8)
    + at(timer,64,68,.85),
  // Floor-only abilities
  ward: line("M19 10 64 68 109 10",ink,14) + line("M19 10 64 68 109 10",gold,8)
    + p("M64 22 109 59 83 111 64 121 45 111 19 59Z",gold,6)
    + p("M64 38 93 62 77 101 64 107 51 101 35 62Z",ice)
    + mark("M64 45 44 62 55 83Z") + at(gleam,91,52,.28),
  dash: at(motion,60,70,.95) + at(boot(jade),80,63,.76,22)
    + at(wing,44,46,.58,-13),
  strike: at(spark,67,56,.94) + at(blade,63,64,.91,-11)
    + p("M7 59Q27 11 68 10L48 31Q25 32 7 59Z M62 118Q105 103 118 58Q122 117 62 118Z",ruby,4)
};
for (const [id, art] of Object.entries(additions)) {
  pictures[id] = `<g transform="scale(1.28)" stroke="#29100e" stroke-width="4.3">${art}</g>`;
}

const cols = 8, rows = 6, size = 192;
const grid = Object.values(pictures).map((art,i) =>
  `<g transform="translate(${i%cols * 128} ${Math.floor(i/cols) * 128})">${at(art,64,64,.91)}</g>`
).join("");
const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${cols*size}" height="${rows*size}"
  viewBox="0 0 ${cols*128} ${rows*128}" stroke-linejoin="round" stroke-linecap="round">
  <defs>${defs}</defs>${grid}</svg>`;
const atlas = new Resvg(svg).render();
const pixels = atlas.pixels;
const seen = new Set();
for (const [i,name] of Object.keys(pictures).entries()) {
  const start = Math.floor(i/cols)*size*atlas.width + i%cols*size;
  const mask = Buffer.alloc(size*size);
  for (let y=0; y<size; y++) {
    for (let x=0; x<size; x++) {
      const alpha = pixels[4*(start+y*atlas.width+x)+3];
      if (alpha && Math.min(x,y,size-1-x,size-1-y) < 4) {
        throw new Error(name+" needs a wider transparent margin");
      }
      if (alpha > 127) mask[y*size+x] = 1;
    }
  }
  const silhouette = mask.toString("base64");
  if (!mask.includes(1) || seen.has(silhouette)) throw new Error("Missing or repeated silhouette: "+name);
  seen.add(silhouette);
}
fs.writeFileSync("Assets/Resources/Saga/Talents.png",atlas.asPng());
console.log("Unique silhouettes:",seen.size);
