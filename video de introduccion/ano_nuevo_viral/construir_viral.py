# Refactorización 1 a 1 del formato #1 en likes y vistas de TikTok (@sillycatlovers1_ — 16.9M vistas, 2.8M likes, 2.4M compartidos)
# Adaptado a Villa del Chef (Vicuña de verano, 1080x1920, 11.0 s, una sola escena continua + loop perfecto, sin año hardcodeado).
import json
import math
import os
import random

ROOT = os.path.dirname(os.path.abspath(__file__))
W, H, FONDO = 1080, 1920, 2022
TOTAL = 11.0
T_DROP = 3.0
T_TWIST = 5.2

CREMA, OSCURO, ORO, ORO_VIVO, ROJO = "#fff4dc", "#3b2418", "#ffd24a", "#ffe46b", "#c8283c"
CORAL, TURQ, MAG = "#ff5a5f", "#4dd4e6", "#f078e6"
LUCES = [ORO_VIVO, "#fff6cf", CORAL, TURQ, MAG]

MEDIDAS = json.load(open(os.path.join(ROOT, "medidas.json"), encoding="utf-8"))

# Caja segura simétrica centrada exactamente en x = 540 px
SAFE_L, SAFE_W = 194, 692

CSS = """@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
#root{position:absolute;inset:0;overflow:hidden;font-family:'Fredoka',sans-serif;font-weight:700;background:#070a20}
.abs{position:absolute}
.pix{image-rendering:pixelated}
.ov{position:absolute;left:0;width:1080px;background-repeat:repeat;background-size:1080px 1920px}
"""
ATTR = f'data-width="{W}" data-height="{H}" data-layout-allow-overflow data-layout-allow-overlap data-layout-allow-occlusion'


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


def brincos(eid, pid, t0, fin, cada, alto):
    js, t = [], t0
    while t + 0.30 < fin:
        js.append(f'tl.to("#{eid}",{{y:{-alto},duration:0.14,yoyo:true,repeat:1,ease:"power2.out"}},{r(t)});')
        if t + 0.56 * cada < fin:
            js.append(pose(pid, 1, 2, t) + pose(pid, 0, 2, t + 0.56 * cada))
        else:
            js.append(pose(pid, 1, 2, t))
        t += cada
    return js


def bengala_html_js(bid, x, y, w, z, dur, fase_ini=0):
    """Alterna dos cuadros de bengala chispeante + ligero pulso de escala."""
    h = int(w * 100 / 80)
    html = (
        f'<div id="{bid}" class="abs" style="left:{r(x)}px;top:{r(y)}px;width:{w}px;height:{h}px;z-index:{z};transform-origin:50% 35%">'
        f'<img id="{bid}_a" class="abs pix" src="assets/art/bengala_0.png" style="inset:0;width:100%;height:100%;opacity:{1 if fase_ini == 0 else 0}">'
        f'<img id="{bid}_b" class="abs pix" src="assets/art/bengala_1.png" style="inset:0;width:100%;height:100%;opacity:{1 if fase_ini == 1 else 0}">'
        f'</div>'
    )
    js = []
    t, k = 0.0, fase_ini
    while t + 0.14 < dur:
        if k % 2 == 0:
            js.append(f'tl.set("#{bid}_a",{{opacity:1}},{r(t)});tl.set("#{bid}_b",{{opacity:0}},{r(t)});')
        else:
            js.append(f'tl.set("#{bid}_a",{{opacity:0}},{r(t)});tl.set("#{bid}_b",{{opacity:1}},{r(t)});')
        t += 0.14
        k += 1
    rep_s = max(0, int((dur - 0.1) / 0.22) - 1)
    js.append(f'tl.to("#{bid}",{{scale:1.14,duration:0.22,yoyo:true,repeat:{rep_s},ease:"sine.inOut"}},0.0);')
    return html, js


