"""Endpoints de ingesta de telemetría.

Respuestas de error con la forma canónica ``{"error": code, "detail": ...}``.
"""

from django.db import transaction
from django.utils import timezone
from rest_framework import status
from rest_framework.permissions import AllowAny, IsAuthenticated
from rest_framework.response import Response
from rest_framework.throttling import AnonRateThrottle, UserRateThrottle
from rest_framework.views import APIView

from .models import ErrorReport, TelemetryEvent, compute_fingerprint
from .serializers import ErrorReportInputSerializer, TelemetryEventInputSerializer

MAX_EVENTS_PER_BATCH = 100
MAX_ERRORS_PER_BATCH = 20


class TelemetryEventsThrottle(UserRateThrottle):
    """Límite para eventos de telemetría (usuarios autenticados)."""
    scope = 'telemetry_events'
    rate = '60/min'


class TelemetryErrorsThrottle(AnonRateThrottle):
    """Límite para reportes de errores (endpoint público/invitados)."""
    rate = '30/min'


class TelemetryErrorsUserThrottle(UserRateThrottle):
    """Límite para reportes de errores de usuarios autenticados."""
    scope = 'telemetry_errors'
    rate = '30/min'


def _error(code, detail, http_status=status.HTTP_400_BAD_REQUEST):
    return Response({'error': code, 'detail': detail}, status=http_status)


def _extract_batch(data, key, limit):
    """Acepta una lista suelta o ``{key: [...]}``; devuelve (items, respuesta_error)."""
    if isinstance(data, list):
        items = data
    elif isinstance(data, dict):
        if key not in data:
            return None, _error(
                'invalid_payload',
                'El cuerpo debe contener la clave "{}" con una lista.'.format(key),
            )
        items = data[key]
    else:
        return None, _error(
            'invalid_payload',
            'El cuerpo debe ser una lista o un objeto con la clave de lote.',
        )

    if not isinstance(items, list):
        return None, _error(
            'invalid_payload', 'La clave "{}" debe ser una lista.'.format(key)
        )
    if len(items) > limit:
        return None, _error(
            'batch_too_large',
            'El lote excede el máximo de {} elementos (recibidos: {}).'.format(
                limit, len(items)
            ),
        )
    return items, None


def _authenticated_user(request):
    user = getattr(request, 'user', None)
    return user if user is not None and user.is_authenticated else None


class TelemetryEventsView(APIView):
    """POST /api/v1/telemetry/events — requiere JWT."""

    permission_classes = [IsAuthenticated]
    throttle_classes = [TelemetryEventsThrottle]

    def post(self, request, *args, **kwargs):
        items, error = _extract_batch(
            request.data, 'events', MAX_EVENTS_PER_BATCH
        )
        if error is not None:
            return error

        serializer = TelemetryEventInputSerializer(data=items, many=True)
        if not serializer.is_valid():
            return _error('validation_error', serializer.errors)

        user = _authenticated_user(request)
        events = [
            TelemetryEvent(
                user=user,
                name=item['name'],
                ts=item['ts'],
                props=item.get('props') or {},
                session_id=item['session_id'],
                client_version=item.get('client_version', ''),
                platform=item.get('platform', ''),
            )
            for item in serializer.validated_data
        ]
        if events:
            TelemetryEvent.objects.bulk_create(events)
        return Response({'accepted': len(events)}, status=status.HTTP_201_CREATED)


class TelemetryErrorsView(APIView):
    """POST /api/v1/telemetry/errors — público (invitados pueden reportar)."""

    permission_classes = [AllowAny]
    throttle_classes = [TelemetryErrorsThrottle, TelemetryErrorsUserThrottle]

    def post(self, request, *args, **kwargs):
        items, error = _extract_batch(
            request.data, 'errors', MAX_ERRORS_PER_BATCH
        )
        if error is not None:
            return error

        serializer = ErrorReportInputSerializer(data=items, many=True)
        if not serializer.is_valid():
            return _error('validation_error', serializer.errors)

        user = _authenticated_user(request)
        # Primero agrupamos el propio lote para minimizar consultas y contar
        # cuántos reportes repetidos llegan en una sola petición.
        groups = {}
        for item in serializer.validated_data:
            fingerprint = compute_fingerprint(
                item['message'], item.get('stack', '')
            )
            groups.setdefault(fingerprint, []).append(item)

        now = timezone.now()
        with transaction.atomic():
            for fingerprint, reports in groups.items():
                _upsert_error_group(fingerprint, reports, user, now)

        return Response(
            {'accepted': len(items), 'groups': len(groups)},
            status=status.HTTP_201_CREATED,
        )


def _upsert_error_group(fingerprint, reports, user, now):
    """Crea el grupo de error o incrementa su contador si ya existe."""
    latest = reports[-1]
    values = {
        'message': latest['message'],
        'stack': latest.get('stack', ''),
        'scene': latest.get('scene', ''),
        'client_version': latest.get('client_version', ''),
        'platform': latest.get('platform', ''),
        'device_model': latest.get('device_model', ''),
    }

    report = (
        ErrorReport.objects.select_for_update()
        .filter(fingerprint=fingerprint)
        .first()
    )
    if report is None:
        ErrorReport.objects.create(
            fingerprint=fingerprint,
            user=user,
            ts=latest['ts'],
            count=len(reports),
            first_seen=now,
            last_seen=now,
            **values,
        )
        return

    report.count += len(reports)
    report.last_seen = now
    report.ts = latest['ts']
    for field, value in values.items():
        setattr(report, field, value)
    if user is not None:
        report.user = user
    report.save(
        update_fields=[
            'count', 'last_seen', 'ts', 'user', *values.keys(),
        ]
    )
