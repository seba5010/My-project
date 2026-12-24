# Video de APERTURA del juego: logo, cocina base real, los 28 personajes y todos a cocinar.
# Reutiliza las tarjetas de intro_personajes. Musica CC0, sin voz, sin "Proximamente".
import importlib.util, os
ROOT = os.path.dirname(os.path.abspath(__file__))
sp = importlib.util.spec_from_file_location("base", os.path.join(ROOT, "..", "intro_personajes", "construir_intro.py"))
B = importlib.util.module_from_spec(sp); sp.loader.exec_module(B)
r, b, CAST = B.r, B.BEATS, B.CAST
K0, R0, PER = 8, 24, 2                 # cocina en el golpe 8, personajes en el 24, 2 golpes (1 s) c/u
B.FIRST_BEAT, B.BEATS_PER_CARD = R0, PER
B.ROLL_START, F0 = b[R0], R0 + PER * len(CAST)
B.ROLL_END = b[F0]
END = b[F0 + 12]
HEAD = 'data-width="1920" data-height="1080"'
OPT = "data-layout-allow-overflow data-layout-allow-overlap data-layout-allow-occlusion"

def comp(cid, dur, css, body, js):
    return f'''<template>
  <style>{B.BASE_CSS}{css}</style>
  <div id="root" data-composition-id="{cid}" {HEAD} data-duration="{r(dur)}" {OPT}>{body}
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    {js}
    window.__timelines["{cid}"] = tl;
  </script>
</template>
'''

def hook():
    d = b[K0]
    body = f'''
    <div id="hk-rays" class="clip abs" data-start="0" data-duration="{r(d)}" data-track-index="0" style="left:-540px;top:-960px;width:3000px;height:3000px;opacity:.18;background:repeating-conic-gradient({B.ACCENT} 0deg 8deg,transparent 8deg 22.5deg)"></div>
    <img id="hk-logo" class="clip abs" src="assets/art/logo.png" data-start="0" data-duration="{r(d)}" data-track-index="1" style="left:610px;top:50px;width:700px;height:700px;border-radius:50%">
    <div id="hk-t" class="clip abs stroke" data-start="{r(b[4])}" data-duration="{r(d-b[4])}" data-track-index="2" style="left:0;top:830px;width:1920px;text-align:center;font-size:120px">¡BIENVENIDO A TU COCINA!</div>'''
    js = f'''tl.to("#hk-rays",{{rotation:40,duration:{r(d)},ease:"none"}},0);
    tl.from("#hk-logo",{{scale:.2,rotation:-25,duration:.45,ease:"back.out(2.2)"}},.03);
    tl.to("#hk-logo",{{scale:1.04,duration:.25,yoyo:true,repeat:5,ease:"sine.inOut"}},{r(b[1])});
    tl.from("#hk-t",{{y:200,scale:.6,duration:.3,ease:"back.out(2)"}},{r(b[4])});'''
    return comp("hook", d, "#root{background:radial-gradient(circle at 50% 45%,#5a3420,#140c08 70%)}", body, js)

# (palabra, x, y del plano a zoom 2, sprite del chef, x, y del chef, placa abajo)
SHOTS = [("LAVA", 0, -204, "chef_front", 860, 640, True), ("PICA", -724, -204, "chef_front", 1420, 640, True),
         ("COCINA", 0, -1080, "chef_cheer", 1330, 95, False), ("¡SIRVE!", -1920, -1080, "chef_plate", 560, 95, False)]

def cocina():
    t0 = b[K0]; d = b[R0] - t0
    body = f'''
    <div id="kc" class="clip abs" data-start="0" data-duration="{r(d)}" data-track-index="0" style="inset:0"><img id="kc-img" class="abs pix" src="assets/art/cocina.png" style="left:0;top:0;width:1920px;height:1080px;transform-origin:0 0"></div>'''
    js = 'tl.set("#kc-img",{scale:1,x:0,y:0},0);'
    for i, (word, x, y, spr, cx, cy, low) in enumerate(SHOTS):
        s = r(b[K0 + i * 4] - t0); L = r(b[K0 + (i + 1) * 4] - b[K0 + i * 4])
        pos = "bottom:70px" if low else "top:70px"
        side = "left:0;border-left:none;border-radius:0 44px 44px 0;padding:0 80px 0 100px" if i != 3 else "right:0;border-right:none;border-radius:44px 0 0 44px;padding:0 100px 0 80px"
        body += f'''
    <img id="kc-c{i}" class="clip abs pix" data-start="{s}" data-duration="{L}" data-track-index="1" src="assets/chibi/{spr}.png" style="left:{cx}px;top:{cy}px;width:400px;height:400px">
    <div id="kc-p{i}" class="clip abs" data-start="{s}" data-duration="{L}" data-track-index="2" style="{side};{pos};height:200px;display:flex;align-items:center;background:{B.DARK};border-top:6px solid {B.ACCENT};border-bottom:6px solid {B.ACCENT};color:{B.CREAM};font-size:140px;box-shadow:0 10px 0 rgba(0,0,0,.35)"><span style="color:{B.ACCENT};margin-right:36px">{i+1}</span>{word}</div>'''
        js += f'''
    tl.to("#kc-img",{{scale:2,x:{x},y:{y},duration:.4,ease:"power3.inOut"}},{r(max(0, s - .12))});
    tl.from("#kc-c{i}",{{scale:0,transformOrigin:"50% 100%",duration:.3,ease:"back.out(2)"}},{r(s + .2)});
    tl.to("#kc-c{i}",{{y:-28,duration:.25,yoyo:true,repeat:3,ease:"sine.inOut"}},{r(s + .6)});
    tl.from("#kc-p{i}",{{x:{-900 if i != 3 else 900},duration:.28,ease:"power3.out"}},{r(s + .12)});'''
    return comp("cocina", d, "#root{background:#140c08}", body, js)

