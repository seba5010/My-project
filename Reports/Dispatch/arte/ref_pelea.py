"""Lámina de referencia por personaje para que el dibujante copie identidad y ropa: perfil, caminata, frente y espalda."""
import sys
from PIL import Image
for a in sys.argv[1:]:
    i, t = a.split('_blanco')[0].split('_negro')[0], ('rbchef' if a.endswith('blanco') else 'rnchef')
    h = Image.open(f'Assets/_Projet/Generated/CharacterSprites/{i}/movimientos_{t}_reconstructed.png').convert('RGBA')
    o = Image.new('RGBA', (512 * 4, 512), (255, 0, 255, 255))
    for k, (f, c) in enumerate(((6, 0), (7, 0), (0, 0), (2, 0))):
        im = h.crop((c * 128, f * 128, c * 128 + 128, f * 128 + 128)); im.putalpha(im.split()[3].point(lambda v: 255 if v > 110 else 0)); im = im.resize((512, 512), 0); o.paste(im, (k * 512, 0), im)
    o.convert('RGB').save(f'Reports/Dispatch/pelea_arte/ref/{a}.png')
