"""Araçların ortak parçaları: lastik, jant, lamba, ayna, koltuk, direksiyon, bıçak..."""
from kit import *
import bpy, bmesh

# ---- lastik ve jant (eksen x, dış yüz +x)
def desen(ad, w, p):
    """Bir hatvelik diş çokgenleri: (çevre, en)"""
    q = lambda *a: Polygon(a); s = lambda P: affinity.scale(P, 1, -1, origin=(0, 0)); k = lambda P, d: affinity.translate(P, d, 0)
    if ad == 'kis':                           # kış / arazi: beş sıra, zikzak
        g = .009; o = q((g, -.115 * w), (p * .62 - g, -.135 * w), (p - g, .03 * w), (p - g, .115 * w), (p * .38 + g, .135 * w), (g, -.03 * w)); a = q((g, .165 * w), (p - g * 1.3, .145 * w), (p - g * 1.3, .295 * w), (g, .31 * w)); c = k(q((g, .345 * w), (p - g * 1.5, .335 * w), (p - g * 1.5, .5 * w), (g * 1.6, .5 * w)), p * .4); return [o, k(a, p * .2), k(s(a), p * .7), c, k(s(c), p * .5)]
    if ad == 'agir':                          # kamyon çeker: dört sıra iri blok
        g = .012; a = q((g, .02 * w), (p - g, .035 * w), (p - g, .21 * w), (g, .225 * w)); b = k(q((g, .265 * w), (p - g * 1.4, .25 * w), (p - g * 1.4, .5 * w), (g * 1.6, .5 * w)), p * .5); return [a, b, k(s(a), p * .5), s(b)]
    if ad == 'traktor':                       # 45 derece çapraz tırnak
        t = min(.055, p * .42); a = q((0, -.02 * w), (t * .9, -.02 * w), (t * .9 + .20 * w, .22 * w), (t + .34 * w, .5 * w), (.34 * w - .1 * t, .5 * w), (.18 * w, .24 * w)); return [a, k(s(a), p * .5)]
    if ad == 'loder':                         # L3 iş makinesi
        g = p * .13; a = q((g, -.04 * w), (p - g, .0 * w), (p - g, .20 * w), (p - g * .4, .26 * w), (p - g * .4, .5 * w), (g * 1.7, .5 * w), (g * 1.7, .27 * w), (g, .22 * w)); return [a, k(s(a), p * .5)]
    if ad == 'atv':
        a = q((.0, .02 * w), (p * .42, .05 * w), (p * .42, .17 * w), (0, .15 * w)); b = k(q((0, .21 * w), (p * .44, .19 * w), (p * .44, .33 * w), (0, .33 * w)), p * .5); c = q((.0, .37 * w), (p * .40, .37 * w), (p * .36, .5 * w), (p * .04, .5 * w)); return [x for t in (a, b, c) for x in (t, k(s(t), p * .25))]
    if ad == 'kaburga': return []
def lastik(r, w, rj, ad='kis', n=36, dis=.012, tac=None, m='lastik', yan=1., seg=32):
    h = r - rj; rb = r - dis; tac = w * .045 if tac is None else tac; H = w / 2
    q = [(rj + .001, H * .74), (rj + .014, H * .82), (rj + h * .18, H * .91), (rj + h * .42, H * 1.0 * yan), (rj + h * .68, H * .985 * yan), (rb - tac * .9 - .008, H * .92), (rb - tac * .3, H * .6)]
    if ad == 'kaburga':
        q = q[:5] + [(r - tac - .008, H * .94), (r - tac * .7, H * .86)]
        for v in (.62, .22): q += [(r - tac * v * v, H * (v + .045)), (rb - tac * v * v, H * (v + .035)), (rb - tac * v * v, H * (v - .035)), (r - tac * v * v, H * (v - .045))]
    pr = q + [(a, -b) for a, b in q[::-1]]; g = donel(pr, seg, 'x', m, kapali=True, a=42 if ad == 'kaburga' else 50)
    # yanak halkaları
    for u, t in ((.30, .0035), (.55, .0035)): x = H * (.96 if u < .4 else .995) * yan; g += donel([(rj + h * u - .005, x - .004), (rj + h * u, x + t), (rj + h * u + .005, x - .004)], seg, 'x', m).aci(60)
    if ad == 'kaburga': return g
    p = 2 * pi * r / n; B = S()
    for P in desen(ad, w, p):
        c = np.array(P.centroid.coords[0]); e = ekstr(P, 0, 1, 'y', m)[0]; e = G(e.V, [f for f in e.F if not all(e.V[i][1] < .5 for i in f)], m, 30)
        if P.bounds[2] - P.bounds[0] > .11 * r / .4: e = _bol_x(e, .10 * r / .4)
        V = e.V.copy(); u, y, v = V[:, 0], V[:, 1], V[:, 2]; alt = y < .5; u = np.where(alt, u + np.sign(u - c[0]) * .0025, u); v = np.where(alt, v + np.sign(v - c[1]) * .002 * (np.abs(v) < H * .97), v); a = np.abs(v) / H
        R = r - tac * a ** 2 - np.maximum(0, a - .86) * w * .11; Rb = rb - tac * a ** 2 * .9 - .006 - np.maximum(0, a - .86) * w * .20; R = np.where(alt, Rb, R); t = u / r; B.append(G(np.stack([v * np.where(alt, .985, 1), R * np.cos(t), R * np.sin(t)], 1), [f[::-1] for f in e.F], m, 30))
    if B and _yonu(B[0]) < 0: B = B.ters()
    return g + cevir(B, n)
