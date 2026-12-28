// From project root, using the same resvg installation as the Saga icon sheets.
const fs = require("node:fs");
const path = require("node:path");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));
const ink = "#23120e";
const gradient = (id, colors) => `<linearGradient id="${id}" x2=".28" y2="1">${colors.map((c,i) =>
    `<stop offset="${i / (colors.length - 1)}" stop-color="#${c}"/>`).join("")}</linearGradient>`;
const defs = [
    gradient("g", ["fff6a4","ffcb3e","ff9e14","bb4919"]),
    gradient("w", ["fffddf","ffc94b","ea8320"]),
    gradient("silver", ["ffffff","b4d2ec","e2edfa","5177a1"]),
    gradient("steel", ["636e95","293353","131522"]),
    gradient("leather", ["ffbc57","a44019","642715"]),
    gradient("sky", ["d3fff9","31d2ff","0874f7","08285c"]),
    gradient("ruby", ["ffb874","ff5026","cc1036","680519"]),
    gradient("coral", ["ffdeb3","ff8455","ff273c","bf1827"]),
    gradient("violet", ["f2caff","c16afa","7621df","3b0b82"]),
    gradient("sea", ["b9ffda","28ffce","05adb1","114171"]),
    gradient("slate", ["424960","262c40","181727"])
].join("");
function shape(d,fill="none",stroke=ink,width=4) {
    return `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${width}"/>`;
}
const sun = (x,y,r,fill,stroke=ink,w=4)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" stroke-width="${w}"/>`;
const svg = id => "url(#"+id+")";
const rotate=(angle,content)=>`<g transform="rotate(${angle} 64 64)">${content}</g>`;
const gloss=(x,y,r,fill="#ffffee")=>`<path d="M${x} ${y-r}l${r*.24} ${r*.76} ${r*.76} ${r*.24} -${r*.76} ${r*.24} -${r*.24} ${r*.76} -${r*.24} -${r*.76} -${r*.76} -${r*.24} ${r*.76} -${r*.24}z" fill="${fill}"/>`;
const gold=svg("g");
const coin = sun(64,68,54,"#a85311")+shape("M29 96v12M42 107v8M56 110v9M70 111v8M84 109v6M97 100v8","none","#ffc525",4)+
    sun(64,60,54,gold)+sun(64,60,43,"#bb4b14","#fff491",3)+sun(64,63,38,gold,"#8d400f",2)+
    shape("M64 28 83 48 69 63V90H59V63L45 48ZM64 42l-6 7 6 6 6-6Z","#fff7ab","#7d270b",4)+
    shape("M50 72 64 86 77 72","none","#81360e",5)+gloss(98,24,17)+gloss(26,43,9);
const plus = (bg="#00b693",stroke=ink)=>shape("M53 29H75V53H99V75H75V99H53V75H29V53H53Z",bg,stroke,4);
const slot = shape("M7 25 25 7H103L121 25V103L103 121H25L7 103Z",svg("slate"),"#9d9c99",4)+
    shape("M13 25 25 13H103L115 25","none","#fff3ce",3)+plus("#ffdf88");
const insurance = shape("M48 51 24 11H47L64 32 81 11H104L78 51","#e94324")+
    shape("M38 43Q64 25 90 43L109 45V72Q104 99 64 121Q24 99 19 72V45Z",gold)+
    shape("M64 43Q79 55 99 55Q102 85 64 109Q26 85 29 55Q49 55 64 43",svg("sea"))+
    shape("M44 76V65A20 20 0 0 1 84 65V76H74V65A10 10 0 0 0 54 65V76",gold)+
    shape("M39 66H89V89L64 105 39 89Z",gold)+
    shape("M58 90 60 81A7 7 0 1 1 68 81L70 90Z",ink,ink,1)+gloss(94,49,14);
