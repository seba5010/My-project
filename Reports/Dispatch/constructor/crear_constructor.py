"""Maestro constructor (chibi, dibujo propio): tira de obra 512x384 y retrato 104x104.
Cada pieza se dibuja como volumen (luz arriba a la izquierda) en 8x y se reduce."""
import sys, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter
def edt(m, r):
    """distancia al borde (tope r) sin SciPy: columnas y después filas, solo en el recorte"""
    out = np.full(m.shape, float(r), np.float32); ys, xs = np.where(m if m.sum() < m.size/2 else ~m)
    if not len(ys): return out
    r = int(math.ceil(r)); y0, y1, x0, x1 = max(ys.min()-r-1, 0), ys.max()+r+2, max(xs.min()-r-1, 0), xs.max()+r+2
    q = np.pad(m[y0:y1, x0:x1], 1); h, w = q.shape; d = np.where(q, np.float32(1e4), 0)
    for i in range(1, h): d[i] = np.minimum(d[i], d[i-1]+1)
    for i in range(h-2, -1, -1): d[i] = np.minimum(d[i], d[i+1]+1)
    d = d*d; o = d.copy()
    for k in range(1, r+1):
        o[:, k:] = np.minimum(o[:, k:], d[:, :-k]+k*k); o[:, :-k] = np.minimum(o[:, :-k], d[:, k:]+k*k)
    res = np.where(m, np.float32(r), 0); res[y0:y1, x0:x1] = np.minimum(np.sqrt(o), r)[1:-1, 1:-1][:res[y0:y1].shape[0], :res[:, x0:x1].shape[1]]; return res
def fuera(m, r):
    """píxeles a menos de r del dibujo"""
    ys, xs = np.where(m); p = int(r)+2; y0, y1, x0, x1 = max(ys.min()-p, 0), ys.max()+p, max(xs.min()-p, 0), xs.max()+p
    o = np.zeros(m.shape, bool); q = m[y0:y1, x0:x1]; g = np.zeros(q.shape, bool)
    for a in np.linspace(0, 2*math.pi, 40, endpoint=False):
        dy, dx = int(round(math.sin(a)*r)), int(round(math.cos(a)*r)); z = np.zeros_like(q)
        z[max(dy, 0):q.shape[0]+min(dy, 0), max(dx, 0):q.shape[1]+min(dx, 0)] = q[max(-dy, 0):q.shape[0]+min(-dy, 0), max(-dx, 0):q.shape[1]+min(-dx, 0)]; g |= z
    o[y0:y1, x0:x1] = g | q; return o
def gaussian_filter(a, s):
    n = int(s*3+1); k = np.exp(-np.arange(-n, n+1)**2/(2*s*s)); k /= k.sum(); p = np.pad(a.astype(np.float32), n, 'edge'); o = 0
    for i, w in enumerate(k): o = o+w*p[i:i+a.shape[0], :]
    q = 0
    for i, w in enumerate(k): q = q+w*o[:, i:i+a.shape[1]]
    return q
S = 8
rng = np.random.default_rng(7)
R = {  # rampas de sombra a luz
 'piel': ['#7c3f26','#a9603a','#c97f50','#e09c69','#efb583','#f9cfa2'],
 'casco':['#8a4f06','#b97408','#e09a0f','#f6bb22','#ffd651','#fff0a0'],
 'pelo': ['#2c2825','#47413c','#665f58','#877f76','#a9a198','#c9c2b8'],
 'chal': ['#7f2a07','#b0400a','#d9590f','#f27420','#ff9443','#ffb877'],
 'cinta':['#7d8a86','#a3b0a8','#c6d1c2','#e2eadb','#f4f8ee','#ffffff'],
 'cam':  ['#1f2f4b','#2d4468','#3d5b88','#5075a6','#6b91c0','#8fb0d6'],
 'jean': ['#1b2233','#273149','#354363','#46577d','#5b6e96','#768ab0'],
 'cuero':['#3b200f','#5a3318','#7a4822','#99602f','#b67c43','#d19b60'],
 'bota': ['#4a2a10','#6c4019','#8f5925','#b07536','#c9924f','#deb077'],
 'suela':['#1d1712','#2b221a','#3a2f25','#4a3d31','#5b4c3e','#6d5d4d'],
 'metal':['#39434e','#56636f','#788692','#9ba9b3','#c3ced5','#f1f6f8'],
 'mango':['#5b3413','#7d4b1d','#9d642b','#bb7f3f','#d49b59','#e8b97c'],
 'madera':['#5a3a1c','#7b5228','#9b6c38','#b9884c','#d2a567','#e6c189'],
}
R = {k: np.array([[int(c[i:i+2],16) for i in (1,3,5)] for c in v], float) for k, v in R.items()}
OUT = np.array([34, 20, 14], float)

