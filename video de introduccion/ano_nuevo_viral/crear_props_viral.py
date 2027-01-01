# Props festivos de Año Nuevo en pixel art premium (supersampling 4x + Lanczos + contorno limpio).
# Cumple estándar de calidad AGENTS.md (Reglas 6 y 7): volumen 3D, 6+ tonos por material,
# luz desde arriba-izquierda, reflejos especulares y micro-detalles. Cero placeholders planos.
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, "assets", "art")


def mezcla(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(len(a)))


def rampa(pts, t):
    t = max(0.0, min(1.0, t))
    for (t0, c0), (t1, c1) in zip(pts, pts[1:]):
        if t <= t1:
            return mezcla(c0, c1, (t - t0) / max(1e-6, (t1 - t0)))
    return pts[-1][1]


def finalizar_pixel(im_hi, w, h, escala_final=3, contorno=(28, 16, 22, 255), threshold=120):
    """Reduce supersampling 4x -> (w,h) con Lanczos, binariza alfa, agrega contorno limpio y escala x3 NEAREST."""
    low = im_hi.resize((w, h), Image.LANCZOS)
    al = low.getchannel("A").point(lambda v: 255 if v > threshold else 0)
    low.putalpha(al)
    borde = al.filter(ImageFilter.MaxFilter(3))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    if contorno is not None:
        sil = Image.new("RGBA", (w, h), contorno)
        out.paste(sil, (0, 0), borde)
    out.alpha_composite(low)
    if escala_final > 1:
        out = out.resize((w * escala_final, h * escala_final), Image.NEAREST)
    return out


