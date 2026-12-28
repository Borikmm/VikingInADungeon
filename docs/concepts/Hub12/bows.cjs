// Vector companion to the original Bows sheet (the same art pipeline as ../Hub11/goods.cjs).
const fs = require("node:fs");
const path = require("node:path");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));
const draw = (d,fill="none",width=2.7,line="#150d1a") =>
    '<path d="'+d+'" fill="'+fill+'" stroke="'+line+'" stroke-width="'+width+'"/>';
const palettes = [
    ["#eef9ff","#6588c2","#3af7ff","#101b4f"],
    ["#ffda56","#301423","#ff4800","#ec2811"],
    ["#fff688","#ed8610","#de84ff","#5314af"]
];
function bow(index) {
    const [rim,shade,light,dark] = palettes[index];
    const shaft = draw("M15 5 5 64 15 123","none",3.4)+draw("M15 5 5 64 15 123","none",1.3,rim);
    const outer = [
        "M15 5L27 17 26 22 37 29 46 11 49 30 55 27 47 45 45 52V62H34V50Q23 44 14 29L9 16 18 23Z",
        "M15 5L19 12Q32 17 38 25L34 11 47 24 57 9 54 29 61 22Q62 44 47 51V63H33V51L20 45 9 29 18 32 12 18 21 24Z",
        "M15 5Q23 14 33 17L31 7Q41 13 44 24L50 9Q57 21 51 35L62 25Q59 45 46 52V61H33V51L24 45Q2 38 15 5Z"
    ][index];
    const decoration = [
        draw("M16 26 32 34 46 16 43 34 52 31 44 44 34 44Z",light,1.3)
            +draw("M39 32L45 22 42 32M20 30L29 37","none",1.3,"white"),
        draw("M23 27L33 33 41 31 38 18 47 26 55 14 49 32 59 27Q56 42 46 47L30 44 20 36Z",light,1.4)
            +draw("M30 33L38 35 33 40 22 36 26 44 17 38 12 31Z",shade,1.5)
            +draw("M32 30L22 27 28 34 36 34ZM39 26L39 21 44 30 54 19 48 34Z",rim,1)
            +draw("M50 37L56 32 51 40 46 43Z",rim,1),
        draw("M15 13Q18 32 39 41L32 32Q28 19 15 13Z","#fff",1.3)
            + draw("M44 40Q47 27 52 22Q51 42 44 47Z","#fff",1.3)
    ][index];
    const limb = draw(outer,shade)
        + draw(index===0 ? "M16 8L24 18 23 23 36 31 33 34 18 25Z" : "M16 8Q28 26 38 26L44 36 35 38Q21 27 16 8Z",rim,1)
        + decoration + draw("M39 32 48 40 39 51 31 40Z",rim,2)
        + draw("M39 35 45 40 39 48 34 40Z",light,1.1,dark)
        + draw("M39 38 36 41","none",1.3,"white")
        + draw("M32 49H47V55H32Z",rim,2);
    return shaft + limb + '<g transform="translate(0 128)scale(1 -1)">'+limb+'</g>' +
        draw("M34 55H45V73H34Z",dark,2) + draw("M35 57 44 60M35 62 44 65M35 67 44 70","none",1.3,rim);
}
const svg='<svg xmlns="http://www.w3.org/2000/svg" width="768" height="512" viewBox="0 0 192 128" stroke-linecap="round" stroke-linejoin="round">'+
    palettes.map((_,i)=>'<g transform="translate('+64*i+' 0)">'+bow(i)+'</g>').join("")+'</svg>';
fs.writeFileSync("Assets/Resources/Saga/MasterBows.png",new Resvg(svg).render().asPng());
