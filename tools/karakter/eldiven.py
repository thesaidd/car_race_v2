# eldiven: el ağından şişirilmiş, yumuşatılmış; bileğe doğru koncu
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *
R=__import__('os').environ['MH_KOK']+'/'; sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
def yap(who,sel=None,sc=1.0):
    D=np.load(R+who+'.npz'); P=D['P'].astype(float); F=D['F'].astype(int); names=list(D['bones']); hd=dict(zip(names,D['head'])); W=D['W']; N=vnorm(P,F); H=hd['wrist.L']; E=hd['lowerarm01.L']; d=(H-E)/np.linalg.norm(H-E); q=P.copy(); q[:,0]=np.abs(q[:,0]); t=(q-H)@d
    if sel is None:
        hk=np.array([any(k in n for k in ('wrist','finger','meta')) for n in names]); w=W[:,hk].sum(1); keep=((w>0.3)|(t>-0.055))&(q[:,0]>0.3)&(t>-0.06); G=F[keep[F].all(1)]; sel=(np.unique(G),G)
    u,G=sel; V=P[u]; inv=np.full(len(P),-1); inv[u]=np.arange(len(u)); g=inv[G]; Nn=N[u]; A=lap(len(V),g); Ns=Nn.copy()
    for _ in range(4): Ns=.5*Ns+.5*(A@Ns); Ns/=np.linalg.norm(Ns,axis=1,keepdims=True)
    tt=t[u]; clear=(0.0042+0.002*sm(0.03,-0.03,tt))*sc; X=V+Ns*clear[:,None]; bs=np.zeros(len(V),bool); bs[np.unique(boundary(g))]=1
    for it in range(14):
        X=np.where(bs[:,None],X,.6*X+.4*(A@X)); h=((X-V)*Ns).sum(1); X+=Ns*np.maximum(0,clear-h)[:,None]
    return X,g,sel,tt,Ns
if __name__=='__main__':
    X,g,sel,tt,Ns=yap('erkek'); Xk,_,_,ttk,_=yap('kadin',sel,.9); np.savez(R+'eldiven.npz',V=X,Vk=Xk,F=g,u=sel[0],t=tt); print('eldiven',len(X),len(g))
