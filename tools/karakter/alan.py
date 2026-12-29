import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from dikis import *
hd,_=body(); Z=np.load(R+'mont_kalip.npz'); X=Z['X']; G=Z['G']; T,Lt=fields(X,G,list(Z['wr']),np.r_[Z['hem'],Z['col']],hd)
for a in np.arange(-0.06,0.2,0.02):
    e=np.unique(edges(G),axis=0); m=(X[:,0]>0); c=(T[e[:,0]]-a)*(T[e[:,1]]-a)<0; q=e[c&m[e[:,0]]]; w=(a-T[q[:,0]])/(T[q[:,1]]-T[q[:,0]]); p=X[q[:,0]]*(1-w)[:,None]+X[q[:,1]]*w[:,None]; 
    if len(p): print(round(a,2),len(p),'x',p[:,0].min().round(3),p[:,0].max().round(3),'y',p[:,1].min().round(3),p[:,1].max().round(3), 'en alt nokta',p[p[:,1].argmin()].round(3),'en üst',p[p[:,1].argmax()].round(3))
np.savez(R+'mont_alan.npz',T=T,Lt=Lt)
