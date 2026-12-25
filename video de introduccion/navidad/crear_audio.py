# Música y efectos del video navideño, sintetizados aquí mismo (sin voz y sin grabaciones ajenas).
# Melodía: "We Wish You a Merry Christmas", villancico tradicional inglés de dominio público.
import os, wave
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
SR = 44100
NEGRA = 1 / 3            # 180 pulsos por minuto; un compás de 3/4 dura 1 s justo
DUR = 31.0
rng = np.random.default_rng(12)
NOTAS = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(n):
    return 440 * 2 ** ((NOTAS[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)


def env(n, a, tau):
    t = np.arange(n) / SR
    return np.minimum(1, t / a) * np.exp(-t / tau)


def campana(f, d=1.6, v=1.0):
    n = int(d * SR); t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t + 1.4 * np.exp(-t / .12) * np.sin(2 * np.pi * f * 3.51 * t)) * np.exp(-t / .55)
    s += .32 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t / .35) + .16 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t / .08)
    return s * np.minimum(1, t / .002) * v


def cuerda(f, d, v=1.0):
    n = int(d * SR); t = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * f * k * t + k) / k ** 1.7 for k in range(1, 7))
    return s * env(n, .006, .16) * v


def bajo(f, d=.5, v=1.0):
    n = int(d * SR); t = np.arange(n) / SR
    return (np.sin(2 * np.pi * f * t) + .35 * np.sin(4 * np.pi * f * t) + .12 * np.sin(6 * np.pi * f * t)) * env(n, .006, .24) * v


def colchon(f, d, v=1.0):
    n = int(d * SR); t = np.arange(n) / SR
    e = np.minimum(1, t / .18) * np.minimum(1, (d - t) / .22)
    s = sum(np.sin(2 * np.pi * f * k * (1 + df) * t) / k ** 2 for k in (1, 2, 3) for df in (-.0016, .0016))
    return s * np.clip(e, 0, 1) * v


def paso_alto(x, f):
    X = np.fft.rfft(x); w = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X / (1 + (f / np.maximum(w, 1)) ** 4), len(x))


def cascabel(v=1.0):
    n = int(.16 * SR); t = np.arange(n) / SR
    s = paso_alto(rng.standard_normal(n), 6500) * .5
    for f in (5230, 6410, 7350, 8620, 9870):
        s += .22 * np.sin(2 * np.pi * f * t + rng.random() * 6)
    return s * env(n, .003, .038) * v


class Pista:
    def __init__(self, d=DUR):
        self.x = np.zeros((int(d * SR), 2))

    def pon(self, t, s, pan=0.0, v=1.0):
        i = int(t * SR)
        if i < 0 or i >= len(self.x):
            return
        s = s[:len(self.x) - i] * v
        self.x[i:i + len(s), 0] += s * np.cos((pan + 1) * np.pi / 4)
        self.x[i:i + len(s), 1] += s * np.sin((pan + 1) * np.pi / 4)


def sala(x, seg=1.5, mez=.2):
    n = int(seg * SR); t = np.arange(n) / SR
    out = x.copy(); N = len(x) + n; m = 1 << int(np.ceil(np.log2(N)))
    for c in (0, 1):
        ir = rng.standard_normal(n) * np.exp(-t / (seg / 4.5)); ir[:int(.012 * SR)] = 0
        ir /= np.sqrt((ir ** 2).sum())
        out[:, c] += mez * np.fft.irfft(np.fft.rfft(x[:, c], m) * np.fft.rfft(ir, m), m)[:len(x)]
    return out


