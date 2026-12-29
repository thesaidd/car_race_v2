import sys,time; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *; from aks import kapuson,sm; from scipy.spatial import cKDTree; import bpy
R=__import__('os').environ['MH_KOK']+'/'; J=np.load(R+'mont_d.npz'); Y=J['Y']; G=J['G']; N=vnorm(Y,G)
V,F,uv,nc,K=kapuson()
# yakanın dış yarıçapı (açıya göre)
c=np.array([0,0.0,0.004]); m=(Y[:,1]>1.515)&(np.abs(Y[:,0])<0.14); al=np.arctan2(Y[m,0],-(Y[m,2]-c[2])); rr=np.hypot(Y[m,0],Y[m,2]-c[2]); yy=Y[m,1]
a=np.radians(np.linspace(-138,138,nc))*0.86; j=np.arange(K); P=V.reshape(nc,K,3).copy(); r=np.hypot(P[...,0]/0.98,P[...,2]-c[2]); 
rc=np.array([ (rr[np.abs((al-x+np.pi)%(2*np.pi)-np.pi)<0.12]).max() for x in a]); print('yaka r',rc[::8].round(3))
r2=rc[:,None]+0.006+(r-r[:,:1])*np.where(np.abs(np.degrees(a))[:,None]>70,1.0,1.0); P=np.stack([np.sin(a)[:,None]*r2,P[...,1],c[2]-np.cos(a)[:,None]*r2],-1); V=P.reshape(-1,3)
body=(Y[:,1]<1.50); T=cKDTree(Y[body]); Yb=Y[body]; Nb=N[body]
for it in range(25):
    d,i=T.query(V,k=6); w=1/(d+1e-3); w/=w.sum(1,keepdims=True); q=(Yb[i]*w[...,None]).sum(1); n=(Nb[i]*w[...,None]).sum(1); n/=np.linalg.norm(n,axis=1,keepdims=True); h=((V-q)*n).sum(1); V=V+n*np.where(d[:,0]<0.07,np.maximum(0,0.005-h),0)[:,None]
X=V.copy(); G2=F; Ms=[]; tag=np.zeros((len(X),3)); jj=np.tile(j,nc); tag[:,0]=((jj==0)|(jj==K-1)); tag[:,1]=((jj==8)|(jj==9)); UV=uv.copy()
for i in range(2): G2,M,_=cc(G2,len(X)); X=M@X; tag=M@tag; Ms.append(M)
pin=np.clip(np.maximum(tag[:,0]*1.6,tag[:,1]*0.5),0,1); ends=np.unique(boundary(G2)); pin[ends]=1; pin[pin<0.05]=0
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.gravity=(0,-9.8,0)
kal=np.load(R+'mont_d.npz'); keepc=(Y[:,1]>1.18)&(Y[:,1]<1.62)&(np.abs(Y[:,0])<0.24); Gc=G[keepc[G].all(1)]; Yc,Gc,_=compact(Y,Gc); mb=bpy.data.meshes.new('b'); mb.from_pydata(Yc.tolist(),[],Gc.tolist()); dm=None; ob=bpy.data.objects.new('b',mb); sc.collection.objects.link(ob); md=ob.modifiers.new('d','DECIMATE'); md.ratio=0.12; ob.modifiers.new('k','COLLISION'); ob.collision.thickness_outer=0.003; ob.collision.cloth_friction=20
me=bpy.data.meshes.new('m'); me.from_pydata(X.tolist(),[],G2.tolist()); o=bpy.data.objects.new('m',me); sc.collection.objects.link(o); vg=o.vertex_groups.new(name='pin')
for i,w in enumerate(pin):
    if w>0.01: vg.add([i],float(w),'REPLACE')
m=o.modifiers.new('c','CLOTH'); s=m.settings; s.quality=6; s.mass=0.25; s.tension_stiffness=15; s.compression_stiffness=15; s.shear_stiffness=5; s.bending_stiffness=0.35; s.tension_damping=8; s.compression_damping=8; s.shear_damping=8; s.bending_damping=0.5; s.air_damping=3; s.vertex_group_mass='pin'; s.pin_stiffness=.6; s.shrink_min=-0.09; s.use_pressure=True; s.uniform_pressure_force=1.2; k=m.collision_settings; k.use_collision=True; k.distance_min=0.004; k.collision_quality=2; k.use_self_collision=False; m.point_cache.frame_start=1; m.point_cache.frame_end=18; t0=time.time()
for f in range(1,19): sc.frame_set(f)
ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); co=np.empty(len(X)*3,np.float32); ev.data.vertices.foreach_get('co',co); Z=co.reshape(-1,3).astype(float); print('kapüşon',len(X),'süre',round(time.time()-t0,1),'kayma',np.linalg.norm(Z-X,axis=1).max().round(3))
np.savez(R+'kap.npz',Y=Z,X=X,F=G2,tag=tag,nc=nc,K=K,V0=V,F0=F,uv=uv)
