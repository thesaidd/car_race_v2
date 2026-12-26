"""Night preview of the exported city geometry with the real textures. blender -b -P preview_city.py -- <city dir> <out.png> x y z tx ty tz"""
import bpy, sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from ghlib import B, ROOT, reset
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; d, out = a[0], a[1]; E = tuple(map(float, a[2:5])); Tg = tuple(map(float, a[5:8])); reset(); TX = os.path.join(ROOT, 'Assets/Art/Textures')
spec = {'Road': ('Surfaces/Road_Albedo', .5, .22), 'RoadWorn': ('Surfaces/Road_Albedo', .5, .3), 'Sidewalk': ('Surfaces/Sidewalk_Albedo', 1, .4), 'Yard': ('Surfaces/Concrete_Albedo', 1, .5), 'Concrete': ('Surfaces/Concrete_Albedo', 1, .6), 'QuayWall': ('Surfaces/Quay_Albedo', 1, .6), 'TunnelWall': ('Surfaces/TunnelTile_Albedo', 1, .3), 'DeckFloor': ('Surfaces/Concrete_Albedo', 1, .35), 'Facade0': ('Facades/Facade0', 1, .6), 'Facade1': ('Facades/Facade1', 1, .6), 'Facade2': ('Facades/Facade2', 1, .6), 'Facade3': ('Facades/Facade3', 1, .3), 'Shopfront': ('Facades/Shopfront', 1, .4), 'NeonAtlas': ('Signs/NeonAtlas', 1, .5), 'Billboard': ('Signs/BillboardAtlas', 1, .5), 'GarageSigns': ('Signs/GarageSigns', 1, .5), 'Graffiti': ('Signs/GraffitiAtlas', 1, .7), 'Skyline': ('Facades/Skyline', 1, .7)}
flat = {'Marking': (.6, .6, .58), 'Kerb': (.25, .25, .25), 'Roof': (.04, .04, .045), 'Trim': (.03, .03, .035), 'Metal': (.2, .2, .22), 'Water': (.004, .008, .014), 'Portal': (.3, .3, .3), 'ShopSide': (.12, .11, .1)}; glow = {'NeonPink': (1, .08, .4), 'NeonCyan': (.08, .7, 1), 'NeonAmber': (1, .5, .08), 'TunnelStrip': (1, .85, .6)}
def material(n):
    m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; L = t.links.new
    def tex(p, s):
        i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.join(TX, p+'.png')); mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (s, s, s); tc = t.nodes.new('ShaderNodeTexCoord'); L(tc.outputs['UV'], mp.inputs[0]); L(mp.outputs[0], i.inputs[0]); return i
    if n in spec:
        p, s, r = spec[n]; b.inputs['Roughness'].default_value = r; q = os.path.join(TX, p)
        al = p if os.path.exists(q+'.png') else p+'_Albedo'; b.inputs['Base Color'].default_value = (.005, .005, .006, 1)
        if os.path.exists(os.path.join(TX, al+'.png')): i = tex(al, s); L(i.outputs[0], b.inputs['Base Color']); 
        if n == 'Graffiti': L(i.outputs[1], b.inputs['Alpha'])
        e = p+'_Emissive'
        if os.path.exists(os.path.join(TX, e+'.png')) or n in ('Billboard', 'GarageSigns'): j = tex(e if n not in ('Billboard', 'GarageSigns') else p, s); L(j.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 5 if 'Neon' in n else 1.6
    elif n in glow: b.inputs['Emission Color'].default_value = (*glow[n], 1); b.inputs['Emission Strength'].default_value = 8
    else: b.inputs['Base Color'].default_value = (*flat.get(n, (1, 0, 1)), 1); b.inputs['Roughness'].default_value = .05 if n == 'Water' else .5
    # Back faces show as magenta: Unity would cull them
    g = t.nodes.new('ShaderNodeNewGeometry'); mix = t.nodes.new('ShaderNodeMixShader'); em = t.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (1, 0, 1, 1); em.inputs[1].default_value = 2; o = t.nodes['Material Output']; lp = t.nodes.new('ShaderNodeLightPath'); mu = t.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; L(g.outputs['Backfacing'], mu.inputs[0]); L(lp.outputs['Is Camera Ray'], mu.inputs[1]); L(mu.outputs[0], mix.inputs[0]); L(b.outputs[0], mix.inputs[1]); L(em.outputs[0], mix.inputs[2]); L(mix.outputs[0], o.inputs[0]); return m
V = []; UV = []; objs = {}; cur = None
for l in open(os.path.join(d, 'city.obj')):
    p = l.split()
    if p[0] == 'v': V.append(B(tuple(map(float, p[1:4]))))
    elif p[0] == 'vt': UV.append((float(p[1]), float(p[2])))
    elif p[0] == 'usemtl': cur = objs.setdefault(p[1], [])
    elif p[0] == 'f': cur.append([int(q.split('/')[0])-1 for q in p[1:]][::-1])
for n, F in objs.items():
    ids = sorted({i for f in F for i in f}); mp = {k: i for i, k in enumerate(ids)}; me = bpy.data.meshes.new(n); me.from_pydata([V[i] for i in ids], [], [[mp[i] for i in f] for f in F]); u = me.uv_layers.new(); 
    for lo in me.loops: u.data[lo.index].uv = UV[ids[lo.vertex_index]]
    me.materials.append(material(n)); bpy.context.collection.objects.link(bpy.data.objects.new(n, me))
eye = Vector(B(E)); lamps = []; lib = {}
for l in open(os.path.join(d, 'props.csv')):
    k, x, y, z, yaw, sc, v = l.split(','); p = (float(x), float(y), float(z)); q = B(p)
    if (q-eye).length > 150: continue
    if k not in lib:
        f = os.path.join(ROOT, 'Assets/Art/Source/Blender/Files~/Props', k+'.blend'); lib[k] = None
        if os.path.exists(f):
            with bpy.data.libraries.load(f) as (s, t): t.objects = [o for o in s.objects if o.endswith('_LOD0')]
            lib[k] = t.objects[0]
    if lib[k]: o = lib[k].copy(); bpy.context.collection.objects.link(o); o.location = q; o.rotation_euler = (0, 0, -math.radians(float(yaw))); o.scale = [float(sc)]*3
    if k in ('StreetLamp', 'TunnelLamp'): lamps.append((q, float(yaw), k))
for q, yaw, k in sorted(lamps, key=lambda t: (t[0]-eye).length)[:14]:
    l = bpy.data.lights.new('l', 'SPOT' if k == 'StreetLamp' else 'POINT'); l.energy = 2600 if k == 'StreetLamp' else 260; l.color = (1, .72, .42); l.shadow_soft_size = .25; o = bpy.data.objects.new('l', l); bpy.context.collection.objects.link(o); r = math.radians(yaw); o.location = q+(Vector(B((math.sin(r)*2, 8.1, math.cos(r)*2))) if k == 'StreetLamp' else Vector((0, 0, -.3)))
    if k == 'StreetLamp': l.spot_size = math.radians(140); l.spot_blend = .8
s = bpy.context.scene; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.010, .012, .022, 1); s.render.engine = 'CYCLES'; s.cycles.samples = 10; s.cycles.use_denoising = False; s.cycles.max_bounces = 2; s.cycles.sample_clamp_indirect = 2; s.render.resolution_x, s.render.resolution_y = 640, 360; s.view_settings.exposure = .6
c = bpy.data.cameras.new('c'); c.angle = math.radians(72); c.clip_end = 3000; o = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(o); o.location = eye; o.rotation_euler = (Vector(B(Tg))-eye).to_track_quat('-Z', 'Y').to_euler(); s.camera = o; s.render.filepath = out; bpy.ops.render.render(write_still=True)
