# Versión definitiva Año Nuevo 2027 de Villa del Chef (HyperFrames, 1080x1920, 15.0 s).
# Pulidos:
#   - Todo texto, globo, medallas y CTA centrados simétricamente en x = 540 px (left: 194, width: 692) dentro de la zona segura de TikTok.
#   - Sin cortina amarilla plana: flash dorado radial rápido (0.26 s) + 16 chispas pixel art.
#   - Groove festivo chileno original (112 BPM -> BEAT = 0.5357 s) y balbuceo suave.
#   - Copy optimizado para Chile: VICUÑA, CHILE · 23:59, ¡FELIZ AÑO CHILE!, asado/completos/buena onda, Hecho en Chile, doble CTA.
import json
import math
import os
import random

ROOT = os.path.dirname(os.path.abspath(__file__))
W, H, FONDO = 1080, 1920, 2022
TOTAL = 15.0
T_SALUDO = 3.2
T_TODOS = 8.8
BEAT = 60.0 / 112.0  # ~0.5357 s
AC = 256  # chibi sin gorro

CREMA, OSCURO, ORO, ROJO = "#fff4dc", "#3b2418", "#ffd24a", "#c8283c"
CORAL, TURQ, MAG = "#ff5a5f", "#4dd4e6", "#f078e6"
LUCES = [ORO, "#fff6cf", CORAL, TURQ, MAG]

# Sílabas sincronizadas con crear_audio_an.py
SILABAS_1 = [
    (0.00, 0), (0.11, 2), (0.22, 4), (0.34, 3), (0.46, 5),
    (0.58, 4), (0.72, 7), (0.84, 5), (0.98, 7),
]
BOCA_1 = [4, 1, 2, 3, 4, 3, 2, 3, 3]

SILABAS_2 = [
    (0.00, 2), (0.10, 4), (0.21, 3), (0.32, 5), (0.44, 7),
    (0.56, 6), (0.68, 4), (0.80, 3), (0.92, 5), (1.04, 7),
    (1.16, 6), (1.28, 8), (1.40, 7), (1.52, 9),
]
BOCA_2 = [4, 4, 3, 1, 4, 4, 2, 3, 1, 2, 1, 2, 4, 3]

ATRAS = ["maty_hermano", "alex", "sebas", "tori", "carlos", "zack", "belial", "mauricio", "duvan", "diego_vallenar"]
MEDIO = ["camilo", "dana", "amaro", "erin", "benja_bacaba", "bastian", "jorge", "andres_arica"]
FRENTE = ["juan", "andrea", "nico", "conny", "millaray", "mario", "dafne", "rafa", "diego_serena"]
EXTRA = [
    "gabriel", "jerry", "luis_oscar", "reinaldo", "luis", "nikol",
    "marina", "elena", "bruno", "sofia", "lucas", "amelia", "tomas", "valentin",
]

MEDIDAS = json.load(open(os.path.join(ROOT, "medidas.json"), encoding="utf-8"))

CSS = """@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
#root{position:absolute;inset:0;overflow:hidden;font-family:'Fredoka',sans-serif;font-weight:700;background:#090c24}
.abs{position:absolute}
.pix{image-rendering:pixelated}
.cf{position:absolute;left:0;width:1080px;background-repeat:repeat;background-size:1080px 1920px;image-rendering:pixelated}
"""
ATTR = f'data-width="{W}" data-height="{H}" data-layout-allow-overflow data-layout-allow-overlap data-layout-allow-occlusion'

# Caja segura simétrica centrada exactamente en x = 540 px:
# left = 194 px, width = 692 px -> rango [194, 886] (dentro de TikTok safe zone 120..888)
SAFE_L, SAFE_W = 194, 692


def r(x):
    return round(x, 3)


def escena(nombre, dur, css, html, js):
    return f"""<template>
  <style>{CSS}{css}</style>
  <div id="root" data-composition-id="{nombre}" data-duration="{r(dur)}" {ATTR}>
{html}
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
{chr(10).join('    ' + j for j in js)}
    window.__timelines["{nombre}"] = tl;
  </script>
</template>
"""


def tira(eid, src, n, clase=""):
    return f'<div class="abs" style="inset:0;overflow:hidden"><img id="{eid}" class="abs {clase}" src="assets/{src}" style="left:0;top:0;width:{n * 100}%;height:100%;max-width:none"></div>'


def pose(eid, k, n, t):
    return f'tl.set("#{eid}",{{xPercent:{r(-100 * k / n)}}},{r(t)});'


def mano(eid, t0, fin):
    xs = ",".join(str(-20 * k) for k in (0, 1, 2, 3, 4, 3, 2, 1, 0))
    rep = max(0, int(math.floor(fin - t0)) - 1)
    return f'tl.to("#{eid}",{{keyframes:{{xPercent:[{xs}],easeEach:"steps(1)"}},duration:1,repeat:{rep},ease:"none"}},{r(t0)});'


def habla(eid, t0, silabas, formas):
    js = []
    for i, ((t, _), f) in enumerate(zip(silabas, formas)):
        sig = silabas[i + 1][0] if i + 1 < len(silabas) else t + 0.24
        js.append(pose(eid, f, 6, t0 + t))
        js.append(pose(eid, 0 if i + 1 < len(silabas) else 5, 6, t0 + t + (sig - t) * 0.68))
    return js


