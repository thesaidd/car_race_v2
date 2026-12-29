# bere, boyunluk, kapüşon kalıbı
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *; from scipy.spatial import cKDTree; from scipy.interpolate import CubicSpline, PchipInterpolator
R=__import__('os').environ['MH_KOK']+'/'
sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
def grid(nu,nv,wrap=True):
    # nu: çevre, nv: boy halkası; köşe = v*nu+u
    F=[]
    for v in range(nv-1):
        for u in range(nu if wrap else nu-1): a=v*nu+u; b=v*nu+(u+1)%nu; F.append((a,b,b+nu,a+nu))
    return np.array(F)
def bere(P,hd,nu=72):
    top=P[:,1].max(); ey=hd['eye.L'][1]; hz=hd['head'][2]; s=(top-ey)/0.113; hv=P[(P[:,1]>ey-0.07*s)&(np.abs(P[:,0])<0.12)]
    ys=np.linspace(ey-0.04*s,top-0.002,24); A=[];B0=[];B1=[]
    for y in ys:
        m=np.abs(hv[:,1]-y)<0.006*s; q=hv[m]; ear=(np.abs(q[:,0])>0.066*s)&(q[:,2]<hz+0.03*s)&(q[:,2]>hz-0.045*s)&(y<ey+0.035*s); qq=q[~ear] if (~ear).sum()>6 else q
        A.append(np.abs(qq[:,0]).max() if len(qq) else .01); B0.append(qq[:,2].min() if len(qq) else hz-.01); B1.append(qq[:,2].max() if len(qq) else hz+.01)
    A,B0,B1=map(np.array,(A,B0,B1)); A=np.maximum.accumulate(A[::-1])[::-1]; k=np.ones(5)/5; sm5=lambda a: np.convolve(np.pad(a,2,mode='edge'),k,'valid'); A,B0,B1=sm5(A),sm5(B0),sm5(B1); face=ys<ey+0.03*s; B1=np.where(face,np.interp(ey+0.03*s,ys,B1),B1)
    th=np.linspace(0,2*np.pi,nu,endpoint=False) # 0: arka, pi: ön
    rimF=ey+0.034*s; rimB=ey-0.036*s; rimY=(rimF+rimB)/2-(rimF-rimB)/2*np.cos(th)-0.006*s*np.sin(th)**2
    def surf(th,y,off):
        a=np.interp(y,ys,A); b0=np.interp(y,ys,B0); b1=np.interp(y,ys,B1); c=(b0+b1)/2; b=(b1-b0)/2; n=2.25; cs,sn=np.cos(th),np.sin(th); r=(np.abs(sn/(a+off))**n+np.abs(cs/(b+off))**n)**(-1/n); return np.stack([r*sn,y,c-r*cs],-1)
    # profil: iç kenar -> kıvrım dışı -> kıvrım üstü -> gövde -> tepe
    BH=0.058*s; rows=[]; vv=[]
    prof=[(0.012,0.0035),(0.002,0.0045),(-0.0015,0.008),(0.001,0.0125),(0.010,0.0145),(0.022,0.015),(0.034,0.0148),(0.046,0.0143),(0.054,0.0128),(0.0585,0.0095),(0.0575,0.0062),(0.062,0.0066),(0.070,0.0082)]
    for (h,o) in prof: rows.append(surf(th,rimY+h*s,o*s))
    base=rows[-1]; cy=base[:,1]; apex=np.array([0,top+0.024*s,hz-0.022*s]); K=11
    for i in range(1,K+1):
        t=i/K; y=cy+(top+0.012*s-cy)*np.sin(t*np.pi/2)**1.0; ring=surf(th,np.minimum(cy+(top-0.004*s-cy)*t,top-0.004*s),(0.0082+0.003*np.sin(t*np.pi))*s); sc=np.cos(t*np.pi/2)**0.72; c=np.array([0,0,(hz-0.004*s)*(1-t)+apex[2]*t]); p=ring.copy(); w=t**1.5; r=base-c*[1,0,1]; q=c+r*sc; q[:,1]=y+ (apex[1]-(top+0.012*s))*t**6; p=ring*(1-w)+q*w; wob=0.0022*s*np.sin(th*7+t*9)*np.sin(t*np.pi)+0.0016*s*np.sin(th*3-t*6)*np.sin(t*np.pi); d=p-c; d[:,1]*=.5; d/=np.maximum(np.linalg.norm(d,axis=1,keepdims=True),1e-6); p=p+d*wob[:,None]
        if i==K: p=np.tile(apex,(nu,1))+np.stack([np.sin(th),0*th,-np.cos(th)],1)*0.004*s
        rows.append(p)
    V=np.vstack(rows); F=grid(nu,len(rows)); L=np.r_[0,np.cumsum([np.linalg.norm(rows[i+1]-rows[i],axis=1).mean() for i in range(len(rows)-1)])]; uv=np.stack([np.tile(np.arange(nu)/nu,len(rows)),np.repeat(L,nu)],1); part=np.repeat([1 if i<=10 else 0 for i in range(len(rows))],nu)
    return V,F,uv,part,apex+[0,0.022*s,-0.004*s],s,rimY,(ys,A,B0,B1)