def _bol_x(g, d): return S([g]).bol((d, 9, 9), 'x')[0]
def _yonu(g): f = max(g.F, key=len); V = g.V[list(f)]; n = np.cross(V[1] - V[0], V[2] - V[0]); c = V.mean(0); return n @ np.array([0, c[1], c[2]])
def bijon(n, R, x, r=.011, h=.018, m='krom'): return cevir(donel([(r * 1.2, 0), (r, h * .3), (r * .96, h * .85), (0, h)], 6, 'x', m, a=28).at(x, R, 0), n)
def jant_celik(rj, w, x=.03, delik=8, m='jant', bij=6, gobek=.055, cukur=.05, rd=None):
    """Saç jant: çember + delikli kubbeli disk. x: diskin orta düzlemden dışarı kayması"""
    H = w / 2; g = donel([(rj + .013, H * .80), (rj + .014, H * .77), (rj - .004, H * .70), (rj - .008, H * .3), (rj - .03, H * .12), (rj - .03, -H * .3), (rj + .012, -H * .8), (rj - .012, -H * .8), (rj - .038, -H * .3), (rj - .038, H * .12), (rj - .016, H * .3), (rj - .010, H * .74)], 32, 'x', m, kapali=True)
    R = rj - .022; k = [(gobek, x + .018), (gobek + .02, x + .022), (R * .56, x + .012), (R * .66, x + .026), (R * .80, x + .028), (R * .93, x + .006), (R, x - .012)]; d = donel(k + [(a, b - .012) for a, b in k[::-1]], 32, 'x', m, kapali=True); rd = rd or R * .085; d = d.kes(cevir(sil(rd, .2, 10, 'x', 0).at(x, R * .77, 0), delik), m=m); g += d
    g += donel([(gobek + .003, x + .012), (gobek, x + .03), (gobek * .86, x + .055), (gobek * .5, x + .062), (0, x + .063)], 24, 'x', 'siyah'); return g + bijon(bij, R * .44, x + .018)
def jant_alasim(rj, w, x=.05, kol=5, m='jant', cift=True, bij=5):
    """Döküm jant: çubuklar arasında boşluklar"""
    H = w / 2; g = donel([(rj + .013, H * .82), (rj + .014, H * .78), (rj - .008, H * .62), (rj - .012, -H * .7), (rj + .008, -H * .8), (rj - .016, -H * .78), (rj - .020, H * .5), (rj - .010, H * .76)], 32, 'x', m, kapali=True); R = rj - .012; D = daire(0, 0, R, 36); bos = []
    for i in range(kol):
        a = 2 * pi * i / kol; da = pi / kol; ic, dis = R * .30, R * .90; e0, e1 = da * .52, da * .80; P = [(dis * math.cos(a + e1 * t), dis * math.sin(a + e1 * t)) for t in np.linspace(-1, 1, 5)] + [(ic * math.cos(a + e0 * .7), ic * math.sin(a + e0 * .7)), (ic * math.cos(a - e0 * .7), ic * math.sin(a - e0 * .7))]; bos.append(Polygon(P).buffer(-.008).buffer(.008, quad_segs=2))
        if cift: b = a + da; P = [(R * .86 * math.cos(b + t * .07), R * .86 * math.sin(b + t * .07)) for t in (-1, 1)] + [(R * .46 * math.cos(b + t * .035), R * .46 * math.sin(b + t * .035)) for t in (1, -1)]; bos.append(Polygon(P))
    d = ekstr(D.difference(unary_union(bos)), -.018, .018, 'x', m).pah(.005, 1, 40); d = d.buk(lambda X, Y, Z: (X + x - .035 * np.clip(1 - np.hypot(Y, Z) / R, 0, 1) ** 1.5, Y, Z)); g += d + donel([(R * .20, x - .03), (R * .19, x - .008), (R * .15, x - .002), (0, x)], 24, 'x', m); return g + bijon(bij, R * .27, x - .022, .008, .012, 'celik')
def fren(r=.15, x=0): return donel([(r * .5, x + .012), (r, x + .012), (r, x - .012), (r * .5, x - .012)], 32, 'x', 'celik', kapali=True) + sil(r * .55, .07, 20, 'x', .004, 'dokum').at(x) + kutu(.06, .13, .07, .012, 1, 'dokum').at(x, r * .72, r * .52, rx=-.6)

# ---- lambalar (yüz +z)
def projektor(r=.04, m='far', d=.05): return donel([(r * .98, 0), (r, .002), (r * .96, .004), (r * .86, -d * .20), (r * .68, -d * .48), (r * .52, -d * .66)], 18, 'z', 'yansitici', a=70).ters() + donel([(r * .53, -d * .65), (r * .48, -d * .74), (r * .28, -d * .82), (0, -d * .84)], 14, 'z', m, a=70).ters() + cember(r * 1.12, .008, r * .97, 18, 'z', 0, 'krom')
def far_ev(ev, L, m='far', d=.05):
    """Far evi: ev kutusunun ön yüzüne (en büyük z) projektör yuvaları açar. L: (x, y, r[, malzeme])"""
    zf = max(g.V[:, 2].max() for g in ev); return ev.kes(*[sil(q[2] * 1.0, d * 2.2, 20, 'z', 0, 'siyah').at(q[0], q[1], zf) for q in L]) + topla(projektor(q[2], q[3] if len(q) > 3 else m, d).at(q[0], q[1], zf + .002) for q in L)