class Lienzo:
    def __init__(s, w=128, h=128, k=S, ox=0, oy=0):
        s.k, s.w, s.h, s.ox, s.oy = k, w, h, ox, oy
        s.rgb = np.zeros((h*k, w*k, 3)); s.a = np.zeros((h*k, w*k))
    def mask(s, fn):
        im = Image.new('L', (s.w*s.k, s.h*s.k), 0); fn(ImageDraw.Draw(im)); return np.asarray(im) > 127
    def T(s, p): return [((x+s.ox)*s.k, (y+s.oy)*s.k) for x, y in p]
    def curva(s, pts, n=14):  # Catmull-Rom cerrada
        P = np.array(pts, float); N = len(P); o = []
        for i in range(N):
            a, b, c, d = P[i-1], P[i], P[(i+1)%N], P[(i+2)%N]
            for t in np.linspace(0, 1, n, endpoint=False):
                o.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
        return [tuple(p) for p in o]
    def pinta(s, m, ramp, bulto=6, borde=1.0, ruido=.05, tono=0., clip=None, veta=None):
        if clip is not None: m = m & clip
        if not m.any(): return m
        if borde:
            o = fuera(m, borde*s.k)
            if clip is not None: o &= clip
            s.rgb[o] = OUT; s.a[o] = 1
        r = bulto*s.k; e = np.clip(edt(m, r)/r, 0, 1)
        h = np.sqrt(1-(1-e)**2)*r; h = gaussian_filter(h, s.k*.5)
        gy, gx = np.gradient(h); n = np.sqrt(gx**2+gy**2+1)
        l = (gx*.50+gy*.68+.62)/n*.86+.02
        if veta is None:
            g = gaussian_filter(rng.standard_normal((s.h, s.w)), .8); g /= g.std()
            l = l+np.kron(g, np.ones((s.k, s.k)))*ruido
        else: l = l+veta
        l = np.clip(l+tono, 0, 1)*5; l = np.floor(l*2+.5)/2   # medios escalones: tonos limpios
        i = np.clip(l.astype(int), 0, 4); f = (l-i)[..., None]
        c = R[ramp][i]*(1-f)+R[ramp][i+1]*f
        s.rgb[m] = c[m]; s.a[m] = 1
        return m
    def forma(s, pts, ramp, **k): return s.pinta(s.mask(lambda d: d.polygon(s.T(s.curva(pts)), fill=255)), ramp, **k)
    def poli(s, pts, ramp, **k): return s.pinta(s.mask(lambda d: d.polygon(s.T(pts), fill=255)), ramp, **k)
    def elip(s, x, y, rx, ry, ramp, **k):
        return s.pinta(s.mask(lambda d: d.ellipse(s.T([(x-rx, y-ry), (x+rx, y+ry)])[0]+s.T([(x-rx, y-ry), (x+rx, y+ry)])[1], fill=255)), ramp, **k)
    def tubo(s, pts, anchos, ramp, **k):
        def f(d):
            for (a, wa), (b, wb) in zip(zip(pts, anchos), zip(pts[1:], anchos[1:])):
                for t in np.linspace(0, 1, 40):
                    x = a[0]+(b[0]-a[0])*t; y = a[1]+(b[1]-a[1])*t; w = wa+(wb-wa)*t
                    q = s.T([(x-w, y-w), (x+w, y+w)]); d.ellipse(q[0]+q[1], fill=255)
        return s.pinta(s.mask(f), ramp, **k)
    def plano(s, fn, col, a=1., clip=None):
        m = s.mask(fn)
        if clip is not None: m &= clip
        s.rgb[m] = s.rgb[m]*(1-a)+np.array(col, float)*a; s.a[m] = np.maximum(s.a[m], 1 if a == 1 else s.a[m]); return m
    def linea(s, pts, w, col, a=1., clip=None): return s.plano(lambda d: d.line(s.T(pts), fill=255, width=max(1, int(w*s.k)), joint='curve'), col, a, clip)
    def disco(s, x, y, rx, ry, col, a=1., clip=None):
        q = s.T([(x-rx, y-ry), (x+rx, y+ry)]); return s.plano(lambda d: d.ellipse(q[0]+q[1], fill=255), col, a, clip)
    def imagen(s, w, h):
        a = Image.fromarray((s.a*255).astype('uint8')); pm = Image.fromarray(np.clip(s.rgb*s.a[..., None], 0, 255).astype('uint8'))
        a = np.asarray(a.resize((w, h), Image.BOX), float); p = np.asarray(pm.resize((w, h), Image.LANCZOS), float)
        rgb = np.clip(p/np.maximum(a, 1)[..., None]*255, 0, 255); al = np.where(a > 118, 255, 0)
        rgb[al == 0] = 0
        return Image.fromarray(np.dstack([rgb, al]).astype('uint8'), 'RGBA')

