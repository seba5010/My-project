"""Genera la pose 'b' (brazos en alto en V) para los 7 comerciantes de Navidad.

Recorta y rota los brazos originales de cada sprite base (128x128) alrededor
de sus hombros usando Image.NEAREST, limpia islas con ImageDraw.floodfill,
redondea los hombros del torso y compone en orden: torso -> brazos -> cabeza/pelo.
"""

from __future__ import annotations

import os
import numpy as np
from PIL import Image, ImageDraw

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
FUENTES_DIR = os.path.join(BASE_DIR, "fuentes", "comerciantes")
GUIA_DIR = os.path.join(FUENTES_DIR, "guia")

FONDO_CONTROL = (60, 74, 130, 255)
ALPHA_UMBRAL = 128

# Tabla de configuracion por personaje:
# - left_poly / right_poly: poligonos (x, y) en 128x128 (4px afuera, 3px abajo)
# - left_shoulder / right_shoulder: pivote (sx, sy) movido +4 adentro y +2 abajo
# - inward_shift: desplazamiento horizontal extra hacia adentro tras rotar
# - angle: magnitud del giro en grados (izquierdo gira -angle, derecho +angle)
# - neck_y: linea del cuello para separar cabeza+pelo del torso
# - hair_polys: poligonos opcionales de pelo largo/trenzas bajo neck_y
COMERCIANTES = {
    "amelia": {
        "left_poly": [
            (46, 70), (52, 70), (52, 74), (51, 82), (50, 90),
            (50, 102), (38, 102), (38, 92), (43, 91), (44, 82), (45, 74),
        ],
        "right_poly": [
            (76, 70), (82, 70), (83, 74), (83, 82), (84, 91),
            (90, 92), (90, 102), (77, 102), (77, 90), (76, 82), (76, 74),
        ],
        "left_shoulder": (49, 76),
        "right_shoulder": (78, 76),
        "inward_shift": 1,
        "angle": 118,
        "neck_y": 68,
        "hair_polys": [
            [(38, 67), (47, 67), (45, 73), (44, 82), (44, 92), (38, 92)],
            [(80, 67), (89, 67), (89, 92), (84, 92), (84, 82), (82, 73)],
        ],
    },
    "bruno": {
        "left_poly": [
            (41, 65), (49, 65), (48, 76), (48, 86), (46, 94),
            (46, 107), (32, 107), (32, 94), (31, 83), (33, 73), (36, 67),
        ],
        "right_poly": [
            (79, 65), (87, 65), (92, 67), (95, 73), (96, 83),
            (95, 94), (95, 107), (81, 107), (81, 94), (80, 85), (80, 75),
        ],
        "left_shoulder": (45, 74),
        "right_shoulder": (83, 74),
        "inward_shift": 1,
        "angle": 132,
        "neck_y": 65,
    },
    "elena": {
        "left_poly": [(41, 70), (52, 70), (52, 82), (50, 92), (50, 103), (35, 103), (35, 91), (37, 81), (39, 73)],
        "right_poly": [(74, 70), (84, 70), (88, 74), (91, 82), (92, 91), (92, 103), (74, 103), (74, 92), (74, 82)],
        "left_shoulder": (49, 77),
        "right_shoulder": (78, 77),
        "inward_shift": 4,
        "angle": 118,
        "neck_y": 69,
    },
    "lucas": {
        "left_poly": [
            (41, 68), (48, 68), (48, 80), (47, 88), (47, 103),
            (35, 103), (35, 81), (37, 73),
        ],
        "right_poly": [
            (78, 68), (85, 68), (89, 73), (92, 81), (92, 103),
            (79, 103), (79, 88), (78, 78),
        ],
        "left_shoulder": (46, 75),
        "right_shoulder": (80, 75),
        "inward_shift": 1,
        "angle": 124,
        "neck_y": 68,
    },
    "marina": {
        "left_poly": [
            (44, 74), (49, 74), (48, 84), (46, 95), (46, 104),
            (34, 104), (34, 91), (37, 84), (43, 77),
        ],
        "right_poly": [
            (78, 74), (83, 74), (84, 78), (90, 84), (92, 91),
            (92, 104), (80, 104), (79, 95), (78, 84),
        ],
        "left_shoulder": (46, 80),
        "right_shoulder": (80, 80),
        "inward_shift": -2,
        "angle": 98,
        "neck_y": 74,
        "hair_polys": [
            [(34, 73), (45, 73), (44, 78), (42, 84), (34, 84)],
            [(82, 73), (95, 73), (95, 84), (85, 84), (83, 78)],
        ],
    },
    "sofia": {
        "left_poly": [
            (45, 71), (50, 71), (50, 84), (48, 92), (45, 100),
            (44, 103), (34, 103), (34, 92), (40, 87), (42, 83), (44, 74),
        ],
        "right_poly": [
            (78, 71), (83, 71), (84, 74), (85, 83), (88, 87),
            (93, 92), (93, 103), (84, 103), (82, 100), (79, 92), (78, 84),
        ],
        "left_shoulder": (47, 79),
        "right_shoulder": (81, 79),
        "inward_shift": -2,
        "angle": 98,
        "neck_y": 71,
        "hair_polys": [
            [(30, 70), (46, 70), (44, 75), (42, 82), (43, 90), (30, 90)],
            [(82, 70), (97, 70), (97, 90), (84, 90), (85, 82), (83, 75)],
        ],
    },
    "tomas": {
        "left_poly": [(42, 70), (52, 70), (52, 82), (50, 90), (50, 103), (36, 103), (36, 88), (39, 74)],
        "right_poly": [(75, 70), (84, 70), (88, 75), (91, 88), (91, 103), (76, 103), (76, 90), (75, 82)],
        "left_shoulder": (48, 78),
        "right_shoulder": (79, 78),
        "inward_shift": 6,
        "angle": 118,
        "neck_y": 71,
    },
}