def fuego_html_js(prefix, bursts, rnd, z=3):
    elems, js = [], []
    for b, (t, x, y, col_idx, radio, n_part, activo0) in enumerate(bursts):
        for i in range(n_part):
            ang = i / n_part * 2 * math.pi + rnd.uniform(-0.08, 0.08)
            L = (radio if i % 2 == 0 else radio * 0.62) * rnd.uniform(0.88, 1.12)
            s = 14 if i % 2 == 0 else 10
            fid = f"{prefix}{b}_{i}"
            col = LUCES[col_idx] if i % 3 else "#fff6cf"
            dx = int(math.cos(ang) * L)
            dy = int(math.sin(ang) * L)
            if activo0:
                dx0 = int(dx * 0.40)
                dy0 = int(dy * 0.40)
                elems.append(
                    f'<div id="{fid}" class="abs" style="left:{x + dx0 - s // 2}px;top:{y + dy0 - s // 2}px;width:{s}px;height:{s}px;background:{col};opacity:1;z-index:{z}"></div>'
                )
                js.append(f'tl.to("#{fid}",{{x:{dx - dx0},y:{dy - dy0},duration:0.52,ease:"power3.out"}},0);')
                js.append(f'tl.to("#{fid}",{{y:{dy - dy0 + 50},opacity:0,duration:0.52,ease:"power1.in"}},0.52);')
            else:
                elems.append(
                    f'<div id="{fid}" class="abs" style="left:{x - s // 2}px;top:{y - s // 2}px;width:{s}px;height:{s}px;background:{col};opacity:0;z-index:{z}"></div>'
                )
                js.append(f'tl.set("#{fid}",{{opacity:1}},{r(t)});')
                js.append(f'tl.to("#{fid}",{{x:{dx},y:{dy},duration:0.56,ease:"power3.out"}},{r(t)});')
                js.append(f'tl.to("#{fid}",{{y:{dy + 52},opacity:0,duration:0.54,ease:"power1.in"}},{r(t + 0.56)});')
    return "".join(elems), js


def luces(pre, dur, z, top):
    html, js = [], []
    for k in range(3):
        html.append(f'      <img id="{pre}{k}" class="abs pix" src="assets/art/luces_{k}.png" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:{z};opacity:{1 if k % 2 == 0 else 0.45}">')
        t, i = 0.25, 0
        while t + 0.20 < dur:
            js.append(f'tl.to("#{pre}{k}",{{opacity:{1 if (i + k) % 3 else 0.35},duration:0.18,ease:"none"}},{r(t)});')
            t += 0.50
            i += 1
    return "\n".join(html), js


def trio_personaje(pid, img, esc, x_center, top_y, z, gorro_img, head_top_y, hand_tip, dur, beng_dx=0, beng_dy=0, gorro_w=172, gorro_rot=0, con_boca=False):
    w, h, cx = MEDIDAS[img]
    left = r(x_center - cx * esc)
    cw, ch = r(w * esc), r(h * esc)
    # Gorro cónico calado exactamente sobre la cabeza (se mueve junto con el cuerpo)
    gh = int(gorro_w * 112 / 96)
    gx = cx * esc - gorro_w * 0.5
    gy = head_top_y * esc - gh * 0.78
    gorro_html = (
        f'<img class="abs pix" src="assets/art/{gorro_img}" '
        f'style="left:{r(gx)}px;top:{r(gy)}px;width:{gorro_w}px;height:{gh}px;transform:rotate({gorro_rot}deg);z-index:4">'
    )
    # Bengala chispeando junto a la mano que saluda (se puede ajustar offset X/Y)
    bw = 112
    bh = int(bw * 100 / 80)
    bx = hand_tip[0] * esc - bw * 0.5 + beng_dx
    by = hand_tip[1] * esc - bh * 0.62 + beng_dy
    beng_html, bj = bengala_html_js(f"{pid}_bg", bx, by, bw, 5, dur, fase_ini=0 if pid == "ts" else 1)

    boca_html = ""
    if con_boca:
        boca_html = f'<div class="abs" style="left:{r(287 * esc)}px;top:{r(263 * esc)}px;width:{r(60 * esc)}px;height:{r(40 * esc)}px;z-index:3">{tira("s-boca", "gente/boca.png", 6, "pix")}</div>'

    html = (
        f'      <div id="{pid}" class="abs" style="left:{left}px;top:{top_y}px;width:{cw}px;height:{ch}px;z-index:{z};filter:drop-shadow(0 0 18px rgba(10,8,28,.55))">'
        f'<div id="{pid}b" class="abs" style="inset:0">'
        f'{tira(f"{pid}i", f"gente/{img}.png", 5, "pix")}'
        f'{boca_html}{gorro_html}{beng_html}'
        f'</div></div>'
    )
    return html, bj


