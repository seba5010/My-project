"""Generador de propuestas de logo v2 (pixel art puro) para Villa del Chef.

Reglas clave del brief:
- Lienzo pequeño en pixel art puro y escalado x4 con NEAREST (sin suavizar).
- Centro: gorro de chef grande SIN cara, con cuchara de palo y sartén cruzadas detrás.
- Contornos oscuros y sombreado de 4 a 6 tonos por material, luz desde arriba a la izquierda.
- Comida real del juego (solo lectura) y villa con casitas de tejas y faroles reales.
- Variantes A1/A2 (sellos redondos 512x512 con borde dorado/madera y cinta) y
  B1/B2 (portadas 1024x512 sin círculo, texto VILLA DEL CHEF grande con relieve).
- Íconos 48x48 legibles (icono_*.png) y hoja comparativa hoja_v2.png.
"""

from pathlib import Path
import math
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent

FOOD_PATHS = {
    "completo": ROOT / "Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_completo_italiano.png",
    "empanada": ROOT / "Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_empanada_pino.png",
    "pastel": ROOT / "Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_pastel_choclo.png",
    "cazuela": ROOT / "Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_cazuela.png",
}
LAMP_PATH = ROOT / "Assets/_Projet/Art/Environment/Decorations/street_lamp_vicuna_lit.png"

INK = (36, 20, 40, 255)  # Contorno oscuro cálido (#241428)


def hex_rgba(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def load_sprite(path: Path, max_dim: int) -> Image.Image:
    """Carga un sprite del juego en modo solo lectura, recorta su bbox y escala con NEAREST."""
    im = Image.open(path).convert("RGBA")
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    w, h = im.size
    scale = max_dim / max(w, h)
    target_w = max(1, round(w * scale))
    target_h = max(1, round(h * scale))
    return im.resize((target_w, target_h), Image.Resampling.NEAREST)


def add_pixel_outline(sprite: Image.Image, outline_color=INK) -> Image.Image:
    """Agrega un contorno pixel-art de 1px alrededor de píxeles opacos (sin modificar el original)."""
    w, h = sprite.size
    res = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
    src = sprite.load()
    dst = res.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] > 128:
                for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1)]:
                    nx, ny = x + 1 + dx, y + 1 + dy
                    if dst[nx, ny][3] == 0:
                        dst[nx, ny] = outline_color
    res.alpha_composite(sprite, (1, 1))
    return res


def px(img: Image.Image, x: int, y: int, col: tuple[int, int, int, int]) -> None:
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), col)


def fill_ellipse_px(
    img: Image.Image, cx: float, cy: float, rx: float, ry: float, col: tuple[int, int, int, int]
) -> None:
    x0, x1 = int(math.floor(cx - rx)), int(math.ceil(cx + rx))
    y0, y1 = int(math.floor(cy - ry)), int(math.ceil(cy + ry))
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            dx = (x + 0.5 - cx) / rx
            dy = (y + 0.5 - cy) / ry
            if dx * dx + dy * dy <= 1.0:
                px(img, x, y, col)


def draw_line_px(
    img: Image.Image, x0: int, y0: int, x1: int, y1: int, thickness: int, col: tuple[int, int, int, int]
) -> None:
    steps = max(abs(x1 - x0), abs(y1 - y0), 1) * 2
    r = thickness / 2.0
    for i in range(steps + 1):
        t = i / steps
        cx = x0 + (x1 - x0) * t
        cy = y0 + (y1 - y0) * t
        fill_ellipse_px(img, cx, cy, r, r, col)


# --- Fuente pixel art manual (sin anti-aliasing) ---
FONT_5X7 = {
    "V": ["X...X", "X...X", "X...X", "X...X", "X...X", ".X.X.", "..X.."],
    "I": ["XXXXX", "..X..", "..X..", "..X..", "..X..", "..X..", "XXXXX"],
    "L": ["X....", "X....", "X....", "X....", "X....", "X....", "XXXXX"],
    "A": [".XXX.", "X...X", "X...X", "XXXXX", "X...X", "X...X", "X...X"],
    "D": ["XXXX.", "X...X", "X...X", "X...X", "X...X", "X...X", "XXXX."],
    "E": ["XXXXX", "X....", "X....", "XXXX.", "X....", "X....", "XXXXX"],
    "C": [".XXXX", "X....", "X....", "X....", "X....", "X....", ".XXXX"],
    "H": ["X...X", "X...X", "X...X", "XXXXX", "X...X", "X...X", "X...X"],
    "F": ["XXXXX", "X....", "X....", "XXXX.", "X....", "X....", "X...."],
    " ": ["...", "...", "...", "...", "...", "...", "..."],
}

FONT_7X9 = {
    "V": [
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        ".XX.XX.",
        ".XX.XX.",
        "..XXX..",
        "...X...",
    ],
    "I": [
        "XXXXXX",
        "..XX..",
        "..XX..",
        "..XX..",
        "..XX..",
        "..XX..",
        "..XX..",
        "..XX..",
        "XXXXXX",
    ],
    "L": [
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XXXXXX",
    ],
    "A": [
        "..XXX..",
        ".XX.XX.",
        "XX...XX",
        "XX...XX",
        "XXXXXXX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
    ],
    "D": [
        "XXXXX..",
        "XX..XX.",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX..XX.",
        "XXXXX..",
    ],
    "E": [
        "XXXXXX",
        "XX....",
        "XX....",
        "XXXXX.",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XXXXXX",
    ],
    "C": [
        ".XXXXX",
        "XX...X",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX...X",
        ".XXXXX",
    ],
    "H": [
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XXXXXXX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
        "XX...XX",
    ],
    "F": [
        "XXXXXX",
        "XX....",
        "XX....",
        "XXXXX.",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
        "XX....",
    ],
    " ": ["...", "...", "...", "...", "...", "...", "...", "...", "..."],
}


