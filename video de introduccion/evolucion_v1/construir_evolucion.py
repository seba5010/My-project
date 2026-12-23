# -*- coding: utf-8 -*-
"""Genera el proyecto HyperFrames vertical (1080x1920, ~40.17 s)
'3 MESES DE DESARROLLO EN 40 SEGUNDOS' en video de introduccion/evolucion_v1/.

Uso:
  "../motor_video/.venv/Scripts/python.exe" construir_evolucion.py

Espacio reservado para logo:
  - Si existe assets/logo.png se muestra en el cierre.
  - Si no existe, se muestra el texto estilizado VILLA DEL CHEF.
"""
import json
import os
import shutil
import wave
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
VIDEO_DIR = os.path.dirname(HERE)
PROJECT_ROOT = os.path.dirname(VIDEO_DIR)

GAMEPLAY_DIR = os.path.join(VIDEO_DIR, "gameplay_v1")
TRAILER_ASSETS = os.path.join(VIDEO_DIR, "trailer_maestro", "assets")
REPORTS_DIR = os.path.join(PROJECT_ROOT, "Reports")

ASSETS = os.path.join(HERE, "assets")
CAPS_DIR = os.path.join(ASSETS, "capturas")
CLIPS_DIR = os.path.join(ASSETS, "clips")
COMPS = os.path.join(HERE, "compositions")

