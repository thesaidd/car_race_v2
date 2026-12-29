import * as THREE from 'three';
import { inflateSync } from 'three/examples/jsm/libs/fflate.module.js';
import { globals } from '../world/mats.js';
import { noiseTexture } from '../snow/noise.js';
import { baytlar } from '../game/paket.js';
import veri from '../assets/arac/arac.bin';
// Araç modelleri: tools/arac altındaki betiklerle Blender'da üretilir (bkz. README)
let paket, K, taban; export const aracHazirla = async () => { paket ||= await baytlar(veri); }; const coz = (o, l) => inflateSync(paket.subarray(o, o + l));
export const kafa = () => { if (K) return K; const n = new DataView(paket.buffer, paket.byteOffset).getUint32(0, true); K = JSON.parse(new TextDecoder().decode(coz(4, n))); taban = 4 + n; return K; };
// ---- malzeme tablosu: renk, pürüz, metal, vernik, kir payı, kar payı, ışıma
const P = (c, r = 0.5, m = 0, v = 0, kir = 0.5, kar = 1, e = null, g = 0) => ({ c, r, m, v, kir, kar, e, g });
export const PALET = {
  govde: P(0xb3171c, 0.36, 0, 1, 1), govde2: P(0xe9edf0, 0.36, 0, 1, 1), siyah: P(0x0c0d0f, 0.5), parlak: P(0x08090b, 0.12, 0, 0.6), plastik: P(0x17191c, 0.72, 0, 0, 1), sase: P(0x15171a, 0.6, 0.2, 0, 1.2), derz: P(0x030304, 1, 0, 0, 0, 0), astar: P(0x090a0b, 0.95, 0, 0, 0.8, 0.3),
  lastik: P(0x0e0f10, 0.86, 0, 0, 0.42, 2), jant: P(0xb4babf, 0.32, 0.85, 0, 1), jant2: P(0xe4e8ea, 0.4, 0, 0.6, 1), celik: P(0x8b9298, 0.36, 0.9, 0, 0.5), krom: P(0xe3e8ec, 0.07, 1, 0, 0.3), dokum: P(0x2b2e31, 0.7, 0.5, 0, 1), bicak: P(0xa4aaae, 0.3, 0.95, 0, 0.1, 0.6), paslı: P(0x5a3a28, 0.9, 0.3), hortum: P(0x0b0c0d, 0.42, 0, 0, 0.4, 0.5),
  ayna: P(0xffffff, 0.02, 1, 0, 0, 0), yansitici: P(0xf4f6f8, 0.09, 1, 0, 0, 0), far: P(0xb4bec8, 0.07, 0.75, 0, 0, 0, 0xfff1d6, 9), gunduz: P(0xb9c3cb, 0.25, 0, 0, 0, 0, 0xeaf3ff, 6), stop: P(0x5a0508, 0.16, 0, 1, 0.3, 0.3, 0xff1a0c, 1), fren: P(0x5a0508, 0.16, 0, 1, 0.3, 0.3, 0xff1a0c, 1), sinyal: P(0x9a4206, 0.18, 0, 1, 0.3, 0.3, 0xff7a08, 1), geri: P(0xd9dee2, 0.16, 0, 1, 0.3, 0.3, 0xffffff, 1), tepe: P(0xc25a04, 0.16, 0, 1, 0, 0.4, 0xff8a10, 4), tepe2: P(0xc25a04, 0.16, 0, 1, 0, 0.4, 0xff8a10, 4), islamba: P(0xffffff, 0.2, 0, 0, 0, 0, 0xeaf3ff, 7), kirmizi_reflektor: P(0x9d0a0c, 0.2, 0, 1, 0.6, 0.4), mavi_isik: P(0x1b4fa0, 0.2, 0, 1, 0, 0, 0x3a8bff, 3),
  koltuk: P(0x1d2024, 0.95, 0, 0, 0, 0), koltuk2: P(0x3a3f46, 0.92, 0, 0, 0, 0), doseme: P(0x25282c, 0.85, 0, 0, 0, 0), doseme2: P(0x565b60, 0.85, 0, 0, 0, 0), gosterge: P(0x050607, 0.1, 0, 1, 0, 0, 0xbfe0ff, 0.5), ekran: P(0x03060a, 0.12, 0, 0.6, 0, -1, 0x7fd0ff, 1.1), dugme: P(0xb5171b, 0.4, 0, 0, 0, 0),
  yazi: P(0xf2f4f5, 0.42, 0, 0.4, 0.7, 0.7), yazi2: P(0x101214, 0.42, 0, 0.4, 0.7, 0.7), serit_k: P(0xc4161a, 0.34, 0, 0.6, 0.8, 0.8), serit_b: P(0xf3f4f2, 0.34, 0, 0.6, 0.8, 0.8), serit_s: P(0xf4b400, 0.34, 0, 0.6, 0.8, 0.8), plaka: P(0xf2f3f1, 0.4, 0, 0.5, 0.9), plaka_m: P(0x123f9c, 0.4, 0, 0.5, 0.9), turuncu: P(0xe8590c, 0.42, 0, 0.7, 0.8), sari: P(0xf2a900, 0.4, 0, 0.7, 0.9), kirmizi: P(0xb3171c, 0.4, 0, 0.7, 0.8), mavi: P(0x1f5fa8, 0.4, 0, 0.7, 0.8), beyaz: P(0xe9edf0, 0.4, 0, 0.6, 0.8), yesil: P(0x2f6b3c, 0.5, 0, 0.4, 0.8), gri: P(0x6a7076, 0.55, 0.1, 0, 0.9), krem: P(0xd9d0b8, 0.5, 0, 0.3, 0.8),
  kar: P(0xe9eff7, 0.9, 0, 0, 0, 0), tuz: P(0xb9b2a6, 0.95, 0, 0, 0, 0.6), ahsap: P(0x6d4c2f, 0.85, 0, 0, 0.5), firca: P(0x23395c, 0.95, 0, 0, 0.3, 1.6), halat: P(0x8d949a, 0.5, 0.7, 0, 0.5), cam: P(0x0a1216, 0.04, 0, 0, 0.3, 0.1), cam_koyu: P(0x050708, 0.04, 0, 0, 0.4, 0.3), cam_far: P(0xffffff, 0.03, 0, 0, 0.2, 0.6), yazig: P(0xf2f4f5, 0.42, 0, 0.4, 0.7, 0.7),
};
const NM = 80, ortak = `
varying vec4 vPa; varying vec4 vPb; varying vec4 vPe; varying vec4 vOp;`; // vPe.w: gölge, vOp.w: yerden yükseklik
function malzeme(cam, U) {
  const m = new THREE.MeshPhysicalMaterial({ color: 0xffffff, roughness: 1, metalness: 1, clearcoat: cam ? 0 : 1, clearcoatRoughness: 0.06 }); if (cam) { m.transparent = true; m.depthWrite = false; m.blending = THREE.CustomBlending; m.blendSrc = THREE.OneFactor; m.blendDst = THREE.OneMinusSrcAlphaFactor; m.envMapIntensity = 1.5; }
  m.onBeforeCompile = s => { Object.assign(s.uniforms, U, { uSnowAmt: globals.uSnowAmt, tNz: { value: noiseTexture() } });
    s.vertexShader = s.vertexShader.replace('#include <common>', `#include <common>\nattribute vec4 aV; uniform highp sampler2D uPal; uniform float uYer;${ortak}`).replace('#include <begin_vertex>', `#include <begin_vertex>
      int mid = int(aV.y + .5); vPa = texelFetch(uPal, ivec2(mid, 0), 0); vPb = texelFetch(uPal, ivec2(mid, 1), 0); vPe = vec4(texelFetch(uPal, ivec2(mid, 2), 0).rgb, aV.x / 42.);
      vec4 wq = vec4(transformed, 1.);
      #ifdef USE_INSTANCING
        wq = instanceMatrix * wq;
      #endif
      wq = modelMatrix * wq; vOp = vec4(transformed, aV.z > .5 && aV.z < 1.5 ? .3 : wq.y - uYer); // kir ve kar deseni parçaya yapışık durur
      if (aV.z > 1.5) vPb.zw = vec2(0.); // kabin içi: ne kir ne kar`);
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>\nuniform float uSnowAmt; uniform sampler2D tNz; uniform vec4 uKir;${ortak} float kKar, kKir, gAo;`)
      .replace('#include <color_fragment>', 'diffuseColor.rgb = vPa.rgb; gAo = vPe.w;').replace('#include <roughnessmap_fragment>', 'float roughnessFactor = vPa.a;').replace('#include <metalnessmap_fragment>', 'float metalnessFactor = vPb.x;')
      .replace('#include <normal_fragment_maps>', `
        vec3 wn = inverseTransformDirection(normal, viewMatrix); vec4 z1 = texture2D(tNz, vOp.xz * .55 + vOp.y * vec2(.31, .43)), z2 = texture2D(tNz, vOp.zy * 1.9 + vOp.x * .7); float z = z1.r * .65 + z2.g * .35;
        // yol tuzu ve sıçrayan kir: aşağıda, arkaya doğru ve girintilerde
        kKir = uKir.x * vPb.z * clamp(smoothstep(uKir.y, .1, vOp.w + (z - .5) * .9) * (.45 + .9 * z2.r) + (1. - gAo) * .28 * smoothstep(uKir.y * 1.6, .3, vOp.w), 0., 1.) * step(.001, vPb.z);
        // üstte biriken kar: önce oyuklarda ve geniş düzlüklerde tutar, kenarı yumuşaktır, kalınlığı ışığı büker (uKir.z: miktar)
        float k1 = texture2D(tNz, vOp.xz * .19 + vOp.y * .13, 1.5).r, k2 = texture2D(tNz, vOp.xz * .57 + .37, 2.5).r, kn = k1 * .5 + k2 * .3 + texture2D(tNz, vOp.xz * 1.9 + .71).r * .2, km = clamp(uSnowAmt * vPb.w, 0., 1.);
        float kt = (uKir.z * 1.15 + (1. - gAo) * min(1., uKir.z * 2.5) * .3 - kn + .08) * km - (1. - km), dz = smoothstep(.52, .86, wn.y + (kn - .45) * .5);
        kKar = smoothstep(0., .16, kt) * dz + step(1.5, vPb.w) * uKir.w * uSnowAmt * smoothstep(.62, .3, gAo + (z2.r - .5) * .5); kKar = clamp(kKar, 0., 1.);
        { float kh = smoothstep(-.04, .4, kt + kn - k1 * .6 - k2 * .4) * smoothstep(.3, .9, wn.y) * .035 * smoothstep(26., 9., length(vViewPosition)); vec3 sx = dFdx(vViewPosition), sy = dFdy(vViewPosition), r1 = cross(sy, normal), r2 = cross(normal, sx); float dt = dot(sx, r1); if (abs(dt) > 1e-12) normal = normalize(abs(dt) * normal + sign(dt) * (dFdx(kh) * r1 + dFdy(kh) * r2)); }
        diffuseColor.rgb = mix(mix(diffuseColor.rgb, vec3(.33, .325, .32), kKir * .72), vec3(.86, .9, .95), kKar); roughnessFactor = mix(mix(roughnessFactor, .82, kKir), .9, kKar); metalnessFactor *= (1. - kKir * .8) * (1. - kKar);`)
      .replace('#include <emissivemap_fragment>', `totalEmissiveRadiance = vPe.rgb * (1. - kKar * .7);
        if (vPb.w < -.5) { // ekran: koyu zeminde yükselti çizgileri, yol ve konum noktası
          vec2 eq = vOp.xy * vec2(1., 1.25); float en = texture2D(tNz, eq * .31 + .37).r * 11., ef = fwidth(en) + .03, cz = smoothstep(ef * 1.5, 0., abs(fract(en) - .5)), yl = smoothstep(.0045, .002, abs(fract(eq.x * 4.3 + .35 * sin(eq.y * 21.)) - .5) / 4.3);
          totalEmissiveRadiance = vPe.rgb * (.045 + .035 * floor(en) / 11. + .2 * cz) + vec3(1., .62, .2) * yl * .9 * step(.01, vPe.r); }`)
      .replace('#include <lights_physical_fragment>', `#include <lights_physical_fragment>\n#ifdef USE_CLEARCOAT\n material.clearcoat = clamp(vPb.y * (1. - kKir) * (1. - kKar), 0., 1.);\n#endif`)
      .replace('#include <aomap_fragment>', `{ float so = computeSpecularOcclusion(saturate(dot(geometryNormal, geometryViewDir)), gAo, material.roughness); reflectedLight.indirectDiffuse *= gAo; reflectedLight.indirectSpecular *= so; float dk = smoothstep(0., .5, gAo); reflectedLight.directDiffuse *= dk; reflectedLight.directSpecular *= dk;
        #ifdef USE_CLEARCOAT
          clearcoatSpecularIndirect *= so; clearcoatSpecularDirect *= dk;
        #endif
      }`);
    if (cam) s.fragmentShader = s.fragmentShader.replace('#include <opaque_fragment>', 'float a0 = clamp(vPb.y + kKir * .35 + kKar * .9, 0., 1.); gl_FragColor = vec4(totalDiffuse * a0 + totalSpecular * (1. - kKar), a0);').replace('#include <premultiplied_alpha_fragment>', ''); };
  m.customProgramCacheKey = () => 'arac' + (cam ? 1 : 0); return m;
}
// ---- ağlar: bir kez çözülür, bütün örnekler paylaşır
const ON = {}, TEK = {}, IC = new Set(['direksiyon', 'gaz', 'frenkol']);
function dugumler(k) {
  if (ON[k]) return ON[k]; const h = kafa().arac[k], z = coz(taban + h.b[0], h.b[1]), D = {};
  const dz = ([o, l], n, c) => { const m = l / 2, r = new Int32Array(m); for (let k = 0; k < c; k++) { let s = 0; for (let i = 0; i < n; i++) { const v = z[o + k * n + i] | z[o + m + k * n + i] << 8; s += v & 1 ? -((v + 1) >> 1) : v >> 1; r[i * c + k] = s; } } return r; };
  for (const ad in h.d) { const d = h.d[ad]; D[ad] = { y: d.y, r: d.r, u: d.u, g: [0, 1].map(cam => { const L = d.g.filter(q => q.c === cam); if (!L.length) return null; let nv = 0, nf = 0; for (const q of L) { nv += q.n * (1 + q.s); nf += q.f * (1 + q.s); }
    const pos = new Float32Array(nv * 3), nor = new Float32Array(nv * 3), av = new Uint8Array(nv * 4), ix = nv > 65535 ? new Uint32Array(nf * 3) : new Uint16Array(nf * 3); let v0 = 0, i0 = 0;
    for (const q of L) { const n = q.n, p = dz(q.p, n, 3), o = dz(q.q, n, 2), id = new Uint32Array(q.f * 3); let s = 0, hw = 0; for (let i = 0; i < n; i++) { s = (s + z[q.a[0] + i]) & 255; av[(v0 + i) * 4] = s; }
      let j = 0; for (const [m, c] of q.m) for (let i = 0; i < c; i++) { av[(v0 + j) * 4 + 1] = m; av[(v0 + j++) * 4 + 2] = d.d || (IC.has(ad) ? 2 : 0); }
      for (let i = 0; i < n; i++) { const w = v0 + i; for (let k = 0; k < 3; k++) pos[w * 3 + k] = p[i * 3 + k] * q.k; let x = o[i * 2] / 1023, y = o[i * 2 + 1] / 1023, c = 1 - Math.abs(x) - Math.abs(y); if (c < 0) { const a = x; x = (1 - Math.abs(y)) * (x < 0 ? -1 : 1); y = (1 - Math.abs(a)) * (y < 0 ? -1 : 1); } const l = Math.hypot(x, y, c); nor[w * 3] = x / l; nor[w * 3 + 1] = y / l; nor[w * 3 + 2] = c / l; }
      const m = q.f * 3; for (let i = 0; i < m; i++) { const v = hw - (z[q.i[0] + i] | z[q.i[0] + m + i] << 8); if (v === hw) hw++; ix[i0 + i] = v0 + v; } i0 += m;
      if (q.s) { for (let i = 0; i < n; i++) { const a = v0 + i, b = a + n; pos[b * 3] = -pos[a * 3]; pos[b * 3 + 1] = pos[a * 3 + 1]; pos[b * 3 + 2] = pos[a * 3 + 2]; nor[b * 3] = -nor[a * 3]; nor[b * 3 + 1] = nor[a * 3 + 1]; nor[b * 3 + 2] = nor[a * 3 + 2]; av[b * 4] = av[a * 4]; av[b * 4 + 1] = av[a * 4 + 1]; av[b * 4 + 2] = av[a * 4 + 2]; } for (let i = 0; i < m; i += 3) { ix[i0 + i] = ix[i0 - m + i] + n; ix[i0 + i + 1] = ix[i0 - m + i + 2] + n; ix[i0 + i + 2] = ix[i0 - m + i + 1] + n; } i0 += m; } v0 += n * (1 + q.s); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.BufferAttribute(nor, 3)); g.setAttribute('aV', new THREE.BufferAttribute(av, 4)); g.setIndex(new THREE.BufferAttribute(ix, 1)); g.computeBoundingSphere(); g.computeBoundingBox(); return g; }) }; }
  return ON[k] = D;
}
// park hâlindeki araç: gövde ve tekerler tek ağ
export function tekParca(k) {
  if (TEK[k]) return TEK[k]; const D = dugumler(k), T = kafa().arac[k].t, L = [[D.govde.g[0], 0, 0, 0, 1]]; for (const a in T) for (const q of T[a]) L.push([D[a].g[0], ...q]); let nv = 0, ni = 0; for (const [g] of L) { nv += g.attributes.position.count; ni += g.index.count; }
  const pos = new Float32Array(nv * 3), nor = new Float32Array(nv * 3), av = new Uint8Array(nv * 4), ix = new Uint32Array(ni); let v = 0, i = 0; for (const [g, x, y, z, s] of L) { const p = g.attributes.position.array, n = g.attributes.normal.array, a = g.attributes.aV.array, m = p.length / 3; for (let q = 0; q < m; q++) { const w = v + q; pos[w * 3] = p[q * 3] * s + x; pos[w * 3 + 1] = p[q * 3 + 1] + y; pos[w * 3 + 2] = p[q * 3 + 2] * s + z; nor[w * 3] = n[q * 3] * s; nor[w * 3 + 1] = n[q * 3 + 1]; nor[w * 3 + 2] = n[q * 3 + 2] * s; av[w * 4] = a[q * 4]; av[w * 4 + 1] = a[q * 4 + 1]; } for (const q of g.index.array) ix[i++] = q + v; v += m; }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.BufferAttribute(nor, 3)); g.setAttribute('aV', new THREE.BufferAttribute(av, 4)); g.setIndex(new THREE.BufferAttribute(ix, 1)); g.computeBoundingSphere(); g.computeBoundingBox(); return TEK[k] = g;
}
const _c = new THREE.Color(), _a = new THREE.Vector3(), _b = new THREE.Vector3(), _m = new THREE.Matrix4();
const CAM = { cam: 0.42, cam_koyu: 0.8, cam_far: 0.06 };
export class Model {
  // renk: {govde: 0x.., ...} tablo üstüne yazar. kir: miktar, yükseklik, yatay kar, oyuk kar
  constructor(k, { renk = {}, kir = [0.7, 0.9, 0.24, 0.8], golge = true, tek = false } = {}) {
    const h = kafa(), t = this.t = new Float32Array(NM * 12); this.h = h.arac[k]; this.no = {}; this.isik = {}; this.pal = new THREE.DataTexture(t, NM, 3, THREE.RGBAFormat, THREE.FloatType); this.U = { uPal: { value: this.pal }, uYer: { value: 0 }, uKir: { value: new THREE.Vector4(...kir) } };
    h.malz.forEach((a, i) => { const r = renk[a], q = { ...(PALET[a] || P(0xff00ff)), ...(typeof r === 'object' ? r : r !== undefined ? { c: r } : {}) }; if (!PALET[a]) console.warn('malzeme yok', a); this.no[a] = i; _c.set(q.c); t.set([_c.r, _c.g, _c.b, q.r], i * 4); t.set([q.m, CAM[a] ?? q.v, q.kir, q.kar], (NM + i) * 4); if (q.e) { _c.set(q.e); this.isik[a] = [_c.r, _c.g, _c.b, q.g, -1]; this.yak(a, 1); } }); this.pal.needsUpdate = true;
    this.mo = malzeme(false, this.U); this.mc = malzeme(true, this.U); this.k = new THREE.Group(); this.d = {}; if (tek) { const m = new THREE.Mesh(tekParca(k), this.mo); m.castShadow = golge; m.receiveShadow = true; this.k.add(m); return; } const D = dugumler(k);
    for (const a in D) { const d = D[a], g = new THREE.Group(); g.name = a; g.position.fromArray(d.y); g.rotation.set(d.r[0], d.r[1], d.r[2], 'YXZ'); d.g.forEach((q, cam) => { if (!q) return; const m = new THREE.Mesh(q, cam ? this.mc : this.mo); m.castShadow = golge && !cam; m.receiveShadow = !cam; if (cam) m.renderOrder = 3; g.add(m); }); this.d[a] = g; }
    for (const a in D) (this.d[D[a].u] || this.k).add(this.d[a]);
  }
  yak(a, s) { const i = this.no[a], q = this.isik[a]; if (!q || q[4] === s) return; q[4] = s; for (let k = 0; k < 3; k++) this.t[(NM * 2 + i) * 4 + k] = q[k] * q[3] * s; this.pal.needsUpdate = true; } // s: 0 kapalı, 1 tam
  renkle(a, c) { const i = this.no[a]; if (i === undefined) return; _c.set(c); this.t.set([_c.r, _c.g, _c.b], i * 4); this.pal.needsUpdate = true; }
  kopya(a) { const o = this.d[a], g = new THREE.Group(); for (const m of o.children) if (m.isMesh) { const n = new THREE.Mesh(m.geometry, m.material); n.castShadow = m.castShadow; n.receiveShadow = m.receiveShadow; n.renderOrder = m.renderOrder; g.add(n); } return g; }
  // tekerler: başlıktaki yerlere birer kopya; dönen grup s, yön veren grup p
  tekerler() { const L = [], T = this.h.t || {}; for (const a in T) { for (const [x, y, z, s] of T[a]) { const p = new THREE.Group(), g = this.kopya(a); p.position.set(x, y, z); if (s < 0) g.children.forEach(m => { m.rotation.y = Math.PI; }); p.add(g); this.k.add(p); L.push({ a, p, s: g, x, z, rad: y }); } this.d[a].removeFromParent(); } return L; }
  // paletler: pabuçlar oval yol boyunca dizilir; sür(yan, yol) yolu metre olarak ilerletir
  palet() {
    const q = this.h.palet; if (!q) return null; const o = this.d[q.d], per = 4 * q.l + 2 * Math.PI * q.r, M = [1, -1].map(() => o.children.map(m => { const n = new THREE.InstancedMesh(m.geometry, m.material, q.n); n.castShadow = n.receiveShadow = true; this.k.add(n); return n; })); o.removeFromParent();
    const sur = (i, yol) => { const x = i ? -q.x : q.x; for (let j = 0; j < q.n; j++) { let d = ((j / q.n * per + yol) % per + per) % per, y, z, a; if (d < 2 * q.l) { z = -q.l + d; y = q.r; a = 0; } else if ((d -= 2 * q.l) < Math.PI * q.r) { a = d / q.r; z = q.l + Math.sin(a) * q.r; y = Math.cos(a) * q.r; } else if ((d -= Math.PI * q.r) < 2 * q.l) { z = q.l - d; y = -q.r; a = Math.PI; } else { a = (d - 2 * q.l) / q.r; z = -q.l - Math.sin(a) * q.r; y = -Math.cos(a) * q.r; a += Math.PI; } _m.makeRotationX(a).setPosition(x, q.y + y, z); for (const n of M[i]) n.setMatrixAt(j, _m); } for (const n of M[i]) n.instanceMatrix.needsUpdate = true; }; sur(0, 0); sur(1, 0); return sur;
  }
  // kabin içinden bakarken camlar açılır
  saydam(k) { for (const a of ['cam', 'cam_koyu']) { const i = this.no[a]; if (i !== undefined) this.t[(NM + i) * 4 + 1] = CAM[a] * k; } this.pal.needsUpdate = true; }
  // genişletme: ortadaki yazı ve uçlar bozulmaz, aradaki düz sac uzar. ek: her yana eklenen metre
  genis(a, ek, x0, x1) { for (const m of this.d[a].children) if (m.isMesh) { const g = m.userData.as ||= m.geometry, p = g.attributes.position, q = p.array.slice(); for (let i = 0; i < q.length; i += 3) { const b = Math.abs(q[i]); if (b > x0) q[i] += Math.sign(q[i]) * ek * Math.min(1, (b - x0) / (x1 - x0)); } if (m.geometry !== g) m.geometry.dispose(); const n = new THREE.BufferGeometry(); for (const k in g.attributes) n.setAttribute(k, k === 'position' ? new THREE.BufferAttribute(q, 3) : g.attributes[k]); n.setIndex(g.index); n.computeBoundingSphere(); n.computeBoundingBox(); m.geometry = n; } }
  yer(a, p, o) { o.fromArray(p); for (let g = this.d[a]; g && g !== this.k; g = g.parent) { g.updateMatrix(); o.applyMatrix4(g.matrix); } return o; } // düğümdeki noktanın araçtaki yeri
  // hidrolik silindirler: gövde ile mil iki bağlantı noktası arasında birbirine döner
  hidro() { for (const [k, na, pa, nb, pb] of this.h.h || []) { this.yer(na, pa, _a); this.yer(nb, pb, _b); const dx = _b.x - _a.x, dy = _b.y - _a.y, dz = _b.z - _a.z, rx = -Math.asin(dy / Math.hypot(dx, dy, dz)), ry = Math.atan2(dx, dz), g = this.d[k + '#g'], m = this.d[k + '#m']; g.position.copy(_a); g.rotation.set(rx, ry, 0); m.position.copy(_b); m.rotation.set(-rx, ry + Math.PI, 0); } }
  zemin(y) { this.U.uYer.value = y; } // aracın bastığı yerin yüksekliği
  dispose() { this.k.removeFromParent(); this.k.traverse(m => { if (m.userData.as) m.geometry.dispose(); if (m.isInstancedMesh) m.dispose(); }); this.mo.dispose(); this.mc.dispose(); this.pal.dispose(); }
}
export const aracVar = k => !!kafa().arac[k];
