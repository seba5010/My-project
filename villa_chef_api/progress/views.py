"""Endpoints públicos (solo GET) del ranking y progreso de Villa del Chef.

Están expuestos bajo ``/api/v1/public/`` y no requieren autenticación:

* ``GET /api/v1/public/leaderboard?board=level|reputation&period=week|all``
* ``GET /api/v1/public/characters``
* ``GET /api/v1/public/summary``

Nunca se devuelven correos electrónicos; el alias visible es ``Chef-XXXX``
derivado del ``id`` de usuario.
"""

from django.db.models import Count, Max, OuterRef, Subquery
from django.utils import timezone
from datetime import timedelta

from rest_framework import serializers, status
from rest_framework.permissions import AllowAny, IsAuthenticated
from rest_framework.response import Response
from rest_framework.throttling import UserRateThrottle
from rest_framework.views import APIView

from stats.models import PlayerStats

from .models import Progress

MAX_TOP = 100


def _alias(user_id):
    return 'Chef-{:04d}'.format(user_id)


def _latest_progress_qs():
    """Último registro de progreso de cada usuario (estado actual)."""
    latest = Progress.objects.filter(user=OuterRef('user')).order_by('-reached_at', '-id')
    return Progress.objects.filter(id=Subquery(latest.values('id')[:1]))


def _ordered_qs(board, period):
    qs = _latest_progress_qs()
    if period == 'week':
        cutoff = timezone.now() - timedelta(days=7)
        qs = qs.filter(reached_at__gte=cutoff)
    if board == 'reputation':
        qs = qs.order_by('-reputation', '-level', '-reached_at', 'id')
    else:
        board = 'level'
        qs = qs.order_by('-level', '-reputation', '-reached_at', 'id')
    return qs, board


class LeaderboardView(APIView):
    """GET /api/v1/public/leaderboard?board=level|reputation&period=week|all"""

    permission_classes = [AllowAny]

    def get(self, request, *args, **kwargs):
        board = request.query_params.get('board', 'level')
        period = request.query_params.get('period', 'all')
        if board not in ('level', 'reputation'):
            board = 'level'
        if period not in ('week', 'all'):
            period = 'all'

        qs, board = _ordered_qs(board, period)
        top = qs[:MAX_TOP]
        entries = []
        for position, p in enumerate(top, start=1):
            entries.append({
                'position': position,
                'alias': _alias(p.user_id),
                'user_id': p.user_id,
                'level': p.level,
                'xp': p.xp,
                'reputation': p.reputation,
                'day': p.day,
                'character_id': p.character_id,
                'reached_at': p.reached_at,
            })

        own_position = None
        own_entry = None
        user_id_param = request.query_params.get('user_id')
        if user_id_param is not None:
            try:
                uid = int(user_id_param)
            except (TypeError, ValueError):
                uid = None
            if uid is not None:
                positions = {}
                for position, p in enumerate(qs, start=1):
                    positions[p.user_id] = position
                own_position = positions.get(uid)
                p = Progress.objects.filter(user_id=uid).order_by('-reached_at', '-id').first()
                if p is not None and own_position is not None:
                    own_entry = {
                        'position': own_position,
                        'alias': _alias(p.user_id),
                        'user_id': p.user_id,
                        'level': p.level,
                        'xp': p.xp,
                        'reputation': p.reputation,
                        'day': p.day,
                        'character_id': p.character_id,
                        'reached_at': p.reached_at,
                    }

        return Response({
            'board': board,
            'period': period,
            'top': entries,
            'own_position': own_position,
            'own': own_entry,
        })


