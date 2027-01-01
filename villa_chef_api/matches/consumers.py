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
from django.db import DatabaseError, IntegrityError, transaction
from rest_framework_simplejwt.exceptions import TokenError
from rest_framework_simplejwt.tokens import AccessToken

from social import services as social

from .models import Match, MatchPlayer, record_for

logger = logging.getLogger(__name__)

SIN_PASE = 4401
SERVIDOR_LLENO = 1013
MAX_CONEXIONES = 10_000
MAX_COLA = 128

# Viven en la memoria de este proceso: con varios procesos, los dos chefs tienen que caer en el mismo.
_salas = salas_rs.Gestor()
_conexiones = {}

# Lo que Rust no sabe de cada sala, para los bloqueos.
_codigos = {}  # código de sala -> canal del anfitrión
_cruces = {}  # canal -> _Cruce compartido por los dos chefs

PEER_LEFT = '{"t":"peer_left"}'
SALA_NO_EXISTE = json.dumps({'t': 'error', 'err': 'sala_no_existe', 'detail': 'No hay ninguna sala con ese código.'})
# Tipos de NetworkPacket del juego que hablan de plata o de revancha.
PAQUETE_PARTE_VS = 11
PAQUETE_REVANCHA_POOL = 19
PAQUETE_PARTE_POOL = 21


class _Cruce:
    def __init__(self, anfitrion, invitado):
        self.canales = (anfitrion, invitado)
        self.apuesta = False  # hay plata en juego: un bloqueo espera al final
        self.reportes = set()
        self.bloqueador = None

    def otro(self, canal):
        return self.canales[1] if canal == self.canales[0] else self.canales[0]


def _olvidar(canal):
    cruce = _cruces.pop(canal, None)
    if cruce is not None and _cruces.get(cruce.otro(canal)) is cruce:
        del _cruces[cruce.otro(canal)]


def _olvidar_codigos(canal):
    for codigo in [c for c, quien in _codigos.items() if quien == canal]:
        del _codigos[codigo]


def _leer(texto):
    try:
        dato = json.loads(texto) if len(texto) <= 70_000 else None
    except (ValueError, TypeError, RecursionError):
        return {}
    return dato if isinstance(dato, dict) else {}


def _con_rival(envios, invitado, id_invitado, anfitrion, id_anfitrion):
    """Agrega ``peer_id`` al aviso de entrada: con eso el juego ofrece agregar o bloquear al rival."""
    salida = []
    for quien, texto in envios:
        aviso = _leer(texto)
        if quien == invitado and aviso.get('t') == 'joined':
            texto = json.dumps({**aviso, 'peer_id': id_anfitrion})
        elif quien == anfitrion and aviso.get('t') == 'peer_joined':
            texto = json.dumps({**aviso, 'peer_id': id_invitado})
        salida.append((quien, texto))
    return salida


def _mirar_paquete(cruce, datos):
    """Anota si partió una apuesta. Devuelve True si el paquete pide revancha."""
    paquete = _leer(datos) if isinstance(datos, str) else {}
    tipo = paquete.get('packetType')
    if tipo in (PAQUETE_PARTE_VS, PAQUETE_PARTE_POOL):
        carga = _leer(paquete.get('payloadJson') or '')
        monto = carga.get('bet' if tipo == PAQUETE_PARTE_VS else 'monto')
        cruce.apuesta = isinstance(monto, int) and monto > 0 and not carga.get('sinPlata')
        cruce.reportes.clear()
    return tipo == PAQUETE_REVANCHA_POOL


async def _cortar(cruce):
    """Cierra la sala como una desconexión cualquiera: a los dos les llega ``peer_left``."""
    canal = cruce.bloqueador
    if _cruces.get(canal) is not cruce:
        return
    envios = _salas.salir(canal)
    envios.append((canal, PEER_LEFT))
    _olvidar(canal)
    await _repartir(envios)


