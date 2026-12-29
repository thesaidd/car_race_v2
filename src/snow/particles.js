import * as THREE from 'three';
import { mergeVertices } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { fbm } from './noise.js';
// Dört farklı kar tozu öbeği (2×2): düzgün daire yerine lifli, dağınık kenarlar
let TOZ; function tozDoku() {
  if (TOZ) return TOZ; const n = 128, h = n / 2, d = new Uint8Array(n * n * 4); for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const u = ((x % h) + 0.5) / h * 2 - 1, v = ((y % h) + 0.5) / h * 2 - 1, k = (x / h | 0) + 2 * (y / h | 0), r = Math.hypot(u, v), w = fbm(u * 1.7 + 11 + k * 17, v * 1.7 + 7 + k * 5, 4), f = fbm(u * 4.5 + 31 + k * 9, v * 4.5 + 3 + k * 13, 3), e = Math.max(0, 1 - r - (w - 0.42) * 0.95), a = e * e * (3 - 2 * e) * (0.55 + 0.9 * f) * Math.min(1, (1 - r) * 5); const i = (y * n + x) * 4; d[i] = d[i + 1] = d[i + 2] = 255; d[i + 3] = Math.max(0, Math.min(255, a * 300)); }
  TOZ = new THREE.DataTexture(d, n, n); TOZ.magFilter = THREE.LinearFilter; TOZ.minFilter = THREE.LinearFilter; TOZ.needsUpdate = true; return TOZ;
}
// Topak malzemesi: yüzeyi taneli, kenarı un gibi dağılır (keskin çokgen kenarı görünmez)
function topakMat() {
  const m = new THREE.MeshStandardMaterial({ color: 0xe9f0f8, roughness: 0.9 }); m.onBeforeCompile = s => {
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vO;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvO = position + float(gl_InstanceID % 64) * 3.7;');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>
      varying vec3 vO;
      float kH(vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
      float kN(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); vec2 e = vec2(0., 1.); return mix(mix(mix(kH(i), kH(i + e.yxx), f.x), mix(kH(i + e.xyx), kH(i + e.yyx), f.x), f.y), mix(mix(kH(i + e.xxy), kH(i + e.yxy), f.x), mix(kH(i + e.xyy), kH(i + e.yyy), f.x), f.y), f.z); }`)
      .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
      if (dot(normal, normalize(vViewPosition)) < .08 + .5 * kH(floor(vO * 24.))) discard;
      normal = normalize(normal + (vec3(kN(vO * 7.), kN(vO * 7. + 19.), kN(vO * 7. + 41.)) - .5) * 1.1);`);
  }; return m;
}
// Hacim taşıyan kar topakları + toz bulutu + yağan taneler
export class Particles {
  constructor(scene, field, U) {
    this.f = field; const N = this.N = 2200, M = this.M = 5000;
    let g = new THREE.IcosahedronGeometry(1, 2); g.deleteAttribute('uv'); g.deleteAttribute('normal'); g = mergeVertices(g, 1e-3); const p = g.attributes.position; for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), k = 0.5 + 0.7 * fbm(x * 1.5 + z * 1.1 + 9, y * 1.5 - z * 0.9 + 9, 2) + 0.16 * fbm(x * 3.6 + z * 2 + 31, y * 3.6 - z * 2.6 + 31, 1); p.setXYZ(i, x * k, y * k, z * k); } g.computeVertexNormals();
    this.mesh = new THREE.InstancedMesh(g, topakMat(), N); this.mesh.frustumCulled = false; this.mesh.castShadow = false; this.mesh.receiveShadow = true; this.mesh.count = 0; scene.add(this.mesh);
    this.c = new Float32Array(N * 9); this.n = 0; // x y z vx vy vz boy hacim dönme
    this.pp = new Float32Array(M * 3); this.pa = new Float32Array(M * 3); this.pv = new Float32Array(M * 6); this.m = 0;
    const pg = this.pg = new THREE.BufferGeometry(); pg.setAttribute('position', new THREE.BufferAttribute(this.pp, 3).setUsage(THREE.DynamicDrawUsage)); pg.setAttribute('a', new THREE.BufferAttribute(this.pa, 3).setUsage(THREE.DynamicDrawUsage)); pg.setDrawRange(0, 0);
    this.puffMat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uCol: { value: new THREE.Color(1, 1, 1) }, uPx: { value: 600 }, uOcc: { value: 0.8 }, uToz: { value: tozDoku() } }, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor,
      vertexShader: 'attribute vec3 a; varying float vA; varying vec4 vR; uniform float uPx; void main(){ vec4 m = modelViewMatrix * vec4(position, 1.); vA = a.y * smoothstep(.6, 6., -m.z); float t = a.z * 6.2832 + (fract(a.z * 7.) - .5) * a.x * 1.6; vR = vec4(cos(t), sin(t), step(.5, fract(a.z * 13.)) * .5, step(.5, fract(a.z * 29.)) * .5); gl_Position = projectionMatrix * m; gl_PointSize = min(a.x * uPx / -m.z, 420.); }',
      fragmentShader: `varying float vA; varying vec4 vR; uniform sampler2D uToz; uniform vec3 uCol; uniform float uOcc; void main(){ vec2 q = gl_PointCoord - .5, r = vec2(q.x * vR.x - q.y * vR.y, q.x * vR.y + q.y * vR.x); if (dot(q, q) > .25) discard; float k = vA * 1.35 * texture2D(uToz, vR.zw + clamp(r + .5, .02, .98) * .5).a; gl_FragColor = vec4(uCol * (.95 - q.y * .25) * k, k * uOcc);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
      }` });
    this.pts = new THREE.Points(pg, this.puffMat); this.pts.frustumCulled = false; this.pts.renderOrder = 5; scene.add(this.pts); this.wind = new THREE.Vector3(0.3, 0, 0.1); this.mx = new THREE.Matrix4(); this.scene = scene; this.landed = 0;
  }
  clump(x, y, z, vx, vy, vz, size, vol) { if (this.n >= this.N) { if (vol > 0) { const f = this.f, h = Math.max(0, y - (f.inside(x, z) ? f.ground(x, z) : y - 0.5)), t = (vy + Math.sqrt(Math.max(0, vy * vy + 19.6 * h))) / 9.8 * 0.92, X = x + vx * t, Z = z + vz * t; if (f.inside(X, Z)) f.deposit(X, Z, vol, Math.max(size * 2.2, Math.cbrt(vol) * 1.7)); else f.removed += vol; } return; } this.c.set([x, y, z, vx, vy, vz, size, vol, Math.random() * 9], this.n++ * 9); }
  puff(x, y, z, vx, vy, vz, size, life, alpha) { if (this.m >= this.M) return; const k = this.m++; this.pp.set([x, y, z], k * 3); this.pa.set([size, 0, Math.random()], k * 3); this.pv.set([vx, vy, vz, life, life, alpha], k * 6); }
  // Hacmi çok sayıda topağa bölerek fırlat
  spray(vol, o, v, spread, n, size = 0.05, puff = 0.5, al = 0.16) {
    if (vol <= 1e-7) return; n = Math.max(1, n | 0); const r = () => (Math.random() - 0.5) * 2 * spread;
    for (let i = 0; i < n; i++) { const k = 0.8 + Math.random() * 0.4; this.clump(o.x + r() * 0.06, o.y + r() * 0.05, o.z + r() * 0.06, v.x * k + r(), v.y * k + r() * 0.7, v.z * k + r(), size * (0.38 + 1.15 * Math.random() ** 1.8), vol / n); if (Math.random() < puff) { const q = 0.25 + 0.85 * Math.random(), e = Math.random(); this.puff(o.x + v.x * e * 0.05, o.y + v.y * e * 0.05, o.z + v.z * e * 0.05, v.x * q + r(), v.y * q + r() * 0.6, v.z * q + r(), 0.2 + size * 7 * Math.random(), 0.6 + Math.random() * 1.3, al); } }
  }
  update(dt) {
    const f = this.f, c = this.c, e = this.mesh.instanceMatrix.array; let i = 0; this.landed = 0;
    while (i < this.n) { const k = i * 9; c[k + 4] -= 9.8 * dt; const dr = 1 - 0.35 * dt; c[k + 3] *= dr; c[k + 5] *= dr; c[k] += c[k + 3] * dt; c[k + 1] += c[k + 4] * dt; c[k + 2] += c[k + 5] * dt; const x = c[k], z = c[k + 2]; let g = -99;
      if (f.inside(x, z, f.cell)) { const q = f.at(x, z); const kati = f.solid[q] && f.obj[q] !== 2; g = kati ? -99 : f.G[q] + f.H[q]; if (kati && c[k + 1] < 2.6) { c[k] -= c[k + 3] * dt * 1.5; c[k + 2] -= c[k + 5] * dt * 1.5; c[k + 3] *= -0.25; c[k + 5] *= -0.25; } } else g = c[k + 1] < -30 ? 1e9 : f.ground(x, z);
      if ((c[k + 1] <= g && c[k + 4] < 0.5) || c[k + 1] < -20) { if (c[k + 7] > 0) { if (f.inside(x, z)) f.deposit(x, z, c[k + 7], Math.max(c[k + 6] * 2.2, Math.cbrt(c[k + 7]) * 1.7)); else f.removed += c[k + 7]; this.landed += c[k + 7]; }
        if (Math.random() < 0.12) this.puff(x, g + 0.05, z, c[k + 3] * 0.2, 0.3, c[k + 5] * 0.2, 0.3 + c[k + 6] * 3, 0.9, 0.1); this.n--; c.copyWithin(k, this.n * 9, this.n * 9 + 9); continue; } i++; }
    for (i = 0; i < this.n; i++) { const k = i * 9, s = c[k + 6], a = c[k + 8] + c[k + 1] * 2.5, ca = Math.cos(a) * s, sa = Math.sin(a) * s, o = i * 16; e[o] = ca; e[o + 1] = sa * 0.5; e[o + 2] = -sa; e[o + 3] = 0; e[o + 4] = -sa * 0.5; e[o + 5] = s; e[o + 6] = 0; e[o + 7] = 0; e[o + 8] = sa; e[o + 9] = 0; e[o + 10] = ca; e[o + 11] = 0; e[o + 12] = c[k]; e[o + 13] = c[k + 1]; e[o + 14] = c[k + 2]; e[o + 15] = 1; }
    this.mesh.count = this.n; if (this.n) { this.mesh.instanceMatrix.clearUpdateRanges(); this.mesh.instanceMatrix.addUpdateRange(0, this.n * 16); this.mesh.instanceMatrix.needsUpdate = true; }
    const { pp, pa, pv } = this; i = 0;
    while (i < this.m) { const v = i * 6, p = i * 3; pv[v + 3] -= dt; if (pv[v + 3] <= 0) { this.m--; pp.copyWithin(p, this.m * 3, this.m * 3 + 3); pa.copyWithin(p, this.m * 3, this.m * 3 + 3); pv.copyWithin(v, this.m * 6, this.m * 6 + 6); continue; }
      const dr = Math.exp(-2.2 * dt); pv[v] = pv[v] * dr + this.wind.x * (1 - dr); pv[v + 1] = pv[v + 1] * dr - 0.25 * (1 - dr); pv[v + 2] = pv[v + 2] * dr + this.wind.z * (1 - dr); pp[p] += pv[v] * dt; pp[p + 1] += pv[v + 1] * dt; pp[p + 2] += pv[v + 2] * dt; const t = pv[v + 3] / pv[v + 4]; pa[p] += dt * 0.7; pa[p + 1] = pv[v + 5] * Math.min(1, (1 - t) * 8) * t; i++; }
    this.pg.setDrawRange(0, this.m); if (this.m) for (const n of ['position', 'a']) { const at = this.pg.attributes[n]; at.clearUpdateRanges(); at.addUpdateRange(0, this.m * at.itemSize); at.needsUpdate = true; }
  }
  dispose() { this.scene.remove(this.mesh, this.pts); this.mesh.dispose(); this.pg.dispose(); }
}
export class Snowfall {
  constructor(scene, n = 22000) { const p = new Float32Array(n * 3), s = new Float32Array(n * 2); for (let i = 0; i < n; i++) { p[i * 3] = Math.random(); p[i * 3 + 1] = Math.random(); p[i * 3 + 2] = Math.random(); s[i * 2] = 0.4 + Math.random() ** 2 * 1.4; s[i * 2 + 1] = Math.random() * 6.28; }
    const g = this.g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(p, 3)); g.setAttribute('s', new THREE.BufferAttribute(s, 2)); this.n = n;
    this.u = { uT: { value: new THREE.Vector3() }, uTime: { value: 0 }, uPx: { value: 600 }, uCol: { value: new THREE.Color(1, 1, 1) }, uA: { value: 1 }, uOcc: { value: 1 } };
    this.pts = new THREE.Points(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, uniforms: this.u, vertexShader: `attribute vec2 s; uniform vec3 uT; uniform float uTime, uPx; varying float vA;
      void main(){ vec3 B = vec3(30., 15., 30.); vec3 q = position * B + uT * (.7 + .3 * s.x); q.x += sin(uTime * .8 * s.x + s.y) * .45; q.z += cos(uTime * .7 * s.x + s.y * 1.7) * .45; vec3 w = mod(q - cameraPosition + B * .5, B) - B * .5; vec4 m = viewMatrix * vec4(w + cameraPosition, 1.); float d = -m.z;
      vA = smoothstep(.5, 2.5, d) * (1. - smoothstep(10., 15., length(w.xz))); gl_Position = projectionMatrix * m; gl_PointSize = clamp((.03 * s.x) * uPx / d, 1.2, 26.); vA *= min(1., (.03 * s.x) * uPx / d / 1.2 + .15); }`,
      fragmentShader: `varying float vA; uniform vec3 uCol; uniform float uA, uOcc; void main(){ float d = 1. - smoothstep(.1, .5, length(gl_PointCoord - .5)); float k = d * vA * uA; gl_FragColor = vec4(uCol * k, k * uOcc);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
      }` })); this.pts.frustumCulled = false; this.pts.renderOrder = 6; scene.add(this.pts); this.amount = 0.3; }
  update(dt, wind) { this.u.uTime.value += dt; this.u.uT.value.x += wind.x * dt * 2.2; this.u.uT.value.z += wind.z * dt * 2.2; this.u.uT.value.y -= (1.1 + this.amount * 0.9) * dt; this.g.setDrawRange(0, this.n * Math.min(1, this.amount) | 0); }
}
