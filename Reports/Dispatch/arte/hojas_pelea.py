"""Hojas de pelea de Chef VS Chef (512x1536: 12 filas x 4 cuadros de 128, mirando a la derecha).
Usa los dibujos de cada personaje: cabeza, torso, piernas, celebración y espalda salen de su propia hoja.
Solo se dibujan el brazo y la pierna que atacan, con su color de piel, manga, pantalón y zapato.
Nunca escribe sobre las hojas originales. Uso: hojas_pelea.py SALIDA [id ...]"""
import sys, os, json, math
import numpy as np
from PIL import Image, ImageFilter
RAIZ = 'Assets/_Projet/Generated/CharacterSprites/'
C, S = 128, 6
FILAS = ['guardia', 'puno', 'patada', 'salto', 'defensa', 'golpeado', 'caido', 'victoria', 'agachado', 'barrida', 'gancho', 'remate']

def celda(h, f, c): return h.crop((c * C, f * C, c * C + C, f * C + C))
def mediana(px): return np.median(px, axis=0) if len(px) else None

class Chef:
    def __init__(s, ruta):
        h = Image.open(ruta).convert('RGBA')
        a = np.array(h); al = a[..., 3].astype(int)
        s.aviso = []
        # negros medio transparentes: se afirman para que no se vea el fondo a través del cuerpo
        a[..., 3] = np.where(al > 120, 255, np.where(al < 28, 0, al)).astype('uint8')
        h = Image.fromarray(a)
        s.quieto, s.paso, s.espalda = celda(h, 6, 0), celda(h, 7, 0), celda(h, 2, 0)
        s.festejo = [celda(h, 15, i) for i in range(4)]
        q = np.array(s.quieto).astype(int); m = q[..., 3] > 128
        ys, xs = np.where(m); s.F, s.T = ys.max() + 1, ys.min()
        alto = s.F - s.T
        piernas = m[s.F - 12:s.F - 3]; s.cx = int(np.mean(np.where(piernas)[1]))
        s.corte = s.F - round(alto * 0.155)                       # bajo el delantal
        cara = q[s.T + int(alto * .30):s.T + int(alto * .52), s.cx:s.cx + 30]
        s.piel = s._piel_cara(cara)
        y0, y1 = s.T + int(alto * .60), s.F - 8
        mask = np.zeros_like(m); mask[y0:y1] = s._es_piel(q)[y0:y1] & m[y0:y1]
        blob = s._mayor(mask)
        if blob is None or blob.sum() < 25:
            s.aviso.append('mano no encontrada'); blob = np.zeros_like(m); blob[s.F - 32:s.F - 20, s.cx - 6:s.cx + 3] = True
        by, bx = np.where(blob); s.mano = blob
        s.codo_y, mx = by.min(), int(np.median(bx))
        s.hombro = np.array([mx + 1.0, max(s.T + alto * .56, s.codo_y - 9.0)])
        fila = np.where(m[int(s.hombro[1]) + 5])[0]
        medio = fila[(fila > s.cx - 6)]
        s.frente = int(medio.max()) if len(medio) else s.cx + 13
        s.frente = min(s.frente, s.cx + 18)
        s.hombro2 = np.array([s.frente - 6.0, s.hombro[1] + 1])
        zona = q[int(s.hombro[1]):max(int(s.hombro[1]) + 4, s.codo_y - 3), mx - 3:mx + 4].reshape(-1, 4)
        zona = zona[(zona[:, 3] > 200)][:, :3]; zona = zona[zona.sum(1) > 60] if (zona.sum(1) > 60).sum() > 6 else zona
        s.tela = mediana(zona) if len(zona) else np.array([45, 42, 45.])
        borde = q[max(0, s.codo_y - 3):s.codo_y + 1, mx - 3:mx + 4].reshape(-1, 4)[:, :3]
        sat = borde.max(1) - borde.min(1); rojo = borde[(sat > 80) & (borde[:, 1] < borde[:, 0] * .45)]
        s.ribete = mediana(rojo) if len(rojo) > 4 else None
        pan = q[s.F - 14:s.F - 7][m[s.F - 14:s.F - 7]][:, :3]; claro = pan[pan.sum(1) > np.percentile(pan.sum(1), 35)]
        s.pantalon = mediana(claro)
        zap = q[s.F - 5:s.F - 1][m[s.F - 5:s.F - 1]][:, :3]; claro = zap[zap.sum(1) > np.percentile(zap.sum(1), 40)]
        s.zapato = mediana(claro)
        s.torso = s.quieto.crop((0, 0, C, s.corte + 3)); s.torso_sin = s._sin_brazo(q, m).crop((0, 0, C, s.corte + 3))
        s.pies, s.abiertas = s._piernas(s.quieto), s._piernas(s.paso); s.apoyo = s._apoyo()

    def _piel_cara(s, cara):
        p = cara.reshape(-1, 4); p = p[p[:, 3] > 200][:, :3]
        r, g, b = p[:, 0], p[:, 1], p[:, 2]
        k = (r > 105) & (r > g * 1.12) & (g > b * 1.02) & (g > r * .48) & (r - b > 34)
        return mediana(p[k]) if k.sum() > 20 else np.array([226, 162, 122.])
    def _es_piel(s, q):
        r, g, b = q[..., 0], q[..., 1], q[..., 2]
        return (np.abs(q[..., :3] - s.piel).sum(-1) < 175) & (r > g * 1.10) & (g > b * 1.0) & (g > r * .45) & (r > 95) & (r - b > 28)
    def _mayor(s, m):
        m = m.copy(); mejor = None
        while m.any():
            y, x = np.argwhere(m)[0]; pila = [(y, x)]; m[y, x] = False; pts = []
            while pila:
                y, x = pila.pop(); pts.append((y, x))
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                    v, w = y + dy, x + dx
                    if 0 <= v < C and 0 <= w < C and m[v, w]: m[v, w] = False; pila.append((v, w))
            if mejor is None or len(pts) > len(mejor): mejor = pts
        if mejor is None: return None
        r = np.zeros((C, C), bool)
        for y, x in mejor: r[y, x] = True
        return r
    def _sin_brazo(s, q, m):
        """Tapa la mano que cuelga con la tela que tiene al lado, para poder subir ese brazo."""
        r = q.copy(); g = np.array(Image.fromarray((s.mano * 255).astype('uint8')).filter(ImageFilter.MaxFilter(5))) > 0
        for y in range(C):
            xs = np.where(g[y] & m[y])[0]
            if not len(xs): continue
            der = [x for x in range(xs.max() + 1, min(C, xs.max() + 12)) if m[y, x] and not g[y, x]]
            for x in xs:
                if der: r[y, x] = q[y, der[min(len(der) - 1, 1 + (xs.max() - x) % max(1, min(5, len(der) - 1)))]]
                else: r[y, x, 3] = 0
            izq = xs.min()
            if der and (izq == 0 or not m[y, izq - 1]): r[y, izq, :3] = (r[y, izq, :3] * .35).astype(int)
        return Image.fromarray(r.astype('uint8'))
    def _piernas(s, im):
        r = Image.new('RGBA', (C, C)); r.paste(im.crop((0, s.corte, C, C)), (0, s.corte)); return r

    def _apoyo(s):
        """Un solo pie en el suelo, el de atrás, para las patadas."""
        a = np.array(s.pies); m = a[..., 3] > 128; xs = np.where(m[s.F - 9:].any(0))[0]; x0, x1 = xs.min(), xs.max()
        ancho = min(int((x1 - x0) * .62), 20); fin = x0 + ancho; r = np.zeros_like(a)
        for y in range(s.corte, C):
            f = np.where(m[y])[0]
            if not len(f): continue
            b = min(fin, f.max()); 
            if b < f.min(): continue
            r[y, f.min():b + 1] = a[y, f.min():b + 1]
            if b < f.max(): r[y, b] = [*(np.minimum(a[y, b, :3] * .25, 40)).astype(int), 255]
        for y in range(s.F - 3, s.F): r[y, fin - (y == s.F - 1):] = 0
        return mover(Image.fromarray(r), s.cx - (x0 + ancho / 2) + 1, 0)

