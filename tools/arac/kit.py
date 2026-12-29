"""Araç modelleme takımı: ölçülü kesitler + katı cisim işlemleri + pah + bükme.
Eksenler oyunla aynı: +x sol, +y yukarı, +z ileri, birim metre. Bütün işlevler S (parça listesi) döndürür."""
import math, os, re
import numpy as np
import bpy, bmesh
import mapbox_earcut
from shapely.geometry import Polygon, LineString, MultiPolygon, Point, box as _box
from shapely.geometry.polygon import orient
from shapely import affinity
from shapely.ops import unary_union
kare = _box

pi = math.pi
# malzeme adı → numara (src/actors/arac.js içindeki PALET ile aynı sıra)
MALZ = {k: i for i, k in enumerate(re.findall(r'(\w+): P\(', (lambda t: t[t.index('export const PALET'):t.index('const NM')])(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../src/actors/arac.js'), encoding='utf8').read())))}
def mno(ad): return MALZ[ad]
def madlar(): return [k for k, _ in sorted(MALZ.items(), key=lambda t: t[1])]

def donme(rx=0, ry=0, rz=0):                  # YXZ sırası (three.js 'YXZ' ile aynı)
    cx, sx, cy, sy, cz, sz = math.cos(rx), math.sin(rx), math.cos(ry), math.sin(ry), math.cos(rz), math.sin(rz)
    return np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])

class G:
    """Tek ağ: köşeler, çokgenler, yüz başına malzeme, yumuşatma açısı."""
    __slots__ = ('V', 'F', 'm', 'a')
    def __init__(s, V, F, m='govde', a=38):
        s.V = np.asarray(V, float).reshape(-1, 3); s.F = [tuple(int(i) for i in f) for f in F]
        s.m = np.full(len(s.F), mno(m), np.int32) if isinstance(m, str) else np.asarray(m, np.int32); s.a = a
    def kop(s): g = G(s.V.copy(), s.F, s.m.copy(), s.a); return g

class S(list):
    """Parça listesi; zincirleme kullanılır: kutu(...).m('siyah').at(0, 1, 2)"""
    def __add__(s, o): return S(list.__add__(s, o))
    def m(s, ad): return S(_yeni(g, m=np.full(len(g.F), mno(ad), np.int32)) for g in s)
    def aci(s, a): return S(_yeni(g, a=a) for g in s)
    def at(s, x=0, y=0, z=0, rx=0, ry=0, rz=0, k=1):
        R = donme(rx, ry, rz); k = np.broadcast_to(np.asarray(k, float), 3); ters = np.prod(k) < 0
        return S(_yeni(g, V=(g.V * k) @ R.T + [x, y, z], F=[f[::-1] for f in g.F] if ters else None) for g in s)
    def ayna(s): return s.at(k=(-1, 1, 1))
    def cift(s): return s + s.ayna()
    def buk(s, fn):                            # fn(x,y,z) → (x,y,z), dizilerle
        return S(_yeni(g, V=np.stack(np.broadcast_arrays(*fn(*g.V.T.copy())), 1)) for g in s)
    def pah(s, w, seg=2, ang=30, sec=None, prof=.5): return S(_pah(g, w, seg, ang, sec, prof) for g in s)
    def bol(s, d, eks='xyz', alan=0): return S(_bol(g, d, eks, alan) for g in s)
    def kes(s, *b, m=None): return _bool(s, b, 'DIFFERENCE', m)
    def kesis(s, *b, m=None): return _bool(s, b, 'INTERSECT', m)
    def birles(s, *b): return _bool(s, b, 'UNION')
    def yumusat(s, n=2, kir=None): return S(_subd(g, n, kir) for g in s)
    def sinir(s): V = np.vstack([g.V for g in s]); return V.min(0), V.max(0)
    def ters(s): return S(_yeni(g, F=[f[::-1] for f in g.F]) for g in s)

def _yeni(g, V=None, F=None, m=None, a=None):
    q = G.__new__(G); q.V = g.V.copy() if V is None else np.asarray(V, float); q.F = g.F if F is None else F; q.m = g.m if m is None else m; q.a = g.a if a is None else a; return q
def topla(l): r = S(); [r.extend(x) for x in l]; return r
def tekle(s):                                 # hepsini tek ağ yap
    V, F, m, n = [], [], [], 0
    for g in s: V.append(g.V); F += [tuple(i + n for i in f) for f in g.F]; m.append(g.m); n += len(g.V)
    return G(np.vstack(V), F, np.concatenate(m), s[0].a)

# ---- bmesh köprüsü
def _bm(g):
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in g.V.tolist()]
    for f, m in zip(g.F, g.m):
        try: q = bm.faces.new([vs[i] for i in f]); q.material_index = int(m)
        except ValueError: pass
    bm.verts.index_update(); bm.normal_update(); return bm
def _g(bm, a):
    bm.verts.index_update(); g = G.__new__(G); g.V = np.array([v.co[:] for v in bm.verts], float).reshape(-1, 3); g.F = [tuple(v.index for v in f.verts) for f in bm.faces]; g.m = np.array([f.material_index for f in bm.faces], np.int32); g.a = a; bm.free(); return g
def _pah(g, w, seg, ang, sec, prof):
    bm = _bm(g); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.normal_update(); E = []
    for e in bm.edges:
        if len(e.link_faces) != 2: continue
        q = abs(e.calc_face_angle(0))
        if q < math.radians(ang): continue
        if sec:
            a, b = np.array(e.verts[0].co[:]), np.array(e.verts[1].co[:]); d = b - a; d /= np.linalg.norm(d) + 1e-12
            if not sec((a + b) / 2, np.abs(d), [np.array(f.normal[:]) for f in e.link_faces]): continue
        E.append(e)
    if E: bmesh.ops.bevel(bm, geom=E, offset=w, offset_type='OFFSET', segments=seg, profile=prof, affect='EDGES', clamp_overlap=True, material=-1, miter_outer='ARC' if seg > 1 else 'SHARP')
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5); return _g(bm, g.a)
def _bol(g, d, eks, alan):
    bm = _bm(g); lo, hi = g.V.min(0), g.V.max(0); d = np.broadcast_to(np.asarray(d, float), 3)
    for k in range(3):
        if 'xyz'[k] not in eks or hi[k] - lo[k] < d[k] * 1.2: continue
        n = int(round((hi[k] - lo[k]) / d[k])); no = [0, 0, 0]; no[k] = 1
        for i in range(1, n):
            co = [0, 0, 0]; co[k] = lo[k] + (hi[k] - lo[k]) * i / n
            if alan: fs = [f for f in bm.faces if f.calc_area() > alan]; ge = list({e for f in fs for e in f.edges}) + list({v for f in fs for v in f.verts}) + fs
            else: ge = bm.verts[:] + bm.edges[:] + bm.faces[:]
            if ge: bmesh.ops.bisect_plane(bm, geom=ge, dist=1e-5, plane_co=co, plane_no=no)
    return _g(bm, g.a)
