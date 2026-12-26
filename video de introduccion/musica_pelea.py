# -*- coding: utf-8 -*-
"""Pista original para los videos de pelea: 150 pulsos por minuto, tambores, bajo y melodía de consola. Uso: musica_pelea.py SALIDA.wav SEGUNDOS"""
import sys, wave
import numpy as np
SR, BPM = 48000, 150
salida, dura = sys.argv[1], float(sys.argv[2])
N = int(SR * dura); P = 60 / BPM; rng = np.random.default_rng(7)
izq = np.zeros(N + SR); der = np.zeros(N + SR)
def f(n): return 440 * 2 ** ((n - 69) / 12)
def pon(s, t, v=1.0, pan=0.0):
    i = int(t * SR)
    if i >= N: return
    s = s[:N + SR - i]
    izq[i:i + len(s)] += s * v * (1 - max(0, pan)); der[i:i + len(s)] += s * v * (1 + min(0, pan))
def eje(d): return np.arange(int(d * SR)) / SR
def bombo():
    t = eje(.28); return np.sin(2 * np.pi * (48 * t + 9 * (1 - np.exp(-t * 32)))) * np.exp(-t * 13)
def caja():
    t = eje(.22); r = rng.standard_normal(len(t)); r = r - np.convolve(r, np.ones(12) / 12, 'same')
    return (.7 * r * np.exp(-t * 20) + .5 * np.sin(2 * np.pi * 190 * t) * np.exp(-t * 26))
def plato(d=.05):
    t = eje(d); r = np.diff(rng.standard_normal(len(t) + 1)); return r * np.exp(-t * (4 / d)) * .4
def cuad(n, d, ancho=.5, cae=5, vib=0):
    t = eje(d); fase = f(n) * t + vib * np.sin(2 * np.pi * 6 * t) * .02 * np.minimum(1, t * 6)
    y = sum(np.sin(2 * np.pi * k * fase) * np.sin(np.pi * k * ancho) / k for k in range(1, 16) if k * f(n) < 15000)
    e = np.minimum(1, t * 300) * np.exp(-t * cae) * np.minimum(1, (d - t) * 200); return y * e
B, C, H = bombo(), caja(), plato()
raiz = [45, 45, 41, 43]                         # la, la, fa, sol
mel = [[69, 72, 76, 81, 79, 76, 72, 76], [69, 72, 76, 84, 83, 79, 76, 74], [65, 69, 72, 77, 76, 72, 69, 72], [67, 71, 74, 79, 83, 79, 74, 71]]
barras = int(dura / (4 * P)) + 1
for b in range(barras):
    t0 = b * 4 * P; r = raiz[b % 4]
    corte = b % 8 == 7
    for q in range(16):
        t = t0 + q * P / 4
        if q in (0, 6, 8, 14) if not corte else q in (0, 4, 8): pon(B, t, .95)
        if q in (4, 12) or (corte and q >= 10): pon(C, t, .5 if q in (4, 12) else .36)
        if b >= 1: pon(H, t, .5 if q % 2 == 0 else .3, .3)
        if q % 2 == 0: pon(cuad(r + (12 if q % 4 == 2 else 0), P / 2 * .92, .5, 4), t, .34)
    for i in (0, 7, 12): pon(cuad(r + 24 + i, 4 * P, .25, .9), t0, .05, -.4 + i * .06)
    if b >= 2:
        for i, n in enumerate(mel[b % 4]):
            pon(cuad(n + (12 if b % 8 >= 6 else 0), P / 2 * .95, .3, 5, 1), t0 + i * P / 2, .15, .15)
            pon(cuad(n, P / 2 * .9, .3, 6), t0 + i * P / 2 + P * .75, .05, -.5)
m = np.stack([izq[:N], der[:N]]); m = np.tanh(m * .95) * .8
fin = int(.6 * SR); m[:, -fin:] *= np.linspace(1, 0, fin)
w = wave.open(salida, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
w.writeframes((m.T * 32767).astype('<i2').tobytes()); w.close(); print(salida, round(float(np.sqrt((m ** 2).mean())), 3))
