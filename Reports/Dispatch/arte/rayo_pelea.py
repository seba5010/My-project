"""Rayo y chispas de la transformación del VS, uno por color de lado. Se dibujan a 6x y se achican a pixel. Uso: rayo_pelea.py SALIDA"""
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
sal = sys.argv[1]; S = 6
PAL = {'rojo': ((92, 8, 20), (236, 44, 34), (255, 152, 40), (255, 232, 130)), 'azul': ((14, 24, 92), (38, 104, 244), (92, 196, 255), (206, 244, 255))}
def quiebra(a, b, desvio, r, n=5):
    p = [a, b]
    for _ in range(n):
        q = [p[0]]
        for (x0, y0), (x1, y1) in zip(p, p[1:]):
            L = math.hypot(x1 - x0, y1 - y0) or 1; d = r.uniform(-1, 1) * desvio
            q += [((x0 + x1) / 2 - (y1 - y0) / L * d, (y0 + y1) / 2 + (x1 - x0) / L * d), (x1, y1)]
        p = q; desvio *= .54
    return p
def cinta(d, p, g0, g1, c):
    n = len(p) - 1; L, R = [], []
    for i, (x, y) in enumerate(p):
        a, b = p[max(0, i - 1)], p[min(n, i + 1)]; k = math.hypot(b[0] - a[0], b[1] - a[1]) or 1; g = (g0 + (g1 - g0) * i / n) / 2
        nx, ny = -(b[1] - a[1]) / k * g, (b[0] - a[0]) / k * g; L.append(((x + nx) * S, (y + ny) * S)); R.append(((x - nx) * S, (y - ny) * S))
    d.polygon(L + R[::-1], fill=c)
def pinta(w, h, ramas, cols, fuerza):
    im = Image.new('RGBA', (w * S, h * S), cols[1] + (0,)); d = ImageDraw.Draw(im)
    for extra, c in ((7, cols[0]), (4, cols[1]), (1, cols[2]), (-2, cols[3]), (-4.5, (255, 255, 255))):
        for p, g0, g1 in ramas:
            a, b = g0 * fuerza + extra, g1 * fuerza + extra * min(1, g1 / 5 + .35)
            if max(a, b) > .9: cinta(d, p, max(a, 0), max(b, 0), c + (255,))
    r = im.resize((w, h), Image.LANCZOS)
    brillo = Image.new('RGBA', (w * S, h * S), cols[1] + (0,)); d = ImageDraw.Draw(brillo)
    for p, g0, g1 in ramas: cinta(d, p, g0 * fuerza + 20, g1 * fuerza + 12, cols[1] + (150,))
    brillo = brillo.resize((w // 2, h // 2), Image.BILINEAR).filter(ImageFilter.GaussianBlur(4)).resize((w, h), Image.NEAREST)
    return Image.alpha_composite(brillo, r)
for color, cols in PAL.items():
    W, H = 160, 320; t = Image.new('RGBA', (W * 6, H))                       # rayo: baja, pega y se deshace
    for f, (largo, fuerza) in enumerate(((.55, .7), (1, 1.25), (1, 1), (1, .72), (1, .42), (1, .16))):
        r = random.Random(40 + f // 2 * 7); x0 = W / 2 + r.uniform(-22, 22); tronco = quiebra((x0, -6), (W / 2, H - 8), 34, r)
        tronco = tronco[:max(3, int(len(tronco) * largo))]; ramas = [(tronco, 9, 13 if largo == 1 else 2)]
        for k in range(5):
            i = int(len(tronco) * r.uniform(.12, .78)); x, y = tronco[i]; s = r.choice((-1, 1)); ramas.append((quiebra((x, y), (min(W - 8, max(8, x + s * r.uniform(28, 62))), min(H - 6, y + r.uniform(34, 82))), 13, r, 4), 5, .4))
        t.paste(pinta(W, H, ramas, cols, fuerza), (f * W, 0))
    t.save(f'{sal}/fx_rayo_{color}.png', optimize=True)
    W, H = 128, 160; t = Image.new('RGBA', (W * 6, H))                       # chispas que rodean el cuerpo
    for f in range(6):
        r = random.Random(900 + f); ramas = []
        for k in range(5):
            a = r.uniform(0, 2 * math.pi); b = a + r.choice((-1, 1)) * r.uniform(.5, 1.1); rx, ry = r.uniform(34, 52), r.uniform(48, 68)
            ramas.append((quiebra((W / 2 + rx * math.cos(a), H / 2 + ry * math.sin(a)), (W / 2 + rx * math.cos(b), H / 2 + ry * math.sin(b)), 13, r, 4), 3.4, .6))
        t.paste(pinta(W, H, ramas, cols, .8), (f * W, 0))
    t.save(f'{sal}/fx_chispas_{color}.png', optimize=True)
