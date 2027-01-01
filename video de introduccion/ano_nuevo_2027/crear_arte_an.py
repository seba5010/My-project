# Decorado nocturno de VERANO en Vicuña (Valle del Elqui) para Año Nuevo 2027.
# Lienzo lógico 360x674 escalado x3 (NEAREST) -> 1080x2022.
# Reglas:
#   - SIN nieve (pleno verano chileno).
#   - Suelo en cemento/hormigón gris neutro (#7c828f - #969dab), nunca café ni terracota (R16).
#   - Torre Bauer intacta (sin retoques ni agregados encima).
#   - Solo lectura de Assets/_Projet/.
import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
VIDEO_DIR = os.path.dirname(ROOT)
ARTE = os.path.join(VIDEO_DIR, "..", "Assets", "_Projet")
DECO = os.path.join(ARTE, "Resources", "Decorations")
FACH = os.path.join(ARTE, "Art", "Exterior", "Facades")
TIEN = os.path.join(ARTE, "Art", "Exterior", "Stores")
PLAZA = os.path.join(ARTE, "Art", "Environment", "PlazaV2")
OUT = os.path.join(ROOT, "assets", "art")

W, H, K = 360, 674, 3
BLOQUE = 170
PISO = 236 + BLOQUE   # 406: línea de los edificios al fondo de la plaza
SUELO = 448           # línea de faroles y puestos

LUCES_CALIDAS = [
    (255, 224, 130),  # dorado cálido
    (255, 194, 86),   # ámbar
    (255, 244, 214),  # crema
    (255, 118, 108),  # coral festivo
    (96, 224, 232),   # turquesa
]

CONFETI_COLS = [
    (255, 210, 74),   # dorado #ffd24a
    (255, 244, 220),  # crema #fff4dc
    (255, 90, 95),    # coral #ff5a5f
    (77, 212, 230),   # turquesa #4dd4e6
    (240, 120, 230),  # magenta #f078e6
]


