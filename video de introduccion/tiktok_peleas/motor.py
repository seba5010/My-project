# -*- coding: utf-8 -*-
"""Arma videos verticales con las grabaciones de graba_vs.ps1. El guion (los cortes) está en guion.py."""
import bisect, glob, os, re, subprocess, sys, wave
from functools import lru_cache
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFont
sys.path.insert(0, 'D:/herramientas/pylibs')
RAIZ = 'D:/escritorio/juego creado/My project/'
FUENTE = RAIZ + 'Assets/_Projet/Resources/Fonts/Fredoka-Bold.ttf'
W, H, FPS, SR = 1080, 1920, 60, 48000
CREMA, ORO, ROJO, VERDE, CAFE = (255, 246, 222), (255, 208, 96), (255, 92, 70), (150, 235, 120), (48, 24, 14)

@lru_cache(None)
def cuadros(g):
    fs = sorted(glob.glob(f'{RAIZ}Reports/QA_Capturas/{g}/video/f_*.jpg'))
    return [int(re.search(r'f_(\d+)', f).group(1)) / 1000 for f in fs], fs
@lru_cache(3)
def abrir(f): return Image.open(f).convert('RGB').transpose(Image.FLIP_TOP_BOTTOM)  # la grabación viene dada vuelta
def cuadro(g, t):
    ts, fs = cuadros(g); return abrir(fs[max(0, bisect.bisect_right(ts, t + .004) - 1)])
@lru_cache(None)
def chefs(g):
    """Centro y separación de los dos chefs, suavizados para que la cámara no tirite."""
    t, a, b = [], [], []
    for l in open(f'{RAIZ}Reports/QA_Capturas/{g}/video/chefs.csv'):
        v = l.strip().split(',')
        if len(v) < 5: continue
        t.append(int(v[0]) / 1000); a.append(int(v[-4])); b.append(int(v[-2]))  # el público va primero
    t, a, b = map(np.array, (t, a, b)); k = np.hanning(41); k /= k.sum()
    su = lambda x: np.convolve(np.pad(x, 20, 'edge'), k, 'valid')
    return t, su((a + b) / 2.), su(np.abs(a - b) * 1.)
def fuente(n): return _fuente(int(n))
@lru_cache(None)
def _fuente(n): return ImageFont.truetype(FUENTE, n)
def suave(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)
def rebote(x):
    x = min(1, max(0, x)); return 1 + 2.7 * (x - 1) ** 3 + 1.7 * (x - 1) ** 2

