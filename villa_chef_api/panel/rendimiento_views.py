"""Vista del Centro de rendimiento (/panel/rendimiento/)."""

from datetime import timedelta

from django.conf import settings
from django.http import JsonResponse
from django.shortcuts import render
from django.utils import timezone

from .views import _aplicar_cabeceras_panel, panel_admin_required

from telemetry.rendimiento import estado, resumen
from .rendimiento_sistema import (
    fecha_ultimo_archivo,
    medir_cpu,
    medir_disco,
    medir_ram,
    tamano_archivo_mb,
)

MINUTOS_ACTIVOS = 5
CARPETA_RESPALDOS = 'respaldos'


def _medir_seguro(func, *args, **kwargs):
    """Ejecuta una medicion; ante cualquier excepcion devuelve None."""
    try:
        return func(*args, **kwargs)
    except Exception:
        return None


def _fecha_iso(valor):
    """Convierte una fecha/hora a cadena ISO o devuelve None."""
    if valor is None:
        return None
    if hasattr(valor, 'isoformat'):
        return valor.isoformat()
    return str(valor)


def datos_rendimiento():
    """Recopila todas las mediciones del Centro de rendimiento.

    Cada medicion se protege individualmente: si una lanza excepcion,
    las demas siguen igual y su valor queda en None.
    """
    ahora = timezone.now()

    cpu = _medir_seguro(medir_cpu)
    ram = _medir_seguro(medir_ram)
    disco = _medir_seguro(medir_disco, settings.BASE_DIR)

    base_mb = None
    bases = getattr(settings, 'DATABASES', None) or {}
    if isinstance(bases, dict):
        nombre_db = bases.get('default', {}).get('NAME')
        if nombre_db:
            base_mb = _medir_seguro(tamano_archivo_mb, nombre_db)

    respaldo = _medir_seguro(
        fecha_ultimo_archivo, settings.BASE_DIR / CARPETA_RESPALDOS, 'db_*.sqlite3'
    )
    respaldo = _fecha_iso(respaldo)

    # Salas de juego en este proceso (gestor de Rust, puede no estar disponible).
    salas = None
    try:
        from matches import consumers as matches_consumers
        salas = matches_consumers._salas.total()
    except Exception:
        salas = None

    try:
        desde = ahora - timedelta(minutes=MINUTOS_ACTIVOS)
        from stats.models import PlayerStats
        activos = PlayerStats.objects.filter(last_report_at__gte=desde).count()
    except Exception:
        activos = None

    res = resumen() or {}

    datos = {
        'cpu': cpu,
        'ram': ram,
        'disco': disco,
        'base_mb': base_mb,
        'respaldo': respaldo,
        'salas': salas,
        'activos': activos,
        'estado': estado(
            cpu=cpu if isinstance(cpu, (int, float)) else None,
            ram=ram.get('porcentaje') if isinstance(ram, dict) else None,
            p95=res.get('ms_p95'),
            errores=res.get('porcentaje_errores'),
        ),
        'actualizado': ahora.isoformat(),
    }
    datos.update(res)
    return datos


@panel_admin_required
def rendimiento(request):
    """Pagina del Centro de rendimiento."""
    resp = render(request, 'panel/rendimiento.html')
    return _aplicar_cabeceras_panel(resp)


@panel_admin_required
def rendimiento_datos(request):
    """JsonResponse con las mediciones actuales del servidor."""
    return _aplicar_cabeceras_panel(JsonResponse(datos_rendimiento()))
