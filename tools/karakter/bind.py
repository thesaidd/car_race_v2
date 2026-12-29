# giysi -> gövde bağlama (ağırlık + kadın bedenine aktarma)
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *; from scipy.spatial import cKDTree
def closest(P,F,Q,cand=24):
    """Q noktalarının üçgen ağda en yakın noktası: yüz, bary"""
    T=P[F]; C=T.mean(1); kd=cKDTree(C); _,I=kd.query(Q,k=min(cand,len(F))); best=np.full(len(Q),1e9); bf=np.zeros(len(Q),int); bb=np.zeros((len(Q),3))
    for j in range(I.shape[1]):
        f=I[:,j]; a,b,c=T[f,0],T[f,1],T[f,2]; ab=b-a; ac=c-a; ap=Q-a; d1=(ab*ap).sum(1); d2=(ac*ap).sum(1); bp=Q-b; d3=(ab*bp).sum(1); d4=(ac*bp).sum(1); cp=Q-c; d5=(ab*cp).sum(1); d6=(ac*cp).sum(1); va=d3*d6-d5*d4; vb=d5*d2-d1*d6; vc=d1*d4-d3*d2; den=np.where(np.abs(va+vb+vc)<1e-18,1e-18,va+vb+vc); v=vb/den; w=vc/den; u=1-v-w; B=np.stack([u,v,w],1)
        ins=(B>=0).all(1)
        def seg(p,q,i0,i1):
            t=np.clip(((Q-p)*(q-p)).sum(1)/np.maximum(((q-p)**2).sum(1),1e-18),0,1); X=np.zeros((len(Q),3)); X[:,i0]=1-t; X[:,i1]=t; return X
        cs=[seg(a,b,0,1),seg(b,c,1,2),seg(a,c,0,2)]; pt=lambda X:(T[f]*X[...,None]).sum(1); ds=np.stack([np.linalg.norm(Q-pt(X),axis=1) for X in cs],1); k=ds.argmin(1); X=np.stack(cs,1)[np.arange(len(Q)),k]; B=np.where(ins[:,None],B,X); d=np.linalg.norm(Q-pt(B),axis=1); m=d<best; best[m]=d[m]; bf[m]=f[m]; bb[m]=B[m]
    return bf,bb,best
def bindto(P,P2,F,W,Q,fsel,N,N2,off=1.0):
    f,b,d=closest(P,F[fsel],Q); g=F[fsel][f]; I=lambda A:(A[g]*b[...,None]).sum(1); w=I(W); c=I(P); c2=I(P2); n=I(N); n/=np.linalg.norm(n,axis=1,keepdims=True); n2=I(N2); n2/=np.linalg.norm(n2,axis=1,keepdims=True); r=Q-c; h=(r*n).sum(1,keepdims=True); t=r-h*n; return w,c2+n2*h*off+t,d
def smooth(A,X,it,l=.5,fix=None):
    for _ in range(it): Y=X+l*(A@X-X); X=Y if fix is None else np.where(fix[:,None],X,Y)
    return X
