# Decorado vertical (1080x2022) del video navideño: la misma plaza nevada de ../navidad, recompuesta para 9:16.
# Reutiliza los dibujos de crear_arte.py; los originales del juego solo se leen y la torre roja va tal cual.
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "navidad"))
import crear_arte as A

A.OUT = os.path.join(ROOT, "assets", "art")
W, H, BLOQUE = 360, 674, 170
PISO, SUELO = A.PISO + BLOQUE, 446


def cielo():
    rnd = random.Random(7)
    im = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(im)
    pts = [(0, (10, 14, 44)), (.4, (22, 32, 82)), (.7, (52, 62, 124)), (.86, (110, 98, 158)), (1, (150, 130, 176))]
    for y in range(H):
        d.line([(0, y), (W, y)], fill=A.rampa(pts, round(min(1, y / 420) * 34) / 34) + (255,))
    for _ in range(260):
        x, y = rnd.randrange(W), int(rnd.random() ** 1.3 * 350)
        c = rnd.choice([(255, 255, 255), (206, 220, 255), (255, 236, 196)]); a = rnd.randint(90, 255)
        d.point((x, y), fill=c + (a,))
        if rnd.random() < .12:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                d.point((x + dx, y + dy), fill=c + (a // 3,))
    lx, ly = 66, 246
    im.alpha_composite(A.brillo((W, H), lx, ly, 80, (190, 205, 255), .55))
    s = 6
    m = Image.new("RGBA", (40 * s, 40 * s)); dm = ImageDraw.Draw(m)
    dm.ellipse([4 * s, 4 * s, 36 * s, 36 * s], fill=(244, 240, 214, 255))
    for cx, cy, r in ((14, 15, 4), (25, 24, 5), (26, 12, 2.4), (15, 27, 2.6)):
        dm.ellipse([(cx - r) * s, (cy - r) * s, (cx + r) * s, (cy + r) * s], fill=(221, 214, 190, 255))
    im.alpha_composite(m.resize((40, 40), Image.LANCZOS), (lx - 20, ly - 20))
    for cx, cy, w in ((300, 214, 100), (120, 292, 90), (320, 300, 80), (60, 120, 80)):
        c = Image.new("RGBA", (W, H)); dc = ImageDraw.Draw(c)
        for _ in range(16):
            x = cx + rnd.uniform(-w / 2, w / 2); r = rnd.uniform(5, 12) * (1 - abs(x - cx) / w)
            dc.ellipse([x - r * 2, cy - r, x + r * 2, cy + r * .6], fill=(150, 160, 214, 60))
        im.alpha_composite(c)
    return im


def main():
    rnd = random.Random(1)
    base = cielo()
    A.W, A.H = W, H - BLOQUE
    b = Image.new("RGBA", (A.W, A.H)); A.cerros(b); b = A.suelo(b)
    base.alpha_composite(b, (0, BLOQUE))
    A.H = H
    f = lambda n: os.path.join(A.FACH, n + "_night_lit.png")
    t = lambda n: os.path.join(A.TIEN, n + "_night.png")
    def edificio(ruta, x, nieve, derecha=False):
        w0 = Image.open(ruta).convert("RGBA").getbbox(); w0 = w0[2] - w0[0]
        x = x - w0 if derecha else x
        _, y, w, h = A.pega(base, ruta, x, PISO + 4, 1, nieve, rnd)
        base.alpha_composite(A.brillo((W, H), x + w / 2, PISO + 8, 44, (255, 200, 120), .32))
        return x if derecha else x + w
    x = edificio(f("facade_iglesia_inmaculada_vicuna"), 2, 3) + 1
    x = edificio(os.path.join(A.DECO, "decor_torre_bauer_night_lit.png"), x, 0) + 1
    x2 = edificio(t("store_panaderia_tomas"), W + 14, 4, True) - 1
    x2 = edificio(f("facade_municipalidad_vicuna"), x2, 4, True) - 1
    while x < x2 - 4:
        x = edificio(f("facade_casa_cultura_vicuna"), x, 4) + 1
        if x > x2 - 40: break
    A.montones(base, [(rnd.randint(0, W), PISO + 6, rnd.randint(14, 34), rnd.randint(3, 6)) for _ in range(14)])
    A.pega(base, os.path.join(A.PLAZA, "feria_dulces.png"), -10, SUELO + 2, 2, 3, rnd, 30, sombra=12)
    A.pega(base, os.path.join(A.PLAZA, "plaza_feria_telar.png"), 288, SUELO + 2, 2, 3, rnd, 30, sombra=12)
    base.alpha_composite(A.brillo((W, H), 34, SUELO, 50, (255, 206, 130), .4))
    base.alpha_composite(A.brillo((W, H), 326, SUELO, 50, (255, 206, 130), .4))
    farol = os.path.join(A.DECO, "street_lamp_vicuna_lit.png")
    for x in (68, 266):
        base.alpha_composite(A.brillo((W, H), x + 13, SUELO - 90, 64, (255, 206, 120), .6))
        base.alpha_composite(A.brillo((W, H), x + 13, SUELO + 12, 46, (255, 206, 130), .4))
        A.pega(base, farol, x, SUELO + 14, 2, 2, rnd, 34)
    A.montones(base, [(20, SUELO + 4, 24, 5), (82, SUELO + 16, 18, 5), (280, SUELO + 16, 18, 5), (334, SUELO + 4, 26, 4)])
    arb, pos = A.arbol()
    ax, ay = 180 - arb.width // 2, SUELO + 34 - arb.height
    so = Image.new("RGBA", (W, H))
    ImageDraw.Draw(so).ellipse([ax + 14, SUELO + 16, ax + arb.width - 14, SUELO + 44], fill=(48, 58, 124, 120))
    base.alpha_composite(so.filter(ImageFilter.GaussianBlur(3)))
    base.alpha_composite(arb, (ax, ay))
    pos_g = []
    A.cable(ImageDraw.Draw(base), [(-6, 322), (81, 330), (ax + 52, 334)], pos_g, 10)
    A.cable(ImageDraw.Draw(base), [(ax + arb.width - 52, 334), (279, 330), (366, 322)], pos_g, 10)
    for r, x, dy in [(A.regalo(38, 30, (196, 44, 58), (250, 214, 110), 1), 98, 48), (A.regalo(30, 24, (52, 120, 206), (240, 246, 255), 2), 134, 52),
                     (A.regalo(24, 34, (152, 74, 188), (255, 206, 90), 4), 192, 54), (A.regalo(44, 26, (58, 150, 92), (236, 70, 72), 3), 216, 50),
                     (A.regalo(26, 20, (240, 172, 60), (188, 40, 56), 5), 256, 56)]:
        som = Image.new("RGBA", (W, H)); ImageDraw.Draw(som).ellipse([x - 2, SUELO + dy - 5, x + r.width + 4, SUELO + dy + 4], fill=(48, 58, 124, 130))
        base.alpha_composite(som)
        base.alpha_composite(A.con_nieve(r, rnd, 1, ymax=0), (x, SUELO + dy - r.height))
    A.x3(base.convert("RGB"), "fondo_noche.png")
    todas = [(x + ax, y + ay) for x, y in pos] + pos_g
    for t in range(3):
        A.x3(A.bombillas((W, H), todas, t, 3), f"luces_{t}.png")
    aura = A.brillo((W, H), 180, ay + 10, 120, (255, 226, 140), .75)
    A.x3(aura, "aura_estrella.png")
    print("estrella:", 540, (ay + 10) * 3)

    enc = base.copy()
    for t in range(3):
        enc.alpha_composite(A.bombillas((W, H), todas, t, 3))
    enc.alpha_composite(aura); enc.alpha_composite(A.estrella(), (157, ay - 14))
    g = enc.resize((1080, 2022), Image.NEAREST).convert("RGB").crop((0, 102, 1080, 2022)).filter(ImageFilter.GaussianBlur(5))
    Image.blend(g, Image.new("RGB", g.size, (24, 26, 74)), .30).save(os.path.join(A.OUT, "fondo_saludo.jpg"), quality=92)

    # ráfaga que tapa toda la altura: dos mitades de la original, espejadas para que la unión no se note
    A.rafaga()
    p = os.path.join(A.OUT, "rafaga.png"); a = Image.open(p)
    alta = Image.new("RGBA", (a.width, 1920)); alta.paste(a, (0, 0)); alta.paste(a.transpose(Image.FLIP_TOP_BOTTOM), (0, 1080))
    alta.save(p)


if __name__ == "__main__":
    main()
