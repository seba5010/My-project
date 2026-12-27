"""Deja listas las referencias para el dibujante: la ilustración sin las cabecitas de baja resolución del juego (su pelo redondo se copiaba),
la cara en grande mirando a la derecha, y las dos guías de poses convertidas en maniquí gris sin cara ni pelo."""
from PIL import Image, ImageDraw, ImageOps
import numpy as np, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fichas_pelea import F
D = 'Reports/Dispatch/pelea_arte/'; os.makedirs(D + 'ref_limpia', exist_ok=True)
DERECHA = 'reinaldo jerry gabriel andres_arica bastian duvan erin jorge zack'.split()  # ya miran a la derecha
for i in F:
    for t in ('negro', 'blanco'):
        o = f'{D}ref/{i}_original_{t}.png'
        if not os.path.exists(o): print('sin ilustración', i, t); continue
        im = Image.open(o).convert('RGB'); w, h = im.size
        a = np.asarray(im).astype(int); mag = (a[..., 0] > 240) & (a[..., 1] < 15) & (a[..., 2] > 240)
        ys = np.nonzero(mag[:, int(w * .55):].sum(1) > 20)[0]; y0 = ys.min() if len(ys) else h
        xs = np.nonzero(mag[y0:].sum(0) > 0)[0]; x0 = xs.min() if len(xs) else w
        cara = im.crop((x0, 0, w, y0)); c = np.asarray(cara); llena = np.nonzero(c.max((1, 2)) > 12)[0]; cara = cara.crop((0, llena.min(), cara.width, y0))
        im.crop((0, 0, x0, h)).save(f'{D}ref_limpia/{i}_{t}_cuerpo.png')
        if i not in DERECHA: cara = ImageOps.mirror(cara)
        cara.resize((cara.width * 1000 // cara.height, 1000), Image.NEAREST).save(f'{D}ref_limpia/{i}_{t}_cara.png')
# cabezas (centro x, centro y, radio x, radio y) medidas a mano en las guías de 1024
C1 = [(128,116,66,68),(383,142,66,68),(646,116,66,68),(897,116,66,68),(118,452,66,68),(346,456,66,68),(645,432,66,68),(871,444,66,68),(124,800,66,68),(332,790,62,70),(575,930,70,66),(884,788,66,70)]
C2 = [(125,122,72,74),(388,120,72,74),(640,138,72,74),(890,154,76,74),(130,486,72,74),(378,446,72,74),(626,434,74,74),(894,446,72,74),(130,800,72,74),(384,806,68,82),(594,800,72,74),(942,806,68,74)]
def maniqui(src, dst, cabezas, espalda=None, pelo=False):
    im = Image.open(src).convert('RGB').resize((1024, 1024), Image.NEAREST); a = np.asarray(im).astype(int)
    fondo = (a[..., 0] - a[..., 1] > 90) & (a[..., 2] - a[..., 1] > 90)
    g = a.mean(2); g = np.clip(90 + g * .85, 90, 225); g[a.max(2) < 42] = 45
    out = np.stack([g * .97, g, g * 1.04], 2).clip(0, 255); out[fondo] = (255, 0, 255)
    if pelo:  # pelo largo de Conny fuera de la cabeza: se borra lo rojo y violáceo bajo la cabeza
        rojo = (a[..., 0] - a[..., 1] > 45) & (a[..., 0] - a[..., 2] > 10) & (a[..., 1] < 70) & ~fondo; out[rojo] = (255, 0, 255)
    m = Image.fromarray(out.astype('uint8')); d = ImageDraw.Draw(m)
    for n, (x, y, rx, ry) in enumerate(cabezas):
        d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=(190, 194, 200), outline=(45, 45, 50), width=5)
        if n + 1 != espalda: d.polygon([(x + rx - 6, y + 2), (x + rx + 12, y + 14), (x + rx - 8, y + 22)], fill=(190, 194, 200), outline=(45, 45, 50))
    m.save(dst)
maniqui(D + 'guia/poses_1.jpg', D + 'guia/maniqui_1.png', C1)
maniqui(D + 'guia/poses_2b.jpg', D + 'guia/maniqui_2.png', C2, espalda=10, pelo=True)
