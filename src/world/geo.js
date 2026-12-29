import * as THREE from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { M } from './mats.js';
import { fbm } from '../snow/noise.js';
const _e = new THREE.Euler(), _q = new THREE.Quaternion(), _v = new THREE.Vector3(), _s = new THREE.Vector3();
export const TR = (x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0, s = 1) => new THREE.Matrix4().compose(_v.set(x, y, z), _q.setFromEuler(_e.set(rx, ry, rz, 'YXZ')), Array.isArray(s) ? _s.set(...s) : _s.set(s, s, s));
// Parçaları malzemeye göre biriktirip tek çizimde birleştirir
export class Builder {
  constructor() { this.p = {}; this.st = [new THREE.Matrix4()]; this.log = null; }
  get top() { return this.st[this.st.length - 1]; }
  at(x, y, z, ry, fn, rx = 0, rz = 0) { this.st.push(this.top.clone().multiply(TR(x, y, z, rx, ry, rz))); fn(); this.st.pop(); return this; }
  add(g, mat, x, y, z, rx, ry, rz, s) {
    g = g.index ? g.toNonIndexed() : g.clone(); g.applyMatrix4(TR(x, y, z, rx, ry, rz, s).premultiply(this.top)); if (!g.attributes.uv) g.setAttribute('uv', new THREE.Float32BufferAttribute(new Float32Array(g.attributes.position.count * 2), 2));
    for (const k of Object.keys(g.attributes)) if (!(['position', 'normal', 'uv'].includes(k) || (k === 'color' && mat === 'bulbs'))) g.deleteAttribute(k); (this.p[mat] ||= []).push(g); this.log?.push(g); return this;
  }
  build(parent, { cast = true, receive = true } = {}) { const gr = new THREE.Group(); for (const k in this.p) { const m = new THREE.Mesh(mergeGeometries(this.p[k]), k.startsWith('#') ? paint(k) : M(k)); m.castShadow = cast && !['ice', 'win', 'bulbs'].includes(k); m.receiveShadow = receive; gr.add(m); this.p[k].forEach(g => g.dispose()); } this.p = {}; parent?.add(gr); return gr; }
}
const paints = {}; const paint = k => paints[k] ||= new THREE.MeshPhysicalMaterial({ color: k, roughness: 0.35, metalness: 0.35, clearcoat: 1, clearcoatRoughness: 0.08 });
export const box = (w, h, d, tile = 1) => { const g = new THREE.BoxGeometry(w, h, d), u = g.attributes.uv, n = g.attributes.normal, p = g.attributes.position; for (let i = 0; i < u.count; i++) { const ax = Math.abs(n.getX(i)) > 0.5 ? [p.getZ(i), p.getY(i)] : Math.abs(n.getY(i)) > 0.5 ? [p.getX(i), p.getZ(i)] : [p.getX(i), p.getY(i)]; u.setXY(i, ax[0] / tile, (ax[1] + h / 2) / tile); } return g; };
export const rbox = (w, h, d, r = 0.05, s = 2) => new RoundedBoxGeometry(w, h, d, s, Math.min(r, w / 2.01, h / 2.01, d / 2.01));
export const cyl = (r0, r1, h, s = 12, open = false) => new THREE.CylinderGeometry(r0, r1, h, s, 1, open);
export const sph = (r, a = 16, b = 12) => new THREE.SphereGeometry(r, a, b);
export const cap = (r, l, a = 6, b = 12) => new THREE.CapsuleGeometry(r, l, a, b);
export const tube = (pts, r, seg = 24, rs = 8) => new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts.map(p => new THREE.Vector3(...p))), seg, r, rs);
export const lathe = (pts, s = 20) => new THREE.LatheGeometry(pts.map(p => new THREE.Vector2(...p)), s);
// Yan profil: [z,y] noktaları, x boyunca genişlik
export function prof(pts, w, bev = 0.04) { const s = new THREE.Shape(pts.map(p => new THREE.Vector2(p[0], p[1]))); const g = new THREE.ExtrudeGeometry(s, { depth: w - 2 * bev, bevelEnabled: bev > 0, bevelThickness: bev, bevelSize: bev, bevelOffset: -bev, bevelSegments: 3, curveSegments: 8 }); g.translate(0, 0, -(w - 2 * bev) / 2); g.rotateY(-Math.PI / 2); return g; }
// Kenarları yuvarlak, yüzeyi dalgalı kar yatağı
export function snowSlab(w, d, t, seed = 1, over = 0.06) {
  const nx = Math.min(48, Math.max(6, Math.round(w / 0.16))), nz = Math.min(48, Math.max(6, Math.round(d / 0.16))), g = new THREE.PlaneGeometry(w + over * 2, d + over * 2, nx, nz); g.rotateX(-Math.PI / 2); const p = g.attributes.position, u = g.attributes.uv, W = w / 2 + over, D = d / 2 + over, r = Math.min(t * 1.1, w / 2, d / 2);
  for (let i = 0; i < p.count; i++) { const x = p.getX(i), z = p.getZ(i), e = Math.min(W - Math.abs(x), D - Math.abs(z)), k = 1 - Math.min(1, e / r); p.setY(i, t * Math.sqrt(Math.max(0, 1 - k * k)) * (0.72 + 0.56 * fbm(x * 0.9 + seed * 13, z * 0.9 + seed * 5, 3)) - (e < 0.001 ? 0.03 : 0)); u.setXY(i, x, z); } g.computeVertexNormals(); return g;
}
// Geometrinin üst yüzeyini kar alanına işler: arabanın, bankın üstünde de küreyebileceğin kar olur
export function raster(field, geos, minY = 0.25) {
  const f = field, base = f.B = f.G.slice(), a = new THREE.Vector3(), b = new THREE.Vector3(), c = new THREE.Vector3();
  for (const g of geos) { const p = g.attributes.position; for (let i = 0; i < p.count; i += 3) { a.fromBufferAttribute(p, i); b.fromBufferAttribute(p, i + 1); c.fromBufferAttribute(p, i + 2); const de = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Math.abs(de) < 1e-9) continue;
    const i0 = Math.max(0, f.ix(Math.min(a.x, b.x, c.x))), i1 = Math.min(f.nx - 1, f.ix(Math.max(a.x, b.x, c.x))), j0 = Math.max(0, f.iz(Math.min(a.z, b.z, c.z))), j1 = Math.min(f.nz - 1, f.iz(Math.max(a.z, b.z, c.z)));
    for (let j = j0; j <= j1; j++) for (let k = i0; k <= i1; k++) { const x = f.x0 + (k + 0.5) * f.cell, z = f.z0 + (j + 0.5) * f.cell, u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / de, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / de; if (u < -0.01 || v < -0.01 || u + v > 1.01) continue; const y = u * a.y + v * b.y + (1 - u - v) * c.y, q = j * f.nx + k; if (y < base[q] + minY) continue; if (!f.obj[q] || y > f.G[q]) f.G[q] = y - 0.004; f.obj[q] = 1; } } }
  // yan cam, kapı gibi dik yerlerde, ince şeritlerde ve küçük çıkıntılarda kar durmaz: obj 2
  const { nx, nz, G, obj, cell } = f, L = [], on = [-nx - 1, -nx, -nx + 1, -1, 0, 1, nx - 1, nx, nx + 1]; for (let j = 2; j < nz - 2; j++) for (let i = 2; i < nx - 2; i++) if (obj[j * nx + i]) L.push(j * nx + i);
  const h = c => obj[c] ? G[c] : base[c], mm = (p, q) => p * q > 0 ? Math.sign(p) * Math.min(Math.abs(p), Math.abs(q)) : 0, say = c => { let s = 0; for (const e of on) s += obj[c + e] === 1; return s; };
  // anten, silecek, tavan çıtası: iki yanı birden alçaksa komşularının ortancasına iner
  const ince = (c, e) => { const t = h(c) - 0.02; return (h(c - e) < t && Math.min(h(c + e), h(c + 2 * e)) < t) || (h(c - 2 * e) < t && h(c + e) < t); }, orta = c => { const a = []; for (const e of on) if (obj[c + e]) a.push(G[c + e]); a.sort((p, q) => p - q); return a[a.length >> 1]; };
  for (let k = 0; k < 2; k++) { const y = L.map(c => ince(c, 1) || ince(c, nx) ? orta(c) : G[c]); L.forEach((c, i) => { if (y[i] < G[c]) G[c] = y[i]; }); }
  const dik = L.filter(c => Math.hypot(mm(h(c) - h(c - 1), h(c + 1) - h(c)), mm(h(c) - h(c - nx), h(c + nx) - h(c))) > cell * 1.35); for (const c of dik) obj[c] = 2;
  for (let k = 0; k < 2; k++) { const s = L.map(say); L.forEach((c, i) => { if (obj[c] === 1 && s[i] < 5) obj[c] = 2; else if (obj[c] === 2 && s[i] > 5) obj[c] = 1; }); }
  for (const c of L.filter(c => [1, -1, nx, -nx].some(e => obj[c + e] && G[c + e] - G[c] > cell * 2.7))) obj[c] = 2; // uçurumun dibi: tavandan kapı eşiğine kar gerilmesin
  if (cell < 0.1) { const dar = L.filter(c => obj[c] === 1 && !on.some(e => say(c + e) === 9)); for (const c of dar) obj[c] = 2; }
  const g = new Uint8Array(nx * nz); for (const c of L) { if (obj[c] !== 1 || g[c]) continue; const y = [c]; g[c] = 1; for (let k = 0; k < y.length; k++) for (const e of [1, -1, nx, -nx]) { const q = y[k] + e; if (obj[q] === 1 && !g[q]) { g[q] = 1; y.push(q); } } if (y.length * cell * cell < 0.06) for (const q of y) obj[q] = 2; }
  for (const c of L) if (obj[c] === 2) f.solid[c] = 1;
}
