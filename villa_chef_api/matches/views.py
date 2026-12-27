"""Ranking del Chef VS Chef e historial propio. Nunca se devuelven correos: el alias es ``Chef-XXXX``."""

from datetime import timedelta

from django.db.models import Count, Max, Q
from django.utils import timezone
from rest_framework.permissions import AllowAny, IsAuthenticated
from rest_framework.response import Response
from rest_framework.views import APIView

from .models import MatchPlayer, record_for

MAX_TOP = 100
MAX_HISTORIAL = 20


class VsLeaderboardView(APIView):
    """GET public/vs-leaderboard?period=week|all: más partidas ganadas (solo modo completo)."""

    permission_classes = [AllowAny]

    def get(self, request):
        period = 'week' if request.query_params.get('period') == 'week' else 'all'
        qs = MatchPlayer.objects.filter(match__mode='completo')
        if period == 'week':
            qs = qs.filter(match__ended_at__gte=timezone.now() - timedelta(days=7))
        filas = qs.values('user_id').annotate(
            wins=Count('id', filter=Q(won=True)),
            losses=Count('id', filter=Q(won=False, draw=False)),
            best_sales=Max('sales'),
        ).order_by('-wins', 'losses', '-best_sales', 'user_id')[:MAX_TOP]
        top = [
            {'position': i, 'alias': f'Chef-{f["user_id"]:04d}', **f}
            for i, f in enumerate(filas, start=1)
        ]
        return Response({'period': period, 'top': top})


class MyMatchesView(APIView):
    """GET matches/me: récord y últimas partidas de quien pregunta."""

    permission_classes = [IsAuthenticated]

    def get(self, request):
        ultimas = MatchPlayer.objects.filter(user=request.user).select_related('match').order_by('-match_id')
        return Response({
            **record_for(request.user.pk),
            'last': [
                {
                    'ended_at': p.match.ended_at,
                    'sales': p.sales,
                    'won': p.won,
                    'draw': p.draw,
                    'fight': p.match.fight,
                    'mode': p.match.mode,
                }
                for p in ultimas[:MAX_HISTORIAL]
            ],
        })