def led_lamba(w=.12, h=.09, d=.05, nx=3, ny=2, m='islamba', ayak=True):
    g = kutu(w, h, d, .008, 1, 'siyah').at(0, 0, -d / 2) + topla(kutu(w * .9, h * .9, .004, 0, 1, 'dokum').at(0, 0, -d - .006 - i * .011) for i in range(3)) + kup(-w * .43, w * .43, -h * .40, h * .40, -.002, .0015, 0, 1, 'yansitici'); sx, sy = w * .84 / nx, h * .78 / ny; g += topla(kutu(sx * .80, sy * .78, .004, 0, 1, m).at((i - (nx - 1) / 2) * sx, (j - (ny - 1) / 2) * sy, .003) for i in range(nx) for j in range(ny)); g += kup(-w * .46, w * .46, -h * .44, h * .44, .006, .010, 0, 1, 'cam_far')
    if ayak: g += boru(yol3([(-w * .54, 0, -d * .5), (-w * .54, -h * .72, -d * .5), (w * .54, -h * .72, -d * .5), (w * .54, 0, -d * .5)], .01), .006, 6, 'siyah') + sil(.01, w * 1.12, 8, 'x', .001, 'celik').at(0, 0, -d * .5)
    return g
def tepe_lambasi(r=.065, h=.13, m='tepe'):
    g = sil(r * 1.22, h * .20, 16, 'y', .005, 'siyah').at(0, h * .10) + sil(r * 1.06, h * .10, 16, 'y', 0, 'celik').at(0, h * .24); return g + donel([(r, h * .28), (r * 1.05, h * .40), (r, h * .44), (r * 1.03, h * .58), (r * .96, h * .64), (r * .93, h * .84), (r * .70, h * .98), (0, h * 1.03)], 16, 'y', m, a=60)
def isik_bari(w=1.1, m='tepe', n=8):
    """Alçak profilli uyarı barı"""
    g = kutu(w, .022, .27, .008, 1, 'siyah').at(0, .035) + kutu(w * .3, .06, .26, .02, 2, 'siyah').at(0, .072); g += topla(kutu(w * .335, .064, .265, .026, 3, m).at(s * w * .32, .074) for s in (-1, 1)) + topla(kutu(.03, .035, .12, .006, 1, 'siyah').at(s * w * .36, .012) for s in (-1, 1)); return g + topla(kutu(.007, .068, .27, .002, 1, 'siyah').at(s * w * (.18 + .09 * i), .074) for s in (-1, 1) for i in range(4))
def stop_led(w, h, m='stop'): return kutu(w, h, .02, .006, 1, m) + halka_k(w, h)
def halka_k(w, h, t=.008, d=.026, m='siyah'): return ekstr(dik(-w / 2 - t, w / 2 + t, -h / 2 - t, h / 2 + t, .012).difference(dik(-w / 2, w / 2, -h / 2, h / 2, .008)), -d / 2, d / 2, 'z', m)

# ---- dış donanım
def ayna_ev(w=.18, h=.26, d=.10, m='siyah'): return kutu(w, h, d, min(w, h, d) * .42, 3, m).buk(lambda x, y, z: (x * (1 - .10 * (y / h + .5)), y, z * np.where(z > 0, 1.15 - 1.6 * (x / w) ** 2, 1))) + kutu(w * .84, h * .86, .004, .001, 1, 'ayna').at(0, 0, -d * .5 - .001)
def silecek(p0, p1, boy=.55, aci=0, n=(0, 0, 1)):
    """Cam üstünde kol + lastik; p0 mil, p1 lastik ortası, n camın normali"""
    p0, p1, n = (np.array(k, float) for k in (p0, p1, n)); n /= np.linalg.norm(n); d = p1 - p0; L = np.linalg.norm(d); d /= L; t = np.cross(n, d); u = d * math.cos(aci) + t * math.sin(aci); g = arada(p0 + n * .022, p1 + n * .02, [.011, .006], 6, 'siyah') + arada(p0, p0 + n * .03, .016, 10, 'siyah'); return g + arada(p1 - u * boy / 2 + n * .012, p1 + u * boy / 2 + n * .012, .007, 6, 'siyah') + arada(p1 - u * boy / 2 + n * .005, p1 + u * boy / 2 + n * .005, .0045, 4, 'lastik')
def kapi_kolu(L=.17, m='siyah'): return kutu(.012, .05, L, .006, 1, 'derz').at(.001) + kutu(.022, .024, L * .92, .008, 2, m).at(.016, .004) + kutu(.03, .02, .02, .005, 1, m).at(.008, .004, L * .36) + kutu(.03, .02, .02, .005, 1, m).at(.008, .004, -L * .36)
def mentese(h=.07, m='siyah'): return sil(.011, h, 10, 'y', .002, m) + kutu(.008, h * .8, .06, .002, 1, m).at(-.004, 0, -.03)
def panjur(w, h, n, m='siyah', d=.02, a=.6, cer=True, mc=None):
    """Yüzü +z olan panjurlu ızgara"""
    g = kup(-w / 2, w / 2, -h / 2, h / 2, -d - .004, -d, 0, 1, 'derz') + topla(kutu(w, .004, h / n * 1.05, 0, 1, m).at(0, -h / 2 + (i + .5) * h / n, -d * .45, rx=a) for i in range(n)); return g + (ekstr(dik(-w / 2 - .014, w / 2 + .014, -h / 2 - .014, h / 2 + .014, .014).difference(dik(-w / 2, w / 2, -h / 2, h / 2, .006)), -d, .006, 'z', mc or m).pah(.002, 1, 60) if cer else S())
def tel_izgara(p, hz=.03, k=.0035, z=0, m='siyah', acı=pi / 4):
    """Çokgeni baklava telle doldur (düz şeritler)"""
    x0, y0, x1, y1 = p.bounds; L = math.hypot(x1 - x0, y1 - y0); c = ((x0 + x1) / 2, (y0 + y1) / 2); q = []
    for s in (acı, -acı): q += [affinity.rotate(kare(c[0] - L, c[1] + i * hz - k / 2, c[0] + L, c[1] + i * hz + k / 2), s, origin=c, use_radians=True) for i in range(-int(L / hz), int(L / hz) + 1)]
    return ekstr(unary_union(q).intersection(p), z, z + .004, 'z', m)
