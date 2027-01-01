from django.http import FileResponse, Http404
from django.shortcuts import get_object_or_404, render
from django.utils import timezone

from .models import Descarga


def _descargas_contexto():
    try:
        items = list(Descarga.objects.all())
    except Exception:
        items = []
    por = {d.plataforma: d for d in items}
    orden = [Descarga.PLATAFORMA_PC, Descarga.PLATAFORMA_ANDROID, Descarga.PLATAFORMA_IPHONE]
    salida = []
    for clave in orden:
        d = por.get(clave)
        if d is None:
            d = Descarga(plataforma=clave)
        salida.append(d)
    return salida


def index(request):
    """Página de portada pública de Villa del Chef."""
    return render(request, 'web/index.html', {
        'descargas': _descargas_contexto(),
    })


def personajes(request):
    """Página pública de personajes con métricas."""
    return render(request, 'web/personajes.html', {
        'descargas': _descargas_contexto(),
    })


def descargar(request, plataforma):
    """Sirve el archivo de descarga sin cargarlo completo en memoria."""
    claves = {k for k, _ in Descarga.PLATAFORMAS}
    if plataforma not in claves:
        raise Http404('Plataforma no válida')
    if plataforma == Descarga.PLATAFORMA_IPHONE:
        raise Http404('La versión para iPhone todavía no está disponible')
    d = get_object_or_404(Descarga, plataforma=plataforma)
    if not d.disponible:
        raise Http404('No hay archivo disponible')
    archivo = d.archivo.open('rb')
    resp = FileResponse(archivo, as_attachment=True, filename=d.nombre_archivo)
    if d.tamano_bytes:
        resp['Content-Length'] = str(d.tamano_bytes)
    return resp
