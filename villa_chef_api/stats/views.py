"""Endpoint de reporte de estadísticas acumuladas del jugador."""

from zoneinfo import ZoneInfo

from django.db import transaction
from django.utils import timezone
from rest_framework import serializers, status
from rest_framework.permissions import IsAuthenticated
from rest_framework.response import Response
from rest_framework.throttling import UserRateThrottle
from rest_framework.views import APIView

from .models import DailyActivity, PlayerStats

CHILE_TZ = ZoneInfo('America/Santiago')
MARGEN_TIEMPO_SEGUNDOS = 120

CAMPOS_ACTUALIZABLES = (
    'play_seconds',
    'money_earned',
    'money_spent',
    'money_now',
    'level',
    'xp',
    'day',
    'customers_served',
    'dishes_cooked',
    'vs_cpu_wins',
    'vs_cpu_losses',
    'vs_cpu_draws',
    'character_id',
    'helper_character_id',
    'chef_outfit',
    'client_version',
    'platform',
)


class StatsReportThrottle(UserRateThrottle):
    """Máximo 12 reportes por minuto por usuario."""

    scope = 'stats_report'
    rate = '12/min'


class StatsReportSerializer(serializers.Serializer):
    session_id = serializers.CharField(max_length=128, trim_whitespace=True)
    play_seconds = serializers.IntegerField(min_value=0, max_value=100_000_000, required=False, default=0)
    money_earned = serializers.IntegerField(min_value=0, max_value=10_000_000_000_000, required=False, default=0)
    money_spent = serializers.IntegerField(min_value=0, max_value=10_000_000_000_000, required=False, default=0)
    money_now = serializers.IntegerField(min_value=0, max_value=10_000_000_000_000, required=False, default=0)
    level = serializers.IntegerField(min_value=1, max_value=100, required=False, default=1)
    xp = serializers.IntegerField(min_value=0, max_value=1_000_000_000, required=False, default=0)
    day = serializers.IntegerField(min_value=1, max_value=100_000, required=False, default=1)
    customers_served = serializers.IntegerField(min_value=0, max_value=100_000_000, required=False, default=0)
    dishes_cooked = serializers.IntegerField(min_value=0, max_value=100_000_000, required=False, default=0)
    vs_cpu_wins = serializers.IntegerField(min_value=0, max_value=100_000_000, required=False, default=0)
    vs_cpu_losses = serializers.IntegerField(min_value=0, max_value=100_000_000, required=False, default=0)
    vs_cpu_draws = serializers.IntegerField(min_value=0, max_value=100_000_000, required=False, default=0)
    character_id = serializers.CharField(max_length=64, required=False, allow_blank=True, default='')
    helper_character_id = serializers.CharField(max_length=64, required=False, allow_blank=True, default='')
    chef_outfit = serializers.CharField(max_length=16, required=False, allow_blank=True, default='')
    client_version = serializers.CharField(max_length=32, required=False, allow_blank=True, default='')
    platform = serializers.CharField(max_length=32, required=False, allow_blank=True, default='')

    def validate_session_id(self, value):
        if not value.strip():
            raise serializers.ValidationError('session_id no puede estar vacío.')
        return value


def _delta(nuevo, anterior, cambio_sesion):
    if nuevo >= anterior:
        return nuevo - anterior
    return nuevo if cambio_sesion else 0


class StatsReportView(APIView):
    """POST /api/v1/stats — recibe totales acumulados del juego y suma deltas al día."""

    permission_classes = [IsAuthenticated]
    throttle_classes = [StatsReportThrottle]

    def post(self, request):
        serializer = StatsReportSerializer(data=request.data)
        if not serializer.is_valid():
            return Response(
                {'error': 'invalid_payload', 'detail': serializer.errors},
                status=status.HTTP_400_BAD_REQUEST,
            )
        datos = serializer.validated_data
        session_id = datos['session_id']
        ahora = timezone.now()
        hoy_chile = ahora.astimezone(CHILE_TZ).date()

        with transaction.atomic():
            stats = PlayerStats.objects.select_for_update().filter(user=request.user).first()
            if stats is None:
                delta_segundos = datos['play_seconds']
                delta_ganada = datos['money_earned']
                delta_gastada = datos['money_spent']
                nueva_sesion = 1
                valores = {campo: datos[campo] for campo in CAMPOS_ACTUALIZABLES}
                PlayerStats.objects.create(
                    user=request.user,
                    last_session_id=session_id,
                    last_report_at=ahora,
                    **valores,
                )
            else:
                cambio_sesion = session_id != stats.last_session_id
                delta_segundos = _delta(datos['play_seconds'], stats.play_seconds, cambio_sesion)
                delta_ganada = _delta(datos['money_earned'], stats.money_earned, cambio_sesion)
                delta_gastada = _delta(datos['money_spent'], stats.money_spent, cambio_sesion)
                if stats.last_report_at is not None:
                    transcurrido = max(0, int((ahora - stats.last_report_at).total_seconds()))
                    delta_segundos = min(delta_segundos, transcurrido + MARGEN_TIEMPO_SEGUNDOS)
                nueva_sesion = 1 if cambio_sesion else 0
                for campo in CAMPOS_ACTUALIZABLES:
                    setattr(stats, campo, datos[campo])
                stats.last_session_id = session_id
                stats.last_report_at = ahora
                stats.save()

            actividad, _ = DailyActivity.objects.select_for_update().get_or_create(
                user=request.user,
                date=hoy_chile,
                defaults={'play_seconds': 0, 'money_earned': 0, 'money_spent': 0, 'sessions': 0},
            )
            actividad.play_seconds += delta_segundos
            actividad.money_earned += delta_ganada
            actividad.money_spent += delta_gastada
            actividad.sessions += nueva_sesion
            actividad.save(update_fields=['play_seconds', 'money_earned', 'money_spent', 'sessions'])

        return Response(
            {
                'ok': True,
                'delta_seconds': delta_segundos,
                'delta_earned': delta_ganada,
                'delta_spent': delta_gastada,
            },
            status=status.HTTP_200_OK,
        )
