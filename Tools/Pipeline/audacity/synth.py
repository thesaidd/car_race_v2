"""Synthesises all placeholder sounds. Loops are built with circular (FFT) filters and whole engine cycles, so they repeat without a seam.
Run: python3 synth.py <out dir>"""
import numpy as np, os, sys, wave
SR = 48000; OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True); R = np.random.default_rng(7)
def write(n, x, folder):
    x = np.asarray(x); x = x-x.mean(0); x = x/np.max(np.abs(x))*.8; os.makedirs(os.path.join(OUT, folder), exist_ok=True); w = wave.open(os.path.join(OUT, folder, n+'.wav'), 'wb'); w.setnchannels(1 if x.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
def filt(x, f):
    X = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1/SR); return np.fft.irfft(X*f(q), len(x))
def band(lo, hi, o=2): return lambda f: 1/np.sqrt(1+(lo/np.maximum(f, 1e-3))**(2*o))/np.sqrt(1+(f/hi)**(2*o))
def res(fc, q, g): return lambda f: g/np.sqrt((1-(f/fc)**2)**2+(f/fc/q)**2)
def nz(n): return R.standard_normal(n)
def T(sec): return np.arange(int(sec*SR))/SR
def lfo(n, k, ph=0): return np.sin(2*np.pi*k*np.arange(n)/n+ph)
def engine(name, cyl, rpm, load, growl, bright):
    cyc = 120/rpm; k = max(8, int(round(2.2/cyc))); n = int(round(k*cyc*SR)); t = np.arange(n)/n*k; amp = 1+.16*growl*R.standard_normal(cyl); off = .012*growl*R.standard_normal(cyl); x = np.zeros(n)
    for c in range(cyl):
        p = (t-(c+off[c])/cyl) % 1.0; w = .42/cyl; x += amp[c]*np.where(p < w, np.sin(np.pi*p/w)**2, 0)*(1+.06*nz(n)*load); q = (p-w*1.1) % 1.; x -= .5*amp[c]*np.where(q < w*1.6, np.sin(np.pi*q/(w*1.6))**2, 0)
    f = lambda q: .25+res(95*(1+.2*(12/cyl-1)), 2.2, 1.0)(q)+res(240, 2.6, .8)(q)+res(620*bright, 2.4, .55*load)(q)+res(1500*bright, 2.6, .30*load)(q)+res(3100*bright, 3, .13*load)(q)
    x = filt(x, lambda q: f(q)*band(28, 7000*bright, 2)(q)); nn = filt(nz(n), band(300, 3800*bright, 1)); env = filt(np.abs(x), band(0.001, 90, 1)); x = x/np.std(x)+(.10+.18*load)*nn/np.std(nn)*(env/np.mean(env)); x = np.tanh(x*(.55+.5*growl*load)); write(name, x, 'Engine')
for car, cyl, g, b, hi in (('poyraz', 6, .45, 1., 6200), ('lodos', 4, .8, 1.08, 6600), ('karayel', 12, .25, 1.25, 7400)):
    engine(car+'_idle', cyl, 950, .25, g+.3, b*.8); engine(car+'_low', cyl, 2600, .7, g, b*.95); engine(car+'_high', cyl, hi, 1., g*.7, b*1.15)
n = 2*SR; t = np.arange(n)/SR; x = sum(np.sin(2*np.pi*f*t+.6*np.sin(2*np.pi*3*t)) for f in (6200, 6204, 9300))+1.4*filt(nz(n), band(3500, 9000, 3))*2; write('turbo_loop', x, 'Engine'); t = T(.55); write('turbo_blowoff', filt(nz(len(t)), band(900, 6000, 2))*np.exp(-t*7)*(1+.7*np.sin(2*np.pi*(38-20*t)*t)), 'Engine'); t = T(.28); write('exhaust_pop', np.tanh(filt(nz(len(t)), band(70, 1800, 1))*np.exp(-t*24)*6), 'Engine')
n = 3*SR; x = filt(nz(n), band(60, 700, 1))+.35*filt(nz(n), band(1200, 5000, 1)); write('tire_roll_loop', x*(1+.1*lfo(n, 7)), 'Tires'); x = filt(nz(n), band(1800, 9500, 1)); write('tire_wet_loop', x, 'Tires')
n = 2*SR; t = np.arange(n)/SR; vib = .5*lfo(n, 11)+.35*lfo(n, 17, 1); ph = 2*np.pi*(820*t+(.9*vib)); x = sum(np.sin(ph*h+h)/h**1.1 for h in (1, 2, 3, 4)); x = x*(1+.3*lfo(n, 23))+2.2*filt(nz(n), res(900, 5, 1))/3+1.2*filt(nz(n), band(600, 3200, 1)); write('tire_skid_loop', np.tanh(x*.7), 'Tires')
t = T(.9); write('nitro_start', filt(nz(len(t)), band(300, 7000, 1))*(1-np.exp(-t*40))*np.exp(-t*2.6)+.6*np.sin(2*np.pi*(70*t+60*t*t))*np.exp(-t*4), 'Nitro'); n = 2*SR; x = filt(nz(n), band(250, 5200, 1))+.8*filt(nz(n), res(170, 4, 1)); write('nitro_loop', x*(1+.18*lfo(n, 31)), 'Nitro')
for nme, d, lo, hi, ring in (('impact_light', .35, 200, 5000, (1450, 2310)), ('impact_heavy', .9, 45, 3500, (310, 742, 1180)), ('impact_scrape', 1.0, 900, 7000, (2100, 3300))): t = T(d); e = np.exp(-t*(9 if 'scrape' not in nme else 2.6)/d*.6); write(nme, np.tanh((filt(nz(len(t)), band(lo, hi, 1))*3*np.exp(-t*14/d*(.35 if 'scrape' in nme else 1))+sum(np.sin(2*np.pi*f*t+f)*np.exp(-t*(11+i*4))*.5 for i, f in enumerate(ring)))*e), 'Impacts')
n = 6*SR
def drops(n, k, lo, hi):
    x = np.zeros(n); 
    for p in R.integers(0, n, k): L = int(R.uniform(.004, .02)*SR); f = R.uniform(lo, hi); tt = np.arange(L)/SR; s = np.sin(2*np.pi*f*tt)*np.exp(-tt*R.uniform(200, 600))*R.uniform(.1, 1)**2; ii = (p+np.arange(L)) % n; x[ii] += s
    return x