_sahne = bpy.context.scene
_mat = []
def _malz(me):                                # boş yuvada katı işlemleri malzemeyi sıfırlıyor, gerçek malzeme koy
    if not _mat: _mat.extend(bpy.data.materials.new(k) for k in madlar())
    for q in _mat: me.materials.append(q)
def _nesne(g):
    me = bpy.data.meshes.new('g'); me.from_pydata(g.V.tolist(), [], g.F)
    _malz(me); me.polygons.foreach_set('material_index', g.m); me.validate(); me.update(); o = bpy.data.objects.new('g', me); _sahne.collection.objects.link(o); return o
def _oku(o, a):
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh(); n = len(me.vertices); V = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', V)
    k = len(me.polygons); st, to, mi = (np.empty(k, np.int32) for _ in range(3)); me.polygons.foreach_get('loop_start', st); me.polygons.foreach_get('loop_total', to); me.polygons.foreach_get('material_index', mi)
    L = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', L); g = G.__new__(G); g.V = V.reshape(-1, 3).astype(float); g.F = [tuple(L[s:s + t].tolist()) for s, t in zip(st, to)]; g.m = mi.copy(); g.a = a; e.to_mesh_clear(); return g
def _sil(*os_):
    for o in os_: me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
def _bool(s, b, islem, m=None):
    b = topla(b); out = S()
    if m: b = b.m(m)
    if not b: return s
    for g in s:
        lo, hi = g.V.min(0), g.V.max(0); yakin = [q for q in b if islem == 'UNION' or not ((q.V.min(0) > hi).any() or (q.V.max(0) < lo).any())]
        if not yakin:
            if islem == 'DIFFERENCE': out.append(g)
            continue
        A = _nesne(g); B = _nesne(tekle(S(yakin))); md = A.modifiers.new('b', 'BOOLEAN'); md.operation = islem; md.object = B; md.solver = 'EXACT'; md.use_self = len(yakin) > 1; md.material_mode = 'INDEX'
        q = _oku(A, g.a); _sil(A, B)
        if len(q.F):
            bm = _bm(q); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-5); bmesh.ops.dissolve_limit(bm, angle_limit=2e-3, use_dissolve_boundaries=False, verts=bm.verts, edges=bm.edges, delimit={'MATERIAL'}); out.append(_g(bm, g.a))
        elif islem == 'UNION': raise RuntimeError('birleşim boş')
    return out
