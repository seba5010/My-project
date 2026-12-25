# Arma el video navideño de Villa del Chef (HyperFrames). Uso: python construir.py [año]
# Sin voz: Seba habla con globo de diálogo y un balbuceo de videojuego. Música a 180 pulsos: un compás = 1 s.
import json, math, os, random, sys

from crear_gente import MARGEN_C, MARGEN_H

ROOT = os.path.dirname(os.path.abspath(__file__))
ANIO = sys.argv[1] if len(sys.argv) > 1 and __name__ == "__main__" else "2026"
TOTAL = 31.0
T_SALUDO, T_TODOS = 7.0, 19.0
CREMA, OSCURO, ORO, ROJO = "#fff4dc", "#3b2418", "#ffc94a", "#c8283c"
LUCES = ["#ff564a", "#ffc947", "#5cd678", "#5cb2ff", "#f078e6"]

# momentos (segundos dentro de cada globo) y altura de cada sílaba
SILABAS_1 = [(.00, 0), (.13, 3), (.32, 5), (.45, 3), (.58, 7), (.80, 5), (.93, 8), (1.08, 4)]
SILABAS_2 = [(.00, 2), (.14, 0), (.27, 4), (.40, 2), (.58, 5), (.72, 7), (.86, 4), (1.06, 2), (1.22, 5), (1.36, 7), (1.50, 5), (1.64, 7), (1.80, 10)]

# forma de la boca por sílaba: 1 i, 2 a, 3 o, 4 e (0 cerrada, 5 sonrisa)
BOCA_1 = [4, 1, 2, 1, 2, 2, 3, 3]                        # Fe-liz Na-vi-dad a to-dos
BOCA_2 = [4, 4, 4, 3, 3, 4, 3, 4, 3, 1, 4, 1, 4]         # Les de-se-o lo me-jor en dos mil vein-ti-séis

ATRAS = ["maty_hermano", "alex", "sebas", "tori", "carlos", "zack", "belial", "mauricio", "duvan", "diego_vallenar"]
MEDIO = ["camilo", "dana", "amaro", "erin", "benja_bacaba", "bastian", "jorge", "andres_arica"]
FRENTE = ["juan", "andrea", "nico", "conny", "millaray", "mario", "dafne", "rafa", "diego_serena"]
EXTRA = ["gabriel", "jerry", "luis_oscar", "reinaldo", "luis", "nikol", "marina", "elena", "bruno", "sofia", "lucas", "amelia", "tomas"]
MEDIDAS = json.load(open(os.path.join(ROOT, "medidas.json")))
AC = 256 + MARGEN_C                                 # alto de cada cuadro chibi con el aire del gorro

CSS = """@font-face{font-family:'Fredoka';src:url('assets/fonts/Fredoka-Bold.ttf');font-weight:700}
#root{position:absolute;inset:0;overflow:hidden;font-family:'Fredoka',sans-serif;font-weight:700;background:#0c1030}
.abs{position:absolute}
.pix{image-rendering:pixelated}
.nv{position:absolute;left:0;width:1920px;background-repeat:repeat;background-size:1920px 1080px;image-rendering:pixelated}
"""
ATTR = 'data-width="1920" data-height="1080" data-layout-allow-overflow data-layout-allow-overlap data-layout-allow-occlusion'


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
    """Tira de `n` cuadros dentro de una ventana; se cambia de cuadro con xPercent."""
    return f'<div class="abs" style="inset:0;overflow:hidden"><img id="{eid}" class="abs {clase}" src="assets/{src}" style="left:0;top:0;width:{n * 100}%;height:100%;max-width:none"></div>'


def pose(eid, k, n, t):
    return f'tl.set("#{eid}",{{xPercent:{r(-100 * k / n)}}},{r(t)});'


def mano(eid, t0, ciclos):
    """Vaivén de la mano: recorre los 5 cuadros de ida y vuelta, un ciclo por segundo."""
    xs = ",".join(str(-20 * k) for k in (0, 1, 2, 3, 4, 3, 2, 1, 0))
    return f'tl.to("#{eid}",{{keyframes:{{xPercent:[{xs}],easeEach:"steps(1)"}},duration:1,repeat:{ciclos - 1},ease:"none"}},{r(t0)});'


