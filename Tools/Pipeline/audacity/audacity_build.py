"""Drives a running Audacity through mod-script-pipe: normalises every sound, exports WAV and saves one editable .aup3 per group.
Run: python3 audacity_build.py <raw dir> <project root>"""
import os, sys, glob, time
raw, root = sys.argv[1], sys.argv[2]; u = os.getuid(); tp, fp = f'/tmp/audacity_script_pipe.to.{u}', f'/tmp/audacity_script_pipe.from.{u}'
to = open(tp, 'w'); fr = open(fp, 'r')
def do(c):
    to.write(c+'\n'); to.flush(); r = ''
    while True:
        l = fr.readline()
        if l == '\n' and r: break
        r += l
    if 'OK' not in r: print('FAILED', c, r.strip()[:200])
    return r
src = os.path.join(root, 'Assets/Art/Source/Audacity'); out = os.path.join(root, 'Assets/Art/Audio'); os.makedirs(src, exist_ok=True); n = 0
for g in sorted(os.listdir(raw)):
    files = sorted(glob.glob(os.path.join(raw, g, '*.wav'))); os.makedirs(os.path.join(out, g), exist_ok=True)
    peak = {'Engine': -3, 'Ambience': -9, 'UI': -8, 'Police': -5}.get(g, -4)
    for f in files:
        b = os.path.basename(f); st = 2 if g == 'Ambience' else 1; do('SelectAll:'); do('RemoveTracks:'); do(f'Import2: Filename="{f}"'); do('SelectAll:'); do(f'Normalize: PeakLevel={peak} ApplyVolume=1 RemoveDcOffset=1 StereoIndependent=0'); t = os.path.join(out, g, b)
        if os.path.exists(t): os.remove(t)
        do(f'Export2: Filename="{t}" NumChannels={st}'); n += os.path.exists(t)
    do('SelectAll:'); do('RemoveTracks:')
    for f in files: do(f'Import2: Filename="{os.path.join(out, g, os.path.basename(f))}"')
    p = os.path.join(src, g+'.aup3')
    if os.path.exists(p): os.remove(p)
    do(f'SaveProject2: Filename="{p}" AddToHistory=0 Compress=0'); do('SelectAll:'); do('RemoveTracks:') if False else None; do('Close:') if False else do('New:')
print('AUDACITY exported', n)
