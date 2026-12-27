"""Sonidos de la pelea de Chef VS Chef, hechos desde cero con numpy."""
import os, sys, wave
import numpy as np
SR = 32000; rng = np.random.default_rng(77); D = sys.argv[1]; os.makedirs(D, exist_ok=True)
def eje(d): return np.arange(int(d * SR)) / SR
def banda(x, lo, hi):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(X / (1 + (f / hi) ** 6) * (f > lo), len(x))
def baja(t, a, b, k): return np.sin(2 * np.pi * (b * t + (a - b) / k * (1 - np.exp(-k * t))))
def ruido(t, lo, hi): return banda(rng.standard_normal(len(t)), lo, hi)
def guarda(n, s, v=0.85):
    s = np.tanh(s * 1.4); s *= v / np.abs(s).max(); s[-400:] *= np.linspace(1, 0, 400)
    with wave.open(f'{D}/{n}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((s * 32767).astype('<i2').tobytes())
t = eje(.20); guarda('vs_puno', baja(t, 210, 70, 30) * np.exp(-t * 24) + 1.6 * ruido(t, 300, 3200) * np.exp(-t * 55))
t = eje(.34); guarda('vs_patada', 1.3 * baja(t, 170, 42, 22) * np.exp(-t * 13) + 1.5 * ruido(t, 150, 2200) * np.exp(-t * 34))
t = eje(.24); guarda('vs_bloqueo', sum(np.sin(2 * np.pi * f * t) * np.exp(-t * k) for f, k in ((520, 26), (1180, 34), (2310, 46))) * .5 + ruido(t, 900, 6000) * np.exp(-t * 80), .6)
t = eje(.20); guarda('vs_aire', ruido(t, 500, 4500) * np.sin(np.pi * t / .20) ** 2, .32)
t = eje(1.3); guarda('vs_nocaut', 1.5 * baja(t, 150, 32, 9) * np.exp(-t * 3.4) + 1.4 * ruido(t, 60, 1600) * np.exp(-t * 9) + .25 * np.sin(2 * np.pi * 880 * t) * np.exp(-t * 5), .95)
t = eje(.9); guarda('vs_choque', 1.4 * baja(t, 260, 38, 16) * np.exp(-t * 5) + ruido(t, 200, 7000) * np.exp(-t * 8) * (0.5 + 0.5 * np.sign(rng.standard_normal(len(t)) + .4)), .9)
# Transformación: la carga sube y zumba; el rayo parte seco y queda retumbando.
t = eje(.92); q = t / .92; guarda('vs_carga', (np.sin(2 * np.pi * (90 * t + 140 * t ** 2)) + .5 * np.sign(np.sin(2 * np.pi * (45 * t + 70 * t ** 2)))) * q ** 1.5 * (.6 + .4 * np.sin(2 * np.pi * 34 * t)) + ruido(t, 1500, 9000) * q ** 3 * .8, .5)
t = eje(1.25); guarda('vs_rayo', 2.2 * ruido(t, 700, 12000) * np.exp(-t * 26) + 1.1 * ruido(t, 1800, 9000) * np.exp(-t * 9) * (rng.random(len(t)) > .55) + 1.7 * ruido(t, 28, 260) * np.exp(-t * 3.6) * (1 + .5 * np.sin(2 * np.pi * 9 * t)) + 1.2 * baja(t, 240, 34, 14) * np.exp(-t * 6), .92)
