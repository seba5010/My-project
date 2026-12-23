# -*- coding: utf-8 -*-
"""TikTok de novedades: el teléfono del chef (vertical 1080x1920, sin voz).
Usa las capturas reales del juego (Reports/QA_Capturas/telefono) y el estilo de
construir_tiktoks.py (Fredoka, #3b2418, #fff4dc, #f2b33d, #1f5c5a).
Regla del dueño: no nombrar Vicuña, valle, Elqui ni la radio; esos textos de la UI
se tapan solo en la copia usada por el video (el juego no se toca).
"""
import os
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance, ImageFont

from construir_tiktoks import (setup_project, write_html, slam, pop, build_sfx,
                               build_closing, SRC_ASSETS, ROOT)

CAPS = os.path.join(ROOT, "..", "Reports", "QA_Capturas", "telefono")
PHONE_BOX = (592, 870, 1048, 1805)  # recorte del teléfono dentro de la captura 1080x1920
CREAM = (250, 246, 236)

# (archivo, titular, subtítulo)
VIEWS = [  # (archivo, titular, subtítulo, punto de toque en el recorte 456x935)
    ("01_ShowHome", "TU TELÉFONO", "todas tus apps en un toque", (84, 320)),
    ("02_ShowShop", "TIENDA ONLINE", "compra insumos sin salir", (131, 570)),
    ("08_ShowDishMenu", "TU CARTA", "+70 platos por desbloquear", (232, 390)),
    ("07_ShowRecipeBookExperiment", "LABORATORIO", "mezcla y descubre recetas", (63, 468)),
    ("16_ShowMilagros", "MILAGROS", "poderes para la hora punta", (88, 275)),
    ("10_ShowChat", "CHAT", "tus amigos te escriben", (93, 485)),
    ("12_ShowMiDia", "MI DÍA", "mira cuánto ganaste", (354, 240)),
]


def prepare_images(adir):
    tdir = os.path.join(adir, "tel")
    os.makedirs(tdir, exist_ok=True)
    font = ImageFont.truetype(os.path.join(SRC_ASSETS, "fonts", "Fredoka-Bold.ttf"), 13)
    for name, _, _, _ in VIEWS:
        im = Image.open(os.path.join(CAPS, name + ".png")).convert("RGB").crop(PHONE_BOX)
        if name == "01_ShowHome":
            d = ImageDraw.Draw(im)
            # línea de clima con nombre de la zona
            d.rectangle((40, 230, 300, 252), fill=im.getpixel((330, 242)))
            # etiqueta de la app de radio -> "Radio"
            bg = im.getpixel((250, 368))
            d.rectangle((236, 358, 316, 378), fill=bg)
            w = d.textlength("Radio", font=font)
            d.text((276 - w / 2, 360), "Radio", fill=(92, 72, 60), font=font)
        im.save(os.path.join(tdir, name + ".png"))
    # fondo: cocina real desenfocada y oscurecida
    bg = Image.open(os.path.join(CAPS, "00_restaurante.png")).convert("RGB")
    bg.save(os.path.join(tdir, "restaurante.png"))
    blur = bg.filter(ImageFilter.GaussianBlur(14))
    ImageEnhance.Brightness(blur).enhance(0.42).save(os.path.join(tdir, "fondo.png"))


