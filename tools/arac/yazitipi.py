"""Figtree değişken yazı tipinden tek kalınlıkta TTF çıkarır (araç yazıları için)"""
import sys
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools.merge import Merger
import os, tempfile
kay, hedef, kal = sys.argv[1], sys.argv[2], float(sys.argv[3]) if len(sys.argv) > 3 else 800
f = instancer.instantiateVariableFont(TTFont(os.path.join(kay, 'figtree-latin-wght-normal.woff2')), {'wght': kal}); f.flavor = None
g = instancer.instantiateVariableFont(TTFont(os.path.join(kay, 'figtree-latin-ext-wght-normal.woff2')), {'wght': kal}); g.flavor = None
A, B = f['cmap'].getBestCmap(), g['cmap'].getBestCmap(); gf, gg = f['glyf'], g['glyf']; ek = {c: n for c, n in B.items() if c not in A and c in (0x11E, 0x11F, 0x130, 0x131, 0x15E, 0x15F)}
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
sira = f.getGlyphOrder()
for c, n in ek.items():                       # Türkçe harfler ikinci dosyadan
    p = DecomposingRecordingPen(g.getGlyphSet()); g.getGlyphSet()[n].draw(p); t = TTGlyphPen(None); p.replay(t); ad = f'tr{c:04X}'; gf[ad] = t.glyph(); f['hmtx'][ad] = g['hmtx'][n]; sira = sira + [ad] if ad not in sira else sira
    for k in f['cmap'].tables:
        if k.isUnicode(): k.cmap[c] = ad
f.setGlyphOrder(sira); f['maxp'].numGlyphs = len(sira)
for k in ('GPOS', 'GSUB', 'GDEF', 'STAT'):
    if k in f: del f[k]
f.save(hedef); print(hedef, len(sira), 'harf', sorted(chr(c) for c in ek))
