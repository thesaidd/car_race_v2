// Garaj ekranı: araç seç, çevresinde dön, boya sür, ışıklarını ve aletlerini çalıştır
import * as THREE from 'three';
import { Salon } from '../world/garaj.js';
import { globals } from '../world/mats.js';
import { VEH } from '../actors/vehicles.js';
import { Gorunum, fabrikaRengi } from '../actors/gorunum.js';
import { damp } from '../actors/math.js';
import { Yorunge } from './yorunge.js';
import { T } from './dil.js';
const clamp = THREE.MathUtils.clamp, PI = Math.PI, wait = ms => new Promise(r => setTimeout(r, ms)), LISTE = Object.keys(VEH);
export class Garaj {
  constructor(g) { this.g = g; this.k = 'kamyon'; this.isikli = this.calis = false; this.selam = 0; this.cam = new THREE.PerspectiveCamera(34, 1, 0.1, 120); this.y = new Yorunge(g.cv, () => g.state === 'garaj'); this.y.pS = [0.02, 1.1]; this.renk = new THREE.Color(); this.hedef = new THREE.Color(); }
  fabrika(k) { return fabrikaRengi(k); }
  async ac() {
    const g = this.g; if (g.busy || g.state !== 'menu') return; g.busy = true; g.audio.quiet(); g.ui.loading(T('Garajın ışıkları yanıyor…')); await wait(60); this.don = [g.renderer.toneMappingExposure, g.bloom.strength];
    this.s ||= new Salon(g); this.s.disari(); globals.uSnowAmt.value = 0; await g.simgeler(LISTE); g.renderer.toneMappingExposure = 1; g.bloom.strength = 0.16; const p = g.comp.passes[0]; p.scene = this.s.sc; p.camera = this.cam; g.state = 'garaj'; g.ui.show('garaj'); this.yukle(this.k, true); this.boyut(); try { await g.renderer.compileAsync(this.s.sc, this.cam); } catch {} this.s.t = 0; this.s.duzey.fill(0); this.kare(0.016); await wait(30); g.busy = false; g.ui.loading(null);
  }
  kapat() {
    const g = this.g, p = g.comp.passes[0]; if (g.state !== 'garaj') return; clearTimeout(this.ikT); if (this.ikK) this.simge(this.ikK); this.isikli = this.calis = false; g.audio.quiet(); this.y.birak(); [g.renderer.toneMappingExposure, g.bloom.strength] = this.don; globals.uSnowAmt.value = 1; p.scene = g.scene; p.camera = g.camera; g.renderer.shadowMap.needsUpdate = true; this.s.sahne.clear(); this.a.dispose(); this.a = null; g.state = 'menu'; g.ui.show('menu');
  }
  yukle(k, ilk) {
    const g = this.g, S = this.s; this.a?.dispose(); this.k = k; const c = this.c = VEH[k], a = this.a = new Gorunum(k, c, g.save.boya[k]); a.rider.root.visible = false; a.m.U.uKir.value.set(0.22, 0.7, 0, 0.05); this.d = { lift: 0, ang: c.plow && !c.plow.skim ? 0.42 : 0, steer: 0, chute: 0.9, bh: 0, egim: 0, guc: 0 }; this.t = 0; a.kare(0.016, this.hal(0, 0)); a.kok.updateMatrixWorld(true); const b = new THREE.Box3(); a.kok.traverse(o => { if (o.isMesh && o.geometry && !under(o, a.rider.root)) b.expandByObject(o); }); S.yerlestir(a.kok, b); S.temas(); const s = b.getSize(new THREE.Vector3()), q = b.getCenter(new THREE.Vector3()); this.boy = s; this.y.h.set(0, clamp(s.y * 0.44, 0.5, 1.6), q.z); this.renk.set(g.save.boya[k] || fabrikaRengi(k)); this.hedef.copy(this.renk); if (ilk) { this.y.yaw = 0.74; this.y.pitch = 0.13; } this.cerceve(!ilk); this.gel = ilk ? 1 : 0; this.fren = 0;
  }
  // aracın sığacağı uzaklık; panel ekranın bir yanını kapladığı için görüntü boş kalan yere kayar
  cerceve(yumusak) {
    const w = innerWidth, h = innerHeight, e = document.getElementById('garb')?.getBoundingClientRect(), dik = w < h, bw = dik || !e?.width ? 0 : e.right + 8, bh = dik && e?.height ? h - e.top : 0, ust = dik ? 64 : 0, C = this.cam; C.aspect = w / h; C.setViewOffset(w, h, -bw / 2, (bh - ust) / 2, w, h); const s = this.boy; if (!s) return; const t = Math.tan(C.fov * PI / 360), hx = Math.hypot(s.x * 0.62, s.z * 0.86) / 2 + 0.25, hy = s.y / 2 + 0.35, d = Math.max(hx / (t * C.aspect * (w - bw) / w), hy / (t * (h - bh - ust) / h)) + s.x * 0.35; this.y.rS = [Math.max(s.x, 1.6) * 0.9 + 0.7, d * 1.5]; this.y.rT = d; if (!yumusak) this.y.r = d;
  }
  boyut() { this.cerceve(); }
  git(k) { // hızlı basınca sıradakiler atlanmaz
    const i = LISTE.indexOf(this.sira || this.k), n = k === '+1' || k === '-1' ? LISTE[(i + +k + LISTE.length) % LISTE.length] : k; if (!VEH[n] || n === (this.sira || this.k)) return; const bek = this.sira; this.sira = n; if (bek) return; clearTimeout(this.ikT); if (this.ikK) this.simge(this.ikK); this.g.karart('#0a1019', 0.9, () => { const n = this.sira; this.sira = null; if (this.g.state !== 'garaj' || n === this.k) return; this.yukle(n); this.g.ui.garaj(); }); }
  boya(v) {
    const g = this.g, s = g.save, k = this.k; if (v === 'fabrika') delete s.boya[k]; else s.boya[k] = v; s.save(); this.hedef.set(s.boya[k] || fabrikaRengi(k)); g.audio.sprey?.(); this.ikK = k; clearTimeout(this.ikT); this.ikT = setTimeout(() => this.simge(k), 700); g.ui.garaj();
  }
  simge(k) { this.ikK = null; const g = this.g; delete g.icons[k]; g.simgeler([k]).then(() => { const i = document.querySelector(`#garl [data-arac="${k}"] img`); if (i) i.src = g.icons[k]; }); }
  dugme(a) { const g = this.g; if (a === 'korna') { this.selam = 0.55; g.audio.korna(this.k); return; } if (a === 'isik') this.isikli = !this.isikli; if (a === 'calis') { this.calis = !this.calis; if (!this.calis) g.audio.quiet(); } g.ui.garaj(); }
  key(c) { if (c === 'Escape' || c === 'KeyP') this.kapat(); else if (c === 'ArrowLeft' || c === 'KeyA') this.git('-1'); else if (c === 'ArrowRight' || c === 'KeyD') this.git('+1'); else if (c === 'KeyK') this.dugme('korna'); else if (c === 'KeyF') this.dugme('isik'); else if (c === 'Space') this.dugme('calis'); }
  // gösteri: bıçak iner kalkar, tekerler döner, kepçe boşaltır; durunca hepsi yerine gelir
  hal(dt, git) {
    const c = this.c, d = this.d, on = this.calis, t = this.t, D = (k, v, h = 4) => { d[k] = damp(d[k], v, h, dt); }; D('guc', on ? 1 : 0, 2.5); const w = x => 0.5 - 0.5 * Math.cos(x); D('steer', on && !c.rail ? (c.pivot ? 0 : c.steer * 0.8 * Math.sin(t * 0.9)) : 0); D('ang', c.plow && !c.plow.skim ? (on ? 0.5 * Math.sin(t * 0.55 + 1) : 0.42) : 0); D('lift', on && !c.bucket ? w(t * 0.8) : 0); D('chute', c.rotary ? (on ? 1.5 * Math.sin(t * 0.5) : 0.9) : 0); D('bh', on && c.bucket ? 2.1 * w(t * 0.55) : 0); D('egim', on && c.bucket ? -0.55 * Math.min(1, d.bh) + 1.5 * clamp((w(t * 0.55) - 0.75) * 4, 0, 1) : 0);
    return { y: 0, moved: git, donus: 0, steer: d.steer, lift: d.lift, ang: d.ang, th: on ? 0.45 : 0, fren: git > 0 && this.gel > 0.45, geri: false, chute: d.chute, bh: d.bh, egim: d.egim, calis2: on, calis: this.isikli || on, gece: this.isikli || this.selam > 0 ? 1 : 0, yagis: on ? 0.5 : 0 };
  }
  kare(dt) {
    const g = this.g, S = this.s, a = this.a, c = this.c, Y = this.y; if (!a) return; this.t += dt; this.selam = Math.max(0, this.selam - dt); a.farlar = this.isikli || this.selam > 0; let git = 0; if (this.gel < 1) { const z0 = -6 * (1 - this.gel) ** 3; this.gel = Math.min(1, this.gel + dt / 1.25); const z1 = -6 * (1 - this.gel) ** 3; git = z1 - z0; S.sahne.position.z = z1; } else S.sahne.position.z = 0;
    if (!this.renk.equals(this.hedef)) { const k = 1 - Math.exp(-9 * dt); this.renk.lerp(this.hedef, k); if (Math.abs(this.renk.r - this.hedef.r) + Math.abs(this.renk.g - this.hedef.g) + Math.abs(this.renk.b - this.hedef.b) < 0.004) this.renk.copy(this.hedef); a.boya(g.save.boya[this.k] || this.renk.equals(this.hedef) === false ? this.renk : null); }
    a.kare(dt, this.hal(dt, git)); if (this.calis) a.govde(0, Math.sin(this.t * 21) * 0.0022, 0, 0); else a.govde(0, 0, 0, 0); if (this.calis) g.audio.engine(c.snd[0] * (0.9 + 0.12 * Math.sin(this.t * 0.8)), c.snd[1] * 0.55, 0, 0);
    Y.kare(dt, 0.09); const L = this.boy.z / 2 + 0.9, W = this.boy.x / 2 + 0.9, s = Math.sin(Y.yaw), q = Math.cos(Y.yaw), C = this.cam, r = Math.max(Y.r, 1 / Math.hypot(s / W, q / L) / Math.max(0.35, Math.cos(Y.pitch))), r0 = Y.r; Y.r = r; const pm = Math.asin(clamp((6 - Y.h.y) / r, 0.05, 1)); if (Y.pitch > pm) Y.pitch = pm; Y.yer(C.position); Y.r = r0; C.lookAt(Y.h); C.updateMatrixWorld(); if (this.gel < 1 || this.calis) S.temas(S.sahne.position.z);
    S.kare(dt, C, this.isikli, a); g.renderer.shadowMap.autoUpdate = true; g.renderer.info.reset(); S.yansit(C); g.comp.render(dt);
  }
}
const under = (o, k) => { for (; o; o = o.parent) if (o === k) return true; return false; };
