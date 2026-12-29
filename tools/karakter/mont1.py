import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *
R=__import__('os').environ['MH_KOK']+'/'; D=np.load(R+'erkek.npz'); P=D['P'].astype(float); F=D['F'].astype(int); names=list(D['bones']); hd=dict(zip(names,D['head'])); tl=dict(zip(names,D['tail'])); W=D['W']
N=vnorm(P,F)
# yüz seçimi: gövde + kollar
wr=hd['wrist.L']; ad=wr-hd['lowerarm01.L']; ad/=np.linalg.norm(ad); q=P.copy(); q[:,0]=np.abs(q[:,0]); t=(q-wr)@ad
hand=(t>-0.012)&(q[:,0]>0.3); nk=hd['neck01']; fr=P[:,2]-nk[2]; neck=(P[:,1]>nk[1]-0.035+0.0*fr)&(q[:,0]<0.12); legs=(P[:,1]<0.925)&(q[:,0]<0.3)
keep=~(hand|neck|legs); G=F[keep[F].all(1)]; V,G,u=compact(P,G); Nb=N[u]; print('mont yüz',len(G),'köşe',len(V)); L=loops(G); print([ (len(l),V[l].mean(0).round(2)) for l in L])
np.savez(R+'mont0.npz',V=V,G=G,u=u)