def draw_pixel_text_title(
    img: Image.Image,
    text: str,
    cx: int,
    top_y: int,
    scale: int,
    top_col,
    mid_col,
    bot_col,
    relief_col,
    outline_col=INK,
) -> None:
    """Dibuja texto pixel art grande con degradado vertical de 3 tonos, relieve 3D y borde oscuro."""
    glyphs = [FONT_7X9[ch] for ch in text]
    spacing = 1 * scale
    total_w = sum(len(g[0]) * scale for g in glyphs) + spacing * (len(glyphs) - 1)
    start_x = cx - total_w // 2

    # Construir máscara binaria de píxeles del texto en resolución final del lienzo
    mask = Image.new("L", img.size, 0)
    cur_x = start_x
    for g in glyphs:
        gw = len(g[0])
        for row_idx, row in enumerate(g):
            for col_idx, ch in enumerate(row):
                if ch == "X":
                    for sy in range(scale):
                        for sx in range(scale):
                            mx = cur_x + col_idx * scale + sx
                            my = top_y + row_idx * scale + sy
                            if 0 <= mx < img.width and 0 <= my < img.height:
                                mask.putpixel((mx, my), 255)
        cur_x += gw * scale + spacing

    m = mask.load()
    w, h = img.size

    # 1) Borde oscuro alrededor del texto y su extrusión inferior (2px de relieve)
    relief_depth = max(2, scale)
    for y in range(h):
        for x in range(w):
            if m[x, y] > 0:
                # Contorno alrededor del cuerpo principal y del relieve
                for dy_rel in range(0, relief_depth + 1):
                    for ox in (-1, 0, 1):
                        for oy in (-1, 0, 1):
                            nx, ny = x + ox, y + dy_rel + oy
                            if 0 <= nx < w and 0 <= ny < h:
                                px(img, nx, ny, outline_col)

    # 2) Relieve 3D inferior
    for y in range(h):
        for x in range(w):
            if m[x, y] > 0:
                for d in range(1, relief_depth + 1):
                    if y + d < h:
                        px(img, x, y + d, relief_col)

    # 3) Cara frontal con 3 tonos (luz arriba-izquierda, medio, sombra abajo)
    h_text = 9 * scale
    for y in range(h):
        for x in range(w):
            if m[x, y] > 0:
                rel_y = (y - top_y) / max(1, h_text - 1)
                if rel_y < 0.30:
                    c = top_col
                elif rel_y < 0.72:
                    c = mid_col
                else:
                    c = bot_col
                px(img, x, y, c)


def draw_curved_ribbon_text(
    img: Image.Image,
    text: str,
    cx: int,
    base_y: int,
    curve_amp: float,
    half_span: float,
    fg_col,
    shadow_col=INK,
) -> None:
    """Dibuja texto pixel 5x7 siguiendo una curva suave sobre la cinta."""
    glyphs = [FONT_5X7[ch] for ch in text]
    widths = [len(g[0]) for g in glyphs]
    total_w = sum(widths) + (len(glyphs) - 1)
    cur_x = cx - total_w // 2

    for g, gw in zip(glyphs, widths):
        char_cx = cur_x + gw / 2.0
        u = (char_cx - cx) / max(1.0, half_span)
        dy_curve = round(curve_amp * (u * u))
        for ry, row in enumerate(g):
            for rx, ch in enumerate(row):
                if ch == "X":
                    px(img, cur_x + rx, base_y + ry + dy_curve + 1, shadow_col)
        for ry, row in enumerate(g):
            for rx, ch in enumerate(row):
                if ch == "X":
                    px(img, cur_x + rx, base_y + ry + dy_curve, fg_col)
        cur_x += gw + 1


