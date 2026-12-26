"""Lo mínimo de scipy.ndimage que usa el empaquetador, solo con numpy."""
import numpy as np
def label(m, est=None):
    """Etiqueta zonas unidas (8 vecinos si se pasa est) juntando tramos por fila."""
    diag = 1 if est is not None else 0; padre = [0]
    def raiz(i):
        while padre[i] != i: padre[i] = padre[padre[i]]; i = padre[i]
        return i
    tramos, antes = [], []
    for y in range(m.shape[0]):
        d = np.diff(np.concatenate([[0], m[y].astype(np.int8), [0]])); ini, fin = np.where(d == 1)[0], np.where(d == -1)[0]; hoy, k = [], 0
        for a, b in zip(ini.tolist(), fin.tolist()):
            mio = 0
            while k < len(antes) and antes[k][1] + diag <= a: k += 1
            j = k
            while j < len(antes) and antes[j][0] < b + diag:
                r = raiz(antes[j][2])
                if not mio: mio = r
                elif r != mio: padre[max(r, mio)] = min(r, mio); mio = min(r, mio)
                j += 1
            if not mio: mio = len(padre); padre.append(mio)
            hoy.append((a, b, mio)); tramos.append((y, a, b, mio))
        antes = hoy
    nombres, sal = {}, np.zeros(m.shape, int)
    for y, a, b, i in tramos: sal[y, a:b] = nombres.setdefault(raiz(i), len(nombres) + 1)
    return sal, len(nombres)
def binary_dilation(m, iterations=1):
    for _ in range(iterations):
        r = m.copy(); r[1:] |= m[:-1]; r[:-1] |= m[1:]; r[:, 1:] |= m[:, :-1]; r[:, :-1] |= m[:, 1:]; m = r
    return m
def sum(m, et, ids): c = np.bincount(et.ravel(), m.ravel().astype(float)); return [c[i] for i in ids]
def center_of_mass(m): ys, xs = np.where(m); return ys.mean(), xs.mean()
def find_objects(m): ys, xs = np.where(m); return [(slice(ys.min(), ys.max() + 1), slice(xs.min(), xs.max() + 1))]
