"""Modelleri oyunun okuduğu tek dosyaya çevirir: üçgenleme, normal, gölge (ışın atarak), simetri, sıkıştırma."""
import json, zlib, sys, time, math, os
RAPOR = int(os.environ.get('ARAC_RAPOR', 0))
import numpy as np
import bpy, bmesh
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh
from kit import S, G, _bm, _g, _bol, madlar, mno, tekle, donme

SAYDAM = {'cam', 'cam_far', 'cam_koyu'}       # ayrı, saydam çizilir
YAZI = {'yazi', 'yazi2', 'yazig'}             # yüzeye yapışık yazılar gölge atmaz (yoksa çevrelerinde leke kalır)

class Arac:
    """Düğümler: her biri oyunda ayrı hareket edebilen parça öbeği"""
    def __init__(s, ad, **bilgi): s.ad = ad; s.d = {}; s.bilgi = bilgi; s.dugum('govde')
    def dugum(s, ad, yer=(0, 0, 0), don=(0, 0, 0), ust=None, doner=False, kopya=None, gizli=False, adim=.28):
        """don: duruş açısı (rx,ry,rz). doner: gölgesi tek başına pişer (teker, helezon). kopya: gölge için öteki konumlar [(x,y,z,yön)]. gizli: başkasına gölge düşürmez"""
        s.d[ad] = dict(yer=np.array(yer, float), don=don, ust=ust, doner=doner, kopya=kopya, gizli=gizli, adim=adim, L=[]); return ad
    def tek(s, p, d='govde'): s.d[d]['L'] += [(0, g) for g in p]
    def yan(s, p, d='govde'): s.d[d]['L'] += [(1, g) for g in p]          # +x tarafı verilir, öbür yan oyunda aynalanır
    def orta(s, p, d='govde'): s.d[d]['L'] += [(2, g) for g in p]         # kendisi simetrik: yarısı saklanır
    def hid(s, ad, na, pa, nb, pb, r=.035, oran=.56, m='siyah', yan=True, hiz=True):
        """İki düğüm arasında çalışan hidrolik silindir: gövde na'da, mil nb'de; oyunda her karede birbirine çevrilir"""
        from parca import piston_iki
        pa, pb = np.array(pa, float), np.array(pb, float); Ra, ta = s.mat(na); Rb, tb = s.mat(nb); a, b = Ra @ pa + ta, Rb @ pb + tb
        for sx in ((1, -1) if yan else (1,)):
            k = ad + ('' if sx > 0 else '_'); A_, B_ = a * [sx, 1, 1], b * [sx, 1, 1]; d = B_ - A_; L = np.linalg.norm(d); g, ml = piston_iki(L, r, oran, m); rx, ry = -math.asin(d[1] / L), math.atan2(d[0], d[2])
            s.dugum(k + '#g', A_, (rx, ry, 0)); s.tek(g, k + '#g'); s.dugum(k + '#m', B_, (-rx, ry + math.pi, 0)); s.tek(ml, k + '#m'); s.bilgi.setdefault('h', []).append([k, na, (pa * [sx, 1, 1]).round(4).tolist(), nb, (pb * [sx, 1, 1]).round(4).tolist()])
    def mat(s, ad):                            # duruştaki dönme ve konum
        q = s.d[ad]; R, t = donme(*q['don']), q['yer']
        if q['ust']: R0, t0 = s.mat(q['ust']); return R0 @ R, R0 @ t + t0
        return R, t

