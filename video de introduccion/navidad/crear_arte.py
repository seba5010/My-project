# Dibuja el decorado navideño del video (noche, nieve, árbol, luces, regalos) en pixel art.
# Lienzo lógico 640x360 que se amplía x3 sin suavizar. Los edificios, faroles, pileta y puestos son los de la plaza del juego: se leen en memoria,
# los archivos originales no se tocan y la torre roja va tal cual, sin nieve encima ni retoques.
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.dirname(os.path.abspath(__file__))
ARTE = os.path.join(ROOT, "..", "..", "Assets", "_Projet")
DECO = os.path.join(ARTE, "Resources", "Decorations")
FACH = os.path.join(ARTE, "Art", "Exterior", "Facades")
TIEN = os.path.join(ARTE, "Art", "Exterior", "Stores")
PLAZA = os.path.join(ARTE, "Art", "Environment", "PlazaV2")
OUT = os.path.join(ROOT, "assets", "art")
W, H, K = 640, 360, 3
SUELO = 268          # línea donde se apoyan faroles y puestos
PISO = 236           # línea de los edificios al fondo de la plaza
LUCES = [(255, 86, 74), (255, 201, 71), (92, 214, 120), (92, 178, 255), (240, 120, 230)]


def mezcla(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def rampa(pts, t):
    for (t0, c0), (t1, c1) in zip(pts, pts[1:]):
        if t <= t1:
            return mezcla(c0, c1, (t - t0) / (t1 - t0))
    return pts[-1][1]


def brillo(size, x, y, r, col, fuerza=1.0):
    """Resplandor radial suave como capa RGBA."""
    yy, xx = np.mgrid[0:size[1], 0:size[0]]
    d = np.sqrt((xx - x) ** 2 + (yy - y) ** 2) / r
    a = np.clip(1 - d, 0, 1) ** 2 * 255 * fuerza
    out = np.zeros((size[1], size[0], 4), np.uint8)
    out[..., :3] = col
    out[..., 3] = a.astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def cielo():
    rnd = random.Random(7)
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    pts = [(0, (12, 16, 48)), (.35, (24, 34, 84)), (.62, (52, 62, 124)), (.8, (110, 98, 158)), (1, (150, 130, 176))]
    for y in range(H):
        t = min(1, y / 250)
        for paso in (0,):
            d.line([(0, y), (W, y)], fill=rampa(pts, round(t * 26) / 26) + (255,))
    for _ in range(210):
        x, y = rnd.randrange(W), int(rnd.random() ** 1.4 * 190)
        c = rnd.choice([(255, 255, 255), (206, 220, 255), (255, 236, 196)])
        a = rnd.randint(90, 255)
        d.point((x, y), fill=c + (a,))
        if rnd.random() < .12:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                d.point((x + dx, y + dy), fill=c + (a // 3,))
    # luna con halo
    im.alpha_composite(brillo((W, H), 92, 52, 80, (190, 205, 255), .55))
    s = 6
    m = Image.new("RGBA", (40 * s, 40 * s))
    dm = ImageDraw.Draw(m)
    dm.ellipse([4 * s, 4 * s, 36 * s, 36 * s], fill=(244, 240, 214, 255))
    for cx, cy, r in ((14, 15, 4), (25, 24, 5), (26, 12, 2.4), (15, 27, 2.6)):
        dm.ellipse([(cx - r) * s, (cy - r) * s, (cx + r) * s, (cy + r) * s], fill=(221, 214, 190, 255))
    im.alpha_composite(m.resize((40, 40), Image.LANCZOS), (72, 32))
    # nubes
    for cx, cy, w in ((250, 50, 90), (470, 40, 110), (590, 92, 80), (180, 104, 70)):
        c = Image.new("RGBA", (W, H)); dc = ImageDraw.Draw(c)
        for _ in range(16):
            x = cx + rnd.uniform(-w / 2, w / 2); r = rnd.uniform(5, 12) * (1 - abs(x - cx) / w)
            dc.ellipse([x - r * 2, cy - r, x + r * 2, cy + r * .6], fill=(150, 160, 214, 60))
        im.alpha_composite(c)
    return im


def cerros(im):
    rnd = random.Random(3)
    d = ImageDraw.Draw(im)
    capas = [(188, 26, .011, (74, 84, 150), (188, 200, 240), 1.3), (214, 20, .017, (58, 68, 130), (166, 182, 230), 4.0),
             (236, 13, .026, (44, 54, 108), (150, 168, 220), 2.2)]
    for base, amp, f, col, nieve, fase in capas:
        for x in range(W):
            y = base + amp * math.sin(x * f + fase) + amp * .5 * math.sin(x * f * 2.7 + fase * 2) + 2 * math.sin(x * .31)
            y = int(y)
            d.line([(x, y), (x, H)], fill=col + (255,))
            g = int(7 + 5 * math.sin(x * .19 + fase) + rnd.random() * 4)
            d.line([(x, y), (x, y + g)], fill=nieve + (255,))
            d.line([(x, y + g), (x, y + g + 3)], fill=mezcla(nieve, col, .55) + (255,))
    # pinos lejanos
    for _ in range(64):
        x = rnd.randrange(W); y = rnd.randint(238, 262); h = rnd.randint(14, 30)
        for k in range(h):
            w = (k / h) * h * .34 * (0.65 + 0.35 * ((k % 6) / 5))
            c = (26, 46, 74) if k % 6 else (178, 194, 236)
            d.line([(x - w, y - h + k), (x + w, y - h + k)], fill=c + (255,))
            if k % 6 > 3:
                d.line([(x - w, y - h + k), (x, y - h + k)], fill=(38, 64, 92, 255))


def suelo(im):
    """Explanada nevada con el anillo de piedra de la plaza."""
    rnd = random.Random(11)
    nr = np.random.default_rng(4)
    a = np.array(im)
    # manchas suaves e irregulares, no un patrón repetido
    ruido = np.zeros((H, W), np.float32)
    for esc, peso in ((46, 1.0), (20, .6), (9, .35)):
        g = nr.random((H // max(1, esc // 3) + 3, W // esc + 3)).astype(np.float32)
        ruido += np.array(Image.fromarray(g).resize((W, H), Image.BICUBIC)) * peso
    ruido = (ruido - ruido.mean()) / ruido.std()
    cx, cy = 318, 332
    for x in range(W):
        y0 = int(PISO + 2 * math.sin(x * .03) + 1.5 * math.sin(x * .083 + 1))
        for y in range(y0, H):
            t = (y - y0) / (H - y0)
            c = rampa([(0, (170, 184, 236)), (.12, (206, 218, 252)), (.45, (180, 196, 242)), (1, (132, 150, 214))], t)
            n = ruido[y, x]
            c = mezcla(c, (246, 250, 255), .5) if n > 1.0 else mezcla(c, (232, 240, 255), .3) if n > .45 else mezcla(c, (112, 130, 200), .28) if n < -1.1 else c
            # anillo empedrado en perspectiva
            e = math.hypot((x - cx) / 372, (y - cy) / 62)
            if .70 < e < .93 and y > PISO + 8:
                borde = min(e - .70, .93 - e)
                ang = math.atan2((y - cy) / 62, (x - cx) / 372)
                fila = int((e - .70) / .058)
                junta = (e - .70) % .058 < .010 or ((ang * 46 + (fila % 2) * .5) % 1) < .09
                p = (74, 84, 142) if junta else mezcla((112, 122, 178), (138, 148, 202), (math.sin(int(ang * 46 + (fila % 2) * .5) * 12.9 + fila * 7.1) + 1) / 2)
                if n > .35 or borde < .018 + .012 * math.sin(ang * 30):   # nieve que tapa parte de las piedras
                    p = mezcla(p, (226, 235, 255), .72)
                c = p
            a[y, x, :3] = c
    im2 = Image.fromarray(a)
    d = ImageDraw.Draw(im2)
    for _ in range(240):
        x, y = rnd.randrange(W), rnd.randint(PISO + 8, H - 1)
        d.point((x, y), fill=(255, 255, 255, 255))
    return im2


def con_nieve(sprite, rnd, grosor=4, minimo=0, ymax=None):
    """Capa de nieve sobre el borde superior de un sprite."""
    a = np.array(sprite)
    h, w = a.shape[:2]
    al = a[..., 3] > 140
    fase = rnd.random() * 9
    tope = [int(np.nonzero(al[:, x])[0][0]) if al[:, x].any() else 9999 for x in range(w)]
    for x in range(w):
        ys = np.nonzero(al[:, x])[0]
        if not len(ys):
            continue
        y = min(tope[max(0, x - 4):x + 5])       # empareja tejas y calados
        y = y if ys[0] - y < 14 else ys[0]
        if ymax is not None and y > ymax:
            continue
        g = max(1, int(round(grosor + 1.6 * math.sin(x * .33 + fase) + 1.1 * math.sin(x * .9 + fase * 2))))
        for k in range(-2, g):
            if 0 <= y + k < h:
                c = (255, 255, 255) if k < g * .4 else (222, 232, 255) if k < g - 1 else (160, 178, 228)
                a[y + k, x] = c + (255,)
    return Image.fromarray(a)


def arbol(w=186, h=232):
    """Pino navideño: capas de ramas con agujas, nieve en las puntas, guirnalda dorada y esferas."""
    s = 3
    rnd = random.Random(24)
    im = Image.new("RGBA", (w * s, (h + 14) * s))
    d = ImageDraw.Draw(im)
    cx = w * s / 2
    pie = h * s
    # tronco y macetero
    d.rectangle([cx - 9 * s, pie - 34 * s, cx + 9 * s, pie - 8 * s], fill=(74, 44, 34, 255))
    for i in range(9):
        x = cx - 8 * s + i * 2 * s
        d.line([(x, pie - 34 * s), (x + rnd.randint(-3, 3), pie - 8 * s)], fill=mezcla((112, 70, 48), (48, 28, 26), i / 8) + (255,), width=s)
    d.polygon([(cx - 24 * s, pie - 18 * s), (cx + 24 * s, pie - 18 * s), (cx + 18 * s, pie + 8 * s), (cx - 18 * s, pie + 8 * s)], fill=(150, 40, 44, 255))
    for i in range(24):
        x = cx - 23 * s + i * 2 * s
        c = rampa([(0, (206, 74, 66)), (.3, (188, 54, 56)), (1, (92, 22, 38))], i / 23)
        x2 = cx + (x - cx) * .76
        d.line([(x, pie - 18 * s), (x2, pie + 8 * s)], fill=c + (255,), width=2 * s)
    d.rectangle([cx - 26 * s, pie - 21 * s, cx + 26 * s, pie - 15 * s], fill=(222, 164, 62, 255))
    d.rectangle([cx - 26 * s, pie - 21 * s, cx + 26 * s, pie - 19 * s], fill=(255, 220, 130, 255))
    d.rectangle([cx - 4 * s, pie - 16 * s, cx + 4 * s, pie + 6 * s], fill=(236, 186, 84, 255))

    niveles = 9
    copa0, copa1 = 14 * s, pie - 24 * s
    bordes = []
    for n in range(niveles - 1, -1, -1):          # de abajo hacia arriba
        t = (n + 1) / niveles
        y_top = copa0 + (copa1 - copa0) * (n / niveles) * .97 - (6 * s if n else 0)
        y_bot = copa0 + (copa1 - copa0) * ((n + 1) / niveles)
        r_bot = (w * s / 2 - 6 * s) * (t ** .92)
        r_top = r_bot * .28
        # sombra bajo la capa
        for paso in range(26):
            u = paso / 25
            yy = y_top + (y_bot - y_top) * u
            rr = r_top + (r_bot - r_top) * u ** .8
            d.line([(cx - rr * .93, yy), (cx + rr * .93, yy)], fill=(12, 48, 46, 255), width=2 * s)
        ramas = int(60 + 130 * t)
        lote = []
        for _ in range(ramas):
            u = rnd.random() ** .7
            ang = rnd.uniform(-1, 1)
            lote.append((u, ang))
        lote.sort()
        for u, ang in lote:
            rr = r_top + (r_bot - r_top) * u
            x = cx + ang * rr
            y = y_top + (y_bot - y_top) * (u - .06 * math.cos(ang * 3)) + (1 - ang * ang) * 3 * s
            luz = .52 - .42 * ang - .18 * u + rnd.uniform(-.12, .12)
            c = rampa([(0, (10, 44, 46)), (.3, (18, 78, 62)), (.55, (36, 116, 74)), (.8, (74, 158, 88)), (1, (140, 204, 120))], max(0, min(1, luz)))
            largo = rnd.uniform(6, 11) * s
            for k in range(9):
                av = ang * .9 + (k - 4) * .2 + rnd.uniform(-.07, .07)
                L = largo * (1 - abs(k - 4) * .09)
                ex, ey = x + math.sin(av) * L, y + math.cos(av) * L * .72
                cc = mezcla(c, (6, 34, 40), .28) if k % 2 else c
                d.line([(x, y), (ex, ey)], fill=cc + (255,), width=max(1, int(s * .8)))
        # puntas del borde inferior con nieve
        puntas = max(3, int(r_bot / (8.5 * s)))
        for i in range(-puntas, puntas + 1):
            u = i / puntas
            x = cx + u * r_bot * .97
            y = y_bot + (1 - u * u) * 5 * s + rnd.uniform(-1.5, 1.5) * s
            luz = .55 - .4 * u
            c = rampa([(0, (12, 52, 50)), (.5, (34, 112, 72)), (1, (92, 176, 96))], max(0, min(1, luz)))
            for k in range(11):
                av = u * .8 + (k - 5) * .22
                L = rnd.uniform(6, 9) * s
                d.line([(x, y - 3 * s), (x + math.sin(av) * L, y - 3 * s + math.cos(av) * L * .8)], fill=c + (255,), width=s)
            if rnd.random() < .82:
                r = rnd.uniform(3.4, 5.6) * s
                d.ellipse([x - r * 1.25, y - 5 * s - r * .5, x + r * 1.25, y - 5 * s + r * .72], fill=(158, 180, 228, 255))
                d.ellipse([x - r * 1.2, y - 6 * s - r * .5, x + r * 1.05, y - 6 * s + r * .5], fill=(236, 243, 255, 255))
        bordes.append((y_top, y_bot, r_top, r_bot))
    bordes.reverse()
    # guirnalda dorada
    for n in (1, 3, 5, 7):
        yt, yb, _, rb = bordes[n]
        pts = []
        for i in range(41):
            u = i / 40 * 2 - 1
            rr = rb * .86
            pts.append((cx + u * rr, yt + (yb - yt) * (.18 + .3 * (u + 1) / 2) + (1 - u * u) * 9 * s))
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            d.line([(x0, y0 + 1.4 * s), (x1, y1 + 1.4 * s)], fill=(128, 72, 30, 255), width=3 * s)
            d.line([(x0, y0), (x1, y1)], fill=(232, 174, 66, 255), width=2 * s)
        for x, y in pts[::2]:
            d.ellipse([x - s, y - 1.2 * s, x + s * .6, y + s * .4], fill=(255, 236, 168, 255))
    # esferas
    cols = [((214, 48, 58), (108, 14, 40)), ((240, 184, 66), (140, 76, 24)), ((70, 132, 222), (24, 48, 122)), ((196, 76, 190), (84, 22, 98)), ((236, 240, 252), (126, 140, 190))]
    k = 0
    for n in range(1, 9):
        yt, yb, rt, rb = bordes[n]
        cant = 1 + n // 2 + (n > 5)
        for i in range(cant):
            u = ((i + .5) / cant * 2 - 1) * .8 + (.13 if n % 2 else -.1)
            x = cx + u * rb * .92
            y = yb - 1.5 * s + (1 - u * u) * 4 * s
            r = (3.3 + .28 * n) * s
            c, o = cols[k % len(cols)]; k += 1
            d.ellipse([x - r * 1.12, y - r * 1.12, x + r * 1.12, y + r * 1.12], fill=(18, 26, 48, 255))
            for q in range(12):
                f = q / 11
                rr = r * (1 - f)
                d.ellipse([x - rr - f * r * .3, y - rr - f * r * .32, x + rr - f * r * .3, y + rr - f * r * .32], fill=mezcla(o, mezcla(c, (255, 255, 255), .25), f ** .7) + (255,))
            d.ellipse([x - r * .55, y - r * .62, x - r * .1, y - r * .22], fill=(255, 255, 255, 255))
            d.rectangle([x - s, y - r - 2 * s, x + s, y - r + .4 * s], fill=(236, 200, 110, 255))
    # luces: posiciones en espiral
    pos = []
    for n in range(9):
        yt, yb, rt, rb = bordes[n]
        cant = 2 + n
        for i in range(cant):
            u = ((i + (.25 if n % 2 else .72)) / cant * 2 - 1) * .88
            pos.append(((cx + u * rb * .8) / s, (yt + (yb - yt) * .62 + (1 - u * u) * 5 * s) / s))
    fin = im.resize((w, h + 14), Image.LANCZOS)
    al = fin.getchannel("A").point(lambda v: 255 if v > 110 else 0)
    fin.putalpha(al)
    # contorno oscuro
    borde = al.filter(ImageFilter.MaxFilter(3))
    base = Image.new("RGBA", fin.size, (10, 22, 42, 0)); base.putalpha(borde)
    base.paste(Image.new("RGBA", fin.size, (10, 22, 42, 255)), (0, 0), borde)
    base.alpha_composite(fin)
    return base, pos


def bombillas(size, pos, turno, total, r=2, halo=11):
    """Capa de luces encendidas (una de cada `total`) con resplandor."""
    capa = Image.new("RGBA", size)
    arr = np.zeros((size[1], size[0], 4), np.float32)
    yy, xx = np.mgrid[0:size[1], 0:size[0]]
    for i, (x, y) in enumerate(pos):
        if i % total != turno:
            continue
        c = LUCES[i % len(LUCES)]
        dd = np.sqrt((xx - x) ** 2 + (yy - y) ** 2) / halo
        a = np.clip(1 - dd, 0, 1) ** 2 * .75
        arr[..., :3] = np.where((a > arr[..., 3])[..., None], c, arr[..., :3])
        arr[..., 3] = np.maximum(arr[..., 3], a)
    arr[..., 3] *= 255
    capa = Image.fromarray(arr.astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(capa)
    for i, (x, y) in enumerate(pos):
        if i % total != turno:
            continue
        c = LUCES[i % len(LUCES)]
        x, y = int(round(x)), int(round(y))
        d.rectangle([x - 1, y - 1, x + 1, y + 1], fill=mezcla(c, (255, 255, 255), .25) + (255,))
        d.point((x, y), fill=(255, 255, 255, 255)); d.point((x - 1, y - 1), fill=(255, 255, 255, 255))
        d.point((x, y - 2), fill=c + (255,)); d.point((x, y + 2), fill=c + (255,))
    return capa


def cable(d, pts, pos, cada=9):
    """Cable colgante entre puntos, guarda dónde va cada bombilla."""
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = int(abs(x1 - x0))
        comba = 4 + abs(x1 - x0) * .07
        ant = None
        for i in range(n + 1):
            t = i / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + comba * 4 * t * (1 - t)
            if ant:
                d.line([ant, (x, y)], fill=(18, 40, 38, 255))
            ant = (x, y)
            if i % cada == cada // 2:
                pos.append((x, y + 2))


def regalo(w, h, c, cinta, seed):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (w + 6, h + 16)); d = ImageDraw.Draw(im)
    y0 = 14
    for x in range(w):
        t = x / (w - 1)
        d.line([(3 + x, y0), (3 + x, y0 + h)], fill=rampa([(0, mezcla(c, (255, 255, 255), .28)), (.25, c), (1, mezcla(c, (16, 10, 50), .5))], t) + (255,))
    for _ in range(w * h // 34):                     # estampado
        x, y = rnd.randint(5, w), rnd.randint(y0 + 6, y0 + h - 3)
        d.point((x, y), fill=mezcla(c, (255, 255, 255), .55) + (255,)); d.point((x + 1, y), fill=mezcla(c, (255, 255, 255), .35) + (255,))
    d.rectangle([1, y0, w + 4, y0 + max(4, h // 5)], fill=mezcla(c, (255, 255, 255), .16) + (255,))
    d.line([(1, y0), (w + 4, y0)], fill=mezcla(c, (255, 255, 255), .6) + (255,))
    d.line([(1, y0 + max(4, h // 5)), (w + 4, y0 + max(4, h // 5))], fill=mezcla(c, (10, 6, 40), .55) + (255,))
    m = 3 + w // 2
    g = max(2, w // 12)
    d.rectangle([m - g, y0, m + g, y0 + h], fill=cinta + (255,))
    d.line([(m - g, y0), (m - g, y0 + h)], fill=mezcla(cinta, (255, 255, 255), .6) + (255,))
    d.line([(m + g, y0), (m + g, y0 + h)], fill=mezcla(cinta, (40, 10, 20), .45) + (255,))
    d.line([(3, y0 + h // 2 + 3), (w + 2, y0 + h // 2 + 3)], fill=cinta + (255,), width=g)
    for lado in (-1, 1):                             # moño
        d.polygon([(m, y0), (m + lado * (6 + g * 2), y0 - 11), (m + lado * (10 + g * 2), y0 - 3)], fill=cinta + (255,), outline=mezcla(cinta, (40, 10, 20), .5) + (255,))
        d.line([(m + lado * 3, y0 - 3), (m + lado * (6 + g), y0 - 7)], fill=mezcla(cinta, (255, 255, 255), .6) + (255,))
    d.ellipse([m - 3, y0 - 5, m + 3, y0 + 1], fill=mezcla(cinta, (255, 255, 255), .25) + (255,), outline=mezcla(cinta, (40, 10, 20), .5) + (255,))
    al = im.getchannel("A").filter(ImageFilter.MaxFilter(3))
    b = Image.new("RGBA", im.size, (26, 18, 44, 255)); b.putalpha(al); b.alpha_composite(im)
    return b


def estrella(px=46, s=6):
    im = Image.new("RGBA", (px * s, px * s)); d = ImageDraw.Draw(im)
    c = px * s / 2
    def p(r, k):
        a = -math.pi / 2 + k * math.pi / 5
        return (c + math.cos(a) * r, c + math.sin(a) * r)
    R, q = c * .94, c * .42
    d.polygon([p(R if k % 2 == 0 else q, k) for k in range(10)], fill=(122, 62, 18, 255))
    R2, q2 = R * .86, q * .84
    for k in range(10):
        a, b = p(R2 if k % 2 == 0 else q2, k), p(R2 if (k + 1) % 2 == 0 else q2, k + 1)
        d.polygon([a, b, (c, c)], fill=[(255, 238, 150, 255), (236, 160, 42, 255)][(k + (k > 4)) % 2] if k % 2 else [(255, 214, 84, 255), (255, 246, 190, 255)][k in (8, 6)])
    im = im.resize((px, px), Image.LANCZOS)
    im.putalpha(im.getchannel("A").point(lambda v: 255 if v > 110 else 0))
    return im


def x3(im, nombre):
    im.resize((im.width * K, im.height * K), Image.NEAREST).save(os.path.join(OUT, nombre))


def copos(nombre, n, rmin, rmax, alfa, seed, desenfoque=0):
    """Mosaico de nieve 1920x1080 que se repite sin costura."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (1920, 1080), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
    for _ in range(n):
        x, y, r = rnd.randrange(1920), rnd.randrange(1080), rnd.randint(rmin, rmax) * K
        a = int(alfa * rnd.uniform(.6, 1))
        for ox in (-1920, 0, 1920):
            for oy in (-1080, 0, 1080):
                X, Y = x + ox, y + oy
                if -r * 2 < X < 1920 + r * 2 and -r * 2 < Y < 1080 + r * 2:
                    if r <= K:
                        d.rectangle([X, Y, X + r - 1, Y + r - 1], fill=(255, 255, 255, a))
                    else:
                        d.rectangle([X - r // 2, Y - r, X + r // 2, Y + r], fill=(255, 255, 255, a))
                        d.rectangle([X - r, Y - r // 2, X + r, Y + r // 2], fill=(255, 255, 255, a))
    if desenfoque:
        im = im.filter(ImageFilter.GaussianBlur(desenfoque))
    im.save(os.path.join(OUT, nombre))


def rafaga():
    """Cortina de nieve para pasar de una escena a otra."""
    rnd = random.Random(5)
    w, h = 1100, 360
    a = np.zeros((h, w, 4), np.uint8)
    im = Image.fromarray(a); d = ImageDraw.Draw(im)
    izq = [140 + 46 * math.sin(y * .05) + 26 * math.sin(y * .13 + 1) for y in range(h)]
    der = [w - 140 - 46 * math.sin(y * .045 + 2) - 26 * math.sin(y * .15) for y in range(h)]
    for y in range(h):
        for off, c in ((0, (170, 190, 240)), (16, (206, 220, 252)), (34, (240, 246, 255))):
            d.line([(izq[y] + off, y), (der[y] - off, y)], fill=c + (255,))
    for _ in range(1500):
        lado = rnd.random() < .5
        y = rnd.randrange(h)
        x = izq[y] - abs(rnd.gauss(0, 60)) if lado else der[y] + abs(rnd.gauss(0, 60))
        r = rnd.choice([0, 1, 1, 2, 3])
        d.ellipse([x - r, y - r, x + r, y + r], fill=(236, 243, 255, 255))
    for _ in range(420):
        y = rnd.randrange(h); x = rnd.uniform(izq[y] + 60, der[y] - 60); L = rnd.randint(10, 60)
        d.line([(x, y), (x + L, y)], fill=rnd.choice([(214, 226, 254), (255, 255, 255), (196, 212, 250)]) + (255,))
    x3(im, "rafaga.png")


def pega(base, ruta, x, pie, esc=1, nieve=0, rnd=None, ymax=None, sombra=0):
    """Pone una imagen del juego con su pie en `pie`; la nieve se agrega solo a la copia en memoria."""
    a = Image.open(ruta).convert("RGBA")
    if esc != 1:
        a = a.resize((a.width * esc, a.height * esc), Image.NEAREST)
    bb = a.getbbox()
    a = a.crop(bb)
    if sombra:
        so = Image.new("RGBA", (W, H))
        ImageDraw.Draw(so).ellipse([x - 4, pie - sombra // 2, x + a.width + 4, pie + sombra // 2], fill=(48, 58, 124, 120))
        base.alpha_composite(so.filter(ImageFilter.GaussianBlur(2)))
    if nieve:
        a = con_nieve(a, rnd, nieve, ymax=ymax)
    base.alpha_composite(a, (x, pie - a.height)) if x >= 0 else base.paste(a, (x, pie - a.height), a)
    return x, pie - a.height, a.width, a.height


def montones(base, lista):
    d = ImageDraw.Draw(base)
    for cx, y0, w, h in lista:
        for k in range(h):
            r = w * math.sqrt(1 - (k / h) ** 2)
            d.line([(cx - r, y0 - k), (cx + r, y0 - k)], fill=rampa([(0, (170, 188, 238)), (.5, (214, 225, 255)), (1, (250, 252, 255))], k / h) + (255,))


def main():
    os.makedirs(OUT, exist_ok=True)
    rnd = random.Random(1)
    base = cielo(); cerros(base); base = suelo(base)
    # edificios que rodean la plaza
    f = lambda n: os.path.join(FACH, n + "_night_lit.png")
    t = lambda n: os.path.join(TIEN, n + "_night.png")
    x = -26
    for ruta, nieve in ((f("facade_casona_colonial_blanca"), 4), (f("facade_iglesia_inmaculada_vicuna"), 3),
                        (os.path.join(DECO, "decor_torre_bauer_night_lit.png"), 0), (f("facade_municipalidad_vicuna"), 4), (f("facade_casa_cultura_vicuna"), 4),
                        (t("store_panaderia_tomas"), 4), (f("facade_casona_colonial_vicuna"), 4), (t("store_queseria_sofia"), 4)):
        _, y, w, h = pega(base, ruta, x, PISO + 4, 1, nieve, rnd)
        base.alpha_composite(brillo((W, H), x + w / 2, PISO + 8, 44, (255, 200, 120), .32))
        x += w + 1
    montones(base, [(rnd.randint(0, W), PISO + 6, rnd.randint(14, 34), rnd.randint(3, 6)) for _ in range(22)])
    # pileta, puestos de la feria, bancas y faroles
    pega(base, os.path.join(DECO, "..", "..", "Art", "Environment", "Decorations", "decor_pileta_mistral.png"), 8, SUELO + 26, 2, 0)
    pega(base, os.path.join(PLAZA, "feria_dulces.png"), 268, SUELO + 6, 2, 3, rnd, 30, sombra=12)
    pega(base, os.path.join(PLAZA, "plaza_feria_telar.png"), 354, SUELO + 2, 2, 3, rnd, 30, sombra=12)
    base.alpha_composite(brillo((W, H), 312, SUELO + 4, 50, (255, 206, 130), .4))
    base.alpha_composite(brillo((W, H), 400, SUELO, 50, (255, 206, 130), .4))
    farol = os.path.join(DECO, "street_lamp_vicuna_lit.png")
    for x in (6, 226):
        base.alpha_composite(brillo((W, H), x + 13, SUELO - 90, 64, (255, 206, 120), .6))
        base.alpha_composite(brillo((W, H), x + 13, SUELO + 12, 46, (255, 206, 130), .4))
        pega(base, farol, x, SUELO + 14, 2, 2, rnd, 34)
    montones(base, [(20, SUELO + 16, 20, 6), (240, SUELO + 16, 18, 5), (310, SUELO + 8, 30, 4), (398, SUELO + 4, 34, 4)])
    # sombra y árbol
    arb, pos = arbol()
    ax, ay = 424, SUELO + 34 - arb.height
    sombra = Image.new("RGBA", (W, H)); ds = ImageDraw.Draw(sombra)
    ds.ellipse([ax + 14, SUELO + 16, ax + arb.width - 14, SUELO + 44], fill=(48, 58, 124, 120))
    base.alpha_composite(sombra.filter(ImageFilter.GaussianBlur(3)))
    base.alpha_composite(arb, (ax, ay))
    pos_arbol = [(x + ax, y + ay) for x, y in pos]
    # guirnaldas de un farol a otro y hasta el árbol
    d = ImageDraw.Draw(base)
    pos_g = []
    cable(d, [(-6, 118), (19, 152), (130, 148), (239, 152), (372, 140), (ax + 46, 156)], pos_g, 10)
    # regalos
    regs = [(regalo(38, 30, (196, 44, 58), (250, 214, 110), 1), 436, 48), (regalo(30, 24, (52, 120, 206), (240, 246, 255), 2), 474, 52),
            (regalo(44, 26, (58, 150, 92), (236, 70, 72), 3), 556, 50), (regalo(24, 34, (152, 74, 188), (255, 206, 90), 4), 532, 54),
            (regalo(26, 20, (240, 172, 60), (188, 40, 56), 5), 594, 56)]
    for r, x, dy in regs:
        som = Image.new("RGBA", (W, H)); ImageDraw.Draw(som).ellipse([x - 2, SUELO + dy - 5, x + r.width + 4, SUELO + dy + 4], fill=(48, 58, 124, 130))
        base.alpha_composite(som)
        base.alpha_composite(con_nieve(r, rnd, 1, ymax=0), (x, SUELO + dy - r.height))
    x3(base.convert("RGB"), "fondo_noche.png")
    todas = pos_arbol + pos_g
    for t in range(3):
        x3(bombillas((W, H), todas, t, 3), f"luces_{t}.png")
    aura = brillo((W, H), ax + arb.width / 2, ay + 10, 120, (255, 226, 140), .75)
    x3(aura, "aura_estrella.png")
    est = estrella(); x3(est, "estrella.png")
    print("estrella en px de video:", (ax + arb.width / 2) * K, (ay + 10) * K)

    # fondo del saludo: mismo decorado, más cerca y desenfocado, con el árbol a la izquierda
    enc = base.copy()
    for t in range(3):
        enc.alpha_composite(bombillas((W, H), todas, t, 3))
    enc.alpha_composite(aura)
    enc.alpha_composite(est, (int(ax + arb.width / 2 - 23), ay - 14))
    g = enc.resize((W * K, H * K), Image.NEAREST).convert("RGB")
    g = g.crop((160, 60, 160 + 1720, 60 + 967)).resize((1920, 1080), Image.LANCZOS).filter(ImageFilter.GaussianBlur(5))
    g = Image.blend(g, Image.new("RGB", g.size, (24, 26, 74)), .30)
    g.save(os.path.join(OUT, "fondo_saludo.jpg"), quality=92)

    copos("nieve_fina.png", 420, 1, 1, 190, 21)
    copos("nieve_media.png", 170, 1, 2, 225, 22)
    copos("nieve_cerca.png", 34, 3, 5, 200, 23, 3)
    rafaga()


if __name__ == "__main__":
    main()
