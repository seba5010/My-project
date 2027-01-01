"""GET /api/v1/contenido/manifiesto (contrato en Reports/Dispatch/dsh/CONTRATO_CONTENIDO.md)."""

import hashlib
import json
from datetime import timezone as tz

from django.db.models import Q
from django.http import HttpResponse
from django.utils import timezone
from django.utils.http import parse_etags
from rest_framework.permissions import AllowAny
from rest_framework.throttling import AnonRateThrottle
from rest_framework.views import APIView

from remote_config.models import RemoteConfig

from .models import Escenario, Novedad, RevisionContenido
from .versiones import compatible, leer_version

CACHE_CONTROL = 'public, max-age=60'


class ManifiestoThrottle(AnonRateThrottle):
    scope = 'contenido_manifiesto'
    rate = '60/min'


def _archivo(campo, sha256, peso):
    if not campo:
        return None
    return {'url': campo.url, 'sha256': sha256, 'bytes': peso}


def _fecha(valor):
    return valor.astimezone(tz.utc).strftime('%Y-%m-%dT%H:%M:%SZ') if valor else None


def construir_manifiesto(version, ahora):
    config = RemoteConfig.load()
    escenarios = Escenario.objects.filter(estado=Escenario.PUBLICADO)
    novedades = Novedad.objects.filter(
        Q(hasta__isnull=True) | Q(hasta__gt=ahora),
        estado=Novedad.PUBLICADO,
        desde__lte=ahora,
    )
    return {
        'revision': RevisionContenido.actual(),
        'version_minima': config.min_client_version,
        'mantenimiento': config.maintenance_message,
        'vs_activo': config.vs_mode_enabled,
        'ciudad_activa': config.ciudad_activa,
        'escenarios': [
            {
                'codigo': e.codigo,
                'nombre': e.nombre,
                'orden': e.orden,
                'dia': _archivo(e.dia, e.dia_sha256, e.dia_bytes),
                'noche': _archivo(e.noche, e.noche_sha256, e.noche_bytes),
                'publico': e.publico,
            }
            for e in escenarios
            if compatible(e, version)
        ],
        'novedades': [
            {
                'codigo': n.codigo,
                'titulo': n.titulo,
                'texto': n.texto,
                'fijada': n.fijada,
                'desde': _fecha(n.desde),
                'hasta': _fecha(n.hasta),
                'imagen': _archivo(n.imagen, n.imagen_sha256, n.imagen_bytes),
            }
            for n in novedades
            if compatible(n, version)
        ],
    }


class ManifiestoView(APIView):
    # Sin autenticación: un pase vencido no debe impedir leer el contenido,
    # y así el límite por IP vale para todas las peticiones.
    authentication_classes = []
    permission_classes = [AllowAny]
    throttle_classes = [ManifiestoThrottle]

    def get(self, request):
        version = leer_version(request.query_params.get('version'))
        datos = construir_manifiesto(version, timezone.now())
        cuerpo = json.dumps(datos, ensure_ascii=False, separators=(',', ':')).encode('utf-8')
        etag = f'"{hashlib.sha256(cuerpo).hexdigest()}"'

        # Algunos proxies convierten el ETag en débil (W/) al comprimir.
        conocidos = [e.removeprefix('W/') for e in parse_etags(request.headers.get('If-None-Match', ''))]
        if etag in conocidos or '*' in conocidos:
            respuesta = HttpResponse(status=304)
        else:
            respuesta = HttpResponse(cuerpo, content_type='application/json; charset=utf-8')
        respuesta['ETag'] = etag
        respuesta['Cache-Control'] = CACHE_CONTROL
        return respuesta
