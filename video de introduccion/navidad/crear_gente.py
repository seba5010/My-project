# Prepara a los personajes: copia sus cuadros y les pone gorro navideño en la copia.
# Todos llevan gorro. A quien usa jockey, sombrero o flores se le calza más arriba y ladeado, para que se siga viendo su marca.
import json, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
CAST = os.path.join(ROOT, "..", "intro_personajes", "assets", "cast")
CHEER = os.path.join(ROOT, "..", "intro_personajes", "assets", "chibi")
GEN = os.path.join(ROOT, "..", "..", "Assets", "_Projet", "Generated", "CharacterSprites")
HUM = ("alex amaro andrea andres_arica bastian belial benja_bacaba camilo carlos conny dafne dana diego_serena diego_vallenar "
       "duvan erin jorge juan mario maty_hermano mauricio millaray nico rafa seba sebas tori zack").split()
NUEVOS = "gabriel jerry luis_oscar reinaldo luis nikol".split()        # sus saludos los arma crear_nuevos.py
MARGEN_H, MARGEN_C = 190, 90                      # aire arriba para que el gorro quepa entero (construir.py lo usa)
# cabeza (centro x, borde superior, ancho) en los cuadros de fuentes/nuevos: varios tienen un brazo pegado a la cabeza
CABEZA_N = {"gabriel": (384, 32, 142), "jerry": (384, 26, 118), "luis_oscar": (364, 24, 104), "reinaldo": (306, 106, 128),
            "luis": (384, 24, 130), "nikol": (306, 24, 150)}
SOLO_CHIBI = "amelia bruno elena gabriel jerry lucas luis luis_oscar marina nikol reinaldo sofia tomas".split()
# ajustes propios: (lado del pompón, giro, ancho relativo, corrimiento x, cuánto baja la franja)
NORMAL_H, NORMAL_C = (1, 0, 1.02, 0, 44), (1, 0, .98, 0, 24)
AJUSTE_H = {"seba": (1, 18, .92, -14, 4), "alex": (1, 16, .86, -10, 0), "bastian": (1, 18, .92, -12, 4), "belial": (1, -10, .92, 6, 14),
            "duvan": (1, -8, .95, 4, 26), "tori": (1, -10, .95, 4, 22),
            "gabriel": (1, 0, 1.02, 0, 26), "jerry": (1, 0, 1.14, 0, 34), "luis_oscar": (1, 0, 1.12, 0, 30), "reinaldo": (1, 14, .98, -8, 8),
            "luis": (1, 16, .86, -10, -9), "nikol": (1, 14, .74, -8, -10)}
AJUSTE_C = {"seba": (1, 14, .88, -6, 4), "alex": (1, 0, .90, 0, 2), "bastian": (1, 14, .88, -6, 4), "belial": (1, 0, .90, 0, 6),
            "duvan": (1, -6, .95, 0, 14), "tori": (1, -6, .95, 0, 14), "amelia": (1, 0, .72, 0, 10), "luis": (1, 0, .88, 0, -4),
            "marina": (1, 0, .95, 0, 12), "nikol": (1, 0, .80, 0, 0), "reinaldo": (1, 0, .95, 0, 14), "sofia": (1, 0, .90, 0, 10),
            "tomas": (1, 0, .98, 0, -4), "gabriel": (1, 0, .94, 0, 14), "elena": (1, 0, .92, 0, 22)}