def habla(eid, t0, silabas, formas):
    """Mueve los labios: abre en cada sílaba, cierra entre una y otra, y termina sonriendo."""
    js = []
    for i, ((t, _), f) in enumerate(zip(silabas, formas)):
        sig = silabas[i + 1][0] if i + 1 < len(silabas) else t + .34
        js.append(pose(eid, f, 6, t0 + t))
        js.append(pose(eid, 0 if i + 1 < len(silabas) else 5, 6, t0 + t + (sig - t) * .68))
    return js


def nieve(pid, img, dur, vel, deriva, z, op=1.0):
    """Capa de nieve que cae a velocidad constante, con vaivén lateral."""
    viaje = int(vel * dur) + 4
    html = f'    <div id="{pid}x" class="abs" style="inset:0;z-index:{z};opacity:{op}"><div id="{pid}" class="nv" style="left:-120px;width:2160px;top:{-viaje}px;height:{viaje + 1080}px;background-image:url(assets/art/{img})"></div></div>'
    js = [f'tl.fromTo("#{pid}",{{y:0}},{{y:{viaje},duration:{r(dur)},ease:"none"}},0);']
    n = max(1, round(dur / 3))
    js.append(f'tl.fromTo("#{pid}x",{{x:{-deriva}}},{{x:{deriva},duration:{r(dur / n)},yoyo:true,repeat:{n - 1},ease:"sine.inOut"}},0);')
    return html, js


def luces(pre, desde, dur, z):
    """Tres grupos de luces que se turnan a cada pulso y medio."""
    html, js = [], []
    for k in range(3):
        html.append(f'      <img id="{pre}{k}" class="abs pix" src="assets/art/luces_{k}.png" style="inset:0;width:1920px;height:1080px;z-index:{z};opacity:{0 if desde > 0 else .55}">')
        js.append(f'tl.to("#{pre}{k}",{{opacity:1,duration:0.08,ease:"none"}},{r(desde + k * .07)});')
        t, i = desde + .5, 0
        while t < dur - .2:
            js.append(f'tl.to("#{pre}{k}",{{opacity:{1 if (i + k) % 3 else .38},duration:0.16,ease:"none"}},{r(t)});')
            t += .5; i += 1
    return "\n".join(html), js


