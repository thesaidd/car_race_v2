# yüksek ayrıntılı ağlar: hi_<ad>.npz  (V,F üçgen, N, renk C, maske m, alanlar)
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *; from scipy.spatial import cKDTree
R=__import__('os').environ['MH_KOK']+'/'; tri=lambda F: np.vstack([F[:,[0,1,2]],F[:,[0,2,3]]]); sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
rng=np.random.default_rng(3)
def noise3(p,f,seed=0):
    r=np.random.default_rng(seed); s=0
    for i in range(9): k=r.normal(size=3); k/=np.linalg.norm(k); s=s+np.sin(p@k*f*(0.7+0.6*r.random())+r.random()*7)
    return s/3
from dikis import HEM,HB,seams,BY
# --- mont
Z=np.load(R+'mont_d.npz'); Y=Z['Y']; X=Z['X']; G=Z['G']; T=Z['T']; Lt=float(np.load(R+'mont_alan.npz')['Lt']); G2,M,_=cc(G,len(Y)); Y2=M@Y; X2=M@X; T2=M@T; d,I=seams(X2,T2,Lt,-0.01); N=vnorm(Y2,G2)
slv=I['slv']; y=X2[:,1]; ax=np.abs(X2[:,0]); arc=np.where(slv,np.arctan2(X2[:,2]-0.1,X2[:,1]-1.2)*0.10,np.arctan2(X2[:,0],X2[:,2]+0.02)*0.19)
puck=np.exp(-(d/0.013)**1.5)*(1-np.exp(-(d/0.0022)**2)); wv=np.sin(arc/0.0052*2*np.pi*0.5+noise3(X2,60,1)*2.2)+0.6*np.sin(arc/0.0052*2*np.pi*0.83+noise3(X2,45,2)*2.0); band=(slv&(T2>I['CUFF']-0.002))|((y<HEM+HB)&(ax<0.3)&~slv)
disp=0.00085*puck*wv*(~band)+0.0006*noise3(X2,120,5)*np.exp(-(d/0.03)**2)*(~band); 
# büzgülü manşet ve etek bandı
rib=0.0008*np.sin(arc/0.0062*2*np.pi)*band*sm(0,0.006,d); collar=(y>1.505)&(ax<0.16)&~slv; Y2=Y2+N*(disp+rib)[:,None]
sec=(band*1.0); zipm=((I['zip'] if 'zip' in I else np.where(I['front'],ax,1))<0.0125).astype(float)*(~slv)
np.savez(R+'hi_mont.npz',V=Y2,F=tri(G2),d=d,T=T2,slv=slv,y=y,ax=ax,sec=np.maximum(sec,zipm),front=I['front'],collar=collar,x=X2[:,0],z=X2[:,2],arc=arc)
# fermuar dişleri + cep fermuarları (ayrı küçük parçalar)
F=tri(G2); C=Y2; parts=[]; pf=[]; pm=[]; n0=0
def box(c,a,b,n,ha,hb,hn):
    global n0
    s=np.array([[i,j,k] for i in (-1,1) for j in (-1,1) for k in (-1,1)],float); v=c+s[:,:1]*a*ha+s[:,1:2]*b*hb+s[:,2:]*n*hn; f=np.array([[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]]); parts.append(v); pf.append(f+n0); n0+=8
fr=I['front']&(ax<0.03); Tr=cKDTree(Y2[fr]); Yf=Y2[fr]; Nf=vnorm(Y2,G2)[fr]
def at(p):
    dd,i=Tr.query(p,k=4); w=1/(dd+1e-4); w/=w.sum(); n=(Nf[i]*w[:,None]).sum(0); return (Yf[i]*w[:,None]).sum(0),n/np.linalg.norm(n)
ys=np.arange(HEM+0.006,1.585,0.0042); cl=[]
for v in ys:
    k=np.abs(Yf[:,1]-v)<0.006
    if k.sum()<2: continue
    q=Yf[k]; w=np.exp(-(q[:,0]/0.006)**2)+1e-9; c=np.array([0,v,(q[:,2]*w).sum()/w.sum()]); cl.append(c)
cl=np.array(cl); cl[:,2]=np.convolve(np.pad(cl[:,2],6,mode='edge'),np.ones(13)/13,'valid'); tg=np.gradient(cl,axis=0); tg/=np.linalg.norm(tg,axis=1,keepdims=True); e=np.array([1.,0,0])
for i,c in enumerate(cl):
    n=np.cross(e,tg[i]); n/=np.linalg.norm(n); n*=np.sign(n[2]); box(c+n*0.0014+e*(0.0011 if i%2 else -0.0011),e,tg[i],n,0.0026,0.00125,0.0012)
i=len(cl)-9; n=np.cross(e,tg[i]); n*=np.sign(n[2]); box(cl[i]+n*0.003,e,tg[i],n,0.0048,0.0065,0.0022); box(cl[i]-tg[i]*0.020+n*0.0052,e,tg[i],n,0.0032,0.0145,0.0011)
fr=I['front']&(ax<0.2)&(~slv); Tr=cKDTree(Y2[fr]); Yf=Y2[fr]; Nf=vnorm(Y2,G2)[fr]
for sg in (-1,1):
    a=np.array([sg*0.088,1.075,0.16]); b=np.array([sg*0.135,0.945,0.12]); L=[at(a+(b-a)*t) for t in np.linspace(0,1,34)]; c=np.array([l[0] for l in L]); c=np.array([np.convolve(np.pad(c[:,j],4,mode='edge'),np.ones(9)/9,'valid') for j in range(3)]).T; nn=np.array([l[1] for l in L]).mean(0); nn/=np.linalg.norm(nn); t=(c[-1]-c[0]); t/=np.linalg.norm(t); s=np.cross(nn,t)
    for q in c: box(q+nn*0.0015,s,t,nn,0.0052,0.0025,0.0018)
    box(c[0]+nn*0.0045+t*0.012,s,t,nn,0.003,0.012,0.0012)
np.savez(R+'hi_fer.npz',V=np.vstack(parts),F=np.vstack(pf)); print('mont',len(Y2),'fermuar',n0)
# --- kapüşon
Z=np.load(R+'kap.npz'); G2,M,_=cc(Z['F'],len(Z['Y'])); np.savez(R+'hi_kap.npz',V=M@Z['Y'],F=tri(G2),tag=M@Z['tag'])
# --- pantolon
Z=np.load(R+'pant_a.npz'); G2,M,_=cc(Z['G'],len(Z['Y'])); V=M@Z['Y']; N=vnorm(V,G2); V=V+N*(0.0007*noise3(V,70,8)*sm(.95,.8,V[:,1]))[:,None]; np.savez(R+'hi_pant.npz',V=V,F=tri(G2),X=M@Z['X'])
# --- eldiven
Z=np.load(R+'eldiven.npz'); V=Z['V']; g=Z['F']
for i in range(2): g,M,_=cc(g,len(V)); V=M@V
np.savez(R+'hi_eld.npz',V=V,F=tri(g)); print('pant/eldiven/kap ok')
