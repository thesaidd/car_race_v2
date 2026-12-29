# iki vücudu (erkek, kadın) metre cinsinden npz olarak kaydeder
import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from char import *
H=MH(R+A)
for who,h in (('erkek',1.78),('kadin',1.68)):
    P,s=person(H,who,h); J=H.joints(P); np.savez(R+f'{who}.npz',P=P[:13380],F=H.F,FU=H.FU,UV=H.UV,W=H.W[:13380],bones=np.array([b['name'] for b in H.bones]),parent=np.array([b['parent'] or '' for b in H.bones]),head=np.array([J[b['head']] for b in H.bones]),tail=np.array([J[b['tail']] for b in H.bones]),scale=s,Pall=P)
    print(who,s,P[:13380].min(0),P[:13380].max(0))
    for n in ('root','spine05','spine04','spine03','spine02','spine01','neck01','head','clavicle.L','shoulder01.L','upperarm01.L','upperarm02.L','lowerarm01.L','lowerarm02.L','wrist.L','finger3-1.L','pelvis.L','upperleg01.L','upperleg02.L','lowerleg01.L','lowerleg02.L','foot.L','toe1-1.L','eye.L','jaw'):
        b=H.bones[H.bi[n]]; print(f"  {n:14s}",J[b['head']].round(3),J[b['tail']].round(3))
# UV düzeni resmi
from PIL import Image,ImageDraw
im=Image.new('RGB',(1600,1600),'white'); d=ImageDraw.Draw(im); P=np.load(R+'erkek.npz')['P']; reg=H.reg
ax=np.abs(P[:,0]); 
for f,u in zip(H.F,H.FU):
    c=P[f].mean(0); w=H.W[f].sum(0); b=H.bones[int(w.argmax())]['name']
    col='lightgray'
    if any(k in b for k in ('spine','clavicle','breast','shoulder','root','pelvis')): col='red'
    if 'arm' in b: col='blue'
    if any(k in b for k in ('wrist','finger','meta')): col='green'
    if 'leg' in b: col='orange'
    if any(k in b for k in ('foot','toe')): col='purple'
    if 'neck' in b: col='black'
    q=[(float(H.UV[i][0]*1600),float((1-H.UV[i][1])*1600)) for i in u]; d.polygon(q,outline=col)
im.save(R+'uv.png')