def final():
    d = END - b[F0]
    imgs, js, idx = "", "", 0
    for ri, row in enumerate([CAST[0:10], CAST[10:19], CAST[19:28]]):
        x0 = (1920 - len(row) * 172) // 2 - 20
        for j, (cid, _) in enumerate(row):
            imgs += f'<img id="fn{idx}" class="abs pix" src="assets/chibi/{cid}_cheer.png" style="left:{x0+j*172}px;top:{300+ri*120}px;width:212px;height:212px;z-index:{ri+1}">'
            js += f'tl.from("#fn{idx}",{{y:-260,opacity:0,duration:.28,ease:"bounce.out"}},{r(.05+idx*.045)});tl.to("#fn{idx}",{{y:-20,duration:.25,yoyo:true,repeat:{int((d-2)/.25)//2*2-1},ease:"sine.inOut"}},{r(1.75+(idx%2)*.12)});'
            idx += 1
    body = f'''
    <div id="fn-g" class="clip abs" data-start="0" data-duration="{r(d)}" data-track-index="0" style="inset:0"><img class="abs pix" src="assets/art/cocina.png" style="left:0;top:0;width:1920px;height:1080px">{imgs}</div>
    <div id="fn-t" class="clip abs stroke" data-start="1.3" data-duration="{r(d-1.3)}" data-track-index="1" style="left:0;top:30px;width:1920px;text-align:center;font-size:200px;color:{B.ACCENT}">¡A COCINAR!</div>
    <div id="fn-b" class="clip abs" data-start="0" data-duration="{r(d)}" data-track-index="2" style="inset:0"><div id="fn-k" class="abs" style="inset:0;background:#000;opacity:0"></div></div>'''
    js += f'''
    tl.from("#fn-t",{{scale:2.4,opacity:0,duration:.25,ease:"power3.out"}},1.3);
    tl.to("#fn-t",{{scale:1.05,duration:.25,yoyo:true,repeat:{int((d-2.4)/.25)//2*2-1},ease:"sine.inOut"}},1.75);
    tl.to("#fn-k",{{opacity:1,duration:.4,ease:"none"}},{r(d-.42)});'''
    return comp("final", d, "#root{background:#000}", body, js)

def index():
    sc = [("hook", 0, b[K0]), ("cocina", b[K0], b[R0]), ("roll", b[R0], b[F0]), ("final", b[F0], END)]
    h = "\n".join(f'      <div id="{n}" data-composition-id="{n}" data-composition-src="compositions/{n}.html" data-start="{r(a)}" data-duration="{r(z-a)}" data-track-index="0" data-track-kind="graphics" {HEAD}></div>' for n, a, z in sc)
    fx = [("impact", .03, .88, .5), ("whoosh_a", b[8], .34, .35), ("whoosh_b", b[12], .34, .35), ("cooking_sizzle", b[16], 1.2, .5), ("dish_ready", b[20], .78, .5), ("level_up", b[F0] + 1.3, .9, .4)]
    fx += [("touch_pop", b[R0 + k * PER], .1, .3) for k in range(len(CAST))]
    a = "\n".join(f'      <audio id="fx{i}" class="clip" src="assets/audio/{n}.wav" data-start="{r(t)}" data-duration="{L}" data-volume="{v}" data-track-index="{3+i%2}"></audio>' for i, (n, t, L, v) in enumerate(fx))
    return f'''<!doctype html>
<html lang="es"><head><meta charset="UTF-8" /><meta name="viewport" content="width=1920, height=1080" />
<script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
<style>*{{margin:0;padding:0;box-sizing:border-box}}html,body{{width:1920px;height:1080px;overflow:hidden;background:#000}}#root{{width:100%;height:100%;position:relative}}</style></head>
<body><div id="root" data-composition-id="main" data-start="0" data-duration="{r(END)}" {HEAD}>
{h}
      <audio id="musica" class="clip" src="assets/audio/catchyswing_cc0.mp3" data-start="0" data-duration="{r(END)}" data-volume="0.85" data-fade-out="1.2" data-track-index="2"></audio>
{a}
</div><script>window.__timelines = window.__timelines || {{}}; window.__timelines["main"] = gsap.timeline({{ paused: true }});</script></body></html>
'''

for n, f in (("hook", hook), ("cocina", cocina), ("roll", B.roll), ("final", final)):
    open(os.path.join(ROOT, "compositions", n + ".html"), "w", encoding="utf-8").write(f())
open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8").write(index())
print("cocina", b[K0], "roll", b[R0], "final", b[F0], "fin", END)
