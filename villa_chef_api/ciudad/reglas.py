import math

GESTOS = ('saludo', 'risa', 'aplauso', 'corazon', 'vamos', 'chao')


def seccion(x, y):
    if not (-96 <= x < 247 and -88 <= y < 193):
        return None
    return 1 + sum(x >= n for n in (-20, 89, 169)) + 4 * sum(y < n for n in (97, 55, -2))


def vecinos(a, b):
    if not a or not b:
        return False
    i, j = divmod(a - 1, 4)
    k, l = divmod(b - 1, 4)
    return abs(i - k) + abs(j - l) <= 1


def mover(origen, destino, segundos):
    x, y = destino
    if seccion(x, y) is None:
        return origen
    if origen is None:
        return destino
    dx, dy = x - origen[0], y - origen[1]
    distancia = math.hypot(dx, dy)
    paso = min(1, max(0, segundos)) * 20
    if distancia <= paso:
        return destino
    return origen[0] + dx * paso / distancia, origen[1] + dy * paso / distancia


def canal(grupos, amigos):
    libres = [n for n, ids in grupos.items() if len(ids) < 60]
    if libres:
        return max(libres, key=lambda n: len(amigos.intersection(grupos[n])))
    return next(n for n in range(len(grupos) + 1) if n not in grupos)
