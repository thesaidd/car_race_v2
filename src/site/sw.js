// Lapa Lapa çevrimdışı açılsın diye dosyalarını saklar. Yalnız bu klasöre bakar, sitenin öbür sayfalarına dokunmaz
const SURUM = 'lapalapa-__SURUM__', DOSYALAR = __DOSYALAR__;
self.addEventListener('install', e => e.waitUntil(caches.open(SURUM).then(c => Promise.all([c.addAll(DOSYALAR), c.add(new Request('./', { cache: 'no-cache' }))])).then(() => self.skipWaiting())));
self.addEventListener('activate', e => e.waitUntil(caches.keys().then(L => Promise.all(L.filter(k => k.startsWith('lapalapa-') && k !== SURUM).map(k => caches.delete(k)))).then(() => self.clients.claim())));
// sayfa: önce ağ (yeni sürüm hemen gelsin), ağ yoksa ya da 6 saniye susarsa saklanan. Dosyaların adı içeriğine bağlı: önce saklanan
const sayfa = async q => { const c = await caches.open(SURUM), eski = () => c.match('./'); let z; try { const r = await Promise.race([fetch(q), new Promise((_, no) => { z = setTimeout(no, 6000); })]); return r; } catch { return (await eski()) || fetch(q); } finally { clearTimeout(z); } };
self.addEventListener('fetch', e => { const q = e.request; if (q.method !== 'GET' || new URL(q.url).origin !== location.origin) return; e.respondWith(q.mode === 'navigate' ? sayfa(q) : caches.match(q, { ignoreSearch: true }).then(r => r || fetch(q))); });
