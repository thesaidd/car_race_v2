"""python uret.py [araç...] — seçilen araçları (yoksa hepsini) üretir, öbürlerini önbellekten alıp tek dosyada birleştirir"""
import sys, os, pickle, importlib, time
B = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, B); HEP = ['pikap', 'kamyon', 'genis', 'rotatif', 'loder', 'traktor', 'atv', 'buzcu', 'ratrak', 'tren', 'sedan', 'suv', 'van']
ONB = os.environ.get('ARAC_ONBELLEK', os.path.join(B, '.onbellek')); HEDEF = os.environ.get('ARAC_HEDEF', os.path.join(B, '../../src/assets/arac/arac.bin')); YER = {'genis': 'agir', 'kamyon': 'agir', 'rotatif': 'agir', 'sedan': 'binek', 'suv': 'binek', 'van': 'binek'}
def yap(ad):
    t = time.time(); import paket; m = importlib.import_module(YER.get(ad, ad)); A = getattr(m, ad)(); s = time.time() - t; q = paket.paketle(A); os.makedirs(ONB, exist_ok=True); pickle.dump(q, open(os.path.join(ONB, ad + '.pkl'), 'wb')); return f'{ad}: model {s:.1f} sn'
if __name__ == '__main__':
    import multiprocessing as mp; sec = list(sys.argv[1:] or HEP); sec += [a for a in HEP if a not in sec and not os.path.exists(os.path.join(ONB, a + '.pkl'))]  # önbellekte olmayan araç dosyadan düşmesin
    if len(sec) == 1: print(yap(sec[0]))
    else:
        with mp.get_context('spawn').Pool(min(3, len(sec))) as p: [print(x, flush=True) for x in p.imap_unordered(yap, sec)]
    import paket; P = {a: pickle.load(open(os.path.join(ONB, a + '.pkl'), 'rb')) for a in HEP + ['dene'] if os.path.exists(os.path.join(ONB, a + '.pkl'))}; paket.birlestir(P, HEDEF); print('toplam', len(P), 'araç', os.path.getsize(HEDEF) // 1024, 'KB')