def brincos(eid, pid, t0, fin, cada, alto):
    js, t = [], t0
    while t + 0.31 < fin:
        js.append(f'tl.to("#{eid}",{{y:{-alto},duration:0.15,yoyo:true,repeat:1,ease:"power2.out"}},{r(t)});')
        if t + 0.56 * cada < fin:
            js.append(pose(pid, 1, 2, t) + pose(pid, 0, 2, t + 0.56 * cada))
        else:
            js.append(pose(pid, 1, 2, t))
        t += cada
    return js


def letras(pid, texto, t0, dur, clase=""):
    out, js, n = [], [], max(1, len(texto.replace(" ", "")))
    i = 0
    for pal in texto.split(" "):
        sp = []
        for c in pal:
            sp.append(f'<span id="{pid}{i}" style="opacity:0">{c}</span>')
            js.append(f'tl.set("#{pid}{i}",{{opacity:1}},{r(t0 + dur * i / n)});')
            i += 1
        out.append(f'<span class="{clase}" style="white-space:nowrap">{"".join(sp)}</span>')
    return " ".join(out), js


def luces(pre, dur, z, top):
    html, js = [], []
    for k in range(3):
        html.append(f'      <img id="{pre}{k}" class="abs pix" src="assets/art/luces_{k}.png" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:{z};opacity:{1 if k % 2 == 0 else 0.45}">')
        t, i = 0.25, 0
        while t + 0.19 < dur:
            js.append(f'tl.to("#{pre}{k}",{{opacity:{1 if (i + k) % 3 else 0.35},duration:0.18,ease:"none"}},{r(t)});')
            t += BEAT
            i += 1
    return "\n".join(html), js


def capa(eid, img, top, z, extra=""):
    return f'<img id="{eid}" class="abs pix" src="assets/art/{img}" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:{z};{extra}">'


def confeti_capa(pid, img, dur, vel, deriva, z, op=0.85, t_on=0.0):
    viaje = int(vel * dur) + 4
    html = (
        f'    <div id="{pid}x" class="abs" style="inset:0;z-index:{z};opacity:{0 if t_on > 0 else op}">'
        f'<div id="{pid}" class="cf" style="left:-100px;width:1280px;top:{-viaje}px;height:{viaje + H}px;background-image:url(assets/art/{img})"></div></div>'
    )
    n = max(1, round(dur / 2.5))
    js = [
        f'tl.fromTo("#{pid}",{{y:0}},{{y:{viaje},duration:{r(dur)},ease:"none"}},0);',
        f'tl.fromTo("#{pid}x",{{x:{-deriva}}},{{x:{deriva},duration:{r(dur / n)},yoyo:true,repeat:{n - 1},ease:"sine.inOut"}},0);',
    ]
    if t_on > 0:
        js.append(f'tl.to("#{pid}x",{{opacity:{op},duration:0.25,ease:"none"}},{r(t_on)});')
    return html, js


def fuego_html_js(prefix, bursts, rnd, z=2):
    elems, js = [], []
    for b, (t, x, y, col_idx, radio, n_part, activo_frame0) in enumerate(bursts):
        for i in range(n_part):
            ang = i / n_part * 2 * math.pi + rnd.uniform(-0.08, 0.08)
            L = (radio if i % 2 == 0 else radio * 0.62) * rnd.uniform(0.88, 1.12)
            s = 14 if i % 2 == 0 else 10
            fid = f"{prefix}{b}_{i}"
            col = LUCES[col_idx] if i % 3 else "#fff6cf"
            dx = int(math.cos(ang) * L)
            dy = int(math.sin(ang) * L)
            if activo_frame0:
                dx0 = int(dx * 0.42)
                dy0 = int(dy * 0.42)
                elems.append(
                    f'<div id="{fid}" class="abs" style="left:{x + dx0 - s // 2}px;top:{y + dy0 - s // 2}px;width:{s}px;height:{s}px;background:{col};opacity:1;z-index:{z}"></div>'
                )
                js.append(f'tl.to("#{fid}",{{x:{dx - dx0},y:{dy - dy0},duration:0.46,ease:"power3.out"}},0);')
                js.append(f'tl.to("#{fid}",{{y:{dy - dy0 + 50},opacity:0,duration:0.46,ease:"power1.in"}},0.46);')
            else:
                elems.append(
                    f'<div id="{fid}" class="abs" style="left:{x - s // 2}px;top:{y - s // 2}px;width:{s}px;height:{s}px;background:{col};opacity:0;z-index:{z}"></div>'
                )
                js.append(f'tl.set("#{fid}",{{opacity:1}},{r(t)});')
                js.append(f'tl.to("#{fid}",{{x:{dx},y:{dy},duration:0.50,ease:"power3.out"}},{r(t)});')
                js.append(f'tl.to("#{fid}",{{y:{dy + 46},opacity:0,duration:0.46,ease:"power1.in"}},{r(t + 0.50)});')
    return "".join(elems), js