def boyun(P,hd,nu=40):
    y0=hd['neck01'][1]-0.045; jaw=hd['jaw'][1]; y1=hd['head'][1]-0.052; nk=P[(P[:,1]>y0-0.01)&(P[:,1]<y1+0.02)&(np.abs(P[:,0])<0.085)]; rows=[]; th=np.linspace(0,2*np.pi,nu,endpoint=False); N=10
    for i in range(N+1):
        t=i/N; y=y0+(y1-y0)*t; yb=y+0.012*np.cos(th)*(1-t)+0.018*np.cos(th)*t; q=nk[np.abs(nk[:,1]-y)<0.012]; q=q if len(q)>8 else nk; a=np.percentile(np.abs(q[:,0]),96); b0,b1=q[:,2].min(),np.percentile(q[:,2],97); c=(b0+b1)/2; b=(b1-b0)/2; o=0.009+0.006*np.abs(np.sin(t*np.pi*2.6+0.5*np.sin(th*2)))-0.004*(t>0.98); rows.append(np.stack([(a+o)*np.sin(th),yb,c-(b+o)*np.cos(th)],1))
    V=np.vstack(rows); return V,grid(nu,N+1),np.stack([np.tile(np.arange(nu)/nu,N+1),np.repeat(np.arange(N+1)/N,nu)],1)
def kapuson(nc=49):
    # açı (derece, 0 arka), kesitler (r,y)
    k0=[(0.088,1.530),(0.112,1.485),(0.138,1.42),(0.153,1.36),(0.166,1.315),(0.190,1.292),(0.220,1.300),(0.240,1.335),(0.243,1.378),(0.232,1.402),(0.214,1.402),(0.200,1.385),(0.186,1.385),(0.168,1.42),(0.142,1.475),(0.108,1.535)]
    k1=[(0.094,1.535),(0.112,1.505),(0.135,1.480),(0.152,1.462),(0.166,1.450),(0.184,1.443),(0.202,1.450),(0.212,1.468),(0.210,1.492),(0.200,1.508),(0.186,1.510),(0.174,1.500),(0.162,1.498),(0.146,1.512),(0.126,1.535),(0.104,1.552)]
    k2=[(0.094,1.522),(0.106,1.512),(0.119,1.503),(0.130,1.497),(0.140,1.494),(0.151,1.494),(0.160,1.500),(0.165,1.511),(0.163,1.524),(0.155,1.533),(0.145,1.534),(0.136,1.528),(0.128,1.526),(0.120,1.531),(0.110,1.541),(0.100,1.546)]
    k3=[(0.094,1.492),(0.099,1.488),(0.104,1.485),(0.109,1.484),(0.113,1.484),(0.118,1.485),(0.122,1.488),(0.124,1.493),(0.123,1.499),(0.119,1.503),(0.114,1.504),(0.110,1.502),(0.107,1.501),(0.104,1.503),(0.100,1.506),(0.096,1.506)]
    ang=[-138,-90,-45,0,45,90,138]; ks=np.array([k3,k2,k1,k0,k1,k2,k3]); f=PchipInterpolator(ang,ks); al=np.linspace(-138,138,nc); C=f(al); a=np.radians(al); sx=np.where(np.abs(al)<90,1.0,1.0)
    V=np.stack([np.sin(a)[:,None]*C[...,0]*0.98,C[...,1],0.004-np.cos(a)[:,None]*C[...,0]],-1); K=C.shape[1]; V=V.reshape(-1,3); F=[]
    for i in range(nc-1):
        for j in range(K): F.append((i*K+j,i*K+(j+1)%K,(i+1)*K+(j+1)%K,(i+1)*K+j))
    F=np.array(F); uv=np.stack([np.repeat(np.linspace(0,1,nc),K),np.tile(np.arange(K)/K,nc)],1); return V,F,uv,nc,K
if __name__=='__main__':
    for who in ('erkek','kadin'):
        D=np.load(R+who+'.npz'); P=D['P'].astype(float); hd=dict(zip(D['bones'],D['head'])); V,F,uv,part,pom,s,rim,_=bere(P,hd); B=boyun(P,hd); np.savez(R+f'bere_{who}.npz',V=V,F=F,uv=uv,part=part,pom=pom,s=s,rim=rim,bV=B[0],bF=B[1],bUV=B[2]); print(who,'bere',len(V),'boyun',len(B[0]),'ölçek',round(s,3))
    V,F,uv,nc,K=kapuson(); J=np.load(R+'mont_d.npz'); Y=J['Y']; G=J['G']; N=vnorm(Y,G); T=cKDTree(Y)
    for it in range(30):
        d,i=T.query(V,k=6); w=1/(d+1e-3); w/=w.sum(1,keepdims=True); c=(Y[i]*w[...,None]).sum(1); n=(N[i]*w[...,None]).sum(1); n/=np.linalg.norm(n,axis=1,keepdims=True); h=((V-c)*n).sum(1); near=(d[:,0]<0.06); push=np.where(near,np.maximum(0,0.004-h),0); seam=np.arange(len(V))%K; push[(seam==0)|(seam==K-1)]*=.3; V=V+n*push[:,None]
    np.savez(R+'kap0.npz',V=V,F=F,uv=uv,nc=nc,K=K); print('kapüşon',len(V))