def _subd(g, n, kir):
    bm = _bm(g); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); cr = bm.edges.layers.float.new('crease_edge')
    if kir:
        for e in bm.edges: a, b = np.array(e.verts[0].co[:]), np.array(e.verts[1].co[:]); e[cr] = float(kir((a + b) / 2, a, b) or 0)
    q = _g_me(bm); md = q.modifiers.new('s', 'SUBSURF'); md.levels = n; md.render_levels = n; r = _oku(q, 180 if g.a > 60 else g.a); _sil(q); return r
def _g_me(bm):
    me = bpy.data.meshes.new('g'); bm.to_mesh(me); bm.free()
    _malz(me); o = bpy.data.objects.new('g', me); _sahne.collection.objects.link(o); return o
def _disari(g):
    bm = _bm(g); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return _g(bm, g.a)

# ---- 2B kesitler
def cok(pts, adim=16):
    """Köşe başına yuvarlama yarıçaplı çokgen: (u, v[, r])"""
    P = [np.array(p[:2], float) for p in pts]; R = [p[2] if len(p) > 2 else 0 for p in pts]; n = len(P); out = []
    for i in range(n):
        a, b, c = P[i - 1], P[i], P[(i + 1) % n]; r = R[i]
        if r <= 0: out.append(b); continue
        u, v = a - b, c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v); u /= lu; v /= lv; th = math.acos(np.clip(u @ v, -1, 1))
        if th > pi - .02: out.append(b); continue
        t = min(r / math.tan(th / 2), lu * .499 if R[i - 1] else lu * .98, lv * .499 if R[(i + 1) % n] else lv * .98); r = t * math.tan(th / 2); w = u + v; w /= np.linalg.norm(w); o = b + w * r / math.sin(th / 2); p0, p1 = b + u * t, b + v * t
        a0 = math.atan2(*(p0 - o)[::-1]); da = math.atan2(*(p1 - o)[::-1]) - a0; da = (da + pi) % (2 * pi) - pi; k = max(1, math.ceil(abs(math.degrees(da)) / adim)); out += [o + r * np.array([math.cos(a0 + da * j / k), math.sin(a0 + da * j / k)]) for j in range(k + 1)]
    return Polygon(out).buffer(0)