def gorro(ancho, px, lado=1, giro=0):
    """Gorro de pascuero. `ancho` = largo de la franja blanca en px finales; `px` = tamaño del pixel."""
    w = max(10, int(round(ancho / px)))
    s = 8
    W, H = int(w * 1.75) * s, int(w * 1.15) * s
    im = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(im)
    x0, x1, yb = w * .30 * s, w * 1.30 * s, H - w * .17 * s
    # cuerpo: curva que cae hacia un lado
    n = 60
    izq, der = [], []
    for i in range(n + 1):
        t = i / n
        # eje: sube y se dobla hacia el costado; el ancho se mide perpendicular al eje
        def eje(u):
            return ((x0 + x1) / 2 + (u ** 2.3) * w * .66 * s, yb - math.sin(min(1, u * 1.25) * math.pi * .60) * w * .70 * s)
        (cx, cy), (ax, ay), (bx, by) = eje(t), eje(max(0, t - .02)), eje(min(1, t + .02))
        L = math.hypot(bx - ax, by - ay) or 1
        nx, ny = -(by - ay) / L, (bx - ax) / L
        r = (x1 - x0) / 2 * .93 * (1 - t) ** .82 + w * .045 * s
        izq.append((cx - nx * r, cy - ny * r)); der.append((cx + nx * r, cy + ny * r))
    for i in range(n):
        for k in range(16):
            a, b = k / 16, (k + 1) / 16
            q = lambda t0, u: (izq[t0][0] + (der[t0][0] - izq[t0][0]) * u, izq[t0][1] + (der[t0][1] - izq[t0][1]) * u)
            luz = 1 - abs(a - .3) * 1.45
            pliegue = .14 * math.sin(i * .55 + a * 5)
            v = max(0, min(1, luz * .8 + pliegue + .1))
            c = (int(112 + 126 * v), int(14 + 40 * v), int(30 + 26 * v), 255)
            d.polygon([q(i, a), q(i, b), q(i + 1, b), q(i + 1, a)], fill=c)
    # pompón
    px_, py_ = (izq[-1][0] + der[-1][0]) / 2 + w * .02 * s, (izq[-1][1] + der[-1][1]) / 2 + w * .07 * s
    r = w * .15 * s
    d.ellipse([px_ - r, py_ - r, px_ + r, py_ + r], fill=(178, 194, 232, 255))
    d.ellipse([px_ - r, py_ - r * 1.05, px_ + r * .75, py_ + r * .7], fill=(236, 242, 255, 255))
    d.ellipse([px_ - r * .7, py_ - r * .8, px_ + r * .1, py_ + r * .05], fill=(255, 255, 255, 255))
    # franja de piel
    g = w * .125 * s
    for i in range(41):
        t = i / 40
        x = x0 + (x1 - x0) * t
        y = yb + math.sin(t * math.pi) * w * .045 * s
        rr = g * (1 + .13 * math.sin(i * 2.1))
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(172, 188, 230, 255))
    for i in range(41):
        t = i / 40
        x = x0 + (x1 - x0) * t
        y = yb + math.sin(t * math.pi) * w * .045 * s - g * .26
        rr = g * (.78 + .13 * math.sin(i * 2.1))
        c = (255, 255, 255, 255) if t < .62 else (232, 239, 255, 255)
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=c)
    ejex, ejey = (x0 + x1) / 2, yb                # centro de la franja: por ahí se calza y se ladea
    if lado < 0:
        im = im.transpose(Image.FLIP_LEFT_RIGHT); ejex = W - ejex
    if giro:
        M = int(W * .6)
        gr_ = Image.new("RGBA", (W + 2 * M, H + 2 * M)); gr_.alpha_composite(im, (M, M))
        ejex += M; ejey += M
        im = gr_.rotate(giro, Image.BICUBIC, center=(ejex, ejey))
        bb = im.getbbox(); bb = (bb[0] // s * s, bb[1] // s * s, -(-bb[2] // s) * s, -(-bb[3] // s) * s)
        im = im.crop(bb); ejex -= bb[0]; ejey -= bb[1]
    im = im.resize((im.width // s, im.height // s), Image.LANCZOS)
    al = im.getchannel("A").point(lambda v: 255 if v > 120 else 0)
    im.putalpha(al)
    gr = Image.new("RGBA", (im.width + 2, im.height + 2)); gr.alpha_composite(im, (1, 1))
    bo = Image.new("RGBA", gr.size, (24, 14, 30, 255)); bo.putalpha(gr.getchannel("A").filter(ImageFilter.MaxFilter(3)))
    bo.alpha_composite(gr)
    out = bo.resize((int(bo.width * px), int(bo.height * px)), Image.NEAREST)
    return out, (ejex / s + 1) * px, (ejey / s + 1) * px


def cabeza(im, alto_cabeza, x_ref=None):
    """Centro, borde superior y ancho de la cabeza según la silueta."""
    al = np.array(im.getchannel("A")) > 128
    if x_ref is not None:                       # solo mira cerca de la cabeza, no las manos en alto
        m = np.zeros_like(al); m[:, max(0, int(x_ref[0])):int(x_ref[1])] = True
        al = al & m
    filas = np.nonzero(al.sum(1) > 3)[0]
    y0 = filas[0]
    y1 = y0 + alto_cabeza
    xs = np.nonzero(al[y0 + int(alto_cabeza * .35):y1].any(0))[0]
    # tramo continuo más ancho a la altura de la frente
    fila = al[y0 + int(alto_cabeza * .5)]
    tr, ini = [], None
    for i, v in enumerate(list(fila) + [False]):
        if v and ini is None: ini = i
        if not v and ini is not None: tr.append((ini, i)); ini = None
    top = al[y0 + int(alto_cabeza * .12)]
    ct = np.nonzero(top)[0].mean()
    a, b = min(tr, key=lambda q: 0 if q[0] <= ct <= q[1] else min(abs(q[0] - ct), abs(q[1] - ct)))
    return (a + b) / 2, y0, b - a


def sin_puntos_blancos(im):
    """Quita los puntitos claros que quedaron en el contorno de Seba (solo en la copia)."""
    a = np.array(im)
    al = Image.fromarray(np.where(a[..., 3] > 128, 255, 0).astype(np.uint8))
    dentro = np.array(al.filter(ImageFilter.MinFilter(13))) > 0
    claro = (a[..., :3].min(-1) > 150) & (a[..., 3] > 0) & ~dentro
    claro[800:] = False                          # las zapatillas sí son claras
    claro[80:340, 165:385] = False               # ni la cara ni los logos del jockey se tocan
    a[claro, :3] = (24, 18, 22)
    a[(a[..., 3] <= 128)] = 0
    # agujeritos dentro de los ojos y del logo: al recortar el fondo se borraron pixeles blancos
    m = Image.new("L", (im.width + 2, im.height + 2), 0); m.paste(Image.fromarray(a[..., 3]).point(lambda v: 255 if v > 128 else 0), (1, 1))
    ImageDraw.floodfill(m, (0, 0), 128)
    hueco = np.array(m)[1:-1, 1:-1] == 0
    hueco[340:] = False
    a[hueco] = (244, 244, 250, 255)
    print("  huecos rellenos en la cara de Seba:", int(hueco.sum()))
    return Image.fromarray(a)


def con_gorro(im, cx, y0, ancho, px, baja, lado=1, detras=False, factor=1.0, sube=0, giro=0):
    g, ax, ay = gorro(ancho * factor, px, lado, giro)
    m = sube
    out = Image.new("RGBA", (im.width, im.height + m))
    pos = (int(round(cx - ax)), int(round(y0 + baja - ay + m)))
    capa = Image.new("RGBA", out.size)
    capa.paste(g, pos, g)
    if detras:
        out.alpha_composite(capa); out.alpha_composite(im, (0, m))
    else:
        out.alpha_composite(im, (0, m)); out.alpha_composite(capa)
    return out


def humanizados(solo=None):
    dst = os.path.join(ROOT, "assets", "gente")
    medidas = {}
    M = MARGEN_H
    for c in HUM + NUEVOS:
        if solo and c not in solo:
            continue
        nuevo = c in NUEVOS
        carpeta = os.path.join(ROOT, "fuentes", "manos", c)   # cuadros con la mano proporcionada (crear_manos.py)
        cu = [Image.open(os.path.join(carpeta, f"s{i}.png")).convert("RGBA") for i in range(1, 6)]
        if nuevo:                                 # recorta el aire de los costados
            bb = [q.getbbox() for q in cu]
            ix = min(b[0] for b in bb) - 6
            cu = [q.crop((ix, 0, max(b[2] for b in bb) + 6, 900)) for q in cu]
            x, y0, w = CABEZA_N[c]; x -= ix
        else:
            x, y0, w = cabeza(cu[0], 110)
        cuadros = []
        for i in range(1, 6):
            im = cu[i - 1]
            if c == "seba":
                im = sin_puntos_blancos(im)
            xi, yi, wi = (x, y0, w) if nuevo else cabeza(im, 110, (x - w * .75, x + w * .75))
            if abs(xi - x) > 25 or abs(wi - w) > 40:
                xi = x
            lienzo = Image.new("RGBA", (im.width + 160, im.height)); lienzo.alpha_composite(im, (40, 0))
            lado, giro, fac, dx, baja = AJUSTE_H.get(c, NORMAL_H)
            f = con_gorro(lienzo, xi + 40 + dx, yi, min(w, 215), 3, baja, lado, False, fac, M, giro)
            if c != "seba":
                f = f.resize((int(f.width * .50), int(f.height * .50)), Image.LANCZOS)
            cuadros.append(f)
        w0, h0 = cuadros[0].size
        tira = Image.new("RGBA", (w0 * 5, h0))
        for k, q in enumerate(cuadros):
            tira.paste(q, (k * w0, 0))
        tira.save(os.path.join(dst, f"{c}.png"))
        medidas[c] = [w0, h0, round((x + 40) * (w0 / (im.width + 160)))]
    ruta = os.path.join(ROOT, "medidas.json")
    prev = json.load(open(ruta)) if os.path.exists(ruta) else {}
    prev.update(medidas); json.dump(prev, open(ruta, "w"))


def sin_toca(im):
    """Borra la parte alta y blanca de la toca de Tomás, sin tocar el pelo."""
    a = np.array(im)
    y0 = np.nonzero((a[..., 3] > 128).any(1))[0][0]
    a[:y0 + 50] = 0
    blanco = (a[..., :3].min(-1) > 165) & (a[..., 3] > 0); blanco[y0 + 66:] = False
    a[blanco] = 0
    return Image.fromarray(a)


def chibis(solo=None):
    dst = os.path.join(ROOT, "assets", "chibi")
    for c in solo or HUM + SOLO_CHIBI:
        hoja = Image.open(os.path.join(GEN, c, "movimientos_rnormal_reconstructed.png")).convert("RGBA")
        a = hoja.crop((0, 0, 128, 128))
        ext = os.path.join(GEN, c, "Extended", "movimientos_extended_reconstructed.png")
        che = os.path.join(CHEER, c + "_cheer.png")
        com = os.path.join(ROOT, "fuentes", "comerciantes", c + "_b.png")
        if os.path.exists(com):                   # comerciantes: brazos en alto armados con su propio dibujo
            b = Image.open(com).convert("RGBA").resize((256, 256), Image.NEAREST)
        elif os.path.exists(che):
            b = Image.open(che).convert("RGBA").resize((256, 256), Image.LANCZOS)
            if c == "seba":                       # va grande al centro: pixel nítido
                b = b.resize((128, 128), Image.LANCZOS)
                b.putalpha(b.getchannel("A").point(lambda v: 255 if v > 120 else 0))
                b = b.resize((256, 256), Image.NEAREST)
        elif os.path.exists(ext):
            b = Image.open(ext).convert("RGBA").crop((256, 512, 384, 640)).resize((256, 256), Image.NEAREST)
        else:
            b = a.resize((256, 256), Image.NEAREST)
        a = a.resize((256, 256), Image.NEAREST)
        par = Image.new("RGBA", (512, 256 + MARGEN_C))
        for nom, im in (("a", a), ("b", b)):
            if c == "tomas":                      # el gorro reemplaza al de cocina solo en la copia del video
                im = sin_toca(im)
            al = np.array(im.getchannel("A")) > 128
            ref = (62, 194) if nom == "a" else (74, 182)
            x, y0, w = cabeza(im, 46, ref)
            lado, giro, fac, dx, baja = AJUSTE_C.get(c, NORMAL_C)
            f = con_gorro(im, x + dx, y0, min(w, 104), 2, baja, lado, False, fac, MARGEN_C, giro)
            par.paste(f, (0 if nom == "a" else 256, 0))
        par.save(os.path.join(dst, f"{c}.png"))


def seba_camina():
    """Tira de Seba caminando a la derecha y saltando, con gorro: 4 pasos + 4 de salto."""
    hoja = Image.open(os.path.join(GEN, "seba", "movimientos_rnormal_reconstructed.png")).convert("RGBA")
    ext = Image.open(os.path.join(GEN, "seba", "Extended", "movimientos_extended_reconstructed.png")).convert("RGBA")
    q = lambda h, c, f: h.crop((c * 128, f * 128, c * 128 + 128, f * 128 + 128))
    cu = [q(hoja, 0, 7), q(hoja, 1, 6), q(hoja, 2, 7), q(hoja, 2, 6)]        # zancada y paso, alternados
    cu += [q(ext, c, 7) for c in range(4)]
    cu[6] = cu[6].transpose(Image.FLIP_LEFT_RIGHT)      # en la hoja este cuadro mira al otro lado
    tira = Image.new("RGBA", (256 * 8, 256 + MARGEN_C))
    for k, im in enumerate(cu):
        im = im.resize((256, 256), Image.NEAREST)
        x, y0, w = cabeza(im, 46, (84, 172))
        f = con_gorro(im, x - 8, y0, min(w, 100), 2, 5, -1, False, .90, MARGEN_C, 16)
        tira.paste(f, (k * 256, 0))
    tira.save(os.path.join(ROOT, "assets", "chibi", "seba_camina.png"))


if __name__ == "__main__":
    import sys
    chibis(sys.argv[1:] or None); seba_camina()
    humanizados(sys.argv[1:] or None)
