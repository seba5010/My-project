"""Maestro constructor v2 (chibi, dibujo propio, hoja completa 4x16).
Genera:
  - movimientos_npc_constructor.png (512x2048, 4x16 celdas 128x128)
  - npc_constructor_obra.png        (512x384, respalda version previa como *_v1.png)
  - npc_constructor_portrait.png    (104x104, respalda version previa como *_v1.png)
  - qa_constructor.png              (16 filas a 128 px con linea roja en y=122 y Mario)
Solo Python 3, numpy y Pillow. Render en recorte a 4x con cache de piezas.
"""
from pathlib import Path
import math
import shutil
import numpy as np
from PIL import Image, ImageDraw

BASE_DIR = Path(__file__).resolve().parent
MARIO_PATH = (
    BASE_DIR / '..' / '..' / '..' / 'Assets' / '_Projet'
    / 'Generated' / 'CharacterSprites' / 'mario'
    / 'movimientos_rnormal_reconstructed.png'
).resolve()

S = 4
SUELO = 121.3          # con borde ~0.65 el pixel inferior apoya justo en y=122
RNG = np.random.default_rng(7)

R = {
    'piel':   ['#7a442d', '#a3603e', '#c78257', '#e09f72', '#f1ba8e', '#fbd5b0'],
    'casco':  ['#8f5407', '#bd780a', '#e59f12', '#f9c026', '#ffda58', '#fff2a8'],
    'pelo':   ['#423d39', '#605a54', '#827c75', '#a6a099', '#c9c3bc', '#e6e1da'],
    'chal':   ['#7e2b08', '#b0430b', '#d95d10', '#f37722', '#ff9746', '#ffbb7d'],
    'cinta':  ['#7f8c89', '#a5b2aa', '#c9d4c7', '#e4ecdf', '#f5f9f0', '#ffffff'],
    'cam':    ['#1e2e49', '#2c4468', '#3e5c8a', '#5377a8', '#6e93c2', '#92b3d8'],
    'jean':   ['#1a2233', '#26324a', '#354566', '#475a81', '#5d729b', '#798fb5'],
    'cuero':  ['#3c2110', '#5b3419', '#7b4923', '#9a6131', '#b87e46', '#d39e63'],
    'bota':   ['#492910', '#6b4019', '#8e5926', '#af7537', '#ca9452', '#e0b37a'],
    'suela':  ['#1d1712', '#2b221a', '#3a2f25', '#4b3e32', '#5c4d3f', '#6e5e4e'],
    'metal':  ['#39434e', '#566470', '#798793', '#9caab4', '#c5d0d7', '#f2f7f9'],
    'mango':  ['#5b3413', '#7d4b1d', '#9e652c', '#bc8140', '#d59d5b', '#e9bb7f'],
    'madera': ['#5a3a1c', '#7b5228', '#9b6c38', '#ba894d', '#d3a668', '#e7c28b'],
    'caja':   ['#6e1814', '#9a241d', '#c5362c', '#e05044', '#f27467', '#ff9c8f'],
    'plano':  ['#2b4e78', '#3d6b9e', '#5389c2', '#7aa9d6', '#b0d0ec', '#e3f1fc'],
}
R = {k: np.array([[int(c[i:i + 2], 16) for i in (1, 3, 5)] for c in v], np.float32) for k, v in R.items()}
OUT = np.array([30.0, 19.0, 15.0], np.float32)


def gaussian_filter(a, s):
    if s <= 0.05:
        return a.astype(np.float32, copy=False)
    n = int(s * 3.0 + 1.0)
    xs = np.arange(-n, n + 1, dtype=np.float32)
    k = np.exp(-(xs * xs) / (2.0 * s * s))
    k /= k.sum()
    p = np.pad(a.astype(np.float32, copy=False), n, mode='edge')
    h, w = a.shape
    o = np.zeros((h, w + 2 * n), np.float32)
    for i, wt in enumerate(k):
        o += wt * p[i:i + h, :]
    q = np.zeros((h, w), np.float32)
    for i, wt in enumerate(k):
        q += wt * o[:, i:i + w]
    return q


def _hacer_ruido_base():
    g = gaussian_filter(RNG.standard_normal((128, 128)).astype(np.float32), 0.8)
    std = float(g.std())
    return g / (std if std > 1e-6 else 1.0)


NOISE_128 = _hacer_ruido_base()
_NOISE_CACHE = {}