# --- Dibujo del centro: Gorro de Chef SIN cara + cuchara de palo + sartén ---
def draw_chef_emblem(img: Image.Image, cx: int, cy: int, scale: float = 1.0) -> None:
    """Dibuja el emblema central en pixel art: cuchara de palo y sartén cruzadas detrás de un gorro grande sin cara.

    Paleta de 5 tonos por material con luz desde arriba a la izquierda y contorno oscuro INK.
    """
    # Tonos madera (cuchara de palo, 5 tonos)
    wood_hi = hex_rgba("#f0bd74")
    wood_mid = hex_rgba("#cc8a44")
    wood_sh = hex_rgba("#9c5d27")
    wood_dk = hex_rgba("#6b3a17")

    # Tonos hierro/acero (sartén, 5 tonos)
    pan_hi = hex_rgba("#8e9bb2")
    pan_mid = hex_rgba("#5b657a")
    pan_in = hex_rgba("#3b4252")
    pan_dk = hex_rgba("#242836")

    # Tonos gorro (blanco/crema cálido, 5 tonos)
    hat_hi = hex_rgba("#ffffff")
    hat_cr = hex_rgba("#f6ecd4")
    hat_mid = hex_rgba("#dfd0ad")
    hat_sh = hex_rgba("#b7a480")
    hat_dk = hex_rgba("#8f7c5a")

    def S(v: float) -> int:
        return round(v * scale)

    # 1) Cuchara de palo (diagonal: cabeza arriba-izquierda -> mango abajo-derecha)
    sp_x0, sp_y0 = cx - S(20), cy - S(16)
    sp_x1, sp_y1 = cx + S(16), cy + S(11)
    # Contorno mango
    draw_line_px(img, sp_x0, sp_y0, sp_x1, sp_y1, max(3, S(4.0)), INK)
    # Contorno cabeza ovalada de cuchara
    fill_ellipse_px(img, sp_x0, sp_y0, S(6.5), S(8.0), INK)
    # Relleno mango con sombra inferior y luz superior
    draw_line_px(img, sp_x0, sp_y0, sp_x1, sp_y1, max(2, S(2.3)), wood_sh)
    draw_line_px(img, sp_x0, sp_y0 - 1, sp_x1, sp_y1 - 1, max(1, S(1.3)), wood_mid)
    px(img, sp_x1 - 1, sp_y1 - 1, wood_hi)
    # Relleno cabeza de cuchara (concavidad + brillo)
    fill_ellipse_px(img, sp_x0, sp_y0, S(5.2), S(6.6), wood_mid)
    fill_ellipse_px(img, sp_x0 + S(0.6), sp_y0 + S(0.6), S(3.5), S(4.4), wood_dk)
    fill_ellipse_px(img, sp_x0 - S(1.5), sp_y0 - S(2.0), S(2.0), S(2.5), wood_hi)

    # 2) Sartén (diagonal opuesta: cabeza arriba-derecha -> mango abajo-izquierda)
    pan_cx, pan_cy = cx + S(17), cy - S(13)
    h_x1, h_y1 = cx - S(16), cy + S(11)
    # Contorno mango sartén
    draw_line_px(img, pan_cx - S(6), pan_cy + S(5), h_x1, h_y1, max(3, S(4.4)), INK)
    # Contorno cuerpo sartén
    fill_ellipse_px(img, pan_cx, pan_cy, S(11.5), S(10.5), INK)
    # Mango con empuñadura de madera
    draw_line_px(img, pan_cx - S(6), pan_cy + S(5), h_x1, h_y1, max(2, S(2.6)), pan_mid)
    draw_line_px(img, pan_cx - S(6), pan_cy + S(4), h_x1, h_y1 - 1, max(1, S(1.3)), pan_hi)
    # Empuñadura de madera en la punta del mango
    mx = round(pan_cx - S(6) + (h_x1 - (pan_cx - S(6))) * 0.55)
    my = round(pan_cy + S(5) + (h_y1 - (pan_cy + S(5))) * 0.55)
    draw_line_px(img, mx, my, h_x1, h_y1, max(2, S(2.8)), wood_mid)
    draw_line_px(img, mx, my - 1, h_x1, h_y1 - 1, max(1, S(1.2)), wood_hi)
    # Cuerpo sartén: borde metálico, interior cóncavo y brillo especular
    fill_ellipse_px(img, pan_cx, pan_cy, S(10.0), S(9.0), pan_mid)
    fill_ellipse_px(img, pan_cx - S(1.0), pan_cy - S(1.0), S(8.5), S(7.5), pan_hi)
    fill_ellipse_px(img, pan_cx + S(0.5), pan_cy + S(0.6), S(7.5), S(6.5), pan_in)
    fill_ellipse_px(img, pan_cx + S(1.2), pan_cy + S(1.2), S(5.2), S(4.4), pan_dk)
    # Reflejo especular arriba-izquierda en el borde de la sartén
    for ox, oy in [(-7, -4), (-6, -5), (-5, -6)]:
        px(img, pan_cx + S(ox), pan_cy + S(oy), hat_hi)

    # 3) Gorro de Chef grande SIN cara al frente
    # Copa abombada (3 lóbulos: izq, centro-alto, der)
    lobes = [
        (cx - S(9.5), cy - S(7.5), S(8.5), S(8.0)),
        (cx + S(9.5), cy - S(7.5), S(8.5), S(8.0)),
        (cx, cy - S(11.5), S(11.5), S(9.5)),
    ]
    # Base del gorro (banda)
    band_top = cy - S(1.0)
    band_bot = cy + S(10.5)
    band_hw = S(12.5)

    # Contorno oscuro exterior completo del gorro
    for lx, ly, rx, ry in lobes:
        fill_ellipse_px(img, lx, ly, rx + 1.3, ry + 1.3, INK)
    for y in range(band_top - 1, band_bot + 2):
        for x in range(cx - band_hw - 1, cx + band_hw + 2):
            px(img, x, y, INK)

    # Relleno sombra base de los lóbulos
    for lx, ly, rx, ry in lobes:
        fill_ellipse_px(img, lx, ly, rx, ry, hat_sh)
    # Relleno medio y luz arriba-izquierda
    fill_ellipse_px(img, cx + S(8.5), cy - S(8.2), S(7.0), S(6.6), hat_mid)
    fill_ellipse_px(img, cx, cy - S(12.0), S(10.2), S(8.4), hat_cr)
    fill_ellipse_px(img, cx - S(9.0), cy - S(8.5), S(7.2), S(6.8), hat_cr)
    # Brillos superiores izquierda
    fill_ellipse_px(img, cx - S(2.5), cy - S(14.5), S(6.5), S(4.6), hat_hi)
    fill_ellipse_px(img, cx - S(10.8), cy - S(10.0), S(4.2), S(3.5), hat_hi)

    # Pliegues verticales suaves en la copa (sin cara!)
    for fold_x in [cx - S(5), cx, cx + S(5)]:
        for fy in range(cy - S(6), band_top):
            px(img, fold_x, fy, hat_sh)
            px(img, fold_x - 1, fy, hat_mid)

    # Banda inferior estructurada del gorro (5 tonos)
    for y in range(band_top, band_bot + 1):
        for x in range(cx - band_hw, cx + band_hw + 1):
            rel_x = (x - (cx - band_hw)) / max(1, 2 * band_hw)
            rel_y = (y - band_top) / max(1, band_bot - band_top)
            if y == band_top:
                c = hat_dk
            elif rel_y > 0.82 or rel_x > 0.82:
                c = hat_sh
            elif rel_x < 0.35 and rel_y < 0.5:
                c = hat_hi
            elif rel_x < 0.65:
                c = hat_cr
            else:
                c = hat_mid
            px(img, x, y, c)
    # Costura sutil en la banda
    for x in range(cx - band_hw + 2, cx + band_hw - 1, 2):
        px(img, x, band_top + S(2.2), hat_sh)
        px(img, x, band_bot - S(2.0), hat_dk)


