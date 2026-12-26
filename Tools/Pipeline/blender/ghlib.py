"""Shared helpers. All modelling uses Unity axes (x right, y up, z forward, metres) and is converted on creation."""
import bpy, bmesh, math, os
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
SRC = os.path.join(ROOT, 'Assets/Art/Source/Blender/Files~'); OUT = os.path.join(ROOT, 'Assets/Art/Models')

def B(p): return Vector((-p[0], -p[2], p[1]))   # Unity -> Blender; the FBX export and Unity's import undo it

PALETTE = {  # preview values only: Unity assigns its own HDRP materials by name
    'CarPaint': ((.02, .08, .35), .25, .6), 'Glass': ((.01, .012, .015), .04, 0), 'Trim': ((.012, .012, .013), .5, 0), 'Rubber': ((.012, .012, .012), .85, 0), 'Rim': ((.35, .36, .38), .25, 1),
    'BrakeDisc': ((.3, .3, .3), .35, 1), 'Caliper': ((.6, .03, .02), .4, 0), 'Headlight': ((1, .95, .85), .1, 0), 'Taillight': ((.8, .01, .01), .15, 0), 'Chrome': ((.8, .8, .8), .1, 1), 'Plate': ((.8, .8, .8), .5, 0), 'Indicator': ((.9, .3, .0), .2, 0),
    'Dash': ((.02, .02, .022), .6, 0), 'Leather': ((.05, .02, .015), .55, 0), 'Alcantara': ((.03, .03, .033), .9, 0), 'Screen': ((.05, .3, .5), .2, 0), 'Carbon': ((.02, .02, .022), .3, 0), 'GaugeSpeed': ((.8, .8, .8), .5, 0), 'GaugeRpm': ((.8, .5, .3), .5, 0), 'Needle': ((1, .1, .02), .4, 0), 'Mirror': ((.6, .6, .65), .03, 1),
    'Metal': ((.25, .26, .28), .45, 1), 'Concrete': ((.4, .4, .4), .8, 0), 'PaintYellow': ((.8, .5, .02), .5, 0), 'PaintRed': ((.6, .03, .02), .5, 0), 'PaintBlue': ((.02, .12, .4), .5, 0), 'PaintGreen': ((.03, .3, .12), .5, 0), 'PaintWhite': ((.75, .75, .72), .5, 0), 'Wood': ((.3, .18, .08), .8, 0),
    'LampGlow': ((1, .8, .5), .4, 0), 'SignalRed': ((.5, .01, .01), .3, 0), 'SignalAmber': ((.5, .25, .01), .3, 0), 'SignalGreen': ((.01, .4, .15), .3, 0), 'SignFace': ((.8, .8, .8), .5, 0), 'Leaves': ((.03, .09, .03), .9, 0), 'Bark': ((.09, .06, .04), .9, 0), 'NeonPink': ((1, .1, .5), .4, 0), 'NeonCyan': ((.1, .8, 1), .4, 0), 'Tarp': ((.05, .12, .2), .8, 0), 'PoliceBlue': ((.02, .1, .9), .2, 0), 'PoliceRed': ((.9, .02, .02), .2, 0), 'Livery': ((.02, .06, .25), .4, 0),
}
def mat(name):
    m = bpy.data.materials.get(name)
    if m: return m
    c, r, me = PALETTE[name]; m = bpy.data.materials.new(name); m.use_nodes = True; m.diffuse_color = (*c, 1)
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = me
    if name == 'CarPaint': b.inputs['Coat Weight'].default_value = 1; b.inputs['Coat Roughness'].default_value = .03
    if name in ('Headlight', 'Taillight', 'LampGlow', 'NeonPink', 'NeonCyan', 'Screen', 'Needle', 'PoliceBlue', 'PoliceRed'): b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = 3
    return m

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.unit_settings.system = 'METRIC'; bpy.context.scene.unit_settings.scale_length = 1.0