def cuenta():
    """Escena 1 (0.0 - 3.2 s): Frame 0 vivo + VICUÑA, CHILE · 23:59 + cuenta 3-2-1 + estallido ¡2027! ¡FELIZ AÑO CHILE!."""
    d, top = T_SALUDO, -102
    rnd = random.Random(2027)
    js = []
    lu, jl = luces("cl", d, 1, top)
    js += jl

    bursts = [
        (0.00, 220, 620, 0, 145, 22, True),
        (0.00, 860, 560, 2, 120, 18, True),
        (0.75, 540, 460, 3, 130, 18, False),
        (1.50, 250, 510, 0, 200, 24, False),
        (1.50, 830, 490, 2, 195, 24, False),
        (1.50, 540, 345, 1, 210, 26, False),
        (1.70, 210, 775, 4, 150, 20, False),
        (2.18, 820, 725, 3, 165, 20, False),
    ]
    fuegos_html, fj = fuego_html_js("cf", bursts, rnd, z=4)
    js += fj

    amigos = [
        ("millaray", 112, 1465, 5), ("nico", 286, 1495, 5), ("rafa", 796, 1495, 5), ("mario", 968, 1465, 5),
        ("andrea", 104, 1700, 9), ("juan", 294, 1735, 9), ("conny", 786, 1735, 9), ("gabriel", 974, 1700, 9),
    ]
    gente = []
    for i, (c, x, pie, z) in enumerate(amigos):
        w = 262 if z > 5 else 242
        h = w
        gente.append(
            f'      <div id="cg{i}" class="abs" style="left:{x - w // 2}px;top:{pie - h}px;width:{w}px;height:{h}px;z-index:{z}">'
            f'<div class="abs" style="left:26%;top:90%;width:48%;height:8%;border-radius:50%;background:rgba(24,28,46,.38)"></div>'
            f'<div id="cgi{i}" class="abs" style="inset:0">{tira(f"cgp{i}", f"chibi/{c}.png", 2)}</div></div>'
        )
        js.append(f'tl.to("#cgi{i}",{{y:-18,duration:0.25,yoyo:true,repeat:4,ease:"sine.inOut"}},{r(0.0 + (i % 2) * 0.10)});')
        js += brincos(f"cgi{i}", f"cgp{i}", 1.50 + (i % 2) * 0.10, d, BEAT, 44)

    ws, hs, pie_s = 410, 410, 1655
    seba = (
        f'      <div id="c-seba" class="abs" style="left:{540 - ws // 2}px;top:{pie_s - hs}px;width:{ws}px;height:{hs}px;z-index:8">'
        f'<div class="abs" style="left:27%;top:91%;width:46%;height:7%;border-radius:50%;background:rgba(24,28,46,.42)"></div>'
        f'<div id="c-sebai" class="abs" style="inset:0">{tira("c-sebap", "chibi/seba.png", 2, "pix")}</div></div>'
    )
    js.append('tl.to("#c-sebai",{y:-22,duration:0.25,yoyo:true,repeat:4,ease:"sine.inOut"},0.0);')
    js += brincos("c-sebai", "c-sebap", 1.50, d, BEAT, 60)

    js.append('tl.fromTo("#c-cam",{scale:1.08},{scale:1.0,duration:1.45,ease:"power2.out"},0);')
    js.append('tl.to("#c-cam",{scale:1.05,duration:0.22,yoyo:true,repeat:1,ease:"power2.out"},1.50);')

    html = f"""    <div id="c-cam" class="abs" style="inset:0;transform-origin:50% 62%">
      {capa("c-bg", "fondo_noche.png", top, 0)}
{lu}
      {fuegos_html}
{chr(10).join(gente)}
{seba}
    </div>
    <div id="c-tag" class="abs" style="left:{SAFE_L}px;top:296px;width:{SAFE_W}px;display:flex;justify-content:center;z-index:12">
      <div class="etq">VICUÑA, CHILE · 23:59</div>
    </div>
    <div id="c-n3" class="abs num" style="left:{SAFE_L}px;top:372px;width:{SAFE_W}px;z-index:13">3</div>
    <div id="c-n2" class="abs num" style="left:{SAFE_L}px;top:372px;width:{SAFE_W}px;opacity:0;z-index:13">2</div>
    <div id="c-n1" class="abs num" style="left:{SAFE_L}px;top:372px;width:{SAFE_W}px;opacity:0;z-index:13">1</div>
    <div id="c-y" class="abs anio-big" style="left:{SAFE_L}px;top:362px;width:{SAFE_W}px;opacity:0;z-index:14">¡2027!</div>
    <div id="c-cinta-w" class="abs" style="left:{SAFE_L}px;top:600px;width:{SAFE_W}px;display:flex;justify-content:center;z-index:14;opacity:0">
      <div class="cinta-an">¡FELIZ AÑO CHILE!</div>
    </div>
    <div id="c-flash" class="abs" style="inset:0;z-index:20;background:radial-gradient(circle at 50% 35%,rgba(255,244,196,.92) 0,rgba(255,210,74,.62) 28%,rgba(255,180,60,.16) 56%,rgba(255,180,60,0) 78%);opacity:0"></div>"""

    css = f"""
.etq{{background:rgba(34,20,16,.90);color:{CREMA};border:5px solid {ORO};border-radius:999px;padding:8px 34px;font-size:38px;letter-spacing:0.04em;box-shadow:0 8px 0 rgba(0,0,0,.38);white-space:nowrap}}
.num{{height:340px;display:flex;align-items:center;justify-content:center;font-size:300px;line-height:1;color:{ORO};-webkit-text-stroke:26px {OSCURO};paint-order:stroke fill;text-shadow:0 16px 0 #1c0f09}}
.anio-big{{height:240px;display:flex;align-items:center;justify-content:center;font-size:196px;line-height:1;color:{ORO};-webkit-text-stroke:26px {OSCURO};paint-order:stroke fill;text-shadow:0 16px 0 #1c0f09}}
.cinta-an{{background:{ROJO};color:{CREMA};border:8px solid {OSCURO};border-radius:30px;padding:12px 40px 14px;font-size:56px;line-height:1.05;box-shadow:0 10px 0 rgba(16,8,20,.48);white-space:nowrap}}
"""
    js.append('tl.fromTo("#c-n3",{scale:1.10,opacity:1},{scale:0.94,duration:0.42,ease:"power2.out"},0.0);')
    js.append('tl.set("#c-n3",{opacity:0},0.50);')
    js.append('tl.set("#c-n2",{opacity:1},0.50);')
    js.append('tl.fromTo("#c-n2",{scale:1.45},{scale:0.98,duration:0.26,ease:"back.out(2)"},0.50);')
    js.append('tl.set("#c-n2",{opacity:0},1.00);')
    js.append('tl.set("#c-n1",{opacity:1},1.00);')
    js.append('tl.fromTo("#c-n1",{scale:1.55},{scale:1.0,duration:0.26,ease:"back.out(2)"},1.00);')
    js.append('tl.set("#c-n1",{opacity:0},1.50);')
    js.append('tl.to("#c-tag",{opacity:0,duration:0.14,ease:"none"},1.40);')
    js.append('tl.fromTo("#c-flash",{opacity:0.86},{opacity:0,duration:0.48,ease:"power2.out",immediateRender:false},1.50);')
    js.append('tl.set("#c-y",{opacity:1},1.50);')
    js.append('tl.fromTo("#c-y",{scale:0.35,rotation:-6},{scale:1.0,rotation:0,duration:0.38,ease:"back.out(1.8)"},1.50);')
    js.append('tl.to("#c-y",{scale:1.06,duration:0.24,yoyo:true,repeat:2,ease:"sine.inOut"},2.10);')
    js.append('tl.set("#c-cinta-w",{opacity:1},1.62);')
    js.append('tl.fromTo("#c-cinta-w",{scale:0.25},{scale:1.0,duration:0.32,ease:"back.out(2)"},1.62);')
    return escena("cuenta", d, css, html, js)


