// From the project root, run node Planes/Concepts/loading.cjs with sharp available.
// The web loader must render before Unity assets arrive. Use its inline art as the source for both.
const fs = require("node:fs");
const sharp = require("sharp");
const html = fs.readFileSync("Assets/WebGLTemplates/Yandex/index.html", "utf8");
const defs = html.match(/<defs>[\s\S]*?<\/defs>/)[0];
const svg = `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"
    width="1024" height="512">
    ${defs}
    <use xlink:href="#ring" x="208" y="208"/>
    <use xlink:href="#ship" x="560" y="144"/>
    <use xlink:href="#corner" x="704" y="12"/>
    <svg x="912" y="12" width="100" height="100"><use xlink:href="#backdrop"/></svg>
    <use xlink:href="#rail" x="712" y="330"/>
    <use xlink:href="#charge" x="712" y="416"/>
</svg>`;
sharp(Buffer.from(svg)).png().toFile("Assets/Resources/Saga/Loading.png")
    .catch(error => { console.error(error); process.exitCode = 1; });