def binarize_alpha(arr: np.ndarray, threshold: int = ALPHA_UMBRAL) -> np.ndarray:
    """Fuerza alpha estrictamente a 0 o 255 y limpia RGB en pixeles transparentes."""
    out = arr.copy()
    opaque = out[:, :, 3] >= threshold
    out[:, :, 3] = np.where(opaque, 255, 0).astype(np.uint8)
    out[~opaque, :3] = 0
    return out


def polygon_mask(size: tuple[int, int], poly: list[tuple[int, int]]) -> np.ndarray:
    """Rasteriza un poligono en una mascara booleana de tamano (W, H)."""
    mask_img = Image.new("L", size, 0)
    ImageDraw.Draw(mask_img).polygon(poly, fill=255)
    return np.array(mask_img) > 0


def build_head_mask(
    size: tuple[int, int],
    neck_y: int,
    hair_polys: list[list[tuple[int, int]]] | None = None,
) -> np.ndarray:
    """Construye la mascara de cabeza sobre neck_y mas pelo largo o trenzas."""
    w, h = size
    mask = np.zeros((h, w), dtype=bool)
    mask[:neck_y, :] = True
    if hair_polys:
        for poly in hair_polys:
            mask |= polygon_mask(size, poly)
    return mask


def keep_largest_component(opaque: np.ndarray) -> np.ndarray:
    """Conserva solo la pieza conectada mas grande usando ImageDraw.floodfill."""
    work = np.where(opaque, 255, 0).astype(np.uint8)
    best_mask = opaque
    best_area = 0
    while True:
        ys, xs = np.where(work == 255)
        if len(ys) == 0:
            break
        y0, x0 = int(ys[0]), int(xs[0])
        img = Image.fromarray(work).copy()        # copia: fromarray entrega una imagen de solo lectura y floodfill no pintaría
        ImageDraw.floodfill(img, (x0, y0), 128)
        arr = np.array(img)
        comp = arr == 128
        area = int(comp.sum())
        if area > best_area:
            best_area = area
            best_mask = comp
        arr[comp] = 0
        work = arr
    return best_mask


