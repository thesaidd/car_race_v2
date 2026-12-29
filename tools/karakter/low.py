import sys,time; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *; import bpy
R=__import__('os').environ['MH_KOK']+'/'
def dec(V,F,target,name,pre=0):
    bpy.ops.wm.read_factory_settings(use_empty=True); me=bpy.data.meshes.new('m'); me.from_pydata(V.tolist(),[],F.tolist()); me.update(); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o)
    n=len(F)*(2 if F.shape[1]==4 else 1)
    if pre: s=o.modifiers.new('s','LAPLACIANSMOOTH'); s.iterations=pre; s.lambda_factor=.25; s.lambda_border=0
    d=o.modifiers.new('d','DECIMATE'); d.ratio=target/n; d.use_collapse_triangulate=True
    ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); m=ev.data; co=np.empty(len(m.vertices)*3,np.float32); m.vertices.foreach_get('co',co); m.calc_loop_triangles(); t=np.empty(len(m.loop_triangles)*3,np.int32); m.loop_triangles.foreach_get('vertices',t); V2=co.reshape(-1,3).astype(float); T=t.reshape(-1,3); V2,T,_=compact(V2,T); print(name,len(V2),len(T)); np.savez(R+'lo_'+name+'.npz',V=V2,F=T)
k=sys.argv[1]
if k=='mont': Z=np.load(R+'mont_d.npz'); dec(Z['Y'],Z['G'],9400,'mont')
if k=='bot': Z=np.load(R+'bot_sade.npz'); dec(Z['V'].astype(float),Z['T'],1700,'bot')
if k=='dig':
    Z=np.load(R+'kap.npz'); dec(Z['Y'],Z['F'],2200,'kap'); Z=np.load(R+'pant_a.npz'); dec(Z['Y'],Z['G'],4600,'pant'); Z=np.load(R+'eldiven.npz'); dec(Z['V'],Z['F'],4400,'eld')