# ---------- dibujo de brazos y piernas ----------
def tramo(cv, p, q, r0, r1, col, borde=1.15, luz=(-.55, -.83)):
    """Cápsula con volumen en cuatro tonos y contorno oscuro, sobre un lienzo S veces más grande."""
    p, q = np.array(p, float) * S, np.array(q, float) * S; r0, r1, b = r0 * S, r1 * S, borde * S
    m = max(r0, r1) + b + 2
    x0, y0 = (max(0, int(min(p[k], q[k]) - m)) for k in (0, 1)); x1, y1 = (min(C * S, int(max(p[k], q[k]) + m) + 1) for k in (0, 1))
    if x1 <= x0 or y1 <= y0: return
    cv = cv[y0:y1, x0:x1]; yy, xx = np.mgrid[y0:y1, x0:x1]; d = q - p; L = max(1e-6, (d ** 2).sum())
    t = np.clip(((xx - p[0]) * d[0] + (yy - p[1]) * d[1]) / L, 0, 1)
    dx, dy = xx - (p[0] + t * d[0]), yy - (p[1] + t * d[1]); dist = np.hypot(dx, dy); r = r0 + (r1 - r0) * t
    col = np.array(col, float); n = (dx * luz[0] + dy * luz[1]) / np.maximum(r, 1)
    tono = np.where(n > .52, 1.22, np.where(n > -.12, 1.0, np.where(n > -.55, .80, .62)))
    rgb = np.clip(col * tono[..., None] + (n > .52)[..., None] * 9, 0, 255)
    contorno = np.clip(col * .20, 0, 60)
    afuera = dist <= r + b; adentro = dist <= r
    cv[afuera] = [*contorno, 255]; cv[adentro] = np.dstack([rgb, np.full(dist.shape, 255)])[adentro]
