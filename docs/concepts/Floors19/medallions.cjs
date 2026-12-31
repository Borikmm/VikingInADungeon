// Compose the same class figures into round, small HUD medallions. The bow and
// compass badges separate the sniper and scout even in matching winter hoods.
const fs = require('node:fs');
const path = require('node:path');
const { Resvg } = require(path.resolve('Logs/SagaGraphics/node_modules/@resvg/resvg-js'));
const faces = {
  Hird:   [[276,179,156],[754,164,166],[1270,174,157],[288,691,153],[735,681,148],[1238,684,148]],
  Jarls:  [[281,153,159],[745,152,162],[1305,156,165],[283,671,153],[710,664,152],[1222,665,152]],
  Frost:  [[286,155,161],[751,150,164],[1304,154,163],[291,672,153],[739,668,147],[1250,668,147]],
  Dragon: [[264,159,168],[740,150,163],[1280,157,166],[271,665,164],[744,669,154],[1250,669,153]]
};
const clip = '<clipPath id="disc"><circle cx="128" cy="128" r="115"/></clipPath>';
const rim = '<linearGradient id="rim" x2="0" y2="1"><stop stop-color="#fff5a2"/><stop offset=".46" stop-color="#ffc330"/><stop offset=".84" stop-color="#c46415"/><stop offset="1" stop-color="#ffe88a"/></linearGradient>';
const field = '<radialGradient id="field"><stop stop-color="#106664"/><stop offset="1" stop-color="#092b2b"/></radialGradient>';
const medal = '<circle cx="128" cy="128" r="122" fill="url(#rim)" stroke="#211314" stroke-width="7"/><circle cx="128" cy="128" r="115" fill="url(#field)"/>';
const border = '<circle cx="128" cy="128" r="114" fill="none" stroke="#1b1212" stroke-width="5"/>';
const badges = [
    '<circle cx="53" cy="196" r="34" fill="#733d16" stroke="#24151b" stroke-width="6"/><path d="M56 172L81 194 59 222 36 198Z" fill="#efb562"/><path d="M58 179L72 194 59 213 45 198Z" fill="#843d24"/>',
    '<circle cx="53" cy="196" r="34" fill="#0b634f" stroke="#23151a" stroke-width="6"/><path d="M68 170L62 202 37 222 44 191Z" fill="#ffda66"/><path d="M68 170L53 196 44 191Z" fill="white"/>'
];
for(const [name,centres] of Object.entries(faces)){
  const file='Assets/Resources/Saga/'+name;
  const film=fs.readFileSync(file+'.png').toString('base64');
  const atlas='<image id="art" width="1536" height="1024" xlink:href="data:image/png;base64,'+film+'"/>';
  const plates=centres.map(([x,y,r],i)=>'<g transform="translate('+i%3*256+' '+Math.floor(i/3)*256+')">'+medal+
    '<g clip-path="url(#disc)"><use xlink:href="#art" transform="translate(128 128) scale('+115/r+') translate(-'+x+' -'+y+')"/></g>'+border+
    (i>=4?badges[i-4]:'')+'</g>').join('');
  const svg='<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="768" height="512"><defs>'+atlas+clip+rim+field+'</defs>'+plates+'</svg>';
  // Rasterise the artwork at 320 px per cell for the 318 px saved-run portrait.
  const sheet = new Resvg(svg, {fitTo: {mode: 'width', value: 3 * 320}});
  fs.writeFileSync(file+'Portraits.png', sheet.render().asPng());
}
