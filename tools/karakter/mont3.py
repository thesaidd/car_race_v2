import sys,time; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from dikis import *; import bpy
a=dict(q.split('=') for q in sys.argv[1:]); g=lambda k,d: type(d)(a.get(k,d)); LV=g('lv',2); FR=g('fr',14); PR=g('pr',18.); SH=g('sh',-0.055); BE=g('be',0.5); AT=g('at',0.022); AS=g('as',0.0165); out=g('out','sim')
Z=np.load(R+'mont_kalip.npz'); X=Z['X']; G=Z['G']; T=np.load(R+'mont_alan.npz')['T']; Lt=float(np.load(R+'mont_alan.npz')['Lt'])
for i in range(LV): G,M,_=cc(G,len(X)); X=M@X; T=M@T
d,I=seams(X,T,Lt,-0.01); N=vnorm(X,G); A=lap(len(X),G)
for _ in range(4): N=.5*N+.5*(A@N); N/=np.linalg.norm(N,axis=1,keepdims=True)
pin=np.exp(-(d/0.0045)**2); yk=X[:,1]; ax=np.abs(X[:,0]); bnd=np.unique(boundary(G)); pin[bnd]=1; col=(yk>1.505)&(ax<0.16)&~I['slv']; hemb=(yk<HEM+HB-0.003)&(ax<0.3); cuff=I['slv']&(T>I['CUFF'])
calm=np.zeros(len(X)); calm[col]=.8; calm[hemb]=.7; calm[cuff]=.7
for _ in range(6): calm=.5*calm+.5*(A@calm)
amp=np.where(I['slv'],AS,AT)
for _ in range(10): amp=.5*amp+.5*(A@amp)
h=amp*(1-np.exp(-(d/0.016)))*(1-.55*calm); h[bnd]=0.004; Y0=X+N*h[:,None]; pin=np.maximum(pin,.25*calm)
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.gravity=(0,0,0); me=bpy.data.meshes.new('m'); me.from_pydata(Y0.tolist(),[],G.tolist()); o=bpy.data.objects.new('m',me); sc.collection.objects.link(o); vg=o.vertex_groups.new(name='pin'); vs=o.vertex_groups.new(name='shr')
for i,w in enumerate(pin):
    if w>0.01: vg.add([i],float(w),'REPLACE')
for i,w in enumerate(calm):
    if w>0.01: vs.add([i],float(min(1,w*1.2)),'REPLACE')
m=o.modifiers.new('c','CLOTH'); s=m.settings; s.quality=5; s.mass=0.2; s.tension_stiffness=20; s.compression_stiffness=20; s.shear_stiffness=8; s.bending_stiffness=BE; s.tension_damping=10; s.compression_damping=10; s.shear_damping=10; s.bending_damping=0.5; s.air_damping=4; s.vertex_group_mass='pin'; s.pin_stiffness=1.0; s.shrink_min=SH; s.shrink_max=0.0; s.vertex_group_shrink='shr'; s.use_pressure=True; s.uniform_pressure_force=PR; m.collision_settings.use_collision=False; m.collision_settings.use_self_collision=False; m.point_cache.frame_start=1; m.point_cache.frame_end=FR
t0=time.time()
for f in range(1,FR+1): sc.frame_set(f)
ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); co=np.empty(len(X)*3,np.float32); ev.data.vertices.foreach_get('co',co); Y=co.reshape(-1,3).astype(float); print(out,len(X),'süre',round(time.time()-t0,1),'şişme ort',round(float(((Y-X)*N).sum(1).mean()),4))
np.savez(R+f'mont_{out}.npz',Y=Y,X=X,G=G,pin=pin,d=d,N=N,T=T)