class CharactersView(APIView):
    """GET /api/v1/public/characters — ranking de personajes más elegidos."""

    permission_classes = [AllowAny]

    def get(self, request, *args, **kwargs):
        qs = _latest_progress_qs()
        total_users = qs.values('user').distinct().count()
        rows = (
            qs.exclude(character_id='')
            .values('character_id')
            .annotate(count=Count('user', distinct=True))
            .order_by('-count', 'character_id')
        )
        entries = []
        for row in rows:
            percentage = round(row['count'] * 100.0 / total_users, 2) if total_users else 0.0
            entries.append({
                'character_id': row['character_id'],
                'count': row['count'],
                'percentage': percentage,
            })

        stats_qs = PlayerStats.objects.all()
        total_stats = stats_qs.count()
        helper_rows = (
            stats_qs.exclude(helper_character_id='')
            .values('helper_character_id')
            .annotate(count=Count('id'))
            .order_by('-count', 'helper_character_id')
        )
        helper_entries = []
        for row in helper_rows:
            percentage = round(row['count'] * 100.0 / total_stats, 2) if total_stats else 0.0
            helper_entries.append({
                'character_id': row['helper_character_id'],
                'count': row['count'],
                'percentage': percentage,
            })

        outfit_rows = stats_qs.exclude(chef_outfit='').values('chef_outfit').annotate(count=Count('id'))
        outfit_map = {row['chef_outfit']: row['count'] for row in outfit_rows}
        outfit_counts = {
            'black': outfit_map.get('ChefBlack', 0),
            'white': outfit_map.get('ChefWhite', 0),
        }

        def _top_con_uniforme(uniforme):
            fila = (
                stats_qs.filter(chef_outfit=uniforme)
                .exclude(character_id='')
                .values('character_id')
                .annotate(count=Count('id'))
                .order_by('-count', 'character_id')
                .first()
            )
            if not fila:
                return {'character_id': '', 'count': 0, 'percentage': 0.0}
            porcentaje = round(fila['count'] * 100.0 / total_stats, 2) if total_stats else 0.0
            return {'character_id': fila['character_id'], 'count': fila['count'], 'percentage': porcentaje}

        outfit_top = {
            'black': _top_con_uniforme('ChefBlack'),
            'white': _top_con_uniforme('ChefWhite'),
        }

        return Response({
            'total_users': total_users,
            'entries': entries,
            'helper_entries': helper_entries,
            'outfit_counts': outfit_counts,
            'outfit_top': outfit_top,
        })


class SummaryView(APIView):
    """GET /api/v1/public/summary — resumen global del progreso."""

    permission_classes = [AllowAny]

    def get(self, request, *args, **kwargs):
        qs = _latest_progress_qs()
        total_players = qs.values('user').distinct().count()
        agg = qs.aggregate(max_level=Max('level'), max_day=Max('day'))
        top = (
            qs.exclude(character_id='')
            .values('character_id')
            .annotate(count=Count('user', distinct=True))
            .order_by('-count', 'character_id')
            .first()
        )
        return Response({
            'total_players': total_players,
            'max_level': agg['max_level'] or 0,
            'max_day': agg['max_day'] or 0,
            'top_character_id': top['character_id'] if top else '',
            'top_character_count': top['count'] if top else 0,
        })


class ProgressLevelThrottle(UserRateThrottle):
    scope = 'progress_level'
    rate = '20/min'


class ProgressLevelSerializer(serializers.Serializer):
    """Los topes frenan valores imposibles; el servidor no puede comprobar el resto."""

    level = serializers.IntegerField(min_value=1, max_value=50)
    xp = serializers.IntegerField(min_value=0, max_value=1_000_000_000)
    reputation = serializers.IntegerField(min_value=0, max_value=1_000_000)
    day = serializers.IntegerField(min_value=1, max_value=100_000)
    character_id = serializers.RegexField(r'^[a-z0-9_]{0,64}$', required=False, default='', allow_blank=True)


class ProgressLevelView(APIView):
    """POST /api/v1/progress/level: anota el nivel de quien juega. La hora la pone el servidor."""

    permission_classes = [IsAuthenticated]
    throttle_classes = [ProgressLevelThrottle]

    def post(self, request):
        datos = ProgressLevelSerializer(data=request.data)
        if not datos.is_valid():
            return Response({'error': 'invalid_payload', 'detail': datos.errors}, status=status.HTTP_400_BAD_REQUEST)
        Progress.objects.create(user=request.user, reached_at=timezone.now(), **datos.validated_data)
        return Response(status=status.HTTP_201_CREATED)