def arbol():
    """Escena 1: Seba llega caminando con la estrella y enciende el árbol de la plaza."""
    d = T_SALUDO
    rnd = random.Random(8)
    js = []
    n1, j1 = nieve("af", "nieve_fina.png", d, 60, 14, 2, .9)
    n2, j2 = nieve("am", "nieve_media.png", d, 120, 26, 4, .95)
    lu, jl = luces("al", 3.0, d, 1)
    cel = 384                                     # celda de 128 px ampliada x3
    alto = int(AC * 1.5)
    x_fin, pie = 850, 1010
    ex, ey = 1551, 178                            # punta del árbol
    # amigos que llegan saltando cuando se prende
    amigos = [("millaray", 60), ("nico", 235), ("andrea", 410), ("juan", 585), ("conny", 1235), ("rafa", 1415), ("gabriel", 1590), ("mario", 1745)]
    gente = []
    for i, (c, x) in enumerate(amigos):
        w = 270
        y = 1040 - int(w * AC / 256) + (i % 2) * 22
        gente.append(f'      <div id="ag{i}" class="abs" style="left:{x - w // 2 + 40}px;top:{y}px;width:{w}px;height:{int(w * AC / 256)}px;z-index:{5 + i % 2}"><div id="agi{i}" class="abs" style="inset:0">{tira(f"agp{i}", f"chibi/{c}.png", 2)}</div></div>')
        t0 = 3.45 + i * .16
        lado = -1 if x < 960 else 1
        js.append(f'tl.from("#ag{i}",{{x:{lado * (x + 300 if lado < 0 else 2200 - x)},duration:0.75,ease:"power2.out"}},{r(t0)});')
        js.append(f'tl.to("#agi{i}",{{y:-46,duration:0.125,yoyo:true,repeat:5,ease:"power1.out"}},{r(t0)});')
        js += brincos(f"agi{i}", f"agp{i}", 5.0 + (i % 2) * .333, d, 1.0, 34)
    chispas = []
    for i in range(26):
        a = i / 26 * 2 * math.pi + rnd.uniform(-.1, .1); L = rnd.uniform(130, 420); s = rnd.choice([12, 15, 18, 24])
        chispas.append(f'<div id="ac{i}" class="abs" style="left:{ex - s // 2}px;top:{ey - s // 2}px;width:{s}px;height:{s}px;background:{rnd.choice(["#fff6cf", ORO, "#ffffff", LUCES[i % 5]])};opacity:0;z-index:7"></div>')
        js.append(f'tl.set("#ac{i}",{{opacity:1}},2.98);tl.to("#ac{i}",{{x:{int(math.cos(a) * L)},y:{int(math.sin(a) * L * .8 + 60)},rotation:{rnd.randint(-180, 180)},duration:{r(rnd.uniform(.7, 1.2))},ease:"power3.out"}},2.98);tl.to("#ac{i}",{{opacity:0,duration:0.4,ease:"none"}},{r(3.55 + rnd.random() * .3)});')
    html = f"""    <div id="a-cam" class="abs" style="inset:0;transform-origin:44% 88%">
      <img id="a-bg" class="abs pix" src="assets/art/fondo_noche.png" style="inset:0;width:1920px;height:1080px;z-index:0">
{lu}
      <img id="a-aura" class="abs pix" src="assets/art/aura_estrella.png" style="inset:0;width:1920px;height:1080px;z-index:1;opacity:0">
      <div id="a-noche" class="abs" style="inset:0;z-index:1;background:#070a26;opacity:.42"></div>
{n1}
{chr(10).join(gente)}
      <div id="a-seba" class="abs" style="left:{x_fin - cel // 2}px;top:{pie - alto}px;width:{cel}px;height:{alto}px;z-index:8">
        <div id="a-sombra" class="abs" style="left:92px;top:{alto - 46}px;width:200px;height:34px;border-radius:50%;background:rgba(40,48,110,.38)"></div>
        <div id="a-salto" class="abs" style="inset:0">
          <div id="a-lado" class="abs" style="inset:0">{tira("a-cam1", "chibi/seba_camina.png", 8, "pix")}</div>
          <div id="a-fre" class="abs" style="inset:0;opacity:0">{tira("a-fr", "chibi/seba.png", 2, "pix")}</div>
        </div>
      </div>
      <img id="a-est" class="abs pix" src="assets/art/estrella.png" style="left:{ex - 69}px;top:{ey - 73}px;width:138px;height:138px;z-index:9">
      {''.join(chispas)}
{n2}
    </div>
    <div id="a-flash" class="abs" style="inset:0;z-index:20;background:radial-gradient(circle at {ex}px {ey}px,rgba(255,246,208,.98) 0,rgba(255,220,130,.75) 16%,rgba(255,196,90,.28) 42%,rgba(255,196,90,0) 72%);opacity:0"></div>
    <div id="a-ini" class="abs" style="inset:0;z-index:21;background:#070a26"></div>"""
    js += j1 + j2 + jl
    js.append('tl.to("#a-ini",{opacity:0,duration:0.5,ease:"none"},0);')
    js.append('tl.fromTo("#a-cam",{scale:1.42},{scale:1.0,duration:1.5,ease:"power2.inOut"},1.35);')
    js.append(f'tl.to("#a-cam",{{scale:1.05,duration:{r(d - 3.4)},ease:"sine.inOut"}},3.4);')
    # caminata: 4 cuadros a 9 por segundo
    t, k = 0.0, 0
    while t < 2.0:
        js.append(pose("a-cam1", k % 4, 8, t))
        t += .115; k += 1
    js.append(f'tl.fromTo("#a-seba",{{x:-1000}},{{x:0,duration:2.0,ease:"none"}},0);')
    for a, b in ((2.0, 4), (2.28, 5), (2.42, 6), (2.78, 7)):
        js.append(pose("a-cam1", b, 8, a))
    js.append('tl.to("#a-salto",{y:-120,duration:0.25,ease:"power2.out"},2.28);tl.to("#a-salto",{y:0,duration:0.25,ease:"power2.in"},2.53);')
    js.append('tl.to("#a-sombra",{scale:0.6,duration:0.25},2.28);tl.to("#a-sombra",{scale:1,duration:0.25},2.53);')
    js.append('tl.set("#a-lado",{opacity:0},3.0);tl.set("#a-fre",{opacity:1},3.0);')
    js += brincos("a-salto", "a-fr", 3.0, d, 1.0, 50)
    # la estrella va en alto junto a Seba y vuela a la punta
    hx, hy = x_fin - ex + 10, pie - alto + 50 - ey
    js.append(f'tl.set("#a-est",{{scale:0.72}},0);tl.fromTo("#a-est",{{x:{hx - 1000}}},{{x:{hx},duration:2.0,ease:"none"}},0);')
    js.append(f'tl.fromTo("#a-est",{{y:{hy}}},{{y:{hy - 12},duration:0.25,yoyo:true,repeat:7,ease:"sine.inOut"}},0);')
    js.append(f'tl.to("#a-est",{{x:0,duration:0.62,ease:"sine.inOut"}},2.36);tl.to("#a-est",{{y:-130,duration:0.40,ease:"power2.out"}},2.36);tl.to("#a-est",{{y:0,duration:0.22,ease:"power2.in"}},2.76);')
    js.append('tl.to("#a-est",{rotation:360,scale:1.25,duration:0.62,ease:"sine.inOut"},2.36);tl.to("#a-est",{scale:1,duration:0.4,ease:"elastic.out(1,0.4)"},2.99);')
    js.append(f'tl.to("#a-est",{{scale:1.1,duration:0.5,yoyo:true,repeat:{int((d - 4) / .5) - 1},ease:"sine.inOut"}},4.0);')
    js.append('tl.to("#a-noche",{opacity:0,duration:0.5,ease:"power1.out"},2.98);tl.to("#a-aura",{opacity:1,duration:0.4},2.98);')
    js.append('tl.fromTo("#a-flash",{opacity:1},{opacity:0,duration:0.7,ease:"power2.out",immediateRender:false},2.98);')
    return escena("arbol", d, "", html, js)


