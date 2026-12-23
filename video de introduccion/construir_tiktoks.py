# -*- coding: utf-8 -*-
"""Genera los 3 proyectos HyperFrames verticales (1080x1920) para TikTok:
  1) tiktok_hora_punta   (~20 s)
  2) tiktok_huerto_mesa  (~20 s)
  3) tiktok_elige_chef   (~18 s)
Reutiliza los assets de trailer_maestro/assets/ y mantiene el estilo oficial
(Fredoka, #3b2418, #fff4dc, #f2b33d, #1f5c5a, pixelated) con zona segura TikTok.
"""
import json
import math
import os
import shutil
import wave
from PIL import Image

ROOT = os.path.dirname(os.path.abspath(__file__))
SRC_ASSETS = os.path.join(ROOT, "trailer_maestro", "assets")


def img_size(rel):
    return Image.open(os.path.join(SRC_ASSETS, rel)).size


def wav_dur(name):
    with wave.open(os.path.join(SRC_ASSETS, "audio", f"{name}.wav")) as wf:
        return round(wf.getnframes() / wf.getframerate() - 0.01, 2)


COMMON_CSS = """
@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
*{margin:0;padding:0;box-sizing:border-box}
html,body{width:1080px;height:1920px;overflow:hidden;background:#140c08}
#root{position:relative;width:1080px;height:1920px;overflow:hidden;background:#140c08;font-family:'Fredoka',sans-serif;font-weight:700}
.pix{image-rendering:pixelated}
.abs{position:absolute}
.big{position:absolute;left:40px;width:1000px;text-align:center;color:#fff4dc;letter-spacing:0.01em;
 -webkit-text-stroke:14px #3b2418;paint-order:stroke fill;text-shadow:0 10px 0 #24140b;line-height:1.05}
.plate{position:absolute;left:0;padding:22px 48px 22px 54px;display:inline-flex;align-items:center;
 background:#3b2418;border:6px solid #f2b33d;border-left:none;border-radius:0 36px 36px 0;color:#fff4dc;
 font-size:56px;white-space:nowrap;box-shadow:0 10px 0 rgba(0,0,0,.38)}
.bubble{position:absolute;background:#fffaf0;color:#3b2418;border:6px solid #3b2418;border-radius:30px;
 padding:18px 30px;font-size:42px;white-space:nowrap;box-shadow:0 8px 0 rgba(0,0,0,.3)}
.frame-box{position:absolute;left:40px;width:1000px;height:760px;border:8px solid #f2b33d;border-radius:28px;
 overflow:hidden;background:#0e0805;box-shadow:0 16px 0 rgba(0,0,0,.45)}
.clip-in{position:absolute;inset:0;width:100%;height:100%;object-fit:cover}
"""


def setup_project(proj_name, needed_rels):
    pdir = os.path.join(ROOT, proj_name)
    adir = os.path.join(pdir, "assets")
    os.makedirs(adir, exist_ok=True)
    # Always copy font
    needed = set(needed_rels) | {"fonts/Fredoka-Bold.ttf"}
    for rel in needed:
        src = os.path.join(SRC_ASSETS, rel)
        dst = os.path.join(adir, rel)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if not os.path.exists(dst) or os.path.getsize(dst) != os.path.getsize(src):
            shutil.copy2(src, dst)
    hf_cfg = {
        "$schema": "https://hyperframes.heygen.com/schema/hyperframes.json",
        "paths": {"blocks": "compositions", "components": "compositions/components", "assets": "assets"},
        "media": {"autoProxy": True},
        "authoringSkill": "hyperframes",
    }
    with open(os.path.join(pdir, "hyperframes.json"), "w", encoding="utf-8") as f:
        json.dump(hf_cfg, f, indent=2)
    return pdir


def write_html(pdir, cid, dur, body, js, aud_html):
    html = f"""<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1080, height=1920" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>{COMMON_CSS}</style>
  </head>
  <body>
    <div id="root" data-composition-id="{cid}" data-start="0" data-duration="{dur:.2f}"
         data-width="1080" data-height="1920" data-layout-allow-overflow data-layout-allow-overlap>
{body}
{aud_html}    </div>
    <script>
      const tl = gsap.timeline({{ paused: true }});
{js}
      window.__timelines = window.__timelines || {{}};
      window.__timelines["{cid}"] = tl;
      tl.seek(0);
    </script>
  </body>
</html>
"""
    with open(os.path.join(pdir, "index.html"), "w", encoding="utf-8") as f:
        f.write(html)


def slam(sel, t, out=None):
    s = (f'      tl.fromTo("{sel}", {{scale:2.1, opacity:0}}, {{scale:1, opacity:1, duration:0.28, ease:"expo.out"}}, {t:.2f});\n'
         f'      tl.fromTo("{sel}", {{y:0}}, {{y:8, duration:0.05, yoyo:true, repeat:5, ease:"none"}}, {t + 0.28:.2f});\n')
    if out is not None:
        s += f'      tl.to("{sel}", {{y:-50, opacity:0, duration:0.18, ease:"power2.in"}}, {out:.2f});\n'
    return s


