# Versión vertical 1080x1920 del video navideño 2026: mismas escenas, tiempos y sonidos que ../navidad/construir.py.
import math, os, random, sys

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "navidad"))
import construir as C
from construir import (AC, CREMA, OSCURO, ORO, ROJO, LUCES, MEDIDAS, MARGEN_H, TOTAL, T_SALUDO, T_TODOS, ANIO,
                       FRENTE, MEDIO, ATRAS, EXTRA, SILABAS_1, SILABAS_2, BOCA_1, BOCA_2,
                       r, escena, tira, pose, mano, habla, brincos, letras)

W, H, FONDO = 1080, 1920, 2022
C.CSS = C.CSS.replace("width:1920px", "width:1080px", 1)
C.ATTR = C.ATTR.replace('data-width="1920" data-height="1080"', f'data-width="{W}" data-height="{H}"')


def nieve(pid, img, dur, vel, deriva, z, op=1.0):
    viaje = int(vel * dur) + 4
    html = f'    <div id="{pid}x" class="abs" style="inset:0;z-index:{z};opacity:{op}"><div id="{pid}" class="nv" style="left:-120px;width:1320px;top:{-viaje}px;height:{viaje + H}px;background-image:url(assets/art/{img})"></div></div>'
    n = max(1, round(dur / 3))
    return html, [f'tl.fromTo("#{pid}",{{y:0}},{{y:{viaje},duration:{r(dur)},ease:"none"}},0);',
                  f'tl.fromTo("#{pid}x",{{x:{-deriva}}},{{x:{deriva},duration:{r(dur / n)},yoyo:true,repeat:{n - 1},ease:"sine.inOut"}},0);']


def luces(pre, desde, dur, z, top):
    html, js = [], []
    for k in range(3):
        html.append(f'      <img id="{pre}{k}" class="abs pix" src="assets/art/luces_{k}.png" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:{z};opacity:{0 if desde > 0 else .55}">')
        js.append(f'tl.to("#{pre}{k}",{{opacity:1,duration:0.08,ease:"none"}},{r(desde + k * .07)});')
        t, i = desde + .5, 0
        while t < dur - .2:
            js.append(f'tl.to("#{pre}{k}",{{opacity:{1 if (i + k) % 3 else .38},duration:0.16,ease:"none"}},{r(t)});')
            t += .5; i += 1
    return "\n".join(html), js


def capa(eid, img, top, z, extra=""):
    return f'<img id="{eid}" class="abs pix" src="assets/art/{img}" style="left:0;top:{top}px;width:{W}px;height:{FONDO}px;z-index:{z};{extra}">'


