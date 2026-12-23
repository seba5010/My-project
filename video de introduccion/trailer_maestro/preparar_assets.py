"""Prepara el material del trailer maestro desde el arte real del juego.

Ejecutar con el python del motor:
  ../motor_video/.venv/Scripts/python.exe preparar_assets.py
No modifica nada de Assets/: solo lee y copia/escala a trailer_maestro/assets/.
"""
import shutil
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
VID = HERE.parent
ART = VID.parent / "Assets" / "_Projet" / "Art"
GEN = VID.parent / "Assets" / "_Projet" / "Generated" / "CharacterSprites"
OUT = HERE / "assets"
FF = Path("C:/Users/seba5/AppData/Local/Microsoft/WinGet/Packages/Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe/ffmpeg-9.1-full_build/bin/ffmpeg.exe")
SRC_VIDEO = VID / "videos de referencia" / "trailer.mp4"

CAST = [  # carpeta saludo_v2, carpeta Friends, nombre en pantalla
    ("alex", "alex", "Alex"), ("amaro", "amaro", "Amaro"), ("andrea", "andrea", "Andrea"),
    ("andres_arica", "andres_arica", "Andrés Arica"), ("bastian", "bastian", "Bastian"),
    ("belial", "belial", "Belial"), ("benja_bacaba", "benja bacaba", "Benja Bacaba"),
    ("camilo", "camilo", "Camilo"), ("carlos", "carlos", "Carlos"), ("conny", "conny", "Conny"),
    ("dafne", "dafne", "Dafne"), ("dana", "dana", "Dana"), ("diego_serena", "diego serena", "Diego Serena"),
    ("diego_vallenar", "diego_vallenar", "Diego Vallenar"), ("duvan", "duvan", "Duvan"),
    ("erin", "erin", "Erin"), ("jorge", "jorge", "Jorge"), ("juan", "juan", "Juan"),
    ("mario", "mario", "Mario"), ("maty_hermano", "maty_hermano", "Maty"),
    ("mauricio", "mauricio", "Mauricio"), ("millaray", "millaray", "Millaray"), ("nico", "nico", "Nico"),
    ("nikol", "nikol", "Nikol"), ("rafa", "rafa", "Rafa"), ("seba", "seba", "Seba"),
    ("sebas", "sebas", "Sebas"), ("tori", "tori", "Tori"), ("zack", "zack", "Zack"),
]

DISHES = ["rec_completo_italiano", "rec_empanada_pino", "rec_cazuela", "rec_pastel_choclo",
          "rec_sopaipillas_pasadas", "rec_mote_huesillos", "rec_humitas", "rec_pan_amasado",
          "rec_asado_parrillero", "rec_paila_marina", "rec_charquican", "rec_leche_asada"]

# (salida, inicio, fin, recorte x0,y0,x1,y1 en fraccion)
GAME = (0.08, 0.0, 0.92, 0.84)
CLIPS = [
    ("c_empty", 44.6, 47.6, GAME), ("c_order", 48.2, 52.0, GAME),
    ("c_kitchen", 64.4, 68.2, GAME), ("c_cook", 75.0, 79.2, GAME),
    ("c_panlisto", 83.6, 86.6, GAME), ("c_serve", 86.8, 90.4, GAME),
    ("c_rush1", 102.8, 107.4, GAME), ("c_rush2", 115.4, 119.8, GAME),
    ("c_milagros", 108.4, 111.6, (0.08, 0.04, 0.92, 0.88)),
    ("c_select", 12.0, 16.4, (0.08, 0.0, 0.92, 0.84)),
    ("c_street1", 160.0, 164.0, (0.08, 0.0, 0.92, 0.84)),
    ("c_street2", 168.0, 172.0, (0.08, 0.0, 0.92, 0.84)),
    ("c_plaza", 174.6, 178.6, (0.08, 0.0, 0.92, 0.84)),
    ("c_nico", 148.6, 152.0, (0.13, 0.10, 0.87, 0.84)),
    ("c_collar", 152.6, 156.2, (0.13, 0.10, 0.87, 0.84)),
]


def nearest(src: Path, dst: Path, scale: int):
    im = Image.open(src).convert("RGBA")
    im = im.crop(im.getbbox()) if im.getbbox() else im
    im.resize((im.width * scale, im.height * scale), Image.NEAREST).save(dst)


def chibi(sheet: Path, row: int, col: int, dst: Path, scale: int = 4):
    s = Image.open(sheet).convert("RGBA")
    c = s.crop((col * 128, row * 128, col * 128 + 128, row * 128 + 128))
    c.resize((128 * scale, 128 * scale), Image.NEAREST).save(dst)


