"""Lámina de revisión: las hojas armadas, una al lado de otra, junto a la referencia del personaje."""
import sys
from PIL import Image
d, sal, *qs = sys.argv[1:]; o = Image.new('RGB', (1280, 0)); tiras = []
for q in qs:
    h = Image.open(f'{d}/{q}.png'); t = Image.new('RGBA', (320 * 12 + 512, 640), (110, 150, 120, 255))
    r = Image.open(f'Reports/Dispatch/pelea_arte/ref/{q}.png'); t.paste(r.crop((0, 0, 512, 512)).resize((320, 320)), (0, 0)); t.paste(r.crop((1024, 0, 1536, 512)).resize((320, 320)), (0, 320))
    for n in range(24): c = h.crop((n % 4 * 320, n // 4 * 320, n % 4 * 320 + 320, n // 4 * 320 + 320)); t.alpha_composite(c, (400 + n % 12 * 320, n // 12 * 320))
    tiras.append(t.convert('RGB').resize((2176, 320), Image.LANCZOS))
o = Image.new('RGB', (2176, 320 * len(tiras)))
for k, t in enumerate(tiras): o.paste(t, (0, 320 * k))
o.save(sal)
