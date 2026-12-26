"""Generates every texture as named layers. krita_build.py turns the layers into .kra files and exports the PNGs.
Run: python3 textures.py <layer dir>"""
import numpy as np, os, sys, json, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from concurrent.futures import ProcessPoolExecutor
OUT = sys.argv[1] if len(sys.argv) > 1 else 'layers'
BEBAS = '/usr/share/fonts/truetype/bebas-neue/BebasNeue-Regular.otf'
import glob
BEBAS = (glob.glob('/usr/share/fonts/**/BebasNeue*Bold*', recursive=True)+glob.glob('/usr/share/fonts/**/BebasNeue*Regular*', recursive=True)+glob.glob('/usr/share/fonts/**/*[Bb]ebas*', recursive=True))[0]
ROBOTO = (glob.glob('/usr/share/fonts/**/Roboto-Bold.ttf', recursive=True)+['/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'])[0]
def F(s, f=None): return ImageFont.truetype(f or BEBAS, int(s))
def rng(s): return np.random.default_rng(s)
def noise(n, cell, seed, octaves=4, h=None):
    """Tileable value noise, 0..1"""
    h = h or n; r = rng(seed); out = np.zeros((h, n)); amp = 1; tot = 0
    for o in range(octaves):
        cx = max(1, cell*2**o); cy = max(1, int(cx*h/n)); g = r.random((cy, cx)); y = np.arange(h)/h*cy; x = np.arange(n)/n*cx; y0 = y.astype(int); x0 = x.astype(int); fy = (y-y0)[:, None]; fx = (x-x0)[None]; fy = fy*fy*(3-2*fy); fx = fx*fx*(3-2*fx); y1 = (y0+1) % cy; x1 = (x0+1) % cx
        out += amp*((g[y0][:, x0]*(1-fx)+g[y0][:, x1]*fx)*(1-fy)+(g[y1][:, x0]*(1-fx)+g[y1][:, x1]*fx)*fy); tot += amp; amp *= .5
    return out/tot
def rgba(rgb, a=255):
    rgb = np.clip(np.asarray(rgb, float), 0, 255); h, w = rgb.shape[:2]; o = np.zeros((h, w, 4), np.uint8); o[..., :3] = rgb if rgb.ndim == 3 else rgb[..., None]; o[..., 3] = np.clip(a, 0, 255) if np.ndim(a) else a; return o
def flat(w, h, c, a=255): o = np.zeros((h, w, 4), np.uint8); o[..., :3] = c; o[..., 3] = a; return o
def normal(h, s):
    """OpenGL (Y+) normal map from a tileable height field, the convention Unity expects."""
    dx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*s; dy = (np.roll(h, 1, 0)-np.roll(h, -1, 0))*s; l = np.sqrt(dx*dx+dy*dy+1); return rgba(np.stack([(-dx/l*.5+.5)*255, (-dy/l*.5+.5)*255, (1/l*.5+.5)*255], -1))
def mask(w, h, metal, ao, smooth):
    """HDRP mask map: R metallic, G occlusion, B detail, A smoothness. Stored as three layers plus the alpha."""
    o = np.zeros((h, w, 4), np.uint8); o[..., 0] = np.clip(metal, 0, 255); o[..., 1] = np.clip(ao, 0, 255); o[..., 3] = np.clip(smooth, 0, 255); return o
def img(w, h): return Image.new('RGBA', (w, h), (0, 0, 0, 0))
def A(i): return np.array(i)
def save(name, folder, layers, srgb=True):
    d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True); meta = []
    for i, (n, a) in enumerate(layers):
        a = A(a) if isinstance(a, Image.Image) else a; h, w = a.shape[:2]; b = a[..., [2, 1, 0, 3]].astype(np.uint8); b.tofile(os.path.join(d, f'{i}.bgra')); meta.append(n)
    json.dump({'name': name, 'folder': folder, 'w': int(w), 'h': int(h), 'layers': meta, 'srgb': srgb}, open(os.path.join(d, 'meta.json'), 'w'))

