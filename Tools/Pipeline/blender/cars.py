"""Procedural generator for the three original player cars and two civilian traffic cars. Run: blender -b -P cars.py -- [car id] """
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ghlib import *
from mathutils.bvhtree import BVHTree

# Numbers shared with CarSpec.cs: wheelbase, track, wheel radius/width, front weight, body size.
CARS = {
 'poyraz_gt': dict(wb=2.64, tr=1.62, r=.34, w=.255, fw=.54, W=1.90, H=1.30, L=4.52, fo=.90, spokes=10, wing='lip',
    top=[(0,.80),(.05,.97),(.16,1.02),(.30,1.0),(.62,.95),(.72,.90),(.86,.80),(.95,.68),(1,.56)], sh=[(0,.72),(.08,.86),(.24,.90),(.5,.84),(.80,.77),(.93,.65),(1,.52)], wd=[(0,.80),(.04,.90),(.16,.985),(.3,.985),(.5,.95),(.78,.985),(.92,.90),(.98,.76),(1,.66)], bot=[(0,.40),(.1,.24),(.25,.17),(.75,.16),(.95,.17),(1,.24)],
    roof=[(.10,.99),(.20,1.10),(.33,1.25),(.46,1.30),(.55,1.27),(.66,1.08),(.745,.88)], rw=.60, cut=(.215,.535)),
 'lodos_rs': dict(wb=2.56, tr=1.58, r=.33, w=.245, fw=.53, W=1.82, H=1.30, L=4.36, fo=.86, spokes=6, wing='big',
    top=[(0,.86),(.04,1.0),(.16,1.02),(.30,1.0),(.60,.95),(.72,.92),(.88,.84),(.96,.74),(1,.62)], sh=[(0,.80),(.06,.90),(.24,.90),(.5,.86),(.82,.80),(.95,.70),(1,.58)], wd=[(0,.86),(.03,.93),(.14,.99),(.3,.985),(.5,.94),(.78,.99),(.93,.93),(.985,.84),(1,.78)], bot=[(0,.36),(.08,.22),(.25,.17),(.75,.16),(.96,.16),(1,.22)],
    roof=[(.115,1.0),(.19,1.14),(.29,1.27),(.42,1.30),(.52,1.27),(.625,1.09),(.70,.91)], rw=.63, cut=(.20,.50)),
 'karayel_v12': dict(wb=2.72, tr=1.70, r=.355, w=.31, fw=.44, W=2.02, H=1.16, L=4.72, fo=1.02, spokes=5, wing='active',
    top=[(0,.80),(.04,.92),(.14,.98),(.28,.99),(.45,.92),(.62,.82),(.78,.70),(.90,.58),(1,.40)], sh=[(0,.72),(.06,.84),(.20,.92),(.36,.86),(.55,.74),(.80,.73),(.92,.56),(1,.37)], wd=[(0,.84),(.04,.93),(.16,1.0),(.32,.975),(.48,.90),(.66,.93),(.80,.985),(.93,.90),(.985,.74),(1,.60)], bot=[(0,.42),(.09,.22),(.22,.13),(.8,.12),(.96,.12),(1,.18)],
    roof=[(.10,.95),(.24,1.05),(.38,1.13),(.49,1.16),(.57,1.12),(.68,.95),(.785,.71)], rw=.52, cut=(.33,.56)),
 # Civilian traffic
 'sehir_sedan': dict(wb=2.62, tr=1.54, r=.315, w=.205, fw=.56, W=1.78, H=1.46, L=4.45, fo=.88, spokes=8, wing='',
    top=[(0,.92),(.04,1.06),(.14,1.08),(.28,1.06),(.62,1.03),(.72,.99),(.88,.90),(.96,.80),(1,.68)], sh=[(0,.86),(.06,.95),(.24,.97),(.5,.95),(.82,.87),(.95,.77),(1,.64)], wd=[(0,.86),(.04,.94),(.16,.985),(.3,1.0),(.5,.99),(.78,.985),(.93,.93),(.985,.84),(1,.76)], bot=[(0,.40),(.08,.27),(.25,.21),(.75,.20),(.96,.21),(1,.28)],
    roof=[(.10,1.06),(.19,1.24),(.29,1.41),(.42,1.46),(.54,1.43),(.645,1.22),(.73,.98)], rw=.64, cut=(.20,.535)),
 'kargo_van': dict(wb=2.95, tr=1.62, r=.335, w=.215, fw=.52, W=1.92, H=1.92, L=4.90, fo=.86, spokes=8, wing='',
    top=[(0,1.02),(.03,1.10),(.16,1.12),(.45,1.12),(.70,1.10),(.80,1.06),(.91,.98),(.97,.86),(1,.72)], sh=[(0,.96),(.05,1.0),(.24,1.02),(.5,1.02),(.82,.95),(.95,.83),(1,.68)], wd=[(0,.93),(.03,.97),(.16,1.0),(.5,1.0),(.8,.99),(.93,.95),(.985,.86),(1,.78)], bot=[(0,.42),(.05,.30),(.25,.25),(.75,.24),(.96,.25),(1,.32)],
    roof=[(.015,1.10),(.035,1.62),(.07,1.86),(.25,1.92),(.55,1.90),(.66,1.74),(.80,1.08)], rw=.80, cut=(.50,.66)),
}

