import test from 'node:test'; import assert from 'node:assert/strict';
import { SnowField } from '../src/snow/field.js';
import { hizala, serit, atis, yan, sapma } from '../src/actors/assist.js';
// 12 x 12 m alan, ortada x ∈ [-2, 2] genişliğinde kürenecek yol; kuzey-güney uzanır
const mk = (h = 0.25) => { const f = new SnowField({ w: 12, d: 12, cell: 0.05 }); f.H.fill(h); for (let c = 0; c < f.zone.length; c++) { const x = f.x0 + (c % f.nx) * f.cell; if (Math.abs(x) < 2) f.zone[c] = 1; } return { field: f, def: {} }; };
const ac = (f, x0, x1) => { for (let c = 0; c < f.H.length; c++) { const x = f.x0 + (c % f.nx) * f.cell; if (x >= x0 && x <= x1) f.H[c] = 0; } };
const derece = d => d * Math.PI / 180;

test('hizala: eksene yakın yön düzelir, uzak yön oyuncuya kalır', () => {
  const g = mk(); assert.ok(Math.abs(hizala(g, 0, 0, derece(6))) < 1e-9); assert.ok(Math.abs(hizala(g, 0, 0, derece(84)) - derece(90)) < 1e-9); assert.equal(hizala(g, 0, 0, derece(35)), derece(35));
  g.def.eksen = () => derece(30); assert.ok(Math.abs(hizala(g, 0, 0, derece(35)) - derece(30)) < 1e-9); g.def.art = 1; assert.equal(hizala(g, 0, 0, derece(33)), derece(33));
});
test('şerit: komşu şeridin kenarına kaydırır, arada kar kalmaz', () => {
  const w = 0.6, bin = 0.05, en = 0.3, ileri = [0.8, 1.2, 1.6]; // yön +z, sol = +x
  let g = mk(); ac(g.field, -2, -0.5); let d = serit(g, 0, 0, 0, w, ileri, en, bin); assert.ok(d < -0.1 && d > -0.35, `araya kar kalacak: sağa (-) kaymalı, ${d}`); assert.ok(Math.abs(-w / 2 + d - (-0.5 - bin)) < 0.09, 'kenarı azıcık biner');
  g = mk(); ac(g.field, -2, -0.05); d = serit(g, 0, 0, 0, w, ileri, en, bin); assert.ok(d > 0.1 && d < 0.32, `boşuna üst üste biniyor: sola (+) kaymalı, ${d}`);
  assert.equal(serit(mk(), 0, 0, 0, w, ileri, en, bin), 0, 'komşu şerit yoksa karışmaz');
});
test('atış: kar yolun dışına ve temizlenmemiş yana gider', () => {
  const g = mk(); assert.ok(atis(g, 1.5, 0, 0, 3.3, 0.8, [1.4, -1.4], -1.4) > 0, 'sol kenardayken sola'); assert.ok(atis(g, -1.5, 0, 0, 3.3, 0.8, [1.4, -1.4], 1.4) < 0, 'sağ kenardayken sağa');
  const f = g.field; for (let c = 0; c < f.solid.length; c++) if (f.x0 + (c % f.nx) * f.cell > 2) f.solid[c] = 1; assert.ok(atis(g, 1.0, 0, 0, 3.3, 0.8, [1.4, -1.4], 1.4) < 0, 'sol yanda duvar varsa sağa');
});
test('bıçak: kar yakın kenara dökülür', () => { const g = mk(); assert.equal(yan(g, 1.2, 0, 0, -1), 1); assert.equal(yan(g, -1.2, 0, 0, 1), -1); });
test('itmeli kürek: kar yana taşmaz, yığın adam boyu olmaz', () => {
  const kos = o => { const f = new SnowField({ w: 12, d: 12, cell: 0.05, pack: 0.6 }); f.H.fill(0.36); for (let z = -4; z < 1.5; z += 0.035) { f.blade({ x: 0, z, nx: 0, nz: 1, width: 1.1, step: 0.035, ...o }); f.relax(3); }
    let tepe = 0, tas = 0; for (const h of f.H) tepe = Math.max(tepe, h); for (let x = 0.65; x < 1.4; x += 0.05) for (let z = -3; z < 0; z += 0.05) tas += Math.max(0, f.height(x, z) - 0.36) + Math.max(0, f.height(-x, z) - 0.36); return { tepe, tas }; };
  const bos = kos({}), k = kos({ kanat: 0.5, sik: 0.02, yuk: 0.4 }); assert.ok(k.tas < bos.tas * 0.1, `yana taşan ${k.tas} < ${bos.tas}`); assert.ok(k.tepe > 0.45 && k.tepe < 0.85, `yığın ${k.tepe} m`);
});
test('kenar: çapraz açılan yolun kenarı diş diş kalmaz', () => {
  const kos = duz => { const f = new SnowField({ w: 12, d: 12, cell: 0.05, pack: 0.6 }), nx = Math.sin(derece(17)), nz = Math.cos(derece(17)), y = (q, e) => f.height(nx * q + nz * e, nz * q - nx * e); f.H.fill(0.25);
    for (let q = -4; q < 3; q += 0.035) { f.intake({ x: nx * q, z: nz * q, nx, nz, width: 0.6, f0: -0.2, f1: 0.1 }); if (duz) f.kenar(nx * q, nz * q, nx, nz, 0.6, -0.3, 0.05); f.relax(2); }
    let s = 0; for (const t of [-0.325, 0.325]) for (let q = -3; q < 1; q += 0.05) s += Math.abs(y(q + 0.05, t) - 2 * y(q, t) + y(q - 0.05, t)); return s; };
  const once = kos(false), sonra = kos(true); assert.ok(sonra < once * 0.6, `${sonra} < ${once}`);
});
test('sapma: yoldaki arabanın çevresinden dolaşır, yol boşsa karışmaz', () => {
  // 2 x 4 m kutu, merkezi (cx, 5); yarıçap kadar dışarı iter
  const dunya = cx => ({ world: { collide(x, z, r) { const ex = 1 + r - Math.abs(x - cx), ez = 2 + r - Math.abs(z - 5); if (ex <= 0 || ez <= 0) return [x, z]; return ex < ez ? [x + ex * Math.sign(x - cx || 1), z] : [x, z + ez * Math.sign(z - 5 || 1)]; } } });
  assert.equal(sapma(dunya(9), 0, 0, 0, 0.5, 8), 0, 'yol boş'); assert.equal(sapma(dunya(0), 0, 0, 0, 0.5, 2), 0, 'engel hedeften uzakta');
  assert.ok(sapma(dunya(-0.8), 0, 0, 0, 0.5, 8) > 0, 'araba sağda: sola kır'); assert.ok(sapma(dunya(0.8), 0, 0, 0, 0.5, 8) < 0, 'araba solda: sağa kır');
});
