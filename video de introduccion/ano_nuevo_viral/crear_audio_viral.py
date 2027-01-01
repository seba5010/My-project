# Arco de audio viral de 11.0 s (refactorizado 1 a 1 del ganador #1 @sillycatlovers1_):
#   0.00 - 3.00 s: Conteo enérgico 4-3-2-1 + redoble ascendente + chisporroteo de bengalas
#   3.00 - 5.20 s: Explosión festiva "¡FELIZ AÑO NUEVO!" (fanfarria + ritmo corto)
#   5.20 - 11.00 s: Giro emocional cálido (piano eléctrico + cuerdas + campanas sutiles) -> loop limpio
import os
import wave
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, "assets", "audio")
SR = 44100
DUR = 11.0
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


def campana(f, d=1.2, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t + 0.85 * np.exp(-t / 0.10) * np.sin(2 * np.pi * f * 3.51 * t)) * np.exp(-t / 0.48)
    s += 0.24 * np.sin(2 * np.pi * f * 2 * t) * np.exp(-t / 0.28)
    return s * np.minimum(1.0, t / 0.002) * v


def piano_calido(f, d=1.6, v=1.0):
    """Piano eléctrico cálido/nostálgico estilo Lo-Fi emocional."""
    n = int(d * SR)
    t = np.arange(n) / SR
    s = (
        np.sin(2 * np.pi * f * t) * 0.72
        + np.sin(2 * np.pi * f * 2 * t) * 0.22 * np.exp(-t / 0.55)
        + np.sin(2 * np.pi * f * 3 * t) * 0.08 * np.exp(-t / 0.22)
    )
    # Ligero trémolo dulce
    s *= (0.94 + 0.06 * np.sin(2 * np.pi * 4.2 * t))
    e = np.minimum(1.0, t / 0.012) * np.exp(-t / max(0.35, d * 0.75))
    return s * e * v


def cuerda_calida(f, d=1.8, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * f * k * (1 + df) * t) / (k ** 2.1) for k in (1, 2, 3) for df in (-0.0022, 0.0022))
    s = paso_bajo(s, 1800.0)
    e = np.minimum(1.0, t / 0.22) * np.minimum(1.0, (d - t) / 0.30)
    return s * np.clip(e, 0.0, 1.0) * v