const bomb = shape("M68 41Q61 17 89 20","none",ink,13)+shape("M68 41Q61 17 89 20","none","#eb8027",6)+
    shape("M103 8 104 17 119 14 112 26 121 32 109 33 115 45 100 37 96 49 90 33 78 33 82 22 75 13 92 16Z","#ff7420","#8d180d",3)+
    gloss(98,25,17,"#ffff92")+shape("M39 45 48 26 77 33 78 52Z",gold)+sun(53,78,43,svg("steel"))+
    shape("M19 78Q20 61 38 51","none","#d4e4ee",7)+
    shape("M58 47 33 83H50L42 106 75 70H56L64 47Z",gold,"#280805",3);
const shield=shape("M64 21Q73 31 102 36Q101 88 64 106Q27 88 26 36Q48 33 64 21Z",svg("silver"))+
    shape("M64 34 90 44Q84 80 64 94Q44 80 38 44Z",svg("sky"),"#09346e",3)+
    shape("M64 44 76 60 64 80 52 60Z","#ffffed","#0b397e",2);
const blade=shape("M56 23 64 13 72 23V65H56Z",svg("silver"))+shape("M64 25V59","none","#fff",3)+
    shape("M55 71H73V105L64 113 55 105Z","#873c19")+shape("M58 82 70 77M58 94 70 89","none","#ffc946",4)+
    shape("M35 55 47 64 64 60 80 64 93 55 93 74 64 77 35 74Z",gold)+
    sun(64,68,6,"#ef2f45","#521410",3);
const formula=(color,emblem,shapeType)=>{
    const flask=[
        "M49 28H79V43Q119 61 106 98Q99 121 64 121Q29 121 22 98Q9 61 49 43Z",
        "M49 28H79V46L112 100Q117 119 97 119H31Q11 119 16 100L49 46Z",
        "M49 28H79V43L103 55V102L83 120H45L25 102V55L49 43Z"
    ][shapeType];
    return shape("M45 8H83L78 32H50Z",svg("leather"))+shape(flask,"#d1ffff")+
        shape(["M30 68Q57 56 98 68Q114 111 64 114Q16 110 30 68","M44 67Q64 61 84 67L104 100Q110 111 98 111H30Q18 111 24 100Z","M33 62Q64 54 95 62V98L80 112H48L33 98Z"][shapeType],svg(color),"none",0)+
        shape("M42 21H86V34H42Z",gold)+shape("M50 37H78L82 45H46Z","#ab4823",ink,3)+
        `<g transform="translate(30 51)scale(.53)">${emblem}</g>`+
        shape("M32 80 43 62","none","#fff",6)+gloss(99,64,14);
};
const bag = shape("M41 32Q39 10 64 11Q88 10 89 32H78Q78 20 64 20Q50 20 50 32Z",svg("g"))+
    shape("M13 65H115L117 107 102 117H26L11 107Z",svg("leather"))+
    shape("M23 45Q23 30 40 30H88Q105 30 105 45L107 103 94 119H34L21 103Z","#9e411d")+
    shape("M21 39 34 26H94L107 39V71L64 84 21 71Z",svg("leather"))+
    shape("M32 40H96L92 62 64 71 36 62Z",gold,"#782712",3)+
    shape("M53 29H75V113H53Z","#733415")+shape("M45 65H83V96H45Z",gold)+
    shape("M57 76H71V85H57Z","#522311","none",0);
