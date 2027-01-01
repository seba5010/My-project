# Versión v4 (Consenso Antigravity + Codex) — 9.0 s · 1080x1920 · Loop Real
# Mejoras aplicadas tras la revisión de Codex (gpt-6.3-astra):
#   1. Hook 0:00: "QUIEN TE MANDÓ ESTO…" + Completo Italiano cayendo y rebotando en el gorro de Seba (0.72 s).
#   2. Conteo rápido 3-2-1 (0.85 - 1.78 s) -> explosión festiva "¡FELIZ AÑO NUEVO!" (1.80 s).
#   3. Dedicatoria chilena en 2 golpes (cero segundos planos):
#        3.60 - 6.05 s: "Gracias por apañarme / este año"
#        6.10 - 8.60 s: "¿Me apañai otro más?" + corazón pixel art latiendo
#   4. Composición limpia: sin los 6 chibis miniatura, glitter 0.35, confeti 0.45, flash 0.40/0.20s, props -22%.
#   5. Audio sin enmascaramiento (boing en 0.72 s, corcho separado en 2.18 s, pistas sin duplicados) y loop visual real.
import json
import math
import os
import random

ROOT = os.path.dirname(os.path.abspath(__file__))
W, H, FONDO = 1080, 1920, 2022
TOTAL = 9.0
T_BOING = 0.72
T_DROP = 1.80
T_TWIST1 = 3.60
T_TWIST2 = 6.10
T_LOOP_OUT = 8.55

CREMA, OSCURO, ORO, ORO_VIVO, ROJO = "#fff4dc", "#3b2418", "#ffd24a", "#ffe46b", "#c8283c"
CORAL, TURQ, MAG = "#ff5a5f", "#4dd4e6", "#f078e6"
LUCES = [ORO_VIVO, "#fff6cf", CORAL, TURQ, MAG]

MEDIDAS = json.load(open(os.path.join(ROOT, "medidas.json"), encoding="utf-8"))
SAFE_L, SAFE_W = 194, 692  # centrado exacto en x = 540 px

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


def bengala_html_js(bid, x, y, w, z, dur, fase_ini=0):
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
    js.append(f'tl.to("#{bid}",{{scale:1.12,duration:0.22,yoyo:true,repeat:{rep_s},ease:"sine.inOut"}},0.0);')
    return html, js