def ucgen(g, sim, adim):
    """G → üçgen köşeleri, köşe normalleri, malzeme"""
    lo, hi = g.V.min(0), g.V.max(0)
    if (hi - lo).max() > adim * 1.4: g = _bol(g, adim, 'xyz', .022)
    bm = _bm(g); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-5); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=2e-5)
    if sim == 2: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=2e-5, plane_co=(0, 0, 0), plane_no=(1, 0, 0))
    bm.normal_update(); bm.faces.index_update(); fn = np.array([f.normal[:] for f in bm.faces]); fa = np.array([f.calc_area() for f in bm.faces]); pid = bm.faces.layers.int.new('pid')
    for i, f in enumerate(bm.faces): f[pid] = i
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY', ngon_method='BEAUTY'); bm.verts.index_update()
    V = np.array([v.co[:] for v in bm.verts]); T = np.array([[v.index for v in f.verts] for f in bm.faces]); P = np.array([f[pid] for f in bm.faces]); M = np.array([f.material_index for f in bm.faces]); bm.free()
    if not len(T): return None
    n = len(T); e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); cor = np.concatenate([np.stack([np.arange(n) * 3 + a, np.arange(n) * 3 + b], 1) for a, b in ((0, 1), (1, 2), (2, 0))]); tri = np.tile(np.arange(n), 3)
    key = np.sort(e, 1); key = key[:, 0].astype(np.int64) * len(V) + key[:, 1]; o = np.argsort(key, kind='stable'); k = key[o]; _, st, ct = np.unique(k, return_index=True, return_counts=True); i, j = o[st[ct == 2]], o[st[ct == 2] + 1]
    c = np.cos(np.radians(g.a)); ok = (P[tri[i]] == P[tri[j]]) | ((fn[P[tri[i]]] * fn[P[tri[j]]]).sum(1) > c); i, j = i[ok], j[ok]
    ters = e[i, 0] == e[j, 1]; a0, a1 = cor[i, 0], cor[i, 1]; b0, b1 = np.where(ters, cor[j, 1], cor[j, 0]), np.where(ters, cor[j, 0], cor[j, 1])
    r, q = np.concatenate([a0, a1]), np.concatenate([b0, b1]); lab = connected_components(coo_matrix((np.ones(len(r)), (r, q)), shape=(3 * n, 3 * n)), directed=False)[1]
    X = V[T]; ang = np.empty((n, 3))
    for t in range(3):
        u, v = X[:, (t + 1) % 3] - X[:, t], X[:, (t + 2) % 3] - X[:, t]; ang[:, t] = np.arccos(np.clip((u * v).sum(1) / (np.linalg.norm(u, axis=1) * np.linalg.norm(v, axis=1) + 1e-15), -1, 1))
    w = (ang * fa[P][:, None]).ravel(); N = np.zeros((lab.max() + 1, 3)); np.add.at(N, lab, np.repeat(fn[P], 3, 0) * w[:, None]); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-15
    N = N[lab].reshape(n, 3, 3)
    if sim == 2: s = X[:, :, 0].mean(1) > 0; X, N, M = X[s], N[s], M[s]
    al = np.linalg.norm(np.cross(X[:, 1] - X[:, 0], X[:, 2] - X[:, 0]), axis=1) > 1e-9; return X[al], N[al], M[al]

_yon = None
def isinlar(n=112):
    global _yon
    if _yon is None:
        i = np.arange(n) + .5; r = np.sqrt(i / n); t = i * 2.399963; _yon = np.stack([r * np.cos(t), r * np.sin(t), np.sqrt(1 - i / n)], 1)
    return _yon
def golge(P, N, sahne, ntri, R=1.1, yer=None):
    """Köşe başına açıklık (0..1). İçeride kalan köşeler -1"""
    D = isinlar(); k = len(D); up = np.where(np.abs(N[:, 1:2]) < .9, [[0, 1, 0]], [[1, 0, 0]]); U = np.cross(up, N); U /= np.linalg.norm(U, axis=1, keepdims=True); W = np.cross(N, U); out = np.empty(len(P))
    rng = np.random.default_rng(5); fa = rng.random(len(P)) * 2 * np.pi
    for s in range(0, len(P), 4000):
        q = slice(s, s + 4000); c, si = np.cos(fa[q])[:, None], np.sin(fa[q])[:, None]; dx, dy = D[None, :, 0] * c - D[None, :, 1] * si, D[None, :, 0] * si + D[None, :, 1] * c
        d = dx[..., None] * U[q][:, None] + dy[..., None] * W[q][:, None] + D[None, :, 2, None] * N[q][:, None]; o = np.repeat(P[q] + N[q] * .004, k, 0).astype(np.float32); d = d.reshape(-1, 3).astype(np.float32)
        r = sahne.run(o, d, output=True, dists=np.full(len(o), R, np.float32)); pid = r['primID']; h = pid >= 0; t = np.where(h, r['tfar'], R); arka = h & ((r['Ng'] * d).sum(1) > 0); oc = np.where(h, (1 - t / R) ** .7, 0)
        if yer is not None: ty = np.where(d[:, 1] < -1e-3, (o[:, 1] - yer) / -np.minimum(d[:, 1], -1e-3), 1e9); oc = np.maximum(oc, np.where((ty > 0) & (ty < R * 1.6), .55 * (1 - ty / R / 1.6), 0))
        a = 1 - oc.reshape(-1, k).mean(1); a[arka.reshape(-1, k).mean(1) > .42] = -1; out[q] = a
    return out
def sahne_kur(X):
    s = rtcs.EmbreeScene(); TriangleMesh(s, X.astype(np.float32)); return s

