"""Grietas que crecen con cada golpe, su versión encendida, tablas partidas y astillas para la ruptura del tablero del VS. Uso: rotura_vs.py SALIDA"""
import sys, math, random
from PIL import Image, ImageDraw, ImageFilter
sal = sys.argv[1]; S = 5; N = 288
def anda(r, p, ang, largo, paso, vira):
    q = [p]; x, y = p
    while largo > 0:
        k = paso * r.uniform(.6, 1.4); ang += r.uniform(-vira, vira); x += math.cos(ang) * k; y += math.sin(ang) * k; q.append((x, y)); largo -= k
    return q
def cinta(d, p, g0, g1, c, dx=0, dy=0):
    n = len(p) - 1; L, R = [], []
    for i, (x, y) in enumerate(p):
        a, b = p[max(0, i - 1)], p[min(n, i + 1)]; k = math.hypot(b[0] - a[0], b[1] - a[1]) or 1; g = (g0 + (g1 - g0) * i / n) / 2
        nx, ny = -(b[1] - a[1]) / k * g, (b[0] - a[0]) / k * g; L.append(((x + nx + dx) * S, (y + ny + dy) * S)); R.append(((x - nx + dx) * S, (y - ny + dy) * S))
    d.polygon(L + R[::-1], fill=c)
def estrella(r, c, radio, brazos):
    ramas, hoyo = [], []
    for i in range(brazos):
        a = i * math.tau / brazos + r.uniform(-.25, .25); p = anda(r, c, a, radio * r.uniform(.7, 1.25), 15, .42); ramas.append((p, 7.5, .7))
        for _ in range(3):
            j = r.randrange(2, max(3, len(p) - 1)); ramas.append((anda(r, p[j], a + r.choice((-1, 1)) * r.uniform(.5, 1.1), radio * r.uniform(.2, .45), 10, .5), 3.6, .5))
        hoyo.append((c[0] + math.cos(a + .2) * r.uniform(9, 17), c[1] + math.sin(a + .2) * r.uniform(9, 17)))
    # anillos quebrados que unen los brazos, como en un vidrio
    for f in (.32, .62):
        for i in range(brazos):
            a, b = ramas[i * 4][0], ramas[(i + 1) % brazos * 4][0]; u, v = a[min(len(a) - 1, int(len(a) * f))], b[min(len(b) - 1, int(len(b) * f))]
            if r.random() < .72: m = ((u[0] + v[0]) / 2 + r.uniform(-7, 7), (u[1] + v[1]) / 2 + r.uniform(-7, 7)); ramas.append(([u, m, v], 2.8, 2))
    return ramas, hoyo
