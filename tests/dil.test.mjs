// Sözlükler: her Türkçe metnin İngilizcesi ve Almancası var mı, yer tutucular tutuyor mu?
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import EN from '../src/game/dil/en.js';
import DE from '../src/game/dil/de.js';
const kok = new URL('../src/', import.meta.url), dosyalar = (d = '') => readdirSync(new URL(d, kok), { withFileTypes: true }).flatMap(e => e.isDirectory() ? (e.name === 'assets' || e.name === 'dil' ? [] : dosyalar(d + e.name + '/')) : e.name.endsWith('.js') ? [d + e.name] : []);
const kaynak = Object.fromEntries(dosyalar().map(f => [f, readFileSync(new URL(f, kok), 'utf8')])), coz = s => s.replace(/\\(.)/g, '$1');
const yer = s => (s.match(/\{\d\}|<b>|<\/b>|<br>/g) || []).sort().join(' ');
test('iki sözlükte aynı anahtarlar var, yer tutucular eksilmemiş', () => {
  assert.deepEqual(Object.keys(EN).sort(), Object.keys(DE).sort()); assert.ok(Object.keys(EN).length > 250);
  for (const [k, v] of Object.entries(EN)) { assert.ok(v && DE[k], k); assert.equal(yer(v), yer(k), 'en: ' + k); assert.equal(yer(DE[k]), yer(k), 'de: ' + k); }
});
test('koddaki T(…) metinlerinin hepsi sözlükte', () => {
  let n = 0; for (const [f, s] of Object.entries(kaynak)) for (const m of s.matchAll(/\bT\('((?:[^'\\]|\\.)+)'/g)) { n++; assert.ok(coz(m[1]) in EN, `${f}: ${m[1]}`); } assert.ok(n > 60, n + ' metin bulundu');
});
test('veri tablolarındaki adlar ve açıklamalar sözlükte', () => { // yerler, araçlar, aletler, saatler, renkler
  let n = 0; const bak = (f, re) => { for (const m of kaynak[f].matchAll(re)) { const q = coz(m[1]); n++; assert.ok(q in EN, `${f}: ${q}`); } };
  bak('world/levels.js', /\b(?:name|sub|desc): '((?:[^'\\]|\\.)+)'/g); bak('world/sky.js', /\bname: '((?:[^'\\]|\\.)+)'/g); bak('actors/vehicles.js', /\b(?:name|tip): '((?:[^'\\]|\\.)+)'/g); bak('actors/walker.js', /\b(?:name|tip): '((?:[^'\\]|\\.)+)'/g); assert.ok(n > 60, n + ' metin bulundu');
  let z = 0; for (const m of kaynak['world/levels.js'].matchAll(/\b(?:zones|thanks): \[((?:'(?:[^'\\]|\\.)+'(?:, )?)+)\]/g)) for (const q of m[1].matchAll(/'((?:[^'\\]|\\.)+)'/g)) { z++; assert.ok(coz(q[1]) in EN, 'bölge ya da teşekkür: ' + q[1]); } assert.ok(z > 40, z + ' bölge ve teşekkür bulundu');
});