def mezcla(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def rampa(pts, t):
    for (t0, c0), (t1, c1) in zip(pts, pts[1:]):
        if t <= t1:
            return mezcla(c0, c1, (t - t0) / max(1e-6, (t1 - t0)))
    return pts[-1][1]


def brillo(size, x, y, r, col, fuerza=1.0):
    yy, xx = np.mgrid[0 : size[1], 0 : size[0]]
    d = np.sqrt((xx - x) ** 2 + (yy - y) ** 2) / r
    a = np.clip(1.0 - d, 0.0, 1.0) ** 2 * 255.0 * fuerza
    out = np.zeros((size[1], size[0], 4), np.uint8)
    out[..., :3] = col
    out[..., 3] = a.astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def cielo_elqui():
    """Cielo despejado de verano en el Valle del Elqui: azul índigo profundo, vía láctea sutil, estrellas y luna cálida."""
    rnd = random.Random(2027)
    im = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(im)
    pts = [
        (0.00, (9, 12, 36)),
        (0.35, (18, 26, 68)),
        (0.62, (40, 44, 102)),
        (0.82, (86, 66, 128)),
        (1.00, (124, 92, 138)),
    ]
    for y in range(H):
        d.line([(0, y), (W, y)], fill=rampa(pts, round(min(1.0, y / 425.0) * 36) / 36) + (255,))

    # Banda sutil de la Vía Láctea diagonal
    yy, xx = np.mgrid[0:H, 0:W]
    dist = np.abs((xx * 0.55 + yy - 390.0)) / 78.0
    mw = np.clip(1.0 - dist, 0.0, 1.0) ** 2.2 * np.clip(1.0 - yy / 410.0, 0.0, 1.0) * 0.22
    arr = np.array(im, dtype=np.float32)
    arr[..., 0] = np.clip(arr[..., 0] + mw * 145, 0, 255)
    arr[..., 1] = np.clip(arr[..., 1] + mw * 130, 0, 255)
    arr[..., 2] = np.clip(arr[..., 2] + mw * 210, 0, 255)
    im = Image.fromarray(arr.astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(im)

    # Estrellas nítidas del Elqui
    for _ in range(340):
        x = rnd.randrange(W)
        y = int((rnd.random() ** 1.35) * 365)
        c = rnd.choice([(255, 255, 255), (255, 238, 198), (212, 226, 255), (255, 214, 152)])
        a = rnd.randint(95, 255)
        d.point((x, y), fill=c + (a,))
        if rnd.random() < 0.14:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= x + dx < W and 0 <= y + dy < H:
                    d.point((x + dx, y + dy), fill=c + (a // 3,))

    # Luna llena cálida (arriba a la izquierda, despejada de los títulos de Año Nuevo)
    lx, ly = 58, 72
    im.alpha_composite(brillo((W, H), lx, ly, 72, (255, 226, 160), 0.42))
    s = 6
    m = Image.new("RGBA", (36 * s, 36 * s))
    dm = ImageDraw.Draw(m)
    dm.ellipse([3 * s, 3 * s, 33 * s, 33 * s], fill=(252, 240, 200, 255))
    for cx, cy, r in ((13, 14, 3.6), (23, 21, 4.4), (22, 11, 2.2), (14, 24, 2.4)):
        dm.ellipse([(cx - r) * s, (cy - r) * s, (cx + r) * s, (cy + r) * s], fill=(228, 210, 168, 255))
    im.alpha_composite(m.resize((36, 36), Image.LANCZOS), (lx - 18, ly - 18))
    return im


def cerros_verano(im):
    """Cerros del Valle del Elqui de noche, SIN nieve."""
    rnd = random.Random(19)
    d = ImageDraw.Draw(im)
    capas = [
        (350, 24, 0.012, (46, 50, 96), (68, 72, 126), 1.1),
        (376, 19, 0.018, (36, 40, 80), (54, 58, 108), 3.6),
        (398, 12, 0.027, (26, 30, 62), (42, 46, 86), 2.0),
    ]
    for base, amp, f, col, cresta, fase in capas:
        for x in range(W):
            y = int(base + amp * math.sin(x * f + fase) + amp * 0.45 * math.sin(x * f * 2.5 + fase * 1.8) + 1.8 * math.sin(x * 0.29))
            d.line([(x, y), (x, H)], fill=col + (255,))
            d.line([(x, y), (x, y + 3)], fill=cresta + (255,))

    # Vegetación baja/árboles oscuros del valle al pie de los cerros (siluetas orgánicas, sin conos geométricos de nieve)
    for _ in range(38):
        x = rnd.randrange(W)
        y = rnd.randint(396, 412)
        rx = rnd.randint(6, 13)
        ry = rnd.randint(4, 8)
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(22, 38, 44, 255))
        d.ellipse([x - rx + 2, y - ry, x + rx // 2, y], fill=(32, 54, 56, 255))


def suelo_cemento_gris(im):
    """Explanada en cemento/hormigón gris neutro (regla R16: nunca café ni terracota) con anillo empedrado."""
    rnd = random.Random(27)
    nr = np.random.default_rng(27)
    a = np.array(im)

    ruido = np.zeros((H, W), dtype=np.float32)
    for esc, peso in ((40, 1.0), (18, 0.6), (7, 0.35)):
        g = nr.random((max(3, H // max(1, esc // 3) + 3), max(3, W // esc + 3))).astype(np.float32)
        ruido += np.array(Image.fromarray(g).resize((W, H), Image.BICUBIC)) * peso
    ruido = (ruido - ruido.mean()) / max(1e-6, ruido.std())

    cx, cy = 180, 526
    for x in range(W):
        y0 = PISO + int(1.0 * math.sin(x * 0.05))
        for y in range(y0, H):
            t = (y - y0) / max(1, (H - y0))
            # Cemento gris neutro (#7c828f -> #969dab en la zona iluminada -> #626874 hacia el borde inferior)
            c = rampa(
                [
                    (0.00, (112, 118, 130)),
                    (0.18, (142, 149, 162)),
                    (0.50, (124, 130, 143)),
                    (1.00, (86, 92, 104)),
                ],
                t,
            )
            n = ruido[y, x]
            if n > 0.9:
                c = mezcla(c, (170, 176, 188), 0.32)
            elif n < -0.95:
                c = mezcla(c, (72, 76, 86), 0.30)

            # Líneas de junta sutiles de baldosas de hormigón
            if (y - y0) % 28 == 0:
                c = mezcla(c, (76, 82, 92), 0.30)
            elif (x + ((y - y0) // 28) * 18) % 36 == 0 and y > y0 + 2:
                c = mezcla(c, (82, 88, 98), 0.22)

            # Anillo empedrado gris alrededor de la plaza (juntas limpias sin moiré)
            e = math.hypot((x - cx) / 215.0, (y - cy) / 76.0)
            if 0.68 < e < 0.90 and y > PISO + 12:
                ang = math.atan2((y - cy) / 76.0, (x - cx) / 215.0)
                fila = int((e - 0.68) / 0.11)
                junta = (e - 0.68) % 0.11 < 0.015 or ((ang * 18 + (fila % 2) * 0.5) % 1.0) < 0.07
                if junta:
                    p = (74, 79, 90)
                else:
                    v = (math.sin(int(ang * 18 + (fila % 2) * 0.5) * 12.9 + fila * 7.1) + 1.0) / 2.0
                    p = mezcla((112, 118, 130), (144, 150, 164), v)
                c = p

            a[y, x, :3] = c
            a[y, x, 3] = 255

    im2 = Image.fromarray(a, "RGBA")
    d = ImageDraw.Draw(im2)
    # Pequeñas motas minerales del hormigón (grises neutros)
    for _ in range(280):
        x = rnd.randrange(W)
        y = rnd.randint(PISO + 2, H - 1)
        g = rnd.randint(92, 164)
        d.point((x, y), fill=(g, g + 2, g + 8, 255))
    return im2


def pega(base, ruta, x, pie, esc=1, sombra=0):
    a = Image.open(ruta).convert("RGBA")
    if esc != 1:
        a = a.resize((a.width * esc, a.height * esc), Image.NEAREST)
    bb = a.getbbox()
    if bb:
        a = a.crop(bb)
    if sombra:
        so = Image.new("RGBA", (W, H))
        ImageDraw.Draw(so).ellipse([x - 4, pie - sombra // 2, x + a.width + 4, pie + sombra // 2], fill=(24, 28, 42, 110))
        base.alpha_composite(so.filter(ImageFilter.GaussianBlur(2)))
    base.alpha_composite(a, (x, pie - a.height)) if x >= 0 else base.paste(a, (x, pie - a.height), a)
    return x, pie - a.height, a.width, a.height


def cable(d, pts, pos, cada=10, banderines=False):
    cols_b = [(255, 206, 84), (255, 108, 104), (92, 212, 224), (255, 242, 210), (226, 116, 220)]
    bi = 0
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(abs(x1 - x0)))
        comba = 6 + abs(x1 - x0) * 0.08
        ant = None
        for i in range(n + 1):
            t = i / n
            x = x0 + (x1 - x0) * t
            y = y0 + (y1 - y0) * t + comba * 4 * t * (1 - t)
            if ant:
                d.line([ant, (x, y)], fill=(28, 24, 34, 255))
            ant = (x, y)
            if i % cada == cada // 2:
                pos.append((x, y + 2))
            if banderines and 6 < i < n - 6 and i % 14 == 7:
                c = cols_b[bi % len(cols_b)]
                bi += 1
                d.polygon([(x - 4, y + 1), (x + 4, y + 1), (x, y + 9)], fill=c + (255,))
                d.point((x, y + 1), fill=(255, 248, 224, 255))


def bombillas(size, pos, turno, total, halo=11):
    arr = np.zeros((size[1], size[0], 4), np.float32)
    yy, xx = np.mgrid[0 : size[1], 0 : size[0]]
    for i, (x, y) in enumerate(pos):
        if i % total != turno:
            continue
        c = LUCES_CALIDAS[i % len(LUCES_CALIDAS)]
        dd = np.sqrt((xx - x) ** 2 + (yy - y) ** 2) / halo
        a = np.clip(1.0 - dd, 0.0, 1.0) ** 2 * 0.72
        arr[..., :3] = np.where((a > arr[..., 3])[..., None], c, arr[..., :3])
        arr[..., 3] = np.maximum(arr[..., 3], a)
    arr[..., 3] *= 255.0
    capa = Image.fromarray(arr.astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(capa)
    for i, (x, y) in enumerate(pos):
        if i % total != turno:
            continue
        c = LUCES_CALIDAS[i % len(LUCES_CALIDAS)]
        xi, yi = int(round(x)), int(round(y))
        d.rectangle([xi - 1, yi - 1, xi + 1, yi + 1], fill=mezcla(c, (255, 255, 255), 0.25) + (255,))
        d.point((xi, yi), fill=(255, 255, 255, 255))
        d.point((xi, yi - 2), fill=c + (255,))
        d.point((xi, yi + 2), fill=c + (255,))
    return capa


def x3(im, nombre):
    im.resize((im.width * K, im.height * K), Image.NEAREST).save(os.path.join(OUT, nombre))


def confeti(nombre, n, tam_min, tam_max, alfa, seed, desenfoque=0):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (1080, 1920), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for _ in range(n):
        x = rnd.randrange(1080)
        y = rnd.randrange(1920)
        w = rnd.randint(tam_min, tam_max) * K
        h = rnd.randint(max(1, tam_min - 1), tam_max) * K
        c = rnd.choice(CONFETI_COLS)
        a = int(alfa * rnd.uniform(0.65, 1.0))
        for ox in (-1080, 0, 1080):
            for oy in (-1920, 0, 1920):
                X, Y = x + ox, y + oy
                if -w * 2 < X < 1080 + w * 2 and -h * 2 < Y < 1920 + h * 2:
                    d.rectangle([X, Y, X + w - 1, Y + h - 1], fill=c + (a,))
                    # Pequeño destello claro en la esquina superior izquierda
                    if w >= 6 and h >= 6:
                        d.rectangle([X, Y, X + K - 1, Y + K - 1], fill=(255, 255, 240, a))
    if desenfoque:
        im = im.filter(ImageFilter.GaussianBlur(desenfoque))
    im.save(os.path.join(OUT, nombre))


def cortina_oro():
    """Cortina rápida de chispas doradas (2200x1920) para las transiciones."""
    rnd = random.Random(2027)
    w, h = 734, 640
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    izq = [120 + 38 * math.sin(y * 0.045) + 20 * math.sin(y * 0.12 + 1) for y in range(h)]
    der = [w - 120 - 38 * math.sin(y * 0.04 + 2) - 20 * math.sin(y * 0.13) for y in range(h)]
    for y in range(h):
        for off, c in ((0, (214, 128, 38)), (18, (255, 196, 72)), (36, (255, 236, 152))):
            d.line([(izq[y] + off, y), (der[y] - off, y)], fill=c + (255,))
    for _ in range(1800):
        lado = rnd.random() < 0.5
        y = rnd.randrange(h)
        x = izq[y] - abs(rnd.gauss(0, 48)) if lado else der[y] + abs(rnd.gauss(0, 48))
        r = rnd.choice([1, 1, 2, 3])
        col = rnd.choice([(255, 244, 192), (255, 210, 74), (255, 255, 255), (255, 140, 108)])
        d.rectangle([x - r, y - r, x + r, y + r], fill=col + (255,))
    for _ in range(420):
        y = rnd.randrange(h)
        x = rnd.uniform(izq[y] + 40, der[y] - 40)
        L = rnd.randint(10, 48)
        col = rnd.choice([(255, 255, 240), (255, 218, 96), (255, 168, 74)])
        d.line([(x, y), (x + L, y)], fill=col + (255,))
    im.resize((2200, 1920), Image.NEAREST).save(os.path.join(OUT, "cortina_oro.png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    base = cielo_elqui()
    cerros_verano(base)
    base = suelo_cemento_gris(base)

    f = lambda n: os.path.join(FACH, n + "_night_lit.png")
    t = lambda n: os.path.join(TIEN, n + "_night.png")

    def edificio(ruta, x, derecha=False):
        a = Image.open(ruta).convert("RGBA")
        bb = a.getbbox()
        w0 = (bb[2] - bb[0]) if bb else a.width
        x = x - w0 if derecha else x
        _, _, w, _ = pega(base, ruta, x, PISO + 4, 1)
        base.alpha_composite(brillo((W, H), x + w / 2, PISO + 6, 44, (255, 206, 128), 0.28))
        return x if derecha else x + w

    x = edificio(f("facade_iglesia_inmaculada_vicuna"), 2) + 1
    # Torre Bauer: tal cual, sin retoques ni overlays encima
    x = edificio(os.path.join(DECO, "decor_torre_bauer_night_lit.png"), x) + 1
    x2 = edificio(t("store_panaderia_tomas"), W + 14, True) - 1
    x2 = edificio(f("facade_municipalidad_vicuna"), x2, True) - 1
    while x < x2 - 4:
        x = edificio(f("facade_casa_cultura_vicuna"), x) + 1
        if x > x2 - 40:
            break

    # Pileta Mistral centrada al fondo de la plaza
    pileta_path = os.path.join(DECO, "..", "..", "Art", "Environment", "Decorations", "decor_pileta_mistral.png")
    pil_im = Image.open(pileta_path).convert("RGBA")
    pil_bb = pil_im.getbbox()
    pw = ((pil_bb[2] - pil_bb[0]) if pil_bb else pil_im.width) * 1
    px = W // 2 - pw // 2
    pega(base, pileta_path, px, SUELO + 18, 1, sombra=8)
    base.alpha_composite(brillo((W, H), W // 2, SUELO + 6, 48, (160, 210, 255), 0.22))

    # Puestos de la feria (abiertos, con luz cálida)
    pega(base, os.path.join(PLAZA, "feria_dulces.png"), -8, SUELO + 10, 2, sombra=12)
    pega(base, os.path.join(PLAZA, "plaza_feria_telar.png"), 286, SUELO + 10, 2, sombra=12)
    base.alpha_composite(brillo((W, H), 34, SUELO + 4, 52, (255, 210, 128), 0.36))
    base.alpha_composite(brillo((W, H), 326, SUELO + 4, 52, (255, 210, 128), 0.36))

    # Faroles con resplandor cálido
    farol = os.path.join(DECO, "street_lamp_vicuna_lit.png")
    for fx in (70, 264):
        base.alpha_composite(brillo((W, H), fx + 13, SUELO - 86, 66, (255, 212, 126), 0.56))
        base.alpha_composite(brillo((W, H), fx + 13, SUELO + 18, 48, (255, 214, 140), 0.36))
        pega(base, farol, fx, SUELO + 18, 2)

    # Guirnaldas festivas y banderines de Año Nuevo entre los faroles y los costados
    pos_g = []
    d = ImageDraw.Draw(base)
    cable(d, [(-8, 336), (83, 354), (180, 366), (277, 354), (368, 336)], pos_g, cada=10, banderines=True)
    cable(d, [(-8, 376), (83, 386), (277, 386), (368, 376)], pos_g, cada=12, banderines=False)

    # Guardar fondo nocturno de verano
    x3(base.convert("RGB"), "fondo_noche.png")

    # Tres turnos de bombillas festivas
    for turno in range(3):
        x3(bombillas((W, H), pos_g, turno, 3, halo=11), f"luces_{turno}.png")

    # Fondo para la escena de saludo: desenfocado con resplandor dorado/violeta en el cielo
    enc = base.copy()
    for turno in range(3):
        enc.alpha_composite(bombillas((W, H), pos_g, turno, 3, halo=12))
    enc.alpha_composite(brillo((W, H), 180, 175, 190, (255, 196, 92), 0.30))
    enc.alpha_composite(brillo((W, H), 70, 120, 130, (206, 96, 224), 0.22))
    enc.alpha_composite(brillo((W, H), 290, 140, 130, (82, 200, 232), 0.20))
    g = enc.resize((W * K, H * K), Image.NEAREST).convert("RGB").crop((0, 102, 1080, 2022)).filter(ImageFilter.GaussianBlur(5))
    Image.blend(g, Image.new("RGB", g.size, (32, 22, 62)), 0.32).save(os.path.join(OUT, "fondo_saludo.jpg"), quality=92)

    # Confeti pixel art sin costura
    confeti("confeti_fino.png", 120, 2, 3, 215, 2027)
    confeti("confeti_medio.png", 52, 3, 5, 235, 2028)

    # Cortina de chispas doradas
    cortina_oro()
    print("Arte Año Nuevo 2027 listo en", OUT)


if __name__ == "__main__":
    main()
