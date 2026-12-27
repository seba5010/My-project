"""Rock original para la pelea de Chef VS Chef. Hecho desde cero con numpy: sin grabaciones, sin muestras y sin
melodias de otros. Re menor, 100 pulsos. Entrada de piano (VS) y vuelta de batalla de 24 compases que cierra sin corte.
Uso: pelea_rock.py CARPETA_SALIDA"""
import sys, wave
import numpy as np
SR = 44100; NEGRA = 0.6; SEMI = NEGRA / 4; COMPAS = 4 * NEGRA
rng = np.random.default_rng(2026)
hz = lambda m: 440.0 * 2 ** ((m - 69) / 12)

def filtro(x, curva):
    n = x.shape[-1]; return np.fft.irfft(np.fft.rfft(x) * curva(np.fft.rfftfreq(n, 1 / SR)), n)
pa = lambda f0, o=2: (lambda f: 1 / np.sqrt(1 + (f0 / np.maximum(f, 1e-3)) ** (2 * o)))   # pasa altos
pb = lambda f0, o=2: (lambda f: 1 / np.sqrt(1 + (f / f0) ** (2 * o)))                    # pasa bajos
campana = lambda f0, q, db: (lambda f: 10 ** (db / 20 * np.exp(-(np.log2(np.maximum(f, 1) / f0) * q) ** 2)))

class Pista:
    """Buffer circular: lo que sobra al final cae al principio, asi la vuelta no tiene corte."""
    def __init__(s, seg): s.n = int(round(seg * SR)); s.x = np.zeros(s.n)
    def pon(s, y, t, v=1.0):
        i = int(round(t * SR)) % s.n; k = 0
        while k < len(y):
            m = min(len(y) - k, s.n - i); s.x[i:i + m] += v * y[k:k + m]; k += m; i = 0

def cuerda(m, dur, apaga=False, brillo=0.55):
    """Cuerda pulsada (Karplus-Strong) calculada por periodos."""
    f = hz(m + rng.normal(0, 0.025)); n = int(dur * SR); P = SR / f - 0.5; p = int(P); fr = P - p
    e = rng.uniform(-1, 1, p + 2); a = 0.25 if apaga else brillo
    for i in range(1, len(e)): e[i] = a * e[i] + (1 - a) * e[i - 1]
    k = max(1, int(p * 0.13)); e = e - np.roll(e, k)                                  # donde pega la uñeta
    y = np.zeros(n + p + 2); y[:p + 2] = e / (np.abs(e).max() + 1e-9)
    g = 0.965 if apaga else 0.9975; s = 0.5
    i = p + 2
    while i < len(y):
        j = min(i + p, len(y)); r = np.arange(i, j) - p
        y[i:j] = g * ((1 - fr) * (s * y[r] + (1 - s) * y[r - 1]) + fr * (s * y[r - 1] + (1 - s) * y[r - 2]))
        i = j
    y = y[:n]; q = min(n, int(0.012 * SR)); y[-q:] *= np.linspace(1, 0, q)
    return y

