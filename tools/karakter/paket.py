import sys,json,zlib,io; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from bind import *; import kafa; from char import MH,A as AS; from dikis import HEM; from PIL import Image
R=__import__('os').environ['MH_KOK']+'/'; sm=lambda e0,e1,x: (lambda t: t*t*(3-2*t))(np.clip((x-e0)/(e1-e0),0,1)); q4=lambda G: np.vstack([G[:,[0,1,2]],G[:,[0,2,3]]]) if G.shape[1]==4 else G
D={k:np.load(R+k+'.npz') for k in ('erkek','kadin')}; names=list(D['erkek']['bones']); par=dict(zip(names,D['erkek']['parent'])); F=q4(D['erkek']['F'].astype(int)); P={k:D[k]['P'].astype(float) for k in D}; N={k:vnorm(P[k],F) for k in D}
KEEP=['root','spine05','spine04','spine03','spine02','spine01','neck01','neck02','head','jaw','eye.L','eye.R','orbicularis03.L','orbicularis03.R','orbicularis04.L','orbicularis04.R']
for s in 'LR': KEEP+=[f'clavicle.{s}',f'shoulder01.{s}',f'upperarm01.{s}',f'upperarm02.{s}',f'lowerarm01.{s}',f'lowerarm02.{s}',f'wrist.{s}']+[f'finger{i}-{j}.{s}' for i in range(1,6) for j in range(1,4)]
for s in 'LR': KEEP+=[f'upperleg01.{s}',f'upperleg02.{s}',f'lowerleg01.{s}',f'lowerleg02.{s}',f'foot.{s}',f'toe.{s}']
KI={k:i for i,k in enumerate(KEEP)}
def to(n):
    if n.startswith('toe'): return KI['toe.'+n[-1]]
    while n not in KI: n=par[n]
    return KI[n]
mp=np.array([to(n) for n in names]); W0=D['erkek']['W']; W=np.zeros((len(W0),len(KEEP))); 
for i,j in enumerate(mp): W[:,j]+=W0[:,i]
W/=W.sum(1,keepdims=True); nb=len(KEEP); hd={k:dict(zip(names,D[k]['head'])) for k in D}; tl={k:dict(zip(names,D[k]['tail'])) for k in D}
dom=np.array([KEEP[i] for i in W.argmax(1)]); isA=lambda b:any(k in b for k in ('arm','wrist','finger')); isL=lambda b:any(k in b for k in ('leg','foot','toe')); armv=np.array([isA(b) for b in dom]); legv=np.array([isL(b) for b in dom]); headv=P['erkek'][:,1]>1.54; ft=lambda m:m[F].all(1)
handv=np.array([any(k in b for k in ('wrist','finger')) for b in dom]); xL=P['erkek'][:,0]
bk={k:np.load(R+f'bk_{k}.npz') for k in 'AB'}; lo=lambda k:(np.load(R+f'lo_{k}.npz')['V'],np.load(R+f'lo_{k}.npz')['F'].astype(int)); parts={}
def norm(w): w=np.maximum(w,0); return w/np.maximum(w.sum(1,keepdims=True),1e-9)
def bind(V,Fg,sels,mixw,its=(6,10)):
    A_=lap(len(V),Fg); w=0;p=0
    for s,m in zip(sels,mixw): a,b,_=bindto(P['erkek'],P['kadin'],F,W,V,s,N['erkek'],N['kadin'],.97); w=w+a*m[:,None]; p=p+b*m[:,None]
    w=norm(smooth(A_,w,its[0])); dD=smooth(A_,p-V,its[1]); return w,V+dD