def asphalt():
    n = 2048; fine = rng(1).random((n, n)); g = noise(n, 256, 2, 3); big = noise(n, 4, 3, 5); patch = noise(n, 3, 9, 3)
    crack = np.abs(noise(n, 7, 4, 5)-.5); cr = np.clip(1-crack*130, 0, 1)*(noise(n, 3, 5, 2) > .52); pud = np.clip((noise(n, 5, 6, 4)-.56)*9, 0, 1); pud = pud*pud*(3-2*pud)
    base = 40+18*(g-.5)*2+14*(fine-.5)*2; save('Road_Albedo', 'Surfaces', [('Base asphalt', rgba(np.stack([base, base*1.01, base*1.05], -1))), ('Large stains', rgba(np.zeros((n, n)), np.clip((big-.5)*260, 0, 90))), ('Repair patches', rgba(np.full((n, n), 22.), (patch > .66)*110)), ('Cracks', rgba(np.full((n, n), 10.), cr*190)), ('Wet darkening', rgba(np.full((n, n), 12.), pud*120))])
    h = (fine*.45+g*.8)*(1-pud*.97)-cr*1.2*(1-pud); save('Road_Normal', 'Surfaces', [('Normal', normal(h, .55))], False)
    save('Road_Mask', 'Surfaces', [('Metal-AO-Smoothness', mask(n, n, 0, 255-cr*120, 92+38*(big-.5)*2+pud*150-fine*22))], False); save('Road_Puddles', 'Masks', [('Dry', flat(n//2, n//2, 0)), ('Puddle mask', rgba(np.full((n//2, n//2), 255.), pud[::2, ::2]*255))], False); wet = np.clip((big*.6+pud)*255, 0, 255)[::2, ::2]; save('Road_WetMask', 'Masks', [('Dry', flat(n//2, n//2, 0)), ('Wet film', rgba(np.full((n//2, n//2), 255.), wet))], False)

def ground():
    n = 1024; f = rng(11).random((n, n)); g = noise(n, 16, 12, 4); k = 8; s = n//k; y, x = np.mgrid[0:n, 0:n]; row = y//(s); xo = (x+(row % 2)*(s//2)) % n; e = np.minimum(np.minimum(xo % s, s-1-xo % s), np.minimum(y % s, s-1-y % s)); joint = np.clip(1-e/2.5, 0, 1); tone = rng(13).random((k, k+1))[row, xo//s]; b = 92+tone*20+16*(g-.5)*2+9*(f-.5)*2
    save('Sidewalk_Albedo', 'Surfaces', [('Slabs', rgba(np.stack([b*1.02, b, b*.97], -1))), ('Joints', rgba(np.full((n, n), 30.), joint*200)), ('Dirt', rgba(np.full((n, n), 25.), np.clip((noise(n, 4, 14, 4)-.5)*300, 0, 80)))]); save('Sidewalk_Normal', 'Surfaces', [('Normal', normal(f*.25+g*.5-joint*2+tone*.4, .8))], False); save('Sidewalk_Mask', 'Surfaces', [('Metal-AO-Smoothness', mask(n, n, 0, 255-joint*150, 105+50*(g-.5)*2-joint*60))], False)
    b = 105+30*(g-.5)*2+12*(f-.5)*2; seam = np.clip(1-np.minimum(x % 512, 511-x % 512)/2., 0, 1); st = np.clip((noise(n, 24, 15, 3)*.6+noise(n, 3, 16, 3)*.4-.48)*420, 0, 110)*(.4+.6*y/n)
    save('Concrete_Albedo', 'Surfaces', [('Concrete', rgba(np.stack([b, b*.985, b*.96], -1))), ('Panel seams', rgba(np.full((n, n), 40.), seam*170)), ('Water streaks', rgba(np.full((n, n), 30.), st))]); save('Concrete_Normal', 'Surfaces', [('Normal', normal(f*.2+g*1.1-seam*2, .7))], False); save('Concrete_Mask', 'Surfaces', [('Metal-AO-Smoothness', mask(n, n, 0, 255-seam*130, 70+60*(g-.5)*2+st*.4))], False)
    m = 512; bx, by = 64, 32; y, x = np.mgrid[0:m, 0:m]; row = y//by; xo = (x+(row % 2)*(bx//2)) % m; e = np.minimum(np.minimum(xo % bx, bx-1-xo % bx), np.minimum(y % by, by-1-y % by)); j = np.clip(1-e/2, 0, 1); t = rng(17).random((m//by, m//bx))[row, xo//bx]; b = 62+t*30+20*(noise(m, 32, 18, 3)-.5)
    save('Quay_Albedo', 'Surfaces', [('Stone blocks', rgba(np.stack([b, b*.96, b*.9], -1))), ('Mortar', rgba(np.full((m, m), 26.), j*220)), ('Algae', rgba(np.dstack([np.full((m, m), 26.), np.full((m, m), 38.), np.full((m, m), 24.)]), np.clip((noise(m, 5, 19, 4)-.45)*400, 0, 120)))]); save('Quay_Normal', 'Surfaces', [('Normal', normal(t*.8-j*2+rng(20).random((m, m))*.3, .9))], False)
    tx, ty = 64, 32; e = np.minimum(np.minimum(x % tx, tx-1-x % tx), np.minimum(y % ty, ty-1-y % ty)); j = np.clip(1-e/1.6, 0, 1); b = 168+10*rng(21).random((m//ty, m//tx))[y//ty, x//tx]; grime = np.clip(y/m*1.4-.5, 0, 1)*noise(m, 8, 22, 4)*230
    save('TunnelTile_Albedo', 'Surfaces', [('Tiles', rgba(np.stack([b*.97, b, b*.98], -1))), ('Grout', rgba(np.full((m, m), 70.), j*230)), ('Traffic grime', rgba(np.full((m, m), 25.), grime)), ('Warning band', rgba(np.dstack([np.full((m, m), 190.), np.full((m, m), 120.), np.full((m, m), 10.)]), ((y > 418) & (y < 440))*170))]); save('TunnelTile_Normal', 'Surfaces', [('Normal', normal(-j*1.5, 1.))], False); save('TunnelTile_Mask', 'Surfaces', [('Metal-AO-Smoothness', mask(m, m, 0, 255-j*90, 205-j*120-grime*.5))], False)
    h = sum(np.sin(2*np.pi*(kx*x+ky*y)/m+p)/(abs(kx)+abs(ky)) for kx, ky, p in [(1, 2, .3), (3, -1, 1.2), (2, 5, 2.2), (-5, 3, .7), (7, 2, 3.), (4, -8, 1.9), (11, 5, .2), (-9, 10, 2.7)]); save('Water_Normal', 'Surfaces', [('Waves', normal(h, 9.))], False)
    dr = np.zeros((m, m)); r = rng(23)
    for _ in range(90):
        cx, cy = r.integers(0, m, 2); R = r.uniform(8, 26); dx = (x-cx+m/2) % m-m/2; dy = (y-cy+m/2) % m-m/2; d = np.sqrt(dx*dx+dy*dy); dr += np.sin((d-R)*.9)*np.exp(-((d-R)/5)**2)*r.uniform(.4, 1)
    save('RainRipples_Normal', 'Surfaces', [('Ripples', normal(dr, 1.3))], False); fl = rng(24).random((m, m, 2)); q = fl-.5; save('CarPaint_FlakeNormal', 'Vehicles', [('Metallic flakes', rgba(np.dstack([127+q[..., 0]*38, 127+q[..., 1]*38, np.full((m, m), 250.)])))], False)
    pm = img(m, m); d = ImageDraw.Draw(pm); d.rectangle([0, 0, m, m], fill=(255, 0, 0, 255)); st = img(m, m); d = ImageDraw.Draw(st); d.rectangle([206, 0, 240, m], fill=(0, 255, 0, 255)); d.rectangle([272, 0, 306, m], fill=(0, 255, 0, 255)); save('CarPaint_Mask', 'Vehicles', [('R primary paint', pm), ('G stripe area', st), ('B dirt', rgba(np.dstack([np.zeros((m, m)), np.zeros((m, m)), np.full((m, m), 255.)]), np.clip((noise(m, 6, 25, 4)-.55)*400, 0, 160)))], False)

def facade(st):
    n = 2048; bay = 256; r = rng(100+st); wall = [(104, 92, 80), (78, 84, 92), (112, 104, 92), (30, 36, 44)][st]; f = rng(5+st).random((n, n)); g = noise(n, 8, 30+st, 5); b = 1+.16*(g-.5)*2+.08*(f-.5)
    base = rgba(np.stack([wall[k]*b for k in range(3)], -1)); al = img(n, n); da = ImageDraw.Draw(al); em = img(n, n); de = ImageDraw.Draw(em); H = np.zeros((n, n)); S = np.full((n, n), 70.); M = np.zeros((n, n)); fr = img(n, n); df = ImageDraw.Draw(fr)
    warm = [(255, 190, 112), (255, 214, 160), (255, 170, 88), (210, 226, 255), (255, 232, 196)]
    if st == 2:  # industrial cladding
        y, x = np.mgrid[0:n, 0:n]; rib = (np.sin(x/n*2*np.pi*64)*.5+.5); base = rgba(np.stack([(wall[k]*.75+22*rib)*b for k in range(3)], -1)); H += rib*2.2; S += 40; M += 0
        for i in range(8):
            if i % 2 == 0: 
                for yy in (300, 1324): 
                    da.rectangle([i*bay+20, yy, i*bay+236, yy+90], fill=(18, 22, 26, 255)); H[yy:yy+90, i*bay+20:i*bay+236] = -2; S[yy:yy+90, i*bay+20:i*bay+236] = 220
                    if r.random() < .4: c = warm[r.integers(0, 5)]; de.rectangle([i*bay+22, yy+2, i*bay+234, yy+88], fill=(*[int(v*.55) for v in c], 255))
    else:
        for fl in range(8):
            for i in range(8):
                x0, y0 = i*bay, fl*bay
                if st == 0: wx = [(x0+38, y0+56, x0+118, y0+196), (x0+138, y0+56, x0+218, y0+196)]
                elif st == 1: wx = [(x0+22, y0+44, x0+234, y0+184)]
                else: wx = [(x0+5, y0+8, x0+251, y0+214)]
                lit = r.random() < (.36 if st != 3 else .30); c = np.array(warm[r.integers(0, 5)])*(r.uniform(.25, 1)**1.5); cur = r.random() < .45
                for w in wx:
                    da.rectangle(w, fill=(14, 18, 24, 255)); H[w[1]:w[3], w[0]:w[2]] = -3; S[w[1]:w[3], w[0]:w[2]] = 238; df.rectangle([w[0]-6, w[1]-6, w[2]+6, w[3]+6], outline=(38, 38, 40, 255) if st else (150, 142, 130, 255), width=7); df.line([((w[0]+w[2])//2, w[1]), ((w[0]+w[2])//2, w[3])], fill=(34, 34, 36, 255), width=5)
                    if st == 0: df.rectangle([w[0]-10, w[3]+6, w[2]+10, w[3]+16], fill=(150, 142, 128, 255))
                    if lit:
                        hh = w[3]-w[1]
                        for q in range(hh): t = q/hh; v = c*(1.0-.55*t); de.line([(w[0]+3, w[1]+q), (w[2]-3, w[1]+q)], fill=(int(v[0]), int(v[1]), int(v[2]), 255))
                        if cur: 
                            for cx in (w[0]+3, w[2]-int((w[2]-w[0])*.27)): de.rectangle([cx, w[1], cx+int((w[2]-w[0])*.25), w[3]], fill=(*[int(v) for v in c*.42], 255))
                        if r.random() < .5: q = r.integers(w[0]+10, w[2]-40); de.rectangle([int(q), w[3]-int(hh*.35), int(q)+30, w[3]], fill=(12, 10, 8, 255))
                        de.line([((w[0]+w[2])//2, w[1]), ((w[0]+w[2])//2, w[3])], fill=(0, 0, 0, 255), width=6)
                if st == 0 and (i+fl) % 3 == 0: df.rectangle([x0+26, y0+150, x0+230, y0+204], outline=(30, 30, 32, 255), width=5); [df.line([(x0+26+q*17, y0+150), (x0+26+q*17, y0+204)], fill=(30, 30, 32, 255), width=4) for q in range(1, 12)]
                if st == 1 and r.random() < .28: df.rectangle([x0+150, y0+196, x0+214, y0+236], fill=(150, 150, 148, 255)); df.ellipse([x0+160, y0+199, x0+194, y0+233], fill=(46, 46, 48, 255))
            if st == 1: df.rectangle([0, fl*bay+244, n, fl*bay+255], fill=(52, 56, 62, 255))
            if st == 3: df.rectangle([0, fl*bay+216, n, fl*bay+255], fill=(20, 24, 30, 255))
    streak = np.clip((noise(n, 48, 40+st, 2)*.5+noise(n, 5, 44+st, 3)*.5-.5)*420, 0, 70); gl = A(em.filter(ImageFilter.GaussianBlur(9))); gl[..., 3] = (gl[..., 3]*.35).astype(np.uint8)
    save(f'Facade{st}_Albedo', 'Facades', [('Wall', base), ('Rain streaks', rgba(np.full((n, n), 16.), streak)), ('Window glass', al), ('Frames and balconies', fr)]); save(f'Facade{st}_Emissive', 'Facades', [('Dark', flat(n, n, 0)), ('Glow', gl), ('Lit windows', em)])
    save(f'Facade{st}_Normal', 'Facades', [('Normal', normal(H[::2, ::2]+f[::2, ::2]*.2, .6))], False); save(f'Facade{st}_Mask', 'Facades', [('Metal-AO-Smoothness', mask(n//2, n//2, M[::2, ::2], 255, (S-f*20)[::2, ::2]))], False)

def glow_text(size, items, blur=10, strength=1.0):
    """Neon tube text: white-hot core, coloured tube and halo, on separate layers."""
    W, Hh = size; halo = img(W, Hh); tube = img(W, Hh); core = img(W, Hh)
    for fn in items: fn(ImageDraw.Draw(tube), 0); fn(ImageDraw.Draw(core), 1)
    a = A(tube.filter(ImageFilter.GaussianBlur(blur))).astype(float); b = A(tube.filter(ImageFilter.GaussianBlur(blur*3))).astype(float); h = np.zeros_like(a); al = np.clip(a[..., 3]*.75+b[..., 3]*.8, 0, 150); src = np.where(b[..., 3:4] > 0, b[..., :3], 0); h[..., :3] = src; h[..., 3] = al; return h.astype(np.uint8), A(tube), A(core)

COL = [(255, 40, 120), (40, 210, 255), (255, 170, 40), (120, 80, 255), (60, 255, 150), (255, 70, 50), (255, 225, 90), (90, 150, 255)]
def neon():
    W = 2048; it = []; words = ['KEBAPÇI', 'GECE KULÜBÜ', 'ECZANE 24', 'ÇAY EVİ', 'PLAKÇI', 'LASTİK OTO', 'OTEL MARTI', 'BALIK EVİ']; back = img(W, W); db = ImageDraw.Draw(back)
    def horiz(i):
        c = COL[i]; x0, y0 = i % 2*1024, (3-i//2)*256
        def f(d, core):
            col = (*((min(255, c[0]+170), min(255, c[1]+170), min(255, c[2]+170)) if core else c), 255); fo = F(178); w = d.textlength(words[i], font=fo); s = min(1, 880/w); fo = F(178*s); w = d.textlength(words[i], font=fo); d.text((x0+512-w/2, y0+128), words[i], font=fo, fill=(0, 0, 0, 0) if False else col, anchor='lm', stroke_width=0 if core else 3, stroke_fill=col); d.rounded_rectangle([x0+22, y0+20, x0+1002, y0+236], 34, outline=col, width=3 if core else 9)
        return f
    vw = ['OTEL', 'BAR', 'ÇORBA', 'KAFE', 'SİNEMA', 'DÖNER', 'PARK', 'MÜZİK']
    def vert(i):
        c = COL[(i+3) % 8]; x0, y0 = i*256, 1024
        def f(d, core):
            col = (*((min(255, c[0]+170), min(255, c[1]+170), min(255, c[2]+170)) if core else c), 255); t = vw[i]; st = 920/len(t); fs = min(210, st*1.05)
            for k, ch in enumerate(t): d.text((x0+128, y0+52+st*(k+.5)), ch, font=F(fs), fill=col, anchor='mm', stroke_width=0 if core else 3, stroke_fill=col)
            d.rounded_rectangle([x0+16, y0+18, x0+240, y0+1006], 30, outline=col, width=3 if core else 8)
        return f
    it = [horiz(i) for i in range(8)]+[vert(i) for i in range(8)]; h, t, c = glow_text((W, W), it)
    save('NeonAtlas_Emissive', 'Signs', [('Sign boxes', flat(W, W, (5, 5, 7))), ('Halo', h), ('Tube', t), ('Core', c)])

def boards():
    W = 2048; bg = img(W, W); d = ImageDraw.Draw(bg); tx = img(W, W); t = ImageDraw.Draw(tx); L = [('POYRAZ GT', 'Rüzgârı arkana al', (10, 30, 90), (40, 130, 230)), ('ANADOLU ÇAYI', 'Gece uzun, çay taze', (110, 14, 10), (230, 120, 30)), ('RADYO MERKEZ', '98.4 · Şehrin sesi', (60, 10, 90), (230, 40, 130)), ('LODOS LASTİK', 'Islakta da tutunur', (12, 12, 14), (240, 190, 20)), ('SAHAF GÜNLERİ', 'Kanal Boyu, 12-20 Mayıs', (10, 70, 60), (120, 220, 160)), ('KARAYEL V12', 'On iki silindir. Tek gece.', (20, 20, 24), (220, 30, 40)), ('SİNEMA YILDIZ', 'Açık hava · Her cuma', (14, 20, 60), (250, 210, 90)), ('MARTI HAVAYOLU', 'Şafakta kalkış', (20, 90, 150), (245, 160, 90))]
    for i, (a, b, c0, c1) in enumerate(L):
        x0, y0 = i % 2*1024, (3-i//2)*512
        for y in range(512): k = y/512; d.line([(x0, y0+y), (x0+1024, y0+y)], fill=(*[int(c0[q]*(1-k)+c1[q]*k*.8) for q in range(3)], 255))
        r = rng(200+i)
        for _ in range(7): cx, cy, R = r.uniform(x0+500, x0+1000), r.uniform(y0, y0+512), r.uniform(40, 190); lay = img(1024, 512); ImageDraw.Draw(lay).ellipse([cx-x0-R, cy-y0-R, cx-x0+R, cy-y0+R], fill=(*c1, 38)); bg.alpha_composite(lay, (x0, y0))
        fo = F(200); w = t.textlength(a, font=fo); s = min(1, 920/w); t.text((x0+52, y0+225), a, font=F(200*s), fill=(255, 255, 255, 255), anchor='lm'); t.text((x0+56, y0+365), b, font=F(58, ROBOTO), fill=(255, 240, 220, 255), anchor='lm'); t.rectangle([x0+56, y0+418, x0+260, y0+426], fill=(*c1, 255))
    save('BillboardAtlas', 'Signs', [('Backgrounds', bg), ('Text', tx)])
    fill = img(W, W); d = ImageDraw.Draw(fill); out = img(W, W); o = ImageDraw.Draw(out); sp = np.zeros((W, W)); words = ['GECE', 'MERKEZ', '34', 'RÜZGAR', 'HATTI', 'NEON', 'KARGA', 'DEFNE']
    for i, w in enumerate(words): x0, y0 = i % 2*1024, (3-i//2)*512; c = COL[(i*3+1) % 8]; fo = F(400 if len(w) < 6 else 290); o.text((x0+512, y0+256), w, font=fo, fill=(12, 12, 14, 235), anchor='mm', stroke_width=26, stroke_fill=(12, 12, 14, 235)); d.text((x0+505, y0+248), w, font=fo, fill=(*[int(v*.8) for v in c], 235), anchor='mm', stroke_width=5, stroke_fill=(235, 235, 230, 235))
    a = A(fill).astype(float); a[..., 3] *= .6+.4*noise(W, 32, 77, 3); save('GraffitiAtlas', 'Signs', [('Outline', out), ('Fill', a.astype(np.uint8))])
    g = flat(1024, 512, (14, 15, 18)); gi = img(1024, 512); d = ImageDraw.Draw(gi)
    for i, (w, c) in enumerate([('KATLI OTOPARK', (70, 160, 255)), ('ATÖLYE · 7/24', (255, 150, 40)), ('GİRİŞ', (90, 255, 150)), ('EV GARAJI', (255, 60, 110))]): y = (3-i)*128; d.text((512, y+68), w, font=F(112), fill=(*c, 255), anchor='mm'); d.rectangle([10, y+8, 1014, y+120], outline=(*c, 255), width=4)
    hl = A(gi.filter(ImageFilter.GaussianBlur(7))).copy(); hl[..., 3] = hl[..., 3]//2; save('GarageSigns', 'Signs', [('Panel', g), ('Halo', hl), ('Lettering', gi)])

def shops():
    W, H = 2048, 512; al = flat(W, H, (40, 38, 38)); a = Image.fromarray(al); d = ImageDraw.Draw(a); e = img(W, H); de = ImageDraw.Draw(e); r = rng(300); S = np.full((H, W), 90.); C = [(255, 205, 150), (190, 225, 255), (255, 170, 190), (255, 235, 200)]
    for i in range(4):
        x0 = i*512; d.rectangle([x0, 0, x0+511, 90], fill=(26+i*8, 24, 30, 255)); 
        if i == 2:
            for y in range(96, 500, 14): d.line([(x0+20, y), (x0+492, y)], fill=(92, 92, 96, 255), width=6); d.line([(x0+20, y+7), (x0+492, y+7)], fill=(52, 52, 56, 255), width=5)
            continue
        c = np.array(C[i])
        for y in range(104, 470): k = (y-104)/366; v = c*(1-.6*k)*.8; de.line([(x0+24, y), (x0+488, y)], fill=(*[int(q) for q in v], 255))
        for y in (230, 330): de.rectangle([x0+34, y, x0+330, y+8], fill=(20, 16, 14, 255))
        for y in (230, 330, 462):
            x = x0+40
            while x < x0+310: w, h = r.integers(12, 34), r.integers(20, 74); q = np.array(COL[r.integers(0, 8)])*.5+c*.25; de.rectangle([int(x), int(y-h), int(x+w), y], fill=(*[int(v) for v in q], 255)); x += w+r.integers(4, 16)
        for x in (24, 180, 340, 352, 480): de.rectangle([x0+x-4, 100, x0+x+4, 470], fill=(6, 6, 7, 255)); d.rectangle([x0+x-4, 100, x0+x+4, 470], fill=(50, 50, 54, 255))
        d.rectangle([x0+28, 104, x0+476, 466], fill=(16, 18, 22, 255)); S[104:466, x0+28:x0+476] = 235; de.rectangle([x0+20, 84, x0+492, 90], fill=(*[int(v) for v in c], 255))
    save('Shopfront_Albedo', 'Facades', [('Frames and shutters', a)]); save('Shopfront_Emissive', 'Facades', [('Dark', flat(W, H, 0)), ('Interiors', e)]); save('Shopfront_Mask', 'Facades', [('Metal-AO-Smoothness', mask(W, H, 0, 255, S))], False)
    n = 1024; em = img(n, n); de = ImageDraw.Draw(em); r = rng(310)
    for y in range(16):
        for x in range(32):
            if r.random() < .30: c = np.array([(255, 200, 130), (255, 225, 180), (190, 215, 255)][r.integers(0, 3)])*r.uniform(.25, 1); de.rectangle([x*32+7, y*64+16, x*32+25, y*64+46], fill=(*[int(v) for v in c], 255))
    save('Skyline_Emissive', 'Facades', [('Dark', flat(n, n, (1, 1, 2))), ('Windows', em)])
    m = 512; t = noise(m, 24, 50, 4); mk = rgba(np.full((m, m), 215.), np.clip((t*1.5-.22)*330, 0, 255)); save('RoadMarking', 'Markings', [('Worn paint', mk)])
    ch = img(1024, 512); d = ImageDraw.Draw(ch); d.rectangle([20, 20, 60, 490], fill=(230, 230, 225, 255)); d.polygon([(200, 60), (260, 200), (225, 200), (225, 470), (175, 470), (175, 200), (140, 200)], fill=(230, 230, 225, 255)); d.polygon([(420, 60), (470, 180), (438, 180), (438, 300), (560, 300), (560, 260), (640, 325), (560, 390), (560, 350), (438, 350), (438, 470), (398, 470), (398, 180), (370, 180)], fill=(230, 230, 225, 255)); [d.rectangle([700, 60+i*70, 1000, 95+i*70], fill=(230, 230, 225, 255)) for i in range(6)]; save('RoadMarkingSheet', 'Markings', [('Arrows and bars', ch)])

def signs():
    s = 256
    def mk(n, f): i = img(s, s); f(ImageDraw.Draw(i)); return n, i
    W = (240, 240, 236, 255); R = (190, 14, 20, 255); K = (16, 16, 18, 255); Bl = (14, 60, 160, 255)
    save('SignCurve', 'Signs', [mk('Board', lambda d: d.rectangle([0, 0, s, s], fill=R)), mk('Chevrons', lambda d: [d.polygon([(18+q, 20), (62+q, 20), (112+q, 128), (62+q, 236), (18+q, 236), (68+q, 128)], fill=W) for q in (0, 110)])])
    save('SignNoEntry', 'Signs', [mk('Disc', lambda d: (d.rectangle([0, 0, s, s], fill=R), d.ellipse([4, 4, 252, 252], outline=W, width=8))), mk('Bar', lambda d: d.rectangle([42, 106, 214, 150], fill=W))])
    save('SignParking', 'Signs', [mk('Board', lambda d: (d.rectangle([0, 0, s, s], fill=Bl), d.rounded_rectangle([8, 8, 248, 248], 20, outline=W, width=7))), mk('Letter', lambda d: d.text((128, 136), 'P', font=F(230), fill=W, anchor='mm'))])
    save('SignTunnel', 'Signs', [mk('Board', lambda d: (d.rectangle([0, 0, s, s], fill=Bl), d.rounded_rectangle([8, 8, 248, 248], 20, outline=W, width=7))), mk('Portal', lambda d: (d.pieslice([48, 60, 208, 220], 180, 360, fill=W), d.rectangle([48, 138, 208, 206], fill=W), d.polygon([(100, 206), (156, 206), (140, 110), (116, 110)], fill=K)))])
    t = img(256, 256); d = ImageDraw.Draw(t); [d.ellipse([x+8, 72, x+76, 140], fill=c) for x, c in ((0, (255, 30, 20, 255)), (86, (255, 170, 20, 255)), (172, (30, 255, 130, 255)))]; dots = img(256, 256); q = ImageDraw.Draw(dots); [q.ellipse([x, y, x+3, y+3], fill=(0, 0, 0, 90)) for x in range(0, 256, 7) for y in range(0, 256, 7)]; save('TrafficLightLens', 'Signs', [('Lenses', t), ('LED dots', dots)])
    p = img(512, 128); d = ImageDraw.Draw(p); d.rounded_rectangle([0, 0, 511, 127], 12, fill=(235, 235, 230, 255)); d.rectangle([0, 0, 52, 127], fill=(14, 50, 150, 255)); d.text((282, 70), '34 GH 001', font=F(112), fill=K, anchor='mm'); d.text((26, 100), 'TR', font=F(38), fill=W, anchor='mm'); save('Plate', 'Vehicles', [('Plate', p)])

def dash():
    s = 1024
    def gauge(name, mx, step, div, red, unit):
        face = img(s, s); d = ImageDraw.Draw(face); d.ellipse([0, 0, s-1, s-1], fill=(6, 7, 9, 255)); tk = img(s, s); t = ImageDraw.Draw(tk); arc = img(s, s); q = ImageDraw.Draw(arc); ang = lambda v: math.radians(225-270*v/mx)
        q.arc([60, 60, s-60, s-60], 135, 405, fill=(60, 66, 76, 255), width=8)
        if red: q.arc([60, 60, s-60, s-60], 135+270*red/mx, 405, fill=(255, 40, 25, 255), width=22)
        v = 0
        while v <= mx+1e-6:
            a = ang(v); big = abs(v/step-round(v/step)) < 1e-6; r0 = 452; r1 = 392 if big else 424; c = (255, 70, 50, 255) if red and v >= red else (235, 240, 245, 255); t.line([(512+r0*math.cos(a), 512-r0*math.sin(a)), (512+r1*math.cos(a), 512-r1*math.sin(a))], fill=c, width=13 if big else 6)
            if big: t.text((512+318*math.cos(a), 512-318*math.sin(a)), str(int(round(v))), font=F(98 if mx < 50 else 78), fill=c, anchor='mm')
            v += step/div
        t.text((512, 690), unit, font=F(64), fill=(150, 170, 190, 255), anchor='mm'); save(name, 'Dashboard', [('Face', face), ('Arc', arc), ('Ticks and numbers', tk)])
    gauge('GaugeSpeed', 360, 40, 4, None, 'km/sa'); gauge('GaugeRpm', 9, 1, 4, 7.5, 'x1000 d/dk')
    dg = img(2048, 160); d = ImageDraw.Draw(dg); [d.text((i*128+64, 84), c, font=F(176), fill=(255, 255, 255, 255), anchor='mm') for i, c in enumerate('0123456789RN-')]; save('Digits', 'Dashboard', [('Background', flat(2048, 160, 0)), ('Digits', dg)])
    ic = img(1024, 128); d = ImageDraw.Draw(ic); c0, c1, c2, c3 = (255, 140, 20, 255), (255, 40, 30, 255), (60, 255, 120, 255), (60, 140, 255, 255)
    d.rounded_rectangle([20, 44, 92, 92], 8, outline=c0, width=9); d.rectangle([40, 30, 72, 44], fill=c0); d.text((192, 66), 'ABS', font=F(70), fill=c0, anchor='mm'); d.ellipse([140, 14, 244, 118], outline=c0, width=7); d.text((320, 66), 'TC', font=F(80), fill=c0, anchor='mm'); d.ellipse([268, 14, 372, 118], outline=c0, width=7); d.ellipse([400, 14, 496, 110], outline=c1, width=9); d.text((448, 64), 'P', font=F(80), fill=c1, anchor='mm'); d.polygon([(576, 16), (632, 112), (520, 112)], outline=c1, width=9); d.text((576, 80), '!', font=F(64), fill=c1, anchor='mm'); d.pieslice([650, 24, 740, 104], 270, 90, fill=c3); [d.line([(650-0, 34+k*18), (690, 34+k*18)], fill=c3, width=7) for k in range(4)]; d.polygon([(780, 64), (830, 20), (830, 46), (880, 46), (880, 82), (830, 82), (830, 108)], fill=c2); d.polygon([(1012, 64), (962, 20), (962, 46), (912, 46), (912, 82), (962, 82), (962, 108)], fill=c2); save('WarningLights', 'Dashboard', [('Background', flat(1024, 128, 0)), ('Icons', ic)])
    sc = img(1024, 550); d = ImageDraw.Draw(sc); [d.line([(0, y), (1024, y)], fill=(6, int(16+y*.05), int(30+y*.08), 255)) for y in range(550)]; gr = img(1024, 550); q = ImageDraw.Draw(gr); q.text((40, 34), 'GECE HATTI', font=F(70), fill=(120, 215, 255, 255)); q.text((40, 480), 'NİTRO', font=F(54), fill=(120, 215, 255, 255)); q.rectangle([180, 478, 984, 522], outline=(60, 110, 150, 255), width=4); [q.line([(560+k*52, 120), (560+k*52, 430)], fill=(24, 60, 84, 255), width=2) for k in range(9)]; [q.line([(560, 120+k*52), (976, 120+k*52)], fill=(24, 60, 84, 255), width=2) for k in range(7)]; q.line([(580, 410), (640, 330), (720, 350), (800, 220), (880, 250), (960, 150)], fill=(255, 90, 60, 255), width=9); q.text((40, 150), 'Vites', font=F(48, ROBOTO), fill=(110, 150, 175, 255)); save('CenterScreen', 'Dashboard', [('Background', sc), ('Interface', gr)])

def fx():
    n = 256; y, x = np.mgrid[0:n, 0:n]; d = np.sqrt((x-127.5)**2+(y-127.5)**2)/127.5; puff = np.clip(1-d, 0, 1)**1.3*(.35+.9*noise(n, 4, 61, 5)); save('Smoke', 'Effects', [('Puff', rgba(np.full((n, n), 255.), puff*255))]); save('Glow', 'Effects', [('Soft disc', rgba(np.full((n, n), 255.), np.clip(1-d, 0, 1)**2.2*255))]); s = np.exp(-((x-127.5)/9)**2)*np.clip(1-np.abs(y-127.5)/125, 0, 1); save('Streak', 'Effects', [('Streak', rgba(np.full((n, n), 255.), s*255))])
    t = np.clip((np.cos((x/n-.5)*np.pi)**.35)*(.55+.6*rng(62).random((n, n)))*(.6+.6*(np.sin(x/n*np.pi*8) > -.55)), 0, 1); save('SkidMark', 'Effects', [('Rubber', rgba(np.full((n, n), 8.), t*225))]); m = 64; q = img(m, m); ImageDraw.Draw(q).rounded_rectangle([1, 1, 62, 62], 14, fill=(10, 13, 20, 225), outline=(90, 120, 160, 110), width=2); save('Panel', 'UI', [('Panel 9-slice', q)]); q = img(m, m); ImageDraw.Draw(q).polygon([(32, 4), (56, 58), (32, 46), (8, 58)], fill=(255, 255, 255, 255)); save('MapArrow', 'UI', [('Arrow', q)])
    r = img(512, 512); dd = ImageDraw.Draw(r); g = rng(63); [dd.ellipse([a, b, a+c, b+c*1.25], fill=(255, 255, 255, int(g.integers(60, 200)))) for a, b, c in zip(g.integers(0, 500, 160), g.integers(0, 500, 160), g.integers(2, 11, 160))]; save('GlassDrops', 'Effects', [('Drops', r)])

JOBS = [(asphalt, ()), (ground, ()), (facade, (0,)), (facade, (1,)), (facade, (2,)), (facade, (3,)), (neon, ()), (boards, ()), (shops, ()), (signs, ()), (dash, ()), (fx, ())]
def go(i): f, a = JOBS[i]; f(*a); return i
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    with ProcessPoolExecutor(4) as p: list(p.map(go, range(len(JOBS))))
    print(len(os.listdir(OUT)), 'texture layer sets')
