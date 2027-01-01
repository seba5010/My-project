"""Pasa los dibujos de pelea (dos imágenes de 12 poses sobre magenta) a la hoja del juego: 1280x1920, 4x6 celdas de 320.
Solo quita el fondo, corta y alinea los pies; no redibuja nada. Uso: empaqueta_pelea.py SALIDA id_traje [...]"""
import sys, os, uuid, re
import numpy as np
from PIL import Image
import _nd as nd
H, CEL, PISO = 'Reports/Dispatch/pelea_arte/hojas/', 320, 306
ALTO = 262          # alto de la figura de pie (pose 3); si un dibujo salió de otro porte se ajusta a este

def quitar_fondo(im):
    a = np.array(im.convert('RGB')).astype(int); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = np.minimum(r, b) - g
    claro = (m > 95) & (r > 120) & (b > 120)
    et, _ = nd.label(claro); borde = set(np.unique(np.concatenate([et[0], et[-1], et[:, 0], et[:, -1]]))) - {0}
    fondo = np.isin(et, list(borde)) | (m > 175)                       # el de afuera y los huecos entre brazos
    fondo = nd.binary_dilation(fondo, iterations=1) & (m > 40) | fondo
    fondo |= (m > 110) & (abs(r - b) < 80)                             # fondo que se ve a través de los lentes
    orilla = ((nd.binary_dilation(fondo, iterations=3) & (m > 0)) | ((m > 30) & (abs(r - b) < 70))) & ~fondo
    for c in (0, 2): a[..., c] = np.where(orilla, a[..., c] - m, a[..., c])   # saca el reflejo magenta del contorno
    return np.dstack([a.clip(0, 255), np.where(fondo, 0, 255)]).astype('uint8')

def figuras(ruta):
    a = quitar_fondo(Image.open(ruta)); h, w = a.shape[:2]
    et, n = nd.label(a[..., 3] > 0, np.ones((3, 3))); tam = nd.sum(a[..., 3] > 0, et, range(1, n + 1)); celdas = {}
    grandes = [i + 1 for i in range(n) if tam[i] > w * h * .004]; cen = {i: nd.center_of_mass(et == i) for i in grandes}
    if len(grandes) != 12: raise SystemExit(f'{ruta}: {len(grandes)} figuras y deben ser 12')
    orden = sorted(grandes, key=lambda i: cen[i][0]); filas = [sorted(orden[k:k + 4], key=lambda i: cen[i][1]) for k in (0, 4, 8)]
    out = []
    for f in filas:
        for i in f:
            m = et == i; caja = nd.find_objects(m)[0]; y0, y1, x0, x1 = caja[0].start, caja[0].stop, caja[1].start, caja[1].stop
            for j in range(1, n + 1):                                    # pedacitos sueltos pegados a la figura
                if 25 < tam[j - 1] <= w * h * .004:
                    cy, cx = nd.center_of_mass(et == j)
                    if y0 - 6 < cy < y1 + 6 and x0 - 6 < cx < x1 + 6: m |= et == j
            r = a.copy(); r[~m] = 0; out.append(Image.fromarray(r).crop((x0, y0, x1, y1)))
    return out

def centro(im, acostado=False):
    a = np.array(im)[..., 3] > 0; h = a.shape[0]
    if acostado: return a.shape[1] / 2
    b = a[int(h * .50):int(h * .64)]; return float(np.median(np.where(b)[1]))

def cabeza(im):
    a = np.array(im)[..., 3] > 0; h = a.shape[0]; return float(np.median(a[int(h * .08):int(h * .28)].sum(1)))

def hoja(q):
    o = Image.new('RGBA', (CEL * 4, CEL * 6))
    for k in (1, 2):
        ruta = next(f'{H}{q}_{k}{e}' for e in ('.png', '.jpg') if os.path.exists(f'{H}{q}_{k}{e}')); fs = figuras(ruta)
        if k == 1: z = ALTO / fs[2].height; cab = cabeza(fs[0]) * z
        else: z = min(cab / cabeza(fs[0]), (PISO - 2) / max(f.height for f in fs))   # misma cabeza en las dos imágenes, sin que ninguna pose se salga de la celda
        if abs(z - 1) < .04: z = 1
        for i, f in enumerate(fs):
            if z != 1: f = f.resize((round(f.width * z), round(f.height * z)), Image.LANCZOS); a = np.array(f); a[..., 3] = np.where(a[..., 3] > 127, 255, 0); f = Image.fromarray(a)
            n = (k - 1) * 12 + i; x = round(CEL / 2 - centro(f, n == 10)); x = max(0, min(CEL - f.width, x)); y = PISO - f.height
            if y < 0: print(q, n + 1, 'muy alta', f.height)
            o.paste(f, (n % 4 * CEL + x, n // 4 * CEL + max(0, y)), f)
        print(q, k, 'escala', round(z, 3))
    return o

def paso(i):
    """Hoja de caminar: 6 cuadros en fila por traje. Devuelve negro y blanco."""
    abre = lambda n: figuras(next(f'{H}{n}{e}' for e in ('.png', '.jpg') if os.path.exists(f'{H}{n}{e}')))
    base = abre(i + '_negro_1'); fs = abre(i + '_paso'); z = ALTO / base[2].height * cabeza(base[0]) / np.median([cabeza(f) for f in fs]); print(i, 'paso escala', round(z, 3)); out = []
    if abs(z - 1) < .04: z = 1
    for t in (0, 6):
        o = Image.new('RGBA', (CEL * 6, CEL))
        for n, f in enumerate(fs[t:t + 6]):
            if z != 1: f = f.resize((round(f.width * z), round(f.height * z)), Image.LANCZOS); a = np.array(f); a[..., 3] = np.where(a[..., 3] > 127, 255, 0); f = Image.fromarray(a)
            a = np.array(f)[..., 3] > 0; c = float(np.median(np.where(a[:int(f.height * .3)])[1]))    # la cabeza manda: así no baila de lado
            o.paste(f, (n * CEL + max(0, min(CEL - f.width, round(CEL / 2 - c + 4))), PISO - f.height), f)
        out.append(o)
    return out

META = open('Assets/_Projet/Resources/Decorations/decor_monumento_mistral.png.meta', encoding='utf-8').read().replace('isReadable: 1', 'isReadable: 0')   # solo se lee como modelo
if __name__ == '__main__':
    sal = sys.argv[1]; os.makedirs(sal, exist_ok=True)
    for q in sys.argv[2:]:
        listas = [(q, hoja(q))] if not q.endswith('_paso') else [(q[:-5] + t + '_paso', o) for t, o in zip(('_negro', '_blanco'), paso(q[:-5]))]
        for nombre, o in listas:
          p = f'{sal}/{nombre}.png'; o.save(p, optimize=True)
          if sal.startswith('Assets') and not os.path.exists(p + '.meta'):
            open(p + '.meta', 'w', encoding='utf-8', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, META, count=1))
