// Run from the Unity project root after installing @resvg/resvg-js@2.6.2 in Logs/SagaGraphics.
const fs = require("node:fs");
const path = require("node:path");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));
const page = fs.readFileSync(path.join(__dirname, "index.html"), "utf8");
const icons = ["boot", "chop", "flight", "sand", "blade", "ward", "knife", "bow"];
const defs = page.slice(page.indexOf("<defs>"), page.indexOf("</defs>"));
const weaponIcons = `
<symbol id="knife" viewBox="0 0 120 108">
  <g stroke="#27170e" stroke-linejoin="round" stroke-width="4">
    <path d="M22 99 10 88 38 55 54 68Z" fill="#d87922"/>
    <path d="m31 66 13 12m-21-3 13 12" stroke="#7b341b"/>
    <path d="M34 54 110 6Q102 49 58 76Z" fill="url(#steel)"/>
    <path d="m44 65 58-48Q86 46 56 70" fill="#fffdf3" stroke="none"/>
    <path d="m34 42 36 35-12 9-35-36Z" fill="url(#gold)"/>
  </g><path d="m36 17 10 15-26-11zm31-9-8 17-3-15z" fill="#ffe698"/>
</symbol>
<symbol id="bow" viewBox="0 0 120 108">
  <g stroke-linejoin="round">
    <path d="M7 16 24 87 103 101" fill="none" stroke="#fff9dd" stroke-width="4"/>
    <path d="M5 10Q99 9 107 102L88 85Q80 41 23 29Z" fill="url(#gold)" stroke="#411910" stroke-width="4"/>
    <path d="m58 27 21 21" stroke="#a83c18" stroke-width="17"/>
    <path d="M12 98 99 16" stroke="#300f0b" stroke-width="11"/>
    <path d="M12 98 99 16" stroke="#ffbf41" stroke-width="6"/>
    <path d="M114 3 81 13 98 33Z" fill="#fffbd9" stroke="#43180e" stroke-width="4"/>
    <path d="M7 96 10 78 35 65 30 88 13 103Z" fill="#fffdf3" stroke="#522311" stroke-width="3"/>
  </g>
</symbol>`;
const sheet = icons.map((icon, i) => `<use href="#${icon}" x="${(i % 4) * 128 + 4}" y="${i < 4 ? 10 : 138}" width="120" height="108"/>`).join("");
const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="512" viewBox="0 0 512 256">
  ${defs}${weaponIcons}</defs>${sheet}</svg>`;
fs.writeFileSync("Assets/Resources/Saga/Symbols.png", new Resvg(svg).render().asPng());

// Bevelled shields in reading order. Four actions, then neutral and status plates.
const colors = [["108f79","06433b"],["c03a20","590f1a"],["2864bf","172449"],["883caa","421546"],
    ["083635","03171b"],["442024","150f15"],["103c58","081e2f"],["463118","211810"]];
const plates = colors.map(([top,bottom], i) => `
  <g transform="translate(${i%2*512} ${Math.floor(i/2)*256})">
    <linearGradient id="wash${i}" x2=".28" y2="1">
      <stop stop-color="#${top}"/><stop offset="1" stop-color="#${bottom}"/>
    </linearGradient>
    <path d="M47 13H465L504 53V203L465 243H47L8 203V53Z" fill="#130f0a" stroke="#0f0b09" stroke-width="8"/>
    <path d="M48 18H464L499 55V201L464 238H48L13 201V55Z" fill="url(#wash${i})" stroke="url(#rim)" stroke-width="10"/>
    <!-- Keep etched details inside the four 74px corner slices. -->
    <path d="M51 26H461L487 52H25Z" fill="#fff3db" opacity=".065"/>
    <path d="M52 29H460L487 56V200L460 227H52L25 200V56Z" fill="none" stroke="#ffe0a6" opacity=".50" stroke-width="3"/>
    <path d="M21 63V57L51 26H67M445 230H461L491 199V193" fill="none" stroke="#fff9cd" opacity=".72" stroke-width="4"/>
    <path d="M34 63L54 42L65 53L54 64L46 56M478 193L458 214L447 203L458 192L466 200" fill="none" stroke="#ffd67a" opacity=".84" stroke-width="5"/>
  </g>`).join("");
const panel = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024">
<linearGradient id="rim" x2=".92" y2=".6">
<stop stop-color="#c3772a"/><stop offset=".18" stop-color="#ffebaa"/><stop offset=".34" stop-color="#edaa40"/>
<stop offset=".77" stop-color="#d48631"/><stop offset="1" stop-color="#ffe4a0"/></linearGradient>
${plates}</svg>`;
fs.writeFileSync("Assets/Resources/Saga/Plates.png", new Resvg(panel).render().asPng());