def curve(pts):
    """Monotone cubic (PCHIP) interpolation: smooth panels without overshoot."""
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]; n = len(xs); h = [xs[i+1]-xs[i] for i in range(n-1)]; d = [(ys[i+1]-ys[i])/h[i] for i in range(n-1)]; m = [d[0]] + [0]*(n-2) + [d[-1]]
    for i in range(1, n-1):
        if d[i-1]*d[i] > 0: w1 = 2*h[i]+h[i-1]; w2 = h[i]+2*h[i-1]; m[i] = (w1+w2)/(w1/d[i-1]+w2/d[i])
    def f(x):
        x = min(max(x, xs[0]), xs[-1]); i = max(0, min(n-2, next((k-1 for k in range(1, n) if x <= xs[k]), n-2))); t = (x-xs[i])/h[i]
        return ys[i]*(2*t**3-3*t*t+1)+h[i]*m[i]*(t**3-2*t*t+t)+ys[i+1]*(-2*t**3+3*t*t)+h[i]*m[i+1]*(t**3-t*t)
    return f

def catmull(P, k):
    out = []
    for i in range(len(P)-1):
        a = P[max(0, i-1)]; b = P[i]; c = P[i+1]; d = P[min(len(P)-1, i+2)]
        for j in range(k): t = j/k; out.append(tuple(.5*((2*b[q])+(-a[q]+c[q])*t+(2*a[q]-5*b[q]+4*c[q]-d[q])*t*t+(-a[q]+3*b[q]-3*c[q]+d[q])*t**3) for q in (0, 1)))
    return out+[P[-1]]