def extract_and_rotate_arm(
    base_arr: np.ndarray,
    arm_mask: np.ndarray,
    shoulder: tuple[int, int],
    angle_deg: float,
    shift_x: int = 0,
) -> Image.Image:
    """Extrae el brazo, lo gira alrededor del hombro y lo desplaza horizontalmente."""
    arm_arr = np.zeros_like(base_arr)
    arm_arr[arm_mask] = base_arr[arm_mask]
    arm_arr[~keep_largest_component(arm_arr[:, :, 3] > 0)] = 0
    for _ in range(3):                             # quita puntas de 1 px que sobran del contorno
        op = (arm_arr[:, :, 3] > 0).astype(int)
        vec = sum(np.roll(op, d, (0, 1)) for d in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)))
        arm_arr[(op == 1) & (vec < 4)] = 0
    arm_img = Image.fromarray(arm_arr, mode="RGBA")
    rotated = arm_img.rotate(
        angle_deg,
        resample=Image.NEAREST,
        expand=False,
        center=shoulder,
    )
    if shift_x != 0:
        shifted = Image.new("RGBA", rotated.size, (0, 0, 0, 0))
        shifted.paste(rotated, (shift_x, 0))
        return shifted
    return rotated


def round_torso_shoulders(
    body: np.ndarray,
    arms_mask: np.ndarray,
    neck_y: int,
) -> np.ndarray:
    """Redondea 2px la esquina superior externa de cada hombro recien cortado."""
    h, w = body.shape[:2]
    mid_x = w // 2
    opaque = body[:, :, 3] > 0
    corner_cut = np.zeros((h, w), dtype=bool)

    # Hombro izquierdo
    for y in range(neck_y, h - 1):
        xs = [x for x in range(1, mid_x) if opaque[y, x] and arms_mask[y, x - 1] and not opaque[y, x - 1]]
        if xs:
            x0 = min(xs)
            corner_cut[y, x0] = True
            if x0 + 1 < mid_x and opaque[y, x0 + 1]:
                corner_cut[y, x0 + 1] = True
            if y + 1 < h and opaque[y + 1, x0]:
                corner_cut[y + 1, x0] = True
            break

    # Hombro derecho
    for y in range(neck_y, h - 1):
        xs = [x for x in range(mid_x, w - 1) if opaque[y, x] and arms_mask[y, x + 1] and not opaque[y, x + 1]]
        if xs:
            x0 = max(xs)
            corner_cut[y, x0] = True
            if x0 - 1 >= mid_x and opaque[y, x0 - 1]:
                corner_cut[y, x0 - 1] = True
            if y + 1 < h and opaque[y + 1, x0]:
                corner_cut[y + 1, x0] = True
            break

    body[corner_cut] = 0
    return corner_cut


def remove_arms_and_restore_torso(
    base_arr: np.ndarray,
    arms_mask: np.ndarray,
    neck_y: int,
) -> np.ndarray:
    """Borra brazos, elimina islas, redondea hombros y repone contorno oscuro."""
    body = base_arr.copy()
    body[arms_mask] = 0

    h, w = body.shape[:2]
    opaque = body[:, :, 3] > 0

    # 1. Rellenar huecos aislados dentro del torso (pixeles borrados rodeados >=3 lados)
    erased_ys, erased_xs = np.where(arms_mask)
    for y, x in zip(erased_ys, erased_xs):
        if y < neck_y or y >= h - 1 or x < 1 or x >= w - 1:
            continue
        neighbors = []
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            if opaque[y + dy, x + dx]:
                neighbors.append(body[y + dy, x + dx, :3].astype(np.float32))
        if len(neighbors) >= 3:
            body[y, x, :3] = np.mean(neighbors, axis=0).astype(np.uint8)
            body[y, x, 3] = 255

    # 2. Conservar solo la pieza conectada mas grande del cuerpo (sin islas)
    largest = keep_largest_component(body[:, :, 3] > 0)
    body[~largest] = 0

    # 3. Redondear 2px la esquina superior externa de los hombros
    corner_cut = round_torso_shoulders(body, arms_mask, neck_y)
    erased_all = arms_mask | corner_cut | (~largest)
    opaque = body[:, :, 3] > 0

    # 4. Reponer linea oscura en todo el borde recien expuesto del torso y hombros
    for y in range(neck_y, h - 1):
        for x in range(1, w - 1):
            if not opaque[y, x]:
                continue
            touches_erased = any(
                erased_all[y + dy, x + dx] and not opaque[y + dy, x + dx]
                for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1))
            )
            if not touches_erased:
                continue
            r, g, b = body[y, x, :3].astype(np.float32)
            luma = 0.299 * r + 0.587 * g + 0.114 * b
            if luma > 70.0:
                body[y, x, :3] = np.clip(body[y, x, :3] * 0.38, 0, 255).astype(np.uint8)

    return body


