"""Consumidor WebSocket del ranking en vivo (``ws/ranking/``).

* Al conectar: se une al grupo ``ranking`` y envía el ``summary`` actual.
* Al recibir un evento ``ranking_update`` del grupo: lo reenvía al cliente.

El payload de grupo tiene la forma::

    {
        "type": "ranking_update",
        "leaderboard": [...top 10...],
        "characters": [...top 5...],
        "summary": {...},
    }
"""

from channels.db import database_sync_to_async
from channels.generic.websocket import AsyncJsonWebsocketConsumer
from django.db.models import Count, Max, OuterRef, Subquery

from .models import Progress


def _latest_qs():
    latest = Progress.objects.filter(user=OuterRef('user')).order_by('-reached_at', '-id')
    return Progress.objects.filter(id=Subquery(latest.values('id')[:1]))


def _top_leaderboard(n=10):
    qs = _latest_qs().order_by('-level', '-reputation', '-reached_at', 'id')[:n]
    return [
        {
            'alias': 'Chef-{:04d}'.format(p.user_id),
            'user_id': p.user_id,
            'level': p.level,
            'xp': p.xp,
            'reputation': p.reputation,
            'day': p.day,
            'character_id': p.character_id,
        }
        for p in qs
    ]


def _top_characters(n=5):
    total = _latest_qs().values('user').distinct().count() or 1
    rows = (
        _latest_qs()
        .exclude(character_id='')
        .values('character_id')
        .annotate(count=Count('user', distinct=True))
        .order_by('-count', 'character_id')[:n]
    )
    return [
        {
            'character_id': row['character_id'],
            'count': row['count'],
            'percentage': round(row['count'] * 100.0 / total, 2),
        }
        for row in rows
    ]


def _summary():
    latest = _latest_qs()
    total = latest.values('user').distinct().count()
    agg = latest.aggregate(max_level=Max('level'), max_day=Max('day'))
    top = (
        latest.exclude(character_id='')
        .values('character_id')
        .annotate(count=Count('user', distinct=True))
        .order_by('-count', 'character_id')
        .first()
    )
    return {
        'total_players': total,
        'max_level': agg['max_level'] or 0,
        'max_day': agg['max_day'] or 0,
        'top_character_id': top['character_id'] if top else '',
        'top_character_count': top['count'] if top else 0,
    }


def build_ranking_payload():
    return {
        'leaderboard': _top_leaderboard(10),
        'characters': _top_characters(5),
        'summary': _summary(),
    }


def broadcast_ranking_update():
    """Envía una actualización de ranking al grupo WebSocket ``ranking``.

    Se invoca desde la señal ``post_save`` de :model:`progress.Progress` y
    desde cualquier vista que registre progreso.
    """
    from asgiref.sync import async_to_sync
    from channels.layers import get_channel_layer

    channel_layer = get_channel_layer()
    if channel_layer is None:
        return
    async_to_sync(channel_layer.group_send)(
        'ranking',
        {
            'type': 'ranking_update',
            **build_ranking_payload(),
        },
    )


class RankingConsumer(AsyncJsonWebsocketConsumer):
    """WebSocket ``ws/ranking/`` del ranking en vivo."""

    async def connect(self):
        self.group_name = 'ranking'
        await self.channel_layer.group_add(self.group_name, self.channel_name)
        await self.accept()
        summary = await database_sync_to_async(_summary)()
        await self.send_json({'type': 'summary', **summary})

    async def disconnect(self, close_code):
        await self.channel_layer.group_discard(self.group_name, self.channel_name)

    async def ranking_update(self, event):
        await self.send_json(event)
