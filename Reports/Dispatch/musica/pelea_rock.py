"""Rock original de Chef VS Chef, version 2. Todo hecho con numpy: sin grabaciones ni melodias de otros.
Rock (asalto1..3): re menor con ritmo, mi menor mas rapida, do grave con suspenso. Metal (metal1..3): doble bombo, mas grave y veloz.
Uso: pelea_rock.py SALIDA [nombre]  (sin nombre: todas, de a tres)"""
import sys, wave, subprocess
from concurrent.futures import ThreadPoolExecutor
import numpy as np
SR = 44100
rng = np.random.default_rng(7); METAL = False; VAR = {}
def varia(clave, hace, k=6):
    """Guarda unas pocas tomas distintas de cada golpe o nota y las va alternando: mucho mas rapido y sin sonar a copia."""
    l = VAR.setdefault(clave, [])
    if len(l) < k: l.append(hace()); return l[-1]
    return l[int(rng.integers(k))]
hz = lambda m: 440.0 * 2 ** ((m - 69) / 12)
eje = lambda d: np.arange(int(d * SR)) / SR
def filtro(x, c): n = len(x); return np.fft.irfft(np.fft.rfft(x) * c(np.fft.rfftfreq(n, 1 / SR)), n)
pa = lambda f0, o=2: (lambda f: 1 / np.sqrt(1 + (f0 / np.maximum(f, 1e-3)) ** (2 * o)))
pb = lambda f0, o=2: (lambda f: 1 / np.sqrt(1 + (f / f0) ** (2 * o)))
camp = lambda f0, q, db: (lambda f: 10 ** (db / 20 * np.exp(-(np.log2(np.maximum(f, 1) / f0) * q) ** 2)))
def junta(*cs): return lambda f: np.prod([c(f) for c in cs], axis=0)
def conv(x, h): n = len(x); H = np.zeros(n); k = min(n, len(h)); H[:k] = h[:k]; return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(H), n)
def media(x, seg): k = int(seg * SR) | 1; h = np.zeros(len(x)); w = np.hanning(k); h[:k // 2 + 1] = w[k // 2:]; h[-(k // 2):] = w[:k // 2]; return np.maximum(0, np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(h / w.sum()), len(x)))
norma = lambda x: x / (np.sqrt((x[np.abs(x) > 1e-3 * np.abs(x).max()] ** 2).mean()) + 1e-9) if np.abs(x).max() > 1e-6 else x

class Pista:                                                   # circular: el final desemboca en el principio
    def __init__(s, n): s.n = n; s.x = np.zeros(n)
    def pon(s, y, i, v=1.0):
        i = int(i) % s.n; k = 0
        while k < len(y): m = min(len(y) - k, s.n - i); s.x[i:i + m] += v * y[k:k + m]; k += m; i = 0

# ---------------------------------------------------------------- cuerdas y amplificador
def cuerda(m, dur, g=.997, s=.4, brillo=.6, pua=.12, roce=.25):
    f = hz(m + rng.normal(0, .03)); n = int(dur * SR); P = SR / f - s; p = int(P); fr = P - p
    e = rng.uniform(-1, 1, p + 2); e = (1 - roce) * np.interp(np.arange(p + 2), [0, p * pua, p + 1], [0, 1, 0]) * 1.4 + roce * 1.6 * e
    e = np.diff(e, prepend=e[-1]) * brillo * 4 + e * (1 - brillo); e -= np.roll(e, max(1, int(p * pua))); e -= e.mean()
    y = np.zeros(n + p + 2); y[:p + 2] = e / (np.abs(e).max() + 1e-9); i = p + 2
    while i < len(y):
        j = min(i + p, len(y)); r = np.arange(i, j) - p; a, b, c = y[r], y[r - 1], y[r - 2]
        y[i:j] = g * ((1 - fr) * ((1 - s) * a + s * b) + fr * ((1 - s) * b + s * c)); i = j
    return y[:n]
def corta(y, seg=.01): q = min(len(y), int(seg * SR)); y = y.copy(); y[-q:] *= np.linspace(1, 0, q) ** 2; return y
def tuerce(y, semis):                                          # estira la cuerda: ligados, vibrato y deslizadas
    pos = np.cumsum(2 ** (semis / 12)); return np.interp(pos, np.arange(len(y)), y, right=0)
def acorde(m, d, tipo, q):
    y = np.zeros(int(d * SR) + 400)
    for k, (s, a) in enumerate(((0, 1), (7, .85), (12, .6))):                   # la pua cruza las cuerdas, no suenan a la vez
        z = a * corta(cuerda(m + s, d * .99, .9978, .32, .62, .12 + .02 * q), .015); o = int(k * rng.uniform(40, 120)); y[o:o + len(z)] += z[:len(y) - o]
    t = np.arange(len(y)) / SR; return tuerce(y, (-2.2 * np.exp(-t * 26) if tipo == '/' else .16 * np.exp(-t * 28)) + (.05 * np.sin(2 * np.pi * 5.2 * t) * np.clip(t - .35, 0, 1)))
def caja_parlante(semilla, brillo=0.):
    """Parlante de 12 pulgadas con microfono: corte fuerte sobre 5 kHz y resonancias desparejas, en fase minima."""
    r = np.random.default_rng(semilla); N = 8192; f = np.fft.rfftfreq(N, 1 / SR); lf = np.log2(np.maximum(f, 20))
    rug = np.interp(lf, np.linspace(4, 14.5, 60), np.convolve(r.normal(0, 3.4, 62), [.25, .5, .25], 'valid')) * np.clip((lf - 8) / 2, .25, 1)
    db = 20 * np.log10(junta(pa(82, 2), pb(4900 + 500 * brillo, 5), camp(120, 1.7, 5), camp(420, 1.2, -4.5), camp(1500, 1.5, 2), camp(2900, 1.5, 6.5 + brillo))(f) + 1e-6) + rug
    L = np.maximum(db, -80) / 20 * np.log(10); c = np.fft.irfft(L, N); c[1:N // 2] *= 2; c[N // 2 + 1:] = 0
    return np.fft.irfft(np.exp(np.fft.rfft(c)), N)[:3000] * np.hanning(6000)[3000:]
def valvulas(x, etapas):
    n = len(x); X = np.fft.rfft(x); u = np.fft.irfft(np.concatenate([X, np.zeros(2 * n + 1 - len(X))]), 4 * n) * 4; F = np.fft.rfftfreq(4 * n, 1 / (4 * SR))
    for g, sesgo, bajo, alto in etapas:
        u = np.tanh(g * u + sesgo) - np.tanh(sesgo); u = np.fft.irfft(np.fft.rfft(u) * pa(bajo, 1)(F) * pb(alto, 1)(F), 4 * n)
    U = np.fft.rfft(u); return np.fft.irfft(U[:n // 2 + 1], n) / 4
def ampli(x, semilla, gana=1., medios=False):
    x = x / (np.percentile(np.abs(x[np.abs(x) > 1e-4]), 97) + 1e-9) if np.abs(x).max() > 1e-4 else x
    x = filtro(x, junta(pa(150 if not medios else 260, 1), camp(850 if not medios else 1100, .9, 7), pb(6500, 1)) if not METAL or medios else junta(pa(230, 1), camp(1050, .9, 9), pb(7000, 1))); gana *= 1.4 if METAL else 1
    y = valvulas(x, [(3.2 * gana, .25, 90, 9000), (4.5 * gana, -.2, 120, 8000), (2.2, .12, 60, 9000)])
    y = conv(y, caja_parlante(semilla, .6 if medios else 0)); return filtro(y, junta(camp(105, 1.6, 3.5), camp(520, 1, -3), camp(2300, 1.4, 2))) if METAL and not medios else y

# ---------------------------------------------------------------- bateria: cada golpe es distinto
def bombo(v=1.):
    t = eje(.42 if not METAL else .2); f0 = 50 * (1 + rng.normal(0, .01)); y = np.sin(2 * np.pi * (f0 * t + 3.4 * (1 - np.exp(-t * 42)))) * np.exp(-t * 10.5) + .3 * np.sin(2 * np.pi * 97 * t) * np.exp(-t * 26)
    c = filtro(rng.standard_normal(len(t)) * np.exp(-t * 190), junta(pa(1500), camp(3600, 1.6, 9), pb(9000))); return corta(v * (np.tanh(1.7 * y) + (.62 if not METAL else 1.25) * v * c / np.abs(c).max()), .04)
def caja(v=1., aro=False):
    t = eje(.5); r = filtro(rng.standard_normal(len(t)), junta(pa(900, 1), pb(5000 + 6500 * v, 2), camp(2200, 1, 3), camp(5200, 1.4, 4))); r /= r.std() * 3.2
    y = sum(a * np.sin(2 * np.pi * (f * (1 + rng.normal(0, .006)) * t + (.9 if f < 200 else .2) * (1 - np.exp(-t * 70))) + rng.random()) * np.exp(-t * d) for f, a, d in ((192, 1, 21), (287, .55, 30), (344, .4, 28), (421, .3, 36), (612, .18, 45)))
    w = .55 * np.exp(-t * 30) + .45 * np.exp(-t * 11); pal = filtro(rng.standard_normal(len(t)) * np.exp(-t * 500), pa(2500)); y = .62 * y + 1.15 * r * w * (.6 + .4 * v) + .5 * pal / np.abs(pal).max()
    if aro: y += .35 * np.sin(2 * np.pi * 905 * t) * np.exp(-t * 34)
    return np.tanh(1.5 * v * y)
def tom(f0, v=1.):
    t = eje(.6); y = sum(a * np.sin(2 * np.pi * (f0 * k * t + 1.1 * k * (1 - np.exp(-t * 26)) * .6)) * np.exp(-t * d) for k, a, d in ((1, 1, 6.5), (1.59, .4, 13), (2.14, .2, 18), (2.65, .12, 24)))
    c = filtro(rng.standard_normal(len(t)) * np.exp(-t * 110), junta(pa(700), pb(6000))); return v * np.tanh(1.5 * (y + .45 * c / np.abs(c).max()))
def platillo(d, tono, lo, hi, cae, ruido=.5, n=220):
    """Cientos de parciales que no son armonicos entre si, como un disco de metal de verdad."""
    t = eje(d); y = np.zeros(len(t)); fs = np.exp(rng.uniform(np.log(lo), np.log(hi), n)) * tono
    for f in fs: y += rng.uniform(.3, 1) * np.exp(-t * cae * (.6 + (f / 6000) ** 1.1) * rng.uniform(.7, 1.4)) * np.sin(2 * np.pi * f * t + rng.random() * 7)
    r = filtro(rng.standard_normal(len(t)), junta(pa(lo * 2.2, 2), pb(12500, 2))) * np.exp(-t * cae * 1.6); y = y / (y.std() + 1e-9) + ruido * r / (r[:4000].std() + 1e-9)
    y = filtro(y, junta(pa(lo, 2), pb(13500, 2))) * np.minimum(1, t / .0015) * np.minimum(1, (d - t) / .05); return y / np.abs(y).max()

def salas(n, seg, cae, sem, corte=6000, pre=.0):
    r = np.random.default_rng(sem); t = eje(min(seg, n / SR)); h = r.standard_normal(len(t)) * np.exp(-t * cae)
    for k in r.integers(150, 2200, 14): h[k] += r.choice([-1, 1]) * 9 * np.exp(-k / 1500)
    p = int(pre * SR); H = np.zeros(n); h = h[:n - p]; H[p:p + len(h)] = h / np.sqrt((h ** 2).sum()); return filtro(H, junta(pa(180), pb(corte, 1)))

def piano(m, d=1.8, v=.8):
    t = eje(d); f = hz(m); y = np.zeros(len(t))
    for h in range(1, 16):
        fh = f * h * np.sqrt(1 + .0004 * h * h)
        if fh > 10000: break
        for de in (-.35, .3): y += np.sin(2 * np.pi * (fh + de) * t + rng.random() * 6) * (.7 * np.exp(-t * (2.2 + .6 * h)) + .3 * np.exp(-t * (.6 + .3 * h))) / h ** (1.35 - .4 * v) * abs(np.sin(h * np.pi / 7.5))
    q = filtro(rng.standard_normal(len(t)) * np.exp(-t * 90), pb(1800)); y += .12 * q / np.abs(q).max(); y *= np.minimum(1, t / .0015); return corta(v * y / np.abs(y).max(), .06)
def cuerdas_arco(ms, d, trem=0., v0=1., v1=1.):
    """Seccion de cuerdas: muchos arcos, cada uno con su vibrato y su propio temblor."""
    t = eje(d); y = np.zeros(len(t))
    for m in ms:
        for _ in range(7):
            vib = .10 * np.sin(2 * np.pi * rng.uniform(4.8, 6.4) * t + rng.random() * 6) + rng.normal(0, .06); fa = np.cumsum(hz(m + vib)) / SR + rng.random()
            a = 1 if not trem else .45 + .55 * np.abs(np.sin(np.pi * trem * rng.uniform(.96, 1.04) * t + rng.random() * 3)); y += (2 * (fa % 1) - 1) * a
    y = filtro(y, junta(pa(150), pb(3000, 1), camp(480, 2, 4), camp(1150, 2, 3), camp(2600, 2, 2))); y += .05 * y.std() * filtro(rng.standard_normal(len(t)), pa(2500))
    return y / (y.std() * 3) * np.linspace(v0, v1, len(t)) * np.minimum(1, t / .12) * np.minimum(1, (d - t) / .12)

# ---------------------------------------------------------------- partituras propias (16 pasos por compas)
# x apagada, numero = quinta abierta a esa distancia, / = se desliza hacia ella, m = cuerdas muertas, . silencio, - sigue
R = {
 'a': ["0 - x x 3 - x 5 - x x 6 5 - 3 x", "0 - x x 3 - x 5 - x 10 - 8 - 7 -", "0 - x x 3 - x 5 - x x 6 5 - 3 x", "0 - x x 12 - . . /10 - 8 - 6 5 3 1"],
 'pre': ["x . x x x . x x 3 - x x x . x x", "x . x x x . x x 5 - x x 6 - 5 -", "x . x x x . x x 8 - x x x . x x", "7 - m m 7 - m m 7 7 7 7 7 7 7 7"],
 'b': ["0 x x 0 x x 7 - x x 8 - 7 - 5 -", "0 x x 0 x x 3 - x x 5 - 3 - 1 -", "0 x x 0 x x 7 - x x 8 - 10 - 12 -", "/15 - 14 - 12 - 10 - 8 7 5 3 1 0 . ."],
 'gal': ["x . x x x . x x x . x x 3 - 5 -", "x . x x x . x x x . x x 8 - 7 -", "x . x x x . x x x . x x 3 - 5 -", "8 - . 8 - . 10 - . 10 - . 11 - 11 -"],
 'roto': ["0 - - - - - . . m m 0 - . . 1 -", "0 - - - - - . . m m 6 - 5 - 1 -", "0 - - - - - . . m m 0 - . . 1 -", "0 - . x x x 1 - . x x x 6 - 5 -"],
 'pesado': ["0 - - x x 1 - - x x 0 - x x 6 -", "5 - - x x 1 - - x x 0 - x x x x", "0 - - x x 1 - - x x 0 - x x 8 -", "7 - - x x 6 - - 5 - 1 - 1 1 1 1"],
 'sube': ["x x x x x x x x x x x x x x x x"] * 4,
 'coro': ["C - - C - - C - x C - - C - C -", "C - - C - - C - x C - - C C C -"] * 2,
 'coro2': ["C - x C - x C - x C - x C - C C", "C - x C - x C - x C - C C C C C"] * 2,
 'golpes': ["0 - - . . . . . . . . . . . . .", ". . . . . . . . . . 1 - - . . .", "0 - - . . . . . . . . . . . . .", ". . . . . . 6 - - . 5 - . 1 1 1"]}
B = {   # bombo, caja, mano, tipo de mano
 'a': ("X..X..X..XX...X.", "....X..o.o..X...", "X.x.X.x.X.x.X.xO", 'hat'), 'pre': ("X.XXX.XXX.XXX.XX", "....X.......X...", "X...X...X...X...", 'ride'),
 'b': ("X..X..XXX..X..XX", "....X..o....X.o.", "X.xxX.xxX.xxX.xO", 'hat'), 'gal': ("X.XXX.XXX.XXX.XX", "....X.......X..o", "X.X.X.X.X.X.X.X.", 'ride'),
 'coro': ("X..X..X.X.X..X..", "....X..o....X...", "X...X...X...X...", 'china'), 'coro2': ("X.XXX.XXX.XXXXXX", "....X.......X...", "X.X.X.X.X.X.X.X.", 'china'),
 'roto': ("X.....X.X.X...X.", "........X.......", "X...X...X...X...", 'ride'), 'pesado': ("X..X..X...X..XXX", "........X......o", "X...X...X...X...", 'china'),
 'sube': ("X...X...X...X...", "................", "................", 'hat'), 'golpes': ("X..x............", "................", "................", 'hat'),
 'nada': ("................",) * 3 + ('hat',)}
R.update({
 'thr1': ["0 x x x 1 - x x 0 x x x 6 5 3 1", "0 x x x 1 - x x 8 - 7 - 6 - 3 -", "0 x x x 1 - x x 0 x x x 6 5 3 1", "0 x x x 10 - 8 - 7 - 6 - 3 - 1 -"],
 'galope': ["x . x x x . x x x . x x 3 - 1 -", "x . x x x . x x x . x x 6 - 5 -", "x . x x x . x x x . x x 3 - 1 -", "8 - x x 7 - x x 6 - x x 3 3 1 1"],
 'thr2': ["0 x 0 x x 3 x x 5 x x 6 - 5 3 -", "0 x 0 x x 3 x x 8 - 7 - 5 - 3 -", "0 x 0 x x 3 x x 5 x x 6 - 5 3 -", "12 - 11 - 8 - 7 - 6 - 5 - 3 - 1 -"],
 'machaca': ["0 . . 0 . . 0 . . . 0 0 . . 1 -", "0 . . 0 . . 0 . . . 0 0 6 - 5 -", "0 . . 0 . . 0 . . . 0 0 . . 1 -", "0 0 . 0 0 . 0 0 . 0 0 . 1 1 1 1"],
 'blast': ["C C C C C C C C C C C C C C C C"] * 4, 'coro3': ["C - - - C - - - C - - - C - C -", "C - - - C - - - C - C - C C C C"] * 2,
 'lento': ["0 - - - - - - - - - - - 1 - - -", "0 - - - - - - - 6 - - - 5 - - -", "0 - - - - - - - - - - - 1 - - -", "8 - - - 7 - - - 1 - - - 1 1 1 1"]})
B.update({
 'thr1': ("X.XXX.XXX.XXX.XX", "....X.......X...", "X...X...X...X...", 'ride'), 'galope': ("X.XXX.XXX.XXXXXX", "....X.......X...", "X...X...X...X...", 'china'),
 'thr2': ("X...X...X...X.X.", "..X...X...X...X.", "X.X.X.X.X.X.X.X.", 'hat'), 'machaca': ("X..X..X...XX..X.", "........X.......", "X...X...X...X...", 'china'),
 'blast': ("X.X.X.X.X.X.X.X.", ".b.b.b.b.b.b.b.b", "X.X.X.X.X.X.X.X.", 'ride'), 'coro3': ("XXXXXXXXXXXXXXXX", "....X.......X...", "X...X...X...X...", 'china'),
 'lento': ("X.....X.....X...", "........X.......", "X...X...X...X...", 'ride')})
REMATES = ["S.SST.TTM.MMF.FF", "SS.SS.TT.TM.MFFF", "S...SSSSTTTTMMFF", "STMFSTMFSSTTMMFF", "S.S.SSTTS.S.MMFF"]
ESC = [0, 2, 3, 5, 7, 8, 10]
def tercera(o):
    if o in (11, 13): return o + 3
    g = ESC.index(o % 12) + 2 if o % 12 in ESC else 2; return (o // 12) * 12 + 12 * (g // 7) + ESC[g % 7]
MEL = [(7, 1.5, 1), (5, .5, 0), (3, 1, 0), (5, 1, 0), (10, 2, 1), (7, 1, 0), (8, .5, 0), (7, .5, 0), (5, 1.5, 1), (2, .5, 0), (5, 1, 0), (7, 1, 0), (8, 1.5, 1), (7, .5, 0), (5, 1, 0), (3, 1, 0),
       (7, 1, 0), (12, 2, 1), (10, 1, 0), (10, 1.5, 0), (7, .5, 0), (3, 1, 0), (7, 1, 0), (8, 1.5, 1), (7, .5, 0), (8, 1, 0), (10, 1, 0), (11, 2, 1), (7, 1, 0), (14, 1, 1)]
LICK = [(None, 2, 0), (12, .25, 0), (10, .25, 0), (7, .5, 1), (5, .25, 0), (7, .25, 0), (3, .5, 0), (None, 4, 0), (None, 2, 0), (7, .25, 0), (10, .25, 0), (12, .5, 1), (15, .25, 0), (12, .25, 0), (10, .5, 0), (12, 2, 1), (None, 2, 0)]

def cancion(nombre, archivo, comp, raiz, plan, coro, vuelta=True, extra=None):
    """plan: lista de (seccion, desplazamiento, guitarras 0..1). comp = muestras por compas."""
    n = comp * len(plan); se = comp / 16; neg = comp / 4 / SR; P = {k: Pista(n) for k in ('g0 g1 g2 g3 bajo kick snare toml tomr hatl hatr crl crr lead lead2 piano arco tic raspa').split()}
    abierta = np.zeros(n); humano = lambda s=.0028: rng.normal(0, s) * SR
    hats = [platillo(.10, rng.uniform(.96, 1.05), 3200, 13000, 42, .9, 90) for _ in range(4)]; semi = [platillo(.5, 1, 2800, 13000, 7, .9, 140) for _ in range(2)]
    rides = [platillo(1.3, rng.uniform(.98, 1.02), 480, 11000, 3.4, .35, 110) for _ in range(2)]; chinas = [platillo(1.1, rng.uniform(.95, 1.06), 520, 11000, 4.2, .8, 160) for _ in range(3)]; crash = [platillo(2.8, q, 330, 12000, 1.5, .7, 240) for q in (1, .86, 1.13)]
    def toca(i, m, pasos, tipo, v=1.):
        d = pasos * se / SR
        for q in range(4):
            if tipo == 'x': y = varia(('x', m, q, d), lambda: sum(a * corta(cuerda(m + s, d * .92, .955, .5, .5, .1, .3), .012) for s, a in ((0, 1), (7, .7))))
            elif tipo == 'm': y = varia(('m', m), lambda: cuerda(m + 7, .05, .80, .5, .9, .1, .9) * .8)
            else: y = varia((tipo, m, q, d), lambda: acorde(m, d, tipo, q), 3)
            P['g%d' % q].pon(y, i + humano(), v * rng.uniform(.92, 1.05))
        if tipo != 'm': P['bajo'].pon(varia(('b', m, tipo, d), lambda: corta(cuerda(m - 12 if m > 41 else m, d * (.85 if tipo == 'x' else .98), .9965, .5, .5, .2, .3), .02), 3), i + humano(.002), v)
        a = int(i) % n; L = int(min(d + .015, .09 if tipo == 'm' else 99) * SR); abierta[a:min(n, a + L)] = 1; abierta[:max(0, a + L - n)] = 1
    for c, (sec, des, g) in enumerate(plan):
        T = c * comp; rit, mano = R.get(sec), B.get(sec, B['nada'])
        if rit and g:
            pp = rit[c % 4].split(); i = 0
            while i < 16:
                k = i + 1
                while k < 16 and pp[k] == '-': k += 1
                p = pp[i]; v = g * (1.08 if i % 4 == 0 else rng.uniform(.88, 1)) * ((.35 + .65 * (c % 4 + i / 16) / 4) if sec == 'sube' else 1)
                if p in 'xm': toca(T + i * se, raiz + des, 1, p, v)
                elif p == 'C': toca(T + i * se, raiz + des, k - i, 'C', v)
                elif p not in '.-': toca(T + i * se, raiz + int(p.strip('/')) + (des if sec == 'gal' else 0), k - i, '/' if p[0] == '/' else 'C', v)
                i = k
        prox = plan[(c + 1) % len(plan)][0]; rem = sec not in ('golpes', 'nada', 'piano') and (prox != sec or c % 4 == 3) and mano is not B['nada']
        rr = REMATES[int(rng.integers(len(REMATES)))]; corte = (8 if prox == sec else 4 if sec != 'sube' else 0) if rem else 16
        for s in range(16):
            i = T + s * se + humano(.0022)
            if s < corte or mano[0][s] != '.' and s % 4 == 0:
                if mano[0][s] != '.': P['kick'].pon(varia('bombo', lambda: bombo(rng.uniform(.9, 1)), 8), i, .6 if mano[0][s] == 'x' else 1)
            if s < corte:
                q = mano[1][s]
                if q == 'X': P['snare'].pon(varia('caja', lambda: caja(rng.uniform(.93, 1), True), 8), i)
                elif q == 'b': P['snare'].pon(varia('cajab', lambda: caja(rng.uniform(.6, .75)), 8), i, .8)
                elif q == 'o': P['snare'].pon(varia('fant', lambda: caja(rng.uniform(.25, .38))), i, .45)
                h = mano[2][s]
                if h != '.':
                    if mano[3] == 'hat': y, vv = (semi[c % 2], .8) if h == 'O' else (hats[int(rng.integers(4))], .85 if h == 'X' else .5)
                    elif mano[3] == 'ride': y, vv = rides[s // 4 % 2], .75
                    else: y, vv = chinas[(s // 4 + c) % 3], .62
                    vv *= rng.uniform(.8, 1.05); P['hatl'].pon(y, i, vv); P['hatr'].pon(y, i + 14, vv * .55)
            else:
                q = rr[s]; v = .62 + .38 * (s - corte) / (16 - corte) + rng.normal(0, .04)
                if q == 'S': P['snare'].pon(caja(min(1, v), s % 4 == 0), i)
                elif q != '.': f, l, r = {'T': (176, 1, .45), 'M': (128, .75, .75), 'F': (88, .45, 1)}[q]; y = tom(f * rng.uniform(.99, 1.01), min(1, v)); P['toml'].pon(y, i, l); P['tomr'].pon(y, i, r)
        if sec == 'sube' and c % 4 >= 2:
            for s in range(0, 16, 2 if c % 4 == 2 else 1): P['snare'].pon(caja(.35 + .5 * (c % 4 - 2 + s / 16) / 2), T + s * se + humano(.002), .7)
        antes = plan[c - 1][0]
        if sec not in ('nada', 'piano', 'golpes', 'sube') and (antes != sec or c % 4 == 0): y = crash[c // 4 % 3]; w = .9 if antes != sec else .7; P['crl'].pon(y, T, w); P['crr'].pon(crash[(c // 4 + 1) % 3], T + 60, w * .8)
        if prox != sec and prox in ('coro', 'coro2', 'pesado', 'b', 'a', 'coro3', 'machaca', 'thr2') and c % 2:                    # raspon de pua antes de la parte fuerte
            t = eje(comp / 2 / SR); fr = 1500 * np.exp(-t * 1.6) + 250; fa = np.cumsum(fr) / SR; y = ((fa % 1) < .12) * rng.uniform(.6, 1.3, len(t)) - .12 + .25 * rng.standard_normal(len(t)); P['raspa'].pon(corta(y * np.linspace(.3, 1, len(t)), .03), T + comp / 2)
    # guitarra principal: cuerda real, estirada con los dedos
    def frase(notas, ini, base, pista, v=1.):
        i = ini; ant = None
        for o, d, estira in notas:
            L = int(d * neg * SR)
            if o is not None:
                t = np.arange(L + 700) / SR; y = cuerda(base + o, len(t) / SR * 1.12 + .05, .9994, .16, .55, .17, .22); s = np.zeros(len(t))
                if estira: s = -2 + 2 * (1 / (1 + np.exp(-(t - .11) * 48)))                             # empuja la cuerda dos semitonos
                elif ant is not None and abs(ant - o) <= 5: s = (ant - o) * np.exp(-t * 95)
                s = s + .28 * np.sin(2 * np.pi * rng.uniform(5.2, 5.9) * t) * np.clip((t - .24) / .25, 0, 1); z = corta(tuerce(y, s)[:len(t)], .016)
                env = np.sqrt(media(z ** 2, .03)) + .02; P[pista].pon(np.minimum(1, t / .003) * z / env * .4, i + humano(.004), v)   # compresor: sostiene la nota
            ant = o; i += L
    for ini in coro: frase(MEL, ini * comp, raiz + 36, 'lead'); frase([(None if o is None else tercera(o), d, e) for o, d, e in MEL], ini * comp + 90, raiz + 36, 'lead2', .8 if nombre == 'asalto2' else .0001)
    if extra: extra(P, comp, se, neg, frase)
    # ------------------------------------------------------------ mezcla
    if abierta.any():
        k = 260; pu = media(abierta, .010); G = [ampli(P['g%d' % q].x, 30 + q, 1. if q < 2 else .75) * pu for q in range(4)]; gi, gd = norma(norma(G[0]) + .75 * norma(G[2])), norma(norma(G[1]) + .75 * norma(G[3]))
        b = P['bajo'].x; b = b / (np.percentile(np.abs(b), 99) + 1e-9); lim = filtro(np.tanh(1.8 * b), junta(pa(40), pb(420, 1))); suc = filtro(np.tanh(7 * filtro(b, pa(200, 1))), junta(pa(300), pb(3200, 2), camp(900, 1.5, 4))); baj = norma(norma(lim) + .45 * norma(suc)) * pu
    else: gi = gd = baj = np.zeros(n)
    esc = np.sqrt(np.mean([q[2] ** 2 for q in plan if q[2]] or [1])); solo = [P[k].x for k in ('lead', 'lead2')]; act = [media((np.abs(s) > 1e-3).astype(float), .02) for s in solo]
    l1 = norma(ampli(solo[0], 51, 1.1, True) * act[0]) if np.abs(solo[0]).max() > .01 else np.zeros(n); l2 = norma(ampli(solo[1], 52, 1.1, True) * act[1]) if np.abs(solo[1]).max() > .01 else np.zeros(n)
    ras = P['raspa'].x; ras = norma(ampli(ras, 33) * media((np.abs(ras) > 1e-6).astype(float), .02)) if ras.any() else ras
    K, S = P['kick'].x, P['snare'].x; TL, TR, HL, HR, CL, CR = (P[k].x for k in ('toml', 'tomr', 'hatl', 'hatr', 'crl', 'crr')); pi_, ar = P['piano'].x, P['arco'].x; tc = P['tic'].x
    paso = 1 - .30 * np.clip(media(np.abs(K), .03) * 4, 0, 1); hueco = 1 - .22 * (np.clip(act[0], 0, 1) if solo[0].any() else 0)
    ret = lambda x, q: np.roll(x, int(q * neg * SR))
    M = []
    for lado, (g, g2, T, H, C, o, sm) in enumerate(((gi, gd, TL, HL, CL, 1, 11), (gd, gi, TR, HR, CR, -1, 12))):
        bat = (.46 if not METAL else .40) * K + .56 * S + .44 * T + .15 * H + .22 * C; cuarto = conv(.18 * K + .85 * S + .6 * T + .12 * H + .22 * C, salas(n, .55, 11, sm, 7500, .004)); bat = bat + .42 * cuarto; bat = .75 * bat + .25 * np.tanh(2.2 * bat)
        gu = (.235 * g + .025 * g2) * paso * hueco; le = .150 * l1 + (.075 + .04 * o) * l2 * (l2 != 0) + .030 * ras
        eco = (.34 * ret(le, .75) + .15 * ret(le, 1.5)) if lado else (.30 * ret(le, .5) + .17 * ret(le, 1.25)); env = .5 * le + .4 * eco + .10 * pi_ + .10 * ar + .10 * tc + .05 * S + .02 * g
        M.append(filtro(bat + gu + .118 * baj * paso + le + .5 * eco + .26 * filtro(pi_ if lado else np.roll(pi_, 40), junta(pa(90), camp(1800, .8, 5))) + .13 * (ar if lado else np.roll(ar, 700)) + .22 * tc + .75 * conv(env, salas(n, 2.4, 2.6, sm + 20, 5000, .025)), junta(pa(34), camp(260, 1.2, -1), camp(720, 1, 2.5), camp(3300, 1, -2.5), camp(10500, .9, 3))))
    M = np.stack(M); niv = np.sqrt(media((M ** 2).mean(0), .25)); ref = np.percentile(niv, 80); M *= (np.maximum(niv, ref * .12) / ref) ** -.18; M *= 1.2 / np.percentile(np.abs(M), 99.6); M = np.tanh(M); M *= .9 / np.abs(M).max()
    if not vuelta: M[:, -int(.12 * SR):] *= np.linspace(1, 0, int(.12 * SR))
    with wave.open(archivo, 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((M.T * 32767).astype('<i2').tobytes())
    print(nombre, round(n / SR, 2), 's, pulso', round(60 / neg, 1), 'volumen', [round(float(np.sqrt((M[:, a:a + comp] ** 2).mean())), 2) for a in range(0, n, comp)], flush=True)

C1, C2, C3 = 90720, 82320, 75600                               # 117, 129 y 140 pulsos
ACO = (0, 3, -2, 5, 0, 3, -4, 7)
def entrada(raiz): return lambda P, comp, se, neg, frase: x_entrada(P, comp, se, neg, raiz)
def x_entrada(P, comp, se, neg, raiz):
    for c, ar in enumerate(((0, 7, 12, 14, 15, 12, 7, 5), (-4, 3, 8, 12, 15, 8, 7, 3), (5, 8, 12, 17, 15, 12, 8, 7), (-5, 2, 7, 11, 14, 11, 7, 11))):
        for k, o in enumerate(ar): P['piano'].pon(piano(raiz + 12 + o, 1.6, .7 + .08 * c * .8), c * comp + k * 2 * se + rng.normal(0, 90), .8)
        P['piano'].pon(filtro(piano(raiz + ar[0], 2, .9), pa(110)), c * comp, .55); P['arco'].pon(cuerdas_arco([raiz + 12 + ar[0], raiz + 19 + ar[0]] + ([raiz + 24 + ar[2]] if c > 1 else []), comp / SR + .1, 0 if c < 2 else 9, .3 + .2 * c, .5 + .25 * c), c * comp)
        if c > 1:
            for s in range(0, 16, 4 if c == 2 else 2): P['toml'].pon(tom(88, .5 + .03 * s), c * comp + s * se, .4); P['tomr'].pon(tom(88, .5 + .03 * s), c * comp + s * se + 30, .4)
            if c == 3:
                for s in range(8, 16): P['snare'].pon(caja(.3 + .08 * (s - 8)), c * comp + s * se, .8)
    y = platillo(2.2, 1, 400, 12000, 1.2, .7, 200)[::-1]; P['crl'].pon(y, 4 * comp - len(y), .8); P['crr'].pon(y, 4 * comp - len(y) - 200, .8)
def x_uno(P, comp, se, neg, frase): frase(LICK, 4 * comp, 38 + 24, 'lead', .8)
def x_dos(P, comp, se, neg, frase): frase([(o if o is None else o, d, e) for o, d, e in LICK], 4 * comp, 40 + 24, 'lead', .8); frase([(None if o is None else tercera(o), d, e) for o, d, e in LICK], 4 * comp + 60, 40 + 24, 'lead2', .7)
def x_tres(P, comp, se, neg, frase):
    for c in range(12):                                        # reloj, corazon, piano grave y cuerdas que tiemblan
        for s in range(0, 16, 4 if c < 4 else 2):
            t = eje(.09); f = 2350 if s % 8 == 0 else 1800; P['tic'].pon((np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 2.71 * t)) * np.exp(-t * 75), c * comp + s * se, .5)
        for s, v in ((0, .9), (3, .6)) if c < 8 else (): P['kick'].pon(bombo(v), c * comp + s * se, .9)
        for s, o in ((0, 0), (6, 1), (12, 0)) if c % 2 == 0 else ((0, 0), (6, 6), (10, 5), (12, 1)): P['piano'].pon(piano(36 + o, 1.6, .95), c * comp + s * se, .8); P['piano'].pon(piano(48 + o, 1.6, .8), c * comp + s * se, .5)
        P['arco'].pon(cuerdas_arco([60, 61 if c % 4 == 3 else 63, 67 + (c % 4 == 2)] + ([72 + c - 6] if c > 5 else []), comp / SR + .1, 11, .5 + .05 * c, .55 + .05 * c), c * comp)
    for c in range(12, 28): P['arco'].pon(cuerdas_arco([60 + (0, 1, 0, 6)[c % 4], 72 + (0, 1, 3, 6)[c % 4]], comp / SR + .1, 11, .9, .9), c * comp, .8)
    temb = [(o, .25, 0) for o in (0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 0, 0, 6, 6, 5, 5, 3, 3, 3, 3, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0)]; frase(temb * 2, 12 * comp, 72, 'lead', .75); frase([(12, 3, 1), (13, 1, 0), (15, 2, 1), (13, 1, 0), (12, 1, 0), (18, 3, 1), (17, 1, 0), (13, 2, 0), (12, 2, 1)], 24 * comp, 60, 'lead')
def remate(raiz):
    def f(P, comp, se, neg, frase): P['arco'].pon(cuerdas_arco([raiz + 12, raiz + 13, raiz + 24], comp / SR, 12, .3, 1.2), 0)
    return f
T = {**{f'entrada_{q}': (C1, q, [('piano', 0, 0)] * 4, (), False, entrada(q)) for q in (31, 33, 36, 38, 40)},   # una entrada por tono
     'asalto1': (C1, 38, [('a', 0, 1)] * 8 + [('pre', 0, 1)] * 4 + [('coro', a, 1) for a in ACO] + [('roto', 0, 1)] * 4, (12,), True, x_uno),
     'asalto2': (C2, 40, [('b', 0, 1)] * 8 + [('gal', 0, 1), ('gal', -4, 1), ('gal', -2, 1), ('gal', 0, 1)] + [('coro2', a, 1) for a in ACO] + [('pesado', 0, 1)] * 4 + [('b', 0, 1)] * 4, (12,), True, x_dos),
     'asalto3': (C3, 36, [('golpes', 0, 1)] * 4 + [('sube', 0, .8)] * 4 + [('roto', 0, 1)] * 4 + [('pesado', 0, 1)] * 8 + [('coro2', a, 1) for a in (0, 1, 3, 1)] + [('gal', 0, 1), ('gal', 1, 1), ('gal', 3, 1), ('gal', 0, 1)], (), True, x_tres),
     'remate2': (C2, 40, [('sube', 0, .9)], (), False, remate(40)), 'remate3': (C3, 36, [('sube', 0, .9)], (), False, remate(36))}
# ---------------------------------------------------------------- metal
def gemelas(frase, notas, ini, base, v=1.):
    frase(notas, ini, base, 'lead', v); frase([(None if o is None else tercera(o), d, e) for o, d, e in notas], ini + 70, base, 'lead2', .85 * v)
def corre(*grupos): return [(o, .25, 0) for g in grupos for o in g]
SUBE = corre((0, 3, 7, 3), (7, 12, 7, 3), (0, 3, 8, 3), (8, 12, 8, 3)); BAJA = corre((14, 12, 11, 8), (12, 11, 8, 7), (11, 8, 7, 5), (8, 7, 5, 3))
CANTO = [(12, 2, 1), (10, 1, 0), (8, 1, 0), (7, 3, 1), (3, 1, 0), (8, 1.5, 0), (10, .5, 0), (12, 2, 1), (11, 2, 1), (14, 2, 1), (15, 2, 1), (14, 1, 0), (12, 1, 0), (10, 1.5, 0), (8, .5, 0), (7, 2, 1), (8, 1, 0), (7, 1, 0), (5, 1, 0), (3, 1, 0), (2, 2, 0), (11, 2, 1)]
SOLO = [(12, 1.5, 1), (15, .5, 0), (14, 1, 0), (12, 1, 0)] + SUBE + [(11, 2, 1), (8, .5, 0), (7, .5, 0), (5, .5, 0), (7, .5, 0)] + BAJA + [(7, 1.5, 1), (12, .5, 0), (15, 2, 1)] + SUBE + [(17, 2, 1), (15, 1, 0), (14, 1, 0)] + BAJA
def y_uno(P, comp, se, neg, frase): gemelas(frase, CANTO, 12 * comp, 60); frase(SOLO, 24 * comp, 60, 'lead')
def y_dos(P, comp, se, neg, frase):
    gemelas(frase, CANTO, 20 * comp, 62); gemelas(frase, SOLO, 32 * comp, 62); frase([(o, d, 0) for o, d in ((12, 4), (15, 4), (8, 4), (12, 4), (10, 4), (14, 4), (13, 4), (17, 4))], 8 * comp, 62, 'lead', .8)
def y_tres(P, comp, se, neg, frase):
    for c in range(28):
        if c < 12:
            for s in range(0, 16, 4): t = eje(.09); P['tic'].pon((np.sin(2 * np.pi * 2100 * t) + .5 * np.sin(2 * np.pi * 5690 * t)) * np.exp(-t * 75), c * comp + s * se, .4)
            if c % 2 == 0:                                      # campana de iglesia
                t = eje(4.); P['piano'].pon(corta(sum(a * np.sin(2 * np.pi * 220 * k * t + k) * np.exp(-t * q) for k, a, q in ((.5, .8, .7), (1, 1, 1), (1.19, .7, 1.3), (1.5, .5, 1.6), (2, .6, 2), (2.74, .3, 3), (3.76, .2, 4))) / 3, .1), c * comp, 1.1)
        P['arco'].pon(cuerdas_arco([57 + (0, 1, 0, 6)[c % 4], 69 + (0, 1, 3, 6)[c % 4]], comp / SR + .1, 11, .8, .9), c * comp)
    frase([(12, 3, 1), (13, 1, 0), (18, 3, 1), (17, 1, 0), (15, 2, 1), (13, 2, 0), (12, 4, 1)] * 2, 12 * comp, 57, 'lead', .85); gemelas(frase, SOLO, 20 * comp, 57)
M1, M2, M3 = 69600, 61520, 80160                                # 152, 172 y 132 pulsos
T.update({'metal1': (M1, 36, [('thr1', 0, 1)] * 8 + [('galope', 0, 1)] * 4 + [('coro3', a, 1) for a in (0, 0, -4, -4, 3, 3, -2, 7)] + [('machaca', 0, 1)] * 4 + [('galope', 0, 1)] * 8, (), True, y_uno),
     'metal2': (M2, 38, [('thr2', 0, 1)] * 8 + [('blast', a, 1) for a in (0, 0, -4, -4, -2, -2, 1, 1)] + [('thr2', 0, 1)] * 4 + [('coro3', a, 1) for a in (0, 0, -4, -4, 3, 3, -2, 7)] + [('machaca', 0, 1)] * 4 + [('thr2', 0, 1)] * 8, (), True, y_dos),
     'metal3': (M3, 33, [('lento', 0, 1)] * 4 + [('machaca', 0, 1)] * 8 + [('thr1', 0, 1)] * 8 + [('blast', a, 1) for a in (0, 0, 1, 1, 3, 3, 1, 1)], (), True, y_tres),
     'remate_metal2': (M2, 38, [('sube', 0, .9)], (), False, remate(38)), 'remate_metal3': (M3, 33, [('sube', 0, .9)], (), False, remate(33))})
# metal4: desempate final. Lo mas pesado: sol grave, quiebre lento aplastante, doble bombo corrido y melodia de cierre a dos guitarras
R.update({
 'aplasta': ["0 - - . 0 . . 0 - - . . 1 - 0 -", "0 - - . 0 . . 0 - - . . 6 - 5 -", "0 - - . 0 . . 0 - - . . 1 - 0 -", "0 0 . 0 0 . 1 1 . 6 - . 5 - 1 -"],
 'tritura': ["x x x x 1 - x x x x 6 - 5 - 1 -", "x x x x 1 - x x x x 8 - 7 - 6 -", "x x x x 1 - x x x x 6 - 5 - 1 -", "13 - 12 - 8 - 7 - 6 - 5 - 1 1 1 1"]})
B.update({'aplasta': ("X..XX..X..XXX.X.", "........X.......", "X...X...X...X...", 'china'), 'tritura': ("XXXXXXXXXXXXXXXX", "....X.......X..o", "X...X...X...X...", 'china')})
def y_cuatro(P, comp, se, neg, frase):
    for c in list(range(4)) + list(range(20, 36)): P['arco'].pon(cuerdas_arco([55 + (0, 1, 0, 6)[c % 4], 67 + (0, 1, 3, 6)[c % 4]], comp / SR + .1, 11, .8, .95), c * comp, .8)
    gemelas(frase, CANTO, 20 * comp, 55); gemelas(frase, SOLO, 28 * comp, 55)
M4 = 65600                                                      # 161 pulsos
T.update({'metal4': (M4, 31, [('aplasta', 0, 1)] * 4 + [('tritura', 0, 1)] * 8 + [('thr1', 0, 1)] * 4 + [('aplasta', 0, 1)] * 4 + [('coro3', a, 1) for a in (0, 0, -4, -4, 3, 3, -2, 1)] + [('blast', a, 1) for a in (0, 0, 1, 1, 3, 3, 6, 5)], (), True, y_cuatro)})
if __name__ == '__main__':
    if len(sys.argv) > 2:
        k = sys.argv[2]; rng = np.random.default_rng(sum(map(ord, k))); METAL = 'metal' in k; cancion(k, f'{sys.argv[1]}/pelea_{k}.wav', *T[k])
    else:
        with ThreadPoolExecutor(3) as e: list(e.map(lambda k: subprocess.run([sys.executable, __file__, sys.argv[1], k]), T))