FILAS_SALUDO = (
    ([("zack", 55), ("carlos", 160), ("mauricio", 268), ("andres_arica", 374), ("belial", 588), ("diego_vallenar", 698), ("maty_hermano", 806), ("alex", 914), ("sebas", 1022)], 0.62, 745),
    ([("tori", 94), ("luis", 206), ("rafa", 318), ("jorge", 748), ("duvan", 856), ("diego_serena", 958), ("camilo", 1050)], 0.70, 880),
    ([("dana", 44), ("amaro", 162), ("nikol", 280), ("gabriel", 796), ("erin", 914), ("benja_bacaba", 1034)], 0.80, 1020),
    ([("bastian", 88), ("andrea", 202), ("jerry", 306), ("luis_oscar", 804), ("nico", 896), ("reinaldo", 1008)], 0.92, 1170),
    ([("juan", 54), ("conny", 206), ("millaray", 844), ("mario", 952), ("dafne", 1044)], 1.24, 1340),
)


def saludo():
    """Escena 2 (3.2 - 8.8 s, dur 5.6 s): Seba centrado en 540 + 33 amigos + 4 platos chilenos."""
    d = T_TODOS - T_SALUDO
    js, gente = [], []
    assert sum(len(f[0]) for f in FILAS_SALUDO) == 33
    orden = 0
    for fila, (gente_fila, esc, tope) in enumerate(FILAS_SALUDO):
        for i, (c, x) in enumerate(gente_fila):
            w, h, cx = MEDIDAS[c]
            esc_ = esc * 0.62 / 0.50
            e = f"s{fila}{i}"
            gente.append(
                f'    <div id="{e}" class="abs" style="left:{r(x - cx * esc_)}px;top:{r(tope + (i % 2) * 8)}px;width:{r(w * esc_)}px;height:{r(h * esc_)}px;z-index:{fila + 1}">'
                f'<div id="{e}b" class="abs" style="inset:0">{tira(e + "i", f"gente/{c}.png", 5)}</div></div>'
            )
            t0 = 0.36 + (abs(x - 540) / 540) * 0.38 + (4 - fila) * 0.20
            js.append(f'tl.from("#{e}",{{y:{r(1980 - tope)},duration:0.40,ease:"back.out(1.4)"}},{r(t0)});')
            js.append(mano(e + "i", t0 + 0.12 + (orden % 4) * 0.08, d - 0.05))
            ty0 = 1.45 + (orden % 2) * 0.24
            rep_b = max(0, int((d - ty0 - 0.05) / 0.25) - 1)
            js.append(f'tl.to("#{e}b",{{y:{-9 - 2 * fila},duration:0.25,yoyo:true,repeat:{rep_b},ease:"sine.inOut"}},{r(ty0)});')
            orden += 1

    # Seba centrado exactamente en x = 540 px
    w, h, cx = MEDIDAS["seba"]
    esc = 1.42
    seba_top = 755
    seba = (
        f'    <div id="s-seba" class="abs" style="left:{r(540 - cx * esc)}px;top:{seba_top}px;width:{r(w * esc)}px;height:{r(h * esc)}px;z-index:6;filter:drop-shadow(0 0 18px rgba(12,14,50,.55))">'
        f'<div id="s-sebab" class="abs" style="inset:0">{tira("s-sebai", "gente/seba.png", 5, "pix")}'
        f'<div class="abs" style="left:{r(287 * esc)}px;top:{r(263 * esc)}px;width:{r(60 * esc)}px;height:{r(40 * esc)}px">{tira("s-boca", "gente/boca.png", 6, "pix")}</div></div></div>'
    )
    js.append(pose("s-boca", 5, 6, 0))
    js += habla("s-boca", 0.34, SILABAS_1, BOCA_1)
    js += habla("s-boca", 2.84, SILABAS_2, BOCA_2)
    js.append('tl.from("#s-seba",{y:1250,duration:0.30,ease:"back.out(1.25)"},0.05);')
    js.append(mano("s-sebai", 0.34, d - 0.05))
    js.append(f'tl.to("#s-sebab",{{y:-12,duration:0.5,yoyo:true,repeat:{max(0, int((d - 0.65) / 0.5) - 1)},ease:"sine.inOut"}},0.6);')

    t1, t2 = 0.22, 2.70
    a1, j_1 = letras("p", "¡Feliz Año Nuevo", t1 + 0.08, 0.48)
    a2, j_2 = letras("q", "a todos!", t1 + 0.58, 0.24)
    b1, j_3 = letras("u", "Que el", t2 + 0.08, 0.16)
    b2, j_4 = letras("v", "2027", t2 + 0.26, 0.16, "anio")
    b3, j_5 = letras("w", "venga con", t2 + 0.44, 0.22)
    b4, j_6 = letras("z", "asado, completos y buena onda!", t2 + 0.68, 0.56)
    js += j_1 + j_2 + j_3 + j_4 + j_5 + j_6

    globo = lambda gid, l1, l2, tam: (
        f'    <div id="{gid}" class="abs globo" style="opacity:0">'
        f'<div class="nombre">Seba</div><div class="cola"></div><div class="cola2"></div>'
        f'<div id="{gid}t" class="abs" style="inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;font-size:{tam}px;line-height:1.14;padding:24px 22px 8px;text-align:center">'
        f'<div>{l1}</div><div>{l2}</div></div></div>'
    )

    # 4 medallas centradas en x = 540 px: 238, 398, 558, 718 (ancho 124 -> termina en 842)
    platos = [
        ("rec_completo_italiano.png", 238),
        ("rec_asado_parrillero.png", 398),
        ("rec_empanada_pino.png", 558),
        ("rec_mote_huesillos.png", 718),
    ]
    platos_html = []
    for i, (img, px) in enumerate(platos):
        platos_html.append(
            f'    <div id="pl{i}" class="abs medalla" style="left:{px}px;top:624px;opacity:0">'
            f'<img class="pix" src="assets/food/{img}" style="width:98px;height:98px"></div>'
        )
        tp = 3.30 + i * 0.12
        js.append(f'tl.fromTo("#pl{i}",{{opacity:0,scale:0.2,y:26}},{{opacity:1,scale:1,y:0,duration:0.30,ease:"back.out(2)",immediateRender:false}},{r(tp)});')
        js.append(f'tl.to("#pl{i}",{{y:-10,duration:0.24,yoyo:true,repeat:1,ease:"sine.inOut"}},{r(tp + 0.48)});')

    html = f"""    <img id="s-bg" class="abs" src="assets/art/fondo_saludo.jpg" style="inset:0;width:{W}px;height:{H}px;z-index:0">
{chr(10).join(gente)}
{seba}
{globo("g1", a1, a2, 72)}
{globo("g2", b1 + " " + b2 + " " + b3, b4, 38)}
{chr(10).join(platos_html)}"""

    css = f"""
.globo{{left:{SAFE_L}px;top:292px;width:{SAFE_W}px;height:262px;z-index:9;background:{CREMA};border:10px solid {OSCURO};border-radius:44px;color:{OSCURO};box-shadow:0 12px 0 rgba(10,12,40,.45);transform-origin:50% 115%}}
.nombre{{position:absolute;left:36px;top:-40px;height:66px;padding:0 34px;display:flex;align-items:center;background:{ROJO};color:#fff;font-size:42px;border:8px solid {OSCURO};border-radius:24px;z-index:2}}
.cola,.cola2{{position:absolute;width:0;height:0;border-style:solid;z-index:1}}
.cola{{left:318px;bottom:-58px;border-width:58px 20px 0 30px;border-color:{OSCURO} transparent transparent transparent}}
.cola2{{left:329px;bottom:-39px;border-width:44px 12px 0 19px;border-color:{CREMA} transparent transparent transparent}}
.anio{{color:{ROJO};font-size:1.22em;line-height:1}}
.medalla{{width:124px;height:124px;border-radius:50%;background:radial-gradient(circle at 35% 30%,#fffaf0,#f7deb0);border:7px solid {OSCURO};box-shadow:0 0 0 5px {ORO},0 8px 0 rgba(16,8,20,.45);display:flex;align-items:center;justify-content:center;z-index:10}}
"""
    for gid, a, b in (("g1", t1, t2 - 0.15), ("g2", t2, None)):
        js.append(f'tl.fromTo("#{gid}",{{opacity:0,scale:0.25}},{{opacity:1,scale:1,duration:0.24,ease:"back.out(2)",immediateRender:false}},{r(a)});')
        if b is not None:
            js.append(f'tl.to("#{gid}",{{opacity:0,scale:0.45,duration:0.14,ease:"power2.in"}},{r(b)});')
    js.append(f'tl.to("#g1t",{{scale:1.03,duration:0.14,yoyo:true,repeat:1}},{r(t1 + 1.0)});')
    js.append(f'tl.to("#g2t",{{scale:1.03,duration:0.14,yoyo:true,repeat:1}},{r(t2 + 1.4)});')
    js.append(f'tl.fromTo("#s-bg",{{scale:1.0}},{{scale:1.06,duration:{r(d)},ease:"none"}},0);')
    return escena("saludo", d, css, html, js)


