"""Piezas de la interfaz y los efectos de la pelea VS. Se dibujan a 8x y se achican a pixel. Uso: interfaz_pelea.py SALIDA [grupo]"""
import sys, os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
sal = sys.argv[1]; os.makedirs(sal, exist_ok=True); S = 8
def lienzo(w, h): return Image.new('RGBA', (w * S, h * S))
def fin(im, n, w, h):
    r = im.resize((w, h), Image.LANCZOS); a = np.array(r); a[..., 3] = np.where(a[..., 3] < 18, 0, np.where(a[..., 3] > 236, 255, a[..., 3])); Image.fromarray(a).save(f'{sal}/{n}.png', optimize=True)
def masc(w, h, f):
    m = Image.new('L', (w * S, h * S)); f(ImageDraw.Draw(m)); return m
def P(*pts): return [(x * S, y * S) for x, y in pts]
def degrade(w, h, cs, ang=90):
    """Degradado con varios colores: cs = [(t, (r,g,b)), ...]"""
    yy, xx = np.mgrid[0:h * S, 0:w * S]; t = (yy / (h * S - 1)) if ang == 90 else (xx / (w * S - 1)); ts = [c[0] for c in cs]
    return Image.fromarray(np.dstack([np.interp(t, ts, [c[1][k] for c in cs]) for k in range(3)]).astype('uint8')).convert('RGBA')
