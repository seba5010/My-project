"""Genera cand_mesa_caja.png (64x72) y qa_mesa_caja.png (x8) para Villa del Chef.

Solo Python 3 estandar + Pillow. Dibujo directo pixel a pixel, sin reescalado
suave ni numpy, con semilla fija para vetas de madera reproducibles.
"""

from pathlib import Path
import random
from PIL import Image

OUT_DIR = Path(__file__).resolve().parent
CANVAS_W = 64
CANVAS_H = 72
SEED = 20261225

NEAREST = getattr(Image, "Resampling", Image).NEAREST


def hex_rgba(hex_str, a=255):
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# Paletas calibradas (>= 5 tonos por material)
OUTLINE = hex_rgba("#2A1822")
SHADOW_CAST = hex_rgba("#3B1D1B")
SHADOW_FLOOR_RGB = (34, 16, 26)

WOOD = [
    hex_rgba("#FCE2AE"),  # 0 brillo maximo
    hex_rgba("#F6CA86"),  # 1 luz calida
    hex_rgba("#E8A662"),  # 2 miel clara
    hex_rgba("#CC7E44"),  # 3 madera media
    hex_rgba("#A65C32"),  # 4 nogal suave
    hex_rgba("#7A3F24"),  # 5 madera sombra
    hex_rgba("#5C2E1E"),  # 6 sombra profunda
    hex_rgba("#4E261A"),  # 7 receso / junta
]

BRONZE = [
    hex_rgba("#FFF2B2"),  # 0 destello
    hex_rgba("#E8B84E"),  # 1 laton claro
    hex_rgba("#C48B2E"),  # 2 bronce medio
    hex_rgba("#8E5B1C"),  # 3 bronce sombra
    hex_rgba("#5A3412"),  # 4 bronce oscuro
    hex_rgba("#3A200C"),  # 5 remache / contorno interno
]

GLASS = [
    hex_rgba("#F2FDFF"),  # 0 brillo especular
    hex_rgba("#C4EBF5"),  # 1 borde luz
    hex_rgba("#8AC4D6"),  # 2 vidrio medio
    hex_rgba("#5A8FA6"),  # 3 vidrio sombra
    hex_rgba("#385E74"),  # 4 borde oscuro
]

COINS = [
    hex_rgba("#FFF3A8"),  # 0 destello
    hex_rgba("#F2C644"),  # 1 oro claro
    hex_rgba("#D49624"),  # 2 oro medio
    hex_rgba("#9E6418"),  # 3 oro sombra
    hex_rgba("#6E3E12"),  # 4 canto oscuro
]

CLAY = [
    hex_rgba("#EA925E"),  # 0 luz terracota
    hex_rgba("#D67240"),  # 1 greda clara
    hex_rgba("#B8542C"),  # 2 greda media
    hex_rgba("#8C381C"),  # 3 greda sombra
    hex_rgba("#5C2212"),  # 4 base / sombra profunda
]

FOLIAGE = [
    hex_rgba("#A2DF74"),  # 0 luz hoja
    hex_rgba("#6EC04E"),  # 1 verde claro
    hex_rgba("#469638"),  # 2 verde medio
    hex_rgba("#2E6E2C"),  # 3 verde sombra
    hex_rgba("#1F4A22"),  # 4 receso hoja
]

FLOWER = [
    hex_rgba("#FFA8D6"),  # 0 petalo luz
    hex_rgba("#FF5CAE"),  # 1 fucsia brillante
    hex_rgba("#DE2882"),  # 2 fucsia medio
    hex_rgba("#A6165E"),  # 3 fucsia sombra
    hex_rgba("#6E0F44"),  # 4 centro oscuro petalo
]
PISTIL_HI = hex_rgba("#FFE26A")
PISTIL_LO = hex_rgba("#E09A20")


def put_px(img, x, y, rgba):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), rgba)