def kaynak(X, N, A, M):
    """Ortak köşeleri birleştir, üçgenleri komşuluk sırasına diz"""
    p = np.round(X.reshape(-1, 3) * 1e5).astype(np.int64); n = np.round(N.reshape(-1, 3) * 500).astype(np.int64); m = np.repeat(M, 3)[:, None]; K = np.concatenate([p, n, m], 1); _, ix, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1, 3)
    ok = (inv[:, 0] != inv[:, 1]) & (inv[:, 1] != inv[:, 2]) & (inv[:, 2] != inv[:, 0]); T = inv[ok]; Mt = M[ok]; P = X.reshape(-1, 3)[ix]; Q = N.reshape(-1, 3)[ix]; sira = []
    kom = {}
    for t, (a, b, c) in enumerate(T.tolist()):
        for e in ((a, b), (b, c), (c, a)): kom.setdefault((min(e), max(e)), []).append(t)
    don = np.zeros(len(T), bool); TL = T.tolist()
    for t0 in np.lexsort((np.arange(len(T)), Mt)).tolist():
        if don[t0]: continue
        y = [t0]; don[t0] = True
        while y:
            t = y.pop(); sira.append(t); a, b, c = TL[t]
            for e in ((c, a), (b, c), (a, b)):
                for u in kom[(min(e), max(e))]:
                    if not don[u] and Mt[u] == Mt[t]: don[u] = True; y.append(u)
    sira = np.array(sira); T = T[sira]; Mt = Mt[sira]; f = T.ravel(); u, ilk = np.unique(f, return_index=True); srt = np.argsort(ilk); yeni = np.empty(len(P), np.int64); yeni[u[srt]] = np.arange(len(u)); T = yeni[T]; P, Q = P[u[srt]], Q[u[srt]]
    mv = np.empty(len(P), np.int64); mv[T.ravel()] = np.repeat(Mt, 3); return P, Q, T, mv, ix[u[srt]]

def zz(d, bit=16):                            # fark → zikzak → bayt düzlemleri
    d = np.asarray(d, np.int64).T.ravel(); z = np.where(d >= 0, 2 * d, -2 * d - 1).astype(np.uint32); return (z & 255).astype(np.uint8).tobytes() + ((z >> 8) & 255).astype(np.uint8).tobytes()
def fark(a): return np.diff(np.vstack([np.zeros((1, a.shape[1]), np.int64), a]), axis=0)
def oct16(N, k=1023):
    n = N / np.abs(N).sum(1, keepdims=True); o = n[:, :2].copy(); neg = n[:, 2] < 0; s = np.where(o >= 0, 1., -1.); o[neg] = ((1 - np.abs(n[:, [1, 0]])) * s)[neg]; return np.round(o * k).astype(np.int64)

