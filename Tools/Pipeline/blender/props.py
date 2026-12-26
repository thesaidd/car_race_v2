"""Cockpit, garage and street props. Run: blender -b -P props.py"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ghlib import *

def empty(name, p):
    o = bpy.data.objects.new(name, None); o.empty_display_size = .03; o.location = B(p); bpy.context.collection.objects.link(o)

def cockpit():
    """Origin is the driver's eye (left-hand drive). The car's centre line is at x = +0.37."""
    reset(); m = Mesh('Cockpit'); cx = .37
    # Dashboard: extruded profile with a soft crown
    prof = [(1.12, -.235), (.95, -.205), (.80, -.205), (.70, -.235), (.665, -.29), (.675, -.36), (.70, -.44), (.78, -.56)]
    for k in range(len(prof)-1):
        for i in range(16):
            x0, x1 = -.47+i*1.68/16, -.47+(i+1)*1.68/16; q = lambda x, p: (x, p[1]-.05*((x-cx)/.84)**4, p[0]+.05*((x-cx)/.84)**2)
            m.face([q(x0, prof[k]), q(x1, prof[k]), q(x1, prof[k+1]), q(x0, prof[k+1])], 'Leather' if k == 3 else 'Dash', [(x0*2, k*.3), (x1*2, k*.3), (x1*2, k*.3+.3), (x0*2, k*.3+.3)])
    # Binnacle hood and gauges
    N = 18
    for i in range(N):
        a, b = math.pi*i/N, math.pi*(i+1)/N; P = lambda t, r, z: (-math.cos(t)*r*1.12, -.265+math.sin(t)*r*.62, z)
        m.face([P(a, .185, .585), P(b, .185, .585), P(b, .195, .80), P(a, .195, .80)], 'Alcantara'); m.face([P(a, .172, .60), P(b, .172, .60), P(b, .172, .80), P(a, .172, .80)], 'Dash'); m.face([P(a, .185, .585), P(b, .185, .585), P(b, .172, .60), P(a, .172, .60)], 'Alcantara')
    arc = [(-math.cos(math.pi*i/18)*.172*1.12, -.262+math.sin(math.pi*i/18)*.172*.62, .712) for i in range(19)]; m.face(arc[::-1]+[(-.192, -.33, .70), (.192, -.33, .70)], 'Dash')
    m.box((cx, -.93, .30), (1.75, .02, 1.7), 'Dash'); m.box((cx, -.70, .98), (1.75, .60, .02), 'Dash')
    for x, mt in ((-.082, 'GaugeSpeed'), (.082, 'GaugeRpm')):
        c = (x, -.222, .690); r = .066; tilt = .10; disc = [(math.cos(2*math.pi*i/36), math.sin(2*math.pi*i/36)) for i in range(36)]; m.face([(c[0]+r*sx, c[1]+r*sy, c[2]+r*sy*tilt) for sx, sy in disc], mt, [(.5+sx/2, .5+sy/2) for sx, sy in disc]); m.ring([(.684, r*1.06), (.678, r*1.02), (.690, r*.99)], 'Chrome', 40, 'z', (c[0], c[1], 0))
    # Centre screen, vents, console, shifter
    m.box((cx, -.262, .672), (.27, .15, .016), 'Trim'); m.face([(cx-.127, -.330, .663), (cx+.127, -.330, .663), (cx+.127, -.194, .663), (cx-.127, -.194, .663)], 'Screen')
    for x in (cx+.235, cx+.72, -.37):
        m.box((x, -.275, .668), (.13, .055, .02), 'Trim')
        for i in range(3): m.box((x, -.293+i*.018, .656), (.115, .005, .008), 'Chrome')
    m.box((cx+.03, -.52, .34), (.24, .20, .80), 'Dash', (.82, 1)); m.box((cx+.03, -.415, .40), (.18, .012, .52), 'Carbon'); m.tube((cx, -.41, .44), (cx, -.315, .435), .010, .008, 'Chrome', 10); m.box((cx, -.295, .435), (.038, .055, .042), 'Alcantara', (.8, .8))
    for i in range(5): m.box((cx-.05+i*.025+.03, -.404, .56), (.016, .012, .022), 'Chrome')
    m.box((cx+.445, -.33, .665), (.30, .006, .012), 'NeonCyan'); m.box((cx+.445, -.40, .69), (.34, .10, .03), 'Leather')
    # Doors, sills, pillars, roof lining
    for sd, x in ((-1, -.47), (1, cx*2+.47)):
        m.box((x, -.40, .25), (.05, .34, 1.30), 'Dash'); m.box((x-sd*.035, -.33, .22), (.05, .05, .70), 'Leather', (.8, 1)); m.box((x-sd*.03, -.43, .28), (.03, .10, .50), 'Alcantara'); m.tube((x-sd*.05, -.27, .42), (x-sd*.05, -.27, .54), .009, .009, 'Chrome', 8); m.box((x-sd*.02, -.225, .28), (.07, .02, 1.24), 'Dash', (.7, 1))
        a, b = Vector((x+sd*.03, -.25, 1.08)), Vector((x-sd*.10, .175, .30)); w = .035
        for p, q in (((-w, 0, 0), (w, 0, 0)), ((w, 0, 0), (w*.4, .0, .07)), ((-w, 0, 0), (-w*.4, 0, .07))): m.face([a+Vector(p), a+Vector(q), b+Vector(q), b+Vector(p)], 'Alcantara')
        m.box((x-sd*.10, .17, -.05), (.07, .05, .75), 'Alcantara'); m.box((x-sd*.02, -.02, -.42), (.07, .50, .13), 'Alcantara', (.6, .7))
    m.face([(-.40, .195, .32), (cx*2+.40, .195, .32), (cx*2+.40, .215, -.6), (-.40, .215, -.6)], 'Alcantara'); m.box((cx, .185, .315), (1.56, .035, .05), 'Alcantara')
    for x in (0, cx*2): m.face([(x-.15, .172, .30), (x+.15, .172, .30), (x+.15, .18, .17), (x-.15, .18, .17)], 'Dash')
    # Mirror housing: the reflective face is a separate object so Unity can put a camera texture on it
    m.tube((cx-.06, .18, .33), (cx-.06, .125, .36), .008, .008, 'Trim', 8); m.box((cx-.06, .10, .372), (.235, .075, .022), 'Trim', (.96, .8))
    # Seats
    for x in (0, cx*2): m.box((x, -.62, -.02), (.46, .14, .50), 'Alcantara', (.9, .95)); m.box((x, -.28, -.32), (.46, .66, .13), 'Alcantara', (.74, .7)); m.box((x, .07, -.35), (.25, .15, .09), 'Leather', (.85, .8)); [m.box((x+s*.205, -.28, -.26), (.06, .44, .14), 'Leather', (.8, .6)) for s in (-1, 1)]
    # Pedals, wipers, cowl
    for x in (-.02, .10): m.box((x, -.72, .74), (.06, .09, .015), 'Metal')
    m.box((cx, -.262, 1.13), (1.62, .03, .10), 'Trim')
    for x in (-.12, .52): m.tube((x, -.235, 1.13), (x+.46, -.20, 1.07), .006, .005, 'Trim', 6)
    m.build(True, 32)
    s = Mesh('SteeringWheel'); R = .172; ring = []
    for i in range(12): t = 2*math.pi*i/12; ring.append((math.sin(t)*.0145, R+math.cos(t)*.0165))
    s.ring(ring, 'Alcantara', 56, 'z', closed=True)
    s.box((0, 0, .004), (.115, .085, .035), 'Leather', (.85, .8)); s.box((0, 0, -.018), (.05, .022, .006), 'Chrome')
    for a, w in ((0, .034), (math.pi, .034), (-math.pi/2, .030)):
        x, y = math.cos(a), math.sin(a); n = (-y, x); r0, r1 = .045, R-.008
        A = [(x*r0+n[0]*w*.75, y*r0+n[1]*w*.75, -.006), (x*r0-n[0]*w*.75, y*r0-n[1]*w*.75, -.006), (x*r1-n[0]*w*.45, y*r1-n[1]*w*.45, -.004), (x*r1+n[0]*w*.45, y*r1+n[1]*w*.45, -.004)]; C = [(p[0], p[1], p[2]+.016) for p in A]; s.face(A, 'Carbon'); s.face(C, 'Carbon'); [s.face([A[i], A[(i+1) % 4], C[(i+1) % 4], C[i]], 'Carbon') for i in range(4)]
    for sd in (1, -1): s.box((sd*.075, .008, -.012), (.026, .030, .008), 'Trim'); s.box((sd*.10, .055, .028), (.055, .075, .006), 'Metal', (.7, 1))
    s.box((0, R, -.0165), (.020, .034, .004), 'Needle'); s.build(True, 40)
    for n in ('NeedleSpeed', 'NeedleRpm'):
        q = Mesh(n); q.face([(-.0022, -.012, 0), (.0022, -.012, 0), (.0008, .054, 0), (-.0008, .054, 0)], 'Needle'); q.ring([(-.004, .008), (-.006, .001)], 'Trim', 14, 'z'); q.ring([(0, .009), (-.004, .008)], 'Trim', 14, 'z'); q.build()
    q = Mesh('MirrorFace'); w, h = .109, .031; q.face([(-w, -h, 0), (w, -h, 0), (w, h, 0), (-w, h, 0)], 'Mirror', [(0, 0), (1, 0), (1, 1), (0, 1)]); q.build()
    for n, p in (('AnchorSteering', (0, -.365, .47)), ('AnchorSpeed', (-.082, -.222, .680)), ('AnchorRpm', (.082, -.222, .680)), ('AnchorMirror', (cx-.06, .10, .360)), ('AnchorScreen', (cx, -.262, .660)), ('AnchorWarn', (0, -.298, .682)), ('AnchorGear', (0, -.200, .683))): empty(n, p)
    export('cockpit', 'Cars')

def signface(m, cx, cy, w, h):
    """Planar mapping for every SignFace polygon. Signs face +z, so the reader's right is -x."""
    k = m.mats.index('SignFace')
    for i, f in enumerate(m.f):
        if m.m[i] == k: m.uv[i] = [(.5-(p[0]-cx)/(2*w), .5+(p[1]-cy)/(2*h)) for p in ((-m.v[j][0], m.v[j][2]) for j in f)]