# --- Villa con casitas de tejas (pixel art puro) ---
def draw_pixel_house(
    img: Image.Image,
    x: int,
    y_base: int,
    w: int,
    h_wall: int,
    h_roof: int,
    wall_pal: tuple,
    roof_pal: tuple,
    lit_windows: bool = True,
) -> None:
    """Dibuja una casita colonial de tejas con 4-5 tonos y contorno oscuro."""
    w_hi, w_mid, w_sh, w_dk = wall_pal
    r_hi, r_mid, r_sh, r_dk = roof_pal

    # Pared con contorno
    y_top = y_base - h_wall
    for py_i in range(y_top - 1, y_base + 1):
        for px_i in range(x - 1, x + w + 1):
            if py_i == y_top - 1 or py_i == y_base or px_i == x - 1 or px_i == x + w:
                px(img, px_i, py_i, INK)
            else:
                # Sombra bajo alero y lado derecho
                if py_i < y_top + 2:
                    c = w_dk
                elif px_i >= x + w - 3:
                    c = w_sh
                elif px_i <= x + 3:
                    c = w_hi
                else:
                    c = w_mid
                px(img, px_i, py_i, c)

    # Zócalo inferior
    for px_i in range(x, x + w):
        px(img, px_i, y_base - 1, r_dk)
        px(img, px_i, y_base - 2, r_sh)

    # Puerta central y ventanas
    door_w = max(4, w // 5)
    door_h = max(6, h_wall // 2)
    dx0 = x + w // 2 - door_w // 2
    for py_i in range(y_base - door_h, y_base):
        for px_i in range(dx0, dx0 + door_w):
            if py_i == y_base - door_h or px_i == dx0 or px_i == dx0 + door_w - 1:
                px(img, px_i, py_i, INK)
            else:
                px(img, px_i, py_i, hex_rgba("#8a4b2b") if px_i < dx0 + door_w // 2 else hex_rgba("#5e2e1c"))

    win_col_a = hex_rgba("#fff6a8") if lit_windows else hex_rgba("#6d9bb8")
    win_col_b = hex_rgba("#ffae34") if lit_windows else hex_rgba("#466985")
    for wx in [x + 3, x + w - 6]:
        if abs(wx - dx0) < 3:
            continue
        wy = y_top + 4
        for py_i in range(wy, wy + 4):
            for px_i in range(wx, wx + 3):
                if py_i == wy or py_i == wy + 3 or px_i == wx or px_i == wx + 2:
                    px(img, px_i, py_i, INK)
                else:
                    px(img, px_i, py_i, win_col_a if py_i == wy + 1 else win_col_b)

    # Techo de tejas inclinado (trapezoide con textura de tejas)
    for row in range(h_roof + 2):
        py_i = y_top - h_roof + row
        inset = max(0, (h_roof - row) // 2)
        rx0 = x - 2 + inset
        rx1 = x + w + 1 - inset
        for px_i in range(rx0, rx1 + 1):
            if row == 0 or row == h_roof + 1 or px_i == rx0 or px_i == rx1:
                px(img, px_i, py_i, INK)
            else:
                # Ondas de tejas
                is_ridge = (px_i + (row // 2)) % 3 == 0
                if row < 2:
                    c = r_hi
                elif px_i > x + w * 0.65:
                    c = r_dk if is_ridge else r_sh
                elif is_ridge:
                    c = r_sh
                else:
                    c = r_hi if row < h_roof // 2 else r_mid
                px(img, px_i, py_i, c)


def draw_bush_px(img: Image.Image, cx: int, cy: int, r: int, pal: tuple) -> None:
    g_hi, g_mid, g_sh, g_dk = pal
    fill_ellipse_px(img, cx, cy, r + 1, r * 0.8 + 1, INK)
    fill_ellipse_px(img, cx, cy, r, r * 0.8, g_dk)
    fill_ellipse_px(img, cx - 1, cy - 1, r * 0.85, r * 0.68, g_sh)
    fill_ellipse_px(img, cx - r * 0.2, cy - r * 0.25, r * 0.65, r * 0.5, g_mid)
    fill_ellipse_px(img, cx - r * 0.35, cy - r * 0.35, r * 0.35, r * 0.28, g_hi)


def draw_sky_and_hills(img: Image.Image, palette: dict, horizon_y: int) -> None:
    w, h = img.size
    sky_top = palette["sky_top"]
    sky_bot = palette["sky_bot"]
    for y in range(horizon_y + 1):
        t = y / max(1, horizon_y)
        # Bandas pixel-art limpias (4 tonos de cielo)
        band = int(t * 4) / 3.0
        col = tuple(round(sky_top[i] + (sky_bot[i] - sky_top[i]) * min(1.0, band)) for i in range(4))
        for x in range(w):
            px(img, x, y, col)

    # Estrellas si es nocturno
    if palette.get("stars"):
        for sx, sy in palette["stars"]:
            if sx < w and sy < horizon_y - 10:
                px(img, sx, sy, hex_rgba("#fff6c4"))

    # Cerros lejanos (2 planos)
    far_c = palette["hill_far"]
    near_c = palette["hill_near"]
    for x in range(w):
        fy = horizon_y - round(12 + 7 * math.sin(x * 0.055) + 4 * math.cos(x * 0.11))
        for y in range(fy, horizon_y + 1):
            px(img, x, y, far_c)
        ny = horizon_y - round(7 + 5 * math.cos(x * 0.07 + 1.0))
        for y in range(ny, horizon_y + 1):
            px(img, x, y, near_c)

    # Suelo / prado
    g_hi, g_mid, g_sh, _ = palette["grass"]
    for y in range(horizon_y + 1, h):
        t = (y - horizon_y) / max(1, h - horizon_y)
        c = g_hi if t < 0.25 else (g_mid if t < 0.65 else g_sh)
        for x in range(w):
            px(img, x, y, c)


def draw_gold_wood_ring(img: Image.Image, wood_pal: tuple, gold_pal: tuple) -> None:
    """Dibuja el anillo redondo de madera y oro de 128x128 y aplica máscara circular."""
    cx, cy = 63.5, 63.5
    w_hi, w_mid, w_sh, w_dk = wood_pal
    g_hi, g_mid, g_sh, g_dk = gold_pal

    mask = Image.new("L", img.size, 0)
    for y in range(128):
        for x in range(128):
            dx, dy = x - cx, y - cy
            r = math.hypot(dx, dy)
            if r <= 63.2:
                mask.putpixel((x, y), 255)
            # Iluminación direccional desde arriba-izquierda
            light = (-dx - dy) / 90.0  # positivo arriba-izq, negativo abajo-der
            if 61.5 <= r <= 63.2:
                px(img, x, y, INK)
            elif 59.5 <= r < 61.5:
                px(img, x, y, g_hi if light > 0.2 else (g_mid if light > -0.3 else g_sh))
            elif 58.3 <= r < 59.5:
                px(img, x, y, INK)
            elif 54.0 <= r < 58.3:
                # Anillo de madera con vetas sutiles
                grain = ((x + y * 2) % 7 == 0)
                if light > 0.25:
                    px(img, x, y, w_mid if grain else w_hi)
                elif light > -0.25:
                    px(img, x, y, w_sh if grain else w_mid)
                else:
                    px(img, x, y, w_dk if grain else w_sh)
            elif 52.8 <= r < 54.0:
                px(img, x, y, INK)
            elif 50.6 <= r < 52.8:
                px(img, x, y, g_hi if light > 0.15 else (g_mid if light > -0.35 else g_dk))
            elif 49.4 <= r < 50.6:
                px(img, x, y, INK)

    # Remaches dorados alrededor del anillo de madera
    for i in range(12):
        ang = i * math.pi / 6.0
        rx = round(cx + 56.2 * math.cos(ang))
        ry = round(cy + 56.2 * math.sin(ang))
        px(img, rx, ry, g_hi)
        px(img, rx + 1, ry + 1, g_dk)

    img.putalpha(mask)


def draw_curved_ribbon(img: Image.Image, band_pal: tuple, gold_pal: tuple, text_col) -> None:
    """Dibuja la cinta inferior curva con bordes dorados y el texto VILLA DEL CHEF."""
    b_hi, b_mid, b_sh, b_dk = band_pal
    g_hi, g_mid, g_sh, _ = gold_pal
    cx = 64

    # Colas laterales de la cinta
    for sign in (-1, 1):
        for dy in range(12):
            y = 92 + dy
            x_in = cx + sign * 42
            x_out = cx + sign * (55 - (4 if 4 <= dy <= 7 else 0))
            x0, x1 = min(x_in, x_out), max(x_in, x_out)
            for x in range(x0, x1 + 1):
                if dy in (0, 11) or x in (x0, x1):
                    px(img, x, y, INK)
                else:
                    px(img, x, y, b_dk if dy > 7 else b_sh)

    # Cuerpo curvo frontal de la cinta
    half_w = 47
    for dx in range(-half_w, half_w + 1):
        x = cx + dx
        u = dx / half_w
        y_off = round(4.0 * u * u)
        for row in range(16):
            y = 87 + row + y_off
            if row in (0, 15) or abs(dx) == half_w:
                c = INK
            elif row in (1, 14):
                c = g_hi if row == 1 else g_sh
            elif row in (2, 13):
                c = g_mid
            elif row < 6:
                c = b_hi
            elif row < 11:
                c = b_mid
            else:
                c = b_sh
            px(img, x, y, c)

    draw_curved_ribbon_text(img, "VILLA DEL CHEF", cx, 91, 4.0, half_w, text_col, INK)


def build_seal(variant: str) -> Image.Image:
    """Construye Sello A1 o A2 en 128x128 y escala x4 con NEAREST a 512x512."""
    palettes = {
        "A1": {
            "sky_top": hex_rgba("#2f9be0"),
            "sky_bot": hex_rgba("#ffefb3"),
            "hill_far": hex_rgba("#7f89b8"),
            "hill_near": hex_rgba("#467d6e"),
            "grass": (hex_rgba("#7eb83a"), hex_rgba("#5b942b"), hex_rgba("#3e6b21"), hex_rgba("#2b4d18")),
            "wall": (hex_rgba("#fff0ca"), hex_rgba("#f0d39a"), hex_rgba("#c9a56b"), hex_rgba("#9c7847")),
            "roof": (hex_rgba("#ef6b3b"), hex_rgba("#cc4827"), hex_rgba("#9e2f1d"), hex_rgba("#6e1e19")),
            "wood": (hex_rgba("#bd7a40"), hex_rgba("#965928"), hex_rgba("#6e3b17"), hex_rgba("#4a240e")),
            "gold": (hex_rgba("#fff19c"), hex_rgba("#f7c143"), hex_rgba("#c98924"), hex_rgba("#8a5414")),
            "band": (hex_rgba("#cc3b31"), hex_rgba("#a32422"), hex_rgba("#78161a"), hex_rgba("#520d14")),
            "text": hex_rgba("#fff5c7"),
            "lit": False,
        },
        "A2": {
            "sky_top": hex_rgba("#1e1a4a"),
            "sky_bot": hex_rgba("#c4687a"),
            "hill_far": hex_rgba("#483769"),
            "hill_near": hex_rgba("#2a345c"),
            "grass": (hex_rgba("#3b7556"), hex_rgba("#295742"), hex_rgba("#1c3d32"), hex_rgba("#132924")),
            "wall": (hex_rgba("#edd2ad"), hex_rgba("#cfa780"), hex_rgba("#a67b5b"), hex_rgba("#7a5540")),
            "roof": (hex_rgba("#c44d45"), hex_rgba("#993134"), hex_rgba("#6e1f28"), hex_rgba("#4a131c")),
            "wood": (hex_rgba("#9c6236"), hex_rgba("#784522"), hex_rgba("#542d14"), hex_rgba("#381b0c")),
            "gold": (hex_rgba("#ffe787"), hex_rgba("#e8ab38"), hex_rgba("#b5761e"), hex_rgba("#784810")),
            "band": (hex_rgba("#256b5b"), hex_rgba("#184f45"), hex_rgba("#103834"), hex_rgba("#092424")),
            "text": hex_rgba("#ffefb5"),
            "lit": True,
            "stars": [(30, 20), (42, 16), (86, 18), (98, 26), (25, 34), (103, 36)],
        },
    }
    p = palettes[variant]
    canvas = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    draw_sky_and_hills(canvas, p, horizon_y=64)

    # Casitas de la villa alrededor (izq y der, dejando el cielo despejado detrás del gorro)
    draw_pixel_house(canvas, 14, 67, 25, 14, 8, p["wall"], p["roof"], p["lit"])
    draw_pixel_house(canvas, 89, 67, 25, 14, 8, p["wall"], p["roof"], p["lit"])

    # Arbustos de fondo
    for bx, by, br in [(14, 70, 5), (37, 69, 5), (91, 69, 5), (114, 70, 5)]:
        draw_bush_px(canvas, bx, by, br, p["grass"])

    # Faroles reales del juego a izquierda y derecha
    lamp = load_sprite(LAMP_PATH, 24)
    canvas.alpha_composite(lamp, (31, 50))
    canvas.alpha_composite(lamp, (88, 50))

    # Emblema central: Gorro de chef grande sin cara + cuchara + sartén
    draw_chef_emblem(canvas, 64, 44, scale=1.08)

    # 4 platos reales del juego debajo del gorro / sobre la pradera (escalados proporcionalmente)
    foods = [
        (FOOD_PATHS["completo"], 16, 68, 26),
        (FOOD_PATHS["empanada"], 43, 68, 21),
        (FOOD_PATHS["pastel"], 67, 68, 20),
        (FOOD_PATHS["cazuela"], 89, 66, 22),
    ]
    for fpath, fx, fy, fdim in foods:
        sp = add_pixel_outline(load_sprite(fpath, fdim))
        canvas.alpha_composite(sp, (fx, fy))

    # Anillo redondo madera + oro y cinta inferior con "VILLA DEL CHEF"
    draw_gold_wood_ring(canvas, p["wood"], p["gold"])
    draw_curved_ribbon(canvas, p["band"], p["gold"], p["text"])

    return canvas.resize((512, 512), Image.Resampling.NEAREST)


def build_cover(variant: str) -> Image.Image:
    """Construye Portada B1 o B2 sin círculo en 256x128 y escala x4 con NEAREST a 1024x512."""
    palettes = {
        "B1": {
            "sky_top": hex_rgba("#2794db"),
            "sky_bot": hex_rgba("#fff0ba"),
            "hill_far": hex_rgba("#7d8bb8"),
            "hill_near": hex_rgba("#467d6e"),
            "grass": (hex_rgba("#7eb83a"), hex_rgba("#5b942b"), hex_rgba("#3e6b21"), hex_rgba("#2b4d18")),
            "wall": (hex_rgba("#fff0ca"), hex_rgba("#f0d39a"), hex_rgba("#c9a56b"), hex_rgba("#9c7847")),
            "roof": (hex_rgba("#ef6b3b"), hex_rgba("#cc4827"), hex_rgba("#9e2f1d"), hex_rgba("#6e1e19")),
            "title_top": hex_rgba("#fffbe0"),
            "title_mid": hex_rgba("#ffd05b"),
            "title_bot": hex_rgba("#eb8e24"),
            "title_rel": hex_rgba("#8a3519"),
            "lit": False,
        },
        "B2": {
            "sky_top": hex_rgba("#181642"),
            "sky_bot": hex_rgba("#b85d72"),
            "hill_far": hex_rgba("#453466"),
            "hill_near": hex_rgba("#273057"),
            "grass": (hex_rgba("#386e52"), hex_rgba("#254f3d"), hex_rgba("#19382e"), hex_rgba("#102420")),
            "wall": (hex_rgba("#edd2ad"), hex_rgba("#cfa780"), hex_rgba("#a67b5b"), hex_rgba("#7a5540")),
            "roof": (hex_rgba("#c44d45"), hex_rgba("#993134"), hex_rgba("#6e1f28"), hex_rgba("#4a131c")),
            "title_top": hex_rgba("#fff8cc"),
            "title_mid": hex_rgba("#ffba42"),
            "title_bot": hex_rgba("#d96528"),
            "title_rel": hex_rgba("#591727"),
            "lit": True,
            "stars": [(18, 12), (38, 22), (72, 9), (195, 11), (225, 20), (242, 10), (14, 38), (240, 36)],
        },
    }
    p = palettes[variant]
    canvas = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    draw_sky_and_hills(canvas, p, horizon_y=84)

    # Villa de casitas a ambos lados del centro
    draw_pixel_house(canvas, 10, 86, 30, 17, 9, p["wall"], p["roof"], p["lit"])
    draw_pixel_house(canvas, 44, 84, 34, 21, 10, p["wall"], p["roof"], p["lit"])
    draw_pixel_house(canvas, 178, 84, 34, 21, 10, p["wall"], p["roof"], p["lit"])
    draw_pixel_house(canvas, 216, 86, 30, 17, 9, p["wall"], p["roof"], p["lit"])

    # Arbustos de la villa
    for bx, by, br in [(6, 89, 6), (41, 88, 6), (82, 88, 6), (174, 88, 6), (214, 88, 6), (250, 89, 6)]:
        draw_bush_px(canvas, bx, by, br, p["grass"])

    # Faroles reales del juego flanqueando la plaza
    lamp = load_sprite(LAMP_PATH, 30)
    canvas.alpha_composite(lamp, (34, 64))
    canvas.alpha_composite(lamp, (78, 64))
    canvas.alpha_composite(lamp, (166, 64))
    canvas.alpha_composite(lamp, (210, 64))

    # Título grande arriba: VILLA DEL CHEF en letras pixel con relieve y borde (scale=2 para caber completo con margen)
    draw_pixel_text_title(
        canvas,
        "VILLA DEL CHEF",
        cx=128,
        top_y=9,
        scale=2,
        top_col=p["title_top"],
        mid_col=p["title_mid"],
        bot_col=p["title_bot"],
        relief_col=p["title_rel"],
        outline_col=INK,
    )

    # Centro debajo del título: gorro de chef grande sin cara + cuchara + sartén
    draw_chef_emblem(canvas, 128, 64, scale=1.22)

    # Los 4 platos reales del juego en primer plano debajo y a los lados
    foods = [
        (FOOD_PATHS["completo"], 24, 88, 36),
        (FOOD_PATHS["empanada"], 74, 92, 30),
        (FOOD_PATHS["pastel"], 150, 90, 28),
        (FOOD_PATHS["cazuela"], 190, 88, 32),
    ]
    for fpath, fx, fy, fdim in foods:
        sp = add_pixel_outline(load_sprite(fpath, fdim))
        canvas.alpha_composite(sp, (fx, fy))

    # Marco sutil inferior/exterior opcional? No: el brief pide "sin círculo" para portada.
    return canvas.resize((1024, 512), Image.Resampling.NEAREST)


def build_icon_48(kind: str, variant: str) -> Image.Image:
    """Genera un ícono 48x48 optimizado para lectura inmediata (pixel art puro sin suavizar)."""
    canvas = Image.new("RGBA", (48, 48), (0, 0, 0, 0))
    is_dark = variant.endswith("2")
    sky_top = hex_rgba("#1e1a4a") if is_dark else hex_rgba("#2f9be0")
    sky_bot = hex_rgba("#c4687a") if is_dark else hex_rgba("#ffefb3")
    roof_c = hex_rgba("#993134") if is_dark else hex_rgba("#cc4827")
    grass_c = hex_rgba("#295742") if is_dark else hex_rgba("#5b942b")
    gold_hi = hex_rgba("#fff19c")
    gold_mid = hex_rgba("#e8ab38")
    gold_dk = hex_rgba("#8a5414")
    wood_mid = hex_rgba("#784522") if is_dark else hex_rgba("#965928")

    # Fondo simple de cielo + techo/prado para lectura instantánea a 48px
    for y in range(48):
        for x in range(48):
            if y < 28:
                c = sky_top if y < 14 else sky_bot
            elif y < 35:
                c = roof_c
            else:
                c = grass_c
            px(canvas, x, y, c)

    # Emblema grande centrado (escala 0.85 en 48x48)
    draw_chef_emblem(canvas, 24, 24, scale=0.82)

    if kind == "sello":
        # Recortar a círculo con borde madera/oro para que coincida con A1/A2
        mask = Image.new("L", (48, 48), 0)
        cx, cy = 23.5, 23.5
        for y in range(48):
            for x in range(48):
                r = math.hypot(x - cx, y - cy)
                if r <= 23.4:
                    mask.putpixel((x, y), 255)
                if 22.0 <= r <= 23.4:
                    px(canvas, x, y, INK)
                elif 20.6 <= r < 22.0:
                    px(canvas, x, y, gold_hi if (x + y) < 46 else gold_mid)
                elif 18.8 <= r < 20.6:
                    px(canvas, x, y, wood_mid)
                elif 17.8 <= r < 18.8:
                    px(canvas, x, y, gold_dk if (x + y) > 48 else INK)
        canvas.putalpha(mask)
    else:
        # Ícono cuadrado con esquinas redondeadas de 2px y borde oscuro/dorado
        for y in range(48):
            for x in range(48):
                if (x in (0, 47) and y in (0, 47)) or (x in (0, 47) and y in (1, 46)) or (y in (0, 47) and x in (1, 46)):
                    px(canvas, x, y, (0, 0, 0, 0))
                elif x in (0, 47) or y in (0, 47):
                    px(canvas, x, y, INK)
                elif x in (1, 46) or y in (1, 46):
                    px(canvas, x, y, gold_hi if (x + y) < 48 else gold_dk)

    return canvas


def build_comparison_sheet(items: dict[str, Image.Image]) -> Image.Image:
    """Crea hoja_v2.png con los 4 logos, los 4 íconos 48x48 y zoom x2 para inspección."""
    sheet = Image.new("RGB", (1660, 1280), (245, 237, 220))
    d = ImageDraw.Draw(sheet)
    try:
        font_title = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 22)
        font_sub = ImageFont.truetype("C:/Windows/Fonts/arial.ttf", 16)
    except OSError:
        font_title = ImageFont.load_default()
        font_sub = font_title

    d.text((32, 20), "Villa del Chef - Propuestas Logo v2 (Pixel Art Puro)", fill=(36, 20, 40), font=font_title)

    # Fila 1: Sellos A1 y A2 (512x512) + íconos 48x48
    for idx, key in enumerate(["sello_A1", "sello_A2"]):
        x0 = 40 + idx * 800
        d.rectangle((x0 - 8, 64, x0 + 750, 620), fill=(255, 248, 232) if idx == 0 else (34, 28, 52))
        txt_col = (36, 20, 40) if idx == 0 else (255, 235, 175)
        d.text((x0 + 10, 74), f"{key}.png (512x512)", fill=txt_col, font=font_sub)
        sheet.paste(items[key], (x0 + 10, 102), items[key])

        icon = items[f"icono_{key}"]
        d.text((x0 + 555, 110), "Icono 48x48:", fill=txt_col, font=font_sub)
        sheet.paste(icon, (x0 + 560, 140), icon)
        d.text((x0 + 555, 215), "Zoom 2x (96px):", fill=txt_col, font=font_sub)
        sheet.paste(icon.resize((96, 96), Image.Resampling.NEAREST), (x0 + 560, 245), icon.resize((96, 96), Image.Resampling.NEAREST))

    # Fila 2: Portadas B1 y B2 (escaladas a 740x370 para caber juntas + íconos)
    for idx, key in enumerate(["portada_B1", "portada_B2"]):
        x0 = 40 + idx * 800
        y0 = 650
        d.rectangle((x0 - 8, y0, x0 + 750, y0 + 580), fill=(255, 248, 232) if idx == 0 else (34, 28, 52))
        txt_col = (36, 20, 40) if idx == 0 else (255, 235, 175)
        d.text((x0 + 10, y0 + 10), f"{key}.png (1024x512)", fill=txt_col, font=font_sub)
        preview = items[key].resize((720, 360), Image.Resampling.NEAREST)
        sheet.paste(preview, (x0 + 10, y0 + 42), preview)

        icon = items[f"icono_{key}"]
        d.text((x0 + 10, y0 + 425), "Icono 48x48:", fill=txt_col, font=font_sub)
        sheet.paste(icon, (x0 + 125, y0 + 420), icon)
        d.text((x0 + 210, y0 + 425), "Zoom 2x:", fill=txt_col, font=font_sub)
        sheet.paste(icon.resize((96, 96), Image.Resampling.NEAREST), (x0 + 295, y0 + 420), icon.resize((96, 96), Image.Resampling.NEAREST))

    return sheet


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    generated: dict[str, Image.Image] = {}

    for v in ("A1", "A2"):
        key = f"sello_{v}"
        img = build_seal(v)
        img.save(OUT / f"{key}.png")
        generated[key] = img

        icon = build_icon_48("sello", v)
        icon.save(OUT / f"icono_{key}.png")
        generated[f"icono_{key}"] = icon

    for v in ("B1", "B2"):
        key = f"portada_{v}"
        img = build_cover(v)
        img.save(OUT / f"{key}.png")
        generated[key] = img

        icon = build_icon_48("portada", v)
        icon.save(OUT / f"icono_{key}.png")
        generated[f"icono_{key}"] = icon

    sheet = build_comparison_sheet(generated)
    sheet.save(OUT / "hoja_v2.png")
    print("Generados correctamente:", sorted(p.name for p in OUT.glob("*.png")))


if __name__ == "__main__":
    main()
