#!/usr/bin/env python3
"""
r33_time_variants.py — Herramienta de variantes horarias R33 / R21 por gradación cromática pura.

Dado un PNG base de fachada, genera las 5 variantes horarias:
  - <base>_dawn.png        (05:00 - 08:30, atmósfera fresca matutina, sombras lavanda, realce este)
  - <base>_sunset.png      (18:00 - 20:30, puesta de sol dorada del Elqui, tonos ámbar/terracota)
  - <base>_night_lit.png   (20:30 - 23:30, índigo/pizarra lunar + ventanas cálidas 2400K)
  - <base>_night_unlit.png (20:30 - 05:00, índigo/pizarra lunar + ventanas en penumbra azulada)
  - <base>_closed.png      (23:30 - 05:00, penumbra cerrada con postigos cálidos sobre vidrio)

Reglas estrictas (AGENTS.md R33, R21, Reglas 7 y 9):
  - NUNCA altera geometría, dimensiones ni canal alfa (alfa bit-idéntico al base).
  - NUNCA sobrescribe archivos existentes salvo --overwrite explícito.
  - SIEMPRE rechaza rutas de patrimonio protegido (Memorial Gabriela Mistral, Torre Bauer y
    Lotes de comida 01-08), incluso con --overwrite.
"""

from __future__ import annotations

import argparse
import os
import re
import shutil
import sys
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

import numpy as np
from PIL import Image


VARIANT_SUFFIXES: Tuple[str, ...] = (
    "_dawn",
    "_sunset",
    "_night_lit",
    "_night_unlit",
    "_closed",
)

# Tokens de patrimonio monumental inmutable (AGENTS.md — Blindaje Patrimonial Inmutable)
PROTECTED_PATH_TOKENS: Tuple[str, ...] = (
    "monumento_mistral",
    "memorial_rostro_mistral",
    "memorial_mistral",
    "torre_bauer",
)

# Inventario blindado Lotes 01 a 08 de alimentos (AGENTS.md Regla 7)
PROTECTED_FOOD_STEMS: frozenset[str] = frozenset(
    {
        # Lote 01 (Platos Preparados)
        "44_frenchfries",
        "45_frenchfries_dish",
        "95_steak",
        "96_steak_dish",
        "97_sushi",
        "98_sushi_dish",
        "rec_leche_asada",
        "rec_mote_huesillos",
        "ing_flour_con_polvo",
        # Lote 02 (Ingredientes Rediseñados)
        "ing_aji_chileno",
        "ing_cebolla",
        "ing_chimichurri",
        "ing_choclo",
        "ing_huesillo",
        "ing_mote",
        "ing_palta",
        "ing_porotos",
        "ing_tomate",
        "ing_vienesa",
        # Lote 03 (Preparaciones Aprobadas)
        "ing_cebolla_picada",
        "ing_choclo_desgranado",
        "ing_huevo_frito",
        "ing_masa_amasada",
        "ing_palta_molida",
        "ing_pollo_desmenuzado",
        "ing_tomate_picado",
        "ing_vacuno_asado",
        # Lote 04 (Condimentos & Aderezos)
        "ing_mayonesa",
        "ing_mostaza",
        "ing_chimichurri_frasco",
        "ing_aceite_oliva",
        "ing_aji_polvo",
        "ing_merken",
        "ing_oregano",
        "ing_pimienta",
        "ing_sal",
        "ing_salsa_tomate",
        # Lote 05 (Frutas Rediseñadas)
        "apple_red",
        "banana",
        "blueberry",
        "cherry",
        "lemon",
        "mandarin",
        "peach",
        "pineapple",
        "strawberry",
        "watermelon",
        # Lote 06 (Rescate de Estados I)
        "ing_choclo_entero",
        "ing_lettuce_cosechada",
        "ing_lettuce_lavada",
        "ing_palta_congelada",
        "ing_palta_cortada",
        "ing_palta_entera",
        "ing_palta_lavada",
        "ing_tomate_entero",
        "ing_tomate_lavado",
        "ing_zapallo",
        # Lote 07 (Rescate de Estados II)
        "ing_cebolla_asada",
        "ing_cebolla_congelada",
        "ing_cebolla_frita",
        "ing_cebolla_lavada",
        "ing_choclo_cocido",
        "ing_choclo_congelado",
        "ing_choclo_lavado",
        # Lote 08 (Familia de la Papa)
        "ing_papa_entera",
        "ing_papa_lavada",
        "ing_papa_congelada",
        "ing_papa_cocida",
        "ing_papa_frita",
        "ing_papa_pelada",
        "ing_papa_cortada",
        "ing_papa_asada",
    }
)

