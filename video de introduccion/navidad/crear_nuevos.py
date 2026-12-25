# Cuadros de saludo (s1..s5) para los personajes nuevos que solo tenían su dibujo de pie.
# Trabaja con copias: brazo que saluda tomado de los saludos ya aprobados y ajustado al tono de piel y a la manga de cada uno.
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
FRIENDS = os.path.join(ROOT, "..", "..", "Assets", "_Projet", "Art", "Characters", "Friends")
CAST = os.path.join(ROOT, "..", "intro_personajes", "assets", "cast")
V2 = os.path.join(ROOT, "..", "personajes_saludo_v2")
OUT = os.path.join(ROOT, "fuentes", "nuevos")
AN, AL, CX, PIE = 760, 900, 380, 884               # lienzo común; pies en y = 884


def limpio(a):
    a = np.array(a); a[a[..., 3] <= 128] = 0; a[a[..., 3] > 128, 3] = 255
    return Image.fromarray(a)


def normal(ruta, alto=862):
    im = Image.open(ruta).convert("RGBA")
    m = np.array(im.getchannel("A")) > 128
    ys, xs = np.nonzero(m.sum(1) > 4)[0], np.nonzero(m.sum(0) > 4)[0]
    im = im.crop((xs[0], ys[0], xs[-1] + 1, ys[-1] + 1))
    return limpio(im.resize((round(im.width * alto / im.height), alto), Image.LANCZOS))


def mascara(size, pol):
    m = Image.new("L", size, 0); ImageDraw.Draw(m).polygon(pol, fill=255)
    return np.array(m) > 0


def piel(a):
    r, g, b = (a[..., i].astype(int) for i in range(3))
    return (a[..., 3] > 128) & (r > 150) & (r - b > 45) & (r >= g)


def contorno(im, zona, col=(22, 16, 20)):
    """Vuelve a dibujar la línea oscura donde se cortó el brazo viejo."""
    a = np.array(im); m = a[..., 3] > 128
    dentro = np.array(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(7))) > 0
    a[m & ~dentro & zona, :3] = col
    return Image.fromarray(a)


BRAZO_AMARO = {  # contorno del brazo en cada cuadro, justo antes de la línea del hombro
    2: [(120, 235), (246, 235), (276, 250), (291, 263), (293, 280), (287, 298), (279, 308), (271, 315), (170, 440), (100, 440), (100, 235)],
    3: [(90, 140), (195, 140), (195, 290), (240, 256), (270, 252), (279, 266), (283, 280), (283, 298), (276, 312), (271, 319), (180, 392), (90, 392)],
}
BRAZO_AMARO[4] = BRAZO_AMARO[5] = BRAZO_AMARO[3]


def brazo_amaro(k):
    a = np.array(Image.open(os.path.join(CAST, "amaro", f"s{k}.png")).convert("RGBA"))
    a[~mascara((a.shape[1], a.shape[0]), BRAZO_AMARO[k])] = 0
    return a


def brazo_maty(k):
    a = np.array(Image.open(os.path.join(CAST, "maty_hermano", f"s{k}.png")).convert("RGBA"))
    w = a.shape[1]
    a[~mascara((w, a.shape[0]), [(399, 192), (425, 205), (470, 60), (w, 60), (w, 500), (440, 500), (425, 340), (412, 312), (399, 290)])] = 0
    return a


def tono(brazo, base):
    """Lleva la piel del brazo prestado al tono de piel del personaje."""
    pb, pc = piel(brazo), piel(base)
    f = np.median(base[pc][:, :3], 0) / np.median(brazo[pb][:, :3], 0)
    out = brazo.astype(np.float32); out[pb, :3] *= f
    brazo[..., :3] = np.clip(out[..., :3], 0, 255).astype(np.uint8)
    return brazo


