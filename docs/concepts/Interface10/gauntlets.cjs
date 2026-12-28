// Whole-body registration keeps the left arm attached to the actor and to the guide.
const path = require("node:path");
const fs = require("node:fs");
const { Resvg } = require(path.resolve("Logs/SagaGraphics/node_modules/@resvg/resvg-js"));
const colors=[
["#114bb5","#03256e","#ffba1f","#ffef75"],
["#405566","#223445","#9c7044","#dfc49a"],
["#5b3730","#341e1c","#bb642c","#eba358"],
["#224585","#13243d","#8c98ab","#d8e6e9"],
["#2e4a77","#152b56","#849fc8","#e2f0ff"],
["#ad1915","#520e16","#c15322","#ffa436"],
["#8813a6","#480862","#ffae12","#fff37d"]
];
const parts=colors.map(([body,dark,steel,light],i)=>{
 const boot = ["#9c501b", "#9f582a", "#8c4621", "#885031", "#6e7487", "#453346", "#eb930e"][i];
 const toe = ["#d48636", "#ba743e", "#a55832", "#aa6e41", "#b3b9c9", "#6b586b", "#ffcb38"][i];
 const shift = [0, 0, 0, 36, 38, 40, 35][i];
 const svg=`<svg xmlns="http://www.w3.org/2000/svg" x="${i%4*256}" y="${Math.floor(i/4)*256}" width="256" height="256" viewBox="0 0 500 500">
 <g stroke="#130d11" stroke-linejoin="round" stroke-linecap="round" stroke-width="8" transform="translate(${i==1||i==2?-19:0} ${i==6?-10:0})">
 <g transform="translate(${shift} ${i === 6 ? 10 : 0})">
 <path fill="${dark}" d="M204 350L184 454L105 457L133 345Z"/>
 <path fill="${boot}" d="M129 388L201 399L180 457L101 452Z"/>
 <path fill="${steel}" d="M124 384L204 396L199 417L115 403Z"/>
 <path fill="${boot}" d="M186 472L187 488H72Q74 453 106 438Q165 415 186 472Z"/>
 <path fill="${toe}" stroke="none" d="M83 477Q106 431 156 449Q124 447 124 476Z"/>
 <path stroke="${light}" stroke-width="5" d="M93 463Q113 441 145 446"/>
 <path d="M80 479H182" stroke-width="6"/>
 <path fill="${steel}" d="M115 414L191 426L187 440L110 429Z"/>
 </g>
 <path fill="${body}" d="M139 202L237 202L268 336L220 400L118 380L147 296Z"/>
 <path fill="${dark}" d="M178 276L237 288L212 388L140 377Z"/>
 <path fill="${steel}" d="M141 298L259 310L248 338L137 326Z"/>
 <path fill="${steel}" d="M130 355L220 378L237 364L222 404L116 383Z"/>
 <path fill="${light}" stroke="none" d="M132 361L209 382L192 384L130 372Z"/>
 <path fill="${dark}" d="M153 160Q208 136 229 206L180 314L68 293Q41 226 153 160Z"/>
 <path fill="${body}" d="M63 256Q63 161 145 142Q207 137 234 214Q168 198 139 269L77 279Z"/>
 <path fill="${steel}" d="M65 252Q66 163 144 142Q205 138 235 215L209 207Q174 144 124 180Q90 204 90 253Z"/>
 <path fill="${light}" stroke="none" d="M78 213Q115 116 188 164Q128 142 78 213Z"/>
 <path fill="${steel}" d="M89 238Q149 180 215 210L218 233Q150 209 107 264Z"/>
 <path fill="${dark}" d="M82 226L164 249L144 329L38 296Q40 253 82 226Z"/>
 <path fill="${steel}" d="M67 225Q134 219 166 276L150 302Q143 253 50 247Z"/>
 <path fill="${light}" stroke="none" d="M69 232Q123 230 144 261Q121 243 60 241Z"/>
 <path fill="${body}" d="M60 266Q123 267 149 311L124 336L35 305Z"/>
 <path fill="${steel}" d="M47 271Q119 269 145 317L130 334Q110 296 36 295Z"/>
 <path fill="#da7839" d="M56 293Q88 279 119 312Q140 329 126 349L109 370L70 368L37 345Q23 317 56 293Z"/>
 <path fill="#ffb466" d="M53 291Q72 278 91 292L120 312Q134 328 118 341L82 346L43 328Z"/>
 <path fill="#ffbc70" d="M49 295Q65 279 80 300L106 320Q108 339 85 337L63 327Q56 345 38 335Q25 321 49 295Z"/>
 <g fill="#ef9347" stroke-width="6">
 <path d="M40 339Q36 351 49 362Q63 372 72 352L74 337L57 326Q51 338 40 339Z"/>
 <path d="M71 333L89 338L89 357Q87 375 69 367L60 361Z"/>
 <path d="M90 339L108 334L110 353Q105 376 88 367L82 363Z"/>
 <path d="M109 334L125 325L129 347Q127 368 108 364L103 359Z"/>
 </g>
 <path stroke="#ffe2a2" stroke-width="7" d="M48 308L59 297L67 299M55 347L57 345M75 354L77 351M94 353L96 350"/>
 <circle cx="119" cy="246" r="10" fill="${light}" stroke-width="5"/>
 <circle cx="154" cy="161" r="8" fill="${light}" stroke-width="5"/>
 </g></svg>`;
 return svg;
});
const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="512">${parts.join("")}</svg>`;
fs.writeFileSync("Assets/Resources/Saga/Gauntlets.png", new Resvg(sheet).render().asPng());
