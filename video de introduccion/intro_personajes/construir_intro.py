# Construye la intro de personajes de Villa del Chef (HyperFrames).
# Música: "Catchy Swing" (OpenGameArt, CC0). Sin voz. Cortes alineados a los golpes (120 BPM).
import json, os

ROOT = os.path.dirname(os.path.abspath(__file__))
BEATS = json.load(open(os.path.join(ROOT, "beats.json"), encoding="utf-8"))["beatTimes"]

CAST = [  # orden del pase de lista: protagonistas primero, cierre con energía
    ("seba", "Seba"), ("andrea", "Andrea"), ("juan", "Juan"), ("millaray", "Millaray"),
    ("nico", "Nico"), ("conny", "Conny"), ("mario", "Mario"), ("tori", "Tori"),
    ("rafa", "Rafa"), ("dafne", "Dafne"), ("camilo", "Camilo"), ("dana", "Dana"),
    ("carlos", "Carlos"), ("erin", "Erin"), ("zack", "Zack"), ("amaro", "Amaro"),
    ("benja_bacaba", "Benja Bacaba"), ("alex", "Alex"), ("bastian", "Bastián"),
    ("belial", "Belial"), ("andres_arica", "Andrés Arica"), ("diego_serena", "Diego Serena"),
    ("diego_vallenar", "Diego Vallenar"), ("duvan", "Duván"), ("jorge", "Jorge"),
    ("maty_hermano", "Maty Hermano"), ("mauricio", "Mauricio"), ("sebas", "Sebas"),
]
PALETTE = ["#1f5c5a", "#b8432f", "#d08a1e", "#6b3a6b", "#3f7a3a"]
ACCENT = "#f2b33d"
DARK = "#3b2418"
CREAM = "#fff4dc"

FIRST_BEAT = 8          # el pase de lista parte en el golpe 8 (~4.0 s)
BEATS_PER_CARD = 3      # 1.5 s por personaje
ROLL_START = BEATS[FIRST_BEAT]
ROLL_END = BEATS[FIRST_BEAT + BEATS_PER_CARD * len(CAST)]
LINEUP_END = BEATS[104]
TOTAL = 60.0
WAVE = [1, 2, 3, 4, 5, 4, 3, 2]

FONT = "@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}"
BASE_CSS = FONT + """
#root{position:absolute;inset:0;overflow:hidden;font-family:'Fredoka',sans-serif;font-weight:700}
.abs{position:absolute}
.pix{image-rendering:pixelated}
.stroke{color:%s;-webkit-text-stroke:16px %s;paint-order:stroke fill;text-shadow:0 10px 0 #24140b;line-height:1}
""" % (CREAM, DARK)


def r(x):
    return round(x, 3)


def hook():
    d = r(ROLL_START)
    b = BEATS
    return f"""<template>
  <style>{BASE_CSS}
#root{{background:radial-gradient(circle at 50% 45%,#5a3420,#140c08 70%)}}
.word{{position:absolute;left:0;width:1920px;text-align:center}}
</style>
  <div id="root" data-composition-id="hook" data-width="1920" data-height="1080" data-duration="{d}" data-layout-allow-overflow data-layout-allow-overlap>
    <div id="hk-rays" class="clip abs" data-start="0" data-duration="{d}" data-track-index="0" style="left:-540px;top:-960px;width:3000px;height:3000px;z-index:0;opacity:.18;background:repeating-conic-gradient({ACCENT} 0deg 8deg,transparent 8deg 22.5deg)"></div>
    <img id="hk-logo" class="clip abs" src="assets/art/logo.png" data-start="0" data-duration="{r(b[4])}" data-track-index="1" style="left:660px;top:140px;width:600px;height:600px;border-radius:50%;z-index:2">
    <div id="hk-w1" class="clip word stroke" data-start="{r(b[4])}" data-duration="{r(b[6]-b[4])}" data-track-index="1" style="top:380px;font-size:150px;z-index:3">EL ELENCO</div>
    <div id="hk-w2" class="clip word stroke" data-start="{r(b[6])}" data-duration="{r(d-b[6])}" data-track-index="1" style="top:300px;font-size:230px;z-index:3;color:{ACCENT}">¡A COCINAR!</div>
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    tl.to("#hk-rays", {{ rotation: 40, duration: {d}, ease: "none" }}, 0);
    tl.from("#hk-logo", {{ scale: 0.2, rotation: -25, duration: 0.45, ease: "back.out(2.2)" }}, 0.03);
    tl.to("#hk-logo", {{ scale: 1.06, duration: 0.12, yoyo: true, repeat: 3, ease: "power1.inOut" }}, {r(b[1])});
    tl.from("#hk-w1", {{ y: 160, scale: 0.6, duration: 0.3, ease: "back.out(2)" }}, {r(b[4])});
    tl.from("#hk-w2", {{ scale: 2.4, duration: 0.25, ease: "power3.out" }}, {r(b[6])});
    tl.to("#hk-w2", {{ rotation: -3, duration: 0.2, yoyo: true, repeat: 1, ease: "sine.inOut" }}, {r(b[6]+0.25)});
    window.__timelines["hook"] = tl;
  </script>
</template>
"""


