// Araçların görünen yanı: model, sürücü, hidrolikler, ışıklar. Fizik ve kar işi vehicles.js'te
import * as THREE from 'three';
import { Model, PALET } from './arac.js';
import { Human } from './human.js';
import { M } from '../world/mats.js';
import { damp } from './math.js';
import { fbm } from '../snow/noise.js';
const _b = new THREE.Color(), V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), clamp = THREE.MathUtils.clamp, PI = Math.PI;
// kalk: bıçağın kalkış yüksekliği; otur: sürücünün kalçası; ayak: [yan, y, z]; el: direksiyon yarıçapı ya da gidon tutamakları; tur: direksiyon oranı
// ase: tepe lambalarının yeri; egz: egzoz ağzı; far: gece ışığının çıktığı yer; bak: kabinden bakış eğimi
const AYAR = {
  atv: { renk: { govde: 0xb71a1c }, kalk: 0.26, otur: [0, 0.985, -0.24], ayak: [0.27, 0.36, 0.16], gidon: [[-0.29, 0.174, -0.123], [0.29, 0.174, -0.123]], ase: [-0.24, 1.42, -0.78], egz: [-0.225, 0.58, -0.9], far: [0, 0.8, 1.0], egim: 1.3 },
  traktor: { renk: {}, kalk: 0.27, otur: [0, 1.09, -0.6], ayak: [0.22, 0.72, -0.02], el: 0.185, tur: 2.2, ase: [0, 2.58, -0.98], far: [0, 1.0, 1.4], egim: 0.6 },
  pikap: { renk: { govde: 0x154c6c }, kalk: 0.4, otur: [0.42, 0.885, -0.1], ayak: [0.12, 0.66, 0.68], el: 0.185, tur: 2.6, ase: [0, 2.05, -0.15], egz: [-0.74, 0.44, -2.8], far: [0, 1.3, 3.0], egim: 1 },
  kamyon: { renk: { govde: 0xe4490c }, kalk: 0.46, otur: [0.56, 1.805, 1.62], ayak: [0.13, 1.42, 2.3], el: 0.21, tur: 3, ase: [0, 3.15, 1.75], far: [0, 2.6, 3.2], egim: 0.7 },
  genis: { renk: { govde: 0xf2ae00, yazig: 0x101214 }, kalk: 0.46, otur: [0.58, 1.825, 1.42], ayak: [0.13, 1.44, 2.1], el: 0.21, tur: 3, ase: [0, 3.2, 1.1], far: [0, 2.7, 3.2], egim: 0.7 },
  rotatif: { renk: { govde: 0xe4490c, yazig: 0x101214 }, kalk: 0.5, otur: [0.58, 1.825, 1.42], ayak: [0.13, 1.44, 2.1], el: 0.21, tur: 3, ase: [0, 3.2, 1.1], far: [0, 2.7, 3.2], egim: 0.7 },
  loder: { renk: { govde: 0xf2ae00, yazig: 0x101214 }, otur: [0, 1.805, -0.38], ayak: [0.17, 1.42, 0.28], el: 0.2, tur: 3.2, ase: [0, 3.35, -0.7], egz: [0.34, 2.85, -2.12], far: [0, 2.9, 1.0], egim: 0 },
  buzcu: { renk: { govde: 0x13588a, govde2: 0xeef1f3 }, kalk: 0.24, otur: [0, 1.225, -0.85], ayak: [0.16, 1.06, -0.36], el: 0.175, tur: 2.4, ase: [0.76, 2.1, -1.6], far: [0, 1.2, 1.9], egim: 0.5 },
  ratrak: { renk: {}, kalk: 0.42, otur: [0, 1.545, 0.02], ayak: [0.17, 1.14, 0.72], el: 0.2, tur: 1.4, ase: [0, 3.0, 0.1], far: [0, 2.8, 1.2], egim: 0.6 },
  tren: { renk: { yazig: 0xd9d0b8 }, otur: [0.64, 2.505, 4.35], ayak: [0.13, 2.08, 5.0], kol: 1, ase: [0, 4.45, 4.8], egz: [0, 3.95, -1.0], far: [0, 4.2, 6.4], egim: 0.25 },
};
const BAK = { tren: [-0.015, -0.02], atv: [0.0, 0.0], pikap: [-0.03, -0.24] }; // kabin görüşünde gözün yeri: yükseklik, ileri
const EGZ = { kamyon: [-1.0, 3.2, 0.2], genis: [0.2, 3.3, -0.55], rotatif: [0.2, 3.3, -0.55], traktor: [0.17, 1.95, 0.62], ratrak: [0.3, 2.2, -1.2] };
// Kepçedeki kar: iç kesiti doldurur, üstü yüke göre kabarır
function yigin(w) { const nx = 26, nz = 12, g = new THREE.PlaneGeometry(w, 1, nx, nz); g.rotateX(-PI / 2); g.userData = { nx, nz, w }; return g; }
export const fabrikaRengi = k => '#' + new THREE.Color(AYAR[k].renk.govde ?? PALET.govde.c).getHexString();
export class Gorunum {
  constructor(k, c, boya) {
    const a = this.a = { ...AYAR[k] }; a.egz ||= EGZ[k]; this.k = k; this.c = c; const m = this.m = new Model(k, { renk: a.renk }), d = this.d = m.d; this.kok = m.k; this.t = 0; this.fren = 0; this.sil = 0; this.sola = 0; this.wUp = 1; this.yol = [0, 0]; this.don = 0; this.fan = 0; this.bh = 0; this.donus = 0; this.fp = false;
    this.tek = m.tekerler().map(w => ({ ...w, st: c.wheels.some(q => q[4] && q[0] * w.x > 0 && Math.abs(q[2] - w.z) < 0.1) })); this.sur = m.palet(); const kol = d.kol; if (kol && d.bicak) { const b = d.bicak.position; this.ky = kol.position.y; this.kz = b.z - kol.position.z; this.by = b.y; this.bz = b.z; }
    if (k === 'loder') { this.bagla(); for (const w of this.tek) if (w.a === 'teker_a') d.govde.add(w.p); this.yk = new THREE.Mesh(yigin(c.bucket.w - 0.12), M('snow')); this.yk.castShadow = this.yk.receiveShadow = true; this.yk.visible = false; d.kova.add(this.yk); this.yq = -1; }
    if (d.gidon) d.gidon.rotation.order = 'XYZ'; this.kisi(); this.isik(0, {}); m.hidro(); if (boya) this.boya(boya);
  }
  // gövde boyası; boyanın üstündeki yazılar okunacak renge döner
  boya(c) { const q = _b.set(c || fabrikaRengi(this.k)), l = 0.2126 * q.r + 0.7152 * q.g + 0.0722 * q.b; this.m.renkle('govde', q); this.m.renkle('yazig', !c ? AYAR[this.k].renk.yazig ?? PALET.yazig.c : l > 0.3 ? 0x15181c : PALET.yazig.c); }
  // ---- sürücü
  kisi() { const o = this.rider, a = this.a, h = this.rider = new Human(); h.seat = { y: a.otur[1], fx: a.ayak[0], fy: a.ayak[1], fz: a.ayak[2] - a.otur[2] }; h.root.position.set(a.otur[0], 0, a.otur[2]); this.d.govde.add(h.root); if (o) { o.root.removeFromParent(); o.dispose(); } for (let i = 0; i < 8; i++) this.surucu(0.1, 0, 0); }
  surucu(dt, steer, geri) {
    const h = this.rider, a = this.a, g = [V(), V()], x = [V(), V()], n = this.d[a.gidon ? 'gidon' : 'direksiyon']; if (a.gidon) { n.updateMatrix(); a.gidon.forEach((p, i) => { g[i].fromArray(p).applyMatrix4(n.matrix); x[i].set(i ? -0.92 : 0.92, 0.11, 0.38).transformDirection(n.matrix); }); }
    else if (n) { const r = n.rotation.z, q = clamp(r, -0.75, 0.75) * 0.8; n.updateMatrix(); for (const i of [0, 1]) { const b = (i ? 0.12 : PI - 0.12) + q - r; g[i].set(Math.cos(b) * a.el, Math.sin(b) * a.el, -0.004).applyMatrix4(n.matrix); x[i].set(i ? -Math.sin(b) : Math.sin(b), i ? Math.cos(b) : -Math.cos(b), 0).transformDirection(n.matrix); } }
    else if (this.d.gaz) { [this.d.frenkol, this.d.gaz].forEach((n, i) => { n.updateMatrix(); g[i].set(0, 0.17, 0).applyMatrix4(n.matrix); x[i].set(i ? -1 : 1, 0, 0); }); }
    for (const p of g) p.sub(h.root.position); h.lean = this.k === 'atv' ? 0.2 : this.k === 'traktor' || this.k === 'buzcu' ? 0.12 : 0.05; this.bakis = damp(this.bakis || 0, geri ? 1.05 : steer * 0.8, 4, dt); h.pose(dt, { grips: g, axes: x, gaze: { x: this.bakis, y: 0.13 } });
  }
  goz(o) { return o.copy(this.rider.yuz(...(BAK[this.k] || [-0.015, -0.2]))); } // başın biraz gerisi: direksiyon ve eller de görünsün
  // ---- bıçak genişliği: yükseltmeyle uzar
  genis(k) {
    if (Math.abs(k - this.wUp) < 1e-3) return; this.wUp = k; const c = this.c, m = this.m, e = w => w / 2 * (k - 1); const G = (ad, w) => { if (this.d[ad]) m.genis(ad, e(w), w * 0.24, w * 0.44); }; if (c.plow) G('bicak', c.plow.w); if (c.rotary) for (const n of ['kafa', 'helezon1', 'helezon2']) G(n, c.rotary.w); if (c.bucket) { G('kova', c.bucket.w); this.yq = -1; this.yk.geometry.dispose(); this.yk.geometry = yigin(c.bucket.w * k - 0.12); } if (c.tiller) for (const n of ['freze', 'mil']) G(n, c.tiller.w); if (c.polish) G('duzen', c.polish.w);
  }
  // ---- yükleyici kolu (Z mekanizması): başlıktaki ölçülerle iki çemberin kesişimi
  bagla() { const q = this.m.h.kol; this.L = { ...q, dy: q.PIM[0] - q.P0[0], dz: q.PIM[1] - q.P0[1] }; this.L.r = Math.hypot(this.L.dy, this.L.dz); this.L.f0 = Math.atan2(this.L.dy, this.L.dz); this.L.a0 = Math.atan2(q.B[0] - q.C[0], q.B[1] - q.C[1]); this.L.b0 = Math.atan2(q.K[0] - q.B[0], q.K[1] - q.B[1]); }
  kepce(yuk, egim) { // yuk: kepçenin yerden yüksekliği, egim: + boşaltır
    const L = this.L, d = this.d, f = Math.asin(clamp((L.PIM[0] + yuk - L.P0[0]) / L.r, -1, 1)), th = f - L.f0, py = L.P0[0] + Math.sin(f) * L.r, pz = L.P0[1] + Math.cos(f) * L.r; const don = (y, z, a) => [y * Math.cos(a) + z * Math.sin(a), z * Math.cos(a) - y * Math.sin(a)]; // a>0: yukarı
    const C = don(L.C[0] - L.P0[0], L.C[1] - L.P0[1], th), cy = L.P0[0] + C[0], cz = L.P0[1] + C[1], K = don(L.K[0] - L.PIM[0], L.K[1] - L.PIM[1], -egim), ky = py + K[0], kz = pz + K[1]; const D = Math.max(Math.hypot(ky - cy, kz - cz), 1e-3), a = (L.rb * L.rb - L.l * L.l + D * D) / (2 * D), h = Math.sqrt(Math.max(0, L.rb * L.rb - a * a)), uy = (ky - cy) / D, uz = (kz - cz) / D, by = cy + uy * a - uz * h, bz = cz + uz * a + uy * h;
    d.bom.rotation.x = -th; d.kova.position.set(0, py, pz); d.kova.rotation.x = egim; d.krank.rotation.x = -(Math.atan2(by - cy, bz - cz) - L.a0) + th; d.cubuk.position.set(0, by, bz); d.cubuk.rotation.x = -Math.atan2(ky - by, kz - bz); this.kz_ = pz;
  }
  kar(q) { // q: doluluk 0..1
    this.yk.visible = q > 0.01; if (!this.yk.visible || Math.abs(q - this.yq) < 0.012) return; this.yq = q; const g = this.yk.geometry, { nx, nz, w } = g.userData, p = g.attributes.position; // iç kesit (z, y; pime göre): dudaktan sırta
    const R = [[1.38, -0.30], [1.05, -0.315], [0.78, -0.32], [0.46, -0.30], [0.24, -0.17], [0.19, 0.08], [0.23, 0.38], [0.39, 0.66], [0.6, 0.8]], taban = z => { for (let i = 1; i < 5; i++) if (z >= R[i][0]) { const a = R[i - 1], b = R[i], t = (z - b[0]) / (a[0] - b[0]); return b[1] + (a[1] - b[1]) * t; } return -0.17; }; const ust = -0.24 + 0.95 * q, on = 0.62 + 0.7 * Math.min(1, q * 1.5);
    for (let j = 0, i = 0; j <= nz; j++) for (let k = 0; k <= nx; k++, i++) { const u = k / nx * 2 - 1, v = j / nz, arka = 0.2 + 0.32 * clamp((ust - 0.1) / 0.6, 0, 1) ** 2, z = arka + (on - arka) * v, e = 1 - Math.abs(u) ** 8 * 0.35; const y = (ust - (v ** 1.6) * (ust - taban(z)) + 0.1 * q * Math.sin(PI * v) * (1 - u * u)) * 1 + (fbm(u * w * 0.8 + 3, z * 1.6 + 7, 3) - 0.5) * 0.12 * q * Math.sin(PI * Math.min(1, v * 1.15)) ; p.setXYZ(i, u * w / 2, Math.max(taban(z) + 0.004, taban(z) + (y - taban(z)) * e), z); } p.needsUpdate = true; g.computeVertexNormals();
  }
  // ---- ışıklar: karanlıkta farlar açılır, frende ve geride lambalar yanar, tepe lambası döner
  isik(gece, s) {
    const m = this.m, g = gece >= 0.3, w = this.t * 5.2, d = x => Math.max(0, Math.cos(x)) ** 7, kis = s.calis === false ? 0 : 1; m.yak('far', g ? 1 : 0.1); m.yak('gunduz', g ? 0.8 : 0.45); m.yak('islamba', g ? 0.9 : 0.02); const f = this.fren > 0.05 ? 2.6 * this.fren : 0; m.yak('stop', Math.max(g ? 0.75 : 0.1, f)); m.yak('fren', Math.max(g ? 0.5 : 0.06, f)); m.yak('geri', s.geri ? 2.4 : 0.02); m.yak('sinyal', s.geri && Math.sin(this.t * 7.5) > 0 ? 2.6 : 0.04); m.yak('gosterge', g ? 2 : 0.8); m.yak('ekran', g ? 1.4 : 0.9);
    this.par = [d(w), d(w + PI)]; m.yak('tepe', 0.05 + 1.5 * this.par[0] * kis); m.yak('tepe2', 0.05 + 1.5 * this.par[1] * kis);
  }
  // ---- her adım. s: hareketin özeti (vehicles.js doldurur)
  kare(dt, s) {
    const d = this.d, c = this.c, k = this.k, m = this.m; this.t += dt; m.zemin(s.y); for (const w of this.tek) { w.s.rotation.x += s.moved / w.rad; if (w.st && k !== 'loder') w.p.rotation.y = s.steer; }
    this.don = damp(this.don, s.steer, 9, dt); if (d.direksiyon) d.direksiyon.rotation.z = -this.don * (this.a.tur || 2.4); if (d.gidon) d.gidon.rotation.y = this.don * 0.75;
    if (d.gaz) { d.gaz.rotation.x = -0.25 + 0.55 * clamp(s.th, 0, 1); d.frenkol.rotation.x = -0.25 + 0.45 * this.fren; }
    const y = this.a.kalk * s.lift; if (this.kz) { const a = Math.asin(clamp(y / this.kz, -0.95, 0.95)); d.kol.rotation.x = -a; d.bicak.position.set(0, this.by + y, this.bz - this.kz * (1 - Math.cos(a))); d.bicak.rotation.set(-s.lift * 0.1, s.ang, 0, 'YXZ'); }
    if (c.rotary) { d.kafa.position.y = y; d.kol.rotation.x = -Math.asin(clamp(y / 0.72, 0, 0.9)); d.baca.rotation.y = s.chute; this.pw = damp(this.pw || 0, s.calis2 ? 1 : 0, 3, dt); d.helezon1.rotation.x += dt * 9 * this.pw; d.helezon2.rotation.x -= dt * 9 * this.pw; d.pervane.rotation.z += dt * 26 * this.pw; }
    if (d.duzen) { d.duzen.position.y = y; this.pw = damp(this.pw || 0, s.calis2 ? 1 : 0, 3, dt); d.yanfirca.rotation.y += dt * 9 * this.pw; }
    if (d.freze) { const e = 0.34 * s.lift; d.freze.position.y = e; d.freze.rotation.x = e * 0.25; d.mil.rotation.x += dt * (s.calis2 ? 15 : 0); }
    if (d.firca) d.firca.rotation.x -= dt * (s.calis2 ? 17 : 0); if (d.disk) d.disk.rotation.y += dt * (s.calis2 ? 12 : 0);
    if (this.sur) { const w = s.donus * 1.35; this.yol[0] += s.moved - w; this.yol[1] += s.moved + w; this.sur(0, this.yol[0]); this.sur(1, this.yol[1]); for (const t of this.tek) t.s.rotation.x += (t.x > 0 ? -w : w) / t.rad; }
    if (d.fan) { d.fan.rotation.y += dt * 14; d.fan2.rotation.y += dt * 14; }
    if (k === 'loder') { const r = -this.don * 0.72, z = this.L.mafsal; d.govde.rotation.y = r; d.govde.position.set(-z * Math.sin(r), 0, z * (1 - Math.cos(r))); this.kepce(s.bh, s.egim); }
    // silecekler yağışta çalışır
    if (d.sil1) { this.sil = s.yagis > 0.12 || this.sil > 0.02 ? (this.sil + dt * (0.45 + Math.min(0.5, s.yagis))) % 1 : 0; const q = 0.5 - 0.5 * Math.cos(this.sil * PI * 2), yon = SIL[k] || [0, 0]; d.sil1.rotation.z = q * yon[0]; if (d.sil2) d.sil2.rotation.z = q * yon[1]; }
    { const q = m.U.uKir.value, hiz = Math.abs(s.moved) / Math.max(dt, 1e-3); q.z = clamp(q.z + dt * (Math.max(0, s.yagis - 0.15) * 0.014 + (s.calis2 || s.lift < 0.5 ? 0.0012 : 0) - (q.z > 0.2 ? Math.max(0, hiz - 1.5) * 0.0022 : 0)), 0.12, 0.8); } // yağış aracın üstünü örter, hız uçurur
    this.fren = damp(this.fren, s.fren ? 1 : 0, 12, dt); this.isik(s.gece, s); this.surucu(dt, s.steer, s.geri); m.hidro(); this.rider.lamba.visible = false; this.rider.kar.value = this.k === 'atv' || this.k === 'traktor' || this.k === 'buzcu' ? 0.12 + s.yagis * 0.5 : 0.05;
  }
  govde(x, y, z, r) { const g = this.d.govde; g.position.y = y; g.rotation.x = x; g.rotation.z = z; }
  ic(fp) { if (fp === this.fp) return; this.fp = fp; this.m.saydam(fp ? 0.25 : 1); this.rider.head.visible = !fp; this.rider.kes.value = fp ? 0.42 : 0; }
  dispose() { this.rider.dispose(); this.yk?.geometry.dispose(); this.m.dispose(); }
}
const SIL = { pikap: [-1.35, -1.35], kamyon: [-1.35, -1.35], genis: [-1.3, -1.3], rotatif: [-1.3, -1.3], loder: [-0.95, 0], ratrak: [-0.9, 0], tren: [-0.85, 0.85] };
