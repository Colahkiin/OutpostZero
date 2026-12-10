import {access, cp, mkdir, readFile, writeFile} from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const project = fileURLToPath(new URL('../', import.meta.url));
const build = path.join(project,'Builds','Web');
const docs = path.resolve(project,'..','docs');
for (const file of ['index.html','Build/Web.loader.js','Build/Web.framework.js','Build/Web.data','Build/Web.wasm'])
  await access(path.join(build,file));
const saveControls = '<button type="button" id="outpost-import" disabled>저장 파일 불러오기</button>' +
  '<input id="outpost-save-file" type="file" accept=".json,application/json" hidden>';
const saveHandler = `
  const input = document.getElementById('outpost-save-file');
  const importButton = document.getElementById('outpost-import');
  importButton.disabled = false;
  importButton.onclick = () => input.click();
  input.onchange = async () => {
    const file = input.files[0];
    input.value = '';
    if (!file) return;
    if (!window.confirm('저장을 불러오면 현재 진행이 덮어써져요. 계속할까요?')) return;
    try {
      unityInstance.SendMessage('OutpostZero', 'ImportSaveFile', await file.text());
      canvas.focus();
    } catch {
      window.alert('저장 파일을 읽지 못했어요');
    }
  };
`;
const index = await readFile(path.join(build,'index.html'),'utf8');
if (!index.includes('Build') || !index.includes('TemplateData/style.css'))
  throw new Error('Unexpected Unity Web template');
await mkdir(docs,{recursive:true});
await cp(build,docs,{recursive:true});
await writeFile(path.join(docs,'.nojekyll'),'');
await writeFile(path.join(docs,'index.html'),index
  .replace('lang="en-us"','lang="ko"')
  .replace('<title>Unity Web Player | OutpostZero</title>','<title>OutpostZero</title>')
  .replace('<div id="unity-build-title">OutpostZero</div>', '<div id="unity-build-title">OutpostZero</div>' + saveControls)
  .replace('.then((unityInstance) => {', '.then((unityInstance) => {' + saveHandler)
  .replace('</head>','  <link rel="stylesheet" href="TemplateData/outpost.css">\n  </head>'));
await writeFile(path.join(docs,'TemplateData','outpost.css'),
  ':root { --outpost-footer: clamp(38px, 4.8dvh, 70px); }\nbody { background: #101410; color: #edf0e9; }\n' +
  '#unity-container.unity-desktop #unity-fullscreen-container:not(:fullscreen) {\n' +
  '  width: min(100vw, calc((100dvh - var(--outpost-footer)) * 1.6)) !important;\n' +
  '  height: auto !important;\n  aspect-ratio: 8 / 5;\n}\n' +
  '#unity-footer { height: var(--outpost-footer); }\n#unity-logo-title-footer { filter: invert(1); }\n' +
  '#outpost-import { float: right; margin: 6px 12px 0 0; }\n' +
  '.unity-mobile #unity-footer { display: block; position: fixed; top: 0; right: 0; height: 0; z-index: 2; }\n' +
  '.unity-mobile #unity-logo-title-footer, .unity-mobile #unity-build-title, .unity-mobile #unity-fullscreen-button { display: none; }\n' +
  '.unity-mobile #outpost-import { position: fixed; bottom: 0; left: 4px; font-size: 11px; }\n');
console.log('Prepared GitHub Pages files in '+docs);
