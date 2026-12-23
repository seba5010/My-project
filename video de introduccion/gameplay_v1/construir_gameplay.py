# -*- coding: utf-8 -*-
"""Genera el proyecto HyperFrames vertical (1080x1920, ~33.5 s) de gameplay
para TikTok y Reels en video de introduccion/gameplay_v1/.

Uso:
  "../motor_video/.venv/Scripts/python.exe" construir_gameplay.py

Ranuras de clips reales (colocar en assets/clips/ y volver a ejecutar):
  - assets/clips/g01_apertura.mp4
  - assets/clips/g02_cocina.mp4
  - assets/clips/g03_impacientes.mp4
  - assets/clips/g04_servir_cobrar.mp4
  - assets/clips/g05_telefono.mp4
  - assets/clips/g06_resumen_dia.mp4
  - assets/clips/g07_construccion.mp4

Mientras algún .mp4 no exista, se usa automáticamente la captura más reciente
de Reports/QA_Capturas/ con un leve zoom lento.
"""
import json
import os
import shutil
import wave
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
VIDEO_DIR = os.path.dirname(HERE)
PROJECT_ROOT = os.path.dirname(VIDEO_DIR)
SRC_ASSETS = os.path.join(VIDEO_DIR, "trailer_maestro", "assets")
QA_CAPS = os.path.join(PROJECT_ROOT, "Reports", "QA_Capturas")
ASSETS = os.path.join(HERE, "assets")
COMPS = os.path.join(HERE, "compositions")
CLIPS_DIR = os.path.join(ASSETS, "clips")
FALLBACK_DIR = os.path.join(ASSETS, "fallbacks")

PHONE_BOX = (592, 870, 1048, 1805)

# 7 ranuras fijas -> respaldo en Reports/QA_Capturas
SLOT_FALLBACKS = {
    "g01_apertura": ("16_cocina_runtime.png", "full"),
    "g02_cocina": ("03_cocina.png", "full"),
    "g03_impacientes": ("15_comedor_fragmentos.png", "full"),
    "g04_servir_cobrar": ("04_comedor_cocina.png", "full"),
    "g05_telefono": (os.path.join("telefono", "01_ShowHome.png"), "phone_home"),
    "g06_resumen_dia": (os.path.join("telefono", "12_ShowMiDia.png"), "phone"),
    "g07_construccion": ("13_salas_expansion_bloqueadas.png", "full"),
}

COMMON_CSS = """
@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
*{margin:0;padding:0;box-sizing:border-box}
#root{position:absolute;inset:0;overflow:hidden;background:#140c08;font-family:'Fredoka',sans-serif;font-weight:700}
.pix{image-rendering:pixelated}
.abs{position:absolute}
.big{position:absolute;left:40px;width:1000px;text-align:center;color:#fff4dc;letter-spacing:0.01em;
 -webkit-text-stroke:14px #3b2418;paint-order:stroke fill;text-shadow:0 10px 0 #24140b;line-height:1.05}
.plate{position:absolute;left:0;padding:20px 46px 20px 54px;display:inline-flex;align-items:center;
 background:#3b2418;border:6px solid #f2b33d;border-left:none;border-radius:0 36px 36px 0;color:#fff4dc;
 font-size:56px;white-space:nowrap;box-shadow:0 10px 0 rgba(0,0,0,.38)}
.bubble{position:absolute;background:#fffaf0;color:#3b2418;border:6px solid #3b2418;border-radius:30px;
 padding:16px 28px;font-size:40px;white-space:nowrap;box-shadow:0 8px 0 rgba(0,0,0,.3)}
.frame-box{position:absolute;left:40px;width:1000px;height:780px;border:8px solid #f2b33d;border-radius:28px;
 overflow:hidden;background:#0e0805;box-shadow:0 16px 0 rgba(0,0,0,.45)}
"""


def img_size(rel):
    return Image.open(os.path.join(ASSETS, rel)).size


def wav_dur(name):
    with wave.open(os.path.join(ASSETS, "audio", f"{name}.wav")) as wf:
        return round(wf.getnframes() / wf.getframerate() - 0.01, 2)


