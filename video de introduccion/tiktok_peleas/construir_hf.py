# -*- coding: utf-8 -*-
"""Escribe el proyecto de HyperFrames (hf/) con las tomas de guion.py: letras, montaje, cierre y sonido."""
import json, sys
sys.path.insert(0, 'D:/herramientas/pylibs')
from guion import GUION
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
ORO, CREMA, ROJO, VERDE, AZUL = '#ffd060', '#fff6de', '#ff5c46', '#96eb78', '#8ccdff'
T, x = [], 0
for s in GUION: T.append(round(x, 2)); x += s['dura']
TOTAL = round(x, 2)
# corte: [(texto, y del centro, tamaño, color, entra, sale)]
L = {
 0: [('¿EMPATARON<br>COCINANDO?', 415, 112, CREMA, 0, 1.2), ('SE ARREGLA<br>A GOLPES', 415, 120, ORO, 1.2, 2.4)],
 1: [('VS', 1066, 230, ORO, .2, 2.4), ('ASÍ SE JUEGA', 1214, 84, CREMA, .5, 2.4)],
 2: [('INDICA TU APUESTA', 345, 88, ORO, 0, 3.2), ('¡Y COMPITE!', 462, 104, CREMA, 1.2, 3.2), ('monedas del juego, no dinero real', 555, 36, CREMA, .4, 3.2)],
 3: [('RONDA 1', 350, 108, ORO, 0, 3.2), ('CONECTA 3 PLATOS', 478, 74, CREMA, .2, 3.2)],
 4: [('RONDA 1', 350, 108, ORO, 0, 3.2), ('CADA TRÍO ES UNA VENTA', 478, 60, VERDE, .2, 3.2)],
 5: [('RONDA 2', 350, 108, ORO, 0, 2.8), ('GANA QUIEN VENDE MÁS', 478, 62, CREMA, .2, 2.8)],
 6: [('RONDA 2', 350, 108, ORO, 0, 3.6), ('¡ÚLTIMOS SEGUNDOS!', 478, 70, ROJO, .2, 3.6)],
 7: [('¿IGUALES?', 350, 120, ORO, 0, 3.6), ('¡ROMPEN LA COCINA!', 500, 72, CREMA, 1.2, 3.6)],
 8: [('RONDA 3', 1020, 140, ORO, .1, 2.0), ('¡PELEA!', 1160, 140, ROJO, .4, 2.0)],
 10: [('SIN TURNOS', 350, 108, ORO, 0, 2.8), ('MUÉVETE, SALTA Y PEGA', 478, 62, CREMA, .2, 2.8)],
 11: [('DEFENSA', 350, 108, ORO, 0, 2.4), ('CÚBRETE A TIEMPO', 478, 74, AZUL, .2, 2.4)],
 12: [('COMBOS', 350, 108, ORO, 0, 2.8), ('3 GOLPES Y TE PRENDES', 478, 62, CREMA, .2, 2.8)],
 13: [('AIRE Y SUELO', 350, 104, ORO, 0, 3.2), ('PATADA VOLADORA Y BARRIDA', 478, 52, CREMA, .2, 3.2)],
 14: [('60 SEGUNDOS', 350, 104, ORO, 0, 2.4), ('O HASTA EL NOCAUT', 478, 72, ROJO, .2, 2.4)],
 16: [('¿QUIÉN GANA:<br>CAMILO O CONNY?', 700, 96, ORO, .1, 2.0), ('Comenta tu favorito', 880, 64, CREMA, .4, 2.0), ('PRÓXIMAMENTE', 1040, 104, ORO, 2.4, 5.2), ('VILLA DEL CHEF', 1160, 88, CREMA, 2.8, 5.2)],
}
ESC = [('gancho', 0, 3), ('rondas', 3, 9), ('pelea', 9, 16), ('cierre', 16, 17)]
CSS = """@font-face{font-family:'Fredoka';src:url('assets/Fredoka-Bold.ttf');font-weight:700}
#root{position:absolute;inset:0;overflow:hidden;font-family:'Fredoka',sans-serif;font-weight:700}
.caja{position:absolute;left:0;width:1080px;height:0;display:flex;align-items:center;justify-content:center}
.letra{text-align:center;line-height:1.02;white-space:nowrap;paint-order:stroke fill;-webkit-text-stroke-color:#30180e;-webkit-text-stroke-style:solid;text-shadow:0 .09em 0 #140804}
#logo{position:absolute;left:190px;top:270px;width:700px;height:700px}"""
hosts = []
for nom, a, b in ESC:
    t0, dura = T[a], round((T[b] if b < len(T) else TOTAL) - T[a], 2); html, js = [], []
    if nom == 'cierre':
        html.append('<img id="logo" class="clip" data-start="2.0" data-duration="3.2" data-track-index="4" src="assets/logo.png" alt="Villa del Chef">'); js.append('tl.fromTo("#logo",{scale:.2,opacity:0},{scale:1,opacity:1,duration:.4,ease:"back.out(1.7)"},2.0);')
    for i in range(a, b):
        for k, (tx, y, tam, col, e, f) in enumerate(L.get(i, ())):
            q = f'{nom}-{i}-{k}'; ini = round(T[i] - t0 + e, 2)
            igual = k == 0 and L.get(i - 1, [('',)])[0][0] == tx and i > a      # el mismo cartel sigue: no vuelve a saltar
            html.append(f'<div id="{q}" class="clip caja" data-start="{ini}" data-duration="{round(f - e, 2)}" data-track-index="{k}" style="top:{y}px"><div id="{q}-t" class="letra" style="font-size:{tam}px;color:{col};-webkit-text-stroke-width:{round(tam * .2)}px">{tx}</div></div>')
            if not igual and not (i == 0 and k == 0): js.append(f'tl.fromTo("#{q}-t",{{scale:.3,opacity:0}},{{scale:1,opacity:1,duration:.24,ease:"back.out(2)"}},{ini});')
            js.append(f'tl.fromTo("#{q}-t",{{y:0}},{{y:-6,duration:.2,yoyo:true,repeat:{max(1, int((f - e - .4) / .2) // 2 * 2 - 1)},ease:"sine.inOut",immediateRender:false}},{round(ini + .3, 2)});')
    open(f'hf/compositions/{nom}.html', 'w', encoding='utf-8').write(f'<template>\n<style>{CSS}</style>\n<div id="root" data-composition-id="{nom}" data-duration="{dura}" data-width="1080" data-height="1920" data-layout-allow-overlap data-layout-allow-occlusion>\n' + '\n'.join(html) + '\n</div>\n<script>\nconst tl = gsap.timeline({ paused: true });\n' + '\n'.join(js) + f'\nwindow.__timelines["{nom}"] = tl;\n</script>\n</template>\n')
    hosts.append(f'<div id="{nom}" data-composition-id="{nom}" data-composition-src="compositions/{nom}.html" data-start="{t0}" data-duration="{dura}" data-track-index="1" data-track-kind="graphics" data-width="1080" data-height="1920" style="z-index:5"></div>')