_KNOWN_STRIP_SUFFIXES: Tuple[str, ...] = (
    "_night_unlit",
    "_night_lit",
    "_closed_lit",
    "_sunset",
    "_closed",
    "_night",
    "_dawn",
)


class ProtectedAssetError(PermissionError):
    """Se lanza cuando una ruta de entrada o salida corresponde a patrimonio protegido."""


class OutputExistsError(FileExistsError):
    """Se lanza cuando un archivo destino ya existe y no se pasó --overwrite."""


def _normalize_stem(path: Path) -> str:
    stem = path.stem.lower()
    for suffix in _KNOWN_STRIP_SUFFIXES:
        if stem.endswith(suffix):
            stem = stem[: -len(suffix)]
            break
    return stem


def is_protected_path(path: Path | str) -> Tuple[bool, str]:
    """
    Evalúa si una ruta corresponde a patrimonio protegido en AGENTS.md:
      - Memorial Gabriela Mistral v5
      - Torre Bauer v4
      - Lotes de comida 01-08
    Retorna (es_protegido, motivo).
    """
    p = Path(path)
    norm_full = str(p).replace("\\", "/").lower()

    for token in PROTECTED_PATH_TOKENS:
        if token in norm_full:
            return True, f"Patrimonio monumental protegido (coincidencia: '{token}'): {p}"

    base_stem = _normalize_stem(p)
    if base_stem in PROTECTED_FOOD_STEMS:
        return True, f"Patrimonio culinario protegido Lotes 01-08 (stem: '{base_stem}'): {p}"

    # Protege también cualquier archivo bajo directorios de Lotes de comida consolidados
    if re.search(r"villa_del_chef_comida_lotes", norm_full):
        return True, f"Ruta dentro de paquete protegido de Lotes de comida 01-08: {p}"

    return False, ""


def assert_not_protected(path: Path | str) -> None:
    protected, reason = is_protected_path(path)
    if protected:
        raise ProtectedAssetError(reason)


def find_repo_root(start: Path) -> Path:
    """Busca la raíz del proyecto Unity (donde existe Assets/_Projet)."""
    current = start.resolve()
    for candidate in (current, *current.parents):
        if (candidate / "Assets" / "_Projet").is_dir():
            return candidate
    return Path.cwd().resolve()


def load_window_mask(mask_path: Path, expected_size: Tuple[int, int], base_alpha: np.ndarray) -> np.ndarray:
    """
    Carga una máscara PNG de ventanas (<base>_mask_windows.png o --mask).
    Acepta máscaras binarias/escala de grises o RGBA donde píxeles luminosos (>127)
    con alfa (>127) indican vidrio de ventana.
    """
    img = Image.open(mask_path).convert("RGBA")
    if img.size != expected_size:
        raise ValueError(
            f"La máscara '{mask_path}' tiene dimensiones {img.size}, "
            f"pero la imagen base mide {expected_size}."
        )
    arr = np.asarray(img, dtype=np.uint8)
    lum = (
        0.299 * arr[..., 0].astype(np.float32)
        + 0.587 * arr[..., 1].astype(np.float32)
        + 0.114 * arr[..., 2].astype(np.float32)
    )
    mask = (arr[..., 3] > 127) & (lum > 127.0) & (base_alpha > 0)
    return mask