def copy_assets():
    os.makedirs(COMPS, exist_ok=True)
    os.makedirs(CLIPS_DIR, exist_ok=True)
    os.makedirs(FALLBACK_DIR, exist_ok=True)

    needed = {
        "fonts/Fredoka-Bold.ttf",
        "art/keyart.png",
        "audio/hora_pico.mp3",
        "audio/impact.wav",
        "audio/whoosh_a.wav",
        "audio/whoosh_b.wav",
        "audio/touch_pop.wav",
        "audio/coin_clink.wav",
        "audio/cooking_sizzle.wav",
        "audio/dish_ready.wav",
        "audio/level_up.wav",
        "audio/door_open.wav",
        "ui/ui_icon_coin_3d.png",
        "ui/ui_icon_heart_3d.png",
        "ui/exp_crops.png",
        "ui/exp_terrace.png",
        "ui/exp_crafting.png",
        "ui/exp_market.png",
        "chibi/andrea_front.png",
        "chibi/andrea_cheer.png",
        "chibi/chef_plate.png",
        "chibi/nico_cheer.png",
        "chibi/seba_cheer.png",
        "chibi/millaray_cheer.png",
        "chibi/mario_cheer.png",
        "food/rec_completo_italiano.png",
        "food/rec_empanada_pino.png",
        "food/rec_cazuela.png",
        "food/rec_pastel_choclo.png",
        "food/rec_sopaipillas_pasadas.png",
        "food/rec_mote_huesillos.png",
        "food/rec_humitas.png",
        "food/rec_pan_amasado.png",
        "food/rec_charquican.png",
    }
    for rel in needed:
        src = os.path.join(SRC_ASSETS, rel)
        dst = os.path.join(ASSETS, rel)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst) or os.path.getsize(dst) != os.path.getsize(src):
            shutil.copy2(src, dst)

    # Preparar respaldos de QA_Capturas (ocultando cualquier texto prohibido en UI teléfono)
    font_small = ImageFont.truetype(os.path.join(ASSETS, "fonts", "Fredoka-Bold.ttf"), 13)
    for slot, (rel_src, mode) in SLOT_FALLBACKS.items():
        src_path = os.path.join(QA_CAPS, rel_src)
        dst_path = os.path.join(FALLBACK_DIR, f"{slot}.png")
        im = Image.open(src_path).convert("RGB")
        if mode in ("phone", "phone_home"):
            im = im.crop(PHONE_BOX)
            if mode == "phone_home":
                d = ImageDraw.Draw(im)
                d.rectangle((40, 230, 300, 252), fill=im.getpixel((330, 242)))
                bg = im.getpixel((250, 368))
                d.rectangle((236, 358, 316, 378), fill=bg)
                w = d.textlength("Radio", font=font_small)
                d.text((276 - w / 2, 360), "Radio", fill=(92, 72, 60), font=font_small)
        im.save(dst_path)

    # Fondo desenfocado de cocina para escenas con teléfono
    bg_rest = Image.open(os.path.join(QA_CAPS, "03_cocina.png")).convert("RGB")
    bg_blur = bg_rest.filter(ImageFilter.GaussianBlur(14))
    ImageEnhance.Brightness(bg_blur).enhance(0.35).save(os.path.join(FALLBACK_DIR, "bg_cocina_blur.png"))

    # Archivo guía en assets/clips/
    readme_path = os.path.join(CLIPS_DIR, "LEEME_CLIPS.txt")
    with open(readme_path, "w", encoding="utf-8") as f:
        f.write("Coloca aquí tus clips reales MP4 con estos nombres exactos y vuelve a correr construir_gameplay.py:\n")
        for s in SLOT_FALLBACKS:
            f.write(f"  - {s}.mp4\n")


def write_hyperframes_json():
    cfg = {
        "$schema": "https://hyperframes.heygen.com/schema/hyperframes.json",
        "paths": {"blocks": "compositions", "components": "compositions/components", "assets": "assets"},
        "media": {"autoProxy": True},
        "authoringSkill": "hyperframes",
    }
    with open(os.path.join(HERE, "hyperframes.json"), "w", encoding="utf-8") as f:
        json.dump(cfg, f, indent=2)


def slot_media(elem_id, slot_name, start, dur, style, track=1, mstart=0.0, zoom_from=1.02, zoom_to=1.10, origin="50% 50%", extra_cls="pix", punch_in=True):
    """Si existe assets/clips/<slot>.mp4 usa <video>; si no, usa assets/fallbacks/<slot>.png con punch-in y zoom lento."""
    mp4 = os.path.join(CLIPS_DIR, f"{slot_name}.mp4")
    if os.path.exists(mp4):
        html = (f'    <video id="{elem_id}" class="clip abs" src="assets/clips/{slot_name}.mp4" '
                f'data-start="{start:.2f}" data-duration="{dur:.2f}" data-media-start="{mstart:.2f}" '
                f'data-track-index="{track}" muted playsinline style="{style};object-fit:cover"></video>\n')
        js = ""
    else:
        html = (f'    <div id="{elem_id}-wrap" class="clip abs" data-start="{start:.2f}" data-duration="{dur:.2f}" '
                f'data-track-index="{track}" style="{style};overflow:hidden">\n'
                f'      <img id="{elem_id}" class="abs {extra_cls}" src="assets/fallbacks/{slot_name}.png" '
                f'style="left:0;top:0;width:100%;height:100%;object-fit:cover">\n'
                f'    </div>\n')
        if punch_in and dur > 0.45:
            js = (f'    tl.fromTo("#{elem_id}", {{scale:1.24}}, {{scale:{zoom_from}, duration:0.26, '
                  f'ease:"expo.out", transformOrigin:"{origin}"}}, {start:.2f});\n'
                  f'    tl.to("#{elem_id}", {{scale:{zoom_to}, duration:{dur - 0.26:.2f}, '
                  f'ease:"none", transformOrigin:"{origin}"}}, {start + 0.26:.2f});\n')
        else:
            js = (f'    tl.fromTo("#{elem_id}", {{scale:{zoom_from}}}, {{scale:{zoom_to}, duration:{dur:.2f}, '
                  f'ease:"none", transformOrigin:"{origin}"}}, {start:.2f});\n')
    return html, js


