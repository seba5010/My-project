"""Musica suave original para conectar platillos: guitarra limpia, piano electrico, bajo y bateria bajita. Todo con numpy.
Uso: conecta_suave.py SALIDA [suave1|suave2|suave3]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import subprocess, wave, numpy as np, pelea_rock as r
from pelea_rock import SR, hz, eje, filtro, pa, pb, camp, junta, conv, media, norma, Pista, cuerda, corta, tuerce, platillo, salas, cuerdas_arco, varia
def g_(): return r.rng
def tecla(m, d, v=.7):                                          # piano electrico: varilla con campanita
    t = eje(d); f = hz(m); y = np.sin(2 * np.pi * f * t + (1.1 * v * np.exp(-t * 5) + .15) * np.sin(2 * np.pi * f * t)) * np.exp(-t * 1.5) + .16 * v * np.sin(2 * np.pi * f * 14 * t) * np.exp(-t * 28) * (f < 900)
    return corta(y * np.minimum(1, t / .003) * v, .08)
def bombo(v):
    t = eje(.32); return v * np.sin(2 * np.pi * (52 * t + 1.7 * (1 - np.exp(-t * 34)))) * np.exp(-t * 13) + .05 * filtro(g_().standard_normal(len(t)) * np.exp(-t * 200), junta(pa(900), pb(4000)))
def aro(v):
    t = eje(.12); return v * (np.sin(2 * np.pi * 1720 * t) * np.exp(-t * 70) + .7 * np.sin(2 * np.pi * 820 * t) * np.exp(-t * 60) + .25 * g_().standard_normal(len(t)) * np.exp(-t * 240))
def escobilla(v):
    t = eje(.28); y = filtro(g_().standard_normal(len(t)), junta(pa(1100, 1), pb(7000, 1))); return v * (.5 * y / y.std() * .3 * np.exp(-t * 17) * np.minimum(1, t / .004) + .35 * np.sin(2 * np.pi * 196 * t) * np.exp(-t * 26))
def huevito(v): t = eje(.07); y = filtro(g_().standard_normal(len(t)), junta(pa(5200), pb(11000))); return v * y / y.std() * .3 * np.minimum(1, t / .014) * np.exp(-t * 48)
AC = {'maj7': (0, 4, 7, 11), 'm7': (0, 3, 7, 10), 'add9': (0, 4, 7, 14), '7': (0, 4, 7, 10), 'sus': (0, 5, 7, 10), 'm': (0, 3, 7, 14)}
AMA = [(0, 'maj7'), (9, 'm7'), (5, 'maj7'), (7, 'add9')]; BE = [(2, 'm7'), (7, 'sus'), (4, 'm7'), (9, 'm7'), (5, 'maj7'), (7, '7'), (0, 'add9'), (0, 'maj7')]
MA = [(None, .5), (7, .5), (9, .5), (12, 1), (9, .5), (7, 1), (4, 1.5), (7, .5), (9, 2), (None, .5), (9, .5), (12, .5), (14, 1), (12, .5), (9, 1), (11, 1.5), (7, .5), (14, 2),
      (None, .5), (7, .5), (9, .5), (12, 1), (14, .5), (16, 1), (14, 1.5), (12, .5), (9, 2), (None, .5), (9, .5), (12, .5), (9, 1), (5, .5), (9, 1), (11, 1), (9, .5), (7, .5), (2, 2)]
MB = [(14, 1), (12, .5), (9, .5), (5, 2), (7, 1), (11, 1), (14, 2), (16, 1.5), (14, .5), (11, 2), (12, 1), (9, 1), (4, 2), (9, .5), (12, .5), (9, .5), (5, .5), (9, 2), (11, 1), (14, 1), (7, 2), (12, 3), (None, 1), (None, 4)]
MC = [(16, .5), (14, .5), (12, 1), (None, .5), (12, .5), (14, 1), (16, 1), (12, .5), (9, 1.5), (None, 1), (12, .5), (9, .5), (5, 1), (None, .5), (9, .5), (12, 1), (14, 1), (11, .5), (14, 1.5), (None, 1),
      (16, .5), (14, .5), (12, 1), (None, .5), (16, .5), (19, 1), (21, 1), (19, .5), (16, 1.5), (None, 1), (17, .5), (16, .5), (12, 1), (9, 1), (12, 1), (14, 1.5), (12, .5), (11, 2)]
MEN = [(0, 'm'), (8, 'maj7'), (3, 'add9'), (10, 'add9')]; BEM = [(5, 'm7'), (8, 'maj7'), (0, 'm'), (0, 'm7'), (5, 'm7'), (8, 'maj7'), (7, 'sus'), (7, '7')]
MM = [(0, 1.5), (3, .5), (7, 2), (8, 1), (7, 1), (3, 2), (10, 1.5), (7, .5), (3, 2), (5, 1), (2, 1), (10, 2), (12, 1.5), (10, .5), (7, 2), (8, .5), (10, .5), (8, 1), (7, 2), (10, 1), (7, .5), (5, .5), (3, 2), (5, 1.5), (3, .5), (2, 2)]
MMB = [(5, 1), (8, 1), (12, 2), (10, 1), (8, 1), (7, 2), (3, 1.5), (5, .5), (7, 2), (None, 1), (7, .5), (8, .5), (10, 2), (12, 1), (8, 1), (5, 2), (8, 1), (12, 1), (15, 2), (14, 1.5), (12, .5), (10, 2), (11, 2), (None, 2)]
CAN = {'suave1': (105840, 55, AMA * 2 + BE + AMA * 2, (MA, MB, MA), 'arpegio', 1), 'suave2': (97920, 57, AMA * 2 + BE + AMA * 2, (MC, MB, MC), 'rasgueo', 1), 'suave3': (94080, 52, MEN * 2 + BEM + MEN * 2, (MM, MMB, MM), 'arpegio', 0)}
def cancion(nombre, sale):
    comp, tono, ac, mels, estilo, mayor = CAN[nombre]; n = comp * len(ac); se = comp / 16; neg = comp / 4 / SR; P = {k: Pista(n) for k in 'gl gr tec bajo bat hatl hatr mel arco'.split()}; rng = r.rng
    swing = lambda s: se * (.16 if s % 2 and nombre != 'suave3' else 0); hum = lambda: rng.normal(0, .004) * SR
    for c, (gr, tp) in enumerate(ac):
        T = c * comp; b = tono + gr; b -= 12 if b > 62 else 0; v = [b + x for x in AC[tp]]; parte = c // 8; lleno = c % 8 == 7
        if estilo == 'arpegio':
            for lado, orden in (('gl', (0, 2, 3, 1, 4, 2, 3, 1)), ('gr', (4, 1, 2, 3, 0, 3, 1, 2))):
                for k, o in enumerate(orden):
                    if lado == 'gr' and parte == 0 and k % 2: continue
                    m = v[o] if o < 4 else v[0] + 12; P[lado].pon(varia((lado, m), lambda: corta(cuerda(m, 1.3, .9975, .16, .62, .18, .2), .2), 3), T + k * 2 * se + hum(), .8 if k % 4 == 0 else .58)
        else:
            for lado in ('gl', 'gr'):
                for s, q in ((0, 1), (3, .55), (4, .7), (6, .8), (10, .85), (11, .5), (14, .75)):
                    mudo = s in (3, 11)
                    for k, m in enumerate(v if s % 4 == 0 else v[::-1]): P[lado].pon(varia((lado, m, mudo), lambda: corta(cuerda(m, .07 if mudo else .42, .93 if mudo else .996, .35, .5, .2, .2), .03), 3), T + s * se + swing(s) + k * 260 + hum(), .5 * q)
        for s, d in ((0, 1.6), (6, .9), (10, 1.4)) if parte != 1 else ((0, 2.2), (8, 1.8)):
            for k, m in enumerate(v[1:] + [v[0] + 12]): P['tec'].pon(tecla(m, d, .55), T + s * se + k * 90 + hum(), .34)
        rb = b - 12 if b - 12 >= 40 else b
        for s, o, d in ((0, 0, 1.4), (6, 7, .6), (8, 0, .9), (11, 12, .35), (14, 7, .5)) if parte != 1 else ((0, 0, 1.7), (8, 7, .9), (12, 0, .9)): P['bajo'].pon(corta(cuerda(rb - 12 + o, d * neg * 1.9 if s == 0 else d * neg * 1.4, .9965, .5, .25, .3, .1), .04), T + s * se + swing(s) + hum(), .9)
        for s in (0, 7, 10) if c % 2 else (0, 8, 10): P['bat'].pon(bombo(.9), T + s * se + swing(s), .75)
        for s in (4, 12): P['bat'].pon(aro(.5) if parte == 0 else escobilla(.9), T + s * se + hum() * .5, .8)
        for s in range(16):
            P['hatl' if s % 2 else 'hatr'].pon(huevito(1), T + s * se + swing(s) + hum() * .5, (.5, .22, .34, .22)[s % 4]); P['hatr' if s % 2 else 'hatl'].pon(varia('hat', lambda: platillo(.08, 1, 3500, 12000, 55, .9, 60)), T + s * se + swing(s), .22 if s % 4 == 2 else 0)
        if lleno:
            for s, w in ((9, .3), (11, .4), (13, .5), (14, .6), (15, .75)): P['bat'].pon(escobilla(w), T + s * se, .9)
        if c % 8 == 0: y = platillo(2., .95, 400, 10000, 2.2, .5, 130); P['hatl'].pon(y, T, .5); P['hatr'].pon(y, T + 300, .45)
        if parte: P['arco'].pon(cuerdas_arco([v[2] + 12 if v[2] < 64 else v[2], v[1] + 12], comp / SR + .15, 0, .7, .8), T)
    for k, mel in enumerate(mels):
        i = k * 8 * comp; base = tono + 12
        for o, d in mel:
            L = int(d * neg * SR)
            if o is not None:
                if k == 0: P['mel'].pon(tecla(base + o, d * neg + .5, .9), i, .75); P['mel'].pon(tecla(base + o + 12, d * neg + .3, .5), i, .26)
                else:                                          # guitarra cantada, casi limpia
                    y = cuerda(base + o, d * neg + .35, .999, .22, .4, .3, .1); t = np.arange(len(y)) / SR; y = tuerce(y, .14 * np.sin(2 * np.pi * 5.1 * t) * np.clip((t - .3) / .3, 0, 1) - .8 * np.exp(-t * 45)); P['mel'].pon(np.tanh(1.5 * corta(y, .12)), i + hum(), 1.1)
            i += L
    limpio = junta(pa(140, 1), camp(300, 1.2, -2), camp(3200, .9, 7), pb(8500, 2)); t = np.arange(n) / SR
    def coro(x, fase): pos = np.arange(n) - (.011 + .0022 * np.sin(2 * np.pi * 9 * np.arange(n) / n * 3 + fase)) * SR; return .8 * x + .45 * np.interp(pos, np.arange(n), x, period=n)
    gl, gd = (norma(coro(filtro(P[k].x, limpio), f)) for k, f in (('gl', 0), ('gr', 2))); te = norma(coro(P['tec'].x, 1)); ba = norma(filtro(np.tanh(1.3 * P['bajo'].x), junta(pa(38), pb(1300, 1)))); me = norma(filtro(P['mel'].x, junta(pa(180), camp(2800, 1, 4), pb(7000, 1)))); ar = norma(filtro(P['arco'].x, pb(2600, 1))); eco = lambda x, q: np.roll(x, int(q * neg * SR)); M = []
    for lado, (a, b2, h, sm) in enumerate(((gl, gd, P['hatl'].x, 61), (gd, gl, P['hatr'].x, 62))):
        seco = .105 * a + .035 * b2 + .062 * te + .115 * ba + .50 * P['bat'].x + .30 * h + .100 * me + .030 * (np.roll(ar, 600) if lado else ar) * 1. + .03 * eco(me, .75 if lado else .5)
        M.append(filtro(seco + .55 * conv(.05 * a + .04 * te + .06 * me + .03 * ar + .12 * P['bat'].x, salas(n, 1.9, 3.2, sm, 4500, .02)), junta(pa(34), camp(9500, 1, 2))))
    M = np.stack(M); M *= .85 / np.percentile(np.abs(M), 99.8); M = np.tanh(1.15 * M); M *= .8 / np.abs(M).max()
    with wave.open(f'{sale}/conecta_{nombre}.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((M.T * 32767).astype('<i2').tobytes())
    print(nombre, round(n / SR, 2), 's, pulso', round(60 / neg, 1), [round(float(np.sqrt((M[:, a:a + comp] ** 2).mean())), 2) for a in range(0, n, comp)], flush=True)
if __name__ == '__main__':
    if len(sys.argv) > 2: r.rng = np.random.default_rng(sum(map(ord, sys.argv[2]))); cancion(sys.argv[2], sys.argv[1])
    else: [p.wait() for p in [subprocess.Popen([sys.executable, __file__, sys.argv[1], k]) for k in CAN]]
