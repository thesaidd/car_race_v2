import * as THREE from 'three';
// Hacim taşıyan kar topakları + toz bulutu + yağan taneler
export class Particles {
  constructor(scene, field, U) {
    this.f = field; const N = this.N = 2200, M = this.M = 5000;
    const g = new THREE.IcosahedronGeometry(1, 1), p = g.attributes.position; for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), k = 0.72 + 0.4 * Math.abs(Math.sin(x * 5.1 + y * 3.7) * Math.cos(z * 4.3 - y * 2.1)); p.setXYZ(i, x * k, y * k, z * k); } g.computeVertexNormals();
    this.mesh = new THREE.InstancedMesh(g, new THREE.MeshStandardMaterial({ color: 0xe9f0f8, roughness: 0.85 }), N); this.mesh.frustumCulled = false; this.mesh.castShadow = false; this.mesh.receiveShadow = true; this.mesh.count = 0; scene.add(this.mesh);
    this.c = new Float32Array(N * 9); this.n = 0; // x y z vx vy vz boy hacim dönme
    this.pp = new Float32Array(M * 3); this.pa = new Float32Array(M * 2); this.pv = new Float32Array(M * 6); this.m = 0;
    const pg = this.pg = new THREE.BufferGeometry(); pg.setAttribute('position', new THREE.BufferAttribute(this.pp, 3).setUsage(THREE.DynamicDrawUsage)); pg.setAttribute('a', new THREE.BufferAttribute(this.pa, 2).setUsage(THREE.DynamicDrawUsage)); pg.setDrawRange(0, 0);
    this.puffMat = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { uCol: { value: new THREE.Color(1, 1, 1) }, uPx: { value: 600 }, uOcc: { value: 0.8 } }, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor,
      vertexShader: 'attribute vec2 a; varying float vA; uniform float uPx; void main(){ vec4 m = modelViewMatrix * vec4(position, 1.); vA = a.y * smoothstep(.6, 6., -m.z); gl_Position = projectionMatrix * m; gl_PointSize = min(a.x * uPx / -m.z, 420.); }',
      fragmentShader: `varying float vA; uniform vec3 uCol; uniform float uOcc; void main(){ vec2 q = gl_PointCoord - .5; float d = 1. - smoothstep(0., .5, length(q)); float k = vA * d * d * (3. - 2. * d); gl_FragColor = vec4(uCol * (.95 - q.y * .25) * k, k * uOcc);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
      }` });
    this.pts = new THREE.Points(pg, this.puffMat); this.pts.frustumCulled = false; this.pts.renderOrder = 5; scene.add(this.pts); this.wind = new THREE.Vector3(0.3, 0, 0.1); this.mx = new THREE.Matrix4(); this.scene = scene; this.landed = 0;
  }
  clump(x, y, z, vx, vy, vz, size, vol) { if (this.n >= this.N) { if (vol > 0) { const f = this.f, h = Math.max(0, y - (f.inside(x, z) ? f.ground(x, z) : y - 0.5)), t = (vy + Math.sqrt(Math.max(0, vy * vy + 19.6 * h))) / 9.8 * 0.92, X = x + vx * t, Z = z + vz * t; if (f.inside(X, Z)) f.deposit(X, Z, vol, Math.max(size * 2.2, Math.cbrt(vol) * 1.7)); else f.removed += vol; } return; } this.c.set([x, y, z, vx, vy, vz, size, vol, Math.random() * 9], this.n++ * 9); }
  puff(x, y, z, vx, vy, vz, size, life, alpha) { if (this.m >= this.M) return; const k = this.m++; this.pp.set([x, y, z], k * 3); this.pa.set([size, 0], k * 2); this.pv.set([vx, vy, vz, life, life, alpha], k * 6); }
  // Hacmi çok sayıda topağa bölerek fırlat
  spray(vol, o, v, spread, n, size = 0.05, puff = 0.5) {
    if (vol <= 1e-7) return; n = Math.max(1, n | 0); const r = () => (Math.random() - 0.5) * 2 * spread;
    for (let i = 0; i < n; i++) { const k = 0.8 + Math.random() * 0.4; this.clump(o.x + r() * 0.06, o.y + r() * 0.05, o.z + r() * 0.06, v.x * k + r(), v.y * k + r() * 0.7, v.z * k + r(), size * (0.45 + Math.random()), vol / n); if (Math.random() < puff) this.puff(o.x, o.y, o.z, v.x * 0.8 * k + r(), v.y * 0.8 * k + r() * 0.5, v.z * 0.8 * k + r(), 0.4 + size * 9 * Math.random(), 0.8 + Math.random() * 1.4, 0.2); }
  }
  update(dt) {
    const f = this.f, c = this.c, e = this.mesh.instanceMatrix.array; let i = 0; this.landed = 0;
    while (i < this.n) { const k = i * 9; c[k + 4] -= 9.8 * dt; const dr = 1 - 0.35 * dt; c[k + 3] *= dr; c[k + 5] *= dr; c[k] += c[k + 3] * dt; c[k + 1] += c[k + 4] * dt; c[k + 2] += c[k + 5] * dt; const x = c[k], z = c[k + 2]; let g = -99;
      if (f.inside(x, z, f.cell)) { const q = f.at(x, z); g = f.solid[q] ? -99 : f.G[q] + f.H[q]; if (f.solid[q] && c[k + 1] < 2.6) { c[k] -= c[k + 3] * dt * 1.5; c[k + 2] -= c[k + 5] * dt * 1.5; c[k + 3] *= -0.25; c[k + 5] *= -0.25; } } else g = c[k + 1] < -30 ? 1e9 : f.ground(x, z);
      if ((c[k + 1] <= g && c[k + 4] < 0.5) || c[k + 1] < -20) { if (c[k + 7] > 0) { if (f.inside(x, z)) f.deposit(x, z, c[k + 7], Math.max(c[k + 6] * 2.2, Math.cbrt(c[k + 7]) * 1.7)); else f.removed += c[k + 7]; this.landed += c[k + 7]; }
        if (Math.random() < 0.12) this.puff(x, g + 0.05, z, c[k + 3] * 0.2, 0.3, c[k + 5] * 0.2, 0.3 + c[k + 6] * 3, 0.9, 0.1); this.n--; c.copyWithin(k, this.n * 9, this.n * 9 + 9); continue; } i++; }
    for (i = 0; i < this.n; i++) { const k = i * 9, s = c[k + 6], a = c[k + 8] + c[k + 1] * 2.5, ca = Math.cos(a) * s, sa = Math.sin(a) * s, o = i * 16; e[o] = ca; e[o + 1] = sa * 0.5; e[o + 2] = -sa; e[o + 3] = 0; e[o + 4] = -sa * 0.5; e[o + 5] = s; e[o + 6] = 0; e[o + 7] = 0; e[o + 8] = sa; e[o + 9] = 0; e[o + 10] = ca; e[o + 11] = 0; e[o + 12] = c[k]; e[o + 13] = c[k + 1]; e[o + 14] = c[k + 2]; e[o + 15] = 1; }
    this.mesh.count = this.n; if (this.n) { this.mesh.instanceMatrix.clearUpdateRanges(); this.mesh.instanceMatrix.addUpdateRange(0, this.n * 16); this.mesh.instanceMatrix.needsUpdate = true; }
    const { pp, pa, pv } = this; i = 0;
    while (i < this.m) { const v = i * 6, p = i * 3; pv[v + 3] -= dt; if (pv[v + 3] <= 0) { this.m--; pp.copyWithin(p, this.m * 3, this.m * 3 + 3); pa.copyWithin(i * 2, this.m * 2, this.m * 2 + 2); pv.copyWithin(v, this.m * 6, this.m * 6 + 6); continue; }
      const dr = Math.exp(-2.2 * dt); pv[v] = pv[v] * dr + this.wind.x * (1 - dr); pv[v + 1] = pv[v + 1] * dr - 0.25 * (1 - dr); pv[v + 2] = pv[v + 2] * dr + this.wind.z * (1 - dr); pp[p] += pv[v] * dt; pp[p + 1] += pv[v + 1] * dt; pp[p + 2] += pv[v + 2] * dt; const t = pv[v + 3] / pv[v + 4]; pa[i * 2] += dt * 0.7; pa[i * 2 + 1] = pv[v + 5] * Math.min(1, (1 - t) * 8) * t; i++; }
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
