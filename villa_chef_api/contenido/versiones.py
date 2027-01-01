import re


def leer_version(texto):
    """'1.2' -> (1, 2, 0, 0). Devuelve None si no empieza con un número."""
    m = re.match(r'\s*([0-9]{1,5}(?:\.[0-9]{1,5}){0,3})', texto or '')
    if not m:
        return None
    partes = [int(p) for p in m.group(1).split('.')]
    return tuple(partes + [0] * (4 - len(partes)))


def compatible(item, version):
    """Sin versión válida solo pasa lo que no tiene límites."""
    minima = leer_version(item.version_min)
    maxima = leer_version(item.version_max)
    if version is None:
        return minima is None and maxima is None
    if minima is not None and version < minima:
        return False
    return maxima is None or version <= maxima