def main():
    for d in ["cast", "chibi", "food", "farm", "furn", "ui", "art", "clips", "audio", "fonts"]:
        (OUT / d).mkdir(parents=True, exist_ok=True)

    # Elenco: saludos v2 (5 cuadros) + chibi de frente y celebrando
    for key, folder, _ in CAST:
        src = VID / "personajes_saludo_v2" / key
        dst = OUT / "cast" / key
        dst.mkdir(exist_ok=True)
        for i in range(1, 6):
            im = Image.open(src / f"saludo_0{i}.png").convert("RGBA")
            # misma caja para los 5 cuadros: alto 900 px
            sc = 900 / im.height
            im.resize((round(im.width * sc), 900), Image.LANCZOS).save(dst / f"s{i}.png")
        # hojas normalizadas 4x16 (fila 0 de frente, 14 con plato, 15 celebrando)
        sheet = GEN / key / "movimientos_rnormal_reconstructed.png"
        chibi(sheet, 0, 0, OUT / "chibi" / f"{key}_front.png")
        # carlos col 0 viene con un cuerpo duplicado en la hoja; alex col 0-1 estan de espalda
        chibi(sheet, 15, {"carlos": 1, "alex": 3}.get(key, 0), OUT / "chibi" / f"{key}_cheer.png")
    chef = GEN / "seba" / "movimientos_rnchef_reconstructed.png"
    chibi(chef, 0, 0, OUT / "chibi" / "chef_front.png")
    chibi(chef, 14, 0, OUT / "chibi" / "chef_plate.png")
    chibi(chef, 15, 0, OUT / "chibi" / "chef_cheer.png")

    # Comida (64x64 -> x6, sin suavizar)
    for d in DISHES:
        nearest(ART / "Food" / "InUse" / "PreparedDishes" / f"{d}.png", OUT / "food" / f"{d}.png", 6)
    nearest(ART / "Food" / "InUse" / "Ingredients" / "ing_tomate.png", OUT / "farm" / "tomate.png", 6)

    # Huerto
    for n in ["crop_plot", "crop_stage_seed", "crop_stage_sprout", "crop_stage_growing", "crop_stage_flowering"]:
        nearest(ART / "Exterior" / "Crops" / f"{n}.png", OUT / "farm" / f"{n}.png", 8)

    # Muebles
    F = ART / "Furniture"
    furn = [F / "Lote01_DecoracionMesas" / "table_wood_cloth_front.png",
            F / "Lote01_DecoracionMesas" / "table_round_cloth_front.png",
            F / "Lote01_DecoracionMesas" / "chair_wood_cloth_front.png",
            F / "Lote01_DecoracionMesas" / "chair_cushion_red_front.png",
            F / "Plants" / "plant_monstera.png", F / "Plants" / "plant_flores_jardinera.png",
            F / "Plants" / "plant_girasoles.png", F / "Decorations" / "deco_bookshelf_wood.png",
            F / "Decorations" / "lamp_floor.png", F / "Decorations" / "deco_barrel_cask.png",
            F / "Decorations" / "deco_wall_painting_country.png", F / "Decorations" / "prop_candle_table_lit.png"]
    for p in furn:
        nearest(p, OUT / "furn" / p.name, 6)
    floor = Image.open(ART / "Construction" / "Floors" / "floor_parquet_fine.png").convert("RGBA")
    floor.resize((floor.width * 6, floor.height * 6), Image.NEAREST).save(OUT / "furn" / "floor.png")

    # Interfaz real: milagros, telefono, expansiones, iconos
    for n in ["manos_rapidas", "servicio_impecable", "tiempo_lento", "enfoque_total"]:
        shutil.copy(ART / "UI" / "Miracles" / f"miracle_{n}_active.png", OUT / "ui" / f"mil_{n}.png")
    for n in ["missions", "map", "music", "recipebook", "messages", "miracles", "album", "profile", "parcels"]:
        p = ART / "UI" / "Phone" / f"icon_app_{n}.png"
        if p.exists():
            shutil.copy(p, OUT / "ui" / f"app_{n}.png")
    for n in ["exp_crops", "exp_terrace", "exp_crafting", "exp_market"]:
        shutil.copy(ART / "UI" / f"{n}.png", OUT / "ui" / f"{n}.png")
    for n in ["ui_icon_coin_3d", "ui_icon_star_3d", "ui_icon_heart_3d"]:
        shutil.copy(ART / "UI" / "Icons" / f"{n}.png", OUT / "ui" / f"{n}.png")
    shutil.copy(ART / "UI" / "MainMenu" / "villa_del_chef_main_menu_background.png", OUT / "art" / "keyart.png")
    shutil.copy(ART / "UI" / "Fonts" / "Fredoka-Bold.ttf", OUT / "fonts" / "Fredoka-Bold.ttf")

    # Musica del dueno + efectos del juego
    for n in ["hora pico.mp3", "sonido de fondo de dia.mp3", "sonido de fondo de noche.mp3"]:
        shutil.copy(VID / "pista de musica" / n, OUT / "audio" / n.replace(" ", "_"))
    SFX = VID.parent / "Assets" / "_Projet" / "Audio" / "SFX"
    for n in ["coin_clink", "cooking_sizzle", "crop_harvest", "dish_ready", "level_up", "touch_pop", "door_open"]:
        shutil.copy(SFX / f"{n}.wav", OUT / "audio" / f"{n}.wav")

    # Tramos de la grabacion existente, recortados sin textos quemados
    for name, a, b, (x0, y0, x1, y1) in CLIPS:
        crop = f"crop=iw*{x1 - x0:.3f}:ih*{y1 - y0:.3f}:iw*{x0:.3f}:ih*{y0:.3f},scale=1920:1080:flags=lanczos,setsar=1"
        subprocess.run([str(FF), "-v", "error", "-y", "-ss", str(a), "-to", str(b), "-i", str(SRC_VIDEO),
                        "-vf", crop, "-an", "-r", "30", "-c:v", "libx264", "-crf", "16", "-preset", "slow",
                        "-pix_fmt", "yuv420p", str(OUT / "clips" / f"{name}.mp4")], check=True)
    print("ok")


if __name__ == "__main__":
    main()
