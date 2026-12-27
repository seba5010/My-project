"""Iguala SOLO el tono de piel de una lámina de pelea al de la ilustración original. No redibuja nada.
Uso: piel_pelea.py LAMINA SALIDA_PNG REF_CARA.png"""
import sys
import numpy as np
from PIL import Image
abre = lambda p: np.array(Image.open(p).convert('RGB')).astype(float)
def mascara(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > 150) & (r - g > 22) & (g - b > 10) & (g > .46 * r) & (b > .28 * r) & (r - g < 125) & ~((b > 200) & (g > 215))
def tonos(a, m):
    """Color central de la piel con luz y de la piel en sombra."""
    q = a[m]; claro = q[:, 0] > 238; return np.median(q[claro], 0), np.median(q[(q[:, 0] < 232) & (q[:, 0] > 195)], 0)
def main(ent, sal, ref):
    a, o = abre(ent), abre(ref); m = mascara(a); (cl, cs), (ol, os_) = tonos(a, m), tonos(o, mascara(o)); s = a.copy()
    for c in range(3):
        d = np.interp(a[..., 0], [cs[0], cl[0]], [os_[c] - cs[c], ol[c] - cl[c]])   # corrección según qué tan iluminado está
        s[..., c] = np.where(m, a[..., c] + d, a[..., c])
    s = s.clip(0, 255); Image.fromarray(s.astype('uint8')).save(sal); f = tonos(s, m)
    print('luz: era', cl.round(), 'original', ol.round(), 'queda', f[0].round()); print('sombra: era', cs.round(), 'original', os_.round(), 'queda', f[1].round(), '| piel', round(m.mean(), 4))
    Image.fromarray((m * 255).astype('uint8')).save(sal[:-4] + '_mascara.png')
if __name__ == '__main__': main(*sys.argv[1:4])