def blend_px(img, x, y, rgba):
    if not (0 <= x < img.width and 0 <= y < img.height):
        return
    sr, sg, sb, sa = rgba
    if sa <= 0:
        return
    dr, dg, db, da = img.getpixel((x, y))
    if sa >= 255 or da == 0:
        img.putpixel((x, y), (sr, sg, sb, sa))
        return
    a_s = sa / 255.0
    a_d = da / 255.0
    a_out = a_s + a_d * (1.0 - a_s)
    r = int(round((sr * a_s + dr * a_d * (1.0 - a_s)) / a_out))
    g = int(round((sg * a_s + dg * a_d * (1.0 - a_s)) / a_out))
    b = int(round((sb * a_s + db * a_d * (1.0 - a_s)) / a_out))
    a = int(round(a_out * 255.0))
    img.putpixel((x, y), (r, g, b, a))


def fill_rect(img, x0, y0, x1, y1, rgba):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put_px(img, x, y, rgba)


def draw_bevel_rect(img, x0, y0, x1, y1, palette, base_idx, border=OUTLINE,
                    grain_axis="h", rng=None, recessed=False):
    """Dibuja rectangulo con contorno, bisel direccional y veta determinista."""
    w = max(1, x1 - x0)
    h = max(1, y1 - y0)
    max_i = len(palette) - 1
    hi = palette[max(0, base_idx - 1)]
    hi2 = palette[max(0, base_idx - 2)]
    lo = palette[min(max_i, base_idx + 1)]
    lo2 = palette[min(max_i, base_idx + 2)]
    top_col = lo if recessed else hi
    left_col = lo2 if recessed else hi2
    bot_col = hi if recessed else lo2
    right_col = hi if recessed else lo

    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            on_edge = (x == x0 or x == x1 or y == y0 or y == y1)
            if border is not None and on_edge:
                put_px(img, x, y, border)
                continue
            if y == y0 + (1 if border is not None else 0):
                put_px(img, x, y, top_col)
                continue
            if x == x0 + (1 if border is not None else 0):
                put_px(img, x, y, left_col)
                continue
            if y == y1 - (1 if border is not None else 0):
                put_px(img, x, y, bot_col)
                continue
            if x == x1 - (1 if border is not None else 0):
                put_px(img, x, y, right_col)
                continue

            tx = (x - x0) / w
            ty = (y - y0) / h
            tone = base_idx
            if tx * 0.65 + ty * 0.35 > 0.72:
                tone += 1
            elif tx * 0.65 + ty * 0.35 < 0.28:
                tone -= 1
            if rng is not None:
                if grain_axis == "h":
                    if ((y * 3 + x // 5) % 4 == 0) and rng.random() < 0.55:
                        tone += 1 if rng.random() < 0.65 else -1
                else:
                    if ((x * 3 + y // 4) % 4 == 0) and rng.random() < 0.55:
                        tone += 1 if rng.random() < 0.65 else -1
            tone = max(0, min(max_i, tone))
            put_px(img, x, y, palette[tone])


def draw_floor_shadow(img):
    """Capa 1: sombra de contacto suave abrazando la base (y=68..71)."""
    rows = {
        68: (0, 63, 45),
        69: (0, 63, 85),
        70: (1, 62, 125),
        71: (3, 60, 55),
    }
    for y, (xs, xe, peak_a) in rows.items():
        for x in range(xs, xe + 1):
            dist_edge = min(x - xs, xe - x)
            fade = 1.0
            if dist_edge == 0:
                fade = 0.35
            elif dist_edge == 1:
                fade = 0.65
            elif dist_edge == 2:
                fade = 0.85
            a = int(round(peak_a * fade))
            blend_px(img, x, y, (*SHADOW_FLOOR_RGB, a))


def draw_plinth(img, rng):
    """Capa 2: zocalo de base x=2..61, y=65..69 (apoyado en filas 68-69)."""
    for x in range(2, 62):
        put_px(img, x, 65, WOOD[6])
        put_px(img, x, 69, OUTLINE)
    for y in range(66, 69):
        put_px(img, 2, y, OUTLINE)
        put_px(img, 61, y, OUTLINE)
    # Interior con bisel superior y vetas horizontales oscuras
    for x in range(3, 61):
        t = (x - 3) / 57.0
        # Fila 66: labio superior iluminado hacia la izquierda
        top_idx = 4 if t < 0.32 else (5 if t < 0.72 else 6)
        put_px(img, x, 66, WOOD[top_idx])
        # Fila 67: cuerpo con veta
        mid_idx = 5 if t < 0.45 else 6
        if rng.random() < 0.25:
            mid_idx = min(7, mid_idx + 1)
        elif rng.random() < 0.14 and t < 0.6:
            mid_idx = max(4, mid_idx - 1)
        put_px(img, x, 67, WOOD[mid_idx])
        # Fila 68: sombra de apoyo inferior
        bot_idx = 6 if t < 0.55 else 7
        put_px(img, x, 68, WOOD[bot_idx])
    # Sutiles esquineros de zocalo
    for x in (4, 5, 58, 59):
        put_px(img, x, 66, WOOD[3] if x < 10 else WOOD[5])
        put_px(img, x, 67, WOOD[4] if x < 10 else WOOD[6])
    # Contorno en esquinas inferiores redondeadas del zocalo
    put_px(img, 2, 68, OUTLINE)
    put_px(img, 61, 68, OUTLINE)


def draw_body_base(img, rng):
    """Capa 3: frente cerrado del mostrador x=3..60, y=46..64 (19 px)."""
    for y in range(46, 65):
        put_px(img, 3, y, OUTLINE)
        put_px(img, 60, y, OUTLINE)
    for x in range(4, 60):
        t = (x - 4) / 55.0
        # Sombra proyectada bajo la cubierta
        put_px(img, x, 46, SHADOW_CAST)
        put_px(img, x, 47, WOOD[7] if t > 0.25 else WOOD[6])
        for y in range(48, 65):
            base = 4 if t < 0.4 else 5
            if y >= 62:
                base = min(6, base + 1)
            if rng.random() < 0.18:
                base = max(3, min(6, base + (1 if rng.random() < 0.6 else -1)))
            put_px(img, x, y, WOOD[base])


def draw_bronze_pull(img, x0, y0):
    """Tirador esculpido de bronce (6x3 px)."""
    # Sombra bajo tirador sobre el cajon
    for x in range(x0, x0 + 6):
        blend_px(img, x, y0 + 3, (42, 24, 34, 150))
    rows = [
        "510024",
        "531135",
        "553345",
    ]
    for dy, row in enumerate(rows):
        for dx, ch in enumerate(row):
            put_px(img, x0 + dx, y0 + dy, BRONZE[int(ch)])


def draw_rivet(img, x, y, bright=True):
    """Remache de bronce diminuto (1 px con brillo)."""
    put_px(img, x, y, BRONZE[0] if bright else BRONZE[2])


def draw_side_drawer(img, x0, y0, x1, y1, rng, is_left=True):
    """Cajon lateral con bisel, vetas, 4 remaches y tirador de bronce 6x3."""
    draw_bevel_rect(img, x0, y0, x1, y1, WOOD, base_idx=3,
                    border=OUTLINE, grain_axis="h", rng=rng, recessed=False)
    # Brillo en canto superior del cajon y sombra fina en la base
    for x in range(x0 + 1, x1):
        if is_left:
            put_px(img, x, y0 + 1, WOOD[1] if x <= x0 + 6 else WOOD[2])
            put_px(img, x, y1 - 1, WOOD[5])
        else:
            put_px(img, x, y0 + 1, WOOD[2] if x <= x0 + 6 else WOOD[3])
            put_px(img, x, y1 - 1, WOOD[6])
    # Veta horizontal sutil dentro del cajon
    for y in (y0 + 2, y0 + 3, y1 - 3, y1 - 2):
        for x in range(x0 + 2, x1 - 1):
            if x % 5 != 0:
                put_px(img, x, y, WOOD[4] if (x + y + rng.randint(0, 1)) % 3 == 0 else WOOD[3])
    # Cuatro remaches esquineros en el cajon
    draw_rivet(img, x0 + 2, y0 + 2, bright=True)
    draw_rivet(img, x1 - 2, y0 + 2, bright=True)
    draw_rivet(img, x0 + 2, y1 - 2, bright=False)
    draw_rivet(img, x1 - 2, y1 - 2, bright=False)
    # Tirador central de bronce (6x3 px)
    draw_bronze_pull(img, x0 + 3, y0 + 4)


def draw_carved_center_panel(img, x0, y0):
    """Panel central tallado 18x12 (x=23..40, y=50..61): flor y espigas simetricas."""
    # Marco exterior con contorno oscuro y rebaje
    for x in range(x0, x0 + 18):
        put_px(img, x, y0, OUTLINE)
        put_px(img, x, y0 + 11, OUTLINE)
    for y in range(y0 + 1, y0 + 11):
        put_px(img, x0, y, OUTLINE)
        put_px(img, x0 + 17, y, OUTLINE)

    # Relieve de 16x10 pixeles dentro de x=24..39, y=51..60
    # Leyenda: . fondo receso, s sombra tallada, m madera media,
    # l madera luz, h brillo alto, b bronce centro, g oro destello
    motif = [
        "ssssss.ll.ssssss",
        "ss.s.l.hl.l.s.ss",
        "s.l.ls.hh.sl.l.s",
        ".ml.sslgblss.lm.",
        "s.ms.lhggbl.sm.s",
        ".l.s.llbbll.s.l.",
        "s.ms..slls..sm.s",
        ".ml.s.lmml.s.lm.",
        "s.s..ms..sm..s.s",
        "ssssssssssssssss",
    ]
    cmap = {
        ".": WOOD[6],
        "s": WOOD[7],
        "m": WOOD[4],
        "l": WOOD[2],
        "h": WOOD[1],
        "b": BRONZE[2],
        "g": BRONZE[0],
    }
    for dy, row in enumerate(motif):
        for dx, ch in enumerate(row):
            put_px(img, x0 + 1 + dx, y0 + 1 + dy, cmap[ch])


def draw_front_moldings_and_panels(img, rng):
    """Capa 4: molduras (y=48..49, y=62..64), cajones laterales y flor central (y=50..61)."""
    # Moldura superior continua (x=4..59, y=48..49)
    for x in range(4, 60):
        t = (x - 4) / 55.0
        put_px(img, x, 48, WOOD[1] if t < 0.35 else (WOOD[2] if t < 0.72 else WOOD[3]))
        put_px(img, x, 49, WOOD[6] if t < 0.30 else WOOD[7])

    # Moldura inferior continua (x=4..59, y=62..64)
    for x in range(4, 60):
        t = (x - 4) / 55.0
        put_px(img, x, 62, WOOD[2] if t < 0.35 else (WOOD[3] if t < 0.72 else WOOD[4]))
        put_px(img, x, 63, WOOD[5] if t < 0.50 else WOOD[6])
        put_px(img, x, 64, WOOD[7])

    # Cajones laterales en un solo nivel (x=9..20 y x=43..54, y=50..61)
    draw_side_drawer(img, 9, 50, 20, 61, rng, is_left=True)
    draw_side_drawer(img, 43, 50, 54, 61, rng, is_left=False)

    # Montantes intermedios entre cajones y panel central (x=21..22 y x=41..42)
    for y in range(50, 62):
        put_px(img, 21, y, WOOD[2])
        put_px(img, 22, y, WOOD[5])
        put_px(img, 41, y, WOOD[3])
        put_px(img, 42, y, WOOD[6])
    draw_rivet(img, 21, 51, bright=True)
    draw_rivet(img, 21, 60, bright=False)
    draw_rivet(img, 41, 51, bright=True)
    draw_rivet(img, 41, 60, bright=False)

    # Panel central con motivo floral / espiga tallada (x=23..40, y=50..61)
    draw_carved_center_panel(img, 23, 50)


def draw_pilaster_and_brackets(img, rng):
    """Capa 5: pilastras laterales (x=4..8, x=55..59, y=47..64) y 4 escuadras de bronce."""
    for x0, is_left in ((4, True), (55, False)):
        for y in range(47, 65):
            # Veta vertical con relieve cilindrico
            c0 = WOOD[2] if is_left else WOOD[3]
            c1 = WOOD[3] if is_left else WOOD[4]
            c2 = WOOD[4] if is_left else WOOD[5]
            c3 = WOOD[5] if is_left else WOOD[6]
            c4 = WOOD[6] if is_left else WOOD[7]
            if rng.random() < 0.22:
                c1, c2 = c2, c1
            put_px(img, x0, y, c0)
            put_px(img, x0 + 1, y, c1)
            put_px(img, x0 + 2, y, c2)
            put_px(img, x0 + 3, y, c3)
            put_px(img, x0 + 4, y, c4)
        # Borde interior de la pilastra
        edge_x = x0 + 4 if is_left else x0
        for y in range(47, 65):
            put_px(img, edge_x, y, OUTLINE)

    # Escuadras de bronce con remaches en las 4 esquinas
    brackets_tl = (
        "0123",
        "1425",
        "2235",
        "3555",
    )
    brackets_tr = (
        "3210",
        "5241",
        "5322",
        "5553",
    )
    brackets_bl = (
        "3555",
        "2235",
        "1425",
        "0123",
    )
    brackets_br = (
        "5553",
        "5322",
        "5241",
        "3210",
    )
    configs = [
        (4, 47, brackets_tl),
        (56, 47, brackets_tr),
        (4, 61, brackets_bl),
        (56, 61, brackets_br),
    ]
    for bx, by, pattern in configs:
        for dy, row in enumerate(pattern):
            for dx, ch in enumerate(row):
                put_px(img, bx + dx, by + dy, BRONZE[int(ch)])


def draw_counter_front_edge(img, rng):
    """Capa 6: canto delantero de cubierta (x=1..62, y=43..45)."""
    for x in (1, 62):
        put_px(img, x, 43, OUTLINE)
        put_px(img, x, 44, OUTLINE)
    for x in range(2, 62):
        t = (x - 1) / 61.0
        c43 = 1 if t < 0.25 else (2 if t < 0.65 else 3)
        c44 = 4 if t < 0.40 else (5 if t < 0.78 else 6)
        if rng.random() < 0.16:
            c43 = min(4, c43 + 1)
        if rng.random() < 0.20:
            c44 = min(6, c44 + 1)
        put_px(img, x, 43, WOOD[c43])
        put_px(img, x, 44, WOOD[c44])
        put_px(img, x, 45, OUTLINE)
    # Pequenos destellos en esquinas del canto delantero
    put_px(img, 2, 43, WOOD[0])
    put_px(img, 3, 43, WOOD[0])
    put_px(img, 2, 44, WOOD[2])


def draw_tabletop(img, rng):
    """Capa 7: cubierta superior x=2..61, y=26..42 (16 px de fondo de madera)."""
    # Contorno superior con esquinas biseladas 1 px
    for x in range(2, 62):
        put_px(img, x, 26, OUTLINE)
    for y in range(27, 43):
        put_px(img, 1, y, OUTLINE)
        put_px(img, 62, y, OUTLINE)
    # Suavizar las 2 esquinas superiores
    put_px(img, 1, 26, (0, 0, 0, 0))
    put_px(img, 62, 26, (0, 0, 0, 0))
    put_px(img, 2, 27, OUTLINE)
    put_px(img, 61, 27, OUTLINE)

    # Juntas de 3 tablones horizontales (28..31, 33..36, 38..41)
    plank_seams = {32, 37}
    # Semilla fija de nudos sutiles de madera (no interfieren con la caja ni texto)
    knots = [(13, 29), (31, 34), (22, 39), (53, 40)]

    for y in range(27, 43):
        for x in range(2, 62):
            if (x, y) in ((2, 27), (61, 27)):
                continue
            t_x = (x - 2) / 59.0
            t_y = (y - 27) / 15.0

            # Bisel iluminado superior (y=27) y frontal (y=42)
            if y == 27:
                idx = 0 if t_x < 0.28 else (1 if t_x < 0.65 else 2)
                put_px(img, x, y, WOOD[idx])
                continue
            if y == 42:
                idx = 0 if t_x < 0.20 else (1 if t_x < 0.60 else 2)
                put_px(img, x, y, WOOD[idx])
                continue

            # Juntas entre tablones
            if y in plank_seams:
                idx = 5 if t_x < 0.25 else (6 if t_x < 0.72 else 7)
                put_px(img, x, y, WOOD[idx])
                continue

            # Tono base de tablones con luz desde arriba a la izquierda
            plank_shift = 0
            if 33 <= y <= 36:
                plank_shift = 0
            elif y >= 38:
                plank_shift = 1 if t_x > 0.7 else 0
            light = t_x * 0.55 + t_y * 0.45
            if light < 0.24:
                idx = 1
            elif light < 0.56:
                idx = 2
            else:
                idx = 3
            idx += plank_shift

            # Vetas horizontales organicas con semilla fija
            wave = (y * 2 + (x // 6)) % 3
            if wave == 0 and rng.random() < 0.52:
                idx += 1
            elif rng.random() < 0.16:
                idx -= 1

            # Resalte fino inmediatamente debajo de cada junta (luz de bisel)
            if y in (33, 38) and t_x < 0.75:
                idx = min(idx, 1 if t_x < 0.35 else 2)

            # Borde lateral izquierdo (luz) y derecho (sombra)
            if x == 2:
                idx = min(idx, 1 if t_y < 0.65 else 2)
            elif x == 61:
                idx = max(idx, 4)

            idx = max(0, min(5, idx))
            put_px(img, x, y, WOOD[idx])

    # Detalle de nudos pequenos en los tablones
    for kx, ky in knots:
        put_px(img, kx, ky, WOOD[5])
        put_px(img, kx + 1, ky, WOOD[4])
        put_px(img, kx - 1, ky, WOOD[2])
        put_px(img, kx, ky + 1, WOOD[4])


def draw_counter_prop_shadows(img):
    """Capa 8: sombras suaves sobre la cubierta bajo el frasco y el macetero."""
    # Sombra bajo frasco (x=41..50, y=36..38)
    for x in range(41, 51):
        blend_px(img, x, 37, (*SHADOW_FLOOR_RGB, 95))
    for x in range(42, 50):
        blend_px(img, x, 38, (*SHADOW_FLOOR_RGB, 55))
    blend_px(img, 50, 36, (*SHADOW_FLOOR_RGB, 50))
    # Sombra bajo macetero (x=52..60, y=35..37)
    for x in range(52, 60):
        blend_px(img, x, 36, (*SHADOW_FLOOR_RGB, 100))
    for x in range(53, 59):
        blend_px(img, x, 37, (*SHADOW_FLOOR_RGB, 55))
    blend_px(img, 60, 35, (*SHADOW_FLOOR_RGB, 50))


def draw_tip_jar(img):
    """Capa 9: frasco de propinas de vidrio con monedas (x=41..49, y=25..37)."""
    # Leyenda: . vacio, O contorno, g vidrio semitransparente,
    # c destello de moneda, 0..4 tonos vidrio (o monedas en filas inferiores)
    rows = [
        "..OOOOO..",
        ".O10124O.",
        "..O234O..",
        ".O10223O.",
        "O10g2g34O",
        "O10g2g34O",
        "O1021343O",
        "O1c012c4O",
        "O2c1c234O",
        "O2c3c2c4O",
        "O2c4c3c4O",
        ".O32234O.",
        "..OOOOO..",
    ]
    x0, y0 = 41, 25
    for dy, row in enumerate(rows):
        for dx, ch in enumerate(row):
            x, y = x0 + dx, y0 + dy
            if ch == ".":
                continue
            if ch == "O":
                put_px(img, x, y, OUTLINE)
            elif ch == "g":
                # Vidrio interior muy translucido para dejar ver la veta
                blend_px(img, x, y, (*GLASS[2][:3], 130))
            elif ch in "01234" and 6 <= dy <= 10 and 2 <= dx <= 6:
                # Monedas visibles dentro del frasco (con leve velo de vidrio)
                put_px(img, x, y, COINS[int(ch)])
            elif ch == "c":
                # Destello dorado de moneda
                put_px(img, x, y, COINS[1] if dx < 4 else COINS[2])
            elif ch in "01234":
                gi = int(ch)
                alpha = 235 if gi == 0 else (205 if dy <= 2 or dy >= 11 else 165)
                blend_px(img, x, y, (*GLASS[gi][:3], alpha))
    # Brillo vertical nitido en la panza del frasco
    put_px(img, x0 + 1, y0 + 4, (*GLASS[0][:3], 245))
    put_px(img, x0 + 1, y0 + 5, (*GLASS[0][:3], 235))
    put_px(img, x0 + 1, y0 + 7, (*GLASS[0][:3], 215))
    # Moneda asomando en la parte superior de la pila
    put_px(img, x0 + 3, y0 + 6, COINS[0])
    put_px(img, x0 + 4, y0 + 6, COINS[1])
    put_px(img, x0 + 5, y0 + 6, COINS[2])
    put_px(img, x0 + 4, y0 + 7, COINS[0])
    put_px(img, x0 + 5, y0 + 8, COINS[1])
    put_px(img, x0 + 2, y0 + 8, COINS[0])
    put_px(img, x0 + 3, y0 + 9, COINS[3])
    put_px(img, x0 + 4, y0 + 10, COINS[4])


def draw_flower_pot(img):
    """Capa 10: maceterito de greda con flor fucsia (x=51..60, y=16..36)."""
    # Mapa 10x21 (y=16..36): flor fucsia (a..e, p/q), follaje (v..z), greda (0..4)
    rows = [
        "...OO.OO..",  # y=16
        "..OabObaO.",  # y=17
        ".OabccbaO.",  # y=18
        ".ObcpqcbO.",  # y=19
        ".OabccbaO.",  # y=20
        "..OcddcaO.",  # y=21
        "..OeyvOabO",  # y=22 (tallo y boton lateral)
        ".OvvwxOccO",  # y=23
        "OvwxyyzOO.",  # y=24
        ".OwxyzzyO.",  # y=25
        "..OxyzzO..",  # y=26
        ".OzzzzzO..",  # y=27
        "O0112234O.",  # y=28 (labio superior maceta)
        "O1223344O.",  # y=29
        ".O01234O..",  # y=30 (sombra bajo labio)
        ".O12234O..",  # y=31
        ".O12334O..",  # y=32
        "..O234O...",  # y=33
        "..O234O...",  # y=34
        "..O344O...",  # y=35
        "...OOO....",  # y=36
    ]

    cmap = {
        ".": None,
        "O": OUTLINE,
        # Flor fucsia
        "a": FLOWER[0],
        "b": FLOWER[1],
        "c": FLOWER[2],
        "d": FLOWER[3],
        "e": FLOWER[4],
        "p": PISTIL_HI,
        "q": PISTIL_LO,
        # Follaje verde
        "v": FOLIAGE[0],
        "w": FOLIAGE[1],
        "x": FOLIAGE[2],
        "y": FOLIAGE[3],
        "z": FOLIAGE[4],
        # Greda / terracota
        "0": CLAY[0],
        "1": CLAY[1],
        "2": CLAY[2],
        "3": CLAY[3],
        "4": CLAY[4],
    }
    x0, y0 = 51, 16
    for dy, row in enumerate(rows):
        for dx, ch in enumerate(row):
            col = cmap.get(ch)
            if col is not None:
                put_px(img, x0 + dx, y0 + dy, col)


def build_counter_sprite():
    rng = random.Random(SEED)
    img = Image.new("RGBA", (CANVAS_W, CANVAS_H), (0, 0, 0, 0))
    draw_floor_shadow(img)
    draw_plinth(img, rng)
    draw_body_base(img, rng)
    draw_front_moldings_and_panels(img, rng)
    draw_pilaster_and_brackets(img, rng)
    draw_counter_front_edge(img, rng)
    draw_tabletop(img, rng)
    draw_counter_prop_shadows(img)
    draw_tip_jar(img)
    draw_flower_pot(img)
    return img


def build_wood_floor(w, h):
    """Genera fondo de madera calida similar al comedor_actual.png."""
    rng = random.Random(SEED + 99)
    floor = Image.new("RGBA", (w, h), (166, 108, 62, 255))
    plank_tones = [
        hex_rgba("#C28450"),
        hex_rgba("#B47644"),
        hex_rgba("#A26638"),
        hex_rgba("#8C542C"),
        hex_rgba("#6E3E22"),
    ]
    plank_h = 8
    plank_w = 24
    for y in range(h):
        band = y // plank_h
        offset = (band % 2) * (plank_w // 2)
        in_row = y % plank_h
        for x in range(w):
            in_col = (x + offset) % plank_w
            if in_row == plank_h - 1 or in_col == plank_w - 1:
                floor.putpixel((x, y), plank_tones[4])
                continue
            tone = 1 if (band + (x + offset) // plank_w) % 2 == 0 else 2
            if in_row == 0:
                tone = max(0, tone - 1)
            elif in_row == plank_h - 2:
                tone = min(3, tone + 1)
            if rng.random() < 0.14:
                tone = min(3, max(0, tone + (1 if rng.random() < 0.55 else -1)))
            floor.putpixel((x, y), plank_tones[tone])
    return floor


def build_qa_sheet(counter_img):
    """Vista x8 sobre madera: sola (izquierda) y con prop_caja_registradora.png (derecha)."""
    pad = 8
    gap = 12
    qa_w = pad + CANVAS_W + gap + CANVAS_W + pad
    qa_h = pad + CANVAS_H + pad
    qa = build_wood_floor(qa_w, qa_h)

    # Divisor central fino
    div_x = pad + CANVAS_W + gap // 2
    for y in range(pad // 2, qa_h - pad // 2):
        qa.putpixel((div_x, y), OUTLINE)

    # Panel izquierdo: meson solo
    qa.alpha_composite(counter_img, (pad, pad))

    # Panel derecho: meson + caja registradora existente apoyada en cubierta izquierda
    right_x = pad + CANVAS_W + gap
    qa.alpha_composite(counter_img, (right_x, pad))

    caja_candidates = [
        OUT_DIR.parents[2] / "Assets/_Projet/Art/Furniture/Decorations/prop_caja_registradora.png",
        Path("Assets/_Projet/Art/Furniture/Decorations/prop_caja_registradora.png"),
    ]
    caja_path = next((p for p in caja_candidates if p.is_file()), None)
    if caja_path is not None:
        caja = Image.open(caja_path).convert("RGBA")
        # Detectar fila inferior solida (alpha >= 128) para apoyar su base en y=37
        base_y = caja.height - 1
        for cy in range(caja.height - 1, -1, -1):
            if any(caja.getpixel((cx, cy))[3] >= 128 for cx in range(caja.width)):
                base_y = cy
                break
        caja_y = 37 - base_y
        qa.alpha_composite(caja, (right_x + 6, pad + caja_y))

    return qa.resize((qa_w * 8, qa_h * 8), NEAREST)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    counter = build_counter_sprite()
    cand_path = OUT_DIR / "cand_mesa_caja.png"
    counter.save(cand_path, "PNG")

    qa_img = build_qa_sheet(counter)
    qa_path = OUT_DIR / "qa_mesa_caja.png"
    qa_img.save(qa_path, "PNG")
    print(f"Generado: {cand_path} ({counter.size})")
    print(f"Generado: {qa_path} ({qa_img.size})")


if __name__ == "__main__":
    main()