def process_character(cid: str, cfg: dict) -> tuple[Image.Image, Image.Image]:
    """Genera la pose 'b' para un comerciante y devuelve (base_img, result_img)."""
    base_path = os.path.join(GUIA_DIR, f"{cid}_base128.png")
    base_raw = Image.open(base_path).convert("RGBA")
    base_arr = binarize_alpha(np.array(base_raw))
    size = base_raw.size

    left_mask = polygon_mask(size, cfg["left_poly"])
    right_mask = polygon_mask(size, cfg["right_poly"])
    arms_mask = left_mask | right_mask

    shift = cfg.get("inward_shift", 0)
    rot_left = extract_and_rotate_arm(
        base_arr, left_mask, cfg["left_shoulder"], -cfg["angle"], shift_x=+shift
    )
    rot_right = extract_and_rotate_arm(
        base_arr, right_mask, cfg["right_shoulder"], +cfg["angle"], shift_x=-shift
    )

    neck_y = cfg["neck_y"]
    head_mask = build_head_mask(size, neck_y, cfg.get("hair_polys"))

    body_arr = remove_arms_and_restore_torso(base_arr, arms_mask, neck_y)
    torso_arr = body_arr.copy()
    torso_arr[head_mask] = 0
    torso_img = Image.fromarray(torso_arr, mode="RGBA")

    head_arr = np.zeros_like(base_arr)
    head_arr[head_mask] = base_arr[head_mask]
    head_img = Image.fromarray(head_arr, mode="RGBA")

    # Orden de capas: torso -> brazos girados -> cabeza y pelo encima de todo
    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    canvas.alpha_composite(torso_img)
    canvas.alpha_composite(rot_left)
    canvas.alpha_composite(rot_right)
    canvas.alpha_composite(head_img)

    final_arr = binarize_alpha(np.array(canvas))
    result_img = Image.fromarray(final_arr, mode="RGBA")

    out_path = os.path.join(FUENTES_DIR, f"{cid}_b.png")
    result_img.save(out_path)
    return base_raw, result_img


def build_control_sheet(pairs: list[tuple[Image.Image, Image.Image]]) -> None:
    """Arma control.png con las 7 bases arriba y los 7 resultados abajo a x4."""
    tile = 128 * 4
    n = len(pairs)
    sheet = Image.new("RGBA", (n * tile, 2 * tile), FONDO_CONTROL)

    for idx, (base_img, res_img) in enumerate(pairs):
        base_x4 = base_img.resize((tile, tile), resample=Image.NEAREST)
        res_x4 = res_img.resize((tile, tile), resample=Image.NEAREST)
        sheet.paste(base_x4, (idx * tile, 0), base_x4)
        sheet.paste(res_x4, (idx * tile, tile), res_x4)

    control_path = os.path.join(FUENTES_DIR, "control.png")
    sheet.convert("RGB").save(control_path)


def main() -> None:
    pairs = []
    for cid, cfg in COMERCIANTES.items():
        base_img, res_img = process_character(cid, cfg)
        pairs.append((base_img, res_img))
        print(f"OK: {cid}_b.png")
    build_control_sheet(pairs)
    print("OK: control.png")


if __name__ == "__main__":
    main()