def scene(cid, dur, body, script):
    return f"""<template>
  <style>{COMMON_CSS}</style>
  <div id="root" data-composition-id="{cid}" data-width="1080" data-height="1920" data-duration="{dur:.2f}"
       data-layout-allow-overflow data-layout-allow-overlap>
{body}
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
{script}
    window.__timelines["{cid}"] = tl;
  </script>
</template>
"""


def slam(sel, t, out=None):
    s = (f'    tl.fromTo("{sel}", {{scale:2.0, y:-28, opacity:0}}, '
         f'{{scale:1, y:0, opacity:1, duration:0.34, ease:"back.out(2.2)"}}, {t:.2f});\n')
    if out is not None:
        s += f'    tl.to("{sel}", {{y:-45, opacity:0, duration:0.18, ease:"power2.in"}}, {out:.2f});\n'
    return s


def bounce_in(sel, t, y_from=48, d=0.38, out=None):
    s = (f'    tl.fromTo("{sel}", {{y:{y_from}, scale:0.78, opacity:0}}, '
         f'{{y:0, scale:1, opacity:1, duration:{d:.2f}, ease:"back.out(2.2)"}}, {t:.2f});\n')
    if out is not None:
        s += f'    tl.to("{sel}", {{y:-30, opacity:0, duration:0.16, ease:"power2.in"}}, {out:.2f});\n'
    return s


def pop(sel, t, d=0.32, ease="back.out(2.3)"):
    return f'    tl.fromTo("{sel}", {{scale:0, opacity:0}}, {{scale:1, opacity:1, duration:{d}, ease:"{ease}"}}, {t:.2f});\n'


def plate_in(sel, t, out=None):
    s = f'    tl.fromTo("{sel}", {{x:-900, scale:0.9}}, {{x:0, scale:1, duration:0.38, ease:"back.out(1.5)"}}, {t:.2f});\n'
    if out is not None:
        s += f'    tl.to("{sel}", {{x:-900, duration:0.22, ease:"power2.in"}}, {out:.2f});\n'
    return s


def add_flash(html, prefix, start=0.0):
    fid = f"{prefix}-fl-{int(round(start * 100))}"
    div = (f'    <div id="{fid}" class="clip abs" data-start="{start:.2f}" data-duration="0.22" data-track-index="10" '
           f'style="inset:0;z-index:80;pointer-events:none">\n'
           f'      <div id="{fid}-in" class="abs" style="inset:0;background:#ffffff"></div>\n'
           f'    </div>\n')
    js = f'    tl.fromTo("#{fid}-in", {{opacity:0.92}}, {{opacity:0, duration:0.20, ease:"power2.out"}}, {start:.2f});\n'
    html = html.replace("  </div>\n  <script>", div + "  </div>\n  <script>", 1)
    return html.replace("    window.__timelines[", js + "    window.__timelines[", 1)


def add_wipe(html, prefix):
    div = (f'    <div id="{prefix}-wipe" class="clip abs" data-start="0" data-duration="0.42" data-track-index="9" '
           f'style="left:-200px;top:0;width:1500px;height:1920px;z-index:60">\n'
           f'      <div class="abs" style="inset:0;background:#3b2418;clip-path:polygon(14% 0,100% 0,100% 100%,0 100%)"></div>\n'
           f'      <div class="abs" style="inset:0;background:#1f5c5a;clip-path:polygon(14% 0,44% 0,30% 100%,0 100%)"></div>\n'
           f'      <div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(43% 0,45% 0,31% 100%,29% 100%)"></div>\n'
           f'    </div>\n')
    js = f'    tl.fromTo("#{prefix}-wipe", {{x:0}}, {{x:1600, duration:0.4, ease:"power3.in"}}, 0.02);\n'
    html = html.replace("  </div>\n  <script>", div + "  </div>\n  <script>", 1)
    return html.replace("    window.__timelines[", js + "    window.__timelines[", 1)


