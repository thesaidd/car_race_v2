// Fotoğraf modu: oyun durur, kamera karakterin çevresinde serbest döner, kare yüksek çözünürlükte çekilir
import * as THREE from 'three';
import { Yorunge } from './yorunge.js';
import { damp } from '../actors/math.js';
import { T as M } from './dil.js';
const clamp = THREE.MathUtils.clamp, blob = c => new Promise((ok, no) => c.toBlob(b => b ? ok(b) : no(new Error('bos')), 'image/jpeg', 0.92));
export class Foto {
  constructor(g) { this.g = g; this.y = new Yorunge(g.cv, () => g.state === 'foto' && !this.url); this.y.pS = [-0.12, 1.45]; }
  ac() {
    this.izin ||= window.claude?.use?.('downloads').then(d => { this.indir = d; }, () => {}); // Claude sayfasında bağlantıyla indirme kapalıdır, kayıt onun kendi yolundan geçer
    const g = this.g, a = g.actor, Y = this.y; this.don = [g.state, g.ui.cur]; g.state = 'foto'; if (a.isWalker) a.h.head.visible = true; else a.gor.ic(false); const b = a.isWalker ? 1.75 : a.cam.h; Y.h.set(a.pos.x, a.pos.y + (a.isWalker ? 1.02 : b * 0.42), a.pos.z); const d = g.camPos.clone().sub(Y.h), r = d.length(); Y.yaw = Math.atan2(d.x, d.z); Y.pitch = clamp(Math.asin(d.y / Math.max(r, 0.1)), 0.04, 0.7); Y.rS = a.isWalker ? [1.25, 24] : [a.radius * 2 + 0.6, 60]; const v = g.camera.aspect < 1 ? 1.35 : 1; Y.rT = a.isWalker ? 3.6 * v : a.cam.d * 0.92 * v; Y.r = clamp(r, ...Y.rS); Y.birak(); this.pk = this.kr = undefined; g.world.golge?.(true); g.ui.show('foto'); this.fov = 42;
  }
  kapat() { const g = this.g; if (this.url) { this.son(); return; } this.y.birak(); [g.state] = this.don; if (g.saat === g.o.time) g.world.golge?.(false); g.camSnap = true; g.ui.show(this.don[1]); }
  son() { URL.revokeObjectURL(this.url); this.url = this.b = null; this.g.ui.fotoSon(null); }
  kare(dt) { // araya kar yığını girerse kamera yükselir, bina girerse yaklaşır
    const g = this.g, Y = this.y, a = g.actor, h = Y.h, w = g.world, f = g.field, yer = (x, z) => f.inside(x, z) ? f.ground(x, z) + f.height(x, z) : w.ground(x, z) + w.depthFn(x, z); Y.kare(dt); const p0 = Y.pitch, sx = Math.sin(Y.yaw), sz = Math.cos(Y.yaw); let eg = -9; for (let k = 0.6, son = Y.r * Math.cos(p0); k < son; k += 0.3) eg = Math.max(eg, (yer(h.x + sx * k, h.z + sz * k) + 0.12 - h.y + (a.isWalker ? 0.4 : 0)) / k); this.pk = damp(this.pk ?? p0, clamp(Math.max(p0, Math.atan(eg)), p0, 1.1), 7, dt); if (this.pk < p0) this.pk = p0; Y.pitch = this.pk; const c = Math.cos(Y.pitch), k = g.engel(h.x, h.y, h.z, Math.sin(Y.yaw) * c, Math.sin(Y.pitch), Math.cos(Y.yaw) * c, Y.r), r0 = Y.r; this.kr = k < r0 || this.kr < r0 - 0.01 ? (k < (this.kr ?? r0) ? k : damp(this.kr, k, 4, dt)) : r0; Y.r = this.kr; const p = Y.yer(g.camPos), y = yer(p.x, p.z) + 0.22; if (p.y < y) p.y = y; Y.r = r0; Y.pitch = p0; g.camT.copy(Y.h); g.camera.fov = damp(g.camera.fov, this.fov, 6, dt); if (!a.isWalker) { a.gor.t += dt; a.gor.isik(g.lampK || 0, {}); }
  }
  async cek() {
    const g = this.g, r = g.renderer, cp = g.comp, w = innerWidth, h = innerHeight; if (this.url || this.mes) return; this.mes = true; g.audio.deklansor(); g.karart('#fff', 0.9, () => {});
    try {
      const gl = r.getContext(), en = Math.min(gl.getParameter(gl.MAX_RENDERBUFFER_SIZE), g.agir || g.touch ? 2208 : 2880), pr = Math.max(r.getPixelRatio(), en / Math.max(w, h)), T = [cp.renderTarget1, cp.renderTarget2], ms = T.map(t => t.samples), bl = g.bloom.enabled, q = g.q; T.forEach(t => { t.samples = 4; t.dispose(); }); g.bloom.enabled = true; g.q = { ...q, fl: 1, lod: Math.max(q.lod, 1.5) }; r.setPixelRatio(pr); r.setSize(w, h, false); cp.setPixelRatio(pr); cp.setSize(w, h); g.pxh = h * pr; g.draw(0.0001);
      const c = document.createElement('canvas'); c.width = g.cv.width; c.height = g.cv.height; c.getContext('2d').drawImage(g.cv, 0, 0); T.forEach((t, i) => { t.samples = ms[i]; t.dispose(); }); g.bloom.enabled = bl; g.q = q; g.resize(); g.draw(0.0001);
      const b = this.b = await blob(c); this.url = URL.createObjectURL(b); this.olcu = [c.width, c.height]; const d = new File([b], 'lapa-lapa.jpg', { type: 'image/jpeg' }); let py = false; try { py = !!navigator.canShare?.({ files: [d] }); } catch {} this.dosya = d; g.ui.fotoSon(this.url, py); document.getElementById('fkay').onclick = e => { if (!this.indir) return; e.preventDefault(); this.indir.save({ filename: 'lapa-lapa.jpg', data: this.b }).catch(() => {}); };
    } catch (e) { console.warn(e); g.resize(); g.ui.toast(M('Fotoğraf çekilemedi.'), 3); } this.mes = false;
  }
  paylas() { navigator.share({ files: [this.dosya], title: 'Lapa Lapa' }).catch(() => {}); }
}