one=lambda V:np.ones(len(V))
# mont
V,G=lo('mont'); hm=np.load(R+'hi_mont.npz'); kd=cKDTree(hm['V']); i=kd.query(V)[1]; T=hm['T'][i]; a=sm(-0.045,0.045,T+0.01)*(np.abs(V[:,0])>0.12); tors=ft(~armv&~headv&(P['erkek'][:,1]>0.80)); arms=ft(armv&~handv|(armv&(np.abs(xL)>.2)))
w,V2=bind(V,G,[tors,arms],[1-a,a]); h=sm(0.97,0.86,V[:,1])*(a<.5); r=np.zeros_like(w); r[:,KI['root']]=1; w=w*(1-.55*h[:,None])+r*.55*h[:,None]; parts['mont']=(V,V2,G,w)
col=sm(1.50,1.57,V[:,1])*(np.abs(V[:,0])<.17)*(a<.5)
V,G=lo('kap'); w,V2=bind(V,G,[tors],[one(V)],(16,16)); r=np.zeros_like(w); r[:,KI['spine01']]=1; w=.45*w+.55*r; parts['kap']=(V,V2,G,w)
V,G=lo('pant'); L=ft(~armv&(xL>-0.004)&(P['erkek'][:,1]<1.15)); Rr=ft(~armv&(xL<0.004)&(P['erkek'][:,1]<1.15)); a=sm(-0.012,0.012,V[:,0]); parts['pant']=(V,)+(lambda t:(t[1],G,t[0]))(bind(V,G,[L,Rr],[a,1-a],(8,10)))
V,G=lo('eld'); E=np.load(R+'eldiven.npz'); Eg=q4(E['F'].astype(int)); f,b,_=closest(E['V'],Eg,V); g=Eg[f]; I=lambda A_:(A_[g]*b[...,None]).sum(1); w=norm(I(W[E['u']])); parts['eld']=(V,V+smooth(lap(len(V),G),I(E['Vk'])-V,1),G,w)
# botlar (yerel -> iki ayak)
V,G=lo('bot'); vmB,fB,uvB=bk['B']['bot_vm'],bk['B']['bot_f'],bk['B']['bot_uv']
def botyer(who):
    o=hd[who]['foot.L']; t=hd[who]['toe3-1.L']; yaw=np.arctan2(t[0]-o[0],t[2]-o[2]); foot=P[who][(xL>0)&(P[who][:,1]<.06)]; d=np.array([np.sin(yaw),0,np.cos(yaw)]); z=(foot-o)@d; L_=z.max()-z.min(); s=(L_+0.032)/0.302; c,s_=np.cos(yaw),np.sin(yaw); v=V*s; v[:,1]=V[:,1]*(0.5+0.5*s); z0=z.min()-0.016-(-0.080*s); v=v+[0,0,z0]; return np.stack([v[:,0]*c+v[:,2]*s_,v[:,1],-v[:,0]*s_+v[:,2]*c],1)+[o[0],0,o[2]],s,yaw