def martillo(L, mano, ang):
    """mango desde la mano hacia ang (grados, 0 = derecha, 90 = arriba)"""
    a = math.radians(ang); u = np.array([math.cos(a), -math.sin(a)]); v = np.array([-u[1], u[0]]); m = np.array(mano, float)
    P = lambda i, j: tuple(m+u*i+v*j)
    L.poli([P(-5,-1.5), P(17,-1.2), P(17,1.2), P(-5,1.5)], 'mango', bulto=1.6)
    L.poli([P(-5,-1.7), P(1,-1.7), P(1,1.7), P(-5,1.7)], 'cuero', bulto=1.6, borde=.6)
    L.poli([P(14.6,-5.6), P(20.4,-5.6), P(20.4,3.2), P(19,7.6), P(17.4,8), P(16,3.4), P(14.6,3.2)], 'metal', bulto=2.4)
    L.poli([P(14,-7.4), P(21,-7.4), P(21,-5), P(14,-5)], 'metal', bulto=1.6, borde=.7)

def brazo(L, h, c, m, mano=True):
    L.tubo([h, c], [4.9, 4.4], 'cam', bulto=4)            # manga
    L.tubo([c, m], [3.6, 3.1], 'piel', bulto=3.4)         # antebrazo
    ex = np.array(m)-np.array(c); ex = ex/max(1e-6, np.hypot(*ex)); p = np.array(c)+ex*1.2; q = np.array([-ex[1], ex[0]])
    L.poli([tuple(p+q*5-ex*1.6), tuple(p-q*5-ex*1.6), tuple(p-q*4.6+ex*1.6), tuple(p+q*4.6+ex*1.6)], 'cam', bulto=1.6, tono=.12, borde=.7)
    if mano: puno(L, m)
def puno(L, m):
    L.elip(m[0], m[1], 4.1, 3.9, 'piel', bulto=3.4)
    for i in (-1.6, 0, 1.6): L.linea([(m[0]+i, m[1]+.6), (m[0]+i, m[1]+2.8)], .5, (124, 63, 38), .8)

def bota(L, x, y, dir=0, ang=0):
    """y = suelo; dir 0 = de frente, 1 = hacia la derecha"""
    c, s = math.cos(ang), math.sin(ang)
    G = lambda pts: [(x+(px*c-py*s), y+(px*s+py*c)) for px, py in pts]
    if dir == 0:
        L.forma(G([(-5.8,-1.6), (-5.2,-6.6), (-3.6,-9.4), (3.6,-9.4), (5.2,-6.6), (5.8,-1.6), (0,-.9)]), 'bota', bulto=4)
        L.poli(G([(-6.2,-2.2), (6.2,-2.2), (6.0,0), (-6.0,0)]), 'suela', bulto=1.5, borde=.6)
        for i in (-6.9, -5.1): L.linea(G([(-1.9, i), (1.9, i-.5)]), .7, (244, 226, 190))
    else:
        L.forma(G([(-4.6,-1.6), (-4.8,-9.4), (3.2,-9.4), (4.2,-6.4), (8.0,-5), (8.8,-1.6), (2,-1)]), 'bota', bulto=4)
        L.poli(G([(-5,-2.2), (9,-2.2), (8.8,0), (-4.8,0)]), 'suela', bulto=1.5, borde=.6)
        for i in (-7.4, -5.6): L.linea(G([(.8, i), (4, i+.7)]), .7, (244, 226, 190))