def lienzo(): return np.zeros((C * S, C * S, 4))
def baja(cv): return Image.fromarray(cv.astype('uint8')).resize((C, C), Image.BOX)
def brazo(ch, h, codo, puno, grande=1.0):
    cv = lienzo(); h, codo, puno = (np.array(v, float) for v in (h, codo, puno))
    mitad = h + (codo - h) * .95
    tramo(cv, codo, puno, 3.5, 3.7, ch.piel)
    tramo(cv, h, mitad, 4.7, 4.9, ch.tela)
    if ch.ribete is not None:
        u = (codo - h) / max(1e-6, np.linalg.norm(codo - h)); n = np.array([-u[1], u[0]]); tramo(cv, mitad + u * 2.6 - n * 3.6, mitad + u * 2.6 + n * 3.6, .9, .9, ch.ribete, .5)
    u = (puno - codo) / max(1e-6, np.linalg.norm(puno - codo)); n = np.array([-u[1], u[0]])
    tramo(cv, puno - u * .4 - n * .9, puno + u * 1.3 + n * .9, 4.7 * grande, 4.7 * grande, ch.piel)
    osc = ch.piel * .62
    for k in (-1.5, 1.1): tramo(cv, puno + u * 2.6 * grande + n * k * grande, puno + u * 4.9 * grande + n * k * grande, .32, .32, osc, 0)   # dedos cerrados
    return baja(cv)
def pierna(ch, cad, rod, tob, punta):
    cv = lienzo(); cad, rod, tob = (np.array(v, float) for v in (cad, rod, tob)); u = np.array(punta, float); u /= np.linalg.norm(u)
    e = tob - rod; e /= np.linalg.norm(e); t2 = tob + e * 2.2
    tramo(cv, t2 - u * 1.8, t2 + u * 8.6, 4.6, 3.9, ch.zapato)
    tramo(cv, t2 - u * 3.2 + e * 3.4, t2 + u * 9.4 + e * 2.9, .9, .9, ch.zapato * .5, 0)      # suela
    tramo(cv, rod, tob, 5.9, 5.3, ch.pantalon); tramo(cv, cad, rod, 7.2, 6.1, ch.pantalon)
    # sin contorno en la rodilla
    tramo(cv, cad + (rod - cad) * .6, rod + (tob - rod) * .35, 5.5, 5.3, ch.pantalon, 0)
    return baja(cv)
def estrella(im, x, y, r):
    cv = lienzo(); yy, xx = np.mgrid[0:C * S, 0:C * S]; dx, dy = (xx - x * S) / (r * S), (yy - y * S) / (r * S)
    a = np.arctan2(dy, dx) + math.pi / 2; d = np.hypot(dx, dy); k = np.abs(((a * 5 / (2 * math.pi)) % 1) * 2 - 1); lim = .42 + .58 * k
    cv[d < lim * 1.25] = [90, 50, 10, 255]; cv[d < lim] = [255, 214, 70, 255]; cv[d < lim * .5] = [255, 246, 190, 255]
    im.alpha_composite(baja(cv))

def girar(im, grados, centro):
    if abs(grados) < .2: return im
    g = im.resize((C * 4, C * 4), Image.NEAREST).rotate(grados, Image.BICUBIC, center=(centro[0] * 4, centro[1] * 4)); return g.resize((C, C), Image.BOX)
def mover(im, dx, dy):
    r = Image.new('RGBA', (C, C)); r.paste(im, (int(round(dx)), int(round(dy)))); return r