b1,s1,y1=botyer('erkek'); b2,s2,y2=botyer('kadin'); print('bot ölçek',round(s1,3),round(s2,3),'açı',np.degrees([y1,y2]).round(1))
w=np.zeros((len(V),nb)); sh=sm(0.095,0.165,V[:,1]+.25*np.minimum(V[:,2]+.0,0)); te=sm(0.105,0.145,V[:,2])*(1-sh); w[:,KI['lowerleg02.L']]=sh; w[:,KI['toe.L']]=te; w[:,KI['foot.L']]=np.maximum(0,1-sh-te); mir=np.array([KI[k[:-1]+('R' if k[-1]=='L' else 'L')] if k[-2:] in ('.L','.R') else i for i,k in enumerate(KEEP)])
parts['botL']=(b1,b2,G,w); parts['botR']=(b1*[-1,1,1],b2*[-1,1,1],G[:,::-1],w[:,mir])
# bere, boyunluk
def headw(n,j='head'): w=np.zeros((n,nb)); w[:,KI[j]]=1; return w
Be={k:np.load(R+f'bere_{k}.npz') for k in D}; parts['bere']=(Be['erkek']['V'],Be['kadin']['V'],q4(Be['erkek']['F']),headw(len(Be['erkek']['V'])))
n=len(Be['erkek']['bV']); t=np.repeat(np.linspace(0,1,n//40),40); w=np.zeros((n,nb)); w[:,KI['spine01']]=sm(.35,0,t)*.8; w[:,KI['neck01']]=.2+.6*np.exp(-((t-.35)/.25)**2); w[:,KI['neck02']]=.7*np.exp(-((t-.7)/.25)**2); w[:,KI['head']]=.85*sm(.55,1,t); parts['boyun']=(Be['erkek']['bV'],Be['kadin']['bV'],q4(Be['erkek']['bF']),norm(w))
# --- oturtma düzeltmeleri: yaka boyna, manşet eldivene, paça bota, kapüşon uçları montun içine
def loops_(F):
    e=np.sort(np.vstack([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]),1); u,c=np.unique(e,axis=0,return_counts=True); b=u[c==1]; adj={}
    for a,d in b: adj.setdefault(a,[]).append(d); adj.setdefault(d,[]).append(a)
    seen=set(); L=[]
    for s in adj:
        if s in seen: continue
        st=[s]; q=[]
        while st:
            x=st.pop()
            if x in seen: continue
            seen.add(x); q.append(x); st+=adj[x]
        L.append(np.array(q))
    return L
dyk={'erkek':0.0,'kadin':float(hd['kadin']['neck01'][1]-hd['erkek']['neck01'][1])}
def yaka(V,who):
    y=V[:,1]-dyk[who]; ax=np.abs(V[:,0]); f=sm(.25,.15,ax); s=sm(1.465,1.56,y); q=V.copy(); q[:,0]*=1-.36*s*f; q[:,2]=.014+(q[:,2]-.014)*(1-.06*s*f); return q
def ucgom(V,G,Vq): # kapüşonun açık uçlarını içeri göm
    out=Vq.copy()
    for l in loops_(G):
        c=V[l].mean(0); c2=Vq[l].mean(0); d=np.linalg.norm(V-c,axis=1); w=sm(.055,.012,d)[:,None]; to=np.array([0,c2[1]-.05,.02])-c2; to/=np.linalg.norm(to); out+=w*to*.042
    return out
def manset(V,Vq,E,who):
    out=Vq.copy()
    for s in (1,-1):
        l=[l for l in loops_(E[1]) if V_eld[l][:,0].mean()*s>0][0]; e0=E[0][l].mean(0); W_=hd[who]['wrist.'+('L' if s>0 else 'R')]; K_=hd[who]['lowerarm01.'+('L' if s>0 else 'R')]; a=W_-K_; a/=np.linalg.norm(a); m=(Vq[:,0]*s>.3); t=(Vq-e0)@a; c=e0+t[:,None]*a; g=E[0][E[0][:,0]*s>.3]; tg=(g-e0)@a; rg=np.linalg.norm(g-e0-tg[:,None]*a,axis=1); r0=rg[(tg>0)&(tg<.05)].mean(); r=np.linalg.norm(Vq-c,axis=1); w=sm(.004,.034,t)*m; rn=r+(np.minimum(r,r0*.86)-r)*w; out=np.where(m[:,None],c+(out-c)*(rn/np.maximum(r,1e-6))[:,None],out)
    return out
def paca(V,who,y0=.268,y1=.232):
    out=V.copy()
    for s in 'LR':
        a=hd[who]['foot.'+s]; k=hd[who]['lowerleg01.'+s]; sg=1 if s=='L' else -1; m=V[:,0]*sg>0; u=(V[:,1]-a[1])/(k[1]-a[1]); cx=a[0]+(k[0]-a[0])*u; cz=a[2]+(k[2]-a[2])*u+.004; w=sm(y0,y1,V[:,1])*m; f=1-.42*w; out[:,0]=np.where(m,cx+(out[:,0]-cx)*f,out[:,0]); out[:,2]=np.where(m,cz+(out[:,2]-cz)*f,out[:,2])
    return out
V_eld=parts['eld'][0]
for k in ('mont','kap'):
    V,V2,G,w=parts[k]; a,b=yaka(V,'erkek'),yaka(V2,'kadin')
    if k=='kap': a,b=ucgom(V,G,a),ucgom(V2,G,b)
    else: a,b=manset(V,a,(parts['eld'][0],parts['eld'][2]),'erkek'),manset(V,b,(parts['eld'][1],parts['eld'][2]),'kadin')
    KAPV,KAPV2=(V,V2) if k=='kap' else (None,None); parts[k]=(a,b,G,w)
V,V2,G,w=parts['pant']; parts['pant']=(paca(V,'erkek'),paca(V2,'kadin',.256,.22),G,w)
# kürk: kapüşon kenarı (boru) + ponpon
kp=np.load(R+'kap.npz'); Y=kp['Y']; G1=kp['F0']; Mx=None
G2=G1; n0=len(kp['V0']); M_=sp.identity(n0,format='csr'); 
for _ in range(2): G2,m,_x=cc(G2,M_.shape[0]); M_=m@M_
K=int(kp['K']); nc=int(kp['nc']); u0=np.repeat(np.linspace(0,1,nc),K); ang=np.tile(np.arange(K)/K*2*np.pi,nc); uu=M_@u0; cs=M_@np.cos(ang); sn=M_@np.sin(ang); vv=(np.arctan2(sn,cs)/(2*np.pi))%1; NY=vnorm(Y,kp['F']); nr=44; path=[];out=[]
for t in np.linspace(0.02,.98,nr):
    d=np.exp(-((uu-t)/.012)**2-((vv-.53)/.035)**2); path.append((Y*d[:,None]).sum(0)/d.sum()); q=(NY*d[:,None]).sum(0); out.append(q/np.linalg.norm(q))
path=np.array(path); out=np.array(out)
for _ in range(3): path[1:-1]=.5*path[1:-1]+.25*(path[2:]+path[:-2]); out[1:-1]=.5*out[1:-1]+.25*(out[2:]+out[:-2])
tg=np.gradient(path,axis=0); tg/=np.linalg.norm(tg,axis=1,keepdims=True); out-=tg*(out*tg).sum(1,keepdims=True); out/=np.linalg.norm(out,axis=1,keepdims=True); si=np.cross(tg,out); nk=8; rad=.0125*np.minimum(1,np.minimum(np.arange(nr),np.arange(nr)[::-1])/2+.35); FV=[];FN=[]
for i in range(nr):
    for j in range(nk): a=j/nk*2*np.pi; n_=out[i]*np.cos(a)+si[i]*np.sin(a); FV.append(path[i]+n_*rad[i]); FN.append(n_)
FV=np.array(FV); FN=np.array(FN); FF=np.array([(i*nk+j,i*nk+(j+1)%nk,(i+1)*nk+(j+1)%nk,(i+1)*nk+j) for i in range(nr-1) for j in range(nk)]); FF=q4(FF); L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))]; FU=np.stack([np.repeat(L,nk),np.tile(np.arange(nk)/nk,nr)],1); a_=np.repeat(np.linspace(0,1,nr),nk)
c=np.cross(FV[FF[:,1]]-FV[FF[:,0]],FV[FF[:,2]]-FV[FF[:,0]]); FF=FF if (c*FN[FF].mean(1)).sum()>0 else FF[:,::-1]
kf,kb,_=closest(KAPV,parts['kap'][2],FV); g=parts['kap'][2][kf]; I=lambda A_:(A_[g]*kb[...,None]).sum(1); FV0=FV; parts['kurk']=(FV+I(parts['kap'][0]-KAPV),FV+I(parts['kap'][1]-KAPV),FF,norm(I(parts['kap'][3])))
# yön + katman ağırlığı kesin olsun
def quant(w):
    i=np.argsort(-w,1)[:,:4]; v=np.take_along_axis(w,i,1); v/=v.sum(1,keepdims=True); q=np.floor(v*255+.5).astype(int); q[:,0]+=255-q.sum(1); return i.astype(np.uint8),np.clip(q,0,255).astype(np.uint8)
