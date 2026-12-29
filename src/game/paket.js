// Büyük veriler: tek dosyalık derlemede koda gömülü bayt dizisi, site derlemesinde ayrı dosyanın adresi. İkisi de bayt dizisi olarak döner.
// window.__hazir: açılış ekranının yükleme çubuğu çalışırken indirdiği dosyalar (src/site/index.html)
export const baytlar = async p => { if (typeof p !== 'string') return p; const h = globalThis.__hazir?.[p]; if (h) return h; const r = await fetch(p); if (!r.ok) throw new Error(p + ' ' + r.status); return new Uint8Array(await r.arrayBuffer()); };
