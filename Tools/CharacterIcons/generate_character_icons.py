#!/usr/bin/env python3
"""
Genera iconos de chat (cabeza + hombros) a partir de los frames frontales ya
extraidos en Assets/_Projet/Generated/CharacterFramesV2.

No modifica PNG, .meta, CharacterSO ni NPCSO originales. Solo escribe archivos
nuevos dentro de Assets/_Projet/Generated/CharacterIcons/.

Uso:
    python Tools/CharacterIcons/generate_character_icons.py
"""

from __future__ import annotations

import csv
import json
import re
from datetime import datetime, timezone
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

# ---------------------------------------------------------------------------
# Configuracion
# ---------------------------------------------------------------------------

PROJECT_ROOT = Path(__file__).resolve().parents[2]
FRAMES_ROOT = PROJECT_ROOT / "Assets/_Projet/Generated/CharacterFramesV2"
CHARACTERS_ROOT = PROJECT_ROOT / "Assets/_Projet/Resources/Characters"
NPC_SOURCE_ROOT = PROJECT_ROOT / "Assets/_Projet/Art/Characters/NPC"
OUTPUT_ROOT = PROJECT_ROOT / "Assets/_Projet/Generated/CharacterIcons"

# Zack no mira al frente en el frame 000; 024 es su idle frontal neutral.
FRAME_OVERRIDES = {
    "zack": "024",
}

# Los comerciantes no tienen frames en CharacterFramesV2. Se recortan desde
# su sprite de mundo (mismo lienzo 116x140) para que el telefono y los
# dialogos usen el mismo lenguaje visual que el elenco.
EXTRA_CHARACTER_IDS = ("amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas")

SIZES = (512, 256, 128)
BUST_FRACTION = 0.62          # parte superior del cuerpo que entra en el icono
PADDING_FRACTION = 0.08       # margen transparente alrededor del busto
HEAD_REGION_FRACTION = 0.45   # zona usada para centrar horizontalmente la cabeza
CIRCLE_BG = (244, 235, 222, 255)  # crema calido para la variante con fondo
NEAREST = Image.Resampling.NEAREST

SHAPES = ("square", "circle", "circle_bg")


# ---------------------------------------------------------------------------
# Utilidades
# ---------------------------------------------------------------------------

def relative(path: Path) -> str:
    return path.relative_to(PROJECT_ROOT).as_posix()


def read_display_name(character_id: str) -> str:
    asset = CHARACTERS_ROOT / f"{character_id}.asset"
    if asset.exists():
        text = asset.read_text(encoding="utf-8", errors="replace")
        match = re.search(r"^  displayName: (.*)$", text, re.MULTILINE)
        if match:
            value = match.group(1).strip()
            # Unity/YAML serializa algunos acentos como \xED, \xE1, etc.
            value = re.sub(
                r"\\x([0-9A-Fa-f]{2})",
                lambda m: chr(int(m.group(1), 16)),
                value,
            )
            if value:
                return value
    return character_id.replace("_", " ").title()


def iter_character_sources():
    """Itera elenco (frames) y comerciantes (sprites de mundo)."""
    seen: set[str] = set()
    for path in sorted(FRAMES_ROOT.iterdir()):
        if not path.is_dir() or not any(path.glob("*.png")):
            continue
        character_id = path.name
        frame_name = FRAME_OVERRIDES.get(character_id, "000")
        seen.add(character_id)
        yield character_id, frame_name, path / f"{frame_name}.png"

    for character_id in EXTRA_CHARACTER_IDS:
        if character_id in seen:
            continue
        yield character_id, "npc", NPC_SOURCE_ROOT / f"npc_{character_id}.png"


def load_font(size: int) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    for candidate in (
        Path("C:/Windows/Fonts/segoeui.ttf"),
        Path("C:/Windows/Fonts/arial.ttf"),
    ):
        if candidate.exists():
            try:
                return ImageFont.truetype(str(candidate), size=size)
            except OSError:
                pass
    return ImageFont.load_default()


def alpha_bbox(im: Image.Image) -> tuple[int, int, int, int]:
    bbox = im.getchannel("A").getbbox()
    if bbox is None:
        raise ValueError("El frame no contiene pixeles opacos.")
    return bbox


