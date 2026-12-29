import * as THREE from 'three';
import { hash } from './field.js';
// Döşenebilir gürültü dokusu: R topak yüksekliği, GB eğimi, A ince tane
export function vnoise(x, y, per, seed = 0) {
  const i = Math.floor(x), j = Math.floor(y), f = x - i, g = y - j, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g);
  const m = n => ((n % per) + per) % per, h = (a, b) => hash(m(a) + m(b) * per + seed * 7919);
  return (h(i, j) * (1 - u) + h(i + 1, j) * u) * (1 - v) + (h(i, j + 1) * (1 - u) + h(i + 1, j + 1) * u) * v;
}
export const fbm = (x, y, o = 4, per = 1024, seed = 0) => { let s = 0, a = 0.5, n = 0; for (let i = 0; i < o; i++) { s += a * vnoise(x, y, per, seed + i); n += a; x *= 2; y *= 2; per *= 2; a *= 0.5; } return s / n; };
let tex = null;
export function noiseTexture() {
  if (tex) return tex; const N = 512, h = new Float32Array(N * N), d = new Uint8Array(N * N * 4);
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { let s = 0; const u = i / N, v = j / N;
    for (const [f, a, sd] of [[9, 0.42, 1], [19, 0.27, 2], [41, 0.17, 3], [83, 0.09, 4], [170, 0.05, 5]]) { const n = vnoise(u * f, v * f, f, sd); s += a * (1 - Math.abs(n * 2 - 1) * 0.9 + n * 0.4) * 0.8; } h[j * N + i] = s; }
  let lo = 9, hi = -9; for (const x of h) { lo = Math.min(lo, x); hi = Math.max(hi, x); } for (let i = 0; i < h.length; i++) h[i] = (h[i] - lo) / (hi - lo);
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const c = j * N + i, gx = h[j * N + (i + 1) % N] - h[j * N + (i + N - 1) % N], gy = h[((j + 1) % N) * N + i] - h[((j + N - 1) % N) * N + i];
    d[c * 4] = h[c] * 255; d[c * 4 + 1] = Math.max(0, Math.min(255, 127.5 + gx * 700)); d[c * 4 + 2] = Math.max(0, Math.min(255, 127.5 + gy * 700)); d[c * 4 + 3] = 255 * (0.5 * hash(c + 5) + 0.5 * vnoise(i / 2.5, j / 2.5, 1e6, 9)); }
  tex = new THREE.DataTexture(d, N, N, THREE.RGBAFormat); tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.minFilter = THREE.LinearMipmapLinearFilter; tex.magFilter = THREE.LinearFilter; tex.generateMipmaps = true; tex.anisotropy = 8; tex.needsUpdate = true; return tex;
}
