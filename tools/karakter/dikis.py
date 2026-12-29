# mont için dikiş fonksiyonları (kalıp ağı üstünde harmonik kol alanı)
import numpy as np, scipy.sparse as sp, scipy.sparse.linalg as sl
from gm import *
R=__import__('os').environ['MH_KOK']+'/'
HEM=0.845; HB=0.04; BY=0.083; SB=0.074
def body(who='erkek'):
    D=np.load(R+who+'.npz'); names=list(D['bones']); return dict(zip(names,D['head'])),D
def armt(p,hd):
    S=hd['upperarm01.L']; E=hd['lowerarm01.L']; H=hd['wrist.L']; l1=np.linalg.norm(E-S); d1=(E-S)/l1; l2=np.linalg.norm(H-E); d2=(H-E)/l2; q=p.copy(); q[:,0]=np.abs(q[:,0]); t1=(q-S)@d1; t2=(q-E)@d2; b=(q-E)@((d1+d2)/np.linalg.norm(d1+d2)); w=np.clip(b/0.12+.5,0,1); return (1-w)*t1+w*(l1+t2),l1+l2
def fields(X,G,wr,zero,hd):
    """köşe başına: kol boyunca konum t (metre), kol evi seviyesi s (>0 kol)"""
    n=len(X); E=np.unique(edges(G),axis=0); w=1/np.maximum(np.linalg.norm(X[E[:,0]]-X[E[:,1]],axis=1),1e-4); L=sp.coo_matrix((np.r_[w,w],(np.r_[E[:,0],E[:,1]],np.r_[E[:,1],E[:,0]])),(n,n)).tocsr(); L=sp.diags(np.asarray(L.sum(1)).ravel())-L
    ta,Lt=armt(X,hd); T=np.zeros(n)-1
    for l in wr:
        c=np.zeros(n); b=np.zeros(n,bool); b[l]=1; b[zero]=1; other=[k for k in wr if k[0]!=l[0]][0]; b[other]=1; c[l]=1; f=~b; h=c.copy(); h[f]=sl.spsolve(L[f][:,f].tocsc(),-(L[f][:,b]@c[b])); sg=np.sign(X[l,0].mean()); side=X[:,0]*sg>0.02
        # seviye -> kol ekseninde ortalama konum
        far=side&(ta>0.12)&(np.abs(X[:,0])>0.26); o=np.argsort(h[far]); hh=h[far][o]; tt=np.maximum.accumulate(np.convolve(np.pad(ta[far][o],20,mode='edge'),np.ones(41)/41,'valid')); lo=hh[0]; k=np.polyfit(h[far&(ta<0.20)],ta[far&(ta<0.20)],1); t=np.where(h>lo,np.interp(h,hh,tt),np.polyval(k,h)-np.polyval(k,lo)+tt[0]); T=np.where(side,np.maximum(T,t),T)
    return T,Lt
def seams(X,T,Lt,arm0,first=0.085,opt=None):
    y=X[:,1]; ax=np.abs(X[:,0]); s=T-arm0; slv=s>0; CUFF=Lt-0.05
    ky=(y-(HEM+HB))/BY; dy=np.abs(ky-np.round(ky))*BY; dy=np.where((ky<-0.5)|(y>1.47),1,dy)
    n=round((CUFF-(arm0+first))/SB); sb=(CUFF-(arm0+first))/n; kt=(T-arm0-first)/sb; dt=np.abs(kt-np.round(kt))*sb; dt=np.where((kt<-0.5)|(kt>n+0.5),1,dt)
    d=np.where(slv,dt,dy); d=np.minimum(d,np.abs(s)); fz=X[:,2]>0.05; front=fz&~slv; d=np.minimum(d,np.where(front,np.maximum(0,ax-0.012),1))
    return d,dict(s=s,T=T,y=y,CUFF=CUFF,ky=ky,kt=kt,slv=slv,front=front)
