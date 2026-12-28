// Run from the project root using the same local @resvg/resvg-js as symbols.cjs.
// The game reads four 488 × 660 rectangles in row order. No baked-in lettering.
const fs = require("node:fs");
const path = require("node:path");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));
const palettes = [
    ["21d683", "068555", "074a32", "031f18"], // Agility and range
    ["ff5933", "c32b16", "7c160f", "2b0b0b"], // Damage
    ["35afff", "135abc", "102f70", "071938"], // Defense
    ["da75f6", "9338ad", "541761", "250b34"]  // Vitality
];

const metal = `
  <linearGradient id="rim" x2=".95" y2=".6">
    <stop stop-color="#aa5518"/><stop offset=".16" stop-color="#ffebaa"/>
    <stop offset=".29" stop-color="#e89720"/><stop offset=".47" stop-color="#fff5c3"/>
    <stop offset=".69" stop-color="#c97719"/><stop offset=".8" stop-color="#f8a225"/>
    <stop offset="1" stop-color="#ffe4a0"/>
  </linearGradient>
  <linearGradient id="bar" x2="0" y2="1">
    <stop stop-color="#94491b"/><stop offset=".18" stop-color="#fff5b4"/>
    <stop offset=".46" stop-color="#ffbf35"/><stop offset=".8" stop-color="#a44d10"/>
    <stop offset="1" stop-color="#ffb745"/>
  </linearGradient>
  <linearGradient id="button" x2="0" y2="1">
    <stop stop-color="#fff6af"/><stop offset=".12" stop-color="#ffe791"/>
    <stop offset=".88" stop-color="#f8ad39"/><stop offset="1" stop-color="#ba6215"/>
  </linearGradient>
  <linearGradient id="folds" x2="1" y2=".02">
    <stop stop-color="#110b0a" stop-opacity=".32"/><stop offset=".13" stop-color="#fff7c8" stop-opacity=".09"/>
    <stop offset=".24" stop-color="#120901" stop-opacity=".14"/><stop offset=".32" stop-color="#fff8d3" stop-opacity=".04"/>
    <stop offset=".55" stop-color="#3b160f" stop-opacity="0"/><stop offset=".72" stop-color="#120901" stop-opacity=".16"/>
    <stop offset=".9" stop-color="#fff5a8" stop-opacity=".06"/><stop offset="1" stop-color="#110b0a" stop-opacity=".36"/>
  </linearGradient>
  <radialGradient id="boss" cx=".28" cy=".2" r=".9">
    <stop stop-color="#fffabe"/><stop offset=".39" stop-color="#ffc252"/>
    <stop offset=".88" stop-color="#ad4e0a"/><stop offset="1" stop-color="#5a220b"/>
  </radialGradient>
  <path id="stud" d="M0-12 11 0 0 12-11 0Z" fill="url(#boss)" stroke="#401b0c" stroke-width="2"/>
  <g id="pin">
    <circle cy="2" r="9" fill="#210d0a"/>
    <circle r="8" fill="url(#boss)" stroke="#451d08" stroke-width="2"/>
  </g>`;

const rays = Array.from({length: 24}, (_,i) =>
    `<path d="M244 147 223 16 237 15Z" transform="rotate(${i * 15} 244 147)"/>`).join("");

function plate([bright, mid, deep, ink], i) {
    return `
    <g transform="translate(${i % 2 * 488} ${i < 2 ? 0 : 660})">
      <radialGradient id="paint${i}" cx=".5" cy=".225" r=".65">
        <stop stop-color="#${bright}"/><stop offset=".47" stop-color="#${mid}"/>
        <stop offset="1" stop-color="#${deep}"/>
      </radialGradient>
      <linearGradient id="text${i}" x2="0" y2="1">
        <stop stop-color="#${deep}"/><stop offset=".42" stop-color="#${ink}"/>
        <stop offset=".8" stop-color="#${ink}"/><stop offset="1" stop-color="#${deep}"/>
      </linearGradient>
      <path d="M12 16H476V651L244 632 12 651Z" fill="url(#paint${i})" stroke="#1b0e05" stroke-width="14"/>
      <path d="M12 16H476V651L244 632 12 651Z" fill="none" stroke="url(#rim)" stroke-width="8"/>
      <path d="M16 273H472V646L244 627 16 646Z" fill="url(#text${i})"/>
      <g fill="#fff3b2" opacity=".21">${rays}</g>
      <path d="M16 22H472V646L244 627 16 646Z" fill="url(#folds)"/>
      <path d="M24 25V637L244 617 464 637V25" fill="none" stroke="#ffd779" stroke-width="2.5" stroke-dasharray="9 6"/>
      <path d="M27 29H461V71H27Z" fill="#${deep}" opacity=".67"/>
      <use href="#stud" x="55" y="52"/><use href="#stud" x="433" y="52"/>
      <path d="M5 223H483L464 262 483 301H5L24 262Z" fill="#${deep}" stroke="url(#rim)" stroke-width="5"/>
      <path d="M32 229H456L441 262 456 295H32L47 262Z" fill="#${mid}" opacity=".55"/>
      <rect x="4" y="6" width="480" height="22" rx="4" fill="url(#bar)" stroke="#341002" stroke-width="4"/>
      <path d="M9 10H478" stroke="#fff2b0" stroke-width="3"/>
      <use href="#pin" x="20" y="17"/><use href="#pin" x="468" y="17"/>
      <path d="M120 552H368L390 583 368 614H120L98 583Z" fill="url(#button)" stroke="#481802" stroke-width="3"/>
      <path d="M101 583 121 555H367L387 583" fill="none" stroke="#fff6c1" stroke-width="4"/>
      <use href="#stud" x="60" y="583"/><use href="#stud" x="428" y="583"/>
    </g>`;
}