def dik(u0, u1, v0, v1, r=0, adim=18):
    u0, u1, v0, v1 = min(u0, u1), max(u0, u1), min(v0, v1), max(v0, v1); return cok([(u0, v0, r), (u1, v0, r), (u1, v1, r), (u0, v1, r)], adim)
def daire(u, v, r, n=24): return Polygon([(u + r * math.cos(2 * pi * i / n), v + r * math.sin(2 * pi * i / n)) for i in range(n)])
def cizgi(pts, w, kap=False, yuv=False): return LineString([p[:2] for p in pts]).buffer(w / 2, cap_style='round' if kap else 'flat', join_style='round' if yuv else 'mitre', quad_segs=3)
def halka2(p, d, i=0): return p.buffer(d, join_style='round', quad_segs=4).difference(p.buffer(-i, join_style='round', quad_segs=4) if i else p)
def yumak(pts, n=6, kapali=True):
    """Catmull-Rom eğrisi"""
    P = np.array([p[:2] for p in pts], float) if len(pts[0]) < 3 else np.array(pts, float); k = len(P); out = []; D = P.shape[1]
    for i in range(k if kapali else k - 1):
        g = (lambda j: P[j % k]) if kapali else (lambda j: P[min(max(j, 0), k - 1)]); a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        for j in range(n): t = j / n; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not kapali: out.append(P[-1])
    return np.array(out).reshape(-1, D)

# ---- cisimler
def _uc(P, t, yon):
    n = len(P); T = np.full(n, float(t)); return np.stack({'x': (T, P[:, 1], P[:, 0]), 'y': (P[:, 0], T, P[:, 1]), 'z': (P[:, 0], P[:, 1], T)}[yon], 1)
def ekstr(p, a, b, yon='x', m='govde'):
    """Çokgeni (delikli olabilir) a..b arasında uzat. x: (z,y), y: (x,z), z: (x,y) düzlemi"""
    r = S()
    for q in (p.geoms if hasattr(p, 'geoms') else [p]):
        if q.is_empty or q.geom_type != 'Polygon' or q.area < 1e-8: continue
        q = orient(q.simplify(1e-5)); hal = [np.asarray(q.exterior.coords)[:-1]] + [np.asarray(i.coords)[:-1] for i in q.interiors]; P = np.vstack(hal); n = len(P); V = np.vstack([_uc(P, a, yon), _uc(P, b, yon)]); F = []
        if len(hal) == 1: F += [tuple(range(n)), tuple(range(n, 2 * n))]
        else:
            t = mapbox_earcut.triangulate_float64(P, np.cumsum([len(h) for h in hal]).astype(np.uint32)).reshape(-1, 3); F += [tuple(x) for x in t.tolist()] + [tuple(int(i) + n for i in x) for x in t.tolist()]
        o = 0
        for h in hal: k = len(h); F += [(o + i, o + (i + 1) % k, o + (i + 1) % k + n, o + i + n) for i in range(k)]; o += k
        g = G(V, F, m); bm = _bm(g); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if len(hal) > 1: bmesh.ops.dissolve_limit(bm, angle_limit=1e-3, use_dissolve_boundaries=False, verts=bm.verts, edges=bm.edges)
        r.append(_g(bm, 38))
    return r
def kutu(w, h, d, b=.008, seg=1, m='siyah'):
    x, y, z = w / 2, h / 2, d / 2; V = [(i * x, j * y, k * z) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]; g = S([_disari(G(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m))]); return g.pah(min(b, w * .49, h * .49, d * .49), seg) if b > 0 else g