vid = [f'<video id="toma{i:02d}" class="clip" src="assets/t{i:02d}.mp4" data-start="{T[i]}" data-duration="{s["dura"]}" data-track-index="0" muted playsinline></video>' for i, s in enumerate(GUION)]
# destello corto en los cortes que cambian de tema
des = ''.join(f'tl.fromTo("#destello",{{opacity:.75}},{{opacity:0,duration:.22,ease:"power2.out",immediateRender:false}},{T[i]});' for i in (1, 2, 3, 5, 8, 9, 12, 16))
open('hf/index.html', 'w', encoding='utf-8').write(f'''<!doctype html>
<html lang="es"><head><meta charset="UTF-8" /><meta name="viewport" content="width=1080, height=1920" /><title>Villa del Chef · Chef VS Chef</title>
<script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
<style>*{{margin:0;padding:0;box-sizing:border-box}}html,body{{width:1080px;height:1920px;overflow:hidden;background:#1a0d08}}#root{{position:relative;width:100%;height:100%}}video{{position:absolute;inset:0;width:1080px;height:1920px;object-fit:cover}}#destello{{position:absolute;inset:0;background:#fff3d0;opacity:0;z-index:4}}</style></head>
<body><div id="root" data-composition-id="main" data-start="0" data-duration="{TOTAL}" data-width="1080" data-height="1920">
{chr(10).join(vid)}
<div id="destello"></div>
{chr(10).join(hosts)}
<audio id="juego" class="clip" src="assets/juego.wav" data-start="0" data-duration="{TOTAL}" data-volume="1" data-track-index="2"></audio>
<audio id="musica" class="clip" src="assets/musica.wav" data-start="0" data-duration="{TOTAL}" data-volume="0.9" data-track-index="3"></audio>
</div><script>window.__timelines=window.__timelines||{{}};const tl=gsap.timeline({{paused:true}});{des}window.__timelines["main"]=tl;</script></body></html>
''')
im = Image.open('hf/logo_src.png').convert('RGB'); m = im.copy()
for q in ((0, 0), (1023, 0), (0, 1023), (1023, 1023)): ImageDraw.floodfill(m, q, (255, 0, 255), thresh=26)
al = Image.fromarray(np.where((np.array(m) == (255, 0, 255)).all(2), 0, 255).astype('uint8')).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1))
im.putalpha(al); im.save('hf/assets/logo.png'); print(TOTAL)
