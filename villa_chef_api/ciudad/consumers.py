"""Presencia efímera. Al igual que social, requiere un proceso ASGI compartido."""
import asyncio
import json
import os
import re
import secrets
import time
from collections import deque

from channels.db import database_sync_to_async
from channels.generic.websocket import AsyncWebsocketConsumer
from django.contrib.auth import get_user_model
from django.db.models import Q
from rest_framework_simplejwt.tokens import AccessToken
from rest_framework_simplejwt.exceptions import TokenError
from remote_config.models import RemoteConfig
from progress.models import Progress
from social import services
from social.models import Block
from .reglas import canal, mover, vecinos, seccion, GESTOS

grupos = {}
conexiones = {}
MAXIMO = int(os.getenv('CIUDAD_MAX_JUGADORES', '600'))


def permitida():
    config = RemoteConfig.load()
    return config.ciudad_activa and config.ciudad_en_linea and not config.maintenance_message


@database_sync_to_async
def perfil(uid):
    usuario = get_user_model().objects.filter(pk=uid, is_active=True).first()
    if not usuario or not permitida():
        return None
    nivel = Progress.objects.filter(user_id=uid).order_by('-reached_at').values_list('level', flat=True).first()
    if not nivel or nivel < 5:
        return None
    nombre = services.get_or_create_profile(usuario).name
    if '@' in nombre or not re.fullmatch(r'[\w .-]{1,24}', nombre) or nombre.replace('.', '').isdigit():
        nombre = 'Chef'
    return usuario, nombre, set(services.get_friend_ids(uid))


@database_sync_to_async
def restricciones(uid):
    if not permitida():
        return None
    pares = Block.objects.filter(Q(blocker_id=uid) | Q(blocked_id=uid))
    return {a if b == uid else b for a, b in pares.values_list('blocker_id', 'blocked_id')}


@database_sync_to_async
def social(usuario, otro, accion):
    if services.is_blocked(usuario.pk, otro):
        return False
    if accion == 'amigo':
        services.send_friend_request(usuario, services.get_or_create_profile(get_user_model().objects.get(pk=otro)).code)
    elif accion == 'bloquear':
        services.block_user(usuario, otro, encuentro_ciudad=True)
    return True


class CiudadConsumer(AsyncWebsocketConsumer):
    tarea = None
    uid = None
    pos = None
    gesto = ''
    hasta = 0
    ultimo_social = 0

    async def connect(self):
        try:
            pase = dict(self.scope['headers']).get(b'authorization', b'').decode('ascii')
            token = AccessToken(pase.removeprefix('Bearer '))
            self.uid = int(token['user_id'])
            self.vence = token['exp']
        except (TokenError, KeyError, ValueError, TypeError):
            return await self.close(code=4401)
        datos = await perfil(self.uid)
        if not datos or len(conexiones) >= MAXIMO or self.uid in conexiones:
            return await self.close(code=4403)
        self.usuario, self.nombre, amigos = datos
        self.bloqueados = await restricciones(self.uid)
        if self.bloqueados is None or self.uid in conexiones or len(conexiones) >= MAXIMO:
            return await self.close(code=4403)
        self.numero = secrets.token_hex(8)
        self.canal = canal(grupos, amigos)
        grupos.setdefault(self.canal, set()).add(self.uid)
        conexiones[self.uid] = self
        self.tiempos = deque()
        self.inicio = self.ultimo = time.monotonic()
        self.enviar = asyncio.Lock()
        await self.accept()
        self.tarea = asyncio.create_task(self.actualizar())

    def visible(self, otro):
        return (otro is not self and otro.canal == self.canal and self.pos and otro.pos
                and otro.uid not in self.bloqueados and self.uid not in otro.bloqueados
                and vecinos(seccion(*self.pos), seccion(*otro.pos)))

    def publico(self):
        return dict(numero=self.numero, nombre=self.nombre, personaje=self.personaje, ropa=self.ropa,
                    x=self.pos[0], y=self.pos[1], direccion=self.direccion, caminando=self.caminando,
                    gesto=self.gesto if self.hasta > time.monotonic() else '')

    async def emitir(self, **datos):
        async with self.enviar:
            await self.send(text_data=json.dumps(datos))

    async def actualizar(self):
        revisar = time.monotonic() + 5
        try:
            while True:
                await asyncio.sleep(.2)
                ahora = time.monotonic()
                if time.time() >= self.vence or ahora - self.ultimo > 15:
                    break
                if ahora >= revisar:
                    bloqueados = await restricciones(self.uid)
                    if bloqueados is None:
                        break
                    self.bloqueados = bloqueados
                    revisar = ahora + 5
                if self.pos:
                    cercanos = [conexiones[n] for n in grupos[self.canal] if self.visible(conexiones[n])]
                    cercanos.sort(key=lambda c: sum((a-b)**2 for a,b in zip(self.pos,c.pos)))
                    await self.emitir(jugadores=[c.publico() for c in cercanos[:24]])
        except asyncio.CancelledError:
            return
        finally:
            if conexiones.get(self.uid) is self:
                await self.close()

    async def receive(self, text_data=None, bytes_data=None):
        ahora = time.monotonic()
        while self.tiempos and ahora - self.tiempos[0] >= 1:
            self.tiempos.popleft()
        if len(self.tiempos) >= 8 or not text_data or len(text_data) > 512:
            return
        self.tiempos.append(ahora)
        try:
            msg = json.loads(text_data)
            if not isinstance(msg, dict):
                return
            t = msg.get('t')
            if t == 'salir':
                return await self.close()
            if t == 'entrar' and not self.pos:
                self.personaje = msg.get('personaje', '')
                self.ropa = msg.get('ropa', '')
                if not all(isinstance(v, str) and re.fullmatch('[a-z0-9_]{0,48}', v)
                           for v in (self.personaje, self.ropa)):
                    return
            elif not self.pos:
                return
            elif t == 'gesto' and msg.get('gesto') in GESTOS:
                self.gesto, self.hasta = msg['gesto'], ahora + 2
                return
            elif t in ('amigo', 'bloquear', 'reto') and ahora-self.ultimo_social > 2:
                otro = next((c for c in conexiones.values() if c.numero == msg.get('numero') and self.visible(c)), None)
                if not otro or (t == 'reto' and not re.fullmatch('[A-Z0-9]{4,12}', str(msg.get('sala', '')))):
                    return
                self.ultimo_social = ahora
                if not await social(self.usuario, otro.uid, t):
                    return
                if t == 'bloquear':
                    self.bloqueados.add(otro.uid)
                if t == 'reto':
                    await otro.emitir(reto=str(msg['sala']), nombre=self.nombre)
                await self.emitir(aviso={'reto':'Reto enviado', 'amigo':'Solicitud enviada', 'bloquear':'Jugador bloqueado'}[t])
                return
            elif t != 'mover':
                return
            direccion = int(msg.get('direccion', 0)) % 4
            self.pos = mover(self.pos, (float(msg['x']), float(msg['y'])), ahora - self.ultimo)
            self.ultimo = ahora
            self.direccion = direccion
            self.caminando = msg.get('caminando') is True
        except services.SocialError:
            await self.emitir(aviso='No se pudo completar la solicitud.')
        except (KeyError, ValueError, OverflowError, TypeError, RecursionError):
            return

    async def disconnect(self, code):
        if conexiones.get(self.uid) is self:
            conexiones.pop(self.uid)
            grupo = grupos[self.canal]
            grupo.discard(self.uid)
            if not grupo:
                grupos.pop(self.canal)
        if self.tarea:
            self.tarea.cancel()