def obtener_ruido(h, w, k):
    key = (h, w, k)
    arr = _NOISE_CACHE.get(key)
    if arr is not None:
        return arr
    if h <= 128 and w <= 128:
        base = NOISE_128[:h, :w]
    else:
        base = np.tile(NOISE_128, ((h + 127) // 128, (w + 127) // 128))[:h, :w]
    arr = np.kron(base, np.ones((k, k), np.float32))
    _NOISE_CACHE[key] = arr
    return arr


def edt_crop(mc, r):
    """Distancia euclidiana aproximada exacta al borde exterior en recorte pequeno."""
    ri = int(math.ceil(r))
    h, w = mc.shape
    d = np.where(mc, np.float32(1e4), np.float32(0.0))
    q = np.pad(d, 1, mode='constant', constant_values=np.float32(0.0))
    qh, qw = q.shape
    for i in range(1, qh):
        np.minimum(q[i], q[i - 1] + np.float32(1.0), out=q[i])
    for i in range(qh - 2, -1, -1):
        np.minimum(q[i], q[i + 1] + np.float32(1.0), out=q[i])
    q2 = q * q
    o = q2.copy()
    rmax = min(ri + 1, qw)
    for k in range(1, rmax):
        kk = np.float32(k * k)
        np.minimum(o[:, k:], q2[:, :-k] + kk, out=o[:, k:])
        np.minimum(o[:, :-k], q2[:, k:] + kk, out=o[:, :-k])
    return np.minimum(np.sqrt(o[1:-1, 1:-1]), np.float32(r))


def fuera_crop(mc, r):
    """Dilatacion circular exacta en recorte pequeno (sin huecos)."""
    ri = int(math.ceil(r))
    r2 = (r + 0.25) * (r + 0.25)
    h, w = mc.shape
    pad = ri + 1
    g = np.zeros((h + 2 * pad, w + 2 * pad), bool)
    for dy in range(-ri, ri + 1):
        rem = r2 - dy * dy
        if rem < 0.0:
            continue
        dx_max = int(math.floor(math.sqrt(rem)))
        ys0 = pad + dy
        for dx in range(-dx_max, dx_max + 1):
            xs0 = pad + dx
            g[ys0:ys0 + h, xs0:xs0 + w] |= mc
    return g[pad:pad + h, pad:pad + w]


def curva_catmull(pts, n=10):
    P = np.array(pts, np.float32)
    N = len(P)
    o = []
    ts = np.linspace(0.0, 1.0, n, endpoint=False, dtype=np.float32)
    for i in range(N):
        a, b, c, d = P[i - 1], P[i], P[(i + 1) % N], P[(i + 2) % N]
        t = ts[:, None]
        t2 = t * t
        t3 = t2 * t
        seg = 0.5 * (
            2.0 * b
            + (-a + c) * t
            + (2.0 * a - 5.0 * b + 4.0 * c - d) * t2
            + (-a + 3.0 * b - 3.0 * c + d) * t3
        )
        o.extend((float(p[0]), float(p[1])) for p in seg)
    return o


class Stamp:
    __slots__ = ('rgb', 'a', 'x0', 'y0')

    def __init__(self, rgb, a, x0, y0):
        self.rgb = rgb
        self.a = a
        self.x0 = x0
        self.y0 = y0


class Lienzo:
    def __init__(self, w=128, h=128, k=S, ox=0.0, oy=0.0):
        self.k, self.w, self.h = k, w, h
        self.ox, self.oy = ox, oy
        self.pw, self.ph = w * k, h * k
        self.rgb = np.zeros((self.ph, self.pw, 3), np.float32)
        self.a = np.zeros((self.ph, self.pw), np.float32)
        self.ruido = obtener_ruido(h, w, k)

    def T(self, pts):
        k, ox, oy = self.k, self.ox, self.oy
        return [((x + ox) * k, (y + oy) * k) for x, y in pts]

    def mask(self, fn):
        im = Image.new('L', (self.pw, self.ph), 0)
        fn(ImageDraw.Draw(im))
        return np.asarray(im) > 127

    def pinta(self, m, ramp, bulto=5.0, borde=0.82, ruido=0.035, tono=0.0, clip=None, veta=None, luz=(0.50, 0.66, 0.64)):
        if clip is not None:
            m = m & clip
        ys, xs = np.where(m)
        if not len(ys):
            return m
        k = self.k
        pad = int(math.ceil(max(borde * k, k * 2.0))) + 4
        y0 = max(int(ys.min()) - pad, 0)
        y1 = min(int(ys.max()) + pad + 1, self.ph)
        x0 = max(int(xs.min()) - pad, 0)
        x1 = min(int(xs.max()) + pad + 1, self.pw)
        mc = m[y0:y1, x0:x1]
        cc = clip[y0:y1, x0:x1] if clip is not None else None
        rgb_sub = self.rgb[y0:y1, x0:x1]
        a_sub = self.a[y0:y1, x0:x1]

        if borde > 0.0:
            oc = fuera_crop(mc, borde * k)
            if cc is not None:
                oc &= cc
            rgb_sub[oc] = OUT
            a_sub[oc] = 1.0

        r = max(1.0, float(bulto * k))
        e = np.clip(edt_crop(mc, r) / r, 0.0, 1.0)
        hgt = np.sqrt(np.maximum(0.0, 1.0 - (1.0 - e) ** 2)) * r
        hgt = gaussian_filter(hgt, max(0.6, k * 0.48))
        gy, gx = np.gradient(hgt)
        nrm = np.sqrt(gx * gx + gy * gy + 1.0)
        lx, ly, lz = luz
        lit = (gx * lx + gy * ly + lz) / nrm * 0.84 + 0.06
        if veta is None:
            if ruido > 0.0:
                lit = lit + self.ruido[y0:y1, x0:x1] * ruido
        else:
            lit = lit + veta[y0:y1, x0:x1]

        # Cuantizado suave a cuartos de escalon (estilo Mario/Conny)
        lit = np.clip(lit + tono, 0.0, 1.0) * 5.0
        lit = np.floor(lit * 4.0 + 0.5) * 0.25
        idx = np.clip(lit.astype(np.int32), 0, 4)
        frac = (lit - idx)[..., None]
        pal = R[ramp]
        col = pal[idx] * (1.0 - frac) + pal[idx + 1] * frac
        rgb_sub[mc] = col[mc]
        a_sub[mc] = 1.0
        return m

    def forma(self, pts, ramp, n=10, **kw):
        tpts = self.T(curva_catmull(pts, n=n))
        return self.pinta(self.mask(lambda d: d.polygon(tpts, fill=255)), ramp, **kw)

    def poli(self, pts, ramp, **kw):
        tpts = self.T(pts)
        return self.pinta(self.mask(lambda d: d.polygon(tpts, fill=255)), ramp, **kw)

    def elip(self, x, y, rx, ry, ramp, **kw):
        p = self.T([(x - rx, y - ry), (x + rx, y + ry)])
        box = (p[0][0], p[0][1], p[1][0], p[1][1])
        return self.pinta(self.mask(lambda d: d.ellipse(box, fill=255)), ramp, **kw)

    def tubo(self, pts, anchos, ramp, **kw):
        k = self.k

        def f(d):
            for (a, wa), (b, wb) in zip(zip(pts, anchos), zip(pts[1:], anchos[1:])):
                dist = math.hypot(b[0] - a[0], b[1] - a[1])
                steps = max(8, int(round(dist * 2.5)))
                for i in range(steps + 1):
                    t = i / steps
                    x = a[0] + (b[0] - a[0]) * t + self.ox
                    y = a[1] + (b[1] - a[1]) * t + self.oy
                    rad = wa + (wb - wa) * t
                    d.ellipse(((x - rad) * k, (y - rad) * k, (x + rad) * k, (y + rad) * k), fill=255)

        return self.pinta(self.mask(f), ramp, **kw)

    def plano(self, fn, col, a=1.0, clip=None):
        m = self.mask(fn)
        if clip is not None:
            m &= clip
        if not m.any():
            return m
        c = np.array(col, np.float32)
        if a >= 0.999:
            self.rgb[m] = c
            self.a[m] = 1.0
        else:
            self.rgb[m] = self.rgb[m] * (1.0 - a) + c * a
            if clip is None:
                self.a[m] = np.maximum(self.a[m], a)
        return m

    def linea(self, pts, w, col, a=1.0, clip=None):
        tpts = self.T(pts)
        lw = max(1, int(round(w * self.k)))
        return self.plano(lambda d: d.line(tpts, fill=255, width=lw, joint='curve'), col, a, clip)

    def disco(self, x, y, rx, ry, col, a=1.0, clip=None):
        p = self.T([(x - rx, y - ry), (x + rx, y + ry)])
        box = (p[0][0], p[0][1], p[1][0], p[1][1])
        return self.plano(lambda d: d.ellipse(box, fill=255), col, a, clip)

    def to_stamp(self):
        ys, xs = np.where(self.a > 0.001)
        if not len(ys):
            return None
        y0, y1 = int(ys.min()), int(ys.max()) + 1
        x0, x1 = int(xs.min()), int(xs.max()) + 1
        wx0 = x0 - int(round(self.ox * self.k))
        wy0 = y0 - int(round(self.oy * self.k))
        return Stamp(self.rgb[y0:y1, x0:x1].copy(), self.a[y0:y1, x0:x1].copy(), wx0, wy0)

    def pegar(self, stamp, dx=0.0, dy=0.0):
        if stamp is None:
            return
        sh, sw = stamp.a.shape
        tx = stamp.x0 + int(round((dx + self.ox) * self.k))
        ty = stamp.y0 + int(round((dy + self.oy) * self.k))
        tx0 = max(tx, 0)
        ty0 = max(ty, 0)
        tx1 = min(tx + sw, self.pw)
        ty1 = min(ty + sh, self.ph)
        if tx0 >= tx1 or ty0 >= ty1:
            return
        sx0 = tx0 - tx
        sy0 = ty0 - ty
        sx1 = sx0 + (tx1 - tx0)
        sy1 = sy0 + (ty1 - ty0)
        sa = stamp.a[sy0:sy1, sx0:sx1]
        sr = stamp.rgb[sy0:sy1, sx0:sx1]
        da = self.a[ty0:ty1, tx0:tx1]
        dr = self.rgb[ty0:ty1, tx0:tx1]
        oma = 1.0 - sa
        out_a = sa + da * oma
        inv = np.where(out_a > 1e-6, 1.0 / np.maximum(out_a, 1e-6), 0.0).astype(np.float32)
        self.rgb[ty0:ty1, tx0:tx1] = (sr * sa[..., None] + dr * (da * oma)[..., None]) * inv[..., None]
        self.a[ty0:ty1, tx0:tx1] = out_a

    def imagen(self, w, h):
        a_u8 = np.clip(self.a * 255.0, 0, 255).astype(np.uint8)
        pm_u8 = np.clip(self.rgb * self.a[..., None], 0, 255).astype(np.uint8)
        a_rs = np.asarray(Image.fromarray(a_u8).resize((w, h), Image.BOX), np.float32)
        pm_rs = np.asarray(Image.fromarray(pm_u8).resize((w, h), Image.LANCZOS), np.float32)
        rgb = np.clip(pm_rs / np.maximum(a_rs, 1.0)[..., None] * 255.0, 0, 255)
        al = np.where(a_rs > 112.0, 255, 0)
        rgb[al == 0] = 0
        return Image.fromarray(np.dstack([rgb, al]).astype(np.uint8), 'RGBA')


# ---------------- Helpers anatomicos y de herramientas ----------------

def rotar_pts(pts, ang_deg, cx=0.0, cy=0.0):
    a = math.radians(ang_deg)
    ca, sa = math.cos(a), math.sin(a)
    return [(cx + (x - cx) * ca - (y - cy) * sa, cy + (x - cx) * sa + (y - cy) * ca) for x, y in pts]


def puno_palma(L, m, rx=2.8, ry=2.6, tono=0.0):
    L.elip(m[0], m[1], rx, ry, 'piel', bulto=2.4, borde=0.68, tono=tono)


def puno_agarre(L, m, ang_deg, tono=0.0):
    """Dedos enrollados y pulgar encima del mango para mostrar agarre real."""
    a = math.radians(ang_deg)
    u = np.array([math.cos(a), -math.sin(a)], np.float32)
    v = np.array([math.sin(a), math.cos(a)], np.float32)
    c = np.array(m, np.float32)
    P = lambda i, j: (float(c[0] + u[0] * i + v[0] * j), float(c[1] + u[1] * i + v[1] * j))
    # Tres dedos abrazando el mango
    L.poli([P(-2.2, -1.9), P(2.2, -1.9), P(2.2, 2.0), P(-2.2, 2.0)], 'piel', bulto=1.8, borde=0.58, tono=tono + 0.04)
    for fi in (-0.8, 0.7):
        L.linea([P(fi, -1.5), P(fi, 1.7)], 0.38, (122, 68, 45), 0.75)
    # Pulgar cruzado en la parte superior del agarre
    L.elip(*P(0.9, -1.9), 1.45, 1.1, 'piel', bulto=1.3, borde=0.45, tono=tono + 0.09)


def brazo(L, h, c, m, mano=True, tono=0.0, frente_codo=True, rf=1.0):
    """Manga azul arremangada + antebrazo proporcionado + mano."""
    L.tubo([h, c], [3.6 * rf, 3.2 * rf], 'cam', bulto=3.0, borde=0.74, tono=tono)
    L.tubo([c, m], [2.65 * rf, 2.25 * rf], 'piel', bulto=2.4, borde=0.70, tono=tono)
    if frente_codo:
        vx, vy = m[0] - c[0], m[1] - c[1]
        d = max(1e-5, math.hypot(vx, vy))
        ex, ey = vx / d, vy / d
        qx, qy = -ey, ex
        px, py = c[0] + ex * 0.9, c[1] + ey * 0.9
        w = 3.55 * rf
        cuff = [
            (px + qx * w - ex * 1.1, py + qy * w - ey * 1.1),
            (px - qx * w - ex * 1.1, py - qy * w - ey * 1.1),
            (px - qx * (w * 0.92) + ex * 1.1, py - qy * (w * 0.92) + ey * 1.1),
            (px + qx * (w * 0.92) + ex * 1.1, py + qy * (w * 0.92) + ey * 1.1),
        ]
        L.poli(cuff, 'cam', bulto=1.3, borde=0.52, tono=tono + 0.14)
    if mano:
        puno_palma(L, m, 2.75 * rf, 2.55 * rf, tono=tono)


def martillo(L, mano, ang_deg, esc=1.0):
    """Martillo con cara plana de golpe en +v_down y una curva en -v_down."""
    a = math.radians(ang_deg)
    u = np.array([math.cos(a), -math.sin(a)], np.float32) * esc
    v = np.array([math.sin(a), math.cos(a)], np.float32) * esc  # apunta abajo cuando ang=0
    m = np.array(mano, np.float32)
    P = lambda i, j: (float(m[0] + u[0] * i + v[0] * j), float(m[1] + u[1] * i + v[1] * j))

    # Mango de madera + empunadura de cuero
    L.poli([P(-4.4, -1.15), P(14.2, -1.0), P(14.2, 1.0), P(-4.4, 1.15)], 'mango', bulto=1.3, borde=0.58)
    L.poli([P(-4.4, -1.3), P(0.9, -1.3), P(0.9, 1.3), P(-4.4, 1.3)], 'cuero', bulto=1.2, borde=0.50)

    # Cabeza metalica: cuello + una curva en -v_down
    cabeza = [
        P(11.1, 3.8), P(15.3, 3.8), P(15.3, -1.8),
        P(14.4, -4.6), P(12.6, -5.8), P(10.0, -5.3),
        P(11.4, -3.4), P(11.1, -1.8),
    ]
    L.poli(cabeza, 'metal', bulto=2.0, borde=0.62)
    # Cara plana de golpe en +v_down (la que impacta la estaca)
    L.poli([P(10.6, 3.7), P(15.8, 3.7), P(15.6, 5.85), P(10.8, 5.85)], 'metal', bulto=1.5, borde=0.58, tono=0.10)
    # Brillo sutil en la cara superior
    L.linea([P(11.5, 4.9), P(14.8, 4.9)], 0.45, (240, 246, 250), 0.7)


def estaca_dib(L, hund=0.0, x_c=92.3):
    y_top = 95.5 + hund
    w = 3.9
    x0, x1 = x_c - w, x_c + w
    veta = np.sin(np.arange(L.pw, dtype=np.float32) * (2.1 / L.k))[None, :] * 0.08
    veta = np.broadcast_to(veta, (L.ph, L.pw))
    L.poli([(x0, y_top + 1.0), (x1, y_top + 1.0), (x1 - 0.3, SUELO), (x0 + 0.3, SUELO)], 'madera', bulto=2.4, borde=0.72, veta=veta)
    # Tapa plana superior con ligero bisel
    L.poli([(x0 - 0.5, y_top - 0.6), (x1 + 0.5, y_top - 0.6), (x1 + 0.3, y_top + 1.8), (x0 - 0.3, y_top + 1.8)], 'madera', bulto=1.4, borde=0.58, tono=0.16)
    L.linea([(x0 + 0.5, y_top + 0.2), (x1 - 0.5, y_top + 0.2)], 0.35, (242, 210, 152), 0.7)


def destello(L, x, y):
    for a in range(0, 360, 45):
        r1 = 2.6
        r2 = 7.4 if a % 90 == 0 else 5.4
        q = math.radians(a + 14)
        p0 = (x + math.cos(q) * r1, y + math.sin(q) * r1)
        p1 = (x + math.cos(q) * r2, y + math.sin(q) * r2)
        L.linea([p0, p1], 1.75, (145, 78, 10))
        L.linea([p0, p1], 0.9, (255, 236, 128))


def plano_enrollado(L, cx, cy, ang_deg=25.0, largo=16.0):
    a = math.radians(ang_deg)
    u = np.array([math.cos(a), -math.sin(a)], np.float32)
    v = np.array([math.sin(a), math.cos(a)], np.float32)
    c = np.array([cx, cy], np.float32)
    P = lambda i, j: (float(c[0] + u[0] * i + v[0] * j), float(c[1] + u[1] * i + v[1] * j))
    hw = largo * 0.5
    L.poli([P(-hw, -2.5), P(hw, -2.5), P(hw, 2.5), P(-hw, 2.5)], 'plano', bulto=1.6, borde=0.55)
    # Cinta elastica al centro
    L.poli([P(-1.0, -2.65), P(1.0, -2.65), P(1.0, 2.65), P(-1.0, 2.65)], 'chal', bulto=1.0, borde=0.35)
    # Espiral del extremo derecho
    ex, ey = P(hw, 0.0)
    L.elip(ex, ey, 1.35, 2.45, 'cinta', bulto=1.0, borde=0.45, tono=0.1)
    L.disco(ex, ey, 0.55, 1.0, (56, 86, 124), 0.9)


def plano_abierto(L, cx, cy, w=25.0, h=14.0):
    x0, x1 = cx - w * 0.5, cx + w * 0.5
    y0, y1 = cy - h * 0.5, cy + h * 0.5
    L.poli([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], 'plano', bulto=2.2, borde=0.62, tono=0.04)
    # Rollos laterales
    for rx in (x0, x1):
        L.poli([(rx - 1.6, y0 - 0.6), (rx + 1.6, y0 - 0.6), (rx + 1.6, y1 + 0.6), (rx - 1.6, y1 + 0.6)], 'cinta', bulto=1.2, borde=0.50, tono=0.08)
    # Lineas esquematicas blancas de plano
    col_l = (232, 244, 255)
    L.linea([(x0 + 4.0, y0 + 3.2), (x1 - 4.0, y0 + 3.2)], 0.45, col_l, 0.85)
    L.linea([(x0 + 4.0, y0 + 3.2), (x0 + 4.0, y1 - 3.2)], 0.45, col_l, 0.85)
    L.linea([(x0 + 4.0, y1 - 3.2), (x1 - 4.0, y1 - 3.2)], 0.45, col_l, 0.85)
    L.linea([(x1 - 4.0, y0 + 3.2), (x1 - 4.0, y1 - 3.2)], 0.45, col_l, 0.85)
    L.linea([(x0 + 10.5, y0 + 3.2), (x0 + 10.5, y1 - 3.2)], 0.35, col_l, 0.75)
    L.linea([(x0 + 10.5, y0 + 7.2), (x1 - 4.0, y0 + 7.2)], 0.35, col_l, 0.75)


def dibujar_martillo_cinturon(L, x, y, lado=False):
    """Martillo pequeno asomando en la presilla del cinturon."""
    if lado:
        L.poli([(x - 6.8, y + 0.5), (x - 4.8, y + 0.5), (x - 5.2, y + 10.5), (x - 7.0, y + 10.5)], 'mango', bulto=1.0, borde=0.45)
        L.poli([(x - 8.4, y - 1.2), (x - 3.4, y - 1.2), (x - 3.4, y + 1.0), (x - 8.4, y + 1.0)], 'metal', bulto=1.1, borde=0.45)
    else:
        L.poli([(x + 8.6, y + 1.5), (x + 10.4, y + 1.5), (x + 10.2, y + 10.2), (x + 8.4, y + 10.2)], 'mango', bulto=1.0, borde=0.45)
        L.poli([(x + 7.0, y - 0.5), (x + 12.2, y - 0.5), (x + 12.2, y + 1.8), (x + 7.0, y + 1.8)], 'metal', bulto=1.1, borde=0.45)


# ---------------- Cache de piezas reutilizables ----------------

_CACHE = {}


def bota_stamp(vista='frente', ang_deg=0, tono=0.0, k=S):
    """Bota con suela cuya cota inferior local queda exactamente en y=0.0 antes de borde."""
    ang_q = int(round(ang_deg))
    tono_q = round(float(tono), 2)
    key = ('bota', vista, ang_q, tono_q, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(32, 28, k=k, ox=-48.0, oy=-104.0)  # centro (64, 121.3)
    cx, cy = 64.0, 121.3
    if vista == 'frente':
        cuerpo = [(-4.8, -1.6), (-4.4, -5.8), (-3.1, -8.4), (3.1, -8.4), (4.4, -5.8), (4.8, -1.6), (0.0, -0.9)]
        suela = [(-5.1, -2.1), (5.1, -2.1), (4.9, 0.0), (-4.9, 0.0)]
        L.forma([(cx + px, cy + py) for px, py in cuerpo], 'bota', bulto=3.0, borde=0.68, tono=tono_q)
        L.poli([(cx + px, cy + py) for px, py in suela], 'suela', bulto=1.2, borde=0.55, tono=tono_q)
        for ly in (-6.2, -4.5):
            L.linea([(cx - 1.6, cy + ly), (cx + 1.6, cy + ly - 0.3)], 0.55, (242, 224, 188))
    elif vista == 'espalda':
        cuerpo = [(-4.7, -1.7), (-4.4, -8.2), (4.4, -8.2), (4.7, -1.7), (0.0, -1.0)]
        suela = [(-5.0, -2.2), (5.0, -2.2), (4.8, 0.0), (-4.8, 0.0)]
        L.forma([(cx + px, cy + py) for px, py in cuerpo], 'bota', bulto=2.8, borde=0.68, tono=tono_q - 0.06)
        L.poli([(cx + px, cy + py) for px, py in suela], 'suela', bulto=1.2, borde=0.55, tono=tono_q)
        L.linea([(cx, cy - 7.4), (cx, cy - 2.6)], 0.48, (73, 41, 16), 0.75)
    elif vista == 'espalda_suela':
        # Pie que se levanta detras mostrando suela oscura
        cuerpo = [(-4.6, -2.4), (-4.2, -8.6), (4.2, -8.6), (4.6, -2.4)]
        suela = [(-4.8, -5.2), (4.8, -5.2), (4.5, 0.0), (-4.5, 0.0)]
        L.forma([(cx + px, cy + py) for px, py in cuerpo], 'bota', bulto=2.6, borde=0.68, tono=tono_q - 0.1)
        L.poli([(cx + px, cy + py) for px, py in suela], 'suela', bulto=1.4, borde=0.55, tono=-0.12)
        for ty in (-3.2, -1.6):
            L.linea([(cx - 3.0, cy + ty), (cx + 3.0, cy + ty)], 0.42, (28, 22, 18), 0.8)
    else:  # 'lado' mirando a la derecha
        cuerpo_raw = [(-4.0, -1.6), (-4.1, -8.4), (2.7, -8.4), (3.8, -5.5), (7.2, -4.4), (7.8, -1.5), (1.8, -0.8)]
        suela_raw = [(-4.3, -2.1), (8.0, -2.1), (7.8, 0.0), (-4.1, 0.0)]
        sr = rotar_pts(suela_raw, ang_q, 1.5, -1.0)
        br = rotar_pts(cuerpo_raw, ang_q, 1.5, -1.0)
        dy_fix = -max(py for _, py in sr)
        L.forma([(cx + px, cy + py + dy_fix) for px, py in br], 'bota', bulto=3.0, borde=0.68, tono=tono_q)
        L.poli([(cx + px, cy + py + dy_fix) for px, py in sr], 'suela', bulto=1.2, borde=0.55, tono=tono_q)
        laces = rotar_pts([(0.9, -6.3), (3.4, -5.6), (1.3, -4.7), (4.0, -4.0)], ang_q, 1.5, -1.0)
        L.linea([(cx + laces[0][0], cy + laces[0][1] + dy_fix), (cx + laces[1][0], cy + laces[1][1] + dy_fix)], 0.52, (242, 224, 188))
        L.linea([(cx + laces[2][0], cy + laces[2][1] + dy_fix), (cx + laces[3][0], cy + laces[3][1] + dy_fix)], 0.52, (242, 224, 188))
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def _ojo_mario(L, ex, ey, estado='abiertos', mirada=(0.0, 0.0), lado=False):
    mx, my = mirada
    if estado == 'cerrados':
        rx = 2.1 if lado else 2.8
        L.linea([(ex - rx, ey + 0.8), (ex - rx * 0.45, ey - 1.1), (ex + rx * 0.45, ey - 1.1), (ex + rx, ey + 0.8)], 1.05, (48, 26, 18))
        return
    if lado:
        # Ojo de perfil expresivo y limpio
        L.disco(ex, ey, 2.35, 3.25, (250, 246, 238))
        L.disco(ex + 0.55 + mx * 0.5, ey + 0.25 + my * 0.4, 1.55, 2.45, (72, 42, 22))
        L.disco(ex + 0.55 + mx * 0.5, ey + 0.9 + my * 0.4, 1.0, 1.2, (148, 92, 46))
        L.disco(ex + 0.65 + mx * 0.5, ey + 0.35 + my * 0.4, 0.85, 1.35, (24, 12, 8))
        L.disco(ex - 0.1 + mx * 0.3, ey - 0.85, 0.72, 0.78, (255, 255, 255))
        # Arco superior oscuro definido (estilo Mario)
        L.linea([(ex - 2.2, ey - 1.9), (ex + 0.2, ey - 3.3), (ex + 2.3, ey - 2.0)], 1.1, (44, 24, 16))
        # Sombra sutil inferior (no aro negro grueso)
        L.linea([(ex - 1.4, ey + 3.0), (ex + 1.5, ey + 3.0)], 0.35, (140, 88, 60), 0.55)
    else:
        L.disco(ex, ey + 0.1, 2.95, 3.25, (250, 247, 240))
        L.disco(ex + mx * 0.75, ey + 0.3 + my * 0.55, 2.05, 2.55, (72, 42, 22))
        L.disco(ex + mx * 0.75, ey + 0.95 + my * 0.55, 1.25, 1.3, (152, 94, 48))
        L.disco(ex + mx * 0.75, ey + 0.35 + my * 0.55, 1.05, 1.35, (24, 12, 8))
        L.disco(ex - 0.8 + mx * 0.45, ey - 0.85 + my * 0.3, 0.82, 0.82, (255, 255, 255))
        L.disco(ex + 0.85 + mx * 0.45, ey + 1.15 + my * 0.3, 0.38, 0.38, (255, 255, 255), 0.75)
        # Parpado/arco superior nitido estilo Mario
        L.linea([(ex - 3.05, ey - 1.2), (ex - 1.2, ey - 3.1), (ex + 1.2, ey - 3.1), (ex + 3.05, ey - 1.2)], 1.05, (44, 24, 16))
        # Borde inferior muy fino para nitidez sin endurecer
        L.linea([(ex - 2.0, ey + 3.1), (ex + 2.0, ey + 3.1)], 0.32, (140, 88, 60), 0.5)


def casco_frente_draw(L, x, y, g=0.0):
    c = L.forma([
        (x - 15.6, y - 7.5), (x - 15.3, y - 15.2), (x - 10.6, y - 23.0),
        (x, y - 26.2), (x + 10.6, y - 23.0), (x + 15.3, y - 15.2),
        (x + 15.6, y - 7.5), (x, y - 10.2),
    ], 'casco', bulto=9.5, borde=0.80, ruido=0.015)
    for q in (-1, 1):
        L.linea([(x + q * 7.8 + g * 0.3, y - 23.6), (x + q * 9.5 + g * 0.45, y - 16.0), (x + q * 9.4 + g * 0.55, y - 10.2)], 0.75, (182, 114, 10), 0.72, c)
    # Nervadura central superior
    L.forma([
        (x - 2.7 + g * 0.45, y - 27.2), (x + 2.7 + g * 0.45, y - 27.2),
        (x + 3.4 + g * 0.7, y - 17.5), (x + 3.0 + g * 0.7, y - 10.6),
        (x - 3.0 + g * 0.7, y - 10.6), (x - 3.4 + g * 0.7, y - 17.5),
    ], 'casco', bulto=2.2, borde=0.50, tono=0.10, ruido=0.01)
    # Visera frontal mas cenida
    L.forma([
        (x - 17.2, y - 7.8), (x - 11.2, y - 10.8), (x + g * 0.6, y - 11.8),
        (x + 11.2, y - 10.8), (x + 17.2, y - 7.8), (x + 16.2, y - 5.5),
        (x + 9.2, y - 7.2), (x + g * 0.6, y - 7.8), (x - 9.2, y - 7.2), (x - 16.2, y - 5.5),
    ], 'casco', bulto=2.0, borde=0.72, tono=0.03, ruido=0.01)
    # Brillos arriba-izquierda y pequeno emblema
    L.disco(x - 7.6, y - 19.2, 2.2, 2.8, (255, 252, 224), 0.85, c)
    L.disco(x - 5.3, y - 22.0, 1.0, 0.85, (255, 252, 224), 0.8, c)
    L.elip(x + g * 0.7, y - 15.2, 2.8, 2.8, 'cinta', bulto=1.8, borde=0.52)
    L.linea([(x - 1.4 + g * 0.7, y - 15.1), (x - 0.3 + g * 0.7, y - 13.9), (x + 1.6 + g * 0.7, y - 16.6)], 0.85, (196, 68, 14))


def cabeza_frente_stamp(ojos='abiertos', boca='sonrisa', giro=0.0, ceja='normal', mirada=(0.0, 0.0), k=S):
    gq = round(float(giro), 1)
    mq = (round(float(mirada[0]), 1), round(float(mirada[1]), 1))
    key = ('cab_f', ojos, boca, gq, ceja, mq, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(62, 66, k=k, ox=-33.0, oy=-11.0)  # centro (64, 46)
    x, y = 64.0, 46.0
    g = gq

    # Orejas
    for q in (-1, 1):
        L.elip(x + q * 14.0 + g * 0.4, y + 2.2, 2.7, 3.7, 'piel', bulto=2.2, borde=0.72)
        L.disco(x + q * 13.8 + g * 0.4, y + 2.5, 1.1, 1.7, (158, 92, 60), 0.55)

    # Patillas canosas ordenadas
    for q in (-1, 1):
        L.forma([
            (x + q * 13.4, y - 6.8), (x + q * 14.6, y + 0.5),
            (x + q * 12.6, y + 7.2), (x + q * 10.6, y + 3.0), (x + q * 10.6, y - 6.2),
        ], 'pelo', bulto=2.4, borde=0.58, ruido=0.07, tono=0.14)

    # Contorno facial mas fino y proporcionado (estilo Mario)
    cara = L.forma([
        (x - 13.4, y - 7.0), (x - 13.5, y + 2.6), (x - 11.4, y + 10.6),
        (x - 5.2, y + 15.6), (x, y + 16.4), (x + 5.2, y + 15.6),
        (x + 11.4, y + 10.6), (x + 13.5, y + 2.6), (x + 13.4, y - 7.0), (x, y - 11.5),
    ], 'piel', bulto=8.2, borde=0.78, ruido=0.015, tono=0.05)

    # Sombra proyectada por la visera sobre la frente
    L.plano(lambda d: d.ellipse(L.T([(x - 15.0, y - 11.5), (x + 15.0, y - 4.8)])[0] + L.T([(x - 15.0, y - 11.5), (x + 15.0, y - 4.8)])[1], fill=255), (124, 68, 42), 0.24, cara)

    # Barba corta de unos dias MUY suave SOLO en mandibula y menton
    barba_pts = L.T(curva_catmull([
        (x - 12.4, y + 9.2), (x - 10.8, y + 12.0), (x - 5.2, y + 15.8),
        (x, y + 16.5), (x + 5.2, y + 15.8), (x + 10.8, y + 12.0),
        (x + 12.4, y + 9.2), (x + 7.8, y + 12.8), (x, y + 13.2), (x - 7.8, y + 12.8),
    ], n=8))
    L.plano(lambda d: d.polygon(barba_pts, fill=255), (112, 86, 70), 0.20, cara)

    # Rubor suave en mejillas
    for q in (-1, 1):
        L.disco(x + q * 8.6 + g * 0.7, y + 6.4, 2.5, 1.5, (230, 118, 90), 0.28, cara)

    # Ojos y cejas separadas de la barba
    for q in (-1, 1):
        ex, ey = x + q * 5.9 + g * 1.1, y + 2.0
        _ojo_mario(L, ex, ey, estado=ojos, mirada=mq, lado=False)
        dy_c = 0.0
        if ceja == 'pensar':
            dy_c = -1.0 if q > 0 else 0.7
        elif ceja == 'aha':
            dy_c = -1.3 if q > 0 else -0.3
        ceja_pts = [
            (ex - q * 3.1, ey - 4.4 + dy_c),
            (ex, ey - 5.6 + dy_c),
            (ex + q * 3.5, ey - 4.4 + dy_c * 0.7),
            (ex + q * 3.2, ey - 3.2 + dy_c * 0.7),
            (ex, ey - 4.1 + dy_c),
            (ex - q * 2.8, ey - 3.1 + dy_c),
        ]
        L.forma(ceja_pts, 'pelo', bulto=1.2, borde=0.42, tono=0.14)

    # Nariz suave sin anillo negro grueso
    L.disco(x + g * 1.4, y + 7.1, 2.3, 1.35, (148, 82, 54), 0.35, cara)
    L.elip(x + g * 1.4, y + 6.4, 2.2, 1.75, 'piel', bulto=1.9, borde=0.28, tono=0.10)
    L.disco(x - 0.5 + g * 1.4, y + 5.8, 0.75, 0.55, (255, 224, 198), 0.65, cara)

    # Boca (visible debajo del bigote)
    if boca == 'risa':
        L.forma([
            (x - 4.5 + g * 0.8, y + 11.4), (x + 4.5 + g * 0.8, y + 11.4),
            (x + 2.8 + g * 0.8, y + 14.9), (x - 2.8 + g * 0.8, y + 14.9),
        ], 'suela', bulto=2.0, borde=0.42)
        L.poli([
            (x - 3.4 + g * 0.8, y + 11.6), (x + 3.4 + g * 0.8, y + 11.6),
            (x + 3.0 + g * 0.8, y + 12.8), (x - 3.0 + g * 0.8, y + 12.8),
        ], 'cinta', bulto=1.2, borde=0.0)
        # Lengua calida al fondo
        L.disco(x + g * 0.8, y + 14.0, 1.9, 0.9, (214, 102, 96), 0.9)
    elif boca == 'pensar':
        L.linea([(x - 2.2 + g * 0.8, y + 13.0), (x + 0.5 + g * 0.8, y + 12.7), (x + 2.6 + g * 0.8, y + 12.1)], 0.72, (98, 46, 32))
    else:
        L.linea([(x - 2.8 + g * 0.8, y + 12.6), (x + g * 0.8, y + 13.6), (x + 2.8 + g * 0.8, y + 12.6)], 0.78, (98, 46, 32))

    # Bigote canoso claro y definido (contraste claro sobre la barba)
    dy_b = -0.5 if boca == 'risa' else 0.0
    for q in (-1, 1):
        L.forma([
            (x + g * 1.1, y + 8.5 + dy_b),
            (x + q * 3.8 + g * 1.0, y + 8.1 + dy_b),
            (x + q * 7.6 + g * 0.8, y + 10.2 + dy_b),
            (x + q * 8.6 + g * 0.8, y + 12.0 + dy_b),
            (x + q * 5.2 + g * 0.8, y + 11.7 + dy_b),
            (x + g * 1.1, y + 10.7 + dy_b),
        ], 'pelo', bulto=1.8, borde=0.45, ruido=0.05, tono=0.22)

    casco_frente_draw(L, x, y, g)
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def cabeza_espalda_stamp(k=S):
    key = ('cab_e', k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(62, 66, k=k, ox=-33.0, oy=-11.0)
    x, y = 64.0, 46.0

    # Orejas asomando
    for q in (-1, 1):
        L.elip(x + q * 14.0, y + 2.2, 2.7, 3.6, 'piel', bulto=2.2, borde=0.72)

    # Cabello canoso posterior cubriendo toda la nuca (sin rasgos faciales)
    L.forma([
        (x - 13.8, y - 6.8), (x - 13.6, y + 4.8), (x - 10.6, y + 11.6),
        (x - 4.0, y + 13.2), (x + 4.0, y + 13.2), (x + 10.6, y + 11.6),
        (x + 13.6, y + 4.8), (x + 13.8, y - 6.8), (x, y - 10.5),
    ], 'pelo', bulto=7.5, borde=0.78, ruido=0.09, tono=0.04)
    # Textura sutil de mechones
    for sx in (-6.0, -2.0, 2.0, 6.0):
        L.linea([(x + sx, y - 4.0), (x + sx * 0.9, y + 10.5)], 0.48, (76, 70, 65), 0.35)

    # Casco visto por detras
    c = L.forma([
        (x - 15.6, y - 7.5), (x - 15.3, y - 15.2), (x - 10.6, y - 23.0),
        (x, y - 26.2), (x + 10.6, y - 23.0), (x + 15.3, y - 15.2),
        (x + 15.6, y - 7.5), (x, y - 9.2),
    ], 'casco', bulto=9.5, borde=0.80, ruido=0.015)
    L.forma([
        (x - 2.6, y - 27.0), (x + 2.6, y - 27.0), (x + 3.0, y - 10.0), (x - 3.0, y - 10.0),
    ], 'casco', bulto=2.2, borde=0.48, tono=0.08, ruido=0.01)
    # Borde trasero del casco + ajuste de nuca
    L.forma([
        (x - 16.4, y - 7.2), (x, y - 9.5), (x + 16.4, y - 7.2),
        (x + 15.8, y - 5.0), (x, y - 6.4), (x - 15.8, y - 5.0),
    ], 'casco', bulto=1.9, borde=0.70, tono=-0.04, ruido=0.01)
    L.poli([(x - 7.5, y - 5.6), (x + 7.5, y - 5.6), (x + 6.5, y - 3.0), (x - 6.5, y - 3.0)], 'suela', bulto=1.1, borde=0.45)
    L.elip(x, y - 4.3, 2.0, 1.8, 'suela', bulto=1.0, borde=0.40, tono=0.14)
    L.disco(x - 7.2, y - 19.0, 2.0, 2.6, (255, 252, 224), 0.72, c)
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def cabeza_lado_stamp(boca='sonrisa', mirada=(0.0, 0.0), k=S):
    mq = (round(float(mirada[0]), 1), round(float(mirada[1]), 1))
    key = ('cab_l', boca, mq, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(64, 66, k=k, ox=-32.0, oy=-11.0)
    x, y = 64.0, 46.0

    # Nuca/cabello canoso
    L.forma([
        (x - 13.0, y - 6.5), (x - 14.0, y + 2.5), (x - 11.0, y + 10.2),
        (x - 5.0, y + 10.0), (x - 3.4, y - 4.5),
    ], 'pelo', bulto=4.0, borde=0.74, ruido=0.08, tono=0.08)

    # Perfil facial limpio
    cara = L.forma([
        (x - 8.6, y - 8.2), (x - 8.2, y + 5.8), (x - 4.2, y + 13.6),
        (x + 2.0, y + 16.4), (x + 8.6, y + 15.6), (x + 11.8, y + 10.8),
        (x + 12.2, y + 2.2), (x + 11.8, y - 6.6), (x + 2.0, y - 11.5),
    ], 'piel', bulto=7.8, borde=0.78, ruido=0.015, tono=0.04)

    # Sombra bajo visera
    L.plano(lambda d: d.polygon(L.T([(x - 10.0, y - 12.0), (x + 14.0, y - 12.0), (x + 14.0, y - 5.2), (x - 10.0, y - 6.5)]), fill=255), (124, 68, 42), 0.24, cara)

    # Barba suave en mandibula inferior
    bp = L.T(curva_catmull([
        (x - 6.4, y + 8.2), (x - 3.8, y + 13.6), (x + 2.0, y + 16.5),
        (x + 8.6, y + 15.7), (x + 11.8, y + 11.0), (x + 5.5, y + 11.4),
    ], n=8))
    L.plano(lambda d: d.polygon(bp, fill=255), (112, 86, 70), 0.20, cara)

    # Oreja y patilla
    L.forma([
        (x - 3.8, y - 5.0), (x - 3.0, y + 1.0), (x - 5.2, y + 7.2), (x - 7.6, y + 4.0), (x - 7.2, y - 5.0),
    ], 'pelo', bulto=2.0, borde=0.45, tono=0.12)
    L.elip(x - 6.2, y + 2.4, 2.8, 3.8, 'piel', bulto=2.2, borde=0.68)
    L.disco(x - 6.0, y + 2.8, 1.1, 1.8, (154, 88, 56), 0.65)

    # Mejilla
    L.disco(x + 3.2, y + 6.8, 2.4, 1.5, (230, 118, 90), 0.28, cara)

    # Ojo expresivo de perfil y ceja
    ex, ey = x + 7.0, y + 2.0
    _ojo_mario(L, ex, ey, estado='abiertos', mirada=mq, lado=True)
    L.forma([
        (ex - 3.6, ey - 4.0), (ex, ey - 5.5), (ex + 3.2, ey - 4.3),
        (ex + 3.0, ey - 3.0), (ex, ey - 4.0), (ex - 3.3, ey - 2.9),
    ], 'pelo', bulto=1.2, borde=0.40, tono=0.14)

    # Nariz suave de perfil
    L.elip(x + 12.6, y + 6.2, 2.5, 1.9, 'piel', bulto=1.8, borde=0.52, tono=0.09)

    # Boca
    if boca == 'esfuerzo':
        L.linea([(x + 6.6, y + 12.6), (x + 11.2, y + 12.2)], 0.72, (98, 46, 32))
    else:
        L.linea([(x + 6.6, y + 12.8), (x + 9.4, y + 13.4), (x + 11.4, y + 12.4)], 0.72, (98, 46, 32))

    # Bigote canoso claro separado de la barba
    L.forma([
        (x + 13.4, y + 8.6), (x + 8.4, y + 8.3), (x + 3.6, y + 10.6),
        (x + 2.8, y + 12.4), (x + 7.2, y + 11.9), (x + 12.8, y + 11.0),
    ], 'pelo', bulto=1.8, borde=0.45, ruido=0.05, tono=0.22)

    # Casco cenido de perfil
    c = L.forma([
        (x - 14.5, y - 7.4), (x - 14.4, y - 15.0), (x - 9.4, y - 22.8),
        (x - 0.5, y - 26.0), (x + 8.8, y - 22.6), (x + 13.4, y - 14.8),
        (x + 13.6, y - 7.5), (x, y - 9.6),
    ], 'casco', bulto=9.5, borde=0.80, ruido=0.015)
    L.linea([(x - 11.0, y - 20.4), (x - 1.5, y - 23.4), (x + 10.2, y - 19.0)], 0.72, (182, 114, 10), 0.7, c)
    L.linea([(x - 4.8, y - 23.2), (x - 5.2, y - 9.4)], 0.72, (182, 114, 10), 0.55, c)
    L.forma([
        (x - 15.8, y - 7.8), (x, y - 10.6), (x + 12.6, y - 9.4),
        (x + 19.8, y - 5.6), (x + 18.2, y - 4.2), (x + 10.4, y - 6.4),
        (x, y - 7.2), (x - 15.2, y - 5.5),
    ], 'casco', bulto=1.9, borde=0.72, tono=0.04, ruido=0.01)
    L.disco(x - 6.2, y - 19.0, 2.0, 2.5, (255, 252, 224), 0.85, c)
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def _cuello_draw(L, x, y, espalda=False):
    L.poli([(x - 4.3, y - 7.0), (x + 4.3, y - 7.0), (x + 4.6, y + 1.8), (x - 4.6, y + 1.8)], 'piel', bulto=3.0, borde=0.68, tono=-0.05)
    if not espalda:
        L.linea([(x - 3.6, y - 4.5), (x, y - 3.5), (x + 3.6, y - 4.5)], 1.2, (124, 68, 42), 0.45)


def torso_frente_stamp(con_martillo_cint=False, k=S):
    key = ('tor_f', con_martillo_cint, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(46, 46, k=k, ox=-41.0, oy=-58.0)  # centro x=64, hombros y=67
    x, y = 64.0, 67.0
    _cuello_draw(L, x, y, espalda=False)

    # Camisa azul
    L.forma([
        (x - 11.2, y + 2.2), (x - 6.0, y - 0.6), (x + 6.0, y - 0.6), (x + 11.2, y + 2.2),
        (x + 11.5, y + 13.0), (x + 10.6, y + 24.5), (x - 10.6, y + 24.5), (x - 11.5, y + 13.0),
    ], 'cam', bulto=6.0, borde=0.78)
    # Escote en V y cuello de camisa
    L.poli([(x - 4.0, y - 0.6), (x + 4.0, y - 0.6), (x, y + 5.2)], 'piel', bulto=2.2, borde=0.45, tono=-0.06)
    for q in (-1, 1):
        L.poli([(x + q * 4.8, y - 1.6), (x + q * 0.5, y + 5.0), (x + q * 4.2, y + 6.8), (x + q * 7.2, y + 0.6)], 'cam', bulto=1.6, borde=0.52, tono=0.14)

    # Chaleco naranja abierto con cintas reflectantes
    for q in (-1, 1):
        ch = L.forma([
            (x + q * 11.4, y + 2.0), (x + q * 6.4, y + 0.6), (x + q * 2.4, y + 8.4),
            (x + q * 2.1, y + 22.8), (x + q * 6.2, y + 23.6), (x + q * 11.6, y + 22.8),
            (x + q * 11.9, y + 12.0),
        ], 'chal', bulto=4.8, borde=0.68, ruido=0.04)
        L.poli([(x + q * 6.5, y - 1.0), (x + q * 9.3, y - 1.0), (x + q * 8.6, y + 24.8), (x + q * 5.8, y + 24.8)], 'cinta', bulto=1.8, borde=0.30, clip=ch)
        L.poli([(x + q * 1.0, y + 15.2), (x + q * 13.0, y + 14.5), (x + q * 13.0, y + 17.5), (x + q * 1.0, y + 18.2)], 'cinta', bulto=1.8, borde=0.30, clip=ch)

    L.linea([(x, y + 6.8), (x, y + 22.0)], 0.55, (30, 46, 73), 0.85)
    for by in (9.8, 17.6):
        L.disco(x, y + by, 0.72, 0.72, (232, 238, 244))

    # Cinturon y bolsos compactos (no tapan piernas)
    by = 90.8
    if con_martillo_cint:
        dibujar_martillo_cinturon(L, x, by, lado=False)
    L.poli([(x - 11.4, by - 2.0), (x + 11.4, by - 2.0), (x + 11.2, by + 1.8), (x - 11.2, by + 1.8)], 'cuero', bulto=1.8, borde=0.68)
    L.poli([(x - 2.8, by - 2.2), (x + 2.8, by - 2.2), (x + 2.8, by + 2.0), (x - 2.8, by + 2.0)], 'metal', bulto=1.2, borde=0.52)
    L.poli([(x - 1.3, by - 0.9), (x + 1.3, by - 0.9), (x + 1.3, by + 0.7), (x - 1.3, by + 0.7)], 'cuero', bulto=0.9, borde=0.0, tono=-0.2)
    # Mango de destornillador en bolsillo izquierdo
    L.poli([(x - 10.2, by - 4.8), (x - 8.4, by - 4.8), (x - 8.6, by + 0.6), (x - 10.0, by + 0.6)], 'chal', bulto=1.0, borde=0.45)
    for q, w in ((-1, 4.2), (1, 3.8)):
        px = x + q * 8.1
        L.forma([(px - w, by + 0.2), (px + w, by + 0.2), (px + w * 0.88, by + 5.6), (px, by + 6.9), (px - w * 0.88, by + 5.6)], 'cuero', bulto=2.4, borde=0.58, tono=0.05)
        L.poli([(px - w, by - 0.2), (px + w, by - 0.2), (px + w * 0.88, by + 2.6), (px - w * 0.88, by + 2.6)], 'cuero', bulto=1.3, borde=0.45, tono=0.14)
        L.disco(px, by + 1.6, 0.65, 0.65, (244, 214, 120))
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def torso_espalda_stamp(con_martillo_cint=False, k=S):
    key = ('tor_e', con_martillo_cint, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(46, 46, k=k, ox=-41.0, oy=-58.0)
    x, y = 64.0, 67.0
    _cuello_draw(L, x, y, espalda=True)

    # Cuello azul y espalda del chaleco naranja cerrado
    L.forma([
        (x - 11.2, y + 2.2), (x - 6.0, y - 0.6), (x + 6.0, y - 0.6), (x + 11.2, y + 2.2),
        (x + 11.5, y + 13.0), (x + 10.6, y + 24.5), (x - 10.6, y + 24.5), (x - 11.5, y + 13.0),
    ], 'cam', bulto=6.0, borde=0.78)
    ch = L.forma([
        (x - 11.6, y + 2.0), (x - 6.2, y + 0.8), (x + 6.2, y + 0.8), (x + 11.6, y + 2.0),
        (x + 11.9, y + 12.0), (x + 11.4, y + 22.8), (x - 11.4, y + 22.8), (x - 11.9, y + 12.0),
    ], 'chal', bulto=6.0, borde=0.72, ruido=0.04)
    for q in (-1, 1):
        L.poli([(x + q * 5.8, y - 0.6), (x + q * 8.8, y - 0.6), (x + q * 8.3, y + 24.5), (x + q * 5.3, y + 24.5)], 'cinta', bulto=1.8, borde=0.30, clip=ch)
    L.poli([(x - 12.6, y + 14.8), (x + 12.6, y + 14.8), (x + 12.6, y + 17.8), (x - 12.6, y + 17.8)], 'cinta', bulto=1.8, borde=0.30, clip=ch)

    by = 90.8
    if con_martillo_cint:
        dibujar_martillo_cinturon(L, x, by, lado=False)
    L.poli([(x - 11.4, by - 2.0), (x + 11.4, by - 2.0), (x + 11.2, by + 1.8), (x - 11.2, by + 1.8)], 'cuero', bulto=1.8, borde=0.68)
    for q in (-1, 1):
        px = x + q * 8.1
        L.forma([(px - 3.6, by + 0.2), (px + 3.6, by + 0.2), (px + 3.1, by + 5.6), (px, by + 6.8), (px - 3.1, by + 5.6)], 'cuero', bulto=2.2, borde=0.55, tono=-0.04)
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def torso_lado_stamp(con_martillo_cint=True, k=S):
    key = ('tor_l', con_martillo_cint, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(40, 46, k=k, ox=-44.0, oy=-58.0)
    x, y = 64.0, 67.0
    _cuello_draw(L, x + 0.5, y, espalda=False)

    L.forma([
        (x - 8.2, y + 2.0), (x - 1.5, y - 0.5), (x + 5.4, y + 1.0),
        (x + 8.4, y + 8.8), (x + 8.6, y + 17.5), (x + 7.6, y + 24.5),
        (x - 7.8, y + 24.5), (x - 8.8, y + 13.0),
    ], 'cam', bulto=6.0, borde=0.78)
    ch = L.forma([
        (x - 8.6, y + 2.0), (x - 1.8, y + 0.2), (x + 3.6, y + 1.2),
        (x + 5.9, y + 8.8), (x + 6.0, y + 22.8), (x - 8.4, y + 23.2), (x - 9.2, y + 13.0),
    ], 'chal', bulto=5.6, borde=0.70, ruido=0.04)
    L.poli([(x - 4.6, y - 1.0), (x - 1.5, y - 1.0), (x - 1.0, y + 24.5), (x - 4.1, y + 24.5)], 'cinta', bulto=1.8, borde=0.30, clip=ch)
    L.poli([(x - 10.5, y + 14.8), (x + 8.0, y + 14.0), (x + 8.0, y + 17.2), (x - 10.5, y + 18.0)], 'cinta', bulto=1.8, borde=0.30, clip=ch)

    by = 90.8
    if con_martillo_cint:
        dibujar_martillo_cinturon(L, x, by, lado=True)
    L.poli([(x - 8.8, by - 2.0), (x + 8.4, by - 2.0), (x + 8.2, by + 1.8), (x - 8.6, by + 1.8)], 'cuero', bulto=1.8, borde=0.68)
    L.forma([(x - 5.4, by + 0.2), (x + 3.2, by + 0.2), (x + 2.6, by + 5.8), (x - 1.1, by + 7.2), (x - 4.8, by + 5.8)], 'cuero', bulto=2.4, borde=0.58, tono=0.05)
    L.poli([(x - 5.4, by - 0.2), (x + 3.2, by - 0.2), (x + 2.9, by + 2.6), (x - 5.1, by + 2.6)], 'cuero', bulto=1.3, borde=0.45, tono=0.14)
    L.disco(x - 1.1, by + 1.6, 0.65, 0.65, (244, 214, 120))
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def caja_herramientas_stamp(k=S):
    key = ('caja', k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(32, 26, k=k, ox=-48.0, oy=-100.0)  # centro x=64, bottom=121.3
    cx, yb = 64.0, 121.3
    # Asa metalica superior
    L.linea([(cx - 4.2, yb - 12.2), (cx - 4.2, yb - 15.2), (cx + 4.2, yb - 15.2), (cx + 4.2, yb - 12.2)], 1.35, (30, 19, 15))
    L.linea([(cx - 4.2, yb - 12.2), (cx - 4.2, yb - 15.2), (cx + 4.2, yb - 15.2), (cx + 4.2, yb - 12.2)], 0.72, (198, 208, 216))
    # Cuerpo rojo
    L.poli([(cx - 10.6, yb - 11.4), (cx + 10.6, yb - 11.4), (cx + 10.4, yb), (cx - 10.4, yb)], 'caja', bulto=3.4, borde=0.72)
    # Tapa biselada
    L.poli([(cx - 11.0, yb - 12.8), (cx + 11.0, yb - 12.8), (cx + 10.8, yb - 8.4), (cx - 10.8, yb - 8.4)], 'caja', bulto=1.8, borde=0.60, tono=0.12)
    # Broches metalicos
    for bx in (cx - 5.2, cx + 5.2):
        L.poli([(bx - 1.3, yb - 9.4), (bx + 1.3, yb - 9.4), (bx + 1.3, yb - 6.6), (bx - 1.3, yb - 6.6)], 'metal', bulto=0.9, borde=0.45)
    L.linea([(cx - 9.2, yb - 4.4), (cx + 9.2, yb - 4.4)], 0.45, (110, 24, 20), 0.7)
    st = L.to_stamp()
    _CACHE[key] = st
    return st


def tabla_madera_stamp(ang_deg=0, k=S):
    ang_q = int(round(ang_deg))
    key = ('tabla', ang_q, k)
    if key in _CACHE:
        return _CACHE[key]
    L = Lienzo(76, 26, k=k, ox=-26.0, oy=-74.0)  # centro (64, 87)
    cx, cy = 64.0, 87.0
    hw, hh = 30.5, 3.6
    # Canto superior 3D
    top = rotar_pts([(cx - hw + 1.4, cy - hh - 2.3), (cx + hw - 1.4, cy - hh - 2.3), (cx + hw, cy - hh + 0.3), (cx - hw, cy - hh + 0.3)], ang_q, cx, cy)
    L.poli(top, 'madera', bulto=1.6, borde=0.62, tono=0.18)
    # Cara frontal con veta
    veta = np.sin(np.arange(L.ph, dtype=np.float32) * (1.8 / L.k))[:, None] * 0.08
    veta = np.broadcast_to(veta, (L.ph, L.pw))
    front = rotar_pts([(cx - hw, cy - hh), (cx + hw, cy - hh), (cx + hw, cy + hh), (cx - hw, cy + hh)], ang_q, cx, cy)
    L.poli(front, 'madera', bulto=2.2, borde=0.72, veta=veta)
    # Anillos en ambos extremos
    for side in (-1, 1):
        ex = cx + side * (hw - 0.8)
        p0, p1 = rotar_pts([(ex, cy - hh + 0.9), (ex, cy + hh - 0.9)], ang_q, cx, cy)
        L.linea([p0, p1], 0.55, (90, 58, 28), 0.7)
    st = L.to_stamp()
    _CACHE[key] = st
    return st


# ---------------- Piernas ----------------

def pierna_frente_draw(L, xc, y_top, y_pie, tono=0.0, espalda=False, alz_suela=False):
    pw = 4.65
    y_dob = y_pie - 8.4
    L.poli([(xc - pw, y_top), (xc + pw, y_top), (xc + pw * 0.92, y_dob + 1.2), (xc - pw * 0.92, y_dob + 1.2)], 'jean', bulto=3.8, borde=0.74, tono=tono)
    if espalda:
        # Bolsillo trasero
        L.poli([(xc - 2.6, y_top + 2.4), (xc + 2.6, y_top + 2.4), (xc + 2.4, y_top + 7.2), (xc, y_top + 8.6), (xc - 2.4, y_top + 7.2)], 'jean', bulto=1.3, borde=0.42, tono=tono - 0.08)
    else:
        # Arruga sutil de rodilla
        L.linea([(xc - 2.6, y_top + 10.6), (xc + 2.4, y_top + 10.1)], 0.45, (26, 34, 51), 0.55)
    # Doblez del jean sobre la bota
    L.poli([(xc - pw * 0.98, y_dob - 1.5), (xc + pw * 0.98, y_dob - 1.5), (xc + pw * 0.96, y_dob + 0.8), (xc - pw * 0.96, y_dob + 0.8)], 'jean', bulto=1.3, borde=0.50, tono=tono + 0.12)
    vista = 'espalda_suela' if (espalda and alz_suela) else ('espalda' if espalda else 'frente')
    L.pegar(bota_stamp(vista, 0, tono), dx=xc - 64.0, dy=y_pie - SUELO)


def pierna_lado_draw(L, cad_x, cad_y, pie_x, pie_y, knee_bias=2.4, ang_bota=0, tono=0.0):
    rod_x = (cad_x + pie_x) * 0.5 + knee_bias
    rod_y = (cad_y + pie_y) * 0.5 - 1.2
    L.tubo([(cad_x, cad_y), (rod_x, rod_y), (pie_x - 0.4, pie_y - 7.8)], [5.2, 4.5, 4.0], 'jean', bulto=3.8, borde=0.74, tono=tono)
    L.pegar(bota_stamp('lado', ang_bota, tono), dx=pie_x - 64.0, dy=pie_y - SUELO)


# ---------------- Ensambladores de filas ----------------

def render_frente(br_i, br_d, mart=None, ojos='abiertos', boca='sonrisa', dy=0.0, dx=0.0,
                  giro=0.0, ceja='normal', mirada=(0.0, 0.0), estaca=None, sep=5.6,
                  piernas=None, con_martillo_cint=False, extra_antes_torso=None, extra_despues_brazos=None):
    L = Lienzo()
    x = 64.0 + dx
    if piernas is None:
        pierna_frente_draw(L, x - sep, 92.2 + dy * 0.55, SUELO)
        pierna_frente_draw(L, x + sep, 92.2 + dy * 0.55, SUELO)
    else:
        for (px, yt, yp, tn) in piernas:
            pierna_frente_draw(L, px, yt, yp, tono=tn)
    if estaca is not None:
        estaca_dib(L, estaca)
    if extra_antes_torso is not None:
        extra_antes_torso(L)
    L.pegar(torso_frente_stamp(con_martillo_cint=con_martillo_cint), dx=dx, dy=dy)
    L.pegar(cabeza_frente_stamp(ojos, boca, giro, ceja, mirada), dx=dx, dy=dy)
    if br_i is not None:
        brazo(L, *br_i)
    if br_d is not None:
        if mart is not None:
            brazo(L, *br_d, mano=False)
            puno_palma(L, br_d[2], 2.5, 2.3)
            martillo(L, br_d[2], mart)
            puno_agarre(L, br_d[2], mart)
        else:
            brazo(L, *br_d)
    if extra_despues_brazos is not None:
        extra_despues_brazos(L)
    return L


def render_espalda(br_i, br_d, mart=None, dy=0.0, dx=0.0, sep=5.6, piernas=None, con_martillo_cint=False):
    L = Lienzo()
    x = 64.0 + dx
    if piernas is None:
        pierna_frente_draw(L, x - sep, 92.2 + dy * 0.55, SUELO, espalda=True)
        pierna_frente_draw(L, x + sep, 92.2 + dy * 0.55, SUELO, espalda=True)
    else:
        for (px, yt, yp, tn, alz) in piernas:
            pierna_frente_draw(L, px, yt, yp, tono=tn, espalda=True, alz_suela=alz)
    if br_i is not None:
        brazo(L, *br_i, tono=-0.04)
    if br_d is not None:
        if mart is not None:
            brazo(L, *br_d, mano=False, tono=-0.04)
            martillo(L, br_d[2], mart)
            puno_agarre(L, br_d[2], mart, tono=-0.04)
        else:
            brazo(L, *br_d, tono=-0.04)
    L.pegar(torso_espalda_stamp(con_martillo_cint=con_martillo_cint), dx=dx, dy=dy)
    L.pegar(cabeza_espalda_stamp(), dx=dx, dy=dy)
    return L


def render_lado(pierna_atras, pierna_delante, br_atras, br_delante, bob=0.0, dx=0.0,
                mart=None, boca='sonrisa', mirada=(0.0, 0.0), con_martillo_cint=True):
    L = Lienzo()
    # Orden: pierna lejana -> brazo lejano -> pierna cercana -> torso -> cabeza -> brazo cercano
    pierna_lado_draw(L, *pierna_atras, tono=-0.16)
    if br_atras is not None:
        brazo(L, *br_atras, tono=-0.14)
    pierna_lado_draw(L, *pierna_delante, tono=0.0)
    L.pegar(torso_lado_stamp(con_martillo_cint=con_martillo_cint), dx=dx, dy=bob)
    L.pegar(cabeza_lado_stamp(boca, mirada), dx=dx, dy=bob)
    if br_delante is not None:
        if mart is not None:
            brazo(L, *br_delante, mano=False)
            puno_palma(L, br_delante[2], 2.5, 2.3)
            martillo(L, br_delante[2], mart)
            puno_agarre(L, br_delante[2], mart)
        else:
            brazo(L, *br_delante)
    return L


# ---------------- 16 Filas exactas ----------------

def fila_F0():
    """F0: quieto de frente (respiracion sutil)."""
    out = []
    for d in (0.0, -0.7, -1.2, -0.5):
        bi = ((53.0, 72.0 + d), (49.2, 81.2 + d), (49.6, 90.2 + d))
        bd = ((75.0, 72.0 + d), (78.8, 81.2 + d), (78.4, 90.2 + d))
        out.append(render_frente(bi, bd, dy=d, con_martillo_cint=True).imagen(128, 128))
    return out


def fila_F1():
    """F1: camina de frente (4 fases en contrafase)."""
    out = []
    fases = [
        # (dy, piernas[(px,yt,yp,tono)], bi, bd)
        (0.0,  [(58.4, 92.2, SUELO, 0.04), (69.6, 92.2, SUELO - 3.6, -0.14)],
         ((53.0, 72.0), (48.4, 80.6), (48.0, 88.2)),
         ((75.0, 72.0), (79.2, 81.6), (78.8, 91.2))),
        (-1.2, [(58.4, 91.2, SUELO - 1.2, 0.0), (69.6, 91.2, SUELO, 0.0)],
         ((53.0, 70.8), (49.4, 80.0), (49.6, 89.2)),
         ((75.0, 70.8), (78.6, 80.0), (78.4, 89.2))),
        (0.0,  [(58.4, 92.2, SUELO - 3.6, -0.14), (69.6, 92.2, SUELO, 0.04)],
         ((53.0, 72.0), (48.8, 81.6), (49.2, 91.2)),
         ((75.0, 72.0), (79.6, 80.6), (80.0, 88.2))),
        (-1.2, [(58.4, 91.2, SUELO, 0.0), (69.6, 91.2, SUELO - 1.2, 0.0)],
         ((53.0, 70.8), (49.4, 80.0), (49.6, 89.2)),
         ((75.0, 70.8), (78.6, 80.0), (78.4, 89.2))),
    ]
    for dy, pier, bi, bd in fases:
        out.append(render_frente(bi, bd, dy=dy, piernas=pier, con_martillo_cint=True).imagen(128, 128))
    return out


def fila_F2():
    """F2: quieto de espalda (sin cara)."""
    out = []
    for d in (0.0, -0.7, -1.2, -0.5):
        bi = ((53.0, 72.0 + d), (49.2, 81.2 + d), (49.6, 90.2 + d))
        bd = ((75.0, 72.0 + d), (78.8, 81.2 + d), (78.4, 90.2 + d))
        out.append(render_espalda(bi, bd, dy=d, con_martillo_cint=True).imagen(128, 128))
    return out


def fila_F3():
    """F3: camina de espalda (suela visible al impulsar)."""
    out = []
    fases = [
        (0.0,  [(58.4, 92.2, SUELO, 0.04, False), (69.6, 92.2, SUELO - 3.8, -0.14, True)],
         ((53.0, 72.0), (48.4, 80.6), (48.0, 88.0)),
         ((75.0, 72.0), (79.2, 81.8), (78.8, 91.2))),
        (-1.2, [(58.4, 91.2, SUELO - 1.2, 0.0, False), (69.6, 91.2, SUELO, 0.0, False)],
         ((53.0, 70.8), (49.4, 80.0), (49.6, 89.2)),
         ((75.0, 70.8), (78.6, 80.0), (78.4, 89.2))),
        (0.0,  [(58.4, 92.2, SUELO - 3.8, -0.14, True), (69.6, 92.2, SUELO, 0.04, False)],
         ((53.0, 72.0), (48.8, 81.8), (49.2, 91.2)),
         ((75.0, 72.0), (79.6, 80.6), (80.0, 88.0))),
        (-1.2, [(58.4, 91.2, SUELO, 0.0, False), (69.6, 91.2, SUELO - 1.2, 0.0, False)],
         ((53.0, 70.8), (49.4, 80.0), (49.6, 89.2)),
         ((75.0, 70.8), (78.6, 80.0), (78.4, 89.2))),
    ]
    for dy, pier, bi, bd in fases:
        out.append(render_espalda(bi, bd, dy=dy, piernas=pier, con_martillo_cint=True).imagen(128, 128))
    return out


def fila_F6():
    """F6: quieto mirando a la derecha."""
    out = []
    for d in (0.0, -0.7, -1.2, -0.5):
        pa = (62.8, 92.2 + d * 0.6, 63.0, SUELO, 1.4, 0)
        pd = (64.2, 92.2 + d * 0.6, 65.0, SUELO, 1.6, 0)
        ba = ((66.0, 72.0 + d), (67.5, 81.5 + d), (68.2, 90.0 + d))
        bd = ((62.5, 72.0 + d), (61.5, 81.5 + d), (63.0, 90.2 + d))
        out.append(render_lado(pa, pd, ba, bd, bob=d, con_martillo_cint=True).imagen(128, 128))
    return out


def fila_F7():
    """F7: camina a la derecha (zancada clara, piernas que se cruzan y brazos en contrafase)."""
    out = []
    cx = 64.0
    # 0: contacto A (cercana adelante, lejana atras)
    p0_at = (cx - 1.0, 92.2, cx - 9.2, SUELO - 2.0, 1.8, 18)
    p0_de = (cx + 1.0, 92.2, cx + 8.8, SUELO, 2.2, -14)
    b0_at = ((cx + 2.0, 72.0), (cx + 7.2, 79.8), (cx + 12.2, 85.4))
    b0_de = ((cx - 1.0, 72.0), (cx - 6.8, 80.2), (cx - 10.6, 86.2))
    out.append(render_lado(p0_at, p0_de, b0_at, b0_de, bob=0.0).imagen(128, 128))

    # 1: paso A (cercana recta apoyada, lejana doblada cruzando)
    p1_at = (cx - 0.4, 90.4, cx - 2.8, SUELO - 4.0, 5.2, 10)
    p1_de = (cx + 0.4, 90.4, cx + 0.8, SUELO, 1.4, 0)
    b1_at = ((cx + 1.0, 70.2), (cx + 2.0, 79.8), (cx + 3.0, 88.4))
    b1_de = ((cx - 0.5, 70.2), (cx - 1.5, 79.8), (cx - 0.5, 88.6))
    out.append(render_lado(p1_at, p1_de, b1_at, b1_de, bob=-1.8).imagen(128, 128))

    # 2: contacto B (lejana adelante, cercana atras)
    p2_at = (cx + 1.0, 92.2, cx + 8.8, SUELO, 2.2, -14)
    p2_de = (cx - 1.0, 92.2, cx - 9.2, SUELO - 2.0, 1.8, 18)
    b2_at = ((cx + 1.0, 72.0), (cx - 4.8, 80.2), (cx - 8.8, 86.2))
    b2_de = ((cx + 0.4, 72.0), (cx + 6.2, 79.8), (cx + 11.4, 85.4))
    out.append(render_lado(p2_at, p2_de, b2_at, b2_de, bob=0.0).imagen(128, 128))

    # 3: paso B (lejana recta apoyada, cercana doblada cruzando)
    p3_at = (cx + 0.4, 90.4, cx + 0.8, SUELO, 1.4, 0)
    p3_de = (cx - 0.4, 90.4, cx - 2.8, SUELO - 4.0, 5.2, 10)
    b3_at = ((cx + 1.0, 70.2), (cx - 0.5, 79.8), (cx - 1.5, 88.6))
    b3_de = ((cx - 0.5, 70.2), (cx + 1.5, 79.8), (cx + 3.2, 88.4))
    out.append(render_lado(p3_at, p3_de, b3_at, b3_de, bob=-1.8).imagen(128, 128))
    return out


def espejar_fila(imgs):
    return [im.transpose(Image.FLIP_LEFT_RIGHT) for im in imgs]


def fila_F8(con_estaca=False):
    """F8: martilla de frente. Orden: golpe, sube, arriba, baja."""
    out = []
    bi = ((53.0, 72.0), (47.5, 80.5), (49.0, 89.2))
    poses = [
        # (br_d, ang, dy, giro, hund_estaca, flash)
        (((75.0, 72.5), (78.8, 81.5), (79.5, 89.5)), -4,   1.2, 2.2, 1.0, True),
        (((75.0, 71.5), (81.5, 77.2), (84.0, 74.0)), 46,   0.0, 1.4, 1.0, False),
        (((75.0, 70.5), (84.5, 68.0), (88.0, 58.0)), 92,  -1.2, 0.6, 0.0, False),
        (((75.0, 72.0), (82.0, 78.2), (84.5, 79.5)), 24,   0.4, 1.8, 0.0, False),
    ]
    for bd, ang, dy, g, hund, flash in poses:
        L = render_frente(
            bi, bd, mart=ang, dy=dy, giro=g,
            boca='sonrisa', estaca=(hund if con_estaca else None),
            con_martillo_cint=False,
        )
        if con_estaca and flash:
            destello(L, 92.3, 95.8)
        out.append(L.imagen(128, 128))
    return out


def fila_F9():
    """F9: martilla de espalda. Orden: golpe, sube, arriba, baja."""
    out = []
    bi = ((53.0, 72.0), (47.8, 80.5), (49.2, 89.2))
    poses = [
        (((75.0, 72.5), (79.2, 81.5), (80.5, 89.5)), -6,  1.2),
        (((75.0, 71.5), (81.8, 77.0), (84.5, 73.5)), 48,  0.0),
        (((75.0, 70.5), (84.8, 67.5), (88.5, 57.5)), 94, -1.2),
        (((75.0, 72.0), (82.2, 78.0), (84.8, 79.2)), 26,  0.4),
    ]
    for bd, ang, dy in poses:
        out.append(render_espalda(bi, bd, mart=ang, dy=dy, con_martillo_cint=False).imagen(128, 128))
    return out


def fila_F11():
    """F11: martilla mirando a la derecha. Orden: golpe, sube, arriba, baja."""
    out = []
    # Postura firme con pies separados
    pa = (62.5, 92.2, 57.8, SUELO, 1.8, 0)
    pd = (64.5, 92.2, 69.8, SUELO, 2.0, 0)
    ba = ((66.0, 72.0), (70.0, 81.0), (73.0, 87.5))
    poses = [
        # golpe, sube, arriba (armado atras), baja
        (((64.5, 73.5), (72.5, 81.5), (78.5, 88.5)), -6,   1.4, 1.5, 'esfuerzo'),
        (((63.5, 72.0), (71.5, 75.5), (77.0, 70.5)), 54,   0.2, 0.5, 'sonrisa'),
        (((63.0, 70.8), (50.5, 65.5), (44.0, 55.0)), 128, -1.2, 0.0, 'esfuerzo'),
        (((63.5, 72.5), (73.0, 68.0), (80.0, 74.0)), 32,   0.5, 0.8, 'sonrisa'),
    ]
    for bd, ang, bob, dx, boca in poses:
        pa_i = (pa[0] + dx * 0.4, pa[1] + bob * 0.5, pa[2], pa[3], pa[4], pa[5])
        pd_i = (pd[0] + dx * 0.4, pd[1] + bob * 0.5, pd[2], pd[3], pd[4], pd[5])
        ba_i = ((ba[0][0] + dx, ba[0][1] + bob), (ba[1][0] + dx, ba[1][1] + bob), (ba[2][0] + dx, ba[2][1] + bob))
        out.append(render_lado(pa_i, pd_i, ba_i, bd, bob=bob, dx=dx, mart=ang, boca=boca, con_martillo_cint=False).imagen(128, 128))
    return out


def fila_F12():
    """F12: piensa mirando un plano enrollado o con la mano en el menton."""
    out = []
    # Col 0: mano derecha en menton, plano enrollado en mano izq
    def p0(L):
        plano_enrollado(L, 46.8, 86.5, ang_deg=32.0, largo=16.5)
        puno_palma(L, (48.0, 87.2), 2.4, 2.2)
    L0 = render_frente(
        ((53.0, 72.0), (47.5, 81.0), (48.0, 87.2)),
        ((75.0, 72.0), (76.2, 73.2), (66.5, 62.8)),
        giro=0.9, ceja='pensar', boca='pensar', mirada=(0.8, -0.5),
        con_martillo_cint=True, extra_despues_brazos=p0,
    )
    out.append(L0.imagen(128, 128))

    # Col 1: mira el plano inclinado en mano izq, mano der a la cintura
    def p1(L):
        plano_enrollado(L, 53.5, 80.5, ang_deg=22.0, largo=18.0)
        puno_palma(L, (52.5, 81.0), 2.4, 2.2)
    L1 = render_frente(
        ((53.0, 72.0), (46.8, 79.0), (52.5, 81.0)),
        ((75.0, 72.0), (79.5, 80.5), (76.2, 88.8)),
        giro=-1.2, ceja='pensar', boca='pensar', mirada=(-0.9, 0.7), dy=-0.4,
        con_martillo_cint=True, extra_despues_brazos=p1,
    )
    out.append(L1.imagen(128, 128))

    # Col 2: sostiene plano semi-abierto con ambas manos al pecho
    def p2(L):
        plano_abierto(L, 64.0, 82.8, w=25.0, h=14.0)
        puno_palma(L, (50.8, 83.2), 2.5, 2.3)
        puno_palma(L, (77.2, 83.2), 2.5, 2.3)
    L2 = render_frente(
        ((53.0, 72.0), (47.5, 80.5), (50.8, 83.2)),
        ((75.0, 72.0), (80.5, 80.5), (77.2, 83.2)),
        giro=0.0, ceja='normal', boca='pensar', mirada=(0.0, 1.0), dy=0.3,
        con_martillo_cint=True, extra_despues_brazos=p2,
    )
    out.append(L2.imagen(128, 128))

    # Col 3: mano en menton con sonrisa "aja!"
    def p3(L):
        plano_enrollado(L, 47.0, 86.2, ang_deg=30.0, largo=16.5)
        puno_palma(L, (48.2, 87.0), 2.4, 2.2)
    L3 = render_frente(
        ((53.0, 72.0), (47.6, 80.8), (48.2, 87.0)),
        ((75.0, 72.0), (76.6, 72.8), (66.5, 62.5)),
        giro=1.1, ceja='aha', boca='sonrisa', mirada=(0.6, -0.4), dy=-0.6,
        con_martillo_cint=True, extra_despues_brazos=p3,
    )
    out.append(L3.imagen(128, 128))
    return out


def fila_F13():
    """F13: se agacha y levanta una caja de herramientas roja."""
    out = []
    # Col 0: de pie mirando la caja en el suelo a su lado
    def c0(L):
        L.pegar(caja_herramientas_stamp(), dx=20.0, dy=0.0)
    L0 = render_frente(
        ((49.0, 72.0), (45.2, 81.2), (45.6, 90.2)),
        ((71.0, 72.0), (74.8, 81.0), (74.4, 89.8)),
        dx=-4.0, giro=1.5, mirada=(0.9, 0.7), con_martillo_cint=True, extra_antes_torso=c0,
    )
    out.append(L0.imagen(128, 128))

    # Col 1: agachado (perfil 3/4 derecha) agarrando la caja en el suelo
    L1 = Lienzo()
    # Piernas fuertemente dobladas
    pierna_lado_draw(L1, 56.5, 102.5, 55.5, SUELO, knee_bias=6.2, ang_bota=0, tono=-0.16)
    brazo(L1, (64.5, 85.0), (71.5, 96.0), (79.5, 106.3), tono=-0.14)
    pierna_lado_draw(L1, 58.0, 102.5, 62.5, SUELO, knee_bias=6.8, ang_bota=0, tono=0.0)
    # Caja en el suelo frente a el
    L1.pegar(caja_herramientas_stamp(), dx=14.0, dy=0.0)
    L1.pegar(torso_lado_stamp(con_martillo_cint=True), dx=-3.0, dy=13.5)
    L1.pegar(cabeza_lado_stamp('esfuerzo', (0.8, 0.9)), dx=0.5, dy=14.5)
    brazo(L1, (60.5, 86.0), (68.5, 97.2), (77.0, 106.3))
    out.append(L1.imagen(128, 128))

    # Col 2: a medio subir levantando la caja delante de rodillas/muslos
    L2 = render_frente(
        ((52.5, 79.0), (47.5, 90.0), (52.5, 97.5)),
        ((74.5, 79.0), (79.5, 90.0), (74.5, 97.5)),
        dx=-0.5, dy=7.0, boca='sonrisa', mirada=(0.0, 0.8), con_martillo_cint=True,
        piernas=[(57.6, 98.5, SUELO, 0.0), (69.4, 98.5, SUELO, 0.0)],
        extra_despues_brazos=lambda L: (
            L.pegar(caja_herramientas_stamp(), dx=0.0, dy=-15.5),
            puno_palma(L, (53.2, 99.0), 2.5, 2.3),
            puno_palma(L, (74.8, 99.0), 2.5, 2.3),
        ),
    )
    out.append(L2.imagen(128, 128))

    # Col 3: de pie sosteniendo la caja con ambas manos frente al torso
    L3 = render_frente(
        ((53.0, 72.0), (47.5, 81.5), (52.5, 86.0)),
        ((75.0, 72.0), (80.5, 81.5), (75.5, 86.0)),
        dx=0.0, dy=0.0, boca='sonrisa', con_martillo_cint=True,
        extra_despues_brazos=lambda L: (
            L.pegar(caja_herramientas_stamp(), dx=0.0, dy=-29.5),
            puno_palma(L, (53.2, 86.0), 2.5, 2.3),
            puno_palma(L, (74.8, 86.0), 2.5, 2.3),
        ),
    )
    out.append(L3.imagen(128, 128))
    return out


def fila_F14():
    """F14: lleva una tabla de madera en los brazos (4 pasos suaves)."""
    out = []
    fases = [
        (0.0,  0,   [(58.4, 92.2, SUELO, 0.04), (69.6, 92.2, SUELO - 3.4, -0.14)]),
        (-1.2, -1,  [(58.4, 91.2, SUELO - 1.0, 0.0), (69.6, 91.2, SUELO, 0.0)]),
        (0.0,  0,   [(58.4, 92.2, SUELO - 3.4, -0.14), (69.6, 92.2, SUELO, 0.04)]),
        (-1.2, 1,   [(58.4, 91.2, SUELO, 0.0), (69.6, 91.2, SUELO - 1.0, 0.0)]),
    ]
    for dy, ang, pier in fases:
        def cargar(L, d=dy, a=ang):
            L.pegar(tabla_madera_stamp(a), dx=0.0, dy=d - 1.0)
            puno_palma(L, (50.8, 88.2 + d), 2.5, 2.3)
            puno_palma(L, (77.2, 88.2 + d), 2.5, 2.3)
        L = render_frente(
            ((53.0, 72.0 + dy), (47.5, 82.0 + dy), (50.8, 88.2 + dy)),
            ((75.0, 72.0 + dy), (80.5, 82.0 + dy), (77.2, 88.2 + dy)),
            dy=dy, boca='sonrisa', piernas=pier, con_martillo_cint=True,
            extra_despues_brazos=cargar,
        )
        out.append(L.imagen(128, 128))
    return out


def fila_F15():
    """F15: celebra con los brazos arriba (martillo en mano derecha)."""
    out = []
    poses = [
        # (dy, br_i, br_d, ang, ojos, pierna_salto)
        (0.0,  ((53.0, 72.0), (45.2, 64.0), (42.8, 52.0)), ((75.0, 72.0), (82.8, 64.0), (85.2, 52.0)), 86, 'abiertos', False),
        (-1.5, ((53.0, 70.5), (43.8, 60.5), (41.0, 47.2)), ((75.0, 70.5), (84.2, 60.5), (87.0, 47.2)), 80, 'cerrados', False),
        (-2.6, ((53.0, 69.4), (43.0, 58.0), (40.2, 44.5)), ((75.0, 69.4), (85.0, 58.0), (87.8, 44.5)), 74, 'cerrados', True),
        (-0.5, ((53.0, 71.5), (45.6, 63.0), (43.5, 51.0)), ((75.0, 71.5), (82.4, 63.0), (84.5, 51.0)), 88, 'abiertos', False),
    ]
    for dy, bi, bd, ang, ojos, salto in poses:
        pier = [(58.4, 90.2, SUELO - 6.8, -0.05), (69.6, 90.2, SUELO, 0.0)] if salto else None
        out.append(render_frente(
            bi, bd, mart=ang, ojos=ojos, boca='risa', dy=dy,
            piernas=pier, con_martillo_cint=False,
        ).imagen(128, 128))
    return out


# ---------------- Retrato 104x104 ----------------

def crear_retrato():
    k = 8
    size = 76
    L = Lienzo(size, size, k=k, ox=-26.0, oy=-10.0)  # centro (38, 38) -> personaje (64, 48)
    yy, xx = np.mgrid[0:size * k, 0:size * k].astype(np.float32) / k - (size * 0.5)
    r = np.hypot(xx, yy)
    t = np.clip((yy + 32.0) / 64.0, 0.0, 1.0)[..., None]
    fondo = np.array([255.0, 234.0, 188.0], np.float32) * (1.0 - t) + np.array([228.0, 166.0, 92.0], np.float32) * t
    L.rgb[:] = fondo
    L.a[:] = np.where(r <= 31.6, 1.0, 0.0).astype(np.float32)

    L.pegar(torso_frente_stamp(False, k=k))
    L.pegar(cabeza_frente_stamp('abiertos', 'sonrisa', 0.0, 'normal', (0.0, 0.0), k=k))

    # Marco redondo de madera con veta circular y 4 remaches dorados
    marco = (r < 36.8) & (r > 31.0)
    veta = np.sin(np.arctan2(yy, xx) * 42.0 + np.sin(r * 2.8) * 1.3) * 0.055
    L.pinta(marco, 'cuero', bulto=2.6, borde=0.55, tono=0.08, veta=veta)
    for a in (45, 135, 225, 315):
        ar = math.radians(a)
        L.elip(64.0 + 33.9 * math.cos(ar), 48.0 + 33.9 * math.sin(ar), 1.65, 1.65, 'casco', bulto=1.2, borde=0.42)
    L.a[r > 37.6] = 0.0
    return L.imagen(104, 104)


# ---------------- QA Sheet ----------------

FONT_3X5 = {
    'F': ['111', '100', '110', '100', '100'],
    'M': ['101', '111', '111', '101', '101'],
    'A': ['010', '101', '111', '101', '101'],
    'R': ['110', '101', '110', '101', '101'],
    'I': ['111', '010', '010', '010', '111'],
    'O': ['111', '101', '101', '101', '111'],
    '0': ['111', '101', '101', '101', '111'],
    '1': ['010', '110', '010', '010', '111'],
    '2': ['111', '001', '111', '100', '111'],
    '3': ['111', '001', '111', '001', '111'],
    '4': ['101', '101', '111', '001', '001'],
    '5': ['111', '100', '111', '001', '111'],
    '6': ['111', '100', '111', '101', '111'],
    '7': ['111', '001', '001', '010', '010'],
    '8': ['111', '101', '111', '101', '111'],
    '9': ['111', '101', '111', '001', '111'],
}


def dibujar_texto_px(draw, x, y, txt, col, scale=3):
    cx = x
    for ch in txt:
        pat = FONT_3X5.get(ch)
        if pat:
            for ry, row in enumerate(pat):
                for rx, bit in enumerate(row):
                    if bit == '1':
                        draw.rectangle([cx + rx * scale, y + ry * scale, cx + (rx + 1) * scale - 1, y + (ry + 1) * scale - 1], fill=col)
        cx += 4 * scale


def crear_qa(filas):
    label_w = 52
    gap_w = 24
    ref_w = 512
    total_w = label_w + 512 + gap_w + ref_w
    total_h = 16 * 128
    qa = Image.new('RGB', (total_w, total_h), (120, 130, 120))
    draw = ImageDraw.Draw(qa)

    mario_img = None
    if MARIO_PATH.exists():
        mario_img = Image.open(MARIO_PATH).convert('RGBA')

    comp_rows = (0, 1, 4, 7)
    for r in range(16):
        y0 = r * 128
        # Divisiones sutiles de cuadricula
        draw.line([(0, y0), (total_w, y0)], fill=(100, 110, 100), width=1)
        for c in range(5):
            xc = label_w + c * 128
            draw.line([(xc, y0), (xc, y0 + 127)], fill=(104, 114, 104), width=1)
            if r in comp_rows:
                xm = label_w + 512 + gap_w + c * 128
                draw.line([(xm, y0), (xm, y0 + 127)], fill=(104, 114, 104), width=1)

        dibujar_texto_px(draw, 8, y0 + 54, f'F{r}', (255, 240, 150), scale=3)
        for c in range(4):
            im = filas[r][c]
            qa.paste(im, (label_w + c * 128, y0), im)

        if r in comp_rows and mario_img is not None:
            dibujar_texto_px(draw, label_w + 512 + gap_w + 4, y0 + 4, f'MARIO F{r}', (220, 236, 220), scale=2)
            for c in range(4):
                mc = mario_img.crop((c * 128, r * 128, (c + 1) * 128, (r + 1) * 128))
                qa.paste(mc, (label_w + 512 + gap_w + c * 128, y0), mc)

        # Linea roja guia en y=122 de cada celda
        draw.line([(label_w, y0 + 122), (total_w - 1, y0 + 122)], fill=(230, 40, 40), width=1)

    return qa


def respaldar_si_corresponde(orig: Path, copia: Path):
    if orig.exists() and not copia.exists():
        shutil.copy2(orig, copia)


def main():
    f0 = fila_F0()
    f1 = fila_F1()
    f2 = fila_F2()
    f3 = fila_F3()
    f6 = fila_F6()
    f4 = espejar_fila(f6)
    f7 = fila_F7()
    f5 = espejar_fila(f7)
    f8 = fila_F8(con_estaca=False)
    f8_estaca = fila_F8(con_estaca=True)
    f9 = fila_F9()
    f11 = fila_F11()
    f10 = espejar_fila(f11)
    f12 = fila_F12()
    f13 = fila_F13()
    f14 = fila_F14()
    f15 = fila_F15()

    filas = [f0, f1, f2, f3, f4, f5, f6, f7, f8, f9, f10, f11, f12, f13, f14, f15]

    # A. Hoja completa 512x2048
    hoja = Image.new('RGBA', (512, 2048), (0, 0, 0, 0))
    for r, row in enumerate(filas):
        for c, im in enumerate(row):
            hoja.paste(im, (c * 128, r * 128))
    hoja.save(BASE_DIR / 'movimientos_npc_constructor.png')

    # Respaldos v1 antes de sobrescribir obra y retrato
    obra_path = BASE_DIR / 'npc_constructor_obra.png'
    port_path = BASE_DIR / 'npc_constructor_portrait.png'
    respaldar_si_corresponde(obra_path, BASE_DIR / 'npc_constructor_obra_v1.png')
    respaldar_si_corresponde(port_path, BASE_DIR / 'npc_constructor_portrait_v1.png')

    # B. Hoja de obra 512x384 (Fila 1 = F7, Fila 2 = F8 con estaca, Fila 3 = F15)
    obra = Image.new('RGBA', (512, 384), (0, 0, 0, 0))
    for r, row in enumerate((f7, f8_estaca, f15)):
        for c, im in enumerate(row):
            obra.paste(im, (c * 128, r * 128))
    obra.save(obra_path)

    # C. Retrato 104x104
    crear_retrato().save(port_path)

    # D. Laminilla de QA
    crear_qa(filas).save(BASE_DIR / 'qa_constructor.png')

    bboxes = [im.getbbox() for row in filas for im in row]
    min_x = min(b[0] for b in bboxes if b)
    min_y = min(b[1] for b in bboxes if b)
    max_x = max(b[2] for b in bboxes if b)
    max_y = max(b[3] for b in bboxes if b)
    print(f'OK 64 cuadros | bbox global=({min_x},{min_y},{max_x},{max_y}) | cache={len(_CACHE)} piezas')


if __name__ == '__main__':
    main()
