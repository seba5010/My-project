# -*- coding: utf-8 -*-
"""TikTok: cómo se juega Chef VS Chef. Uso: guion.py SALIDA.mp4 | guion.py muestra SEGUNDOS..."""
import sys
from motor import *
from PIL import ImageFilter
G = 'g3'
Y0, ALTO = 690, 950                      # recuadro principal

def base(s, t):
    im = cuadro(s['g'], fuente_t(s, t)); return im, fondo(im)
def frases(l, s, t):
    for f in s.get('txt', ()): texto(l, t, s['dura'], *f[0], **f[1])
def sello(l, s, t):
    if s.get('sello'): texto(l, t, s['dura'], s['sello'], 205, tam=104, color=ORO)
def franja(l, im, y0, y1, x0, x1, y):
    b = im.resize((W, int(W * (y1 - y0) / (x1 - x0))), Image.LANCZOS, (x0, y0, x1, y1)); marco(l, b, y, 5)

def tablero(s, t):
    im, l = base(s, t)
    franja(l, im, 8, 186, 120, 1690, 572)
    z = 1 + .05 * t / s['dura']; marco(l, recorte(im, 660, 610, 1000 / z, W, ALTO), Y0)
    sello(l, s, t); frases(l, s, t); return l
def pelea(s, t):
    ft = fuente_t(s, t); im, l = base(s, t); ts, cx, dx = chefs(s['g'])
    x, d = np.interp(ft, ts, cx), np.interp(ft, ts, dx)
    franja(l, im, 0, 158, 90, 1830, 588)
    ancho = min(738, max(s.get('zoom', 640), d + 420)) / (1 + s.get('acerca', .05) * suave(t / s['dura']))
    marco(l, recorte(im.crop((0, 196, 1920, 950)), x, s.get('alto', 420), ancho, W, ALTO), Y0)  # sin la vida ni la barra de teclas
    l = sacudir(l, t, s.get('golpes', ())); sello(l, s, t); frases(l, s, t); return l
def ancha(s, t):
    """Todo el ancho de la pantalla: para carteles y choques."""
    im, l = base(s, t); z = 1 + .08 * suave(t / s['dura'])
    marco(l, recorte(im, 960, s.get('cy', 500), s.get('ancho', 1500) / z, W, s.get('h', 1070)), s.get('y', 570))
    l = sacudir(l, t, s.get('golpes', ())); sello(l, s, t); frases(l, s, t); return l
def versus(s, t):
    """La presentación partida en dos: un chef arriba y el otro abajo."""
    im = cuadro(s['g'], fuente_t(s, t)); l = Image.new('RGB', (W, H)); e = 1 + .06 * t
    a = suave(t / .28)
    l.paste(recorte(im, 372, 604, 800 / e, W, 950), (int(-W * (1 - a)), 0)); l.paste(recorte(im, 1530, 640, 800 / e, W, 962), (int(W * (1 - a)), 958))
    d = ImageDraw.Draw(l); q = [(x, 954 + (22 if k % 2 else -22) + int(8 * np.sin(t * 30 + k))) for k, x in enumerate(range(-20, W + 121, 120))]
    d.line(q, fill=(255, 220, 120), width=26); d.line(q, fill=(255, 255, 255), width=12)
    frases(l, s, t); return l
@lru_cache(None)
def logo():
    im = Image.open(RAIZ + 'video de introduccion/navidad/assets/art/logo.png').convert('RGB'); marca = im.copy()
    for q in ((0, 0), (1023, 0), (0, 1023), (1023, 1023)): ImageDraw.floodfill(marca, q, (255, 0, 255), thresh=26)  # sin el fondo blanco
    alfa = Image.fromarray(np.where((np.array(marca) == (255, 0, 255)).all(2), 0, 255).astype('uint8')).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1))
    im.putalpha(alfa); return im.resize((860, 860), Image.LANCZOS)
def apuesta(s, t):
    """El pozo al centro y abajo los dos chefs (grabado con graba_apuesta.ps1)."""
    im = cuadro(s['g'], fuente_t(s, t)); l = fondo(im); z = 1 + .04 * suave(t / s['dura'])
    marco(l, recorte(im, 960, 482, 1110 / z, W, 700), 600)
    for x0, x in ((58, 40), (1446, 560)):
        ImageDraw.Draw(l).rectangle((x - 6, 1326, x + 485, 1882), fill=(222, 164, 62)); l.paste(im.resize((480, 545), Image.LANCZOS, (x0, 200, x0 + 420, 677)), (x, 1332))
    return l
def cierre(s, t):
    im = cuadro(s['g'], s['t0'] + t * .5); return fondo(im)
F = lambda *a, **k: (a, k)

GUION = [  # cortes en múltiplos de 0,4 s: el pulso de la música (150 por minuto)
 dict(pinta=pelea, g=G, t0=81.8, dura=2.4, vel=.55, zoom=640, musica=.75),
 dict(pinta=versus, g=G, t0=68.0, dura=2.4, vel=.8, sonido=.8),
 dict(pinta=apuesta, g='ap1/crear', t0=5.0, dura=3.2, efectos=[('coin_clink.wav', 1.17, .9), ('coin_clink.wav', 1.32, .7)], sonido=0, musica=.5),
 dict(pinta=tablero, g=G, t0=10, dura=3.2, vel=1.5),
 dict(pinta=tablero, g=G, t0=18, dura=3.2, vel=1.6),
 dict(pinta=tablero, g=G, t0=42, dura=2.8, vel=1.8),
 dict(pinta=tablero, g=G, t0=58.3, dura=3.6, vel=1.3, musica=.15, suspenso=10.3),
 dict(pinta=ancha, g=G, t0=63.7, dura=3.6, vel=.85, ancho=1535, h=760, y=690, musica=.2),
 dict(pinta=versus, g=G, t0=69.0, dura=2.0, vel=.8),
 dict(pinta=ancha, g=G, t0=72.1, dura=1.2, ancho=1180, cy=440),
 dict(pinta=pelea, g=G, t0=88.5, dura=2.8),
 dict(pinta=pelea, g=G, t0=77.5, dura=2.4, vel=.85),
 dict(pinta=pelea, g=G, t0=74.7, dura=2.8, vel=.7, zoom=720),
 dict(pinta=pelea, g=G, t0=97.3, dura=3.2, vel=.95, zoom=720),
 dict(pinta=pelea, g=G, t0=107.0, dura=2.4, musica=.3),
 dict(pinta=ancha, g=G, t0=109.3, dura=2.8, vel=.8, ancho=1100, cy=440, musica=.2),
 dict(pinta=cierre, g=G, t0=100, dura=5.2, sonido=0, musica=.7),
]
if __name__ == '__main__':
    if sys.argv[1] == 'muestra':
        o = Image.new('RGB', (324 * len(sys.argv[2:]), 576))
        for k, v in enumerate(sys.argv[2:]):
            i, t = v.split(':'); o.paste(pintar(GUION, int(i), float(t)).resize((324, 576), Image.LANCZOS), (324 * k, 0))
        o.save('D:/tmp_render_vdc/par.png')
    else: trozos(GUION, 'D:/tmp_render_vdc/tt/musica.wav', 'hf/assets/', [int(v) for v in sys.argv[2:]])