arr={}; meta=dict(bones=[],parts={}); QP=1/16000
def pl16(a): # sütun sütun fark + bayt düzlemi
    a=np.asarray(a).astype(np.int64); d=np.diff(np.vstack([np.zeros((1,a.shape[1]),np.int64),a]),axis=0).astype(np.int64)&0xffff; d=d.T.ravel(); return np.concatenate([(d&255).astype(np.uint8),(d>>8).astype(np.uint8)])
blob=[]; 
def put(b): o=sum(map(len,blob)); blob.append(bytes(b)); return [o,len(b)]
def qpos(V): return np.round(V/QP).astype(np.int64)
def add(name,V,F_,uv,w,V2=None,uvs=1.0,extra=None):
    i,q=quant(w); m=dict(n=len(V),f=len(F_)); m['p']=put(pl16(qpos(V))); m['u']=put(pl16(np.round(uv/uvs*32767))); m['us']=uvs; m['i']=put(pl16(F_.reshape(-1,1))); m['b']=put(i.T.ravel().tobytes()); m['w']=put(np.diff(np.concatenate([np.zeros((1,4),int),q.astype(int)]),axis=0).astype(np.uint8).T.ravel().tobytes())
    if V2 is not None: m['p2']=put(pl16(qpos(V2)-qpos(V)))
    if extra: m.update(extra)
    meta['parts'][name]=m
