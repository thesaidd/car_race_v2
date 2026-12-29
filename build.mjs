// node build.mjs                  tek dosyalık oyun: dist/index.html (çift tıklayınca açılır, sunucu gerekmez)
// node build.mjs --site <klasör>  aynı oyun, web sitesi için ayrı dosyalara bölünmüş: yükleme çubuğu, çevrimdışı açılma, telefona kurma. Adres package.json'daki homepage
// node build.mjs --serve          her yenilemede yeniden derleyen sunucu
import { build } from 'esbuild'; import { readFile, writeFile, mkdir, stat, rm, copyFile, readdir } from 'node:fs/promises'; import { createServer } from 'node:http'; import { createHash } from 'node:crypto'; import path from 'node:path';
const ORTAK = { bundle: true, write: false, minify: true, target: 'es2022', legalComments: 'none' }, tur = t => ({ '.woff2': t, '.jpg': t, '.webp': t, '.bin': t === 'dataurl' ? 'binary' : t }), kacir = s => s.replaceAll('</script', '<\\/script');
async function make() {
  const o = { ...ORTAK, loader: tur('dataurl') };
  const [js, css, html] = await Promise.all([build({ ...o, entryPoints: ['src/main.js'], format: 'iife' }), build({ ...o, entryPoints: ['src/style.css'] }), readFile('src/index.html', 'utf8')]);
  const out = html.replace('/*CSS*/', () => css.outputFiles[0].text).replace('/*JS*/', () => kacir(js.outputFiles[0].text)); await mkdir('dist', { recursive: true }); await writeFile('dist/index.html', out); return out;
}
async function site(dir) {
  const url = JSON.parse(await readFile('package.json', 'utf8')).homepage, kok = path.resolve(dir), o = { ...ORTAK, loader: tur('file'), outdir: kok, publicPath: '.', entryNames: '[name]-[hash]', assetNames: '[name]-[hash]' };
  const [js, css, html, ac, sw] = await Promise.all([build({ ...o, entryPoints: { oyun: 'src/main.js' }, format: 'iife', define: { SITE_GERI: '"../#games"' } }), build({ ...o, entryPoints: ['src/style.css'] }), ...['index.html', 'acilis.js', 'sw.js'].map(f => readFile('src/site/' + f, 'utf8'))]);
  const cikti = new Map([...js.outputFiles, ...css.outputFiles].map(f => [path.relative(kok, f.path), f.contents])), stil = [...cikti.keys()].find(f => f.endsWith('.css')), kod = [...cikti.keys()].find(f => f.endsWith('.js')), stilMetni = new TextDecoder().decode(cikti.get(stil)); cikti.delete(stil);
  // açılışta beklenenler: kod, modeller ve karakter dokuları. Kapak resimleriyle yazı tipi gerektikçe iner
  const once = [kod, ...[...cikti.keys()].filter(f => /\.(bin|webp)$/.test(f))].map(f => ['./' + f, cikti.get(f).length]), sabit = (await readdir('src/site')).filter(f => /\.(png|jpg|svg|webp)$/.test(f));
  const acilis = (await build({ stdin: { contents: ac.replace('__DOSYALAR__', JSON.stringify(once)) }, ...ORTAK, bundle: false })).outputFiles[0].text;
  const sayfa = html.replaceAll('%URL%', url).replace('/*CSS*/', () => stilMetni).replace('/*ACILIS*/', () => kacir(acilis)), m = { name: 'Lapa Lapa', short_name: 'Lapa Lapa', description: 'Rahatlatıcı, gerçekçi üç boyutlu kar küreme oyunu.', lang: 'tr', id: './', start_url: './', scope: './', display: 'fullscreen', display_override: ['fullscreen', 'standalone'], orientation: 'any', background_color: '#1a2a44', theme_color: '#16233a', categories: ['games'], icons: [{ src: './ikon-192.png', sizes: '192x192', type: 'image/png' }, { src: './ikon-512.png', sizes: '512x512', type: 'image/png' }, { src: './ikon-maske.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' }] };
  const sakla = [...cikti.keys(), 'manifest.webmanifest', 'ikon.svg', 'ikon-192.png'].map(f => './' + f), surum = createHash('sha256').update(sayfa + sakla.join()).digest('hex').slice(0, 10); cikti.set('index.html', sayfa); cikti.set('manifest.webmanifest', JSON.stringify(m, null, 1)); cikti.set('sw.js', sw.replace('__SURUM__', surum).replace('__DOSYALAR__', JSON.stringify(sakla)));
  await mkdir(kok, { recursive: true }); const liste = path.join(kok, 'dosyalar.json'), eski = JSON.parse(await readFile(liste, 'utf8').catch(() => '[]')), yeni = [...cikti.keys(), ...sabit].sort(); // yalnız bu betiğin önceki sürümde yazdığı dosyalar silinir
  for (const f of eski) if (!yeni.includes(f) && f === path.basename(f)) await rm(path.join(kok, f), { force: true }); for (const [f, v] of cikti) await writeFile(path.join(kok, f), v); for (const f of sabit) await copyFile('src/site/' + f, path.join(kok, f)); await writeFile(liste, JSON.stringify(yeni, null, 1) + '\n');
  let boy = 0; for (const f of yeni) boy += (await stat(path.join(kok, f))).size; console.log(`${dir}: ${yeni.length} dosya, ${(boy / 1e6).toFixed(2)} MB, açılışta ${(once.reduce((a, d) => a + d[1], 0) / 1e6).toFixed(2)} MB, sürüm ${surum}`);
}
const i = process.argv.indexOf('--site');
if (i > 0) { if (!process.argv[i + 1]) throw new Error('kullanım: node build.mjs --site <klasör>'); await site(process.argv[i + 1]); }
else {
  await make(); console.log('dist/index.html', ((await stat('dist/index.html')).size / 1e6).toFixed(2), 'MB');
  if (process.argv.includes('--serve')) { const port = process.env.PORT || 5173; createServer(async (q, r) => { try { r.setHeader('content-type', 'text/html; charset=utf-8'); r.end(await make()); } catch (e) { r.statusCode = 500; r.end(String(e)); } }).listen(port, () => console.log(`http://localhost:${port}`)); }
}
