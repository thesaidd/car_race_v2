import * as THREE from 'three';
import { TILE } from './field.js';
import { noiseTexture } from './noise.js';

const C = 64; // parça başına hücre
const PARS = /* glsl */`
uniform sampler2D tSnow, tGround, tKay, tSplat, tDecal, tNoise;
uniform vec4 uRect; uniform vec2 uTexel; uniform float uCell, uTime, uHint, uOutline, uBaseSnow, uSparkle, uLump;
uniform vec3 uSunDir, uSunCol, uGovB; uniform vec4 uGov, uSac, uSacB; varying vec3 vWp; varying vec2 vF;
// tGround: r nesne üstü (kenarda dışa taşırılmış), g nesne maskesi (0.5 sınır, hücre başına 1/18), b bölge, a zemin
// tKay: nesne ve duvar içindeki hücreler karı en yakın açık hücreden okur (xy kayma, z sönüm, w sınıra uzaklık): kar gövdeye dayanır, kenarı diş diş olmaz
float kabar(float g, float h){ return h * tanh(max(0., g - .5) * 40. * uCell / max(h, .004)); } // nesne üstündeki kar kenara doğru yuvarlanarak incelir
vec4 karY(vec2 uv){ vec4 k = texture2D(tKay, uv), s = texture2D(tSnow, uv + k.xy); s.r *= k.z; return s; }`;
const FRAG_FN = /* glsl */`
float selfSh = 1.0, snCov = 1.0, snAO = 1.0, gunes = 0.0; vec3 snEmit = vec3(0.0), snPar = vec3(0.0);
#ifdef OUTER
float totH(vec2 uv){ return 0.0; }
#else
#ifdef NESNE
float totH(vec2 uv){ vec4 q = texture2D(tGround, uv); return kabar(q.g, texture2D(tSnow, uv).r) + q.r; }
#else
float totH(vec2 uv){ return karY(uv).r + texture2D(tGround, uv).a; }
#endif
float golH(vec2 uv){ vec4 q = texture2D(tGround, uv); return texture2D(tSnow, uv).r + mix(q.a, q.r, smoothstep(.46, .54, q.g)); }
#endif
float h21(vec2 p){ vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec3 h23(vec2 p){ vec3 q = fract(vec3(p.xyx) * vec3(.1031, .1030, .0973)); q += dot(q, q.yxz + 33.33); return fract((q.xxy + q.yzz) * q.zyx); }
vec2 rot(vec2 p){ return mat2(.8, .6, -.6, .8) * p; }`;
const FRAG_MAIN = /* glsl */`
  vec3 wN; float dist = length(vViewPosition); vec2 P2 = vWp.xz;
  vec4 nA = texture2D(tNoise, P2 * .25), nB = texture2D(tNoise, rot(P2) * .11), nC = texture2D(tNoise, P2 * 1.9);
  float fade = 1.0 - smoothstep(25.0, 70.0, dist);
#ifdef OUTER
  float hs = uBaseSnow, dst = 0.0, wet = 0.0, grm = 0.0; float obj = 0.0, zon = 0.0;
  wN = normalize(cross(dFdx(vWp), dFdy(vWp))); if (wN.y < 0.0) wN = -wN; wN = normalize(mix(wN, vNw, .85));
  if (all(greaterThan(vF, vec2(.0005))) && all(lessThan(vF, vec2(.9995)))) discard;
#else
  vec4 gr = texture2D(tGround, vF);
#ifdef NESNE
  vec4 sn = texture2D(tSnow, vF); sn.r = kabar(gr.g, sn.r);
#else
  vec4 sn = karY(vF); float kd = texture2D(tKay, vF).w;
#endif
  float hs = sn.r, dst = sn.g, wet = sn.b, grm = sn.a, obj = gr.g, zon = gr.b;
#ifdef NESNE
  if (obj < .5 || hs < .02 + .012 * nC.a) discard;
#else
  float alt = smoothstep(.49, .56, kd); dst *= 1.0 - alt; wet = max(wet * (1.0 - alt), alt * .25); zon *= 1.0 - alt;
#endif
  vec2 e = uTexel * clamp(fwidth(vF.x) / uTexel.x, 1.0, 6.0); float ec = e.x / uTexel.x * uCell;
  float hl = totH(vF - vec2(e.x, 0.)), hr = totH(vF + vec2(e.x, 0.)), hd = totH(vF - vec2(0., e.y)), hu = totH(vF + vec2(0., e.y)), h0 = totH(vF);
  wN = vec3(hl - hr, 2.0 * ec, hd - hu); 
  // çukurlarda ortam karartması
  float r1 = .22 / uCell; vec2 o = uTexel * r1; float mn = (totH(vF + vec2(o.x, 0.)) + totH(vF - vec2(o.x, 0.)) + totH(vF + vec2(0., o.y)) + totH(vF - vec2(0., o.y))) * .25;
  float mn2 = (totH(vF + o * 2.2) + totH(vF - o * 2.2) + totH(vF + vec2(o.x, -o.y) * 2.2) + totH(vF - vec2(o.x, -o.y) * 2.2)) * .25;
  snAO = clamp(1.0 - 1.5 * max(0.0, mn - h0) - .8 * max(0.0, mn2 - h0), .32, 1.0);
#ifndef NESNE
  float drn = smoothstep(.02, .3, hs); snAO *= mix(mix(1.0, .6, smoothstep(.2, .5, kd)), mix(1.0, .78, smoothstep(.36, .5, kd)), drn) * mix(1.0, .22, smoothstep(.5, .72, kd) * (1.0 - drn)); // nesnenin dibi ve altı: temas gölgesi
#endif
  { vec2 q = vWp.xz - uGov.xy, b = abs(vec2(dot(q, vec2(uGov.w, -uGov.z)), dot(q, uGov.zw))) - uGovB.xy; snAO *= 1.0 - uGovB.z * smoothstep(.55, -.35, length(max(b, 0.)) + min(max(b.x, b.y), 0.)); } // aracın ve yürüyenin altındaki yumuşak gölge
  // güneşe doğru yürüyen yumuşak öz gölge
  float ly = max(uSunDir.y, .02); vec2 ld = uSunDir.xz; float t = uCell * 1.5 + .02, jt = h21(gl_FragCoord.xy) ;
  t *= .7 + .6 * jt;
  for (int k = 0; k < 11; k++) { vec2 q = vF + ld * t / uRect.zw; float hh = golH(q); selfSh = min(selfSh, clamp(.5 + (h0 + .012 + ly * t - hh) / (t * .13 + .006), 0.0, 1.0)); t *= 1.5; }
#endif
  float lump = dst * clamp(hs * 6.0, 0.0, 1.0) * uLump;
  vec2 g = ((nA.gb - .5) * .62 + (rot(nB.gb - .5)) * .4) * lump + (nC.gb - .5) * (.08 + .5 * lump) * fade * clamp(hs * 20., 0., 1.);
  snAO *= 1.0 - lump * .35 * (1.0 - nA.r) * fade;
  if (grm > .4) { float w = P2.x * 69.8; float ff = 1.0 - smoothstep(.25, .8, fwidth(w) * .35); g = g * .25 + vec2(cos(w) * .55 * ff, 0.0); snAO *= 1.0 - .18 * ff * (.5 - .5 * sin(w)); }
  snCov = smoothstep(.0015, .017, hs + (nC.a - .5) * .016 * smoothstep(0.0, .004, hs) + (nA.r - .5) * .006 * smoothstep(0.0, .004, hs));
  // ---- zemin
  vec3 sp = texture2D(tSplat, vF).rgb; vec4 dc = texture2D(tDecal, vF);
#ifdef OUTER
  sp = vec3(0.0); dc = vec4(0.0);
#endif
  float gn = nC.a, big = nB.r; vec2 gg = vec2(0.0);
  float damp = clamp(wet + smoothstep(.0, .008, hs) * .55 + smoothstep(.45, .75, big) * .45, 0.0, 1.0);
  vec3 cG = mix(vec3(.10, .085, .045), vec3(.075, .085, .035), nA.r) * (.6 + .8 * gn); float rG = .95;
  vec3 cA = vec3(.082, .084, .09) * (.55 + .95 * gn) * (.8 + .4 * big); float rA = .92; gg = (nC.gb - .5) * .5;
  vec2 bq = P2 / vec2(.42, .21); bq.x += .5 * mod(floor(bq.y), 2.0); vec2 bf = abs(fract(bq) - .5); float jn = smoothstep(.485, .455, bf.x) * smoothstep(.47, .40, bf.y); float bid = h21(floor(bq));
  jn = mix(.8, jn, fade); vec3 cP = mix(vec3(.27, .235, .21), vec3(.36, .33, .31), bid) * (.72 + .5 * gn) * mix(.42, 1.0, jn);
  float ck = smoothstep(.035, .0, abs(nB.r - .52)) * .6 + smoothstep(.02, .0, abs(nA.r - .45)) * .35;
  vec3 cI = mix(vec3(.05, .13, .19), vec3(.10, .22, .30), big) + ck * vec3(.28, .36, .4);
  float tot = sp.r + sp.g + sp.b, wg = clamp(1.0 - tot, 0.0, 1.0);
  vec3 ground = (cA * sp.r + cP * sp.g + cI * sp.b + cG * wg) / max(tot + wg, .001); float gro = (rA * sp.r + .85 * sp.g + .1 * sp.b + rG * wg) / max(tot + wg, .001);
  ground = mix(ground, dc.rgb, dc.a * (.72 + .28 * gn)); 
  float dw = damp * (1.0 - sp.b); ground *= mix(1.0, .5, dw); gro = mix(gro, .34 - .16 * sp.r, dw * .85) + ck * sp.b * .3; gg *= (1.0 - dw * .6) * (1.0 - sp.b);
  // ---- kar
  vec3 snow = mix(vec3(.90, .925, .955), vec3(.84, .875, .92), dst * (.35 + .65 * (1.0 - nA.r))); snow = mix(snow, snow * vec3(.80, .81, .82), smoothstep(.05, .0, hs) * .5);
  wN = normalize(vec3(wN.x / wN.y, 1.0, wN.z / wN.y) - vec3(g.x, 0.0, g.y) * snCov * 1.6 - vec3(gg.x, 0., gg.y) * (1.0 - snCov) * .5);
  diffuseColor.rgb = mix(ground, snow, snCov); roughnessFactor = mix(gro, .82, snCov); metalnessFactor = 0.0;
  normal = normalize((viewMatrix * vec4(wN, 0.0)).xyz);
  // kristal parıltısı ve kar içi ışık
  vec3 V = normalize(cameraPosition - vWp), Hv = normalize(V + uSunDir); vec2 gp = P2 * 95.0; vec3 rn = h23(floor(gp)); float gs = smoothstep(.34, .06, length(fract(gp) - .5 + (rn.xy - .5) * .3));
  float gl = pow(max(dot(normalize(wN + (rn - .5) * 1.5), Hv), 0.0), 340.0) * gs * step(.72, rn.z) * (1.0 - smoothstep(5.0, 16.0, dist));
  vec2 gp2 = P2 * 21.0; vec3 rn2 = h23(floor(gp2) + 7.0); gl += .35 * pow(max(dot(normalize(wN + (rn2 - .5) * 1.4), Hv), 0.0), 520.0) * smoothstep(.22, .0, length(fract(gp2) - .5)) * smoothstep(5.0, 12.0, dist) * (1.0 - smoothstep(25.0, 50.0, dist));
  snPar = snCov * uSunCol * (gl * uSparkle * 9.0 + .05 * pow(max(dot(-V, uSunDir), 0.0), 3.0) + .035 * (1.0 - wN.y));
#ifndef OUTER
  vec2 zo = uTexel * (.16 / uCell); float zb = (texture2D(tGround, vF + vec2(zo.x, 0.)).b + texture2D(tGround, vF - vec2(zo.x, 0.)).b + texture2D(tGround, vF + vec2(0., zo.y)).b + texture2D(tGround, vF - vec2(0., zo.y)).b) * .25;
  float ed = smoothstep(.05, .5, zb) * (1.0 - smoothstep(.5, .95, zb)); diffuseColor.rgb *= mix(vec3(1.0), vec3(.62, .82, 1.0), uOutline * step(.5, zon) * snCov * .75);
#else
  float zb = 0.0, ed = 0.0;
#endif
  if (zb > .001) { 
    snEmit += uOutline * ed * vec3(.05, .55, 1.5) * (.75 + .25 * sin(uTime * 2.0)) * snCov;
    snEmit += uHint * step(.5, zon) * smoothstep(.02, .03, hs) * vec3(.10, .38, .85) * (.42 + .12 * sin(uTime * 2.0 - (P2.x + P2.y) * .5)); }
`;
const LIGHTS = () => THREE.ShaderChunk.lights_fragment_begin.replace(/directLight\.color \*= (\(\s*directLight\.visible && receiveShadow\s*\)\s*\?\s*getShadow\(\s*directionalShadowMap[\s\S]*?: 1\.0;)/, 'gunes = $1 gunes *= selfSh; directLight.color *= gunes;');

export function snowUniforms() {
  return { tSnow: { value: null }, tGround: { value: null }, tKay: { value: null }, tSplat: { value: null }, tDecal: { value: null }, tNoise: { value: noiseTexture() }, uRect: { value: new THREE.Vector4(0, 0, 1, 1) }, uTexel: { value: new THREE.Vector2() }, uCell: { value: 0.05 }, uTime: { value: 0 }, uHint: { value: 0 }, uOutline: { value: 0 }, uBaseSnow: { value: 0.3 }, uSparkle: { value: 1 }, uLump: { value: 1 }, uSunDir: { value: new THREE.Vector3(0, 1, 0) }, uSunCol: { value: new THREE.Color(1, 1, 1) }, uGov: { value: new THREE.Vector4(0, 0, 0, 1) }, uGovB: { value: new THREE.Vector3(0, 0, 0) }, uSac: { value: new THREE.Vector4(0, 0, 0, 1) }, uSacB: { value: new THREE.Vector4(0, 0, 0, 0) } }; // uSac: küreme bıçağının yeri ve yönü, uSacB: yarı genişlik, taban + düz bölümün boyu, eğrilik, dudağın öne çıkışı | uGov: oyuncunun ya da aracının yeri ve yönü, uGovB: yarı boyutları ve gölge gücü
}
function snowMaterial(U, tur) { // 0 alan, 1 çevre, 2 nesnelerin üstü
  const m = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.8 }); if (tur) m.defines = { ...m.defines, [tur === 1 ? 'OUTER' : 'NESNE']: 1 };
  m.onBeforeCompile = s => {
    Object.assign(s.uniforms, U);
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\n' + PARS + '\nvarying vec3 vNw;').replace('#include <begin_vertex>', /* glsl */`
      vec3 transformed = position; vec4 w0 = modelMatrix * vec4(position, 1.0); vF = (w0.xz - uRect.xy) / uRect.zw; vNw = vec3(0., 1., 0.);
      #ifdef OUTER
        vNw = normal;
      #else
        vec4 g0 = texture2D(tGround, vF);
        #ifdef NESNE
          vec4 s0 = texture2D(tSnow, vF); s0.r = kabar(g0.g, s0.r); transformed.y = s0.r + g0.r; // etek yok: masanın altından sarkmasın
        #else
          vec4 s0 = karY(vF); transformed.y += s0.r + g0.a;
          { vec2 q = w0.xz - uSac.xy; float f = dot(q, uSac.zw); if (abs(dot(q, vec2(uSac.w, -uSac.z))) < uSacB.x && f > -1.3 * uCell && f < uSacB.w) transformed.y = min(transformed.y, uSacB.y + (f < 0. ? -.3 : uSacB.z * sqrt(f))); } // yığın, öne eğik sacın içinden taşmasın
        #endif
        transformed.y += s0.g * clamp(s0.r * 4., 0., 1.) * uLump * ((texture2D(tNoise, w0.xz * .25).r - .5) * .07 + (texture2D(tNoise, mat2(.8,.6,-.6,.8) * w0.xz * .11).r - .5) * .09) * step(-.01, position.y);
      #endif
      vWp = (modelMatrix * vec4(transformed, 1.0)).xyz;`);
    s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\n' + PARS + '\nvarying vec3 vNw;\n' + FRAG_FN).replace('#include <normal_fragment_maps>', FRAG_MAIN)
      .replace('#include <lights_fragment_begin>', LIGHTS()).replace('#include <lights_fragment_end>', '#include <lights_fragment_end>\n reflectedLight.indirectDiffuse *= snAO; reflectedLight.indirectSpecular *= snAO; totalEmissiveRadiance += snEmit + snPar * gunes;');
  }; m.customProgramCacheKey = () => 'kar' + tur; return m;
}

export class Terrain {
  constructor(renderer, field, U, { splat, decal, ground, depth, outer }) {
    this.r = renderer; this.f = field; this.U = U; this.group = new THREE.Group(); const f = field;
    this.buf = new Float32Array(f.nx * f.nz * 4); this.tile = new Float32Array(TILE * TILE * 4);
    this.tSnow = tex(this.buf, f.nx, f.nz); this.fillAll();
    const g = new Float32Array(f.nx * f.nz * 4), N = nesne(f); for (let c = 0; c < f.G.length; c++) { g[c * 4] = N ? N.ust[c] : f.G[c]; g[c * 4 + 1] = N ? N.mas[c] : 0; g[c * 4 + 2] = f.zone[c] ? 1 : 0; g[c * 4 + 3] = f.B ? f.B[c] : f.G[c]; }
    this.tGround = tex(g, f.nx, f.nz); this.tKay = N ? tex(N.kay, f.nx, f.nz) : tex(new Float32Array([0, 0, 1, 0]), 1, 1);
    const ct = (cv, srgb) => { const t = new THREE.CanvasTexture(cv); t.flipY = false; t.anisotropy = 8; if (srgb) t.colorSpace = THREE.SRGBColorSpace; return t; };
    this.tSplat = ct(splat); this.tDecal = ct(decal, true);
    U.tSnow.value = this.tSnow; U.tGround.value = this.tGround; U.tKay.value = this.tKay; U.tSplat.value = this.tSplat; U.tDecal.value = this.tDecal; U.uRect.value.set(f.x0, f.z0, f.w, f.d); U.uTexel.value.set(1 / f.nx, 1 / f.nz); U.uCell.value = f.cell;
    this.mat = snowMaterial(U, 0); this.mat2 = snowMaterial(U, 1); this.mat3 = snowMaterial(U, 2);
    this.lod = [1, 2, 4, 8].map(s => patch(s, f.cell)); this.chunks = [];
    for (let j = 0; j < f.nz; j += C) for (let i = 0; i < f.nx; i += C) { const m = new THREE.Mesh(this.lod[0], this.mat); m.position.set(f.x0 + (i + 0.5) * f.cell, 0, f.z0 + (j + 0.5) * f.cell); m.receiveShadow = true; m.matrixAutoUpdate = false; m.updateMatrix(); m.userData.c = new THREE.Vector3(m.position.x + C / 2 * f.cell, 0, m.position.z + C / 2 * f.cell); 
      m.userData.c.y = f.ground(m.userData.c.x, m.userData.c.z); this.chunks.push(m); this.group.add(m); let var_ = 0; if (N) for (let b = j; b < Math.min(f.nz, j + C + 1) && !var_; b++) for (let a = i; a < Math.min(f.nx, i + C + 1); a++) if (f.obj[b * f.nx + a] === 1) { var_ = 1; break; } if (var_) { const q = m.clone(); q.material = this.mat3; q.userData = m.userData; this.chunks.push(q); this.group.add(q); } }
    if (outer) this.group.add(this.outerMesh(ground, depth, outer));
  }
  outerMesh(ground, depth, size) {
    const f = this.f, xs = axis(f.x0, f.x0 + f.w, size), zs = axis(f.z0, f.z0 + f.d, size), pos = [], idx = [], nor = [], n = xs.length, y = (x, z) => ground(x, z) + depth(x, z);
    for (const z of zs) for (const x of xs) { pos.push(x, y(x, z) - (x > f.x0 + 0.01 && x < f.x0 + f.w - 0.01 && z > f.z0 + 0.01 && z < f.z0 + f.d - 0.01 ? 0.5 : 0), z); const e = 0.6, nx = y(x - e, z) - y(x + e, z), nz = y(x, z - e) - y(x, z + e), l = Math.hypot(nx, 2 * e, nz); nor.push(nx / l, 2 * e / l, nz / l); }
    for (let j = 0; j < zs.length - 1; j++) for (let i = 0; i < n - 1; i++) { const cx = (xs[i] + xs[i + 1]) / 2, cz = (zs[j] + zs[j + 1]) / 2; if (cx > f.x0 && cx < f.x0 + f.w && cz > f.z0 && cz < f.z0 + f.d) continue; const a = j * n + i; idx.push(a, a + n, a + 1, a + 1, a + n, a + n + 1); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3)); g.setIndex(idx); const m = new THREE.Mesh(g, this.mat2); m.receiveShadow = true; return m;
  }
  fillAll() { const { H, P, W, R } = this.f, b = this.buf; for (let c = 0, k = 0; c < H.length; c++) { b[k++] = H[c]; b[k++] = P[c]; b[k++] = W[c]; b[k++] = R[c]; } }
  upload() {
    const f = this.f, D = f.dirty, gl = this.r.getContext(), wt = this.r.properties.get(this.tSnow).__webglTexture; if (!wt) return; let n = 0; for (let t = 0; t < D.length; t++) n += D[t]; if (!n) return;
    this.r.state.bindTexture(gl.TEXTURE_2D, wt); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 4);
    if (n > D.length * 0.5) { this.fillAll(); gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, f.nx, f.nz, gl.RGBA, gl.FLOAT, this.buf); D.fill(0); return; }
    const { H, P, W, R, nx } = f, b = this.tile;
    for (let t = 0; t < D.length; t++) { if (!D[t]) continue; D[t] = 0; const i0 = (t % f.tx) * TILE, j0 = (t / f.tx | 0) * TILE, w = Math.min(TILE, nx - i0), h = Math.min(TILE, f.nz - j0); let k = 0;
      for (let j = j0; j < j0 + h; j++) for (let c = j * nx + i0, e = c + w; c < e; c++) { b[k++] = H[c]; b[k++] = P[c]; b[k++] = W[c]; b[k++] = R[c]; }
      gl.texSubImage2D(gl.TEXTURE_2D, 0, i0, j0, w, h, gl.RGBA, gl.FLOAT, b); }
  }
  update(cam, q = 1) { const s = this.f.cell * q; for (const m of this.chunks) { const d = Math.max(0, m.userData.c.distanceTo(cam.position) - C * 0.7 * this.f.cell) / s; m.geometry = this.lod[d < 170 ? 0 : d < 420 ? 1 : d < 1000 ? 2 : 3]; } this.upload(); }
  dispose() { this.tSnow.dispose(); this.tGround.dispose(); this.tKay.dispose(); this.tSplat.dispose(); this.tDecal.dispose(); this.mat.dispose(); this.mat2.dispose(); this.mat3.dispose(); this.lod.forEach(g => g.dispose()); this.group.traverse(o => o.geometry?.dispose()); }
}
// Nesnelerin ve duvarların çevresi: maskeler, taşırılmış üst yüzey ve kar kayması (bkz. PARS)
function nesne(f) {
  const { nx, nz, obj, solid, G } = f, n = nx * nz, ic = new Uint8Array(n), us = new Uint8Array(n); let v = 0; for (let c = 0; c < n; c++) { if (obj[c] || solid[c]) v = ic[c] = 1; if (obj[c] === 1) us[c] = 1; } if (!v) return null;
  const uz = (m, k) => { // m[c] === k olan hücrelerin karşı kümedeki en yakın hücresi ve ona uzaklık
    const d = new Float32Array(n), y = new Int32Array(n); for (let c = 0; c < n; c++) if (m[c] === k) { d[c] = 99; y[c] = -1; } else y[c] = c; const q = (c, i, j, e) => { const t = y[e]; if (t < 0) return; const u = t % nx - i, w = (t / nx | 0) - j, l = Math.sqrt(u * u + w * w); if (l < d[c]) { d[c] = l; y[c] = t; } };
    for (let j = 0, c = 0; j < nz; j++) for (let i = 0; i < nx; i++, c++) { if (!d[c]) continue; if (i) q(c, i, j, c - 1); if (j) { q(c, i, j, c - nx); if (i) q(c, i, j, c - nx - 1); if (i < nx - 1) q(c, i, j, c - nx + 1); } } for (let j = nz - 1, c = n - 1; j >= 0; j--) for (let i = nx - 1; i >= 0; i--, c--) { if (!d[c]) continue; if (i < nx - 1) q(c, i, j, c + 1); if (j < nz - 1) { q(c, i, j, c + nx); if (i < nx - 1) q(c, i, j, c + nx + 1); if (i) q(c, i, j, c + nx - 1); } } return { d, y }; };
  const maske = (m, a, kez) => { const b = uz(m, 0).d, s = new Float32Array(n), Y = []; for (let j = 0, c = 0; j < nz; j++) for (let i = 0; i < nx; i++, c++) { s[c] = Math.max(-9, Math.min(9, m[c] ? a[c] - 0.5 : 0.5 - b[c])); if (Math.abs(s[c]) < 9 && i && j && i < nx - 1 && j < nz - 1) Y.push(c); } const t = s.slice(); for (let k = 0; k < kez; k++) { for (const c of Y) t[c] = (s[c - 1] + 2 * s[c] + s[c + 1]) / 4; for (const c of Y) s[c] = (t[c - nx] + 2 * t[c] + t[c + nx]) / 4; } for (let c = 0; c < n; c++) s[c] = 0.5 + s[c] / 18; return s; };
  const A = uz(ic, 1), kd = maske(ic, A.d, 3), U1 = uz(us, 1), mas = maske(us, U1.d, 3), kay = new Float32Array(n * 4);
  { // dikleştiği için kesilen kenar (araba omzu) hücre basamaklarını göstermesin: orada maske çok daha yumuşak
    const genis = maske(us, U1.d, Math.max(3, Math.round(2 * (0.17 / f.cell) ** 2))), w = new Float32Array(n), Y = []; for (let j = 1; j < nz - 1; j++) for (let i = 1; i < nx - 1; i++) { const c = j * nx + i; if (Math.abs(mas[c] - 0.5) < 0.49) Y.push(c); w[c] = us[c] ? +(U1.y[c] >= 0 && obj[U1.y[c]] === 2) : +(obj[c] === 2); }
    const t = w.slice(); for (let k = 0; k < 6; k++) { for (const c of Y) t[c] = (w[c - 1] + 2 * w[c] + w[c + 1]) / 4; for (const c of Y) w[c] = (t[c - nx] + 2 * t[c] + t[c + nx]) / 4; } for (const c of Y) mas[c] += (genis[c] - mas[c]) * w[c];
  }
  { // içerideki hücrenin dışarıya bakan yönü komşularıyla yumuşatılır, sonra o yönde dört komşusu da açık olan ilk noktaya kadar gidilir
    let ux = new Float32Array(n), uz2 = new Float32Array(n); const Y = []; for (let c = 0; c < n; c++) { const k = c * 4; kay[k + 2] = 1; kay[k + 3] = kd[c]; if (!ic[c]) continue; const t = A.y[c]; if (t < 0 || A.d[c] > 9) { kay[k + 2] = 0; continue; } ux[c] = (t % nx - c % nx) / A.d[c]; uz2[c] = ((t / nx | 0) - (c / nx | 0)) / A.d[c]; Y.push(c); }
    const yum = (v, w) => { for (const c of Y) { let s = 0, m = 0; const i = c % nx, j = c / nx | 0; for (let b = Math.max(0, j - 1); b <= Math.min(nz - 1, j + 1); b++) for (let a = Math.max(0, i - 1); a <= Math.min(nx - 1, i + 1); a++) { const q = b * nx + a; if (ic[q] && A.d[q] <= 9) { s += v[q]; m++; } } w[c] = s / m; } return w; }; let vx = new Float32Array(n), vz = new Float32Array(n); for (let k = 0; k < 4; k++) { yum(ux, vx); yum(uz2, vz); [ux, vx, uz2, vz] = [vx, ux, vz, uz2]; }
    const acik = (x, z) => { const i = Math.floor(x), j = Math.floor(z); for (let b = Math.max(0, j); b <= Math.min(nz - 1, j + 1); b++) for (let a = Math.max(0, i); a <= Math.min(nx - 1, i + 1); a++) if (ic[b * nx + a]) return false; return true; };
    for (const c of Y) { const k = c * 4, i = c % nx, j = c / nx | 0, y = Math.hypot(ux[c], uz2[c]), l = A.d[c]; let r = obj[c] ? (l - 3) / 5 : (l - 2) / 3; r = Math.max(r, 1 - (y - 0.12) / 0.4); const p = Math.max(0, Math.min(1, r)); kay[k + 2] = 1 - p * p * (3 - 2 * p); if (p === 1) continue; const a = ux[c] / y, b = uz2[c] / y; let t = l; while (t < 20 && !acik(i + a * t, j + b * t)) t += 0.2; if (t >= 20) { kay[k + 2] = 0; continue; } kay[k] = a * t / nx; kay[k + 1] = b * t / nz; }
    const uy = new Uint8Array(n), NK = [[0.5, 0.5], [0.5, 0], [0, 0.5], [0.25, 0.25], [0.75, 0.25], [0.25, 0.75], [0.75, 0.75]], Q = Y.filter(c => c % nx < nx - 1 && c < n - nx).flatMap(c => [c, c - 1, c - nx, c - nx - 1]).filter(c => c >= 0 && c % nx < nx - 1); // ara noktalar da nesnenin içine düşmesin
    for (let it = 0; it < 14; it++) { let say = 0; for (const c of Q) { const D = [c, c + 1, c + nx, c + nx + 1]; if (D.some(q => ic[q] && kay[q * 4 + 2] < 0.05)) continue; for (const [a, b] of NK) { const W = [(1 - a) * (1 - b), a * (1 - b), (1 - a) * b, a * b]; let x = c % nx + a, z = (c / nx | 0) + b; for (let q = 0; q < 4; q++) { x += W[q] * kay[D[q] * 4] * nx; z += W[q] * kay[D[q] * 4 + 1] * nz; } if (!acik(x, z)) { for (const q of D) uy[q] = 1; say++; break; } } } if (!say) break; for (const c of Y) if (uy[c]) { uy[c] = 0; kay[c * 4] *= 1.1; kay[c * 4 + 1] *= 1.1; } }
  }
  const ust = Float32Array.from(f.B || G), dolu = us.slice(); for (let c = 0; c < n; c++) if (us[c]) ust[c] = G[c]; for (let k = 0; k < 4; k++) { const y = []; for (let j = 1; j < nz - 1; j++) for (let i = 1; i < nx - 1; i++) { const c = j * nx + i; if (dolu[c] || mas[c] < 0.24) continue; let s = 0, m = 0, u = -99; const K = [-1, 1, -nx, nx, -nx - 1, -nx + 1, nx - 1, nx + 1]; for (const e of K) if (dolu[c + e]) u = Math.max(u, ust[c + e]); for (const e of K) if (dolu[c + e] && ust[c + e] > u - 0.1) { const q = c + 2 * e, v = q >= 0 && q < n && dolu[q] ? Math.max(-f.cell * 1.5, Math.min(0, ust[c + e] - ust[q])) : 0; s += ust[c + e] + v; m++; } if (m) y.push([c, s / m - 0.006]); } for (const [c, h] of y) { ust[c] = h; dolu[c] = 1; } }
  return { mas, ust, kay };
}
function tex(data, w, h) { const t = new THREE.DataTexture(data, w, h, THREE.RGBAFormat, THREE.FloatType); t.internalFormat = 'RGBA16F'; t.minFilter = t.magFilter = THREE.LinearFilter; t.generateMipmaps = false; t.needsUpdate = true; return t; }
function axis(a, b, size) { const o = []; const n = Math.max(8, Math.round((b - a) / 1.5)); for (let i = 0; i <= n; i++) o.push(a + (b - a) * i / n); let s = 1.2, x = a, y = b; const l = [], r = []; while (x > -size) { x -= s; y += s; l.unshift(x); r.push(y); s = Math.min(s * 1.12, 14); } return [...l, ...o, ...r]; }
function patch(step, cell) { // kenar etekli ızgara
  const n = C / step, p = [], idx = [], S = n + 3; for (let j = -1; j <= n + 1; j++) for (let i = -1; i <= n + 1; i++) { const sk = i < 0 || j < 0 || i > n || j > n; p.push(Math.max(0, Math.min(n, i)) * step * cell, sk ? -0.35 : 0, Math.max(0, Math.min(n, j)) * step * cell); }
  for (let j = 0; j < S - 1; j++) for (let i = 0; i < S - 1; i++) { const a = j * S + i; idx.push(a, a + S, a + 1, a + 1, a + S, a + S + 1); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(p.map((_, i) => i % 3 === 1 ? 1 : 0), 3)); g.setIndex(idx); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(C * cell / 2, 1, C * cell / 2), C * cell * 0.75 + 6); return g;
}