def build_scenes():
    S = {}

    # Ritmo de hora_pico.mp3 (desde 20s): ~153.85 BPM -> periodo = 0.39 s
    # ---------------------------------------------------------------- 1. HOOK (0 - 3.53 s, 9 beats): HORA PUNTA + shake
    m_html, m_js = slot_media(
        "hk-m", "g01_apertura", 0.0, 3.53,
        "left:20px;top:210px;width:1040px;height:1150px;border:8px solid #e0533c;border-radius:28px;z-index:4",
        track=2, zoom_from=1.02, zoom_to=1.14, origin="50% 55%"
    )
    body = (
        '    <div id="hk-cam" class="abs" style="inset:0">\n'
        '    <div id="hk-bg" class="clip abs" data-start="0" data-duration="3.53" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#4b2218,#140c08 82%)"></div>\n'
        '    <div id="hk-stress" class="clip abs" data-start="0" data-duration="3.53" data-track-index="1" '
        'style="inset:0;z-index:12;pointer-events:none;box-shadow:inset 0 0 160px rgba(210,36,24,0.85)"></div>\n'
        + m_html +
        '    <div id="hk-t1" class="big clip" data-start="0.02" data-duration="3.51" data-track-index="3" '
        'style="top:96px;font-size:132px;z-index:14">¡HORA PUNTA!</div>\n'
        '    <div id="hk-sub" class="big clip" data-start="0.41" data-duration="3.12" data-track-index="4" '
        'style="top:1388px;font-size:82px;color:#f2b33d;z-index:10">EL LOCAL SE LLENA</div>\n'
        '    <img id="hk-an" class="clip abs pix" src="assets/chibi/andrea_front.png" data-start="1.19" data-duration="2.34" '
        'data-track-index="5" style="left:45px;top:1485px;width:270px;height:270px;z-index:11">\n'
        '    <div id="hk-bub" class="bubble clip" data-start="1.58" data-duration="1.95" data-track-index="6" '
        'style="left:325px;top:1545px;font-size:46px;z-index:11">«¡Chef, mi pedido!»</div>\n'
        '    </div>\n'
    )
    js = (
        '    tl.fromTo("#hk-stress", {opacity:0.25}, {opacity:0.9, duration:0.39, yoyo:true, repeat:8, ease:"sine.inOut"}, 0.02);\n'
        '    tl.to("#hk-cam", {x:-16, y:12, rotation:-1.4, duration:0.05, ease:"none"}, 0.02);\n'
        '    tl.to("#hk-cam", {x:18, y:-10, rotation:1.3, duration:0.05, ease:"none"}, 0.07);\n'
        '    tl.to("#hk-cam", {x:-12, y:-14, rotation:-1.0, duration:0.05, ease:"none"}, 0.12);\n'
        '    tl.to("#hk-cam", {x:10, y:8, rotation:0.8, duration:0.05, ease:"none"}, 0.17);\n'
        '    tl.to("#hk-cam", {x:-6, y:-5, rotation:-0.4, duration:0.05, ease:"none"}, 0.22);\n'
        '    tl.to("#hk-cam", {x:0, y:0, rotation:0, duration:0.08, ease:"power2.out"}, 0.27);\n'
        + m_js +
        slam("#hk-t1", 0.02) +
        bounce_in("#hk-sub", 0.41, y_from=55) +
        '    tl.fromTo("#hk-an", {x:-240, opacity:0}, {x:0, opacity:1, duration:0.34, ease:"back.out(1.7)"}, 1.19);\n'
        + pop("#hk-bub", 1.58)
    )
    S["hook"] = (3.53, scene("hook", 3.53, body, js))

    # ---------------------------------------------------------------- 2. COCINA + IMPACIENTES (3.53 - 10.55 s, 18 beats)
    c1_html, c1_js = slot_media(
        "co-m1", "g02_cocina", 0.0, 3.51,
        "left:20px;top:200px;width:1040px;height:1150px;border:8px solid #f2b33d;border-radius:28px;z-index:4",
        track=2, zoom_from=1.02, zoom_to=1.16, origin="42% 62%"
    )
    c2_html, c2_js = slot_media(
        "co-m2", "g03_impacientes", 3.51, 3.51,
        "left:20px;top:200px;width:1040px;height:1150px;border:8px solid #e0533c;border-radius:28px;z-index:4",
        track=2, zoom_from=1.02, zoom_to=1.12, origin="50% 48%"
    )
    body = (
        '    <div id="co-bg" class="clip abs" data-start="0" data-duration="7.02" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#3b2418,#140c08 82%)"></div>\n'
        + c1_html + c2_html +
        '    <div id="co-p1" class="plate clip" data-start="0.02" data-duration="3.49" data-track-index="3" '
        'style="top:118px;z-index:12">COCINA AL TOQUE</div>\n'
        '    <div id="co-sub1" class="big clip" data-start="0.39" data-duration="3.12" data-track-index="4" '
        'style="top:1410px;font-size:88px;color:#f2b33d;z-index:8">HORNEA, FRÍE Y ASA</div>\n'
        '    <div id="co-sub1b" class="big clip" data-start="0.78" data-duration="2.73" data-track-index="5" '
        'style="top:1545px;font-size:56px;color:#fff4dc;z-index:8">¡A TODA VELOCIDAD!</div>\n'
        '    <div id="co-p2" class="plate clip" data-start="3.51" data-duration="3.51" data-track-index="3" '
        'style="top:118px;border-color:#e0533c;z-index:12">¡NO LOS HAGAS ESPERAR!</div>\n'
        '    <div id="co-sub2" class="big clip" data-start="3.90" data-duration="3.12" data-track-index="4" '
        'style="top:1410px;font-size:88px;color:#ff8a6a;z-index:8">LA PACIENCIA BAJA</div>\n'
        '    <div id="co-sub2b" class="big clip" data-start="4.29" data-duration="2.73" data-track-index="5" '
        'style="top:1545px;font-size:58px;color:#f2b33d;z-index:8">¡ATIENDE YA!</div>\n'
    )
    js = (
        c1_js + c2_js +
        plate_in("#co-p1", 0.02, 3.30) +
        bounce_in("#co-sub1", 0.39, y_from=55) +
        bounce_in("#co-sub1b", 0.78, y_from=40) +
        plate_in("#co-p2", 3.51) +
        slam("#co-sub2", 3.90) +
        bounce_in("#co-sub2b", 4.29, y_from=40)
    )
    co_html = add_flash(scene("cocina", 7.02, body, js), "co", 3.51)
    S["cocina"] = (7.02, co_html)

    # ---------------------------------------------------------------- 3. SIRVE Y COBRA + MONEDAS (10.55 - 15.23 s, 12 beats)
    sv_html, sv_js = slot_media(
        "sv-m", "g04_servir_cobrar", 0.0, 4.68,
        "left:20px;top:200px;width:1040px;height:1150px;border:8px solid #f2b33d;border-radius:28px;z-index:4",
        track=2, zoom_from=1.02, zoom_to=1.14, origin="50% 55%"
    )
    body = (
        '    <div id="sv-bg" class="clip abs" data-start="0" data-duration="4.68" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#285648,#140c08 82%)"></div>\n'
        + sv_html +
        '    <div id="sv-p1" class="plate clip" data-start="0.02" data-duration="2.32" data-track-index="3" '
        'style="top:118px;z-index:12">SIRVE</div>\n'
        '    <div id="sv-p2" class="plate clip" data-start="2.34" data-duration="2.34" data-track-index="3" '
        'style="top:118px;color:#f2b33d;z-index:12">COBRA</div>\n'
        '    <div id="sv-t1" class="big clip" data-start="0.39" data-duration="1.95" data-track-index="4" '
        'style="top:1415px;font-size:94px;color:#fff4dc;z-index:9">SIRVE AL INSTANTE</div>\n'
        '    <div id="sv-bub" class="bubble clip" data-start="2.34" data-duration="2.34" data-track-index="4" '
        'style="left:160px;top:1415px;width:760px;text-align:center;background:#f2b33d;font-size:66px;padding:24px 32px;z-index:9">¡Y LA PROPINA!</div>\n'
        '    <div id="sv-t2" class="big clip" data-start="2.73" data-duration="1.95" data-track-index="5" '
        'style="top:1575px;font-size:58px;color:#f2b33d;z-index:9">MESAS LLENAS, CAJA LLENA</div>\n'
    )
    js = (
        sv_js +
        plate_in("#sv-p1", 0.02, 2.12) +
        bounce_in("#sv-t1", 0.39, y_from=50) +
        plate_in("#sv-p2", 2.34) +
        pop("#sv-bub", 2.34) +
        bounce_in("#sv-t2", 2.73, y_from=40)
    )
    for i in range(5):
        t = round(1.56 + i * 0.24, 2)
        cx = 140 + i * 170
        body += (f'    <img id="sv-c{i}" class="clip abs pix" src="assets/ui/ui_icon_coin_3d.png" '
                 f'data-start="{t:.2f}" data-duration="{4.68 - t:.2f}" data-track-index="{6 + i % 2}" '
                 f'style="left:{cx}px;top:1160px;width:136px;height:136px;z-index:11">\n')
        js += (f'    tl.fromTo("#sv-c{i}", {{y:120, scale:0.3, opacity:0}}, '
               f'{{y:{-260 - (i % 2) * 55}, scale:1.2, opacity:1, duration:0.39, ease:"back.out(2.2)"}}, {t:.2f});\n'
               f'    tl.to("#sv-c{i}", {{y:{-370 - (i % 2) * 55}, opacity:0, duration:0.26, ease:"power2.in"}}, {t + 0.85:.2f});\n')
    S["servir"] = (4.68, scene("servir", 4.68, body, js))

    # ---------------------------------------------------------------- 4. GRILLA DE PLATOS CHILENOS (15.23 - 20.69 s, 14 beats)
    dishes = [
        ("rec_completo_italiano", "Completo italiano"),
        ("rec_empanada_pino", "Empanada de pino"),
        ("rec_cazuela", "Cazuela"),
        ("rec_pastel_choclo", "Pastel de choclo"),
        ("rec_sopaipillas_pasadas", "Sopaipillas"),
        ("rec_mote_huesillos", "Mote con huesillos"),
        ("rec_humitas", "Humitas"),
        ("rec_pan_amasado", "Pan amasado"),
        ("rec_charquican", "Charquicán"),
    ]
    body = (
        '    <div id="pl-bg" class="clip abs" data-start="0" data-duration="5.46" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 50%,#5a3622,#1a0f09 80%)"></div>\n'
        '    <div id="pl-t1" class="big clip" data-start="0.02" data-duration="5.44" data-track-index="1" '
        'style="top:135px;font-size:108px;z-index:8">PLATOS CHILENOS</div>\n'
        '    <div id="pl-t2" class="big clip" data-start="0.39" data-duration="5.07" data-track-index="2" '
        'style="top:260px;font-size:54px;color:#f2b33d;z-index:8">RECETAS DE ACÁ</div>\n'
    )
    js = slam("#pl-t1", 0.02) + bounce_in("#pl-t2", 0.39, y_from=35)
    for i, (n, lab) in enumerate(dishes):
        col, row = i % 3, i // 3
        w, h = img_size(f"food/{n}.png")
        w, h = round(w * 0.72), round(h * 0.72)
        bx = 75 + col * 315
        by = 385 + row * 390
        t = round(0.45 + i * 0.14, 2)
        body += (f'    <div id="pl-d{i}" class="clip abs" data-start="{t:.2f}" data-duration="{5.46 - t:.2f}" '
                 f'data-track-index="{3 + i % 2}" style="left:{bx}px;top:{by}px;width:295px;height:350px;'
                 f'background:#2a170e;border:5px solid #f2b33d;border-radius:26px;box-shadow:0 10px 0 rgba(0,0,0,.4);z-index:6">\n'
                 f'      <img class="abs pix" src="assets/food/{n}.png" style="left:{147 - w // 2}px;top:{215 - h}px;width:{w}px;height:{h}px">\n'
                 f'      <div class="abs" style="left:8px;top:236px;width:269px;text-align:center;font-size:29px;line-height:1.05;'
                 f'color:#fff4dc;background:#3b2418;border:3px solid #f2b33d;border-radius:16px;padding:7px 4px">{lab}</div>\n'
                 f'    </div>\n')
        js += pop(f"#pl-d{i}", t, 0.28)
        js += f'    tl.to("#pl-d{i}", {{scale:1.04, duration:1.1, yoyo:true, repeat:1, ease:"sine.inOut"}}, {2.2 + i * 0.12:.2f});\n'
    S["platos"] = (5.46, scene("platos", 5.46, body, js))

    # ---------------------------------------------------------------- 5. TELÉFONO + RESUMEN DEL DÍA (20.69 - 24.20 s, 9 beats)
    ph1_html, ph1_js = slot_media(
        "ph-m1", "g05_telefono", 0.0, 3.51,
        "left:26px;top:350px;width:500px;height:1025px;border:8px solid #3b2418;border-radius:36px;box-shadow:0 0 0 5px #f2b33d,0 18px 0 rgba(0,0,0,.45);z-index:5",
        track=2, zoom_from=1.0, zoom_to=1.05, origin="50% 50%", extra_cls="", punch_in=False
    )
    ph2_html, ph2_js = slot_media(
        "ph-m2", "g06_resumen_dia", 0.39, 3.12,
        "left:554px;top:410px;width:500px;height:1025px;border:8px solid #3b2418;border-radius:36px;box-shadow:0 0 0 5px #f2b33d,0 18px 0 rgba(0,0,0,.45);z-index:5",
        track=3, zoom_from=1.0, zoom_to=1.05, origin="50% 50%", extra_cls="", punch_in=False
    )
    body = (
        '    <div id="ph-bg" class="clip abs" data-start="0" data-duration="3.51" data-track-index="0" style="inset:0">\n'
        '      <img class="abs" src="assets/fallbacks/bg_cocina_blur.png" style="left:0;top:0;width:1080px;height:1920px;object-fit:cover">\n'
        '    </div>\n'
        '    <div id="ph-t1" class="big clip" data-start="0.02" data-duration="3.49" data-track-index="1" '
        'style="top:115px;font-size:108px;z-index:8">TU TELÉFONO</div>\n'
        '    <div id="ph-t2" class="big clip" data-start="0.39" data-duration="3.12" data-track-index="4" '
        'style="top:240px;font-size:52px;color:#f2b33d;z-index:8">APPS, TIENDA Y RESUMEN</div>\n'
        + ph1_html + ph2_html +
        '    <div id="ph-b" class="bubble clip" data-start="1.17" data-duration="2.34" data-track-index="5" '
        'style="left:140px;top:1505px;width:800px;text-align:center;background:#fffaf0;font-size:50px;padding:20px 28px;z-index:9">MIRA CUÁNTO GANASTE</div>\n'
    )
    js = (
        slam("#ph-t1", 0.02) +
        bounce_in("#ph-t2", 0.39, y_from=35) +
        ph1_js + ph2_js +
        '    tl.fromTo("#ph-m1-wrap", {y:460, opacity:0}, {y:0, opacity:1, duration:0.40, ease:"back.out(1.4)"}, 0.02);\n'
        '    tl.fromTo("#ph-m2-wrap", {y:460, opacity:0}, {y:0, opacity:1, duration:0.40, ease:"back.out(1.4)"}, 0.39);\n'
        + pop("#ph-b", 1.17)
    )
    S["telefono"] = (3.51, scene("telefono", 3.51, body, js))

    # ---------------------------------------------------------------- 6. CONSTRUCCIÓN / EXPANSIONES (24.20 - 27.71 s, 9 beats)
    bd_html, bd_js = slot_media(
        "bd-m", "g07_construccion", 0.0, 3.51,
        "left:20px;top:200px;width:1040px;height:1150px;border:8px solid #f2b33d;border-radius:28px;z-index:4",
        track=2, zoom_from=1.02, zoom_to=1.12, origin="50% 45%"
    )
    body = (
        '    <div id="bd-bg" class="clip abs" data-start="0" data-duration="3.51" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#4a2c1b,#140c08 82%)"></div>\n'
        + bd_html +
        '    <div id="bd-p" class="plate clip" data-start="0.02" data-duration="3.49" data-track-index="3" '
        'style="top:118px;z-index:12">¡AMPLÍA TU LOCAL!</div>\n'
        '    <div id="bd-sub" class="big clip" data-start="0.39" data-duration="3.12" data-track-index="8" '
        'style="top:1675px;font-size:56px;color:#f2b33d;z-index:9">DESBLOQUEA NUEVAS ZONAS</div>\n'
    )
    js = bd_js + plate_in("#bd-p", 0.02) + bounce_in("#bd-sub", 0.39, y_from=40)
    exps = [("exp_crops", "HUERTO"), ("exp_terrace", "TERRAZA"), ("exp_crafting", "TALLER"), ("exp_market", "MERCADO")]
    for i, (ic, lab) in enumerate(exps):
        t = round(0.39 + i * 0.24, 2)
        bx = 44 + i * 252
        body += (f'    <div id="bd-c{i}" class="clip abs" data-start="{t:.2f}" data-duration="{3.51 - t:.2f}" '
                 f'data-track-index="{4 + i % 2}" style="left:{bx}px;top:1388px;width:236px;height:256px;'
                 f'background:#f6e7c8;border:6px solid #3b2418;border-radius:24px;box-shadow:0 8px 0 rgba(0,0,0,.38);'
                 f'display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;z-index:9">\n'
                 f'      <img class="pix" src="assets/ui/{ic}.png" style="width:120px;height:120px">\n'
                 f'      <div style="font-size:34px;color:#3b2418">{lab}</div>\n'
                 f'    </div>\n')
        js += pop(f"#bd-c{i}", t, 0.30)
    S["construccion"] = (3.51, scene("construccion", 3.51, body, js))

    # ---------------------------------------------------------------- 7. CIERRE: ¿AGUANTAS EL DÍA? + KEY ART (27.71 - 33.56 s, 15 beats)
    chibis = ["nico", "andrea", "seba", "millaray", "mario"]
    body = (
        '    <div id="cl-bg" class="clip abs" data-start="0" data-duration="5.85" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 35%,#4a2c1b,#140c08 82%);overflow:hidden">\n'
        '      <img id="cl-art" class="abs" src="assets/art/keyart.png" '
        'style="left:-210px;top:120px;width:1500px;height:845px;border-radius:24px">\n'
        '      <div class="abs" style="left:0;top:730px;width:1080px;height:1190px;'
        'background:linear-gradient(rgba(20,12,8,0) 0%,rgba(20,12,8,.98) 14%,#140c08 22%)"></div>\n'
        '      <div id="cl-q" class="big" style="top:900px;font-size:96px;color:#fff4dc">¿AGUANTAS EL DÍA?</div>\n'
        '      <div id="cl-t1" class="big" style="top:1035px;font-size:96px;color:#f2b33d">PRÓXIMAMENTE</div>\n'
        '      <div id="cl-t2" class="big" style="top:1150px;font-size:48px;-webkit-text-stroke:8px #3b2418">PC Y CELULAR</div>\n'
    )
    js = (
        '    tl.fromTo("#cl-art", {scale:1.14}, {scale:1.0, duration:0.32, ease:"expo.out", transformOrigin:"50% 25%"}, 0);\n'
        '    tl.to("#cl-art", {scale:1.06, duration:5.53, ease:"none", transformOrigin:"50% 25%"}, 0.32);\n'
        + slam("#cl-q", 0.02)
        + slam("#cl-t1", 1.56)
        + bounce_in("#cl-t2", 1.95, y_from=35)
    )
    for i, key in enumerate(chibis):
        x = 60 + i * 175
        y = 1230 + (i % 2) * 16
        body += (f'      <img id="cl-c{i}" class="abs pix" src="assets/chibi/{key}_cheer.png" '
                 f'style="left:{x}px;top:{y}px;width:225px;height:225px">\n')
        js += f'    tl.fromTo("#cl-c{i}", {{y:220, opacity:0}}, {{y:0, opacity:1, duration:0.36, ease:"back.out(1.6)"}}, {0.78 + i * 0.08:.2f});\n'
    body += (
        '      <div id="cl-follow" class="bubble" '
        'style="left:210px;top:1485px;width:500px;text-align:center;background:#f2b33d;font-size:50px">¡SÍGUENOS!</div>\n'
        '      <div id="cl-fade" class="abs" style="inset:0;background:#000;opacity:0"></div>\n'
        '    </div>\n'
    )
    js += pop("#cl-follow", 2.34) + '    tl.fromTo("#cl-fade", {opacity:0}, {opacity:1, duration:0.55, ease:"none"}, 5.30);\n'
    S["cierre"] = (5.85, scene("cierre", 5.85, body, js))

    return S