def gorro_fiesta(nombre, paleta_cono, paleta_franja, seed=1):
    """Gorro cónico brillante de Año Nuevo (NO gorro navideño), 96x112 lógico -> 288x336."""
    rnd = random.Random(seed)
    w, h = 96, 112
    S = 4
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    cx = W * 0.50
    top_x, top_y = W * 0.50, 22 * S
    base_y = 94 * S
    half_w = 34 * S

    # Cuerpo cónico modelado 3D (franja por franja horizontal con curva inferior convexa)
    for y in range(int(top_y), int(base_y) + 1):
        v = (y - top_y) / max(1.0, (base_y - top_y))
        rw = max(2.0, half_w * (v ** 0.96))
        x0 = int(cx - rw)
        x1 = int(cx + rw)
        for x in range(x0, x1 + 1):
            u = (x - cx) / max(1.0, rw)  # -1 izq .. +1 der
            # Iluminación cilíndrica desde arriba-izquierda (-0.35)
            luz = 1.0 - abs(u + 0.34) * 0.85
            luz = max(0.0, min(1.0, luz * (0.95 - 0.12 * v)))
            # Franjas diagonales festivas
            stripe_val = (u * 1.45 + v * 4.2) % 1.0
            es_franja = stripe_val < 0.28
            # Pequeños brillos/lentejuelas
            es_glitter = ((x // 7) * 31 + (y // 7) * 17 + seed * 13) % 47 == 0
            if es_glitter and luz > 0.35:
                col = (255, 252, 226)
            elif es_franja:
                col = rampa(paleta_franja, luz)
            else:
                col = rampa(paleta_cono, luz)
            # Curva sutil en el borde inferior del cono
            yb_lim = base_y + math.cos(u * math.pi * 0.5) * 6.0 * S
            if y <= yb_lim:
                im.putpixel((x, y), col + (255,))

    # Base de oropel / flecos brillantes dorados (con volumen)
    for i in range(58):
        u = -1.0 + 2.0 * (i / 57.0)
        bx = cx + u * (half_w + 3 * S)
        by = base_y + math.cos(u * math.pi * 0.5) * 6.0 * S - 2 * S
        r = rnd.uniform(3.4, 5.4) * S
        # Sombra base del oropel
        d.ellipse([bx - r, by - r * 0.55, bx + r, by + r * 0.95], fill=(138, 86, 22, 255))
        # Cuerpo dorado
        col_o = (255, 220, 96, 255) if u < 0.35 else (218, 152, 46, 255)
        d.ellipse([bx - r * 0.9, by - r * 0.72, bx + r * 0.9, by + r * 0.62], fill=col_o)
        # Flequito brillante y destello superior
        if i % 2 == 0:
            d.ellipse([bx - r * 0.45, by - r * 0.58, bx + r * 0.15, by - r * 0.10], fill=(255, 248, 210, 255))
        # Micro flecos verticales
        d.line([(bx, by + r * 0.3), (bx + rnd.uniform(-1.5, 1.5) * S, by + r * 1.15)], fill=(255, 232, 134, 255), width=max(2, S // 2))

    # Pompón dorado brillante en la punta (múltiples capas de pétalos/oropel)
    pr = 11.5 * S
    d.ellipse([top_x - pr, top_y - pr, top_x + pr, top_y + pr], fill=(166, 98, 24, 255))
    for k in range(18):
        ang = k / 18.0 * 2 * math.pi
        rr = rnd.uniform(6.5, 11.5) * S
        ex = top_x + math.cos(ang) * rr
        ey = top_y + math.sin(ang) * rr
        col = (255, 244, 190, 255) if math.sin(ang) < 0.0 and math.cos(ang) < 0.4 else (246, 192, 68, 255)
        d.line([(top_x, top_y), (ex, ey)], fill=col, width=int(2.4 * S))
    d.ellipse([top_x - pr * 0.62, top_y - pr * 0.62, top_x + pr * 0.35, top_y + pr * 0.35], fill=(255, 236, 146, 255))
    d.ellipse([top_x - pr * 0.42, top_y - pr * 0.48, top_x - pr * 0.02, top_y - pr * 0.08], fill=(255, 255, 240, 255))

    # Pequeñas estrellas de brillo incrustadas en el cono
    for sx, sy, sr in ((cx - 12 * S, 68 * S, 3.6 * S), (cx + 10 * S, 56 * S, 2.8 * S), (cx - 4 * S, 44 * S, 2.2 * S)):
        pts = [(sx, sy - sr), (sx + sr * 0.3, sy - sr * 0.3), (sx + sr, sy), (sx + sr * 0.3, sy + sr * 0.3),
               (sx, sy + sr), (sx - sr * 0.3, sy + sr * 0.3), (sx - sr, sy), (sx - sr * 0.3, sy - sr * 0.3)]
        d.polygon(pts, fill=(255, 252, 224, 255))

    out = finalizar_pixel(im, w, h, escala_final=3, contorno=(34, 18, 24, 255))
    out.save(os.path.join(OUT, nombre))


def espumante():
    """Botella de espumante/champaña festiva con vidrio verde esmeralda 3D, aluminio dorado y espuma."""
    w, h = 96, 160
    S = 4
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    cx = W * 0.50

    # Perfil de la botella (radio en px lógicos por altura y)
    def radio_botella(y_log):
        if y_log < 16:
            return 0
        if y_log < 24:
            return 8.5  # boca/corcho
        if y_log < 56:
            t = (y_log - 24) / 32.0
            return 7.5 + 3.0 * t  # cuello
        if y_log < 88:
            t = (y_log - 56) / 32.0
            return 10.5 + 18.5 * math.sin(t * math.pi * 0.5) ** 1.15  # hombros suaves
        if y_log < 146:
            return 29.0  # cuerpo
        if y_log < 152:
            t = (y_log - 146) / 6.0
            return 29.0 - 3.5 * t  # base redondeada
        return 0

    pal_vidrio = [
        (0.00, (12, 34, 22)),
        (0.25, (20, 62, 38)),
        (0.55, (38, 102, 60)),
        (0.82, (82, 152, 94)),
        (1.00, (162, 214, 146)),
    ]
    pal_oro = [
        (0.00, (128, 76, 18)),
        (0.28, (186, 124, 34)),
        (0.60, (242, 192, 72)),
        (0.85, (255, 228, 132)),
        (1.00, (255, 252, 220)),
    ]

    for y in range(16 * S, 152 * S):
        y_log = y / S
        rw = radio_botella(y_log) * S
        if rw <= 0:
            continue
        x0 = int(cx - rw)
        x1 = int(cx + rw)
        es_aluminio = 22 <= y_log <= 63
        es_labio = 20 <= y_log < 24
        for x in range(x0, x1 + 1):
            u = (x - cx) / max(1.0, rw)
            luz = max(0.0, min(1.0, 1.0 - abs(u + 0.36) * 0.92))
            if es_aluminio or es_labio:
                col = rampa(pal_oro, luz)
            else:
                col = rampa(pal_vidrio, luz)
                # Brillo especular vertical nítido del vidrio
                if -0.62 <= u <= -0.44 and 66 <= y_log <= 142:
                    col = mezcla(col, (238, 255, 226), 0.72)
                elif 0.56 <= u <= 0.68 and 80 <= y_log <= 140:
                    col = mezcla(col, (140, 200, 144), 0.35)
            # Curva inferior 3D
            if y_log > 144:
                col = mezcla(col, (8, 20, 14), 0.35)
            im.putpixel((x, y), col + (255,))

    # Faja/cuello rojo-dorado en la base del papel aluminio (y=60..66)
    d.rectangle([cx - 11.5 * S, 61 * S, cx + 11.5 * S, 65.5 * S], fill=(176, 36, 48, 255))
    d.rectangle([cx - 11.5 * S, 60.5 * S, cx + 11.5 * S, 62 * S], fill=(255, 224, 118, 255))
    # Medallón circular dorado al centro del hombro
    d.ellipse([cx - 5.5 * S, 67 * S, cx + 5.5 * S, 78 * S], fill=(224, 168, 52, 255), outline=(112, 62, 16, 255), width=S)
    d.ellipse([cx - 3.0 * S, 69 * S, cx + 2.0 * S, 74 * S], fill=(255, 240, 174, 255))

    # Etiqueta crema-dorada biselada en el cuerpo (y=96..132)
    ex0, ey0, ex1, ey1 = int(cx - 23 * S), 97 * S, int(cx + 23 * S), 132 * S
    d.rounded_rectangle([ex0, ey0, ex1, ey1], radius=3 * S, fill=(142, 92, 28, 255))
    d.rounded_rectangle([ex0 + 2 * S, ey0 + 2 * S, ex1 - 2 * S, ey1 - 2 * S], radius=2 * S, fill=(252, 238, 202, 255))
    d.rounded_rectangle([ex0 + 3.5 * S, ey0 + 3.5 * S, ex1 - 3.5 * S, ey1 - 3.5 * S], radius=1.5 * S, outline=(218, 164, 60, 255), width=S)
    # Líneas elegantes simulando tipografía dorada/oscura en la etiqueta
    d.rectangle([cx - 13 * S, 105 * S, cx + 13 * S, 109 * S], fill=(168, 42, 48, 255))
    d.rectangle([cx - 16 * S, 113 * S, cx + 16 * S, 116 * S], fill=(78, 48, 28, 255))
    d.rectangle([cx - 9 * S, 120 * S, cx + 9 * S, 123 * S], fill=(208, 152, 42, 255))
    # Sombra derecha de la etiqueta siguiendo curvatura cilíndrica
    for y in range(ey0 + 2 * S, ey1 - 2 * S):
        for x in range(int(cx + 12 * S), ex1 - 2 * S):
            r, g, b, a = im.getpixel((x, y))
            t = (x - (cx + 12 * S)) / max(1.0, (ex1 - 2 * S - (cx + 12 * S)))
            c = mezcla((r, g, b), (146, 118, 84), t * 0.45)
            im.putpixel((x, y), c + (a,))

    # Espuma dorada y burbujas rebalsando por la boca
    rnd = random.Random(2027)
    espuma_pts = [
        (0, 14, 10), (-7, 16, 6.5), (7, 16, 6.5), (-3, 8, 7.5), (5, 9, 6.2),
        (0, 4, 5.2), (-9, 22, 4.5), (9, 23, 4.5), (-13, 12, 3.2), (14, 11, 3.2),
        (-16, 5, 2.2), (17, 4, 2.6), (3, 1, 2.4),
    ]
    for dx, yy, rr in espuma_pts:
        bx, by, r = cx + dx * S, yy * S, rr * S
        d.ellipse([bx - r, by - r, bx + r, by + r], fill=(242, 206, 120, 255))
        d.ellipse([bx - r * 0.85, by - r * 0.85, bx + r * 0.6, by + r * 0.55], fill=(255, 250, 232, 255))
        d.ellipse([bx - r * 0.5, by - r * 0.55, bx, by - r * 0.15], fill=(255, 255, 255, 255))

    out = finalizar_pixel(im, w, h, escala_final=3, contorno=(22, 16, 20, 255))
    out.save(os.path.join(OUT, "espumante.png"))


def copas():
    """Dos copas flauta brindando con espumante dorado y destello central, 110x110 -> 330x330."""
    w, h = 110, 110
    S = 4
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    def una_copa(ang):
        c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        dc = ImageDraw.Draw(c)
        cx, cy = W * 0.5, H * 0.5
        # Base ovalada
        dc.ellipse([cx - 14 * S, cy + 32 * S, cx + 14 * S, cy + 40 * S], fill=(176, 212, 232, 255), outline=(92, 124, 152, 255), width=S)
        dc.ellipse([cx - 9 * S, cy + 33 * S, cx + 4 * S, cy + 36 * S], fill=(255, 255, 255, 210))
        # Tallo
        dc.rectangle([cx - 2.3 * S, cy + 7 * S, cx + 2.3 * S, cy + 35 * S], fill=(198, 228, 244, 255))
        dc.rectangle([cx - 1.8 * S, cy + 8 * S, cx - 0.2 * S, cy + 34 * S], fill=(255, 255, 255, 240))
        # Cáliz (cristal traslúcido)
        caliz = [
            (cx - 10 * S, cy - 30 * S), (cx + 10 * S, cy - 30 * S),
            (cx + 12.5 * S, cy - 2 * S), (cx + 7 * S, cy + 8 * S),
            (cx - 7 * S, cy + 8 * S), (cx - 12.5 * S, cy - 2 * S),
        ]
        dc.polygon(caliz, fill=(214, 238, 252, 195))
        # Líquido dorado champaña
        liq = [
            (cx - 9.8 * S, cy - 14 * S), (cx + 9.8 * S, cy - 14 * S),
            (cx + 10.6 * S, cy - 2 * S), (cx + 6 * S, cy + 6 * S),
            (cx - 6 * S, cy + 6 * S), (cx - 10.6 * S, cy - 2 * S),
        ]
        dc.polygon(liq, fill=(238, 178, 52, 255))
        liq_hi = [
            (cx - 9.2 * S, cy - 13 * S), (cx - 1.5 * S, cy - 13 * S),
            (cx - 2.0 * S, cy + 5 * S), (cx - 6.0 * S, cy + 5 * S), (cx - 9.4 * S, cy - 2 * S),
        ]
        dc.polygon(liq_hi, fill=(255, 224, 112, 255))
        # Espuma en la superficie del líquido
        dc.ellipse([cx - 10 * S, cy - 17 * S, cx + 10 * S, cy - 11 * S], fill=(255, 246, 206, 255))
        # Burbujitas dentro del espumante
        for bx, by, br in ((-4, -8, 1.5), (3, -5, 1.3), (-1, 0, 1.6), (4, -11, 1.4), (-5, -2, 1.1)):
            dc.ellipse([(cx + (bx - br) * S), (cy + (by - br) * S), (cx + (bx + br) * S), (cy + (by + br) * S)], fill=(255, 252, 232, 255))
        # Reflejo vertical del cristal + borde superior
        dc.line([(cx - 8.5 * S, cy - 27 * S), (cx - 10 * S, cy - 3 * S)], fill=(255, 255, 255, 235), width=int(2.2 * S))
        dc.ellipse([cx - 10 * S, cy - 32.5 * S, cx + 10 * S, cy - 27.5 * S], fill=(236, 248, 255, 220), outline=(146, 178, 208, 255), width=S)
        return c.rotate(ang, Image.BICUBIC, center=(cx, cy))

    c_izq = una_copa(-19)
    c_der = una_copa(19)
    im.alpha_composite(c_izq, (-16 * S, 4 * S))
    im.alpha_composite(c_der, (16 * S, 4 * S))

    # Destello estelar en el choque de ambas copas
    d = ImageDraw.Draw(im)
    sx, sy = W * 0.50, 26 * S
    for ang, L in ((0, 15), (90, 18), (180, 15), (270, 18), (45, 9), (135, 9), (225, 9), (315, 9)):
        rad = math.radians(ang)
        d.line([(sx, sy), (sx + math.cos(rad) * L * S, sy + math.sin(rad) * L * S)], fill=(255, 242, 168, 255), width=int(2.2 * S))
    d.ellipse([sx - 4.5 * S, sy - 4.5 * S, sx + 4.5 * S, sy + 4.5 * S], fill=(255, 255, 240, 255))

    out = finalizar_pixel(im, w, h, escala_final=3, contorno=(34, 22, 34, 255))
    out.save(os.path.join(OUT, "copas.png"))


def bengala(nombre, fase=0):
    """Varita de bengala/estrellita con chispas alternas doradas/blancas/turquesa, 80x100 -> 240x300."""
    rnd = random.Random(101 + fase * 37)
    w, h = 80, 100
    S = 4
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Varilla metálica oscura
    d.line([(40 * S, 92 * S), (40 * S, 36 * S)], fill=(72, 68, 82, 255), width=int(3.2 * S))
    d.line([(39.2 * S, 92 * S), (39.2 * S, 38 * S)], fill=(156, 152, 168, 255), width=max(2, S))

    cx, cy = 40 * S, 35 * S
    # Resplandor cálido interno
    for r, col in ((22, (255, 194, 72, 70)), (15, (255, 228, 128, 130)), (9, (255, 248, 212, 220))):
        d.ellipse([cx - r * S, cy - r * S, cx + r * S, cy + r * S], fill=col)

    # Rayos chispeantes en estrella (rotados ligeramente según fase)
    n_rayos = 14
    for i in range(n_rayos):
        ang = i / n_rayos * 2 * math.pi + fase * 0.26 + rnd.uniform(-0.08, 0.08)
        L = (rnd.uniform(22, 31) if i % 2 == 0 else rnd.uniform(12, 18)) * S
        col = rnd.choice([(255, 252, 224, 255), (255, 214, 76, 255), (255, 164, 72, 255), (126, 236, 246, 255)])
        d.line([(cx, cy), (cx + math.cos(ang) * L, cy + math.sin(ang) * L)], fill=col, width=int(2.2 * S))
        # Punta chispa
        px, py = cx + math.cos(ang) * (L + 3 * S), cy + math.sin(ang) * (L + 3 * S)
        rr = rnd.uniform(1.6, 2.8) * S
        d.ellipse([px - rr, py - rr, px + rr, py + rr], fill=(255, 255, 240, 255))

    d.ellipse([cx - 5.5 * S, cy - 5.5 * S, cx + 5.5 * S, cy + 5.5 * S], fill=(255, 255, 246, 255))

    low = im.resize((w, h), Image.LANCZOS)
    out = low.resize((w * 3, h * 3), Image.NEAREST)
    out.save(os.path.join(OUT, nombre))


def corazon():
    """Corazón pixel art cálido con volumen 3D, 48x44 -> 144x132."""
    w, h = 48, 44
    S = 4
    W, H = w * S, h * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    def en_corazon(nx, ny):
        # Fórmula clásica de corazón escalada
        return (nx * nx + ny * ny - 1.0) ** 3 - nx * nx * (ny ** 3) <= 0.0

    pal = [
        (0.00, (118, 18, 42)),
        (0.32, (176, 30, 56)),
        (0.65, (232, 58, 78)),
        (0.88, (255, 118, 128)),
        (1.00, (255, 206, 208)),
    ]
    for y in range(H):
        ny = 1.25 - (y / H) * 2.55
        for x in range(W):
            nx = (x / W) * 2.65 - 1.325
            if en_corazon(nx, ny):
                luz = max(0.0, min(1.0, 0.56 - 0.34 * nx + 0.34 * ny))
                # Sombra suave continua en el borde inferior-derecho
                if ny < -0.25:
                    s_der = max(0.0, min(1.0, (nx + 0.2) * 0.6)) * max(0.0, min(1.0, (-0.25 - ny) * 0.6))
                    luz *= (1.0 - 0.30 * s_der)
                col = rampa(pal, luz)
                im.putpixel((x, y), col + (255,))

    # Destello especular arriba a la izquierda
    d.ellipse([11 * S, 9 * S, 18 * S, 15 * S], fill=(255, 214, 218, 255))
    d.ellipse([12.5 * S, 10 * S, 15.5 * S, 12.5 * S], fill=(255, 255, 255, 255))

    out = finalizar_pixel(im, w, h, escala_final=3, contorno=(58, 16, 28, 255))
    out.save(os.path.join(OUT, "corazon_pixel.png"))


def glitter_bokeh():
    """Mosaico transparente sin costura de destellos dorados y bokeh cálido suave (1080x1920)."""
    rnd = random.Random(2027)
    im = Image.new("RGBA", (1080, 1920), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Bokeh cálido suave
    bokeh = Image.new("RGBA", (1080, 1920), (0, 0, 0, 0))
    db = ImageDraw.Draw(bokeh)
    cols_b = [(255, 214, 96), (255, 240, 184), (255, 162, 126), (164, 232, 255)]
    for _ in range(38):
        x, y = rnd.randrange(1080), rnd.randrange(1920)
        r = rnd.randint(10, 26)
        c = rnd.choice(cols_b)
        a = rnd.randint(36, 78)
        for ox in (-1080, 0, 1080):
            for oy in (-1920, 0, 1920):
                X, Y = x + ox, y + oy
                if -r * 2 < X < 1080 + r * 2 and -r * 2 < Y < 1920 + r * 2:
                    db.ellipse([X - r, Y - r, X + r, Y + r], fill=c + (a,))
    im.alpha_composite(bokeh.filter(ImageFilter.GaussianBlur(6)))

    # Destellos en cruz pixelados (sparkle glitter)
    cols_g = [(255, 248, 206), (255, 218, 92), (255, 255, 255), (255, 192, 118)]
    for _ in range(95):
        x, y = rnd.randrange(1080), rnd.randrange(1920)
        arm = rnd.choice([4, 6, 9, 12])
        c = rnd.choice(cols_g)
        a = rnd.randint(165, 245)
        for ox in (-1080, 0, 1080):
            for oy in (-1920, 0, 1920):
                X, Y = x + ox, y + oy
                if -arm * 2 < X < 1080 + arm * 2 and -arm * 2 < Y < 1920 + arm * 2:
                    d.rectangle([X - 1, Y - arm, X + 1, Y + arm], fill=c + (a,))
                    d.rectangle([X - arm, Y - 1, X + arm, Y + 1], fill=c + (a,))
                    d.rectangle([X - 2, Y - 2, X + 2, Y + 2], fill=(255, 255, 246, a))

    im.save(os.path.join(OUT, "glitter_bokeh.png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    pal_rojo = [(0.0, (98, 16, 30)), (0.35, (162, 26, 44)), (0.70, (218, 48, 62)), (1.0, (252, 116, 112))]
    pal_oro = [(0.0, (124, 74, 16)), (0.35, (186, 122, 28)), (0.70, (244, 192, 64)), (1.0, (255, 240, 164))]
    pal_crema = [(0.0, (168, 132, 74)), (0.50, (236, 206, 138)), (1.0, (255, 248, 220))]

    gorro_fiesta("gorro_fiesta_rojo.png", pal_rojo, pal_oro, seed=11)
    gorro_fiesta("gorro_fiesta_oro.png", pal_oro, pal_crema, seed=23)
    espumante()
    copas()
    bengala("bengala_0.png", fase=0)
    bengala("bengala_1.png", fase=1)
    corazon()
    glitter_bokeh()
    print("Props virales pixel art listos en", OUT)


if __name__ == "__main__":
    main()