def roll():
    dur = r(ROLL_END - ROLL_START)
    cards, tweens = [], []
    n = len(CAST)
    for k, (cid, name) in enumerate(CAST):
        s0 = BEATS[FIRST_BEAT + k * BEATS_PER_CARD] - ROLL_START
        s1 = BEATS[FIRST_BEAT + (k + 1) * BEATS_PER_CARD] - ROLL_START
        s0, cd = r(s0), r(s1 - s0)
        col = PALETTE[k % len(PALETTE)]
        side_left = k % 2 == 0  # alterna personaje a la izquierda / derecha
        char_left = 230 if side_left else 1180
        plate_css = "left:0;border-radius:0 40px 40px 0;border-left:none;padding:0 70px 0 90px" if not side_left else \
                    "right:0;border-radius:40px 0 0 40px;border-right:none;padding:0 90px 0 70px"
        frames = "".join(
            f'<img id="c{k}f{i}" class="abs pix" src="assets/cast/{cid}/s{i}.png" style="height:900px;left:{char_left}px;bottom:-20px;opacity:{1 if i == 1 else 0}">'
            for i in range(1, 6))
        cards.append(f"""
    <div id="c{k}" class="clip abs" data-start="{s0}" data-duration="{cd}" data-track-index="0" style="inset:0;background:{col}">
      <div id="c{k}st" class="abs" style="left:-400px;top:0;width:2720px;height:1080px;opacity:.16;background:repeating-linear-gradient(115deg,#fff 0 40px,transparent 40px 120px)"></div>
      <div id="c{k}bg" class="abs" data-layout-allow-occlusion style="left:0;top:{'120' if side_left else '640'}px;width:1920px;text-align:center;font-size:330px;color:rgba(255,244,220,.10);white-space:nowrap;line-height:1">{name.upper()}</div>
      <div id="c{k}ch" class="abs" style="inset:0">{frames}</div>
      <div id="c{k}pl" class="abs" style="{plate_css};top:{'300' if side_left else '300'}px;height:170px;display:flex;align-items:center;background:{DARK};border:6px solid {ACCENT};color:{CREAM};font-size:110px;white-space:nowrap;box-shadow:0 10px 0 rgba(0,0,0,.35)">{name}</div>
      <div id="c{k}no" class="abs" style="{'right:90px' if side_left else 'left:90px'};top:500px;font-size:54px;color:{ACCENT};-webkit-text-stroke:8px {DARK};paint-order:stroke fill">{k + 1:02d} / {n}</div>
      <div id="c{k}fl" class="abs" style="inset:0;background:#fff;opacity:0"></div>
    </div>""")
        dx = -700 if side_left else 700
        px = 900 if side_left else -900
        tweens.append(f'tl.fromTo("#c{k}fl",{{opacity:.85}},{{opacity:0,duration:0.12,ease:"none"}},{s0});')
        tweens.append(f'tl.from("#c{k}ch",{{x:{dx},duration:0.28,ease:"back.out(1.6)"}},{s0});')
        tweens.append(f'tl.from("#c{k}pl",{{x:{px},duration:0.26,ease:"power3.out"}},{r(s0 + 0.08)});')
        tweens.append(f'tl.from("#c{k}no",{{scale:0,duration:0.2,ease:"back.out(3)"}},{r(s0 + 0.2)});')
        tweens.append(f'tl.fromTo("#c{k}st",{{x:0}},{{x:{-200 if side_left else 200},duration:{cd},ease:"none"}},{s0});')
        tweens.append(f'tl.fromTo("#c{k}bg",{{x:{120 if side_left else -120}}},{{x:{-120 if side_left else 120},duration:{cd},ease:"none"}},{s0});')
        # saludo: recorre los 5 cuadros como un vaivén de mano
        step = cd / len(WAVE)
        prev = 1
        for j, f in enumerate(WAVE[1:], start=1):
            t = r(s0 + j * step)
            tweens.append(f'tl.set("#c{k}f{prev}",{{opacity:0}},{t});tl.set("#c{k}f{f}",{{opacity:1}},{t});')
            prev = f
        # pequeño rebote en el golpe del medio
        tweens.append(f'tl.to("#c{k}ch",{{y:-26,duration:0.12,yoyo:true,repeat:1,ease:"power2.out"}},{r(s0 + cd / 3)});')
    return f"""<template>
  <style>{BASE_CSS}
#root{{background:#140c08}}
</style>
  <div id="root" data-composition-id="roll" data-width="1920" data-height="1080" data-duration="{dur}" data-layout-allow-overflow data-layout-allow-overlap>{''.join(cards)}
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    {chr(10).join('    ' + t for t in tweens)}
    window.__timelines["roll"] = tl;
  </script>
</template>
"""