def wheel(name, c, lodn):
    n = 48 if lodn == 0 else 20; r, w = c['r'], c['w']; m = Mesh(name); h = w/2; R = r*.735
    tyre = [(-h*.72, R), (-h*.98, R+.025), (-h, r*.88), (-h*.93, r*.96), (-h*.72, r), (h*.72, r), (h*.93, r*.96), (h, r*.88), (h*.98, R+.025), (h*.72, R)]; m.ring(tyre, 'Rubber', n)
    # Outer side is +x (right wheel); the left wheel is the same mesh rotated half a turn.
    m.ring([(h*.80, R+.004), (h*.93, R-.004), (h*.90, R-.022), (h*.55, R-.035), (-h*.75, R-.02)], 'Rim', n); m.ring([(-h*.1, .001), (-h*.1, R-.03)], 'Trim', n)
    m.ring([(h*.18, .06), (h*.18, R*.80), (h*.30, R*.80), (h*.30, .06)], 'BrakeDisc', n)
    k = c['spokes']; twin = c['spokes'] == 5
    for i in range(k):
        for off in ((-.13, .13) if twin else (0,)):
            t = 2*math.pi*i/k; a0, a1 = t+off*.3, t+off*1.25; wd = .022 if k > 8 or twin else .036
            def P(a, rad, s, x): return (x, rad*math.cos(a)-s*math.sin(a), rad*math.sin(a)+s*math.cos(a))
            r0, r1 = .045, R-.012; x0, x1 = h*.62, h*.80; b = .03
            A = [P(a0, r0, -wd*1.25, x0), P(a0, r0, wd*1.25, x0), P(a1, r1, wd*.8, x1), P(a1, r1, -wd*.8, x1)]; C = [(p[0]-b, p[1], p[2]) for p in A]
            m.face(A, 'Rim'); 
            for q in range(4): m.face([A[q], A[(q+1) % 4], C[(q+1) % 4], C[q]], 'Rim')
    m.ring([(h*.45, .062), (h*.70, .058), (h*.74, .034), (h*.74, .001)], 'Rim', 20 if lodn == 0 else 10); o = m.build(True, 32); return o