def todos():
    """Escena 3 (8.8 - 15.0 s, dur 6.2 s): 42 chibis + 6 fuegos + marca chilena + doble CTA."""
    d = TOTAL - T_TODOS
    rnd = random.Random(2029)
    js, gente = [], []
    lu, jl = luces("tl", d, 1, 0)
    js += jl

    lista = ATRAS + EXTRA + MEDIO + FRENTE
    assert len(set(lista)) == 41
    assert "seba" not in lista and "yisus" not in lista
    rnd.shuffle(lista)

    def rep(n, x0, x1):
        return [round(x0 + (x1 - x0) * i / (n - 1)) for i in range(n)]

    hueco6 = lambda c, p: [540 - c - p * i for i in (2, 1, 0)] + [540 + c + p * i for i in range(3)]
    filas = (
        (rep(7, 82, 998), 182, 1170),
        (rep(7, 68, 1012), 190, 1272),
        (rep(7, 80, 1000), 198, 1378),
        ([80, 210, 340, 740, 870, 1000, 540], 204, 1484),
        (rep(7, 66, 1014), 210, 1590),
        (hueco6(224, 130), 222, 1705),
    )
    assert sum(len(f[0]) for f in filas) == 41

    k = 0
    for fila, (xs, w, pie) in enumerate(filas):
        h = w
        for i, x in enumerate(xs):
            c, e = lista[k], f"t{fila}_{i}"
            gente.append(
                f'    <div id="{e}" class="abs" style="left:{r(x - w / 2)}px;top:{pie - h}px;width:{w}px;height:{h}px;z-index:{3 + fila}">'
                f'<div class="abs" style="left:26%;top:90%;width:48%;height:8%;border-radius:50%;background:rgba(24,28,46,.36)"></div>'
                f'<div id="{e}i" class="abs" style="inset:0">{tira(e + "p", f"chibi/{c}.png", 2)}</div></div>'
            )
            t0 = 0.12 + fila * 0.09 + (abs(x - 540) / 540) * 0.26
            js.append(f'tl.from("#{e}",{{y:{1990 - pie + h},duration:0.32,ease:"back.out(1.4)"}},{r(t0)});')
            js += brincos(e + "i", e + "p", 0.95 + ((k * 2) % 3) * 0.16, d - 0.15, BEAT, 22 + (k * 5) % 12)
            k += 1
    assert k == 41

    ws, hs, pie_s = 408, 408, 1742
    gente.append(
        f'    <div id="t-seba" class="abs" style="left:{540 - ws // 2}px;top:{pie_s - hs}px;width:{ws}px;height:{hs}px;z-index:9">'
        f'<div class="abs" style="left:27%;top:91%;width:46%;height:7%;border-radius:50%;background:rgba(24,28,46,.42)"></div>'
        f'<div id="t-sebai" class="abs" style="inset:0">{tira("t-sebap", "chibi/seba.png", 2, "pix")}</div></div>'
    )
    js.append('tl.from("#t-seba",{y:780,duration:0.38,ease:"back.out(1.4)"},0.45);')
    js += brincos("t-sebai", "t-sebap", 0.95, d - 0.15, BEAT, 42)

    bursts = [
        (0.20, 210, 820, 0, 165, 22, False),
        (1.05, 860, 790, 3, 160, 22, False),
        (1.90, 200, 320, 2, 150, 20, False),
        (2.75, 860, 340, 4, 155, 20, False),
        (3.60, 260, 850, 1, 170, 22, False),
        (4.65, 790, 840, 0, 175, 24, False),
    ]
    fuegos_html, fj = fuego_html_js("tf", bursts, rnd, z=2)
    js += fj

    def letras_tit(pal, inicio_idx, t_base):
        out = []
        idx = inicio_idx
        for ch in pal:
            if ch == " ":
                out.append('<span class="sp"></span>')
                continue
            col = CREMA if idx % 2 == 0 else ORO
            out.append(f'<span id="tt{idx}" class="lt" style="color:{col}">{ch}</span>')
            js.append(f'tl.from("#tt{idx}",{{y:-380,rotation:{rnd.randint(-28, 28)},duration:0.36,ease:"bounce.out"}},{r(t_base + idx * 0.030)});')
            js.append(f'tl.to("#tt{idx}",{{y:-14,duration:0.15,yoyo:true,repeat:1,ease:"sine.inOut"}},{r(2.4 + idx * 0.028)});')
            idx += 1
        return "".join(out), idx

    tit1, idx = letras_tit("¡FELIZ AÑO", 0, 0.14)
    tit2, _ = letras_tit("NUEVO 2027!", idx, 0.18)

    html = f"""    <div id="t-cam" class="abs" style="inset:0;transform-origin:50% 60%">
      {capa("t-bg", "fondo_noche.png", 0, 0)}
{lu}
      {fuegos_html}
{chr(10).join(gente)}
    </div>
    <div class="abs tit" style="left:{SAFE_L}px;top:296px;width:{SAFE_W}px;font-size:108px">{tit1}</div>
    <div class="abs tit" style="left:{SAFE_L}px;top:412px;width:{SAFE_W}px;font-size:102px">{tit2}</div>
    <div id="t-marca" class="abs" style="left:{SAFE_L}px;top:544px;width:{SAFE_W}px;display:flex;justify-content:center;z-index:11;opacity:0">
      <div class="cinta-marca">
        <img src="assets/art/logo.png" style="width:68px;height:68px;border-radius:50%;border:5px solid {OSCURO}">
        <span>Villa del Chef · Hecho en Chile</span>
      </div>
    </div>
    <div id="t-cta" class="abs" style="left:{SAFE_L}px;top:664px;width:{SAFE_W}px;display:flex;justify-content:center;z-index:12;opacity:0">
      <div class="cta-pill">Mándalo pa'l abrazo · Comenta tu deseo</div>
    </div>"""

    css = f"""
.tit{{height:118px;display:flex;align-items:center;justify-content:center;line-height:1;white-space:nowrap;z-index:10;gap:1px}}
.sp{{display:inline-block;width:28px;flex:0 0 28px}}
.lt{{display:inline-block;-webkit-text-stroke:18px {OSCURO};paint-order:stroke fill;text-shadow:0 10px 0 #1c0f09}}
.cinta-marca{{display:flex;align-items:center;gap:14px;background:{ROJO};color:{CREMA};border:7px solid {OSCURO};border-radius:999px;padding:7px 26px 7px 10px;font-size:33px;line-height:1;white-space:nowrap;box-shadow:0 10px 0 rgba(10,12,40,.45)}}
.cta-pill{{background:{ORO};color:{OSCURO};border:7px solid {OSCURO};border-radius:999px;padding:12px 26px;font-size:29px;line-height:1.1;white-space:nowrap;box-shadow:0 9px 0 rgba(10,12,40,.45)}}
"""
    js.append('tl.fromTo("#t-marca",{opacity:0,scale:0.25},{opacity:1,scale:1,duration:0.32,ease:"back.out(1.8)",immediateRender:false},0.95);')
    js.append('tl.fromTo("#t-cta",{opacity:0,y:24,scale:0.75},{opacity:1,y:0,scale:1,duration:0.34,ease:"back.out(1.8)",immediateRender:false},1.80);')
    js.append('tl.to("#t-cta",{scale:1.04,duration:0.34,yoyo:true,repeat:5,ease:"sine.inOut"},2.35);')
    js.append('tl.fromTo("#t-cam",{scale:1.06},{scale:1.0,duration:1.7,ease:"power2.out"},0);')
    return escena("todos", d, css, html, js)


