# kışlık bot: işaretli mesafe alanı -> yoğun ağ (yerel eksen: x dış yan, y yukarı, z ileri; bilek z=0)
import sys,time; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); import numpy as np
from scipy.spatial import cKDTree; from scipy.interpolate import CubicSpline; from skimage.measure import marching_cubes
R=__import__('os').environ['MH_KOK']+'/'; H=0.0013
pts=np.array([(0,-0.080),(0.030,-0.064),(0.0385,-0.025),(0.0405,0.02),(0.047,0.07),(0.0555,0.115),(0.0535,0.155),(0.040,0.193),(0.012,0.219),(-0.017,0.215),(-0.039,0.187),(-0.0465,0.150),(-0.0455,0.115),(-0.037,0.07),(-0.034,0.025),(-0.0355,-0.02),(-0.029,-0.063)])
t=np.arange(len(pts)+1); cs=CubicSpline(t,np.vstack([pts,pts[:1]]),bc_type='periodic'); OL=cs(np.linspace(0,len(pts),600,endpoint=False))
xs=np.arange(-0.092,0.096,H); ys=np.arange(-0.022,0.345,H); zs=np.arange(-0.105,0.245,H)
Xg,Zg=np.meshgrid(xs,zs,indexing='ij'); q=np.stack([Xg.ravel(),Zg.ravel()],1); d2,_=cKDTree(OL).query(q); from matplotlib.path import Path
ins=Path(OL).contains_points(q); d2=np.where(ins,-d2,d2).reshape(Xg.shape)
sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
smin=lambda a,b,k: (lambda h: a*(1-h)+b*h-k*h*(1-h))(np.clip(.5+.5*(a-b)/k,0,1))
X=xs[:,None,None]; Y=ys[None,:,None]; Z=zs[None,None,:]; D2=d2[:,None,:]
# taban: topuk ve ön bölüm, diş izleri
solTop=0.021+0.006*sm(0.03,-0.05,Z)+0.007*sm(0.14,0.21,Z); wall=D2-0.0035
bot=-0.016+0.010*sm(0.15,0.225,Z)
sole=np.maximum(wall,np.maximum(Y-solTop,bot-Y))
arch=np.maximum(np.maximum(np.abs(Z-0.035)-0.018,Y+0.004),-0.05); sole=np.maximum(sole,-(np.maximum(np.abs(Z-0.032)-0.016,Y+0.002)))
lug=np.maximum(np.abs(((Z+0.4)%0.019)-0.0095)-0.0024,np.maximum(Y+0.007,-(D2+0.013))); sole=np.maximum(sole,-lug)
groove=np.sqrt((D2-0.0035)**2+(Y-0.006)**2)-0.0014; sole=np.maximum(sole,-groove)
# saya: burun + tarak
zc=np.array([-0.11,-0.08,-0.04,0.0,0.03,0.07,0.11,0.15,0.18,0.205,0.222,0.25]); hc=np.array([0.13,0.15,0.155,0.15,0.138,0.112,0.09,0.076,0.066,0.052,0.030,0.01]); h=CubicSpline(zc,hc)(zs)[None,None,:]
wz=np.array([np.interp(z,OL[:,1],OL[:,0]) for z in zs]);
lo=np.empty(len(zs)); hi=np.empty(len(zs))
for i,z in enumerate(zs):
    m=np.abs(OL[:,1]-z)<0.004; lo[i],hi[i]=(OL[m,0].min(),OL[m,0].max()) if m.any() else (-0.001,0.001)
