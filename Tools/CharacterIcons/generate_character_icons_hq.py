#!/usr/bin/env python3
"""
Genera una version HQ suavizada de los iconos de chat.

Parte del mismo recorte nativo que generate_character_icons.py, pero en vez de
nearest-neighbor usa Lanczos con alpha premultiplicado y un unsharp mask sutil.
El pack pixel-art original no se toca: esta version vive en CharacterIcons/hq/.

Uso:
    python Tools/CharacterIcons/generate_character_icons_hq.py
"""

from __future__ import annotations

import csv
import json
import sys
from datetime import datetime, timezone
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import generate_character_icons as base  # noqa: E402

# ---------------------------------------------------------------------------
# Configuracion
# ---------------------------------------------------------------------------

HQ_ROOT = base.OUTPUT_ROOT / "hq"
PREVIEW_ROOT = base.OUTPUT_ROOT / "preview_hq"

HQ_SIZES = (1024, 512)
HQ_SHAPES = base.SHAPES
MASTER_SIZE = 1024

# Unsharp sobre el master 1024. Se aplica al RGB premultiplicado para no
# tocar el canal alpha; el 512 se deriva del master con Lanczos.
SHARP_MASTER = (1.5, 150, 1)  # radius, percent, threshold

LANCZOS = Image.Resampling.LANCZOS


# ---------------------------------------------------------------------------
# Utilidades
# ---------------------------------------------------------------------------

