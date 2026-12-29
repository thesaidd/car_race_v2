// Sürükleyince bir noktanın çevresinde dönen kamera: garaj ve fotoğraf modu paylaşır
import * as THREE from 'three';
import { damp } from '../actors/math.js';
const clamp = THREE.MathUtils.clamp, KY = 0.0056, KP = 0.0042;
export class Yorunge {
  // acik(): parmak ve fare şu an kamerayı mı çeviriyor?
  constructor(cv, acik) {
    this.h = new THREE.Vector3(); this.yaw = 0; this.pitch = 0.2; this.r = this.rT = 6; this.vx = this.vy = 0; this.bos = 0; this.pS = [0.03, 1.3]; this.rS = [2, 20]; this.pt = new Map();
    cv.addEventListener('pointerdown', e => { if (!acik()) return; try { cv.setPointerCapture(e.pointerId); } catch {} this.pt.set(e.pointerId, { x: e.clientX, y: e.clientY }); this.vx = this.vy = 0; });
    cv.addEventListener('pointermove', e => {
      const p = this.pt.get(e.pointerId); if (!p || !acik()) return; const dx = e.clientX - p.x, dy = e.clientY - p.y, q = [...this.pt.values()].find(o => o !== p);
      if (q) this.yaklas(Math.hypot(p.x - q.x, p.y - q.y) / Math.max(20, Math.hypot(e.clientX - q.x, e.clientY - q.y))); else { this.don(-dx * KY, dy * KP); const t = performance.now(), dt = Math.max(8, t - (p.t || t - 16)) / 1000; p.t = t; this.vx += (-dx * KY / dt - this.vx) * 0.35; this.vy += (dy * KP / dt - this.vy) * 0.35; }
      p.x = e.clientX; p.y = e.clientY; });
    const son = e => { const p = this.pt.get(e.pointerId); if (p && performance.now() - (p.t || 0) > 90) this.vx = this.vy = 0; this.pt.delete(e.pointerId); }; cv.addEventListener('pointerup', son); cv.addEventListener('pointercancel', son);
    cv.addEventListener('wheel', e => { if (!acik()) return; e.preventDefault(); this.yaklas(Math.exp(e.deltaY * 0.001)); }, { passive: false });
  }
  don(a, b) { this.yaw += a; this.pitch = clamp(this.pitch + b, ...this.pS); this.bos = 0; }
  yaklas(k) { this.rT = clamp(this.rT * k, ...this.rS); this.bos = 0; }
  birak() { this.pt.clear(); this.vx = this.vy = 0; }
  // oto: boşta kalınca kendiliğinden dönme hızı
  kare(dt, oto = 0) {
    this.bos += dt; if (!this.pt.size) { this.vx = clamp(this.vx, -4, 4); this.vy = clamp(this.vy, -3, 3); this.yaw += this.vx * dt + oto * clamp((this.bos - 5) / 4, 0, 1) * dt; this.pitch = clamp(this.pitch + this.vy * dt, ...this.pS); const k = Math.exp(-4.5 * dt); this.vx *= k; this.vy *= k; } this.r = damp(this.r, this.rT, 8, dt);
  }
  yer(o) { const c = Math.cos(this.pitch); return o.set(this.h.x + Math.sin(this.yaw) * c * this.r, this.h.y + Math.sin(this.pitch) * this.r, this.h.z + Math.cos(this.yaw) * c * this.r); }
}