def fiesta():
    d, top = TOTAL, -102
    rnd = random.Random(2027)
    js = []
    lu, jl = luces("fl", d, 1, top)
    js += jl

    # Fuegos artificiales: 2 activos en Frame 0 + 5 grandes en T_DROP=3.0 + 4 cálidos en 5.5..9.5
    bursts = [
        (0.00, 215, 580, 0, 145, 22, True),
        (0.00, 865, 540, 3, 130, 18, True),
        (1.45, 250, 440, 2, 125, 18, False),
        (3.00, 230, 460, 0, 215, 26, False),
        (3.00, 850, 440, 2, 210, 26, False),
        (3.00, 540, 310, 1, 225, 28, False),
        (3.18, 175, 740, 4, 165, 22, False),
        (3.25, 905, 720, 3, 165, 22, False),
        (5.55, 225, 420, 0, 160, 20, False),
        (6.75, 860, 410, 1, 165, 20, False),
        (8.05, 200, 660, 3, 155, 20, False),
        (9.20, 860, 640, 4, 160, 20, False),
    ]
    fuegos_html, fj = fuego_html_js("fw", bursts, rnd, z=3)
    js += fj

    # Completo Italiano OVNI flotando arriba al centro (guiño al meme flotante del ganador #1)
    ovni = (
        '      <div id="ovni" class="abs" style="left:470px;top:118px;width:140px;height:140px;z-index:5;display:flex;align-items:center;justify-content:center">'
        '<div class="abs" style="width:148px;height:148px;border-radius:50%;background:radial-gradient(circle,rgba(255,222,110,.55) 0,rgba(255,210,74,0) 70%)"></div>'
        '<img class="pix" src="assets/food/rec_completo_italiano.png" style="width:124px;height:124px;position:relative"></div>'
    )
    js.append('tl.fromTo("#ovni",{y:-10,rotation:-7},{y:14,rotation:7,duration:1.1,yoyo:true,repeat:8,ease:"sine.inOut"},0.0);')

    # 2 Chibis saltando en los flancos medios
    flancos = [("juan", 22, 828), ("dafne", 888, 828)]
    flancos_html = []
    for i, (c, x, y) in enumerate(flancos):
        flancos_html.append(
            f'      <div id="flc{i}" class="abs" style="left:{x}px;top:{y}px;width:170px;height:170px;z-index:5">'
            f'<div id="flci{i}" class="abs" style="inset:0">{tira(f"flcp{i}", f"chibi/{c}.png", 2)}</div></div>'
        )
        js += brincos(f"flci{i}", f"flcp{i}", 0.1 + i * 0.25, d, 0.55, 34)

    # TRÍO PRINCIPAL HOMBRO CON HOMBRO (con gorros cónicos de Año Nuevo + bengalas chispeando)
    m_html, jm = trio_personaje("tm", "millaray", 1.56, 225, 1085, 6, "gorro_fiesta_rojo.png", 8, (75, 59), d, beng_dx=-16, beng_dy=-10, gorro_w=176, gorro_rot=-8)
    n_html, jn = trio_personaje("tn", "nico", 1.56, 855, 1085, 6, "gorro_fiesta_rojo.png", 12, (283, 52), d, beng_dx=14, beng_dy=-10, gorro_w=176, gorro_rot=8)
    s_html, js_b = trio_personaje("ts", "seba", 1.20, 540, 912, 8, "gorro_fiesta_oro.png", 103, (100, 245), d, beng_dx=6, beng_dy=-68, gorro_w=204, gorro_rot=0, con_boca=True)
    js += jm + jn + js_b

    # Movimiento y saludo del trío desde Frame 0 + salto extra en el drop 3.00 s
    js.append(pose("s-boca", 5, 6, 0.0))  # sonrisa cálida todo el video
    js.append(pose("s-boca", 2, 6, 3.00))  # ¡wepa! abre la boca feliz al estallar
    js.append(pose("s-boca", 5, 6, 3.85))  # vuelve a sonrisa dulce
    js.append(mano("tmi", 0.05, d - 0.1))
    js.append(mano("tni", 0.25, d - 0.1))
    js.append(mano("tsi", 0.15, d - 0.1))
    for pid, amp, t_off in (("tmb", -12, 0.0), ("tnb", -12, 0.22), ("tsb", -15, 0.10)):
        rep = max(0, int((d - t_off - 0.08) / 0.48) - 1)
        js.append(f'tl.to("#{pid}",{{y:{amp},duration:0.48,yoyo:true,repeat:{rep},ease:"sine.inOut"}},{r(t_off)});')
    # Salto extra sincronizado con el drop 3.00 s
    for pid, h_s in (("tm", -46), ("tn", -46), ("ts", -58)):
        js.append(f'tl.to("#{pid}",{{y:{h_s},duration:0.20,yoyo:true,repeat:1,ease:"power2.out"}},{T_DROP});')

    # Props festivos en primer plano inferior: espumante + burbujas + copas + empanada
    burbujas_html = []
    for t_b in (3.02, 6.00):
        for i in range(10):
            bx = 128 + rnd.randint(-12, 16)
            by = 1488
            s = rnd.choice([10, 12, 14, 16])
            col = rnd.choice([ORO_VIVO, "#fff8e0", "#ffffff"])
            bid = f"bub_{int(t_b)}_{i}"
            burbujas_html.append(
                f'<div id="{bid}" class="abs" style="left:{bx}px;top:{by}px;width:{s}px;height:{s}px;border-radius:50%;background:{col};opacity:0;z-index:12"></div>'
            )
            t0 = t_b + i * 0.06
            dx = rnd.randint(-55, 75)
            dy = -rnd.randint(150, 340)
            js.append(f'tl.set("#{bid}",{{opacity:1}},{r(t0)});')
            js.append(f'tl.to("#{bid}",{{x:{dx},y:{dy},duration:0.75,ease:"power2.out"}},{r(t0)});')
            js.append(f'tl.to("#{bid}",{{opacity:0,duration:0.28,ease:"none"}},{r(t0 + 0.50)});')

    props_html = f"""      <img id="p-esp" class="abs pix" src="assets/art/espumante.png" style="left:16px;top:1458px;width:228px;height:380px;z-index:11;transform:rotate(-8deg);transform-origin:50% 85%">
      {''.join(burbujas_html)}
      <img id="p-cop" class="abs pix" src="assets/art/copas.png" style="left:822px;top:1505px;width:236px;height:236px;z-index:11;transform-origin:50% 60%">
      <img id="p-emp" class="abs pix" src="assets/food/rec_empanada_pino.png" style="left:692px;top:1696px;width:118px;height:118px;z-index:11">"""
    js.append('tl.to("#p-esp",{scale:1.08,rotation:6,duration:0.22,yoyo:true,repeat:1,ease:"power2.out"},2.98);')
    js.append('tl.to("#p-cop",{rotation:8,scale:1.08,duration:0.46,yoyo:true,repeat:18,ease:"sine.inOut"},0.1);')
    js.append('tl.to("#p-emp",{y:-12,duration:0.55,yoyo:true,repeat:16,ease:"sine.inOut"},0.2);')

    # 4 Mini chibis bailando en ambas esquinas inferiores
    minis = [
        ("conny", 4, 1732, 13), ("andrea", 136, 1750, 13),
        ("mario", 804, 1750, 13), ("valentin", 928, 1732, 13),
    ]
    minis_html = []
    for i, (c, x, y, z) in enumerate(minis):
        minis_html.append(
            f'      <div id="mn{i}" class="abs" style="left:{x}px;top:{y}px;width:154px;height:154px;z-index:{z}">'
            f'<div id="mni{i}" class="abs" style="inset:0">{tira(f"mnp{i}", f"chibi/{c}.png", 2)}</div></div>'
        )
        js += brincos(f"mni{i}", f"mnp{i}", 0.05 + (i % 2) * 0.22, d, 0.44, 30)

    # Cámara con suave zoom dinámico y punch en 3.00 s
    js.append('tl.fromTo("#cam",{scale:1.04},{scale:1.0,duration:2.95,ease:"sine.inOut"},0.0);')
    js.append('tl.to("#cam",{scale:1.04,duration:0.20,yoyo:true,repeat:1,ease:"power2.out"},3.00);')

    html = f"""    <div id="cam" class="abs" style="inset:0;transform-origin:50% 60%">
      <img id="bg" class="abs pix" src="assets/art/fondo_noche.png" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:0">
{lu}
      <div class="abs" style="inset:0;z-index:2;background:linear-gradient(180deg,rgba(8,10,34,.52) 0%,rgba(8,10,34,.22) 44%,rgba(8,10,34,0) 68%)"></div>
      {fuegos_html}
{ovni}
{chr(10).join(flancos_html)}
{m_html}
{n_html}
{s_html}
{props_html}
{chr(10).join(minis_html)}
    </div>

    <!-- Firma ultra discreta para no arruinar la tarjeta reenviable -->
    <div id="firma" class="abs" style="left:{SAFE_L}px;top:256px;width:{SAFE_W}px;display:flex;justify-content:center;z-index:14">
      <div class="firma-pill"><img src="assets/art/logo.png" style="width:30px;height:30px;border-radius:50%;border:2px solid {ORO}"><span>Villa del Chef</span></div>
    </div>

    <!-- Conteo regresivo 4-3-2-1 (0.00 - 2.98 s) -->
    <div id="c4" class="abs num" style="left:{SAFE_L}px;top:350px;width:{SAFE_W}px;z-index:15">4</div>
    <div id="c3" class="abs num" style="left:{SAFE_L}px;top:350px;width:{SAFE_W}px;opacity:0;z-index:15">3</div>
    <div id="c2" class="abs num" style="left:{SAFE_L}px;top:350px;width:{SAFE_W}px;opacity:0;z-index:15">2</div>
    <div id="c1" class="abs num" style="left:{SAFE_L}px;top:350px;width:{SAFE_W}px;opacity:0;z-index:15">1</div>

    <!-- Payoff dorado apilado SIN año hardcodeado (3.00 - 11.00 s) -->
    <div id="tit" class="abs" style="left:{SAFE_L}px;top:300px;width:{SAFE_W}px;text-align:center;opacity:0;z-index:15">
      <div class="tit-top">¡FELIZ</div>
      <div class="tit-bot">AÑO NUEVO!</div>
    </div>

    <!-- Giro emocional cálido (5.20 - 11.00 s) — el secreto de los 2.4M compartidos -->
    <div id="twist" class="abs" style="left:{SAFE_L}px;top:562px;width:{SAFE_W}px;display:flex;flex-direction:column;align-items:center;opacity:0;z-index:16">
      <div class="card-twist">Gracias por el año<br>más feliz de mi vida</div>
      <img id="heart" class="pix" src="assets/art/corazon_pixel.png" style="width:86px;height:79px;margin-top:12px">
    </div>

    <!-- Flash radial dorado en el drop (3.00 s) -->
    <div id="flash" class="abs" style="inset:0;z-index:20;background:radial-gradient(circle at 50% 34%,rgba(255,248,210,.92) 0,rgba(255,214,88,.55) 28%,rgba(255,180,60,.15) 56%,rgba(255,180,60,0) 78%);opacity:0"></div>"""

    css = f"""
.firma-pill{{display:flex;align-items:center;gap:8px;background:rgba(20,12,32,.66);color:{CREMA};border:2px solid rgba(255,210,74,.65);border-radius:999px;padding:4px 16px 4px 6px;font-size:22px;letter-spacing:0.03em;opacity:0.92}}
.num{{height:340px;display:flex;align-items:center;justify-content:center;font-size:310px;line-height:1;color:{ORO_VIVO};-webkit-text-stroke:26px {OSCURO};paint-order:stroke fill;text-shadow:0 0 38px rgba(255,214,74,.75),0 16px 0 #1c0f09}}
.tit-top{{font-size:128px;line-height:0.95;color:{ORO_VIVO};-webkit-text-stroke:22px {OSCURO};paint-order:stroke fill;text-shadow:0 0 30px rgba(255,214,74,.65),0 12px 0 #1c0f09}}
.tit-bot{{font-size:100px;line-height:1.0;color:{CREMA};-webkit-text-stroke:20px {OSCURO};paint-order:stroke fill;text-shadow:0 0 26px rgba(255,214,74,.55),0 12px 0 #1c0f09;margin-top:4px}}
.card-twist{{background:rgba(30,14,34,.84);color:{CREMA};border:5px solid {ORO};border-radius:28px;padding:16px 34px;font-size:44px;line-height:1.18;text-align:center;box-shadow:0 10px 0 rgba(10,6,18,.48),0 0 28px rgba(255,210,74,.28)}}
"""
    # Conteo 4-3-2-1
    js.append('tl.fromTo("#c4",{scale:1.12,opacity:1},{scale:0.95,duration:0.60,ease:"power2.out"},0.00);tl.set("#c4",{opacity:0},0.70);')
    js.append('tl.set("#c3",{opacity:1},0.70);tl.fromTo("#c3",{scale:1.42},{scale:0.96,duration:0.32,ease:"back.out(2)"},0.70);tl.set("#c3",{opacity:0},1.40);')
    js.append('tl.set("#c2",{opacity:1},1.40);tl.fromTo("#c2",{scale:1.46},{scale:0.98,duration:0.32,ease:"back.out(2)"},1.40);tl.set("#c2",{opacity:0},2.15);')
    js.append('tl.set("#c1",{opacity:1},2.15);tl.fromTo("#c1",{scale:1.54},{scale:1.00,duration:0.34,ease:"back.out(2)"},2.15);tl.set("#c1",{opacity:0},3.00);')

    # Drop 3.00 s: ¡FELIZ AÑO NUEVO! + flash dorado
    js.append('tl.fromTo("#flash",{opacity:0.88},{opacity:0,duration:0.42,ease:"power2.out",immediateRender:false},3.00);')
    js.append('tl.set("#tit",{opacity:1},3.00);')
    js.append('tl.fromTo("#tit",{scale:0.35,rotation:-5},{scale:1.0,rotation:0,duration:0.42,ease:"back.out(1.8)"},3.00);')
    js.append('tl.to("#tit",{scale:1.04,duration:0.55,yoyo:true,repeat:11,ease:"sine.inOut"},3.55);')

    # Giro emocional cálido (5.20 - 11.00 s) + corazón latiendo
    js.append('tl.fromTo("#twist",{opacity:0,y:28,scale:0.82},{opacity:1,y:0,scale:1,duration:0.58,ease:"back.out(1.5)",immediateRender:false},5.20);')
    js.append('tl.to("#heart",{scale:1.18,duration:0.42,yoyo:true,repeat:10,ease:"sine.inOut"},5.80);')

    return escena("fiesta", d, css, html, js)


