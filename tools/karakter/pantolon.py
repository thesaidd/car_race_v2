# kar pantolonu kalıbı + simülasyon
import sys,time; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from dikis import *; import bpy
hd,D=body(); P=D['P'].astype(float); F=D['F'].astype(int); N=vnorm(P,F); W=D['W']; names=list(D['bones']); a=dict(q.split('=') for q in sys.argv[1:]); out=a.get('out','pant'); FR=int(a.get('fr',22)); LV=int(a.get('lv',2)); LEN=float(a.get('len',-0.05))
arm=np.array([any(k in n for k in ('arm','wrist','finger','meta','shoulder','clavicle')) for n in names]); isarm=W[:,arm].sum(1)>0.05
keep=(P[:,1]<1.02)&(P[:,1]>0.105)&~isarm; G=F[keep[F].all(1)]; V,G,u=compact(P,G); Ls=loops(G); print([(len(l),V[l].mean(0).round(2)) for l in Ls]); Ls.sort(key=lambda l:-V[l,1].mean()); waist=Ls[0]; ank=Ls[1:]
Nb=N[u]; A=lap(len(V),G); Ns=Nb.copy()
for _ in range(10): Ns=.5*Ns+.5*(A@Ns); Ns/=np.linalg.norm(Ns,axis=1,keepdims=True)
sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1)); y=V[:,1]
clear=0.010+0.012*sm(0.95,0.80,y)+0.012*sm(0.6,0.42,y)-0.024*sm(0.33,0.25,y); clear=np.maximum(clear,0.006); bs=np.zeros(len(V),bool); 
for l in Ls: bs[l]=1
X=V+Ns*clear[:,None]
for it in range(50):
    X=np.where(bs[:,None],X,.45*X+.55*(A@X))
    for l in Ls: X[l]=.5*X[l]+.25*(X[np.roll(l,1)]+X[np.roll(l,-1)])
    h=((X-V)*Ns).sum(1); X+=Ns*np.maximum(0,clear-h)[:,None]; X[waist,1]=1.01
    for l in ank: X[l,1]=0.115
np.savez(R+'pant_kalip.npz',X=X,G=G,u=u,waist=waist,ank=np.array(ank))
for i in range(LV): G,M,_=cc(G,len(X)); X=M@X
print('ağ',len(X)); y=X[:,1]; pin=np.maximum(sm(0.955,0.985,y),sm(0.27,0.235,y)); pin=np.maximum(pin,0.0)
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.gravity=(0,-6,0); mb=bpy.data.meshes.new('b'); lg=(P[:,1]<1.15)&~isarm; Fb=F[lg[F].all(1)]; Vb,Fb,_=compact(P,Fb); mb.from_pydata(Vb.tolist(),[],Fb.tolist()); ob=bpy.data.objects.new('b',mb); sc.collection.objects.link(ob); ob.modifiers.new('k','COLLISION'); ob.collision.thickness_outer=0.004; ob.collision.cloth_friction=4
me=bpy.data.meshes.new('m'); me.from_pydata(X.tolist(),[],G.tolist()); o=bpy.data.objects.new('m',me); sc.collection.objects.link(o); vg=o.vertex_groups.new(name='pin')
for i,w in enumerate(pin):
    if w>0.01: vg.add([i],float(w),'REPLACE')
# dinlenme şekli: diz altında ve kasıkta boydan fazlalık
vs=o.vertex_groups.new(name='shr'); sw=1-np.maximum(np.maximum(sm(0.56,0.36,y),0.55*sm(0.12,0.0,np.abs(y-0.80))),0.35*sm(0.16,0.0,np.abs(y-0.52)))
for i,w in enumerate(sw): vs.add([i],float(w),'REPLACE')
m=o.modifiers.new('c','CLOTH'); s=m.settings; s.quality=6; s.mass=0.25; s.tension_stiffness=15; s.compression_stiffness=15; s.shear_stiffness=5; s.bending_stiffness=0.6; s.tension_damping=8; s.compression_damping=8; s.shear_damping=8; s.bending_damping=0.5; s.air_damping=3; s.vertex_group_mass='pin'; s.pin_stiffness=1; s.shrink_min=float(a.get('sh',-0.09)); s.shrink_max=-0.015; s.vertex_group_shrink='shr'; s.use_pressure=True; s.uniform_pressure_force=float(a.get('pr',2.0)); c=m.collision_settings; c.use_collision=True; c.distance_min=0.004; c.collision_quality=2; c.use_self_collision=False; m.point_cache.frame_start=1; m.point_cache.frame_end=FR
t0=time.time()
for f in range(1,FR+1): sc.frame_set(f)
ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); co=np.empty(len(X)*3,np.float32); ev.data.vertices.foreach_get('co',co); Y=co.reshape(-1,3).astype(float); print(out,len(X),'süre',round(time.time()-t0,1),'kayma',np.linalg.norm(Y-X,axis=1).max().round(3)); np.savez(R+out+'.npz',Y=Y,X=X,G=G)