def detect_window_mask(rgba: np.ndarray) -> np.ndarray:
    """
    Detecta píxeles de vidrio de ventana (azules/cian claros) sin tocar marcos ni muros.
    """
    rgb = rgba[..., :3].astype(np.float32)
    alpha = rgba[..., 3]
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lum = 0.299 * r + 0.587 * g + 0.114 * b

    is_glass = (
        (alpha > 0)
        & (b >= 105.0)
        & ((b - r) >= 18.0)
        & ((g - r) >= 6.0)
        & (b >= (g - 6.0))
        & (lum >= 75.0)
        & (r <= 195.0)
    )
    return is_glass


def _apply_affine_grade(
    rgba: np.ndarray,
    gains: Tuple[float, float, float],
    offsets: Tuple[float, float, float],
    extra_rgb: Optional[np.ndarray] = None,
) -> np.ndarray:
    """
    Aplica gradación afín por canal estrictamente sobre píxeles con alfa > 0.
    Preserva píxeles transparentes (alfa == 0) y el canal alfa bit-idéntico.
    """
    out = rgba.copy()
    rgb = rgba[..., :3].astype(np.float32)
    alpha = rgba[..., 3]
    opaque = alpha > 0

    graded = np.empty_like(rgb)
    graded[..., 0] = rgb[..., 0] * gains[0] + offsets[0]
    graded[..., 1] = rgb[..., 1] * gains[1] + offsets[1]
    graded[..., 2] = rgb[..., 2] * gains[2] + offsets[2]

    if extra_rgb is not None:
        graded += extra_rgb

    graded_u8 = np.clip(np.rint(graded), 0.0, 255.0).astype(np.uint8)
    out[opaque, :3] = graded_u8[opaque]
    # Canal alfa inmutable
    out[..., 3] = alpha
    return out


def grade_dawn(rgba: np.ndarray) -> np.ndarray:
    """
    R33 Mañana (_dawn, 05:00 - 08:30):
    Atmósfera fresca matutina del valle; sombras sutiles con tono lavanda/azulino
    y realces suaves melocotón/oro pálido desde el este.
    Calibrado sobre fachadas existentes de Vicuña.
    """
    h, w = rgba.shape[:2]
    rgb = rgba[..., :3].astype(np.float32)
    lum_norm = (0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]) / 255.0
    x_norm = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    extra = np.zeros_like(rgb)
    # Realce sutil melocotón/oro desde el este (borde derecho) en zonas iluminadas
    extra[..., 0] = 1.4 * x_norm * lum_norm
    extra[..., 1] = 0.4 * x_norm * lum_norm

    return _apply_affine_grade(
        rgba,
        gains=(0.9495, 0.8925, 0.8800),
        offsets=(13.5, 13.9, 28.5),
        extra_rgb=extra,
    )


def grade_sunset(rgba: np.ndarray) -> np.ndarray:
    """
    R33 Tarde (_sunset, 18:00 - 20:30):
    Puesta de sol dorada del Elqui; tonos cálidos ámbar, terracota y ocre,
    sombras crepusculares cálidas.
    Calibrado sobre fachadas existentes de Vicuña.
    """
    return _apply_affine_grade(
        rgba,
        gains=(1.0470, 0.8304, 0.6621),
        offsets=(14.7, 6.15, 11.15),
    )