def plaka(t='LAPA 57', m='yazi2'): return kutu(.52, .112, .004, .001, 1, 'plaka') + kup(-.258, -.218, -.053, .053, .002, .0032, 0, 1, 'plaka_m') + yazi(t, .068, m).at(.018, 0, .0032) + halka_k(.516, .108, .010, .016)
def basamak(w, d, m='celik', n=5): return ekstr(dik(-w / 2, w / 2, -d / 2, d / 2, .012).difference(unary_union([dik(-w / 2 + .02 + i * (w - .04) / n + .008, -w / 2 + .02 + (i + 1) * (w - .04) / n - .008, -d / 2 + .02, d / 2 - .02, .01) for i in range(n)])), -.014, .014, 'y', m).pah(.002, 1, 60)
def pacalik(w, h, m='lastik', yz=None): g = kutu(w, h, .008, .002, 1, m).at(0, -h / 2) + kutu(w * 1.02, .03, .014, .003, 1, 'celik').at(0, -.012); return g + (yazi(yz, h * .16, 'yazi').at(0, -h * .62, .0045) if yz else S())
def tirabzan(pts, r=.016, m='siyah', yuv=.06, n=8): return boru(yol3(pts, yuv), r, n, m)
def ayak(p, yon='y', r=.03, m='siyah'): return sil(r, .008, 12, yon, .002, m).at(*p)
def yayci(p0, p1, r=.03, k=.007, tur=5, m='celik', n=7):
    p0, p1 = np.array(p0, float), np.array(p1, float); L = np.linalg.norm(p1 - p0); t = np.linspace(0, 1, tur * n + 1); return nisan(boru(np.stack([r * np.cos(t * tur * 2 * pi), r * np.sin(t * tur * 2 * pi), t * L], 1), k, 4, m), p0, p1)
def depo(L, r, m='celik', eks='z', kes=None): return donel([(0, -L / 2), (r * .6, -L / 2), (r * .93, -L / 2 + .02), (r, -L / 2 + .045), (r, L / 2 - .045), (r * .93, L / 2 - .02), (r * .6, L / 2), (0, L / 2)], 18, eks, m, a=50) + topla(cember(r + .006, .035, r - .004, 18, eks, 0, 'siyah').at(**{eks: k * L}) for k in (-.28, .28))
def yangin_tupu(): return donel([(0, 0), (.055, 0), (.06, .01), (.06, .36), (.045, .41), (.02, .43), (.02, .46), (0, .46)], 18, 'y', 'kirmizi', a=50) + kutu(.03, .05, .09, .006, 1, 'siyah').at(0, .48, .02) + boru(yol3([(0, .47, .04), (0, .47, .09), (0, .12, .085)], .03), .009, 6, 'hortum') + kutu(.13, .02, .13, .003, 1, 'celik').at(0, .1)

def piston_iki(L, r=.035, oran=.56, m='siyah', mil='krom'):
    """Ayrı ayrı gövde (+z yönünde) ve mil (ucu başlangıçta, +z gövdeye doğru)"""
    k = L * oran; g = sil(r, k, 14, 'z', .006, m).at(z=k / 2 + r * .6) + sil(r * 1.13, r * .7, 14, 'z', .004, m).at(z=k + r * .25) + sil(r * .95, r * 1.5, 14, 'x', .004, m) + sil(r * .4, r * 1.9, 10, 'x', .002, 'celik') + sil(r * .28, r * .7, 8, 'y', .002, 'celik').at(0, r * 1.15, r * 1.5) + sil(r * .28, r * .7, 8, 'y', .002, 'celik').at(0, r * 1.15, k - r * .6)
    return g, sil(r * .5, L * .93, 10, 'z', .002, mil).at(z=L * .465) + sil(r * .85, r * 1.4, 14, 'x', .004, 'celik') + sil(r * .4, r * 1.8, 10, 'x', .002, 'celik')
def yuz_sec(s, f):
    """Yalnız f(merkez, normal) doğru olan yüzleri bırak (camlar için)"""
    o = S()
    for g in s:
        F, M = [], []
        for q, m in zip(g.F, g.m):
            v = g.V[list(q)]; n = sum((np.cross(v[i] - v[0], v[i + 1] - v[0]) for i in range(1, len(q) - 1)), np.zeros(3)); l = np.linalg.norm(n)
            if l > 1e-10 and f(v.mean(0), n / l): F.append(q); M.append(m)
        if F: o.append(G(g.V, F, np.array(M), g.a))
    return o
def cam_al(ic, kesici, yon, m='cam', es=.3):
    """İç katıdan pencere biçiminde tek yüzlü cam çıkarır"""
    d = np.array(yon, float); return yuz_sec(ic.kesis(kesici), lambda c, n: n @ d > es).m(m)
def giydir(s, hedef, yon='+x', ofs=.0015, d=None):
    """Yazı ve şeritleri yüzeye giydirir: yon boyunca dışarıdan ışın atar, tabanı yüzeye oturtur"""
    from paket import sahne_kur
    X = []
    for g in hedef:
        for f in g.F: X += [g.V[[f[0], f[i], f[i + 1]]] for i in range(1, len(f) - 1)]
    sh = sahne_kur(np.array(X)); k = 'xyz'.index(yon[1]); i = 1 if yon[0] == '+' else -1; o_ = S(); tb = min((g.V[:, k] * i).min() for g in s)
    if d: s = s.bol(d)
    for g in s:
        V = g.V.copy(); O = V.astype(np.float32).copy(); O[:, k] = i * 9; D = np.zeros_like(O); D[:, k] = -i; r = sh.run(O, D, output=True); v = r['primID'] >= 0; y = 9 - r['tfar']
        if not v.all(): y = np.where(v, y, y[v].mean() if v.any() else tb)
        o = np.median(y); y = np.where(y < o - .12, o, y)  # aralıktan içeri kaçan ışın
        V[:, k] = i * (y + ofs + (g.V[:, k] * i - tb)); o_.append(G(V, g.F, g.m, g.a))
    return o_
