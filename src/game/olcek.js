// Çözünürlüğü cihaza göre ayarlar. Kare süreleri 70'er 70'er toplanır, ortancasına bakılır.
// Rahatsa çözünürlük basamak basamak denenir; yavaşlatan basamak geri alınır ve bir daha denenmez.
// Dört kez inmek de işe yaramıyorsa sorun çözünürlük değildir (pil tasarrufu 30 kareye kilitlemiş olabilir): eski netliğe dönülür.
export class Olcek {
  constructor(alt = 0.55, ust = 2) { this.alt = alt; this.ust = ust; this.sifirla(); }
  sifirla() { this.k = 1; this.tavan = this.ust; this.L = []; this.t = 0; this.once = null; this.ilk = null; this.kilit = false; }
  // raw: son karenin süresi (sn). Dönen: null, 'olcek' (k değişti) ya da 'hafif' (daha hafif kaliteye geçilmeli)
  ekle(raw, hafifMi) {
    this.L.push(raw); this.t += raw; if (this.L.length < 70 && !(this.t > 4 && this.L.length > 11)) return null; const s = this.L.sort((a, b) => a - b)[this.L.length >> 1]; this.L = []; this.t = 0;
    if (this.once) { const o = this.once; this.once = null; if (s > o.s * 1.25) { this.tavan = o.k; this.k = o.k; return 'olcek'; } } // son yükseltme yavaşlattı
    if (s > 0.022) {
      const i = this.ilk ||= { s, k: this.k, n: 0 }; if (this.kilit) return null; if (s < i.s * 0.93) { i.s = s; i.k = this.k; i.n = 0; }
      if (i.n >= 4 || this.k <= this.alt) { if (!hafifMi && s > 0.03) { this.sifirla(); return 'hafif'; } if (i.k > this.k && s > i.s * 0.93) { this.k = i.k; this.kilit = true; return 'olcek'; } return null; }
      i.n++; this.tavan = Math.min(this.tavan, this.k * 0.97); this.k = Math.max(this.alt, this.k * 0.85); return 'olcek';
    }
    this.ilk = null; const y = Math.min(this.k * 1.14, this.tavan); if (s < 0.0178 && y > this.k * 1.02) { this.once = { s, k: this.k }; this.k = y; return 'olcek'; } return null;
  }
}
