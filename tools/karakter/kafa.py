# baş parçaları: ten, göz, kaş, kirpik, saç  (bere ve boyunlukla uyumlu)
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from char import *; from aks import bere,sm; from PIL import Image; import gm
WHO=dict(erkek=dict(h=1.78,skin='young_caucasian_male',eye='brownlight',brow='eyebrow012',lash='eyelashes01',hair='short04'),kadin=dict(h=1.68,skin='young_caucasian_female',eye='green',brow='eyebrow010',lash='eyelashes02',hair='long01'))
def yap(H,who,jacket=None):
    C=WHO[who]; P,s=person(H,who,C['h']); J=H.joints(P); hd={b['name']:J[b['head']] for b in H.bones}; B=np.load(R+f'bere_{who}.npz'); _,_,_,_,_,k,rim,(ys,Ah,B0,B1)=bere(P[:13380],hd); hz=hd['head'][2]
    def hat(p): # azimut, siper yüksekliği, iç yarıçap
        a=np.interp(p[:,1],ys,Ah); b0=np.interp(p[:,1],ys,B0); b1=np.interp(p[:,1],ys,B1); c=(b0+b1)/2; b=(b1-b0)/2; th=np.arctan2(p[:,0],-(p[:,2]-c))%(2*np.pi); ry=np.interp(th,np.linspace(0,2*np.pi,len(rim)+1),np.r_[rim,rim[:1]]); n=2.25; cs,sn=np.cos(th),np.sin(th); r=lambda o:(np.abs(sn/(a+o))**n+np.abs(cs/(b+o))**n)**(-1/n); return th,ry,r,c
    def clampin(p,o,soft=0.016):
        th,ry,r,c=hat(p); d=np.hypot(p[:,0],p[:,2]-c); R_=r(o); w=sm(-soft,-0.001,p[:,1]-ry); dd=np.where(d>R_,d+(R_-d)*w,d); q=p.copy(); q[:,0]=p[:,0]*dd/np.maximum(d,1e-6); q[:,2]=c+(p[:,2]-c)*dd/np.maximum(d,1e-6); return q,p[:,1]-ry
    out={}
    # ten
    gy=B['bV'][-40:]; gth=np.arctan2(gy[:,0],-(gy[:,2]-gy[:,2].mean()))%(2*np.pi); o_=np.argsort(gth); Q=P.copy(); Q[:13380],over=clampin(P[:13380],0.0012*k); F=H.F; U=H.FU; cy=Q[F].mean(1); th=np.arctan2(cy[:,0],-(cy[:,2]-gy[:,2].mean()))%(2*np.pi); gt=np.interp(th,np.r_[gth[o_]-2*np.pi,gth[o_],gth[o_]+2*np.pi],np.tile(gy[o_,1],3)); ov=over[F].min(1); uvc=H.UV[U].mean(1); mouth=(uvc[:,0]>.75)&(uvc[:,1]<.14); keep=(cy[:,1]>gt-0.030)&(ov<0.016)&(np.abs(cy[:,0])<0.12)&~mouth; keep&=(F.max(1)<13380)
    # göz çukurunun arkası ve ağız içi: görünmeyen iç yüzler
    f=F[keep]; u=U[keep]; pos,tex,idx,src=tris(Q,f,u,H.UV); N=gm.vnorm(Q[:13380],F.astype(int)); out['ten']=dict(V=pos,uv=tex,F=idx.reshape(-1,3).astype(int),N=N[src],src=src); print(who,'ten yüz',keep.sum(),'köşe',len(pos),'uv',tex.min(0).round(3),tex.max(0).round(3))
    m,V,F_,U_,uv,rw,_=H.proxy('proxies/eyes_high-poly.pack',P); g=[[],[]]
    for a,b in zip(F_,U_): c=uv[b].mean(0); g[1 if c[0]>.8 and c[1]<.2 else 0].append((a,b))
    ec=[hd['eye.L'],hd['eye.R']]; sel=[(a,b) for a,b in g[0] if V[a][:,2].mean()>hd['eye.L'][2]-0.001]; pos,tex,idx,src=tris(V,[a for a,_ in sel],[b for _,b in sel],uv); out['goz']=dict(V=pos,uv=tex,F=idx.reshape(-1,3).astype(int),src=src,uvr=(tex.min(0),tex.max(0))); print('göz',len(pos),len(idx)//3,tex.min(0),tex.max(0))
    for nm,fl in (('kas','eyebrows_'+C['brow']),('kirpik','eyelashes_'+C['lash']),('sac','hair_'+C['hair'])):
        m,V,F_,U_,uv,rw,_=H.proxy('proxies/'+fl+'.pack',P); 
        if nm=='sac':
            V2,ov=clampin(V,0.0022*k,0.02); keepf=[i for i,a in enumerate(F_) if ov[a].min()<0.012]; F_=[F_[i] for i in keepf]; U_=[U_[i] for i in keepf]; V=V2
        pos,tex,idx,src=tris(V,F_,U_,uv); out[nm]=dict(V=pos,uv=tex,F=idx.reshape(-1,3).astype(int),src=src,rw=(rw[0][src],rw[1][src]),tex=fl); print(nm,len(pos),len(idx)//3,'uv',tex.min(0).round(2),tex.max(0).round(2),Image.open(R+A+'textures/'+fl+'.png').size)
    return out,P,hd,C
if __name__=='__main__':
    H=MH(R+A); M=[];cams=[]; tri=lambda F: np.vstack([F[:,[0,1,2]],F[:,[0,2,3]]]); J=np.load(R+'mont_d.npz'); kp=np.load(R+'kap.npz')
    for i,who in enumerate(('erkek','kadin')):
        o,P,hd,C=yap(H,who); x=i*.8; t=o['ten']; M.append(mesh(t['V']+[x,0,0],t['F'],t['uv'],t['N'],map=A+'textures/skin_'+C['skin']+'.jpg',rough=.55)); t=o['goz']; M.append(mesh(t['V']+[x,0,0],t['F'],t['uv'],map=A+'textures/eyes_'+C['eye']+'.png',rough=.2))
        for n in ('kas','kirpik'): t=o[n]; M.append(mesh(t['V']+[x,0,0],t['F'],t['uv'],map=A+'textures/'+t['tex']+'.png',alpha=.05,trans=1,side=1))
        t=o['sac']; M.append(mesh(t['V']+[x,0,0],t['F'],t['uv'],map=A+'textures/'+t['tex']+'.png',alpha=.4,side=1)); B=np.load(R+f'bere_{who}.npz'); 
        for a,b,c in (('V','F',0x34506e if i==0 else 0x8a2f3a),('bV','bF',0x555a60)): V=B[a]; M.append(mesh(V+[x,0,0],tri(B[b]),None,gm.vnorm(V,B[b]),color=c,side=1,rough=.95))
        if i==0: M.append(mesh(J['Y'],tri(J['G']),None,gm.vnorm(J['Y'],J['G']),color=0xb3341f,side=1)); M.append(mesh(kp['Y'],tri(kp['F']),None,gm.vnorm(kp['Y'],kp['F']),color=0xc2502f,side=1))
        cams.append((x,hd['head'][1]))
    K=[]
    for x,y in cams: K+=[dict(p=[x,y+.08,1.45],t=[x,y+.05,.05],fov=17),dict(p=[x+.8,y+.13,1.2],t=[x,y+.05,.03],fov=17),dict(p=[x+.9,y+.2,-1.0],t=[x,y+.05,.03],fov=17)]
    scene(R+'view/s.json',M,K,cols=3)
