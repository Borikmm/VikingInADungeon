// YG-20. Victory after floor 100. Render from the project root using Node and @resvg/resvg-js.
const fs = require('node:fs');
const { Resvg } = require('@resvg/resvg-js');

const ink = '#160e12', gold = 'url(#gold)', iron = 'url(#iron)', green = 'url(#green)';
const beard = 'url(#beard)', flesh = 'url(#skin)', ivory = 'url(#ivory)';
const gradients = {
    gold: ['#fffcad', '#ffbc23', '#bf5011'], iron: ['#f7ffec', '#9eb6c5', '#4b4b60'],
    green: ['#bbff56', '#16dc71', '#01604b'], beard: ['#ff9b0f', '#ff5409', '#b52c0a'],
    skin: ['#ffdda0', '#ffa254', '#e15630'], ivory: ['#fffde0','#ffd988','#af6e37'],
    lake: ['#0f775a', '#063733', '#051318']
};
const defs = Object.entries(gradients).map(([id,[a,b,c]]) =>
    '<linearGradient id="'+id+'" x2="0" y2="1"><stop stop-color="'+a+'"/><stop offset=".5" stop-color="'+b+'"/><stop offset="1" stop-color="'+c+'"/></linearGradient>').join('');
const g = (transform, content) => '<g transform="'+transform+'">'+content+'</g>';
const p = (d, fill=ink, w=0, stroke=ink) => '<path d="'+d+'" fill="'+fill+'" stroke="'+stroke+'" stroke-width="'+w+'"/>';
const s = (d, w=4, c=ink) => p(d,'none',w,c);
const dot = (x,y,r,fill,w=0) => '<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+fill+'" stroke="'+ink+'" stroke-width="'+w+'"/>';
const mirror = (body, x=0) => body+g('translate('+x+' 0) scale(-1 1)',body);
const star = (x,y,k,color=gold) => g('translate('+x+' '+y+') scale('+k+')',p('M0-29 Q3-3 21 0 Q4 3 0 29 Q-2 4-21 0 Q-3-3 0-29Z', color, 3));
const rays = Array.from({length:26}, (_,i) => {
    const radius = [235,182,214,177,197,225][i % 6];
    return g('rotate('+(i*360/26)+' 261 255)',p('M245 172 L248 '+(255-radius*.75)+' 264 '+(255-radius)+' 275 167Z',
        i % 2 ? '#faff75' : green, 4));
}).join('');
const halo = dot(261,255,190,'url(#lake)',8)+dot(261,255,179,gold,5)+dot(261,255,165,'url(#lake)',5)+rays;
const flashes = star(214,49,.92)+star(389,55,.63,green)+star(473,169,1.3)+star(45,180,.75)+
    star(65,357,.87,green)+star(475,351,.72,green)+star(127,417,.84)+star(407,442,.87)+
    p('M176 63L151 31L167 24L183 51Z M431 70L460 26L471 44L451 62Z M451 325L488 303L493 316L472 327Z M90 392L93 423L74 415Z',green,5)+
    p('M204 446L185 476L177 451Z M453 393L481 412L457 418Z M17 281L46 295L25 299Z M350 19L371 33L345 39Z',gold,4);

// A foreshortened arm with a raised double axe.
const arm = p('M186 263 Q219 307 216 361 L172 392 Q97 396 71 335 L62 276Z',flesh,10)+
    p('M87 336Q107 366 164 368L151 340Q188 368 199 366L179 388Q119 400 87 336Z','#bd4220')+
    p('M63 238 Q115 264 155 216 L192 299 Q141 351 70 336 L51 250Z','#84412a',10)+
    p('M56 261L156 235L174 272L66 315Z','#be7440')+
    s('M75 310L84 256L132 283L122 246L161 271',6,'#642512')+
    p('M57 239 Q128 254 154 212L166 235Q128 275 56 260Z M64 313 Q123 328 182 277L193 301Q138 351 70 338Z',gold,6)+
    dot(100,286,13,gold,4)+dot(97,282,5,'#fffada');