const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="976" height="1320" stroke-linejoin="round">
    <defs>${metal}</defs>
    ${palettes.map(plate).join("")}
</svg>`;
fs.writeFileSync("Assets/Resources/Saga/RewardPlates.png", new Resvg(sheet).render().asPng());

// Five rarities for loot. Paths keep their original, non-ranked banners.
const rarityColors = [
    ["dedfdb", "727982", "444952", "1a1e27"],
    ["51e688", "0e8e4d", "095737", "052d21"],
    ["48c6ff", "145fc8", "133573", "061d43"],
    ["ed8dff", "a438d7", "60148e", "2e0c49"],
    ["ffae52", "ea331a", "971408", "410906"]
];

const tiered = rarityColors.map((colors,i) => {
    const stars = Array.from({length:i+1},(_,x) => `<g transform="translate(${136+(x-i/2)*28},54) scale(.67)">
        <path d="M0 -21 6 -7 21 -6 10 5 13 20 0 12 -13 20 -10 5 -21 -6 -6 -7Z" stroke="#432110" stroke-width="3" fill="url(#button)"/>
        <path d="M0-18 0 1-15-5-4-5Z" fill="#ffffbf"/>
        <path d="M0 1 11 16 0 10 -11 16Z" fill="#bd6713"/>
    </g>`).join("");
    return `
    <g transform="translate(${i % 3 * 488} ${Math.floor(i / 3) * 660})">
      ${plate(colors,i).replace(/<g transform="translate\(\d+ \d+\)">/, '<g>')}
      ${stars}
      <path d="M116 185H372L388 203 372 221H116L100 203Z" fill="#100f1a" stroke="url(#rim)" stroke-width="3"/>
      <path d="M157 191H331L341 203 331 215H157L147 203Z" fill="black" opacity=".14"/>
    </g>`;
}).join("");

// The empty sixth slot holds icons for the field, temporary shields and card animations.
const effects = `<g transform="translate(976 660)">
    <defs>
      <linearGradient id="glass" x2="0" y2="1">
        <stop stop-color="#f8ffff"/><stop offset=".36" stop-color="#8ff6ff"/>
        <stop offset=".74" stop-color="#2ab5ef"/><stop offset="1" stop-color="#12558a"/>
      </linearGradient>
      <radialGradient id="opal">
        <stop stop-color="#183550"/><stop offset=".3" stop-color="#041825"/>
        <stop offset=".4" stop-color="#0f907b"/><stop offset="1" stop-color="#14ebba"/>
      </radialGradient>
      <radialGradient id="shimmer">
        <stop stop-color="#fff"/><stop offset=".54" stop-color="#fff" stop-opacity=".5"/>
        <stop offset="1" stop-color="#fff" stop-opacity="0"/>
      </radialGradient>
      <radialGradient id="aura">
        <stop stop-color="#fff" stop-opacity="0"/><stop offset=".3" stop-color="#fff" stop-opacity=".14"/>
        <stop offset=".63" stop-color="#fff"/><stop offset=".7" stop-color="#fff" stop-opacity=".66"/>
        <stop offset="1" stop-color="#fff" stop-opacity="0"/>
      </radialGradient>
    </defs>
    <g transform="translate(8 8)">
      <path d="M20 120Q120 9 220 120Q120 231 20 120Z" fill="#15222a" stroke="#080f18" stroke-width="26"/>
      <path d="M20 120Q120 9 220 120Q120 231 20 120Z" fill="#ffefc1" stroke="url(#rim)" stroke-width="10"/>
      <circle cx="120" cy="120" r="52" fill="url(#opal)" stroke="#0f2931" stroke-width="10"/>
      <path d="M120 32V9 M66 52L51 32 M174 52L189 32 M120 208V231 M66 188L51 208 M174 188L189 208" stroke="#ffce53" stroke-width="11" stroke-linecap="round"/>
      <circle cx="102" cy="98" r="15" fill="white"/>
    </g>
    <g transform="translate(258 10)">
      <path d="M108 205 20 119C-31 45 63-21 108 40C153-21 247 45 196 119Z" stroke="#091830" stroke-width="13" fill="url(#glass)"/>
      <path d="M108 195 21 107 84 126 108 46 132 126 195 107Z" fill="#1173ba" opacity=".7"/>
      <path d="M108 197 84 126 108 146Z" fill="#bffbff"/>
      <path d="M26 65Q44 21 76 41 M155 38Q171 34 186 52" stroke="white" stroke-width="11" stroke-linecap="round" fill="none"/>
      <path d="M108 50V143L84 125Z" fill="#64d8ff"/>
      <path d="M109 51V142L131 125Z" fill="#106db1"/>
      <path d="M59 102 108 142 154 102 109 173Z" fill="#a2ecff"/>
    </g>
    <g transform="translate(86 328)">
      <circle r="82" fill="url(#shimmer)"/>
      <path d="M0-81 Q5-8 71 0 Q5 8 0 81 Q-5 8 -71 0 Q-5 -8 0-81" fill="white"/>
    </g>
    <path d="M192 279H451L474 306 451 333H192L169 306Z" fill="white"/>
    <g transform="translate(155 362) scale(.99)"><circle cx="145" cy="145" r="145" fill="url(#aura)"/></g>
</g>`;

const loot = `<svg xmlns="http://www.w3.org/2000/svg" width="1464" height="1320" stroke-linejoin="round">
    <defs>${metal}</defs>
    ${tiered}
    ${effects}
</svg>`;
fs.writeFileSync("Assets/Resources/Saga/RewardStyles.png", new Resvg(loot).render().asPng());
