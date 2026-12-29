# ağ araçları (numpy + scipy)
import numpy as np, scipy.sparse as sp
def edges(F):
    E=np.concatenate([np.stack([F[:,i],F[:,(i+1)%F.shape[1]]],1) for i in range(F.shape[1])]); return np.sort(E,1)
def compact(V,F,*att):
    u,inv=np.unique(F,return_inverse=True); return (V[u],inv.reshape(F.shape),u)+tuple(a[u] for a in att)
def lap(n,F):
    E=np.unique(edges(F),axis=0); A=sp.coo_matrix((np.ones(len(E)),(E[:,0],E[:,1])),(n,n)); A=(A+A.T).tocsr(); d=np.asarray(A.sum(1)).ravel(); return sp.diags(1/np.maximum(d,1))@A
def boundary(F):
    E=edges(F); u,c=np.unique(E,axis=0,return_counts=True); return u[c==1]
def loops(F):
    # sınır döngüleri (sıralı)
    B=boundary(F); nb={}
    for a,b in B: nb.setdefault(a,[]).append(b); nb.setdefault(b,[]).append(a)
    seen=set(); L=[]
    for s in nb:
        if s in seen: continue
        l=[s]; seen.add(s); p=None; c=s
        while 1:
            n=[x for x in nb[c] if x!=p and (x not in seen or (x==s and len(l)>2))]
            if not n or n[0]==s: break
            p,c=c,n[0]; l.append(c); seen.add(c)
        L.append(np.array(l))
    return L
def cc(F,n):
    """Catmull-Clark: yeni yüzler + seyrek ağırlık matrisi (yeni köşe = M @ eski)"""
    m=len(F); Ea=edges(F); E,inv,cnt=np.unique(Ea,axis=0,return_inverse=True,return_counts=True); inv=inv.ravel(); ne=len(E); k=F.shape[1]
    Fp=sp.coo_matrix((np.full(m*k,1/k),(np.repeat(np.arange(m),k),F.ravel())),(m,n)).tocsr()
    fe=sp.coo_matrix((np.ones(m*k),(inv,np.tile(np.arange(m),k))),(ne,m)).tocsr() # kenar->yüz
    mid=sp.coo_matrix((np.full(ne*2,.5),(np.repeat(np.arange(ne),2),E.ravel())),(ne,n)).tocsr(); bd=cnt==1
    Ein=sp.diags(np.where(bd,0,.5))@mid+sp.diags(np.where(bd,0,.25))@(fe@Fp); Ep=Ein+sp.diags(bd.astype(float))@mid
    val=np.bincount(E.ravel(),minlength=n).astype(float); vf=sp.coo_matrix((np.ones(m*k),(F.ravel(),np.repeat(np.arange(m),k))),(n,m)).tocsr(); nf=np.bincount(F.ravel(),minlength=n).astype(float)
    ve=sp.coo_matrix((np.ones(ne*2),(E.ravel(),np.repeat(np.arange(ne),2))),(n,ne)).tocsr(); bv=np.zeros(n,bool); bv[E[bd].ravel()]=True
    I=sp.identity(n,format='csr'); w=np.where(bv,0,1/np.maximum(val,1)); In=sp.diags(w*1/np.maximum(nf,1))@(vf@Fp)+sp.diags(w*2/np.maximum(val,1))@(ve@mid)+sp.diags(np.where(bv,0,(val-3)/np.maximum(val,1)))@I
    be=sp.coo_matrix((np.ones(bd.sum()*2),(E[bd].ravel(),np.repeat(np.where(bd)[0],2))),(n,ne)).tocsr(); nbv=np.asarray(be.sum(1)).ravel(); Bn=sp.diags(np.where(bv,.5,0))@I+sp.diags(np.where(bv,.5/np.maximum(nbv,1),0))@(be@mid); Vp=In+Bn
    M=sp.vstack([Vp,Ep,Fp]).tocsr(); ei=inv.reshape(k,m).T; f0=n+ne+np.arange(m); Q=[]
    for i in range(k): Q.append(np.stack([F[:,i],n+ei[:,i],f0,n+ei[:,(i-1)%k]],1))
    return np.concatenate(Q),M,(E,ei)
def vnorm(V,F):
    N=np.zeros_like(V)
    if F.shape[1]==4: n=np.cross(V[F[:,2]]-V[F[:,0]],V[F[:,3]]-V[F[:,1]])
    else: n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
    for j in range(F.shape[1]): np.add.at(N,F[:,j],n)
    return N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12)