def grade_night_unlit(rgba: np.ndarray, window_mask: np.ndarray) -> np.ndarray:
    """
    R33 Noche apagada (_night_unlit, 20:30 - 05:00):
    Tinte nocturno índigo/pizarra con reflejo lunar superior y ventanas en
    penumbra azulada sin parches negros planos.
    Calibrado sobre fachadas existentes de Vicuña.
    """
    h, w = rgba.shape[:2]
    y_norm = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    # Reflejo lunar suave de arriba (+3 B) hacia abajo (-3 B)
    lunar_grad = (1.0 - 2.0 * y_norm)
    extra = np.zeros((h, w, 3), dtype=np.float32)
    extra[..., 1] = 0.8 * lunar_grad
    extra[..., 2] = 3.0 * lunar_grad

    out = _apply_affine_grade(
        rgba,
        gains=(0.3475, 0.4370, 0.6300),
        offsets=(8.35, 10.65, 28.10),
        extra_rgb=extra,
    )

    # En _night_unlit el vidrio queda en penumbra azulada suave (sin negro plano)
    if np.any(window_mask):
        win_rgb = out[window_mask, :3].astype(np.float32)
        win_rgb[:, 0] = np.clip(win_rgb[:, 0] * 0.96, 18.0, 255.0)
        win_rgb[:, 1] = np.clip(win_rgb[:, 1] * 0.97, 26.0, 255.0)
        win_rgb[:, 2] = np.clip(win_rgb[:, 2] * 0.99, 44.0, 255.0)
        out[window_mask, :3] = np.rint(win_rgb).astype(np.uint8)
        out[..., 3] = rgba[..., 3]

    return out


def grade_night_lit(rgba: np.ndarray, window_mask: np.ndarray) -> np.ndarray:
    """
    R33 Noche iluminada (_night_lit, 20:30 - 23:30):
    Mismo tinte nocturno índigo/pizarra lunar + ventanas pintadas con luz cálida
    interior 2400K conservando marcos y variación interna de textura.
    """
    out = grade_night_unlit(rgba, np.zeros(rgba.shape[:2], dtype=bool))

    if np.any(window_mask):
        base_win = rgba[window_mask, :3].astype(np.float32)
        lum = 0.299 * base_win[:, 0] + 0.587 * base_win[:, 1] + 0.114 * base_win[:, 2]
        t = np.clip((lum - 70.0) / 140.0, 0.0, 1.0)

        # Paleta cálida 2400K (media calibrada ~[231, 162, 79]) preservando matices del vidrio
        lit = np.empty_like(base_win)
        lit[:, 0] = 206.0 + 42.0 * t
        lit[:, 1] = 138.0 + 41.0 * t
        lit[:, 2] = 61.0 + 30.0 * t

        out[window_mask, :3] = np.clip(np.rint(lit), 0.0, 255.0).astype(np.uint8)
        out[..., 3] = rgba[..., 3]

    return out


def grade_closed(rgba: np.ndarray, window_mask: np.ndarray) -> np.ndarray:
    """
    R21 Cerrado / Madrugada (_closed, 23:30 - 05:00):
    Gradación de penumbra cerrada sobre la fachada y tinte cálido de postigo
    de madera colonial sobre píxeles de vidrio, conservando marcos, geometría y alfa.
    """
    out = _apply_affine_grade(
        rgba,
        gains=(0.6400, 0.6550, 0.7250),
        offsets=(7.0, 8.0, 14.0),
    )

    if np.any(window_mask):
        base_win = rgba[window_mask, :3].astype(np.float32)
        lum = 0.299 * base_win[:, 0] + 0.587 * base_win[:, 1] + 0.114 * base_win[:, 2]
        t = np.clip((lum - 60.0) / 150.0, 0.0, 1.0)

        # Postigos de madera colonial en penumbra (sin bloques negros planos)
        shutter = np.empty_like(base_win)
        shutter[:, 0] = 86.0 + 34.0 * t
        shutter[:, 1] = 56.0 + 24.0 * t
        shutter[:, 2] = 36.0 + 16.0 * t

        out[window_mask, :3] = np.clip(np.rint(shutter), 0.0, 255.0).astype(np.uint8)
        out[..., 3] = rgba[..., 3]

    return out


