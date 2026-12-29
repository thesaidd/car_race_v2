import sys,time; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from gm import *; import xatlas; from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh; from scipy.ndimage import distance_transform_edt; from PIL import Image
R=__import__('os').environ['MH_KOK']+'/'; sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1))
def lo(k): Z=np.load(R+f'lo_{k}.npz'); return Z['V'],Z['F'].astype(int)
def orient(V,F,Vh,Fh):
    return F
def fixwind(V,F,ref=None):
    # dışa bakan yön: hacim işareti (açık ağlarda yaklaşık)
    c=V.mean(0); s=(np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])*(V[F].mean(1)-c)).sum(); return F if s>0 else F[:,::-1]
def tang(V,N,F,UV):
    a,b,c=F.T; e1=V[b]-V[a]; e2=V[c]-V[a]; u1=UV[b]-UV[a]; u2=UV[c]-UV[a]; det=u1[:,0]*u2[:,1]-u2[:,0]*u1[:,1]; ok=np.abs(det)>1e-14; r=np.where(ok,1/np.where(ok,det,1),0)[:,None]; s=(e1*u2[:,1:2]-e2*u1[:,1:2])*r; t=(e2*u1[:,0:1]-e1*u2[:,0:1])*r; T1=np.zeros_like(V); T2=np.zeros_like(V)
    for j in (a,b,c): np.add.at(T1,j,s); np.add.at(T2,j,t)
    T=T1-N*(N*T1).sum(1,keepdims=True); L=np.linalg.norm(T,axis=1,keepdims=True); alt=np.cross(N,np.where(np.abs(N[:,1:2])<.9,np.array([[0,1.,0]]),np.array([[1.,0,0]]))); T=np.where(L<1e-7,alt,T); T/=np.maximum(np.linalg.norm(T,axis=1,keepdims=True),1e-9); w=np.where((np.cross(N,T)*T2).sum(1)<0,-1.,1.); return T,np.cross(N,T)*w[:,None]
def raster(F,UV,S):
    fid=np.full((S,S),-1,np.int32); ba=np.zeros((S,S,3),np.float32); P=UV*S
    for k,(a,b,c) in enumerate(F):
        p,q,r=P[a],P[b],P[c]; x0=max(int(min(p[0],q[0],r[0])-1),0); x1=min(int(max(p[0],q[0],r[0])+2),S); y0=max(int(min(p[1],q[1],r[1])-1),0); y1=min(int(max(p[1],q[1],r[1])+2),S)
        X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5); d=(q[0]-p[0])*(r[1]-p[1])-(r[0]-p[0])*(q[1]-p[1])
        if abs(d)<1e-9 or X.size==0: continue
        v=((X-p[0])*(r[1]-p[1])-(r[0]-p[0])*(Y-p[1]))/d; w=((q[0]-p[0])*(Y-p[1])-(X-p[0])*(q[1]-p[1]))/d; u=1-v-w; e=0.75/np.sqrt(abs(d)); m=np.minimum(np.minimum(u,v),w); old=fid[y0:y1,x0:x1]; ins=(m>=-1e-6)|((m>-e)&(old<0)); 
        fid[y0:y1,x0:x1]=np.where(ins,k,old); ba[y0:y1,x0:x1][ins]=np.stack([u,v,w],-1)[ins]
    return fid,ba
def scene(ms):
    s=rs.EmbreeScene()
    for V,F in ms: TriangleMesh(s,V[F].astype(np.float32))
    return s
def run(s,o,d,dist=None):
    kw={} if dist is None else dict(dists=np.full(len(o),dist,np.float32)); return s.run(o.astype(np.float32),d.astype(np.float32),query='INTERSECT',output=1,**kw)
def ao(sc,P,N,n=40,maxd=0.09,seed=0):
    g=np.random.default_rng(seed); a=np.where(np.abs(N[:,1:2])<.9,np.array([[0,1.,0]]),np.array([[1.,0,0]])); T=np.cross(a,N); T/=np.linalg.norm(T,axis=1,keepdims=True); B=np.cross(N,T); acc=np.zeros(len(P))
    for i in range(n):
        r=np.sqrt((i+g.random(len(P)))/n); f=2*np.pi*(g.random(len(P))+i*.618); D=T*(r*np.cos(f))[:,None]+B*(r*np.sin(f))[:,None]+N*np.sqrt(np.maximum(0,1-r*r))[:,None]; h=run(sc,P+N*0.0012,D); t=np.where(h['primID']>=0,h['tfar'],9); acc+=np.clip(1-t/maxd,0,1)**.7
    return 1-acc/n
def dil(img,mask):
    i=distance_transform_edt(~mask,return_distances=False,return_indices=True); return img[tuple(i)]
