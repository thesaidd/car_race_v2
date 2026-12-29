// Açılış ekranı: oyunun dosyalarını aynı anda indirir, gerçek ilerlemeyi gösterir, sonra oyunu başlatır (yalnız site derlemesi)
(() => {
  const DOSYALAR = __DOSYALAR__, $ = s => document.querySelector('#acilis ' + s), kok = document.getElementById('acilis'), oku = f => { try { return f(); } catch { return null; } };
  // dil sırası src/game/dil.js ile aynı
  const M = { tr: ['Kar yağıyor…', 'Oyun yüklenemedi. Bağlantını denetleyip tekrar dene.', 'Tekrar dene', 'Bu oyun WebGL 2 istiyor. Tarayıcında donanım hızlandırmayı açıp tekrar dene.'], en: ['Snow is falling…', 'The game could not load. Check your connection and try again.', 'Try again', 'This game needs WebGL 2. Turn on hardware acceleration in your browser and try again.'], de: ['Es schneit…', 'Das Spiel konnte nicht geladen werden. Prüfe deine Verbindung und versuche es noch einmal.', 'Noch einmal versuchen', 'Dieses Spiel braucht WebGL 2. Schalte im Browser die Hardwarebeschleunigung ein und versuche es noch einmal.'] };
  const dil = [oku(() => JSON.parse(localStorage['lapalapa.v1']).set.dil), oku(() => new URLSearchParams(location.search).get('lang')), oku(() => localStorage['portfolio-language']), (navigator.language || 'tr').slice(0, 2).toLowerCase(), 'en'].find(k => k && Object.hasOwn(M, k)), m = M[dil]; document.documentElement.lang = dil;
  const sorun = i => { kok.className = 'sorun'; $('p').textContent = m[i]; $('button').textContent = m[2]; $('button').onclick = () => location.reload(); };
  if (!oku(() => document.createElement('canvas').getContext('webgl2'))) return sorun(3);
  const top = DOSYALAR.reduce((a, d) => a + d[1], 0); let in_ = 0, son = -1; const yaz = () => { const y = Math.min(100, Math.floor(in_ / top * 100)); if (y === son) return; son = y; $('p').textContent = m[0]; $('i').style.transform = `scaleX(${in_ / top})`; $('.cubuk').setAttribute('aria-valuenow', y); }; yaz();
  const indir = async ([ad, boy]) => { // akış okunamıyorsa dosya bitince sayılır
    const r = await fetch(ad); if (!r.ok) throw new Error(ad + ' ' + r.status); if (!r.body?.getReader) { const b = new Uint8Array(await r.arrayBuffer()); in_ += boy; yaz(); return b; }
    const o = r.body.getReader(); let b = new Uint8Array(boy), n = 0; for (;;) { const { done, value: v } = await o.read(); if (done) break; if (n + v.length > b.length) { const y = new Uint8Array((n + v.length) * 2); y.set(b.subarray(0, n)); b = y; } b.set(v, n); n += v.length; in_ += v.length; yaz(); } return b.subarray(0, n);
  };
  Promise.all(DOSYALAR.map(async d => { const b = await indir(d); if (d[0].endsWith('.bin')) (window.__hazir ||= {})[d[0]] = b; })).then(() => new Promise((ok, no) => { const s = document.createElement('script'); s.src = DOSYALAR[0][0]; s.onload = ok; s.onerror = no; document.body.append(s); })).then(() => {
    oku(() => sessionStorage.removeItem('lapa-tekrar')); if (window.isSecureContext && navigator.serviceWorker) navigator.serviceWorker.register('./sw.js').then(r => r.active && r.update()).catch(() => {}); // çevrimdışı açılma; dönen oyuncuda yeni sürüm denetlenir
  }).catch(e => { // yeni sürüm yayınlanırken eski sayfa açık kalmış olabilir: bir kez kendiliğinden yenile
    console.warn(e); if (navigator.onLine !== false && oku(() => sessionStorage['lapa-tekrar'] ? null : (sessionStorage['lapa-tekrar'] = '1'))) location.reload(); else { oku(() => sessionStorage.removeItem('lapa-tekrar')); sorun(1); }
  });
})();