class Mesh:
    """Polygon soup builder with one material per face."""
    def __init__(s, name): s.name = name; s.v = []; s.f = []; s.m = []; s.uv = []; s.mats = []
    def mi(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def face(s, pts, m, uv=None):
        i = len(s.v); s.v += [B(p) for p in pts]; s.f.append(list(range(i, i + len(pts)))); s.m.append(s.mi(m)); s.uv.append(uv or ([(0, 0), (1, 0), (1, 1), (0, 1)][:len(pts)] + [(0, 0)] * max(0, len(pts) - 4)))
    def box(s, c, size, m, top=None, rot=0.0, uvscale=1.0):
        """Box from its centre. top=(sx,sz) tapers the upper face."""
        x, y, z = (q / 2 for q in size); tx, tz = top or (1, 1); cr, sr = math.cos(rot), math.sin(rot)
        P = [(-x, -y, -z), (x, -y, -z), (x, -y, z), (-x, -y, z), (-x * tx, y, -z * tz), (x * tx, y, -z * tz), (x * tx, y, z * tz), (-x * tx, y, z * tz)]
        P = [(c[0] + p[0] * cr + p[2] * sr, c[1] + p[1], c[2] - p[0] * sr + p[2] * cr) for p in P]
        for q, a, b in (((0, 1, 5, 4), x, y), ((1, 2, 6, 5), z, y), ((2, 3, 7, 6), x, y), ((3, 0, 4, 7), z, y), ((4, 5, 6, 7), x, z), ((3, 2, 1, 0), x, z)):
            s.face([P[i] for i in q], m, [(0, 0), (2 * a / uvscale, 0), (2 * a / uvscale, 2 * b / uvscale), (0, 2 * b / uvscale)])
    def tube(s, a, b, r0, r1, m, n=12, caps=True):
        a, b = Vector(a), Vector(b); d = (b - a).normalized(); x = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((1, 0, 0))).normalized(); y = d.cross(x)
        A = [a + (x * math.cos(t) + y * math.sin(t)) * r0 for t in (2 * math.pi * i / n for i in range(n))]; C = [b + (x * math.cos(t) + y * math.sin(t)) * r1 for t in (2 * math.pi * i / n for i in range(n))]
        for i in range(n): j = (i + 1) % n; s.face([A[i], A[j], C[j], C[i]], m, [(i / n, 0), ((i + 1) / n, 0), ((i + 1) / n, 1), (i / n, 1)])
        if caps: s.face(A[::-1], m, [(0, 0)] * n); s.face(C, m, [(0, 0)] * n)
    def ring(s, prof, m, n=32, axis='x', c=(0, 0, 0), closed=False):
        """Revolves (axial, radius) points."""
        L = len(prof)
        def P(k, i):
            a, r = prof[k]; t = 2 * math.pi * i / n
            q = {'x': (a, r * math.cos(t), r * math.sin(t)), 'y': (r * math.cos(t), a, r * math.sin(t)), 'z': (r * math.cos(t), r * math.sin(t), a)}[axis]; return tuple(q[j] + c[j] for j in range(3))
        for k in range(L if closed else L - 1):
            for i in range(n): s.face([P(k, i), P((k + 1) % L, i), P((k + 1) % L, i + 1), P(k, i + 1)], m, [(i / n, k / L), (i / n, (k + 1) / L), ((i + 1) / n, (k + 1) / L), ((i + 1) / n, k / L)])
    def build(s, smooth=False, angle=40, parent=None, weld=1e-4):
        me = bpy.data.meshes.new(s.name); me.from_pydata(s.v, [], s.f); uv = me.uv_layers.new(name='UVMap')
        for p, u in zip(me.polygons, s.uv):
            for k, li in enumerate(p.loop_indices): uv.data[li].uv = u[k] if k < len(u) else (0, 0)
        for m in s.mats: me.materials.append(mat(m))
        for p, mi in zip(me.polygons, s.m): p.material_index = mi
        ob = bpy.data.objects.new(s.name, me); bpy.context.collection.objects.link(ob)
        bm = bmesh.new(); bm.from_mesh(me)
        if weld: bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        if smooth: shade(ob, angle)
        if parent: ob.parent = parent
        return ob

def shade(ob, angle=40):
    for p in ob.data.polygons: p.use_smooth = True
    ob.data.use_auto_smooth = True; ob.data.auto_smooth_angle = math.radians(angle)

def apply(ob):
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    for m in list(ob.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)

def join(obs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); obs[0].name = name; obs[0].data.name = name; return obs[0]

def dup(ob, name): o = ob.copy(); o.data = ob.data.copy(); o.name = name; o.data.name = name; bpy.context.collection.objects.link(o); return o

def lod(ob, name, ratio):
    o = dup(ob, name); m = o.modifiers.new('dec', 'DECIMATE'); m.ratio = ratio; apply(o); return o

def tris(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)

def export(name, sub=''):
    os.makedirs(os.path.join(SRC, sub), exist_ok=True); os.makedirs(os.path.join(OUT, sub), exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SRC, sub, name + '.blend'), compress=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, sub, name + '.fbx'), axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    print('EXPORT', name, {o.name: tris(o) for o in bpy.data.objects if o.type == 'MESH'})