def build_bust_canvas(im: Image.Image) -> tuple[Image.Image, dict]:
    """Recorta cabeza + hombros y lo centra en un lienzo cuadrado transparente."""
    im = im.convert("RGBA")
    x0, y0, x1, y1 = alpha_bbox(im)
    content_h = y1 - y0

    bust_bottom = y0 + max(1, round(content_h * BUST_FRACTION))
    head_bottom = y0 + max(1, round(content_h * HEAD_REGION_FRACTION))

    # Centro horizontal de la cabeza/hair/hat, no del cuerpo completo.
    head_bbox = im.getchannel("A").crop((x0, y0, x1, head_bottom)).getbbox()
    if head_bbox:
        head_cx = x0 + (head_bbox[0] + head_bbox[2]) / 2
    else:
        head_cx = (x0 + x1) / 2

    side = max(x1 - x0, bust_bottom - y0)
    left = round(head_cx - side / 2)
    top = y0
    pad = max(2, round(side * PADDING_FRACTION))
    canvas_side = side + pad * 2

    canvas = Image.new("RGBA", (canvas_side, canvas_side), (0, 0, 0, 0))

    src_left = max(0, left - pad)
    src_top = max(0, top - pad)
    src_right = min(im.width, left - pad + canvas_side)
    src_bottom = min(im.height, top - pad + canvas_side)

    if src_right > src_left and src_bottom > src_top:
        piece = im.crop((src_left, src_top, src_right, src_bottom))
        canvas.alpha_composite(piece, (src_left - (left - pad), src_top - (top - pad)))

    meta = {
        "source_frame_size": [im.width, im.height],
        "content_bounds": [x0, y0, x1, y1],
        "head_center_x": round(head_cx, 2),
        "crop_rect": [left, top, side, side],
        "padding_px": pad,
        "canvas_side": canvas_side,
        "bust_fraction": BUST_FRACTION,
        "padding_fraction": PADDING_FRACTION,
    }
    return canvas, meta


def make_circle_mask(size: int) -> Image.Image:
    """Mascara circular suavizada, generada con supersampling."""
    ss = 4
    big = Image.new("L", (size * ss, size * ss), 0)
    ImageDraw.Draw(big).ellipse((0, 0, size * ss - 1, size * ss - 1), fill=255)
    return big.resize((size, size), Image.Resampling.LANCZOS)


def make_circle(icon: Image.Image, mask: Image.Image) -> Image.Image:
    out = icon.copy()
    out.putalpha(ImageChops.multiply(out.getchannel("A"), mask))
    return out


def make_circle_bg(icon: Image.Image, mask: Image.Image) -> Image.Image:
    out = Image.new("RGBA", icon.size, CIRCLE_BG)
    out.alpha_composite(icon)
    out.putalpha(mask)
    return out