def bol_da(s, eks, yer):
    o = S(s)
    for y in yer: o = S(_duz(g, 'xyz'.index(eks), y) for g in o)
    return o
def _duz(g, k, y):
    import kit; bm = kit._bm(g); co, no = [0, 0, 0], [0, 0, 0]; co[k] = y; no[k] = 1; bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=co, plane_no=no); return kit._g(bm, g.a)
ara = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
def tekerler(A, ad, g, yerler, agirlik=.35):
    """Teker düğümü: dış yüzü +x; yerler [(x,y,z)], x<0 olanlar yarım tur döner"""
    A.dugum(ad, doner=True, kopya=[(x, y, z, 1 if x > 0 else -1) for x, y, z in yerler]); A.tek(g, ad); A.bilgi.setdefault('t', {})[ad] = [[x, y, z, 1 if x > 0 else -1] for x, y, z in yerler]

# ---- iç mekân
def koltuk(w=.52, m='koltuk', m2='koltuk2', baslik=True, sirt=.62, yaslan=-.17):
    g = kutu(w, .13, .50, .045, 2, m).at(0, 0, .02).bol((.13, 9, .16), 'xz').buk(lambda x, y, z: (x, y + .035 * (np.abs(x) / (w / 2)) ** 3 * (y > -.03) + .02 * np.clip((z - .1) / .15, 0, 1), z)) + kutu(w * .52, .014, .38, .006, 1, m2).at(0, .066, .03)
    s = kutu(w * .96, sirt, .12, .05, 2, m).at(0, sirt / 2).bol((.13, .16, 9), 'xy').buk(lambda x, y, z: (x * (1 - .16 * np.clip((y - .35) / .3, 0, 1)), y, z + .05 * (np.abs(x) / (w / 2)) ** 3 * (z > 0))) + kutu(w * .5, sirt * .72, .014, .006, 1, m2).at(0, sirt * .48, .062)
    if baslik: s += kutu(.25, .17, .09, .04, 2, m).at(0, sirt + .11, .01) + topla(sil(.006, .1, 6, 'y', 0, 'krom').at(k, sirt + .03) for k in (-.06, .06))
    return g + s.at(0, .03, -.24, rx=yaslan) + kutu(w * .86, .10, .42, .01, 1, 'siyah').at(0, -.11, .0)
def direksiyon(R=.19, m='siyah', kol=3, r=.014):
    """Dönme ekseni z; yüzü -z (sürücüye)"""
    t = np.linspace(0, 2 * pi, 29)[:-1]; g = boru(np.stack([R * np.cos(t), R * np.sin(t), 0 * t], 1), r, 8, m, kapali=True) + donel([(0, .02), (.05, .02), (.055, 0), (.045, -.022), (0, -.028)], 20, 'z', m, a=50)
    for i in range(kol): a = -pi / 2 + (i * 2 * pi / kol if kol != 3 else (0, 2.0, -2.0)[i]); g += arada((math.cos(a) * .04, math.sin(a) * .04, 0), (math.cos(a) * R, math.sin(a) * R, 0), [.017, .011], 6, 'gri' if kol == 3 else m)
    return g + sil(.02, .012, 14, 'z', .002, 'krom').at(0, 0, -.028)
def gosterge(w=.34, h=.15):
    """Gösterge paneli, yüzü -z"""
    g = kutu(w, h, .06, .02, 2, 'doseme').at(0, 0, .03) + topla(sil(h * .34, .006, 24, 'z', .001, 'gosterge').at(s * w * .24, 0, -.002) + cember(h * .38, .01, h * .34, 24, 'z', .001, 'krom').at(s * w * .24, 0, -.002) + arada((s * w * .24, 0, -.007), (s * w * .24 - .025, .03, -.007), .0015, 4, 'dugme') for s in (-1, 1)); return g + kutu(w * .12, h * .42, .004, .001, 1, 'ekran').at(0, 0, -.001)

# ---- kar bıçağı: kesici kenarın ortası başlangıç, ön yüz +z
def bicak_kesit(h, R=None, a0=-.42, a1=1.28, n=12):
    """Kavisli kanat kesiti (z,y): alttan üste"""
    R = R or h * .78; t = np.linspace(a0, a1, n); z = -R * np.cos(t); y = R * np.sin(t); y -= y[0]; k = h / y[-1]; z -= z[0]; return np.stack([z, y * k], 1)