# Capturas seleccionadas de Reports/ ordenadas cronologicamente por fecha de modificacion.
# Prioriza capturas del restaurante completo (cocina y comedor), maximo 1 de interfaz.
# Ninguna contiene las palabras prohibidas, chats ni datos personales.
TIMELINE_CAPS = [
    ("c01_dia1", "21 SEP 2026", os.path.join(REPORTS_DIR, "DayNightVisualQA", "0900_dia.png")),
    ("c02_noche", "22 OCT 2026", os.path.join(REPORTS_DIR, "DayNightVisualQA", "2100_noche_luces.png")),
    ("c03_fachada", "16 DIC 2026", os.path.join(REPORTS_DIR, "QA_Arte", "fachada_restaurante_etapas.png")),
    ("c04_comedor_old", "17 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "comedor_clientes_dueno_2026-12-17.png")),
    ("c05_cocina_pass38", "17 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "16_cocina_runtime_pass38.png")),
    ("c06_cocina_pass39", "17 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "16_cocina_runtime_pass39.png")),
    ("c07_cocina_v2", "18 DIC 2026", os.path.join(REPORTS_DIR, "L4_12", "COCINA", "vista2.png")),
    ("c08_telefono", "21 DIC 2026", os.path.join(GAMEPLAY_DIR, "assets", "fallbacks", "g05_telefono.png")),
    ("c09_entrada_norte", "22 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "12_entrada_comedor_norte.png")),
    ("c10_expansiones", "22 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "13_salas_expansion_bloqueadas.png")),
    ("c11_comedor_new", "22 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "15_comedor_fragmentos.png")),
    ("c12_restaurante_full", "22 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "04_comedor_cocina.png")),
    ("c13_cocina_rincones", "22 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "14_rincones_cocina.png")),
    ("c14_ciudad_fachada", "22 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "10_ciudad_fachada_restaurante.png")),
    ("c15_cocina_runtime", "23 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "16_cocina_runtime.png")),
    ("c16_cocina_new", "23 DIC 2026", os.path.join(REPORTS_DIR, "QA_Capturas", "03_cocina.png")),
]

COMMON_CSS = """
@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
*{margin:0;padding:0;box-sizing:border-box}
#root{position:absolute;inset:0;overflow:hidden;background:#140c08;font-family:'Fredoka',sans-serif;font-weight:700}
.pix{image-rendering:pixelated}
.abs{position:absolute}
.big{position:absolute;left:60px;width:960px;text-align:center;color:#fff4dc;letter-spacing:0.01em;
 -webkit-text-stroke:12px #3b2418;paint-order:stroke fill;text-shadow:0 8px 0 #24140b;line-height:1.06}
.plate{position:absolute;left:0;padding:18px 42px 18px 54px;display:inline-flex;align-items:center;
 background:#3b2418;border:6px solid #f2b33d;border-left:none;border-radius:0 34px 34px 0;color:#fff4dc;
 font-size:50px;white-space:nowrap;box-shadow:0 10px 0 rgba(0,0,0,.38)}
.badge{position:absolute;display:inline-flex;align-items:center;justify-content:center;
 padding:12px 28px;border-radius:22px;border:5px solid #3b2418;font-size:40px;white-space:nowrap;
 box-shadow:0 8px 0 rgba(0,0,0,.35)}
"""


def wav_dur(name):
    with wave.open(os.path.join(ASSETS, "audio", f"{name}.wav")) as wf:
        return round(wf.getnframes() / wf.getframerate() - 0.01, 2)


def copy_assets():
    os.makedirs(COMPS, exist_ok=True)
    os.makedirs(CAPS_DIR, exist_ok=True)
    os.makedirs(CLIPS_DIR, exist_ok=True)

    needed_trailer = {
        "fonts/Fredoka-Bold.ttf",
        "audio/hora_pico.mp3",
        "audio/impact.wav",
        "audio/whoosh_a.wav",
        "audio/whoosh_b.wav",
        "audio/touch_pop.wav",
        "audio/coin_clink.wav",
        "audio/dish_ready.wav",
        "audio/level_up.wav",
        "chibi/nico_cheer.png",
        "chibi/andrea_cheer.png",
        "chibi/seba_cheer.png",
        "chibi/millaray_cheer.png",
        "chibi/mario_cheer.png",
    }
    for rel in needed_trailer:
        src = os.path.join(TRAILER_ASSETS, rel)
        dst = os.path.join(ASSETS, rel)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst) or os.path.getsize(dst) != os.path.getsize(src):
            shutil.copy2(src, dst)

    # Borrador de gameplay
    gp_src = os.path.join(GAMEPLAY_DIR, "renders", "borrador_v2.mp4")
    if not os.path.exists(gp_src):
        gp_src = os.path.join(GAMEPLAY_DIR, "renders", "borrador.mp4")
    gp_dst = os.path.join(CLIPS_DIR, "gameplay_borrador.mp4")
    if not os.path.exists(gp_dst) or os.path.getsize(gp_dst) != os.path.getsize(gp_src):
        shutil.copy2(gp_src, gp_dst)

    # Copiar capturas cronologicas normalizadas a PNG RGB
    for cid, _date, src in TIMELINE_CAPS:
        dst = os.path.join(CAPS_DIR, f"{cid}.png")
        im = Image.open(src).convert("RGB")
        im.save(dst)

    # Recortes dedicados para comparacion ANTES/DESPUES de cocina y comedor
    im_old = Image.open(os.path.join(REPORTS_DIR, "DayNightVisualQA", "0900_dia.png")).convert("RGB")
    w, h = im_old.size
    # En 0900_dia.png la cocina antigua ocupa el tercio inferior-central
    cocina_old_crop = im_old.crop((int(w * 0.27), int(h * 0.30), int(w * 0.88), int(h * 0.78)))
    cocina_old_crop.save(os.path.join(CAPS_DIR, "cmp_cocina_antes.png"))

    im_cocina_new = Image.open(os.path.join(REPORTS_DIR, "QA_Capturas", "03_cocina.png")).convert("RGB")
    cw, ch = im_cocina_new.size
    cocina_new_crop = im_cocina_new.crop((int(cw * 0.02), int(ch * 0.08), int(cw * 0.99), int(ch * 0.88)))
    cocina_new_crop.save(os.path.join(CAPS_DIR, "cmp_cocina_despues.png"))

    im_com_old = Image.open(os.path.join(REPORTS_DIR, "QA_Capturas", "comedor_clientes_dueno_2026-12-17.png")).convert("RGB")
    im_com_old.save(os.path.join(CAPS_DIR, "cmp_comedor_antes.png"))

    im_com_new = Image.open(os.path.join(REPORTS_DIR, "QA_Capturas", "15_comedor_fragmentos.png")).convert("RGB")
    mw, mh = im_com_new.size
    comedor_new_crop = im_com_new.crop((int(mw * 0.02), 0, int(mw * 0.98), int(mh * 0.92)))
    comedor_new_crop.save(os.path.join(CAPS_DIR, "cmp_comedor_despues.png"))

    # Fondo desenfocado oscuro para escenas de transicion
    bg_blur = im_cocina_new.filter(ImageFilter.GaussianBlur(16))
    ImageEnhance.Brightness(bg_blur).enhance(0.28).save(os.path.join(CAPS_DIR, "bg_blur.png"))


def write_hyperframes_json():
    cfg = {
        "$schema": "https://hyperframes.heygen.com/schema/hyperframes.json",
        "paths": {"blocks": "compositions", "components": "compositions/components", "assets": "assets"},
        "media": {"autoProxy": True},
        "authoringSkill": "hyperframes",
    }
    with open(os.path.join(HERE, "hyperframes.json"), "w", encoding="utf-8") as f:
        json.dump(cfg, f, indent=2)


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
    s = (f'    tl.fromTo("{sel}", {{scale:1.9, y:-24, opacity:0}}, '
         f'{{scale:1, y:0, opacity:1, duration:0.32, ease:"back.out(2.1)"}}, {t:.2f});\n')
    if out is not None:
        s += f'    tl.to("{sel}", {{y:-40, opacity:0, duration:0.16, ease:"power2.in"}}, {out:.2f});\n'
    return s


def bounce_in(sel, t, y_from=44, d=0.34, out=None):
    s = (f'    tl.fromTo("{sel}", {{y:{y_from}, scale:0.8, opacity:0}}, '
         f'{{y:0, scale:1, opacity:1, duration:{d:.2f}, ease:"back.out(2.0)"}}, {t:.2f});\n')
    if out is not None:
        s += f'    tl.to("{sel}", {{y:-28, opacity:0, duration:0.16, ease:"power2.in"}}, {out:.2f});\n'
    return s


def pop(sel, t, d=0.28):
    return f'    tl.fromTo("{sel}", {{scale:0, opacity:0}}, {{scale:1, opacity:1, duration:{d:.2f}, ease:"back.out(2.2)"}}, {t:.2f});\n'


def add_flash(html, prefix, start=0.0):
    fid = f"{prefix}-fl-{int(round(start * 100))}"
    div = (f'    <div id="{fid}" class="clip abs" data-start="{start:.2f}" data-duration="0.20" data-track-index="12" '
           f'style="inset:0;z-index:80;pointer-events:none">\n'
           f'      <div id="{fid}-in" class="abs" style="inset:0;background:#ffffff"></div>\n'
           f'    </div>\n')
    js = f'    tl.fromTo("#{fid}-in", {{opacity:0.88}}, {{opacity:0, duration:0.18, ease:"power2.out"}}, {start:.2f});\n'
    html = html.replace("  </div>\n  <script>", div + "  </div>\n  <script>", 1)
    return html.replace("    window.__timelines[", js + "    window.__timelines[", 1)


def add_wipe(html, prefix):
    div = (f'    <div id="{prefix}-wipe" class="clip abs" data-start="0" data-duration="0.40" data-track-index="11" '
           f'style="left:-200px;top:0;width:1500px;height:1920px;z-index:60">\n'
           f'      <div class="abs" style="inset:0;background:#3b2418;clip-path:polygon(14% 0,100% 0,100% 100%,0 100%)"></div>\n'
           f'      <div class="abs" style="inset:0;background:#1f5c5a;clip-path:polygon(14% 0,44% 0,30% 100%,0 100%)"></div>\n'
           f'      <div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(43% 0,45% 0,31% 100%,29% 100%)"></div>\n'
           f'    </div>\n')
    js = f'    tl.fromTo("#{prefix}-wipe", {{x:0}}, {{x:1600, duration:0.38, ease:"power3.in"}}, 0.02);\n'
    html = html.replace("  </div>\n  <script>", div + "  </div>\n  <script>", 1)
    return html.replace("    window.__timelines[", js + "    window.__timelines[", 1)


def build_scenes():
    S = {}
    # Beat de hora_pico.mp3 (desde 20 s): 0.39 s / beat

    # ---------------------------------------------------------------- 1. ARRANQUE: DIA 1 + CAPTURA MAS ANTIGUA (0 - 4.68 s, 12 beats)
    body = (
        '    <div id="ar-bg" class="clip abs" data-start="0" data-duration="4.68" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#4b2218,#140c08 82%)"></div>\n'
        '    <div id="ar-t1" class="big clip" data-start="0" data-duration="4.68" data-track-index="1" '
        'style="top:115px;font-size:94px;color:#fff4dc;z-index:10">3 MESES DE DESARROLLO</div>\n'
        '    <div id="ar-t2" class="big clip" data-start="0.41" data-duration="4.27" data-track-index="2" '
        'style="top:325px;font-size:74px;color:#f2b33d;z-index:10">EN 40 SEGUNDOS</div>\n'
        '    <div id="ar-frame" class="clip abs" data-start="0.78" data-duration="3.90" data-track-index="3" '
        'style="left:54px;top:450px;width:972px;height:980px;border:8px solid #f2b33d;border-radius:28px;overflow:hidden;background:#0e0805;box-shadow:0 16px 0 rgba(0,0,0,.45);z-index:5">\n'
        '      <img id="ar-img" class="abs pix" src="assets/capturas/c01_dia1.png" style="left:0;top:0;width:100%;height:100%;object-fit:cover">\n'
        '    </div>\n'
        '    <div id="ar-d1" class="badge clip" data-start="0.90" data-duration="3.78" data-track-index="4" '
        'style="left:82px;top:482px;background:#e0533c;color:#fff4dc;font-size:46px;z-index:12">DÍA 1</div>\n'
        '    <div id="ar-dt" class="badge clip" data-start="1.17" data-duration="3.51" data-track-index="5" '
        'style="right:82px;top:482px;background:#3b2418;color:#f2b33d;border-color:#f2b33d;font-size:38px;z-index:12">21 SEP 2026</div>\n'
        '    <div id="ar-sub" class="big clip" data-start="1.56" data-duration="3.12" data-track-index="6" '
        'style="top:1480px;font-size:56px;color:#fff4dc;z-index:10">ASÍ EMPEZÓ TODO</div>\n'
    )
    js = (
        '    tl.fromTo("#ar-t1", {scale:1.06, opacity:1}, {scale:1, duration:0.32, ease:"back.out(2.0)"}, 0.0);\n' +
        bounce_in("#ar-t2", 0.39, y_from=45) +
        '    tl.fromTo("#ar-frame", {scale:0.86, opacity:0}, {scale:1, opacity:1, duration:0.36, ease:"back.out(1.6)"}, 0.78);\n'
        '    tl.fromTo("#ar-img", {scale:1.18}, {scale:1.03, duration:3.80, ease:"none", transformOrigin:"55% 55%"}, 0.78);\n'
        + pop("#ar-d1", 0.90)
        + pop("#ar-dt", 1.17)
        + bounce_in("#ar-sub", 1.56, y_from=38)
    )
    S["arranque"] = (4.68, scene("arranque", 4.68, body, js))

    # ---------------------------------------------------------------- 2. SECUENCIA CRONOLOGICA CON CONTADOR (cortes rapidos de 0.50 s)
    n_caps = len(TIMELINE_CAPS)
    step = 0.50  # Cortes rapidos entre 0.4 y 0.6 s
    ev_dur = round(n_caps * step, 2)  # 8.00 s

    body = (
        f'    <div id="ev-bg" class="clip abs" data-start="0" data-duration="{ev_dur:.2f}" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#285648,#140c08 82%)"></div>\n'
        f'    <div id="ev-hdr" class="plate clip" data-start="0.02" data-duration="{ev_dur - 0.02:.2f}" data-track-index="1" '
        'style="top:110px;z-index:12">EVOLUCIÓN DIARIA</div>\n'
        f'    <div id="ev-bar-bg" class="clip abs" data-start="0.02" data-duration="{ev_dur - 0.02:.2f}" data-track-index="2" '
        'style="left:60px;top:1555px;width:960px;height:28px;background:#24140b;border:4px solid #f2b33d;border-radius:16px;overflow:hidden;z-index:12">\n'
        '      <div id="ev-bar-fill" class="abs" style="left:0;top:0;width:960px;height:100%;background:linear-gradient(90deg,#e0533c,#f2b33d,#5cc46d);transform-origin:left center"></div>\n'
        '    </div>\n'
        f'    <div id="ev-cap" class="big clip" data-start="0.02" data-duration="{ev_dur - 0.02:.2f}" data-track-index="3" '
        'style="top:1615px;font-size:48px;color:#fff4dc;z-index:12">DE PROTOTIPO A RESTAURANTE VIVO</div>\n'
    )
    js = (
        '    tl.fromTo("#ev-hdr", {x:-800}, {x:0, duration:0.30, ease:"back.out(1.4)"}, 0.02);\n'
        f'    tl.fromTo("#ev-bar-fill", {{scaleX:0.04}}, {{scaleX:1.0, duration:{ev_dur - 0.06:.2f}, ease:"none"}}, 0.02);\n'
    )

    for i, (cid, date_str, _src) in enumerate(TIMELINE_CAPS):
        st = round(i * step, 2)
        d = round(ev_dur - st, 2) if i == n_caps - 1 else round(step, 2)
        mode_cls = "pix" if cid not in ("c03_fachada", "c08_telefono") else ""
        body += (
            f'    <div id="ev-f{i}" class="clip abs" data-start="{st:.2f}" data-duration="{d:.2f}" '
            f'data-track-index="{4 + i % 2}" style="left:54px;top:290px;width:972px;height:960px;'
            f'border:8px solid #f2b33d;border-radius:28px;overflow:hidden;background:#0e0805;box-shadow:0 14px 0 rgba(0,0,0,.45);z-index:6">\n'
            f'      <img id="ev-im{i}" class="abs {mode_cls}" src="assets/capturas/{cid}.png" '
            f'style="left:0;top:0;width:100%;height:100%;object-fit:contain">\n'
            f'    </div>\n'
            f'    <div id="ev-dt{i}" class="badge clip" data-start="{st:.2f}" data-duration="{d:.2f}" '
            f'data-track-index="{6 + i % 2}" style="left:290px;top:1340px;width:500px;background:#3b2418;'
            f'color:#f2b33d;border-color:#f2b33d;font-size:52px;z-index:12">{date_str}</div>\n'
        )
        js += (
            f'    tl.fromTo("#ev-im{i}", {{scale:1.06}}, {{scale:1.0, duration:{d:.2f}, ease:"power1.out", transformOrigin:"50% 50%"}}, {st:.2f});\n'
            f'    tl.fromTo("#ev-dt{i}", {{scale:0.9, y:8}}, {{scale:1, y:0, duration:0.12, ease:"back.out(2.0)"}}, {st:.2f});\n'
        )
    S["evolucion"] = (ev_dur, scene("evolucion", ev_dur, body, js))

    # ---------------------------------------------------------------- 3. COMPARACION ANTES Y DESPUES APILADA (COCINA + COMEDOR) (9.36 s = 24 beats)
    # Mitad 1 (0 - 4.68 s): COCINA | Mitad 2 (4.68 - 9.36 s): COMEDOR
    body = (
        '    <div id="cm-bg" class="clip abs" data-start="0" data-duration="9.36" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 45%,#4a2c1b,#140c08 82%)"></div>\n'
        '    <div id="cm-t1" class="big clip" data-start="0.02" data-duration="4.66" data-track-index="1" '
        'style="top:95px;font-size:84px;color:#fff4dc;z-index:12">COCINA: ANTES Y DESPUÉS</div>\n'
        '    <div id="cm-k-a" class="clip abs" data-start="0.02" data-duration="4.66" data-track-index="2" '
        'style="left:54px;top:270px;width:972px;height:540px;border:7px solid #e0533c;border-radius:26px;overflow:hidden;background:#0e0805;z-index:6">\n'
        '      <img id="cm-k-ai" class="abs pix" src="assets/capturas/cmp_cocina_antes.png" style="left:0;top:0;width:100%;height:100%;object-fit:cover">\n'
        '      <div class="abs" style="left:20px;top:20px;padding:10px 24px;background:#e0533c;border:4px solid #3b2418;border-radius:16px;color:#fff4dc;font-size:38px">ANTES</div>\n'
        '    </div>\n'
        '    <div id="cm-k-d" class="clip abs" data-start="0.39" data-duration="4.29" data-track-index="3" '
        'style="left:54px;top:845px;width:972px;height:540px;border:7px solid #5cc46d;border-radius:26px;overflow:hidden;background:#0e0805;z-index:6">\n'
        '      <img id="cm-k-di" class="abs pix" src="assets/capturas/cmp_cocina_despues.png" style="left:0;top:0;width:100%;height:100%;object-fit:cover">\n'
        '      <div class="abs" style="left:20px;top:20px;padding:10px 24px;background:#5cc46d;border:4px solid #3b2418;border-radius:16px;color:#140c08;font-size:38px">DESPUÉS</div>\n'
        '    </div>\n'
        '    <div id="cm-k-sub" class="big clip" data-start="0.78" data-duration="3.90" data-track-index="4" '
        'style="top:1440px;font-size:52px;color:#f2b33d;z-index:10">MÁS ESTACIONES, CERO LÍOS</div>\n'

        '    <div id="cm-t2" class="big clip" data-start="4.68" data-duration="4.68" data-track-index="1" '
        'style="top:95px;font-size:82px;color:#fff4dc;z-index:12">COMEDOR: ANTES Y DESPUÉS</div>\n'
        '    <div id="cm-c-a" class="clip abs" data-start="4.68" data-duration="4.68" data-track-index="2" '
        'style="left:54px;top:270px;width:972px;height:540px;border:7px solid #e0533c;border-radius:26px;overflow:hidden;background:#0e0805;z-index:6">\n'
        '      <img id="cm-c-ai" class="abs pix" src="assets/capturas/cmp_comedor_antes.png" style="left:0;top:0;width:100%;height:100%;object-fit:cover">\n'
        '      <div class="abs" style="left:20px;top:20px;padding:10px 24px;background:#e0533c;border:4px solid #3b2418;border-radius:16px;color:#fff4dc;font-size:38px">ANTES</div>\n'
        '    </div>\n'
        '    <div id="cm-c-d" class="clip abs" data-start="5.07" data-duration="4.29" data-track-index="3" '
        'style="left:54px;top:845px;width:972px;height:540px;border:7px solid #5cc46d;border-radius:26px;overflow:hidden;background:#0e0805;z-index:6">\n'
        '      <img id="cm-c-di" class="abs pix" src="assets/capturas/cmp_comedor_despues.png" style="left:0;top:0;width:100%;height:100%;object-fit:cover">\n'
        '      <div class="abs" style="left:20px;top:20px;padding:10px 24px;background:#5cc46d;border:4px solid #3b2418;border-radius:16px;color:#140c08;font-size:38px">DESPUÉS</div>\n'
        '    </div>\n'
        '    <div id="cm-c-sub" class="big clip" data-start="5.46" data-duration="3.90" data-track-index="4" '
        'style="top:1440px;font-size:52px;color:#f2b33d;z-index:10">MESAS RÚSTICAS Y AMBIENTE COZY</div>\n'
    )
    js = (
        slam("#cm-t1", 0.02) +
        '    tl.fromTo("#cm-k-a", {x:-500, opacity:0}, {x:0, opacity:1, duration:0.36, ease:"back.out(1.4)"}, 0.02);\n'
        '    tl.fromTo("#cm-k-d", {x:500, opacity:0}, {x:0, opacity:1, duration:0.36, ease:"back.out(1.4)"}, 0.39);\n'
        '    tl.fromTo("#cm-k-ai", {scale:1.06}, {scale:1.0, duration:4.5, ease:"none"}, 0.02);\n'
        '    tl.fromTo("#cm-k-di", {scale:1.06}, {scale:1.0, duration:4.2, ease:"none"}, 0.39);\n'
        + bounce_in("#cm-k-sub", 0.78, y_from=35)
        + slam("#cm-t2", 4.68) +
        '    tl.fromTo("#cm-c-a", {x:-500, opacity:0}, {x:0, opacity:1, duration:0.36, ease:"back.out(1.4)"}, 4.68);\n'
        '    tl.fromTo("#cm-c-d", {x:500, opacity:0}, {x:0, opacity:1, duration:0.36, ease:"back.out(1.4)"}, 5.07);\n'
        '    tl.fromTo("#cm-c-ai", {scale:1.06}, {scale:1.0, duration:4.5, ease:"none"}, 4.68);\n'
        '    tl.fromTo("#cm-c-di", {scale:1.06}, {scale:1.0, duration:4.2, ease:"none"}, 5.07);\n'
        + bounce_in("#cm-c-sub", 5.46, y_from=35)
    )
    cm_html = add_flash(scene("comparacion", 9.36, body, js), "cm", 4.68)
    S["comparacion"] = (9.36, cm_html)

    # ---------------------------------------------------------------- 4. GAMEPLAY BORRADOR (27.30 - 34.32 s, 7.02 s = 18 beats)
    body = (
        '    <div id="gp-bg" class="clip abs" data-start="0" data-duration="7.02" data-track-index="0" style="inset:0">\n'
        '      <img class="abs" src="assets/capturas/bg_blur.png" style="left:0;top:0;width:1080px;height:1920px;object-fit:cover">\n'
        '    </div>\n'
        '    <div id="gp-hdr" class="plate clip" data-start="0" data-duration="7.02" data-track-index="1" '
        'style="top:110px;z-index:12">ASÍ SE JUEGA HOY</div>\n'
        '    <video id="gp-vid" class="clip abs" src="assets/clips/gameplay_borrador.mp4" '
        'data-start="0" data-duration="7.02" data-media-start="3.53" data-track-index="2" '
        'muted playsinline style="left:165px;top:240px;width:750px;height:1333px;border:8px solid #f2b33d;border-radius:34px;background:#000;box-shadow:0 18px 0 rgba(0,0,0,.5);object-fit:cover;z-index:6"></video>\n'
        '    <div id="gp-sub" class="big clip" data-start="0.39" data-duration="6.63" data-track-index="4" '
        'style="top:1625px;font-size:54px;color:#f2b33d;z-index:10">COCINA, SIRVE Y HAZ CRECER TU LOCAL</div>\n'
    )
    js = (
        '    tl.fromTo("#gp-hdr", {x:-800}, {x:0, duration:0.34, ease:"back.out(1.4)"}, 0.02);\n'
        '    tl.fromTo("#gp-vid", {scale:0.9, opacity:0.85}, {scale:1, opacity:1, duration:0.36, ease:"back.out(1.5)"}, 0.02);\n'
        + bounce_in("#gp-sub", 0.39, y_from=38)
    )
    S["gameplay"] = (7.02, scene("gameplay", 7.02, body, js))

    # ---------------------------------------------------------------- 5. CIERRE: LOGO RESERVADO + PROXIMAMENTE PC Y CELULAR (34.32 - 40.17 s, 5.85 s = 15 beats)
    has_logo = os.path.exists(os.path.join(ASSETS, "logo.png"))
    if has_logo:
        logo_block = (
            '      <img id="cl-logo" class="abs" src="assets/logo.png" '
            'style="left:190px;top:240px;width:700px;height:420px;object-fit:contain">\n'
        )
        logo_js = '    tl.fromTo("#cl-logo", {scale:1.6, opacity:0}, {scale:1, opacity:1, duration:0.42, ease:"back.out(2.0)"}, 0.02);\n'
    else:
        logo_block = (
            '      <div id="cl-logo" class="big" style="top:310px;font-size:126px;color:#f2b33d">VILLA DEL CHEF</div>\n'
            '      <div id="cl-tag" class="big" style="top:605px;font-size:48px;color:#fff4dc">BUENA COMIDA, HISTORIAS CHILENAS</div>\n'
        )
        logo_js = slam("#cl-logo", 0.02) + bounce_in("#cl-tag", 0.39, y_from=30)

    chibis = ["nico", "andrea", "seba", "millaray", "mario"]
    chibi_html = ""
    chibi_js = ""
    for i, key in enumerate(chibis):
        x = 65 + i * 185
        y = 1230 + (i % 2) * 18
        chibi_html += (f'      <img id="cl-c{i}" class="abs pix" src="assets/chibi/{key}_cheer.png" '
                       f'style="left:{x}px;top:{y}px;width:210px;height:210px">\n')
        chibi_js += f'    tl.fromTo("#cl-c{i}", {{y:200, opacity:0}}, {{y:0, opacity:1, duration:0.36, ease:"back.out(1.6)"}}, {0.78 + i * 0.08:.2f});\n'

    body = (
        '    <div id="cl-bg" class="clip abs" data-start="0" data-duration="5.85" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 38%,#5a3622,#140c08 82%);overflow:hidden">\n'
        + logo_block +
        '      <div id="cl-t1" class="big" style="top:840px;font-size:102px;color:#fff4dc">PRÓXIMAMENTE</div>\n'
        '      <div id="cl-t2" class="big" style="top:975px;font-size:66px;color:#f2b33d">PC Y CELULAR</div>\n'
        + chibi_html +
        '      <div id="cl-follow" class="badge" style="left:290px;top:1500px;width:500px;background:#f2b33d;color:#3b2418;font-size:48px">¡SÍGUENOS!</div>\n'
        '      <div id="cl-fade" class="abs" style="inset:0;background:#000;opacity:0"></div>\n'
        '    </div>\n'
    )
    js = (
        logo_js
        + slam("#cl-t1", 0.78)
        + bounce_in("#cl-t2", 1.17, y_from=35)
        + chibi_js
        + pop("#cl-follow", 1.95)
        + '    tl.fromTo("#cl-fade", {opacity:0}, {opacity:1, duration:0.55, ease:"none"}, 5.30);\n'
    )
    S["cierre"] = (5.85, scene("cierre", 5.85, body, js))

    return S


def main():
    copy_assets()
    write_hyperframes_json()
    S = build_scenes()

    ORDER = ["arranque", "evolucion", "comparacion", "gameplay", "cierre"]
    WIPES = {"evolucion": "ev", "comparacion": "cm", "gameplay": "gp", "cierre": "cl"}
    FLASHES = {"evolucion": "ev", "comparacion": "cm", "gameplay": "gp", "cierre": "cl"}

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
        ("arranque", 0.02, "impact", 0.8),
        ("arranque", 0.90, "touch_pop", 0.45),
        ("evolucion", 0.02, "whoosh_a", 0.45),
        ("comparacion", 0.02, "whoosh_b", 0.45),
        ("comparacion", 4.68, "impact", 0.65),
        ("gameplay", 0.02, "whoosh_a", 0.45),
        ("cierre", 0.02, "impact", 0.7),
        ("cierre", 0.78, "level_up", 0.55),
        ("cierre", 1.95, "coin_clink", 0.5),
    ]
    # Pops suaves en saltos de fecha de la secuencia cronologica
    step = 0.50
    for i in range(1, len(TIMELINE_CAPS)):
        SFX.append(("evolucion", round(i * step, 2), "touch_pop", 0.28))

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

    has_logo = os.path.exists(os.path.join(ASSETS, "logo.png"))
    print(f"[OK] evolucion_v1 generado: {TOTAL:.2f} s | Capturas: {len(TIMELINE_CAPS)} | Logo PNG: {has_logo}")
    print("Escenas:", starts)


if __name__ == "__main__":
    main()
