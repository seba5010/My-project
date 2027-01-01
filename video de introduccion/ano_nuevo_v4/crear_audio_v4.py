# Audio v4 de 9.0 s (Consenso Antigravity + Codex):
#   0.00 - 0.72 s: pulso inicial + chisporroteo sutil de bengalas + caída del completo
#   0.85, 1.18, 1.50 s: conteo ultrarrápido 3-2-1 + redoble corto 1.45 - 1.78 s
#   1.80 - 3.55 s: fanfarria festiva (explosión en 1.80 s; corcho separado en 2.18 s!)
#   3.60 - 9.00 s: piano eléctrico cálido + cuerdas + campanas sutiles, cola conectada al loop
import os
import wave
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, "assets", "audio")
SR = 44100
DUR = 9.0
rng = np.random.default_rng(2027)
NOTAS = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(n):
    return 440.0 * 2.0 ** ((NOTAS[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12.0)


def env(n, a, tau):
    t = np.arange(n) / SR
    return np.minimum(1.0, t / max(1e-5, a)) * np.exp(-t / tau)


def paso_alto(x, f):
    X = np.fft.rfft(x)
    w = np.fft.rfftfreq(len(x), 1.0 / SR)
    return np.fft.irfft(X / (1.0 + (f / np.maximum(w, 1.0)) ** 4), len(x))


def paso_bajo(x, f):
    X = np.fft.rfft(x)
    w = np.fft.rfftfreq(len(x), 1.0 / SR)
    return np.fft.irfft(X / (1.0 + (w / f) ** 4), len(x))


def campana(f, d=1.1, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t + 0.85 * np.exp(-t / 0.10) * np.sin(2 * np.pi * f * 3.51 * t)) * np.exp(-t / 0.45)
    s += 0.22 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t / 0.26)
    return s * np.minimum(1.0, t / 0.002) * v


def piano_calido(f, d=1.5, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = (
        np.sin(2 * np.pi * f * t) * 0.72
        + np.sin(2 * np.pi * f * 2 * t) * 0.22 * np.exp(-t / 0.55)
        + np.sin(2 * np.pi * f * 3 * t) * 0.08 * np.exp(-t / 0.22)
    )
    s *= (0.94 + 0.06 * np.sin(2 * np.pi * 4.2 * t))
    e = np.minimum(1.0, t / 0.012) * np.exp(-t / max(0.35, d * 0.75))
    return s * e * v


def cuerda_calida(f, d=1.6, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * f * k * (1 + df) * t) / (k ** 2.1) for k in (1, 2, 3) for df in (-0.0022, 0.0022))
    s = paso_bajo(s, 1800.0)
    e = np.minimum(1.0, t / 0.20) * np.minimum(1.0, (d - t) / 0.26)
    return s * np.clip(e, 0.0, 1.0) * v


def bronce_alegre(f, d=0.45, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * f * k * t) / (k ** 1.15) for k in range(1, 7))
    s = paso_bajo(s, f * 5.0)
    return s * np.minimum(1.0, t / 0.012) * np.exp(-t / max(0.10, d * 0.7)) * v


def bajo(f, d=0.38, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t) + 0.30 * np.sin(4 * np.pi * f * t)
    return paso_bajo(s, 520.0) * env(n, 0.006, 0.20) * v


def bombo(v=1.0):
    n = int(0.17 * SR)
    t = np.arange(n) / SR
    return np.sin(2 * np.pi * (55 * t + 38 * (1 - np.exp(-t * 36)) / 36 * 2)) * np.exp(-t / 0.058) * v


def timbal(v=1.0):
    n = int(0.052 * SR)
    t = np.arange(n) / SR
    return (paso_alto(rng.standard_normal(n), 3000) * np.exp(-t / 0.012) + 0.4 * np.sin(2 * np.pi * 1680 * t) * np.exp(-t / 0.009)) * v


class Pista:
    def __init__(self, d=DUR):
        self.x = np.zeros((int(round(d * SR)), 2))

    def pon(self, t, s, pan=0.0, v=1.0):
        i = int(round(t * SR))
        if i < 0 or i >= len(self.x):
            return
        s = s[: len(self.x) - i] * v
        self.x[i : i + len(s), 0] += s * np.cos((pan + 1.0) * np.pi / 4.0)
        self.x[i : i + len(s), 1] += s * np.sin((pan + 1.0) * np.pi / 4.0)


