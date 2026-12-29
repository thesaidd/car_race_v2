import * as THREE from 'three';
import { sapma } from '../actors/assist.js';
// Tuşlar, fare ve parmak → "nereye gitmek istiyorsun?"
//   klavye: x, y (kameraya göre)      fare / parmak: dir (dünya yönü) + mag (0..1)
// an: olayın işlendiği değil, olduğu an. Kare takılsa da kısa dokunuş kısa kalır.
const clamp = THREE.MathUtils.clamp, PI = Math.PI, now = () => performance.now(), an = e => { const n = now(), t = e.timeStamp; return t > 0 && t <= n && n - t < 3000 ? t : n; }, OYNA = ['KeyW', 'KeyA', 'KeyS', 'KeyD', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'];
export class Control {
  constructor(g) { this.g = g; this.keys = {}; this.pt = new Map(); this.go = null; this.v = new THREE.Vector3(); this.out = { x: 0, y: 0, use: false, run: false, left: 0, right: 0, dir: null, mag: 0, uz: 99 }; this.R = 58; this.bind(); }
  rol(r) { for (const p of this.pt.values()) if (p.r === r) return p; return null; }
  birak() { this.keys = {}; this.pt.clear(); this.go = null; this.cubuk(null); }
  bind() {
    const g = this.g, cv = g.cv, k = this.keys;
    addEventListener('keydown', e => { if (/INPUT|SELECT/.test(e.target.tagName)) return; const oyun = g.state === 'play'; if (oyun && (['Space', 'Tab'].includes(e.code) || OYNA.includes(e.code))) e.preventDefault(); if (e.repeat || e.ctrlKey || e.metaKey || e.altKey) return; g.audio.start(); this.keys[e.code] = an(e); g.key(e.code); });
    addEventListener('keyup', e => { const t = this.keys[e.code]; this.keys[e.code] = 0; if ((e.code === 'KeyQ' || e.code === 'KeyE') && t && an(e) - t < 260 && g.state === 'play') g.turn(e.code === 'KeyQ' ? 1 : -1); }); addEventListener('blur', () => this.birak());
    cv.addEventListener('contextmenu', e => e.preventDefault()); cv.addEventListener('pointerdown', e => {
      g.audio.start(); cv.focus({ preventScroll: true }); if (g.state !== 'play') return; try { cv.setPointerCapture(e.pointerId); } catch {} const tc = e.pointerType === 'touch'; let r = 'bak';
      if (tc) { g.touchOn(); const c = this.rol('cubuk'); if (c && an(e) - c.t < 180 && c.yol < 14) { c.r = 'bak'; c.yol = 99; this.cubuk(null); } else if (!c && e.clientX < innerWidth * 0.6 && !this.rol('bak')) r = 'cubuk'; } else if (e.button === 0 && !g.fp && !OYNA.some(c => this.keys[c])) r = 'git';
      this.pt.set(e.pointerId, { r, tc, b: e.button, x0: e.clientX, y0: e.clientY, x: e.clientX, y: e.clientY, t: an(e), yol: 0 }); if (r === 'git') this.go = null; });
    cv.addEventListener('pointermove', e => {
      const p = this.pt.get(e.pointerId); if (!p) return; const dx = e.clientX - p.x, dy = e.clientY - p.y; p.yol += Math.hypot(dx, dy); const bk = [...this.pt.values()].filter(q => q.r === 'bak');
      if (p.r === 'bak' && bk.length > 1) { const q = bk.find(o => o !== p), d0 = Math.hypot(p.x - q.x, p.y - q.y); p.x = e.clientX; p.y = e.clientY; g.zoomBy(d0 / Math.max(20, Math.hypot(p.x - q.x, p.y - q.y))); return; }
      p.x = e.clientX; p.y = e.clientY; if (p.r === 'bak') { if (p.yol > 5) g.look(dx, dy, p.tc ? 1.25 : 1); } else if (p.r === 'cubuk') { const l = Math.hypot(p.x - p.x0, p.y - p.y0); if (l > this.R * 1.25) { const s = 1 - this.R * 1.25 / l; p.x0 += (p.x - p.x0) * s; p.y0 += (p.y - p.y0) * s; } if (p.yol > 7) this.cubuk(p); } });
    const son = e => { const p = this.pt.get(e.pointerId); if (!p) return; this.pt.delete(e.pointerId); if (p.r === 'cubuk') this.cubuk(null); if (e.type === 'pointerup' && an(e) - p.t < 280 && p.yol < 9 && (p.tc || p.b === 0) && !g.fp && g.state === 'play') this.git(p.x, p.y); }; cv.addEventListener('pointerup', son); cv.addEventListener('pointercancel', son);
    cv.addEventListener('wheel', e => { if (g.state !== 'play') return; e.preventDefault(); g.zoomBy(Math.exp(e.deltaY * 0.001)); }, { passive: false });
    this.dugmeler();
  }
  dugmeler() { const g = this.g, tb = (id, c) => document.getElementById(id).addEventListener('pointerdown', e => { e.preventDefault(); g.audio.start(); g.key(c, true); }); tb('tu', 'Space'); tb('ty', 'KeyR'); tb('tk', 'KeyK'); } // arayüz yeniden kurulunca (dil değişince) tekrar bağlanır
  cubuk(p) { const s = document.getElementById('stick'); if (!s) return; s.classList.toggle('el', !!p); if (!p) { s.style.left = s.style.top = s.style.bottom = ''; s.firstElementChild.style.transform = ''; return; } const l = Math.max(1, Math.hypot(p.x - p.x0, p.y - p.y0) / this.R); s.style.left = p.x0 - 62 + 'px'; s.style.top = p.y0 - 62 + 'px'; s.style.bottom = 'auto'; s.firstElementChild.style.transform = `translate(${(p.x - p.x0) / l * 0.72}px,${(p.y - p.y0) / l * 0.72}px)`; }
  yer(px, py) { // ekran noktası → zemindeki yer
    const g = this.g, C = g.camera, o = C.position, v = this.v.set(px / innerWidth * 2 - 1, 1 - py / innerHeight * 2, 0.5).unproject(C).sub(o).normalize(), vy = Math.min(v.y, -0.06), f = g.field; let h = g.actor.pos.y, X = 0, Z = 0; for (let i = 0; i < 4; i++) { const t = Math.min(90, Math.max(0.5, (h - o.y) / vy)); X = o.x + v.x * t; Z = o.z + v.z * t; h = f.inside(X, Z) ? f.ground(X, Z) + Math.min(0.4, f.height(X, Z) * 0.6) : g.world.ground(X, Z); if (h > o.y - 0.5) h = o.y - 0.5; } return [X, Z, h];
  }
  git(px, py) { const [x, z, h] = this.yer(px, py); this.go = { x, z, t: 0, s: 0 }; this.sap = this.sapT = 0; this.g.isaret(x, h, z); }
  hedef(x, z, o, tut) { const a = this.g.actor, dx = x - a.pos.x, dz = z - a.pos.z, d = o.uz = Math.hypot(dx, dz), r = a.isWalker ? 0.3 : a.radius * 1.3 + 0.6; o.dir = d > 0.12 ? Math.atan2(dx, dz) : a.heading; o.mag = clamp((d - r) / (a.isWalker ? 0.7 : 5), 0, 1);
    if ((this.sn = (this.sn || 0) + 1) % 5 === 0) { const R = a.isWalker ? a.radius : a.c.r, [ex, ez] = this.g.world.collide(x, z, R * 0.8); this.sapT = d > r && !a.geri && !a.c?.rail && Math.hypot(ex - x, ez - z) < 0.05 ? sapma(this.g, a.pos.x, a.pos.z, o.dir, R, Math.min(d, a.isWalker ? 2.8 : 4 + a.c.wb * 2.4), this.sapT || 0) : 0; } this.sap = (this.sap || 0) + ((this.sapT || 0) - (this.sap || 0)) * 0.12; o.dir += this.sap; // yoldaki engelin çevresinden dolaş
    if (d > r && o.mag < 0.25) o.mag = 0.25; o.near = tut && d <= r + 0.9; return d - r; }
  kol(dt, o) { // oyun kolu: sol çubuk yürütür, sağ çubuk baktırır
    if (this.kolYok) return; let L; try { L = navigator.getGamepads?.() || []; } catch { this.kolYok = true; return; } // kısıtlı çerçevede oyun kolu yasak olabilir, oyun kolsuz sürer
    const g = this.g, P = [...L].find(p => p && p.connected && p.axes.length >= 4); if (!P) return; const olu = v => Math.abs(v) < 0.16 ? 0 : (v - Math.sign(v) * 0.16) / 0.84, b = i => P.buttons[i]?.pressed, y = this.kb ||= {}, bas = i => { const q = b(i), r = q && !y[i]; y[i] = q; return r; };
    const x = olu(P.axes[0]), z = -olu(P.axes[1]), l = Math.hypot(x, z), rx = olu(P.axes[2]), ry = olu(P.axes[3]); if (bas(9)) g.key('Escape'); if (g.state !== 'play') return; if (rx || ry) g.look(rx * dt * 420, ry * dt * 340); if (l > 0.02) { this.go = null; o.dir = g.camYaw + Math.atan2(-x, z); o.mag = Math.min(1, l); } if (b(7) > 0) o.run = true;
    if (bas(0)) g.key('Space', true); if (bas(2)) g.key('KeyR'); if (bas(3)) g.key('KeyV'); if (bas(1)) g.key('Tab'); if (bas(11)) g.key('KeyC'); const n = (bas(5) ? 1 : 0) - (bas(4) ? 1 : 0), A = g.def.actors; if (n) g.choose(A[(A.indexOf(g.key0) + n + A.length) % A.length]);
  }
  read(dt) {
    const g = this.g, a = g.actor, k = this.keys, o = this.out, yaya = a.isWalker, set = g.save.set; o.x = clamp((k.KeyD || k.ArrowRight ? 1 : 0) - (k.KeyA || k.ArrowLeft ? 1 : 0), -1, 1); o.y = clamp((k.KeyW || k.ArrowUp ? 1 : 0) - (k.KeyS || k.ArrowDown ? 1 : 0), -1, 1); o.dir = null; o.mag = 0; o.uz = 99; o.near = false; o.left = o.right = 0; o.run = !!(k.ShiftLeft || k.ShiftRight);
    for (const [c, s] of [['KeyQ', 1], ['KeyE', -1]]) if (k[c] && now() - k[c] > 260) g.spin(s * dt * 1.9);
    this.kol(dt, o); const tus = o.x || o.y, st = this.rol('cubuk'), gt = this.rol('git'); let elle = false;
    if (tus) this.go = null;
    else if (st) { const x = (st.x - st.x0) / this.R, y = (st.y0 - st.y) / this.R, l = Math.hypot(x, y); if (l > 0.16) { this.go = null; o.dir = g.camYaw + Math.atan2(-x, y); o.mag = Math.min(1, 0.25 + l * 0.85); } }
    else if (gt) { elle = true; if (now() - gt.t > 130 || gt.yol > 6) { const [x, z] = this.yer(gt.x, gt.y); this.hedef(x, z, o, true); } }
    else if (this.go) { const G = this.go, u = this.hedef(G.x, G.z, o, false); G.t += dt; const q = Math.hypot(a.pos.x - (G.px ?? 1e9), a.pos.z - (G.pz ?? 1e9)); G.px = a.pos.x; G.pz = a.pos.z; G.s = q < dt * 0.18 ? G.s + dt : Math.max(0, G.s - dt); if (u <= 0.05 || G.s > 0.8 || G.t > 40) { this.go = null; o.dir = null; o.mag = 0; } }
    if (tus) { o.dir = null; o.mag = 0; } if (g.fp && yaya && o.x) { g.spin(-o.x * dt * 2.1); o.x = 0; }
    const yuru = tus || o.mag > 0.05 || o.near; o.use = yaya && !o.run && (set.oto ? !a.kalk && !!yuru : !!(k.Space || elle || g.latch)); return o;
  }
}