def pop(sel, t, d=0.3, ease="back.out(2.1)"):
    return f'      tl.fromTo("{sel}", {{scale:0, opacity:0}}, {{scale:1, opacity:1, duration:{d}, ease:"{ease}"}}, {t:.2f});\n'


def frames(prefix, key, t0, t1, step=0.12, h=700, left=140, bottom=0):
    html = ""
    for i in range(1, 6):
        html += (f'        <img id="{prefix}{i}" class="abs" src="assets/cast/{key}/s{i}.png" '
                 f'style="height:{h}px;left:{left}px;bottom:{bottom}px;opacity:{1 if i == 1 else 0}">\n')
    js = ""
    t, k = t0 + step, 1
    while t < t1 - 0.01:
        nxt = k % 5 + 1
        js += f'      tl.set("#{prefix}{k}", {{opacity:0}}, {t:.2f}); tl.set("#{prefix}{nxt}", {{opacity:1}}, {t:.2f});\n'
        k, t = nxt, t + step
    return html, js


def build_sfx(sfx_list):
    html, lanes = "", {}
    for i, (st, name, v) in enumerate(sorted(sfx_list, key=lambda x: x[0])):
        d = wav_dur(name)
        lane = 3
        while lanes.get(lane, -1) > st:
            lane += 1
        lanes[lane] = st + d
        html += (f'      <audio id="sfx{i}" class="clip" src="assets/audio/{name}.wav" '
                 f'data-start="{st:.2f}" data-duration="{d:.2f}" data-volume="{v}" data-track-index="{lane}"></audio>\n')
    return html


def build_closing(t_start, dur=4.6, prefix="cl"):
    """Cierre vertical seguro para TikTok: logo + PRÓXIMAMENTE + ¡SÍGUENOS! (evita 250px inferiores y franja derecha)."""
    chibis = ["nico", "andrea", "seba", "millaray", "mario"]
    body = (f'      <div id="{prefix}-wrap" class="clip abs" data-start="{t_start:.2f}" data-duration="{dur:.2f}" data-track-index="0" '
            f'style="inset:0;background:radial-gradient(circle at 50% 35%,#4a2c1b,#140c08 82%);overflow:hidden">\n'
            f'        <img id="{prefix}-art" class="abs" src="assets/art/keyart.png" '
            f'style="left:-210px;top:110px;width:1500px;height:845px;border-radius:24px">\n'
            f'        <div class="abs" style="left:0;top:730px;width:1080px;height:1190px;'
            f'background:linear-gradient(rgba(20,12,8,0) 0%,rgba(20,12,8,.98) 14%,#140c08 22%)"></div>\n'
            f'        <div id="{prefix}-t1" class="big" style="top:960px;font-size:108px;color:#f2b33d">PRÓXIMAMENTE</div>\n'
            f'        <div id="{prefix}-t2" class="big" style="top:1095px;font-size:48px;-webkit-text-stroke:8px #3b2418">PC · CELULAR</div>\n')
    js = (f'      tl.fromTo("#{prefix}-art", {{scale:1.0}}, {{scale:1.06, duration:{dur:.2f}, ease:"none", transformOrigin:"50% 25%"}}, {t_start:.2f});\n' +
          slam(f"#{prefix}-t1", t_start + 0.35) +
          f'      tl.fromTo("#{prefix}-t2", {{y:24, opacity:0}}, {{y:0, opacity:1, duration:0.3, ease:"expo.out"}}, {t_start + 0.75:.2f});\n')
    for i, key in enumerate(chibis):
        x = 60 + i * 175
        y = 1185 + (i % 2) * 18
        body += (f'        <img id="{prefix}-c{i}" class="abs pix" src="assets/chibi/{key}_cheer.png" '
                 f'style="left:{x}px;top:{y}px;width:230px;height:230px">\n')
        js += f'      tl.fromTo("#{prefix}-c{i}", {{y:220, opacity:0}}, {{y:0, opacity:1, duration:0.38, ease:"back.out(1.6)"}}, {t_start + 0.55 + i * 0.08:.2f});\n'
    # ¡SÍGUENOS! en zona segura: y=1475 (445px libres abajo) y x=140..720 (libre franja derecha TikTok)
    body += (f'        <div id="{prefix}-follow" class="bubble" '
             f'style="left:210px;top:1475px;width:500px;text-align:center;background:#f2b33d;font-size:54px">¡SÍGUENOS!</div>\n'
             f'        <div id="{prefix}-fade" class="abs" style="inset:0;background:#000;opacity:0"></div>\n'
             f'      </div>\n')
    js += (pop(f"#{prefix}-follow", t_start + 1.45) +
           f'      tl.fromTo("#{prefix}-fade", {{opacity:0}}, {{opacity:1, duration:0.45, ease:"none"}}, {t_start + dur - 0.45:.2f});\n')
    return body, js


