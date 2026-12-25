# Corrige la proporción de las manos que saludan y prepara a Seba para hablar (celular más abajo y boca aparte).
# Lee los cuadros originales y guarda copias en fuentes/manos/<id>/s1..s5.png
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import crear_gente as g

ROOT = g.ROOT
OUT = os.path.join(ROOT, "fuentes", "manos")
ESCALA = {"seba": .62, "mauricio": .70, "zack": .70, "andres_arica": .72, "duvan": .74, "dana": .76, "camilo": .76, "millaray": .76,
          "amaro": .76, "maty_hermano": 1, "gabriel": 1, "jerry": 1, "luis_oscar": 1, "luis": 1, "nikol": 1, "reinaldo": 1}
NORMAL = .80


def origen(c, k):
    n = os.path.join(ROOT, "fuentes", "nuevos", c, f"s{k}.png")
    if os.path.exists(n):
        return n
    return os.path.join(g.CAST, c, f"s{k}.png")


def tramo(fila, x):
    """Tramo continuo de la fila más cercano a x."""
    d = np.diff(np.concatenate([[0], fila.astype(int), [0]]))
    a, b = np.nonzero(d == 1)[0], np.nonzero(d == -1)[0]
    if not len(a):
        return None
    i = min(range(len(a)), key=lambda j: 0 if a[j] <= x < b[j] else min(abs(a[j] - x), abs(b[j] - x)))
    return a[i], b[i]


def es_piel(p):
    r, gg, b = (p[..., i].astype(int) for i in range(3))
    return (r > 120) & (r - b > 35) & (r >= gg)


