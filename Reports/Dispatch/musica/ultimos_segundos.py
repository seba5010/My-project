"""Música de suspenso para los últimos 15 s de cada ronda de Chef VS Chef.
Hecha desde cero con numpy: no usa grabaciones ni música de otros. El golpe final cae justo en el segundo 15."""
import sys, wave
import numpy as np
SR, FIN, COLA = 32000, 15.0, 2.6
N = int(SR * (FIN + COLA)); rng = np.random.default_rng(5010)
mez = np.zeros(N)
def nota(m): return 440 * 2 ** ((m - 69) / 12)
def pon(s, t, v=1.0):
    i = int(t * SR); j = min(N, i + len(s)); mez[i:j] += v * s[:j - i]
def eje(d): return np.arange(int(d * SR)) / SR
def paso_bajo(x, f):
    X = np.fft.rfft(x); fr = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(X / (1 + (fr / f) ** 4), len(x))
def pizz(m, d=0.45):
    t = eje(d); f = nota(m)
    s = sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (7 + 5 * k)) / k for k in range(1, 7))
    return s * np.minimum(1, t / 0.004)
def tic(f):
    t = eje(0.06); return (np.sin(2 * np.pi * f * t) + 0.5 * rng.standard_normal(len(t))) * np.exp(-t * 110)
def latido(v):
    t = eje(0.32); return v * np.sin(2 * np.pi * (48 * t + 5.5 * (1 - np.exp(-t * 22)))) * np.exp(-t * 11)
def cuerdas(ms, d, v0, v1):
    t = eje(d); s = np.zeros(len(t))
    for m in ms:
        for des in (-0.10, 0.0, 0.11):
            fase = (nota(m + des) * t + rng.random()) % 1; s += 2 * fase - 1
    s = paso_bajo(s, 1500) / len(ms)
    trem = 0.62 + 0.38 * np.sin(2 * np.pi * 8 * t)
    borde = np.minimum(1, np.minimum(t / 0.12, (d - t) / 0.10)).clip(0)
    return s * trem * borde * np.linspace(v0, v1, len(t))
# acordes que suben: (inicio, fin, bajo, notas del arpegio)
partes = [(0, 4, 38, (62, 65, 69, 65)), (4, 7, 38, (62, 65, 68, 65)), (7, 10, 39, (63, 67, 70, 67)),
          (10, 12.5, 40, (64, 67, 70, 73)), (12.5, 15, 45, (69, 73, 76, 79))]
for a, b, bajo, arp in partes:
    f0, f1 = a / FIN, b / FIN
    pon(cuerdas((bajo + 12, arp[0], arp[1], arp[2]), b - a, 0.10 + 0.16 * f0, 0.10 + 0.16 * f1), a)
    pon(cuerdas((bajo, bajo + 12), b - a, 0.10 + 0.08 * f0, 0.10 + 0.08 * f1), a)
    i, t = 0, a
    while t < b - 1e-6:
        pon(pizz(arp[i % 4]), t, 0.20 + 0.14 * t / FIN)
        if t >= 10: pon(pizz(arp[i % 4] + 12, 0.25), t, 0.09)
        i += 1; t += 0.25 if t < 12.5 else 0.125
for k in range(20): pon(tic(2300 if k % 2 == 0 else 1700), k * 0.5, 0.20)
for k in range(20): pon(tic(2700 if k % 2 == 0 else 2000), 10 + k * 0.25, 0.26)
for k in range(10): pon(latido(0.62), k); pon(latido(0.42), k + 0.22)
for k in range(10): pon(latido(0.72), 10 + k * 0.5)
t = eje(2.5); red = paso_bajo(rng.standard_normal(len(t)), 5000)            # redoble que crece
pon(red * (t / 2.5) ** 2 * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 16 * t))), 12.5, 0.22)
t = eje(COLA)                                                                 # campana de "se acabó el tiempo"
camp = sum(a * np.sin(2 * np.pi * nota(74) * r * t) * np.exp(-t * d) for r, a, d in ((1, 1, 1.9), (2.01, .6, 2.6), (2.76, .5, 3.4), (5.4, .25, 6)))
pon(camp * np.minimum(1, t / 0.002), FIN, 0.26); pon(latido(1.0), FIN)
pon(cuerdas((38, 50, 62, 65, 69), 1.3, 0.30, 0.0), FIN)
eco = np.zeros(N)                                                             # sala corta
for d, g in ((0.031, .22), (0.047, .18), (0.071, .13), (0.113, .09)): k = int(d * SR); eco[k:] += g * mez[:-k]
mez = np.tanh(1.1 * (mez + eco)); mez *= 0.86 / np.abs(mez).max(); mez[-SR // 5:] *= np.linspace(1, 0, SR // 5)
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mez * 32767).astype('<i2').tobytes())
for s in range(0, 17, 2): print(s, round(float(np.sqrt((mez[s * SR:(s + 2) * SR] ** 2).mean())), 3), end=' | ')
