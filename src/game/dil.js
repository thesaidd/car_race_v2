// Üç dil. Kaynak metin Türkçedir; sözlükler Türkçe metni anahtar olarak kullanır. {0}, {1}… yerlerine değer girer.
import EN from './dil/en.js';
import DE from './dil/de.js';
const S = { tr: null, en: EN, de: DE }, YER = { tr: 'tr-TR', en: 'en-US', de: 'de-DE' }; let d = 'tr';
export const DILLER = [['tr', 'Türkçe'], ['en', 'English'], ['de', 'Deutsch']], eksik = new Set(); // eksik: çevirisi bulunamayanlar (deneme bakar)
export const dil = () => d;
export function dilSec(k) { d = k in S ? k : 'tr'; const e = document.documentElement; if (e) e.lang = d; const m = document.querySelector('meta[name=description]'); if (m) m.content = T('Rahatlatıcı, gerçekçi üç boyutlu kar küreme oyunu.'); document.getElementById('c')?.setAttribute('aria-label', T('Oyun sahnesi')); }
// sıra: oyunda seçilen dil, adresteki ?lang=, sitede seçilen dil, tarayıcının dili
export function ilkDil(secili) {
  let site; try { site = localStorage.getItem('portfolio-language'); } catch {} let ad; try { ad = new URLSearchParams(location.search).get('lang'); } catch {}
  for (const k of [secili, ad, site, (navigator.language || 'tr').slice(0, 2).toLowerCase()]) if (k && k in S) return k; return 'en';
}
export function T(s, ...a) { let r = s; if (S[d]) { r = S[d][s]; if (r === undefined) { eksik.add(s); r = s; } } return a.length ? r.replace(/\{(\d)\}/g, (_, i) => a[i]) : r; }
export const sayi = (v, o) => v.toLocaleString(YER[d], o), yuzde = v => d === 'tr' ? `%${v}` : d === 'de' ? `${v} %` : `${v}%`;