def body(cid, c):
    L, W = c['L'], c['W']; front = c['wb']*(1-c['fw'])+c['fo']; back = front-L; zf = c['wb']*(1-c['fw']); zr = -c['wb']*c['fw']; Z = lambda u: back+u*L; U = lambda z: (z-back)/L
    top, sh, wd, bot, roof = (curve(c[k]) for k in ('top', 'sh', 'wd', 'bot', 'roof')); r = c['r']
    bump = lambda z: math.exp(-((z-zf)/.40)**2)+math.exp(-((z-zr)/.44)**2)
    def section(u):
        z = Z(u); w = wd(u)*W/2+.012*bump(z); s = sh(u)+.035*bump(z); t = max(top(u), s+.012); b = bot(u); mid = b+(s-b)
        q = lambda f: b+(s-b)*f
        P = [(0, b), (w*.55, b), (w*.86, b+.006), (w*.955, q(.10)), (w*.985, q(.26)), (w*.968, q(.46)), (w*.985, q(.68)), (w*1.0, q(.86)), (w*.975, q(.97)), (w*.90, s+(t-s)*.30), (w*.70, s+(t-s)*.74), (w*.38, s+(t-s)*.96), (0, t)]
        return z, catmull(P, 3)
    nu = 84; us = [.5-.5*math.cos(math.pi*i/nu) for i in range(nu+1)]; us = [.55*a+.45*i/nu for i, a in enumerate(us)]
    m = Mesh('shell'); secs = [section(u) for u in us]; k = len(secs[0][1])
    ring = lambda s, sd: [(sd*p[0], p[1], s[0]) for p in s[1]]
    for sd in (1, -1):
        for i in range(nu):
            A, C = ring(secs[i], sd), ring(secs[i+1], sd)
            for j in range(k-1): m.face([A[j], A[j+1], C[j+1], C[j]], 'Trim' if j < 6 else 'CarPaint')
        for s in (secs[0], secs[-1]): m.face(ring(s, sd), 'CarPaint') if False else None
    # End caps as strips between the two halves
    for s in (secs[0], secs[-1]):
        a, b = ring(s, 1), ring(s, -1)
        for j in range(k-1): m.face([a[j], a[j+1], b[j+1], b[j]], 'CarPaint' if j > 6 else 'Trim')
    shell = m.build(True, 34)
    # Wheel arches
    for z in (zf, zr):
        for sd in (1, -1):
            cm = Mesh('cut'); R = r*1.10+.012; cm.tube((sd*(W/2-c['w']-.13), r+.005, z), (sd*(W/2+.3), r+.005, z), R, R, 'Trim', 40); co = cm.build(); mo = shell.modifiers.new('b', 'BOOLEAN'); mo.object = co; mo.operation = 'DIFFERENCE'; mo.solver = 'EXACT'; apply(shell); bpy.data.objects.remove(co)
    shade(shell, 34)
    # Greenhouse: windscreen, side glass, roof and pillars from one loft
    g = Mesh('cabin'); u0, u1 = c['roof'][0][0], c['roof'][-1][0]; ng = 112; nr = 22; hmax = c['H']
    def cab(u):
        z = Z(u); y1 = roof(u); base = min(sh(u)-.02, y1-.004); wb = (wd(u)*W/2)*.865; f = max(0., min(1., (y1-base)/(hmax-base))); wt = wb+(c['rw']*W/2*1.0-wb)*min(1, f*1.05); pts = []
        for j in range(nr+1):
            t = j/nr
            if t < .55: q = t/.55; x = wb+(wt-wb)*q**1.25; y = base+(y1-base)*.90*math.sin(q*math.pi/2)**.92
            else: q = (t-.55)/.45; x = wt*math.cos(q*math.pi/2)**.62 if q < 1 else 0.; y = base+(y1-base)*(.90+.10*math.sin(q*math.pi/2)**.8)
            pts.append((x, y))
        return z, pts, y1, base
    cs = [cab(u0+(u1-u0)*i/ng) for i in range(ng+1)]; c0, c1 = c['cut']; bp = c0+(c1-c0)*.42
    peakf = max(range(ng+1), key=lambda i: cs[i][2])
    for sd in (1, -1):
        for i in range(ng):
            A, C = cs[i], cs[i+1]; u = u0+(u1-u0)*(i+.5)/ng
            for j in range(nr):
                yy = (A[1][j][1]+A[1][j+1][1])/2; y1 = (A[2]+C[2])/2; base = A[3]; side = j < nr*.55
                if side: glass = c0 < u < c1+.13 and yy > base+.045 and yy < y1-.075 and abs(u-bp) > .009
                else: glass = (u > c1+.012 and u < u1-.012 or u < c0+(.0 if cid != 'karayel_v12' else -.06) and u > u0+.022) and j < nr+1 and A[1][j][0] < A[1][int(nr*.55)][0]*.985
                g.face([(sd*A[1][j][0], A[1][j][1], A[0]), (sd*A[1][j+1][0], A[1][j+1][1], A[0]), (sd*C[1][j+1][0], C[1][j+1][1], C[0]), (sd*C[1][j][0], C[1][j][1], C[0])], 'Glass' if glass else ('Trim' if side and (abs(u-bp) <= .02 or yy <= base+.06) else 'CarPaint'))
    cabin = g.build(True, 50)
    dg = bpy.context.evaluated_depsgraph_get(); bvh = BVHTree.FromObject(shell, dg); bc = BVHTree.FromObject(cabin, dg)
    d = Mesh('detail')
    def patch(axis, corners, mt, nx=10, ny=4, lift=.004, tree=None, start=None):
        """Grid patch projected onto the bodywork, so lights and panel gaps follow its curvature. corners: 4 points in the plane across the axis."""
        tr = tree or bvh; G = []
        for a in range(ny+1):
            row = []
            for b in range(nx+1):
                s, t = b/nx, a/ny; q = [(corners[0][k]*(1-s)+corners[1][k]*s)*(1-t)+(corners[3][k]*(1-s)+corners[2][k]*s)*t for k in (0, 1)]
                o, dr = {'+z': ((q[0], q[1], 4), (0, 0, -1)), '-z': ((q[0], q[1], -4), (0, 0, 1)), '+x': ((3, q[1], q[0]), (-1, 0, 0)), '-x': ((-3, q[1], q[0]), (1, 0, 0)), '+y': ((q[0], 4, q[1]), (0, -1, 0))}[axis]
                hit, no, _, _ = tr.ray_cast(B(o), B(dr)); row.append(None if hit is None else (hit+(no if no.dot(B(dr)) < 0 else -no)*lift))
            G.append(row)
        for a in range(ny):
            for b in range(nx):
                q = [G[a][b], G[a][b+1], G[a+1][b+1], G[a+1][b]]
                if None in q or max((q[i]-q[(i+1) % 4]).length for i in range(4)) > .35: continue
                u = [(-p[0], p[2], -p[1]) for p in q]; d.face(u, mt, [(b/nx, a/ny), ((b+1)/nx, a/ny), ((b+1)/nx, (a+1)/ny), (b/nx, (a+1)/ny)])
    X = W/2; hf = lambda u: top(u)
    for sd in (1, -1):
        s = '+x' if sd > 0 else '-x'
        if cid == 'poyraz_gt':
            patch('+z', [(sd*.50, .585), (sd*.83, .625), (sd*.80, .70), (sd*.52, .655)], 'Trim', 12, 5, .003); patch('+z', [(sd*.53, .615), (sd*.80, .655), (sd*.79, .685), (sd*.55, .645)], 'Headlight', 12, 3, .009)
            patch('-z', [(sd*.10, .74), (sd*.84, .71), (sd*.82, .80), (sd*.10, .775)], 'Trim', 14, 4, .004); patch('-z', [(sd*.12, .748), (sd*.82, .725), (sd*.80, .755), (sd*.12, .767)], 'Taillight', 14, 2, .010); patch('+z', [(sd*.54, .33), (sd*.74, .345), (sd*.72, .44), (sd*.57, .42)], 'Trim', 8, 4, .010)
        elif cid == 'lodos_rs':
            patch('+z', [(sd*.44, .63), (sd*.80, .65), (sd*.79, .745), (sd*.44, .735)], 'Trim', 12, 5, .003)
            for x in (.53, .69): patch('+z', [(sd*(x-.055), .648), (sd*(x+.055), .650), (sd*(x+.055), .728), (sd*(x-.055), .726)], 'Headlight', 6, 5, .010)
            patch('-z', [(sd*.40, .70), (sd*.82, .70), (sd*.80, .84), (sd*.40, .84)], 'Trim', 10, 5, .004)
            for x in (.50, .69): patch('-z', [(sd*(x-.07), .72), (sd*(x+.07), .72), (sd*(x+.07), .82), (sd*(x-.07), .82)], 'Taillight', 6, 4, .010)
            patch('+z', [(sd*.52, .34), (sd*.74, .34), (sd*.72, .47), (sd*.55, .47)], 'Trim', 8, 4, .010)
        elif c['wing'] == '':
            y = .74 if cid == 'sehir_sedan' else .78
            patch('+z', [(sd*.46, y-.07), (sd*.78, y-.05), (sd*.76, y+.07), (sd*.47, y+.05)], 'Trim', 12, 5, .003); patch('+z', [(sd*.49, y-.045), (sd*.75, y-.03), (sd*.74, y+.045), (sd*.50, y+.03)], 'Headlight', 10, 4, .010)
            patch('-z', [(sd*.60, .80), (sd*.80, .80), (sd*.80, 1.0 if cid == 'sehir_sedan' else 1.02), (sd*.60, .98 if cid == 'sehir_sedan' else 1.02)], 'Taillight', 8, 6, .008)
        else:
            patch('+z', [(sd*.56, .53), (sd*.90, .60), (sd*.86, .655), (sd*.60, .565)], 'Trim', 14, 5, .003); patch('+z', [(sd*.60, .553), (sd*.88, .612), (sd*.85, .634), (sd*.62, .566)], 'Headlight', 14, 3, .010)
            patch('-z', [(sd*.30, .73), (sd*.90, .70), (sd*.87, .755), (sd*.30, .765)], 'Trim', 14, 3, .004); patch('-z', [(sd*.32, .738), (sd*.88, .712), (sd*.86, .738), (sd*.32, .757)], 'Taillight', 14, 2, .012); patch('+z', [(sd*.42, .22), (sd*.74, .25), (sd*.68, .37), (sd*.46, .32)], 'Trim', 10, 4, .010)
            patch(s, [(zr+.52, .50), (zr+.98, .42), (zr+.86, .66), (zr+.50, .74)], 'Trim', 8, 6, .004)   # side intake
        # Door cut lines, handle, sill, indicator
        uB = Z(c0+.02 if cid != 'karayel_v12' else c0+.01); uA = Z(c1+.045); yb = bot(.5)+.13; ys = sh(.45)-.02
        for a in (((uB, yb), (uB+.012, yb), (uB+.012, ys), (uB, ys)), ((uA, yb), (uA+.012, yb), (uA+.012, ys), (uA, ys)), ((uB, yb), (uA, yb), (uA, yb+.012), (uB, yb+.012))): patch(s, a, 'Trim', 10, 8, .0025)
        patch(s, [(uB+.10, ys-.135), (uB+.29, ys-.135), (uB+.29, ys-.105), (uB+.10, ys-.105)], 'Trim', 6, 2, .012); patch(s, [(zr+.50, bot(.5)+.02), (zf-.50, bot(.5)+.02), (zf-.50, bot(.5)+.095), (zr+.50, bot(.5)+.095)], 'Trim', 16, 2, .018)
        patch(s, [(zf+.44, .60 if cid != 'karayel_v12' else .52), (zf+.56, .60 if cid != 'karayel_v12' else .52), (zf+.56, .625 if cid != 'karayel_v12' else .54), (zf+.44, .625 if cid != 'karayel_v12' else .54)], 'Indicator', 4, 1, .006)
        # Hood creases / vents
        patch('+y', [(sd*.33, zf-.32), (sd*.40, zf-.36), (sd*.33, zf+.18), (sd*.29, zf+.18)], 'Trim', 3, 6, .003)
        # Mirrors
        um = c1+.015; zm = Z(um); xm = wd(um)*X*.865; ym = sh(um)+.10
        d.tube((sd*(xm-.03), ym-.06, zm), (sd*(xm+.13), ym+.01, zm-.02), .018, .014, 'Trim', 8); d.box((sd*(xm+.20), ym+.045, zm-.02), (.21, .125, .10), 'CarPaint', (.86, .7)); d.face([(sd*(xm+.11), ym-.005, zm-.073), (sd*(xm+.29), ym-.005, zm-.073), (sd*(xm+.28), ym+.095, zm-.062), (sd*(xm+.12), ym+.095, zm-.062)], 'Mirror')
        # Exhausts
        for x in ((.52, .64) if cid in ('poyraz_gt', 'karayel_v12') else (.58,)):
            y = .33 if cid != 'karayel_v12' else .40; d.ring([(Z(.05), .042), (back-.012, .046), (back-.012, .038), (Z(.05), .034)], 'Chrome', 18, 'z', (sd*x, y, 0)); d.ring([(back+.02, .037), (back+.021, .001)], 'Trim', 18, 'z', (sd*x, y, 0))
    gy = {'poyraz_gt': (.25, .47, .46), 'lodos_rs': (.24, .58, .42), 'karayel_v12': (.15, .30, .34)}.get(cid, (.36, .56, .40)); patch('+z', [(-gy[2]*1.05, gy[0]), (gy[2]*1.05, gy[0]), (gy[2], gy[1]), (-gy[2], gy[1])], 'Trim', 14, 6, .004)
    for i in range(1, 4): y = gy[0]+(gy[1]-gy[0])*i/4; patch('+z', [(-gy[2], y-.006), (gy[2], y-.006), (gy[2], y+.006), (-gy[2], y+.006)], 'Metal', 14, 1, .014)
    patch('-z', [(-.80, bot(0)-.02 if False else .34), (.80, .34), (.74, .50), (-.74, .50)], 'Trim', 16, 4, .004); patch('-z', [(-.26, .52), (.26, .52), (.26, .63), (-.26, .63)], 'Plate', 6, 2, .014)
    # Splitter, diffuser and wings
    zF = front; plain = c['wing'] == ''
    if not plain: d.box((0, bot(.97)-.012, zF-.22), (W*.66, .022, .40), 'Carbon', (.96, .94)); 
    for i in range(0 if plain else 5): d.box(((i-2)*.24, .24, back+.17), (.016, .16, .36), 'Carbon', (1, .5))
    if c['wing'] == 'big':
        zW, yW = back+.17, top(.05)+.27
        for sd in (1, -1): d.box((sd*.46, yW-.15, zW+.03), (.022, .30, .16), 'Trim', (1, .55)); d.box((sd*.84, yW+.01, zW), (.018, .16, .30), 'Carbon')
        N = 10; pr = [(-.13, .035), (-.02, .0), (.11, -.008), (.13, .004), (.02, .026), (-.10, .055)]
        for j in range(len(pr)): p, q = pr[j], pr[(j+1) % len(pr)]; d.face([(-.84, yW+p[1], zW+p[0]), (.84, yW+p[1], zW+p[0]), (.84, yW+q[1], zW+q[0]), (-.84, yW+q[1], zW+q[0])], 'Carbon')
    elif not plain:
        w = .70 if c['wing'] == 'lip' else .80; y = top(.035)
        pr = [(.02, .0), (.20, .012), (.03, .045 if c['wing'] == 'lip' else .075), (-.035, .062 if c['wing'] == 'lip' else .105), (-.035, .045 if c['wing'] == 'lip' else .085)]
        for j in range(len(pr)): p, q = pr[j], pr[(j+1) % len(pr)]; d.face([(-w, y+p[1], Z(.02)+p[0]), (w, y+p[1], Z(.02)+p[0]), (w, y+q[1], Z(.02)+q[0]), (-w, y+q[1], Z(.02)+q[0])], 'Carbon' if c['wing'] != 'lip' else 'CarPaint')
    det = d.build(True, 30, weld=5e-5)
    uvbox(shell); uvbox(cabin)
    return shell, cabin, det