async def _repartir(envios):
    # Encola antes de cualquier `await` para respetar el orden causal entre corrutinas.
    destinos = []
    vistos = set()
    cerrar = []

    def encolar(lote):
        pendientes = deque(lote)
        while pendientes:
            jugador, texto = pendientes.popleft()
            if texto == PEER_LEFT:
                _olvidar(jugador)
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
def _hay_bloqueo(user_a, user_b):
    return social.is_blocked(user_a, user_b)


@database_sync_to_async
def _anotar_encuentro(user_a, user_b, modo):
    try:
        social.registrar_encuentro(user_a, user_b, modo)
    except (DatabaseError, IntegrityError):
        logger.exception('No se pudo anotar un encuentro')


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
        if self.channel_layer is not None:
            await self.channel_layer.group_add(f'match_{self._usuario}', self.channel_name)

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
        if text_data is None or _conexiones.get(self.channel_name) is not self:
            return
        msg = _leer(text_data)
        tipo = msg.get('t')
        if tipo == 'join' and isinstance(msg.get('code'), str):
            codigo = ''.join(c for c in msg['code'] if not c.isspace() and c != '-').upper()
            anfitrion = _conexiones.get(_codigos.get(codigo))
            if anfitrion is not None and await _hay_bloqueo(self._usuario, anfitrion._usuario):
                await _repartir([(self.channel_name, SALA_NO_EXISTE)])
                return
            if _conexiones.get(self.channel_name) is not self:
                return

        envios = _salas.recibir(self.channel_name, text_data, time.monotonic())
        # Todo lo que sigue hasta `_repartir` va sin `await`, para no cambiar el orden de los envíos.
        mios = [_leer(texto) for quien, texto in envios if quien == self.channel_name]
        con_error = any(m.get('t') == 'error' for m in mios)
        encuentro = None
        for aviso in mios:
            if aviso.get('t') == 'created':
                _olvidar_codigos(self.channel_name)
                _codigos[aviso['code']] = self.channel_name
            elif aviso.get('t') == 'joined':
                anfitrion = _conexiones.get(_codigos.get(aviso['code']))
                if anfitrion is not None:
                    cruce = _Cruce(anfitrion.channel_name, self.channel_name)
                    _cruces[anfitrion.channel_name] = _cruces[self.channel_name] = cruce
                    if anfitrion._usuario != self._usuario:
                        encuentro = (self._usuario, anfitrion._usuario, aviso['mode'])
                        envios = _con_rival(envios, self.channel_name, self._usuario,
                                            anfitrion.channel_name, anfitrion._usuario)

        cortar = None
        cruce = _cruces.get(self.channel_name)
        if tipo == 'leave':
            _olvidar(self.channel_name)
            _olvidar_codigos(self.channel_name)
        elif cruce is not None and not con_error:
            if tipo == 'pkt' and _mirar_paquete(cruce, msg.get('d')) and cruce.bloqueador:
                cortar = cruce
            elif tipo == 'result':
                cruce.reportes.add(self.channel_name)
                if len(cruce.reportes) == 2:
                    cruce.apuesta = False
                    cortar = cruce if cruce.bloqueador else None

        await _repartir(envios)
        await _guardar_resultados()
        if cortar is not None:
            await _cortar(cortar)
        if encuentro is not None:
            await _anotar_encuentro(*encuentro)

    async def match_block(self, event):
        cruce = _cruces.get(self.channel_name)
        if cruce is None:
            return
        otro = _conexiones.get(cruce.otro(self.channel_name))
        if otro is None or otro._usuario != event['peer_id']:
            return
        cruce.bloqueador = self.channel_name
        if not cruce.apuesta:
            await _cortar(cruce)

    async def disconnect(self, code):
        if getattr(self, '_cola', None) is not None and self.channel_layer is not None:
            await self.channel_layer.group_discard(f'match_{self._usuario}', self.channel_name)
        _olvidar_codigos(self.channel_name)
        if _conexiones.get(self.channel_name) is self:
            _conexiones.pop(self.channel_name, None)
            self._cola.clear()
            await _repartir(_salas.salir(self.channel_name))
        _olvidar(self.channel_name)