def bake(name,items,S,colfn,aosc,naos=40):
    """items: (ad, V, F, hiScene, [(V,F,N,attr)], ofset)"""
    t0=time.time(); at=xatlas.Atlas()
    for it in items: at.add_mesh(it[1].astype(np.float32),it[2].astype(np.uint32),vnorm(it[1],it[2]).astype(np.float32))
    co=xatlas.ChartOptions(); co.max_cost=float(3.2); co.normal_deviation_weight=1.2; co.roundness_weight=0.02; co.straightness_weight=3; co.normal_seam_weight=1; co.max_iterations=3; po=xatlas.PackOptions(); po.resolution=S; po.padding=3; po.bilinear=True; po.create_image=False
    ar=sum(np.linalg.norm(np.cross(it[1][it[2][:,1]]-it[1][it[2][:,0]],it[1][it[2][:,2]]-it[1][it[2][:,0]]),axis=1).sum()/2 for it in items); g0=S/np.sqrt(ar); lo_,hi_=g0*.62,g0*.92
    for _ in range(4):
        mid=(lo_+hi_)/2; a2=xatlas.Atlas()
        for it in items: a2.add_mesh(it[1].astype(np.float32),it[2].astype(np.uint32),vnorm(it[1],it[2]).astype(np.float32))
        po.texels_per_unit=mid; a2.generate(co,po)
        if a2.atlas_count<=1: lo_=mid; at=a2
        else: hi_=mid
    print(name,'texel/m',round(lo_),'ada',at.chart_count,'boyut',at.width,at.height,'dolu',round(at.utilization,2),round(time.time()-t0,1)); W=max(at.width,at.height)
    n=np.zeros((S,S,3)); A=np.ones((S,S)); C=np.zeros((S,S,3)); M=np.zeros((S,S)); mask=np.zeros((S,S),bool); out={}
    for i,(k,V,F,hsc,hs,off) in enumerate(items):
        vm,idx,uv=at[i]; vm=vm.astype(int); idx=idx.astype(int); uv=uv*np.array([at.width,at.height])/S; Nv=vnorm(V,F)[vm]; Vv=V[vm]; T,B=tang(Vv,Nv,idx,uv); out[k]=(vm,idx,uv); fid,ba=raster(idx,uv,S); m=fid>=0; f=idx[fid[m]]; b=ba[m][...,None].astype(float); b=np.clip(b,-.2,1.2); I=lambda A_: (A_[f]*b).sum(1); nz=lambda a: a/np.maximum(np.linalg.norm(a,axis=1,keepdims=True),1e-9)
        P=I(Vv); Nn=nz(I(Nv)); Tt=nz(I(T)); Bb=nz(I(B)); r=run(hsc,P+Nn*off,-Nn); hit=(r['primID']>=0)&(r['tfar']<off*2.6); nh=Nn.copy(); col=np.zeros((len(P),3)); mk=np.zeros(len(P)); Ph=P.copy()
        for gi,(Vh,Fh,Nh,att) in enumerate(hs):
            q=hit&(r['geomID']==gi); ff=Fh[r['primID'][q]]; u=r['u'][q].astype(float); v=r['v'][q].astype(float); bb=np.stack([1-u-v,u,v],1); Ph[q]=(Vh[ff]*bb[...,None]).sum(1)
            if Nh is None: g=nz(np.cross(Vh[ff[:,1]]-Vh[ff[:,0]],Vh[ff[:,2]]-Vh[ff[:,0]]))
            else: g=nz((Nh[ff]*bb[...,None]).sum(1))
            g=np.where((g*Nn[q]).sum(1,keepdims=True)<0,-g,g); nh[q]=g; col[q],mk[q]=colfn(k,gi,ff,bb,Ph[q],g,att)
        q=~hit
        if q.any(): col[q],mk[q]=colfn(k,-1,None,None,P[q],Nn[q],None)
        # teğet uzayına çevir
        Mx=np.stack([Tt,Bb,Nn],2); bad=np.abs(np.linalg.det(Mx))<.05; Mx[bad]=np.stack([Tt,np.cross(Nn,Tt),Nn],2)[bad]+np.eye(3)*1e-3; ts=np.linalg.solve(Mx,nh[...,None])[...,0]; ts=nz(ts); ts[:,2]=np.maximum(ts[:,2],.05); ts=nz(ts); n[m]=ts; A[m]=ao(aosc,Ph+Nn*0.0004,nz(nh+.35*Nn),naos); C[m]=col; M[m]=mk; mask|=m; print('  ',k,'köşe',len(vm),'üçgen',len(idx),'ıska',round(float((~hit).mean()),4),round(time.time()-t0,1))
    n=dil(n,mask); A=dil(A,mask); C=dil(C,mask); M=dil(M,mask); np.savez_compressed(R+f'bk_{name}.npz',n=n.astype(np.float32),ao=A.astype(np.float32),c=C.astype(np.float32),m=M.astype(np.float32),**{f'{k}_{x}':v for k,t in out.items() for x,v in zip(('vm','f','uv'),t)}); print(name,'bitti',round(time.time()-t0,1))