def punto(p, grados, centro, dx=0, dy=0):
    a = -math.radians(grados); v = np.array(p, float) - centro; return np.array([v[0] * math.cos(a) - v[1] * math.sin(a), v[0] * math.sin(a) + v[1] * math.cos(a)]) + centro + (dx, dy)

def componer(ch, piernas='pies', inclina=0, dx=0, dy=0, lejano=None, cercano=None, patada=None, delante=False, sube=0, encogidas=False):
    """inclina > 0 echa el cuerpo hacia adelante. Los brazos se dan como (codo, puño, tamaño) desde el hombro."""
    im = Image.new('RGBA', (C, C)); cen = np.array([ch.cx, ch.corte + 0.0]); g = -inclina
    cadera = np.array([ch.cx + 2.0 + dx, ch.corte - 4.0 + dy])
    if patada and not delante: im.alpha_composite(pierna(ch, cadera, cadera + patada[0], cadera + patada[1], patada[2]))
    if encogidas:
        im.alpha_composite(pierna(ch, cadera + (3, 0), cadera + (12, 3), cadera + (9, 13), (1, .35)))
        im.alpha_composite(pierna(ch, cadera + (-2, 1), cadera + (6, 6), cadera + (0, 15), (1, .5)))
    elif piernas: im.alpha_composite(mover(getattr(ch, piernas), 0, -sube))
    if lejano:
        h = punto(ch.hombro2, g, cen, dx, dy); im.alpha_composite(brazo(ch, h, h + lejano[0], h + lejano[1], lejano[2]))
    torso = Image.new('RGBA', (C, C)); torso.paste(ch.torso_sin if cercano else ch.torso, (0, 0))
    im.alpha_composite(mover(girar(torso, g, cen), dx, dy))
    if patada and delante: im.alpha_composite(pierna(ch, cadera, cadera + patada[0], cadera + patada[1], patada[2]))
    if cercano:
        h = punto(ch.hombro, g, cen, dx, dy); im.alpha_composite(brazo(ch, h, h + cercano[0], h + cercano[1], cercano[2]))
    return im

def tumbar(ch, grados, dy=0, estrellas=0):
    b = componer(ch, 'pies'); im = girar(b, grados, (ch.cx, ch.F - 46)); a = np.array(im)[..., 3]; ys, xs = np.where(a > 90)
    im = mover(im, 64 - (xs.min() + xs.max()) / 2, ch.F - 1 - ys.max() + dy)
    if estrellas:
        for i in range(3): t = i * 2.1 + estrellas; estrella(im, 34 + 15 * math.cos(t), ch.F - 52 + 5 * math.sin(t), 4.6 - i * .5)
    return im