@lru_cache(64)
def letrero(texto, tam, color, borde=None):
    f = fuente(tam); b = borde or max(6, tam // 9); d = ImageDraw.Draw(Image.new('L', (1, 1)))
    x0, y0, x1, y1 = d.multiline_textbbox((0, 0), texto, font=f, stroke_width=b, align='center', spacing=tam * .02)
    im = Image.new('RGBA', (int(x1 - x0) + 8, int(y1 - y0) + 8 + b), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.multiline_text((4 - x0, 4 - y0 + b), texto, font=f, fill=(20, 8, 4), stroke_width=b, stroke_fill=(20, 8, 4), align='center', spacing=tam * .02)
    d.multiline_text((4 - x0, 4 - y0), texto, font=f, fill=color, stroke_width=b, stroke_fill=CAFE, align='center', spacing=tam * .02)
    return im
def pegar(lienzo, im, x, y, escala=1, giro=0, alfa=1):
    if escala <= .02 or alfa <= 0: return
    if giro: im = im.rotate(giro, Image.BICUBIC, expand=True)
    if abs(escala - 1) > .004: im = im.resize((max(1, int(im.width * escala)), max(1, int(im.height * escala))), Image.LANCZOS)
    if alfa < 1: im = im.copy(); im.putalpha(im.getchannel('A').point(lambda v: int(v * alfa)))
    lienzo.paste(im, (int(x - im.width / 2), int(y - im.height / 2)), im)
def texto(lienzo, t, dura, s, y, tam=92, color=CREMA, giro=0, desde=0., hasta=None, x=W / 2):
    hasta = dura if hasta is None else hasta
    if not desde <= t < hasta: return
    im = letrero(s, tam, color)
    base = min(1, 1000 / im.width)
    pegar(lienzo, im, x, y, base * rebote((t - desde) / .22) * (1 + .012 * np.sin(t * 7)), giro, min(1, (hasta - t) / .12))

def recorte(im, cx, cy, ancho, w, h):
    """Trozo de la imagen centrado en cx, cy, sin salirse, llevado a w x h."""
    alto = ancho * h / w
    if alto > im.height: ancho *= im.height / alto; alto = im.height
    x = min(max(0, cx - ancho / 2), im.width - ancho); y = min(max(0, cy - alto / 2), im.height - alto)
    return im.resize((w, h), Image.LANCZOS if ancho > w else Image.BICUBIC, (x, y, x + ancho, y + alto))
def fondo(im):
    c = im.resize((27, 48), Image.BILINEAR, (im.width * .34, 0, im.width * .66, im.height)).resize((W, H), Image.BICUBIC)
    return ImageEnhance.Brightness(c).enhance(.34)
def marco(lienzo, im, y, g=8):
    ImageDraw.Draw(lienzo).rectangle((0, y - g, W, y + im.height + g - 1), fill=(222, 164, 62)); lienzo.paste(im, (0, int(y)))
def sacudir(lienzo, t, golpes):
    for g, fuerza in golpes:
        d = t - g
        if 0 <= d < .3:
            a = fuerza * (1 - d / .3); q = abs(a) * 1.2
            lienzo = lienzo.resize((W, H), Image.BILINEAR, (q + a * np.sin(d * 90), q + a * np.cos(d * 77), W - q + a * np.sin(d * 90), H - q + a * np.cos(d * 77))) if q > 1 else lienzo
    return lienzo

def armar(guion, musica, salida, audio_extra=()):
    import imageio_ffmpeg
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    inicio = 0; tareas = []; pista = np.zeros((0, 2), np.float32)
    total = sum(s['dura'] for s in guion); pista = np.zeros((int(total * SR) + SR, 2), np.float32)
    for i, s in enumerate(guion):
        n0, n1 = round(inicio * FPS), round((inicio + s['dura']) * FPS)
        tareas += [(i, (n - n0) / FPS) for n in range(n0, n1)]
        if s.get('g') and s.get('sonido', 1): mezclar(pista, s, inicio)
        inicio += s['dura']
    m = leer(musica)[:len(pista)]; pista[:len(m)] += m * volumen(guion, len(m))
    pista = np.tanh(pista[:int(total * SR)] * 1.05) * .92
    tmp = salida + '.wav'; w = wave.open(tmp, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((pista * 32767).astype('<i2').tobytes()); w.close()
    p = subprocess.Popen([ff, '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-i', tmp,
        '-c:v', 'libx264', '-preset', 'fast', '-crf', '18', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-shortest', salida], stdin=subprocess.PIPE)
    with Pool(8) as pool:
        for b in pool.imap(_uno, tareas, 6): p.stdin.write(b)
    p.stdin.close(); p.wait(); os.remove(tmp); print(salida, round(total, 1), 's', len(tareas), 'cuadros')
def guardar(f, a):
    w = wave.open(f, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.tanh(a * 1.02) * .9 * 32767).astype('<i2').tobytes()); w.close()
def trozos(guion, musica, dest, solo=()):
    """Una toma por corte, sin letras, más el sonido y la música por separado: las letras y el montaje los hace HyperFrames."""
    import imageio_ffmpeg
    ff = imageio_ffmpeg.get_ffmpeg_exe(); os.makedirs(dest, exist_ok=True)
    total = sum(s['dura'] for s in guion); pista = np.zeros((int(total * SR) + SR, 2), np.float32); inicio = 0
    with Pool(8) as pool:
        for i, s in enumerate(guion):
            if s.get('sonido', 1): mezclar(pista, s, inicio)
            for f, cuando, fuerza in s.get('efectos', ()):
                a = leer(RAIZ + 'Assets/_Projet/Resources/SFX/' + f); i0 = int((inicio + cuando) * SR); pista[i0:i0 + len(a)] += a * fuerza
            if 'suspenso' in s:
                a = leer(RAIZ + 'Assets/_Projet/Resources/Music/VS/ultimos_segundos.wav')[int(s['suspenso'] * SR):][:int(s['dura'] * SR)]
                i0 = int(inicio * SR); pista[i0:i0 + len(a)] += a * .8 * np.minimum(1, np.arange(len(a))[::-1] / 4800)[:, None]
            inicio += s['dura']
            if solo and i not in solo: continue
            n = round(s['dura'] * FPS)
            p = subprocess.Popen([ff, '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
                '-c:v', 'libx264', '-preset', 'fast', '-crf', '12', '-g', '15', '-pix_fmt', 'yuv420p', f'{dest}t{i:02d}.mp4'], stdin=subprocess.PIPE)
            for b in pool.imap(_uno, [(i, k / FPS) for k in range(n)], 6): p.stdin.write(b)
            p.stdin.close(); p.wait(); print(i, round(inicio, 2), flush=True)
    guardar(dest + 'juego.wav', pista[:int(total * SR)])
    m = leer(musica)[:int(total * SR)]; assert len(m) >= int(total * SR) - 10, 'música corta'
    fin = np.minimum(1, np.arange(len(m))[::-1] / (SR * .9))[:, None]
    guardar(dest + 'musica.wav', m * volumen(guion, len(m)) * fin)
def _uno(a):
    from guion import GUION
    return pintar(GUION, *a).tobytes()
def pintar(guion, i, t):
    s = guion[i]; return s['pinta'](s, t).convert('RGB')
def fuente_t(s, t): return s['t0'] + (s['tiempo'](t) if 'tiempo' in s else t * s.get('vel', 1))
def leer(f):
    w = wave.open(f); a = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).astype(np.float32) / 32768
    if a.shape[1] == 1: a = np.repeat(a, 2, 1)
    if w.getframerate() != SR:
        x = np.arange(int(len(a) * SR / w.getframerate())) * w.getframerate() / SR
        a = np.stack([np.interp(x, np.arange(len(a)), a[:, k]) for k in (0, 1)], 1).astype(np.float32)
    return a[:, :2]
@lru_cache(None)
def sonido(g): return leer(f'{RAIZ}Reports/QA_Capturas/{g}/video/audio.wav')
def mezclar(pista, s, inicio):
    """Sonido del juego en el mismo momento que la imagen, aunque el trozo vaya más rápido o más lento."""
    a = sonido(s['g']); t = np.arange(int(s['dura'] * SR)) / SR
    x = np.array([fuente_t(s, v) for v in t[::480]]); x = np.interp(t, t[::480], x) * SR
    k = np.clip(x, 0, len(a) - 2); e = np.minimum(1, np.minimum(t, s['dura'] - t) * 60)[:, None] * s.get('sonido', 1)
    i0 = int(inicio * SR); pista[i0:i0 + len(t)] += np.stack([np.interp(k, np.arange(len(a)), a[:, c]) for c in (0, 1)], 1) * e
def volumen(guion, n):
    v = np.ones(n, np.float32); i = 0
    for s in guion:
        k = int(s['dura'] * SR); v[i:i + k] = s.get('musica', .55); i += k
    q = np.ones(2400) / 2400
    return np.convolve(v, q, 'same')[:, None]