def bronce_alegre(f, d=0.45, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = sum(np.sin(2 * np.pi * f * k * t) / (k ** 1.15) for k in range(1, 7))
    s = paso_bajo(s, f * 5.0)
    return s * np.minimum(1.0, t / 0.012) * np.exp(-t / max(0.10, d * 0.7)) * v


def bajo(f, d=0.40, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    s = np.sin(2 * np.pi * f * t) + 0.32 * np.sin(4 * np.pi * f * t)
    return paso_bajo(s, 520.0) * env(n, 0.006, 0.20) * v


def bombo(v=1.0):
    n = int(0.18 * SR)
    t = np.arange(n) / SR
    return np.sin(2 * np.pi * (55 * t + 38 * (1 - np.exp(-t * 36)) / 36 * 2)) * np.exp(-t / 0.06) * v


def timbal(v=1.0):
    n = int(0.055 * SR)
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


def sala(x, seg=1.6, mez=0.28):
    n = int(seg * SR)
    t = np.arange(n) / SR
    out = x.copy()
    N = len(x) + n
    m = 1 << int(np.ceil(np.log2(N)))
    for c in (0, 1):
        ir = rng.standard_normal(n) * np.exp(-t / (seg / 4.5))
        ir[: int(0.014 * SR)] = 0
        ir /= np.sqrt((ir ** 2).sum())
        out[:, c] += mez * np.fft.irfft(np.fft.rfft(x[:, c], m) * np.fft.rfft(ir, m), m)[: len(x)]
    return out


def guarda(nombre, x, pico=0.88):
    os.makedirs(OUT, exist_ok=True)
    mx = np.abs(x).max()
    if mx > 0:
        x = np.tanh(x / mx * 1.18)
        x = x / np.abs(x).max() * pico
    with wave.open(os.path.join(OUT, nombre), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def musica():
    mel, arm, per = Pista(DUR), Pista(DUR), Pista(DUR)

    # --- ACTO 1: 0.00 - 3.00 s (Conteo 4-3-2-1 + chisporroteo suave de bengalas) ---
    for t_c, nota, nb in ((0.00, "G4", "C3"), (0.70, "A4", "D3"), (1.40, "B4", "E3"), (2.15, "D5", "G3")):
        mel.pon(t_c, campana(hz(nota), 0.72), 0.0, 0.36)
        arm.pon(t_c, bajo(hz(nb), 0.45), 0.0, 0.34)
        per.pon(t_c, bombo(), 0.0, 0.46)
    # Redoble ascendente previo al drop 3.00
    for i in range(12):
        tr = 2.20 + i * 0.062
        per.pon(tr, timbal(), -0.35 + 0.7 * (i / 11), 0.14 + 0.028 * i)
    # Chisporroteo suave de bengalas (0.00 - 3.00 s)
    for _ in range(45):
        ti = rng.uniform(0.0, 2.95)
        nc = int(0.020 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(4600, 8800)) * np.exp(-tc / 0.005)
        per.pon(ti, cr, rng.uniform(-0.7, 0.7), rng.uniform(0.06, 0.13))

    # --- ACTO 2: 3.00 - 5.20 s (Explosión festiva ¡FELIZ AÑO NUEVO!) ---
    for i, n in enumerate(["C5", "E5", "G5", "C6", "E6", "G6"]):
        mel.pon(3.00 + i * 0.036, bronce_alegre(hz(n), 0.85), -0.5 + 0.2 * i, 0.22)
        mel.pon(3.00 + i * 0.036, campana(hz(n), 1.4), -0.4 + 0.16 * i, 0.18)
    for p_t in (3.00, 3.55, 4.10, 4.65):
        per.pon(p_t, bombo(), 0.0, 0.48)
        per.pon(p_t + 0.275, timbal(), 0.25, 0.20)
    # Acorde luminoso puente hacia el giro emocional
    for k, n in enumerate(["G3", "B3", "D4", "F4", "A4"]):
        arm.pon(4.55, cuerda_calida(hz(n), 1.1), -0.4 + 0.2 * k, 0.07)

    # --- ACTO 3: 5.20 - 11.00 s (Giro emocional cálido — piano + cuerdas + campanas sutiles) ---
    prog = [
        (5.20, 0.85, "F2", ["A3", "C4", "E4", "G4"], [("A4", 0.00), ("C5", 0.22), ("E5", 0.44), ("G5", 0.64)]),
        (6.05, 0.82, "G2", ["B3", "D4", "E4", "G4"], [("B4", 0.00), ("D5", 0.20), ("G5", 0.44)]),
        (6.87, 0.82, "E2", ["G3", "B3", "D4", "G4"], [("E5", 0.00), ("D5", 0.28), ("B4", 0.52)]),
        (7.69, 0.82, "A2", ["C4", "E4", "G4", "B4"], [("C5", 0.00), ("E5", 0.24), ("A5", 0.48)]),
        (8.51, 0.78, "D2", ["F3", "A3", "C4", "E4"], [("F5", 0.00), ("E5", 0.24), ("C5", 0.48)]),
        (9.29, 0.74, "G2", ["F3", "B3", "D4", "G4"], [("D5", 0.00), ("B4", 0.22), ("G4", 0.44)]),
        (10.03, 0.97, "C3", ["E3", "G3", "B3", "D4", "G4"], [("E5", 0.00), ("G5", 0.14), ("C6", 0.30)]),
    ]
    for t0, dur_c, b_note, pads, notes in prog:
        arm.pon(t0, bajo(hz(b_note), dur_c + 0.35), 0.0, 0.24)
        for k, pn in enumerate(pads):
            arm.pon(t0, cuerda_calida(hz(pn), dur_c + 0.45), -0.5 + 0.25 * k, 0.085)
        for mn, off in notes:
            mel.pon(t0 + off, piano_calido(hz(mn), 1.45), -0.10, 0.34)
            mel.pon(t0 + off, campana(hz(mn), 1.1), 0.25, 0.055)

    x = sala(mel.x, 1.8, 0.30) + sala(arm.x, 1.6, 0.26) + sala(per.x, 0.6, 0.08)
    fin = np.ones(len(x))
    c = int(0.18 * SR)
    fin[-c:] = np.linspace(1.0, 0.0, c) ** 1.2
    guarda("musica_viral.wav", x * fin[:, None], 0.88)


def efectos():
    # fuego_drop.wav (2.2 s)
    p = Pista(2.2)
    n = int(0.55 * SR)
    t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (82 * t + 46 * (1 - np.exp(-t * 22)) / 22)) * np.exp(-t / 0.14)
    boom += paso_bajo(rng.standard_normal(n), 280) * np.exp(-t / 0.18) * 0.8
    p.pon(0.0, boom, 0.0, 0.72)
    for _ in range(44):
        ti = 0.04 + rng.uniform(0.0, 1.45)
        nc = int(0.032 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(3600, 7800)) * np.exp(-tc / 0.008)
        p.pon(ti, cr, rng.uniform(-0.85, 0.85), rng.uniform(0.15, 0.38))
    for i, note in enumerate(["C6", "E6", "G6", "B6", "D7"]):
        p.pon(0.06 + i * 0.05, campana(hz(note), 1.0), -0.5 + 0.25 * i, 0.14)
    guarda("fuego_drop.wav", sala(p.x, 1.2, 0.25), 0.80)

    # fuego_suave.wav (1.3 s)
    p = Pista(1.3)
    n = int(0.28 * SR)
    t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (96 * t + 28 * (1 - np.exp(-t * 24)) / 24)) * np.exp(-t / 0.085)
    boom += paso_bajo(rng.standard_normal(n), 300) * np.exp(-t / 0.095) * 0.55
    p.pon(0.0, boom, 0.0, 0.45)
    for _ in range(18):
        ti = 0.03 + rng.uniform(0.0, 0.72)
        nc = int(0.025 * SR)
        tc = np.arange(nc) / SR
        cr = paso_alto(rng.standard_normal(nc), rng.uniform(4200, 8200)) * np.exp(-tc / 0.007)
        p.pon(ti, cr, rng.uniform(-0.7, 0.7), rng.uniform(0.10, 0.22))
    guarda("fuego_suave.wav", sala(p.x, 0.9, 0.20), 0.62)

    # corcho_pop.wav (0.45 s)
    p = Pista(0.45)
    n = int(0.075 * SR)
    t = np.arange(n) / SR
    pop = np.sin(2 * np.pi * (240 * t + 560 * (1 - np.exp(-t * 85)) / 85)) * np.exp(-t / 0.016)
    p.pon(0.0, pop, -0.35, 0.85)
    nf = int(0.36 * SR)
    tf = np.arange(nf) / SR
    fizz = paso_alto(rng.standard_normal(nf), 3800) * np.exp(-tf / 0.14) * np.minimum(1.0, tf / 0.015)
    p.pon(0.05, fizz, -0.35, 0.34)
    guarda("corcho_pop.wav", p.x, 0.78)
    print("Audio viral 11s listo en", OUT)


if __name__ == "__main__":
    musica()
    efectos()