def lineup():
    dur = r(LINEUP_END - ROLL_END)
    rows = [CAST[0:10], CAST[10:19], CAST[19:28]]
    imgs, tweens = [], []
    size = 230
    idx = 0
    for ri, row in enumerate(rows):
        y = 250 + ri * 230
        total_w = len(row) * 172
        x0 = (1920 - total_w) // 2 - 29
        for j, (cid, _) in enumerate(row):
            x = x0 + j * 172
            imgs.append(f'<img id="lu{idx}" class="abs pix" src="assets/chibi/{cid}_cheer.png" style="left:{x}px;top:{y}px;width:{size}px;height:{size}px;z-index:{3 - ri}">')
            tweens.append(f'tl.from("#lu{idx}",{{y:420,scale:0.3,duration:0.3,ease:"back.out(2)"}},{r(0.12 + idx * 0.08)});')
            tweens.append(f'tl.to("#lu{idx}",{{y:-18,duration:0.25,yoyo:true,repeat:{int((dur - 2.6) / 0.5)},ease:"sine.inOut"}},{r(2.6 + (idx % 2) * 0.25)});')
            idx += 1
    return f"""<template>
  <style>{BASE_CSS}
#root{{background:linear-gradient(#6fb7c9,#cfe8d6 70%,#8fb56a 70%,#6f9a4c)}}
</style>
  <div id="root" data-composition-id="lineup" data-width="1920" data-height="1080" data-duration="{dur}" data-layout-allow-overflow data-layout-allow-overlap>
    <div id="lu-group" class="clip abs" data-start="0" data-duration="{dur}" data-track-index="0" style="inset:0">{''.join(imgs)}</div>
    <div id="lu-t" class="clip abs stroke" data-start="0.4" data-duration="{r(dur - 0.4)}" data-track-index="1" style="left:0;top:60px;width:1920px;text-align:center;font-size:140px;z-index:6">¡TODOS A LA COCINA!</div>
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    {chr(10).join('    ' + t for t in tweens)}
    tl.from("#lu-t", {{ y: -200, duration: 0.35, ease: "back.out(2)" }}, 0.4);
    window.__timelines["lineup"] = tl;
  </script>
</template>
"""