cx=((lo+hi)/2)[None,None,:]; w=np.maximum((hi-lo)/2,0.004)[None,None,:]
yy=np.maximum(Y,0)/np.maximum(h,0.012); xx=np.abs(X-cx)/w; p=2.5; rr=(xx**p+yy**p)**(1/p); vamp=np.maximum((rr-1)*np.minimum(w,h)*0.85,D2+0.0015); vamp=np.maximum(vamp,0.0-Y)
# konç
rx=0.049+0.013*sm(0.10,0.30,Y)-0.002*sm(0.16,0.12,Y); rz=0.056+0.012*sm(0.13,0.30,Y); zc0=-0.010-0.004*sm(0.1,0.3,Y); xc0=0.002
e=np.sqrt(((X-xc0)/rx)**2+((Z-zc0)/rz)**2); shaft=(e-1)*np.minimum(rx,rz); shaft=np.maximum(shaft,np.maximum(0.05-Y,Y-0.312))
up=smin(vamp,shaft,0.030)
# kauçuk alt kabuk: tabandan yukarı bant, burun ve topukta yüksek
rubTop=0.040+0.024*sm(0.13,0.185,Z)+0.016*sm(-0.02,-0.06,Z); rub=np.maximum(up-0.0032,Y-rubTop)
# deri parçaları: arka fort, ön kapak kenarı
front=(Z>zc0+0.01); ax=np.abs(X-xc0-0.25*(cx-xc0)*sm(0.05,0.12,Z)); lw=0.019+0.006*sm(0.05,0.30,Y); lace=front&(Y>0.075)&(Z<0.128); 
flap=np.where(lace,0.0026*sm(lw-0.001,lw+0.0016,ax),0.0026)
tong=np.where(lace,sm(lw,lw-0.004,ax)*(-0.0012+0.0010*np.cos(ax/lw*3.1)),0)
ct=0.115+0.02*sm(0.0,-0.05,Z); counter=0.0016*sm(0.0012,-0.0012,np.maximum(Y-ct,Z+0.012+0.35*(Y-0.05)))
pad=0.0042*np.sqrt(np.clip(1-((Y-0.283)/0.019)**2,0,1))+0.0036*np.sqrt(np.clip(1-((Y-0.246)/0.016)**2,0,1))*sm(0.01,-0.02,Z)
st=lambda d,al: 0.0010*np.exp(-(d/0.0011)**2)*(0.35+0.65*(np.sin(al*2*np.pi/0.0058)>-0.2)); al=Y+0.7*Z
stitch=np.where(lace,st(ax-lw-0.0055,al),0)+st(np.maximum(Y-ct,Z+0.012+0.35*(Y-0.05))+0.0035,Y-Z)+st(Y-rubTop-0.004,Z+X)*0.6
wr=0.0011*(np.sin(Y*330+3*np.sin(X*70)+1.6*np.sin(Z*55))*np.exp(-((Y-0.108)/0.028)**2)*sm(0.06,0.0,np.abs(Z-0.03)))+0.0008*np.sin(Z*420+2*np.sin(X*90))*np.exp(-((Z-0.125)/0.020)**2)*sm(0.045,0.06,Y)
upper=up-flap-tong-counter-pad*sm(0.0,1,1)+stitch-wr
body=np.minimum(np.minimum(sole,rub),upper).astype(np.float32)
# iç boşluk (üstten görünen)
inner=np.maximum(shaft+0.006,0.24-Y); body=np.maximum(body,-inner)
# bağcıklar
from scipy.interpolate import RegularGridInterpolator as RGI
F=RGI((xs,ys,zs),upper.astype(np.float32),bounds_error=False,fill_value=1.0)
def grad(p,e=0.002): return np.stack([F(p+np.eye(3)[i]*e)-F(p-np.eye(3)[i]*e) for i in range(3)],1)
def proj(p,o,n=14):
    p=p.copy()
    for _ in range(n): g=grad(p); g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-6); p-=((F(p)-o)[:,None]*g)*.8
    return p
prof=[]; # ön hat (y,z)
for a in np.linspace(0,1,200):
    prof.append(None)