# =====================================================================
# 1) TIKTOK: HORA PUNTA (~20.0 s)
# =====================================================================
def make_hora_punta():
    needed = {
        "clips/c_rush1.mp4", "clips/c_rush2.mp4", "clips/c_order.mp4", "clips/c_cook.mp4",
        "clips/c_panlisto.mp4", "clips/c_serve.mp4", "clips/c_kitchen.mp4", "clips/c_milagros.mp4",
        "ui/mil_tiempo_lento.png", "ui/ui_icon_heart_3d.png",
        "chibi/chef_plate.png", "chibi/andrea_front.png", "chibi/andrea_cheer.png",
        "chibi/nico_cheer.png", "chibi/seba_cheer.png", "chibi/millaray_cheer.png", "chibi/mario_cheer.png",
        "art/keyart.png", "audio/hora_pico.mp3",
        "audio/impact.wav", "audio/whoosh_a.wav", "audio/whoosh_b.wav", "audio/level_up.wav",
        "audio/dish_ready.wav", "audio/coin_clink.wav",
    } | {f"cast/andrea/s{i}.png" for i in range(1, 6)}
    pdir = setup_project("tiktok_hora_punta", needed)

    # 0.0 - 2.2: Gancho inmediato con Andrea enojada + ¡HORA PUNTA! + micro-temblor
    body = ('      <div id="hp-bg" class="clip abs" data-start="0" data-duration="10.8" data-track-index="0" '
            'style="inset:0;background:radial-gradient(circle at 50% 45%,#3b2418,#140c08 85%)"></div>\n'
            '      <div id="hp-stress" class="clip abs" data-start="0" data-duration="10.8" data-track-index="1" '
            'style="inset:0;z-index:12;pointer-events:none;box-shadow:inset 0 0 150px rgba(210,36,24,0.8);opacity:0.25"></div>\n')
    js = ('      tl.fromTo("#hp-stress", {opacity:0.2}, {opacity:0.85, duration:0.32, yoyo:true, repeat:27, ease:"sine.inOut"}, 0.1);\n')

    # Video clips in crisp centered 1000x760 window (y=520..1280) with stress shake
    cuts = [
        ("c_rush1", 2.2, 0.0, True),
        ("c_order", 0.7, 1.0, True),
        ("c_rush2", 0.7, 0.5, True),
        ("c_cook", 0.6, 1.2, True),
        ("c_panlisto", 0.6, 0.6, True),
        ("c_serve", 0.6, 1.2, True),
        ("c_kitchen", 0.6, 1.5, True),
        ("c_rush2", 0.6, 2.2, True),
        ("c_rush1", 2.0, 1.6, True),
    ]
    # Insert Andrea diagonal card from 2.2 to 4.4 inside a pause of cuts
    # Wait: let's keep 0-2.2 hook, 2.2-4.4 Andrea diagonal card, 4.4-10.8 rapid cuts!
    body += ('      <video id="hp-v0" class="clip abs" src="assets/clips/c_rush1.mp4" data-start="0" data-duration="2.2" '
             'data-media-start="0" data-track-index="2" muted playsinline '
             'style="left:40px;top:500px;width:1000px;height:760px;object-fit:cover;border:8px solid #f2b33d;border-radius:28px;z-index:4"></video>\n'
             '      <div id="hp-t0" class="big clip" data-start="0.05" data-duration="2.15" data-track-index="3" '
             'style="top:210px;font-size:132px;z-index:8">¡HORA PUNTA!</div>\n'
             '      <div id="hp-sub0" class="big clip" data-start="0.3" data-duration="1.9" data-track-index="4" '
             'style="top:1320px;font-size:66px;color:#f2b33d;z-index:8">¿PUEDES CON EL CAOS?</div>\n')
    js += (slam("#hp-t0", 0.05, 1.95) +
           '      tl.fromTo("#hp-v0", {scale:1.05, x:-8, y:5, rotation:-0.6}, {scale:1.02, x:8, y:-5, rotation:0.6, duration:0.14, yoyo:true, repeat:13, ease:"sine.inOut"}, 0.05);\n'
           '      tl.fromTo("#hp-sub0", {y:25, opacity:0}, {y:0, opacity:1, duration:0.25, ease:"expo.out"}, 0.3);\n')

    # 2.2 - 4.4: Andrea diagonal panel + bubble
    fh, fj = frames("hp-a", "andrea", 2.2, 4.4, h=860, left=240, bottom=0)
    body += ('      <div id="hp-pan" class="clip abs" data-start="2.2" data-duration="2.2" data-track-index="2" '
             'style="inset:0;z-index:14;background:#140c08">\n'
             '        <div class="abs" style="inset:0;background:#1f5c5a;clip-path:polygon(0 18%,100% 6%,100% 100%,0 100%)"></div>\n'
             '        <div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(0 18%,100% 6%,100% 7.8%,0 19.8%)"></div>\n'
             '        <div class="abs" style="left:60px;top:360px;width:960px;height:1260px;overflow:hidden">\n' + fh + '        </div>\n'
             '        <div id="hp-aname" class="big" style="top:1430px;font-size:108px">ANDREA</div>\n'
             '      </div>\n'
             '      <div id="hp-abub" class="bubble clip" data-start="2.55" data-duration="1.85" data-track-index="3" '
             'style="left:70px;top:240px;font-size:48px;z-index:16">«¡Oiga, chef! ¿Y mi pedido?»</div>\n')
    js += ('      tl.fromTo("#hp-pan", {y:1400}, {y:0, duration:0.34, ease:"expo.out"}, 2.2);\n' + fj +
           '      tl.fromTo("#hp-aname", {x:-60, opacity:0}, {x:0, opacity:1, duration:0.25, ease:"expo.out"}, 2.4);\n' +
           pop("#hp-abub", 2.55))

    # 4.4 - 10.8: Cortes rápidos con efecto de estrés
    rapid = [("c_order", 0.75, 1.0), ("c_rush2", 0.75, 0.5), ("c_cook", 0.65, 1.2), ("c_panlisto", 0.65, 0.6),
             ("c_serve", 0.65, 1.2), ("c_kitchen", 0.55, 1.5), ("c_rush2", 0.60, 2.2), ("c_rush1", 1.80, 1.2)]
    t = 4.4
    shake_pat = [(-12, 7, -0.8), (12, -7, 0.8), (-10, -8, -0.6), (10, 8, 0.7)]
    for i, (c, d, m) in enumerate(rapid):
        st = round(t, 2)
        body += (f'      <video id="hp-r{i}" class="clip abs" src="assets/clips/{c}.mp4" data-start="{st}" data-duration="{d}" '
                 f'data-media-start="{m}" data-track-index="2" muted playsinline '
                 f'style="left:40px;top:500px;width:1000px;height:760px;object-fit:cover;border:8px solid #e0533c;border-radius:28px;z-index:4"></video>\n')
        sx, sy, rot = shake_pat[i % len(shake_pat)]
        steps = max(2, int(round(d / 0.12)))
        step_d = round(d / steps, 3)
        js += f'      tl.fromTo("#hp-r{i}", {{scale:1.06, x:{sx}, y:{sy}, rotation:{rot}}}, {{scale:1.03, x:{-sx}, y:{-sy}, rotation:{-rot}, duration:{step_d}, yoyo:true, repeat:{steps - 1}, ease:"sine.inOut"}}, {st});\n'
        t += d
    # Placa y textos en zona segura (arriba y abajo-centro encima de 1620)
    body += ('      <div id="hp-pl" class="plate clip" data-start="4.4" data-duration="6.4" data-track-index="3" '
             'style="top:170px;border-color:#e0533c;z-index:8">HORA PUNTA</div>\n'
             '      <div id="hp-ot" class="big clip" data-start="4.5" data-duration="1.6" data-track-index="4" '
             'style="top:320px;font-size:126px;z-index:9">¡OTRA VEZ!</div>\n'
             '      <div id="hp-pa" class="big clip" data-start="8.5" data-duration="2.3" data-track-index="4" '
             'style="top:1320px;font-size:94px;color:#ff8a6a;z-index:9">¡LA PACIENCIA SE ACABA!</div>\n')
    js += ('      tl.fromTo("#hp-pl", {x:-600}, {x:0, duration:0.35, ease:"expo.out"}, 4.4);\n' +
           slam("#hp-ot", 4.5, 5.9) + slam("#hp-pa", 8.5))

    # 10.8 - 15.4: Milagros (solo fila superior de c_milagros) + Tiempo Lento + Andrea celebra
    body += ('      <div id="hp-mbg" class="clip abs" data-start="10.8" data-duration="1.6" data-track-index="0" '
             'style="inset:0;background:#140c08"></div>\n'
             '      <video id="hp-mv" class="clip abs" src="assets/clips/c_milagros.mp4" data-start="10.8" data-duration="1.6" '
             'data-media-start="0.3" data-track-index="2" muted playsinline '
             'style="left:40px;top:480px;width:1000px;height:470px;object-fit:cover;object-position:50% 15%;border:8px solid #f2b33d;border-radius:28px;z-index:4"></video>\n'
             '      <div id="hp-mp" class="plate clip" data-start="10.85" data-duration="1.55" data-track-index="3" '
             'style="top:210px;z-index:8">¡USA UN MILAGRO!</div>\n'
             '      <div id="hp-ms" class="clip abs" data-start="12.4" data-duration="3.0" data-track-index="1" '
             'style="inset:0;z-index:10;background:radial-gradient(circle at 50% 40%,#3f9a92,#123b39 78%)">\n'
             '        <img id="hp-mic" class="abs pix" src="assets/ui/mil_tiempo_lento.png" style="left:420px;top:210px;width:240px;height:240px">\n'
             '        <div id="hp-mlab" class="big" style="top:470px;font-size:86px">TIEMPO LENTO</div>\n'
             '        <img id="hp-chef" class="abs pix" src="assets/chibi/chef_plate.png" style="left:80px;top:860px;width:460px;height:460px">\n'
             '        <img id="hp-an1" class="abs pix" src="assets/chibi/andrea_front.png" style="left:540px;top:860px;width:460px;height:460px">\n'
             '        <img id="hp-an2" class="abs pix" src="assets/chibi/andrea_cheer.png" style="left:540px;top:860px;width:460px;height:460px;opacity:0">\n'
             '        <div id="hp-cbub" class="bubble" style="left:70px;top:730px;font-size:56px">«¡Tranqui!»</div>\n')
    js += ('      tl.fromTo("#hp-mp", {x:-600}, {x:0, duration:0.35, ease:"expo.out"}, 10.85);\n' +
           pop("#hp-mic", 12.45, 0.36) +
           '      tl.fromTo("#hp-mlab", {y:24, opacity:0}, {y:0, opacity:1, duration:0.28, ease:"expo.out"}, 12.6);\n'
           '      tl.fromTo("#hp-chef", {x:-500}, {x:0, duration:0.42, ease:"expo.out"}, 12.65);\n' +
           pop("#hp-cbub", 13.05) +
           '      tl.set("#hp-an1", {opacity:0}, 13.6); tl.set("#hp-an2", {opacity:1}, 13.6);\n')
    for i in range(3):
        body += (f'        <img id="hp-h{i}" class="abs pix" src="assets/ui/ui_icon_heart_3d.png" '
                 f'style="left:{580 + i * 110}px;top:{760 - (i % 2) * 35}px;width:112px;height:112px">\n')
        js += f'      tl.fromTo("#hp-h{i}", {{y:40, scale:0, opacity:0}}, {{y:0, scale:1, opacity:1, duration:0.3, ease:"back.out(2.2)"}}, {13.65 + i * 0.1:.2f});\n'
    body += '      </div>\n'

    # 15.4 - 20.0: Cierre oficial
    c_body, c_js = build_closing(15.4, 4.6, "hp-cl")
    body += c_body
    js += c_js

    mus = '      <audio id="mus" class="clip" src="assets/audio/hora_pico.mp3" data-start="0" data-duration="20.00" data-media-start="20" data-volume="0.45" data-fade-in="0.2" data-fade-out="1.6" data-track-index="1"></audio>\n'
    sfx = build_sfx([
        (0.08, "impact", 0.85), (2.22, "whoosh_a", 0.5), (4.42, "impact", 0.75),
        (8.52, "impact", 0.65), (10.82, "whoosh_b", 0.5), (12.45, "level_up", 0.55),
        (13.62, "dish_ready", 0.55), (15.75, "impact", 0.7), (16.85, "coin_clink", 0.5),
    ])
    write_html(pdir, "tiktok_hora_punta", 20.0, body, js, mus + sfx)