def pega(im, capa, m): im.paste(capa, (0, 0), m)
def liso(c, im): return Image.new('RGBA', im.size, c)
def crece(m, px): return m.filter(ImageFilter.MaxFilter(int(px * S) // 2 * 2 + 1))
def achica(m, px): return m.filter(ImageFilter.MinFilter(int(px * S) // 2 * 2 + 1))
def metal(im, m, w, h, cs, canto=1.4, borde=(24, 14, 10), oro=None):
    """Pieza con borde oscuro, canto iluminado arriba y sombra abajo."""
    pega(im, liso((*borde, 255), im), crece(m, 1.6))
    if oro: pega(im, degrade(w, h, oro), m); m = achica(m, 1.8); pega(im, liso((*borde, 255), im), m); m = achica(m, .7)
    pega(im, degrade(w, h, cs), m); d = int(canto * S)
    luz = ImageChops.subtract(m, ImageChops.offset(m, d // 2, d)); som = ImageChops.subtract(m, ImageChops.offset(m, -d // 2, -d))
    pega(im, liso((255, 255, 255, 255), im), luz.point(lambda v: v * 95 // 255)); pega(im, liso((0, 0, 0, 255), im), som.point(lambda v: v * 120 // 255)); return m
ORO = [(0, (255, 236, 150)), (.3, (244, 190, 74)), (.55, (190, 118, 36)), (.75, (236, 176, 70)), (1, (120, 66, 22))]
HIERRO = [(0, (112, 118, 132)), (.25, (70, 76, 90)), (.6, (40, 44, 56)), (1, (22, 24, 34))]
MADERA = [(0, (178, 104, 52)), (.4, (136, 72, 34)), (1, (74, 36, 18))]
def remache(im, x, y, r=2.3):
    d = ImageDraw.Draw(im)
    for rr, c in ((r + .9, (24, 14, 10)), (r, (168, 104, 34)), (r * .8, (232, 176, 72)), (r * .35, (255, 244, 190))):
        o = r * .25 if rr < r * .5 else 0; d.ellipse([(x - rr - o) * S, (y - rr - o) * S, (x + rr - o) * S, (y + rr - o) * S], fill=(*c, 255))

def barra():
    W, H = 470, 100; cx, cy, R = 52, 50, 46
    # mango: sale de la sartén y termina en punta inclinada junto al reloj
    mango = lambda d, e=0: d.polygon(P((82, 18 - e), (438 + e, 18 - e), (456 + e, 56 + e), (82, 56 + e)), fill=255)
    im = lienzo(W, H); m = masc(W, H, mango)
    metal(im, m, W, H, [(0, HIERRO[0][1]), (.2, (96, 102, 118)), (.4, (44, 48, 60)), (.6, (26, 28, 38)), (1, (20, 20, 30))], oro=[(0, ORO[0][1]), (.2, ORO[0][1]), (.35, ORO[2][1]), (.5, ORO[3][1]), (.6, ORO[4][1]), (1, ORO[4][1])])
    # canal de la guardia, colgando debajo
    g = masc(W, H, lambda d: d.polygon(P((250, 60), (452, 60), (458, 74), (262, 74)), fill=255)); metal(im, g, W, H, [(0, (60, 64, 78)), (.6, (52, 56, 70)), (.75, (22, 24, 34)), (1, (22, 24, 34))], 1)
    d = ImageDraw.Draw(im)
    d.polygon(P((98, 23), (436, 23), (449, 51), (98, 51)), fill=(18, 9, 12, 255)); d.polygon(P((98, 23), (436, 23), (438, 27), (98, 27)), fill=(6, 3, 5, 255))
    for k in range(1, 10): x = 98 + k * 34; d.polygon(P((x, 23), (x + 1.2, 23), (x + 14.2, 51), (x + 13, 51)), fill=(48, 26, 30, 255))
    d.polygon(P((257, 64), (448, 64), (451, 70), (262, 70)), fill=(8, 10, 20, 255))
    # sartén
    sart = masc(W, H, lambda d: d.ellipse([(cx - R) * S, (cy - R) * S, (cx + R) * S, (cy + R) * S], fill=255)); metal(im, sart, W, H, HIERRO, 1.6, oro=ORO)
    fin(im, 'barra_marco', W, H)
    # relleno blanco con brillo: el juego le pone el color
    r = lienzo(340 + 14, 28); w, h = 354, 28; m = masc(w, h, lambda d: d.polygon(P((0, 0), (338, 0), (351, 28), (0, 28)), fill=255))
    pega(r, degrade(w, h, [(0, (255, 255, 255)), (.12, (255, 255, 255)), (.16, (236, 236, 236)), (.44, (222, 222, 222)), (.5, (186, 186, 186)), (.85, (150, 150, 150)), (1, (108, 108, 108))]), m)
    ray = lienzo(w, h); d = ImageDraw.Draw(ray)
    for x in range(-20, 360, 17): d.polygon(P((x, 0), (x + 7, 0), (x + 20, 28), (x + 13, 28)), fill=(255, 255, 255, 34))
    r = Image.composite(Image.alpha_composite(r, ray), r, m); fin(r, 'barra_relleno', w, h)
    g = lienzo(196, 6); pega(g, degrade(196, 6, [(0, (255, 255, 255)), (.4, (210, 210, 210)), (1, (130, 130, 130))]), masc(196, 6, lambda d: d.polygon(P((0, 0), (191, 0), (194, 6), (5, 6)), fill=255))); fin(g, 'barra_guardia', 196, 6)
    # lo que va encima del relleno: vidrio y tornillos
    v = lienzo(W, H); d = ImageDraw.Draw(v); d.polygon(P((99, 25), (435, 25), (438, 31), (99, 31)), fill=(255, 255, 255, 62))
    for x, y in ((92, 37), (447, 37)): remache(v, x, y)
    fin(v, 'barra_vidrio', W, H)
    # ventana redonda para la cara, y el aro que la cubre
    fin(Image.composite(degrade(100, 100, [(0, (255, 255, 255)), (.6, (190, 190, 190)), (1, (110, 110, 110))]), lienzo(100, 100), masc(100, 100, lambda d: d.ellipse(P((13, 13), (87, 87)), fill=255))), 'cara_fondo', 100, 100)
    a = lienzo(100, 100); aro = masc(100, 100, lambda d: (d.ellipse(P((4, 4), (96, 96)), fill=255), d.ellipse(P((14, 14), (86, 86)), fill=0))); metal(a, aro, 100, 100, HIERRO, 1.5)
    fil = masc(100, 100, lambda d: (d.ellipse(P((3.4, 3.4), (96.6, 96.6)), fill=255), d.ellipse(P((6.4, 6.4), (93.6, 93.6)), fill=0))); pega(a, degrade(100, 100, ORO), fil)
    fil = masc(100, 100, lambda d: (d.ellipse(P((12.5, 12.5), (87.5, 87.5)), fill=255), d.ellipse(P((14.6, 14.6), (85.4, 85.4)), fill=0))); pega(a, degrade(100, 100, ORO[::-1] and [(t, c) for t, c in zip((0, .25, .45, .7, 1), [o[1] for o in ORO[::-1]])]), fil)
    br = masc(100, 100, lambda d: d.arc(P((9, 9), (91, 91)), 200, 262, fill=150, width=int(1.6 * S))); pega(a, liso((255, 255, 255, 255), a), br)
    for k in range(4): t = math.radians(45 + 90 * k); remache(a, 50 + 41 * math.cos(t), 50 + 41 * math.sin(t), 2)
    fin(a, 'cara_aro', 100, 100)

def reloj():
    W = H = 104; c = 52; im = lienzo(W, H); d = ImageDraw.Draw(im)
    for x in (30, 74): m = masc(W, H, lambda d: d.ellipse(P((x - 13, 1), (x + 13, 27)), fill=255)); metal(im, m, W, H, ORO, 1.3)            # campanas
    m = masc(W, H, lambda d: d.rounded_rectangle(P((48, 0), (56, 14)), 2 * S, fill=255)); metal(im, m, W, H, HIERRO, 1)
    m = masc(W, H, lambda d: d.ellipse(P((8, 12), (96, 100)), fill=255)); metal(im, m, W, H, ORO, 1.8)
    d = ImageDraw.Draw(im); d.ellipse(P((16, 20), (88, 92)), fill=(58, 26, 14, 255))
    pega(im, degrade(W, H, [(0, (255, 250, 230)), (.5, (252, 238, 204)), (1, (222, 192, 140))]), masc(W, H, lambda d: d.ellipse(P((18, 22), (86, 90)), fill=255)))
    for k in range(60):
        t = math.radians(k * 6); g = k % 5 == 0; r0, r1 = (29 if g else 31), 33; y = 56
        d.line(P((c + r0 * math.cos(t), y + r0 * math.sin(t)), (c + r1 * math.cos(t), y + r1 * math.sin(t))), fill=(92, 48, 26, 255) if g else (176, 134, 90, 255), width=int((1.7 if g else .8) * S))
    fin(im, 'reloj', W, H)
    fin(Image.composite(liso((255, 255, 255, 255), lienzo(68, 68)), lienzo(68, 68), masc(68, 68, lambda d: d.ellipse(P((1, 1), (67, 67)), fill=255))), 'reloj_tiempo', 68, 68)

def curva(pts, n=14):
    """Contorno suave que pasa por los puntos."""
    o = []; L = len(pts)
    for i in range(L):
        p = [np.array(pts[(i + k) % L], float) for k in (-1, 0, 1, 2)]
        for j in range(n): t = j / n; o.append(tuple(.5 * ((2 * p[1]) + (p[2] - p[0]) * t + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * t * t + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * t ** 3)))
    return o
def icono(im, formas, lineas=(), W=112):
    m = masc(W, W, lambda d: [d.polygon(P(*f), fill=255) for f in formas]); pega(im, liso((0, 0, 0, 255), im), ImageChops.offset(crece(m, 2), 0, int(2.5 * S)).point(lambda v: v * 110 // 255))
    pega(im, liso((44, 20, 16, 255), im), crece(m, 2.2)); pega(im, degrade(W, W, [(0, (255, 255, 255)), (.35, (255, 252, 240)), (.7, (244, 220, 186)), (1, (206, 160, 118))]), m)
    d = ImageDraw.Draw(im); [d.line(P(*l), fill=(92, 46, 34, 255), width=int(2 * S), joint='curve') for l in lineas]
def botones():
    W = 112; c = 56
    datos = {'puno': ((255, 190, 70), (232, 112, 20), (138, 44, 8)), 'patada': ((255, 128, 104), (214, 44, 34), (112, 12, 22)), 'defensa': ((132, 208, 255), (36, 116, 214), (14, 44, 118)), 'salto': ((176, 240, 120), (62, 164, 52), (18, 82, 34))}
    for n, (a, b, o) in datos.items():
        im = lienzo(W, W); d = ImageDraw.Draw(im); d.ellipse(P((5, 9), (107, 111)), fill=(0, 0, 0, 90))
        m = masc(W, W, lambda d: d.ellipse(P((5, 4), (107, 106)), fill=255)); metal(im, m, W, W, HIERRO, 1.8, oro=ORO); d = ImageDraw.Draw(im); d.ellipse(P((15, 14), (97, 96)), fill=(20, 10, 10, 255))
        yy, xx = np.mgrid[0:W * S, 0:W * S] / S; r = np.hypot(xx - 47, yy - 38) / 62; rgb = np.dstack([np.interp(r, (0, .5, 1), (a[k], b[k], o[k])) for k in range(3)]).astype('uint8')
        pega(im, Image.fromarray(rgb).convert('RGBA'), masc(W, W, lambda d: d.ellipse(P((17.5, 16.5), (94.5, 93.5)), fill=255)))
        br = lienzo(W, W); ImageDraw.Draw(br).ellipse(P((29, 19), (83, 50)), fill=(255, 255, 255, 86)); im.alpha_composite(br.filter(ImageFilter.GaussianBlur(2.2 * S)))
        if n == 'puno':   # puño cerrado visto de frente
            icono(im, [curva([(33, 46), (37, 35), (46, 32), (57, 31), (68, 33), (77, 38), (80, 48), (79, 62), (73, 73), (60, 78), (44, 77), (35, 70), (31, 58)])],
                  [[(46, 34), (45, 51)], [(57, 32), (57, 50)], [(68, 34), (68, 50)], [(33, 51), (45, 53), (57, 51), (68, 52), (79, 50)], [(36, 66), (48, 61), (60, 62), (63, 68), (56, 72)]])
        if n == 'patada':  # zapato que golpea
            icono(im, [curva([(33, 30), (49, 27), (52, 44), (60, 52), (74, 56), (83, 63), (83, 71), (68, 74), (44, 75), (32, 73), (31, 52)])], [[(31, 67), (56, 69), (83, 66)], [(52, 45), (45, 48)], [(57, 50), (51, 54)], [(33, 36), (50, 34)]])
            d = ImageDraw.Draw(im)
            for x0, y0, x1, y1 in ((72, 40, 80, 34), (78, 47, 88, 44), (64, 35, 68, 27)): d.line(P((x0, y0), (x1, y1)), fill=(255, 240, 170, 255), width=int(3 * S))
        if n == 'defensa':
            icono(im, [curva([(56, 27), (66, 33), (79, 35), (79, 52), (72, 69), (56, 82), (40, 69), (33, 52), (33, 35), (46, 33)], 8)], [[(56, 34), (56, 74)], [(38, 51), (74, 51)]])
        if n == 'salto':
            for y in (0, 21): icono(im, [[(56, 28 + y), (80, 50 + y), (80, 61 + y), (56, 41 + y), (32, 61 + y), (32, 50 + y)]])
        fin(im, 'boton_' + n, W, W)

def ruido(sem, n=512): r = random.Random(sem); return [r.random() for _ in range(n)]
def brocha(n, w, h, cs, sem, llamas=False):
    """Pincelada inclinada con cerdas en las puntas; con llamas, el borde de arriba se vuelve fuego."""
    im = lienzo(w, h); z = ruido(sem)
    def forma(k):
        def f(d):
            up, dn = [], []
            for i in range(0, 101, 2):
                x = w * i / 100; t = math.sin(math.pi * min(1, max(0, i / 100))) ** .5; a = z[i % 512] - .5
                alto = h * (.24 if llamas else .30) * t * k; y = h * (.70 if llamas else .5)
                up.append((x, y - alto - a * h * .05 - (abs(math.sin(i * .47 + sem)) ** 3 * h * .24 * t * (.5 + z[(i * 3) % 512]) * k if llamas else 0))); dn.append((x, y + alto + a * h * .06))
            d.polygon(P(*up, *dn[::-1]), fill=255)
        return f
    for k, c in cs: pega(im, liso(c, im), masc(w, h, forma(k)))
    fin(im, n, w, h)
def carteles():
    brocha('cartel_combo', 280, 110, [(1.12, (60, 8, 12, 255)), (1, (206, 36, 24, 255)), (.8, (244, 108, 26, 255)), (.52, (255, 178, 48, 255))], 7, True)
    brocha('cartel_anuncio', 620, 120, [(1.1, (255, 196, 70, 235)), (1, (28, 10, 12, 240))], 3)

def estallido(im, cx, cy, r, puntas, sem, cols, hueco=0):
    z = ruido(sem); d = ImageDraw.Draw(im)
    for k, c in cols:
        p = []
        for i in range(puntas * 2):
            t = math.pi * i / puntas + sem; q = r * k * ((.72 + .38 * z[i]) if i % 2 == 0 else (.36 + .1 * z[i])); p.append((cx + q * math.cos(t), cy + q * math.sin(t)))
        d.polygon(P(*p), fill=c)
    if hueco > 0: im.paste((0, 0, 0, 0), (0, 0), masc(im.width // S, im.height // S, lambda d: d.polygon(P(*[(cx + hueco * (1 if i % 2 else .55) * math.cos(math.pi * i / puntas + sem), cy + hueco * (1 if i % 2 else .55) * math.sin(math.pi * i / puntas + sem)) for i in range(puntas * 2)]), fill=255)))
def efectos():
    C = 112
    pal = {'golpe': [(1.12, (120, 40, 8, 255)), (1, (255, 128, 24, 255)), (.76, (255, 212, 64, 255)), (.48, (255, 255, 236, 255))], 'fuerte': [(1.12, (72, 6, 26, 255)), (1, (226, 30, 40, 255)), (.8, (255, 128, 28, 255)), (.58, (255, 226, 92, 255)), (.36, (255, 255, 255, 255))], 'bloqueo': [(1.12, (16, 34, 96, 255)), (1, (48, 140, 244, 255)), (.74, (142, 222, 255, 255)), (.46, (255, 255, 255, 255))]}
    for n, cols in pal.items():
        h = Image.new('RGBA', (C * 5, C))
        for f, (r, hu) in enumerate(((22, 0), (46, 0), (50, 13), (52, 30), (53, 43))):
            im = lienzo(C, C); estallido(im, C / 2, C / 2, r, 11 if n != 'fuerte' else 14, len(n) + f * .13, cols, hu); h.paste(im.resize((C, C), Image.LANCZOS), (f * C, 0))
        h.save(f'{sal}/fx_{n}.png', optimize=True)
    h = Image.new('RGBA', (96 * 5, 64)); z = ruido(21)                        # polvo que se abre y se deshace
    for f in range(5):
        im = lienzo(96, 64); q = f / 4
        for c, e in (((118, 96, 78, 255), 1.5), ((226, 206, 180, 255), 0), ((252, 242, 224, 255), -2.6)):
            d = ImageDraw.Draw(im)
            for k in range(9):
                x = 48 + (k - 4) * (3.5 + 5.6 * q) ; y = 50 - 16 * q * z[k] - (4 - abs(k - 4)) * 2.2; r = max(0, (6 + 7 * z[k + 20]) * (1 - .72 * q * q) + e)
                if r > 1.5: d.ellipse(P((x - r, y - r - (2 if e < 0 else 0)), (x + r, y + r - (2 if e < 0 else 0))), fill=c)
        im = im.resize((96, 64), Image.LANCZOS); im.putalpha(im.split()[3].point(lambda v, q=q: int(v * (1 - .5 * q)))); h.paste(im, (f * 96, 0))
    h.save(f'{sal}/fx_polvo.png', optimize=True)
    h = Image.new('RGBA', (96 * 6, 128))                                        # aura de fuego del combo
    for f in range(6):
        im = lienzo(96, 128); fa = f / 6 * 2 * math.pi
        for k, c in ((1, (214, 40, 20, 255)), (.8, (255, 122, 24, 255)), (.56, (255, 206, 62, 255)), (.3, (255, 250, 206, 255))):
            up = []
            for i in range(0, 49):
                t = i / 48; b = math.sin(math.pi * t); y = b ** .7 * 78 * k + b * (abs(math.sin(t * 15 + fa)) ** 2 * 26 + abs(math.sin(t * 9 - fa * 2)) ** 3 * 18) * k; up.append((48 + (t - .5) * 84 * (.45 + .55 * k) + 3 * math.sin(fa + y / 12), 120 - y))
            ImageDraw.Draw(im).polygon(P(*up, *[(48 + 40 * k * math.cos(a), 118 + 7 * k * math.sin(a)) for a in np.linspace(0, math.pi, 12)]), fill=c)
        h.paste(im.resize((96, 128), Image.LANCZOS), (f * 96, 0))
    h.save(f'{sal}/fx_fuego.png', optimize=True)
    im = lienzo(180, 56); d = ImageDraw.Draw(im); z = ruido(5)                  # grieta en el piso
    for k in range(13):
        t = 2 * math.pi * k / 13 + z[k] * .3; x, y, L = 90, 28, 26 + 54 * z[k + 30]; an = 5.0
        for j in range(5):
            nx = x + L / 5 * math.cos(t + (z[k * 5 + j] - .5) * 1.1); ny = y + L / 5 * .32 * math.sin(t + (z[k * 5 + j] - .5) * 1.1); an -= .85
            d.line(P((x, y + .9), (nx, ny + .9)), fill=(255, 246, 226, 150), width=int(an * S * .5)); d.line(P((x, y), (nx, ny)), fill=(26, 20, 30, 255), width=max(3, int(an * S * .55))); x, y = nx, ny
    d.ellipse(P((78, 24), (102, 32)), fill=(26, 20, 30, 255)); fin(im, 'fx_grieta', 180, 56)
    im = Image.new('RGBA', (480 * 2, 270 * 2)); d = ImageDraw.Draw(im); z = ruido(9)  # líneas de velocidad hacia el centro
    for k in range(120):
        t = 2 * math.pi * k / 120 + z[k] * .05; r = .46 + .4 * z[(k * 7) % 512]; an = .004 + .013 * z[(k * 3) % 512]; q = lambda a, rr: (480 + 620 * rr * math.cos(a), 270 + 620 * rr * .62 * math.sin(a))
        d.polygon([q(t, r), q(t - an, 1.5), q(t + an, 1.5)], fill=(255, 255, 255, 235))
    im.resize((480, 270), Image.LANCZOS).save(f'{sal}/fx_lineas.png', optimize=True)
    yy, xx = np.mgrid[0:270, 0:480]; r = np.hypot((xx - 240) / 240, (yy - 135) / 135); a = np.clip((r - .72) / .62, 0, 1) ** 1.4 * 255
    Image.fromarray(np.dstack([np.full_like(a, 255)] * 3 + [a]).astype('uint8')).save(f'{sal}/fx_borde.png', optimize=True)
    im = lienzo(24, 24); d = ImageDraw.Draw(im); d.polygon(P((3, 19), (9, 3), (21, 9), (15, 21)), fill=(20, 60, 140, 255)); d.polygon(P((5, 18), (10, 5), (19, 10), (14, 19)), fill=(120, 206, 255, 255)); d.polygon(P((6, 16), (10, 5), (13, 7)), fill=(240, 252, 255, 255)); fin(im, 'fx_vidrio', 24, 24)

def fondo():
    """La cocina del restaurante de noche, armada con los muebles del juego. 1600x700, se muestra al doble."""
    A = 'Assets/_Projet/Art/Furniture/Kitchen/'; W, H, ZO = 1600, 760, 455; z = ruido(77, 4000); im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im)
    yy = np.linspace(0, 1, ZO); d_ = [(0, (44, 24, 22)), (.35, (104, 58, 40)), (1, (150, 92, 58))]
    for y in range(ZO): d.line([(0, y), (W, y)], fill=tuple(int(np.interp(yy[y], [c[0] for c in d_], [c[1][k] for c in d_])) for k in range(3)))
    for k in range(260): x, y = int(z[k] * W), int(z[k + 900] * 270); L = 3 + int(z[k + 1800] * 12); d.line([(x, y), (x + L, y)], fill=(138, 84, 58) if k % 2 else (98, 56, 40))   # estuco
    f = 0
    for y in range(272, ZO, 15):                                                         # azulejos
        for x in range(-(f % 2) * 15, W, 30):
            v = z[(x * 7 + y * 13) % 3999]; c = np.array([52, 104, 108]) + (v - .5) * 26 + (8 if y < 330 else 0); c = c.astype(int)
            d.rectangle([x, y, x + 28, y + 13], fill=tuple(c)); d.line([(x, y), (x + 28, y)], fill=tuple(np.minimum(c + 44, 255))); d.line([(x, y), (x, y + 13)], fill=tuple(np.minimum(c + 24, 255))); d.line([(x, y + 13), (x + 28, y + 13)], fill=tuple((c * .6).astype(int)))
            if v > .8: d.line([(x + 5, y + 4), (x + 11, y + 4)], fill=(190, 226, 220))
        f += 1
    def viga(x0, y0, x1, y1):
        d.rectangle([x0, y0, x1, y1], fill=(98, 52, 28)); hor = x1 - x0 > y1 - y0
        for k in range(26):
            t = z[k + x0 % 900]
            if hor: y = y0 + int(t * (y1 - y0)); x = x0 + int(z[k + 50] * (x1 - x0)); d.line([(x, y), (x + 160, y)], fill=(128, 72, 38) if k % 2 else (72, 36, 20))
            else: x = x0 + int(t * (x1 - x0)); y = y0 + int(z[k + 50] * (y1 - y0)); d.line([(x, y), (x, y + 60)], fill=(128, 72, 38) if k % 2 else (72, 36, 20))
        if hor: d.line([(x0, y0), (x1, y0)], fill=(176, 108, 58), width=2); d.rectangle([x0, y1 - 2, x1, y1], fill=(44, 22, 14))
        else: d.line([(x0, y0), (x0, y1)], fill=(176, 108, 58), width=2); d.rectangle([x1 - 2, y0, x1, y1], fill=(44, 22, 14))
    viga(0, 262, W, 274); viga(0, 92, W, 116)
    for x in (24, 404, 1172, 1552): viga(x, 0, x + 24, ZO)
    def ventana(x, y, w=150, h=108):
        d.rectangle([x - 7, y - 7, x + w + 7, y + h + 7], fill=(44, 22, 14)); d.rectangle([x - 5, y - 5, x + w + 5, y + h + 5], fill=(142, 82, 44)); d.line([(x - 5, y - 5), (x + w + 5, y - 5)], fill=(206, 136, 78), width=2)
        for q in range(h): d.line([(x, y + q), (x + w, y + q)], fill=(int(18 + q * .28), int(26 + q * .34), int(66 + q * .55)))
        for k in range(26): d.point((x + int(z[k + x] * w), y + int(z[k + x + 40] * h * .7)), fill=(255, 250, 214))
        d.ellipse([x + w - 46, y + 12, x + w - 24, y + 34], fill=(255, 246, 206)); d.ellipse([x + w - 52, y + 9, x + w - 31, y + 30], fill=(26, 36, 82))
        pts = [(x, y + h)] + [(x + q, y + h - 14 - int(15 * abs(math.sin(q * .027 + x)) + 6 * math.sin(q * .11))) for q in range(0, w + 1, 3)] + [(x + w, y + h)]; d.polygon(pts, fill=(14, 18, 42))
        d.rectangle([x + w // 2 - 3, y, x + w // 2 + 3, y + h], fill=(142, 82, 44)); d.rectangle([x, y + h // 2 - 2, x + w, y + h // 2 + 3], fill=(142, 82, 44)); d.rectangle([x - 12, y + h + 5, x + w + 12, y + h + 13], fill=(164, 98, 54)); d.rectangle([x - 12, y + h + 11, x + w + 12, y + h + 14], fill=(70, 34, 20))
    ventana(220, 134); ventana(1230, 134)
    def mueble(n, x, base, k, sombra=True):
        t = Image.open(A + n + '.png').convert('RGBA'); t = t.crop(t.getbbox()); t = t.resize((round(t.width * k), round(t.height * k)), 0)
        if sombra: so = Image.new('RGBA', im.size); ImageDraw.Draw(so).ellipse([x - t.width // 2 - 8, base - 9, x + t.width // 2 + 8, base + 11], fill=(6, 8, 20, 130)); im.alpha_composite(so.filter(ImageFilter.GaussianBlur(4)))
        im.alpha_composite(t, (x - t.width // 2, base - t.height))
    # piso de damero en perspectiva, con brillo de lustrado
    a = np.array(im); Y, X = np.mgrid[ZO:H, 0:W]; q = (Y - ZO + 34) / 34.0; u = (X - W / 2) / q / 46; v = 9.4 * np.log(q); par = (np.floor(u + 1000).astype(int) + np.floor(v).astype(int)) % 2; fu, fv = u - np.floor(u), v - np.floor(v)
    col = np.where(par[..., None] == 0, np.array([226, 214, 190]), np.array([46, 82, 116])).astype(float); junta = (fu < .035) | (fv < .06); luz = (fv < .16) & ~junta
    col = np.where(luz[..., None], col * 1.0 + 18, col); col = np.where(junta[..., None], col * .62, col); prof = np.clip((Y - ZO) / 190, 0, 1)
    centro = np.exp(-(((X - W / 2) / 620.) ** 2 + ((Y - 520) / 95.) ** 2)); col *= (.60 + .22 * prof + .42 * centro)[..., None]; col += (centro * 22)[..., None] * np.array([1, .75, .4])
    a[ZO:H, :, :3] = np.clip(col, 0, 255); a[ZO:H, :, 3] = 255; im.paste(Image.fromarray(a)); d = ImageDraw.Draw(im)
    d.rectangle([0, ZO - 7, W, ZO + 3], fill=(58, 30, 20)); d.line([(0, ZO - 7), (W, ZO - 7)], fill=(150, 90, 52), width=2)
    so = Image.new('RGBA', im.size); ImageDraw.Draw(so).rectangle([0, ZO + 3, W, ZO + 16], fill=(6, 10, 26, 120)); im.alpha_composite(so.filter(ImageFilter.GaussianBlur(4))); d = ImageDraw.Draw(im)
    for n, x, y, k in (('Shelves/wall_shelf_spices', 520, 214, 3), ('Shelves/wall_shelf_spices', 1080, 214, 3), ('Stations/rack_pots_pans', 660, 250, 2), ('Stations/rack_pots_pans', 940, 250, 2), ('Lote06/porta_comandas_pared', 480, 366, .62), ('Lote06/indicador_pedidos_muro', 1118, 352, .62)): mueble(n, x, y, k, False)
    for n, x, k in (('Stations/station_refrigerator_tall', 100, 3), ('Lote04/shelf_pantry_wood_front', 1492, .74), ('Stations/station_sink_double', 296, 3), ('Stations/station_grill_iron', 1300, 3), ('Stations/station_oven_stone', 800, 4), ('Stations/station_stove_pro', 600, 3), ('Stations/station_mesaamasado', 1000, 3)): mueble(n, x, ZO + 14, k)
    # guirnalda de banderines
    d = ImageDraw.Draw(im); cs = ((206, 52, 40), (246, 190, 66), (70, 150, 84), (60, 118, 190), (240, 232, 214)); ant = None
    for k in range(0, 101):
        x = 36 + k * 15.3; y = 118 + 26 * abs(math.sin(k / 100 * math.pi * 4)) ** 1.0
        if ant: d.line([ant, (x, y)], fill=(40, 22, 16), width=2)
        ant = (x, y)
        if k % 3 == 1: c = cs[k // 3 % 5]; d.polygon([(x - 11, y), (x + 11, y), (x, y + 21)], fill=(34, 16, 14)); d.polygon([(x - 9, y + 1), (x + 9, y + 1), (x, y + 18)], fill=c); d.polygon([(x - 9, y + 1), (x - 2, y + 1), (x, y + 17)], fill=tuple(min(255, q + 34) for q in c))
    # lámparas de cobre con su luz
    lz = np.zeros((H, W)); yy, xx = np.mgrid[0:H, 0:W]
    for x in (150, 450, 800, 1150, 1450):
        d.rectangle([x - 1, 0, x + 1, 52], fill=(24, 14, 12)); d.polygon([(x - 8, 50), (x + 8, 50), (x + 34, 82), (x - 34, 82)], fill=(40, 18, 12)); d.polygon([(x - 6, 52), (x + 6, 52), (x + 31, 80), (x - 31, 80)], fill=(190, 92, 44)); d.polygon([(x - 6, 52), (x - 1, 52), (x - 12, 80), (x - 31, 80)], fill=(240, 152, 88)); d.ellipse([x - 13, 76, x + 13, 92], fill=(255, 244, 200)); d.ellipse([x - 8, 78, x + 8, 89], fill=(255, 255, 240))
        dy = (yy - 84); lz += np.where(dy > 0, np.exp(-((xx - x) / (30 + dy * .62)) ** 2) * np.exp(-dy / 270.) * .62, 0) + np.exp(-(((xx - x) / 46.) ** 2 + (dy / 34.) ** 2)) * .5
    lz += .5 * np.exp(-(((xx - 800) / 120.) ** 2 + ((yy - 400) / 80.) ** 2))
    a = np.array(im).astype(float); a[..., :3] = a[..., :3] * (.66 + .50 * np.clip(lz, 0, 1))[..., None] + np.clip(lz, 0, 1.1)[..., None] * np.array([40, 24, 6]); vi = np.clip(1.12 - (np.abs(xx - W / 2) / (W / 2)) ** 3 * .42 - np.clip((90 - yy) / 90, 0, 1) * .25, 0, 1); a[..., :3] *= vi[..., None]
    Image.fromarray(np.clip(a, 0, 255).astype('uint8')).convert('RGB').save(f'{sal}/fondo_cocina.png', optimize=True)

G = {'fondo': fondo, 'barra': barra, 'reloj': reloj, 'botones': botones, 'carteles': carteles, 'efectos': efectos}
for n in sys.argv[2:] or G: G[n]()
