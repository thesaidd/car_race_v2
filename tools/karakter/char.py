import sys; sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); from mh import *
R=__import__('os').environ['MH_KOK']+'/'; A='x_ara3d-data/package/assets/'
def lr(d): 
    o={}
    for k,v in d.items():
        if '/*-' in k: o[k.replace('/*-','/l-')]=v; o[k.replace('/*-','/r-')]=v
        elif '*' in k: o[k.replace('*','left')]=v; o[k.replace('*','right')]=v
        else: o[k]=v
    return o
U='expression/units/caucasian/'
def mods(H,who):
    if who=='erkek':
        m=macro(H,1,0.17,0.6,0.56,0.5,0.7); m.update(lr({
            'head/head-oval':0.35,'head/head-scale-horiz-incr':0.12,'chin/chin-width-incr':0.25,'chin/chin-prominent-incr':0.2,'chin/chin-jaw-drop-incr':0.1,
            'nose/nose-hump-incr':0.35,'nose/nose-scale-depth-incr':0.12,'nose/nose-width2-incr':0.1,'nose/nose-point-down':0.15,'eyes/*-eye-scale-incr':0.35,'eyes/*-eye-height2-incr':0.2,'eyes/*-eye-corner2-down':0.12,
            'cheek/*-cheek-bones-incr':0.25,'cheek/*-cheek-volume-incr':0.12,'mouth/mouth-scale-horiz-incr':0.18,'mouth/mouth-lowerlip-volume-incr':0.15,'forehead/forehead-scale-vert-decr':0.1,'ears/*-ear-scale-decr':0.2,'neck/neck-scale-horiz-incr':0.1,
            U+'mouth-corner-puller':0.8,U+'mouth-elevation':0.12,U+'eyebrows-*-up':0.25,U+'eyebrows-*-inner-up':0.2,U+'eye-*-opened-up':0.18}))
    else:
        m=macro(H,0,0.06,0.5,0.47,0.55,0.75,cup=0.42,firm=0.62); m.update(lr({
            'head/head-oval':0.45,'chin/chin-width-decr':0.2,'chin/chin-height-decr':0.1,'nose/nose-scale-depth-decr':0.18,'nose/nose-width3-decr':0.25,'nose/nose-point-up':0.2,'nose/nose-hump-decr':0.1,'eyes/*-eye-scale-incr':0.7,'eyes/*-eye-height2-incr':0.35,'eyes/*-eye-corner2-up':0.15,
            'cheek/*-cheek-bones-incr':0.35,'cheek/*-cheek-volume-incr':0.2,'mouth/mouth-lowerlip-volume-incr':0.35,'mouth/mouth-upperlip-volume-incr':0.4,'mouth/mouth-cupidsbow-incr':0.2,'eyebrows/eyebrows-trans-up':0.15,
            U+'mouth-corner-puller':0.85,U+'mouth-elevation':0.1,U+'eyebrows-*-up':0.3,U+'eyebrows-*-inner-up':0.6,U+'eye-*-opened-up':0.1}))
    for k in list(m):
        if k not in H.T: print('YOK',k); del m[k]
    return m
def person(H,who,height):
    P=H.build(mods(H,who)); y0=P[:13380,1].min(); s=height/(P[:13380,1].max()-y0); return (P-np.array([0,y0,0]))*s, s