def hoja(ch):
    A = lambda ex, ey, px, py, g=1.0: ((ex, ey), (px, py), g)
    P = lambda rx, ry, tx, ty, ux, uy: ((rx, ry), (tx, ty), (ux, uy))
    guardia = [componer(ch, 'abiertas', 3, 0, d, A(5, 9, 12, -1 + e), A(7, 10, 15, 3 - e)) for d, e in ((0, 0), (1, 0), (2, 1), (1, 1))]
    f = {
        'guardia': guardia,
        'puno': [componer(ch, 'abiertas', -5, -2, 0, A(-2, 9, 7, 6), A(6, 10, 14, 2)), componer(ch, 'abiertas', 7, 2, 0, A(8, 4, 19, 1, 1.1), A(5, 10, 12, 4)),
                 componer(ch, 'abiertas', 12, 4, 1, A(12, 1, 29, -1, 1.35), A(2, 10, 8, 7)), componer(ch, 'abiertas', 6, 2, 0, A(7, 6, 17, 3), A(5, 10, 12, 4))],
        'patada': [componer(ch, 'apoyo', -4, 0, 0, None, A(6, 10, 14, 2), P(12, -4, 14, 8, 1, .5)), componer(ch, 'apoyo', -11, -1, 0, None, A(6, 10, 14, 1), P(15, -9, 25, -5, 1, -.4)),
                   componer(ch, 'apoyo', -17, -2, 0, None, A(5, 10, 13, 3), P(17, -8, 36, -14, .55, -1)), componer(ch, 'apoyo', -7, 0, 0, None, A(6, 10, 14, 2), P(14, -3, 20, 7, 1, .3))],
        'salto': [componer(ch, 'abiertas', 8, 0, 8, None, A(-4, 9, -6, 17)), componer(ch, 'pies', 2, 0, -3, A(9, 0, 18, -9), A(-3, 10, -2, 18), sube=3),
                  componer(ch, None, 6, 0, -3, A(6, 8, 14, 2), A(6, 10, 14, 3), encogidas=True), componer(ch, 'abiertas', 0, 0, -1, A(8, 2, 15, -5), A(-6, 8, -11, 13), sube=1)],
        'defensa': [componer(ch, 'abiertas', 0, 0, 1, A(5, 8, 10, -3), A(7, 10, 15, 0)), componer(ch, 'abiertas', 3, 0, 2, A(9, 5, 17, -7), A(11, 8, 17, -1)),
                    componer(ch, 'abiertas', 4, 0, 3, A(10, 4, 18, -9), A(12, 7, 19, -3)), componer(ch, 'abiertas', 1, -2, 3, A(9, 4, 16, -9), A(11, 7, 17, -3))],
        'golpeado': [componer(ch, 'abiertas', -19, -3, 1, A(9, 0, 17, -9)), componer(ch, 'pies', -24, -4, 1, A(9, 1, 18, -5)),
                     componer(ch, 'pies', -14, -2, 1, A(8, 5, 15, 3)), componer(ch, 'abiertas', -5, 0, 1, A(6, 8, 12, 4))],
        'caido': [tumbar(ch, 48, -10), tumbar(ch, 74, -4), tumbar(ch, 90, 0, .3), tumbar(ch, 90, 0, 1.5)],
        'victoria': ch.festejo,
        'agachado': [componer(ch, 'abiertas', 5, 1, 9 + d, A(5, 9, 12, -1), A(7, 9, 15, 2)) for d in (-3, 0, 1, 0)],
        'barrida': [componer(ch, 'apoyo', -6, -2, 7, None, A(-5, 9, -8, 15), P(12, 0, 16, 7, 1, .2)), componer(ch, 'apoyo', -13, -4, 8, None, A(-6, 8, -11, 14), P(17, 2, 30, 6, 1, .02)),
                    componer(ch, 'apoyo', -16, -5, 8, None, A(-6, 8, -12, 13), P(19, 3, 39, 7, 1, -.15)), componer(ch, 'apoyo', -6, -2, 6, None, A(-5, 9, -8, 15), P(13, 0, 20, 7, 1, .1))],
        'gancho': [componer(ch, 'abiertas', 9, 1, 8, A(3, 11, 11, 13), A(6, 10, 14, 3)), componer(ch, 'abiertas', 2, 2, 1, A(11, 5, 21, -4, 1.15), A(4, 10, 11, 6)),
                   componer(ch, 'pies', -7, 2, -4, A(12, -5, 21, -25, 1.35), A(-3, 10, -3, 18), sube=4), componer(ch, 'pies', -3, 1, -2, A(12, -2, 20, -15, 1.1), A(-2, 10, 0, 18), sube=2)],
        'remate': [componer(ch, 'abiertas', 10, 0, 3, None, A(-6, 7, -12, 9)), ch.espalda,
                   componer(ch, 'apoyo', -23, -4, -1, None, A(-6, 8, -13, 11), P(17, -12, 36, -21, .35, -1)), componer(ch, 'apoyo', -10, -1, 0, None, A(6, 10, 13, 3), P(16, -4, 28, 3, 1, -.2))],
    }
    r = Image.new('RGBA', (C * 4, C * len(FILAS)))
    for i, n in enumerate(FILAS):
        for j in range(4): r.paste(f[n][j], (j * C, i * C))
    return r

def deshabilitados(): return {'luis', 'nikol'}   # sus hojas base están rechazadas: primero las rehace Codex
if __name__ == '__main__':
    salida = sys.argv[1]; os.makedirs(salida, exist_ok=True)
    ids = sys.argv[2:] or [c['id'] for c in json.load(open('Assets/_Projet/Resources/Characters/character_index.json', encoding='utf-8'))['characters'] if (c['selectableAsPlayer'] or c['selectableAsHelper']) and c['id'] not in deshabilitados()]
    for i in ids:
        for suf, nom in (('rnchef', 'negro'), ('rbchef', 'blanco')):
            ruta = f'{RAIZ}{i}/movimientos_{suf}_reconstructed.png'
            if not os.path.exists(ruta): print(i, nom, 'SIN HOJA'); continue
            ch = Chef(ruta); hoja(ch).save(f'{salida}/{i}_{nom}.png')
            if ch.aviso: print(i, nom, ch.aviso)
