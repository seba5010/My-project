# -*- coding: utf-8 -*-
"""Reel de Instagram: Seba contra Belial en la plaza. Uso: guion.py SALIDA.mp4 | guion.py muestra CORTE:SEG ..."""
import sys
sys.path.append('../tiktok_peleas')
from motor import *
import json, os
G = 'ig2'
Q = RAIZ + 'Reports/QA_Capturas/ig/'
P = 60 / 140                                   # un pulso de rock_3
Y0, ALTO = 540, 1020

def letras(l, s, t):
    for a, k in s.get('txt', ()): texto(l, t, s['dura'], *a, **k)
def pelea(s, t):
    ft = fuente_t(s, t); im = cuadro(s['g'], ft); l = fondo(im); ts, cx, dx = chefs(s['g'])
    x, d = np.interp(ft, ts, cx), np.interp(ft, ts, dx)
    b = im.resize((W, int(W * 158 / 1740)), Image.LANCZOS, (90, 0, 1830, 158)); marco(l, b, 408, 5)
    ancho = min(775, max(s.get('zoom', 660), d + 430)) / (1 + s.get('acerca', .06) * suave(t / s['dura']))
    marco(l, recorte(im.crop((0, 200, 1920, 938)), x, s.get('alto', 430), ancho, W, ALTO), Y0)
    l = sacudir(l, t, s.get('golpes', ())); letras(l, s, t); return l
def versus(s, t):
    im = cuadro(s['g'], fuente_t(s, t)); l = Image.new('RGB', (W, H)); e = 1 + .06 * t; a = suave(t / .28)
    seba, belial = (1560, 655), (330, 620)    # en la toma, Seba va a la derecha
    l.paste(recorte(im, *seba, 765 / e, W, 950), (int(-W * (1 - a)), 0)); l.paste(recorte(im, *belial, 725 / e, W, 962), (int(W * (1 - a)), 958))
    d = ImageDraw.Draw(l); q = [(x, 954 + (22 if k % 2 else -22) + int(8 * np.sin(t * 30 + k))) for k, x in enumerate(range(-20, W + 121, 120))]
    d.line(q, fill=(255, 220, 120), width=26); d.line(q, fill=(255, 255, 255), width=12)
    letras(l, s, t); return l
def ancha(s, t):
    im = cuadro(s['g'], fuente_t(s, t)); l = fondo(im); z = 1 + .06 * suave(t / s['dura'])
    marco(l, recorte(im.crop((0, 0, 1920, 935)), s.get('cx', 960), 468, 985 / z, W, ALTO), Y0)
    l = sacudir(l, t, s.get('golpes', ())); letras(l, s, t); return l
@lru_cache(None)
def logo(): return Image.open('../tiktok_peleas/hf/assets/logo.png').convert('RGBA').resize((720, 720), Image.LANCZOS)
def cierre(s, t):
    im = cuadro(s['g'], s['t0'] + t * .4); l = fondo(im)
    pegar(l, logo(), W / 2, 700, rebote(t / .35)); letras(l, s, t); return l
F = lambda *a, **k: (a, k)
exec(open('cortes.py', encoding='utf-8').read())
if __name__ == '__main__':
    if sys.argv[1] == 'muestra':
        o = Image.new('RGB', (324 * len(sys.argv[2:]), 576))
        for k, v in enumerate(sys.argv[2:]):
            i, t = v.split(':'); o.paste(pintar(GUION, int(i), float(t)).resize((324, 576), Image.LANCZOS), (324 * k, 0))
        o.save(Q + 'muestra.jpg', quality=90)
    else: armar(GUION, Q + 'musica.wav', sys.argv[1])
