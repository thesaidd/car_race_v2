import { angDiff } from './math.js';
// Oyuncunun yerine küçük kararlar: düz şerit, karın atılacağı yan
const PI = Math.PI;
/** Yol ya da ızgara eksenine çok yakın bir yönü tam eksene oturtur (düz şeritler için). */
export function hizala(g, x, z, h, lim = 0.2) { if (g.def.art) return h; const b = g.def.eksen ? g.def.eksen(x, z) : 0, d = angDiff(h, b + Math.round((h - b) / (PI / 2)) * PI / 2); return Math.abs(d) < lim ? h + d : h; }
/** Buraya kar düşerse ne olur? 1: kenar, iyi. Eksi: yeni iş çıkar ya da duvara çarpar. */
export function dusus(g, x, z, r = 0.8) {
  const f = g.field; let s = 0; for (let i = 0; i < 7; i++) { const q = i * 1.047, c = f.at(x + (i ? Math.cos(q) * r : 0), z + (i ? Math.sin(q) * r : 0)); if (c < 0) s += 0.7; else if (f.solid[c]) s -= 0.7; else if (f.obj[c]) s -= 1.4; else if (f.zone[c]) s -= f.H[c] < 0.02 ? 1.3 : 0.6; else s += 1 - Math.min(0.4, f.H[c] * 0.2); } return s / 7;
}
/** Bölgenin kenarına uzaklık (duvar varsa sonuç büyük). */
export function kenar(g, x, z, a, max = 14) { const f = g.field; for (let d = 0.5; d < max; d += 0.5) { const c = f.at(x + Math.sin(a) * d, z + Math.cos(a) * d); if (c < 0) return d; if (f.solid[c] || f.obj[c]) return max; if (!f.zone[c]) return d; } return max; }
/** h yönüne göre en uygun atış açısı; eski: şimdiki açı (kararsız gidip gelmesin diye kayırılır). */
export function atis(g, x, z, h, D, r, acilar, eski) {
  let en = eski, es = -9; for (const a of acilar) { const q = h + a, sx = Math.sin(q), sz = Math.cos(q), s = dusus(g, x + sx * D, z + sz * D, r) + 0.35 * dusus(g, x + sx * D * 0.65, z + sz * D * 0.65, r) - Math.abs(Math.abs(a) - 1.4) * 0.2 - 0.03 * kenar(g, x, z, q) + (Math.abs(a - eski) < 0.01 ? 0.25 : 0); if (s > es) { es = s; en = a; } } return en;
}
/** Bıçak karı hangi yana döksün? 1: sol, -1: sağ */
export function yan(g, x, z, h, eski) {
  const f = g.field, m = s => { const a = h + s * PI / 2; let c = 0; for (let d = 1; d <= 3; d += 0.5) { const q = f.at(x + Math.sin(a) * d, z + Math.cos(a) * d); if (q >= 0 && f.zone[q] && f.H[q] < 0.02) c += 0.2; } return kenar(g, x, z, a) * 0.09 + c * 0.5 - (s === eski ? 0.18 : 0); }; return m(1) <= m(-1) ? 1 : -1;
}
/** Yandaki temiz şeridin kenarına uymak için ne kadar sola (+) / sağa (-) kaymalı? Arada ince kar şeridi kalmaz, boşuna üst üste binmez. */
export function serit(g, x, z, h, w, ileri, en, bin) {
  const f = g.field, sx = Math.sin(h), sz = Math.cos(h), n = 7, S = (w / 2 + en) / n, a = []; for (let i = -n; i <= n; i++) { let k = 0, m = 0; for (const r of ileri) { const u = i * S, c = f.at(x + sx * r + sz * u, z + sz * r - sx * u); if (c < 0 || f.solid[c]) continue; m++; if (f.H[c] > 0.03 && !f.obj[c]) k++; } a.push(m ? k / m : 0); }
  let en1 = 9; for (let i = 1; i < a.length; i++) { const p = a[i - 1] > 0.5, q = a[i] > 0.5; if (p === q) continue; const e = (i - n - 0.5) * S, d = q ? e - bin + w / 2 : e + bin - w / 2; if (Math.abs(d) < Math.abs(en1)) en1 = d; } return Math.abs(en1) <= en ? en1 : 0;
}
/** "Oraya git" derken yolda araba ya da duvar varsa en yakın boş yöne kaç radyan kırmalı? Hedefin kendisi engelin içindeyse karışmaz. */
export function sapma(g, x, z, h, r, uz, eski = 0) {
  const W = g.world, dolu = (X, Z) => { const [a, b] = W.collide(X, Z, r); return Math.abs(a - X) + Math.abs(b - Z) > 0.03; }; const bos = a => { const sx = Math.sin(a), sz = Math.cos(a), s = Math.max(0.25, r * 0.6); for (let d = s; d < uz; d += s) if (dolu(x + sx * d, z + sz * d)) return d - s; return uz; };
  if (bos(h) >= uz) return 0; let en = 0, es = -9; for (const k of [0, 0.22, 0.45, 0.7, 1, 1.35]) for (const q of k ? [k, -k] : [0]) { const s = bos(h + q) / uz - k * 0.3 + (q * eski > 0 ? 0.15 : 0); if (s > es) { es = s; en = q; } } return en;
}
