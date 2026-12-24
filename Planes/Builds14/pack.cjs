// Make a portable copy for review without Node, Unity or the project directory.
const fs = require('node:fs');
const path = require('node:path');
const read = file => fs.readFileSync(path.resolve(__dirname, file), 'utf8');
const data = file => fs.readFileSync(path.resolve(__dirname, file)).toString('base64');
const out = path.resolve(__dirname, '../../Builds');
const style = read('style.css').replace(/url\('([^']+)'\)/g, (_, file) =>
  `url('data:${file.endsWith('.ttf') ? 'font/ttf' : 'image/png'};base64,${data(file)}')`);
const documentSource = read('index.html');
const scripts = /<script defer src="([a-z]+\.js)"><\/script>/g;
const source = Array.from(documentSource.matchAll(scripts), m => read(m[1])).join('\n');
const files = new Set(Array.from(source.matchAll(/: \['([A-Za-z]+)',\d+,\d+,/g), m => m[1]));
const images = Object.fromEntries([...files].map(name => [name, data('../../Assets/Resources/Saga/'+name+'.png')]));
const script = source.replace("const artRoot = '../../Assets/Resources/Saga/';", () =>
  `const atlasUrls = new Map(Object.entries(${JSON.stringify(images)}).map(([name,base64])=>{
     const bytes = Uint8Array.from(atob(base64), c => c.charCodeAt(0));
     return [name, URL.createObjectURL(new Blob([bytes], {type:'image/png'}))];
   }));`).replace('${artRoot}${file}.png', '${atlasUrls.get(file)}');
const html = documentSource.replace('<link rel="stylesheet" href="style.css">', () => '<style>'+style+'</style>')
  .replace(scripts, '')
  .replace('</body>', () => '<script>'+script+'</script></body>');
if (html.includes('../../Assets/') || files.size!==4 || html.includes('script defer')) throw Error('Review asset references in the portable file');
fs.mkdirSync(out,{recursive:true});
fs.writeFileSync(path.join(out,'Builds16.html'), html);