def frontal():
    """Confeti pixel art continuo desde 1.50 s + 2 flashes dorados radiales rápidos con chispas (sin cortina plana)."""
    rnd = random.Random(2031)
    c1, j1 = confeti_capa("cfn", "confeti_fino.png", TOTAL, 85, 22, 2, 0.85, t_on=1.50)
    c2, j2 = confeti_capa("cmd", "confeti_medio.png", TOTAL, 145, 34, 3, 0.88, t_on=1.50)
    js = j1 + j2
    flashes = []
    for idx, t_tr in enumerate((T_SALUDO, T_TODOS)):
        flashes.append(
            f'    <div id="fl{idx}" class="abs" style="inset:0;z-index:8;background:radial-gradient(circle at 50% 48%,rgba(255,248,210,.92) 0,rgba(255,214,88,.55) 34%,rgba(255,190,60,.15) 62%,rgba(255,190,60,0) 86%);opacity:0"></div>'
        )
        t_in = r(t_tr - 0.10)
        js.append(f'tl.fromTo("#fl{idx}",{{opacity:0}},{{opacity:0.86,duration:0.10,ease:"power2.in",immediateRender:false}},{t_in});')
        js.append(f'tl.to("#fl{idx}",{{opacity:0,duration:0.18,ease:"power2.out"}},{r(t_tr)});')
        # 16 chispas pixel art rápidas que cruzan desde el centro en el cambio de plano
        for k in range(16):
            ang = k / 16.0 * 2 * math.pi + rnd.uniform(-0.1, 0.1)
            dist = rnd.uniform(260, 620)
            s = rnd.choice([12, 16, 20])
            col = LUCES[k % len(LUCES)]
            sid = f"sp{idx}_{k}"
            dx, dy = int(math.cos(ang) * dist), int(math.sin(ang) * dist)
            flashes.append(
                f'    <div id="{sid}" class="abs" style="left:{540 - s // 2}px;top:{920 - s // 2}px;width:{s}px;height:{s}px;background:{col};opacity:0;z-index:9"></div>'
            )
            js.append(f'tl.set("#{sid}",{{opacity:1}},{t_in});')
            js.append(f'tl.to("#{sid}",{{x:{dx},y:{dy},rotation:{rnd.randint(-120, 120)},duration:0.28,ease:"power3.out"}},{t_in});')
            js.append(f'tl.to("#{sid}",{{opacity:0,duration:0.14,ease:"none"}},{r(t_tr + 0.04)});')
    return escena("frontal", TOTAL, "#root{background:transparent!important}", c1 + c2 + "\n" + "\n".join(flashes), js)


