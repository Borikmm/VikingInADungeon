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
