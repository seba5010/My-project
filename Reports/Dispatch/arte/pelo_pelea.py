"""Iguala SOLO el color del pelo de una lámina de pelea al de la ilustración original (no cambia la forma).
Uso: pelo_pelea.py LAMINA SALIDA REF_CARA ALTO_PELO(0-1, parte de arriba de cada figura que es cabeza)"""
import sys; sys.path.insert(0, 'Reports/Dispatch/arte')
import numpy as np
from PIL import Image
import _nd as nd
ent, sal, ref = sys.argv[1:4]; alto = float(sys.argv[4]) if len(sys.argv) > 4 else .42
abre = lambda p: np.array(Image.open(p).convert('RGB')).astype(float); lum = lambda a: a @ [.299, .587, .114]
def oscuro(a): r, g, b = a[..., 0], a[..., 1], a[..., 2]; return (lum(a) < 110) & (lum(a) > 22) & (r - b < 45) & (r - g < 34) & (abs(r - b) < 45)
if len(sys.argv) > 5:                                                                 # 5.º dato cualquiera: pelo castaño en vez de negro
    def oscuro(a): r, g, b = a[..., 0], a[..., 1], a[..., 2]; return (lum(a) < 152) & (lum(a) > 24) & (r - b > 8) & (r - b < 112) & (r > g) & (g >= b - 4) & (r - g < 74)
def perfil(a, m): q = a[m]; l = lum(q); return np.array([np.median(q[(l >= np.percentile(l, x)) & (l <= np.percentile(l, x + 20))], 0) for x in (0, 20, 40, 60, 80)])
o = abre(ref); mo = oscuro(o); mo[int(o.shape[0] * .42):] = False                    # solo la cabellera de la ilustración
a = abre(ent); r, g, b = a[..., 0], a[..., 1], a[..., 2]; fondo = (r > 150) & (b > 150) & (g < 110)
et, n = nd.label(~fondo, np.ones((3, 3))); m = np.zeros(fondo.shape, bool)
for i in range(n):
    ys, xs = np.where(et == i + 1); c = (slice(ys.min(), ys.max() + 1), slice(xs.min(), xs.max() + 1))   # _nd.find_objects da una sola caja
    h, w = c[0].stop - c[0].start, c[1].stop - c[1].start
    if h * w < 9000: continue
    z = oscuro(a[c]) & (et[c] == i + 1); e2, k = nd.label(z, np.ones((3, 3))); zona = np.zeros(z.shape, bool)
    if w > h * 1.4: zona[:, :int(w * .42)] = True                                     # tendido: la cabeza está a la izquierda
    else: zona[:int(h * alto)] = True
    v = z & zona; e2, k = nd.label(v, np.ones((3, 3)))
    if len(sys.argv) > 5 and k: v = e2 == np.argmax(np.bincount(e2.ravel())[1:]) + 1   # castaño: solo la cabellera, sin ojos ni cejas
    m[c] |= v
pa, po = perfil(a, m), perfil(o, mo); la, l = lum(pa), lum(a); s = a.copy()
for k in range(3): s[..., k] = np.where(m, a[..., k] + np.interp(l, la, po[:, k] - pa[:, k]), a[..., k])
Image.fromarray(s.clip(0, 255).astype('uint8')).save(sal); Image.fromarray((m * 255).astype('uint8')).save(sal[:-4] + '_mascara_pelo.png')
print('figuras', n, 'lamina', pa.round().tolist()); print('original', po.round().tolist())
