import {access, cp, mkdir, readFile, writeFile} from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const project = fileURLToPath(new URL('../', import.meta.url));
const build = path.join(project,'Builds','Web');
const docs = path.resolve(project,'..','docs');
for (const file of ['index.html','Build/Web.loader.js','Build/Web.framework.js','Build/Web.data','Build/Web.wasm'])
  await access(path.join(build,file));
const index = await readFile(path.join(build,'index.html'),'utf8');
if (!index.includes('Build') || !index.includes('TemplateData/style.css'))
  throw new Error('Unexpected Unity Web template');
await mkdir(docs,{recursive:true});
await cp(build,docs,{recursive:true});
await writeFile(path.join(docs,'.nojekyll'),'');
await writeFile(path.join(docs,'index.html'),index
  .replace('lang="en-us"','lang="ko"')
  .replace('<title>Unity Web Player | OutpostZero</title>','<title>OutpostZero</title>')
  .replace('</head>','  <link rel="stylesheet" href="TemplateData/outpost.css">\n  </head>'));
await writeFile(path.join(docs,'TemplateData','outpost.css'),
  'body { background: #101410; color: #edf0e9; }\n' +
  '#unity-container.unity-desktop #unity-fullscreen-container:not(:fullscreen) {\n' +
  '  width: min(100vw, calc((100dvh - 38px) * 1.6), 1600px) !important;\n' +
  '  height: auto !important;\n  aspect-ratio: 8 / 5;\n}\n' +
  '#unity-logo-title-footer { filter: invert(1); }\n');
console.log('Prepared GitHub Pages files in '+docs);
