"""Arma pelea_arte/ref/ID_original_negro.png y _blanco.png: la ilustración grande del dueño, su cara de cerca y la cara chibi del juego ampliada."""
import glob, os
from PIL import Image
F, R = 'Assets/_Projet/Art/Characters/Friends/', 'Reports/Dispatch/pelea_arte/ref/'
CAR = {'diego_serena': 'diego serena', 'benja_bacaba': 'benja bacaba', 'maty_hermano': 'maty hermano'}
ids = [os.path.basename(p)[:-10] for p in glob.glob(R + '*_negro.png')]
for i, u in [(i, u) for i in sorted(ids) for u in ('negro', 'blanco')]:
    fs = [f for f in glob.glob(f"{F}{CAR.get(i, i)}/*_{'rnchef' if u == 'negro' else 'rbchef'}.png") if not os.path.basename(f).startswith(('movim', 'retrato'))]
    if not fs: print('SIN ORIGINAL', i, u); continue
    o = Image.open(fs[0]).convert('RGBA'); b = Image.new('RGBA', o.size, '#b9bcc2'); b.alpha_composite(o); o = b.convert('RGB')
    f = o.getpixel((3, 3)); m = Image.eval(Image.merge('RGB', [c.point(lambda v, k=k: 255 if abs(v - f[k]) > 38 else 0) for k, c in enumerate(o.split())]).convert('L'), lambda v: 255 if v > 60 else 0)
    bb = m.getbbox() or (0, 0, *o.size); alto = bb[3] - bb[1]; cx = (bb[0] + bb[2]) // 2; l = int(alto * .36)
    cab = m.crop((bb[0], bb[1], bb[2], bb[1] + int(alto * .14))).getbbox(); cx = bb[0] + (cab[0] + cab[2]) // 2 if cab else cx
    cara = o.crop((cx - l // 2, bb[1] - l // 12, cx - l // 2 + l, bb[1] - l // 12 + l)).resize((760, 760), 0)
    ref = Image.open(f'{R}{i}_negro.png').convert('RGB'); w = ref.width // 4; tiras = []
    for k in (2, 0):
        c = ref.crop((k * w, 0, k * w + w, ref.height)); mm = Image.eval(c.split()[1], lambda v: 255 if v > 0 else 0)
        px = c.load(); ys = [y for y in range(c.height) for x in range(0, c.width, 4) if not (px[x, y][0] > 200 and px[x, y][2] > 200 and px[x, y][1] < 90)]
        y0, h = ys[0], int((ys[-1] - ys[0]) * .45); tiras.append(c.crop((c.width // 2 - h // 2 - 8, y0 - 6, c.width // 2 + h // 2 + 8, y0 + h + 10)).resize((380, 380), 0))
    e = o.copy(); e.thumbnail((900, 1140)); t = Image.new('RGB', (e.width + 760, 1140), '#b9bcc2'); t.paste(e, (0, 0)); t.paste(cara, (e.width, 0)); t.paste(tiras[0], (e.width, 760)); t.paste(tiras[1], (e.width + 380, 760))
    t.save(f'{R}{i}_original_{u}.png')
print(len(ids))
