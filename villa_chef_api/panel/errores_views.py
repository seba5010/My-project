"""Errores que mandan los celulares y PC (/panel/errores/)."""

from django.contrib import messages
from django.core.paginator import Paginator
from django.db.models import Q
from django.http import HttpResponse
from django.shortcuts import get_object_or_404, redirect, render
from django.urls import reverse
from django.utils import timezone
from django.views.decorators.http import require_POST

from telemetry.models import ErrorReport

from .views import formato_fecha_corta_hora_chile, panel_admin_required

POR_PAGINA = 30
MAX_DESCARGA = 500
PLATAFORMAS = (('android', 'Android'), ('pc', 'PC'))


def nombre_plataforma(platform):
    if not platform:
        return '—'
    return 'Android' if 'android' in platform.lower() else 'PC'


def _fila(e):
    return {
        'e': e,
        'titulo': e.message.strip().split('\n')[0][:160],
        'plataforma': nombre_plataforma(e.platform),
        'ultima': formato_fecha_corta_hora_chile(e.last_seen),
    }


@panel_admin_required
def lista(request):
    estado = request.GET.get('estado', '')
    plataforma = request.GET.get('plataforma', '')
    version = request.GET.get('version', '')[:32]
    q = request.GET.get('q', '').strip()[:100]

    errores = ErrorReport.objects.order_by('-last_seen', '-id')
    if estado in dict(ErrorReport.ESTADOS):
        errores = errores.filter(estado=estado)
    if plataforma == 'android':
        errores = errores.filter(platform__icontains='android')
    elif plataforma == 'pc':
        errores = errores.exclude(platform__icontains='android').exclude(platform='')
    if version:
        errores = errores.filter(client_version=version)
    if q:
        errores = errores.filter(
            Q(message__icontains=q) | Q(stack__icontains=q) | Q(scene__icontains=q)
            | Q(device_model__icontains=q) | Q(nota__icontains=q)
        )

    pagina = Paginator(errores, POR_PAGINA).get_page(request.GET.get('pagina'))
    filtros = request.GET.copy()
    filtros.pop('pagina', None)
    versiones = (
        ErrorReport.objects.exclude(client_version='')
        .order_by('-client_version').values_list('client_version', flat=True).distinct()
    )
    return render(request, 'panel/errores.html', {
        'filas': [_fila(e) for e in pagina],
        'pagina': pagina,
        'estados': ErrorReport.ESTADOS,
        'plataformas': PLATAFORMAS,
        'versiones': versiones,
        'f': {'estado': estado, 'plataforma': plataforma, 'version': version, 'q': q},
        'filtros': filtros.urlencode(),
    })


@panel_admin_required
def detalle(request, error_id):
    error = get_object_or_404(ErrorReport, pk=error_id)
    apariciones = [
        {'a': a, 'fecha': formato_fecha_corta_hora_chile(a.created_at),
         'plataforma': nombre_plataforma(a.platform)}
        for a in error.occurrences.all()
    ]
    return render(request, 'panel/error.html', {
        'fila': _fila(error),
        'error': error,
        'primera': formato_fecha_corta_hora_chile(error.first_seen),
        'apariciones': apariciones,
        'estados': ErrorReport.ESTADOS,
    })


@require_POST
@panel_admin_required
def cambiar(request, error_id):
    error = get_object_or_404(ErrorReport, pk=error_id)
    destino = redirect(reverse('panel:error', args=[error.pk]))
    estado = request.POST.get('estado', '')
    version = request.POST.get('version_arreglado', '').strip()[:32]
    if estado not in dict(ErrorReport.ESTADOS):
        messages.error(request, 'Ese estado no existe.')
        return destino
    if estado == ErrorReport.ARREGLADO and not any(c.isdigit() for c in version):
        messages.error(request, 'Para marcarlo arreglado, escribe en qué versión quedó.')
        return destino
    error.estado = estado
    error.nota = request.POST.get('nota', '').strip()[:4000]
    error.version_arreglado = version
    error.volvio = error.volvio and estado in ErrorReport.ABIERTOS
    error.save(update_fields=['estado', 'nota', 'version_arreglado', 'volvio'])
    messages.success(request, 'Guardado.')
    return destino


def texto_para_reparar(errores):
    bloques = [
        'Villa del Chef - errores abiertos ({}), del que afecta a más equipos al que menos.'.format(len(errores)),
        'Generado: {}'.format(formato_fecha_corta_hora_chile(timezone.now())),
    ]
    for n, e in enumerate(errores, 1):
        lineas = [
            '',
            '=' * 72,
            '#{} [{}]{} equipos: {} | veces: {} | última: {}'.format(
                n, e.get_estado_display(), ' VOLVIÓ' if e.volvio else '',
                e.equipos, e.count, formato_fecha_corta_hora_chile(e.last_seen)),
            'Versión: {} | Escena: {} | {} | {}'.format(
                e.client_version or '—', e.scene or '—', nombre_plataforma(e.platform), e.device_model or '—'),
        ]
        if e.nota:
            lineas.append('Nota: ' + e.nota)
        lineas += ['', 'MENSAJE', e.message, '', 'PILA', e.stack or '(sin pila)']
        ultima = e.occurrences.first()
        if ultima is not None and ultima.previous_log:
            lineas += ['', 'ANTES DEL ERROR', ultima.previous_log]
        bloques.append('\n'.join(lineas))
    return '\n'.join(bloques) + '\n'


@panel_admin_required
def descargar(request):
    errores = list(
        ErrorReport.objects.filter(estado__in=ErrorReport.ABIERTOS)
        .order_by('-equipos', '-count', '-last_seen')[:MAX_DESCARGA]
    )
    respuesta = HttpResponse(texto_para_reparar(errores), content_type='text/plain; charset=utf-8')
    respuesta['Content-Disposition'] = 'attachment; filename="errores_para_reparar.txt"'
    respuesta['X-Content-Type-Options'] = 'nosniff'
    return respuesta