def sala(x, seg=1.4, mez=0.26):
    n = int(seg * SR)
    t = np.arange(n) / SR
    out = x.copy()
    N = len(x) + n
    m = 1 << int(np.ceil(np.log2(N)))
    for c in (0, 1):
        ir = rng.standard_normal(n) * np.exp(-t / (seg / 4.5))
        ir[: int(0.012 * SR)] = 0
        ir /= np.sqrt((ir ** 2).sum())
        out[:, c] += mez * np.fft.irfft(np.fft.rfft(x[:, c], m) * np.fft.rfft(ir, m), m)[: len(x)]
    return out


def guarda(nombre, x, pico=0.86):
    os.makedirs(OUT, exist_ok=True)
    mx = np.abs(x).max()
    if mx > 0:
        x = np.tanh(x / mx * 1.15)
        x = x / np.abs(x).max() * pico
    with wave.open(os.path.join(OUT, nombre), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def musica():
    mel, arm, per = Pista(DUR), Pista(DUR), Pista(DUR)

    # 0.00 - 0.75 s: Pulso cálido inicial que enlaza con el acorde final Cmaj7 -> G4
    mel.pon(0.00, campana(hz("G4"), 0.75), 0.0, 0.24)
    arm.pon(0.00, cuerda_calida(hz("C4"), 0.75), 0.0, 0.05)
    for _ in range(28):
        ti = rng.uniform(0.0, 1.75)
        nc = int(0.018 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(4800, 8800)) * np.exp(-tc / 0.005)
        per.pon(ti, cr, rng.uniform(-0.7, 0.7), rng.uniform(0.05, 0.10))

    # 0.85, 1.18, 1.50 s: Conteo ultrarrápido 3-2-1
    for t_c, nota, nb in ((0.85, "A4", "D3"), (1.18, "B4", "E3"), (1.50, "D5", "G3")):
        mel.pon(t_c, campana(hz(nota), 0.50), 0.0, 0.34)
        arm.pon(t_c, bajo(hz(nb), 0.30), 0.0, 0.34)
        per.pon(t_c, bombo(), 0.0, 0.44)
    for i in range(8):
        tr = 1.45 + i * 0.042
        per.pon(tr, timbal(), -0.3 + 0.6 * (i / 7), 0.14 + 0.03 * i)

    # 1.80 - 3.55 s: Explosión festiva "¡FELIZ AÑO NUEVO!"
    for i, n in enumerate(["C5", "E5", "G5", "C6", "E6"]):
        mel.pon(1.80 + i * 0.032, bronce_alegre(hz(n), 0.72), -0.45 + 0.22 * i, 0.20)
        mel.pon(1.80 + i * 0.032, campana(hz(n), 1.25), -0.35 + 0.18 * i, 0.16)
    for p_t in (1.80, 2.24, 2.68, 3.12):
        per.pon(p_t, bombo(), 0.0, 0.44)
        per.pon(p_t + 0.22, timbal(), 0.24, 0.18)
    for k, n in enumerate(["G3", "B3", "D4", "F4", "A4"]):
        arm.pon(3.05, cuerda_calida(hz(n), 0.85), -0.4 + 0.2 * k, 0.065)

    # 3.60 - 9.00 s: Giro emocional cálido (piano + cuerdas + campanas muy sutiles)
    prog = [
        (3.60, 0.90, "F2", ["A3", "C4", "E4", "G4"], [("A4", 0.00), ("C5", 0.22), ("E5", 0.46), ("G5", 0.68)]),
        (4.50, 0.88, "G2", ["B3", "D4", "E4", "G4"], [("B4", 0.00), ("D5", 0.22), ("G5", 0.46)]),
        (5.38, 0.86, "E2", ["G3", "B3", "D4", "G4"], [("E5", 0.00), ("D5", 0.26), ("B4", 0.50)]),
        (6.24, 0.86, "A2", ["C4", "E4", "G4", "B4"], [("C5", 0.00), ("E5", 0.24), ("A5", 0.48)]),
        (7.10, 0.92, "D2", ["F3", "A3", "C4", "E4"], [("F5", 0.00), ("E5", 0.26), ("D5", 0.52)]),
        # Enlace armónico G7 -> Cmaj7 que prepara el regreso limpio al loop (0.00 s)
        (8.02, 0.98, "G2", ["G3", "B3", "D4", "F4"], [("B4", 0.00), ("D5", 0.26), ("G5", 0.54)]),
    ]
    for t0, dur_c, b_note, pads, notes in prog:
        arm.pon(t0, bajo(hz(b_note), dur_c + 0.25), 0.0, 0.22)
        for k, pn in enumerate(pads):
            arm.pon(t0, cuerda_calida(hz(pn), dur_c + 0.35), -0.45 + 0.25 * k, 0.082)
        for mn, off in notes:
            mel.pon(t0 + off, piano_calido(hz(mn), 1.35), -0.08, 0.34)
            mel.pon(t0 + off, campana(hz(mn), 0.95), 0.24, 0.05)

    x = sala(mel.x, 1.5, 0.26) + sala(arm.x, 1.3, 0.22) + sala(per.x, 0.5, 0.07)
    # Micro-fade de 60 ms únicamente para evitar click digital, manteniendo energía continua para el loop
    fin = np.ones(len(x))
    c = int(0.06 * SR)
    fin[-c:] = np.linspace(1.0, 0.08, c)
    ini = np.ones(len(x))
    ci = int(0.02 * SR)
    ini[:ci] = np.linspace(0.25, 1.0, ci)
    guarda("musica_v4.wav", x * (fin * ini)[:, None], 0.86)


def efectos():
    # completo_caida_boing.wav (1.15 s): silbido descendente 0.00..0.70 + BOING elástico en 0.72 s
    p = Pista(1.15)
    n = int(0.68 * SR)
    t = np.arange(n) / SR
    f_fall = 1220.0 * np.exp(-t * 2.0) + 210.0
    sw = np.sin(2 * np.pi * np.cumsum(f_fall) / SR) * np.sin(np.pi * t / 0.68) ** 0.55
    p.pon(0.02, sw, 0.0, 0.26)
    # BOING elástico en t = 0.72 s
    nb = int(0.36 * SR)
    tb = np.arange(nb) / SR
    f_boing = 185.0 + 360.0 * (1.0 - np.exp(-tb * 14.0)) + 52.0 * np.sin(2 * np.pi * 19.0 * tb) * np.exp(-tb * 7.5)
    boing = np.sin(2 * np.pi * np.cumsum(f_boing) / SR) * np.exp(-tb / 0.14)
    boing += 0.28 * np.sin(2 * np.pi * np.cumsum(f_boing * 2.0) / SR) * np.exp(-tb / 0.08)
    p.pon(0.72, boing, 0.0, 0.78)
    p.pon(0.72, campana(hz("C6"), 0.35), 0.15, 0.16)
    guarda("completo_caida_boing.wav", p.x, 0.80)

    # fuego_drop_v4.wav (1.8 s): limpio y controlado para no saturar la fanfarria
    p = Pista(1.8)
    n = int(0.46 * SR)
    t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (82 * t + 42 * (1 - np.exp(-t * 24)) / 24)) * np.exp(-t / 0.13)
    boom += paso_bajo(rng.standard_normal(n), 260) * np.exp(-t / 0.16) * 0.72
    p.pon(0.0, boom, 0.0, 0.62)
    for _ in range(32):
        ti = 0.04 + rng.uniform(0.0, 1.2)
        nc = int(0.028 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(3800, 7800)) * np.exp(-tc / 0.008)
        p.pon(ti, cr, rng.uniform(-0.8, 0.8), rng.uniform(0.12, 0.30))
    guarda("fuego_drop_v4.wav", sala(p.x, 1.0, 0.22), 0.74)

    # corcho_pop_v4.wav (0.42 s): disparado separado en 2.18 s (cero enmascaramiento)
    p = Pista(0.42)
    n = int(0.072 * SR)
    t = np.arange(n) / SR
    pop = np.sin(2 * np.pi * (245 * t + 580 * (1 - np.exp(-t * 86)) / 86)) * np.exp(-t / 0.015)
    p.pon(0.0, pop, -0.35, 0.86)
    nf = int(0.32 * SR)
    tf = np.arange(nf) / SR
    fizz = paso_alto(rng.standard_normal(nf), 3900) * np.exp(-tf / 0.12) * np.minimum(1.0, tf / 0.014)
    p.pon(0.05, fizz, -0.35, 0.32)
    guarda("corcho_pop_v4.wav", p.x, 0.76)

    # fuego_suave_v4.wav (1.1 s): -4 dB más suave para respetar el piano emotivo
    p = Pista(1.1)
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (96 * t + 26 * (1 - np.exp(-t * 24)) / 24)) * np.exp(-t / 0.08)
    boom += paso_bajo(rng.standard_normal(n), 280) * np.exp(-t / 0.09) * 0.45
    p.pon(0.0, boom, 0.0, 0.36)
    for _ in range(14):
        ti = 0.03 + rng.uniform(0.0, 0.62)
        nc = int(0.022 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(4400, 8200)) * np.exp(-tc / 0.006)
        p.pon(ti, cr, rng.uniform(-0.7, 0.7), rng.uniform(0.08, 0.16))
    guarda("fuego_suave_v4.wav", sala(p.x, 0.8, 0.18), 0.50)

    print("Audio v4 de 9.0s listo en", OUT)


if __name__ == "__main__":
    musica()
    efectos()
