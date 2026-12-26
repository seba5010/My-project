import sys
from PIL import Image, ImageDraw
d, sal, *ids = sys.argv[1:]          # lámina de revisión con línea roja en el piso
Z = 2; o = Image.new('RGB', (128 * 12 * Z + 0, len(ids) * 116 * Z), (120, 150, 120)); w = ImageDraw.Draw(o)
for k, i in enumerate(ids):
    h = Image.open(f'{d}/{i}.png'); cs = []
    for f in range(12): cs.append(h.crop((2 * 128, f * 128, 384, f * 128 + 128)))
    for n, c in enumerate(cs):
        c = c.crop((0, 12, 128, 128)).resize((128 * Z, 116 * Z), 0); o.paste(c, (n * 128 * Z, k * 116 * Z), c)
    y = k * 116 * Z + (122 - 12) * Z; w.line((0, y, o.width, y), fill=(210, 40, 40))
o.save(sal)