def amplificador(x, gana=26.0):
    x = filtro(x, lambda f: pa(95, 1)(f) * campana(750, 1.0, 5)(f))
    n = len(x); X = np.fft.rfft(x); Y = np.zeros(2 * n + 1, complex); Y[:len(X)] = X     # doble muestreo: menos chirrido
    u = np.fft.irfft(Y, 4 * n)[:4 * n] * 4
    u = np.tanh(gana * u); u = u - 0.12 * u * u; u = np.tanh(1.9 * u)
    U = np.fft.rfft(u); x = np.fft.irfft(U[:n // 2 + 1], n) / 4
    return filtro(x, lambda f: pa(85, 2)(f) * pb(4700, 4)(f) * campana(125, 1.6, 3.5)(f) * campana(420, 1.3, -4)(f) * campana(2300, 1.4, 5)(f))

# ---------- bateria ----------
def eje(d): return np.arange(int(d * SR)) / SR
def bombo():
    t = eje(0.34); y = np.sin(2 * np.pi * (47 * t + 4.6 * (1 - np.exp(-t * 34)))) * np.exp(-t * 11)
    c = filtro(rng.standard_normal(len(t)) * np.exp(-t * 260), pa(2200)); return np.tanh(1.8 * y) + 0.55 * c / np.abs(c).max()
def caja(v=1.0):
    t = eje(0.42); c = np.sin(2 * np.pi * (188 * t + 1.3 * (1 - np.exp(-t * 60)))) * np.exp(-t * 19) + 0.5 * np.sin(2 * np.pi * 331 * t) * np.exp(-t * 27)
    r = filtro(rng.standard_normal(len(t)), lambda f: pa(1300)(f) * pb(9500)(f)); r /= np.abs(r).max()
    return np.tanh(1.7 * v * (0.75 * c + 1.5 * r * (0.75 * np.exp(-t * 17) + 0.25 * np.exp(-t * 7))))
def metal(d, cae, corte):
    t = eje(d); y = sum(np.sign(np.sin(2 * np.pi * f * t + rng.random() * 6)) for f in (317, 465, 529, 740, 1093, 1387)) / 6
    y = filtro(0.7 * y + 0.8 * rng.standard_normal(len(t)), lambda f: pa(corte, 3)(f) * pb(14500, 2)(f))
    return y / np.abs(y).max() * np.exp(-t * cae) * np.minimum(1, t / 0.001)
def tom(m):
    t = eje(0.4); f = hz(m); return np.tanh(1.6 * np.sin(2 * np.pi * (f * t + 1.7 * (1 - np.exp(-t * 30)))) * np.exp(-t * 9)) + 0.12 * rng.standard_normal(len(t)) * np.exp(-t * 60)
BOMBO, CAJA = bombo(), caja()

def piano(m, d=2.2, v=1.0):
    t = eje(d); f = hz(m); y = np.zeros(len(t))
    for h in range(1, 13):
        fh = f * h * np.sqrt(1 + 0.0004 * h * h)
        if fh > 11000: break
        y += np.sin(2 * np.pi * fh * t + rng.random()) * np.exp(-t * (1.5 + 0.55 * h + f / 500)) / h ** (1.2 - 0.35 * v)
    q = filtro(rng.standard_normal(len(t)) * np.exp(-t * 130), pb(2500)); y = y + 0.05 * q / np.abs(q).max()
    y *= np.minimum(1, t / 0.002); y[-2000:] *= np.linspace(1, 0, 2000); return v * y / np.abs(y).max()
def sierra(ms, d, corte, ataque=0.25):
    t = eje(d); y = np.zeros(len(t))
    for m in ms:
        for des in (-0.12, -0.05, 0.04, 0.13): y += 2 * ((hz(m + des) * t + rng.random()) % 1) - 1
    y = filtro(y, pb(corte)) / (4 * len(ms)); return y * np.minimum(1, t / ataque) * np.minimum(1, (d - t) / 0.12)
def solista(ns):
    """Guitarra que canta: notas ligadas, vibrato que llega tarde y distorsion."""
    tot = sum(d for _, d in ns); n = int(tot * SR); mid = np.zeros(n); amp = np.zeros(n); i = 0; ant = None
    for m, d in ns:
        k = min(int(d * SR), n - i)
        if m is not None:
            tt = np.arange(k) / SR; ini = ant if ant is not None else m - 1
            mid[i:i + k] = m + (ini - m) * np.exp(-tt * 38) + 0.22 * np.sin(2 * np.pi * 5.6 * tt) * np.clip((tt - 0.22) / 0.3, 0, 1)
            amp[i:i + k] = np.minimum(1, tt / 0.008) * (0.72 + 0.28 * np.exp(-tt * 3)); q = min(k, 500); amp[i + k - q:i + k] *= np.linspace(1, .55, q); ant = m
        else: ant = None; mid[i:i + k] = mid[i - 1] if i else 60
        i += k
    fase = np.cumsum(440 * 2 ** ((mid - 69) / 12)) / SR
    y = 2 * (fase % 1) - 1 + 0.4 * np.sin(2 * np.pi * fase)
    y = filtro(y, lambda f: pa(180)(f) * pb(3500, 1)(f)); y = np.tanh(3.2 * y * amp)
    return filtro(y, lambda f: pb(4300, 3)(f) * campana(1500, 1, 4)(f)) * np.minimum(1, amp * 4)

def sala(x, seg, cae, semilla, corte=5200):
    r = np.random.default_rng(semilla); n = len(x); t = np.arange(min(n, int(seg * SR))) / SR
    h = r.standard_normal(len(t)) * np.exp(-t * cae) * np.minimum(1, t / 0.012); H = np.zeros(n); H[:len(h)] = h / np.sqrt((h ** 2).sum())
    F = np.fft.rfftfreq(n, 1 / SR); return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(H) * pa(220)(F) * pb(corte)(F), n)

ARPEGIO = {'Dm': (50, 57, 65, 62, 69, 64, 65, 57), 'Bb': (46, 53, 62, 58, 65, 60, 62, 53), 'Gm': (43, 55, 62, 58, 67, 57, 58, 55),
           'A': (45, 52, 61, 57, 64, 58, 61, 52), 'C': (48, 55, 64, 60, 67, 62, 64, 55), 'F': (41, 53, 60, 57, 65, 55, 57, 53)}
RAIZ = {'Dm': 38, 'Bb': 46, 'Gm': 43, 'A': 45, 'C': 48, 'F': 41}
# riff propio en semicorcheas: x = apagada en Re, numero = quinta abierta de esa nota
RIFF = ["38 x x 41 x x 38 x x x 43 - 41 - 36 -", "38 x x 41 x x 38 x x x 44 - 43 - 41 -",
        "38 x x 41 x x 38 x x x 43 - 41 - 36 -", "46 - - x 45 - - x 41 - - x 40 - 36 -"]

def arma(compases, plan):
    seg = compases * COMPAS; n = Pista(seg).n
    P = {k: Pista(seg) for k in 'gi gd bajo kick snare hat hatd crash piano pianod pad lead sub'.split()}; puerta = np.zeros(n)
    def marca(t, d):
        i = int(t * SR); j = min(n, i + int(d * SR)); puerta[i:j] = 1
    def acorde(t, m, d, apaga=False, v=1.0):
        for lado in ('gi', 'gd'):                              # dos tomas distintas, una por lado
            dt = rng.normal(0.004, 0.003); y = sum(g * cuerda(m + s, d, apaga) for s, g in ((0, 1.0), (7, .8), (12, .55)))
            P[lado].pon(y, max(0, t + dt), v * (0.5 if apaga else 0.42))
        b = cuerda(m - 12 if m >= 41 else m, d, False, 0.35); P['bajo'].pon(b, t, v); marca(t, d + 0.02)
    for c, (tipo, ac) in enumerate(plan):
        T = c * COMPAS
        if tipo in ('riff', 'riff2'):
            pasos = RIFF[c % 4].split(); i = 0
            while i < 16:
                p = pasos[i]
                if p == 'x': acorde(T + i * SEMI, 38, SEMI * 0.86, True, rng.uniform(.85, 1)); i += 1; continue
                k = i + 1
                while k < 16 and pasos[k] == '-': k += 1
                acorde(T + i * SEMI, int(p), (k - i) * SEMI * 0.97); i = k
            for s in (0, 3, 6, 10, 13) if c % 2 == 0 else (0, 3, 6, 9, 10, 14): P['kick'].pon(BOMBO, T + s * SEMI, rng.uniform(.92, 1))
        if tipo == 'coro':
            m = RAIZ[ac]
            for i, d in ((0, 6), (6, 4), (10, 6)): acorde(T + i * SEMI, m, d * SEMI * 0.985)
            for s in (0, 2, 6, 7, 10, 11): P['kick'].pon(BOMBO, T + s * SEMI, rng.uniform(.9, 1))
            P['pad'].pon(sierra([m + 12, m + 19, m + 24, m + 27 if ac in ('Dm', 'Gm') else m + 28], COMPAS + .1, 2600), T, 1)
        if tipo in ('riff', 'riff2', 'coro'):
            for s in (4, 12): P['snare'].pon(CAJA, T + s * SEMI, rng.uniform(.95, 1))
            if tipo != 'coro': P['snare'].pon(caja(.4), T + 9 * SEMI, .22)
            for s in range(0, 16, 2):
                ab = tipo == 'coro' or s == 14; P['hat' if s % 4 else 'hatd'].pon(metal(.45 if ab else .09, 9 if ab else 55, 6500), T + s * SEMI, (.62 if ab else .8) * rng.uniform(.75, 1))
        if tipo in ('piano', 'crece', 'quiebre'):
            m = RAIZ[ac]; P['pad'].pon(sierra([m + 12, m + 19, m + 24], COMPAS + .15, 900 if tipo == 'piano' else 1500), T, .8)
            P['sub'].pon(np.sin(2 * np.pi * hz(m if m < 44 else m - 12) * eje(COMPAS)) * np.minimum(1, eje(COMPAS) / .05) * np.minimum(1, (COMPAS - eje(COMPAS)) / .05), T, .8)
        if tipo in ('piano', 'crece', 'quiebre', 'coro'):
            for i, m in enumerate(ARPEGIO[ac]):
                y = piano(m + (12 if tipo == 'coro' else 0), 1.8, 1.0 if i in (0, 4) else .78); P['piano' if i % 2 else 'pianod'].pon(y, T + i * 2 * SEMI + rng.normal(.004, .002), .8 if tipo != 'coro' else .55)
        if tipo in ('crece', 'quiebre'):
            for s in (0, 6, 10) if tipo == 'quiebre' else range(0, 16, 4): P['kick'].pon(BOMBO, T + s * SEMI, .8)
            for s in range(0, 16, 2): P['hat'].pon(metal(.07, 70, 8000), T + s * SEMI, rng.uniform(.4, .7))
            if tipo == 'quiebre': P['snare'].pon(CAJA, T + 8 * SEMI, .8)
        cambia = c == 0 or plan[c - 1][0] != tipo
        if (cambia and tipo in ('riff', 'riff2', 'coro')) or (tipo in ('riff', 'riff2', 'coro') and c % 4 == 0):
            P['crash'].pon(metal(2.4, 2.1, 3200), T, 1)
        if c + 1 < len(plan) + 1:                               # remate antes de cambiar de parte
            sig = plan[(c + 1) % len(plan)][0]
            if tipo == 'crece' and sig != 'crece' or tipo != sig and sig in ('riff', 'riff2', 'coro'):
                for k, s in enumerate(range(8, 16)): P['snare'].pon(caja(.55 + .06 * k), T + s * SEMI, .45 + .07 * k)
                for s, m in ((8, 50), (10, 47), (12, 43), (14, 40)): P['kick'].pon(tom(m), T + s * SEMI, .7)
    return P, puerta, n

def mezcla(P, puerta, n, archivo, vuelta):
    suave = np.convolve(np.concatenate([puerta[-400:], puerta, puerta[:400]]), np.hanning(500) / np.hanning(500).sum(), 'same')[400:-400]
    gi, gd = (amplificador(P[k].x) * suave for k in ('gi', 'gd'))
    bajo = P['bajo'].x; bajo = filtro(np.tanh(3 * filtro(bajo, pb(900))), lambda f: pa(38)(f) * pb(2400)(f) * campana(80, 1.4, 4)(f)) * suave
    norma = lambda x: x / (np.sqrt((x[np.abs(x) > 1e-4] ** 2).mean()) + 1e-9) if np.abs(x).max() > 1e-3 else x
    k, s, h, hd, cr = (P[q].x for q in ('kick', 'snare', 'hat', 'hatd', 'crash'))
    pn, pnd, pad, ld, sub = norma(P['piano'].x), norma(P['pianod'].x), norma(P['pad'].x), norma(P['lead'].x), P['sub'].x
    gi, gd, bajo = norma(gi), norma(gd), norma(bajo)
    agacha = 1 - .28 * np.clip(np.convolve(np.abs(k), np.ones(2205) / 2205, 'same') * 3, 0, 1)      # el bombo se abre paso
    cen = 0.54 * k + 0.54 * s + (0.112 * bajo + 0.075 * sub) * agacha
    secoI = cen + (0.152 * gi + 0.03 * gd) * agacha + .085 * h + .05 * hd + .15 * cr + .1 * pn + .055 * pnd + .036 * pad + .085 * ld
    secoD = cen + (0.152 * gd + 0.03 * gi) * agacha + .05 * h + .085 * hd + .12 * cr + .055 * pn + .1 * pnd + .036 * np.roll(pad, 530) + .085 * ld
    env = .30 * s + .05 * k + .03 * (gi + gd) + .10 * cr + .05 * (pn + pnd) + .035 * pad
    I = secoI + .34 * sala(env, 1.1, 6, 1) + .30 * sala(.085 * ld + .05 * pn, 2.2, 2.6, 3); D = secoD + .34 * sala(env, 1.1, 6, 2) + .30 * sala(.085 * ld + .05 * pnd, 2.2, 2.6, 4)
    M = np.stack([filtro(x, lambda f: pa(32)(f) * campana(300, 1.2, -1.5)(f) * campana(9000, .8, 2.5)(f)) for x in (I, D)])
    M *= 1.25 / np.percentile(np.abs(M), 99.7); M = np.tanh(M); M *= .89 / np.abs(M).max()
    if not vuelta: M[:, -int(.25 * SR):] *= np.linspace(1, 0, int(.25 * SR))
    with wave.open(archivo, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((M.T * 32767).astype('<i2').tobytes())
    r = [round(float(np.sqrt((M[:, int(a * SR):int((a + COMPAS) * SR)] ** 2).mean())), 2) for a in np.arange(0, n / SR - 1, COMPAS)]
    print(archivo, round(n / SR, 2), 's | volumen por compas', r)

salida = sys.argv[1]
# Entrada del VS: dos compases de piano solo y dos que crecen
P, pu, n = arma(4, [('piano', 'Dm'), ('piano', 'Bb'), ('crece', 'Gm'), ('crece', 'A')])
t = eje(COMPAS * 2); sube = filtro(rng.standard_normal(len(t)), lambda f: pa(900)(f) * pb(8000)(f)); P['crash'].pon(sube / np.abs(sube).max() * (t / t[-1]) ** 2.5, COMPAS * 2, .9)
mezcla(P, pu, n, salida + '/pelea_entrada.wav', False)
# Batalla: riff 8, coro 8, quiebre 2 + crece 2, coro 4
coro = ['Bb', 'C', 'Dm', 'F', 'Bb', 'C', 'A', 'A']
plan = [('riff', 'Dm')] * 8 + [('coro', a) for a in coro] + [('quiebre', 'Dm'), ('quiebre', 'Bb'), ('crece', 'Gm'), ('crece', 'A')] + [('coro', a) for a in ('Bb', 'C', 'Gm', 'A')]
P, pu, n = arma(24, plan)
N = NEGRA
mel = [(74, 1.5 * N), (77, .5 * N), (76, N), (74, N), (72, 1.5 * N), (76, .5 * N), (79, 2 * N), (77, N), (76, .5 * N), (74, 1.5 * N), (69, N), (72, 1.5 * N), (74, .5 * N), (77, N), (76, N),
       (74, N), (77, N), (82, 1.5 * N), (81, .5 * N), (79, 1.5 * N), (76, .5 * N), (72, N), (76, N), (76, 1.5 * N), (73, .5 * N), (76, N), (79, N), (81, 3 * N), (None, N)]
P['lead'].pon(solista(mel), 8 * COMPAS)
fin = [(77, 1.5 * N), (74, .5 * N), (82, 2 * N), (81, .5 * N), (79, .5 * N), (76, N), (79, 2 * N), (82, 1.5 * N), (79, .5 * N), (74, N), (70, N), (73, N), (76, N), (81, 1.7 * N), (None, .3 * N)]
P['lead'].pon(solista(fin), 20 * COMPAS)
mezcla(P, pu, n, salida + '/pelea_batalla.wav', True)
