// YG-21. Original close button. Render from the project root.
const { Resvg } = require('@resvg/resvg-js')
const fs = require('node:fs')
const svg = `<svg width="160" height="160" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 160 160">
  <defs>
    <linearGradient id="gold" x2="0" y2="1">
      <stop stop-color="#fff5a2"/><stop offset=".36" stop-color="#ffbf35"/>
      <stop offset=".78" stop-color="#c16618"/><stop offset="1" stop-color="#ffd861"/>
    </linearGradient>
    <linearGradient id="wine" x2="0" y2="1">
      <stop stop-color="#c43b2a"/><stop offset=".4" stop-color="#802118"/>
      <stop offset="1" stop-color="#3d1017"/>
    </linearGradient>
    <path id="x" d="M37 53L53 37L80 64L107 37L123 53L96 80L123 107L107 123L80 96L53 123L37 107L64 80Z"/>
  </defs>
  <g stroke-linejoin="round">
    <path d="M34 7H126L152 33V123L126 152H34L8 123V33Z" stroke="#1b1010" fill="#75360e" stroke-width="9"/>
    <path d="M34 7H126L152 33V120L126 146H34L8 120V33Z" fill="url(#gold)"/>
    <path d="M11 46V34L36 9H117" fill="none" stroke="#fffcd4" stroke-width="5"/>
    <path d="M39 21H121L138 38V115L121 132H39L22 115V38Z" stroke="#552010" fill="url(#wine)" stroke-width="6"/>
    <path d="M28 47V40L42 26H117L131 40V47L118 34H41Z" fill="#f97344"/>
    <path d="M39 132H121L139 114L129 112L116 123H44L31 112L21 114Z" fill="#34131a"/>
    <use href="#x" stroke="#300a0e" stroke-width="13" transform="translate(0 3)"/>
    <use href="#x" fill="#e69c37" stroke="#301015" stroke-width="8"/>
    <use href="#x" fill="#fff3ba" transform="translate(0 -5)"/>
    <path d="M39 48L53 34L80 61L107 34L121 48" stroke="#fffdf3" stroke-width="5" fill="none"/>
  </g>
</svg>`
fs.writeFileSync('Assets/Resources/Saga/TempleMarks.png', new Resvg(svg).render().asPng())