stats=[]
def atlas(name,at,key,flip=False):
    vm,f,uv=(bk[at][f'{key}_{x}'].astype(float if x=='uv' else int) for x in ('vm','f','uv')); V,V2,G,w=parts[name]; f=f[:,::-1] if flip else f; add(name,V[vm],f,uv,w[vm],V2[vm]); stats.append((name,len(vm),len(f)))
for a in (('mont','A','mont'),('kap','A','kap'),('pant','B','pant'),('eld','B','eld'),('botL','B','bot'),('botR','B','bot',True)): atlas(*a)
# botR aynı uv'yi kullanır: aynalı
for k,uv,s in (('bere',Be['erkek']['uv'],1.0),('boyun',Be['erkek']['bUV'],1.0),('kurk',FU,2.0)):
    V,V2,G,w=parts[k]
    if k in('bere','boyun'):
        nu=72 if k=='bere' else 40; nv=len(V)//nu; idx=np.arange(nv*(nu+1)); src=(idx//(nu+1))*nu+(idx%(nu+1))%nu; uv2=np.stack([(idx%(nu+1))/nu,uv[src,1]],1); G=q4(np.array([(v*(nu+1)+u,v*(nu+1)+u+1,(v+1)*(nu+1)+u+1,(v+1)*(nu+1)+u) for v in range(nv-1) for u in range(nu)])); ref=q4(Be['erkek']['F'] if k=='bere' else Be['erkek']['bF']); V=V[src]; V2=V2[src]; w=w[src]; uv=uv2; c=(np.cross(V[G[:,1]]-V[G[:,0]],V[G[:,2]]-V[G[:,0]])*(V[G].mean(1)-V.mean(0))).sum(); G=G if c>0 else G[:,::-1]
    add(k,V,G,uv,w,V2,s); stats.append((k,len(V),len(G)))