def manga(brazo, claro, sombra):
    """Tiñe la manga negra prestada con los tonos de la camisa del personaje."""
    r = brazo[..., :3].astype(np.float32); lum = r.mean(-1)
    sat = r.max(-1) - r.min(-1)
    m = brazo[..., 3] > 128
    dentro = np.array(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(9))) > 0
    zona = m & (sat < 30) & (lum < 110)
    tela = np.array(Image.fromarray((zona * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(13))) > 0
    zona &= tela                                   # las líneas finas del codo no son manga
    zona[:, 520:] = False
    suave = np.array(Image.fromarray(np.clip(lum, 0, 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(5))).astype(np.float32)
    t = np.clip((suave - 34) / 26, 0, 1)[..., None]
    col = np.array(sombra) * (1 - t) + np.array(claro) * t
    zona &= dentro | (lum > 34)
    brazo[zona, :3] = col[zona]
    return brazo


def lienzo(im, x):
    out = Image.new("RGBA", (AN, AL)); out.alpha_composite(im, (x, PIE - im.height))
    return out


def guarda(n, cuadros):
    d = os.path.join(OUT, n); os.makedirs(d, exist_ok=True)
    for i, c in enumerate(cuadros, 1):
        limpio(c).save(os.path.join(d, f"s{i}.png"))


def con_brazo(n, corte, donante, dx, dy, espejo, axila, tela=None, arreglo=None):
    base = normal(os.path.join(FRIENDS, n, f"{n}_rnormal.png"))
    a = np.array(base)
    quita = mascara(base.size, corte)
    sin = a.copy(); sin[quita] = 0
    sin = Image.fromarray(sin)
    if arreglo:
        sin = arreglo(sin)
    borde = np.array(Image.fromarray((quita * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9))) > 0
    borde[:axila] = False                          # sobre la axila va la unión con el brazo: sin línea
    sin = contorno(sin, borde)
    x0 = CX - base.width // 2
    cuadros = [lienzo(base, x0)]
    for k in (2, 3, 4, 5):
        b = donante(k)
        if tela:
            b = manga(b, *tela)
        b = tono(b, a)
        capa = Image.fromarray(b)
        if espejo:
            capa = capa.transpose(Image.FLIP_LEFT_RIGHT)
            px = dx - capa.width
        else:
            px = dx
        f = lienzo(sin, x0)
        hoja = Image.new("RGBA", f.size); hoja.paste(capa, (x0 + px, PIE - base.height + dy), capa)
        f.alpha_composite(hoja)
        cuadros.append(f)
    guarda(n, cuadros)


def bolsillo(im):
    """Gabriel: tapa con pantalón el hueco donde estaba la mano en el bolsillo."""
    a = np.array(im)
    p = mascara(im.size, [(84, 396), (106, 396), (106, 432), (80, 464), (58, 458), (62, 430), (72, 408)])
    vacio = p & ((a[..., 3] <= 128) | piel(a))
    yy, xx = np.nonzero(vacio)
    a[yy, xx] = np.stack([38 + (xx + yy) % 7 // 3, 35 + (xx + yy) % 7 // 3, 40 + (xx + yy) % 7 // 3, np.full(len(xx), 255)], 1)
    return Image.fromarray(a)


def reinaldo():
    base = normal(os.path.join(FRIENDS, "reinaldo", "reinaldo_rnormal.png"), 780)
    e = 780 / 862
    a = np.array(base); h, w = a.shape[:2]
    p = [(int(x * e), int(y * e)) for x, y in [(258, 90), (401, 90), (401, 330), (292, 330), (274, 306), (264, 285), (258, 258), (249, 236), (236, 214), (258, 205)]]
    m = mascara(base.size, p)
    brazo, cuerpo = a.copy(), a.copy()
    brazo[~m] = 0; cuerpo[m] = 0
    x0 = CX - 190
    cuadros = []
    for g in (0, 4, 8, 11, 14):
        f = Image.new("RGBA", (AN, AL))
        capa = lienzo(Image.fromarray(brazo), x0)
        cen = (x0 + 262 * e, PIE - h + 262 * e)
        if g:
            tocon = np.array(capa); tocon[:, int(cen[0] + 20):] = 0; tocon[int(cen[1] + 30):] = 0
            f.alpha_composite(Image.fromarray(tocon))
        f.alpha_composite(capa.rotate(g, Image.NEAREST, center=cen))
        f.alpha_composite(lienzo(Image.fromarray(cuerpo), x0))
        cuadros.append(f)
    guarda("reinaldo", cuadros)


def nikol():
    cu = []
    for k in (2, 2, 3, 4, 5):                       # su cuadro 1 trae fondo: parte desde el 2
        im = Image.open(os.path.join(V2, "nikol", f"saludo_0{k}.png")).convert("RGBA")
        cu.append(limpio(im))
    m = np.array(cu[0].getchannel("A")) > 128
    ys, xs = np.nonzero(m.sum(1) > 4)[0], np.nonzero(m.sum(0) > 4)[0]
    f = 862 / (ys[-1] - ys[0])
    out = []
    for im in cu:
        im = im.crop((0, ys[0], im.width, ys[-1] + 1)); im = im.resize((round(im.width * f), 862), Image.LANCZOS)
        x = round((xs[0] + xs[-1]) / 2 * f)
        l = Image.new("RGBA", (AN, AL)); l.paste(im, (CX - x, PIE - 862), im); out.append(l)
    guarda("nikol", out)


# --- Brazo a la medida: el hombro, la manga y el brazo son los del personaje; solo el antebrazo se levanta desde su codo ---
MUNECA, CODO = (147, 246), (154, 352)               # en el cuadro 4 de Amaro


def antebrazo():
    a = np.array(Image.open(os.path.join(CAST, "amaro", "s4.png")).convert("RGBA"))
    t = (a.shape[1], a.shape[0])
    mano, br = a.copy(), a.copy()
    mano[~mascara(t, [(80, 140), (185, 140), (185, 236), (172, 246), (118, 246), (80, 225)])] = 0
    br[~mascara(t, [(112, 243), (172, 243), (177, 285), (183, 310), (187, 338), (186, 352), (181, 365), (172, 375), (160, 384), (150, 392), (112, 392)])] = 0
    zona = np.zeros(a.shape[:2], bool); zona[262:, 168:] = True
    br = np.array(contorno(limpio(Image.fromarray(br)), zona, (58, 24, 20)))
    # la muñeca es piel seguida: sin la línea de puntos que separaba mano y brazo
    for c, y0, y1, x0, x1 in ((mano, 230, 250, 129, 164), (br, 240, 262, 126, 164)):
        z = c[y0:y1, x0:x1]; osc = (z[..., 3] > 128) & (z[..., :3].max(-1) < 175)
        z[osc, :3] = np.median(z[(z[..., 3] > 128) & ~osc][:, :3], 0)
    return mano, br


def pone(f, a, ancla, destino, k, giro, espejo):
    """Pega la capa a con su punto ancla en destino, escalada k y girada (grados, positivo = hacia afuera)."""
    im = Image.fromarray(a); ax, ay = ancla
    if espejo:
        im = im.transpose(Image.FLIP_LEFT_RIGHT); ax = im.width - 1 - ax; giro = -giro
    r = np.radians(giro); c, s = np.cos(r) / k, np.sin(r) / k
    dx, dy = destino
    im = im.transform(f.size, Image.AFFINE, (c, -s, ax - c * dx + s * dy, s, c, ay - s * dx - c * dy), Image.BICUBIC)
    f.alpha_composite(limpio(im))


def a_medida(n, base, corte, codo, k, giro, espejo, radio, x0=None, arreglo=None, km=.88):
    a = np.array(base); h, w = a.shape[:2]
    yy, xx = np.mgrid[:h, :w]
    quita = mascara(base.size, corte) & (yy > codo[1] - 4) & ((xx - codo[0]) ** 2 + (yy - codo[1]) ** 2 > radio ** 2)
    sin = a.copy(); sin[quita] = 0; sin = Image.fromarray(sin)
    if arreglo: sin = arreglo(sin)
    # pedacitos sueltos que deja el corte
    al = Image.fromarray(((np.array(sin)[..., 3] > 128) * 255).astype(np.uint8)).copy()
    ImageDraw.floodfill(al, (w // 2, 300), 128)
    v = np.array(sin); v[(np.array(al) == 255) & (np.abs(xx - codo[0]) < 60) & (yy > codo[1] - 4)] = 0; sin = Image.fromarray(v)
    borde = np.array(Image.fromarray((quita * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9))) > 0
    borde[:codo[1] + radio] = False
    sin = contorno(sin, borde)
    suyo = a.copy(); suyo[~(quita if quita.sum() > 3000 else a[..., 3] > 0)] = 0                  # tono tomado de su propio brazo
    mano, br = antebrazo(); mano, br = tono(mano, suyo), tono(br, suyo)
    fondo = lienzo(sin, CX - w // 2) if x0 is None else sin
    ox, oy = (CX - w // 2, PIE - h) if x0 is None else (0, 0)
    cod = (codo[0] + ox, codo[1] + oy)
    r = np.radians(giro) * (-1 if espejo else 1); L = np.array(MUNECA) - np.array(CODO); L[0] *= -1 if espejo else 1
    # la muñeca sigue al antebrazo girado
    mu = (cod[0] + k * (L[0] * np.cos(r) + L[1] * np.sin(r)), cod[1] + k * (-L[0] * np.sin(r) + L[1] * np.cos(r)))
    cuadros = []
    for g in (-18, -9, 0, 9, 18):
        f = fondo.copy()
        pone(f, br, CODO, cod, k, giro, espejo)
        pone(f, mano, (MUNECA[0], MUNECA[1] - 3), mu, k * km, giro * .5 + g, espejo)
        cuadros.append(f)
    guarda(n, cuadros)


def main():
    def b(n): return normal(os.path.join(FRIENDS, n, f"{n}_rnormal.png"))
    a_medida("luis", b("luis"), [(253, 190), (246, 240), (241, 290), (241, 330), (246, 360), (249, 480), (250, 540), (303, 540), (303, 190)],
             (268, 348), .74, 32, True, 15)
    a_medida("luis_oscar", b("luis_oscar"), [(0, 170), (54, 178), (51, 240), (67, 295), (67, 335), (58, 375), (51, 397), (44, 408), (42, 525), (0, 525)],
             (46, 330), .66, 32, False, 13)
    a_medida("jerry", b("jerry"), [(254, 186), (250, 225), (233, 268), (233, 300), (232, 330), (237, 352), (239, 396), (248, 402), (257, 450), (263, 545), (318, 545), (318, 186)],
             (264, 336), .78, 32, True, 15)
    a_medida("gabriel", b("gabriel"), [(0, 180), (60, 184), (57, 215), (62, 245), (79, 252), (75, 300), (86, 330), (99, 350), (97, 380), (86, 394), (101, 425), (76, 460), (58, 430), (0, 430)],
             (38, 330), .74, 32, False, 14, arreglo=bolsillo)
    # Maty: cuerpo del cuadro 4 (bolsillo ya tapado) con la manga y el brazo de su cuadro quieto
    s1, s4 = (np.array(Image.open(os.path.join(CAST, "maty_hermano", f"s{k}.png")).convert("RGBA")) for k in (1, 4))
    t = (s1.shape[1], s1.shape[0])
    s4[mascara(t, [(440, 40), (674, 40), (674, 440), (420, 440), (399, 400), (398, 202), (440, 196)])] = 0
    m = mascara(t, [(384, 186), (500, 186), (500, 400), (416, 400), (416, 376), (398, 340), (384, 300)])
    cabeza = m & (np.mgrid[:t[1], :t[0]][0] < 200) & (s4[..., 3] > 128)
    m &= ~cabeza; s4[m] = s1[m]
    a_medida("maty_hermano", Image.fromarray(s4), [(402, 330), (500, 330), (500, 440), (402, 440)], (446, 366), 1.0, 32, True, 20, x0=0)
    reinaldo(); nikol()


if __name__ == "__main__":
    main()
    B = Image.new("RGB", (6 * 330, 2 * 560), (60, 74, 130))
    for i, n in enumerate(["luis", "luis_oscar", "jerry", "gabriel", "reinaldo", "nikol"]):
        for f, k in enumerate((2, 4)):
            a = Image.open(os.path.join(OUT, n, f"s{k}.png")).crop((100, 0, 760, 900)).resize((440, 600), Image.LANCZOS).crop((40, 0, 370, 560))
            B.paste(a, (i * 330, f * 560), a)
    B.save("D:/tmp_render_vdc/nav/nuevos2.png")
