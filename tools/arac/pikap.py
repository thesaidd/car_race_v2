"""Çift kabinli kar pikabı"""
from kit import *; from parca import *; from paket import Arac
W = .965; TZ = 1.55
def _govde(x, y, z):                          # alt gövde bombesi
    a = np.abs(x) / W; k = 1 - .045 * np.clip((.98 - y) / .52, 0, 1) ** 2 - .026 * ara(1.10, 1.25, y) - .011 * np.exp(-((y - .78) / .075) ** 2) * ara(-2.5, -2.2, z) * (1 - ara(1.9, 2.2, z))
    t = np.clip((z - 1.9) / .62, 0, 1); k = k - .085 * t ** 2.4 * a ** 2; k = k - .018 * np.clip((-2.2 - z) / .4, 0, 1) ** 2
    on = np.clip((z - 2.05) / .45, 0, 1); zz = z - .135 * a ** 3.2 * on
    kap = ara(1.0, 1.06, z) * ara(1.0, 1.10, y); yy = y + kap * (.020 * (1 - a ** 2) + .016 * ara(.50, .43, np.abs(x)) * (1 - .6 * ara(2.0, 2.45, z)))
    return x * k, yy, zz
def _kabin(x, y, z):                          # cam bölgesi: yukarı doğru daralma ve bombe
    t = np.clip((y - 1.20) / .70, 0, 1.1); a = np.abs(x) / .93; k = 1 - .150 * t - .035 * t ** 2; on = ara(.0, .5, z)
    return x * k, y + .022 * (1 - a ** 2) * ara(1.5, 1.88, y), z + (.055 * on * (1 - a ** 2) - .03 * ara(-.5, -.9, z) * (1 - a ** 2))