def generate_variants_arrays(
    rgba: np.ndarray,
    window_mask: Optional[np.ndarray] = None,
) -> Tuple[Dict[str, np.ndarray], np.ndarray]:
    """
    Genera en memoria las 5 variantes RGBA para una imagen base RGBA (H, W, 4) uint8.
    Retorna (dict[suffix -> ndarray], window_mask_usada).
    """
    if rgba.ndim != 3 or rgba.shape[2] != 4 or rgba.dtype != np.uint8:
        raise ValueError("Se requiere un arreglo RGBA uint8 de forma (H, W, 4).")

    mask = detect_window_mask(rgba) if window_mask is None else (window_mask.astype(bool) & (rgba[..., 3] > 0))

    variants: Dict[str, np.ndarray] = {
        "_dawn": grade_dawn(rgba),
        "_sunset": grade_sunset(rgba),
        "_night_lit": grade_night_lit(rgba, mask),
        "_night_unlit": grade_night_unlit(rgba, mask),
        "_closed": grade_closed(rgba, mask),
    }

    # Invariante duro: dimensiones y canal alfa idénticos
    for suffix, arr in variants.items():
        if arr.shape != rgba.shape:
            raise RuntimeError(f"Invariante roto: {suffix} cambió dimensiones {arr.shape} != {rgba.shape}")
        if not np.array_equal(arr[..., 3], rgba[..., 3]):
            raise RuntimeError(f"Invariante roto: {suffix} alteró el canal alfa.")

    return variants, mask


def resolve_mask_path(input_path: Path, explicit_mask: Optional[Path]) -> Optional[Path]:
    if explicit_mask is not None:
        return explicit_mask
    candidate = input_path.with_name(f"{input_path.stem}_mask_windows.png")
    if candidate.is_file():
        return candidate
    return None


def process_facade(
    input_path: Path,
    out_dir: Optional[Path] = None,
    mask_path: Optional[Path] = None,
    dry_run: bool = False,
    overwrite: bool = False,
    also_resources: bool = False,
    resources_dir: Optional[Path] = None,
) -> Dict[str, object]:
    """
    Ejecuta el pipeline completo para un PNG base de fachada.
    """
    in_path = Path(input_path)
    # 1. Protecciones patrimoniales SIEMPRE activas (ni siquiera --overwrite las desactiva)
    assert_not_protected(in_path)

    if not in_path.is_file():
        raise FileNotFoundError(f"No existe la imagen de entrada: {in_path}")

    target_dir = Path(out_dir) if out_dir is not None else in_path.parent
    stem = in_path.stem

    planned_outputs: Dict[str, Path] = {
        suffix: target_dir / f"{stem}{suffix}.png" for suffix in VARIANT_SUFFIXES
    }

    res_outputs: Dict[str, Path] = {}
    if also_resources:
        res_dir = (
            Path(resources_dir)
            if resources_dir is not None
            else find_repo_root(in_path) / "Assets" / "_Projet" / "Resources" / "Decorations"
        )
        res_outputs = {
            suffix: res_dir / f"{stem}{suffix}.png" for suffix in VARIANT_SUFFIXES
        }

    # Validar protecciones en TODAS las rutas destino
    all_targets: List[Path] = list(planned_outputs.values()) + list(res_outputs.values())
    for dest in all_targets:
        assert_not_protected(dest)

    # Validar no sobrescritura si no se pidió --overwrite
    if not overwrite:
        existing = [str(p) for p in all_targets if p.exists()]
        if existing:
            raise OutputExistsError(
                "Se rechaza sobrescribir archivos existentes (use --overwrite para permitirlo):\n  - "
                + "\n  - ".join(existing)
            )

    base_img = Image.open(in_path).convert("RGBA")
    rgba = np.asarray(base_img, dtype=np.uint8)

    resolved_mask = resolve_mask_path(in_path, Path(mask_path) if mask_path else None)
    win_mask: Optional[np.ndarray] = None
    mask_source = "auto_blue_cyan"
    if resolved_mask is not None:
        win_mask = load_window_mask(resolved_mask, base_img.size, rgba[..., 3])
        mask_source = str(resolved_mask)

    variants, used_mask = generate_variants_arrays(rgba, win_mask)

    written_files: List[Path] = []
    if not dry_run:
        target_dir.mkdir(parents=True, exist_ok=True)
        for suffix, arr in variants.items():
            dest = planned_outputs[suffix]
            Image.fromarray(arr, mode="RGBA").save(dest, format="PNG")
            written_files.append(dest)

        if also_resources:
            res_dir = next(iter(res_outputs.values())).parent
            res_dir.mkdir(parents=True, exist_ok=True)
            for suffix, res_dest in res_outputs.items():
                shutil.copy2(planned_outputs[suffix], res_dest)
                written_files.append(res_dest)

    return {
        "input": str(in_path),
        "size": base_img.size,
        "opaque_pixels": int((rgba[..., 3] > 0).sum()),
        "window_pixels": int(used_mask.sum()),
        "mask_source": mask_source,
        "dry_run": dry_run,
        "planned_outputs": {k: str(v) for k, v in planned_outputs.items()},
        "resources_outputs": {k: str(v) for k, v in res_outputs.items()},
        "written_files": [str(p) for p in written_files],
    }


