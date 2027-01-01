"""WebSocket ``ws/social/``: presencia, avisos en vivo y llamadas con audio reenviado."""

import asyncio
from collections import defaultdict, deque
from dataclasses import dataclass
import json
import logging
import re
import secrets
import time
from urllib.parse import parse_qs

from channels.db import database_sync_to_async
from channels.generic.websocket import AsyncWebsocketConsumer
from rest_framework_simplejwt.exceptions import TokenError
from rest_framework_simplejwt.tokens import AccessToken

from .models import FriendRequest, Message, Transferencia
from . import services

logger = logging.getLogger(__name__)

SIN_PASE = 4401
SERVIDOR_LLENO = 1013
MAX_CONEXIONES = 10_000
MAX_COLA = 128

RING_TIMEOUT_SECONDS = 30
MAX_CALL_SECONDS = 60 * 60
MAX_AUDIO_BYTES = 2048
MAX_AUDIO_FRAMES_PER_SEC = 60
MAX_MENSAJES_POR_SEGUNDO = 10
MAX_LLAMADAS_POR_MINUTO = 6
MAX_INVITACIONES_POR_MINUTO = 6
MODOS_INVITACION = ('Coop', 'ChefVsChef', 'RecipeTrading', 'Pool')
CODIGO_SALA = re.compile(r'[A-Z0-9]{4,12}')

_conexiones = {}
_por_usuario = defaultdict(set)


def is_user_online(user_id):
    return bool(_por_usuario.get(user_id))


@dataclass
class Call:
    call_id: str
    caller_id: int
    callee_id: int
    caller_channel: str
    callee_channel: str = None
    state: str = 'ringing'
    ring_timer: object = None
    max_timer: object = None


