#!/usr/bin/env python3
"""quitar_fondo.py - Elimina el fondo gris de los retratos de personajes.

Para cada PNG en static/web/personajes/ (*_rnormal.png):
  1. Convierte a RGBA.
  2. Detecta el color de fondo a partir de la esquina superior izquierda.
  3. Flood-fill desde los 4 bordes (tolerancia ~16, solo fondo conectado al borde).
  4. Pone alfa=0 en esos píxeles de fondo.
  5. Erosión 1px del canal alfa (quita el halo gris pegado al retrato).
  6. Feather mínimo (blur leve del alfa) para borde suave sin halo gris.
  7. Recorta al bbox del contenido con 4% de margen.
  8. Guarda sobre la misma ruta.

Además, hace un respaldo de la carpeta original en static/web/personajes_orig/
antes de modificar cualquier archivo (no borra originales).

Requisitos: solo PIL (Pillow), ya instalado en el venv del proyecto.
No se instala nada. Se ejecuta desde villa_chef_api/ con:
    .venv\Scripts\python.exe web/tools/quitar_fondo.py
"""

import os
import shutil
from collections import deque
from PIL import Image, ImageFilter

BASE = os.path.dirname(os.path.abspath(__file__))          # .../web/tools
WEB = os.path.dirname(BASE)                                 # .../web
SRC = os.path.join(WEB, 'static', 'web', 'personajes')
BACKUP = os.path.join(WEB, 'static', 'web', 'personajes_orig')

TOL = 16          # tolerancia de color para considerar fondo
MARGEN = 0.04     # 4% de margen alrededor del bbox


def es_fondo(pix, ref):
    return (abs(pix[0] - ref[0]) <= TOL and
            abs(pix[1] - ref[1]) <= TOL and
            abs(pix[2] - ref[2]) <= TOL)


def flood_fill_fondo(im):
    """Devuelve una máscara (bytearray) con 1 en los píxeles de fondo
    conectados al borde de la imagen."""
    w, h = im.size
    px = im.load()
    ref = px[0, 0][:3]  # color de fondo (RGB) desde esquina superior izquierda

    fondo = bytearray(w * h)
    dq = deque()

    def semilla(x, y):
        if fondo[y * w + x]:
            return
        if es_fondo(px[x, y], ref):
            fondo[y * w + x] = 1
            dq.append((x, y))

    # bordes superior e inferior
    for x in range(w):
        semilla(x, 0)
        semilla(x, h - 1)
    # bordes izquierdo y derecho
    for y in range(h):
        semilla(0, y)
        semilla(w - 1, y)

    while dq:
        x, y = dq.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not fondo[ny * w + nx]:
                if es_fondo(px[nx, ny], ref):
                    fondo[ny * w + nx] = 1
                    dq.append((nx, ny))
    return fondo


def procesar(path):
    im = Image.open(path).convert('RGBA')
    w, h = im.size

    fondo = flood_fill_fondo(im)

    datos = list(im.getdata())
    for i in range(w * h):
        if fondo[i]:
            r, g, b, a = datos[i]
            datos[i] = (r, g, b, 0)
    im.putdata(datos)

    # Erosión 1px del canal alfa para eliminar el halo gris del retrato
    alpha = im.getchannel('A')
    eroded = alpha.filter(ImageFilter.MinFilter(3))  # MinFilter(3) ≈ erosión 1px
    im.putalpha(eroded)

    # Feather mínimo: suavizado leve del borde alfa (sin halo gris)
    feathered = eroded.filter(ImageFilter.GaussianBlur(0.6))
    im.putalpha(feathered)

    # Recorte al bbox con 4% de margen
    bbox = im.getbbox()
    if bbox:
        l, t, r, b = bbox
        mw = int((r - l) * MARGEN)
        mh = int((b - t) * MARGEN)
        l2 = max(0, l - mw)
        t2 = max(0, t - mh)
        r2 = min(w, r + mw)
        b2 = min(h, b + mh)
        if (r2 - l2) > 0 and (b2 - t2) > 0:
            im = im.crop((l2, t2, r2, b2))

    im.save(path, 'PNG')


def main():
    if not os.path.isdir(SRC):
        print(f'No se encontro la carpeta: {SRC}')
        return

    os.makedirs(BACKUP, exist_ok=True)

    archivos = sorted(f for f in os.listdir(SRC) if f.lower().endswith('.png'))
    if not archivos:
        print('No hay PNG para procesar.')
        return

    print(f'Respaldando originales en {BACKUP} ...')
    for f in archivos:
        dst = os.path.join(BACKUP, f)
        if not os.path.exists(dst):
            shutil.copy2(os.path.join(SRC, f), dst)

    print(f'Procesando {len(archivos)} imagen(es) ...')
    for f in archivos:
        path = os.path.join(SRC, f)
        try:
            procesar(path)
            print(f'  OK  {f}')
        except Exception as exc:
            print(f'  ERROR {f}: {exc}')

    print('Listo.')


if __name__ == '__main__':
    main()