def cabeza_frente(L, x, y, ojos='abiertos', boca='sonrisa', giro=0.):
    g = giro
    L.elip(x-17.6+g, y+5, 3.6, 4.8, 'piel', bulto=3); L.elip(x+17.6+g, y+5, 3.6, 4.8, 'piel', bulto=3)
    for q in (-1, 1): L.forma([(x+q*17.2, y-6), (x+q*18.2, y+2), (x+q*15.6, y+9), (x+q*13, y+4), (x+q*13, y-6)], 'pelo', bulto=3, ruido=.12)
    cara = L.forma([(x-16.6,y-6), (x-16.8,y+5), (x-13.8,y+14.6), (x-6,y+20.2), (x,y+21.2), (x+6,y+20.2), (x+13.8,y+14.6), (x+16.8,y+5), (x+16.6,y-6), (x,y-12)], 'piel', bulto=11, ruido=.02, tono=.06)
    # barba corta de unos días
    L.plano(lambda d: d.polygon(L.T(L.curva([(x-15.4,y+9), (x-13,y+15), (x-6,y+20.6), (x,y+21.4), (x+6,y+20.6), (x+13,y+15), (x+15.4,y+9), (x+9,y+13.6), (x,y+13), (x-9,y+13.6)])), fill=255), (96, 78, 66), .34, cara)
    for q in (-1, 1): L.disco(x+q*11.6+g, y+9.6, 3.2, 2.2, (226, 112, 84), .38, cara)
    for q in (-1, 1):
        ex, ey = x+q*7.4+g*1.3, y+3.4
        if ojos == 'abiertos':
            L.disco(ex, ey, 3.7, 3.9, (52, 28, 18)); L.disco(ex, ey+.4, 3.1, 3.2, (250, 246, 238))
            L.disco(ex+g*.25, ey+.5, 2.35, 2.9, (74, 42, 22)); L.disco(ex+g*.25, ey+1.2, 1.5, 1.6, (140, 84, 42))
            L.disco(ex+g*.25, ey+.5, 1.2, 1.5, (24, 12, 8)); L.disco(ex-.9+g*.25, ey-.9, .95, .95, (255, 255, 255))
        else: L.linea([(ex-3.3, ey+1.4), (ex-1.6, ey-.7), (ex+1.6, ey-.7), (ex+3.3, ey+1.4)], 1.3, (52, 28, 18))
        L.forma([(ex-q*3.6, ey-5.0), (ex, ey-6.8), (ex+q*4.4, ey-5.2), (ex+q*4.2, ey-3.8), (ex, ey-4.8), (ex-q*3.4, ey-3.4)], 'pelo', bulto=1.6, borde=.4, tono=-.12)
    L.elip(x+g*1.7, y+8.2, 3.3, 2.7, 'piel', bulto=2.6, borde=.45, tono=.1)
    if boca == 'risa':
        L.forma([(x-5.6+g, y+14), (x+5.6+g, y+14), (x+3.4+g, y+18.4), (x-3.4+g, y+18.4)], 'suela', bulto=3, borde=.5)
        L.poli([(x-4.4+g, y+14.2), (x+4.4+g, y+14.2), (x+3.9+g, y+15.8), (x-3.9+g, y+15.8)], 'cinta', bulto=2, borde=0)
    else: L.linea([(x-3.6+g, y+16.2), (x+g, y+17.2), (x+3.6+g, y+16.2)], .9, (96, 42, 28))
    for q in (-1, 1):  # bigote
        L.forma([(x+g*1.6, y+10.8), (x+q*5+g*1.4, y+10.4), (x+q*9.6+g, y+13.2), (x+q*11.2+g, y+15.4), (x+q*7+g, y+15.4), (x+g*1.6, y+14)], 'pelo', bulto=2.4, borde=.55, ruido=.14, tono=.03)
    casco_frente(L, x, y, g)
