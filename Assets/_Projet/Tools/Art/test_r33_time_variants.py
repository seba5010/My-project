"""
Tests unitarios e integración para Assets/_Projet/Tools/Art/r33_time_variants.py.
Ejecutar con: pytest Assets/_Projet/Tools/Art/test_r33_time_variants.py
"""

from __future__ import annotations

from pathlib import Path
from typing import Tuple

import numpy as np
import pytest
from PIL import Image

import r33_time_variants as r33


def _make_synthetic_facade(size: Tuple[int, int] = (32, 40)) -> np.ndarray:
    """
    Crea una fachada sintética RGBA con:
      - Borde transparente (alpha = 0)
      - Muro de adobe crema cálido
      - Techo terracota
      - Ventana con marco de madera marrón + vidrio azul/cian claro
    """
    w, h = size
    arr = np.zeros((h, w, 4), dtype=np.uint8)

    # Silueta del edificio (deja borde transparente de 2 px arriba y a los lados)
    arr[4:h, 2 : w - 2] = [210, 195, 168, 255]  # muro adobe
    arr[4:12, 2 : w - 2] = [165, 82, 58, 255]  # techo tejas

    # Marco de madera de la ventana (16..28, 10..22)
    arr[16:28, 10:22] = [92, 60, 38, 255]
    # Vidrio azul/cian claro dentro del marco (18..26, 12..20)
    arr[18:26, 12:20] = [108, 152, 186, 255]
    # Travesaño central de madera (debe conservarse intacto como marco)
    arr[22, 12:20] = [92, 60, 38, 255]
    arr[18:26, 16] = [92, 60, 38, 255]

    return arr


def _save_rgba(path: Path, arr: np.ndarray) -> Path:
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(arr, mode="RGBA").save(path, format="PNG")
    return path


def test_variants_preserve_dimensions_alpha_and_grading(tmp_path: Path) -> None:
    base_arr = _make_synthetic_facade()
    base_path = _save_rgba(tmp_path / "facade_demo.png", base_arr)
    out_dir = tmp_path / "out"

    rc = r33.main(["--in", str(base_path), "--out-dir", str(out_dir)])
    assert rc == 0

    for suffix in r33.VARIANT_SUFFIXES:
        out_path = out_dir / f"facade_demo{suffix}.png"
        assert out_path.is_file(), f"Falta variante {suffix}"
        out_arr = np.asarray(Image.open(out_path).convert("RGBA"), dtype=np.uint8)
        assert out_arr.shape == base_arr.shape, f"Dimensiones alteradas en {suffix}"
        assert np.array_equal(out_arr[..., 3], base_arr[..., 3]), f"Alfa alterado en {suffix}"

        # Píxeles transparentes intactos
        transp = base_arr[..., 3] == 0
        assert np.array_equal(out_arr[transp], base_arr[transp])

    # Verificar iluminación 2400K en vidrio y preservación de marcos en _night_lit
    nl = np.asarray(Image.open(out_dir / "facade_demo_night_lit.png").convert("RGBA"), dtype=np.uint8)
    nu = np.asarray(Image.open(out_dir / "facade_demo_night_unlit.png").convert("RGBA"), dtype=np.uint8)

    glass_pixel_nl = nl[19, 13, :3]  # vidrio
    frame_pixel_nl = nl[22, 13, :3]  # travesaño de madera
    glass_pixel_nu = nu[19, 13, :3]  # vidrio apagado

    # Vidrio encendido: luz cálida 2400K (R > G > B y brillante)
    assert glass_pixel_nl[0] > 200
    assert glass_pixel_nl[0] > glass_pixel_nl[1] > glass_pixel_nl[2]

    # Marco de madera: NO se pinta de amarillo cálido (mantiene tinte nocturno frío)
    assert frame_pixel_nl[0] < 80
    assert frame_pixel_nl[2] >= frame_pixel_nl[0]

    # Vidrio apagado: penumbra azulada (B > R y nunca negro plano [0,0,0])
    assert glass_pixel_nu[2] > glass_pixel_nu[0]
    assert int(glass_pixel_nu.sum()) > 100