def brincos(eid, pid, t0, fin, cada, alto):
    """Salto en el primer pulso de cada compás, con los brazos arriba mientras salta."""
    js, t = [], t0
    while t < fin - .35:
        js.append(f'tl.to("#{eid}",{{y:{-alto},duration:0.16,yoyo:true,repeat:1,ease:"power2.out"}},{r(t)});')
        js.append(pose(pid, 1, 2, t) + pose(pid, 0, 2, t + .6 * cada))
        t += cada
    return js


def letras(pid, texto, t0, dur, clase=""):
    """Texto escrito letra a letra dentro del globo."""
    out, js, n = [], [], len(texto.replace(" ", ""))
    i = 0
    for pal in texto.split(" "):
        sp = []
        for c in pal:
            sp.append(f'<span id="{pid}{i}" style="opacity:0">{c}</span>')
            js.append(f'tl.set("#{pid}{i}",{{opacity:1}},{r(t0 + dur * i / n)});')
            i += 1
        out.append(f'<span class="{clase}" style="white-space:nowrap">{"".join(sp)}</span>')
    return " ".join(out), js


def saludo():
    """Escena 2: Seba saluda al frente y el elenco completo se asoma por detrás."""
    d = T_TODOS - T_SALUDO
    js, gente = [], []
    n1, j1 = nieve("sf", "nieve_fina.png", d, 70, 16, 1, .9)
    js += j1
    orden = 0
    # filas intercaladas para que se vea la cara de todos; al centro queda Seba
    # (personajes con su x, escala, altura de la cabeza, capa)
    FILAS = (([("zack", 1310), ("carlos", 1450), ("mauricio", 1590), ("andres_arica", 1730), ("diego_vallenar", 1856)], .64, 236, 1),
             ([("maty_hermano", 78), ("alex", 208), ("sebas", 338), ("tori", 466), ("luis", 588),
               ("rafa", 1232), ("belial", 1392), ("jorge", 1552), ("duvan", 1702), ("diego_serena", 1846)], .70, 378, 2),
             ([("camilo", 118), ("dana", 258), ("amaro", 396), ("nikol", 540),
               ("gabriel", 1330), ("erin", 1480), ("benja_bacaba", 1640), ("bastian", 1796)], .76, 528, 3),
             ([("juan", 62), ("andrea", 208), ("nico", 344), ("conny", 488), ("jerry", 630),
               ("luis_oscar", 1250), ("millaray", 1400), ("reinaldo", 1545), ("dafne", 1704), ("mario", 1848)], .84, 688, 4))
    for fila, (gente_fila, esc, tope, z) in enumerate(FILAS):
        xs = [x for _, x in gente_fila]
        for i, (c, _) in enumerate(gente_fila):
            w, h, cx = MEDIDAS[c]
            esc_ = esc * .62 / .50 if c != 'seba' else esc      # medidas.json guarda la tira ya reducida
            W, H = w * esc_, h * esc_
            e = f"s{fila}{i}"
            sube = MARGEN_H * .62 * esc
            gente.append(f'    <div id="{e}" class="abs" style="left:{r(xs[i] - cx * esc_)}px;top:{r(tope - sube + (i % 2) * 8)}px;width:{r(W)}px;height:{r(H)}px;z-index:{z}"><div id="{e}b" class="abs" style="inset:0">{tira(e + "i", f"gente/{c}.png", 5)}</div></div>')
            t0 = 1.5 + (abs(xs[i] - 960) / 960) * .5 + (3 - fila) * .5   # primero la fila de adelante
            js.append(f'tl.from("#{e}",{{y:{r(1250 - tope)},duration:0.45,ease:"back.out(1.5)"}},{r(t0)});')
            # saludo con la mano: 8 cuadros por ciclo
            js.append(mano(e + "i", t0 + .15 + (orden % 4) * .11, math.ceil(d - t0 - .15 - (orden % 4) * .11)))
            # vaivén con la música
            js.append(f'tl.to("#{e}b",{{y:{-10 - 3 * fila},duration:0.25,yoyo:true,repeat:{int((d - 3.6) / .25)},ease:"sine.inOut"}},{r(3.5 + (orden % 2) * .25)});')
            orden += 1
    w, h, cx = MEDIDAS["seba"]
    esc = 1.2
    seba = f"""    <div id="s-seba" class="abs" style="left:{r(960 - cx * esc)}px;top:-100px;width:{r(w * esc)}px;height:{r(h * esc)}px;z-index:6;filter:drop-shadow(0 0 18px rgba(12,14,50,.55))"><div id="s-sebab" class="abs" style="inset:0">{tira("s-sebai", "gente/seba.png", 5, "pix")}<div class="abs" style="left:{r(287 * esc)}px;top:{r((263 + MARGEN_H) * esc)}px;width:{r(60 * esc)}px;height:{r(40 * esc)}px">{tira("s-boca", "gente/boca.png", 6, "pix")}</div></div></div>"""
    js.append(pose("s-boca", 5, 6, 0))
    js += habla("s-boca", 1.30, SILABAS_1, BOCA_1) + habla("s-boca", 6.15, SILABAS_2, BOCA_2)
    js.append('tl.from("#s-seba",{y:1150,duration:0.55,ease:"back.out(1.25)"},0.32);')
    js.append(mano("s-sebai", .75, math.ceil(d - .75)))
    js.append(f'tl.to("#s-sebab",{{y:-14,duration:0.5,yoyo:true,repeat:{int((d - 1) / .5) - 1},ease:"sine.inOut"}},1.0);')

    t1, t2 = 1.15, 6.0
    a1, j_1 = letras("p", "¡Feliz Navidad", t1 + .15, .62)
    a2, j_2 = letras("q", "a todos!", t1 + .95, .32)
    b1, j_3 = letras("u", "Les deseo lo mejor", t2 + .15, .95)
    b2, j_4 = letras("v", "en", t2 + 1.2, .08)
    b3, j_5 = letras("w", ANIO, t2 + 1.36, .6, "anio")
    js += j_1 + j_2 + j_3 + j_4 + j_5
    globo = lambda gid, l1, l2, tam: f"""    <div id="{gid}" class="abs globo" style="opacity:0"><div class="nombre">Seba</div><div class="cola"></div><div class="cola2"></div>
      <div id="{gid}t" class="abs" style="inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;font-size:{tam}px;line-height:1.12;padding-top:10px"><div>{l1}</div><div>{l2}</div></div></div>"""
    html = f"""    <img id="s-bg" class="abs" src="assets/art/fondo_saludo.jpg" style="inset:0;width:1920px;height:1080px;z-index:0">
{n1}
{chr(10).join(gente)}
{seba}
{globo("g1", a1, a2, 88)}
{globo("g2", b1, b2 + " " + b3, 74)}"""
    css = f"""
.globo{{left:52px;top:42px;width:704px;height:262px;z-index:9;background:{CREMA};border:9px solid {OSCURO};border-radius:44px;color:{OSCURO};box-shadow:0 12px 0 rgba(10,12,40,.45);transform-origin:96% 90%}}
.nombre{{position:absolute;left:38px;top:-32px;height:62px;padding:0 30px;display:flex;align-items:center;background:{ROJO};color:#fff;font-size:38px;border:7px solid {OSCURO};border-radius:22px;z-index:2}}
.cola,.cola2{{position:absolute;width:0;height:0;border-style:solid}}
.cola{{right:-74px;bottom:44px;border-width:26px 0 34px 78px;border-color:transparent transparent transparent {OSCURO}}}
.cola2{{right:-50px;bottom:56px;border-width:16px 0 21px 56px;border-color:transparent transparent transparent {CREMA}}}
.anio{{color:{ROJO};font-size:1.42em;line-height:1}}
"""
    for gid, a, b in (("g1", t1, t2 - .25), ("g2", t2, None)):
        js.append(f'tl.fromTo("#{gid}",{{opacity:0,scale:0.2}},{{opacity:1,scale:1,duration:0.3,ease:"back.out(2)",immediateRender:false}},{a});')
        if b:
            js.append(f'tl.to("#{gid}",{{opacity:0,scale:0.4,duration:0.18,ease:"power2.in"}},{r(b)});')
    js.append(f'tl.to("#g1t",{{scale:1.05,duration:0.16,yoyo:true,repeat:1}},{r(t1 + 1.4)});tl.to("#g2t",{{scale:1.05,duration:0.16,yoyo:true,repeat:1}},{r(t2 + 2.05)});')
    js.append(f'tl.fromTo("#s-bg",{{scale:1.0}},{{scale:1.07,duration:{d},ease:"none"}},0);')
    return escena("saludo", d, css, html, js)