# =====================================================================
# 2) TIKTOK: DEL HUERTO A LA MESA (~20.0 s)
# =====================================================================
def make_huerto_mesa():
    ings = ["tomate", "ing_choclo", "ing_palta", "ing_cebolla", "ing_papa_entera", "ing_lettuce_cosechada", "ing_porotos"]
    dishes = [
        ("rec_completo_italiano", "Completo italiano"), ("rec_empanada_pino", "Empanada de pino"),
        ("rec_cazuela", "Cazuela"), ("rec_pastel_choclo", "Pastel de choclo"),
        ("rec_sopaipillas_pasadas", "Sopaipillas pasadas"), ("rec_mote_huesillos", "Mote con huesillos"),
        ("rec_humitas", "Humitas"), ("rec_pan_amasado", "Pan amasado"),
        ("rec_asado_parrillero", "Asado"), ("rec_paila_marina", "Paila marina"),
        ("rec_charquican", "Charquicán"), ("rec_leche_asada", "Leche asada"),
    ]
    needed = (
        {f"farm/{i}.png" for i in ings}
        | {f"food/{d[0]}.png" for d in dishes}
        | {"clips/c_cook.mp4", "clips/c_panlisto.mp4", "clips/c_serve.mp4", "ui/ui_icon_coin_3d.png",
           "chibi/nico_cheer.png", "chibi/andrea_cheer.png", "chibi/seba_cheer.png",
           "chibi/millaray_cheer.png", "chibi/mario_cheer.png", "art/keyart.png",
           "audio/sonido_de_fondo_de_dia.mp3", "audio/crop_harvest.wav", "audio/cooking_sizzle.wav",
           "audio/dish_ready.wav", "audio/coin_clink.wav", "audio/touch_pop.wav", "audio/whoosh_a.wav", "audio/impact.wav"}
    )
    pdir = setup_project("tiktok_huerto_mesa", needed)

    # 0.0 - 3.2: Gancho — DEL HUERTO… con 7 ingredientes en órbita vertical
    body = ('      <div id="hm-hu" class="clip abs" data-start="0" data-duration="3.2" data-track-index="0" '
            'style="inset:0;background:radial-gradient(circle at 50% 52%,#fff3d6,#e2bf82 82%)">\n'
            '        <div id="hm-ht" class="big" style="top:220px;font-size:112px">DEL HUERTO…</div>\n')
    js = '      tl.fromTo("#hm-ht", {scale:1.5, opacity:0}, {scale:1, opacity:1, duration:0.32, ease:"expo.out"}, 0.08);\n'
    for i, n in enumerate(ings):
        w, h = img_size(f"farm/{n}.png")
        w, h = w * 3 // 5, h * 3 // 5
        ang = -math.pi / 2 + i * 2 * math.pi / len(ings)
        cx, cy = 540 + 340 * math.cos(ang), 960 + 380 * math.sin(ang)
        body += (f'        <img id="hm-i{i}" class="abs pix" src="assets/farm/{n}.png" '
                 f'style="left:{540 - w / 2:.0f}px;top:{960 - h / 2:.0f}px;width:{w}px;height:{h}px">\n')
        t = round(0.25 + i * 0.07, 2)
        js += (f'      tl.fromTo("#hm-i{i}", {{x:0, y:0, scale:0.2, opacity:0}}, {{x:{cx - 540:.0f}, y:{cy - 960:.0f}, scale:1, opacity:1, duration:0.45, ease:"back.out(1.7)"}}, {t});\n'
               f'      tl.to("#hm-i{i}", {{x:0, y:0, scale:0.15, opacity:0, duration:0.35, ease:"power3.in"}}, {2.55 + i * 0.02:.2f});\n')
    body += '      </div>\n'

    # 3.2 - 6.4: …DIRECTO AL SARTÉN + HORNEA, FRÍE, ASA…
    body += ('      <div id="hm-ckbg" class="clip abs" data-start="3.2" data-duration="3.2" data-track-index="0" '
             'style="inset:0;background:radial-gradient(circle at 50% 45%,#3b2418,#140c08 85%)"></div>\n'
             '      <video id="hm-cv1" class="clip abs" src="assets/clips/c_cook.mp4" data-start="3.2" data-duration="2.0" '
             'data-media-start="0" data-track-index="2" muted playsinline '
             'style="left:40px;top:500px;width:1000px;height:760px;object-fit:cover;border:8px solid #f2b33d;border-radius:28px;z-index:4"></video>\n'
             '      <video id="hm-cv2" class="clip abs" src="assets/clips/c_panlisto.mp4" data-start="5.2" data-duration="1.2" '
             'data-media-start="0.2" data-track-index="2" muted playsinline '
             'style="left:40px;top:500px;width:1000px;height:760px;object-fit:cover;border:8px solid #f2b33d;border-radius:28px;z-index:4"></video>\n'
             '      <div id="hm-cp1" class="plate clip" data-start="3.25" data-duration="1.95" data-track-index="3" '
             'style="top:220px;z-index:8">…DIRECTO AL SARTÉN</div>\n'
             '      <div id="hm-cp2" class="plate clip" data-start="5.2" data-duration="1.2" data-track-index="3" '
             'style="top:220px;z-index:8">HORNEA, FRÍE, ASA…</div>\n')
    js += ('      tl.fromTo("#hm-cp1", {x:-600}, {x:0, duration:0.35, ease:"expo.out"}, 3.25);\n'
           '      tl.fromTo("#hm-cp2", {x:-600}, {x:0, duration:0.3, ease:"expo.out"}, 5.2);\n')

    # 6.4 - 11.4: Grilla vertical 3x4 RECETAS DE ACÁ (en zona segura y=340..1580)
    body += ('      <div id="hm-rg" class="clip abs" data-start="6.4" data-duration="5.0" data-track-index="1" '
             'style="inset:0;z-index:6;background:radial-gradient(circle at 50% 50%,#5a3622,#24140b 80%)">\n'
             '        <div id="hm-rt" class="big" style="top:175px;font-size:102px">RECETAS DE ACÁ</div>\n')
    js += '      tl.fromTo("#hm-rt", {scale:1.4, opacity:0}, {scale:1, opacity:1, duration:0.3, ease:"expo.out"}, 6.42);\n'
    for i, (n, lab) in enumerate(dishes):
        col, row = i % 3, i // 3
        cx = 70 + col * 310
        cy = 340 + row * 310
        w, h = img_size(f"food/{n}.png")
        w, h = w * 4 // 7, h * 4 // 7
        body += (f'        <div id="hm-d{i}" class="abs" style="left:{cx}px;top:{cy}px;width:290px;height:285px">\n'
                 f'          <img class="abs pix" src="assets/food/{n}.png" style="left:{145 - w / 2:.0f}px;top:{175 - h}px;width:{w}px;height:{h}px">\n'
                 f'          <div class="abs" style="left:0;top:188px;width:290px;text-align:center;font-size:{28 if len(lab) < 17 else 24}px;'
                 f'color:#fff4dc;background:#3b2418;border:4px solid #f2b33d;border-radius:18px;padding:8px 4px">{lab}</div>\n'
                 f'        </div>\n')
        js += pop(f"#hm-d{i}", round(6.55 + i * 0.1, 2), 0.28)
    body += '      </div>\n'

    # 11.4 - 15.4: SIRVE Y COBRA + monedas + ¡Y LA PROPINA!
    body += ('      <div id="hm-svbg" class="clip abs" data-start="11.4" data-duration="4.0" data-track-index="0" '
             'style="inset:0;background:radial-gradient(circle at 50% 45%,#3b2418,#140c08 85%)"></div>\n'
             '      <video id="hm-svv" class="clip abs" src="assets/clips/c_serve.mp4" data-start="11.4" data-duration="4.0" '
             'data-media-start="0.8" data-playback-rate="0.7" data-track-index="2" muted playsinline '
             'style="left:40px;top:500px;width:1000px;height:760px;object-fit:cover;object-position:62% 50%;border:8px solid #f2b33d;border-radius:28px;z-index:4"></video>\n'
             '      <div id="hm-svp" class="plate clip" data-start="11.45" data-duration="3.95" data-track-index="3" '
             'style="top:220px;z-index:8">SIRVE Y COBRA</div>\n')
    js += '      tl.fromTo("#hm-svp", {x:-500}, {x:0, duration:0.3, ease:"expo.out"}, 11.45);\n'
    for i in range(3):
        t = round(12.2 + i * 0.25, 2)
        body += (f'      <img id="hm-c{i}" class="clip abs pix" src="assets/ui/ui_icon_coin_3d.png" data-start="{t}" data-duration="{15.4 - t:.2f}" '
                 f'data-track-index="{4 + i}" style="left:{320 + i * 130}px;top:1320px;width:128px;height:128px;z-index:8">\n')
        js += f'      tl.fromTo("#hm-c{i}", {{y:60, scale:0.2, opacity:0}}, {{y:-30, scale:1, opacity:1, duration:0.38, ease:"back.out(2.2)"}}, {t});\n'
    body += ('      <div id="hm-svb" class="bubble clip" data-start="13.0" data-duration="2.4" data-track-index="7" '
             'style="left:210px;top:1450px;background:#f2b33d;font-size:52px;z-index:9">¡Y LA PROPINA!</div>\n')
    js += pop("#hm-svb", 13.0)

    # 15.4 - 20.0: Cierre oficial
    c_body, c_js = build_closing(15.4, 4.6, "hm-cl")
    body += c_body
    js += c_js

    mus = '      <audio id="mus" class="clip" src="assets/audio/sonido_de_fondo_de_dia.mp3" data-start="0" data-duration="20.00" data-media-start="12" data-volume="0.85" data-fade-in="0.2" data-fade-out="1.6" data-track-index="1"></audio>\n'
    sfx = build_sfx([
        (0.25, "crop_harvest", 0.6), (2.55, "whoosh_a", 0.45), (3.25, "cooking_sizzle", 0.45),
        (5.25, "dish_ready", 0.55), (6.55, "touch_pop", 0.5), (12.22, "coin_clink", 0.55),
        (12.47, "coin_clink", 0.5), (12.72, "coin_clink", 0.5), (15.75, "impact", 0.7), (16.85, "coin_clink", 0.5),
    ])
    write_html(pdir, "tiktok_huerto_mesa", 20.0, body, js, mus + sfx)