def casco_frente(L, x, y, g):
    c = L.forma([(x-19.4,y-5.4), (x-19.4,y-14), (x-13.6,y-23.4), (x,y-27.4), (x+13.6,y-23.4), (x+19.4,y-14), (x+19.4,y-5.4), (x,y-8.4)], 'casco', bulto=15, ruido=.012)
    for q in (-1, 1): L.linea([(x+q*9.6+g*.4,y-24.6), (x+q*11.8+g*.6,y-16), (x+q*11.6+g*.7,y-8.6)], .9, (185, 116, 8), .75, c)
    L.forma([(x-3.4+g*.6,y-28.6), (x+3.4+g*.6,y-28.6), (x+4.2+g,y-18), (x+3.8+g,y-9), (x-3.8+g,y-9), (x-4.2+g,y-18)], 'casco', bulto=3, borde=.55, tono=.08, ruido=.01)
    L.forma([(x-21.6,y-5.6), (x-14,y-9.6), (x+g,y-11.2), (x+14,y-9.6), (x+21.6,y-5.6), (x+20,y-2.8), (x+11,y-5), (x+g,y-6), (x-11,y-5), (x-20,y-2.8)], 'casco', bulto=2.6, tono=.02, ruido=.01)
    L.disco(x-9.4, y-19.4, 2.6, 3.4, (255, 252, 226), .85, c); L.disco(x-6.8, y-22.8, 1.2, 1, (255, 252, 226), .8, c)
    L.elip(x+g, y-14.6, 3.7, 3.7, 'cinta', bulto=2.4, borde=.6); L.linea([(x-1.9+g, y-14.4), (x-.4+g, y-12.9), (x+2.1+g, y-16.4)], 1.1, (190, 66, 12))

def torso_frente(L, x, y):
    """x = centro, y = línea de hombros"""
    L.forma([(x-12.6,y+2), (x-7,y-1), (x+7,y-1), (x+12.6,y+2), (x+13,y+14), (x+12.4,y+27), (x-12.4,y+27), (x-13,y+14)], 'cam', bulto=8)
    L.poli([(x-4.4,y-1), (x+4.4,y-1), (x,y+5.6)], 'piel', bulto=3, borde=.5, tono=-.1)
    for q in (-1, 1): L.poli([(x+q*5.6,y-2.4), (x+q*.4,y+5.4), (x+q*4.8,y+7.4), (x+q*8.4,y)], 'cam', bulto=2, borde=.6, tono=.14)
    for q in (-1, 1):
        ch = L.forma([(x+q*12.8,y+1.8), (x+q*7.4,y+.2), (x+q*2.6,y+9), (x+q*2.2,y+25), (x+q*7,y+26.2), (x+q*13.2,y+25.2), (x+q*13.6,y+13)], 'chal', bulto=6, ruido=.045)
        w = np.zeros_like(ch); cinta = lambda pts: L.poli(pts, 'cinta', bulto=2.6, borde=.35, clip=ch, ruido=.05)
        cinta([(x+q*7.6,y-2), (x+q*11,y-2), (x+q*10.2,y+28), (x+q*6.8,y+28)])
        cinta([(x+q*1,y+14.4), (x+q*15,y+13.4), (x+q*15,y+17), (x+q*1,y+18)])
    L.linea([(x,y+7.6), (x,y+24)], .7, (31, 47, 75), .9)
    for i in (11, 20.6): L.disco(x, y+i, .9, .9, (232, 238, 244))
def cinturon(L, x, y, lado=False):
    L.poli([(x-13.2,y-2.4), (x+13.2,y-2.4), (x+13,y+2.2), (x-13,y+2.2)], 'cuero', bulto=2.4)
    L.poli([(x-3.2,y-2.6), (x+3.2,y-2.6), (x+3.2,y+2.4), (x-3.2,y+2.4)], 'metal', bulto=1.4, borde=.6)
    L.poli([(x-1.6,y-1.1), (x+1.6,y-1.1), (x+1.6,y+.9), (x-1.6,y+.9)], 'cuero', bulto=1, borde=0, tono=-.2)
    # destornillador y metro asoman del bolsillo
    L.poli([(x-11.8,y-6), (x-9.6,y-6), (x-9.8,y+1), (x-11.6,y+1)], 'chal', bulto=1.2, borde=.6)
    for q, w in ((-1, 5.2), (1, 4.8)):
        L.forma([(x+q*9.4-w,y+.4), (x+q*9.4+w,y+.4), (x+q*9.4+w*.9,y+8), (x+q*9.4,y+9.8), (x+q*9.4-w*.9,y+8)], 'cuero', bulto=3.4, tono=.05)
        L.poli([(x+q*9.4-w,y), (x+q*9.4+w,y), (x+q*9.4+w*.9,y+3.6), (x+q*9.4-w*.9,y+3.6)], 'cuero', bulto=1.6, borde=.5, tono=.14)
        L.disco(x+q*9.4, y+2.4, .8, .8, (244, 214, 120))