def todos():
    """Escena 3: los 41 personajes celebran juntos frente al árbol."""
    d = TOTAL - T_TODOS
    rnd = random.Random(31)
    js, gente = [], []
    n1, j1 = nieve("tf", "nieve_fina.png", d, 60, 14, 2, .9)
    lu, jl = luces("tl", 0, d, 1)
    js += j1 + jl
    todos_ = FRENTE + MEDIO + ATRAS + EXTRA           # 40 personas además de Seba
    assert len(set(todos_)) == 40, len(set(todos_))
    f4 = FRENTE + ["jerry"]
    f3 = ["luis_oscar", "gabriel", "sofia", "tomas", "marina", "amelia"] + MEDIO[:4]
    f2 = ["reinaldo", "luis", "nikol", "elena", "bruno", "lucas"] + MEDIO[4:]
    f1 = ATRAS
    # mezcla estable para que no queden juntos los de negro
    for f in (f1, f2, f3, f4):
        rnd.shuffle(f)
    assert len(set(f1 + f2 + f3 + f4)) == 40
    k = 0
    for fila, (lista, w, pie, z) in enumerate(((f1, 194, 706, 3), (f2, 204, 818, 4), (f3, 214, 932, 5), (f4, 226, 1052, 6))):
        h = int(w * AC / 256)
        corr = 216 + (78 if fila % 2 == 0 else 0)
        xs = [960 - corr - 147 * (4 - i) for i in range(5)] + [960 + corr + 147 * i for i in range(5)]
        for i, c in enumerate(lista):
            e = f"t{fila}_{i}"
            gente.append(f'    <div id="{e}" class="abs" style="left:{r(xs[i] - w / 2)}px;top:{pie - h}px;width:{w}px;height:{h}px;z-index:{z}"><div class="abs" style="left:26%;top:93.6%;width:48%;height:7.3%;border-radius:50%;background:rgba(40,48,110,.34)"></div><div id="{e}i" class="abs" style="inset:0">{tira(e + "p", f"chibi/{c}.png", 2)}</div></div>')
            t0 = .30 + fila * .28 + abs(xs[i] - 960) / 960 * .45
            js.append(f'tl.from("#{e}",{{y:{1150 - pie + h},duration:0.42,ease:"back.out(1.4)"}},{r(t0)});')
            js += brincos(e + "i", e + "p", 2.0 + ((k * 2) % 3) / 3, d - .2, 1.0, 24 + (k * 5) % 12)
            k += 1
    w, h = 512, AC * 2
    gente.append(f'    <div id="t-seba" class="abs" style="left:{960 - w // 2}px;top:{1066 - h}px;width:{w}px;height:{h}px;z-index:8"><div class="abs" style="left:27%;top:95.4%;width:46%;height:5.5%;border-radius:50%;background:rgba(40,48,110,.42)"></div><div id="t-sebai" class="abs" style="inset:0">{tira("t-sebap", "chibi/seba.png", 2, "pix")}</div></div>')
    js.append('tl.from("#t-seba",{y:760,duration:0.5,ease:"back.out(1.4)"},0.95);')
    js += brincos("t-sebai", "t-sebap", 2.0, d - .2, 1.0, 44)
    # título
    titulo, i = [], 0
    for pal in ("¡FELIZ", "NAVIDAD!"):
        sp = []
        for c in pal:
            sp.append(f'<span id="tt{i}" class="lt" style="color:{(CREMA, ORO)[i % 2]}">{c}</span>')
            js.append(f'tl.from("#tt{i}",{{y:-420,rotation:{rnd.randint(-40, 40)},duration:0.5,ease:"bounce.out"}},{r(.55 + i * .06)});')
            js.append(f'tl.to("#tt{i}",{{y:-16,duration:0.167,yoyo:true,repeat:1,ease:"sine.inOut"}},{r(4.0 + i * .06)});tl.to("#tt{i}",{{y:-16,duration:0.167,yoyo:true,repeat:1,ease:"sine.inOut"}},{r(8.0 + i * .06)});')
            i += 1
        titulo.append(f'<span style="white-space:nowrap">{"".join(sp)}</span>')
    # fuegos artificiales al compás
    fuegos = []
    for b, (t, x, y, col) in enumerate(((3.0, 300, 330, 0), (5.0, 1230, 330, 3), (6.0, 1760, 250, 2), (8.0, 160, 230, 1), (8.0, 1340, 200, 4), (9.0, 760, 420, 2), (10.0, 1790, 330, 0))):
        for i in range(22):
            a = i / 22 * 2 * math.pi; L = (150 if i % 2 else 92) * rnd.uniform(.9, 1.1)
            s = 12 if i % 2 else 9
            f = f"f{b}_{i}"
            fuegos.append(f'<div id="{f}" class="abs" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;background:{LUCES[col] if i % 3 else "#fff6cf"};opacity:0;z-index:1"></div>')
            js.append(f'tl.set("#{f}",{{opacity:1}},{t});tl.to("#{f}",{{x:{int(math.cos(a) * L)},y:{int(math.sin(a) * L)},duration:0.6,ease:"power3.out"}},{t});tl.to("#{f}",{{y:"+=46",opacity:0,duration:0.55,ease:"power1.in"}},{r(t + .6)});')
    html = f"""    <div id="t-cam" class="abs" style="inset:0;transform-origin:50% 60%">
      <img id="t-bg" class="abs pix" src="assets/art/fondo_noche.png" style="inset:0;width:1920px;height:1080px;z-index:0">
{lu}
      <img id="t-aura" class="abs pix" src="assets/art/aura_estrella.png" style="inset:0;width:1920px;height:1080px;z-index:1">
      <img id="t-est" class="abs pix" src="assets/art/estrella.png" style="left:{1551 - 69}px;top:{178 - 73}px;width:138px;height:138px;z-index:2">
      {''.join(fuegos)}
{n1}
{chr(10).join(gente)}
    </div>
    <div id="t-tit" class="abs" style="left:96px;top:52px;width:1300px;height:170px;display:flex;gap:44px;align-items:center;justify-content:center;font-size:160px;line-height:1;z-index:10">{' '.join(titulo)}</div>
    <div id="t-sub" class="abs" style="left:96px;top:232px;width:1300px;display:flex;justify-content:center;z-index:10"><div id="t-subi" class="cinta">Les deseamos lo mejor en <span style="color:{ORO}">{ANIO}</span></div></div>
    <img id="t-logo" class="abs" src="assets/art/logo.png" style="left:1652px;top:46px;width:220px;height:220px;border-radius:50%;z-index:10;box-shadow:0 8px 0 rgba(10,12,40,.45)">"""
    css = f"""
.lt{{display:inline-block;-webkit-text-stroke:22px {OSCURO};paint-order:stroke fill;text-shadow:0 12px 0 #1d1030}}
.cinta{{background:{ROJO};color:{CREMA};border:7px solid {OSCURO};border-radius:26px;padding:10px 44px 12px;font-size:60px;line-height:1.1;white-space:nowrap;box-shadow:0 10px 0 rgba(10,12,40,.45)}}
"""
    js.append('tl.from("#t-subi",{scale:0,duration:0.4,ease:"back.out(1.8)"},1.9);')
    js.append('tl.from("#t-logo",{scale:0,rotation:-40,duration:0.5,ease:"back.out(1.8)"},2.4);')
    js.append(f'tl.to("#t-est",{{scale:1.12,duration:0.5,yoyo:true,repeat:{int(d / .5) - 1},ease:"sine.inOut"}},0);')
    js.append(f'tl.fromTo("#t-cam",{{scale:1.06}},{{scale:1.0,duration:3.0,ease:"power2.out"}},0);')
    return escena("todos", d, css, html, js)