def kup(x0, x1, y0, y1, z0, z1, b=0, seg=1, m='siyah'): return kutu(abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), b, seg, m).at((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
_EKS = {'x': np.array([[0, 1, 0], [0, 0, 1], [1, 0, 0]], float), 'y': np.array([[0, 0, 1], [1, 0, 0], [0, 1, 0]], float), 'z': np.eye(3)}
def donel(pr, n=20, eks='y', m='celik', kapali=False, a=38, dil=None):
    """Döndürme cismi: (yarıçap, boy) kesiti, eksen boyunca"""
    pr = [tuple(p) for p in pr]; k = len(pr); V, F, ix = [], [], []; tam = dil is None; a0, a1 = dil or (0, 2 * pi); na = n if tam else n + 1
    for r, h in pr:
        if r < 1e-6: ix.append([len(V)] * na); V.append((0, 0, h))
        else: ix.append([len(V) + j for j in range(na)]); V += [(r * math.cos(a0 + (a1 - a0) * j / n), r * math.sin(a0 + (a1 - a0) * j / n), h) for j in range(na)]
    for i in range(k if kapali else k - 1):
        A, B = ix[i], ix[(i + 1) % k]
        for j in range(n):
            q = [A[j], A[(j + 1) % na], B[(j + 1) % na], B[j]]; q = [v for z, v in enumerate(q) if v != q[z - 1]]
            if len(q) > 2: F.append(tuple(q))
    g = G(np.array(V) @ _EKS[eks], F, m, a); V = g.V; t = 0
    for f in F: c = V[list(f)]; nn = np.cross(c[1] - c[0], c[2] - c[0]); t += nn @ (c.mean(0) - V.mean(0) * [0 if eks == 'x' else 1, 0 if eks == 'y' else 1, 0 if eks == 'z' else 1])
    return S([_yeni(g, F=[f[::-1] for f in F]) if (_hacim(g) < 0) else g])
def _hacim(g):
    v = 0; V = g.V
    for f in g.F:
        for i in range(1, len(f) - 1): v += np.dot(V[f[0]], np.cross(V[f[i]], V[f[i + 1]]))
    return v
def sil(r, h, n=16, eks='y', b=.004, m='celik', r2=None, seg=1):
    """Kenarı pahlı silindir, ortası başlangıçta"""
    r2 = r if r2 is None else r2; b = min(b, r * .45, r2 * .45, h * .45); P = [(0, -h / 2)]
    P += [(r - b + b * math.sin(pi / 2 * i / seg), -h / 2 + b - b * math.cos(pi / 2 * i / seg)) for i in range(seg + 1)] if b > 0 else [(r, -h / 2)]
    P += [(r2 - b + b * math.cos(pi / 2 * i / seg), h / 2 - b + b * math.sin(pi / 2 * i / seg)) for i in range(seg + 1)] if b > 0 else [(r2, h / 2)]
    return donel(P + [(0, h / 2)], n, eks, m)
def cember(R, h, r_ic, n=24, eks='x', b=.003, m='celik'):
    """Ortası delik silindir"""
    return donel([(r_ic, -h / 2), (R - b, -h / 2), (R, -h / 2 + b), (R, h / 2 - b), (R - b, h / 2), (r_ic, h / 2)], n, eks, m, kapali=True)
def kure(r, n=14, k=8, m='siyah', kes=1): return donel([(r * math.sin(pi * kes * i / k), -r * math.cos(pi * kes * i / k)) for i in range(k + 1)], n, 'y', m, a=80)
def yol3(pts, r=.05, adim=22):
    """Köşeleri yuvarlatılmış 3B yol"""
    P = [np.array(p, float) for p in pts]; out = [P[0]]
    for i in range(1, len(P) - 1):
        a, b, c = P[i - 1], P[i], P[i + 1]; u, v = a - b, c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v); u /= lu; v /= lv; th = math.acos(np.clip(u @ v, -1, 1))
        if th > pi - .03 or r <= 0: out.append(b); continue
        t = min(r / math.tan(th / 2), lu * .49, lv * .49); rr = t * math.tan(th / 2); w = (u + v) / np.linalg.norm(u + v); o = b + w * rr / math.sin(th / 2); A, B = b + u * t - o, b + v * t - o; om = pi - th; k = max(1, math.ceil(math.degrees(om) / adim))
        out += [o + (A * math.sin(om * (1 - j / k)) + B * math.sin(om * j / k)) / math.sin(om) for j in range(k + 1)]
    return out + [P[-1]]
def boru(pts, r, n=8, m='siyah', kapak=True, kapali=False, kes=None, a=50):
    """Yol boyunca boru. kes: çember yerine (x,y) kesit noktaları"""
    P = np.array(pts, float); k = len(P); T = np.gradient(P, axis=0) if not kapali else np.roll(P, -1, 0) - np.roll(P, 1, 0)
    d = np.diff(np.vstack([P, P[:1]]) if kapali else P, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-12
    for i in range(k):
        q = (d[i - 1] + d[i % len(d)]) if kapali else (d[0] if i == 0 else d[-1] if i == k - 1 else d[i - 1] + d[i]); T[i] = q / (np.linalg.norm(q) + 1e-12)
    up = np.array([0, 1, 0.]) if abs(T[0][1]) < .9 else np.array([0, 0, 1.]); N = np.cross(T[0], up); N /= np.linalg.norm(N); V, F = [], []; R = np.broadcast_to(np.asarray(r, float), k); C = np.array(kes, float) if kes is not None else np.stack([np.cos(np.arange(n) / n * 2 * pi), np.sin(np.arange(n) / n * 2 * pi)], 1); n = len(C)
    for i in range(k):
        N = N - T[i] * (N @ T[i]); N /= np.linalg.norm(N); B = np.cross(T[i], N); ac = 1.0
        if 0 < i < k - 1 or kapali: c = T[i] @ d[i % len(d)]; ac = 1 / max(c, .5)
        V.append(P[i] + R[i] * (C[:, :1] * N * ac + C[:, 1:] * B * (1 if ac < 1.02 else 1)))
    for i in range(k if kapali else k - 1):
        for j in range(n): F.append((i * n + j, i * n + (j + 1) % n, ((i + 1) % k) * n + (j + 1) % n, ((i + 1) % k) * n + j))
    if kapak and not kapali: F += [tuple(range(n))[::-1], tuple(range((k - 1) * n, k * n))]
    g = G(np.vstack(V), F, m, a); return S([_yeni(g, F=[f[::-1] for f in F]) if _hacim(g) < 0 else g])
def hortum(p0, p1, sark=.1, r=.012, n=7, k=9, yon=(0, -1, 0), m='hortum'):
    p0, p1 = np.array(p0, float), np.array(p1, float); y = np.array(yon, float); return boru([p0 + (p1 - p0) * t + y * sark * 4 * t * (1 - t) for t in np.linspace(0, 1, k)], r, n, m)
def loft(kesitler, m='govde', kapak=True, kapali=True, a=38):
    K = [np.array(k, float) for k in kesitler]; n = len(K[0]); F = []
    for i in range(len(K) - 1):
        for j in range(n if kapali else n - 1): F.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    if kapak and kapali: F += [tuple(range(n))[::-1], tuple(range((len(K) - 1) * n, len(K) * n))]
    g = G(np.vstack(K), F, m, a); return S([_disari(g)]) if kapak and kapali else S([g])
def civata(ps, yon='x', r=.012, h=.008, m='celik'):
    """Altıgen cıvata başları; ps: konumlar, yon: '+x' '-y' gibi"""
    e = yon[-1]; s = -1 if yon[0] == '-' else 1; c = donel([(0, h), (r * .9, h), (r, h * .75), (r, 0)], 6, e, m, a=30)
    if s < 0: c = c.at(k=(-1 if e == 'x' else 1, -1 if e == 'y' else 1, -1 if e == 'z' else 1))
    return topla(c.at(*p) for p in ps)
def dizi(s, n, dx=0, dy=0, dz=0): return topla(s.at(dx * i, dy * i, dz * i) for i in range(n))
def cevir(s, n, eks='x', bas=0):
    k = {'x': 'rx', 'y': 'ry', 'z': 'rz'}[eks]; return topla(s.at(**{k: bas + 2 * pi * i / n}) for i in range(n))
def arada(p0, p1, r=.02, n=10, m='celik', b=.003):
    """İki nokta arasında mil"""
    p0, p1 = np.array(p0, float), np.array(p1, float); return boru([p0, p1], r, n, m)
def nisan(s, p0, p1):
    """+z boyunca modellenmiş parçayı p0'dan p1'e yönelt"""
    p0, p1 = np.array(p0, float), np.array(p1, float); d = p1 - p0; L = np.linalg.norm(d); return s.at(*p0, rx=-math.asin(d[1] / L), ry=math.atan2(d[0], d[2]))
def piston(p0, p1, r=.035, oran=.58, m='siyah', mil='krom'):
    """Hidrolik silindir: gövde, mil, uç gözleri, hortum rakorları"""
    L = float(np.linalg.norm(np.array(p1, float) - np.array(p0, float))); k = L * oran
    g = sil(r, k, 14, 'z', .006, m).at(z=k / 2 + r * .6) + sil(r * 1.13, r * .7, 14, 'z', .004, m).at(z=k + r * .25) + sil(r * .5, L - k, 10, 'z', .002, mil).at(z=(L + k) / 2) + sil(r * .95, r * 1.5, 14, 'x', .004, m) + sil(r * .85, r * 1.4, 14, 'x', .004, 'celik').at(z=L) + sil(r * .4, r * 1.9, 10, 'x', .002, 'celik') + sil(r * .4, r * 1.8, 10, 'x', .002, 'celik').at(z=L)
    g += sil(r * .28, r * .7, 8, 'y', .002, 'celik').at(0, r * 1.15, r * 1.5) + sil(r * .28, r * .7, 8, 'y', .002, 'celik').at(0, r * 1.15, k - r * .6); return nisan(g, p0, p1)

# ---- yazı ve işaret
_font = None
def yazi(t, h, m='yazi', kal=.0025, yer='orta', font=None, cozunurluk=2):
    """Kabartma yazı; x-y düzleminde, +z'ye bakar. h: büyük harf boyu"""
    global _font
    f = os.environ.get('ARAC_FONT') if font is None else font
    if f and (_font is None): _font = bpy.data.fonts.load(f)
    c = bpy.data.curves.new('t', 'FONT'); c.body = t; c.size = h / .7; c.resolution_u = cozunurluk; c.extrude = kal / 2; c.align_x = {'orta': 'CENTER', 'sol': 'LEFT', 'sag': 'RIGHT'}[yer]
    if _font: c.font = _font
    o = bpy.data.objects.new('t', c); _sahne.collection.objects.link(o); g = _oku(o, 30); bpy.data.objects.remove(o); bpy.data.curves.remove(c); g.m[:] = mno(m); bm = _bm(g); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_limit(bm, angle_limit=2e-3, verts=bm.verts, edges=bm.edges); g = _g(bm, 30); return S([g]).at(0, -h / 2, 0)
def seritli(p, w, a=pi / 4, m1='serit_k', m2='serit_b', kal=.003, yon='z', bas=0):
    """Çokgeni çapraz uyarı şeritleriyle doldur"""
    x0, y0, x1, y1 = p.bounds; L = (x1 - x0) + (y1 - y0); A, B = [], []; n = int(L / w) + 3
    for i in range(-n, n):
        q = affinity.rotate(_box(i * w, -L, (i + 1) * w, L), a, origin=(0, 0), use_radians=True); q = affinity.translate(q, (x0 + x1) / 2 + bas, (y0 + y1) / 2); (A if i % 2 else B).append(q.intersection(p))
    f = lambda l, m: topla(ekstr(k, 0, kal, yon, m) for q in l if not q.is_empty for k in (q.geoms if hasattr(q, 'geoms') else [q]) if k.geom_type == 'Polygon' and k.area > 1e-5); return f(A, m1) + f(B, m2)