def achica(base, cuadro, k, info=None, giros=(0,)):
    s1, a = np.array(base), np.array(cuadro)
    m1, m = s1[..., 3] > 128, a[..., 3] > 128
    dif = m & (~m1 | (np.abs(a[..., :3].astype(int) - s1[..., :3]).sum(-1) > 60))
    fuera = m & ~m1
    fuera = np.array(Image.fromarray((fuera * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(7))) > 0
    xs = np.nonzero(fuera.sum(0) > 6)[0]
    cx = np.nonzero(m1.any(0))[0].mean()
    izq = cx - xs[0] > xs[-1] - cx                  # lado del brazo que saluda
    lado = np.zeros_like(m); lado[:, :int(cx)] = izq; lado[:, int(cx):] = not izq
    f = fuera & lado
    y0 = np.nonzero(f.sum(1) > 4)[0][0]
    x = np.nonzero(f[y0 + 40])[0].mean()
    anchos = []
    for y in range(y0 + 45, min(y0 + 150, 899)):    # sigue la mano hacia abajo hasta la muñeca
        t = tramo(dif[y], x)
        if t is None: break
        anchos.append((t[1] - t[0], y, (t[0] + t[1]) / 2)); x = (t[0] + t[1]) / 2 if t[1] - t[0] < 110 else x
    # una mano mide entre 68 y 112 px de alto: la muñeca es lo más angosto de ese tramo
    cand = [q for q in anchos if y0 + 68 <= q[1] <= y0 + 112 and q[0] >= 22]
    if cand:
        wW, yw, xw = min(cand, key=lambda q: (q[0], q[1]))
    else:
        wW, yw, xw = 0, y0 + 87, np.nonzero(f[y0 + 40:y0 + 70])[1].mean()
    if info is not None: info.append((int(y0), int(yw), int(xw), int(wW)))
    # mano: lo que hay sobre la muñeca, cerca de ella
    mano = dif.copy(); mano[yw:] = False; mano[:y0 - 2] = False
    mano[:, :max(0, int(xw - 85))] = False; mano[:, int(xw + 85):] = False
    sem = Image.fromarray((mano * 255).astype(np.uint8)).copy()
    ImageDraw.floodfill(sem, tuple(int(v) for v in np.argwhere(mano[yw - 3:yw - 2])[0][::-1] + np.array([0, yw - 3])) if mano[yw - 3].any() else (int(xw), int(yw - 3)), 128)
    mano = np.array(sem) == 128
    borde = np.array(Image.fromarray((mano * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9))) > 0
    borde[yw:] = False
    limpia = borde & (dif | (np.abs(a.astype(int) - s1).sum(-1) > 12))   # también el halo del contorno
    out = a.copy()
    out[limpia] = s1[limpia]                            # detrás queda el cuerpo del cuadro quieto
    # antebrazo desnudo: se afina de a poco hasta la muñeca
    desnudo = es_piel(a[yw + 14, int(xw)]) and es_piel(a[yw + 30, int(xw)])
    if desnudo:
        T = 70
        for y in range(yw, min(yw + T, 899)):
            t = tramo(dif[y], xw)
            if t is None or t[1] - t[0] > wW * 1.8: break
            s = k + (1 - k) * (y - yw) / T
            c = (t[0] + t[1]) / 2 * (y - yw) / T + xw * (1 - (y - yw) / T)
            fila = a[y].copy(); out[y, t[0]:t[1]] = s1[y, t[0]:t[1]]
            for X in range(int(c - (c - t[0]) * s), int(c + (t[1] - c) * s) + 1):
                sx = int(round(c + (X - c) / s))
                if t[0] <= sx < t[1]: out[y, X] = fila[sx]
    h = np.zeros_like(a); h[mano] = a[mano]
    caja = Image.fromarray(h).crop((int(xw) - 90, y0 - 4, int(xw) + 90, yw))
    q = caja.resize((round(180 * k), round(caja.height * k)), Image.LANCZOS)
    q.putalpha(q.getchannel("A").point(lambda v: 255 if v > 128 else 0))
    res = []
    for gi in giros:                                # la mano se balancea desde la muñeca
        im = Image.fromarray(out); hoja = Image.new("RGBA", im.size)
        hoja.paste(q, (round(xw - 90 * k), yw - q.height + 2), q)
        im.alpha_composite(hoja.rotate(gi, Image.NEAREST, center=(xw, yw)))
        res.append(im)
    return res


P = 5                                               # tamaño del pixel de Seba


def celdas(size, dibujo):
    """Dibuja con el mismo pixel gordo de Seba."""
    w, h = size[0] // P + 1, size[1] // P + 1
    im = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(im)
    dibujo(d, lambda *p: [(round((x - 2) / P), round((y - 3) / P)) for x, y in p])
    im = im.resize((w * P, h * P), Image.NEAREST)
    out = Image.new("RGBA", size); out.paste(im, (2, 3)); return out


PIEL, SOMBRA, LINEA = (252, 170, 124, 255), (222, 126, 86, 255), (84, 42, 28, 255)


def seba_celular(im):
    """Baja y achica el celular con su mano; completa la cara, el cuello y el hombro que tapaba."""
    a = np.array(im); al = a[..., 3] > 128
    pol = Image.new("L", im.size, 0)
    ImageDraw.Draw(pol).polygon([(266, 252), (341, 252), (341, 300), (372, 348), (369, 384), (352, 398), (330, 398), (314, 384), (312, 378), (282, 378), (262, 350), (262, 337), (268, 325)], fill=255)
    pol = np.array(pol) > 0
    tel = a.copy(); tel[~pol | ~al] = 0
    # el suéter no es parte del celular ni de la mano
    osc = (tel[..., :3].max(-1) < 60); lim = np.zeros_like(osc); lim[366:, :] = True; lim[336:, :268] = True
    tel[osc & lim] = 0
    cara = tel[..., 0] > 75; cara &= tel[..., 0].astype(int) - tel[..., 2] > 25    # restos de cara pegados al borde del celular
    borde = np.zeros_like(cara); borde[:296, :] = True; borde[:317, :274] = True
    tel[cara & borde] = 0
    out = a.copy(); out[pol] = 0
    fondo = Image.fromarray(out)

    def d1(d, q):
        negro, sueter = (8, 8, 9, 255), (32, 32, 33, 255)
        d.polygon(q((262, 322), (296, 324), (328, 338), (352, 352), (372, 362), (372, 400), (262, 400)), fill=sueter)
        d.line(q((262, 322), (296, 324), (328, 338), (352, 352), (372, 362)), fill=negro)
        d.line(q((318, 385), (318, 400)), fill=negro)
        d.polygon(q((262, 308), (300, 308), (312, 326), (262, 326)), fill=sueter)   # sin huecos detrás del celular
        d.line(q((262, 313), (297, 313)), fill=negro)
        # mejilla y mandíbula por filas: siguen el borde original (columna 65) y se cierran hacia el mentón
        for fila, col in enumerate([65, 65, 65, 64, 64, 63, 63, 62, 61, 60, 58], 49):
            d.line([(50, fila), (col - 1, fila)], fill=PIEL)
            d.point((col - 1, fila), fill=SOMBRA)
            d.point((col, fila), fill=LINEA)
        d.line([(50, 60), (57, 60)], fill=SOMBRA)
        d.line([(50, 61), (57, 61)], fill=LINEA)
        d.line([(57, 49), (57, 51)], fill=(190, 98, 66, 255)); d.line([(55, 51), (57, 51)], fill=(190, 98, 66, 255))
    capa = celdas(im.size, d1)
    nuevo = np.array(capa); nuevo[~pol] = 0
    fondo.alpha_composite(Image.fromarray(nuevo))
    # la línea vieja de la boca se borra: la boca va en una capa aparte
    b = np.array(fondo); b[276:289, 250:270] = PIEL; fondo = Image.fromarray(b)
    # huequitos transparentes en los ojos y el gorro: el blanco se borró al recortar el dibujo
    b = np.array(fondo); v = Image.fromarray(((b[..., 3] < 200) * 255).astype(np.uint8)).copy()
    ImageDraw.floodfill(v, (0, 0), 0)
    hueco = np.array(v) > 0; hueco[:155] = False; hueco[250:] = False; hueco[:, :175] = False; hueco[:, 325:] = False
    b[hueco] = (250, 250, 250, 255); fondo = Image.fromarray(b)
    k = .68; cx, cy = 342, 398
    caja = Image.fromarray(tel).crop((cx - 90, cy - 150, cx + 40, cy))
    q = caja.resize((round(130 * k), round(150 * k)), Image.LANCZOS); q.putalpha(q.getchannel("A").point(lambda v: 255 if v > 128 else 0))
    fondo.alpha_composite(q, (round(cx - 90 * k), round(cy - 150 * k) + 10))
    return fondo


def bocas():
    """Seis bocas: cerrada, entreabierta, abierta, redonda, ancha y sonrisa. Recuadro 60x40 px desde (247, 263)."""
    osc, len_, dien = (70, 22, 24, 255), (214, 92, 92, 255), (250, 246, 240, 255)
    dib = [
        ["............", "............", "............", "..LLLLLLLL..", "............", "............", "............", "............"],
        ["............", "............", "...LLLLLL...", "..LDDDDDDL..", "...LLLLLL...", "............", "............", "............"],
        ["............", "...LLLLLL...", "..LDDDDDDL..", "..LOOOOOOL..", "..LOTTTTOL..", "...LLLLLL...", "............", "............"],
        ["............", "....LLLL....", "...LOOOOL...", "...LOOOOL...", "...LOTTOL...", "....LLLL....", "............", "............"],
        ["............", "............", "..LLLLLLLL..", ".LDDDDDDDDL.", ".LOOTTTTOOL.", "..LLLLLLLL..", "............", "............"],
        ["............", "............", ".L........L.", ".LLLLLLLLLL.", "..LDDDDDDL..", "...LLLLLL...", "............", "............"],
    ]
    col = {".": (0, 0, 0, 0), "L": LINEA, "D": dien, "O": osc, "T": len_}
    t = Image.new("RGBA", (12 * 6, 8))
    for i, f in enumerate(dib):
        for y, fila in enumerate(f):
            for x, c in enumerate(fila): t.putpixel((i * 12 + x, y), col[c])
    t.resize((360, 40), Image.NEAREST).save(os.path.join(ROOT, "assets", "gente", "boca.png"))


def hace(c):
    d = os.path.join(OUT, c); os.makedirs(d, exist_ok=True)
    cu = [Image.open(origen(c, k)).convert("RGBA") for k in range(1, 6)]
    info, k = [], ESCALA.get(c, NORMAL)
    res = achica(cu[0], cu[3], k, info, (-20, -10, 0, 10, 20)) if k < 1 else cu
    for i, q in enumerate(res, 1):
        if c == "seba": q = seba_celular(q)
        q.save(os.path.join(d, f"s{i}.png"))
    return c, info


if __name__ == "__main__":
    import sys
    from concurrent.futures import ProcessPoolExecutor
    bocas()
    with ProcessPoolExecutor(6) as ex:
        for r in ex.map(hace, sys.argv[1:] or g.HUM + g.NUEVOS): print(*r)