def final():
    dur = r(TOTAL - LINEUP_END)
    return f"""<template>
  <style>{BASE_CSS}
#root{{background:radial-gradient(circle at 50% 42%,#5a3420,#140c08 72%)}}
</style>
  <div id="root" data-composition-id="final" data-width="1920" data-height="1080" data-duration="{dur}" data-layout-allow-overflow data-layout-allow-overlap>
    <div id="fn-rays" class="clip abs" data-start="0" data-duration="{dur}" data-track-index="0" style="left:-540px;top:-1000px;width:3000px;height:3000px;opacity:.16;background:repeating-conic-gradient({ACCENT} 0deg 8deg,transparent 8deg 22.5deg)"></div>
    <img id="fn-logo" class="clip abs" src="assets/art/logo.png" data-start="0" data-duration="{dur}" data-track-index="1" style="left:690px;top:70px;width:540px;height:540px;border-radius:50%;z-index:2">
    <div id="fn-t" class="clip abs stroke" data-start="1.0" data-duration="{r(dur - 1.0)}" data-track-index="2" style="left:0;top:660px;width:1920px;text-align:center;font-size:150px;z-index:3">PRÓXIMAMENTE</div>
    <div id="fn-s" class="clip abs" data-start="1.5" data-duration="{r(dur - 1.5)}" data-track-index="3" style="left:0;top:850px;width:1920px;text-align:center;font-size:64px;color:{ACCENT};z-index:3">Android · PC</div>
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    tl.to("#fn-rays", {{ rotation: -35, duration: {dur}, ease: "none" }}, 0);
    tl.from("#fn-logo", {{ scale: 0.1, rotation: 30, duration: 0.5, ease: "back.out(2)" }}, 0);
    tl.from("#fn-t", {{ y: 120, opacity: 0, duration: 0.35, ease: "power3.out" }}, 1.0);
    tl.from("#fn-s", {{ opacity: 0, duration: 0.4, ease: "none" }}, 1.5);
    tl.to("#fn-logo", {{ scale: 1.04, duration: 0.25, yoyo: true, repeat: {int((dur - 2) / 0.5)}, ease: "sine.inOut" }}, 2.0);
    window.__timelines["final"] = tl;
  </script>
</template>
"""


def index():
    scenes = [("hook", 0, ROLL_START), ("roll", ROLL_START, ROLL_END),
              ("lineup", ROLL_END, LINEUP_END), ("final", LINEUP_END, TOTAL)]
    hosts = "\n".join(
        f'      <div id="{n}" data-composition-id="{n}" data-composition-src="compositions/{n}.html" data-start="{r(a)}" data-duration="{r(b - a)}" data-track-index="0" data-track-kind="graphics" data-width="1920" data-height="1080"></div>'
        for n, a, b in scenes)
    sfx = []
    for k in range(len(CAST)):
        t = BEATS[FIRST_BEAT + k * BEATS_PER_CARD]
        src = "whoosh_a.wav" if k % 2 == 0 else "whoosh_b.wav"
        sfx.append(f'      <audio id="sw{k}" class="clip" src="assets/audio/{src}" data-start="{r(max(0, t - 0.05))}" data-duration="0.35" data-volume="0.28" data-track-index="{3 + k % 2}"></audio>')
    sfx.append(f'      <audio id="s-imp1" class="clip" src="assets/audio/impact.wav" data-start="0.03" data-duration="1.0" data-volume="0.5" data-track-index="5"></audio>')
    sfx.append(f'      <audio id="s-imp2" class="clip" src="assets/audio/impact.wav" data-start="{r(LINEUP_END)}" data-duration="1.0" data-volume="0.5" data-track-index="5"></audio>')
    sfx.append(f'      <audio id="s-lvl" class="clip" src="assets/audio/level_up.wav" data-start="{r(ROLL_END + 0.4)}" data-duration="1.5" data-volume="0.4" data-track-index="6"></audio>')
    return f"""<!doctype html>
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
{hosts}
      <audio id="musica" class="clip" src="assets/audio/catchyswing_cc0.mp3" data-start="0" data-duration="{TOTAL}" data-volume="0.85" data-fade-out="1.2" data-track-index="2"></audio>
{chr(10).join(sfx)}
    </div>
    <script>
      window.__timelines = window.__timelines || {{}};
      window.__timelines["main"] = gsap.timeline({{ paused: true }});
    </script>
  </body>
</html>
"""


def main():
    comp = os.path.join(ROOT, "compositions")
    os.makedirs(comp, exist_ok=True)
    for name, fn in (("hook", hook), ("roll", roll), ("lineup", lineup), ("final", final)):
        open(os.path.join(comp, name + ".html"), "w", encoding="utf-8").write(fn())
    open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8").write(index())
    print(f"ok: {len(CAST)} personajes, pase {ROLL_START:.2f}-{ROLL_END:.2f}s, elenco hasta {LINEUP_END:.2f}s")


if __name__ == "__main__":
    main()
