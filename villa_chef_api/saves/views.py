"""Endpoints de guardado en la nube de Villa del Chef.

Rutas relativas (el proyecto las sirve bajo /api/v1/):
  - GET    save        -> JSON completo de la última revisión (bytes tal cual)
  - PUT    save        -> sube una nueva revisión (concurrencia con base_revision)
  - POST   save        -> ídem PUT (alias para clientes que envían POST)
  - GET    save/meta   -> {revision, save_version, level, day, client_updated_at, size}
  - GET   save/history -> últimas 5 revisiones, solo metadatos

Errores con la forma del contrato: {error: code, detail}.
"""

import base64
import binascii
import json
import zlib

from django.db import IntegrityError, transaction
from django.http import HttpResponse
from rest_framework import status
from rest_framework.response import Response
from rest_framework.views import APIView

from .models import SaveRevision
from .serializers import SaveUploadSerializer, build_meta


class PayloadError(Exception):
    """Error de validación del payload con código del contrato."""

    def __init__(self, code: str, detail: str):
        self.code = code
        self.detail = detail
        super().__init__(detail)


def decode_payload(data_gzip_b64: str) -> bytes:
    """Decodifica `data_gzip_b64` (gzip o JSON plano) y devuelve los bytes
    exactos del JSON, sin re-serializar. Valida el límite de 2 MB y que el
    contenido sea JSON válido.

    Lanza PayloadError ante base64 inválido, contenido demasiado grande o
    JSON inválido.
    """
    try:
        raw = base64.b64decode(data_gzip_b64, validate=True)
    except (binascii.Error, ValueError):
        raise PayloadError('invalid_base64', 'data_gzip_b64 no es Base64 válido.')

    max_bytes = SaveRevision.MAX_SAVE_BYTES
    try:
        dec = zlib.decompressobj(16 + zlib.MAX_WBITS)  # cabecera gzip
        out = dec.decompress(raw, max_bytes + 1)
        if dec.unconsumed_tail:
            # La salida tocó el tope: el JSON descomprimido supera el límite.
            raise PayloadError(
                'payload_too_large',
                f'El JSON de partida supera el límite de {max_bytes} bytes.',
            )
        out += dec.flush()
    except PayloadError:
        raise
    except zlib.error:
        out = raw  # No era gzip: se acepta JSON plano.
    else:
        if len(out) > max_bytes:
            raise PayloadError(
                'payload_too_large',
                f'El JSON de partida supera el límite de {max_bytes} bytes.',
            )

    if len(out) > max_bytes:
        raise PayloadError(
            'payload_too_large',
            f'El JSON de partida supera el límite de {max_bytes} bytes.',
        )
    try:
        json.loads(out)
    except (ValueError, UnicodeDecodeError):
        raise PayloadError('invalid_json', 'El contenido decodificado no es JSON válido.')
    return out


def _format_errors(errors: dict) -> str:
    """Une los errores de validación de DRF en un solo `detail` legible."""
    parts = []
    for field, messages in errors.items():
        for message in messages:
            parts.append(f'{field}: {message}')
    return '; '.join(parts) if parts else 'Payload inválido.'


def _conflict_response(user, base_revision: int) -> Response:
    """409 con la meta de la última revisión del servidor."""
    latest = SaveRevision.latest_for(user)
    return Response(
        {
            'error': 'revision_conflict',
            'detail': (
                f'base_revision {base_revision} no coincide con la última '
                f'revisión del servidor ({latest.revision if latest else 0}).'
            ),
            'meta': build_meta(latest),
        },
        status=status.HTTP_409_CONFLICT,
    )


class SaveDetailView(APIView):
    """GET devuelve la partida completa; PUT/POST suben una nueva revisión."""

    def get(self, request):
        revision = SaveRevision.latest_for(request.user)
        if revision is None:
            return Response(
                {
                    'error': 'save_not_found',
                    'detail': 'Este usuario aún no tiene ninguna partida en la nube.',
                },
                status=status.HTTP_404_NOT_FOUND,
            )
        # JSON completo tal cual, byte a byte, como lo guardó el cliente.
        return HttpResponse(bytes(revision.data), content_type='application/json')

    def put(self, request):
        return self._upload(request)

    def post(self, request):
        return self._upload(request)

    def _upload(self, request):
        serializer = SaveUploadSerializer(data=request.data)
        if not serializer.is_valid():
            return Response(
                {'error': 'invalid_payload', 'detail': _format_errors(serializer.errors)},
                status=status.HTTP_400_BAD_REQUEST,
            )
        values = serializer.validated_data

        try:
            data_bytes = decode_payload(values['data_gzip_b64'])
        except PayloadError as exc:
            return Response(
                {'error': exc.code, 'detail': exc.detail},
                status=status.HTTP_400_BAD_REQUEST,
            )

        user = request.user
        expected = SaveRevision.latest_revision_number(user)
        if values['base_revision'] != expected:
            return _conflict_response(user, values['base_revision'])

        try:
            with transaction.atomic():
                revision = SaveRevision.objects.create(
                    user=user,
                    revision=expected + 1,
                    save_version=values['save_version'],
                    level=values['level'],
                    day=values['day'],
                    client_updated_at=values.get('client_updated_at'),
                    data=data_bytes,
                )
                SaveRevision.prune_old(user)
        except IntegrityError:
            # Otra subida creó la misma revisión a la vez: conflicto.
            return _conflict_response(user, values['base_revision'])

        return Response(build_meta(revision), status=status.HTTP_201_CREATED)


class SaveMetaView(APIView):
    """Metadatos de la última revisión. Sin guardado devuelve revisión 0."""

    def get(self, request):
        return Response(build_meta(SaveRevision.latest_for(request.user)))


class SaveHistoryView(APIView):
    """Últimas 5 revisiones, solo metadatos (nunca el JSON de la partida)."""

    def get(self, request):
        revisions = SaveRevision.objects.filter(user=request.user).order_by('-revision')[
            : SaveRevision.MAX_KEPT_REVISIONS
        ]
        items = []
        for revision in revisions:
            item = build_meta(revision)
            item['created_at'] = revision.created_at.isoformat()
            items.append(item)
        return Response({'revisions': items})