def st(a, b): a = a/np.std(a); b = b/np.std(b); return np.stack([a*.8+b*.2, a*.2+b*.8], 1)
rain = lambda: filt(nz(n), band(700, 11000, 1))/1.4+3*drops(n, 2600, 1500, 7000); write('rain_loop', st(rain(), rain()), 'Ambience'); roof = lambda: filt(nz(n), band(150, 2400, 1))+4*drops(n, 1500, 300, 1400); write('rain_roof_loop', st(roof(), roof()), 'Ambience')
tun = lambda: filt(nz(n), lambda f: band(30, 420, 1)(f)+res(74, 9, .5)(f)+res(148, 9, .3)(f))+.12*np.sin(2*np.pi*100*np.arange(n)/SR); write('tunnel_loop', st(tun(), tun()), 'Ambience')
def city():
    x = filt(nz(n), band(40, 650, 1))*(1+.35*lfo(n, 1, R.uniform(0, 6))+.2*lfo(n, 3)); 
    for _ in range(3): c = R.uniform(0, n); d = np.minimum((np.arange(n)-c) % n, (c-np.arange(n)) % n)/SR; x += 1.2*filt(nz(n), band(200, 1700, 1))*np.exp(-(d/.8)**2)
    return x
write('city_loop', st(city(), city()), 'Ambience'); gar = lambda: .7*filt(nz(n), band(50, 240, 1))+.10*sum(np.sin(2*np.pi*f*np.arange(n)/SR)/i for i, f in enumerate((100, 200, 300, 600), 1))+.5*drops(n, 9, 500, 1200); write('garage_loop', st(gar(), gar()), 'Ambience')
n = 4*SR; s = np.arange(n)/n; fq = 640+430*(.5-.5*np.cos(2*np.pi*s)); ph = 2*np.pi*np.cumsum(fq)/SR; ph *= np.round(ph[-1]/2/np.pi)*2*np.pi/ph[-1]; write('siren_wail_loop', np.tanh(1.8*(np.sin(ph)+.35*np.sin(2*ph)+.2*np.sin(3*ph))), 'Police'); n = 2*SR; s = np.arange(n)/n; fq = 640+430*np.abs(2*((s*8) % 1)-1); ph = 2*np.pi*np.cumsum(fq)/SR; ph *= np.round(ph[-1]/2/np.pi)*2*np.pi/ph[-1]; write('siren_yelp_loop', np.tanh(1.8*(np.sin(ph)+.35*np.sin(2*ph))), 'Police')
def tone(n, seq, dec=9):
    x = np.zeros(int((max(s+d for _, s, d in seq)+.05)*SR))
    for f, s, d in seq: t = T(d); a = int(s*SR); x[a:a+len(t)] += (np.sin(2*np.pi*f*t)+.3*np.sin(4*np.pi*f*t))*np.exp(-t*dec)*np.minimum(1, t*400)*np.minimum(1, (d-t)*200)
    write(n, x, 'UI')
tone('ui_move', [(900, 0, .05)], 40); tone('ui_confirm', [(660, 0, .10), (990, .06, .22)], 14); tone('ui_back', [(620, 0, .08), (420, .05, .16)], 18); tone('ui_error', [(220, 0, .12), (196, .11, .24)], 9); tone('ui_count', [(520, 0, .28)], 7); tone('ui_go', [(1040, 0, .7)], 4); tone('ui_checkpoint', [(784, 0, .12), (1175, .07, .3)], 10); tone('ui_reward', [(523, 0, .2), (659, .09, .2), (784, .18, .2), (1047, .27, .55)], 6)
print(sum(len(f) for _, _, f in os.walk(OUT)), 'wav files')
