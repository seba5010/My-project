"""Boceto de DISTRIBUCIÓN de los billetes (no es el arte): dónde va cada cosa, con qué color y de qué largo. Lo usa el dibujante como guía."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math, sys
con_rotulo = len(sys.argv) > 2
B = [('1.000', 'MIL PESOS', (62,140,66), (214,226,120), 1.71, 'joven'), ('5.000', 'CINCO MIL PESOS', (176,44,84), (244,176,170), 1.86, 'senora'),
     ('10.000', 'DIEZ MIL PESOS', (28,84,160), (150,205,232), 1.93, 'barba'), ('20.000', 'VEINTE MIL PESOS', (190,84,30), (240,196,130), 2.0, 'patillas')]
def fuente(n, s): return ImageFont.truetype(f'C:/Windows/Fonts/{n}', s)
H = 420
def mez(a, b, t): return tuple(int(x + (y - x) * t) for x, y in zip(a, b))
def billete(num, letras, c, c2, r, quien):
    W = int(H * r); osc = mez(c, (0,0,0), .45); im = Image.new('RGB', (W, H)); d = ImageDraw.Draw(im)
    for x in range(W):  # claro a la izquierda, color al centro y a la derecha
        t = x / W; k = mez((252,251,244), c2, min(1, t * 1.6)); k = mez(k, c, max(0, (t - .55)) * .75); d.line((x, 0, x, H), fill=k)
    fin = mez(c, (255,255,255), .55)
    for n in range(26):  # ondas finas de seguridad
        d.line([(x, H * .5 + math.sin(x / 95 + n * .22) * (34 + n * 6) + (n - 13) * 9) for x in range(0, W, 6)], fill=mez(fin, im.getpixel((W // 3, 200)), .35), width=1)
    d.rectangle((0, H - 34, W, H), fill=c); d.rectangle((0, H - 40, W, H - 36), fill=c2)
    for x in range(0, W, 9): d.line((x, H - 32, x + 12, H - 2), fill=mez(c, (255,255,255), .22), width=1)
    # copihue al centro izquierda, con hojas
    cx, cy = int(W * .36), int(H * .61); roj = mez(c, (225,40,70), .35)
    for s in (-1, 1): d.polygon([(cx, cy - 92), (cx + s * 70, cy - 112), (cx + s * 100, cy - 70), (cx + s * 52, cy - 70)], fill=mez(c, (40,110,60), .45), outline=osc)
    d.line((cx, cy - 118, cx, cy - 84), fill=osc, width=5)
    d.polygon([(cx - 20, cy - 86), (cx + 20, cy - 86), (cx + 40, cy - 10), (cx + 56, cy + 66), (cx + 24, cy + 52), (cx, cy + 82), (cx - 24, cy + 52), (cx - 56, cy + 66), (cx - 40, cy - 10)], fill=roj, outline=osc, width=4)
    for s in (-16, 0, 16): d.line((cx + s * .5, cy - 76, cx + s * 1.5, cy + 50), fill=mez(roj, (255,255,255), .4), width=3)
    # retrato grabado, un solo color
    px = int(W * .66); piel = mez(c, (255,255,255), .72); som = mez(c, (0,0,0), .25); pelo = {'senora': mez(c, (255,255,255), .88)}.get(quien, osc)
    if quien == 'patillas': pelo = mez(c, (255,255,255), .5)
    d.polygon([(px - 175, H - 40), (px - 140, 318), (px - 50, 280), (px + 50, 280), (px + 140, 318), (px + 175, H - 40)], fill=som, outline=osc, width=4)
    if quien == 'senora': d.ellipse((px - 62, 36, px + 26, 100), fill=pelo, outline=osc, width=4)
    d.ellipse((px - 92, 48, px + 92, 236), fill=pelo, outline=osc, width=4)
    d.rectangle((px - 34, 238, px + 34, 296), fill=piel); d.ellipse((px - 74, 78, px + 74, 270), fill=piel, outline=osc, width=4)
    if quien == 'joven': d.chord((px - 78, 58, px + 78, 176), 180, 360, fill=pelo)
    if quien == 'senora': d.chord((px - 78, 62, px + 78, 170), 180, 360, fill=pelo)
    if quien == 'barba': d.chord((px - 86, 130, px + 86, 330), 0, 180, fill=pelo); d.chord((px - 72, 60, px + 72, 130), 180, 360, fill=pelo)
    if quien == 'patillas': d.rectangle((px - 82, 130, px - 54, 226), fill=pelo); d.rectangle((px + 54, 130, px + 82, 226), fill=pelo); d.chord((px - 78, 62, px + 78, 160), 180, 360, fill=pelo)
    for s in (-1, 1): d.line((px + s * 48, 150, px + s * 16, 150), fill=osc, width=7); d.ellipse((px + s * 32 - 8, 162, px + s * 32 + 8, 176), fill=osc)
    d.line((px + 2, 170, px + 10, 204, px - 4, 208), fill=som, width=4); d.line((px - 20, 232, px + 20, 232), fill=osc, width=5)
    if quien == 'joven': d.line((px - 38, 222, px, 214, px + 38, 222), fill=osc, width=9)
    for s in (-1, 1): d.ellipse((px + s * 34 - 7, 340, px + s * 34 + 7, 354), fill=piel)
    # textos
    f = fuente('timesbd.ttf', 92); d.text((24, 2), num, font=f, fill=osc)
    d.text((30, 98), 'VILLA DEL CHEF', font=fuente('timesbd.ttf', 23), fill=osc)
    fl = fuente('timesbd.ttf', 24); w = d.textlength(letras, font=fl); d.text((W - w - 20, 14), letras, font=fl, fill=osc)
    f = fuente('timesbd.ttf', 82); w = d.textlength(num, font=f); d.text((W - w - 18, H - 130), num, font=f, fill=(255,255,255), stroke_width=4, stroke_fill=osc)
    # sello con gorro de chef, abajo a la izquierda
    d.ellipse((30, 250, 126, 346), fill=(255,255,255), outline=c, width=5); d.rectangle((60, 300, 96, 322), fill=c)
    for x, y in ((50, 276), (66, 266), (82, 276)): d.ellipse((x, y, x + 26, y + 28), fill=c)
    d.rectangle((0, 0, W - 1, H - 1), outline=osc, width=4)
    return im
bs = [billete(*b) for b in B]; ancho = max(b.width for b in bs)
im = Image.new('RGB', (ancho * 2 + 90, H * 2 + 130), (255, 0, 255) if not con_rotulo else (238, 236, 230))
for n, b in enumerate(bs): im.paste(b, (30 + (n % 2) * (ancho + 30), 45 + (n // 2) * (H + 40)))
im.save(sys.argv[1]); print(im.size)