class CallManager:
    """Máquina de estados en memoria para llamadas 1 a 1 (sin red)."""

    def __init__(self, schedule_fn=None, on_timeout_dispatch=None):
        self.calls_by_id = {}
        self.user_call = {}
        self.audio_peers = {}
        self._schedule_fn = schedule_fn
        self._on_timeout_dispatch = on_timeout_dispatch

    def _schedule(self, delay, callback):
        if self._schedule_fn is not None:
            return self._schedule_fn(delay, callback)
        loop = asyncio.get_running_loop()
        return loop.call_later(delay, callback)

    @staticmethod
    def _cancel_timer(timer):
        if timer is not None:
            try:
                timer.cancel()
            except Exception:
                pass

    def _cancel_timers(self, call):
        self._cancel_timer(call.ring_timer)
        self._cancel_timer(call.max_timer)
        call.ring_timer = None
        call.max_timer = None

    def _finish_call(self, call, reason):
        self._cancel_timers(call)
        call.state = 'ended'
        self.calls_by_id.pop(call.call_id, None)
        if self.user_call.get(call.caller_id) == call.call_id:
            self.user_call.pop(call.caller_id, None)
        if self.user_call.get(call.callee_id) == call.call_id:
            self.user_call.pop(call.callee_id, None)
        self.audio_peers.pop(call.caller_channel, None)
        if call.callee_channel:
            self.audio_peers.pop(call.callee_channel, None)

        events = [('channel', call.caller_channel, {'t': 'call.ended', 'call': call.call_id, 'reason': reason})]
        if call.callee_channel:
            events.append(('channel', call.callee_channel, {'t': 'call.ended', 'call': call.call_id, 'reason': reason}))
        else:
            events.append(('user', call.callee_id, {'t': 'call.ended', 'call': call.call_id, 'reason': reason}))
        return events

    def _timeout_ring(self, call_id):
        call = self.calls_by_id.get(call_id)
        if call is None or call.state != 'ringing':
            return
        events = self._finish_call(call, 'sin_respuesta')
        if self._on_timeout_dispatch is not None:
            self._on_timeout_dispatch(events)

    def _timeout_max(self, call_id):
        call = self.calls_by_id.get(call_id)
        if call is None or call.state != 'active':
            return
        events = self._finish_call(call, 'limite')
        if self._on_timeout_dispatch is not None:
            self._on_timeout_dispatch(events)

    def start_call(self, caller_id, caller_channel, callee_id, caller_profile, callee_online):
        if caller_id == callee_id:
            return [('channel', caller_channel, {'t': 'error', 'err': 'auto_llamada', 'detail': 'No puedes llamarte a ti mismo.'})]
        if caller_id in self.user_call:
            return [('channel', caller_channel, {'t': 'error', 'err': 'ocupado', 'detail': 'Ya estás en una llamada.'})]

        call_id = secrets.token_hex(8)
        if not callee_online:
            return [('channel', caller_channel, {'t': 'call.ended', 'call': call_id, 'reason': 'no_conectado'})]
        if callee_id in self.user_call:
            return [('channel', caller_channel, {'t': 'call.ended', 'call': call_id, 'reason': 'ocupado'})]

        call = Call(
            call_id=call_id,
            caller_id=caller_id,
            callee_id=callee_id,
            caller_channel=caller_channel,
        )
        self.calls_by_id[call_id] = call
        self.user_call[caller_id] = call_id
        self.user_call[callee_id] = call_id
        call.ring_timer = self._schedule(RING_TIMEOUT_SECONDS, lambda: self._timeout_ring(call_id))

        return [
            ('channel', caller_channel, {'t': 'call.ringing', 'call': call_id}),
            ('user', callee_id, {
                't': 'call.incoming',
                'call': call_id,
                'user_id': caller_id,
                'name': caller_profile['name'],
                'character_id': caller_profile['character_id'],
            }),
        ]

    def accept_call(self, callee_id, callee_channel, call_id):
        call = self.calls_by_id.get(call_id)
        if call is None or call.callee_id != callee_id or call.state != 'ringing':
            return [('channel', callee_channel, {'t': 'error', 'err': 'llamada_no_disponible', 'detail': 'La llamada ya no está disponible.'})]

        self._cancel_timer(call.ring_timer)
        call.ring_timer = None
        call.state = 'active'
        call.callee_channel = callee_channel
        self.audio_peers[call.caller_channel] = callee_channel
        self.audio_peers[callee_channel] = call.caller_channel
        call.max_timer = self._schedule(MAX_CALL_SECONDS, lambda: self._timeout_max(call_id))

        return [
            ('channel', call.caller_channel, {'t': 'call.accepted', 'call': call_id}),
            ('channel', callee_channel, {'t': 'call.accepted', 'call': call_id}),
            ('user_except', callee_id, callee_channel, {'t': 'call.ended', 'call': call_id, 'reason': 'ocupado'}),
        ]

    def decline_call(self, callee_id, call_id):
        call = self.calls_by_id.get(call_id)
        if call is None or call.callee_id != callee_id or call.state != 'ringing':
            return []
        return self._finish_call(call, 'rechazada')

    def end_call(self, user_id, call_id, reason='colgada'):
        call = self.calls_by_id.get(call_id)
        if call is None or user_id not in (call.caller_id, call.callee_id):
            return []
        return self._finish_call(call, reason)

    def cut_between(self, user_a_id, user_b_id, reason='colgada'):
        call_id = self.user_call.get(user_a_id)
        call = self.calls_by_id.get(call_id) if call_id else None
        if call is None or {call.caller_id, call.callee_id} != {user_a_id, user_b_id}:
            return []
        return self._finish_call(call, reason)

    def on_disconnect(self, user_id, channel_name, remaining_channels):
        call_id = self.user_call.get(user_id)
        call = self.calls_by_id.get(call_id) if call_id else None
        if call is None:
            return []
        if call.state == 'ringing':
            if (user_id == call.caller_id and channel_name == call.caller_channel) or (
                user_id == call.callee_id and remaining_channels == 0
            ):
                return self._finish_call(call, 'desconexion')
            return []
        if call.state == 'active' and channel_name in (call.caller_channel, call.callee_channel):
            return self._finish_call(call, 'desconexion')
        return []

    def peer_channel_for_audio(self, channel_name):
        return self.audio_peers.get(channel_name)


def _pasa_limite(marcas, maximo, ventana):
    """Ventana deslizante: anota este intento y dice si todavía cabe."""
    ahora = time.monotonic()
    while marcas and marcas[0] <= ahora - ventana:
        marcas.popleft()
    if len(marcas) >= maximo:
        return False
    marcas.append(ahora)
    return True


def _pasa_reciente(marcas):
    return bool(marcas) and marcas[-1] > time.monotonic() - 60.0


# Por usuario y no por conexión: reconectarse no reinicia la cuenta.
_llamadas_hechas = defaultdict(deque)
_invitaciones_hechas = defaultdict(deque)


def _dispatch_from_timeout(events):
    try:
        loop = asyncio.get_running_loop()
    except RuntimeError:
        return
    loop.create_task(_repartir(events))


_calls = CallManager(on_timeout_dispatch=_dispatch_from_timeout)


