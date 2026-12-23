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
    `<path d="M244 155 223 16 237 15Z" transform="rotate(${i * 15} 244 155)"/>`).join("");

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
      <path d="M44 9H444L479 44V601L442 633 244 651 46 633 9 601V44Z" fill="url(#paint${i})" stroke="#1b0e05" stroke-width="14"/>
      <path d="M44 9H444L479 44V601L442 633 244 651 46 633 9 601V44Z" fill="none" stroke="url(#rim)" stroke-width="9"/>
      <path d="M47 19H441L469 47V596L438 624 244 641 50 624 19 596V47Z" fill="none" stroke="#ffe59e" opacity=".7" stroke-width="2"/>
      <path d="M62 23V293M114 23V293M166 23V293M218 23V293M270 23V293M322 23V293M374 23V293M426 23V293" stroke="#020916" opacity=".14" stroke-width="4"/>
      <path d="M65 23V293M117 23V293M169 23V293M221 23V293M273 23V293M325 23V293M377 23V293M429 23V293" stroke="#fff9cd" opacity=".13" stroke-width="2"/>
      <g fill="#fff3b2" opacity=".15">${rays}</g>
      <path d="M21 239H467V294L244 314 21 294Z" fill="#${deep}" opacity=".37"/>
      <path d="M21 293 244 314 467 293V595L438 621 244 639 50 621 21 595Z" fill="url(#text${i})"/>
      <path d="M20 292 122 304M366 304 468 292" fill="none" stroke="#ffbf51" stroke-width="3"/>
      <path d="M53 22H435L400 68H88Z" fill="#${deep}" opacity=".72"/>
      <path d="M89 68H399" stroke="#ffdfa1" opacity=".6" stroke-width="2"/>
      <circle cx="244" cy="155" r="82" fill="#${deep}" stroke="url(#rim)" stroke-width="5"/>
      <circle cx="244" cy="155" r="77" fill="#${mid}" stroke="#3b1a09" stroke-width="3"/>
      <path d="M93 155H149M339 155H395" stroke="#ffdc7c" stroke-width="4"/>
      <use href="#stud" x="85" y="155"/><use href="#stud" x="403" y="155"/>
      <use href="#pin" x="44" y="50"/><use href="#pin" x="444" y="50"/>
      <use href="#pin" x="44" y="590"/><use href="#pin" x="444" y="590"/>
    </g>`;
}

const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="976" height="1320" stroke-linejoin="round">
    <defs>${metal}</defs>
    ${palettes.map(plate).join("")}
</svg>`;
fs.writeFileSync("Assets/Resources/Saga/RewardPlates.png", new Resvg(sheet).render().asPng());
