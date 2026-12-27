"""WebSocket ``ws/match/``: Django valida el pase y Rust (``salas_rs``) lleva las salas."""

import asyncio
from collections import deque
import json
import logging
import time
from urllib.parse import parse_qs

import salas_rs
from channels.db import database_sync_to_async
from channels.generic.websocket import AsyncWebsocketConsumer
from django.db import DatabaseError, transaction
from rest_framework_simplejwt.exceptions import TokenError
from rest_framework_simplejwt.tokens import AccessToken

from .models import Match, MatchPlayer, record_for

logger = logging.getLogger(__name__)

SIN_PASE = 4401
SERVIDOR_LLENO = 1013
MAX_CONEXIONES = 10_000
MAX_COLA = 128

# Viven en la memoria de este proceso: con varios procesos, los dos chefs tienen que caer en el mismo.
_salas = salas_rs.Gestor()
_conexiones = {}


async def _repartir(envios):
    # Encola antes de cualquier `await` para respetar el orden causal entre corrutinas.
    destinos = []
    vistos = set()
    cerrar = []

    def encolar(lote):
        pendientes = deque(lote)
        while pendientes:
            jugador, texto = pendientes.popleft()
            conexion = _conexiones.get(jugador)
            if conexion is None:
                continue
            if len(conexion._cola) >= MAX_COLA:
                if _conexiones.get(jugador) is conexion:
                    _conexiones.pop(jugador, None)
                conexion._cola.clear()
                cerrar.append(conexion)
                pendientes.extend(_salas.salir(jugador))
                continue
            conexion._cola.append(texto)
            if id(conexion) not in vistos:
                vistos.add(id(conexion))
                destinos.append(conexion)

    encolar(envios)

    while destinos:
        conexion = destinos.pop(0)
        vistos.discard(id(conexion))
        if await conexion._vaciar_cola():
            cerrar.append(conexion)
            encolar(_salas.salir(conexion.channel_name))

    for conexion in cerrar:
        try:
            await conexion.close()
        except Exception:
            pass


@database_sync_to_async
def _guardar(ganador, perdedor, ventas_ganador, ventas_perdedor, pelea, modo, empate):
    """Guarda la partida y devuelve el récord en modo completo de cada uno."""
    with transaction.atomic():
        partida = Match.objects.create(fight=pelea, mode=modo)
        MatchPlayer.objects.create(
            match=partida,
            user_id=ganador,
            sales=ventas_ganador,
            won=not empate,
            draw=empate,
        )
        MatchPlayer.objects.create(
            match=partida,
            user_id=perdedor,
            sales=ventas_perdedor,
            won=False,
            draw=empate,
        )
    return record_for(ganador, mode='completo'), record_for(perdedor, mode='completo')


async def _guardar_resultados():
    for gana, pierde, ventas_gana, ventas_pierde, pelea, modo, empate in _salas.resultados():
        a, b = _conexiones.get(gana), _conexiones.get(pierde)
        if a is None or b is None or a._usuario == b._usuario:
            continue  # jugar contra uno mismo no suma
        try:
            records = await _guardar(
                a._usuario, b._usuario, ventas_gana, ventas_pierde, pelea, modo, empate
            )
        except DatabaseError:
            logger.exception('No se pudo guardar una partida')
            continue
        await _repartir([
            (quien, json.dumps({'t': 'final', **record}))
            for quien, record in zip((gana, pierde), records)
        ])


class MatchConsumer(AsyncWebsocketConsumer):
    async def connect(self):
        token = parse_qs(self.scope['query_string'].decode('ascii', 'ignore')).get('token', [''])[0]
        await self.accept()
        try:
            self._usuario = int(AccessToken(token)['user_id'])
        except (TokenError, KeyError, ValueError):
            await self.close(code=SIN_PASE)
            return
        if len(_conexiones) >= MAX_CONEXIONES:
            await self.close(code=SERVIDOR_LLENO)
            return
        self._cola = deque()
        self._envio_lock = asyncio.Lock()
        _conexiones[self.channel_name] = self

    async def _vaciar_cola(self):
        async with self._envio_lock:
            while self._cola:
                if _conexiones.get(self.channel_name) is not self:
                    self._cola.clear()
                    return False
                texto = self._cola.popleft()
                try:
                    await self.send(text_data=texto)
                except Exception:
                    self._cola.clear()
                    if _conexiones.get(self.channel_name) is self:
                        _conexiones.pop(self.channel_name, None)
                    return True
        return False

    async def receive(self, text_data=None, bytes_data=None):
        if text_data is not None and _conexiones.get(self.channel_name) is self:
            await _repartir(_salas.recibir(self.channel_name, text_data, time.monotonic()))
            await _guardar_resultados()

    async def disconnect(self, code):
        if _conexiones.get(self.channel_name) is self:
            _conexiones.pop(self.channel_name, None)
            self._cola.clear()
            await _repartir(_salas.salir(self.channel_name))