def index():
    esc = [("cuenta", 0, T_SALUDO), ("saludo", T_SALUDO, T_TODOS), ("todos", T_TODOS, TOTAL)]
    h = "\n".join(
        f'      <div id="{n}" data-composition-id="{n}" data-composition-src="compositions/{n}.html" data-start="{a}" data-duration="{r(b - a)}" data-track-index="0" data-track-kind="graphics" data-width="{W}" data-height="{H}"></div>'
        for n, a, b in esc
    )
    h += f'\n      <div id="frontal" data-composition-id="frontal" data-composition-src="compositions/frontal.html" data-start="0" data-duration="{TOTAL}" data-track-index="1" data-track-kind="graphics" data-width="{W}" data-height="{H}" style="z-index:50"></div>'

    son = [
        ("musica", "musica_an.wav", 0.0, TOTAL, 0.82, 2),
        ("cuenta_tick", "cuenta_tick.wav", 0.0, 1.55, 0.58, 3),
        ("boom_1", "fuego_boom.wav", 1.50, 2.0, 0.64, 4),
        ("boom_2", "fuego_corto.wav", 0.04, 1.2, 0.30, 5),
        ("wipe_1", "destello_wipe.wav", T_SALUDO - 0.10, 0.35, 0.46, 6),
        ("wipe_2", "destello_wipe.wav", T_TODOS - 0.10, 0.35, 0.46, 6),
        ("voz1", "balbuceo_an1.wav", T_SALUDO + 0.34, 1.20, 0.30, 7),
        ("voz2", "balbuceo_an2.wav", T_SALUDO + 2.84, 1.65, 0.30, 7),
        ("fuego_f1", "fuego_corto.wav", T_TODOS + 0.20, 1.2, 0.38, 8),
        ("fuego_f2", "fuego_corto.wav", T_TODOS + 1.90, 1.2, 0.34, 8),
        ("fuego_f3", "fuego_corto.wav", T_TODOS + 3.60, 1.2, 0.38, 8),
        ("pop_p0", "touch_pop.wav", T_SALUDO + 3.30, 0.08, 0.34, 9),
        ("pop_p1", "touch_pop.wav", T_SALUDO + 3.42, 0.08, 0.34, 9),
        ("pop_p2", "touch_pop.wav", T_SALUDO + 3.54, 0.08, 0.34, 9),
        ("pop_p3", "touch_pop.wav", T_SALUDO + 3.66, 0.08, 0.34, 9),
    ]
    a = "\n".join(
        f'      <audio id="{i}" class="clip" src="assets/audio/{f}" data-start="{r(s)}" data-duration="{d}" data-volume="{v}" data-track-index="{t}"></audio>'
        for i, f, s, d, v, t in son
    )
    return f"""<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width={W}, height={H}" />
    <title>Villa del Chef · Feliz Año Nuevo 2027</title>
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: {W}px; height: {H}px; overflow: hidden; background: #090c24; }}
      #root {{ width: 100%; height: 100%; position: relative; }}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="{TOTAL}" data-width="{W}" data-height="{H}">
{h}
{a}
    </div>
    <script>
      window.__timelines = window.__timelines || {{}};
      window.__timelines["main"] = gsap.timeline({{ paused: true }});
    </script>
  </body>
</html>
"""


def main():
    os.makedirs(os.path.join(ROOT, "compositions"), exist_ok=True)
    for n, fn in (("cuenta", cuenta), ("saludo", saludo), ("todos", todos), ("frontal", frontal)):
        with open(os.path.join(ROOT, "compositions", n + ".html"), "w", encoding="utf-8") as f:
            f.write(fn())
    with open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8") as f:
        f.write(index())
    print("Composición definitiva Año Nuevo 2027 lista en", ROOT)


if __name__ == "__main__":
    main()
