"""Espeja horizontalmente solo la mano levantada (pulgar hacia el cuerpo).
Uso: python espejar_mano.py <carpeta_personaje> <salida_dir> [frames...]
La mano = parte superior de la zona que cambia respecto a saludo_01, hasta la muneca
(fila donde la zona cambiada es mas angosta). Se espeja alrededor del centro de la muneca.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

src, dst = Path(sys.argv[1]), Path(sys.argv[2])
frames = [int(x) for x in sys.argv[3:]] or [3, 4, 5]
dst.mkdir(parents=True, exist_ok=True)
ref = np.asarray(Image.open(src / "saludo_01.png").convert("RGBA")).copy()
for fi in frames:
    im = Image.open(src / f"saludo_0{fi}.png").convert("RGBA")
    a = np.asarray(im).copy()
    r = ref if ref.shape == a.shape else np.asarray(Image.fromarray(ref).resize(im.size, Image.NEAREST))
    d = ((np.abs(a.astype(int) - r.astype(int)).sum(-1) > 60) & (a[..., 3] > 0))
    ys, xs = np.where(d)
    top = int(np.percentile(ys, 0.3))
    H = a.shape[0]
    # ancho de la zona cambiada por fila; muneca = minimo entre 5% y 14% de H bajo la punta
    lo, hi = top + int(0.05 * H), top + int(0.14 * H)
    widths = []
    for y in range(lo, hi):
        row = np.where(d[y])[0]
        widths.append((row.max() - row.min()) if len(row) else 10**6)
    wrist = lo + int(np.argmin(widths))
    rows = np.where(d[wrist])[0]
    cx = (rows.min() + rows.max()) / 2.0
    out = a.copy()
    hand = d[top - 2:wrist + 1]
    hy, hx = np.where(hand)
    hy = hy + top - 2
    # quitar la mano vieja (restaurar referencia ahi) y pegar la espejada
    out[hy, hx] = r[hy, hx]
    nx = np.round(2 * cx - hx).astype(int)
    ok = (nx >= 0) & (nx < a.shape[1])
    out[hy[ok], nx[ok]] = a[hy[ok], hx[ok]]
    Image.fromarray(out, "RGBA").save(dst / f"saludo_0{fi}.png")
    print(fi, "punta", top, "muneca", wrist, "centro", round(cx, 1))
