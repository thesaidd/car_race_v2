// Oyundan resim çeker (önce node build.mjs):
//   node tools/kapak.cjs [yer …]    yer kartlarının resimleri → src/assets/thumbs
//   node tools/kapak.cjs tanitim    paylaşım görseli ve sitedeki kartın resmi → src/site/paylas.jpg, src/site/kapak.webp
// ADAY=klasör verilirse asıl resimlere dokunmaz; AC="az,el,uzaklık,ileri,yukarı,fov;…" açılarının her birini oraya yazar
const { chromium } = require('playwright'), fs = require('node:fs'), path = require('node:path'), KOK = path.resolve(__dirname, '..');
// arac, saat, sn: kaç saniye sürülür; yon: başlangıç yönü, yer: başlangıç yeri; ac: aracın önüne göre yatay açı (0 ön, π arka), dikey açı, uzaklık, bakılan noktanın ileri ve yukarı payı, görüş açısı, aracın kadrajda sağa kayması
const KART = [608, 384, 'jpeg', 0.84], YER = {
  mahalle: { arac: 'pikap', saat: 'sabah', sn: 5, ac: [0.6, 0.2, 9, 0.6, 0.9, 32] }, otopark: { arac: 'loder', saat: 'gece', sn: 4, ac: [-0.6, 0.2, 11.5, 0.6, 1.3, 32] }, dag: { arac: 'rotatif', saat: 'sabah', sn: 6, ac: [-0.7, 0.2, 14, 1, 1.9, 34] },
  gol: { arac: 'buzcu', saat: 'aksam', sn: 6, ac: [2.4, 0.3, 10, -0.4, 0.8, 32] }, tren: { arac: 'tren', saat: 'ogle', sn: 7, ac: [0.6, 0.3, 24, -1, 1.6, 34] }, hava: { arac: 'genis', saat: 'aksam', sn: 6, ac: [-0.7, 0.2, 15, 1, 1.9, 34] }, kayak: { arac: 'ratrak', saat: 'aksam', sn: 6, ac: [2.5, 0.33, 17, -2, 0.7, 32] },
  sanat: { arac: 'atv', saat: 'aksam', yer: [0, 13.5], sn: 1.6, desen: 1, ac: [0.15, 0.6, 41, -14, 0, 34] }, // desen: şeklin içi önceden kürenmiş
  tanitim: { bolum: 'mahalle', arac: 'pikap', saat: 'aksam', sn: 5, ac: [0.62, 0.13, 10, 0.6, 1.5, 36, 2.3], dosya: [['../../site/paylas', 1200, 630, 'jpeg', 0.86, 'yazi'], ['../../site/kapak', 1200, 640, 'webp', 0.8, '', [0.6, 0.13, 9.6, 0.4, 1.2, 36, 0.5]]] },
};
(async () => {
  const L = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(YER).filter(k => k !== 'tanitim'), aday = process.env.ADAY, b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  for (const k of L) {
    const y = YER[k], D = y.dosya || [[k, ...KART]], [, W, H] = D[0], p = await b.newPage({ viewport: { width: W, height: H }, deviceScaleFactor: W > 1000 ? 1.5 : 2 }); p.setDefaultTimeout(170000); p.on('pageerror', e => { console.log('HATA', e.message); process.exitCode = 1; }); await p.goto('file://' + path.join(KOK, 'dist/index.html') + '#debug-nomenu'); await p.waitForFunction('window.game');
    await p.evaluate(async ([k, y]) => {
      const g = game; g.manual = 1; g.save.set.q = 'yuksek'; g.save.kisi = 'erkek'; g.save.coat = '#b3341f'; g.kisi(); g.quality(); g.renderer.compileAsync = async () => {}; document.getElementById('ui').style.display = document.getElementById('wipe').style.display = 'none';
      await g.play(k, { mode: 'gorev', depth: y.kar ?? 1, time: y.saat, shape: 'kalp' }); if (y.arac) { if (!g.def.actors.includes(y.arac)) g.def.actors.push(y.arac); g.choose(y.arac); } if (y.yer) g.actor.place(y.yer[0], y.yer[1], y.yon ?? 0);
      if (y.desen) { const f = g.field, P = new Float32Array(f.H.length); for (let c = 0; c < P.length; c++) if (f.zone[c] === 1) P[c] = 1; const kat = s => { const Q = new Float32Array(P.length); for (let c = 0; c < P.length; c++) { const x = c % f.nx, z = c / f.nx | 0; let t = 0, n = 0; for (let j = -s; j <= s; j++) for (let i = -s; i <= s; i++) { const X = x + i, Z = z + j; if (X < 0 || Z < 0 || X >= f.nx || Z >= f.nz) continue; t += P[Z * f.nx + X]; n++; } Q[c] = t / n; } return Q; }, a = kat(1), b = kat(5); for (let c = 0; c < P.length; c++) { const h = f.H[c]; f.H[c] = h * (1 - Math.min(1, Math.max(0, a[c] * 1.5 - 0.25))) + (P[c] ? 0 : b[c] * 0.3 * (1 + 0.3 * Math.sin(c % f.nx * 0.31) * Math.cos((c / f.nx | 0) * 0.27))); f.touch(c); } }
      g.hint = 0; const R = y.rota ? y.rota.slice() : [[y.sn, 0, 1]]; for (const [sn, x, i] of R) { g.bot = () => ({ x, y: i, use: true, run: false, left: 0, right: 0 }); for (let n = 0; n < sn * 60; n++) { g.tick(1 / 60); if (n > sn * 60 - 90) g.follow(1 / 60); } } g.bot = null;
    }, [y.bolum || k, y]);
    const A = process.env.AC ? process.env.AC.split(';').map(q => q.split(',').map(Number)) : [y.ac]; let i = 0;
    for (const ac of A) { for (const [ad, W, H, tur, nit, yazi, aci] of aday ? D.slice(0, 1) : D) {
      await p.setViewportSize({ width: W, height: H });
      const im = await p.evaluate(async ([ac, W, H, tur, nit, yazi]) => {
        const [az, el, R, ile, yuk, fov, yan = 0] = ac, g = game, a = g.actor, h = a.heading, T = g.camT.set(a.pos.x + Math.sin(h) * ile - Math.cos(h + az) * yan, (a.y ?? a.pos.y) + yuk, a.pos.z + Math.cos(h) * ile + Math.sin(h + az) * yan); g.resize(); g.camPos.set(T.x + Math.sin(h + az) * Math.cos(el) * R, T.y + Math.sin(el) * R, T.z + Math.cos(h + az) * Math.cos(el) * R); g.camera.fov = fov; g.camera.updateProjectionMatrix(); g.draw(0.016); g.draw(0.016);
        const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; g.draw(0.001); x.drawImage(g.renderer.domElement, 0, 0, W, H);
        if (yazi) { const d = x.createLinearGradient(0, 0, W * 0.72, 0); d.addColorStop(0, 'rgba(9,16,32,.66)'); d.addColorStop(1, 'rgba(9,16,32,0)'); x.fillStyle = d; x.fillRect(0, 0, W, H); await document.fonts.load('850 150px Figtree'); x.font = `850 ${H * 0.235}px ${getComputedStyle(document.body).fontFamily}`; x.letterSpacing = `${-H * 0.0115}px`; x.fillStyle = '#fff'; x.textBaseline = 'alphabetic'; x.fillText('Lapa', W * 0.055, H * 0.7); x.fillText('Lapa', W * 0.055, H * 0.9); }
        return c.toDataURL('image/' + tur, nit);
      }, [aci || ac, W, H, tur, nit, yazi]);
      const f = (aday ? path.join(aday, `${k}_${i}`) : path.join(KOK, 'src/assets/thumbs', ad)) + '.' + (tur === 'jpeg' ? 'jpg' : tur); fs.writeFileSync(f, Buffer.from(im.split(',')[1], 'base64')); console.log(f, (fs.statSync(f).size / 1024).toFixed(0) + ' KB');
    } i++; } await p.close();
  } await b.close();
})().catch(e => { console.log(e.message); process.exit(1); });