def pikap():
    A = Arac('pikap'); Tk = (TZ, -TZ)
    A.dugum('kol', (0, .40, 2.46)); A.dugum('bicak', (0, 0, 3.25)); A.dugum('direksiyon', (.42, 1.115, .33), (.42, 0, 0), 'govde'); A.dugum('sil1', (.62, 1.245, 1.045), (-.66, 0, 0), 'govde'); A.dugum('sil2', (-.10, 1.262, 1.09), (-.66, 0, 0), 'govde')
    # ---- ana gövde (kaput + kapılar)
    alt = cok([(-.925, .50), (-.925, 1.265, .03), (.99, 1.235, .02), (1.02, 1.215), (2.26, 1.115, .10), (2.47, 1.045, .09), (2.505, .84, .05), (2.49, .66, .03), (2.30, .52), (1.0, .47), (-.80, .47)])
    G0 = ekstr(alt, -W, W, 'x', 'govde').pah(.045, 4, 40, prof=.6).bol((.085, .06, .075)); G0 = bol_da(G0, 'x', (-.50, -.43, .43, .50)); dis = G0.buk(_govde)
    ust = cok([(-.90, 1.17), (-.915, 1.30), (-.86, 1.78, .08), (-.70, 1.885, .12), (.12, 1.900, .5), (.315, 1.845, .10), (1.055, 1.19), (1.03, 1.17)]); D = .93
    K0 = ekstr(ust, -D, D, 'x', 'govde').pah(.055, 4, 35, prof=.55).bol((.11, .075, .09)); kab = K0.buk(_kabin)
    dis = dis.birles(kab)
    # kabin içi boşluğu
    ic_ust = ekstr(ust.buffer(-.05), -D + .05, D - .05, 'x', 'doseme2').bol((.15, .12, .15)).buk(_kabin); ic_alt = kup(-.875, .875, .56, 1.30, -.865, .93, .03, 1, 'doseme')
    ic = ic_ust.birles(ic_alt); ic_cam = ekstr(ust.buffer(-.011), -D + .011, D - .011, 'x', 'cam').pah(.045, 3, 35).bol((.11, .075, .09)).buk(_kabin)
    # pencereler (yan: z,y — ön/arka: x,y)
    on_p = cok([(.86, 1.285, .03), (.335, 1.765, .05), (-.055, 1.785, .035), (-.055, 1.285, .03)]); ar_p = cok([(-.150, 1.285, .03), (-.150, 1.785, .035), (-.64, 1.765, .06), (-.755, 1.60, .08), (-.775, 1.285, .03)]); yan_p = unary_union([on_p, ar_p])
    cam_o = cok([(-.765, 1.265, .05), (-.655, 1.795, .07), (.655, 1.795, .07), (.765, 1.265, .05)]); cam_a = cok([(-.62, 1.33, .05), (-.55, 1.755, .06), (.55, 1.755, .06), (.62, 1.33, .05)])
    kes_y = ekstr(yan_p, .55, 1.3, 'x', 'siyah').cift(); kes_o = ekstr(cam_o, .2, 1.4, 'z', 'siyah'); kes_a = ekstr(cam_a, -1.3, -.6, 'z', 'siyah')
    # çamurluk oyukları
    dav = lambda z: cok([(z - .52, .20), (z - .505, .62, .10), (z - .33, .915, .16), (z + .33, .915, .16), (z + .505, .62, .10), (z + .52, .20)])
    oyuk = ekstr(dav(TZ), .50, 1.3, 'x', 'astar').cift(); motor = kup(-.47, .47, .3, .8, 1.02, 2.3, 0, 1, 'astar')
    g = dis.kes(ic, kes_y, kes_o, kes_a).kes(oyuk).kes(motor)
    # panel aralıkları: yalnız dış yüzeyden 14 mm derin
    ic14 = G0.buk(lambda x, y, z: (x * .985, 1 + (y - 1) * .97, z * .994)).buk(_govde).birles(ekstr(ust.buffer(-.014), -D + .014, D - .014, 'x', 'derz').bol((.2, .12, .15)).buk(_kabin))
    kapi1 = [(.955, .575), (.955, 1.19), (.945, 1.235), (.372, 1.795), (.30, 1.835), (-.102, 1.845), (-.102, .575), (.955, .575)]; kapi2 = [(-.102, .575), (-.102, 1.845), (-.60, 1.835), (-.715, 1.785), (-.82, 1.62), (-.845, 1.27), (-.845, .80), (-.78, .66), (-.70, .575), (-.102, .575)]
    ser = ekstr(unary_union([cizgi(kapi1, .0075, yuv=True), cizgi(kapi2, .0075, yuv=True)]), .6, 1.2, 'x', 'derz').cift()
    kapt = cizgi([(-.77, 1.03), (-.775, 2.1), (-.70, 2.33), (.70, 2.33), (.775, 2.1), (.77, 1.03)], .0085, yuv=True); ser += ekstr(kapt, .95, 1.5, 'y', 'derz'); yakit = halka2(dik(-1.0, -.86, 1.0, 1.14, .02), .003, .003)
    g = g.kes(*[ser.kes(ic14)])
    # ön yüz: ızgara ve far yuvaları
    izg = cok([(-.60, .815, .03), (-.635, 1.035, .03), (.635, 1.035, .03), (.60, .815, .03)]); farl = cok([(.665, .845, .02), (.655, 1.04, .02), (1.1, 1.03), (1.1, .87)])
    g = g.kes(ekstr(izg, 2.32, 2.8, 'z', 'derz'), ekstr(farl, 2.20, 2.8, 'z', 'siyah').cift()); G1 = g; A.orta(g)
    # camlar ve siyah çerçeveleri
    A.yan(cam_al(ic_cam, ekstr(yan_p.buffer(.012), .5, 1.3, 'x'), (1, .2, 0), 'cam')); A.orta(cam_al(ic_cam, ekstr(cam_o.buffer(.012), .2, 1.4, 'z'), (0, .6, .8), 'cam')); A.orta(cam_al(ic_cam, ekstr(cam_a.buffer(.012), -1.3, -.6, 'z'), (0, .2, -1), 'cam_koyu'))
    icc = ekstr(ust.buffer(-.013), -D + .013, D - .013, 'x', 'parlak').pah(.045, 3, 35).bol((.11, .075, .09)).buk(_kabin); A.orta(yuz_sec(icc.kesis(ekstr(cam_o.buffer(.02).difference(cok([(-.735, 1.32, .04), (-.635, 1.765, .05), (.635, 1.765, .05), (.735, 1.32, .04)])), .2, 1.4, 'z')), lambda c, n: c[2] > .25 and abs(n @ np.array([0, .6, .8])) > .3).m('parlak'))
    kab_ic = ekstr(ust.buffer(-.02), -D + .02, D - .02, 'x').bol((.2, .12, .15)).buk(_kabin); kab_dis = ekstr(ust.buffer(.004), -D - .004, D + .004, 'x', 'siyah').pah(.055, 4, 35, prof=.55).bol((.11, .075, .09)).buk(_kabin)
    direk = unary_union([yan_p.buffer(.013, join_style='mitre'), dik(-.16, -.045, 1.27, 1.798)]).difference(yan_p.buffer(-.002)); A.yan(kab_dis.kesis(ekstr(direk, .55, 1.2, 'x', 'siyah')).kes(kab_ic).m('parlak'))
    A.yan(boru([(_govde(np.array(.966), np.array(1.262), np.array(z))[0] + 0, 1.262 - (z + .9) * .0157, z) for z in np.linspace(-.90, .93, 12)], .011, 6, 'siyah'))
    # ---- farlar
    ic_f = G0.buk(lambda x, y, z: (x, y, z)).buk(_govde); A.yan(yuz_sec(ic_f.kesis(ekstr(farl.buffer(.002), 2.1, 2.8, 'z')), lambda c, n: n[2] > .25 or n[0] > .6 and c[2] > 2.2).m('cam_far').at(0, 0, .001))
    A.yan(projektor(.052).at(.745, .955, 2.335) + projektor(.045).at(.858, .957, 2.285, ry=.12) + kutu(.24, .012, .012, .003, 1, 'gunduz').at(.79, .872, 2.345, ry=.26) + kutu(.012, .13, .012, .003, 1, 'gunduz').at(.682, .945, 2.375) + kutu(.030, .10, .05, .006, 1, 'sinyal').at(.915, .955, 2.25, ry=.8) + kutu(.25, .19, .01, 0, 1, 'dokum').at(.80, .945, 2.225))
    # ızgara: çubuklar, çerçeve, yazı
    A.orta(topla(kutu(1.24 - .012 * i, .018, .035, .005, 1, 'parlak').at(0, .85 + i * .037, 2.442 + .006 * i) for i in range(5)) + ekstr(halka2(izg, .012, .010), 2.40, 2.492, 'z', 'parlak').pah(.004, 1, 50) + topla(kutu(.014, .20, .02, 0, 1, 'siyah').at(x, .925, 2.41) for x in np.linspace(-.52, .52, 9)))
    A.orta(kutu(.50, .062, .03, .008, 2, 'parlak').at(0, .932, 2.462)); A.tek(yazi('LAPA', .036, 'krom', .006).at(0, .932, 2.478))
    # ---- ön tampon
    tp = np.array([(.0, 2.60), (.45, 2.59), (.74, 2.55), (.89, 2.44), (.955, 2.24), (.955, 2.10), (.86, 2.10), (.80, 2.28), (.0, 2.36)]); tam = Polygon(np.vstack([tp, tp[::-1][1:-1] * [-1, 1]])).buffer(.012, quad_segs=3); T = ekstr(tam, .455, .725, 'y', 'siyah').pah(.018, 3, 50)
    T = T.kes(ekstr(cok([(-.40, .50, .015), (-.43, .625, .015), (.43, .625, .015), (.40, .50, .015)]), 2.45, 2.8, 'z', 'derz'), ekstr(dik(.60, .80, .525, .645, .02), 2.40, 2.8, 'z', 'derz').cift()); A.orta(T); A.orta(topla(kutu(.84, .010, .02, 0, 1, 'siyah').at(0, .515 + i * .024, 2.53) for i in range(5)))
    A.yan(led_lamba(.10, .075, .05, 2, 1, 'gunduz', False).at(.70, .585, 2.545, ry=.12)); A.orta(kutu(.62, .018, .12, .006, 1, 'celik').at(0, .735, 2.515)); A.yan(boru(yol3([(.50, .47, 2.52), (.50, .47, 2.64), (.56, .47, 2.64), (.56, .47, 2.52)], .02), .012, 8, 'kirmizi'))
    # ---- kasa
    kz0, kz1 = -2.60, -.945; kas = cok([(kz0, .56, .02), (kz0, 1.285, .03), (kz1, 1.285, .03), (kz1, .50), (-2.35, .50)]); K1 = ekstr(kas, -W, W, 'x', 'govde').pah(.03, 3, 40, prof=.6).bol((.12, .06, .08)); kdis = K1.buk(_govde)
    kasa = kdis.kes(kup(-.80, .80, .80, 1.6, -2.525, -1.005, .02, 1, 'sase'), ekstr(dav(-TZ), .50, 1.3, 'x', 'astar').cift()); kap14 = K1.buk(lambda x, y, z: (x * .985, 1 + (y - 1) * .97, -1.8 + (z + 1.8) * .985)).buk(_govde)
    ark = cizgi([(-.755, .50), (-.755, 1.33)], .0085).union(cizgi([(.755, .50), (.755, 1.33)], .0085)); kes_ = ekstr(ark, -2.8, -2.4, 'z', 'derz') + ekstr(yakit, .8, 1.2, 'x', 'derz'); kasa = kasa.kes(kes_.kes(kap14), ekstr(dik(-.13, .13, 1.12, 1.19, .02), -2.8, -2.565, 'z', 'derz'), ekstr(dik(.795, .935, .80, 1.17, .02), -2.8, -2.55, 'z', 'siyah').cift())
    A.orta(kasa); A.orta(kutu(1.60, .05, .012, .004, 1, 'siyah').at(0, .70, -2.602)); A.tek(giydir(yazi('LAPA LAPA', .115, 'yazig', .006).at(0, .945, -2.601, ry=pi), kasa, '-z')); A.orta(kutu(.20, .035, .02, .008, 2, 'siyah').at(0, 1.165, -2.592))
    for x0, x1, z0, z1 in ((.795, .925, -2.56, -.96),): A.yan(kup(x0, x1, 1.282, 1.297, z0, z1, .006, 1, 'siyah'))
    A.orta(kup(-.75, .75, 1.282, 1.297, -2.592, -2.525, .006, 1, 'siyah')); A.yan(topla(kutu(.012, .06, 1.5, .004, 1, 'sase').at(.795, .88 + i * .12, -1.765) for i in range(3)) + kutu(.24, .14, .92, .03, 2, 'sase').at(.68, .86, -TZ))
    for y, h, m in ((1.105, .115, 'stop'), (.985, .105, 'sinyal'), (.875, .10, 'geri')): A.yan(kutu(.122, h, .06, .012, 2, m).at(.862, y, -2.565, ry=-.04))
    A.yan(ekstr(halka2(dik(.795, .935, .80, 1.17, .02), .006, .006), -2.612, -2.55, 'z', 'siyah'))
    # arka tampon, plaka, çeki
    A.orta(ekstr(cok([(-.93, -2.52, .02), (-.93, -2.68, .06), (-.5, -2.745, .05), (.5, -2.745, .05), (.93, -2.68, .06), (.93, -2.52, .02)]), .50, .655, 'y', 'siyah').pah(.014, 2, 50)); A.orta(ekstr(dik(-.86, -.36, -2.70, -2.60, .01).union(dik(.36, .86, -2.70, -2.60, .01)), .652, .662, 'y', 'lastik')); A.orta(kutu(.09, .09, .24, .006, 1, 'dokum').at(0, .44, -2.62) + kutu(.07, .02, .16, .004, 1, 'celik').at(0, .455, -2.79)); A.orta(kure(.026, 14, 8, 'krom').at(0, .52, -2.82) + sil(.014, .05, 10, 'y', .002, 'krom').at(0, .48, -2.82))
    A.tek(plaka('LAPA 57').at(0, .578, -2.746, ry=pi)); A.yan(kutu(.09, .05, .012, .004, 1, 'kirmizi_reflektor').at(.72, .57, -2.72, ry=-.25))
    # ---- çamurluk dudakları, yan basamak, paçalık
    for z in Tk:
        d = dav(z).intersection(kare(-9, .46, 9, 9)); L = d.buffer(.048, join_style='round').difference(d.buffer(-.012)).intersection(kare(-9, .50, 9, 9)); A.yan(ekstr(L, .90, .998, 'x', 'plastik').pah(.014, 2, 50).buk(lambda x, y, q: (x - .02 * np.clip((.8 - y) / .3, 0, 1), y, q))); A.yan(civata([(.985, y, z + dz) for y, dz in ((.90, -.40), (.955, -.14), (.955, .14), (.90, .40), (.70, -.525), (.70, .525))], '+x', .010, .006, 'siyah'))
        A.yan(pacalik(.30, .30).at(.82, .56, z - .565))
    A.yan(boru(yol3([(.80, .43, .92), (.955, .395, .84), (.955, .395, -.80), (.80, .43, -.88)], .08), .036, 12, 'siyah') + topla(kutu(.09, .012, .34, .004, 1, 'lastik').at(.955, .431, z) for z in (.42, -.42)) + topla(arada((.955, .395, z), (.55, .47, z), .018, 8, 'siyah') for z in (.6, 0, -.6)))
    # ---- kapı kolu, ayna, yakıt, çıta, yazılar
    A.yan(kapi_kolu(.17, 'siyah').at(.947, 1.115, .035) + kapi_kolu(.17, 'siyah').at(.945, 1.118, -.675))
    A.yan(arada((.88, 1.29, .80), (1.04, 1.325, .79), [.030, .022], 10, 'siyah') + ayna_ev(.20, .27, .115).at(1.135, 1.385, .79, ry=.10) + kutu(.012, .05, .05, .004, 1, 'sinyal').at(1.215, 1.31, .845))
    A.yan(kutu(.012, .085, .012, .004, 1, 'siyah').at(.957, .60, -.10)); g_ = kutu(.016, .075, 1.72, .007, 2, 'plastik').at(.941, .645, .06); A.yan(g_)
    A.tek(giydir(yazi('KAR TİMİ', .095, 'yazig', .0025).at(.97, .925, .43, ry=pi / 2), G1, '+x')); A.tek(giydir(yazi('KAR TİMİ', .095, 'yazig', .0025).at(-.97, .925, .43, ry=-pi / 2), G1, '-x'))
    A.yan(giydir(ekstr(cizgi([(-.90, .775), (.96, .775)], .020).union(cizgi([(-.90, .805), (.96, .805)], .008)), .96, .9625, 'x', 'yazig').bol((9, 9, .3)), G1, '+x') + giydir(ekstr(cizgi([(-2.58, .775), (-2.12, .775)], .020).union(cizgi([(-2.58, .805), (-2.12, .805)], .008)), .96, .9625, 'x', 'yazig').bol((9, 9, .2)), kasa, '+x'))
    # ---- tavan: uyarı barı, anten, çalışma ışığı
    A.orta(isik_bari(1.10).at(0, 1.918, -.18)); A.tek(arada((-.66, 1.88, -.55), (-.66, 2.30, -.72), [.006, .003], 6, 'siyah') + sil(.02, .02, 12, 'y', .004, 'siyah').at(-.66, 1.885, -.55)); A.orta(kutu(.30, .03, .05, .012, 2, 'stop').at(0, 1.895, -.775))
    # ---- iç mekân
    pan = cok([(.965, 1.235, .03), (.64, 1.222, .05), (.555, 1.165, .04), (.54, 1.02, .04), (.62, .86, .05), (.93, .76)]); A.orta(ekstr(pan, -.86, .86, 'x', 'doseme').pah(.02, 2, 50).kes(kup(-.15, .15, .98, 1.15, .3, .565, .012, 1, 'derz')))
    A.tek(gosterge(.36, .15).at(.42, 1.185, .545, rx=.22) + kutu(.42, .035, .16, .015, 2, 'doseme').at(.42, 1.272, .575) + kutu(.26, .15, .02, .008, 1, 'ekran').at(0, 1.075, .555) + topla(sil(.016, .02, 12, 'z', .003, 'krom').at(x, .985, .545) for x in (-.09, 0, .09)) + topla(kutu(.13, .055, .02, .006, 1, 'derz').at(x, 1.115, .545) for x in (-.72, -.28, .72)))
    A.tek(direksiyon(.185), 'direksiyon'); A.tek(arada((.42, 1.10, .37), (.42, .93, .72), .035, 10, 'siyah')); A.tek(koltuk(.52).at(.42, .80, -.10) + koltuk(.52).at(-.42, .80, -.10) + kutu(1.46, .16, .46, .05, 3, 'koltuk').at(0, .80, -.60) + kutu(1.46, .60, .12, .05, 3, 'koltuk').at(0, 1.10, -.80, rx=-.12) + topla(kutu(.24, .15, .08, .03, 2, 'koltuk').at(x, 1.47, -.83) for x in (-.45, .45)))
    A.tek(kutu(.24, .28, .95, .03, 2, 'doseme').at(0, .74, .02) + arada((0, .87, .25), (0, 1.02, .22), .012, 8, 'krom') + kure(.028, 12, 8, 'siyah').at(0, 1.03, .218) + kutu(.24, .065, .02, .012, 2, 'siyah').at(0, 1.735, .315, rx=-.3) + topla(kutu(.40, .15, .012, .005, 1, 'doseme2').at(x, 1.795, .17, rx=1.2) for x in (-.40, .40)) + topla(kutu(.07, .09, .012, .003, 1, 'siyah').at(x, .70, .74, rx=-.5) for x in (.34, .47)))
    # ---- silecekler, cam yıkama
    for ad, x, L in (('sil1', .62, .50), ('sil2', -.10, .50)): A.tek(sil(.018, .03, 10, 'z', .003, 'siyah') + silecek((0, 0, 0), (-.40, .20, .0), .56, .42, (0, 0, 1)), ad)
    A.orta(kutu(1.50, .02, .09, .008, 1, 'siyah').at(0, 1.236, 1.058, rx=.12))
    # ---- şasi, aks, egzoz
    A.yan(kup(.36, .44, .44, .55, -2.52, 2.40, .008, 1, 'sase')); A.orta(topla(kutu(.80, .07, .09, .008, 1, 'sase').at(0, .49, z) for z in (-2.35, -.75, .2, .95, 2.2)))
    for z in Tk: A.orta(sil(.045, 1.50, 12, 'x', .004, 'sase').at(0, .41, z)); A.tek((kure(.135, 14, 9, 'dokum').at(k=(1, 1, .85)) + sil(.10, .02, 14, 'z', .003, 'dokum').at(0, 0, -.11)).at(.12 if z > 0 else 0, .41, z))
    A.yan(topla(kutu(.06, .009, .95 - .16 * i, .002, 1, 'dokum').at(.53, .52 - i * .011, -TZ).buk(lambda x, y, z: (x, y + .10 * ((z + TZ) / .5) ** 2, z)) for i in range(4))); A.tek(arada((.02, .41, -TZ + .1), (.02, .47, .5), .035, 10, 'sase') + arada((.12, .42, TZ - .1), (.05, .47, .6), .025, 10, 'sase'))
    A.yan(yayci((.52, .46, TZ), (.52, .80, TZ), .055, .011, 5, 'dokum', 9) + arada((.58, .44, TZ + .12), (.56, .86, TZ + .06), .022, 8, 'celik')); A.tek(kutu(.32, .18, .8, .04, 2, 'plastik').at(-.62, .53, -.35))
    A.tek(boru(yol3([(-.30, .42, 1.0), (-.30, .42, -.6), (-.30, .52, -1.2), (-.62, .52, -1.9), (-.74, .46, -2.42), (-.74, .44, -2.70)], .15), .030, 10, 'celik') + depo(.55, .10, 'celik').at(-.30, .40, .1) + sil(.038, .12, 14, 'z', .003, 'krom').at(-.74, .443, -2.70))
    A.orta(kup(-.50, .50, .36, .44, 1.05, 2.15, .02, 1, 'dokum'))
    # ---- kasadaki tuz serpici
    ts = Polygon([(-.72, 1.62), (-.72, 1.52), (-.30, .92), (.30, .92), (.72, 1.52), (.72, 1.62)]); A.orta(ekstr(ts, -2.40, -1.16, 'z', 'sari').pah(.02, 2, 40).kes(ekstr(Polygon([(-.69, 1.8), (-.69, 1.53), (-.28, .96), (.28, .96), (.69, 1.53), (.69, 1.8)]), -2.36, -1.20, 'z', 'dokum')))
    tz = loft([[(x, 1.47 + .12 * (1 - (x / .7) ** 2) * max(math.sin(pi * (z + 2.37) / 1.18), 0) ** .5, z) for x in np.linspace(.70, -.70, 11)] for z in np.linspace(-2.37, -1.19, 9)], 'tuz', kapali=False, a=70); A.orta(tz)
    A.orta(topla(sil(.010, 1.43, 8, 'x', 0, 'celik').at(0, 1.60, z) for z in np.linspace(-2.30, -1.26, 12)) + topla(sil(.010, 1.20, 8, 'z', 0, 'celik').at(x, 1.602, -1.78) for x in (-.45, -.15, .15, .45)) + kutu(1.50, .045, .045, .006, 1, 'siyah').at(0, 1.615, -2.40) + kutu(1.50, .045, .045, .006, 1, 'siyah').at(0, 1.615, -1.16)); A.yan(kutu(.045, .045, 1.24, .006, 1, 'siyah').at(.735, 1.615, -1.78) + topla(arada((.70, 1.54, z), (.66, .82, z), .022, 8, 'siyah') for z in (-2.34, -1.22)))
    A.orta(ekstr(Polygon([(-.20, 1.02), (.20, 1.02), (.14, .62), (-.14, .62)]), -2.93, -2.80, 'z', 'sari').pah(.01, 1, 40) + kup(-.20, .20, .96, 1.36, -2.90, -2.40, .015, 1, 'siyah') + sil(.20, .02, 24, 'y', .004, 'celik').at(0, .60, -2.90) + topla(kutu(.012, .045, .16, 0, 1, 'celik').at(.0, .0, .10).at(0, .632, -2.90, ry=a) for a in (0, pi)) + topla(kutu(.012, .045, .16, 0, 1, 'celik').at(0, 0, .10).at(.0, .632, -2.90, ry=a) + kutu(.012, .045, .16, 0, 1, 'celik').at(0, 0, .10).at(.0, .632, -2.90, ry=-a) for a in (pi / 3, 2 * pi / 3))); A.orta(kutu(.30, .14, .02, .004, 1, 'lastik').at(0, .60, -3.12, rx=.2))
    A.yan(tepe_lambasi(.05, .10, 'tepe2').at(.735, 1.637, -2.40)); A.yan(led_lamba(.11, .085, .05, 3, 2, 'islamba').at(.45, 1.70, -2.42, ry=pi))
    # ---- bıçak bağlantısı: kule, lambalar
    A.yan(kup(.30, .36, .36, 1.05, 2.66, 2.72, .006, 1, 'siyah') + kup(.27, .39, .34, .60, 2.40, 2.74, .008, 1, 'siyah') + arada((.33, .98, 2.69), (.33, .62, 2.45), .020, 8, 'siyah')); A.orta(kutu(.72, .06, .06, .006, 1, 'siyah').at(0, 1.03, 2.69) + kutu(.72, .06, .06, .006, 1, 'siyah').at(0, .50, 2.69) + kutu(.14, .10, .12, .01, 1, 'siyah').at(0, 1.03, 2.72))
    A.yan(arada((.33, 1.04, 2.69), (.50, 1.24, 2.69), .016, 8, 'siyah') + (far_ev(kutu(.20, .14, .10, .025, 3, 'siyah'), [(-.035, 0, .050)]) + kutu(.045, .10, .02, .006, 1, 'sinyal').at(.066, 0, .048) + kup(-.092, .092, -.062, .062, .058, .064, .003, 1, 'cam_far')).at(.53, 1.30, 2.70)); A.tek(yazi('57', .06, 'yazi', .003).at(0, 1.03, 2.781))
    # kol: A çerçevesi (menteşesi arkada), dönüş göbeği
    zz = .60; A.yan(boru([(.30, 0, .10), (.30, 0, .16), (.10, -.12, zz)], .038, 4, 'siyah', a=20) + sil(.045, .10, 14, 'x', .004, 'celik').at(.33, 0, .10), 'kol'); A.orta(kutu(.42, .07, .07, .006, 1, 'siyah').at(0, -.045, .30) + sil(.075, .16, 18, 'y', .006, 'siyah').at(0, -.13, zz) + sil(.030, .22, 12, 'y', .004, 'krom').at(0, -.13, zz) + kutu(.10, .10, .10, .008, 1, 'siyah').at(0, .02, .42), 'kol')
    A.orta(kutu(1.30, .08, .08, .008, 1, 'siyah').at(0, .27, -.20) + kutu(.24, .10, .16, .01, 1, 'siyah').at(0, .27, -.14), 'bicak'); A.yan(kutu(.06, .16, .10, .006, 1, 'siyah').at(.55, .27, -.20), 'bicak'); b = bicak(2.8, .72, 'sari', yz='LAPA LAPA'); A.tek(b, 'bicak')
    A.hid('kaldir', 'govde', (0, .97, 2.735), 'kol', (0, .06, .42), .030, .52, yan=False); A.hid('aci', 'kol', (.20, -.03, .22), 'bicak', (.55, .33, -.22), .028, .55)
    A.tek(hortum((.10, .98, 2.72), (.21, .42, 2.70), .10, .010, 7, 10, (0, -.3, 1)) + hortum((-.10, .98, 2.72), (-.21, .42, 2.70), .10, .010, 7, 10, (0, -.3, 1)))
    # ---- tekerler
    tekerler(A, 'teker', lastik(.41, .285, .235, 'kis', 34) + jant_alasim(.235, .27, .055, 6, 'jant', True, 6) + fren(.15, -.02), [(s * .82, .41, z) for z in Tk for s in (1, -1)])
    return A
