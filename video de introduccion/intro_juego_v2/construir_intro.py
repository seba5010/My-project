# Arma la intro v2: index.html (trabajo, 1920x1080) y la carpeta entrega_720 (1280x720 exacto, sin reescalar el pixel art).
# Orden: prepara_material.py -> construir_intro.py -> HyperFrames (hf.sh)
import os, glob, json, shutil
A = os.path.dirname(os.path.abspath(__file__)); os.chdir(A)
D = json.load(open('assets/datos.json', encoding='utf8'))
IM = [[os.path.basename(f)[:-4], 'assets/img/' + os.path.basename(f)] for f in sorted(glob.glob('assets/img/*.png'))]
IM += [['p_' + os.path.basename(f)[:-4], 'assets/pelea/' + os.path.basename(f)] for f in sorted(glob.glob('assets/pelea/*.jpg'))]
open('datos.js', 'w', encoding='utf8').write('window.INTRO_DATOS=' + json.dumps(D, ensure_ascii=False) + ';\nwindow.INTRO_IMAGENES=' + json.dumps(IM) + ';\n')
DUR = 23.0; b = lambda n: round(n * .5, 3)
# (archivo, segundo, duración, volumen)
FX = [('impact', .30, .9, .55), ('whoosh_a', 1.45, .35, .5), ('door_open', 1.82, .45, .5), ('cooking_sizzle', b(4), 1.5, .55), ('dish_ready', b(5.5), .8, .5),
      ('touch_pop', b(7) + .28, .08, .4), ('whoosh_b', b(9) - .1, .45, .4), ('impact', b(10), .9, .5), ('coin_clink', b(10) + .1, .35, .5), ('coin_clink', b(10) + .32, .35, .4)]
FX += [('whoosh_a', b(11 + 2 * i) - .2, .35, .30) for i in range(9)]
FX += [('level_up', b(25), 1.1, .38), ('vs_choque', b(29), .5, .5), ('vs_puno', b(30) + .06, .2, .7), ('vs_nocaut', b(31) + .05, 1.0, .6), ('touch_pop', b(32) + .15, .08, .5), ('dish_ready', b(32) + .3, .7, .45),
       ('vs_aire', b(34) + .12, .2, .5), ('vs_choque', b(34) + .36, .9, .45), ('touch_pop', b(36) + .3, .08, .6), ('touch_pop', b(36) + .42, .08, .6), ('level_up', b(36) + .56, 1.1, .45), ('coin_clink', b(36) + .66, .35, .45),
       ('whoosh_b', b(38), .45, .4), ('touch_pop', b(38) + .3, .08, .4), ('dish_ready', b(38) + .45, .8, .4), ('impact', b(40), .9, .5), ('impact', b(43), .9, .6), ('level_up', b(43) + .02, 1.1, .4)]
def pagina(w, h, cw, ch):
    son = '\n'.join(f'  <audio id="fx{i}" class="clip" src="assets/audio/{n}.wav" data-start="{round(t, 3)}" data-duration="{d}" data-volume="{v}" data-track-index="{2 + i % 3}"></audio>' for i, (n, t, d, v) in enumerate(FX))
    return f'''<!doctype html>
<html lang="es"><head><meta charset="UTF-8" /><meta name="viewport" content="width={w}, height={h}" />
<script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
<style>
@font-face{{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}}
@font-face{{font-family:'Caveat';src:url('assets/fonts/Caveat-Bold.ttf');font-weight:700}}
*{{margin:0;padding:0;box-sizing:border-box}}html,body{{width:{w}px;height:{h}px;overflow:hidden;background:#000}}
#root{{position:relative;width:{w}px;height:{h}px;overflow:hidden}}#lienzo{{position:absolute;left:0;top:0;width:{w}px;height:{h}px}}
</style></head>
<body><div id="root" data-composition-id="main" data-start="0" data-duration="{DUR}" data-width="{w}" data-height="{h}">
  <canvas id="lienzo" class="clip" data-start="0" data-duration="{DUR}" data-track-index="0" width="{cw}" height="{ch}"></canvas>
  <audio id="musica" class="clip" src="assets/audio/musica_23s.wav" data-start="0" data-duration="{DUR}" data-volume="0.85" data-track-index="1"></audio>
{son}
</div>
<script src="datos.js"></script><script src="intro.js"></script>
<script>window.__timelines = window.__timelines || {{}}; const tl = gsap.timeline({{ paused: true }}); tl.to({{ t: 0 }}, {{ t: 1, duration: {DUR}, ease: "none" }}, 0); window.INTRO_LISTO.then(() => {{ window.__timelines["main"] = tl; }});</script></body></html>
'''
open('index.html', 'w', encoding='utf8').write(pagina(1920, 1080, 2560, 1440))
E7 = 'entrega_720/'; os.makedirs(E7, exist_ok=True)
open(E7 + 'index.html', 'w', encoding='utf8').write(pagina(1280, 720, 1280, 720))
for f in ('intro.js', 'datos.js', 'hyperframes.json', 'package.json'): shutil.copy(f, E7 + f)
for r, _, fs in os.walk('assets'):
    os.makedirs(E7 + r, exist_ok=True)
    for f in fs: shutil.copy(os.path.join(r, f), os.path.join(E7 + r, f))
print('listo', len(IM), 'imágenes', len(FX), 'sonidos')