def main():
    copy_assets()
    write_hyperframes_json()
    S = build_scenes()

    ORDER = ["hook", "cocina", "servir", "platos", "telefono", "construccion", "cierre"]
    WIPES = {"cocina": "co", "platos": "pl", "construccion": "bd", "cierre": "cl"}
    FLASHES = {"cocina": "co", "servir": "sv", "platos": "pl", "telefono": "ph", "construccion": "bd", "cierre": "cl"}

    starts, t = {}, 0.0
    for sid in ORDER:
        starts[sid] = round(t, 2)
        t += S[sid][0]
    TOTAL = round(t, 2)

    hosts = ""
    for sid in ORDER:
        d, html = S[sid]
        if sid in WIPES:
            html = add_wipe(html, WIPES[sid])
        if sid in FLASHES:
            html = add_flash(html, FLASHES[sid], 0.0)
        with open(os.path.join(COMPS, f"{sid}.html"), "w", encoding="utf-8") as f:
            f.write(html)
        hosts += (f'      <div id="{sid}" data-composition-id="{sid}" data-composition-src="compositions/{sid}.html" '
                  f'data-start="{starts[sid]}" data-duration="{d}" data-track-index="0" data-track-kind="graphics" '
                  f'data-width="1080" data-height="1920"></div>\n')

    mus = (f'      <audio id="mus" class="clip" src="assets/audio/hora_pico.mp3" data-timeline-role="music" data-start="0" data-duration="{TOTAL:.2f}" '
           f'data-media-start="20" data-volume="0.45" data-fade-in="0.05" data-fade-out="1.2" data-track-index="1"></audio>\n')

    SFX = [
        ("hook", 0.02, "impact", 0.8),
        ("hook", 1.58, "touch_pop", 0.45),
        ("cocina", 0.02, "whoosh_a", 0.45),
        ("cocina", 0.39, "cooking_sizzle", 0.45),
        ("cocina", 2.73, "dish_ready", 0.55),
        ("cocina", 3.51, "impact", 0.60),
        ("servir", 0.02, "whoosh_b", 0.45),
        ("servir", 1.56, "coin_clink", 0.6),
        ("servir", 1.80, "coin_clink", 0.55),
        ("servir", 2.04, "coin_clink", 0.55),
        ("servir", 2.28, "coin_clink", 0.55),
        ("servir", 2.52, "coin_clink", 0.55),
        ("platos", 0.02, "whoosh_a", 0.45),
        ("platos", 0.45, "touch_pop", 0.45),
        ("platos", 0.87, "touch_pop", 0.4),
        ("platos", 1.29, "touch_pop", 0.4),
        ("telefono", 0.02, "whoosh_b", 0.45),
        ("telefono", 1.17, "touch_pop", 0.45),
        ("construccion", 0.02, "door_open", 0.55),
        ("construccion", 0.39, "touch_pop", 0.4),
        ("cierre", 0.02, "impact", 0.7),
        ("cierre", 1.56, "level_up", 0.55),
        ("cierre", 2.34, "coin_clink", 0.5),
    ]
    sfx_html, lanes = "", {}
    for i, (sid, lt, name, v) in enumerate(sorted(SFX, key=lambda s: starts[s[0]] + s[1])):
        st = round(starts[sid] + lt, 2)
        d = wav_dur(name)
        lane = 3
        while lanes.get(lane, -1) > st:
            lane += 1
        lanes[lane] = st + d
        sfx_html += (f'      <audio id="sfx{i}" class="clip" src="assets/audio/{name}.wav" data-start="{st:.2f}" '
                     f'data-duration="{d}" data-volume="{v}" data-track-index="{lane}"></audio>\n')

    index = f"""<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1080, height=1920" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: 1080px; height: 1920px; overflow: hidden; background: #000; }}
      #root {{ width: 100%; height: 100%; position: relative; }}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="{TOTAL:.2f}" data-width="1080" data-height="1920">
{hosts}{mus}{sfx_html}    </div>
    <script>
      window.__timelines = window.__timelines || {{}};
      window.__timelines["main"] = gsap.timeline({{ paused: true }});
    </script>
  </body>
</html>
"""
    with open(os.path.join(HERE, "index.html"), "w", encoding="utf-8") as f:
        f.write(index)

    active_mp4 = [s for s in SLOT_FALLBACKS if os.path.exists(os.path.join(CLIPS_DIR, f"{s}.mp4"))]
    print(f"[OK] gameplay_v1 generado: {TOTAL:.2f} s | MP4 reales: {len(active_mp4)}/7 | Respaldos QA: {7 - len(active_mp4)}/7")
    print("Escenas:", starts)


if __name__ == "__main__":
    main()
