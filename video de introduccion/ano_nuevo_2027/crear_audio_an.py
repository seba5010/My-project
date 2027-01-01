# Música festiva chilena original (15.0 s, 112 BPM, estilo cumbia/fiesta cozy de videojuego) y efectos.
# 100% sintetizada en memoria, libre de derechos.
import os
import wave
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, "assets", "audio")
SR = 44100
BPM = 112.0
BEAT = 60.0 / BPM  # ~0.5357 s por pulso
DUR = 15.0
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


def pasa_banda(x, f0, bw=0.5):
    X = np.fft.rfft(x)
    w = np.fft.rfftfreq(len(x), 1.0 / SR)
    return np.fft.irfft(X * np.exp(-((np.log(np.maximum(w, 20.0)) - np.log(f0)) / bw) ** 2), len(x))


def marimba(f, d=0.45, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.17)
    s += 0.28 * np.sin(2 * np.pi * f * 4.0 * t) * np.exp(-t / 0.05)
    s += 0.12 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / 0.09)
    return s * np.minimum(1.0, t / 0.0025) * v


def bronce_cozy(f, d=0.35, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * f * k * t) / (k ** 1.15) for k in range(1, 7))
    s = paso_bajo(s, f * 5.2)
    e = np.minimum(1.0, t / 0.015) * np.exp(-t / max(0.08, d * 0.65))
    return s * e * v


def campana(f, d=1.1, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t + 0.9 * np.exp(-t / 0.09) * np.sin(2 * np.pi * f * 3.51 * t)) * np.exp(-t / 0.42)
    s += 0.22 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t / 0.24)
    return s * np.minimum(1.0, t / 0.002) * v


def bajo_tumbao(f, d=0.28, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t) + 0.45 * np.sin(4 * np.pi * f * t) + 0.18 * np.sin(6 * np.pi * f * t)
    s = paso_bajo(s, 720.0)
    return s * env(n, 0.005, 0.16) * v


def bombo(v=1.0):
    n = int(0.19 * SR)
    t = np.arange(n) / SR
    return np.sin(2 * np.pi * (54 * t + 42 * (1 - np.exp(-t * 36)) / 36 * 2)) * np.exp(-t / 0.065) * v


def conga(f=215.0, v=1.0):
    n = int(0.13 * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * (f * t + 28 * (1 - np.exp(-t * 42)) / 42)) * np.exp(-t / 0.048)
    s += 0.18 * paso_alto(rng.standard_normal(n), 1800) * np.exp(-t / 0.009)
    return s * v


def guiro_largo(v=1.0):
    n = int(0.16 * SR)
    t = np.arange(n) / SR
    r = pasa_banda(rng.standard_normal(n), 5200.0, 0.42)
    mod = 0.55 + 0.45 * np.sin(2 * np.pi * 68 * t)
    return r * mod * np.sin(np.pi * t / 0.16) ** 0.7 * v


def guiro_corto(v=1.0):
    n = int(0.065 * SR)
    t = np.arange(n) / SR
    r = pasa_banda(rng.standard_normal(n), 5800.0, 0.40)
    return r * np.sin(np.pi * t / 0.065) ** 0.7 * v


def timbal_rim(v=1.0):
    n = int(0.06 * SR)
    t = np.arange(n) / SR
    s = paso_alto(rng.standard_normal(n), 2800) * np.exp(-t / 0.012)
    s += 0.5 * np.sin(2 * np.pi * 1650 * t) * np.exp(-t / 0.009)
    return s * v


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


def sala(x, seg=1.1, mez=0.18):
    n = int(seg * SR)
    t = np.arange(n) / SR
    out = x.copy()
    N = len(x) + n
    m = 1 << int(np.ceil(np.log2(N)))
    for c in (0, 1):
        ir = rng.standard_normal(n) * np.exp(-t / (seg / 4.5))
        ir[: int(0.010 * SR)] = 0
        ir /= np.sqrt((ir ** 2).sum())
        out[:, c] += mez * np.fft.irfft(np.fft.rfft(x[:, c], m) * np.fft.rfft(ir, m), m)[: len(x)]
    return out


