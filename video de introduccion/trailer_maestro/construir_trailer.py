# -*- coding: utf-8 -*-
"""Genera index.html y compositions/*.html del trailer maestro (guion v2, sin voz).
Ejecutar desde trailer_maestro/:  python construir_trailer.py
Todo el arte viene del juego (assets/ lo arma preparar_assets.py)."""
import os

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
A = os.path.join(HERE, "assets")
os.makedirs(os.path.join(HERE, "compositions"), exist_ok=True)


def size(rel):
    return Image.open(os.path.join(A, rel)).size


COMMON_CSS = """
@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
#root{position:absolute;inset:0;overflow:hidden;background:#140c08;font-family:'Fredoka',sans-serif;font-weight:700}
.full{position:absolute;left:0;top:0;width:1920px;height:1080px;object-fit:cover}
.pix{image-rendering:pixelated}
.abs{position:absolute}
.big{position:absolute;left:0;width:1920px;text-align:center;color:#fff4dc;letter-spacing:0.01em;
 -webkit-text-stroke:18px #3b2418;paint-order:stroke fill;text-shadow:0 12px 0 #24140b;line-height:1}
.plate{position:absolute;left:0;top:64px;height:186px;padding:0 70px 0 96px;display:flex;align-items:center;
 background:#3b2418;border:6px solid #f2b33d;border-left:none;border-radius:0 44px 44px 0;color:#fff4dc;
 font-size:80px;white-space:nowrap;box-shadow:0 10px 0 rgba(0,0,0,.35)}
.plate.low{top:auto;bottom:70px}
.bubble{position:absolute;background:#fffaf0;color:#3b2418;border:6px solid #3b2418;border-radius:34px;
 padding:22px 40px;font-size:58px;white-space:nowrap;box-shadow:0 8px 0 rgba(0,0,0,.3)}
.shade{position:absolute;left:0;width:1920px}
"""