def draw_checkerboard(sheet: Image.Image, cell: int = 16) -> None:
    draw = ImageDraw.Draw(sheet)
    light = (236, 236, 236, 255)
    dark = (220, 220, 220, 255)
    for y in range(0, sheet.height, cell):
        for x in range(0, sheet.width, cell):
            color = light if ((x // cell) + (y // cell)) % 2 == 0 else dark
            draw.rectangle([x, y, x + cell - 1, y + cell - 1], fill=color)


def make_contact_sheet(
    entries: list[dict],
    output_path: Path,
    *,
    icon_key: str,
    background: tuple[int, int, int, int] | None,
    label_color: tuple[int, int, int, int],
    checkerboard: bool = False,
) -> None:
    cell = 300
    header = 28
    columns = 6
    rows = (len(entries) + columns - 1) // columns
    sheet = Image.new("RGBA", (columns * cell, rows * (cell + header)), (245, 245, 245, 255))

    if checkerboard:
        draw_checkerboard(sheet)
    elif background is not None:
        ImageDraw.Draw(sheet).rectangle(
            [0, 0, sheet.width - 1, sheet.height - 1], fill=background
        )

    font = load_font(15)
    draw = ImageDraw.Draw(sheet)

    for index, entry in enumerate(entries):
        icon_path = entry["outputs"][icon_key]["256"]
        icon = Image.open(PROJECT_ROOT / icon_path).convert("RGBA")
        icon.thumbnail((cell - 24, cell - 24), NEAREST)

        x = (index % columns) * cell
        y = (index // columns) * (cell + header)
        sheet.alpha_composite(
            icon,
            (x + (cell - icon.width) // 2, y + header + (cell - icon.height) // 2),
        )
        draw.text((x + 6, y + 6), entry["display_name"], fill=label_color, font=font)

    sheet.convert("RGB").save(output_path, optimize=True)


def write_readme(entries: list[dict], generated_at: str) -> None:
    lines = [
        "# Iconos de personajes para chat",
        "",
        f"Generado: `{generated_at}`",
        "",
        "Iconos de cabeza + hombros derivados de los frames frontales existentes. "
        "No se modificó ningún PNG, `.meta`, `CharacterSO` ni `NPCSO` original.",
        "",
        "## Contenido",
        "",
        f"- **{len(entries)} personajes** (elenco + comerciantes).",
        "- **512 / 256 / 128 px** por icono.",
        "- `square/`: PNG cuadrado con fondo transparente.",
        "- `circle/`: PNG circular con esquinas transparentes.",
        "- `circle_bg/`: PNG circular con fondo crema `#F4EBDE`.",
        "- `preview/`: hojas de contacto para QA visual.",
        "- `manifest.json` / `manifest.csv`: mapa personaje -> archivo.",
        "- `hq/`: versión HQ suavizada 512/1024 (ver `hq/README.md`).",
        "",
        "## Uso rápido",
        "",
        "- Avatar cuadrado: `square/512/<id>.png`",
        "- Avatar circular transparente: `circle/512/<id>.png`",
        "- Avatar circular con fondo: `circle_bg/512/<id>.png`",
        "- Versiones ligeras: `256` y `128`.",
        "- Máxima calidad suavizada: `hq/square/1024/<id>.png`.",
        "",
        "## Notas técnicas",
        "",
        f"- Fuente elenco: `{relative(FRAMES_ROOT)}/<id>/<frame>.png`.",
        f"- Fuente comerciantes: `{relative(NPC_SOURCE_ROOT)}/npc_<id>.png`.",
        f"- Recorte: parte superior del cuerpo (`{BUST_FRACTION:.0%}`) con "
        f"`{PADDING_FRACTION:.0%}` de margen transparente.",
        "- Centrado horizontal sobre la cabeza, no sobre el cuerpo completo.",
        "- Escalado nearest-neighbor para conservar el pixel art.",
        "- El pack `hq/` usa Lanczos con alpha premultiplicado + unsharp sutil.",
        "- `zack` usa el frame `024`; su frame `000` está de espaldas.",
        "- En Unity: importar como `Sprite` y usar `Filter Mode: Point` para el pack principal.",
        "",
        "## Versión HQ",
        "",
        "`hq/` contiene una versión suavizada en 512/1024, pensada para pantallas "
        "grandes o avatares que se muestran a más de 512 px. Conserva el mismo "
        "recorte y no modifica el pack pixel-art. Ver `hq/README.md`.",
        "",
        "## Regenerar",
        "",
        "```powershell",
        "python Tools/CharacterIcons/generate_character_icons.py",
        "python Tools/CharacterIcons/generate_character_icons_hq.py",
        "```",
        "",
        "## Personajes",
        "",
        "| Personaje | ID | Frame | Icono cuadrado 512 |",
        "|---|---|---|---|",
    ]

    for entry in entries:
        lines.append(
            "| {name} | `{id}` | `{frame}.png` | `{icon}` |".format(
                name=entry["display_name"],
                id=entry["id"],
                frame=entry["source_frame"],
                icon=entry["outputs"]["square"]["512"],
            )
        )

    lines.append("")
    (OUTPUT_ROOT / "README.md").write_text("\n".join(lines), encoding="utf-8")


# ---------------------------------------------------------------------------
# Pipeline
# ---------------------------------------------------------------------------

def main() -> int:
    if not FRAMES_ROOT.exists():
        raise SystemExit(f"No existe la carpeta de frames: {FRAMES_ROOT}")

    sources = list(iter_character_sources())
    if not sources:
        raise SystemExit("No se encontraron personajes con frames PNG ni comerciantes.")

    for shape in SHAPES:
        for size in SIZES:
            (OUTPUT_ROOT / shape / str(size)).mkdir(parents=True, exist_ok=True)
    (OUTPUT_ROOT / "preview").mkdir(parents=True, exist_ok=True)

    entries: list[dict] = []
    errors: list[str] = []

    for character_id, frame_name, frame_path in sources:
        if not frame_path.exists():
            errors.append(f"{character_id}: falta {relative(frame_path)}")
            continue

        source = Image.open(frame_path).convert("RGBA")
        bust, crop_meta = build_bust_canvas(source)
        master = bust.resize((512, 512), NEAREST)
        mask_512 = make_circle_mask(512)

        outputs: dict[str, dict[str, str]] = {shape: {} for shape in SHAPES}

        for size in SIZES:
            square = master.resize((size, size), NEAREST)
            mask = mask_512.resize((size, size), Image.Resampling.LANCZOS)
            circle = make_circle(square, mask)
            circle_bg = make_circle_bg(square, mask)

            for shape, image in (
                ("square", square),
                ("circle", circle),
                ("circle_bg", circle_bg),
            ):
                out_path = OUTPUT_ROOT / shape / str(size) / f"{character_id}.png"
                image.save(out_path, optimize=True)
                outputs[shape][str(size)] = relative(out_path)

        entries.append(
            {
                "id": character_id,
                "display_name": read_display_name(character_id),
                "source_frame": frame_name,
                "source_path": relative(frame_path),
                "crop": crop_meta,
                "outputs": outputs,
            }
        )

    if errors:
        raise SystemExit("Errores:\n" + "\n".join(errors))

    generated_at = datetime.now(timezone.utc).replace(microsecond=0).isoformat()

    # ------------------------------------------------------------------
    # Manifiesto
    # ------------------------------------------------------------------
    manifest = {
        "generated_at": generated_at,
        "generator": "Tools/CharacterIcons/generate_character_icons.py",
        "source_root": relative(FRAMES_ROOT),
        "extra_source_root": relative(NPC_SOURCE_ROOT),
        "output_root": relative(OUTPUT_ROOT),
        "character_count": len(entries),
        "sizes": list(SIZES),
        "shapes": list(SHAPES),
        "frame_overrides": FRAME_OVERRIDES,
        "circle_background": "#F4EBDE",
        "crop": {
            "bust_fraction": BUST_FRACTION,
            "padding_fraction": PADDING_FRACTION,
            "head_region_fraction": HEAD_REGION_FRACTION,
            "upscale": "nearest-neighbor",
        },
        "characters": entries,
    }
    (OUTPUT_ROOT / "manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )

    with (OUTPUT_ROOT / "manifest.csv").open("w", newline="", encoding="utf-8-sig") as handle:
        writer = csv.writer(handle)
        writer.writerow(
            [
                "id",
                "display_name",
                "source_frame",
                "source_path",
                "square_512",
                "square_256",
                "square_128",
                "circle_512",
                "circle_256",
                "circle_128",
                "circle_bg_512",
                "circle_bg_256",
                "circle_bg_128",
            ]
        )
        for entry in entries:
            writer.writerow(
                [
                    entry["id"],
                    entry["display_name"],
                    entry["source_frame"],
                    entry["source_path"],
                    entry["outputs"]["square"]["512"],
                    entry["outputs"]["square"]["256"],
                    entry["outputs"]["square"]["128"],
                    entry["outputs"]["circle"]["512"],
                    entry["outputs"]["circle"]["256"],
                    entry["outputs"]["circle"]["128"],
                    entry["outputs"]["circle_bg"]["512"],
                    entry["outputs"]["circle_bg"]["256"],
                    entry["outputs"]["circle_bg"]["128"],
                ]
            )

    # ------------------------------------------------------------------
    # Previews
    # ------------------------------------------------------------------
    preview_dir = OUTPUT_ROOT / "preview"
    make_contact_sheet(
        entries,
        preview_dir / "contact_sheet_square_light.png",
        icon_key="square",
        background=(245, 242, 236, 255),
        label_color=(20, 20, 20, 255),
    )
    make_contact_sheet(
        entries,
        preview_dir / "contact_sheet_square_dark.png",
        icon_key="square",
        background=(27, 27, 31, 255),
        label_color=(255, 255, 255, 255),
    )
    make_contact_sheet(
        entries,
        preview_dir / "contact_sheet_circle.png",
        icon_key="circle",
        background=None,
        label_color=(20, 20, 20, 255),
        checkerboard=True,
    )
    make_contact_sheet(
        entries,
        preview_dir / "contact_sheet_circle_bg.png",
        icon_key="circle_bg",
        background=(232, 228, 220, 255),
        label_color=(20, 20, 20, 255),
    )

    write_readme(entries, generated_at)

    # ------------------------------------------------------------------
    # Validacion de archivos (sin Unity)
    # ------------------------------------------------------------------
    expected_files = len(entries) * len(SHAPES) * len(SIZES)
    actual_files = sum(
        1
        for shape in SHAPES
        for size in SIZES
        for _ in (OUTPUT_ROOT / shape / str(size)).glob("*.png")
    )
    if actual_files != expected_files:
        raise SystemExit(f"Archivos esperados: {expected_files}; encontrados: {actual_files}")

    for entry in entries:
        for shape in SHAPES:
            for size in SIZES:
                path = PROJECT_ROOT / entry["outputs"][shape][str(size)]
                with Image.open(path) as image:
                    if image.size != (size, size):
                        raise SystemExit(f"Tamano incorrecto: {relative(path)} -> {image.size}")
                    if image.mode != "RGBA":
                        raise SystemExit(f"Modo incorrecto: {relative(path)} -> {image.mode}")
                    if image.getchannel("A").getbbox() is None:
                        raise SystemExit(f"Icono vacio: {relative(path)}")
                    if shape == "square" and size == 512:
                        bbox = image.getchannel("A").getbbox()
                        # El borde inferior puede tocar el limite: es un recorte
                        # de busto y el torso continua fuera del icono.
                        if bbox is None or bbox[0] <= 0 or bbox[1] <= 0 or bbox[2] >= 512:
                            raise SystemExit(f"El icono toca el borde superior/lateral: {relative(path)}")

    print(f"OK: {len(entries)} personajes")
    print(f"OK: {actual_files} PNG ({len(SHAPES)} variantes x {len(SIZES)} tamanos)")
    print(f"OK: {relative(OUTPUT_ROOT / 'manifest.json')}")
    print(f"OK: {relative(preview_dir / 'contact_sheet_square_light.png')}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
