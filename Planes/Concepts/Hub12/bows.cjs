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
        "M15 5Q15 20 29 24L28 12 41 25 48 13 48 33 60 24 54 46 45 52V62H34V50Q23 44 14 29L5 14 16 21Z",
        "M15 5Q25 23 37 23L31 11Q46 18 46 29L56 14 54 33 61 24Q61 42 46 50V63H33V51L25 44Q14 39 9 23L20 30Z",
        "M15 5Q23 14 33 17L31 7Q41 13 44 24L50 9Q57 21 51 35L62 25Q59 45 46 52V61H33V51L24 45Q2 38 15 5Z"
    ][index];
    const decoration = [
        draw("M12 22 40 36 45 22 46 39 54 34 52 43 40 47Z",light,1.3),
        draw("M13 21Q31 41 43 27L39 37 51 30 47 39 57 34Q45 57 29 41Z",light,1.3),
        draw("M15 13Q18 32 39 41L32 32Q28 19 15 13Z","#fff",1.3)
            + draw("M44 40Q47 27 52 22Q51 42 44 47Z","#fff",1.3)
    ][index];
    const limb = draw(outer,shade)
        + draw("M16 8Q28 26 38 26L44 36 35 38Q21 27 16 8Z",rim,1)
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