meta['pom']=dict(erkek=Be['erkek']['pom'].round(4).tolist(),kadin=Be['kadin']['pom'].round(4).tolist())
# başlar
H=MH(R+AS); WF=np.zeros((len(H.W),nb))
for i,j in enumerate(mp): WF[:,j]+=H.W[:,i]
WF=norm(WF); print('yardımcı ağırlık boş',int((WF.sum(1)<.5).sum()))
Jk=parts['mont'][1]; Jm=parts['mont'][0]; w=None
for who in D:
    o,PP,_,C=kafa.yap(H,who); t=o['ten']; uvc=t['uv'][t['F']].mean(1); keep=uvc[:,0]>.62; f=t['F'][keep]; V,f,u=compact(t['V'],f); uv=t['uv'][u]; lo_,hi_=uv.min(0)-.004,uv.max(0)+.004; meta.setdefault('crop',{})[who]=[*lo_.round(5).tolist(),*hi_.round(5).tolist()]; add('ten_'+who,V,f,(uv-lo_)/(hi_-lo_),W[t['src'][u]]); stats.append(('ten_'+who,len(V),len(f)))
    t=o['goz']; w=headw(len(t['V']),'eye.L'); m=t['V'][:,0]<0; w[m]=0; w[m,KI['eye.R']]=1; add('goz_'+who,t['V'],t['F'],t['uv'],w)
    for k in ('kas','kirpik'): t=o[k]; r,ww=t['rw']; add(k+'_'+who,t['V'],t['F'],t['uv'],norm((WF[r]*ww[...,None]).sum(1)))
    t=o['sac']; V=t['V']; f=t['F']
    if who=='kadin':
        J=Jk; top=J[(J[:,1]>J[:,1].max()-.05)]; c=np.array([0,0,top[:,2].mean()]); al=np.arctan2(top[:,0],top[:,2]-c[2]); rr=np.hypot(top[:,0],top[:,2]-c[2]); th=np.arctan2(V[:,0],V[:,2]-c[2]); RR=np.array([rr[np.abs((al-x+np.pi)%(2*np.pi)-np.pi)<.25].min() for x in th]); yt=np.array([top[np.abs((al-x+np.pi)%(2*np.pi)-np.pi)<.25,1].max() for x in th]); r=np.hypot(V[:,0],V[:,2]-c[2]); w_=sm(.07,.0,V[:,1]-yt); tgt=np.minimum(r,RR-.012); rn=r+(tgt-r)*w_; V=V.copy(); V[:,0]*=rn/np.maximum(r,1e-6); V[:,2]=c[2]+(V[:,2]-c[2])*rn/np.maximum(r,1e-6); keep=((V[:,1]-yt)[f].max(1)>-.025); f=f[keep]
    V,f,u=compact(V,f); w=np.zeros((len(V),nb)); jy=hd[who]['jaw'][1]; k_=sm(jy-.01,jy-.13,V[:,1])*(.75 if who=='kadin' else 0); w[:,KI['head']]=1-k_; w[:,KI['neck01']]=k_*.5; w[:,KI['spine01']]=k_*.5; add('sac_'+who,V,f,t['uv'][u],w); stats.append(('sac_'+who,len(V),len(f)))
    hh,tt=hd[who],tl[who]; meta.setdefault('rig',{})[who]=[[*hh[k if not k.startswith('toe') else 'toe3-1'+k[-2:]].round(4).tolist(),*tt[k if not k.startswith('toe') else 'toe3-1'+k[-2:]].round(4).tolist()] for k in KEEP]
kpar=[]
for k in KEEP:
    if k.startswith('toe'): kpar.append(KI['foot'+k[-2:]]); continue
    p=par[k]; kpar.append(-1 if not p else to(p))
meta['bones']=KEEP; meta['par']=kpar; js=json.dumps(meta,separators=(',',':')).encode(); raw=len(js).to_bytes(4,'little')+js+b''.join(blob); co=zlib.compressobj(9,zlib.DEFLATED,-15,9); z=co.compress(raw)+co.flush(); open(R+'insan.bin','wb').write(z); print(stats); print('ham',len(raw),'sıkışık',len(z))
