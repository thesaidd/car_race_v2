// Tek dosyalık oyun üretir: dist/index.html (çift tıklayınca açılır, sunucu gerekmez)
import { build } from 'esbuild'; import { readFile, writeFile, mkdir, stat } from 'node:fs/promises'; import { createServer } from 'node:http';
async function make() {
  const o = { bundle: true, write: false, minify: true, target: 'es2022', loader: { '.woff2': 'dataurl', '.jpg': 'dataurl', '.webp': 'dataurl', '.bin': 'binary' }, legalComments: 'none' };
  const [js, css, html] = await Promise.all([build({ ...o, entryPoints: ['src/main.js'], format: 'iife' }), build({ ...o, entryPoints: ['src/style.css'] }), readFile('src/index.html', 'utf8')]);
  const out = html.replace('/*CSS*/', () => css.outputFiles[0].text).replace('/*JS*/', () => js.outputFiles[0].text.replaceAll('</script', '<\\/script')); await mkdir('dist', { recursive: true }); await writeFile('dist/index.html', out); return out;
}
await make(); console.log('dist/index.html', ((await stat('dist/index.html')).size / 1e6).toFixed(2), 'MB');
if (process.argv.includes('--serve')) { const port = process.env.PORT || 5173; createServer(async (q, r) => { try { r.setHeader('content-type', 'text/html; charset=utf-8'); r.end(await make()); } catch (e) { r.statusCode = 500; r.end(String(e)); } }).listen(port, () => console.log(`http://localhost:${port}`)); }