line=proj(np.stack([np.zeros(240)+0.003,np.linspace(0.078,0.292,240),np.interp(np.linspace(0.078,0.292,240),[0.078,0.11,0.15,0.292],[0.14,0.075,0.052,0.060])],1),0.0)
L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))]; good=line[:,2]<0.126; L0=L[good][0]; N=8; ev=np.linspace(L0+0.004,L[-1]-0.010,N); pt=lambda s: np.stack([np.interp(s,L,line[:,i]) for i in range(3)],1)
ew=lambda y: 0.0255+0.006*sm(0.05,0.30,y); lacepts=[]; eye=[]
for k in range(N):
    for sg in (-1,1):
        a=pt(np.array([ev[k]]))[0]; a=a+[sg*ew(a[1]),0,-0.004]; eye.append(proj(a[None],0.0)[0])
        if k<N-1:
            u=np.linspace(0,1,60); s=ev[k]+(ev[k+1]-ev[k])*u; c=pt(s); c[:,0]+=sg*(1-2*u)*ew(c[:,1]); lacepts.append(proj(c,0.0021+0.0028*np.sin(u*np.pi)*(1 if sg>0 else .35)))
u=np.linspace(-1,1,60); c=pt(np.full(60,ev[0])); c[:,0]+=u*ew(c[:,1]); lacepts.append(proj(c,0.002))
# fiyonk
top=pt(np.array([ev[-1]]))[0]+[0,0.002,0.006]
for sg in (-1,1):
    u=np.linspace(0,1,70); lp=np.stack([sg*(0.036*np.sin(u*np.pi)**.8),-0.020*u*(1.0)+0.012*np.sin(u*2*np.pi),0.004*np.sin(u*np.pi)],1)+top; lacepts.append(proj(lp,0.0045)); u=np.linspace(0,1,60); lp=np.stack([sg*(0.006+0.022*u),-0.055*u**1.2,0*u],1)+top; lacepts.append(proj(lp,0.0032))
lacepts.append(top[None]+np.random.default_rng(1).normal(0,0.0016,(30,3)))
LP=np.vstack(lacepts); 
sub=np.ones(body.shape,bool); P=np.stack(np.meshgrid(xs,ys,zs,indexing='ij'),-1).reshape(-1,3); near=(np.abs(body)<0.02).ravel()&(P[:,2]>0.0)&(P[:,1]>0.06)&(np.abs(P[:,0])<0.055); dl=np.full(P.shape[0],1.0,np.float32); dl[near]=cKDTree(LP).query(P[near],distance_upper_bound=0.02)[0].clip(0,1)-0.0023; dl=dl.reshape(body.shape)
de=np.full(P.shape[0],1.0,np.float32); dd=cKDTree(np.array(eye)).query(P[near],distance_upper_bound=0.03)[0].clip(0,1); de[near]=np.maximum(np.abs(dd-0.0038)-0.0014,0)-0.0012; de=de.reshape(body.shape)
soles=np.maximum(D2-0.0035,np.maximum(Y-solTop,bot-Y)); simp=np.minimum(np.minimum(soles,rub),up-np.where(lace,0.0012,0.0026)-pad); simp=simp+0*body; Vs,Ts,_,_=marching_cubes(simp[::2,::2,::2].astype(np.float32),0.0,spacing=(2*H,2*H,2*H)); np.savez(R+'bot_sade.npz',V=Vs+[xs[0],ys[0],zs[0]],T=Ts[:,::-1])
full=np.minimum(np.minimum(body,dl),de); t0=time.time(); V,T,_,_=marching_cubes(full,0.0,spacing=(H,H,H)); V+=[xs[0],ys[0],zs[0]]; T=T[:,::-1] if True else T
def samp(A): return RGI((xs,ys,zs),np.broadcast_to(A,full.shape).astype(np.float32),bounds_error=False,fill_value=1.0)(V)
cand=np.stack([samp(sole),samp(rub),samp(upper),samp(dl),samp(de),samp(np.where(inner>-0.0,-inner,1.0)*1.0)],1); inn=samp(-inner)
mid=np.argmin(np.abs(cand[:,:5]),1); mid[(np.abs(inn)<0.0015)]=5
print('bot ağı',len(V),len(T),'renk',np.bincount(mid)); np.savez(R+'bot_hi.npz',V=V.astype(np.float32),T=T,mid=mid.astype(np.uint8),eye=np.array(eye))
