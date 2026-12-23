# -*- coding: utf-8 -*-
"""Genera index.html del TikTok vertical de la intro: tráiler v2 al centro + pasarelas de chibis del elenco."""
import os
R = os.path.dirname(os.path.abspath(__file__))
D = 79.3
NOMBRES = {"andres_arica": "Andrés", "benja_bacaba": "Benja", "diego_serena": "Diego S.", "diego_vallenar": "Diego V.",
           "maty_hermano": "Maty", "chef": "Chef"}
cast = sorted({f.rsplit("_", 1)[0] for f in os.listdir(os.path.join(R, "assets/chibi")) if f.endswith("_front.png")})
def nombre(c): return NOMBRES.get(c, c.capitalize())

# Pasarela inferior: todos caminando a la derecha->izquierda, con nombre
SP = 240
fila_baja = []
for i, c in enumerate(cast):
    pose = "cheer" if i % 3 == 1 else "front"
    fila_baja.append(f'<div class="chb" style="left:{i*SP}px"><img id="pb-{i}" class="pix" src="assets/chibi/{c}_{pose}.png" '
                     f'style="width:240px;height:240px"><div class="nm">{nombre(c)}</div></div>')
ancho_bajo = len(cast) * SP
# Pasarela superior: celebrando, sentido contrario, más chicos
SP2 = 140
orden2 = cast[::-1]
fila_alta = [f'<img id="pa-{i}" class="pix chs" src="assets/chibi/{c}_cheer.png" style="left:{i*SP2}px">' for i, c in enumerate(orden2 * 2)]
ancho_alto = len(orden2) * 2 * SP2

saltos_b = "\n".join(f'tl.to("#pb-{i}",{{y:-22,duration:0.28,ease:"sine.out",yoyo:true,repeat:{int((D-0.5)/0.28)-1 | 1}}},{(i%4)*0.14:.2f});'
                     for i in range(len(cast)))
saltos_a = "\n".join(f'tl.to("#pa-{i}",{{y:-14,duration:0.35,ease:"sine.inOut",yoyo:true,repeat:{int((D-0.5)/0.35)-1 | 1}}},{(i%3)*0.12:.2f});'
                     for i in range(len(orden2) * 2))