def prop(name, lods, sub='Props', smooth=False):
    """lods: list of builders, most detailed first."""
    reset()
    for i, f in enumerate(lods): m = Mesh(f'{name}_LOD{i}'); f(m); m.build(smooth, 35)
    export(name, sub)

def all_props():
    def lamp(m, n=10):
        m.tube((0, 0, 0), (0, .5, 0), .13, .10, 'Metal', n); m.tube((0, .5, 0), (0, 7.6, 0), .085, .055, 'Metal', n, False); pts = [(0, 7.6, 0), (0, 8.05, .28), (0, 8.22, .85), (0, 8.25, 1.75)]
        for a, b in zip(pts, pts[1:]): m.tube(a, b, .05, .045, 'Metal', max(5, n-2), False)
        m.box((0, 8.23, 2.05), (.26, .10, .78), 'Metal', (.8, .85)); m.box((0, 8.17, 2.05), (.20, .02, .62), 'LampGlow')
    def lamp1(m): m.box((0, 3.8, 0), (.15, 7.6, .15), 'Metal'); m.box((0, 8.1, .9), (.09, .09, 1.8), 'Metal'); m.box((0, 8.2, 2.05), (.26, .12, .78), 'LampGlow')
    prop('StreetLamp', [lamp, lamp1], smooth=False)
    def tl(m, n=10):
        # Faces +z (towards approaching drivers); the arm reaches over the road along -x... the pole stands at the far kerb.
        m.tube((0, 0, 0), (0, 3.7, 0), .075, .065, 'Metal', n); m.box((0, 3.15, .16), (.36, 1.02, .22), 'Trim'); m.box((0, 3.15, .05), (.52, 1.18, .02), 'Trim')
        for y, mt in ((3.47, 'SignalRed'), (3.15, 'SignalAmber'), (2.83, 'SignalGreen')):
            m.ring([(.272, .001), (.285, .06), (.275, .115)], mt, 16 if n > 6 else 8, 'z', (0, y, 0)); 
            if n > 6: m.tube((0, y+.02, .27), (0, y+.02, .40), .135, .135, 'Trim', 14, False)
    prop('TrafficLight', [tl, lambda m: tl(m, 5)])
    def bar(m):
        P = [(-.30, 0), (.30, 0), (.30, .08), (.17, .32), (.09, .86), (-.09, .86), (-.17, .32), (-.30, .08)]
        for i in range(len(P)): a, b = P[i], P[(i+1) % len(P)]; m.face([(-1.5, a[1], a[0]), (1.5, a[1], a[0]), (1.5, b[1], b[0]), (-1.5, b[1], b[0])], 'Concrete', [(0, 0), (3, 0), (3, .4), (0, .4)])
        for s in (1, -1): m.face([(s*1.5, p[1], p[0]) for p in P], 'Concrete')
        for s in (1, -1):
            for k in range(5): x = -1.2+k*.6; q = lambda t: .165-.075*t; m.face([(x-.15, .38, s*(q(.1)+.012)), (x+.12, .38, s*(q(.1)+.012)), (x+.27, .72, s*(q(.74)+.012)), (x, .72, s*(q(.74)+.012))], 'PaintRed' if k % 2 else 'PaintWhite')
    prop('Barrier', [bar])
    prop('Bollard', [lambda m: (m.tube((0, 0, 0), (0, .85, 0), .075, .07, 'Metal', 14), m.tube((0, .66, 0), (0, .76, 0), .078, .078, 'PaintWhite', 14), m.tube((0, .85, 0), (0, .90, 0), .07, .03, 'Metal', 14))])
    def sign(shape):
        def f(m):
            m.tube((0, 0, 0), (0, 2.75, 0), .035, .035, 'Metal', 8)
            if shape == 'round': m.ring([(.040, .001), (.040, .33), (.028, .345), (.02, .001)], 'SignFace', 28, 'z', (0, 2.4, 0)); signface(m, 0, 2.4, .345, .345)
            else: w, h = {'curve': (.45, .34), 'tunnel': (.50, .50), 'park': (.33, .33)}[shape]; m.box((0, 2.38, .03), (2*w, 2*h, .02), 'Metal'); m.face([(-w, 2.38-h, .042), (w, 2.38-h, .042), (w, 2.38+h, .042), (-w, 2.38+h, .042)], 'SignFace'); signface(m, 0, 2.38, w, h)
        return f
    for n, sh in (('SignNoEntry', 'round'), ('SignCurve', 'curve'), ('SignParking', 'park'), ('SignTunnel', 'tunnel')): prop(n, [sign(sh)])
    def cont(ribs):
        def f(m):
            L, W, H = 6.06, 2.44, 2.59; m.box((0, H/2, 0), (L-.08, H-.12, W-.10), 'PaintBlue', uvscale=2)
            for x in (-1, 1):
                for z in (-1, 1): m.box((x*(L/2-.06), H/2, z*(W/2-.06)), (.12, H, .12), 'PaintBlue')
            for y in (.08, H-.06):
                for z in (-1, 1): m.box((0, y, z*(W/2-.05)), (L, .14, .10), 'PaintBlue')
                for x in (-1, 1): m.box((x*(L/2-.05), y, 0), (.10, .14, W), 'PaintBlue')
            if ribs:
                for i in range(26):
                    x = -L/2+.30+i*(L-.6)/25
                    for z in (-1, 1): m.box((x, H/2, z*(W/2-.035)), (.10, H-.26, .04), 'PaintBlue', (.6, 1))
                for z in (-.45, -.18, .18, .45): m.tube((L/2+.01, .15, z), (L/2+.01, H-.12, z), .018, .018, 'Metal', 6)
        return f
    prop('Container', [cont(True), cont(False)], smooth=False)
    prop('Pallet', [lambda m: ([m.box((0, .13, -.5+i*.2), (1.2, .022, .12), 'Wood') for i in range(6)], [m.box((x, .06, 0), (.1, .12, 1.0), 'Wood') for x in (-.55, 0, .55)])])
    prop('Drum', [lambda m: (m.ring([(0, .001), (0, .29), (.28, .29), (.29, .30), (.30, .29), (.58, .29), (.59, .30), (.60, .29), (.88, .29), (.88, .001)], 'PaintRed', 20, 'y'),)], smooth=True)
    prop('TunnelLamp', [lambda m: (m.box((0, 0, 0), (.34, .10, 1.5), 'Metal', (.7, .95)), m.box((0, -.055, 0), (.26, .02, 1.4), 'LampGlow'))])
    def tower(m):
        for s in (-1, 1):
            m.box((s*10.0, -2.4, 0), (1.9, 4.8, 2.6), 'Concrete'); m.box((s*10.4, 8.0, 0), (.95, 16.0, 1.3), 'Metal', (.7, .7))
            for z in (-.60, .60): m.box((s*(9.86), 7.4, z*.86), (.05, 13.6, .06), 'NeonPink')
        for y in (10.6, 15.0): m.box((0, y, 0), (20.6, .75, .85), 'Metal')
        for s in (-1, 1): m.tube((s*9.8, 10.8, 0), (0, 14.8, 0), .13, .13, 'Metal', 8)
        m.box((0, 10.18, 0), (19.0, .07, .10), 'NeonPink')
    prop('BridgeTower', [tower])
    prop('ParkingMarker', [lambda m: (m.tube((0, 0, 0), (0, 2.3, 0), .04, .04, 'Metal', 10), m.box((0, 2.35, 0), (.62, .62, .10), 'PaintBlue'), m.face([(-.27, 2.08, .055), (.27, 2.08, .055), (.27, 2.62, .055), (-.27, 2.62, .055)], 'SignFace'), signface(m, 0, 2.35, .27, .27), m.box((0, .05, 0), (.34, .1, .34), 'Concrete'))])
    prop('Bench', [lambda m: ([m.box((0, .45, -.14+i*.11), (1.7, .035, .09), 'Wood') for i in range(4)], [m.box((0, .62+i*.12, -.24), (1.7, .09, .03), 'Wood') for i in range(3)], [m.box((x, .33, -.02), (.05, .66, .45), 'Metal', (1, .8)) for x in (-.7, .7)])])
    def tree(m, n=2):
        import random; r = random.Random(3); m.box((0, .03, 0), (1.3, .06, 1.3), 'Metal'); m.tube((0, 0, 0), (0, 2.3, 0), .10, .065, 'Bark', 8); [m.tube((0, 2.0, 0), (.6*math.cos(a), 3.0, .6*math.sin(a)), .05, .02, 'Bark', 5) for a in (0.4, 2.4, 4.5)]
        for i in range(9 if n > 1 else 3):
            c = (r.uniform(-.7, .7), r.uniform(2.7, 4.0), r.uniform(-.7, .7)); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=n, radius=r.uniform(.6, .9)); 
            for v in bm.verts: v.co *= r.uniform(.78, 1.15)
            for f in bm.faces: m.face([(c[0]+v.co.x, c[1]+v.co.z*.8, c[2]+v.co.y) for v in f.verts], 'Leaves', [(0, 0), (1, 0), (.5, 1)])
            bm.free()
    prop('Tree', [tree, lambda m: tree(m, 1)])
    prop('Dumpster', [lambda m: (m.box((0, .62, 0), (1.6, .95, .95), 'PaintGreen', (1.1, 1.15)), m.box((0, 1.14, 0), (1.78, .07, 1.12), 'Trim'), [m.box((x, .08, z), (.09, .16, .09), 'Rubber') for x in (-.6, .6) for z in (-.35, .35)])])
    def crane(m):
        for x in (-34, 34):
            for z in (-9, 9): m.box((x, 9, z), (1.0, 18, 1.0), 'PaintYellow'); m.box((x, .5, z), (1.6, 1.0, 2.2), 'Metal')
            m.box((x, 5, 0), (.6, .7, 18), 'PaintYellow'); m.box((x, 18, 0), (1.2, 1.4, 20), 'PaintYellow')
        for z in (-3, 3): m.box((0, 19.2, z), (74, 1.5, .9), 'PaintYellow')
        m.box((8, 20.2, 0), (4, 1.8, 7.4), 'PaintYellow'); m.box((8, 17.2, 3.0), (2.0, 2.0, 1.8), 'Metal'); [m.tube((8+x, 19, z), (8+x, 12, z), .05, .05, 'Metal', 6) for x in (-1.5, 1.5) for z in (-1, 1)]; m.box((8, 11.9, 0), (6, .4, 2.4), 'PaintYellow'); [m.box((x, 20.2, z), (.4, .4, .4), 'SignalRed') for x in (-36, 36) for z in (-3, 3)]
    prop('Crane', [crane])
    prop('AcUnit', [lambda m: (m.box((0, .55, 0), (1.5, 1.0, 1.1), 'Metal'), m.ring([(1.06, .001), (1.08, .40), (1.06, .44)], 'Trim', 16, 'y'), m.box((0, .03, 0), (1.7, .06, 1.2), 'Concrete'))])
    prop('WaterTank', [lambda m: (m.ring([(.9, .001), (.9, 1.05), (3.0, 1.05), (3.5, .1), (3.5, .001)], 'Metal', 16, 'y'), [m.box((x, .45, z), (.12, .9, .12), 'Metal') for x in (-.7, .7) for z in (-.7, .7)])], smooth=True)
    prop('Antenna', [lambda m: (m.tube((0, 0, 0), (0, 9, 0), .11, .03, 'Metal', 6), [m.box((0, y, 0), (1.2, .06, .06), 'Metal') for y in (5, 6.2, 7.4)], m.box((0, 9.05, 0), (.22, .22, .22), 'SignalRed'))])
    # Garage
    def lift(m):
        for s in (-1, 1): m.box((s*1.55, 1.5, 0), (.28, 3.0, .42), 'PaintRed'); m.box((s*1.55, .03, 0), (.6, .06, .9), 'Metal'); [m.box((s*1.1, .16, z), (.9, .08, .14), 'Metal') for z in (-.55, .55)]
        m.box((0, 3.05, 0), (3.4, .14, .30), 'PaintRed')
    prop('GarageLift', [lift], 'Garage')
    def chest(m):
        m.box((0, .52, 0), (.95, .84, .48), 'PaintRed'); [m.box((0, .18+i*.135, .245), (.87, .115, .012), 'PaintRed') for i in range(6)]; [m.box((0, .21+i*.135, .26), (.70, .014, .02), 'Chrome') for i in range(6)]; m.box((0, .96, 0), (1.0, .035, .52), 'Rubber'); [m.tube((x, 0, z), (x, .10, z), .05, .05, 'Rubber', 10) for x in (-.4, .4) for z in (-.18, .18)]
    prop('ToolChest', [chest], 'Garage')
    def shelf(m):
        import random; r = random.Random(8); [m.box((x, 1.0, z), (.05, 2.0, .05), 'Metal') for x in (-1.0, 1.0) for z in (-.22, .22)]
        for y in (.15, .75, 1.35, 1.95): m.box((0, y, 0), (2.05, .03, .5), 'Metal')
        for y in (.17, .77, 1.37):
            x = -.85
            while x < .85: w = r.uniform(.16, .36); h = r.uniform(.16, .40); m.box((x+w/2, y+h/2, 0), (w, h, .32), r.choice(['PaintBlue', 'PaintYellow', 'Trim', 'PaintRed', 'Wood'])); x += w+.05
    prop('Shelf', [shelf], 'Garage')
    prop('TyreStack', [lambda m: [m.ring([(-.11+y, .20), (-.125+y, .23), (-.125+y, .31), (-.08+y, .34), (.08+y, .34), (.125+y, .31), (.125+y, .23), (.11+y, .20)], 'Rubber', 28, 'y', closed=True) for y in (.125, .377, .629, .881)]], 'Garage', True)
    def bench(m):
        m.box((0, .90, 0), (2.6, .06, .75), 'Wood'); [m.box((x, .44, z), (.08, .88, .08), 'Metal') for x in (-1.2, 1.2) for z in (-.3, .3)]; m.box((0, .25, 0), (2.4, .03, .6), 'Metal'); m.box((0, 1.55, -.36), (2.6, 1.0, .04), 'Trim')
        for i in range(9): m.box((-1.1+i*.27, 1.55, -.32), (.05, .30+.12*(i % 3), .02), 'Chrome')
        m.box((-.8, 1.02, .05), (.34, .18, .22), 'PaintBlue'); m.tube((.7, .93, 0), (.7, 1.12, 0), .06, .05, 'Metal', 10); m.box((.7, 1.14, .05), (.12, .08, .30), 'Metal')
    prop('Workbench', [bench], 'Garage')
    prop('GarageLight', [lambda m: (m.box((0, 0, 0), (.24, .07, 2.4), 'Metal', (.7, .97)), m.box((0, -.04, 0), (.17, .02, 2.3), 'LampGlow'))], 'Garage')

if __name__ == '__main__':
    w = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['cockpit', 'props']
    if 'cockpit' in w: cockpit()
    if 'props' in w: all_props()