def piernas_frente(L, x, y, sep=6.4, suelo=122):
    for q in (-1, 1):
        L.poli([(x+q*sep-6.2,y), (x+q*sep+6.2,y), (x+q*sep+5.4,suelo-7), (x+q*sep-5.4,suelo-7)], 'jean', bulto=5)
        L.poli([(x+q*sep-5.9,suelo-9.6), (x+q*sep+5.9,suelo-9.6), (x+q*sep+5.7,suelo-6.6), (x+q*sep-5.7,suelo-6.6)], 'jean', bulto=1.6, borde=.5, tono=.12)
        bota(L, x+q*sep, suelo)
        L.linea([(x+q*sep-3.4,suelo-14.6), (x+q*sep+2.4,suelo-13.4)], .6, (27, 34, 51), .7)

def frente(br_i, br_d, mart=None, ojos='abiertos', boca='sonrisa', dy=0, dx=0, giro=0., detras=False, estaca=None, sep=6.4):
    L = Lienzo(); x, y = 64+dx, 70+dy
    piernas_frente(L, x*0+64, 96+dy*.6, sep, 122)
    if estaca is not None: estaca_dib(L, estaca)
    if detras:
        for b in (br_i, br_d): brazo(L, *b)
        if mart: martillo(L, br_d[2], mart); puno(L, br_d[2])
    torso_frente(L, x, y+1); cinturon(L, x*.5+32, 97+dy*.7)
    if not detras:
        brazo(L, *br_i); brazo(L, *br_d, mano=False)
        if mart is not None: martillo(L, br_d[2], mart)
        puno(L, br_d[2])
    cabeza_frente(L, x, 47+dy, ojos, boca, giro)
    if detras: pass
    return L
def estaca_dib(L, golpe):
    y = 99+golpe
    g = np.kron(np.sin(np.arange(128)*2.3)[None, :]*.10, np.ones((128, 1))); g = np.kron(g, np.ones((S, S)))
    L.poli([(100,y), (108.6,y), (108.2,122), (100.4,122)], 'madera', bulto=2.6, veta=g)
    L.poli([(99.4,y-1.4), (109.2,y-1.4), (108.8,y+1.8), (99.8,y+1.8)], 'madera', bulto=1.6, borde=.7, tono=.16)

def lado(fase):
    """perfil caminando a la derecha, martillo al hombro"""
    L = Lienzo(); sw = [9.5, 1.5, -9.5, -1.5][fase]; b = [0, -1.6, 0, -1.6][fase]; x = 62
    def pierna(dx, alza, tono):
        cad, pie = (x, 95+b), (x+dx, 122-alza)
        rod = ((cad[0]+pie[0])/2+2.6, 107+b*.5-alza*.5)
        L.tubo([cad, rod, (pie[0]-.4, pie[1]-9)], [7, 6, 5.2], 'jean', bulto=5, tono=tono)
        bota(L, pie[0]-1, pie[1], 1, math.radians(max(-26, min(20, -dx*1.6 if dx > 0 else -dx*2.2))) if alza == 0 and abs(dx) > 5 and dx < 0 else 0)
    pierna(-sw, 3.4 if fase == 1 else 0, -.16)
    a2 = sw*.8                                             # brazo de atrás se balancea
    brazo(L, (x+1, 75+b), (x+3+a2*.5, 84+b), (x+4+a2, 92+b))
    pierna(sw, 3.4 if fase == 3 else 0, 0)
    t = 71+b
    L.forma([(x-9,t+2), (x-2,t-1), (x+6,t+1), (x+9.4,t+9), (x+10,t+18), (x+9,t+27), (x-9,t+27), (x-10,t+14)], 'cam', bulto=8)
    ch = L.forma([(x-9.4,t+2), (x-2,t-.4), (x+4,t+1), (x+6.6,t+9), (x+7,t+25.4), (x-9.6,t+26), (x-10.6,t+14)], 'chal', bulto=7, ruido=.045)
    for p in ([(x-5.4,t-3), (x-1.8,t-3), (x-1.2,t+28), (x-4.8,t+28)], [(x-12,t+14), (x+9,t+13), (x+9,t+16.8), (x-12,t+17.8)]): L.poli(p, 'cinta', bulto=2.6, borde=.35, clip=ch)
    L.poli([(x-10,t+24), (x+10,t+24), (x+9.8,t+28.6), (x-9.8,t+28.6)], 'cuero', bulto=2.4)
    L.forma([(x-7,t+26.6), (x+3.4,t+26.6), (x+2.8,t+34), (x-1.8,t+36), (x-6.4,t+34)], 'cuero', bulto=3.4, tono=.05)
    L.poli([(x-7,t+26), (x+3.4,t+26), (x+3,t+29.6), (x-6.6,t+29.6)], 'cuero', bulto=1.6, borde=.5, tono=.14); L.disco(x-1.8, t+28.4, .8, .8, (244, 214, 120))
    cabeza_lado(L, x+2, 47+b)
    mano = (x+9.6, t+9)
    martillo(L, mano, 146); brazo(L, (x-1, t+6), (x+4.6, t+15.4), mano)
    return L