# =====================================================================
# 3) TIKTOK: ELIGE TU CHEF (~18.0 s)
# =====================================================================
def make_elige_chef():
    CAST29 = [
        "alex", "amaro", "andrea", "andres_arica", "bastian", "belial", "benja_bacaba", "camilo", "carlos",
        "conny", "dafne", "dana", "diego_serena", "diego_vallenar", "duvan", "erin", "jorge", "juan", "mario",
        "maty_hermano", "mauricio", "millaray", "nico", "nikol", "rafa", "seba", "sebas", "tori", "zack",
    ]
    NAMES = {"seba": "Seba", "andrea": "Andrea", "juan": "Juan", "millaray": "Millaray",
             "nico": "Nico", "dafne": "Dafne", "mario": "Mario", "conny": "Conny"}
    needed = (
        {"clips/c_select.mp4", "art/keyart.png", "audio/sonido_de_fondo_de_dia.mp3",
         "audio/touch_pop.wav", "audio/whoosh_a.wav", "audio/impact.wav", "audio/coin_clink.wav"}
        | {f"chibi/{k}_front.png" for k in CAST29}
        | {f"chibi/{k}_cheer.png" for k in ["nico", "andrea", "seba", "millaray", "mario"]}
        | {f"cast/{k}/s{i}.png" for k in NAMES for i in range(1, 6)}
    )
    pdir = setup_project("tiktok_elige_chef", needed)

    # 0.0 - 2.8: Gancho — Selector real + ELIGE TU CHEF
    body = ('      <div id="ec-bg" class="clip abs" data-start="0" data-duration="2.8" data-track-index="0" '
            'style="inset:0;background:radial-gradient(circle at 50% 45%,#3b2418,#140c08 85%)"></div>\n'
            '      <video id="ec-v" class="clip abs" src="assets/clips/c_select.mp4" data-start="0" data-duration="2.8" '
            'data-media-start="0.3" data-track-index="2" muted playsinline '
            'style="left:40px;top:460px;width:1000px;height:760px;object-fit:cover;border:8px solid #f2b33d;border-radius:28px;z-index:4"></video>\n'
            '      <div id="ec-t" class="big clip" data-start="0.1" data-duration="2.7" data-track-index="3" '
            'style="top:210px;font-size:120px;z-index:8">ELIGE TU CHEF</div>\n'
            '      <div id="ec-sub" class="big clip" data-start="0.4" data-duration="2.4" data-track-index="4" '
            'style="top:1310px;font-size:66px;color:#f2b33d;z-index:8">¿QUIÉN COCINA HOY?</div>\n')
    js = slam("#ec-t", 0.1) + '      tl.fromTo("#ec-sub", {y:24, opacity:0}, {y:0, opacity:1, duration:0.3, ease:"expo.out"}, 0.4);\n'

    # 2.8 - 8.4: 4 parejas en paneles diagonales horizontales (arriba vs abajo, 1.4s cada pareja)
    pairs = [("seba", "andrea", "#1f5c5a", "#b8432f"), ("juan", "millaray", "#d08a1e", "#1f5c5a"),
             ("nico", "dafne", "#b8432f", "#5b3a8c"), ("mario", "conny", "#5b3a8c", "#d08a1e")]
    for i, (a, b, ca, cb) in enumerate(pairs):
        t0 = 2.8 + i * 1.4
        fa, ja = frames(f"ec{i}a", a, t0, t0 + 1.4, h=700, left=80, bottom=0)
        fb, jb = frames(f"ec{i}b", b, t0, t0 + 1.4, h=700, left=420, bottom=0)
        body += (f'      <div id="ec-p{i}" class="clip abs" data-start="{t0:.2f}" data-duration="1.4" data-track-index="2" '
                 f'style="inset:0;z-index:6;background:#140c08">\n'
                 f'        <div id="ec-top{i}" class="abs" style="inset:0;clip-path:polygon(0 0,100% 0,100% 47%,0 57%)">'
                 f'<div class="abs" style="inset:0;background:{ca}"></div>\n'
                 f'          <div class="abs" style="left:0;top:150px;width:1080px;height:760px;overflow:hidden">\n{fa}          </div>\n'
                 f'          <div class="abs" style="right:110px;top:270px;font-size:96px;color:#fff4dc;-webkit-text-stroke:12px #3b2418;paint-order:stroke fill">{NAMES[a]}</div>\n'
                 f'        </div>\n'
                 f'        <div id="ec-bot{i}" class="abs" style="inset:0;clip-path:polygon(0 57%,100% 47%,100% 100%,0 100%)">'
                 f'<div class="abs" style="inset:0;background:{cb}"></div>\n'
                 f'          <div class="abs" style="left:0;top:920px;width:1080px;height:720px;overflow:hidden">\n{fb}          </div>\n'
                 f'          <div class="abs" style="left:80px;top:1410px;font-size:96px;color:#fff4dc;-webkit-text-stroke:12px #3b2418;paint-order:stroke fill">{NAMES[b]}</div>\n'
                 f'        </div>\n'
                 f'        <div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(0 56.4%,100% 46.4%,100% 47.6%,0 57.6%)"></div>\n'
                 f'      </div>\n')
        js += (f'      tl.fromTo("#ec-top{i}", {{x:-600}}, {{x:0, duration:0.24, ease:"expo.out"}}, {t0:.2f});\n'
               f'      tl.fromTo("#ec-bot{i}", {{x:600}}, {{x:0, duration:0.24, ease:"expo.out"}}, {t0:.2f});\n' + ja + jb)

    # 8.4 - 13.4: Grilla de los 29 amigos (5 cols x 6 filas, y=310..1580, zona segura)
    body += ('      <div id="ec-grid" class="clip abs" data-start="8.4" data-duration="5.0" data-track-index="2" '
             'style="inset:0;z-index:8;background:radial-gradient(circle at 50% 50%,#5a3622,#24140b 78%)">\n'
             '        <div id="ec-gt" class="big" style="top:165px;font-size:88px">29 AMIGOS PARA ELEGIR</div>\n')
    js += '      tl.fromTo("#ec-gt", {y:-30, opacity:0}, {y:0, opacity:1, duration:0.3, ease:"expo.out"}, 8.42);\n'
    for idx, key in enumerate(CAST29):
        col, row = idx % 5, idx // 5
        x0 = 80 + col * 184 if row < 5 else 172 + col * 184
        y0 = 330 + row * 210
        body += (f'        <img id="ec-g{idx}" class="abs pix" src="assets/chibi/{key}_front.png" '
                 f'style="left:{x0}px;top:{y0}px;width:192px;height:192px">\n')
        js += pop(f"#ec-g{idx}", round(8.55 + idx * 0.04, 2), 0.25)
    body += '      </div>\n'

    # 13.4 - 18.0: Cierre oficial
    c_body, c_js = build_closing(13.4, 4.6, "ec-cl")
    body += c_body
    js += c_js

    mus = '      <audio id="mus" class="clip" src="assets/audio/sonido_de_fondo_de_dia.mp3" data-start="0" data-duration="18.00" data-media-start="12" data-volume="0.85" data-fade-in="0.2" data-fade-out="1.6" data-track-index="1"></audio>\n'
    sfx = build_sfx([
        (0.1, "impact", 0.7), (2.82, "whoosh_a", 0.45), (4.22, "whoosh_a", 0.45),
        (5.62, "whoosh_a", 0.45), (7.02, "whoosh_a", 0.45), (8.55, "touch_pop", 0.55),
        (13.75, "impact", 0.7), (14.85, "coin_clink", 0.5),
    ])
    write_html(pdir, "tiktok_elige_chef", 18.0, body, js, mus + sfx)


if __name__ == "__main__":
    make_hora_punta()
    make_huerto_mesa()
    make_elige_chef()
    print("[OK] Generados 3 proyectos TikTok verticales (1080x1920): tiktok_hora_punta, tiktok_huerto_mesa, tiktok_elige_chef")

