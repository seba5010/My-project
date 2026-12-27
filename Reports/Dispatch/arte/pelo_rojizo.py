"""Iguala el tono del pelo ROJIZO de una lámina de pelea al de la ilustración (no cambia la forma).
Uso: pelo_rojizo.py LAMINA SALIDA REF_CARA. No toca piel, ribetes, botones ni ropa."""
import sys; sys.path.insert(0, 'Reports/Dispatch/arte')
import numpy as np
from PIL import Image
import _nd as nd
ent, sal, ref = sys.argv[1:4]
abre = lambda p: np.array(Image.open(p).convert('RGB')).astype(float); lum = lambda a: a @ [.299, .587, .114]
def mascara(a, minimo):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]; q = g / np.maximum(r, 1)
    z = (r > 50) & (r - b > 26) & (q > .17) & (q < .52) & (lum(a) < 150) & (b < g + 14) & ~((r > 175) & (g < 52))
    et, n = nd.label(z, np.ones((3, 3))); t = np.bincount(et.ravel()); t[0] = 0
    return (t >= minimo)[et]
P = (5, 20, 35, 50, 65, 80, 95)
perfil = lambda a, m: np.array([np.median(a[m][np.abs(lum(a[m]) - np.percentile(lum(a[m]), p)) < 6], 0) for p in P])
o, a = abre(ref), abre(ent); mo, m = mascara(o, o.shape[0] * o.shape[1] // 60), mascara(a, 900)
po, pa = perfil(o, mo), perfil(a, m); l, s = lum(a), a.copy()
for k in range(3): s[..., k] = np.where(m, a[..., k] + np.interp(l, lum(pa), po[:, k] - pa[:, k]), a[..., k])
Image.fromarray(s.clip(0, 255).astype('uint8')).save(sal); Image.fromarray((m * 255).astype('uint8')).save(sal[:-4] + '_mascara_pelo.png')
print('lamina', pa.round().tolist()); print('original', po.round().tolist())