def guarda(nombre, x, pico=0.88):
    os.makedirs(OUT, exist_ok=True)
    mx = np.abs(x).max()
    if mx > 0:
        x = np.tanh(x / mx * 1.22)
        x = x / np.abs(x).max() * pico
    with wave.open(os.path.join(OUT, nombre), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def musica():
    mel, arm, per = Pista(DUR), Pista(DUR), Pista(DUR)

    # 0.00 - 1.50 s: Pulso de cuenta regresiva + redoble timbalero ascendente
    for t_c, nota in ((0.00, "C5"), (0.50, "E5"), (1.00, "G5")):
        mel.pon(t_c, campana(hz(nota), 0.55), 0.0, 0.34)
        arm.pon(t_c, bajo_tumbao(hz("C3"), 0.32), 0.0, 0.36)
        per.pon(t_c, bombo(), 0.0, 0.48)
    for i in range(10):
        tr = 1.00 + i * 0.048
        per.pon(tr, timbal_rim(), -0.35 + 0.7 * (i / 9), 0.14 + 0.032 * i)

    # 1.50 s: Fanfarria brillante de Año Nuevo (estallido ¡2027!)
    for i, n in enumerate(["C5", "E5", "G5", "C6", "E6"]):
        mel.pon(1.50 + i * 0.032, bronce_cozy(hz(n), 0.55), -0.4 + 0.2 * i, 0.24)
        mel.pon(1.50 + i * 0.032, campana(hz(n), 1.1), -0.4 + 0.2 * i, 0.16)

    # Progresión cumbiera festiva: C - G - Am - F - C - G - C (1 compás = 2 pulsos = ~1.07 s)
    # Arranca en t0 = 1.50 s y llena hasta ~13.9 s (23 pulsos)
    compases = [
        ("C",  ["C3", "E3", "G3"], ["C4", "E4", "G4"]),
        ("C",  ["C3", "E3", "G3"], ["C4", "E4", "G4"]),
        ("G",  ["G2", "B2", "D3"], ["B3", "D4", "G4"]),
        ("G",  ["G2", "B2", "D3"], ["B3", "D4", "G4"]),
        ("Am", ["A2", "C3", "E3"], ["C4", "E4", "A4"]),
        ("F",  ["F2", "A2", "C3"], ["C4", "F4", "A4"]),
        ("C",  ["C3", "E3", "G3"], ["C4", "E4", "G4"]),
        ("G",  ["G2", "B2", "D3"], ["B3", "D4", "G4"]),
        ("C",  ["C3", "E3", "G3"], ["C4", "E4", "G4"]),
        ("F",  ["F2", "A2", "C3"], ["C4", "F4", "A4"]),
        ("G",  ["G2", "B2", "D3"], ["B3", "D4", "G4"]),
        ("C",  ["C3", "E3", "G3"], ["C4", "E4", "G4"]),
    ]

    # Melodía original pegajosa de fiesta chilena (en corcheas y síncopas de cumbia)
    riff_a = [
        (0.0, "G5", 0.5), (0.5, "E5", 0.5), (1.0, "G5", 0.5), (1.5, "C6", 0.75),
        (2.5, "A5", 0.5), (3.0, "G5", 0.5), (3.5, "E5", 0.5), (4.0, "D5", 0.75),
        (5.0, "D5", 0.5), (5.5, "F5", 0.5), (6.0, "A5", 0.5), (6.5, "G5", 0.75),
        (7.5, "F5", 0.5), (8.0, "E5", 0.5), (8.5, "D5", 0.5), (9.0, "C5", 1.0),
    ]
    riff_b = [
        (0.0, "C6", 0.5), (0.5, "C6", 0.5), (1.0, "B5", 0.5), (1.5, "A5", 0.5),
        (2.0, "G5", 0.75), (3.0, "E5", 0.5), (3.5, "G5", 0.5), (4.0, "A5", 0.75),
        (5.0, "G5", 0.5), (5.5, "F5", 0.5), (6.0, "E5", 0.5), (6.5, "D5", 0.5),
        (7.0, "G5", 0.5), (7.5, "A5", 0.5), (8.0, "B5", 0.5), (8.5, "C6", 1.2),
    ]

    t_start = 1.50
    for idx, (_nom, b_tri, _ac) in enumerate(compases):
        tc = t_start + idx * (2.0 * BEAT)
        if tc >= 14.0:
            break
        # Bajo tumbao cumbiero (1, 1.5, 2.5 -> tónica, quinta, tercera/octava)
        arm.pon(tc + 0.0 * BEAT, bajo_tumbao(hz(b_tri[0]), 0.30), 0.0, 0.52)
        arm.pon(tc + 0.75 * BEAT, bajo_tumbao(hz(b_tri[1]), 0.24), 0.0, 0.36)
        arm.pon(tc + 1.0 * BEAT, bajo_tumbao(hz(b_tri[2]), 0.28), 0.0, 0.44)
        arm.pon(tc + 1.75 * BEAT, bajo_tumbao(hz(b_tri[1]), 0.22), 0.0, 0.32)

        # Guitarra/teclado en contratiempo típico de cumbia (pulso + 0.5)
        for q in (0.5, 1.5):
            tq = tc + q * BEAT
            if tq < 13.9:
                for k, nn in enumerate(_ac):
                    arm.pon(tq, marimba(hz(nn), 0.16), -0.45 + 0.45 * k, 0.11)

        # Percusión: bombo, güiro "ch-ch-cha", conga y rimshot
        for p_off in (0.0, 1.0):
            tp = tc + p_off * BEAT
            if tp >= 13.9:
                break
            per.pon(tp, bombo(), 0.0, 0.50 if p_off == 0.0 else 0.42)
            per.pon(tp, guiro_largo(), 0.38, 0.20)
            per.pon(tp + 0.50 * BEAT, guiro_corto(), 0.38, 0.16)
            per.pon(tp + 0.75 * BEAT, guiro_corto(), 0.38, 0.19)
            per.pon(tp + 0.50 * BEAT, conga(210.0 if p_off == 0.0 else 265.0), -0.32, 0.26)
            if p_off == 1.0:
                per.pon(tp, timbal_rim(), 0.18, 0.18)

    # Melodía principal (vuelta 1: marimba cálida; vuelta 2 desde ~7.0s: marimba + bronces alegres en todos)
    t_mel = t_start + 0.5 * BEAT
    for vuelta, (off_b, riff, con_bronce) in enumerate(((0.0, riff_a, False), (10.0, riff_b, True), (19.0, riff_a[:8], True))):
        for beat_i, nota, dur_b in riff:
            tm = t_mel + (off_b + beat_i) * BEAT
            if tm >= 13.8:
                break
            mel.pon(tm, marimba(hz(nota), max(0.24, dur_b * BEAT * 0.95)), -0.14, 0.34)
            if con_bronce:
                mel.pon(tm, bronce_cozy(hz(nota), max(0.22, dur_b * BEAT * 0.80)), 0.18, 0.19)
            if tm >= 8.8:
                mel.pon(tm + 0.004, campana(hz(nota), 0.55), 0.32, 0.10)

    # Remate final festivo (13.80 - 15.00 s)
    for i, n in enumerate(["C4", "E4", "G4", "C5", "E5", "G5", "C6"]):
        mel.pon(13.80 + i * 0.04, bronce_cozy(hz(n), 1.1), -0.5 + 0.16 * i, 0.20)
        mel.pon(13.80 + i * 0.04, campana(hz(n), 1.2), -0.5 + 0.16 * i, 0.16)
    arm.pon(13.80, bajo_tumbao(hz("C3"), 1.0), 0.0, 0.45)
    per.pon(13.80, bombo(), 0.0, 0.54)
    per.pon(13.80, guiro_largo(), 0.35, 0.24)

    x = sala(mel.x, 1.0, 0.20) + sala(arm.x, 0.7, 0.10) + sala(per.x, 0.45, 0.06)
    fin = np.ones(len(x))
    c = int(0.55 * SR)
    fin[-c:] = np.linspace(1.0, 0.0, c) ** 1.3
    guarda("musica_an.wav", x * fin[:, None], 0.90)


def silabas_suaves(dur, pal, grave=220):
    """Balbuceo dulce y sutil de videojuego (no compite con la cumbia)."""
    p = Pista(dur)
    for i, (t, up) in enumerate(pal):
        n = int(0.068 * SR)
        tt = np.arange(n) / SR
        f = grave * 2.0 ** (up / 12.0) * (1.0 + 0.04 * np.sin(np.pi * tt / 0.068))
        fase = 2 * np.pi * np.cumsum(f) / SR
        s = (
            np.sin(fase) * 0.70
            + np.sin(2 * fase) * 0.28
            + np.sin(3 * fase) * 0.10
        )
        e = np.sin(np.pi * tt / 0.068) ** 0.85
        p.pon(t, s * e, 0.0, 0.26)
    return p.x


def efectos():
    # cuenta_tick.wav (1.55 s): ticks en 0.00, 0.50, 1.00 + silbido ascendente 1.05 - 1.48
    p = Pista(1.55)
    for t_c, f in ((0.00, 523.25), (0.50, 659.25), (1.00, 783.99)):
        n = int(0.12 * SR)
        t = np.arange(n) / SR
        g = (np.sin(2 * np.pi * f * t) + 0.30 * np.sin(4 * np.pi * f * t)) * np.exp(-t / 0.036)
        p.pon(t_c, g, 0.0, 0.62)
    n = int(0.43 * SR)
    t = np.arange(n) / SR
    f_sw = 460.0 + 1900.0 * (t / 0.43) ** 1.5
    sw = np.sin(2 * np.pi * np.cumsum(f_sw) / SR) * (np.sin(np.pi * t / 0.43) ** 0.65)
    ru = paso_alto(rng.standard_normal(n), 3200) * 0.28 * np.linspace(0.2, 1.0, n)
    p.pon(1.05, sw * 0.32 + ru * 0.24, 0.0, 0.72)
    guarda("cuenta_tick.wav", p.x, 0.78)

    # fuego_boom.wav (2.0 s)
    p = Pista(2.0)
    n = int(0.50 * SR)
    t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (86 * t + 44 * (1 - np.exp(-t * 24)) / 24)) * np.exp(-t / 0.13)
    boom += paso_bajo(rng.standard_normal(n), 280) * np.exp(-t / 0.16) * 0.75
    p.pon(0.0, boom, 0.0, 0.72)
    for _ in range(38):
        ti = 0.04 + rng.uniform(0.0, 1.15)
        nc = int(0.032 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(3600, 7600)) * np.exp(-tc / 0.008)
        p.pon(ti, cr, rng.uniform(-0.8, 0.8), rng.uniform(0.16, 0.40))
    for i, note in enumerate(["C6", "E6", "G6", "B6", "D7", "G7"]):
        p.pon(0.06 + i * 0.05, campana(hz(note), 0.9), -0.6 + 0.24 * i, 0.12)
    guarda("fuego_boom.wav", sala(p.x, 1.1, 0.22), 0.80)

    # fuego_corto.wav (1.2 s)
    p = Pista(1.2)
    n = int(0.28 * SR)
    t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (102 * t + 34 * (1 - np.exp(-t * 24)) / 24)) * np.exp(-t / 0.085)
    boom += paso_bajo(rng.standard_normal(n), 320) * np.exp(-t / 0.095) * 0.62
    p.pon(0.0, boom, 0.0, 0.62)
    for _ in range(20):
        ti = 0.03 + rng.uniform(0.0, 0.68)
        nc = int(0.025 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(4200, 8200)) * np.exp(-tc / 0.007)
        p.pon(ti, cr, rng.uniform(-0.7, 0.7), rng.uniform(0.15, 0.34))
    guarda("fuego_corto.wav", sala(p.x, 0.8, 0.18), 0.70)

    # destello_wipe.wav (0.35 s): destello corto y luminoso para la transición radial
    p = Pista(0.35)
    for i, note in enumerate(["G5", "B5", "D6", "G6", "B6"]):
        p.pon(i * 0.036, campana(hz(note), 0.26), -0.5 + 0.25 * i, 0.28)
    guarda("destello_wipe.wav", p.x, 0.68)

    # Balbuceos dulces sincronizados con saludo.html
    SILABAS_1 = [
        (0.00, 0), (0.11, 2), (0.22, 4), (0.34, 3), (0.46, 5),
        (0.58, 4), (0.72, 7), (0.84, 5), (0.98, 7),
    ]
    SILABAS_2 = [
        (0.00, 2), (0.10, 4), (0.21, 3), (0.32, 5), (0.44, 7),
        (0.56, 6), (0.68, 4), (0.80, 3), (0.92, 5), (1.04, 7),
        (1.16, 6), (1.28, 8), (1.40, 7), (1.52, 9),
    ]
    guarda("balbuceo_an1.wav", silabas_suaves(1.20, SILABAS_1), 0.62)
    guarda("balbuceo_an2.wav", silabas_suaves(1.65, SILABAS_2), 0.62)
    print("Audio cumbiero Año Nuevo 2027 listo en", OUT)


if __name__ == "__main__":
    musica()
    efectos()
