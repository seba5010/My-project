#!/usr/bin/env python3
"""Quita el fondo liso de retratos de personajes y crea copias nuevas.

No pisa las imágenes originales. Lee desde una carpeta de origen y guarda
PNG transparentes en una carpeta de salida.

Uso (desde la carpeta servidor):
    python web/tools/quitar_fondo.py
    python web/tools/quitar_fondo.py --origen web/static/web/personajes_orig --destino web/static/web/personajes_limpios

Requisitos: Pillow (Pillow ya está instalado en el entorno del proyecto).
"""

from __future__ import annotations

import argparse
import os
from collections import deque

from PIL import Image, ImageFilter

BASE = os.path.dirname(os.path.abspath(__file__))
WEB = os.path.dirname(BASE)
ORIGEN_DEF = os.path.join(WEB, 'static', 'web', 'personajes_orig')
DESTINO_DEF = os.path.join(WEB, 'static', 'web', 'personajes_limpios')

TOL = 16
MARGEN = 0.04


def es_fondo(pix, ref):
    return (abs(pix[0] - ref[0]) <= TOL and
            abs(pix[1] - ref[1]) <= TOL and
            abs(pix[2] - ref[2]) <= TOL)


def flood_fill_fondo(im):
    """Máscara con 1 en píxeles de fondo conectados al borde."""
    w, h = im.size
    px = im.load()
    ref = px[0, 0][:3]
    fondo = bytearray(w * h)
    dq = deque()

    def semilla(x, y):
        idx = y * w + x
        if fondo[idx]:
            return
        if es_fondo(px[x, y], ref):
            fondo[idx] = 1
            dq.append((x, y))

    for x in range(w):
        semilla(x, 0)
        semilla(x, h - 1)
    for y in range(h):
        semilla(0, y)
        semilla(w - 1, y)

    while dq:
        x, y = dq.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h:
                idx = ny * w + nx
                if not fondo[idx] and es_fondo(px[nx, ny], ref):
                    fondo[idx] = 1
                    dq.append((nx, ny))
    return fondo


def tiene_transparencia(im):
    if im.mode != 'RGBA':
        return False
    alpha = im.getchannel('A').getextrema()
    return alpha[0] < 255


def procesar_imagen(im):
    im = im.convert('RGBA')
    w, h = im.size
    fondo = flood_fill_fondo(im)
    datos = list(im.getdata())
    for i in range(w * h):
        if fondo[i]:
            r, g, b, _a = datos[i]
            datos[i] = (r, g, b, 0)
    im.putdata(datos)

    alpha = im.getchannel('A')
    eroded = alpha.filter(ImageFilter.MinFilter(3))
    im.putalpha(eroded)
    feathered = eroded.filter(ImageFilter.GaussianBlur(0.6))
    im.putalpha(feathered)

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
    return im


def procesar_archivo(origen, destino, forzar=False):
    if os.path.abspath(origen) == os.path.abspath(destino):
        raise ValueError('El origen y el destino no pueden ser el mismo archivo.')
    if os.path.exists(destino) and not forzar:
        return 'omitido (ya existe)'
    im = Image.open(origen)
    if tiene_transparencia(im) and not forzar:
        # Copia la versión ya transparente como nueva copia, sin tocar original.
        im.convert('RGBA').save(destino, 'PNG')
        return 'copiado (ya tenía transparencia)'
    salida = procesar_imagen(im)
    salida.save(destino, 'PNG')
    return 'ok'


def main():
    parser = argparse.ArgumentParser(description='Quita fondo liso y crea copias nuevas sin pisar originales.')
    parser.add_argument('--origen', default=ORIGEN_DEF, help='Carpeta con imágenes originales (no se modifica).')
    parser.add_argument('--destino', default=DESTINO_DEF, help='Carpeta donde se guardan las copias nuevas.')
    parser.add_argument('--forzar', action='store_true', help='Regenera aunque el destino ya exista.')
    args = parser.parse_args()

    origen = os.path.abspath(args.origen)
    destino = os.path.abspath(args.destino)
    if not os.path.isdir(origen):
        print(f'No se encontró la carpeta de origen: {origen}')
        return 1
    if os.path.abspath(origen) == os.path.abspath(destino):
        print('Error: origen y destino deben ser carpetas distintas para no pisar originales.')
        return 1

    os.makedirs(destino, exist_ok=True)
    archivos = sorted(f for f in os.listdir(origen) if f.lower().endswith('.png'))
    if not archivos:
        print('No hay PNG para procesar.')
        return 0

    print(f'Origen (sin modificar): {origen}')
    print(f'Destino (copias nuevas): {destino}')
    for nombre in archivos:
        src = os.path.join(origen, nombre)
        dst = os.path.join(destino, nombre)
        try:
            estado = procesar_archivo(src, dst, forzar=args.forzar)
            print(f'  {estado:28} {nombre}')
        except Exception as exc:
            print(f'  ERROR                        {nombre}: {exc}')
    print('Listo.')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