const rune=(fill,emblem)=>{
    const gem="M64 8 100 17 119 57 107 96 64 120 21 96 9 57 28 17Z";
    return shape(gem,svg(fill),ink,8)+shape(gem,"none","#ffffad",3)+
        shape("M12 56 29 20 64 10 99 20 107 36 65 21 36 37 22 78Z","#fff8ba","#fff09f",2)+
        shape("M66 110 94 90 107 67 105 94Z","#e8e4ff","none",0)+
        `<g transform="translate(-6 -10)scale(1.1)">${emblem}</g>`+
        gloss(106,25,19)+gloss(22,86,13);
};
const star=gloss(64,64,61,"#fff4b1")+gloss(64,64,42);
const shadow='<ellipse cx="64" cy="64" rx="60" ry="33" fill="#190c09" opacity=".58"/>';
const axe=rich=>{
    const tint=svg(rich?"ruby":"sky");
    const blade=shape("M55 20Q33 28 22 9Q-3 32 17 72Q23 52 56 50Z",rich?gold:svg("silver"))+
        shape("M45 28 22 22 17 36 20 54 30 46 45 42Z",tint,ink,2)+
        shape("M37 33 26 30 23 41 36 37","none","#fff5bc",2);
    return shape("M54 12 74 12 72 112 64 121 56 112Z",rich?"#7a2816":"#924717")+
        shape("M57 62 72 55M57 76 72 69M57 90 72 83M57 104 72 97","none",rich?"#ffc021":"#96ecff",4)+
        blade+`<g transform="translate(128 0)scale(-1 1)">${blade}</g>`+
        shape("M64 6 81 16 81 51 64 62 47 51 47 16Z",rich?gold:svg("silver"))+
        shape("M64 15 75 31 64 48 53 31Z",tint)+shape("M53 105H75V116H53Z",gold,ink,3)+gloss(25,27,10);
};
const bow=rich=>{
    const tint=svg(rich?"ruby":"sky");
    const half=shape("M40 11Q46 27 66 29L86 24 82 38 101 29 90 51 78 56V68H59V50Q23 43 40 11Z",rich?gold:svg("silver"))+
        shape("M43 28 70 37 82 33 77 44 90 40 84 48 67 53Z",tint,ink,2);
    return shape("M40 13 20 64 40 115","none",ink,8)+shape("M40 13 20 64 40 115","none","#fff1b1",4)+
        half+`<g transform="translate(0 128)scale(1 -1)">${half}</g>`+
        shape("M58 50H79V78H58Z",svg("leather"))+shape("M58 55 78 61M58 67 78 73","none",rich?"#ffcd42":"#b3edff",4)+gloss(60,33,10);
};
const symbols=[coin,slot,insurance,bomb,
    formula("violet",shape("M63 40C23 5 0 46 18 70L63 112 108 70C126 46 103 5 63 40Z","#fff5ab","#50217f",7),0),
    formula("ruby",rotate(38,blade),1),formula("sky",shield,2),bag,
    rune("ruby",rotate(39,blade)),rune("sky",shield),star,shadow,axe(false),axe(true),bow(false),bow(true)];
const grid=symbols.map((icon,i)=>`<g transform="translate(${i%4*128} ${Math.floor(i/4)*128})">${icon}</g>`).join("");
const doc=`<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 512 512" stroke-linecap="round" stroke-linejoin="round"><defs>${defs}</defs>${grid}</svg>`;
fs.writeFileSync("Assets/Resources/Saga/HubGoods.png", new Resvg(doc).render().asPng());

const weaponBow=rich=>{
    const tint=svg(rich?"ruby":"sky");
    const metal=rich?gold:svg("silver");
    const wing=shape("M16 5Q17 29 35 33L50 22 47 35 60 28Q54 49 43 51V64H34V50Q10 32 16 5Z",metal,ink,3)+
      shape("M19 18Q27 34 36 37L43 32 42 39 52 36Q48 45 39 48L30 41Z",tint,ink,1.7)+
      shape("M32 48H46V54H32Z",metal,ink,2)+gloss(36,41,6);
    return shape("M16 5 4 64 16 123","none",ink,3)+shape("M16 5 4 64 16 123","none","#ffeca8",1.3)+
      wing+'<g transform="translate(0 128)scale(1 -1)">'+wing+'</g>'+shape("M33 53H45V75H33Z",svg("leather"),ink,2);
};
const weapons='<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 128 128" stroke-linecap="round" stroke-linejoin="round"><defs>'+defs+'</defs>'+weaponBow(false)+'<g transform="translate(64 0)">'+weaponBow(true)+'</g></svg>';
fs.writeFileSync("Assets/Resources/Saga/Bows.png",new Resvg(weapons).render().asPng());
