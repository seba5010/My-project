"""Endpoints de ingesta de telemetría.

Respuestas de error con la forma canónica ``{"error": code, "detail": ...}``.
"""

import hashlib
import re

from django.core.cache import cache
from django.db import transaction
from django.utils import timezone
from rest_framework import status
from rest_framework.permissions import AllowAny, IsAuthenticated
from rest_framework.response import Response
from rest_framework.throttling import AnonRateThrottle, UserRateThrottle
from rest_framework.views import APIView

from .limpieza import limpiar_apariciones
from .models import (
    ErrorDevice, ErrorOccurrence, ErrorReport, TelemetryEvent, compute_fingerprint,
)
from .serializers import ErrorReportInputSerializer, TelemetryEventInputSerializer

MAX_EVENTS_PER_BATCH = 100
MAX_ERRORS_PER_BATCH = 20
MAX_OCCURRENCES_PER_GROUP = 20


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
            if cache.add('telemetry_limpieza', 1, timeout=24 * 60 * 60):
                limpiar_apariciones(now)

        return Response(
            {'accepted': len(items), 'groups': len(groups)},
            status=status.HTTP_201_CREATED,
        )


def version_tuple(version):
    """"1.10.2" -> (1, 10, 2), sin ceros al final para que 1.2 y 1.2.0 sean iguales."""
    partes = [int(p) for p in re.findall(r'[0-9]{1,9}', version or '')[:6]]
    while partes and partes[-1] == 0:
        partes.pop()
    return tuple(partes)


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
    total = sum(item.get('count') or 1 for item in reports)

    report = (
        ErrorReport.objects.select_for_update()
        .filter(fingerprint=fingerprint)
        .first()
    )
    if report is None:
        report = ErrorReport.objects.create(
            fingerprint=fingerprint,
            user=user,
            ts=latest['ts'],
            count=total,
            first_seen=now,
            last_seen=now,
            **values,
        )
    else:
        report.count += total
        report.last_seen = now
        report.ts = latest['ts']
        for field, value in values.items():
            setattr(report, field, value)
        if user is not None:
            report.user = user
        fields = ['count', 'last_seen', 'ts', 'user', *values.keys()]
        arreglado = version_tuple(report.version_arreglado)
        if (
            report.estado == ErrorReport.ARREGLADO
            and arreglado
            and any(version_tuple(i.get('client_version', '')) >= arreglado for i in reports)
        ):
            report.estado = ErrorReport.NUEVO
            report.volvio = True
            fields += ['estado', 'volvio']
        report.save(update_fields=fields)

    _guardar_equipos(report, reports)
    _guardar_apariciones(report, reports, now)


def _guardar_equipos(report, reports):
    nuevos = 0
    for install_id in {i.get('install_id', '') for i in reports} - {''}:
        digest = hashlib.sha256(install_id.encode('utf-8')).hexdigest()
        _, creado = ErrorDevice.objects.get_or_create(report=report, install_hash=digest)
        nuevos += int(creado)
    if nuevos:
        report.equipos += nuevos
        report.save(update_fields=['equipos'])


CAMPOS_APARICION = (
    'previous_log', 'device_model', 'os', 'ram_mb', 'memory_mb', 'resolution',
    'session_minutes', 'game_day', 'level', 'scene', 'client_version', 'platform',
)


def _guardar_apariciones(report, reports, now):
    ErrorOccurrence.objects.bulk_create([
        ErrorOccurrence(
            report=report,
            created_at=now,
            count=item.get('count') or 1,
            **{campo: item[campo] for campo in CAMPOS_APARICION if campo in item},
        )
        for item in reports[-MAX_OCCURRENCES_PER_GROUP:]
    ])
    sobran = list(
        report.occurrences.order_by('-created_at', '-id')
        .values_list('id', flat=True)[MAX_OCCURRENCES_PER_GROUP:]
    )
    if sobran:
        ErrorOccurrence.objects.filter(id__in=sobran).delete()