def cabeza_lado(L, x, y):
    L.forma([(x-15.6,y-6), (x-17,y+3), (x-13.4,y+11), (x-7,y+11), (x-5,y-4)], 'pelo', bulto=5, ruido=.12)
    cara = L.forma([(x-10,y-8), (x-9.6,y+8), (x-5,y+17), (x+2,y+20.6), (x+9.6,y+19.4), (x+13.4,y+14), (x+14,y+4), (x+13.6,y-6), (x+2,y-12)], 'piel', bulto=10, ruido=.02, tono=.04)
    L.plano(lambda d: d.polygon(L.T(L.curva([(x-8.6,y+8), (x-5,y+17), (x+2,y+20.8), (x+9.6,y+19.6), (x+13.4,y+14), (x+5,y+14)])), fill=255), (96, 78, 66), .34, cara)
    L.elip(x-7.4, y+5, 3.7, 4.8, 'piel', bulto=3); L.disco(x-7.2, y+5.4, 1.5, 2.4, (150, 84, 52), .8)
    L.disco(x+3.6, y+9.8, 3, 2.1, (226, 112, 84), .38, cara)
    ex, ey = x+8.4, y+3.4
    L.disco(ex, ey, 2.8, 3.9, (52, 28, 18)); L.disco(ex+.1, ey+.4, 2.2, 3.2, (250, 246, 238)); L.disco(ex+.8, ey+.5, 1.6, 2.8, (74, 42, 22)); L.disco(ex+1, ey+.7, .9, 1.5, (24, 12, 8)); L.disco(ex+.4, ey-.9, .8, .9, (255, 255, 255))
    L.forma([(ex-4.4, ey-4.6), (ex, ey-6.8), (ex+4, ey-5.2), (ex+3.8, ey-3.6), (ex, ey-4.8), (ex-4, ey-3.2)], 'pelo', bulto=1.6, borde=.4, tono=-.12)
    L.elip(x+15.2, y+8, 3.4, 2.8, 'piel', bulto=2.6, borde=.7, tono=.08)
    L.forma([(x+15.4,y+10.6), (x+10,y+10.6), (x+4.4,y+14), (x+3.4,y+16.4), (x+8.6,y+15.8), (x+14.8,y+14.4)], 'pelo', bulto=2.4, borde=.55, ruido=.14, tono=.03)
    c = L.forma([(x-18,y-5.4), (x-18.4,y-14), (x-12,y-23.6), (x,y-27.4), (x+11,y-23.6), (x+16.4,y-14), (x+16.6,y-6), (x,y-8)], 'casco', bulto=15, ruido=.012)
    L.linea([(x-14,y-20.6), (x-2,y-24.4), (x+12.6,y-19.4)], .9, (185, 116, 8), .7, c); L.linea([(x-6,y-24), (x-6.6,y-8)], .9, (185, 116, 8), .55, c)
    L.forma([(x-19.4,y-6.4), (x,y-9.8), (x+16,y-8.4), (x+25.4,y-3.6), (x+23,y-2), (x+13,y-4.4), (x,y-5.2), (x-18.6,y-3.2)], 'casco', bulto=2.4, tono=.04, ruido=.01)
    L.disco(x-8, y-19.6, 2.6, 3.2, (255, 252, 226), .85, c)