def build_arg_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        prog="r33_time_variants.py",
        description="Genera variantes horarias R33/R21 por gradación cromática pura sin alterar geometría ni alfa.",
    )
    parser.add_argument(
        "--in",
        dest="input_path",
        required=True,
        help="Ruta al PNG base de fachada.",
    )
    parser.add_argument(
        "--out-dir",
        dest="out_dir",
        default=None,
        help="Carpeta de salida (por defecto la misma carpeta que --in).",
    )
    parser.add_argument(
        "--mask",
        dest="mask_path",
        default=None,
        help="PNG de máscara de ventanas opcional (si se omite busca <base>_mask_windows.png o detecta vidrio azul/cian).",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="Simula la ejecución y valida protecciones sin escribir archivos.",
    )
    parser.add_argument(
        "--also-resources",
        action="store_true",
        help="Copia también las variantes generadas a Assets/_Projet/Resources/Decorations.",
    )
    parser.add_argument(
        "--resources-dir",
        dest="resources_dir",
        default=None,
        help="Override opcional de carpeta Resources/Decorations para --also-resources (útil en tests).",
    )
    parser.add_argument(
        "--overwrite",
        action="store_true",
        help="Permite sobrescribir archivos existentes (NUNCA aplica a patrimonio protegido).",
    )
    return parser


def main(argv: Optional[Sequence[str]] = None) -> int:
    parser = build_arg_parser()
    args = parser.parse_args(argv)

    try:
        result = process_facade(
            input_path=Path(args.input_path),
            out_dir=Path(args.out_dir) if args.out_dir else None,
            mask_path=Path(args.mask_path) if args.mask_path else None,
            dry_run=args.dry_run,
            overwrite=args.overwrite,
            also_resources=args.also_resources,
            resources_dir=Path(args.resources_dir) if args.resources_dir else None,
        )
    except ProtectedAssetError as exc:
        print(f"[BLOQUEADO - PATRIMONIO PROTEGIDO] {exc}", file=sys.stderr)
        return 2
    except OutputExistsError as exc:
        print(f"[RECHAZADO - ARCHIVO EXISTENTE] {exc}", file=sys.stderr)
        return 3
    except (FileNotFoundError, ValueError) as exc:
        print(f"[ERROR] {exc}", file=sys.stderr)
        return 1

    mode_label = "DRY-RUN" if result["dry_run"] else "GENERADO"
    print(
        f"[{mode_label}] {result['input']} | size={result['size']} | "
        f"opaque={result['opaque_pixels']} | windows={result['window_pixels']} ({result['mask_source']})"
    )
    for suffix, out_path in result["planned_outputs"].items():
        print(f"  {suffix:12s} -> {out_path}")
    for suffix, res_path in result["resources_outputs"].items():
        print(f"  [Resources] {suffix:12s} -> {res_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