def arbol():
    d, top = T_SALUDO, -102
    rnd = random.Random(8)
    js = []
    n1, j1 = nieve("af", "nieve_fina.png", d, 60, 14, 2, .9)
    n2, j2 = nieve("am", "nieve_media.png", d, 120, 26, 4, .95)
    lu, jl = luces("al", 3.0, d, 1, top)
    cel, alto = 512, AC * 2
    x_fin, pie, ex, ey = 540, 1590, 540, 732 + top
    amigos = [("millaray", 108, 1440, 5), ("nico", 292, 1470, 5), ("rafa", 790, 1470, 5), ("mario", 975, 1440, 5),
              ("andrea", 100, 1700, 9), ("juan", 300, 1735, 9), ("conny", 780, 1735, 9), ("gabriel", 980, 1700, 9)]
    gente = []
    for i, (c, x, p, z) in enumerate(amigos):
        w = 290 if z > 5 else 270
        h = int(w * AC / 256)
        gente.append(f'      <div id="ag{i}" class="abs" style="left:{x - w // 2}px;top:{p - h}px;width:{w}px;height:{h}px;z-index:{z}"><div id="agi{i}" class="abs" style="inset:0">{tira(f"agp{i}", f"chibi/{c}.png", 2)}</div></div>')
        t0 = 3.45 + i * .16
        lado = -1 if x < 540 else 1
        js.append(f'tl.from("#ag{i}",{{x:{-(x + 300) if lado < 0 else 1380 - x},duration:0.75,ease:"power2.out"}},{r(t0)});')
        js.append(f'tl.to("#agi{i}",{{y:-46,duration:0.125,yoyo:true,repeat:5,ease:"power1.out"}},{r(t0)});')
        js += brincos(f"agi{i}", f"agp{i}", 5.0 + (i % 2) * .333, d, 1.0, 34)
    chispas = []
    for i in range(26):
        a = i / 26 * 2 * math.pi + rnd.uniform(-.1, .1); L = rnd.uniform(130, 420); s = rnd.choice([12, 15, 18, 24])
        chispas.append(f'<div id="ac{i}" class="abs" style="left:{ex - s // 2}px;top:{ey - s // 2}px;width:{s}px;height:{s}px;background:{rnd.choice(["#fff6cf", ORO, "#ffffff", LUCES[i % 5]])};opacity:0;z-index:7"></div>')
        js.append(f'tl.set("#ac{i}",{{opacity:1}},2.98);tl.to("#ac{i}",{{x:{int(math.cos(a) * L)},y:{int(math.sin(a) * L * .8 + 60)},rotation:{rnd.randint(-180, 180)},duration:{r(rnd.uniform(.7, 1.2))},ease:"power3.out"}},2.98);tl.to("#ac{i}",{{opacity:0,duration:0.4,ease:"none"}},{r(3.55 + rnd.random() * .3)});')
    html = f"""    <div id="a-cam" class="abs" style="inset:0;transform-origin:50% 80%">
      {capa("a-bg", "fondo_noche.png", top, 0)}
{lu}
      {capa("a-aura", "aura_estrella.png", top, 1, "opacity:0")}
      <div id="a-noche" class="abs" style="inset:0;z-index:1;background:#070a26;opacity:.42"></div>
{n1}
{chr(10).join(gente)}
      <div id="a-seba" class="abs" style="left:{x_fin - cel // 2}px;top:{pie - alto}px;width:{cel}px;height:{alto}px;z-index:8">
        <div id="a-sombra" class="abs" style="left:122px;top:{alto - 60}px;width:268px;height:44px;border-radius:50%;background:rgba(40,48,110,.38)"></div>
        <div id="a-salto" class="abs" style="inset:0">
          <div id="a-lado" class="abs" style="inset:0">{tira("a-cam1", "chibi/seba_camina.png", 8, "pix")}</div>
          <div id="a-fre" class="abs" style="inset:0;opacity:0">{tira("a-fr", "chibi/seba.png", 2, "pix")}</div>
        </div>
      </div>
      <img id="a-est" class="abs pix" src="assets/art/estrella.png" style="left:{ex - 69}px;top:{ey - 73}px;width:138px;height:138px;z-index:10">
      {''.join(chispas)}
{n2}
    </div>
    <div id="a-flash" class="abs" style="inset:0;z-index:20;background:radial-gradient(circle at {ex}px {ey}px,rgba(255,246,208,.98) 0,rgba(255,220,130,.75) 16%,rgba(255,196,90,.28) 42%,rgba(255,196,90,0) 72%);opacity:0"></div>
    <div id="a-ini" class="abs" style="inset:0;z-index:21;background:#070a26"></div>"""
    js += j1 + j2 + jl
    js.append('tl.to("#a-ini",{opacity:0,duration:0.5,ease:"none"},0);')
    js.append('tl.fromTo("#a-cam",{scale:1.36},{scale:1.0,duration:1.5,ease:"power2.inOut"},1.35);')
    js.append(f'tl.to("#a-cam",{{scale:1.04,duration:{r(d - 3.4)},ease:"sine.inOut"}},3.4);')
    t, k = 0.0, 0
    while t < 2.0:
        js.append(pose("a-cam1", k % 4, 8, t)); t += .115; k += 1
    js.append('tl.fromTo("#a-seba",{x:-620},{x:0,duration:2.0,ease:"none"},0);')
    for a, b in ((2.0, 4), (2.28, 5), (2.42, 6), (2.78, 7)):
        js.append(pose("a-cam1", b, 8, a))
    js.append('tl.to("#a-salto",{y:-150,duration:0.25,ease:"power2.out"},2.28);tl.to("#a-salto",{y:0,duration:0.25,ease:"power2.in"},2.53);')
    js.append('tl.to("#a-sombra",{scale:0.6,duration:0.25},2.28);tl.to("#a-sombra",{scale:1,duration:0.25},2.53);')
    js.append('tl.set("#a-lado",{opacity:0},3.0);tl.set("#a-fre",{opacity:1},3.0);')
    js += brincos("a-salto", "a-fr", 3.0, d, 1.0, 60)
    hx, hy = x_fin - ex + 14, pie - alto + 62 - ey
    js.append(f'tl.set("#a-est",{{scale:0.9}},0);tl.fromTo("#a-est",{{x:{hx - 620}}},{{x:{hx},duration:2.0,ease:"none"}},0);')
    js.append(f'tl.fromTo("#a-est",{{y:{hy}}},{{y:{hy - 14},duration:0.25,yoyo:true,repeat:7,ease:"sine.inOut"}},0);')
    js.append('tl.to("#a-est",{x:0,duration:0.62,ease:"sine.inOut"},2.36);tl.to("#a-est",{y:-130,duration:0.40,ease:"power2.out"},2.36);tl.to("#a-est",{y:0,duration:0.22,ease:"power2.in"},2.76);')
    js.append('tl.to("#a-est",{rotation:360,scale:1.25,duration:0.62,ease:"sine.inOut"},2.36);tl.to("#a-est",{scale:1,duration:0.4,ease:"elastic.out(1,0.4)"},2.99);')
    js.append(f'tl.to("#a-est",{{scale:1.1,duration:0.5,yoyo:true,repeat:{int((d - 4) / .5) - 1},ease:"sine.inOut"}},4.0);')
    js.append('tl.to("#a-noche",{opacity:0,duration:0.5,ease:"power1.out"},2.98);tl.to("#a-aura",{opacity:1,duration:0.4},2.98);')
    js.append('tl.fromTo("#a-flash",{opacity:1},{opacity:0,duration:0.7,ease:"power2.out",immediateRender:false},2.98);')
    return escena("arbol", d, "", html, js)