def upscale_rgba_lanczos(
    image: Image.Image,
    size: int,
    *,
    unsharp: tuple[float, int, int] | None = None,
) -> Image.Image:
    """Escala RGBA con Lanczos sin halos oscuros en los bordes transparentes."""
    image = image.convert("RGBA")
    pixels = np.asarray(image, dtype=np.float32) / 255.0
    rgb = pixels[..., :3]
    alpha = pixels[..., 3:4]

    premultiplied = rgb * alpha
    prem_image = Image.fromarray(
        np.clip(premultiplied * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB"
    )
    alpha_image = Image.fromarray(
        np.clip(alpha[..., 0] * 255.0 + 0.5, 0, 255).astype(np.uint8), "L"
    )

    prem_image = prem_image.resize((size, size), LANCZOS)
    alpha_image = alpha_image.resize((size, size), LANCZOS)

    if unsharp is not None:
        radius, percent, threshold = unsharp
        prem_image = prem_image.filter(
            ImageFilter.UnsharpMask(radius=radius, percent=percent, threshold=threshold)
        )

    prem = np.asarray(prem_image, dtype=np.float32) / 255.0
    alpha_resized = np.asarray(alpha_image, dtype=np.float32) / 255.0

    rgb_out = np.zeros_like(prem)
    opaque = alpha_resized > 1e-6
    rgb_out[opaque] = prem[opaque] / alpha_resized[opaque][:, None]

    result = np.dstack([np.clip(rgb_out, 0.0, 1.0), alpha_resized])
    return Image.fromarray(
        np.clip(result * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGBA"
    )


def build_hq_master(bust: Image.Image) -> dict[int, Image.Image]:
    master = upscale_rgba_lanczos(bust, MASTER_SIZE, unsharp=SHARP_MASTER)
    return {
        1024: master,
        512: master.resize((512, 512), LANCZOS),
    }


def make_hq_contact_sheet(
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
        base.draw_checkerboard(sheet)
    elif background is not None:
        ImageDraw.Draw(sheet).rectangle(
            [0, 0, sheet.width - 1, sheet.height - 1], fill=background
        )

    font = base.load_font(15)
    draw = ImageDraw.Draw(sheet)

    for index, entry in enumerate(entries):
        icon_path = entry["outputs"][icon_key]["512"]
        icon = Image.open(base.PROJECT_ROOT / icon_path).convert("RGBA")
        icon.thumbnail((cell - 24, cell - 24), LANCZOS)

        x = (index % columns) * cell
        y = (index // columns) * (cell + header)
        sheet.alpha_composite(
            icon,
            (x + (cell - icon.width) // 2, y + header + (cell - icon.height) // 2),
        )
        draw.text((x + 6, y + 6), entry["display_name"], fill=label_color, font=font)

    sheet.convert("RGB").save(output_path, optimize=True)


def make_comparison_sheet(
    entries: list[dict],
    output_path: Path,
    character_ids: tuple[str, ...],
) -> None:
    """Comparativa lado a lado del pack pixel-art y el HQ suavizado."""
    by_id = {entry["id"]: entry for entry in entries}
    selected = [by_id[character_id] for character_id in character_ids if character_id in by_id]
    if not selected:
        return

    cell = 300
    header = 34
    columns = len(selected)
    sheet = Image.new("RGBA", (columns * cell, 2 * (cell + header)), (245, 242, 236, 255))
    draw = ImageDraw.Draw(sheet)
    font = base.load_font(16)

    for column, entry in enumerate(selected):
        for row, (folder, label) in enumerate(
            (("square/512", "Pixel art 512"), ("hq/square/512", "HQ suave 512"))
        ):
            icon = Image.open(
                base.OUTPUT_ROOT / folder / f"{entry['id']}.png"
            ).convert("RGBA")
            icon.thumbnail((cell - 24, cell - 24), LANCZOS)
            x = column * cell
            y = row * (cell + header)
            sheet.alpha_composite(
                icon,
                (x + (cell - icon.width) // 2, y + header + (cell - icon.height) // 2),
            )
            draw.text(
                (x + 6, y + 8),
                f"{entry['display_name']} - {label}",
                fill=(20, 20, 20, 255),
                font=font,
            )

    sheet.convert("RGB").save(output_path, optimize=True)


def write_hq_readme(entries: list[dict], generated_at: str) -> None:
    lines = [
        "# Iconos de personajes para chat - version HQ",
        "",
        f"Generado: `{generated_at}`",
        "",
        "Version de alta resolucion y suavizada de los iconos. Parte del mismo "
        "recorte nativo que el pack principal, sin modificar ningun PNG, `.meta`, "
        "`CharacterSO` ni `NPCSO` original.",
        "",
        "## Contenido",
        "",
        f"- **{len(entries)} personajes** (elenco + comerciantes).",
        "- **1024 / 512 px** por icono.",
        "- `square/`: PNG cuadrado con fondo transparente.",
        "- `circle/`: PNG circular con esquinas transparentes.",
        "- `circle_bg/`: PNG circular con fondo crema `#F4EBDE`.",
        "- `preview_hq/` (carpeta hermana): hojas de contacto para QA visual.",
        "- `preview_hq/compare_pixel_vs_hq_512.png`: comparativa pixel-art vs HQ.",
        "- `manifest.json` / `manifest.csv`: mapa personaje -> archivo.",
        "",
        "## Uso rapido",
        "",
        "- Maxima calidad: `square/1024/<id>.png`",
        "- Avatar circular: `circle/1024/<id>.png`",
        "- Avatar circular con fondo: `circle_bg/1024/<id>.png`",
        "- Version ligera: `512`.",
        "",
        "## Metodo",
        "",
        "- Recorte de cabeza + hombros identico al pack principal.",
        f"- Fuente elenco: `{base.relative(base.FRAMES_ROOT)}`; comerciantes: `{base.relative(base.NPC_SOURCE_ROOT)}`.",
        "- Escalado Lanczos con alpha premultiplicado para evitar halos oscuros.",
        "- Unsharp mask sutil sobre el master 1024: radio 1.5, 150%, umbral 1.",
        "- El 512 se deriva del master 1024 con Lanczos.",
        "- En Unity: `Filter Mode: Bilinear` o `Trilinear` para HQ; `Point` para el pack principal.",
        "- Se evaluo Real-ESRGAN x4plus, pero se descarto porque alteraba detalles "
        "finos (logo de la gorra, ojos). Se priorizo la fidelidad al arte original.",
        "",
        "## Pixel art vs HQ",
        "",
        "Este pack es mas suave y esta pensado para pantallas grandes o avatares "
        "que se muestran a mas de 512 px. Si prefieres el borde nitido del pixel "
        "art, usa el pack principal: `square/512`, `circle/512`, `circle_bg/512`.",
        "",
        "## Regenerar",
        "",
        "```powershell",
        "python Tools/CharacterIcons/generate_character_icons_hq.py",
        "```",
        "",
        "## Personajes",
        "",
        "| Personaje | ID | Frame | Icono cuadrado HQ 1024 |",
        "|---|---|---|---|",
    ]

    for entry in entries:
        lines.append(
            "| {name} | `{id}` | `{frame}.png` | `{icon}` |".format(
                name=entry["display_name"],
                id=entry["id"],
                frame=entry["source_frame"],
                icon=entry["outputs"]["square"]["1024"],
            )
        )

    lines.append("")
    (HQ_ROOT / "README.md").write_text("\n".join(lines), encoding="utf-8")


# ---------------------------------------------------------------------------
# Pipeline
# ---------------------------------------------------------------------------

def main() -> int:
    if not base.FRAMES_ROOT.exists():
        raise SystemExit(f"No existe la carpeta de frames: {base.FRAMES_ROOT}")

    sources = list(base.iter_character_sources())
    if not sources:
        raise SystemExit("No se encontraron personajes con frames PNG ni comerciantes.")

    for shape in HQ_SHAPES:
        for size in HQ_SIZES:
            (HQ_ROOT / shape / str(size)).mkdir(parents=True, exist_ok=True)
    PREVIEW_ROOT.mkdir(parents=True, exist_ok=True)

    masks = {size: base.make_circle_mask(size) for size in HQ_SIZES}
    entries: list[dict] = []
    errors: list[str] = []

    for character_id, frame_name, frame_path in sources:
        if not frame_path.exists():
            errors.append(f"{character_id}: falta {base.relative(frame_path)}")
            continue

        source = Image.open(frame_path).convert("RGBA")
        bust, crop_meta = base.build_bust_canvas(source)
        masters = build_hq_master(bust)

        outputs: dict[str, dict[str, str]] = {shape: {} for shape in HQ_SHAPES}

        for size in HQ_SIZES:
            square = masters[size]
            mask = masks[size]
            circle = base.make_circle(square, mask)
            circle_bg = base.make_circle_bg(square, mask)

            for shape, image in (
                ("square", square),
                ("circle", circle),
                ("circle_bg", circle_bg),
            ):
                out_path = HQ_ROOT / shape / str(size) / f"{character_id}.png"
                image.save(out_path, optimize=True)
                outputs[shape][str(size)] = base.relative(out_path)

        entries.append(
            {
                "id": character_id,
                "display_name": base.read_display_name(character_id),
                "source_frame": frame_name,
                "source_path": base.relative(frame_path),
                "crop": crop_meta,
                "outputs": outputs,
            }
        )

    if errors:
        raise SystemExit("Errores:\n" + "\n".join(errors))

    generated_at = datetime.now(timezone.utc).replace(microsecond=0).isoformat()

    manifest = {
        "generated_at": generated_at,
        "generator": "Tools/CharacterIcons/generate_character_icons_hq.py",
        "source_root": base.relative(base.FRAMES_ROOT),
        "extra_source_root": base.relative(base.NPC_SOURCE_ROOT),
        "output_root": base.relative(HQ_ROOT),
        "character_count": len(entries),
        "sizes": list(HQ_SIZES),
        "shapes": list(HQ_SHAPES),
        "frame_overrides": base.FRAME_OVERRIDES,
        "circle_background": "#F4EBDE",
        "method": {
            "resampling": "Lanczos",
            "alpha": "premultiplied",
            "master_size": MASTER_SIZE,
            "unsharp": {
                "radius": SHARP_MASTER[0],
                "percent": SHARP_MASTER[1],
                "threshold": SHARP_MASTER[2],
            },
            "downscale_512": "Lanczos from 1024 master",
            "ai_upscaler": "discarded: Real-ESRGAN x4plus altered fine details",
        },
        "crop": {
            "bust_fraction": base.BUST_FRACTION,
            "padding_fraction": base.PADDING_FRACTION,
            "head_region_fraction": base.HEAD_REGION_FRACTION,
        },
        "characters": entries,
    }
    (HQ_ROOT / "manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )

    with (HQ_ROOT / "manifest.csv").open("w", newline="", encoding="utf-8-sig") as handle:
        writer = csv.writer(handle)
        writer.writerow(
            [
                "id",
                "display_name",
                "source_frame",
                "source_path",
                "square_1024",
                "square_512",
                "circle_1024",
                "circle_512",
                "circle_bg_1024",
                "circle_bg_512",
            ]
        )
        for entry in entries:
            writer.writerow(
                [
                    entry["id"],
                    entry["display_name"],
                    entry["source_frame"],
                    entry["source_path"],
                    entry["outputs"]["square"]["1024"],
                    entry["outputs"]["square"]["512"],
                    entry["outputs"]["circle"]["1024"],
                    entry["outputs"]["circle"]["512"],
                    entry["outputs"]["circle_bg"]["1024"],
                    entry["outputs"]["circle_bg"]["512"],
                ]
            )

    make_hq_contact_sheet(
        entries,
        PREVIEW_ROOT / "contact_sheet_square_light.png",
        icon_key="square",
        background=(245, 242, 236, 255),
        label_color=(20, 20, 20, 255),
    )
    make_hq_contact_sheet(
        entries,
        PREVIEW_ROOT / "contact_sheet_square_dark.png",
        icon_key="square",
        background=(27, 27, 31, 255),
        label_color=(255, 255, 255, 255),
    )
    make_hq_contact_sheet(
        entries,
        PREVIEW_ROOT / "contact_sheet_circle.png",
        icon_key="circle",
        background=None,
        label_color=(20, 20, 20, 255),
        checkerboard=True,
    )
    make_hq_contact_sheet(
        entries,
        PREVIEW_ROOT / "contact_sheet_circle_bg.png",
        icon_key="circle_bg",
        background=(232, 228, 220, 255),
        label_color=(20, 20, 20, 255),
    )
    make_comparison_sheet(
        entries,
        PREVIEW_ROOT / "compare_pixel_vs_hq_512.png",
        ("alex", "andrea", "zack", "nikol", "camilo", "carlos"),
    )

    write_hq_readme(entries, generated_at)

    expected_files = len(entries) * len(HQ_SHAPES) * len(HQ_SIZES)
    actual_files = sum(
        1
        for shape in HQ_SHAPES
        for size in HQ_SIZES
        for _ in (HQ_ROOT / shape / str(size)).glob("*.png")
    )
    if actual_files != expected_files:
        raise SystemExit(f"Archivos esperados: {expected_files}; encontrados: {actual_files}")

    for entry in entries:
        for shape in HQ_SHAPES:
            for size in HQ_SIZES:
                path = base.PROJECT_ROOT / entry["outputs"][shape][str(size)]
                with Image.open(path) as image:
                    if image.size != (size, size):
                        raise SystemExit(f"Tamano incorrecto: {base.relative(path)} -> {image.size}")
                    if image.mode != "RGBA":
                        raise SystemExit(f"Modo incorrecto: {base.relative(path)} -> {image.mode}")
                    bbox = image.getchannel("A").getbbox()
                    if bbox is None:
                        raise SystemExit(f"Icono vacio: {base.relative(path)}")
                    if shape == "square":
                        if bbox[0] <= 0 or bbox[1] <= 0 or bbox[2] >= size:
                            raise SystemExit(
                                f"El icono toca el borde superior/lateral: {base.relative(path)}"
                            )

    total_bytes = sum(
        path.stat().st_size
        for shape in HQ_SHAPES
        for size in HQ_SIZES
        for path in (HQ_ROOT / shape / str(size)).glob("*.png")
    )
    print(f"OK: {len(entries)} personajes")
    print(f"OK: {actual_files} PNG ({len(HQ_SHAPES)} variantes x {len(HQ_SIZES)} tamanos)")
    print(f"OK: {total_bytes / (1024 * 1024):.1f} MB de PNG")
    print(f"OK: {base.relative(HQ_ROOT / 'manifest.json')}")
    print(f"OK: {base.relative(PREVIEW_ROOT / 'contact_sheet_square_light.png')}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
