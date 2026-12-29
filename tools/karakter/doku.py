import sys,io; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); import numpy as np, json,zlib; from PIL import Image,ImageFilter; from scipy.ndimage import gaussian_filter
R=__import__('os').environ['MH_KOK']+'/'; T=R+'x_ara3d-data/package/assets/textures/'; O=R+'tex/'; import os; os.makedirs(O,exist_ok=True)
def sv(im,n,q,**k): b=io.BytesIO(); im.save(b,'WEBP',quality=q,method=6,**k); open(O+n,'wb').write(b.getvalue()); print(n,im.size,im.mode,len(b.getvalue())//1024,'KB')
u8=lambda a: np.clip(np.round(a*255),0,255).astype(np.uint8)
S=1024
for k,q in (('A',80),('B',78)):
    Z=np.load(R+f'bk_{k}.npz'); n=Z['n']; ao=Z['ao']; m=Z['m']; x=n[...,0]/2+.5; y=n[...,1]/2+.5
    hf=lambda a: np.asarray(Image.fromarray(u8(a)).resize((S//2,S//2),Image.LANCZOS))
    big=np.full((S+S//2,2*S),128,np.uint8); big[:S,:S]=u8(x); big[:S,S:]=u8(y); big[S:,:S//2]=hf(gaussian_filter(ao,.7)); big[S:,S//2:S]=hf(m); 
    if k=='B': c=Z['c']; [big.__setitem__((slice(S,None),slice(S+i*S//2,S+(i+1)*S//2)) if i<2 else (slice(S,None),slice(S//2,S)),hf(c[...,i])) for i in range(3)]
    sv(Image.fromarray(big),f'giysi{k}.webp',q)
z=zlib.decompress(open(R+'insan.bin','rb').read(),-15); L=int.from_bytes(z[:4],'little'); meta=json.loads(z[4:4+L])
for who,skin,eye,brow,lash,hair in (('erkek','young_caucasian_male','brownlight','eyebrow012','eyelashes01','short04'),('kadin','young_caucasian_female','green','eyebrow010','eyelashes02','long01')):
    im=Image.open(T+'skin_'+skin+'.jpg').convert('RGB'); W,H=im.size; a,b,c,d=meta['crop'][who]; cr=im.crop((round(a*W),round((1-d)*H),round(c*W),round((1-b)*H))); print(cr.size); cr=cr.resize((640,960),Image.LANCZOS); sv(cr,f'ten_{who}.webp',88)
    e=Image.open(T+'eyes_'+eye+'.png').convert('RGB'); print('göz',e.size); sv(e.resize((512,512),Image.LANCZOS),f'goz_{who}.webp',88)
    for nm,f,sz in (('kas','eyebrows_'+brow,(256,256)),('kirpik','eyelashes_'+lash,(256,256)),('sac','hair_'+hair,(1024,1024) if who=='kadin' else (512,512))):
        h=Image.open(T+f+'.png').convert('RGBA').resize(sz,Image.LANCZOS)
        if nm=='kas': a=np.asarray(h).copy(); a[...,:3]=(np.array([[74,52,38],[96,66,46]][who=='kadin'])*(.75+.5*a[...,:3].mean(-1,keepdims=True)/255)).clip(0,255); a[...,3]=(a[...,3]*(.92 if who=='erkek' else .8)).astype(np.uint8); h=Image.fromarray(a)
        sv(h,f'{nm}_{who}.webp',72,alpha_quality=80)
