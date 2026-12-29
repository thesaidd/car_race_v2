// node tools/simge.cjs   src/site/ikon.svg dosyasından telefon ve tarayıcı simgelerini üretir (köşeleri telefon kendisi yuvarlar)
const { chromium } = require('playwright'), fs = require('node:fs'), path = require('node:path'), K = path.resolve(__dirname, '../src/site');
(async () => {
  const b = await chromium.launch(), svg = fs.readFileSync(K + '/ikon.svg', 'utf8'), kare = svg.replace('rx="112"', 'rx="0"'); // kare: köşesiz
  for (const [ad, n, s, k] of [['ikon-192', 192, svg, 1], ['ikon-512', 512, svg, 1], ['ikon-180', 180, kare, 1], ['ikon-maske', 512, kare, 1]]) { const p = await b.newPage({ viewport: { width: n, height: n } }); await p.setContent(`<style>*{margin:0}svg{display:block;width:${n}px;height:${n}px}</style>${s}`); await p.screenshot({ path: `${K}/${ad}.png`, omitBackground: true }); await p.close(); } await b.close();
})();
