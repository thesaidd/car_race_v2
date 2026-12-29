import * as THREE from 'three';
const c = h => new THREE.Color(h);
// Günün saatleri: açı, renk, sis, pozlama
export const TIMES = {
  sabah: { name: 'Sabah', el: 13, az: 55, sun: 0xffc48a, si: 4.2, top: 0x4f7fb8, hor: 0xf6cfae, gnd: 0xb9c4d6, fog: 0xd9d3d6, fd: 0.0042, env: 0.62, exp: 0.92, lamps: 0.35, cloud: 0.45, glow: 1, spark: 1.2 },
  ogle: { name: 'Öğle', el: 34, az: 40, sun: 0xfff1dc, si: 5.4, top: 0x2f6fc0, hor: 0xbfd9ee, gnd: 0xc3d2e4, fog: 0xc6d8e8, fd: 0.003, env: 0.7, exp: 0.92, lamps: 0, cloud: 0.4, glow: 0.6, spark: 1.3 },
  aksam: { name: 'Gün batımı', el: 9, az: -62, sun: 0xffa866, si: 5.2, top: 0x3f6db4, hor: 0xf3c49a, gnd: 0x9fb0cf, fog: 0xd9c3b8, fd: 0.0044, env: 0.58, exp: 0.95, lamps: 0.8, cloud: 0.6, glow: 1.5, spark: 1.1 },
  gece: { name: 'Gece', el: 38, az: -35, sun: 0xc8daf2, si: 0.75, top: 0x040916, hor: 0x13293c, gnd: 0x122230, fog: 0x0f1a2e, fd: 0.006, env: 0.75, exp: 1.2, lamps: 1, cloud: 0.35, glow: 0.12, spark: 2.2, night: 1 },
  kapali: { name: 'Lapa lapa', el: 42, az: 30, sun: 0xdfe8f5, si: 1.5, top: 0x8c9db3, hor: 0xc6d0dc, gnd: 0xbfcad8, fog: 0xc2ccd8, fd: 0.011, env: 0.95, exp: 0.88, lamps: 0.5, cloud: 1, glow: 0, spark: 0.5 },
};
const FS = /* glsl */`varying vec3 vD; uniform vec3 uTop, uHor, uGnd, uSunD, uSunC; uniform float uGlow, uCloud, uNight, uAur, uTime, uEnv;
float h(vec2 p){ vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float n(vec2 p){ vec2 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
float fb(vec2 p){ float s = 0., a = .5; for (int i = 0; i < 5; i++) { s += a * n(p); p = p * 2.03 + 17.; a *= .5; } return s; }
void main(){ vec3 d = normalize(vD); float y = max(d.y, 0.); float sd = max(dot(d, uSunD), 0.);
 vec3 col = mix(uHor, uTop, pow(smoothstep(0., .75, y), .55)); col += uSunC * uGlow * (.55 * pow(sd, 6.) * (1. - y) + .35 * pow(sd, 40.));
 if (uNight > .5) { vec2 sp = d.xz / (d.y + .35) * 120.; vec2 id = floor(sp); float r = h(id); float s = smoothstep(.22, 0., length(fract(sp) - .5)) * step(.965, r) * smoothstep(.03, .3, d.y); col += s * (.5 + .5 * sin(uTime * 2. * r + r * 90.)) * vec3(.8, .88, 1.) * (r - .96) * 38. * (1. - uEnv); }
 if (uAur > 0. && d.y > .02) { vec2 q = d.xz / (d.y + .18); float a = 0.; for (int i = 0; i < 9; i++) { vec2 w = q * (1. + float(i) * .045); float v = fb(vec2(w.x * .9 + uTime * .012 + fb(w * .7) * 1.4, w.y * .35)); a += smoothstep(.47, .53, v) * smoothstep(.62, .54, v) * (1. - float(i) / 9.); } 
   col += uAur * a * .26 * mix(vec3(.08, .95, .5), vec3(.45, .2, .9), smoothstep(.15, .75, d.y)) * smoothstep(.02, .2, d.y); }
 if (d.y > .0) { vec2 q = d.xz / (d.y + .16) * 1.3 + uTime * .004; float f = fb(q + fb(q * 1.7) * .6); float cl = smoothstep(.78 - uCloud * .45, 1.05 - uCloud * .4, f) * smoothstep(.0, .14, d.y); vec3 cc = mix(uHor * 1.05, vec3(dot(uTop + uHor, vec3(.4))), .35) + uSunC * uGlow * pow(sd, 4.) * .5; col = mix(col, cc, cl * (uNight > .5 ? .55 : .8)); }
 float disc = smoothstep(.99955, .9998, dot(d, uSunD)); if (uEnv < .5) col += (uNight > .5 ? vec3(1.6, 1.7, 1.9) * smoothstep(.9996, .99972, dot(d, uSunD)) * (.75 + .35 * n(d.xy * 260.)) + vec3(.2, .28, .45) * pow(sd, 260.) * .7 : uSunC * disc * 14. * step(.01, uGlow));
 if (d.y < 0.) col = mix(uHor, uGnd, smoothstep(0., uEnv > .5 ? .12 : .02, -d.y));
 gl_FragColor = vec4(col, 1.);
 #include <tonemapping_fragment>
 #include <colorspace_fragment>
}`;
export class Sky {
  constructor(renderer, scene) {
    this.r = renderer; this.scene = scene; const U = this.u = { uTop: { value: c(0) }, uHor: { value: c(0) }, uGnd: { value: c(0) }, uSunD: { value: new THREE.Vector3(0, 1, 0) }, uSunC: { value: c(0) }, uGlow: { value: 1 }, uCloud: { value: 0 }, uNight: { value: 0 }, uAur: { value: 0 }, uTime: { value: 40 }, uEnv: { value: 0 } };
    const m = new THREE.ShaderMaterial({ side: THREE.BackSide, depthWrite: false, depthTest: false, uniforms: U, vertexShader: 'varying vec3 vD; void main(){ vD = position; vec4 p = projectionMatrix * mat4(mat3(viewMatrix)) * vec4(position, 1.); gl_Position = p.xyww; }', fragmentShader: FS });
    this.dome = new THREE.Mesh(new THREE.SphereGeometry(10, 48, 32), m); this.dome.frustumCulled = false; this.dome.renderOrder = -10; scene.add(this.dome);
    this.envScene = new THREE.Scene(); this.envDome = new THREE.Mesh(this.dome.geometry, m); this.envDome.frustumCulled = false; this.envScene.add(this.envDome); this.pm = new THREE.PMREMGenerator(renderer);
    this.sun = new THREE.DirectionalLight(0xffffff, 3); this.sun.castShadow = true; this.sun.shadow.mapSize.set(2048, 2048); this.sun.shadow.bias = -0.0004; this.sun.shadow.normalBias = 0.04; this.sun.shadow.radius = 3; scene.add(this.sun, this.sun.target); this.dir = new THREE.Vector3();
    scene.fog = new THREE.FogExp2(0xffffff, 0.003); this.range = 22;
  }
  set(key, snowU, { aurora = 0, az = 0, fog = 1 } = {}) {
    const t = this.t = TIMES[key], U = this.u, e = t.el * Math.PI / 180, a = (t.az + az) * Math.PI / 180; this.dir.set(Math.sin(a) * Math.cos(e), Math.sin(e), Math.cos(a) * Math.cos(e));
    U.uTop.value.set(t.top); U.uHor.value.set(t.hor); U.uGnd.value.set(t.gnd); U.uSunD.value.copy(this.dir); U.uSunC.value.set(t.sun); U.uGlow.value = t.glow; U.uCloud.value = t.cloud; U.uNight.value = t.night || 0; U.uAur.value = t.night ? aurora : 0;
    this.sun.color.set(t.sun); this.sun.intensity = t.si; this.scene.fog.color.set(t.fog); this.scene.fog.density = t.fd * fog; this.r.toneMappingExposure = t.exp;
    snowU.uSunDir.value.copy(this.dir); snowU.uSunCol.value.set(t.sun).multiplyScalar(t.si / 4); snowU.uSparkle.value = t.spark;
    U.uEnv.value = 1; const tm = this.r.toneMapping; this.r.toneMapping = THREE.NoToneMapping; const old = this.rt; this.rt = this.pm.fromScene(this.envScene, 0, 0.1, 100); this.r.toneMapping = tm; U.uEnv.value = 0; old?.dispose(); this.scene.environment = this.rt.texture; this.scene.environmentIntensity = t.env;
    this.ambient = c(t.hor).lerp(c(t.top), 0.4).multiplyScalar(t.env).add(c(t.sun).multiplyScalar(t.si * 0.09));
  }
  update(dt, focus) { this.u.uTime.value += dt; const s = this.sun, R = this.range, c = s.shadow.camera; if (c.right !== R) { c.left = c.bottom = -R; c.right = c.top = R; c.near = 1; c.far = 180; c.updateProjectionMatrix(); }
    const q = R * 2 / 2048 * 4; s.target.position.set(Math.round(focus.x / q) * q, focus.y, Math.round(focus.z / q) * q); s.position.copy(this.dir).multiplyScalar(80).add(s.target.position); }
}
