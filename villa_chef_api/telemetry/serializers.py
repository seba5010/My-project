"""Serializadores de entrada para los lotes de telemetría."""

from django.utils import timezone
from rest_framework import serializers


def _make_aware(value):
    """Los clientes pueden enviar ``ts`` sin zona horaria; se normaliza a UTC."""
    if value is not None and timezone.is_naive(value):
        return timezone.make_aware(value, timezone.get_current_timezone())
    return value


class TelemetryEventInputSerializer(serializers.Serializer):
    """Un evento dentro del lote ``telemetry/events``."""

    name = serializers.CharField(max_length=128, trim_whitespace=True)
    ts = serializers.DateTimeField()
    props = serializers.JSONField(required=False, default=dict)
    session_id = serializers.CharField(max_length=128, trim_whitespace=True)
    client_version = serializers.CharField(
        max_length=32, required=False, allow_blank=True, default=''
    )
    platform = serializers.CharField(
        max_length=32, required=False, allow_blank=True, default=''
    )

    def validate_name(self, value):
        if not value.strip():
            raise serializers.ValidationError('El nombre del evento no puede estar vacío.')
        return value

    def validate_ts(self, value):
        return _make_aware(value)

    def validate_props(self, value):
        return value if value is not None else {}


class ErrorReportInputSerializer(serializers.Serializer):
    """Un error dentro del lote ``telemetry/errors``."""

    message = serializers.CharField(max_length=8000, trim_whitespace=True)
    stack = serializers.CharField(
        max_length=20000, required=False, allow_blank=True, default='',
        trim_whitespace=False,
    )
    scene = serializers.CharField(
        max_length=128, required=False, allow_blank=True, default=''
    )
    client_version = serializers.CharField(
        max_length=32, required=False, allow_blank=True, default=''
    )
    platform = serializers.CharField(
        max_length=32, required=False, allow_blank=True, default=''
    )
    device_model = serializers.CharField(
        max_length=128, required=False, allow_blank=True, default=''
    )
    ts = serializers.DateTimeField()
    # Opcionales: los clientes anteriores no los mandan.
    install_id = serializers.CharField(max_length=64, required=False, allow_blank=True, default='')
    os = serializers.CharField(max_length=128, required=False, allow_blank=True, default='')
    resolution = serializers.CharField(max_length=32, required=False, allow_blank=True, default='')
    previous_log = serializers.CharField(
        max_length=12000, required=False, allow_blank=True, default='',
        trim_whitespace=False,
    )
    ram_mb = serializers.IntegerField(required=False, default=None, min_value=0, max_value=10000000)
    memory_mb = serializers.IntegerField(required=False, default=None, min_value=0, max_value=10000000)
    session_minutes = serializers.IntegerField(required=False, default=None, min_value=0, max_value=1000000)
    game_day = serializers.IntegerField(required=False, default=None, min_value=0, max_value=1000000)
    level = serializers.IntegerField(required=False, default=None, min_value=0, max_value=1000000)
    count = serializers.IntegerField(required=False, default=1, min_value=1, max_value=10000)

    def validate_message(self, value):
        if not value.strip():
            raise serializers.ValidationError('El mensaje del error no puede estar vacío.')
        return value

    def validate_ts(self, value):
        return _make_aware(value)