# elenco del saludo: de la fila del fondo a la de adelante (personajes con su x), escala, altura de la cabeza
FILAS = (([("zack", 45), ("carlos", 150), ("mauricio", 256), ("andres_arica", 362), ("belial", 592), ("diego_vallenar", 698), ("maty_hermano", 802), ("alex", 910), ("sebas", 1022)], .64, 578),
         ([("tori", 96), ("luis", 206), ("rafa", 316), ("jorge", 752), ("duvan", 856), ("diego_serena", 958), ("camilo", 1050)], .72, 722),
         ([("dana", 40), ("amaro", 158), ("nikol", 276), ("gabriel", 800), ("erin", 916), ("benja_bacaba", 1036)], .82, 872),
         ([("bastian", 88), ("andrea", 200), ("jerry", 300), ("luis_oscar", 806), ("nico", 896), ("reinaldo", 1010)], .95, 1036),
         ([("juan", 50), ("conny", 210), ("millaray", 838), ("mario", 950), ("dafne", 1046)], 1.32, 1226))


def saludo():
    d = T_TODOS - T_SALUDO
    js, gente = [], []
    n1, j1 = nieve("sf", "nieve_fina.png", d, 70, 16, 1, .9)
    js += j1
    orden = 0
    assert sum(len(f[0]) for f in FILAS) == 33
    for fila, (gente_fila, esc, tope) in enumerate(FILAS):
        for i, (c, x) in enumerate(gente_fila):
            w, h, cx = MEDIDAS[c]
            esc_ = esc * .62 / .50
            e = f"s{fila}{i}"
            gente.append(f'    <div id="{e}" class="abs" style="left:{r(x - cx * esc_)}px;top:{r(tope - MARGEN_H * .62 * esc + (i % 2) * 8)}px;width:{r(w * esc_)}px;height:{r(h * esc_)}px;z-index:{fila + 1}"><div id="{e}b" class="abs" style="inset:0">{tira(e + "i", f"gente/{c}.png", 5)}</div></div>')
            t0 = 1.5 + (abs(x - 540) / 540) * .5 + (4 - fila) * .38
            js.append(f'tl.from("#{e}",{{y:{r(2060 - tope)},duration:0.45,ease:"back.out(1.5)"}},{r(t0)});')
            js.append(mano(e + "i", t0 + .15 + (orden % 4) * .11, math.ceil(d - t0 - .15 - (orden % 4) * .11)))
            js.append(f'tl.to("#{e}b",{{y:{-10 - 3 * fila},duration:0.25,yoyo:true,repeat:{int((d - 3.6) / .25)},ease:"sine.inOut"}},{r(3.5 + (orden % 2) * .25)});')
            orden += 1
    w, h, cx = MEDIDAS["seba"]
    esc = 1.5
    seba = f"""    <div id="s-seba" class="abs" style="left:{r(540 - cx * esc)}px;top:530px;width:{r(w * esc)}px;height:{r(h * esc)}px;z-index:6;filter:drop-shadow(0 0 18px rgba(12,14,50,.55))"><div id="s-sebab" class="abs" style="inset:0">{tira("s-sebai", "gente/seba.png", 5, "pix")}<div class="abs" style="left:{r(287 * esc)}px;top:{r((263 + MARGEN_H) * esc)}px;width:{r(60 * esc)}px;height:{r(40 * esc)}px">{tira("s-boca", "gente/boca.png", 6, "pix")}</div></div></div>"""
    js.append(pose("s-boca", 5, 6, 0))
    js += habla("s-boca", 1.30, SILABAS_1, BOCA_1) + habla("s-boca", 6.15, SILABAS_2, BOCA_2)
    js.append('tl.from("#s-seba",{y:1700,duration:0.55,ease:"back.out(1.2)"},0.32);')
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
      <div id="{gid}t" class="abs" style="inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;font-size:{tam}px;line-height:1.12;padding-top:14px"><div>{l1}</div><div>{l2}</div></div></div>"""
    html = f"""    <img id="s-bg" class="abs" src="assets/art/fondo_saludo.jpg" style="inset:0;width:{W}px;height:{H}px;z-index:0">
{n1}
{chr(10).join(gente)}
{seba}
{globo("g1", a1, a2, 118)}
{globo("g2", b1, b2 + " " + b3, 97)}"""
    css = f"""
