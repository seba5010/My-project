"""Sección CONTENIDO del panel (/panel/contenido/)."""

from functools import wraps

from django.contrib import messages
from django.core.paginator import Paginator
from django.db import transaction
from django.http import Http404
from django.shortcuts import get_object_or_404, redirect, render
from django.utils import timezone
from django.views.decorators.http import require_http_methods, require_safe

from panel.views import CHILE_TZ, panel_admin_required
from remote_config.models import RemoteConfig

from .forms import EscenarioForm, InterruptoresForm, NovedadForm
from .models import Contenido, Escenario, Novedad, Publicacion, RevisionContenido

TIPOS = {
    'escenarios': {
        'modelo': Escenario, 'form': EscenarioForm,
        'singular': 'escenario', 'plural': 'Escenarios de pelea', 'nuevo': 'Nuevo escenario',
    },
    'novedades': {
        'modelo': Novedad, 'form': NovedadForm,
        'singular': 'novedad', 'plural': 'Novedades', 'nuevo': 'Nueva novedad',
    },
}

# acción -> (estados desde los que se permite, estado final)
ACCIONES = {
    'publicar': ((Contenido.BORRADOR, Contenido.RETIRADO), Contenido.PUBLICADO),
    'retirar': ((Contenido.PUBLICADO,), Contenido.RETIRADO),
}


def vista_panel(view_func):
    """Permisos del panel y fechas en hora de Chile."""
    @wraps(view_func)
    def _en_hora_chile(request, *args, **kwargs):
        with timezone.override(CHILE_TZ):
            return view_func(request, *args, **kwargs)

    return panel_admin_required(_en_hora_chile)


def _tipo(nombre):
    if nombre not in TIPOS:
        raise Http404
    return TIPOS[nombre]


def _anotar(request, tipo, codigo, accion, revision, detalle=''):
    Publicacion.objects.create(
        usuario=request.user, tipo=tipo, codigo=codigo,
        accion=accion, detalle=detalle, revision=revision,
    )


@require_safe
@vista_panel
def inicio(request):
    return render(request, 'contenido/inicio.html', {
        'escenarios': Escenario.objects.all(),
        'novedades': Novedad.objects.all(),
        'config': RemoteConfig.load(),
        'revision': RevisionContenido.actual(),
    })


@require_http_methods(['GET', 'HEAD', 'POST'])
@vista_panel
def editar(request, tipo, pk=None):
    info = _tipo(tipo)
    modelo, clase_form = info['modelo'], info['form']

    with transaction.atomic():
        objeto = None
        if pk is not None:
            consulta = modelo.objects.select_for_update() if request.method == 'POST' else modelo.objects
            objeto = get_object_or_404(consulta, pk=pk)

        if request.method == 'POST':
            form = clase_form(request.POST, request.FILES, instance=objeto)
            if form.is_valid():
                es_nuevo = form.es_nuevo
                if es_nuevo or set(form.changed_data) - {'confirmar'}:
                    objeto = form.save()
                    publicado = objeto.estado == Contenido.PUBLICADO
                    revision = RevisionContenido.subir() if publicado else RevisionContenido.actual()
                    _anotar(
                        request, objeto.tipo, objeto.codigo,
                        'creado' if es_nuevo else 'editado', revision,
                        '' if es_nuevo else 'Cambió: ' + form.campos_cambiados(),
                    )
                    messages.success(
                        request,
                        'Guardado. Los jugadores ya ven el cambio.' if publicado
                        else 'Guardado. Todavía no lo ven los jugadores: falta publicarlo.',
                    )
                else:
                    messages.info(request, 'No había cambios que guardar.')
                return redirect('panel:contenido:ver', tipo, objeto.pk)
        else:
            form = clase_form(instance=objeto)

    return render(request, 'contenido/formulario.html', {
        'form': form, 'tipo': tipo, 'info': info, 'objeto': objeto,
    })


@require_safe
@vista_panel
def ver(request, tipo, pk):
    info = _tipo(tipo)
    objeto = get_object_or_404(info['modelo'], pk=pk)
    return render(request, 'contenido/ver.html', {
        'objeto': objeto, 'tipo': tipo, 'info': info,
        'historial': Publicacion.objects.filter(tipo=objeto.tipo, codigo=objeto.codigo)
        .select_related('usuario')[:50],
    })


@require_http_methods(['GET', 'HEAD', 'POST'])
@vista_panel
def cambiar_estado(request, tipo, pk, accion):
    """GET pide confirmación; solo el POST cambia datos."""
    info = _tipo(tipo)
    desde, hacia = ACCIONES[accion]

    if request.method == 'POST':
        with transaction.atomic():
            objeto = get_object_or_404(info['modelo'].objects.select_for_update(), pk=pk)
            if objeto.estado not in desde:
                messages.info(request, 'No se hizo nada: ya estaba así.')
                return redirect('panel:contenido:ver', tipo, pk)
            if accion == 'publicar':
                nombre = 'vuelto a publicar' if objeto.estado == Contenido.RETIRADO else 'publicado'
            else:
                nombre = 'retirado'
            objeto.estado = hacia
            objeto.save(update_fields=['estado', 'actualizado'])
            _anotar(request, objeto.tipo, objeto.codigo, nombre, RevisionContenido.subir())
        messages.success(request, f'Listo: {nombre}.')
        return redirect('panel:contenido:ver', tipo, pk)

    objeto = get_object_or_404(info['modelo'], pk=pk)
    if objeto.estado not in desde:
        return redirect('panel:contenido:ver', tipo, pk)
    vencida = bool(getattr(objeto, 'hasta', None)) and objeto.hasta <= timezone.now()
    return render(request, 'contenido/confirmar.html', {
        'objeto': objeto, 'tipo': tipo, 'info': info, 'accion': accion, 'vencida': vencida,
    })


@require_http_methods(['GET', 'HEAD', 'POST'])
@vista_panel
def interruptores(request):
    config = RemoteConfig.load()
    campos = ['ciudad_en_linea', 'ciudad_activa', 'vs_mode_enabled', 'maintenance_message']

    if request.method == 'POST':
        form = InterruptoresForm(request.POST, initial={c: getattr(config, c) for c in campos})
        if form.is_valid():
            cambios = [c for c in campos if getattr(config, c) != form.cleaned_data[c]]
            if cambios:
                with transaction.atomic():
                    detalle = []
                    for campo in cambios:
                        valor = form.cleaned_data[campo]
                        setattr(config, campo, valor)
                        if isinstance(valor, bool):
                            texto = 'encendido' if valor else 'apagado'
                        else:
                            texto = f'"{valor}"' if valor else 'vacío'
                        detalle.append(f'{form.fields[campo].label}: {texto}')
                    config.save()
                    _anotar(
                        request, 'interruptores', '', 'cambiado',
                        RevisionContenido.subir(), '; '.join(detalle),
                    )
                messages.success(request, 'Cambios aplicados.')
            else:
                messages.info(request, 'No había cambios que aplicar.')
            return redirect('panel:contenido:inicio')
    else:
        form = InterruptoresForm(initial={c: getattr(config, c) for c in campos})

    return render(request, 'contenido/interruptores.html', {'form': form})


@require_safe
@vista_panel
def historial(request):
    paginas = Paginator(Publicacion.objects.select_related('usuario'), 50)
    return render(request, 'contenido/historial.html', {
        'pagina': paginas.get_page(request.GET.get('page')),
    })
