# şişme montun kalıbı: gövdeden uzaklaştır, anatomiyi yumuşat, etek ve yakayı uzat, dikiş hatlarını hesapla
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *
R=__import__('os').environ['MH_KOK']+'/'; D=np.load(R+'erkek.npz'); P=D['P'].astype(float); F=D['F'].astype(int); names=list(D['bones']); hd=dict(zip(names,D['head'])); W=D['W']; N=vnorm(P,F)
Z=np.load(R+'mont0.npz'); V=Z['V']; G=Z['G']; u=Z['u']; Nb=N[u]; B=V.copy(); Ls=loops(G); neck=[l for l in Ls if len(l)==54][0]; hip=[l for l in Ls if len(l)==48][0]; wr=[l for l in Ls if len(l)==20]
sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
# kol ekseni
S=hd['upperarm01.L'].copy(); E=hd['lowerarm01.L'].copy(); H=hd['wrist.L'].copy(); 
def armpar(p):
    q=p.copy(); sg=np.sign(q[:,0]); q[:,0]=np.abs(q[:,0]); l1=np.linalg.norm(E-S); d1=(E-S)/l1; l2=np.linalg.norm(H-E); d2=(H-E)/l2; t1=(q-S)@d1; t2=(q-E)@d2; pl=(q-E)@(d1+d2); t=np.where(pl<0,t1,l1+t2); return t,sg
# iç yumuşatma yönü için pürüzsüz normal
A=lap(len(V),G); Ns=Nb.copy()
for _ in range(8): Ns=.5*Ns+.5*(A@Ns); Ns/=np.linalg.norm(Ns,axis=1,keepdims=True)
t,_=armpar(V); y=V[:,1]; ax=np.abs(V[:,0])
arm=sm(0.02,0.10,t)*(ax>0.17); clear=0.016+0.008*sm(1.35,1.05,y)*(1-arm)+0.006*arm
bset=np.zeros(len(V),bool); 
for l in Ls: bset[l]=1
X=B+Ns*clear[:,None]; free=~bset
def planar(l,X,n,c): X[l]-=np.outer((X[l]-c)@n,n)
for it in range(60):
    X2=A@X; X=np.where(bset[:,None],X,.45*X+.55*X2)
    for l in Ls: # sınır döngülerini kendi içinde yumuşat
        X[l]=.5*X[l]+.25*(X[np.roll(l,1)]+X[np.roll(l,-1)])
    h=((X-B)*Ns).sum(1); need=np.maximum(0,clear-h); X+=Ns*need[:,None]
    X[hip,1]=0.93
    for l in wr:
        s=np.sign(X[l,0].mean()); n=(H-E)/np.linalg.norm(H-E)*np.array([s,1,1]); planar(l,X,n,H*np.array([s,1,1])-n*0.004)
    c=X[neck].mean(0); n=np.array([0,0.93,0.36]); n/=np.linalg.norm(n); planar(neck,X,n,np.array([0,hd['neck01'][1]-0.028,hd['neck01'][2]]))
# etek: 4 halka aşağı, yaka: 4 halka yukarı
def extrude(X,G,l,fn,k):
    # döngü yönü: yüz yönü ile uyumlu olsun
    e={ (a,b) for f in G for a,b in zip(f,np.roll(f,-1)) if a in LS and b in LS}
    if (l[0],l[1]) in e: l=l[::-1]
    prev=l; 
    for i in range(1,k+1):
        nw=fn(X[l].copy(),i/k); st=len(X); X=np.vstack([X,nw]); cur=np.arange(st,st+len(l)); q=np.stack([prev,np.roll(prev,-1),np.roll(cur,-1),cur],1); G=np.vstack([G,q]); prev=cur
    return X,G,prev
LS=set(hip.tolist()); c0=X[hip].mean(0)
def hem(Q,t): Q=Q.copy(); r=Q-c0; r[:,1]=0; Q+=r*np.array([0.05,0,0.03])*t; Q[:,1]=0.93-0.085*t; return Q
X,G,hemr=extrude(X,G,hip,hem,4); LS=set(neck.tolist()); c1=X[neck].mean(0)
def col(Q,t):
    r=Q-c1; up=np.array([0,0.90,0.12]); fl=1+0.02*np.sin(t*np.pi)-0.10*t; out=c1+r*np.array([fl,1,fl])+up*0.078*t*1.05; return out
X,G,colr=extrude(X,G,neck,col,4)
# son yumuşatma (yalnız etek/yaka geçişi)
A=lap(len(X),G); bs=np.zeros(len(X),bool); bs[hemr]=bs[colr]=1
for l in wr: bs[l]=1
w=np.zeros(len(X)); w[len(V):]=1; w[hip]=1; w[neck]=1
for _ in range(6): X=np.where(bs[:,None],X,X+ (w*.5)[:,None]*((A@X)-X))
np.savez(R+'mont_kalip.npz',X=X,G=G,nv=len(V),u=u,hem=hemr,col=colr,wr=np.array(wr),neck=neck,hip=hip); print(len(X),len(G),X.min(0).round(2),X.max(0).round(2))
from mh import mesh,scene
f=np.vstack([G[:,[0,1,2]],G[:,[0,2,3]]]); bf=np.vstack([F[:,[0,1,2]],F[:,[0,2,3]]])
M=[mesh(X,f,None,vnorm(X,G),color=0xb3341f,side=1),mesh(P,bf,None,N,color=0xb0a59c)]
scene(R+'view/s.json',M,[dict(p=[1.4,1.5,3.0],t=[0,1.05,0],fov=26),dict(p=[-1.2,1.7,-3.0],t=[0,1.05,0],fov=26),dict(p=[3.2,1.2,0],t=[0,1.05,0],fov=26)],cols=3)
