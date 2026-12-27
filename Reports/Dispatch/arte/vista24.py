"""Arma las 24 poses para mostrarlas al dueño, sin tocar hojas/ ni el juego. Uso: vista24.py belial_negro"""
import os, shutil, sys
from PIL import Image
q = sys.argv[1]; R = 'Reports/Dispatch/pelea_arte/'; T = R + 'piel/prueba/'; os.makedirs(T, exist_ok=True)
uno = R + f'hojas/{q}_1.png'; shutil.copy(uno if os.path.exists(uno) else R + f'piel/{q}_1.png', T); shutil.copy(R + f'piel/{q}_2.png', T); sys.path.insert(0, 'Reports/Dispatch/arte')
s = open('Reports/Dispatch/arte/empaqueta_pelea.py', encoding='utf8').read().replace("'Reports/Dispatch/pelea_arte/hojas/'", repr(T))
sys.argv = ['x', R + 'armadas', q]; exec(compile(s, 'emp', 'exec'), {'__name__': '__main__'})
h = Image.open(R + f'armadas/{q}.png').convert('RGBA'); V = Image.new('RGBA', (1920, 1280), (58, 64, 82, 255))
for i in range(24): V.alpha_composite(h.crop((i % 4 * 320, i // 4 * 320, i % 4 * 320 + 320, i // 4 * 320 + 320)), (i % 6 * 320, i // 6 * 320))
V.convert('RGB').save(R + f'armadas/{q}_vista.png')