def test_explicit_and_auto_window_mask(tmp_path: Path) -> None:
    base_arr = _make_synthetic_facade()
    base_path = _save_rgba(tmp_path / "facade_masked.png", base_arr)

    # Máscara explícita que ilumina un cuadrado concreto sobre el muro (6..10, 4..8)
    mask_arr = np.zeros_like(base_arr)
    mask_arr[6:10, 4:8] = [255, 255, 255, 255]
    mask_path = _save_rgba(tmp_path / "facade_masked_mask_windows.png", mask_arr)

    out_dir = tmp_path / "out_auto"
    rc = r33.main(["--in", str(base_path), "--out-dir", str(out_dir)])
    assert rc == 0

    nl = np.asarray(Image.open(out_dir / "facade_masked_night_lit.png").convert("RGBA"), dtype=np.uint8)
    # Píxel dentro de la máscara -> 2400K
    assert nl[7, 5, 0] > 200 and nl[7, 5, 0] > nl[7, 5, 2]
    # Vidrio original fuera de la máscara -> NO iluminado porque mandó la máscara
    assert nl[19, 13, 0] < 100

    # Máscara con dimensiones erróneas debe fallar
    bad_mask = _save_rgba(tmp_path / "bad_mask.png", np.zeros((10, 10, 4), dtype=np.uint8))
    rc_bad = r33.main(["--in", str(base_path), "--out-dir", str(tmp_path / "out_bad"), "--mask", str(bad_mask)])
    assert rc_bad == 1


def test_dry_run_writes_nothing(tmp_path: Path) -> None:
    base_path = _save_rgba(tmp_path / "facade_dry.png", _make_synthetic_facade())
    out_dir = tmp_path / "dry_out"

    rc = r33.main(["--in", str(base_path), "--out-dir", str(out_dir), "--dry-run"])
    assert rc == 0
    assert not out_dir.exists()


def test_refuses_overwrite_without_flag_and_allows_with_flag(tmp_path: Path) -> None:
    base_path = _save_rgba(tmp_path / "facade_ow.png", _make_synthetic_facade())
    out_dir = tmp_path / "out_ow"

    assert r33.main(["--in", str(base_path), "--out-dir", str(out_dir)]) == 0
    # Segundo intento sin --overwrite debe rechazar (exit code 3)
    assert r33.main(["--in", str(base_path), "--out-dir", str(out_dir)]) == 3
    # Con --overwrite debe permitir en archivo NO protegido
    assert r33.main(["--in", str(base_path), "--out-dir", str(out_dir), "--overwrite"]) == 0


def test_also_resources_copies_all_variants(tmp_path: Path) -> None:
    base_path = _save_rgba(tmp_path / "facade_res.png", _make_synthetic_facade())
    out_dir = tmp_path / "art_out"
    res_dir = tmp_path / "resources_decorations"

    rc = r33.main(
        [
            "--in",
            str(base_path),
            "--out-dir",
            str(out_dir),
            "--also-resources",
            "--resources-dir",
            str(res_dir),
        ]
    )
    assert rc == 0
    for suffix in r33.VARIANT_SUFFIXES:
        assert (out_dir / f"facade_res{suffix}.png").is_file()
        assert (res_dir / f"facade_res{suffix}.png").is_file()


@pytest.mark.parametrize(
    "protected_name",
    [
        "decor_monumento_mistral.png",
        "cand_memorial_rostro_mistral_v5.png",
        "decor_torre_bauer.png",
        "cand_torre_bauer_almenada_v4.png",
        "44_frenchfries.png",
        "rec_leche_asada.png",
        "ing_palta.png",
        "ing_masa_amasada.png",
        "ing_chimichurri_frasco.png",
        "apple_red.png",
        "ing_lettuce_lavada.png",
        "ing_cebolla_asada.png",
        "ing_papa_frita.png",
        "ing_papa_asada.png",
    ],
)
def test_protected_assets_always_refused_even_with_overwrite(tmp_path: Path, protected_name: str) -> None:
    # Incluso con --overwrite y aunque el archivo exista en tmp_path, DEBE negarse (exit code 2)
    fake_protected = _save_rgba(tmp_path / protected_name, _make_synthetic_facade())
    out_dir = tmp_path / "should_not_write"

    rc = r33.main(["--in", str(fake_protected), "--out-dir", str(out_dir), "--overwrite"])
    assert rc == 2
    assert not out_dir.exists()

    with pytest.raises(r33.ProtectedAssetError):
        r33.process_facade(fake_protected, out_dir=out_dir, overwrite=True)
