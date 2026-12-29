import test from 'node:test'; import assert from 'node:assert/strict';
import { SnowField } from '../src/snow/field.js';
const mk = (h = 0.25, o = {}) => { const f = new SnowField({ w: 12, d: 12, cell: 0.05, ...o }); f.H.fill(h); return f; };
const near = (a, b, e, m) => assert.ok(Math.abs(a - b) <= e, `${m}: ${a} ~ ${b}`);

test('bıçak karı korur, arkasını temizler ve kenarda yığın bırakır', () => {
  const f = mk(), v0 = f.volume();
  for (let z = -4; z < 4; z += 0.04) { f.blade({ x: 0, z, nx: 0, nz: 1, width: 1, step: 0.04 }); f.relax(2); }
  near(f.volume() + f.removed, v0, v0 * 1e-3, 'hacim'); assert.ok(f.height(0, 0) < 0.03, 'arka temiz ' + f.height(0, 0));
  assert.ok(f.height(0.75, 1) > 0.27, 'kenar yığını ' + f.height(0.75, 1));
});
test('açılı bıçak karı tek tarafa akıtır', () => {
  const f = mk(), a = 0.6; for (let z = -4; z < 4; z += 0.04) { f.blade({ x: 0, z, nx: Math.sin(a), nz: Math.cos(a), width: 1.4, step: 0.04 }); f.relax(2); }
  let l = 0, r = 0; for (let x = 0.6; x < 2; x += 0.05) { r += f.height(x, 1); l += f.height(-x, 1); } assert.ok(r > l * 1.15, `${r} > ${l}`);
});
test('yığın doğal açıyla durur ve sakinleşir', () => {
  const f = mk(0); f.deposit(0, 0, 1, 0.3); let k = 0; while (f.relax(4) > 0 && k++ < 3000); near(f.volume(), 1, 1e-3, 'hacim');
  assert.ok(f.height(0, 0) < 1.1 && f.height(0, 0) > 0.4, 'tepe ' + f.height(0, 0)); assert.ok(f.active.every(a => !a), 'uyudu');
});
test('duvarın içinden kar geçmez', () => {
  const f = mk(0); for (let j = 0; j < f.nz; j++) for (let i = 130; i < 136; i++) f.solid[j * f.nx + i] = 1;
  f.deposit(0, 0, 1.5, 0.4); for (let i = 0; i < 400; i++) f.relax(2); for (let c = 0; c < f.H.length; c++) if (c % f.nx >= 130) assert.equal(f.H[c], 0);
});
test('araba üstündeki kar kendiliğinden dökülmez, süpürge temizler', () => {
  const f = mk(0.2); for (let c = 0; c < f.G.length; c++) { const i = c % f.nx, j = c / f.nx | 0; if (i > 100 && i < 136 && j > 100 && j < 180) { f.G[c] = 1.2; f.obj[c] = 1; } }
  f.wakeAll(); for (let i = 0; i < 80; i++) f.relax(2); const v = f.volume(); near(v, 0.2 * f.w * f.d, 0.03, 'hacim'); near(f.H[101 + 140 * f.nx], 0.2, 0.01, 'kenar'); near(f.H[98 + 140 * f.nx], 0.2, 0.01, 'yanı');
  for (let r = 0; r < 120; r++) for (let x = -1.1; x < 1; x += 0.12) f.sweep({ x, z: -1 + (r % 10) * 0.42, nx: 1, nz: 0, width: 0.5 });
  let left = 0; for (let c = 0; c < f.H.length; c++) if (f.obj[c]) left += f.H[c]; assert.ok(left * f.cell ** 2 < 0.1, 'kalan ' + left * f.cell ** 2);
});
test('ilerleme ve kayıt', () => {
  const f = mk(); for (let j = 100; j < 140; j++) for (let i = 100; i < 140; i++) f.zone[j * f.nx + i] = 1; f.setupZones(1); f.evaluate(999); assert.equal(f.progress(1), 0);
  const s = f.snapshot(); for (let j = 100; j < 120; j++) for (let i = 100; i < 140; i++) { const c = j * f.nx + i; f.H[c] = 0; f.touch(c); } f.evaluate(999); near(f.progress(1), 0.5, 1e-6, 'yarım');
  f.restore(s); near(f.volume(), 0.25 * 144, 0.05, 'geri yükleme');
});
test('geçişler arasında kalan ince sırt kaybolur, büyük yığın kalır', () => {
  const f = mk(0); f.P.fill(1); for (let j = 0; j < f.nz; j++) { f.H[j * f.nx + 60] = 0.12; for (let i = 100; i < 140; i++) f.H[j * f.nx + i] = 0.2; } const v0 = f.volume();
  for (let i = 0; i < 180; i++) f.crumbs(1 / 60); assert.ok(f.H[120 * f.nx + 60] < 0.035); assert.ok(f.H[120 * f.nx + 120] === f.H[100 * f.nx + 120] && f.H[120 * f.nx + 120] > 0.19); near(f.volume() + f.removed, v0, 1e-3, 'hacim');
});
test('büyük alanda adım hızlı', () => {
  const f = new SnowField({ w: 240, d: 44, cell: 0.12 }); f.H.fill(0.4); const t = performance.now(); let n = 0;
  for (let x = -30; x < 30; x += 0.15, n++) { f.blade({ x, z: 0, nx: 0.86, nz: 0.5, width: 3.6, step: 0.15 }); f.relax(3); f.evaluate(); } const ms = (performance.now() - t) / n; console.log('ms/adım', ms.toFixed(2)); assert.ok(ms < 8);
});
test('eğik kesilen kenar hücre basamağı göstermez', () => {
  const a = 17 * Math.PI / 180, nx = Math.sin(a), nz = Math.cos(a), f = new SnowField({ w: 24, d: 24, cell: 0.08, pack: 0.6 }); f.H.fill(0.3);
  for (let q = -6; q < 3; q += 0.06) { f.intake({ x: nx * q, z: nz * q, nx, nz, width: 2.6, f0: -0.3, f1: 0.2 }); f.kenar(nx * q, nz * q, nx, nz, 2.6, -0.5, 0.1); f.relax(2); }
  const P = []; for (let q = -3.5; q < 1; q += 0.02) { let e = 1.06; while (f.height(nx * q + nz * e, nz * q - nx * e) < 0.15 && e < 1.7) e += 0.002; P.push(e); }
  const m = P.reduce((x, y) => x + y) / P.length, s = Math.sqrt(P.reduce((x, y) => x + (y - m) ** 2, 0) / P.length); assert.ok(s < 0.14 * f.cell, `sapma ${(s * 1000).toFixed(1)} mm`); near(m, 1.3, f.cell, 'genişlik');
});
test('başlangıç şeridi: içi açık, arkası rampa, eşyaya dokunmaz', () => {
  const f = mk(0.8); const e = 120 * f.nx + 118; f.obj[e] = 1; f.solid[e + 3] = 1; f.acik(0, 0, 0, 1, 2, -2, 3, 2); near(f.H[e], 0.8, 1e-6, 'eşya'); near(f.H[e + 3], 0.8, 1e-6, 'duvar');
  for (let z = -1.8; z < 2.9; z += 0.2) for (const x of [-0.7, 0.6]) near(f.height(x, z), 0, 0.02, `içi ${x},${z.toFixed(1)}`); let o = 0; for (let z = -2; z > -4; z -= 0.1) { const h = f.height(0.3, z); assert.ok(h >= o - 1e-6, 'rampa yükselir'); o = h; } near(o, 0.8, 0.02, 'rampa kara karışır');
  near(f.height(0, 3.2), 0.8, 1e-6, 'önü dokunulmamış'); near(f.height(3, 0), 0.8, 1e-6, 'yanı dokunulmamış'); assert.ok(f.height(1.5, 0) > 0.85, 'kenarında set');
});