def bicak(w, h, m='sari', n=7, lastikli=True, cizgi_=None, yz=None, kal=.007, isaret=True, yay=2, m2='siyah', egim=0.):
    q = bicak_kesit(h); alt = h * .17; W = w / 2; g = S()
    T = np.gradient(q, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); Nn = np.stack([-T[:, 1], T[:, 0]], 1); dis = q + Nn * kal; k0 = np.searchsorted(q[:, 1], alt * .7)
    pr = np.vstack([q[k0:], [q[-1] + T[-1] * .03 + [.018, -.004]], [q[-1] + T[-1] * .03 + [.012, -.018]], dis[k0:][::-1]]); s = ekstr(Polygon(pr).buffer(0), -W, W, 'x', m).bol((.35, 9, 9), 'x'); g += s
    if egim: g = g.buk(lambda x, y, z: (x, y * (1 + egim * (np.abs(x) / W) ** 2 * (y / h)), z))
    # kesici ağız ve cıvataları
    b = np.vstack([q[:1] + [[.004, -.002]], q[k0 + 1:k0 + 2] + [[.006, 0]], q[k0 + 1:k0 + 2] + [[-.012, .0]], q[:1] + [[-.014, -.002]]]); g += ekstr(Polygon(b).buffer(0), -W - .01, W + .01, 'x', 'bicak').pah(.002, 1, 40); nb = max(4, int(w / .28)); c = q[k0] * .8 + q[0] * .2; g += civata([((i + .5) / nb * w - W, c[1], c[0] + .007) for i in range(nb)], '+z', .014, .008, 'celik')
    # arka iskelet
    for i in range(n):
        x = (i / (n - 1) - .5) * (w - .03); j = slice(1, -1); d = dis[j]; r = np.vstack([d, [[d[-1][0] - .05, d[-1][1] - .01], [d[len(d) // 2][0] - .13, d[len(d) // 2][1]], [d[0][0] - .13, d[0][1] + .02]]]); g += ekstr(Polygon(r).buffer(0), x - .005, x + .005, 'x', m2)
    ym = np.interp(h * .45, dis[:, 1], dis[:, 0]); yb = np.interp(h * .16, dis[:, 1], dis[:, 0]); yt = np.interp(h * .9, dis[:, 1], dis[:, 0]); g += kutu(w - .02, .075, .075, .006, 1, m2).at(0, h * .45, ym - .085) + kutu(w - .02, .055, .055, .005, 1, m2).at(0, h * .17, yb - .07) + kutu(w - .02, .035, .035, .004, 1, m2).at(0, h * .90, yt - .022)
    for s_ in (-1, 1): g += ekstr(Polygon(np.vstack([q[k0:] + [[.004, 0]], [[q[-1][0] - .02, q[-1][1]]], dis[k0:][::-1] - [[.035, 0]]])).buffer(0), s_ * W - .006, s_ * W + .006, 'x', m)
    # geri tepme yayları
    for i in range(yay):
        for s_ in (-1, 1): x = s_ * w * (.13 + .16 * i); a, b2 = (x, h * .16, yb - .11), (x, h * .72, np.interp(h * .72, dis[:, 1], dis[:, 0]) - .13); g += yayci(a, b2, .028, .0075, 6, 'celik', 6) + arada(a, b2, .010, 6, 'celik') + kutu(.05, .03, .11, .004, 1, m2).at(a[0], a[1] - .01, a[2] + .035) + kutu(.05, .03, .12, .004, 1, m2).at(b2[0], b2[1] + .01, b2[2] + .05)
    if lastikli:                              # üstte rüzgârda karı kesen lastik
        t = q[-1] + T[-1] * .02; g += ekstr(Polygon([(t[0] - .004, t[1] - .03), (t[0] + .10, t[1] + .115), (t[0] + .108, t[1] + .11), (t[0] + .008, t[1] - .035)]), -W + .02, W - .02, 'x', 'lastik') + ekstr(Polygon([(t[0] + .002, t[1] - .035), (t[0] + .030, t[1] + .006), (t[0] + .036, t[1] + .002), (t[0] + .010, t[1] - .040)]), -W + .02, W - .02, 'x', 'celik')
    if isaret:                                # köşe çubukları
        for s_ in (-1, 1): x = s_ * (W - .035); z = yt - .03; g += sil(.008, .52, 8, 'y', .001, 'turuncu').at(x, h + .20, z) + kure(.022, 10, 6, 'turuncu').at(x, h + .47, z) + sil(.0085, .07, 8, 'y', 0, 'beyaz').at(x, h + .34, z) + sil(.016, .07, 8, 'y', .002, 'siyah').at(x, h - .02, z)
    # kızak ayakları
    for s_ in (-1, 1): x = s_ * w * .36; g += sil(.013, .28, 8, 'y', .002, 'celik').at(x, .15, yb - .17) + donel([(0, .0), (.05, .004), (.062, .018), (.05, .03), (.018, .034), (0, .034)], 14, 'y', 'dokum').at(x, .012, yb - .17) + kutu(.05, .06, .13, .004, 1, m2).at(x, .17, yb - .11)
    if yz: g += yazi(yz, h * .20, 'yazi2' if m in ('sari', 'turuncu') else 'yazig' if m == 'govde' else 'yazi').buk(lambda x, y, z: (x, y + h * .56, z + np.interp(y + h * .56, q[:, 1], q[:, 0]) + .001))
    return g

# ---- kapalı kabin: dış kabuk, iç boşluk, pencereler, tek yüzlü camlar, siyah çerçeveler
class Kabuk:
    def __init__(s, pr, D, wf, yan=None, on=None, arka=None, t=.05, bev=.06, seg=3, sub=(.18, .13, .15), on_z=(1, 4), arka_z=(-4, 0), m='govde', ic_m='doseme2', ek=None, ic_ek=None, cy='cam', co='cam', ca='cam', on_n=(0, .2, .97), arka_n=(0, 0, -1), cerc=.014, prof=.55, x0=.35, bandy=None, ic_t=None):
        s.pr, s.D, s.wf = pr, D, wf; kat = lambda d, mm, b=0: (lambda q: (q.pah(b, seg, 30, prof=prof) if b else q).bol(sub).buk(wf))(ekstr(pr.buffer(d, join_style='mitre'), -D - d, D + d, 'x', mm)); s.kat = kat
        s.dis = kat(0, m, bev); g = s.dis
        if ek: g = g.birles(ek)
        s.ic = kat(-t, ic_m) if not ic_ek else kat(-t, ic_m).birles(ic_ek); g = g.kes(s.ic); K, C, R = S(), S(), S(); cam = kat(-.012, 'cam', bev * .85); isk = kat(.003, 'parlak', bev); icn = kat(-.018, 'parlak')
        if yan is not None:
            K += ekstr(yan, x0, D + .5, 'x', 'siyah').cift(); C += cam_al(cam, ekstr(yan.buffer(.010), x0, D + .5, 'x'), (1, 0, 0), cy).cift(); R += isk.kesis(ekstr(yan.buffer(cerc, join_style='mitre').difference(yan.buffer(-.002)), x0, D + .5, 'x', 'parlak').cift()).kes(icn)
        if on is not None:
            K += ekstr(on, *on_z, 'z', 'siyah'); C += cam_al(cam, ekstr(on.buffer(.010), *on_z, 'z'), on_n, co); R += isk.kesis(ekstr(on.buffer(cerc, join_style='mitre').difference(on.buffer(-.004)), *on_z, 'z', 'parlak')).kes(icn)
        if arka is not None:
            K += ekstr(arka, *arka_z, 'z', 'siyah'); C += cam_al(cam, ekstr(arka.buffer(.010), *arka_z, 'z'), arka_n, ca); R += isk.kesis(ekstr(arka.buffer(cerc, join_style='mitre').difference(arka.buffer(-.002)), *arka_z, 'z', 'parlak')).kes(icn)
        s.g = g.kes(K) if K else g; s.cam, s.cer = C, R; s.i14 = kat(-.014, 'derz')
    def derz(s, yan=None, on=None, ust=None, arka=None, w=.008, z=(0, 9), y=(1, 9), z2=(-9, 0)):
        """Yalnız yüzeyden 14 mm derine inen panel aralıkları; çizgi listeleri"""
        f = lambda L: unary_union([cizgi(c, w, yuv=True) for c in L]); k = S()
        if yan: k += ekstr(f(yan), s.D * .6, s.D + .5, 'x', 'derz').cift()
        if on: k += ekstr(f(on), *z, 'z', 'derz')
        if ust: k += ekstr(f(ust), *y, 'y', 'derz')
        if arka: k += ekstr(f(arka), *z2, 'z', 'derz')
        s.g = s.g.kes(k.kes(s.i14)); return s
def kose(on=.10, us=3.4, W=1.1, z0=0, dar=.05, y0=1.7, y1=3, arka=0., zb=0, dm=.0):
    """Kabin bükümü: ön köşeler yuvarlanır, yukarı doğru hafif daralır"""
    def f(x, y, z):
        a = np.abs(x) / W; return x * (1 - dar * ara(y0, y1, y) ** 1 * (.4 + .6 * np.clip((y - y0) / (y1 - y0), 0, 1))), y + dm * (1 - a ** 2) * ara(y1 - .5, y1, y), z - on * a ** us * ara(z0 - .55, z0, z) + arka * a ** us * ara(zb + .4, zb, z)
    return f
def buyuk_ayna(s=1):
    """Kamyon aynası: iki kollu, büyük ve geniş açılı iki gövde (+x tarafı)"""
    return boru(yol3([(0, .30, 0), (.20, .34, .04), (.20, -.34, .04), (0, -.30, 0)], .05), .014, 8, 'siyah') + ayna_ev(.20, .40, .10).at(.23, .06, .02, ry=.12) + ayna_ev(.19, .19, .09).at(.23, -.25, .02, ry=.12)
def tutamak(p0, p1, d=(.06, 0, 0), r=.014, m='siyah'): p0, p1, d = (np.array(k, float) for k in (p0, p1, d)); return boru(yol3([p0, p0 + d, p1 + d, p1], .03), r, 8, m)
def camurluk(r, w, a0=-.35, a1=pi + .35, k=.012, m='plastik', n=12, dudak=.03):
    """Teker üstü yay (eksen x, merkez teker göbeği); açı z'den y'ye"""
    t = np.linspace(a0, a1, n); P = np.stack([r * np.cos(t), r * np.sin(t)], 1); Q = np.stack([(r + k) * np.cos(t), (r + k) * np.sin(t)], 1); g = ekstr(Polygon(np.vstack([P, Q[::-1]])), -w / 2, w / 2, 'x', m); q = np.stack([(r + dudak) * np.cos(t), (r + dudak) * np.sin(t)], 1); return g + ekstr(Polygon(np.vstack([P, q[::-1]])), w / 2 - .008, w / 2 + .004, 'x', m)
def sase(A, z0, z1, x=.40, y0=.78, y1=1.04, kir=(), m='sase'):
    c = Polygon([(x + .035, y0), (x + .035, y1), (x - .045, y1), (x - .045, y1 - .012), (x + .023, y1 - .012), (x + .023, y0 + .012), (x - .045, y0 + .012), (x - .045, y0)]); A.yan(ekstr(c, z0, z1, 'z', m)); A.orta(topla(sil(.055, 2 * x, 10, 'x', .0, m).at(0, (y0 + y1) / 2, z) for z in kir)); A.yan(civata([(x + .035, (y0 + y1) / 2 + d, z + e) for z in kir for d in (-.06, .06) for e in (-.05, .05)], '+x', .014, .012, 'celik'))
def dingil(z, r, L=1.7, dif=True, on=False, y=None):
    y = r if y is None else y; g = kutu(L, .12, .13, .03, 1, 'sase').at(0, y, z)
    if dif: g += (kure(.20, 14, 9, 'dokum').at(k=(1, 1, .9)) + sil(.15, .06, 14, 'z', .01, 'dokum').at(0, 0, .19) + civata([(.16 * math.cos(a), .16 * math.sin(a), -.10) for a in np.arange(8) * pi / 4], '-z', .013, .012, 'celik')).at(0, y, z)
    return g
def makas(x, z, y, L=1.2, n=5, w=.085, sark=.13): return topla(kutu(w, .016, L * (1 - i * .16), .0, 1, 'dokum').bol((9, 9, .2), 'z').at(x, y - i * .018, z).buk(lambda X, Y, Z: (X, Y + sark * ((Z - z) / (L / 2)) ** 2, Z)) for i in range(n)) + topla(kutu(w + .03, .022, .06, .003, 1, 'sase').at(x, y + .02, z + d) + arada((x - w * .55, y + .03, z + d), (x - w * .55, y - n * .018 - .05, z + d), .011, 6, 'celik') + arada((x + w * .55, y + .03, z + d), (x + w * .55, y - n * .018 - .05, z + d), .011, 6, 'celik') for d in (-.08, .08))
def cift_teker(r=.52, rj=.29, w=.25, ad='agir', n=30, m='jant2'):
    """Çift lastikli arka teker (dış yüzü +x), planet redüktörlü göbek"""
    L = lastik(r, w, rj, ad, n, .014, seg=36); d = w / 2 + .035; H = w / 2
    ring = donel([(rj + .013, H * .8), (rj + .014, H * .76), (rj - .004, H * .7), (rj - .008, -H * .7), (rj + .012, -H * .8), (rj - .012, -H * .8), (rj - .016, H * .7), (rj - .010, H * .76)], 36, 'x', m, kapali=True); R = rj - .015
    disk = donel([(.10, -.10), (R * .62, -.10), (R * .80, -.075), (R, -.095), (R, -.107), (R * .80, -.087), (R * .62, -.112), (.10, -.112)], 36, 'x', m, kapali=True).kes(cevir(sil(.024, .2, 10, 'x', 0).at(-.09, R * .80, 0), 10)); g = L.at(d) + L.at(-d) + ring.at(d) + ring.at(-d) + disk.at(d); return g + donel([(.125, d - .10), (.125, d - .02), (.115, d + .0), (.10, d + .035), (.05, d + .045), (0, d + .045)], 20, 'x', m) + bijon(10, .165, d - .10, .014, .03) + civata([(d + .0, .108 * math.cos(a), .108 * math.sin(a)) for a in np.arange(8) * pi / 4], '+x', .009, .01, 'celik')
def ikaz_levha(w, h, s=.11): return kutu(w, h, .006, .002, 1, 'beyaz') + seritli(dik(-w / 2 + .006, w / 2 - .006, -h / 2 + .006, h / 2 - .006), s, pi / 4, kal=.002).at(0, 0, .003)
def merdiven(w, h, n, d=.12, m='celik'): return topla(arada((s * w / 2, 0, 0), (s * w / 2, h, 0), .016, 8, m) for s in (-1, 1)) + topla(kutu(w, .02, .045, .003, 1, m).at(0, (i + .6) * h / n, 0) for i in range(n)) + topla(arada((s * w / 2, y, 0), (s * w / 2, y, -d), .012, 6, m) for s in (-1, 1) for y in (h * .1, h * .92))
def borda(s, G_, m=None): return giydir(s, G_, '+x')
def yuzey(P, k=.006, m='govde', a=50, ters=False):
    """nu×nv nokta ızgarasından kalınlığı olan kabuk"""
    P = np.array(P, float); nu, nv = P.shape[:2]; du, dv = np.gradient(P, axis=0), np.gradient(P, axis=1); N = np.cross(du, dv); N /= np.linalg.norm(N, axis=2, keepdims=True) + 1e-12; N = -N if ters else N; Q = P - N * k; ix = np.arange(nu * nv).reshape(nu, nv); t = nu * nv; F = []
    for i in range(nu - 1):
        for j in range(nv - 1): q = (ix[i, j], ix[i + 1, j], ix[i + 1, j + 1], ix[i, j + 1]); F += [q, tuple(v + t for v in q[::-1])]
    kn = [ix[i, 0] for i in range(nu)] + [ix[-1, j] for j in range(1, nv)] + [ix[i, -1] for i in range(nu - 2, -1, -1)] + [ix[0, j] for j in range(nv - 2, 0, -1)]
    F += [(kn[i], kn[i - 1], kn[i - 1] + t, kn[i] + t) for i in range(len(kn))]; import kit; return S([kit._disari(G(np.vstack([P.reshape(-1, 3), Q.reshape(-1, 3)]), F, m, a))])
def zincir(r, w, n=12, k=.007, m='celik', hw=None):
    """Kar zinciri: iki yan halka ve lastiğin üstünden geçen çapraz sıralar"""
    H = w / 2 * 1.04; ri = r * .80; t = np.linspace(0, 2 * pi, 25)[:-1]; g = topla(boru(np.stack([0 * t + s * H, ri * np.cos(t), ri * np.sin(t)], 1), k, 4, m, kapali=True) for s in (-1, 1)); P = lambda x, q, a: (x, q * math.cos(a), q * math.sin(a))
    for i in range(n): a, b = 2 * pi * i / n, 2 * pi * (i + .5) / n; c = (a + b) / 2; e = r + k * .6; g += boru([P(-H, ri, a), P(-H * .98, r * .955, a), P(-H * .5, e, a + (c - a) * .5), P(H * .5, e, b - (b - c) * .5), P(H * .98, r * .955, b), P(H, ri, b)], k * 1.25, 4, m) + boru([P(-H, ri, b), P(-H * .98, r * .955, b), P(-H * .5, e, b + (c - a) * .5), P(H * .5, e, a + 2 * pi / n - (b - c) * .5), P(H * .98, r * .955, a + 2 * pi / n), P(H, ri, a + 2 * pi / n)], k * 1.25, 4, m)
    return g
def yuvarlak_far(r=.075, d=.10, m='far'): return donel([(0, -d), (r * .45, -d * .96), (r * .85, -d * .55), (r * 1.02, -d * .12), (r * 1.06, 0), (r * .98, .004), (r * .93, -.004)], 20, 'z', 'krom', a=50) + donel([(r * .95, -.003), (r * .80, -d * .30), (r * .50, -d * .60), (r * .2, -d * .7)], 16, 'z', 'yansitici', a=70).ters() + kure(r * .30, 10, 5, m).at(0, 0, -d * .45) + donel([(r * .96, .001), (r * .7, .010), (r * .35, .015), (0, .017)], 16, 'z', 'cam_far', a=80)
