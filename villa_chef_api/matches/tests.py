"""Prueba el camino completo de una partida: pase, sala, mensajes y salida."""

import asyncio
from unittest import mock

from channels.testing import WebsocketCommunicator
from django.contrib.auth import get_user_model
from django.test import TransactionTestCase
from rest_framework_simplejwt.tokens import RefreshToken

from . import consumers
from villa_chef_api.asgi import application


class MatchTests(TransactionTestCase):
    def setUp(self):
        user = get_user_model().objects.create_user(username='chef', password='clave-de-prueba-123')
        self.token = str(RefreshToken.for_user(user).access_token)

    async def conectar(self):
        chef = WebsocketCommunicator(application, '/ws/match/?token=' + self.token)
        conectado, _ = await chef.connect()
        self.assertTrue(conectado)
        return chef

    async def test_partida_completa(self):
        ana, beto = await self.conectar(), await self.conectar()
        await ana.send_json_to({'t': 'create', 'mode': 'ChefVsChef', 'name': 'Ana'})
        sala = await ana.receive_json_from()
        self.assertEqual(sala['t'], 'created')

        await beto.send_json_to({'t': 'join', 'code': sala['code'], 'name': 'Beto'})
        self.assertEqual((await beto.receive_json_from())['peer'], 'Ana')
        self.assertEqual((await ana.receive_json_from())['peer'], 'Beto')

        await beto.send_json_to({'t': 'pkt', 'd': '{"Type":11}'})
        self.assertEqual(await ana.receive_json_from(), {'t': 'pkt', 'd': '{"Type":11}'})

        await ana.disconnect()
        self.assertEqual(await beto.receive_json_from(), {'t': 'peer_left'})
        await beto.disconnect()

    async def test_sin_pase_no_entra(self):
        intruso = WebsocketCommunicator(application, '/ws/match/?token=falso')
        await intruso.connect()
        self.assertEqual(await intruso.receive_output(), {'type': 'websocket.close', 'code': 4401})

    async def test_envio_a_conexion_ya_cerrada_limpia_sala_y_avisa_al_rival(self):
        antes = set(consumers._conexiones)
        ana = await self.conectar()
        ana_id = next(iter(set(consumers._conexiones) - antes))
        ana_c = consumers._conexiones[ana_id]
        beto = await self.conectar()
        try:
            await ana.send_json_to({'t': 'create', 'mode': 'ChefVsChef', 'name': 'Ana'})
            sala = await ana.receive_json_from()
            await beto.send_json_to({'t': 'join', 'code': sala['code'], 'name': 'Beto'})
            await beto.receive_json_from()
            await ana.receive_json_from()

            async def send_roto(*args, **kwargs):
                raise RuntimeError('socket cerrado')

            ana_c.send = send_roto
            await beto.send_json_to({'t': 'pkt', 'd': '{"x":1}'})
            self.assertEqual(await beto.receive_json_from(), {'t': 'peer_left'})
            self.assertEqual(consumers._salas.total(), 0)
            self.assertNotIn(ana_id, consumers._conexiones)
        finally:
            await beto.disconnect()
            await ana.disconnect()

    async def test_anfitrion_se_va_mientras_otro_entra_mantiene_orden(self):
        antes = set(consumers._conexiones)
        ana = await self.conectar()
        ana_id = next(iter(set(consumers._conexiones) - antes))
        beto = await self.conectar()
        beto_id = next(iter(set(consumers._conexiones) - antes - {ana_id}))
        beto_c = consumers._conexiones[beto_id]
        tarea_salida = None
        try:
            await ana.send_json_to({'t': 'create', 'mode': 'ChefVsChef', 'name': 'Ana'})
            sala = await ana.receive_json_from()

            original_send = beto_c.send
            en_vuelo = 0
            max_en_vuelo = 0
            primero = True

            async def send_lento(*args, **kwargs):
                nonlocal en_vuelo, max_en_vuelo, primero, tarea_salida
                en_vuelo += 1
                max_en_vuelo = max(max_en_vuelo, en_vuelo)
                try:
                    if primero:
                        primero = False
                        # Se lanza en otra tarea para no bloquear el candado de envío de Beto.
                        tarea_salida = asyncio.create_task(ana.disconnect())
                        await asyncio.sleep(0.02)
                    await original_send(*args, **kwargs)
                finally:
                    en_vuelo -= 1

            beto_c.send = send_lento
            await beto.send_json_to({'t': 'join', 'code': sala['code'], 'name': 'Beto'})
            primero_recibido = await beto.receive_json_from()
            segundo_recibido = await beto.receive_json_from()
            self.assertIsNotNone(tarea_salida)
            await tarea_salida

            self.assertEqual(max_en_vuelo, 1)
            self.assertEqual(primero_recibido['t'], 'joined')
            self.assertEqual(segundo_recibido['t'], 'peer_left')
            self.assertEqual(consumers._salas.total(), 0)
        finally:
            await ana.disconnect()
            await beto.disconnect()

    async def test_envios_concurrentes_no_se_cruzan(self):
        antes = set(consumers._conexiones)
        ana = await self.conectar()
        ana_id = next(iter(set(consumers._conexiones) - antes))
        ana_c = consumers._conexiones[ana_id]
        beto = await self.conectar()
        try:
            await ana.send_json_to({'t': 'create', 'mode': 'ChefVsChef', 'name': 'Ana'})
            sala = await ana.receive_json_from()
            await beto.send_json_to({'t': 'join', 'code': sala['code'], 'name': 'Beto'})
            await beto.receive_json_from()
            await ana.receive_json_from()

            original_send = ana_c.send
            en_vuelo = 0
            max_en_vuelo = 0

            async def send_lento(*args, **kwargs):
                nonlocal en_vuelo, max_en_vuelo
                en_vuelo += 1
                max_en_vuelo = max(max_en_vuelo, en_vuelo)
                try:
                    await asyncio.sleep(0.01)
                    await original_send(*args, **kwargs)
                finally:
                    en_vuelo -= 1

            ana_c.send = send_lento
            await asyncio.gather(
                beto.send_json_to({'t': 'pkt', 'd': '1'}),
                ana.send_json_to({'t': 'ping'}),
            )
            r1 = await ana.receive_json_from()
            r2 = await ana.receive_json_from()
            self.assertEqual(max_en_vuelo, 1)
            self.assertEqual({r1['t'], r2['t']}, {'pkt', 'pong'})
        finally:
            await ana.disconnect()
            await beto.disconnect()

    async def test_limite_de_conexiones_rechaza_con_1013(self):
        uno = None
        dos = None
        with mock.patch.object(consumers, 'MAX_CONEXIONES', 1):
            try:
                uno = await self.conectar()
                dos = WebsocketCommunicator(application, '/ws/match/?token=' + self.token)
                await dos.connect()
                self.assertEqual(
                    await dos.receive_output(),
                    {'type': 'websocket.close', 'code': 1013},
                )
            finally:
                if uno is not None:
                    await uno.disconnect()
                if dos is not None:
                    await dos.disconnect()