const trims = fs.readFileSync(path.join(__dirname, "golden-trim.svg"));
const headers = new Resvg(trims, { fitTo: {mode:"width",value:1840} });
fs.writeFileSync("Assets/Resources/Saga/Trim.png",headers.render().asPng());

const glyphs = ["knot","medal","lock","done"].map((id,i)=>
    `<use href="#${id}" x="${i*128+4}" y="4" width="120" height="120"/>`).join("");
const insignia = `<svg xmlns="http://www.w3.org/2000/svg" width="512" height="128" color="#ffdb88">
  ${defs}</defs>${glyphs}</svg>`;
fs.writeFileSync("Assets/Resources/Saga/Insignia.png", new Resvg(insignia).render().asPng());

// A double-resolution backboard. Stack the smaller flags in the spare column on its right.
const cloth = [["198f76","064838","042624"],["1764ae","153968","0c1937"],["af391b","621c13","2b0d13"]];
const flags = cloth.map(([lit,mid,shadow],i) => `
  <g transform="translate(684 ${8+i*232})">
    <linearGradient id="cloth${i}" x2=".76" y2=".7">
      <stop stop-color="#${lit}"/><stop offset=".45" stop-color="#${mid}"/>
      <stop offset="1" stop-color="#${shadow}"/>
    </linearGradient>
    <path d="M3 3H307V192L155 213 3 192Z" fill="url(#cloth${i})" stroke="url(#frame)" stroke-width="5"/>
    <path d="M8 5V190L302 5Z" fill="#ffffcd" opacity=".025"/>
    <path d="M15 5V192M295 5V192" fill="none" stroke="#fddc97" opacity=".28" stroke-width="3"/>
    <path d="M7 5V190M303 5V190" fill="none" stroke="#fddc97" opacity=".26" stroke-width="6"/>
    <path d="M10 8H299V187L155 208 10 187Z" fill="url(#weave)"/>
    <path d="M34 151H276L285 168 276 187H34L25 168Z" fill="#03060c" opacity=".47"/>
  </g>`).join("");
const quest = `<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="1464" viewBox="0 0 1000 1464">
  <defs>
    <pattern id="weave" width="6" height="6" patternUnits="userSpaceOnUse">
      <path d="M-1 5L1 7M0 0L6 6M5 -1L7 1" stroke="#fff1cd" opacity=".045" stroke-width="2"/>
    </pattern>
    <linearGradient id="frame" x2="0.45" y2="1">
      <stop stop-color="#fff5bf"/><stop offset=".18" stop-color="#ffa936"/>
      <stop offset=".47" stop-color="#ffec96"/><stop offset=".74" stop-color="#cb7118"/>
      <stop offset="1" stop-color="#ffe477"/>
    </linearGradient>
    <linearGradient id="ink" x2="0.55" y2=".6">
      <stop stop-color="#5a2c15"/><stop offset=".36" stop-color="#291817"/><stop offset="1" stop-color="#01131c"/>
    </linearGradient>
  </defs>
  <g transform="scale(2)">
  <path d="M25 4H310L331 25V707L310 728H25L4 707V25Z" fill="url(#ink)" stroke="#100c08" stroke-width="8"/>
  <path d="M25 4H310L331 25V707L310 728H25L4 707V25Z" fill="none" stroke="url(#frame)" stroke-width="6"/>
  <path d="M28 11H307L324 28V704L307 721H28L11 704V28Z" fill="none" stroke="#fddc97" opacity=".52" stroke-width="1"/>
  <path d="M25 13H310L321 27V80H14V27Z" fill="#ffffff" opacity=".025"/>
  </g>
  ${flags}
</svg>`;
fs.writeFileSync("Assets/Resources/Saga/Tasks.png", new Resvg(quest).render().asPng());
