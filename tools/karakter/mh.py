# MakeHuman (CC0) verisini okuyup insan kurar
import json,base64,numpy as np,os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import pack
class MH:
    def __init__(s,A):
        s.A=A; s.meta,s.a,_=pack.load(A+'/base.pack'); s.P0=s.a['positions'].reshape(-1,3).astype(np.float64); s.F=s.a['faceVerts'].reshape(-1,4).astype(np.int64); s.FU=s.a['faceUVs'].reshape(-1,4).astype(np.int64); s.UV=s.a['uvs'].reshape(-1,2).astype(np.float64); s.reg=s.a['regions']
        s.bones=s.meta['bones']; s.bi={b['name']:i for i,b in enumerate(s.bones)}; n=len(s.P0); s.W=np.zeros((n,len(s.bones)),np.float32); off=s.a['wOff']
        for v in range(n): s.W[v,s.a['wBone'][off[v]:off[v+1]]]=s.a['wVal'][off[v]:off[v+1]]
        s.tm,s.ta,_=pack.load(A+'/targets.pack'); s.T=s.tm['targets']
    def target(s,k):
        o,n,q=s.T[k]; a=s.ta; f=lambda c: (((a[c+'lo'][o:o+n].astype(np.int32)|(a[c+'hi'][o:o+n].astype(np.int32)<<8))).astype(np.int64).cumsum().astype(np.uint16).view(np.int16).astype(np.float64)*q)
        idx=a['idx'][o:o+n].astype(np.int64); 
        if s.T_delta: idx=np.cumsum(idx)
        return idx,np.stack([f('x'),f('y'),f('z')],1)
    T_delta=True
    def build(s,mods):
        P=s.P0.copy()
        for k,w in mods.items():
            if abs(w)<1e-6: continue
            i,d=s.target(k); P[i]+=d*w
        return P
    def joints(s,P):
        J=s.meta['joints']; return {k:P[v].mean(0) for k,v in J.items()}
    def proxy(s,f,P):
        m,a,_=pack.load(s.A+'/'+f); r=a['refs'].reshape(-1,3).astype(np.int64); w=a['weights'].reshape(-1,3).astype(np.float64); o=a['offsets'].reshape(-1,3).astype(np.float64); sc=np.array([abs(P[q[0],i]-P[q[1],i])/q[2] for i,q in enumerate(m['scale'])]) if m.get('scale') else np.ones(3)
        V=(P[r]*w[:,:,None]).sum(1)+o*sc
        fs=a['faceSizes']; fv=a['faceVerts'].astype(np.int64); fu=a['faceUVs'].astype(np.int64); uv=a['uvs'].reshape(-1,2); F=[];U=[];p=0
        for n in fs.tolist(): F.append(fv[p:p+n]); U.append(fu[p:p+n]); p+=n
        return m,V,F,U,uv,(r,w),a.get('deleteVerts')
def tris(V,F,U,uv):
    # (köşe,uv) çiftlerini tekilleştirip üçgenler
    key={};pos=[];tex=[];idx=[]
    for f,u in zip(F,U):
        q=[]
        for a,b in zip(f,u):
            k=(int(a),int(b)); i=key.get(k)
            if i is None: i=key[k]=len(pos); pos.append(V[a]); tex.append(uv[b])
            q.append(i)
        for j in range(1,len(q)-1): idx+= [q[0],q[j],q[j+1]]
    src=np.array([k[0] for k in key]); return np.array(pos),np.array(tex),np.array(idx,np.uint32),src
def normals(V,F):
    N=np.zeros_like(V)
    for f in F if not isinstance(F,np.ndarray) else []:
        for j in range(1,len(f)-1):
            n=np.cross(V[f[j]]-V[f[0]],V[f[j+1]]-V[f[0]]); 
            for v in (f[0],f[j],f[j+1]): N[v]+=n
    if isinstance(F,np.ndarray):
        if F.shape[1]==4: n=np.cross(V[F[:,2]]-V[F[:,0]],V[F[:,3]]-V[F[:,1]])
        else: n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
        for j in range(F.shape[1]): np.add.at(N,F[:,j],n)
    return N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12)
b64=lambda x: base64.b64encode(x.tobytes()).decode()
def mesh(pos,idx,uv=None,nrm=None,**k):
    d=dict(pos=b64(np.asarray(pos,np.float32)),idx=b64(np.asarray(idx,np.uint32)),**k)
    if uv is not None: d['uv']=b64(np.asarray(uv,np.float32))
    if nrm is not None: d['nrm']=b64(np.asarray(nrm,np.float32))
    return d
def scene(path,meshes,cams,**k): # ara adımları gözle denetlemek için; yalnız MH_BAK=1 iken yazar
    if os.environ.get('MH_BAK'): os.makedirs(os.path.dirname(path),exist_ok=True); json.dump(dict(meshes=meshes,cams=cams,**k),open(path,'w'))
def macro(H,gender=1.0,age=0.2,muscle=0.55,weight=0.5,height=0.5,prop=0.6,race='caucasian',cup=0.4,firm=0.6):
    # age: 0 genç(25) .. 1 yaşlı(90)
    G={'male':gender,'female':1-gender}; Ag={'young':1-age,'old':age}
    tri=lambda v: {'min':max(0,1-2*v),'average':1-abs(2*v-1),'max':max(0,2*v-1)}
    Mu={k+'muscle':w for k,w in tri(muscle).items()}; We={k+'weight':w for k,w in tri(weight).items()}
    He={'minheight':max(0,1-2*height),'maxheight':max(0,2*height-1)}; Pr={'uncommonproportions':max(0,1-2*prop),'idealproportions':max(0,2*prop-1)}
    r=race if isinstance(race,dict) else {race:1.0}; M={}
    def add(k,w):
        if w>1e-6 and k in H.T: M[k]=M.get(k,0)+w
        elif w>1e-6: MISS.add(k)
    for g,gw in G.items():
        for a,aw in Ag.items():
            for q,rw in r.items(): add(f'macrodetails/{q}-{g}-{a}',gw*aw*rw)
            for m,mw in Mu.items():
                for w,ww in We.items():
                    b=gw*aw*mw*ww; add(f'macrodetails/universal-{g}-{a}-{m}-{w}',b)
                    for h,hw in He.items(): add(f'macrodetails/height/{g}-{a}-{m}-{w}-{h}',b*hw)
                    for p,pw in Pr.items(): add(f'macrodetails/proportions/{g}-{a}-{m}-{w}-{p}',b*pw)
                    if g=='female':
                        for c,cw in tri(cup).items():
                            for f,fw in tri(firm).items(): add(f'breast/{g}-{a}-{m}-{w}-{c}cup-{f}firmness',b*cw*fw)
    return M
MISS=set()
def body_tris(H,P,mask=None):
    F=H.F; FU=H.FU
    if mask is not None: s=mask[F].all(1); F=F[s]; FU=FU[s]
    N=normals(P[:13380],H.F); pos,uv,idx,src=tris(P,F,FU,H.UV); return pos,uv,idx,src,N
