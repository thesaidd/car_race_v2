// Alet ve araç simgelerini gerçek modellerden çeker: src/assets/ikon.webp + src/assets/ikon.json
// node build.mjs && node tools/ikon.cjs && node build.mjs   (modeller değişince yeniden çalıştır)
const { chromium } = require('playwright'), fs = require('node:fs'), path = require('node:path'), kok = path.resolve(__dirname, '..');
(async () => {
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), p = await b.newPage({ viewport: { width: 200, height: 120 } }); p.on('pageerror', e => { console.error(e.message); process.exitCode = 1; });
  await p.goto('file://' + path.join(kok, 'dist/index.html') + '#debug-nomenu'); await p.waitForFunction('window.game');
  const r = await p.evaluate(async () => {
    const g = game; g.manual = 1; g.save.set.q = 'dusuk'; g.quality(); g.save.up = Object.fromEntries(Object.keys(g.save.up || {}).map(k => [k, 0])); g.renderer.compileAsync = async () => {}; g.makeIcons = () => {}; await g.play('ev', { mode: 'huzur', depth: 0.1, time: 'ogle' }); delete g.makeIcons; g.icons = {}; const L = g.aletler(); g.makeIcons(L, true);
    const W = 176, H = 132, K = 6, cv = document.createElement('canvas'); cv.width = W * K; cv.height = H * Math.ceil(L.length / K); const c = cv.getContext('2d'); for (let i = 0; i < L.length; i++) { const im = new Image(); im.src = g.icons[L[i]]; await im.decode(); c.drawImage(im, (i % K) * W, Math.floor(i / K) * H); } return { L, u: cv.toDataURL('image/webp', 0.86) };
  });
  fs.writeFileSync(path.join(kok, 'src/assets/ikon.webp'), Buffer.from(r.u.split(',')[1], 'base64')); fs.writeFileSync(path.join(kok, 'src/assets/ikon.json'), JSON.stringify({ w: 176, h: 132, k: 6, ad: r.L }) + '\n'); console.log(r.L.length, 'simge,', (fs.statSync(path.join(kok, 'src/assets/ikon.webp')).size / 1024).toFixed(0), 'KB'); await b.close();
})().catch(e => { console.error(e); process.exit(1); });