def frontal():
    """Lluvia continua de glitter/bokeh desde Frame 0 + confeti fino desde el drop 3.00 s."""
    viaje_g = int(72 * TOTAL) + 4
    viaje_c = int(118 * TOTAL) + 4
    html = (
        f'    <div id="glx" class="abs" style="inset:0;z-index:2;opacity:0.85">'
        f'<div id="gl" class="ov" style="left:-80px;width:1240px;top:{-viaje_g}px;height:{viaje_g + H}px;background-image:url(assets/art/glitter_bokeh.png)"></div></div>\n'
        f'    <div id="cfx" class="abs" style="inset:0;z-index:3;opacity:0">'
        f'<div id="cf" class="ov pix" style="left:-100px;width:1280px;top:{-viaje_c}px;height:{viaje_c + H}px;background-image:url(assets/art/confeti_fino.png)"></div></div>'
    )
    js = [
        f'tl.fromTo("#gl",{{y:0}},{{y:{viaje_g},duration:{r(TOTAL)},ease:"none"}},0);',
        f'tl.fromTo("#glx",{{x:-18}},{{x:18,duration:{r(TOTAL / 4)},yoyo:true,repeat:3,ease:"sine.inOut"}},0);',
        f'tl.fromTo("#cf",{{y:0}},{{y:{viaje_c},duration:{r(TOTAL)},ease:"none"}},0);',
        f'tl.fromTo("#cfx",{{x:22}},{{x:-22,duration:{r(TOTAL / 4)},yoyo:true,repeat:3,ease:"sine.inOut"}},0);',
        f'tl.to("#cfx",{{opacity:0.82,duration:0.25,ease:"none"}},{T_DROP});',
    ]
    return escena("frontal", TOTAL, "#root{background:transparent!important}", html, js)