def uvbox(ob):
    uv = ob.data.uv_layers.active.data
    for p in ob.data.polygons:
        n = p.normal; a = max(range(3), key=lambda i: abs(n[i])); ax = [(1, 2), (0, 2), (0, 1)][a]
        for li in p.loop_indices: v = ob.data.vertices[ob.data.loops[li].vertex_index].co; uv[li].uv = (v[ax[0]], v[ax[1]])

def police_kit(H, z):
    m = Mesh('Lightbar'); m.box((0, H+.035, z), (1.05, .03, .26), 'Trim'); m.box((-.31, H+.095, z), (.40, .09, .22), 'PoliceRed', (.94, .8)); m.box((.31, H+.095, z), (.40, .09, .22), 'PoliceBlue', (.94, .8)); m.box((0, H+.09, z), (.2, .08, .2), 'PaintWhite', (.9, .8)); return m.build()

def make(cid):
    c = CARS[cid]; reset(); s, g, d = body(cid, c); full = join([s, g, d], 'Body_LOD0'); lod(full, 'Body_LOD1', .38); lod(full, 'Body_LOD2', .10)
    if cid == 'poyraz_gt': front = c['wb']*(1-c['fw'])+c['fo']; police_kit(c['H']-.005, front-c['L']+.42*c['L'])
    zf = c['wb']*(1-c['fw']); zr = -c['wb']*c['fw']
    wheel('Wheel_LOD0', c, 0); wheel('Wheel_LOD1', c, 1)
    m = Mesh('Caliper'); r = c['r']; m.box((c['w']*.10, r*.36, 0), (.075, .16, .11), 'Caliper', (1, .8)); m.build()
    export(cid, 'Cars')

if __name__ == '__main__':
    ids = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else list(CARS)
    for i in ids: make(i)