def hi(k): Z=np.load(R+f'hi_{k}.npz'); return Z
if __name__=='__main__':
    D=np.load(R+'erkek.npz'); Pb=D['P'].astype(float); Fb=D['F'].astype(int); Fb=np.vstack([Fb[:,[0,1,2]],Fb[:,[0,2,3]]]); q4=lambda G: np.vstack([G[:,[0,1,2]],G[:,[0,2,3]]]); jm=np.load(R+'mont_d.npz'); pm=np.load(R+'pant_a.npz'); km=np.load(R+'kap.npz'); br=np.load(R+'bere_erkek.npz')
    body=(Pb,Fb); amb=[(jm['Y'],q4(jm['G'])),(pm['Y'],q4(pm['G'])),(km['Y'],q4(km['F'])),(br['V'],q4(br['F'])),(br['bV'],q4(br['bF']))]
    lin=lambda h: np.array([((h>>s)&255)/255. for s in (16,8,0)])
    if sys.argv[1]=='A':
        Z=hi('mont'); V=Z['V']; F=Z['F']; N=vnorm(V,F); fz=np.load(R+'hi_fer.npz'); K=hi('kap'); 
        DK=lin(0x23262b); LN=lin(0x3b3f46); ME=lin(0x8d9197); WH=lin(0xe9edf0)
        def colfn(k,gi,ff,bb,P,n,att):
            c=np.tile(DK,(len(P),1)); m=np.zeros(len(P))
            if k=='mont' and gi==0:
                s=(Z['sec'][ff]*bb).sum(1); m=(s>.5).astype(float); 
            elif k=='mont' and gi==1: m[:]=1; c[:]=ME
            elif k=='kap' and gi==0:
                t=0; u=(P[:,0]**2+(P[:,2]-0.004)**2)**.5
            return c,m
        k0=lo('mont'); k1=lo('kap'); k0=(k0[0],k0[1]); it=[('mont',*k0,scene([(V,F),(fz['V'],fz['F'])]),[(V,F,N,None),(fz['V'],fz['F'],None,None)],0.012),('kap',*k1,scene([(K['V'],K['F'])]),[(K['V'],K['F'],vnorm(K['V'],K['F']),None)],0.010)]
        bake('A',it,1024,colfn,scene(amb+[body]),32)
    else:
        P_=hi('pant'); E=hi('eld'); B=np.load(R+'bot_hi.npz'); Vb=B['V'].astype(float); yon=lambda V,F:F if np.einsum('ij,ij->i',V[F[:,0]],np.cross(V[F[:,1]],V[F[:,2]])).sum()>0 else F[:,::-1].copy(); Fb2=yon(Vb,B['T'].astype(int)); mid=B['mid']; bc=np.array([lin(0x17181a),lin(0x1f1e1d),lin(0x7a4a26),lin(0xcdbb95),lin(0x9b8f78),lin(0xcfc2ab)]); PT=lin(0x2d3239)
        def colfn(k,gi,ff,bb,P,n,att):
            c=np.zeros((len(P),3)); m=np.zeros(len(P))
            if k=='pant': c[:]=PT
            elif k=='eld': c[:]=lin(0x26292d)
            elif gi<0: c[:]=bc[2]
            else: idx=mid[ff[np.arange(len(P)),bb.argmax(1)]]; c=bc[idx].copy(); r=np.sin(P@np.array([310,120,90]))*np.sin(P@np.array([60,280,-150])); c*=(1+0.05*r*(idx==2))[:,None]; e=(idx==2); c[e]*=(0.86+0.14*sm(0.02,0.10,P[e,1]))[:,None]; m=(idx<2)*.5+(idx==4)*1.
            return c,m
        p=lo('pant'); e=lo('eld'); b=lo('bot'); b=(b[0],yon(np.asarray(b[0],float),np.asarray(b[1]).astype(int))); print('bot yön',Fb2.shape,b[1].shape); it=[('pant',*p,scene([(P_['V'],P_['F'])]),[(P_['V'],P_['F'],vnorm(P_['V'],P_['F']),None)],0.008),('eld',*e,scene([(E['V'],E['F'])]),[(E['V'],E['F'],vnorm(E['V'],E['F']),None)],0.004),('bot',*b,scene([(Vb,Fb2)]),[(Vb,Fb2,vnorm(Vb,Fb2),None)],0.008)]
        # botun AO'su kendi yerel uzayında: sahneyi botla birleştir (uzakta durması için kaydırma gerekmez: bot yerelde gövdeden ayrı)
        class Mix: pass
        import types; bs=scene([(Vb,Fb2)]); gs=scene(amb+[(E['V'],E['F'])]); _ao=ao
        def ao2(sc,P,N,n=40,maxd=.09,seed=0): return _ao(bs if len(P) and P[:,1].max()<0.35 else gs,P,N,n,0.05 if P[:,1].max()<0.35 else .08,seed)
        globals()['ao']=ao2; bake('B',it,1024,colfn,gs,32)