def _resolve_targets(events):
    resolved = []
    for item in events:
        kind = item[0]
        if kind == 'channel':
            _, ch, payload = item
            resolved.append((ch, payload))
        elif kind == 'user':
            _, uid, payload = item
            for ch in list(_por_usuario.get(uid, ())):
                resolved.append((ch, payload))
        elif kind == 'user_except':
            _, uid, excluded, payload = item
            for ch in list(_por_usuario.get(uid, ())):
                if ch != excluded:
                    resolved.append((ch, payload))
    return resolved


async def _repartir(events):
    destinos = []
    vistos = set()
    cerrar = []

    for channel_name, payload in _resolve_targets(events):
        conn = _conexiones.get(channel_name)
        if conn is None:
            continue
        if len(conn._cola) >= MAX_COLA:
            conn._cola.clear()
            cerrar.append(conn)
            continue
        conn._cola.append(json.dumps(payload))
        if id(conn) not in vistos:
            vistos.add(id(conn))
            destinos.append(conn)

    for conn in destinos:
        if await conn._vaciar_cola():
            cerrar.append(conn)

    for conn in cerrar:
        try:
            await conn.close()
        except Exception:
            pass


@database_sync_to_async
def _hello_counts(user_id):
    unread = Message.objects.filter(to_user_id=user_id, read_at__isnull=True).count()
    requests_count = FriendRequest.objects.filter(to_user_id=user_id).count()
    transfers_count = Transferencia.objects.filter(
        to_user_id=user_id, estado='pendiente'
    ).count()
    return unread, requests_count, transfers_count


@database_sync_to_async
def _friend_ids(user_id):
    return services.get_friend_ids(user_id)


@database_sync_to_async
def _can_call(caller_id, callee_id):
    return services.can_call(caller_id, callee_id)