def guarda(nombre, x, pico=.89):
    x = np.tanh(x / np.abs(x).max() * 1.25); x = x / np.abs(x).max() * pico
    with wave.open(os.path.join(ROOT, "assets", "audio", nombre), "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


# (nota, negras)
A = "D4 1|G4 1 G4 .5 A4 .5 G4 .5 F#4 .5|E4 1 E4 1 E4 1|A4 1 A4 .5 B4 .5 A4 .5 G4 .5|F#4 1 D4 1 D4 1|B4 1 B4 .5 C5 .5 B4 .5 A4 .5|G4 1 E4 1 D4 .5 D4 .5|E4 1 A4 1 F#4 1|G4 2"
B = "D4 1|G4 1 G4 1 G4 1|F#4 2 F#4 1|G4 1 F#4 1 E4 1|D4 2 A4 1|B4 1 A4 1 G4 1|D5 1 D4 1 D4 .5 D4 .5|E4 1 A4 1 F#4 1|G4 2"
AC_A = ["G", "C", "A", "D", "B", "Em", "CD", "G"]
AC_B = ["G", "D", "Em", "D", "G", "G", "CD", "G"]
TRI = {"G": ("G2", ["B3", "D4", "G4"]), "C": ("C3", ["C4", "E4", "G4"]), "A": ("A2", ["C#4", "E4", "G4"]), "D": ("D3", ["C4", "D4", "F#4"]),
       "B": ("B2", ["B3", "D#4", "A4"]), "Em": ("E2", ["B3", "E4", "G4"])}


def notas(txt):
    out = []
    for comp in txt.split("|"):
        p = comp.split()
        out += [(p[i], float(p[i + 1])) for i in range(0, len(p), 2)]
    return out


def octava(n, k):
    return n[:-1] + str(int(n[-1]) + k)


def musica():
    mel, arm, per = Pista(), Pista(), Pista()

    def seccion(t0, txt, ac, brillo):
        t = t0 - NEGRA                            # anacrusa
        for i, (n, d) in enumerate(notas(txt)):
            hum = .92 + .08 * ((i * 7) % 5) / 4
            mel.pon(t, campana(hz(octava(n, 1)), 1.5), -.12, .34 * hum)
            if brillo >= 1:
                mel.pon(t, cuerda(hz(n), .5), .2, .20)
            if brillo >= 2:
                mel.pon(t + .004, campana(hz(octava(n, 2)), 1.0), .35, .10)
            t += d * NEGRA
        for b, a in enumerate(ac):
            partes = [("C", 0, 1), ("D", 1, 2)] if a == "CD" else [(a, 0, 3)]
            for nom, p0, largo in partes:
                r, tri = TRI[nom]
                arm.pon(t0 + b + p0 * NEGRA, bajo(hz(r)), 0, .50)
                for q in range(p0, p0 + largo):
                    if q > p0 or largo == 1:
                        for k, n in enumerate(tri):
                            arm.pon(t0 + b + q * NEGRA, cuerda(hz(n), .32), -.35 + .35 * k, .13)
                for k, n in enumerate(tri):
                    arm.pon(t0 + b + p0 * NEGRA, colchon(hz(n), largo * NEGRA + .1), -.5 + .5 * k, .028 + .014 * brillo)
            if brillo >= 2:                       # contracanto en corcheas
                tri = TRI["C" if a == "CD" else a][1]
                for q in range(6):
                    mel.pon(t0 + b + q * NEGRA / 2, campana(hz(octava(tri[(0, 1, 2, 1, 2, 1)[q]], 2)), .5), .55 * (-1) ** q, .045)

    # introducción: cascabeles y caja de música suave
    for i, n in enumerate(["G5", "D5", "B4", "D5", "G5", "B5", "A5", "D5", "F#5"]):
        mel.pon(i * NEGRA, campana(hz(n), 1.4), -.3 + .3 * (i % 3), .15 + .012 * i)
    for b, n in enumerate(["G2", "G2", "D3"]):
        arm.pon(b, bajo(hz(n), .7), 0, .22)
    seccion(3, A, AC_A, 1)
    seccion(11, B, AC_B, 0)
    seccion(19, A, AC_A, 2)
    # cierre
    for i, n in enumerate(["G4", "B4", "D5", "G5", "B5", "D6", "G6"]):
        mel.pon(27 + i * .055, campana(hz(n), 3.2), -.6 + .2 * i, .26)
    for n in ("G2", "D3", "G3"):
        arm.pon(27, bajo(hz(n), 1.6), 0, .36)
    for k, n in enumerate(["B3", "D4", "G4"]):
        arm.pon(27, colchon(hz(n), 3.0), -.5 + .5 * k, .07)
    for i, n in enumerate(["D6", "B5", "G5", "D6", "G6"]):
        mel.pon(28 + i * NEGRA / 2, campana(hz(n), 1.8), .3, .11)
    # cascabeles y golpes suaves
    for q in range(27 * 3 + 1):
        t = q * NEGRA
        f = 1.0 if q % 3 == 0 else .6
        g = .10 if t < 3 else .13 if t < 19 else .17
        per.pon(t, cascabel(), .3, g * f)
        if t >= 3:
            per.pon(t + NEGRA / 2, cascabel(), .3, g * .42)
    n = int(.16 * SR); tt = np.arange(n) / SR
    bombo = np.sin(2 * np.pi * (52 * tt + 26 * (1 - np.exp(-tt * 32)) / 32 * 2)) * np.exp(-tt / .055)
    for b in list(range(3, 11)) + list(range(19, 28)):
        per.pon(b, bombo, 0, .5)
    x = sala(mel.x, 1.9, .30) + sala(arm.x, 1.2, .14) + sala(per.x, .8, .10)
    fin = np.ones(len(x)); c = int(1.6 * SR); fin[-c:] = np.linspace(1, 0, c) ** 1.4
    guarda("villancico.wav", x * fin[:, None])


def silabas(seg, pal, grave=150):
    """Balbuceo de videojuego: un tono corto por sílaba. No es voz ni habla."""
    p = Pista(seg + .4)
    for i, (t, up) in enumerate(pal):
        n = int(.085 * SR); tt = np.arange(n) / SR
        f = grave * 2 ** (up / 12) * (1 + .05 * np.sin(np.pi * tt / .085))
        fase = 2 * np.pi * np.cumsum(f) / SR
        s = sum(np.sin(fase * k) * np.exp(-((f.mean() * k - fm) / bw) ** 2) for k in range(1, 16)
                for fm, bw in (((620, 200), (1200, 260), (2500, 420)) if i % 2 == 0 else ((420, 160), (1900, 300), (2600, 420))))
        s += .5 * np.sin(fase)
        p.pon(t, s * np.sin(np.pi * tt / .085) ** .7, 0, .3)
    return p.x


def efectos():
    p = Pista(2.6)                                # destello mágico al encender el árbol
    esc = ["G5", "A5", "B5", "D6", "E6", "G6", "A6", "B6", "D7", "G7"]
    for i, n in enumerate(esc):
        p.pon(i * .045, campana(hz(n), 1.4), -.7 + .15 * i, .22)
    for i in range(16):
        p.pon(.35 + i * .07, campana(hz(esc[int(rng.integers(4, 10))]), .7), rng.uniform(-.8, .8), .06)
    guarda("destello.wav", sala(p.x, 1.6, .35), .8)
    n = int(1.0 * SR); t = np.arange(n) / SR       # ráfaga de nieve
    r = np.fft.rfft(rng.standard_normal(n)); w = np.fft.rfftfreq(n, 1 / SR)
    r = np.fft.irfft(r * np.exp(-((np.log(np.maximum(w, 20)) - np.log(1500)) / .95) ** 2), n)
    e = np.sin(np.pi * np.clip(t / .9, 0, 1)) ** 2
    guarda("rafaga.wav", np.stack([r * e * np.linspace(1, .35, n), r * e * np.linspace(.35, 1, n)], 1), .7)
    p = Pista(.5)                                  # cascabeleo corto
    for i in range(5):
        p.pon(i * .06, cascabel(), .2 * (-1) ** i, .8 - .1 * i)
    guarda("cascabeleo.wav", p.x, .7)
    from construir import SILABAS_1, SILABAS_2
    guarda("balbuceo_1.wav", silabas(SILABAS_1[-1][0], SILABAS_1), .7)
    guarda("balbuceo_2.wav", silabas(SILABAS_2[-1][0], SILABAS_2), .7)


if __name__ == "__main__":
    musica()
    efectos()