r = random.Random(11); golpes = [estrella(r, c, t, b) for c, t, b in (((92, 96), 92, 7), ((190, 188), 108, 8), ((144, 140), 185, 8))]
dura, luz = Image.new('RGBA', (N * 3, N)), Image.new('RGBA', (N * 3, N))
for f in range(3):
    g = golpes[:f + 1]
    im = Image.new('RGBA', (N * S, N * S), (70, 34, 14, 0)); d = ImageDraw.Draw(im)
    for ramas, hoyo in g:                                    # canto claro abajo a la derecha, corte oscuro y fondo casi negro
        for p, a, b in ramas: cinta(d, p, a + 2, b + 1.4, (255, 233, 178, 235), 1.6, 1.8)
        for p, a, b in ramas: cinta(d, p, a + 2.4, b + 1.2, (122, 68, 30, 255))
        for p, a, b in ramas: cinta(d, p, a, b, (46, 22, 12, 255))
        for p, a, b in ramas: cinta(d, p, a * .45, 0, (14, 6, 6, 255), -.6, -.6)
        d.polygon([((x + 2) * S, (y + 2.4) * S) for x, y in hoyo], fill=(255, 233, 178, 255)); d.polygon([(x * S, y * S) for x, y in hoyo], fill=(84, 42, 20, 255))
        cx = sum(x for x, _ in hoyo) / len(hoyo); cy = sum(y for _, y in hoyo) / len(hoyo); d.polygon([((cx + (x - cx) * .74 - .8) * S, (cy + (y - cy) * .74 - .8) * S) for x, y in hoyo], fill=(14, 6, 6, 255))
    dura.paste(im.resize((N, N), Image.LANCZOS), (f * N, 0))
    im = Image.new('RGBA', (N * S, N * S), (255, 120, 20, 0)); d = ImageDraw.Draw(im); br = im.copy(); b2 = ImageDraw.Draw(br)
    for ramas, hoyo in g:
        for p, a, b in ramas: cinta(b2, p, a + 16, b + 9, (255, 120, 20, 120)); cinta(d, p, a + 2, b + 1.6, (255, 128, 24, 255))
        for p, a, b in ramas: cinta(d, p, a, b + .4, (255, 214, 92, 255))
        for p, a, b in ramas: cinta(d, p, a * .5, .3, (255, 255, 240, 255))
        d.polygon([(x * S, y * S) for x, y in hoyo], fill=(255, 255, 240, 255))
    br = br.resize((N // 2, N // 2), Image.BILINEAR).filter(ImageFilter.GaussianBlur(4)).resize((N, N), Image.NEAREST)
    luz.paste(Image.alpha_composite(br, im.resize((N, N), Image.LANCZOS)), (f * N, 0))
dura.save(sal + '/fx_rotura.png'); luz.save(sal + '/fx_rotura_luz.png')
# tablas con las puntas quebradas y astillas
def tabla(r, w, h, m):
    im = Image.new('RGBA', (w * S, h * S)); d = ImageDraw.Draw(im); y0, y1 = 3, h - 3
    def punta(x, s):
        q = []; k = 5 if h > 14 else 3
        for i in range(k + 1): q.append((x + s * (r.uniform(2, m) if i % 2 else r.uniform(-1, 3)), y0 + (y1 - y0) * i / k))
        return q
    forma = punta(m, -1) + punta(w - m, 1)[::-1]
    d.polygon([(x * S, (y + 1.6) * S) for x, y in forma], fill=(44, 20, 10, 255)); d.polygon([(x * S, y * S) for x, y in forma], fill=(150, 88, 44, 255))
    msk = Image.new('L', im.size); ImageDraw.Draw(msk).polygon([(x * S, y * S) for x, y in forma], fill=255); v = im.copy(); e = ImageDraw.Draw(v)
    e.rectangle((0, y0 * S, w * S, (y0 + 2) * S), fill=(214, 150, 84, 255)); e.rectangle((0, (y1 - 3) * S, w * S, y1 * S), fill=(98, 52, 24, 255))
    for _ in range(h // 3 + 2):
        y = r.uniform(y0 + 3, y1 - 3); x = r.uniform(0, w * .5); p = [(x + i * 8, y + math.sin(i * .8 + x) * 1.1) for i in range(int(w / 12) + 2)]; cinta(e, p, 1.5, .5, r.choice(((104, 56, 26, 255), (178, 112, 60, 255))))
    e.rectangle((0, 0, m * 1.1 * S, h * S), fill=(226, 176, 108, 255)); e.rectangle(((w - m * 1.1) * S, 0, w * S, h * S), fill=(226, 176, 108, 255))
    im.paste(v, (0, 0), msk); d = ImageDraw.Draw(im); d.line([(x * S, y * S) for x, y in forma + forma[:1]], fill=(60, 28, 14, 255), width=S)
    return im.resize((w, h), Image.LANCZOS)
r = random.Random(5); t = Image.new('RGBA', (96 * 4, 26))
for i in range(4): t.paste(tabla(r, 96, 26, 15), (i * 96, 0))
t.save(sal + '/fx_tabla.png'); t = Image.new('RGBA', (40 * 4, 12))
for i in range(4): t.paste(tabla(r, 40, 12, 13), (i * 40, 0))
t.save(sal + '/fx_astilla.png')
