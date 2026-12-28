// Run from the project root using the same resvg installation as symbols.cjs.
const fs = require("node:fs");
const path = require("node:path");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));
const repeat = (count, draw) => Array.from({ length: count }, (_, i) => draw(i)).join("");
const ink = "#27150f";
const wood = "#c16325";
const brass = "url(#gold)";
const steel = "url(#steel)";
const edge = (d, fill, stroke = ink, w = 3) =>
    `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${w}"/>`;
const line = (d, stroke, w = 2) => edge(d, "none", stroke, w);
const dot = (x, y, r, fill, w = 2) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${ink}" stroke-width="${w}"/>`;

function beam(x, y, length, angle, shade = wood) {
    return `<g transform="translate(${x} ${y}) rotate(${angle})">` +
        edge(`M0 -6H${length}V7H0Z`, shade) +
        line(`M2 -3H${length-2}`, "#ffa952", 2) +
        line(`M6 4H${length-7}`, "#74321a", 2) +
        dot(7, 0, 2, brass, 1) + dot(length-7, 0, 2, brass, 1) + "</g>";
}

function site(index) {
    const tone = ["#2568b3", "#ae3024", "#428e49", "#80499b"][index];
    const top = [29, 22, 42, 9][index];
    const marks = [
        edge("M78 80L96 73L114 80V98Q112 109 96 118Q80 108 78 98Z", steel) +
            edge("M84 84L96 79L108 84V96L96 109L84 96Z", tone, ink, 2) + dot(96, 93, 5, brass),
        line("M84 113L104 81", ink, 10) + line("M84 112L104 81", "#ffba4d", 5) +
            edge("M86 84L96 71L122 86L112 100L102 91L98 91Z", steel),
        edge("M87 73H105V81L102 82V89Q128 112 96 115Q64 112 90 89V82L87 81Z", "#d9f9e9") +
            edge("M83 100H109Q113 111 96 111Q79 111 83 100Z", "#ed3b64", "#b0224c", 1) +
            line("M89 79H103", "#985023", 5),
        edge("M96 72L102 87L118 93L102 99L96 115L90 99L74 93L90 87Z", brass) + dot(96, 93, 6, tone)
    ];
    const rise = 78 - top;
    const span = Math.hypot(67, rise);
    const angle = Math.atan2(rise, 67)*180/Math.PI;
    return `<g transform="translate(${index*192},0)">` +
        edge("M18 146L47 124H145L174 146V165L152 178H40L18 165Z", "#655056") +
        edge("M18 146L47 125H145L174 146L150 159H42Z", "#e7b687") +
        line("M41 160V176M69 160V176M123 160V176M151 160V176", ink, 3) +
        beam(46, 67, 99, 90, "#8c411e") + beam(144, 67, 99, 90) +
        beam(97, top+2, 142-top, 90, "#89361c") +
        beam(34, 146, 127, -34) + beam(48, 80, 120, 35, "#a64921") +
        beam(26, 142, 138, 0) +
        beam(29, 78, span, -angle) + beam(96, top, span, angle, "#9a421c") +
        beam(15, 78, 162, 0) +
        edge("M70 69H122V113L96 132L70 113Z", tone) +
        line("M75 74H117V111L96 125L75 111Z", "#ffd577", 2) + marks[index] +
        beam(24, 166, 89, -77) + beam(46, 166, 89, -77) +
        repeat(5, i => line(`M${24+i*4} ${155-i*16}h28`, ink, 9) +
            line(`M${24+i*4} ${154-i*16}h28`, "#ffc272", 4)) +
        repeat(3, i => beam(122 - i*5, 171-i*12, 57, -3)) +
        line("M138 137L142 174", "#57231b", 6) +
        line("M139 137L143 174", "#ffc170", 2) + "</g>";
}

const defs = `<defs>
<linearGradient id="gold" x2=".28" y2="1"><stop stop-color="#fff5c3"/><stop offset=".45" stop-color="#ffce55"/><stop offset="1" stop-color="#df7615"/></linearGradient>
<linearGradient id="steel" x2=".2" y2="1"><stop stop-color="#fbf8de"/><stop offset=".5" stop-color="#b9ddf1"/><stop offset="1" stop-color="#55758b"/></linearGradient>
</defs>`;
const badges = ["#57f593", "#ff756d"].map((rim, i) =>
    `<g transform="translate(${i*144} 192)">` +
    edge("M15 4H129L140 15V49L129 60H15L4 49V15Z", "#150f11", "#140f0b", 4) +
    edge("M16 6H128L138 16V48L128 58H16L6 48V16Z", i ? "#480e18" : "#033628", rim, 4) +
    line("M14 17L19 12H124", "#fff4c4", 1.6) +
    line("M130 47L125 52H19", rim, 1.2) + "</g>").join("");
const mug = '<g transform="translate(288 192)">' +
    edge("M40 23H59V45L42 52V44L51 40V31H40Z", brass) +
    edge("M7 16H47V54Q27 62 7 54Z", wood) +
    line("M15 29V50M26 29V52M38 26V50", "#783119", 4) +
    edge("M6 42H48V51H6Z", brass) +
    edge("M7 25Q0 21 6 13Q7 6 15 8Q18 0 30 6Q42 2 44 12Q58 21 43 26H21Q15 26 16 32Q8 38 7 25Z", "#fff8d5") +
    line("M11 18Q15 12 20 17M25 14Q31 9 36 16", "#ffd05a", 3) + "</g>";
const pen = '<g transform="translate(352 192)">' +
    edge("M7 57L11 39L47 4L60 17L24 52Z", brass) +
    edge("M7 57L11 39L24 52Z", "#fff4bd") +
    line("M39 13L51 25M12 48L16 52", ink, 5) +
    line("M20 39L39 20", "#fff9db", 4) + "</g>";
const cross = '<g transform="translate(416 192)">' +
    edge("M7 17L17 7L32 22L47 7L57 17L42 32L57 47L47 57L32 42L17 57L7 47L22 32Z", "#ffe4a3") +
    line("M11 17L17 11L31 25L47 11L52 16", "#fffce8", 3) + "</g>";
const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="768" height="256" stroke-linejoin="round" stroke-linecap="round">
${defs}${repeat(4, site)}${badges}${mug}${pen}${cross}</svg>`;
fs.writeFileSync("Assets/Resources/Saga/Construction.png",
    new Resvg(svg, { fitTo: { mode: "zoom", value: 2 } }).render().asPng());