def scene(cid, dur, body, script):
    return f"""<template>
  <style>{COMMON_CSS}</style>
  <div id="root" data-composition-id="{cid}" data-width="1920" data-height="1080" data-duration="{dur}"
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


def video(vid, clip, start, dur, mstart=0.0, rate=None, z=0):
    r = f' data-playback-rate="{rate}"' if rate else ""
    return (f'    <video id="{vid}" class="clip full" src="assets/clips/{clip}.mp4" data-start="{start}" '
            f'data-duration="{dur}" data-media-start="{mstart}"{r} data-track-index="0" muted playsinline '
            f'style="z-index:{z}"></video>\n')


def plate_in(sel, t, out=None):
    s = f'    tl.fromTo("{sel}", {{x:-1300}}, {{x:0, duration:0.45, ease:"expo.out"}}, {t});\n'
    if out is not None:
        s += f'    tl.to("{sel}", {{x:-1300, duration:0.24, ease:"power2.in"}}, {out});\n'
    return s


def slam(sel, t, out=None):
    s = (f'    tl.fromTo("{sel}", {{scale:2.3, opacity:0}}, {{scale:1, opacity:1, duration:0.3, ease:"expo.out"}}, {t});\n'
         f'    tl.fromTo("{sel}", {{y:0}}, {{y:10, duration:0.05, yoyo:true, repeat:5, ease:"none"}}, {t + 0.3});\n')
    if out is not None:
        s += f'    tl.to("{sel}", {{y:-70, opacity:0, duration:0.2, ease:"power2.in"}}, {out});\n'
    return s


def pop(sel, t, d=0.32, ease="back.out(2.2)"):
    return f'    tl.fromTo("{sel}", {{scale:0, opacity:0}}, {{scale:1, opacity:1, duration:{d}, ease:"{ease}"}}, {t});\n'


def frames(prefix, key, t0, t1, step=0.12, h=820, left=0, bottom=0, extra=""):
    """5 cuadros del saludo apilados; se alternan con tl.set (determinista)."""
    html = ""
    for i in range(1, 6):
        html += (f'      <img id="{prefix}{i}" class="abs" src="assets/cast/{key}/s{i}.png" '
                 f'style="height:{h}px;left:{left}px;bottom:{bottom}px;opacity:{1 if i == 1 else 0};{extra}">\n')
    js = ""
    t, k = t0 + step, 1
    while t < t1 - 0.01:
        nxt = k % 5 + 1
        js += f'    tl.set("#{prefix}{k}", {{opacity:0}}, {t:.2f}); tl.set("#{prefix}{nxt}", {{opacity:1}}, {t:.2f});\n'
        k, t = nxt, t + step
    return html, js



def add_wipe(html, prefix):
    """Cortinilla diagonal estilo del juego que destapa la escena (0-0.45 s)."""
    div = (f'    <div id="{prefix}-wipe" class="clip abs" data-start="0" data-duration="0.5" data-track-index="9" '
           f'style="left:-300px;top:0;width:2600px;height:1080px;z-index:60">'
           f'<div class="abs" style="inset:0;background:#3b2418;clip-path:polygon(12% 0,100% 0,100% 100%,0 100%)"></div>'
           f'<div class="abs" style="inset:0;background:#1f5c5a;clip-path:polygon(12% 0,42% 0,30% 100%,0 100%)"></div>'
           f'<div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(41% 0,43% 0,31% 100%,29% 100%)"></div></div>\n')
    js = f'    tl.fromTo("#{prefix}-wipe", {{x:0}}, {{x:2700, duration:0.45, ease:"power3.in"}}, 0.02);\n'
    html = html.replace('  </div>\n  <script>', div + '  </div>\n  <script>', 1)
    return html.replace("    window.__timelines[", js + "    window.__timelines[", 1)

NAMES = {"seba": "Seba", "andrea": "Andrea", "juan": "Juan", "millaray": "Millaray", "nico": "Nico",
         "dafne": "Dafne", "mario": "Mario", "conny": "Conny"}
CAST29 = ["alex", "amaro", "andrea", "andres_arica", "bastian", "belial", "benja_bacaba", "camilo", "carlos",
          "conny", "dafne", "dana", "diego_serena", "diego_vallenar", "duvan", "erin", "jorge", "juan", "mario",
          "maty_hermano", "mauricio", "millaray", "nico", "nikol", "rafa", "seba", "sebas", "tori", "zack"]

S = {}  # id -> (dur, html)

# ---------------------------------------------------------------- 1 HOOK
fh, fj = frames("hk-a", "andrea", 2.1, 4.0, h=860, left=560)
body = (video("hk-v", "c_rush1", 0, 4.0) +
        '    <div id="hk-title" class="big clip" data-start="0" data-duration="2.2" data-track-index="1" '
        'style="top:800px;font-size:200px;z-index:5">¡HORA PUNTA!</div>\n'
        '    <div id="hk-panel" class="clip abs" data-start="2.1" data-duration="1.9" data-track-index="1" '
        'style="left:780px;top:0;width:1140px;height:1080px;z-index:6">\n'
        '      <div class="abs" style="inset:0;background:#1f5c5a;clip-path:polygon(22% 0,100% 0,100% 100%,0 100%)"></div>\n'
        '      <div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(22% 0,25% 0,3% 100%,0 100%)"></div>\n'
        + fh +
        '      <div id="hk-name" class="abs" style="left:250px;bottom:70px;color:#fff4dc;font-size:120px;'
        '-webkit-text-stroke:16px #3b2418;paint-order:stroke fill;text-shadow:0 10px 0 #24140b">ANDREA</div>\n'
        '    </div>\n'
        '    <div id="hk-bub" class="bubble clip" data-start="2.45" data-duration="1.55" data-track-index="2" '
        'style="left:470px;top:40px;z-index:7">«¡Oiga, chef! ¿Y mi pedido?»</div>\n'
        '    <div id="hk-black" class="clip abs" data-start="4.0" data-duration="1.6" data-track-index="0" '
        'style="inset:0;background:#000;z-index:9"></div>\n'
        '    <div id="hk-first" class="big clip" data-start="4.08" data-duration="1.52" data-track-index="1" '
        'style="top:480px;font-size:84px;-webkit-text-stroke:0;text-shadow:none;z-index:10">PRIMERO, LO PRIMERO…</div>\n')
js = (slam("#hk-title", 0.12, 1.9) +
      '    tl.fromTo("#hk-panel", {x:1300}, {x:0, duration:0.38, ease:"expo.out"}, 2.1);\n' + fj +
      '    tl.fromTo("#hk-name", {x:-60, opacity:0}, {x:0, opacity:1, duration:0.3, ease:"expo.out"}, 2.35);\n' +
      pop("#hk-bub", 2.45) +
      '    tl.fromTo("#hk-first", {opacity:0, y:20}, {opacity:1, y:0, duration:0.35, ease:"power2.out"}, 4.08);\n')
S["hook"] = (5.6, scene("hook", 5.6, body, js))

# ---------------------------------------------------------------- 2 PUEBLO
body = (video("pb-v1", "c_street1", 0, 2.4, 0) + video("pb-v2", "c_plaza", 2.4, 2.6, 0.4) +
        '    <div id="pb-shade" class="shade clip" data-start="0" data-duration="5" data-track-index="1" '
        'style="bottom:0;height:420px;background:linear-gradient(rgba(20,12,8,0),rgba(20,12,8,.7));z-index:2"></div>\n'
        '    <div id="pb-t1" class="big clip" data-start="0.25" data-duration="4.75" data-track-index="2" '
        'style="top:760px;left:-420px;font-size:150px;z-index:5">UN PUEBLO.</div>\n'
        '    <div id="pb-t2" class="big clip" data-start="2.5" data-duration="2.5" data-track-index="3" '
        'style="top:760px;left:420px;font-size:150px;color:#f2b33d;z-index:5">UN LOCAL.</div>\n')
js = ('    tl.fromTo("#pb-t1", {y:60, opacity:0}, {y:0, opacity:1, duration:0.45, ease:"expo.out"}, 0.25);\n'
      '    tl.fromTo("#pb-t2", {y:60, opacity:0}, {y:0, opacity:1, duration:0.45, ease:"expo.out"}, 2.5);\n'
      '    tl.to("#pb-t1, #pb-t2", {opacity:0, duration:0.2}, 4.75);\n')
S["pueblo"] = (5.0, scene("pueblo", 5.0, body, js))

# ---------------------------------------------------------------- 3 ELIGE TU CHEF
body = video("ch-v", "c_select", 0, 2.6, 0.3)
body += ('    <div id="ch-shade" class="shade clip" data-start="0" data-duration="2.6" data-track-index="2" style="bottom:0;height:420px;background:linear-gradient(rgba(20,12,8,0),rgba(20,12,8,.9) 60%);z-index:3"></div>\n'
         '    <div id="ch-t" class="big clip" data-start="0.2" data-duration="2.4" data-track-index="1" '
         'style="top:850px;font-size:150px;z-index:5">ELIGE TU CHEF</div>\n')
js = '    tl.fromTo("#ch-t", {scale:1.6, opacity:0}, {scale:1, opacity:1, duration:0.35, ease:"expo.out"}, 0.2);\n'
pairs = [("seba", "andrea", "#1f5c5a", "#b8432f"), ("juan", "millaray", "#d08a1e", "#1f5c5a"),
         ("nico", "dafne", "#b8432f", "#5b3a8c"), ("mario", "conny", "#5b3a8c", "#d08a1e")]
for i, (a, b, ca, cb) in enumerate(pairs):
    t0 = 2.6 + i * 0.6
    fa, ja = frames(f"ch{i}a", a, t0, t0 + 0.6, h=900, left=150, extra="")
    fb, jb = frames(f"ch{i}b", b, t0, t0 + 0.6, h=900, left=1080, extra="")
    body += (f'    <div id="ch-p{i}" class="clip abs" data-start="{t0:.1f}" data-duration="0.6" data-track-index="1" '
             f'style="inset:0;z-index:4;background:#140c08">\n'
             f'      <div id="ch-l{i}" class="abs" style="inset:0;clip-path:polygon(0 0,57% 0,43% 100%,0 100%)">'
             f'<div class="abs" style="inset:0;background:{ca}"></div>\n{fa}'
             f'      <div class="abs" style="left:110px;bottom:60px;font-size:110px;color:#fff4dc;-webkit-text-stroke:14px #3b2418;'
             f'paint-order:stroke fill">{NAMES[a]}</div></div>\n'
             f'      <div id="ch-r{i}" class="abs" style="inset:0;clip-path:polygon(57% 0,100% 0,100% 100%,43% 100%)">'
             f'<div class="abs" style="inset:0;background:{cb}"></div>\n{fb}'
             f'      <div class="abs" style="right:110px;bottom:60px;font-size:110px;color:#fff4dc;-webkit-text-stroke:14px #3b2418;'
             f'paint-order:stroke fill">{NAMES[b]}</div></div>\n'
             f'      <div class="abs" style="inset:0;background:#f2b33d;clip-path:polygon(56.4% 0,57.6% 0,43.6% 100%,42.4% 100%)"></div>\n'
             f'    </div>\n')
    js += (f'    tl.fromTo("#ch-l{i}", {{x:-500}}, {{x:0, duration:0.2, ease:"expo.out"}}, {t0:.2f});\n'
           f'    tl.fromTo("#ch-r{i}", {{x:500}}, {{x:0, duration:0.2, ease:"expo.out"}}, {t0:.2f});\n' + ja + jb)
# grilla de los 29
body += ('    <div id="ch-grid" class="clip abs" data-start="5.0" data-duration="2.0" data-track-index="1" '
         'style="inset:0;z-index:4;background:radial-gradient(circle at 50% 55%,#5a3622,#24140b 75%)">\n'
         '      <div id="ch-g-t" class="big" style="top:70px;font-size:120px">29 AMIGOS PARA ELEGIR</div>\n')
rows = [CAST29[0:10], CAST29[10:20], CAST29[20:29]]
k = 0
for r, row in enumerate(rows):
    x0 = (1920 - (len(row) - 1) * 178) / 2 - 128
    for c, key in enumerate(row):
        body += (f'      <img id="ch-g{k}" class="abs pix" src="assets/chibi/{key}_front.png" '
                 f'style="width:256px;height:256px;left:{x0 + c * 178:.0f}px;top:{185 + r * 255}px">\n')
        js += pop(f"#ch-g{k}", round(5.1 + k * 0.025, 3), 0.28)
        k += 1
body += '    </div>\n'
js += '    tl.fromTo("#ch-g-t", {y:-40, opacity:0}, {y:0, opacity:1, duration:0.35, ease:"expo.out"}, 5.0);\n'
S["chef"] = (7.0, scene("chef", 7.0, body, js))

# ---------------------------------------------------------------- 4 CONSTRUCCION + EXPANSIONES
furn = [("plant_monstera", 1.0), ("chair_cushion_red_front", 0.25), ("table_round_cloth_front", 0.25),
        ("table_wood_cloth_front", 0.25), ("chair_wood_cloth_front", 0.25), ("plant_girasoles", 1.0)]
dims = [(round(size(f"furn/{n}.png")[0] * s), round(size(f"furn/{n}.png")[1] * s)) for n, s in furn]
gap = (1760 - sum(w for w, _ in dims)) / (len(dims) - 1)
body = (video("bd-v", "c_empty", 0, 4.8, 0, rate=0.45) +
        '    <div id="bd-shade" class="shade clip" data-start="0" data-duration="4.8" data-track-index="1" '
        'style="bottom:0;height:600px;background:linear-gradient(rgba(20,12,8,0),rgba(20,12,8,.88) 70%);z-index:2"></div>\n'
        '    <div id="bd-p1" class="plate clip" data-start="0.15" data-duration="2.6" data-track-index="2" style="z-index:6">TU RESTAURANTE,</div>\n'
        '    <div id="bd-p2" class="plate clip" data-start="2.6" data-duration="2.2" data-track-index="3" style="z-index:6;color:#f2b33d">TUS REGLAS.</div>\n')
js = plate_in("#bd-p1", 0.15, 2.45) + plate_in("#bd-p2", 2.6)
x = 80
for i, ((n, _), (w, h)) in enumerate(zip(furn, dims)):
    t = round(0.9 + i * 0.28, 2)
    body += (f'    <img id="bd-f{i}" class="clip abs pix" src="assets/furn/{n}.png" data-start="{t}" data-duration="{4.8 - t:.2f}" '
             f'data-track-index="{4 + i % 2}" style="left:{x:.0f}px;top:{1030 - h}px;width:{w}px;height:{h}px;z-index:4">\n')
    js += f'    tl.fromTo("#bd-f{i}", {{y:-900}}, {{y:0, duration:0.42, ease:"bounce.out"}}, {t});\n'
    x += w + gap
exps = [("exp_crops", "HUERTO"), ("exp_terrace", "TERRAZA"), ("exp_crafting", "TALLER"), ("exp_market", "MERCADO")]
body += ('    <div id="bd-ex" class="clip abs" data-start="4.8" data-duration="3.0" data-track-index="1" '
         'style="inset:0;z-index:8;background:radial-gradient(circle at 50% 60%,#4a2c1b,#1c110b 75%)">\n'
         '      <div id="bd-ex-t" class="big" style="top:120px;font-size:120px">¿TE QUEDA CHICO?</div>\n'
         '      <div id="bd-ex-t2" class="big" style="top:870px;font-size:120px;color:#f2b33d">¡AMPLÍALO!</div>\n')
for i, (ic, lab) in enumerate(exps):
    body += (f'      <div id="bd-c{i}" class="abs" style="left:{150 + i * 420}px;top:330px;width:360px;height:440px;'
             f'background:#f6e7c8;border:8px solid #3b2418;border-radius:30px;box-shadow:0 12px 0 rgba(0,0,0,.4);'
             f'display:flex;flex-direction:column;align-items:center;justify-content:center;gap:26px">'
             f'<img class="pix" src="assets/ui/{ic}.png" style="width:192px;height:192px">'
             f'<div style="font-size:60px;color:#3b2418">{lab}</div></div>\n')
    js += pop(f"#bd-c{i}", round(5.15 + i * 0.2, 2), 0.34)
body += '    </div>\n'
js += ('    tl.fromTo("#bd-ex", {opacity:0}, {opacity:1, duration:0.2}, 4.8);\n'
       '    tl.fromTo("#bd-ex-t", {y:-50, opacity:0}, {y:0, opacity:1, duration:0.35, ease:"expo.out"}, 4.85);\n' +
       slam("#bd-ex-t2", 6.15))
S["build"] = (7.8, scene("build", 7.8, body, js))

# ---------------------------------------------------------------- 5 HUERTO -> SARTEN
ings = ["tomate", "ing_choclo", "ing_palta", "ing_cebolla", "ing_papa_entera", "ing_lettuce_cosechada", "ing_porotos"]
body = ('    <div id="hu-bg" class="clip abs" data-start="0" data-duration="2.7" data-track-index="0" '
        'style="inset:0;background:radial-gradient(circle at 50% 58%,#fff3d6,#e2bf82 80%)">\n'
        '      <div id="hu-t" class="big" style="top:70px;font-size:140px">DEL HUERTO…</div>\n')
js = '    tl.fromTo("#hu-t", {y:-60, opacity:0}, {y:0, opacity:1, duration:0.4, ease:"expo.out"}, 0.1);\n'
import math
for i, n in enumerate(ings):
    w, h = size(f"farm/{n}.png")
    w, h = w * 2 // 3, h * 2 // 3
    ang = -math.pi / 2 + i * 2 * math.pi / len(ings) + 0.25
    cx, cy = 960 + 560 * math.cos(ang), 640 + 290 * math.sin(ang)
    body += (f'      <img id="hu-i{i}" class="abs pix" src="assets/farm/{n}.png" '
             f'style="left:{960 - w / 2:.0f}px;top:{640 - h / 2:.0f}px;width:{w}px;height:{h}px">\n')
    dx, dy = cx - 960, cy - 640
    t = round(0.3 + i * 0.07, 2)
    js += (f'    tl.fromTo("#hu-i{i}", {{x:0, y:0, scale:0.2, rotation:-40, opacity:0}}, '
           f'{{x:{dx:.0f}, y:{dy:.0f}, scale:1, rotation:0, opacity:1, duration:0.55, ease:"back.out(1.6)"}}, {t});\n'
           f'    tl.to("#hu-i{i}", {{x:0, y:0, scale:0.15, opacity:0, duration:0.4, ease:"power3.in"}}, {2.05 + i * 0.02:.2f});\n')
body += '    </div>\n'
body += (video("hu-v", "c_cook", 2.7, 3.3, 0, rate=0.68) +
         '    <div id="hu-p" class="plate clip" data-start="2.85" data-duration="3.15" data-track-index="2" style="z-index:6">…DIRECTO AL SARTÉN</div>\n')
js += plate_in("#hu-p", 2.85)
S["huerto"] = (6.0, scene("huerto", 6.0, body, js))

# ---------------------------------------------------------------- 6 COCINA + RECETAS
dishes = [("rec_completo_italiano", "Completo italiano"), ("rec_empanada_pino", "Empanada de pino"),
          ("rec_cazuela", "Cazuela"), ("rec_pastel_choclo", "Pastel de choclo"),
          ("rec_sopaipillas_pasadas", "Sopaipillas pasadas"), ("rec_mote_huesillos", "Mote con huesillos"),
          ("rec_humitas", "Humitas"), ("rec_pan_amasado", "Pan amasado"), ("rec_asado_parrillero", "Asado"),
          ("rec_paila_marina", "Paila marina"), ("rec_charquican", "Charquicán"), ("rec_leche_asada", "Leche asada")]
body = (video("co-v1", "c_order", 0, 2.2, 0, rate=0.95) + video("co-v2", "c_panlisto", 2.2, 1.8, 0.2) +
        '    <div id="co-p1" class="plate clip" data-start="0.15" data-duration="2.05" data-track-index="2" style="z-index:6">CON TU AYUDANTE</div>\n'
        '    <div id="co-p2" class="plate clip" data-start="2.2" data-duration="1.8" data-track-index="3" style="z-index:6">HORNEA, FRÍE, ASA…</div>\n'
        '    <div id="co-grid" class="clip abs" data-start="4.0" data-duration="4.0" data-track-index="1" '
        'style="inset:0;z-index:7;background:radial-gradient(circle at 50% 55%,#5a3622,#24140b 78%)">\n'
        '      <div id="co-t" class="big" style="top:60px;font-size:140px">RECETAS DE ACÁ</div>\n')
js = plate_in("#co-p1", 0.15) + plate_in("#co-p2", 2.2) + \
    '    tl.fromTo("#co-t", {scale:1.5, opacity:0}, {scale:1, opacity:1, duration:0.35, ease:"expo.out"}, 4.05);\n'
for i, (n, lab) in enumerate(dishes):
    w, h = size(f"food/{n}.png")
    w, h = w * 2 // 3, h * 2 // 3
    col, row = i % 6, i // 6
    cx = 175 + col * 314
    body += (f'      <div id="co-d{i}" class="abs" style="left:{cx - 150}px;top:{250 + row * 400}px;width:300px;height:370px">'
             f'<img class="abs pix" src="assets/food/{n}.png" style="left:{150 - w / 2:.0f}px;top:{240 - h}px;width:{w}px;height:{h}px">'
             f'<div class="abs" style="left:0;top:262px;width:300px;text-align:center;font-size:{34 if len(lab) < 17 else 30}px;'
             f'color:#fff4dc;background:#3b2418;border:4px solid #f2b33d;border-radius:20px;padding:10px 4px">{lab}</div></div>\n')
    js += pop(f"#co-d{i}", round(4.3 + i * 0.09, 2), 0.32)
body += '    </div>\n'
S["cocina"] = (8.0, scene("cocina", 8.0, body, js))

# ---------------------------------------------------------------- 7 SERVIR / COBRAR
body = (video("sv-v", "c_serve", 0, 3.5, 0.8, rate=0.8) +
        '    <div id="sv-p" class="plate clip" data-start="0" data-duration="3.5" data-track-index="2" style="z-index:6">SIRVE Y COBRA</div>\n')
js = '    tl.fromTo("#sv-p", {x:-300}, {x:0, duration:0.3, ease:"expo.out"}, 0);\n'
for i in range(3):
    t = round(1.0 + i * 0.25, 2)
    body += (f'    <img id="sv-c{i}" class="clip abs pix" src="assets/ui/ui_icon_coin_3d.png" data-start="{t}" data-duration="{3.5 - t:.2f}" '
             f'data-track-index="{3 + i}" style="left:{1420 + i * 70}px;top:420px;width:128px;height:128px;z-index:5">\n')
    js += (f'    tl.fromTo("#sv-c{i}", {{y:80, scale:0.3, opacity:0}}, {{y:{-190 - i * 30}, scale:1, opacity:1, duration:0.45, ease:"back.out(2)"}}, {t});\n'
           f'    tl.to("#sv-c{i}", {{opacity:0, y:{-260 - i * 30}, duration:0.3}}, {2.8 + i * 0.05:.2f});\n')
body += ('    <div id="sv-b" class="bubble clip" data-start="1.8" data-duration="1.7" data-track-index="6" '
         'style="left:1180px;top:640px;z-index:6;background:#f2b33d">¡Y LA PROPINA!</div>\n')
js += pop("#sv-b", 1.8)
S["serve"] = (3.5, scene("serve", 3.5, body, js))

# ---------------------------------------------------------------- 8 MAESTRIA / NIVEL
body = ('    <div id="pg-bg" class="clip abs" data-start="0" data-duration="4.0" data-track-index="1" style="inset:0;background:#24140b"></div>\n' + video("pg-v", "c_maestria", 0, 4.0, 0).replace('style="z-index:0"', 'style="z-index:2;transform:scale(.8);transform-origin:50% 2%"') +
        '    <div id="pg-t" class="big clip" data-start="2.25" data-duration="1.75" data-track-index="1" '
        'style="top:905px;font-size:130px;color:#f2b33d;z-index:5">¡SUBE DE NIVEL!</div>\n')
js = slam("#pg-t", 2.25)
S["progreso"] = (4.0, scene("progreso", 4.0, body, js))

# ---------------------------------------------------------------- 9 TELEFONO
apps = [("app_missions", "Misiones"), ("app_map", "Mapa"), ("app_music", "Radio"), ("app_recipebook", "Recetas"),
        ("app_messages", "Mensajes"), ("app_miracles", "Milagros"), ("app_album", "Álbum"), ("app_profile", "Perfil"),
        ("app_parcels", "Encargos")]
body = ('    <div id="ph-bg" class="clip abs" data-start="0" data-duration="4.4" data-track-index="0" '
        'style="inset:0;background:linear-gradient(160deg,#2a6b68,#0f2e2d)">\n'
        '      <div id="ph-t1" class="abs" style="left:130px;top:330px;font-size:150px;color:#fff4dc;-webkit-text-stroke:18px #3b2418;paint-order:stroke fill;text-shadow:0 12px 0 #24140b;line-height:1">EL PUEBLO</div>\n'
        '      <div id="ph-t2" class="abs" style="left:130px;top:520px;font-size:110px;color:#f2b33d;-webkit-text-stroke:16px #3b2418;paint-order:stroke fill;text-shadow:0 10px 0 #24140b;line-height:1">EN TU BOLSILLO</div>\n'
        '      <div id="ph-phone" class="abs" style="left:1170px;top:70px;width:560px;height:950px;background:#2a1a12;'
        'border:12px solid #3b2418;border-radius:70px;box-shadow:0 20px 0 rgba(0,0,0,.35)">\n'
        '        <div class="abs" style="left:18px;top:18px;right:18px;bottom:18px;background:#f6e7c8;border-radius:50px"></div>\n'
        '        <div class="abs" style="left:0;top:50px;width:536px;text-align:center;font-size:44px;color:#3b2418">Villa del Chef</div>\n')
js = ('    tl.fromTo("#ph-phone", {y:1100}, {y:0, duration:0.55, ease:"expo.out"}, 0.05);\n'
      '    tl.fromTo("#ph-t1", {x:-80, opacity:0}, {x:0, opacity:1, duration:0.4, ease:"expo.out"}, 0.35);\n'
      '    tl.fromTo("#ph-t2", {x:-80, opacity:0}, {x:0, opacity:1, duration:0.4, ease:"expo.out"}, 0.6);\n')
for i, (ic, lab) in enumerate(apps):
    col, row = i % 3, i // 3
    body += (f'        <div id="ph-a{i}" class="abs" style="left:{38 + col * 160}px;top:{150 + row * 250}px;width:140px;text-align:center">'
             f'<img class="pix" src="assets/ui/{ic}.png" style="width:128px;height:128px">'
             f'<div style="font-size:28px;color:#3b2418;margin-top:6px">{lab}</div></div>\n')
    js += pop(f"#ph-a{i}", round(0.75 + i * 0.08, 2), 0.3)
body += '      </div>\n    </div>\n'
S["phone"] = (4.4, scene("phone", 4.4, body, js))

# ---------------------------------------------------------------- 10 HORA PUNTA 2
cuts = [("c_order", 0.8, 1.0), ("c_rush2", 0.8, 0.5), ("c_cook", 0.6, 1.2), ("c_panlisto", 0.6, 0.6),
        ("c_serve", 0.6, 1.2), ("c_rush2", 0.6, 2.2), ("c_kitchen", 0.5, 1.5), ("c_rush2", 0.5, 3.4),
        ("c_rush1", 3.0, 0.8)]
body, t = "", 0.0
for i, (c, d, m) in enumerate(cuts):
    body += video(f"rs-v{i}", c, round(t, 2), d, m)
    t += d
body += ('    <div id="rs-p" class="plate clip" data-start="0" data-duration="8" data-track-index="2" '
         'style="z-index:6;border-color:#e0533c">HORA PUNTA</div>\n'
         '    <div id="rs-t" class="big clip" data-start="0.05" data-duration="1.5" data-track-index="3" '
         'style="top:800px;font-size:210px;z-index:7">¡OTRA VEZ!</div>\n'
         '    <div id="rs-t2" class="big clip" data-start="5.3" data-duration="2.7" data-track-index="3" '
         'style="top:820px;font-size:130px;color:#ff8a6a;z-index:7">¡LA PACIENCIA SE ACABA!</div>\n')
js = (plate_in("#rs-p", 0.0) + slam("#rs-t", 0.05, 1.35) + slam("#rs-t2", 5.3) +
      '    tl.fromTo("#rs-p", {scale:1}, {scale:1.04, duration:0.25, yoyo:true, repeat:13, ease:"sine.inOut", transformOrigin:"0% 50%"}, 0.5);\n')
S["rush"] = (8.0, scene("rush", 8.0, body, js))

# ---------------------------------------------------------------- 11 MILAGRO
body = (video("mi-v", "c_milagros", 0, 1.6, 0.3) +
        '    <div id="mi-p" class="plate low clip" data-start="0.1" data-duration="1.5" data-track-index="2" style="z-index:6">¡USA UN MILAGRO!</div>\n'
        '    <div id="mi-s" class="clip abs" data-start="1.6" data-duration="2.8" data-track-index="1" '
        'style="inset:0;z-index:5;background:radial-gradient(circle at 50% 40%,#3f9a92,#123b39 75%)">\n'
        '      <img id="mi-ic" class="abs pix" src="assets/ui/mil_tiempo_lento.png" style="left:832px;top:60px;width:256px;height:256px">\n'
        '      <div id="mi-lab" class="big" style="top:318px;font-size:84px">TIEMPO LENTO</div>\n'
        '      <img id="mi-chef" class="abs pix" src="assets/chibi/chef_plate.png" style="left:260px;top:440px;width:640px;height:640px">\n'
        '      <img id="mi-an1" class="abs pix" src="assets/chibi/andrea_front.png" style="left:1020px;top:440px;width:640px;height:640px">\n'
        '      <img id="mi-an2" class="abs pix" src="assets/chibi/andrea_cheer.png" style="left:1020px;top:440px;width:640px;height:640px;opacity:0">\n'
        '      <div id="mi-b" class="bubble" style="left:120px;top:520px;font-size:72px">«¡Tranqui!»</div>\n')
js = (plate_in("#mi-p", 0.1) +
      '    tl.fromTo("#mi-s", {opacity:0}, {opacity:1, duration:0.12}, 1.6);\n' +
      pop("#mi-ic", 1.7, 0.4) +
      '    tl.fromTo("#mi-ic", {rotation:-25}, {rotation:0, duration:0.5, ease:"back.out(2)"}, 1.7);\n'
      '    tl.fromTo("#mi-lab", {y:30, opacity:0}, {y:0, opacity:1, duration:0.3, ease:"expo.out"}, 1.85);\n'
      '    tl.fromTo("#mi-chef", {x:-700}, {x:0, duration:0.5, ease:"expo.out"}, 1.9);\n' +
      pop("#mi-b", 2.4) +
      '    tl.set("#mi-an1", {opacity:0}, 3.0); tl.set("#mi-an2", {opacity:1}, 3.0);\n')
for i in range(3):
    body += (f'      <img id="mi-h{i}" class="abs pix" src="assets/ui/ui_icon_heart_3d.png" '
             f'style="left:{1240 + i * 110}px;top:{470 - (i % 2) * 40}px;width:128px;height:128px">\n')
    js += (f'    tl.fromTo("#mi-h{i}", {{y:60, scale:0, opacity:0}}, {{y:0, scale:1, opacity:1, duration:0.35, ease:"back.out(2.4)"}}, {3.05 + i * 0.1:.2f});\n')
body += '    </div>\n'
S["milagro"] = (4.4, scene("milagro", 4.4, body, js))

# ---------------------------------------------------------------- 12 NOCHE
body = (video("no-v1", "c_nico", 0, 3.4, 0) +
        '    <div id="no-band" class="clip abs" data-start="0" data-duration="3.4" data-track-index="1" '
        'style="left:880px;top:0;width:1040px;height:1080px;background:#140d1c;border-left:8px solid #f2b33d;z-index:4">\n'
        '      <div id="no-q1" class="abs" style="left:90px;top:330px;font-size:76px;color:#fff4dc">«Le faltan tres cristales…</div>\n'
        '      <div id="no-q2" class="abs" style="left:90px;top:460px;font-size:76px;color:#fff4dc">¿Me ayudas a buscarlos?»</div>\n'
        '      <div id="no-q3" class="abs" style="left:90px;top:620px;font-size:54px;color:#f2b33d">— Nico</div>\n'
        '    </div>\n' +
        video("no-v2", "c_collar", 3.4, 2.2, 0) +
        '    <div id="no-black" class="clip abs" data-start="5.6" data-duration="2.0" data-track-index="0" style="inset:0;background:#000;z-index:8"></div>\n'
        '    <div id="no-t1" class="big clip" data-start="5.7" data-duration="1.9" data-track-index="1" '
        'style="top:380px;font-size:110px;-webkit-text-stroke:0;text-shadow:none;z-index:9">AL CERRAR,</div>\n'
        '    <div id="no-t2" class="big clip" data-start="6.1" data-duration="1.5" data-track-index="2" '
        'style="top:530px;font-size:110px;color:#f2b33d;-webkit-text-stroke:0;text-shadow:none;z-index:9">EMPIEZA OTRA HISTORIA.</div>\n')
js = ('    tl.fromTo("#no-band", {x:1100}, {x:0, duration:0.5, ease:"expo.out"}, 0.0);\n'
      '    tl.fromTo("#no-q1", {opacity:0, y:20}, {opacity:1, y:0, duration:0.4, ease:"power2.out"}, 0.45);\n'
      '    tl.fromTo("#no-q2", {opacity:0, y:20}, {opacity:1, y:0, duration:0.4, ease:"power2.out"}, 1.5);\n'
      '    tl.fromTo("#no-q3", {opacity:0}, {opacity:1, duration:0.3}, 2.0);\n'
      '    tl.fromTo("#no-t1", {opacity:0, y:24}, {opacity:1, y:0, duration:0.45, ease:"power2.out"}, 5.7);\n'
      '    tl.fromTo("#no-t2", {opacity:0, y:24}, {opacity:1, y:0, duration:0.45, ease:"power2.out"}, 6.1);\n')
S["noche"] = (7.6, scene("noche", 7.6, body, js))

# ---------------------------------------------------------------- 13 FINAL
line = ["rafa", "conny", "juan", "dafne", "nico", "andrea", "seba", "millaray", "mario", "tori", "zack", "carlos", "benja_bacaba"]
body = ('    <div id="fi-wrap" class="clip abs" data-start="0" data-duration="8" data-track-index="0" style="inset:0;overflow:hidden">\n'
        '      <img id="fi-art" class="abs" src="assets/art/keyart.png" style="left:-115px;top:-20px;width:2150px;height:1211px">\n'
        '      <div class="shade" style="bottom:0;height:520px;background:linear-gradient(rgba(20,12,8,0),rgba(20,12,8,.92) 70%)"></div>\n'
        '      <div id="fi-t1" class="big" style="top:470px;font-size:150px;color:#f2b33d">PRÓXIMAMENTE</div>\n'
        '      <div id="fi-t2" class="big" style="top:630px;font-size:64px;-webkit-text-stroke:10px #3b2418">PC · CELULAR</div>\n')
js = ('    tl.fromTo("#fi-art", {scale:1.0}, {scale:1.06, duration:8, ease:"none", transformOrigin:"50% 25%"}, 0);\n' +
      slam("#fi-t1", 2.6) +
      '    tl.fromTo("#fi-t2", {y:30, opacity:0}, {y:0, opacity:1, duration:0.35, ease:"expo.out"}, 3.1);\n')
sp = 140
x0 = (1920 - (len(line) - 1) * sp) / 2 - 192
for i, key in enumerate(line):
    body += (f'      <img id="fi-c{i}" class="abs pix" src="assets/chibi/{key}_cheer.png" '
             f'style="left:{x0 + i * sp:.0f}px;top:{735 + (i % 2) * 20}px;width:384px;height:384px">\n')
    js += f'    tl.fromTo("#fi-c{i}", {{y:380}}, {{y:0, duration:0.45, ease:"back.out(1.5)"}}, {0.6 + abs(i - 6) * 0.06:.2f});\n'
body += ('      <div id="fi-follow" class="bubble" style="left:1470px;top:300px;background:#f2b33d;font-size:56px">¡SÍGUENOS!</div>\n'
         '      <div id="fi-fade" class="abs" style="inset:0;background:#000;opacity:0"></div>\n'
         '    </div>\n')
js += pop("#fi-follow", 4.6) + '    tl.fromTo("#fi-fade", {opacity:0}, {opacity:1, duration:0.7, ease:"none"}, 7.3);\n'
S["final"] = (8.0, scene("final", 8.0, body, js))

# ================================================================ INDEX
ORDER = ["hook", "pueblo", "chef", "build", "huerto", "cocina", "serve", "progreso", "phone", "rush", "milagro", "noche", "final"]
starts, t = {}, 0.0
for sid in ORDER:
    starts[sid] = round(t, 2)
    t += S[sid][0]
TOTAL = round(t, 2)

hosts = ""
WIPES = {"chef": "ch", "huerto": "hu", "phone": "ph", "milagro": "mi", "final": "fi"}
for sid in ORDER:
    d, html = S[sid]
    if sid in WIPES:
        html = add_wipe(html, WIPES[sid])
    with open(os.path.join(HERE, "compositions", f"{sid}.html"), "w", encoding="utf-8") as f:
        f.write(html)
    hosts += (f'      <div id="{sid}" data-composition-id="{sid}" data-composition-src="compositions/{sid}.html" '
              f'data-start="{starts[sid]}" data-duration="{d}" data-track-index="0" data-track-kind="graphics" '
              f'data-width="1920" data-height="1080"></div>\n')

# musica (inicio en compases fuertes segun analisis RMS)
music = [("mus1", "hora_pico.mp3", 0, starts["pueblo"] + 0.2, 20, 0, 0.4, 0.4),
         ("mus2", "sonido_de_fondo_de_dia.mp3", starts["pueblo"], starts["rush"] - starts["pueblo"] + 0.2, 12, 0.15, 0.6, 0.85),
         ("mus3", "hora_pico.mp3", starts["rush"], starts["noche"] - starts["rush"] + 0.2, 20, 0, 0.8, 0.4),
         ("mus4", "sonido_de_fondo_de_noche.mp3", starts["noche"], TOTAL - starts["noche"], 27, 0.6, 2.5, 0.8)]
aud = ""
for i, (aid, f, st, d, ms, fi, fo, v) in enumerate(music):
    aud += (f'      <audio id="{aid}" class="clip" src="assets/audio/{f}" data-start="{st:.2f}" data-duration="{d:.2f}" '
            f'data-media-start="{ms}" data-volume="{v}" data-fade-in="{fi}" data-fade-out="{fo}" data-track-index="{1 + i % 2}"></audio>\n')

SFX = [("hook", 0.15, "impact", 0.85), ("hook", 2.12, "whoosh_a", 0.5), ("pueblo", 0.0, "whoosh_b", 0.45),
       ("chef", 2.6, "whoosh_a", 0.45), ("chef", 5.1, "touch_pop", 0.5), ("build", 0.15, "whoosh_b", 0.4)]
SFX += [("build", round(0.9 + i * 0.28 + 0.12, 2), "touch_pop", 0.4) for i in range(6)]
SFX += [("build", 4.8, "door_open", 0.55), ("build", 6.2, "impact", 0.5),
        ("huerto", 0.35, "crop_harvest", 0.6), ("huerto", 2.05, "whoosh_a", 0.45), ("huerto", 2.72, "cooking_sizzle", 0.45),
        ("cocina", 0.15, "whoosh_b", 0.4), ("cocina", 2.4, "dish_ready", 0.55), ("cocina", 4.3, "touch_pop", 0.5),
        ("serve", 1.05, "coin_clink", 0.55), ("serve", 1.3, "coin_clink", 0.5), ("serve", 1.55, "coin_clink", 0.5),
        ("progreso", 2.22, "level_up", 0.6), ("phone", 0.05, "whoosh_a", 0.45), ("phone", 0.8, "touch_pop", 0.5),
        ("rush", 0.07, "impact", 0.8), ("rush", 5.32, "impact", 0.6),
        ("milagro", 1.6, "whoosh_b", 0.5), ("milagro", 1.72, "level_up", 0.45), ("milagro", 3.02, "dish_ready", 0.55),
        ("noche", 0.0, "whoosh_a", 0.3), ("noche", 5.6, "impact", 0.35), ("final", 2.62, "impact", 0.7), ("final", 4.62, "coin_clink", 0.5)]
sfx_html, last_end, lanes = "", [], {}
for i, (sid, lt, name, v) in enumerate(sorted(SFX, key=lambda s: starts[s[0]] + s[1])):
    st = starts[sid] + lt
    import wave
    with wave.open(os.path.join(A, 'audio', name + '.wav')) as wf:
        d = round(wf.getnframes() / wf.getframerate() - 0.01, 2)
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
    <meta name="viewport" content="width=1920, height=1080" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: #000; }}
      #root {{ width: 100%; height: 100%; position: relative; }}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="{TOTAL}" data-width="1920" data-height="1080">
{hosts}{aud}{sfx_html}    </div>
    <script>
      window.__timelines = window.__timelines || {{}};
      window.__timelines["main"] = gsap.timeline({{ paused: true }});
    </script>
  </body>
</html>
"""
with open(os.path.join(HERE, "index.html"), "w", encoding="utf-8") as f:
    f.write(index)
print("total", TOTAL, starts)