def index():
    son = [
        ("musica", "musica_viral.wav", 0.0, TOTAL, 0.86, 2),
        ("fuego_drop", "fuego_drop.wav", T_DROP, 2.2, 0.68, 3),
        ("corcho_pop", "corcho_pop.wav", T_DROP + 0.02, 0.45, 0.62, 4),
        ("fuego_s1", "fuego_suave.wav", 5.55, 1.3, 0.34, 5),
        ("fuego_s2", "fuego_suave.wav", 6.75, 1.3, 0.32, 7),
        ("fuego_s3", "fuego_suave.wav", 8.05, 1.3, 0.30, 8),
        ("fuego_s4", "fuego_suave.wav", 9.20, 1.3, 0.28, 9),
        ("pop_twist", "touch_pop.wav", T_TWIST, 0.08, 0.26, 6),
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
    <title>Villa del Chef · Feliz Año Nuevo</title>
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: {W}px; height: {H}px; overflow: hidden; background: #070a20; }}
      #root {{ width: 100%; height: 100%; position: relative; }}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="{TOTAL}" data-width="{W}" data-height="{H}">
      <div id="fiesta" data-composition-id="fiesta" data-composition-src="compositions/fiesta.html" data-start="0" data-duration="{TOTAL}" data-track-index="0" data-track-kind="graphics" data-width="{W}" data-height="{H}"></div>
      <div id="frontal" data-composition-id="frontal" data-composition-src="compositions/frontal.html" data-start="0" data-duration="{TOTAL}" data-track-index="1" data-track-kind="graphics" data-width="{W}" data-height="{H}" style="z-index:50"></div>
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
    with open(os.path.join(ROOT, "compositions", "fiesta.html"), "w", encoding="utf-8") as f:
        f.write(fiesta())
    with open(os.path.join(ROOT, "compositions", "frontal.html"), "w", encoding="utf-8") as f:
        f.write(frontal())
    with open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8") as f:
        f.write(index())
    print("Composición viral 11s lista en", ROOT)


if __name__ == "__main__":
    main()