const axe = g('translate(98 86) rotate(-17)',
    p('M-16-45Q-5-51 16-45L13 218L-14 228Z','#863816',8)+
    p('M-11 0L6 0L4 220L-8 220Z','#dc7a24')+
    s('M-10 42L11 66M-10 72L11 95M-10 168L11 191M-10 196L10 218',5,'#7c3010')+
    p('M-20 217L20 214L20 237Q-1 246-20 241ZM-18-43Q3-51 18-43L18-29L-18-27Z M-18 25L16 25L16 42L-17 42Z',gold,6)+
    mirror(p('M10-25Q52-10 55-49Q107-9 68 64Q66 24 11 20Z',iron,8)+
        p('M55-46Q106-4 68 58Q76-4 46-22Z','#fbfff8')+
        p('M13-3L47 10L47-12Q65 7 67 33Q50 17 20 17Z','#424860')+
        s('M55-30Q77-4 70 34',3,'#454354')+
        p('M21-17L47-23L31-9L14-9Z','#fff2ab'))+
    p('M-29-21L0-39L29-21V16L0 34L-29 16Z',gold,7)+
    p('M0-23L16-3L0 18L-16-3Z',green,5)+p('M0-19L-1 1L-12-3Z','#f1ffa7'));
const fist = g('translate(114 198) rotate(-19)',
    p('M-60-23Q-56-51-32-37Q-27-50-8-43Q16-51 27-32Q50-35 52-14L54 21Q34 50 10 54L-23 51Q-59 40-62 7Z',flesh,9)+
    p('M-59 3Q-43 25-27 4L-24-30Q-21-46-40-45Q-64-44-59 3Z M-24-30Q-29-52-10-51Q8-50 7-35L6 0Q-8 15-24 3Z M7-35Q16-53 34-40L38-19L13 3L6 0Z',flesh,6)+
    p('M12 32Q4 19 17 9Q-14 24-17 2Q-22-17 24-19Q49-22 54 7Q48 45 12 48',flesh,7)+
    s('M-5-5L8-7 M-47-33L-39-35 M-13-41L-6-40 M18-34L24-32',6,'#ffe9b0')+
    p('M-49 14Q-39 24-28 14Q-30 30-7 36Q-33 42-49 14Z','#bb4420'));

// The brooch recalls the defeat seal with its intact green helm.
const skull = g('translate(393 378) rotate(12)',
    dot(0,0,50,gold,9)+dot(0,0,39,'#08392c',5)+
    mirror(p('M16-9Q34-12 30-28Q25-20 11-21Z',ivory,4))+
    p('M-25 1C-29-43 29-43 25 1L20 13L12 16L10 28L0 30L-10 28L-12 16L-20 13Z',green,5)+
    p('M-27-13H27V-4H-27Z',gold,4)+p('M0-22L9-13L0 0L-9-13Z',gold,4)+
    mirror(p('M4 5L18 0Q20 16 4 11Z')+s('M4 29L4 22',3))+
    p('M0 10L4 16L-4 16Z'));
const cloak = p('M158 301L233 258L377 268Q470 309 454 393L406 386Q372 471 272 480Q156 449 132 391Z','#034f3c',10)+
    p('M147 380Q192 332 254 400L272 474Q198 462 147 380Z M365 324Q419 284 451 383L393 370Q378 435 316 452Z',green,6)+
    p('M307 441L373 398Q368 433 325 449L348 431Z','#093d37')+
    s('M141 377Q179 453 268 474Q358 457 397 410',10,'#ffc038')+
    p('M336 288Q387 236 440 273L426 280Q465 293 460 328L442 316L458 360L432 342L434 360L362 342Z',ivory,8)+
    p('M370 283Q405 271 427 309L402 299L426 325L385 310Z','#eea854')+
    p('M235 306Q155 293 155 348L187 339L178 361L213 356Z',ivory,7);
const mane = p('M210 186Q186 268 131 293L175 292Q135 311 141 360L178 341Q151 378 182 401L202 382Q196 412 242 435L233 404Q267 420 258 472Q303 448 307 410L327 439Q356 417 354 380L378 398Q370 359 421 326L396 322Q445 321 457 248L424 260Q417 195 373 184Z',beard,10)+
    p('M195 334Q169 362 182 388L227 350L209 388Q251 387 265 445Q282 403 272 372L298 408Q302 371 291 353L338 397L324 359Q379 361 397 326L373 331Q425 307 439 270Q384 318 348 264L247 255Z','#ff6907')+
    p('M162 324Q194 297 210 259Q209 309 162 324Z M187 367Q222 341 218 317Q230 335 187 367Z M329 371Q317 334 293 330Q317 333 329 371Z M368 328Q422 321 441 286Q416 310 368 328Z M254 394Q281 398 269 446Q269 416 254 394Z','#ffb52e')+
    p('M329 301Q349 330 380 333Q361 337 351 331Q356 346 372 353Q342 348 329 301Z M306 354Q339 366 347 402Q327 374 306 354Z M239 363Q211 370 204 390Q207 367 239 363Z');