def fuego_html_js(prefix, bursts, rnd, z=3):
    elems, js = [], []
    for b, (t, x, y, col_idx, radio, n_part) in enumerate(bursts):
        for i in range(n_part):
            ang = i / n_part * 2 * math.pi + rnd.uniform(-0.08, 0.08)
            L = (radio if i % 2 == 0 else radio * 0.62) * rnd.uniform(0.88, 1.12)
            s = 13 if i % 2 == 0 else 9
            fid = f"{prefix}{b}_{i}"
            col = LUCES[col_idx] if i % 3 else "#fff6cf"
            dx = int(math.cos(ang) * L)
            dy = int(math.sin(ang) * L)
            elems.append(
                f'<div id="{fid}" class="abs" style="left:{x - s // 2}px;top:{y - s // 2}px;width:{s}px;height:{s}px;background:{col};opacity:0;z-index:{z}"></div>'
            )
            js.append(f'tl.set("#{fid}",{{opacity:1}},{r(t)});')
            js.append(f'tl.to("#{fid}",{{x:{dx},y:{dy},duration:0.52,ease:"power3.out"}},{r(t)});')
            js.append(f'tl.to("#{fid}",{{y:{dy + 46},opacity:0,duration:0.48,ease:"power1.in"}},{r(t + 0.52)});')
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
    gh = int(gorro_w * 112 / 96)
    gx = cx * esc - gorro_w * 0.5
    gy = head_top_y * esc - gh * 0.78
    gorro_html = (
        f'<img id="{pid}_gorro" class="abs pix" src="assets/art/{gorro_img}" '
        f'style="left:{r(gx)}px;top:{r(gy)}px;width:{gorro_w}px;height:{gh}px;transform:rotate({gorro_rot}deg);transform-origin:50% 90%;z-index:4">'
    )
    bw = 108
    bh = int(bw * 100 / 80)
    bx = hand_tip[0] * esc - bw * 0.5 + beng_dx
    by = hand_tip[1] * esc - bh * 0.62 + beng_dy
    beng_html, bj = bengala_html_js(f"{pid}_bg", bx, by, bw, 5, dur, fase_ini=0 if pid == "ts" else 1)

    boca_html = ""
    if con_boca:
        boca_html = f'<div class="abs" style="left:{r(287 * esc)}px;top:{r(263 * esc)}px;width:{r(60 * esc)}px;height:{r(40 * esc)}px;z-index:3">{tira("s-boca", "gente/boca.png", 6, "pix")}</div>'

    html = (
        f'      <div id="{pid}" class="abs" style="left:{left}px;top:{top_y}px;width:{cw}px;height:{ch}px;z-index:{z};transform-origin:50% 88%;filter:drop-shadow(0 0 18px rgba(10,8,28,.55))">'
        f'<div id="{pid}b" class="abs" style="inset:0;transform-origin:50% 88%">'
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

    # Fuegos artificiales: 5 grandes en T_DROP=1.80 + 3 suaves en el tramo emotivo
    bursts = [
        (1.80, 225, 440, 0, 195, 24),
        (1.80, 855, 420, 2, 190, 24),
        (1.80, 540, 300, 1, 205, 26),
        (2.05, 185, 720, 4, 145, 20),
        (2.12, 895, 700, 3, 145, 20),
        (4.10, 230, 410, 0, 135, 18),
        (5.55, 855, 400, 1, 135, 18),
        (7.15, 220, 620, 3, 130, 18),
    ]
    fuegos_html, fj = fuego_html_js("fw", bursts, rnd, z=3)
    js += fj

    # TRÍO PROTAGONISTA LIMPIO (sin chibis miniatura compitiendo por atención)
    m_html, jm = trio_personaje("tm", "millaray", 1.56, 225, 1085, 6, "gorro_fiesta_rojo.png", 8, (75, 59), d, beng_dx=-16, beng_dy=-10, gorro_w=176, gorro_rot=-8)
    n_html, jn = trio_personaje("tn", "nico", 1.56, 855, 1085, 6, "gorro_fiesta_rojo.png", 12, (283, 52), d, beng_dx=14, beng_dy=-10, gorro_w=176, gorro_rot=8)
    s_html, js_b = trio_personaje("ts", "seba", 1.20, 540, 912, 8, "gorro_fiesta_oro.png", 103, (100, 245), d, beng_dx=6, beng_dy=-68, gorro_w=204, gorro_rot=0, con_boca=True)
    js += jm + jn + js_b

    # Posición exacta del pompón del gorro dorado de Seba en pantalla:
    # seba_top = 912, head_top_y*esc = 123.6 -> cabeza y=1035.6; gorro_w=204, gh=238, gy = 123.6 - 185.6 = -62 -> top_gorro = 912 - 62 = 850
    # Pompón en ~y = 875 px -> Completo (122x122) toca el pompón cuando su top = 768 px (base en ~880 px)
    completo_html = (
        '      <img id="comp" class="abs pix" src="assets/food/rec_completo_italiano.png" '
        'style="left:479px;top:0px;width:122px;height:122px;z-index:11;transform-origin:50% 50%">'
    )
    # 10 chispas doradas del rebote cómico en el pompón (540, 868)
    boing_sparks = []
    for i in range(10):
        ang = -math.pi + (i + 0.5) / 10.0 * math.pi  # abanico hacia arriba
        dist = rnd.uniform(90, 175)
        sz = rnd.choice([10, 12, 14])
        col = LUCES[i % len(LUCES)]
        sid = f"bsp_{i}"
        dx, dy = int(math.cos(ang) * dist), int(math.sin(ang) * dist)
        boing_sparks.append(
            f'<div id="{sid}" class="abs" style="left:{540 - sz // 2}px;top:{868 - sz // 2}px;width:{sz}px;height:{sz}px;background:{col};opacity:0;z-index:12"></div>'
        )
        js.append(f'tl.set("#{sid}",{{opacity:1}},{T_BOING});')
        js.append(f'tl.to("#{sid}",{{x:{dx},y:{dy},duration:0.42,ease:"power3.out"}},{T_BOING});')
        js.append(f'tl.to("#{sid}",{{opacity:0,duration:0.22,ease:"none"}},{r(T_BOING + 0.28)});')

    # Trayectoria cómica del Completo Italiano (con loop exacto y: -20 en t=0.0 y t=9.0!)
    js.append('tl.fromTo("#comp",{y:-20,rotation:-20},{y:768,rotation:15,duration:0.72,ease:"power2.in"},0.00);')
    # Rebote hacia arriba con giro 360° y salida limpia por el cielo
    js.append(f'tl.to("#comp",{{y:-160,x:140,rotation:395,duration:0.78,ease:"power2.out"}},{T_BOING});')
    js.append('tl.set("#comp",{x:0,y:-140,rotation:-36},8.58);')
    js.append('tl.to("#comp",{y:-20,rotation:-20,duration:0.42,ease:"power1.in"},8.58);')

    # Reacción física del trío al boing del completo (0.72 s)
    js.append('tl.to("#ts_gorro",{scaleY:0.74,scaleX:1.22,duration:0.10,yoyo:true,repeat:1,ease:"power2.out"},0.72);')
    js.append('tl.to("#tm",{rotation:-6,y:-18,duration:0.14,yoyo:true,repeat:1,ease:"power2.out"},0.74);')
    js.append('tl.to("#tn",{rotation:6,y:-18,duration:0.14,yoyo:true,repeat:1,ease:"power2.out"},0.74);')
    js.append('tl.to("#ts",{y:14,duration:0.10,yoyo:true,repeat:1,ease:"power2.out"},0.72);')

    # Caras y saludos del trío
    js.append(pose("s-boca", 5, 6, 0.00))  # sonrisa inicial
    js.append(pose("s-boca", 3, 6, 0.62))  # sorpresa al caer el completo!
    js.append(pose("s-boca", 2, 6, T_DROP))  # ¡feliz al estallar Año Nuevo!
    js.append(pose("s-boca", 5, 6, 2.75))  # sonrisa cálida para la dedicatoria
    js.append(mano("tmi", 0.05, d - 0.1))
    js.append(mano("tni", 0.20, d - 0.1))
    js.append(mano("tsi", 0.12, d - 0.1))
    for pid, amp, t_off in (("tmb", -10, 0.0), ("tnb", -10, 0.18), ("tsb", -12, 0.08)):
        rep = max(0, int((d - t_off - 0.08) / 0.48) - 1)
        js.append(f'tl.to("#{pid}",{{y:{amp},duration:0.48,yoyo:true,repeat:{rep},ease:"sine.inOut"}},{r(t_off)});')
    # Salto extra sincronizado con el drop 1.80 s
    for pid, h_s in (("tm", -40), ("tn", -40), ("ts", -50)):
        js.append(f'tl.to("#{pid}",{{y:{h_s},duration:0.18,yoyo:true,repeat:1,ease:"power2.out"}},{T_DROP});')

    # Props inferiores reducidos ~22 % para dar aire limpio (sin tapar zona inferior TikTok)
    burbujas_html = []
    for i in range(10):
        bx = 118 + rnd.randint(-10, 12)
        by = 1545
        s = rnd.choice([9, 11, 13])
        col = rnd.choice([ORO_VIVO, "#fff8e0", "#ffffff"])
        bid = f"bub_{i}"
        burbujas_html.append(
            f'<div id="{bid}" class="abs" style="left:{bx}px;top:{by}px;width:{s}px;height:{s}px;border-radius:50%;background:{col};opacity:0;z-index:12"></div>'
        )
        t0 = 2.18 + i * 0.055  # sincronizado con corcho_pop_v4.wav separado en 2.18 s!
        dx = rnd.randint(-46, 60)
        dy = -rnd.randint(135, 290)
        js.append(f'tl.set("#{bid}",{{opacity:1}},{r(t0)});')
        js.append(f'tl.to("#{bid}",{{x:{dx},y:{dy},duration:0.70,ease:"power2.out"}},{r(t0)});')
        js.append(f'tl.to("#{bid}",{{opacity:0,duration:0.24,ease:"none"}},{r(t0 + 0.48)});')

    props_html = f"""      <img id="p-esp" class="abs pix" src="assets/art/espumante.png" style="left:36px;top:1515px;width:178px;height:296px;z-index:11;transform:rotate(-8deg);transform-origin:50% 85%">
      {''.join(burbujas_html)}
      <img id="p-cop" class="abs pix" src="assets/art/copas.png" style="left:860px;top:1562px;width:184px;height:184px;z-index:11;transform-origin:50% 60%">
      <img id="p-emp" class="abs pix" src="assets/food/rec_empanada_pino.png" style="left:754px;top:1704px;width:94px;height:94px;z-index:11">"""
    js.append('tl.to("#p-esp",{scale:1.08,rotation:6,duration:0.20,yoyo:true,repeat:1,ease:"power2.out"},2.16);')
    js.append('tl.to("#p-cop",{rotation:8,scale:1.07,duration:0.46,yoyo:true,repeat:14,ease:"sine.inOut"},0.1);')
    js.append('tl.to("#p-emp",{y:-10,duration:0.55,yoyo:true,repeat:12,ease:"sine.inOut"},0.2);')

    # Cámara: inicia en 1.04, relaja a 1.00, y REGRESA exactamente a 1.04 en 8.55..9.00 para loop real sin salto!
    js.append('tl.fromTo("#cam",{scale:1.04},{scale:1.00,duration:1.75,ease:"power2.out"},0.00);')
    js.append(f'tl.to("#cam",{{scale:1.03,duration:0.18,yoyo:true,repeat:1,ease:"power2.out"}},{T_DROP});')
    js.append(f'tl.to("#cam",{{scale:1.04,duration:0.42,ease:"sine.inOut"}},{T_LOOP_OUT});')

    html = f"""    <div id="cam" class="abs" style="inset:0;transform-origin:50% 60%">
      <img id="bg" class="abs pix" src="assets/art/fondo_noche.png" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:0">
{lu}
      <div class="abs" style="inset:0;z-index:2;background:linear-gradient(180deg,rgba(8,10,34,.52) 0%,rgba(8,10,34,.22) 44%,rgba(8,10,34,0) 68%)"></div>
      {fuegos_html}
{m_html}
{n_html}
{s_html}
{completo_html}
      {''.join(boing_sparks)}
{props_html}
    </div>

    <!-- Firma discreta -->
    <div id="firma" class="abs" style="left:{SAFE_L}px;top:218px;width:{SAFE_W}px;display:flex;justify-content:center;z-index:14">
      <div class="firma-pill"><img src="assets/art/logo.png" style="width:28px;height:28px;border-radius:50%;border:2px solid {ORO}"><span>Villa del Chef</span></div>
    </div>

    <!-- 0.00 - 0.84 s: Hook de curiosidad en Frame 0 -->
    <div id="hook" class="abs hook-txt" style="left:{SAFE_L}px;top:330px;width:{SAFE_W}px;z-index:15">QUIEN TE<br>MANDÓ ESTO…</div>

    <!-- 0.85 - 1.78 s: Conteo rápido 3-2-1 -->
    <div id="c3" class="abs num" style="left:{SAFE_L}px;top:335px;width:{SAFE_W}px;opacity:0;z-index:15">3</div>
    <div id="c2" class="abs num" style="left:{SAFE_L}px;top:335px;width:{SAFE_W}px;opacity:0;z-index:15">2</div>
    <div id="c1" class="abs num" style="left:{SAFE_L}px;top:335px;width:{SAFE_W}px;opacity:0;z-index:15">1</div>

    <!-- 1.80 - 8.60 s: Titular dorado (se achica y sube en 3.60 s para ceder protagonismo a la dedicatoria) -->
    <div id="tit" class="abs" style="left:{SAFE_L}px;top:300px;width:{SAFE_W}px;text-align:center;opacity:0;z-index:15;transform-origin:50% 0%">
      <div class="tit-top">¡FELIZ</div>
      <div class="tit-bot">AÑO NUEVO!</div>
    </div>

    <!-- 3.60 - 6.05 s: Golpe emocional 1 (chileno y cercano) -->
    <div id="tw1" class="abs" style="left:{SAFE_L}px;top:492px;width:{SAFE_W}px;display:flex;justify-content:center;opacity:0;z-index:16">
      <div class="card-twist">Gracias por<br>apañarme este año</div>
    </div>

    <!-- 6.10 - 8.60 s: Golpe emocional 2 (pregunta compartible + corazón) -->
    <div id="tw2" class="abs" style="left:{SAFE_L}px;top:492px;width:{SAFE_W}px;display:flex;flex-direction:column;align-items:center;opacity:0;z-index:16">
      <div class="card-twist">¿Me apañai<br>otro más?</div>
      <img id="heart" class="pix" src="assets/art/corazon_pixel.png" style="width:94px;height:86px;margin-top:16px">
    </div>

    <!-- Flash radial dorado reducido (0.40, 0.20 s) según recomendación de Codex -->
    <div id="flash" class="abs" style="inset:0;z-index:20;background:radial-gradient(circle at 50% 34%,rgba(255,248,210,.92) 0,rgba(255,214,88,.55) 28%,rgba(255,180,60,0) 76%);opacity:0"></div>"""

    css = f"""
.firma-pill{{display:flex;align-items:center;gap:8px;background:rgba(20,12,32,.66);color:{CREMA};border:2px solid rgba(255,210,74,.65);border-radius:999px;padding:4px 16px 4px 6px;font-size:21px;letter-spacing:0.03em;opacity:0.92}}
.hook-txt{{font-size:74px;line-height:1.06;text-align:center;color:{CREMA};-webkit-text-stroke:16px {OSCURO};paint-order:stroke fill;text-shadow:0 0 28px rgba(255,214,74,.65),0 12px 0 #1c0f09}}
.num{{height:310px;display:flex;align-items:center;justify-content:center;font-size:290px;line-height:1;color:{ORO_VIVO};-webkit-text-stroke:24px {OSCURO};paint-order:stroke fill;text-shadow:0 0 34px rgba(255,214,74,.70),0 14px 0 #1c0f09}}
.tit-top{{font-size:122px;line-height:0.95;color:{ORO_VIVO};-webkit-text-stroke:20px {OSCURO};paint-order:stroke fill;text-shadow:0 0 26px rgba(255,214,74,.55),0 11px 0 #1c0f09}}
.tit-bot{{font-size:96px;line-height:1.0;color:{CREMA};-webkit-text-stroke:18px {OSCURO};paint-order:stroke fill;text-shadow:0 0 22px rgba(255,214,74,.45),0 11px 0 #1c0f09;margin-top:4px}}
.card-twist{{background:rgba(28,12,34,.86);color:{CREMA};border:5px solid {ORO};border-radius:30px;padding:18px 38px;font-size:52px;line-height:1.15;text-align:center;box-shadow:0 10px 0 rgba(10,6,18,.48),0 0 26px rgba(255,210,74,.26)}}
"""
    # Hook 0.00 - 0.84 s
    js.append('tl.fromTo("#hook",{scale:1.04,opacity:1},{scale:1.00,duration:0.55,ease:"power2.out"},0.00);')
    js.append('tl.to("#hook",{opacity:0,scale:0.92,duration:0.12,ease:"power2.in"},0.72);')

    # Conteo rápido 3-2-1 (0.85 - 1.78 s)
    js.append('tl.set("#c3",{opacity:1},0.85);tl.fromTo("#c3",{scale:1.40},{scale:0.96,duration:0.20,ease:"back.out(2)"},0.85);tl.set("#c3",{opacity:0},1.18);')
    js.append('tl.set("#c2",{opacity:1},1.18);tl.fromTo("#c2",{scale:1.45},{scale:0.98,duration:0.20,ease:"back.out(2)"},1.18);tl.set("#c2",{opacity:0},1.50);')
    js.append('tl.set("#c1",{opacity:1},1.50);tl.fromTo("#c1",{scale:1.52},{scale:1.00,duration:0.20,ease:"back.out(2)"},1.50);tl.set("#c1",{opacity:0},1.80);')

    # Drop 1.80 s: flash suave (0.40, 0.20 s) + titular ¡FELIZ AÑO NUEVO!
    js.append(f'tl.fromTo("#flash",{{opacity:0.40}},{{opacity:0,duration:0.20,ease:"power2.out",immediateRender:false}},{T_DROP});')
    js.append(f'tl.set("#tit",{{opacity:1}},{T_DROP});')
    js.append(f'tl.fromTo("#tit",{{scale:0.38,rotation:-4}},{{scale:1.0,rotation:0,duration:0.36,ease:"back.out(1.8)"}},{T_DROP});')

    # 3.60 s: titular se achica y sube ligeramente para ceder el centro a la dedicatoria
    js.append(f'tl.to("#tit",{{scale:0.70,y:-20,duration:0.36,ease:"power2.inOut"}},{T_TWIST1});')

    # Golpe emocional 1: "Gracias por apañarme este año" (3.60 - 6.05 s)
    js.append(f'tl.fromTo("#tw1",{{opacity:0,y:26,scale:0.86}},{{opacity:1,y:0,scale:1,duration:0.38,ease:"back.out(1.5)",immediateRender:false}},{T_TWIST1});')
    js.append(f'tl.to("#tw1",{{opacity:0,y:-18,scale:0.90,duration:0.20,ease:"power2.in"}},{r(T_TWIST2 - 0.20)});')

    # Golpe emocional 2: "¿Me apañai otro más?" + corazón latiendo (6.10 - 8.55 s)
    js.append(f'tl.fromTo("#tw2",{{opacity:0,y:24,scale:0.84}},{{opacity:1,y:0,scale:1,duration:0.38,ease:"back.out(1.6)",immediateRender:false}},{T_TWIST2});')
    js.append('tl.to("#heart",{scale:1.18,duration:0.36,yoyo:true,repeat:4,ease:"sine.inOut"},6.48);')

    # Cierre loop limpio (8.55 - 8.95 s): retira suavemente titular y dedicatoria hacia Frame 0
    js.append(f'tl.to("#tw2",{{opacity:0,y:16,duration:0.32,ease:"power2.in"}},{T_LOOP_OUT});')
    js.append(f'tl.to("#tit",{{opacity:0,scale:0.66,duration:0.34,ease:"power2.in"}},{T_LOOP_OUT});')

    return escena("fiesta", d, css, html, js)


def frontal():
    """Glitter sutil (0.35) continuo + confeti fino (0.45) en 1.80..8.60 s regresando limpio a Frame 0."""
    viaje_g = int(68 * TOTAL) + 4
    viaje_c = int(112 * TOTAL) + 4
    html = (
        f'    <div id="glx" class="abs" style="inset:0;z-index:2;opacity:0.35">'
        f'<div id="gl" class="ov" style="left:-80px;width:1240px;top:{-viaje_g}px;height:{viaje_g + H}px;background-image:url(assets/art/glitter_bokeh.png)"></div></div>\n'
        f'    <div id="cfx" class="abs" style="inset:0;z-index:3;opacity:0">'
        f'<div id="cf" class="ov pix" style="left:-100px;width:1280px;top:{-viaje_c}px;height:{viaje_c + H}px;background-image:url(assets/art/confeti_fino.png)"></div></div>'
    )
    js = [
        f'tl.fromTo("#gl",{{y:0}},{{y:{viaje_g},duration:{r(TOTAL)},ease:"none"}},0);',
        f'tl.fromTo("#glx",{{x:-14}},{{x:14,duration:{r(TOTAL / 4)},yoyo:true,repeat:3,ease:"sine.inOut"}},0);',
        f'tl.fromTo("#cf",{{y:0}},{{y:{viaje_c},duration:{r(TOTAL)},ease:"none"}},0);',
        f'tl.fromTo("#cfx",{{x:18}},{{x:-18,duration:{r(TOTAL / 4)},yoyo:true,repeat:3,ease:"sine.inOut"}},0);',
        f'tl.to("#cfx",{{opacity:0.45,duration:0.22,ease:"none"}},{T_DROP});',
        'tl.to("#cfx",{opacity:0.0,duration:0.30,ease:"none"},8.65);',
    ]
    return escena("frontal", TOTAL, "#root{background:transparent!important}", html, js)


def index():
    # Pistas de audio estrictamente separadas (0 warnings duplicate_audio_track)
    son = [
        ("musica", "musica_v4.wav", 0.0, TOTAL, 0.86, 2),
        ("boing", "completo_caida_boing.wav", 0.0, 1.15, 0.68, 3),
        ("fuego_drop", "fuego_drop_v4.wav", T_DROP, 1.8, 0.64, 4),
        ("corcho_pop", "corcho_pop_v4.wav", 2.18, 0.42, 0.66, 5),
        ("fuego_s1", "fuego_suave_v4.wav", 4.10, 1.1, 0.30, 6),
        ("fuego_s2", "fuego_suave_v4.wav", 5.55, 1.1, 0.28, 7),
        ("fuego_s3", "fuego_suave_v4.wav", 7.15, 1.1, 0.26, 8),
        ("pop_tw1", "touch_pop.wav", T_TWIST1, 0.08, 0.22, 9),
        ("pop_tw2", "touch_pop.wav", T_TWIST2, 0.08, 0.22, 10),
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
    <title>Villa del Chef · Feliz Año Nuevo (v4)</title>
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
    print("Composición v4 (9.0 s, Consenso Codex+Antigravity) lista en", ROOT)


if __name__ == "__main__":
    main()