html = f"""<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1080, height=1920" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
@font-face{{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}}
*{{margin:0;padding:0;box-sizing:border-box}}
html,body{{width:1080px;height:1920px;overflow:hidden;background:#140c08}}
#root{{position:relative;width:1080px;height:1920px;overflow:hidden;background:#140c08;font-family:'Fredoka',sans-serif;font-weight:700}}
.abs{{position:absolute}}
.pix{{image-rendering:pixelated}}
.big{{position:absolute;left:120px;width:768px;text-align:center;color:#fff4dc;letter-spacing:0.01em;
 -webkit-text-stroke:14px #3b2418;paint-order:stroke fill;text-shadow:0 10px 0 #24140b;line-height:1.05}}
.sub{{position:absolute;left:120px;width:768px;text-align:center;color:#fff4dc;font-size:40px;
 -webkit-text-stroke:9px #3b2418;paint-order:stroke fill;text-shadow:0 6px 0 #24140b}}
.tag{{position:absolute;padding:14px 40px;background:#3b2418;border:6px solid #f2b33d;border-radius:40px;
 color:#fff4dc;font-size:44px;white-space:nowrap;box-shadow:0 10px 0 rgba(0,0,0,.38)}}
.chb{{position:absolute;top:0;width:240px;text-align:center}}
.nm{{margin-top:-22px;display:inline-block;padding:4px 14px;background:#3b2418;border:3px solid #f2b33d;border-radius:18px;
 color:#fff4dc;font-size:24px;white-space:nowrap}}
.chs{{position:absolute;top:0;width:135px;height:135px}}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="tiktok_intro" data-start="0" data-duration="{D}"
         data-width="1080" data-height="1920" data-layout-allow-overflow data-layout-allow-overlap>

      <div id="ti-bg" class="clip abs" data-start="0" data-duration="{D}" data-track-index="0"
           style="inset:0;background:
             repeating-linear-gradient(135deg,rgba(242,179,61,.05) 0 40px,rgba(0,0,0,0) 40px 80px),
             radial-gradient(circle at 50% 42%,#5a351f 0%,#2a170d 55%,#140c08 100%)"></div>

      <div id="ti-luz" class="clip abs" data-start="0" data-duration="{D}" data-track-index="1"
           style="left:-200px;top:1500px;width:1480px;height:420px;z-index:1;
             background:radial-gradient(ellipse at 50% 30%,rgba(255,214,140,.28),rgba(0,0,0,0) 70%)"></div>

      <div id="ti-desfile-alto" class="clip abs" data-start="0" data-duration="{D}" data-track-index="2"
           data-layout-allow-safe-zone style="left:0;top:130px;width:{ancho_alto}px;height:150px;z-index:2;opacity:.9">
        {''.join(fila_alta)}
      </div>

      <div id="ti-title" class="clip big" data-start="0" data-duration="{D}" data-track-index="3" style="top:296px;font-size:86px;white-space:nowrap;z-index:5">VILLA DEL CHEF</div>
      <div id="ti-sub" class="clip sub" data-start="0" data-duration="{D}" data-track-index="4" style="top:405px;z-index:5">Un juego indie de cocina chilena</div>

      <video id="ti-trailer" class="clip abs" src="assets/clips/trailer_v2.mp4"
             data-start="0" data-duration="{D}" data-media-start="0" data-track-index="5" data-has-audio="true"
             playsinline
             style="left:40px;top:500px;width:1000px;height:563px;object-fit:contain;background:#0e0805;
                    border:8px solid #f2b33d;border-radius:28px;box-shadow:0 16px 0 rgba(0,0,0,.45);z-index:4"></video>

      <div id="ti-prox" class="clip big" data-start="0" data-duration="{D}" data-track-index="6" style="top:1090px;left:120px;width:660px;font-size:72px;color:#f2b33d;z-index:5">PRÓXIMAMENTE</div>
      <div id="ti-follow" class="clip tag" data-start="0" data-duration="{D}" data-track-index="7" style="top:1180px;left:120px;width:660px;text-align:center;font-size:30px;padding:10px 16px;border-width:5px;z-index:5">Síguenos para ver el desarrollo</div>

      <div id="ti-pasarela" class="clip abs" data-start="0" data-duration="{D}" data-track-index="8"
           style="left:0;top:1572px;width:1080px;height:46px;z-index:2;background:linear-gradient(#c98a3a,#7a4a22);
             border-top:6px solid #f2b33d;border-bottom:6px solid #3b2418"></div>

      <div id="ti-desfile-bajo" class="clip abs" data-start="0" data-duration="{D}" data-track-index="9"
           data-layout-allow-safe-zone style="left:0;top:1330px;width:{ancho_bajo}px;height:300px;z-index:3">
        {''.join(fila_baja)}
      </div>
    </div>

    <script>
      const tl = gsap.timeline({{ paused: true }});
      tl.from("#ti-title", {{ scale: 0.55, opacity: 0, duration: 0.6, ease: "back.out(2.2)" }}, 0.15);
      tl.from("#ti-sub", {{ y: 30, opacity: 0, duration: 0.5, ease: "power2.out" }}, 0.55);
      tl.from("#ti-prox", {{ scale: 0.7, opacity: 0, duration: 0.6, ease: "back.out(2)" }}, 1.0);
      tl.from("#ti-follow", {{ y: 40, opacity: 0, duration: 0.5, ease: "power2.out" }}, 1.4);
      tl.to("#ti-prox", {{ scale: 1.06, duration: 1.0, ease: "sine.inOut", yoyo: true, repeat: 75 }}, 2.2);
      // Desfile inferior hacia la izquierda; superior hacia la derecha
      tl.fromTo("#ti-desfile-bajo", {{ x: 0 }}, {{ x: {-(ancho_bajo - 1080)}, duration: {D}, ease: "none" }}, 0);
      tl.fromTo("#ti-desfile-alto", {{ x: {-(ancho_alto - 1080)} }}, {{ x: 0, duration: {D}, ease: "none" }}, 0);
{saltos_b}
{saltos_a}
      window.__timelines = window.__timelines || {{}};
      window.__timelines["tiktok_intro"] = tl;
    </script>
  </body>
</html>
"""
open(os.path.join(R, "index.html"), "w", encoding="utf-8").write(html)
print(len(cast), "personajes; ancho bajo", ancho_bajo, "alto", ancho_alto)
