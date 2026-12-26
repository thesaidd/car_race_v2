"""Cycles CPU previews of the generated cars. blender -b file.blend -P preview.py -- out.png view"""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; out, view = a[0], a[1]
wheels = {'poyraz_gt': (2.64, 1.62, .34, .54, .255), 'lodos_rs': (2.56, 1.58, .33, .53, .245), 'karayel_v12': (2.72, 1.70, .355, .44, .31), 'sehir_sedan': (2.62, 1.54, .315, .56, .205), 'kargo_van': (2.95, 1.62, .335, .52, .215)}
for k, (wb, tr, r, fw, w) in wheels.items():
    if k in bpy.data.filepath:
        for z in (wb*(1-fw), -wb*fw):
            for sd in (1, -1):
                o = bpy.data.objects['Wheel_LOD0'].copy(); bpy.context.collection.objects.link(o); o.location = (-sd*tr/2, -z, r); o.rotation_euler = (0, 0, 0 if sd > 0 else math.pi)
for o in list(bpy.data.objects):
    if o.name in ('Body_LOD1', 'Body_LOD2', 'Wheel_LOD0', 'Wheel_LOD1', 'Caliper', 'Lightbar') : o.hide_render = True
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 10; s.cycles.use_denoising = False; s.render.resolution_x, s.render.resolution_y = 560, 315; s.render.threads_mode = 'AUTO'
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .06, .09, 1)
bpy.ops.mesh.primitive_plane_add(size=60); p = bpy.context.object; m = bpy.data.materials.new('floor'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.03, .03, .03, 1); b.inputs['Roughness'].default_value = .25; p.data.materials.append(m)
for loc, e, size in (((-4, -5, 5), 700, 4), ((5, 2, 4), 500, 3), ((0, 7, 3), 350, 5), ((3, -7, 1.5), 200, 2)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = size; o = bpy.data.objects.new('l', l); bpy.context.collection.objects.link(o); o.location = loc; o.rotation_euler = (Vector((0, 0, .5))-Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
cam = bpy.data.cameras.new('c'); cam.lens = 50; co = bpy.data.objects.new('c', cam); bpy.context.collection.objects.link(co); s.camera = co
co.location = {'front': (-4.6, -5.6, 1.7), 'rear': (4.6, 5.6, 2.0), 'side': (-8.2, 0, 1.0)}[view]; co.rotation_euler = (Vector((0, 0, .55))-co.location).to_track_quat('-Z', 'Y').to_euler()
s.render.filepath = out; bpy.ops.render.render(write_still=True)
