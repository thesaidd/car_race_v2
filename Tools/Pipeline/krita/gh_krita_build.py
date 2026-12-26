"""Runs inside Krita (kritarunner). Builds layered .kra documents from raw layers and lets Krita export the flattened PNG."""
import os, json
from krita import Krita, InfoObject

def run(args):
    src, root = args[0], args[1]; part, parts = (int(args[2]), int(args[3])) if len(args) > 3 else (0, 1)
    k = Krita.instance(); k.setBatchmode(True); done = 0
    for i, n in enumerate(sorted(os.listdir(src))):
        if i % parts != part: continue
        m = json.load(open(os.path.join(src, n, 'meta.json'))); w, h = m['w'], m['h']
        kd = os.path.join(root, 'Assets/Art/Source/Krita', m['folder']); td = os.path.join(root, 'Assets/Art/Textures', m['folder']); os.makedirs(kd, exist_ok=True); os.makedirs(td, exist_ok=True)
        d = k.createDocument(w, h, m['name'], 'RGBA', 'U8', 'sRGB-elle-V2-srgbtrc.icc', 72.0)
        d.setBatchmode(True)
        for c in list(d.rootNode().childNodes()): c.remove()
        for j, ln in enumerate(m['layers']):
            nd = d.createNode(ln, 'paintlayer'); nd.setPixelData(open(os.path.join(src, n, '%d.bgra' % j), 'rb').read(), 0, 0, w, h); d.rootNode().addChildNode(nd, None)
        d.refreshProjection(); d.waitForDone(); d.saveAs(os.path.join(kd, m['name']+'.kra'))
        o = InfoObject(); o.setProperty('alpha', True); o.setProperty('compression', 7); o.setProperty('forceSRGB', False); o.setProperty('indexed', False); o.setProperty('interlaced', False); o.setProperty('saveSRGBProfile', False)
        ok = d.exportImage(os.path.join(td, m['name']+'.png'), o); d.close(); done += 1; print('KRA', m['name'], ok, flush=True)
    print('KRITA DONE', done, k.version(), flush=True)