def destello(L, x, y):
    for a in range(0, 360, 45):
        r1, r2 = 3.6, 8.4 if a % 90 == 0 else 6.4; q = math.radians(a+12)
        L.linea([(x+math.cos(q)*r1, y+math.sin(q)*r1), (x+math.cos(q)*r2, y+math.sin(q)*r2)], 2.1, (150, 84, 10))
        L.linea([(x+math.cos(q)*r1, y+math.sin(q)*r1), (x+math.cos(q)*r2, y+math.sin(q)*r2)], 1.1, (255, 232, 120))

def cuadros():
    f = [lado(i) for i in range(4)]
    izq = ((51.5, 76), (44.6, 84), (46.4, 92.6))
    # golpe, sube, arriba, baja
    P = [(((77, 77), (84, 84), (88, 91)), 2, 1.5, 1, 2.6), (((77, 76), (86, 79.6), (90.4, 71.4)), 50, 0, 0, 1.6),
         (((77, 74), (87.6, 69), (92, 59)), 104, -1.4, 0, .6), (((77, 76), (87, 78), (92.6, 73)), 38, .4, 0, 1.8)]
    for i, (b, a, dy, hund, g) in enumerate(P):
        L = frente(izq, b, a, dy=dy, giro=g, estaca=[1.2, 1.2, 0, 0][i], boca='sonrisa')
        if i == 0: destello(L, 104.4, 91)
        f.append(L)
    for i in range(4):
        d = [0, -5, -7, -3][i]; e = [0, 2, 3, 1][i]
        bi = ((52, 75+d), (41-e*.4, 69+d-e), (36-e*.5, 58+d-e)); bd = ((76, 75+d), (87+e*.4, 69+d-e), (92+e*.5, 58+d-e))
        L = frente(bi, bd, 84-e*5, ojos='cerrados' if i in (1, 2) else 'abiertos', boca='risa', dy=d*.35, detras=False)
        f.append(L)
    return f

if __name__ == '__main__':
    fr = [L.imagen(128, 128) for L in cuadros()]
    hoja = Image.new('RGBA', (512, 384))
    for i, im in enumerate(fr): hoja.paste(im, (i % 4*128, i//4*128))
    hoja.save('npc_constructor_obra.png')
    # retrato 104x104: busto dentro de un marco redondo de madera
    k = 16; L = Lienzo(60, 60, k, ox=-34, oy=-15)
    yy, xx = np.mgrid[0:60*k, 0:60*k]/k-30; r = np.hypot(xx, yy)
    t = np.clip((yy+30)/60, 0, 1)[..., None]; L.rgb[:] = np.array([255, 233, 186])*(1-t)+np.array([231, 170, 96])*t; L.a[:] = 1
    torso_frente(L, 64, 71); cabeza_frente(L, 64, 47, 'abiertos', 'sonrisa')
    m = (r < 29.6) & (r > 24.6)
    L.pinta(m, 'cuero', bulto=2.5, borde=.5, tono=.1, veta=np.sin(np.arctan2(yy, xx)*46+np.sin(r*3)*1.4)*.05)
    for a in (45, 135, 225, 315): L.elip(64+27.1*math.cos(math.radians(a)), 45+27.1*math.sin(math.radians(a)), 1.4, 1.4, 'casco', bulto=1.2, borde=.4)
    L.a[r > 29.9] = 0
    L.imagen(104, 104).save('npc_constructor_portrait.png')
    lam = Image.new('RGB', (1024+330, 1152), (120, 130, 120))
    for i, im in enumerate(fr): q = im.resize((384 if 0 else 256, 256), 0); lam.paste(q, (i % 4*256, i//4*270), q)
    p = Image.open('npc_constructor_portrait.png').resize((312, 312), 0); lam.paste(p, (1032, 20), p)
    m = Image.open('../../../Assets/_Projet/Generated/CharacterSprites/mario/movimientos_rnormal_reconstructed.png').convert('RGBA').crop((0, 0, 128, 128)).resize((256, 256), 0); lam.paste(m, (1050, 400), m)
    lam.save('lamina.png'); print({im.getbbox() for im in fr}, max(len(im.getcolors(99999)) for im in fr))