.globo{{left:60px;top:176px;width:960px;height:330px;z-index:9;background:{CREMA};border:11px solid {OSCURO};border-radius:54px;color:{OSCURO};box-shadow:0 14px 0 rgba(10,12,40,.45);transform-origin:46% 118%}}
.nombre{{position:absolute;left:48px;top:-46px;height:78px;padding:0 40px;display:flex;align-items:center;background:{ROJO};color:#fff;font-size:50px;border:9px solid {OSCURO};border-radius:28px;z-index:2}}
.cola,.cola2{{position:absolute;width:0;height:0;border-style:solid;z-index:1}}
.cola{{left:372px;bottom:-94px;border-width:96px 30px 0 44px;border-color:{OSCURO} transparent transparent transparent}}
.cola2{{left:388px;bottom:-68px;border-width:78px 18px 0 28px;border-color:{CREMA} transparent transparent transparent}}
.anio{{color:{ROJO};font-size:1.42em;line-height:1}}
"""
    for gid, a, b in (("g1", t1, t2 - .25), ("g2", t2, None)):
        js.append(f'tl.fromTo("#{gid}",{{opacity:0,scale:0.2}},{{opacity:1,scale:1,duration:0.3,ease:"back.out(2)",immediateRender:false}},{a});')
        if b:
            js.append(f'tl.to("#{gid}",{{opacity:0,scale:0.4,duration:0.18,ease:"power2.in"}},{r(b)});')
    js.append(f'tl.to("#g1t",{{scale:1.03,duration:0.16,yoyo:true,repeat:1}},{r(t1 + 1.4)});tl.to("#g2t",{{scale:1.03,duration:0.16,yoyo:true,repeat:1}},{r(t2 + 2.05)});')
    js.append(f'tl.fromTo("#s-bg",{{scale:1.0}},{{scale:1.07,duration:{d},ease:"none"}},0);')
    return escena("saludo", d, css, html, js)


def todos():
    d = TOTAL - T_TODOS
    rnd = random.Random(31)
    js, gente = [], []
    n1, j1 = nieve("tf", "nieve_fina.png", d, 60, 14, 2, .9)
    lu, jl = luces("tl", 0, d, 1, 0)
    js += j1 + jl
    lista = ATRAS + EXTRA + MEDIO + FRENTE
    rnd.shuffle(lista)                                # estable: misma semilla, mismo orden
    assert len(set(lista)) == 40
    lleno = [68 + 135 * i for i in range(8)]
    corrido = [40 + 143 * i for i in range(8)]
    hueco = lambda c, p: [540 - c - p * i for i in (2, 1, 0)] + [540 + c + p * i for i in range(3)]
    filas = ((lleno, 196, 1130), (corrido, 204, 1236), (hueco(172, 146), 212, 1346), (hueco(220, 136), 220, 1458), (hueco(196, 150), 230, 1574), (hueco(232, 128), 240, 1694))
    k = 0
    for fila, (xs, w, pie) in enumerate(filas):
        h = int(w * AC / 256)
        for i, x in enumerate(xs):
            c, e = lista[k], f"t{fila}_{i}"
            gente.append(f'    <div id="{e}" class="abs" style="left:{r(x - w / 2)}px;top:{pie - h}px;width:{w}px;height:{h}px;z-index:{3 + fila}"><div class="abs" style="left:26%;top:93.6%;width:48%;height:7.3%;border-radius:50%;background:rgba(40,48,110,.34)"></div><div id="{e}i" class="abs" style="inset:0">{tira(e + "p", f"chibi/{c}.png", 2)}</div></div>')
            t0 = .30 + fila * .2 + abs(x - 540) / 540 * .4
            js.append(f'tl.from("#{e}",{{y:{1990 - pie + h},duration:0.42,ease:"back.out(1.4)"}},{r(t0)});')
            js += brincos(e + "i", e + "p", 2.0 + ((k * 2) % 3) / 3, d - .2, 1.0, 24 + (k * 5) % 12)
            k += 1
    assert k == 40
    w, h, pie = 512, AC * 2, 1726
    gente.append(f'    <div id="t-seba" class="abs" style="left:{540 - w // 2}px;top:{pie - h}px;width:{w}px;height:{h}px;z-index:9"><div class="abs" style="left:27%;top:95.4%;width:46%;height:5.5%;border-radius:50%;background:rgba(40,48,110,.42)"></div><div id="t-sebai" class="abs" style="inset:0">{tira("t-sebap", "chibi/seba.png", 2, "pix")}</div></div>')
    js.append('tl.from("#t-seba",{y:920,duration:0.5,ease:"back.out(1.4)"},0.95);')
    js += brincos("t-sebai", "t-sebap", 2.0, d - .2, 1.0, 44)
    titulo, i = [], 0
    for pal in ("¡FELIZ", "NAVIDAD!"):
        sp = []
        for c in pal:
            sp.append(f'<span id="tt{i}" class="lt" style="color:{(CREMA, ORO)[i % 2]}">{c}</span>')
            js.append(f'tl.from("#tt{i}",{{y:-620,rotation:{rnd.randint(-40, 40)},duration:0.5,ease:"bounce.out"}},{r(.55 + i * .06)});')
            js.append(f'tl.to("#tt{i}",{{y:-16,duration:0.167,yoyo:true,repeat:1,ease:"sine.inOut"}},{r(4.0 + i * .06)});tl.to("#tt{i}",{{y:-16,duration:0.167,yoyo:true,repeat:1,ease:"sine.inOut"}},{r(8.0 + i * .06)});')
            i += 1
        titulo.append("".join(sp))
    fuegos = []
    for b, (t, x, y, col) in enumerate(((3.0, 180, 790, 0), (5.0, 900, 760, 3), (6.0, 930, 210, 2), (8.0, 150, 220, 1), (8.0, 860, 900, 4), (9.0, 240, 900, 2), (10.0, 900, 780, 0))):
        for i in range(22):
            a = i / 22 * 2 * math.pi; L = (150 if i % 2 else 92) * rnd.uniform(.9, 1.1)
            s, f = 12 if i % 2 else 9, f"f{b}_{i}"
            fuegos.append(f'<div id="{f}" class="abs" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;background:{LUCES[col] if i % 3 else "#fff6cf"};opacity:0;z-index:1"></div>')
            js.append(f'tl.set("#{f}",{{opacity:1}},{t});tl.to("#{f}",{{x:{int(math.cos(a) * L)},y:{int(math.sin(a) * L)},duration:0.6,ease:"power3.out"}},{t});tl.to("#{f}",{{y:"+=46",opacity:0,duration:0.55,ease:"power1.in"}},{r(t + .6)});')
    html = f"""    <div id="t-cam" class="abs" style="inset:0;transform-origin:50% 60%">
      {capa("t-bg", "fondo_noche.png", 0, 0)}
{lu}
      {capa("t-aura", "aura_estrella.png", 0, 1)}
      <img id="t-est" class="abs pix" src="assets/art/estrella.png" style="left:471px;top:659px;width:138px;height:138px;z-index:2">
      {''.join(fuegos)}
{n1}
{chr(10).join(gente)}
    </div>
    <div class="abs tit" style="left:60px;top:132px;width:700px">{titulo[0]}</div>
    <div class="abs tit" style="left:40px;top:328px;width:1000px">{titulo[1]}</div>
    <div id="t-sub" class="abs" style="left:0;top:552px;width:{W}px;display:flex;justify-content:center;z-index:10"><div id="t-subi" class="cinta">Les deseamos lo mejor en <span style="color:{ORO}">{ANIO}</span></div></div>
    <img id="t-logo" class="abs" src="assets/art/logo.png" style="left:776px;top:126px;width:212px;height:212px;border-radius:50%;z-index:10;box-shadow:0 8px 0 rgba(10,12,40,.45)">"""
    css = f"""
.tit{{height:200px;display:flex;align-items:center;justify-content:center;font-size:196px;line-height:1;white-space:nowrap;z-index:10}}
.lt{{display:inline-block;-webkit-text-stroke:26px {OSCURO};paint-order:stroke fill;text-shadow:0 14px 0 #1d1030}}
.cinta{{background:{ROJO};color:{CREMA};border:8px solid {OSCURO};border-radius:28px;padding:10px 38px 12px;font-size:62px;line-height:1.1;white-space:nowrap;box-shadow:0 10px 0 rgba(10,12,40,.45)}}
"""
    js.append('tl.from("#t-subi",{scale:0,duration:0.4,ease:"back.out(1.8)"},1.9);')
    js.append('tl.from("#t-logo",{scale:0,rotation:-40,duration:0.5,ease:"back.out(1.8)"},2.4);')
    js.append(f'tl.to("#t-est",{{scale:1.12,duration:0.5,yoyo:true,repeat:{int(d / .5) - 1},ease:"sine.inOut"}},0);')
    js.append('tl.fromTo("#t-cam",{scale:1.06},{scale:1.0,duration:3.0,ease:"power2.out"},0);')
    return escena("todos", d, css, html, js)


def frontal():
    n2, js = nieve("nc", "nieve_cerca.png", TOTAL, 235, 40, 2, .38)
    raf = ""
    for i, t in enumerate((T_SALUDO, T_TODOS)):
        raf += f'\n    <img id="rf{i}" class="abs pix" src="assets/art/rafaga.png" style="left:-3300px;top:0;width:3300px;height:{H}px;z-index:5">'
        js.append(f'tl.fromTo("#rf{i}",{{x:0}},{{x:4380,duration:0.9,ease:"none",immediateRender:false}},{r(t - .45)});')
    return escena("frontal", TOTAL, "#root{background:transparent!important}", n2 + raf, js)


def main():
    for n, f in (("arbol", arbol), ("saludo", saludo), ("todos", todos), ("frontal", frontal)):
        open(os.path.join(ROOT, "compositions", n + ".html"), "w", encoding="utf-8").write(f())
    h = C.index().replace('data-width="1920" data-height="1080"', f'data-width="{W}" data-height="{H}"')
    h = h.replace("width=1920, height=1080", f"width={W}, height={H}").replace("width: 1920px; height: 1080px", f"width: {W}px; height: {H}px")
    assert "1920px; height: 1080" not in h
    open(os.path.join(ROOT, "index.html"), "w", encoding="utf-8").write(h)
    print("listo vertical", ANIO)


if __name__ == "__main__":
    main()