def make_telefono(musica="hora_pico", proyecto="tiktok_telefono"):
    needed = {"art/keyart.png", "audio/hora_pico.mp3", "audio/impact.wav",
              "audio/whoosh_a.wav", "audio/whoosh_b.wav", "audio/touch_pop.wav",
              "audio/coin_clink.wav", "audio/level_up.wav"}
    needed |= {f"chibi/{k}_cheer.png" for k in ["nico", "andrea", "seba", "millaray", "mario"]}
    pdir = setup_project(proyecto, needed)
    prepare_images(os.path.join(pdir, "assets"))

    hook, per, bait = 1.9, 2.0, 1.9
    t_close = hook + per * len(VIEWS) + bait
    close_dur = 4.6
    total = t_close + close_dur

    # Gancho: la cocina real, zoom hacia la pestaña TELÉFONO
    body = ('      <div id="bg" class="clip abs" data-start="0" data-duration="%.2f" data-track-index="0" style="inset:0">\n'
            '        <img class="abs" src="assets/tel/fondo.png" style="inset:0;width:1080px;height:1920px">\n'
            '      </div>\n') % t_close
    body += ('      <div id="hk" class="clip abs" data-start="0" data-duration="%.2f" data-track-index="2" style="inset:0;overflow:hidden;z-index:3">\n'
             '        <img id="hk-img" class="abs pix" src="assets/tel/restaurante.png" style="left:0;top:0;width:1080px;height:1920px">\n'
             '        <div id="hk-ring" class="abs" style="left:838px;top:1822px;width:220px;height:90px;border:8px solid #f2b33d;border-radius:50px;opacity:0"></div>\n'
             '      </div>\n'
             '      <div id="hk-t1" class="big clip" data-start="0" data-duration="%.2f" data-track-index="3" style="top:200px;font-size:96px;z-index:8">POV: tu restaurante<br>ahora tiene</div>\n'
             '      <div id="hk-t2" class="big clip" data-start="0" data-duration="%.2f" data-track-index="4" style="top:420px;font-size:170px;color:#f2b33d;z-index:8">CELULAR</div>\n'
             '      <div id="hk-new" class="bubble clip" data-start="0.35" data-duration="%.2f" data-track-index="5" style="left:380px;top:70px;background:#d2322d;color:#fff4dc;border-color:#3b2418;font-size:44px;z-index:9;transform:rotate(8deg)">¡NUEVO!</div>\n'
             ) % (hook, hook, hook, hook - 0.35)
    js = ('      tl.fromTo("#hk-t2", {scale:1}, {scale:1.12, duration:0.09, yoyo:true, repeat:3, ease:"sine.inOut"}, 0.05);\n'
          f'      tl.to(["#hk-t1", "#hk-t2", "#hk-new"], {{y:-60, opacity:0, duration:0.18, ease:"power2.in"}}, {hook - 0.25:.2f});\n' +
          pop("#hk-new", 0.35) +
          '      tl.fromTo("#hk-img", {scale:1}, {scale:1.1, duration:1.2, ease:"sine.inOut", transformOrigin:"88% 96%"}, 0.0);\n'
          '      tl.fromTo("#hk-ring", {opacity:0, scale:1.3}, {opacity:1, scale:1, duration:0.2, ease:"back.out(2)"}, 0.75);\n'
          '      tl.to("#hk-ring", {scale:0.9, duration:0.1, yoyo:true, repeat:1, ease:"sine.inOut"}, 1.05);\n'
          f'      tl.to("#hk-img", {{scale:2.6, opacity:0, duration:0.45, ease:"expo.in", transformOrigin:"88% 96%"}}, {hook - 0.5:.2f});\n'
          f'      tl.to("#hk-ring", {{opacity:0, duration:0.2}}, {hook - 0.5:.2f});\n')

    sfx = [(0.0, "impact", 0.7), (1.05, "touch_pop", 0.6), (hook - 0.45, "whoosh_b", 0.5)]

    # Vistas del teléfono: el teléfono entra y sale lateralmente, titular arriba
    PH_W, PH_H = 620, 1271  # 456x935 escalado x1.36
    ph_left, ph_top = (1080 - PH_W) // 2, 470
    sc = PH_W / 456.0
    n = len(VIEWS)
    for i, (name, title, sub, tap) in enumerate(VIEWS):
        t0 = hook + i * per
        p = f"v{i}"
        body += (f'      <div id="{p}" class="clip abs" data-start="{t0:.2f}" data-duration="{per:.2f}" data-track-index="2" style="inset:0;z-index:4">\n'
                 f'        <div id="{p}-ph" class="abs" style="left:{ph_left}px;top:{ph_top}px;width:{PH_W}px;height:{PH_H}px;'
                 f'border-radius:46px;overflow:hidden;border:10px solid #3b2418;box-shadow:0 0 0 6px #f2b33d,0 26px 0 rgba(0,0,0,.45);background:#faf6ec">\n'
                 f'          <img class="abs" src="assets/tel/{name}.png" style="left:0;top:0;width:100%;height:100%">\n'
                 f'        </div>\n'
                 f'        <div id="{p}-t" class="big" style="top:150px;font-size:112px">{title}</div>\n'
                 f'        <div id="{p}-s" class="big" style="top:300px;font-size:54px;color:#f2b33d;-webkit-text-stroke:9px #3b2418">{sub}</div>\n'
                 f'        <div id="{p}-tap" class="abs" style="left:{ph_left + 10 + tap[0] * sc - 45:.0f}px;top:{ph_top + 10 + tap[1] * sc - 45:.0f}px;width:90px;height:90px;border-radius:50%;'
                 f'background:rgba(255,255,255,.55);border:6px solid #fff4dc;box-shadow:0 0 0 6px rgba(59,36,24,.55);opacity:0"></div>\n'
                 f'        <div id="{p}-n" class="plate" style="top:1790px;left:auto;right:auto;font-size:44px;padding:12px 30px 12px 34px">{i + 1}/{n}</div>\n'
                 f'        <div id="{p}-fl" class="abs" style="inset:0;background:#fff;opacity:0"></div>\n'
                 f'      </div>\n')
        js += (f'      tl.fromTo("#{p}-ph", {{x:900, rotation:6}}, {{x:0, rotation:0, duration:0.42, ease:"expo.out"}}, {t0:.2f});\n'
               f'      tl.fromTo("#{p}-ph", {{scale:1}}, {{scale:1.035, duration:{per - 0.6:.2f}, ease:"none"}}, {t0 + 0.42:.2f});\n'
               f'      tl.to("#{p}-ph", {{x:-900, rotation:-6, duration:0.3, ease:"power3.in"}}, {t0 + per - 0.3:.2f});\n' +
               slam(f"#{p}-t", t0 + 0.08) +
               f'      tl.fromTo("#{p}-s", {{y:26, opacity:0}}, {{y:0, opacity:1, duration:0.3, ease:"expo.out"}}, {t0 + 0.32:.2f});\n'
               f'      tl.to(["#{p}-t", "#{p}-s"], {{y:-40, opacity:0, duration:0.2, ease:"power2.in"}}, {t0 + per - 0.25:.2f});\n'
               f'      tl.fromTo("#{p}-fl", {{opacity:0.75}}, {{opacity:0, duration:0.16, ease:"none"}}, {t0:.2f});\n'
               f'      tl.fromTo("#{p}-tap", {{scale:1.6, opacity:0}}, {{scale:1, opacity:1, duration:0.18, ease:"expo.out"}}, {t0 + 0.75:.2f});\n'
               f'      tl.to("#{p}-tap", {{scale:0.8, duration:0.1, yoyo:true, repeat:1, ease:"sine.inOut"}}, {t0 + 0.95:.2f});\n'
               f'      tl.to("#{p}-tap", {{scale:2.2, opacity:0, duration:0.35, ease:"power2.out"}}, {t0 + 1.2:.2f});\n'
               f'      tl.fromTo("#{p}-n", {{x:-200}}, {{x:0, duration:0.3, ease:"expo.out"}}, {t0 + 0.1:.2f});\n')
        sfx.append((t0 + 0.95, "touch_pop", 0.45))
        sfx.append((t0, "whoosh_a", 0.4))
        if name == "02_ShowShop":
            sfx.append((t0 + 0.9, "coin_clink", 0.5))
        if name == "16_ShowMilagros":
            sfx.append((t0 + 0.8, "level_up", 0.45))

    tb = hook + per * n
    body += (f'      <div id="bt" class="clip abs" data-start="{tb:.2f}" data-duration="{bait:.2f}" data-track-index="2" style="inset:0;z-index:4">\n'
             f'        <div id="bt-q" class="big" style="top:230px;font-size:104px">¿CUÁL APP<br>PRUEBAS<br>PRIMERO?</div>\n')
    for k, (name, _, _, _) in enumerate(VIEWS[:6]):
        x = 120 + (k % 3) * 310
        y = 690 + (k // 3) * 440
        body += (f'        <img id="bt-i{k}" class="abs" src="assets/tel/{name}.png" style="left:{x}px;top:{y}px;width:200px;height:410px;'
                 f'border-radius:22px;border:6px solid #3b2418;box-shadow:0 0 0 4px #f2b33d">\n')
    body += (f'        <div id="bt-c" class="bubble" style="left:300px;top:1570px;width:480px;text-align:center;background:#f2b33d;font-size:48px">COMENTA</div>\n'
             f'      </div>\n')
    js += slam("#bt-q", tb + 0.05)
    for k in range(6):
        js += f'      tl.fromTo("#bt-i{k}", {{scale:0, rotation:{-8 if k % 2 else 8}}}, {{scale:1, rotation:0, duration:0.3, ease:"back.out(1.8)"}}, {tb + 0.25 + k * 0.07:.2f});\n'
        sfx.append((tb + 0.25 + k * 0.07, "touch_pop", 0.3))
    js += pop("#bt-c", tb + 0.8)
    cb, cj = build_closing(t_close, dur=close_dur)
    body += cb
    js += cj
    sfx.append((t_close + 0.35, "impact", 0.7))

    mus = ""
    if musica:
        mus = (f'      <audio id="mus" class="clip" src="assets/audio/{musica}.mp3" data-start="0" data-duration="{total:.2f}" '
               f'data-media-start="20" data-volume="0.5" data-fade-in="0.05" data-fade-out="1.4" data-track-index="1"></audio>\n')
    write_html(pdir, proyecto, total, body, js, mus + build_sfx(sfx))
    print(f"[OK] tiktok_telefono generado ({total:.1f} s)")


if __name__ == "__main__":
    make_telefono("hora_pico", "tiktok_telefono")
    make_telefono(None, "tiktok_telefono_sin_musica")