def paketle(A, sessiz=False):
    """Bir aracın başlığı ve sıkıştırılmış verisi"""
    for _ in (0,):
        t0 = time.time(); H = {}; X_all = []; RP = []
        for ad, q in A.d.items():
            if RAPOR:
                for s_, g in q['L']: say_ = sum(len(f) - 2 for f in g.F); RP.append((say_, ad, madlar()[np.bincount(g.m).argmax()], (g.V.min(0) + g.V.max(0)).round(2) / 2))
            for cam in (0, 1):
                for sim in (0, 1):
                    L = []
                    for s_, g in q['L']:
                        if (1 if s_ else 0) != sim: continue
                        r = ucgen(g, s_, q['adim'])
                        if r is None: continue
                        sd = np.isin(r[2], [mno(k) for k in SAYDAM]); k = sd if cam else ~sd
                        if k.any(): L.append(tuple(x[k] for x in r))
                    if L: H[ad, cam, sim] = [np.concatenate(z) for z in zip(*L)]
        def tam(ad, cam=0):                    # düğümün bütün üçgenleri (yerel)
            o = []
            for sim in (0, 1):
                if (ad, cam, sim) in H: X, _, M = H[ad, cam, sim]; X = X[~np.isin(M, [mno(k) for k in YAZI])]; o.append(X); (o.append((X * [-1, 1, 1])[:, ::-1]) if sim else None)
            return np.concatenate(o) if o else np.zeros((0, 3, 3))
        for ad, q in A.d.items():
            if q['gizli']: continue
            X = tam(ad)
            if not q['kopya']: R, t = A.mat(ad); X_all.append(X @ R.T + t)
            for (x, y, z, s) in (q['kopya'] or []): X_all.append((X * [s, 1, 1])[:, ::s] + [x, y, z])
        dunya = sahne_kur(np.concatenate(X_all)); hb = {}; blob = bytearray()
        def koy(b): o = len(blob); blob.extend(b); return [o, len(b)]
        top = [0, 0]
        for ad, q in A.d.items():
            ag = []
            for (a_, cam, sim), (X, N, M) in H.items():
                if a_ != ad: continue
                P, Q, T, mv, _ = kaynak(X, N, None, M); R, t = A.mat(ad)
                if cam: ao = np.ones(len(P))
                else:
                    olcer = (lambda p, n, sh=sahne_kur(tam(ad)): golge(p, n, sh, 0, R=.35)) if q['doner'] else (lambda p, n: golge(p @ R.T + t, n @ R.T, dunya, 0, yer=0.))
                    ao = olcer(P, Q); b = ao < 0; ft = b[T].any(1)      # köşesi başka parçaya gömülü yüzlerde değer yüzün içinden alınır
                    if ft.any():
                        tt = T[ft]; top_, say = np.zeros(len(P)), np.zeros(len(P))
                        for w in ((.34, .33, .33), (.7, .15, .15), (.15, .7, .15), (.15, .15, .7)):
                            pp = sum(P[tt[:, i]] * w[i] for i in range(3)); nn = sum(Q[tt[:, i]] * w[i] for i in range(3)); nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-12; v = olcer(pp, nn); g_ = v >= 0
                            for i in range(3): np.add.at(top_, tt[g_, i], v[g_] * w[i]); np.add.at(say, tt[g_, i], w[i])
                        y = b & (say > 0); ao[y] = top_[y] / say[y]
                    for _ in range(12):        # başka parçanın içinde kalan köşeler komşularından dolar
                        b = ao < 0
                        if not b.any(): break
                        e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); e = np.vstack([e, e[:, ::-1]]); g_ = ~b[e[:, 1]] & b[e[:, 0]]; s = np.bincount(e[g_, 0], ao[e[g_, 1]], len(P)); c = np.bincount(e[g_, 0], minlength=len(P)); y = b & (c > 0)
                        if not y.any(): break
                        ao[y] = s[y] / c[y]
                    ao = np.where(ao < 0, .35, np.clip(ao, 0, 1))
                olc = max(np.abs(P).max() / 16000, 4e-4)  # komşu farkı da 16 bite sığmalı
                ip = np.round(P / olc).astype(np.int64); hw = 0; kod = np.empty(T.size, np.int64)
                for i, v in enumerate(T.ravel().tolist()):
                    kod[i] = hw - v
                    if v == hw: hw += 1
                kos = []
                for m in mv.tolist():
                    if kos and kos[-1][0] == m: kos[-1][1] += 1
                    else: kos.append([m, 1])
                ag.append(dict(c=cam, s=sim, n=len(P), f=len(T), k=round(olc, 8), m=kos, p=koy(zz(fark(ip))), q=koy(zz(fark(oct16(Q)))), a=koy(np.diff(np.concatenate([[0], np.round(ao * 42).astype(np.int64)])).astype(np.uint8).tobytes()), i=koy((kod & 255).astype(np.uint8).tobytes() + ((kod >> 8) & 255).astype(np.uint8).tobytes())))
                k = 2 if sim else 1; top[0] += len(T) * k; top[1] += len(T)
            hb[ad] = dict(y=[round(float(v), 4) for v in q['yer']], r=[round(float(v), 4) for v in q['don']], u=q['ust'], d=int(q['doner']), g=ag)
        co = zlib.compressobj(9, zlib.DEFLATED, -15, 9); z = co.compress(bytes(blob)) + co.flush(); bas = dict(d=hb, n=top[0], **A.bilgi)
        if RAPOR:
            dt = {}
            for a_ in A.d: dt[a_] = sum(len(v[0]) * (2 if k[2] else 1) for k, v in H.items() if k[0] == a_)
            print(dt); [print(f'{n:6d} {a_:10s} {m:10s} {c}') for n, a_, m, c in sorted(RP, key=lambda t: -t[0])[:RAPOR]]
        if not sessiz: print(f'{A.ad}: {top[0]} üçgen ({top[1]} saklanan), {len(z) / 1024:.0f} KB, {time.time() - t0:.1f} sn', flush=True)
    return bas, z
def birlestir(P, hedef):
    """P: {ad: (başlık, veri)} → tek dosya"""
    kafa = dict(arac={}); blok = []
    for ad, (b, z) in P.items(): kafa['arac'][ad] = dict(b=[sum(map(len, blok)), len(z)], **b); blok.append(z)
    kafa['malz'] = madlar(); js = json.dumps(kafa, separators=(',', ':'), ensure_ascii=False).encode(); co = zlib.compressobj(9, zlib.DEFLATED, -15, 9); js = co.compress(js) + co.flush(); open(hedef, 'wb').write(len(js).to_bytes(4, 'little') + js + b''.join(blok)); return kafa
