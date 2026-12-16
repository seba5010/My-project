"""
Módulo SFX (Claude v5): efectos de sonido sintetizados localmente con numpy.
Gratis, sin descargas ni licencias: whoosh, moneda, campana, ding de estrella,
notificación de teléfono, golpe (impact) y chisporroteo de cocina.
Se mezclan sobre la banda sonora en los momentos que define el guion.
"""
import numpy as np
from pydub import AudioSegment

SR = 44100


def _to_seg(x: np.ndarray, gain_db: float = 0.0) -> AudioSegment:
    x = np.clip(x / (np.max(np.abs(x)) + 1e-9), -1, 1) * 0.89
    pcm = (x * 32767).astype(np.int16).tobytes()
    seg = AudioSegment(pcm, frame_rate=SR, sample_width=2, channels=1).set_channels(2)
    return seg.apply_gain(gain_db)


def _env(n: int, attack: float, decay: float) -> np.ndarray:
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-t / max(decay, 1e-4))


def whoosh(dur: float = 0.45, rng_seed: int = 1) -> AudioSegment:
    n = int(SR * dur)
    rng = np.random.default_rng(rng_seed)
    noise = rng.standard_normal(n)
    # barrido de filtro pasa-banda simple (media móvil variable) + envolvente en campana
    out = np.zeros(n)
    k_start, k_end = 40, 3
    acc = 0.0
    for i in range(n):
        k = k_start + (k_end - k_start) * (i / n)
        alpha = 1.0 / k
        acc = acc + alpha * (noise[i] - acc)
        out[i] = acc
    out = out - np.convolve(out, np.ones(60) / 60, mode="same")
    shape = np.sin(np.linspace(0, np.pi, n)) ** 1.6
    return _to_seg(out * shape, -16)


def coin() -> AudioSegment:
    n = int(SR * 0.55)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for f, start in ((1567.98, 0.0), (2093.0, 0.08)):
        s = int(start * SR)
        tt = t[: n - s]
        x[s:] += np.sin(2 * np.pi * f * tt) * np.exp(-tt / 0.16) + 0.3 * np.sin(2 * np.pi * 2 * f * tt) * np.exp(-tt / 0.08)
    return _to_seg(x, -15)


def bell() -> AudioSegment:
    n = int(SR * 1.6)
    t = np.arange(n) / SR
    x = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d)
            for f, a, d in ((880, 1.0, 0.9), (1760, 0.45, 0.5), (2640, 0.25, 0.3), (1318.5, 0.3, 0.7)))
    return _to_seg(x * _env(n, 0.003, 10), -13)


def ding() -> AudioSegment:
    n = int(SR * 0.7)
    t = np.arange(n) / SR
    x = np.sin(2 * np.pi * 2349.3 * t) * np.exp(-t / 0.22) + 0.4 * np.sin(2 * np.pi * 3520 * t) * np.exp(-t / 0.12)
    return _to_seg(x, -17)


def notify() -> AudioSegment:
    n = int(SR * 0.42)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for f, s0 in ((1046.5, 0.0), (1568.0, 0.11)):
        s = int(s0 * SR)
        tt = t[: n - s]
        x[s:] += np.sin(2 * np.pi * f * tt) * np.exp(-tt / 0.09)
    return _to_seg(x, -17)


def impact() -> AudioSegment:
    n = int(SR * 0.9)
    t = np.arange(n) / SR
    f = 110 * np.exp(-t / 0.12) + 42
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.25)
    rng = np.random.default_rng(7)
    click = rng.standard_normal(n) * np.exp(-t / 0.015) * 0.5
    return _to_seg(body + click, -11)


def sizzle(dur: float = 1.4) -> AudioSegment:
    n = int(SR * dur)
    rng = np.random.default_rng(3)
    x = rng.standard_normal(n)
    x = x - np.convolve(x, np.ones(8) / 8, mode="same")  # pasa-altos: chisporroteo
    crackle = (rng.random(n) > 0.9985) * rng.standard_normal(n) * 6
    shape = np.minimum(1, np.arange(n) / (0.15 * SR)) * np.minimum(1, (n - np.arange(n)) / (0.4 * SR))
    return _to_seg((x * 0.5 + crackle) * shape, -24)


LIB = {
    "whoosh": whoosh, "coin": coin, "bell": bell, "ding": ding,
    "notify": notify, "impact": impact, "sizzle": sizzle,
}


def render(name: str) -> AudioSegment:
    return LIB[name]()
