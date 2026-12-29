// Kar alanı: hacmi korunan yükseklik haritası simülasyonu.
// H = kar kalınlığı (m), G = zemin yüksekliği (m), P = bozulmuşluk (0 taze, 1 kürenmiş/topaklı),
// W = ıslaklık, R = pist izi (kadife). Bütün aletler karı buradan alır, buraya bırakır.
export const TILE = 32;
const SQ2 = Math.SQRT2;
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;

export class SnowField {
  constructor({ w, d, cell, steep = 3.4, loose = 0.85, pack = 1, lip = 0, slump = Infinity }) {
    this.cell = cell; this.nx = Math.round(w / cell); this.nz = Math.round(d / cell);
    this.w = this.nx * cell; this.d = this.nz * cell; this.x0 = -this.w / 2; this.z0 = -this.d / 2;
    this.steep = steep; this.loose = loose; this.pack = pack; this.lip = lip; this.slump = slump; // pack: taze kar itilince sıkışır, lip: temiz zeminin kenarında kar dik durur
    const n = this.nx * this.nz;
    this.H = new Float32Array(n); this.G = new Float32Array(n); this.P = new Float32Array(n);
    this.W = new Float32Array(n); this.R = new Float32Array(n);
    this.obj = new Uint8Array(n);     // araba, bank gibi üstünde kar duran nesneler (2: nesnenin dik, kar tutmayan yeri)
    this.solid = new Uint8Array(n);   // duvar, ev: kar giremez
    this.zone = new Uint8Array(n);    // görev bölgesi numarası (0 = yok)
    this.tx = Math.ceil(this.nx / TILE); this.tz = Math.ceil(this.nz / TILE);
    const t = this.tx * this.tz;
    this.active = new Uint8Array(t); this.dirty = new Uint8Array(t); this.evalq = new Uint8Array(t).fill(1);
    this.jit = new Float32Array(4096); for (let i = 0; i < 4096; i++) this.jit[i] = 0.75 + 0.5 * hash(i);
    this.zones = []; this.tileClear = null; this.flip = 0; this.fallCursor = 0; this.clearTh = 0.035;
    this.groomGoal = false; this.wall = []; this.removed = 0;
  }
  // ---- yardımcılar
  ix(x) { return Math.floor((x - this.x0) / this.cell); }
  iz(z) { return Math.floor((z - this.z0) / this.cell); }
  at(x, z) { const i = this.ix(x), j = this.iz(z); return i < 0 || j < 0 || i >= this.nx || j >= this.nz ? -1 : j * this.nx + i; }
  inside(x, z, m = 0) { return x > this.x0 + m && x < this.x0 + this.w - m && z > this.z0 + m && z < this.z0 + this.d - m; }
  sample(A, x, z) {
    const u = clamp((x - this.x0) / this.cell - 0.5, 0, this.nx - 1.001), v = clamp((z - this.z0) / this.cell - 0.5, 0, this.nz - 1.001);
    const i = u | 0, j = v | 0, a = u - i, b = v - j, c = j * this.nx + i, n = this.nx;
    return (A[c] * (1 - a) + A[c + 1] * a) * (1 - b) + (A[c + n] * (1 - a) + A[c + n + 1] * a) * b;
  }
  height(x, z) { return this.sample(this.H, x, z); }
  ground(x, z) { return this.sample(this.G, x, z); }
  volume() { let s = 0; const H = this.H; for (let i = 0; i < H.length; i++) s += H[i]; return s * this.cell * this.cell; }
  touch(c) { const t = ((c / this.nx | 0) / TILE | 0) * this.tx + ((c % this.nx) / TILE | 0); this.active[t] = 6; this.dirty[t] = 1; this.evalq[t] = 1; }
  wakeAll() { this.active.fill(6); this.dirty.fill(1); this.evalq.fill(1); }
  // Döndürülmüş dikdörtgendeki hücreleri gez. n = ileri birim vektör, s = yan mesafe, f = ileri mesafe
  // Bölüm başında aracın altı: yumuşak kenarlı kürenmiş şerit. Arkası r metrelik rampayla kara karışır
  acik(x, z, nx, nz, w, f0, f1, r) {
    const ss = t => (t = Math.min(1, Math.max(0, t))) * t * (3 - 2 * t); this.rect(x, z, nx, nz, w / 2 + 1.3, f0 - r, f1, (c, s, f) => {
      if (this.solid[c] || this.obj[c]) return; const h = this.H[c], a = Math.abs(s) - w / 2 + 0.07 * Math.sin(f * 1.9 + (s < 0 ? 2 : 0)) + 0.04 * Math.sin(f * 4.3), geri = ss((f - f0 + r) / r), ic = ss(0.5 - a / 0.3), p = ic * geri;
      this.H[c] = h * (1 - p) + h * 0.24 * geri * (1 - ic) * Math.exp(-(((a - 0.5) / 0.36) ** 2)); if (p > 0.98) this.P[c] = 1; this.touch(c);
    });
  }
  rect(x, z, nx, nz, half, f0, f1, cb) {
    const tx = nz, tz = -nx; // yan yön
    const ex = Math.abs(tx) * half + Math.max(Math.abs(nx * f0), Math.abs(nx * f1)), ez = Math.abs(tz) * half + Math.max(Math.abs(nz * f0), Math.abs(nz * f1));
    const i0 = Math.max(0, this.ix(x - ex)), i1 = Math.min(this.nx - 1, this.ix(x + ex)), j0 = Math.max(0, this.iz(z - ez)), j1 = Math.min(this.nz - 1, this.iz(z + ez));
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
      const px = this.x0 + (i + 0.5) * this.cell - x, pz = this.z0 + (j + 0.5) * this.cell - z;
      const f = px * nx + pz * nz, s = px * tx + pz * tz;
      if (f >= f0 && f <= f1 && s >= -half && s <= half) cb(j * this.nx + i, s, f);
    }
  }
  add(c, h, p = 1) {
    const H = this.H[c]; this.P[c] = (this.P[c] * H + p * h) / (H + h + 1e-6); this.H[c] = H + h; this.R[c] = 0; this.touch(c);
  }
  // Kesilen alanın kenarındaki hücre, kapsandığı oranda alçalır: komşusunun yüksekliğinin bu kadarı kalır. Çapraz kenarlar basamaklı değil düz görünür
  // kap: hücrenin içeride kalan payı (0..1), (dx,dz): alanın dışına bakan yön
  kenarPay(px, pz, dx, dz, kap) { if (kap >= 1) return 0; const u = 1.5 * this.cell, o = this.at(px + dx * u, pz + dz * u); return o < 0 || this.solid[o] ? 0 : (1 - kap) * this.H[o]; }
  // ---- aletler
  // Bıçak: arkasını temizler, önüne yığar. Açılı bıçakta kar normal yönünde itildiği için kendiliğinden yana akar.
  // carry verilirse önce onu doldurur. throwFrac kadarı parçacığa dönüşür (geri döner).
  blade({ x, z, nx, nz, width, step, residual = 0.006, carry = 0, throwFrac = 0, base = null, objects = false, maxTake = 9, polish = 0, kanat = 0, sik = 0, yuk = 0 }) {
    const cell = this.cell, a = cell * cell, thick = Math.max(2.2 * cell, step + 1.2 * cell);
    let taken = 0, carried = 0, thrown = 0, pushed = 0; const P = 1.5 * cell, uc = width / 2;
    this.rect(x, z, nx, nz, uc + P / 2, -thick, P * 0.5 + cell * 0.1, (c, s, f0) => {
      if (this.solid[c] || (this.obj[c] && !objects)) return;
      if (base !== null && Math.abs(this.G[c] - base) > 0.4) return;
      const as = Math.abs(s); if (as <= uc && f0 <= cell * 0.25) this.wall.push(c); // bıçak, bu karede kayan kar için bir duvardır
      const h = this.H[c]; if (h <= residual) return; const kx = this.x0 + (c % this.nx + 0.5) * cell, kz = this.z0 + ((c / this.nx | 0) + 0.5) * cell, y = s < 0 ? -1 : 1;
      const take = Math.min(h - Math.max(residual, this.kenarPay(kx, kz, nx, nz, 0.5 - (f0 - cell * 0.1) / P), this.kenarPay(kx, kz, nz * y, -nx * y, 0.5 - (as - uc) / P)), maxTake);
      if (h > 1e-4 && polish) this.W[c] = Math.max(this.W[c], polish);
      if (take <= 0) return;
      const p0 = this.P[c]; this.H[c] = h - take; if (h - take <= residual + 1e-4) this.P[c] = 1; this.R[c] = 0; this.touch(c); taken += take;
      let rest = take * (1 - (1 - this.pack) * (1 - p0)) * (1 - sik * Math.min(1, step / 0.03)) * (yuk > 0 ? 1 - 0.65 * clamp((h - yuk) / yuk, 0, 1) : 1); this.removed += (take - rest) * a;
      if (carried * a < carry) { const q = Math.min(rest, (carry - carried * a) / a); carried += q; rest -= q; }
      if (throwFrac > 0) { const q = rest * throwFrac; thrown += q; rest -= q; }
      if (rest <= 1e-5) return;
      pushed += rest;
      const D = clamp(h / 0.45, 2.5 * cell, 1.8), k = Math.max(2, Math.round(D / cell));
      const px = this.x0 + (c % this.nx + 0.5) * cell, pz = this.z0 + ((c / this.nx | 0) + 0.5) * cell;
      const f = (px - x) * nx + (pz - z) * nz; let left = rest;
      for (let i = 0; i < k; i++) {
        const w = 2 * (k - i) / (k * (k + 1)) * rest, q = f < 0 ? -f : 0, dd = q + (i + 0.75) * cell;
        const t = this.at(px + nx * dd, pz + nz * dd);
        if (t >= 0 && !this.solid[t]) { this.add(t, w); left -= w; }
      }
      if (left > 1e-7) { // önünde duvar ya da alan sonu var: alan içindeyse yerinde kalsın
        const t = this.at(px + nx * (thick + cell), pz + nz * (thick + cell));
        if (t >= 0) { this.H[c] += left; this.P[c] = 1; } else this.removed += left * a;
      }
    });
    if (kanat > 0) this.kenar(x, z, nx, nz, width, -thick, kanat, true); // kısa yan duvarlar: kar yanlara taşmadan öne gider
    return { taken: taken * a * 0.85, carried: carried * a, thrown: thrown * a, pushed: pushed * a }; // taken: aracın karşılaştığı kar (kenar payı yüzünden iki kez sayılan bölüm düşülür)
  }
  // Açılan yolun iki kenarını mala gibi düzler, hücre basamakları diş diş görünmez. duvar: bu karede kar o çizgiyi aşamaz.
  kenar(x, z, nx, nz, width, f0, f1, duvar = false) {
    const { cell, H } = this, e = width / 2 + cell * 0.6;
    for (const s of [-1, 1]) this.rect(x + nz * s * e, z - nx * s * e, nx, nz, cell * 0.55, f0, f1, c => {
      if (this.solid[c] || this.obj[c]) return; if (duvar) this.wall.push(c); if (H[c] < 0.02) return;
      const px = this.x0 + (c % this.nx + 0.5) * cell, pz = this.z0 + ((c / this.nx | 0) + 0.5) * cell, a = this.at(px + nx * cell, pz + nz * cell), b = this.at(px - nx * cell, pz - nz * cell);
      if (a >= 0 && b >= 0 && !this.solid[a] && !this.solid[b]) { H[c] += ((H[a] + H[b]) / 2 - H[c]) * 0.4; this.touch(c); }
    });
  }
  // Emici ağız (kar makinesi, kepçe, kürek): dikdörtgendeki karı alır, hacmini döndürür.
  intake({ x, z, nx, nz, width, f0, f1, residual = 0.004, limit = Infinity, maxH = 9, base = null, objects = false }) {
    const cell = this.cell, a = cell * cell, P = 1.5 * cell, uc = width / 2; let vol = 0;
    this.rect(x, z, nx, nz, uc + P / 2, f0, f1 + P * 0.5, (c, s, f) => {
      if (this.solid[c] || (this.obj[c] && !objects) || vol >= limit || this.H[c] <= residual) return;
      if (base !== null && Math.abs(this.G[c] - base) > 0.4) return;
      const kx = this.x0 + (c % this.nx + 0.5) * cell, kz = this.z0 + ((c / this.nx | 0) + 0.5) * cell, y = s < 0 ? -1 : 1;
      const take = Math.min(this.H[c] - Math.max(residual, this.kenarPay(kx, kz, nx, nz, 0.5 + (f1 - f) / P), this.kenarPay(kx, kz, nz * y, -nx * y, 0.5 - (Math.abs(s) - uc) / P)), maxH, (limit - vol) / a); if (take <= 0) return;
      this.H[c] -= take; if (this.H[c] <= residual + 1e-4) this.P[c] = 1; this.R[c] = 0; vol += take * a; this.touch(c);
    });
    return vol;
  }
  // Süpürge: ince karı ileri ve yanlara dağıtır, zemini tertemiz bırakır.
  sweep({ x, z, nx, nz, width, depth = 0.05, len = 0.25, objects = true, reach = 0.35 }) {
    let moved = 0; const a = this.cell * this.cell;
    this.rect(x, z, nx, nz, width / 2, -len / 2, len / 2, (c, s) => {
      if (this.solid[c] || (this.obj[c] && !objects)) return;
      const take = Math.min(this.H[c], depth); if (take <= 1e-5) return;
      const px = this.x0 + (c % this.nx + 0.5) * this.cell, pz = this.z0 + ((c / this.nx | 0) + 0.5) * this.cell;
      const f = reach * (0.7 + 0.7 * Math.random()) + len / 2, l = s * 0.35 + (Math.random() - 0.5) * 0.2;
      const t = this.at(px + nx * f + nz * l, pz + nz * f - nx * l);
      if (t < 0) this.removed += take * a; else if (this.solid[t] || (this.G[t] - this.G[c] > 0.25)) return; else this.add(t, take, 0.85);
      this.H[c] -= take; this.touch(c); moved += take * a;
    });
    return moved;
  }
  // Üfleyici: koni içindeki gevşek karı uzağa taşır. fn(x,y,z,hacim) ile toz bulutu üretilir.
  blow({ x, z, nx, nz, range, spread, rate, dt, emit }) {
    const a = this.cell * this.cell; let moved = 0;
    this.rect(x, z, nx, nz, range * spread + 0.15, 0.1, range, (c, s, f) => {
      if (this.solid[c] || Math.abs(s) > 0.15 + f * spread) return;
      const h = this.H[c]; if (h < 1e-4 || Math.random() > 0.5) return;
      const pow = (1 - f / range) * (1 - Math.abs(s) / (0.16 + f * spread)) + 0.12;
      const take = Math.min(h, rate * dt * 2 * pow); if (take < 1e-6) return;
      const px = this.x0 + (c % this.nx + 0.5) * this.cell, pz = this.z0 + ((c / this.nx | 0) + 0.5) * this.cell;
      const d = 0.4 + Math.random() * 1.1, l = s * 0.6 * Math.random() * d; const t = this.at(px + nx * d + nz * l, pz + nz * d - nx * l);
      if (t >= 0 && (this.solid[t] || this.G[t] - this.G[c] > 0.5)) return;
      this.H[c] = h - take; this.touch(c); if (t >= 0) this.add(t, take, 0.6); else this.removed += take * a; moved += take * a;
      if (emit && Math.random() < 0.02) emit(px, this.G[c] + h, pz, take * a);
    });
    return moved;
  }
  melt(x, z, r, rate, dt) {
    let m = 0; this.rect(x, z, 0, 1, r, -r, r, (c, s, f) => {
      const q = 1 - Math.sqrt(s * s + f * f) / r; if (q <= 0 || this.solid[c]) return;
      const t = Math.min(this.H[c], rate * dt * (0.3 + q)); this.H[c] -= t; m += t; this.W[c] = Math.min(1, this.W[c] + dt * 2 * q); this.touch(c);
    }); m *= this.cell * this.cell; this.removed += m; return m;
  }
  deposit(x, z, vol, r) {
    const a = this.cell * this.cell; r = Math.max(r, this.cell * 1.01); let sum = 0; const list = this._l || (this._l = []); list.length = 0;
    this.rect(x, z, 0, 1, r, -r, r, (c, s, f) => { if (this.solid[c]) return; const q = 1 - (s * s + f * f) / (r * r); if (q > 0) { sum += q; list.push(c, q); } });
    if (!sum) { this.removed += vol; return false; }
    for (let i = 0; i < list.length; i += 2) this.add(list[i], vol / a * list[i + 1] / sum); return true;
  }
  // Ayak / lastik izi: karı sıkıştırır (hacim sıkışma ile azalır)
  press(x, z, nx, nz, halfW, halfL, keep, groom = 0) {
    let v = 0; this.rect(x, z, nx, nz, halfW, -halfL, halfL, (c, s, f) => {
      if (this.solid[c] || this.obj[c]) return; const h = this.H[c]; if (h < 0.004) return;
      const e = 1 - Math.max(Math.abs(s) / halfW, Math.abs(f) / halfL), k = 1 - (1 - keep) * Math.min(1, e * 4 + 0.35);
      this.H[c] = h * k; v += h * (1 - k); this.P[c] = Math.max(this.P[c], 0.45); this.R[c] = groom; this.touch(c);
    }); this.removed += v * this.cell * this.cell;
  }
  // Pist silindiri: yüzeyi düzeltir, kadife dokusu bırakır.
  groom({ x, z, nx, nz, width, len = 0.6, keep = 0.86 }) {
    let sum = 0, n = 0; this.rect(x, z, nx, nz, width / 2, -len, 0, c => { sum += this.H[c]; n++; }); if (!n) return 0;
    const m = sum / n; let g = 0;
    this.rect(x, z, nx, nz, width / 2, -len, 0, c => {
      if (this.solid[c]) return; const h = this.H[c], q = clamp(h + (m - h) * 0.5, 0, 9);
      if (this.R[c] < 1) { g++; this.removed += Math.max(0, h - q * keep) * this.cell * this.cell; this.H[c] = q * keep; } else this.H[c] = q;
      this.P[c] = 0; this.R[c] = 1; this.touch(c);
    }); return g * this.cell * this.cell;
  }
  // ---- yerçekimi: yamaç açısını aşan kar kayar
  relax(iter = 2) {
    let any = 0; const { nx, nz, H, G, P, solid, obj, jit, cell, tx, tz, active, lip, slump: sl } = this, cth = this.clearTh;
    const wall = this.wall; let nw = 0; for (const c of wall) if (!solid[c]) { solid[c] = 1; wall[nw++] = c; } wall.length = nw;
    const off = [1, -1, nx, -nx, nx + 1, nx - 1, -nx + 1, -nx - 1];
    for (let it = 0; it < iter; it++) {
      const fl = this.flip ^= 1;
      for (let q = 0; q < active.length; q++) {
        const t = fl ? q : active.length - 1 - q; if (!active[t]) continue; let moved = 0;
        const tj = t / tx | 0, ti = t % tx, i0 = Math.max(1, ti * TILE), i1 = Math.min(nx - 2, ti * TILE + TILE - 1), j0 = Math.max(1, tj * TILE), j1 = Math.min(nz - 2, tj * TILE + TILE - 1);
        for (let jj = j0; jj <= j1; jj++) { const j = fl ? jj : j0 + j1 - jj;
          for (let ii = i0; ii <= i1; ii++) { const i = fl ? ii : i0 + i1 - ii, c = j * nx + i, h = H[c]; if (h < 0.002) continue;
            const tot = G[c] + h, o = obj[c]; let best = 0, bn = -1; const p = P[c];
            let tan = (this.steep + (this.loose - this.steep) * Math.min(1, p * 1.6)) * jit[(c * 7919) & 4095] * cell; if (h > sl && p > 0.4) tan *= Math.max(0.42, 1 - (h - sl) / sl * 0.9); // uzayan yığın yayılır
            for (let k = 0; k < 8; k++) { const n = c + off[k]; if (solid[n] || obj[n] !== o) continue; const e = tot - G[n] - H[n] - (k < 4 ? tan : tan * SQ2) - (H[n] < cth ? lip : 0); if (e > best) { best = e; bn = n; } }
            if (bn >= 0 && best > 0.0015) {
              const m = Math.min(h, best * 0.45), hn = H[bn]; H[c] = h - m; H[bn] = hn + m;
              P[bn] = (P[bn] * hn + Math.max(p, 0.8) * m) / (hn + m); if (this.R[bn]) this.R[bn] = 0;
              moved += m; const bj = bn / nx | 0, bi = bn - bj * nx, bt = (bj / TILE | 0) * tx + (bi / TILE | 0);
              if (bt !== t) { active[bt] = Math.max(active[bt], 4); this.dirty[bt] = 1; this.evalq[bt] = 1; }
            } } }
        if (moved > 0.004) { active[t] = 6; this.dirty[t] = 1; this.evalq[t] = 1; } else active[t]--;
        any += moved;
      }
    } for (const c of wall) solid[c] = 0; wall.length = 0; return any;
  }
  // İki yanı temizlenmiş ince sırtları ve kırıntıları rüzgâr yavaşça alır (geçişler arasında kalan ipler).
  crumbs(dt) {
    const T = this.active.length, k = Math.min(T, Math.ceil(T * dt / 0.5)), { nx, nz, H, P, solid } = this, w = Math.max(1, Math.round(0.11 / this.cell)), v = w * nx, th = this.clearTh;
    for (let q = 0; q < k; q++) { const t = this._cc = ((this._cc || 0) + 1) % T, tj = t / this.tx | 0, ti = t % this.tx; let m = 0;
      for (let j = Math.max(w, tj * TILE); j < Math.min(nz - w, tj * TILE + TILE); j++) for (let i = Math.max(w, ti * TILE); i < Math.min(nx - w, ti * TILE + TILE); i++) { const c = j * nx + i, h = H[c]; if (h < th || P[c] < 0.3 || solid[c]) continue;
        if ((H[c - w] < th && H[c + w] < th) || (H[c - v] < th && H[c + v] < th)) { const n = h * 0.55 - 0.004; H[c] = Math.max(0, n); m += h - H[c]; } }
      if (m) { this.removed += m * this.cell ** 2; this.dirty[t] = 1; this.evalq[t] = 1; } }
  }
  // Yağış: karoları sırayla doldurur, böylece kare başına maliyet sabit kalır.
  snowfall(rate, dt) {
    const T = this.active.length, k = Math.min(T, Math.max(1, Math.ceil(T * dt / 1.5))), add = rate * dt * T / k;
    for (let q = 0; q < k; q++) { const t = this.fallCursor = (this.fallCursor + 1) % T; const tj = t / this.tx | 0, ti = t % this.tx;
      for (let j = tj * TILE; j < Math.min(this.nz, tj * TILE + TILE); j++) for (let i = ti * TILE; i < Math.min(this.nx, ti * TILE + TILE); i++) { const c = j * this.nx + i; if (this.solid[c]) continue;
        const h = this.H[c]; this.H[c] = h + add * (0.6 + 0.8 * hash(c)); this.P[c] *= h / (h + add * 6 + 1e-6); this.W[c] = Math.max(0, this.W[c] - add * 4); }
      this.dirty[t] = 1; this.evalq[t] = 1; if (Math.random() < 0.2) this.active[t] = Math.max(this.active[t], 2); }
  }
  // ---- ilerleme
  setupZones(n) {
    this.zones = Array.from({ length: n + 1 }, () => ({ total: 0, clear: 0 })); this.tileClear = new Uint16Array(this.active.length * (n + 1)); this.evalq.fill(1);
    for (let c = 0; c < this.zone.length; c++) if (this.zone[c]) { if (this.solid[c]) this.zone[c] = 0; else this.zones[this.zone[c]].total++; }
  }
  evaluate(max = 60) {
    const nz = this.zones.length; if (!nz) return; let done = 0; const T = this.active.length, cnt = new Uint16Array(nz);
    for (let q = 0; q < T && done < max; q++) { const t = this._ec = ((this._ec || 0) + 1) % T; if (!this.evalq[t]) continue; this.evalq[t] = 0; done++; cnt.fill(0);
      const tj = t / this.tx | 0, ti = t % this.tx;
      for (let j = tj * TILE; j < Math.min(this.nz, tj * TILE + TILE); j++) for (let i = ti * TILE; i < Math.min(this.nx, ti * TILE + TILE); i++) { const c = j * this.nx + i, z = this.zone[c]; if (z && (this.groomGoal ? this.R[c] > 0.5 : this.H[c] < this.clearTh)) cnt[z]++; }
      for (let z = 1; z < nz; z++) { const k = t * nz + z; this.zones[z].clear += cnt[z] - this.tileClear[k]; this.tileClear[k] = cnt[z]; } }
  }
  progress(z) { const q = this.zones[z]; return q && q.total ? q.clear / q.total : 1; }
  // ---- zaman atlamalı tekrar için kayıt (mm cinsinden, büyük alanlarda yarım çözünürlük)
  snapshot() { const s = this.H.length > 6e5 ? 2 : 1, w = Math.ceil(this.nx / s), h = Math.ceil(this.nz / s), o = new Uint16Array(w * h), pk = new Uint8Array(w * h);
    for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const c = j * s * this.nx + i * s; o[j * w + i] = Math.min(65535, this.H[c] * 10000); pk[j * w + i] = this.P[c] * 254 + (this.R[c] > 0.5 ? 1 : 0); } return { s, w, h, o, pk }; }
  restore({ s, w, h, o, pk }) { for (let j = 0; j < this.nz; j++) { const b = Math.min(h - 1, j / s | 0) * w; for (let i = 0; i < this.nx; i++) { const k = b + Math.min(w - 1, i / s | 0), c = j * this.nx + i; this.H[c] = o[k] / 10000; this.P[c] = pk[k] / 255; this.R[c] = this.groomGoal ? pk[k] & 1 : 0; } } this.dirty.fill(1); }
}
export function hash(i) { let x = Math.imul(i ^ 0x9e3779b9, 0x85ebca6b); x ^= x >>> 13; x = Math.imul(x, 0xc2b2ae35); x ^= x >>> 16; return (x >>> 0) / 4294967296; }