const face = p('M214 135L339 121L379 214L349 262L222 285Q169 235 214 135Z',flesh,8)+
    p('M224 179Q191 218 217 239L320 242L346 231L337 181Z','#ffbe72')+
    p('M357 206Q398 186 405 213Q413 246 361 261Z',flesh,8)+
    p('M369 225Q388 201 395 227Q382 222 378 240Z')+
    p('M343 168Q339 231 372 264Q341 255 326 207L320 172Z',beard,6)+
    p('M229 225L219 217Q234 192 251 216Q236 207 229 225Z M269 219Q293 187 319 220Q295 209 269 219Z',ink,3)+
    p('M205 198Q208 168 238 185L248 198Q221 188 205 198Z M268 195Q287 170 320 185L325 197Q294 186 268 195Z',beard,5)+
    p('M285 233Q304 218 327 228Q317 239 285 233Z M207 227L221 229L211 234Z','#f27743');
const laugh = p('M217 272Q267 284 324 247Q323 333 274 336Q224 334 217 272Z',ink,6)+
    p('M226 287Q272 288 311 267L303 288Q272 304 235 300Z','#fffcdf')+
    p('M236 308Q261 294 290 322Q257 337 236 308Z','#ff5054')+
    p('M241 315Q262 327 291 318Q272 342 241 315Z','#ffefcc')+
    p('M250 237Q218 220 202 245Q182 275 161 258Q170 306 223 280Q256 295 292 272Q352 292 365 245Q340 253 307 234Q274 214 250 237Z',beard,8)+
    p('M174 274Q192 278 204 258L223 244Q201 285 174 274Z M276 236Q309 220 345 259Q306 239 276 236Z','#ffbe3c')+
    p('M239 272Q281 271 291 251Q311 269 342 267Q316 282 291 269Q273 280 239 272Z')+
    p('M226 239C195 208 257 202 274 224Q299 248 264 258Q232 264 226 239Z',flesh,7)+
    p('M232 241Q225 221 247 224L258 227Q237 226 232 241Z','#fff2c7');

const wing = p('M357 176Q376 132 401 128Q440 121 454 87Q471 129 444 148L465 139Q459 170 424 175L442 178Q432 201 381 199Z',ivory,9)+
    p('M384 166Q408 126 444 121Q404 141 384 166Z M407 164L440 151Q426 164 407 164Z M398 183Q412 175 423 182Q403 185 398 183Z');
const helmet = p('M195 183C191 61 354 25 391 170Z',iron,10)+
    p('M214 138Q227 97 268 88Q254 104 239 138Z M290 88Q338 87 358 135Q334 110 290 88Z','#fffcd2')+
    s('M311 96Q334 107 342 131M209 159Q224 114 242 104',5,'#4e4e53')+
    p('M240 158Q245 86 272 74L291 77Q270 99 274 154Z',gold,7)+
    p('M186 159Q260 119 380 147L392 180Q286 153 185 196Z',iron,9)+
    s('M194 162Q267 130 371 150',5,'#fffada')+
    dot(215,166,7,gold,3)+dot(310,153,7,gold,3)+dot(351,157,7,gold,3)+
    p('M231 152L257 121L286 144L259 182Z',gold,7)+
    p('M245 151L256 136L270 146L259 164Z',green,4)+wing;
const hero = g('rotate(5 285 232)',mane + face + laugh + helmet);
const drawing = halo+flashes+arm+cloak+hero+skull+axe+fist+
    star(109,44,.65,'#fffce2')+star(347,115,.59,'#fffdda')+star(436,387,.64,'#ffffb6');
const svg='<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512" stroke-linecap="round" stroke-linejoin="round"><defs>'+defs+'</defs>'+drawing+'</svg>';
fs.writeFileSync('Assets/Resources/Saga/VictoryViking.png',new Resvg(svg).render().asPng());