class SocialConsumer(AsyncWebsocketConsumer):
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
        self._audio_times = deque()
        self._textos = deque()
        self._group_name = f'social_{self._usuario}'

        was_offline = not _por_usuario.get(self._usuario)
        _conexiones[self.channel_name] = self
        _por_usuario[self._usuario].add(self.channel_name)

        if self.channel_layer is not None:
            await self.channel_layer.group_add(self._group_name, self.channel_name)

        # Al conectarse se aplican las devoluciones vencidas y se avisa cuántas
        # transferencias esperan cobro; el teléfono las cobra al sincronizar.
        await database_sync_to_async(services.devolver_vencidas)(self._usuario)
        unread, requests_count, transfers_count = await _hello_counts(self._usuario)
        await _repartir([('channel', self.channel_name, {
            't': 'hello', 'unread': unread, 'requests': requests_count, 'transfers': transfers_count,
        })])

        if was_offline:
            friends = await _friend_ids(self._usuario)
            await _repartir([
                ('user', fid, {'t': 'presence', 'user_id': self._usuario, 'online': True})
                for fid in friends
            ])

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
                    return True
        return False

    async def receive(self, text_data=None, bytes_data=None):
        if _conexiones.get(self.channel_name) is not self:
            return

        if bytes_data is not None:
            await self._forward_audio(bytes_data)
            return

        if text_data is None:
            return
        if not _pasa_limite(self._textos, MAX_MENSAJES_POR_SEGUNDO, 1.0):
            await self._send_error('muy_rapido', 'Vas demasiado rápido.')
            return

        try:
            msg = json.loads(text_data)
        except (ValueError, TypeError):
            await self._send_error('json_invalido', 'Mensaje JSON inválido.')
            return

        if not isinstance(msg, dict):
            await self._send_error('json_invalido', 'El mensaje debe ser un objeto JSON.')
            return

        tipo = msg.get('t')
        if tipo == 'ping':
            await _repartir([('channel', self.channel_name, {'t': 'pong'})])
        elif tipo == 'call.start':
            to_id = msg.get('to')
            if not isinstance(to_id, int) or isinstance(to_id, bool) or not 0 < to_id < 2**63:
                await self._send_error('usuario_invalido', 'Falta el destinatario.')
                return
            if not _pasa_limite(_llamadas_hechas[self._usuario], MAX_LLAMADAS_POR_MINUTO, 60.0):
                await self._send_error('muchas_llamadas', 'Espera un minuto antes de volver a llamar.')
                return
            allowed, caller_profile = await _can_call(self._usuario, to_id)
            if not allowed:
                await self._send_error('no_son_amigos', 'Solo puedes llamar a tus amigos.')
                return
            events = _calls.start_call(
                self._usuario,
                self.channel_name,
                to_id,
                caller_profile,
                is_user_online(to_id),
            )
            await _repartir(events)
        elif tipo == 'invite':
            await self._invitar(msg)
        elif tipo == 'call.accept':
            call_id = msg.get('call')
            if not isinstance(call_id, str) or not call_id:
                await self._send_error('llamada_invalida', 'Falta id de llamada.')
                return
            await _repartir(_calls.accept_call(self._usuario, self.channel_name, call_id))
        elif tipo == 'call.decline':
            call_id = msg.get('call')
            if isinstance(call_id, str) and call_id:
                await _repartir(_calls.decline_call(self._usuario, call_id))
        elif tipo == 'call.end':
            call_id = msg.get('call')
            if isinstance(call_id, str) and call_id:
                await _repartir(_calls.end_call(self._usuario, call_id, reason='colgada'))
        else:
            await self._send_error('tipo_desconocido', 'Tipo de mensaje no soportado.')

    async def _invitar(self, msg):
        """Invitación a una sala: solo entre amigos conectados. El juego la vence a los 60 s."""
        to_id, sala, modo = msg.get('to'), msg.get('room'), msg.get('mode')
        if not isinstance(to_id, int) or isinstance(to_id, bool) or not 0 < to_id < 2**63:
            await self._send_error('usuario_invalido', 'Falta el destinatario.')
            return
        if not isinstance(sala, str) or not CODIGO_SALA.fullmatch(sala) or modo not in MODOS_INVITACION:
            await self._send_error('invitacion_invalida', 'Esa sala no se puede compartir.')
            return
        if not _pasa_limite(_invitaciones_hechas[self._usuario], MAX_INVITACIONES_POR_MINUTO, 60.0):
            await self._send_error('muchas_invitaciones', 'Espera un minuto antes de volver a invitar.')
            return
        allowed, perfil = await _can_call(self._usuario, to_id)
        if not allowed:
            await self._send_error('no_son_amigos', 'Solo puedes invitar a tus amigos.')
            return
        if not is_user_online(to_id):
            await self._send_error('no_conectado', 'Tu amigo no está conectado ahora.')
            return
        await _repartir([('user', to_id, {
            't': 'invite',
            'user_id': self._usuario,
            'name': perfil['name'],
            'character_id': perfil['character_id'],
            'room': sala,
            'mode': modo,
        })])

    async def _forward_audio(self, bytes_data):
        if len(bytes_data) > MAX_AUDIO_BYTES:
            return
        peer_ch = _calls.peer_channel_for_audio(self.channel_name)
        if peer_ch is None:
            return
        if not _pasa_limite(self._audio_times, MAX_AUDIO_FRAMES_PER_SEC, 1.0):
            return

        peer_conn = _conexiones.get(peer_ch)
        if peer_conn is None:
            return
        async with peer_conn._envio_lock:
            if _conexiones.get(peer_ch) is not peer_conn:
                return
            try:
                await peer_conn.send(bytes_data=bytes_data)
            except Exception:
                pass

    async def _send_error(self, err, detail):
        await _repartir([('channel', self.channel_name, {'t': 'error', 'err': err, 'detail': detail})])

    async def social_event(self, event):
        await _repartir([('channel', self.channel_name, event['payload'])])

    async def social_cut_call(self, event):
        events = _calls.cut_between(self._usuario, event['peer_id'], reason=event.get('reason', 'colgada'))
        if events:
            await _repartir(events)

    async def disconnect(self, code):
        if _conexiones.get(self.channel_name) is not self:
            return

        _conexiones.pop(self.channel_name, None)
        self._cola.clear()

        user_channels = _por_usuario.get(self._usuario)
        if user_channels is not None:
            user_channels.discard(self.channel_name)
            remaining = len(user_channels)
            if remaining == 0:
                _por_usuario.pop(self._usuario, None)
                for hechas in (_llamadas_hechas, _invitaciones_hechas):
                    if not _pasa_reciente(hechas.get(self._usuario)):
                        hechas.pop(self._usuario, None)
        else:
            remaining = 0

        if self.channel_layer is not None:
            try:
                await self.channel_layer.group_discard(self._group_name, self.channel_name)
            except Exception:
                pass

        call_events = _calls.on_disconnect(self._usuario, self.channel_name, remaining)
        if call_events:
            await _repartir(call_events)

        if remaining == 0:
            friends = await _friend_ids(self._usuario)
            await _repartir([
                ('user', fid, {'t': 'presence', 'user_id': self._usuario, 'online': False})
                for fid in friends
            ])