def frontal():
    """Nieve cercana sobre todas las escenas y ráfagas que tapan los cambios de plano."""
    n2, js = nieve("nc", "nieve_cerca.png", TOTAL, 235, 46, 2, .38)
    raf = ""
    for i, t in enumerate((T_SALUDO, T_TODOS)):
        raf += f'\n    <img id="rf{i}" class="abs pix" src="assets/art/rafaga.png" style="left:-4400px;top:0;width:4400px;height:1080px;z-index:5">'
        js.append(f'tl.fromTo("#rf{i}",{{x:0}},{{x:6320,duration:0.9,ease:"none",immediateRender:false}},{r(t - .45)});')
    return escena("frontal", TOTAL, "#root{background:transparent!important}", n2 + raf, js)


def index():
    esc = [("arbol", 0, T_SALUDO), ("saludo", T_SALUDO, T_TODOS), ("todos", T_TODOS, TOTAL)]
    h = "\n".join(f'      <div id="{n}" data-composition-id="{n}" data-composition-src="compositions/{n}.html" data-start="{a}" data-duration="{r(b - a)}" data-track-index="0" data-track-kind="graphics" data-width="1920" data-height="1080"></div>' for n, a, b in esc)
    h += f'\n      <div id="frontal" data-composition-id="frontal" data-composition-src="compositions/frontal.html" data-start="0" data-duration="{TOTAL}" data-track-index="1" data-track-kind="graphics" data-width="1920" data-height="1080" style="z-index:50"></div>'
    son = [("musica", "villancico.wav", 0, TOTAL, .80, 2), ("destello", "destello.wav", 2.95, 2.6, .55, 3),
           ("raf1", "rafaga.wav", T_SALUDO - .5, 1.0, .42, 4), ("raf2", "rafaga.wav", T_TODOS - .5, 1.0, .42, 4),
           ("casc1", "cascabeleo.wav", T_SALUDO + .35, .5, .5, 5), ("casc2", "cascabeleo.wav", T_TODOS + .95, .5, .5, 5),
           ("voz1", "balbuceo_1.wav", T_SALUDO + 1.30, 1.45, .50, 6), ("voz2", "balbuceo_2.wav", T_SALUDO + 6.15, 2.15, .50, 6),
           ("salto", "whoosh_a.wav", 2.3, .35, .3, 7), ("final", "destello.wav", 27.0, 2.6, .35, 7)]
    for i in range(3):
        son.append((f"pop{i}", "touch_pop.wav", r(T_SALUDO + 1.6 + i * .55), .08, .35, 7))
    a = "\n".join(f'      <audio id="{i}" class="clip" src="assets/audio/{f}" data-start="{r(s)}" data-duration="{d}" data-volume="{v}" data-track-index="{t}"></audio>' for i, f, s, d, v, t in son)
    return f"""<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1920, height=1080" />
    <title>Villa del Chef · Feliz Navidad {ANIO}</title>
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: #070a26; }}
      #root {{ width: 100%; height: 100%; position: relative; }}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="{TOTAL}" data-width="1920" data-height="1080">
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
    for n, f in (("arbol", arbol), ("saludo", saludo), ("todos", todos), ("frontal", frontal)):
        open(os.path.join(ROOT, "compositions", n + ".html"), "w", encoding="utf-8").write(f())
    open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8").write(index())
    print("listo", ANIO)


if __name__ == "__main__":
    main()
