import bpy, math
from mathutils import Vector
import sys
s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=32; s.cycles.use_denoising=False; s.render.resolution_x,s.render.resolution_y=960,540
P=lambda x,y,z:(-x,-z,y)
A={o.name:o.location.copy() for o in bpy.data.objects if o.type=='EMPTY'}
for n,a in (('SteeringWheel','AnchorSteering'),('NeedleSpeed','AnchorSpeed'),('NeedleRpm','AnchorRpm'),('MirrorFace','AnchorMirror')): bpy.data.objects[n].location=A[a]
bpy.data.objects['SteeringWheel'].rotation_euler=(math.radians(-22),0,0)
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.25,.3,.42,1)
l=bpy.data.lights.new('l','POINT'); l.energy=6; o=bpy.data.objects.new('l',l); bpy.context.collection.objects.link(o); o.location=P(.3,.1,.1)
c=bpy.data.cameras.new('c'); c.angle=math.radians(92); c.clip_start=.02; o=bpy.data.objects.new('c',c); bpy.context.collection.objects.link(o); o.location=P(0,0,-.05); o.rotation_euler=(Vector(P(.12,-.12,1))-Vector(P(0,0,-.05))).to_track_quat('-Z','Y').to_euler(); s.camera=o
s.render.filepath=sys.argv[-1]; bpy.ops.render.render(write_still=True)
