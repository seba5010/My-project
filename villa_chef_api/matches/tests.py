"""Prueba el camino completo de una partida: pase, sala, mensajes y salida."""

import asyncio
from datetime import timedelta
import json
import time
from unittest import mock

from channels.db import database_sync_to_async
from channels.testing import WebsocketCommunicator
from django.contrib.auth import get_user_model
from django.test import TransactionTestCase
from django.utils import timezone
from rest_framework.test import APITestCase
from rest_framework_simplejwt.tokens import RefreshToken

from social import services as social
from social.models import Encuentro

from . import consumers
from .models import Match, MatchPlayer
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

    async def jugar(self, token_rival, gane_ana, gane_beto, extra_ana=None, extra_beto=None, mine_ana=None, mine_beto=None):
        """Dos rondas de 90 s con el reloj adelantado. Devuelve lo que recibe cada uno al final."""
        reloj = mock.Mock()
        reloj.monotonic.return_value = 1000.0
        mine_ana = mine_ana if mine_ana is not None else [6000, 3000]
        mine_beto = mine_beto if mine_beto is not None else [4000, 1000]
        with mock.patch.object(consumers, 'time', reloj):
            ana = await self.conectar()
            propio, self.token = self.token, token_rival
            beto = await self.conectar()
            self.token = propio
            try:
                await ana.send_json_to({'t': 'create', 'mode': 'ChefVsChef', 'name': 'Ana'})
                sala = await ana.receive_json_from()
                await beto.send_json_to({'t': 'join', 'code': sala['code'], 'name': 'Beto'})
                await beto.receive_json_from()
                await ana.receive_json_from()
                reloj.monotonic.return_value = 1190.0
                msg_ana = {'t': 'result', 'mine': mine_ana, 'theirs': mine_beto, 'won': gane_ana}
                msg_beto = {'t': 'result', 'mine': mine_beto, 'theirs': mine_ana, 'won': gane_beto}
                if extra_ana:
                    msg_ana.update(extra_ana)
                if extra_beto:
                    msg_beto.update(extra_beto)
                await ana.send_json_to(msg_ana)
                await beto.send_json_to(msg_beto)
                if await beto.receive_nothing(timeout=0.6):
                    return None, None
                return await ana.receive_json_from(), await beto.receive_json_from()
            finally:
                await ana.disconnect()
                await beto.disconnect()

    def pase_de(self, nombre):
        user = get_user_model().objects.create_user(username=nombre)
        return str(RefreshToken.for_user(user).access_token)

    async def test_resultado_se_guarda_y_cada_uno_recibe_su_record(self):
        token = await database_sync_to_async(self.pase_de)('beto')
        ana, beto = await self.jugar(token, True, False)
        self.assertEqual(ana, {'t': 'final', 'wins': 1, 'losses': 0, 'draws': 0})
        self.assertEqual(beto, {'t': 'final', 'wins': 0, 'losses': 1, 'draws': 0})
        gana = await MatchPlayer.objects.select_related('user', 'match').aget(won=True)
        self.assertEqual((gana.user.username, gana.sales, gana.match.fight, gana.match.mode), ('chef', 9000, False, 'completo'))

    async def test_empate_se_guarda_con_draw_y_no_cuenta_derrota(self):
        token = await database_sync_to_async(self.pase_de)('beto')
        ana, beto = await self.jugar(
            token,
            False,
            False,
            extra_ana={'draw': True, 'mode': 'completo'},
            extra_beto={'draw': True, 'mode': 'completo'},
            mine_ana=[9000, 1000],
            mine_beto=[1000, 9000],
        )
        self.assertEqual(ana, {'t': 'final', 'wins': 0, 'losses': 0, 'draws': 1})
        self.assertEqual(beto, {'t': 'final', 'wins': 0, 'losses': 0, 'draws': 1})
        self.assertEqual(await MatchPlayer.objects.filter(draw=True, won=False).acount(), 2)

    async def test_dos_ganadores_no_se_guardan(self):
        token = await database_sync_to_async(self.pase_de)('beto')
        ana, beto = await self.jugar(token, True, True)
        self.assertEqual((ana['err'], beto['err']), ('resultado_distinto', 'resultado_distinto'))
        self.assertEqual(await Match.objects.acount(), 0)

    async def test_jugar_contra_uno_mismo_no_suma(self):
        self.assertEqual(await self.jugar(self.token, True, False), (None, None))
        self.assertEqual(await Match.objects.acount(), 0)


class RankingVsTests(APITestCase):
    def setUp(self):
        crear = get_user_model().objects.create_user
        self.ana, self.beto = crear(username='ana'), crear(username='beto')
        for dias, ventas in ((0, 5000), (0, 7000), (30, 9000)):
            partida = Match.objects.create()
            Match.objects.filter(pk=partida.pk).update(ended_at=timezone.now() - timedelta(days=dias))
            MatchPlayer.objects.create(match=partida, user=self.ana, sales=ventas, won=dias == 0)
            MatchPlayer.objects.create(match=partida, user=self.beto, sales=100, won=dias != 0)

    def test_ranking_ordena_por_victorias_sin_datos_personales(self):
        top = self.client.get('/api/v1/public/vs-leaderboard').json()['top']
        self.assertEqual(top[0], {
            'position': 1, 'alias': f'Chef-{self.ana.pk:04d}', 'user_id': self.ana.pk,
            'wins': 2, 'losses': 1, 'best_sales': 9000,
        })
        semana = self.client.get('/api/v1/public/vs-leaderboard?period=week').json()['top']
        self.assertEqual([(f['wins'], f['losses']) for f in semana], [(2, 0), (0, 2)])

    def test_mis_partidas_exige_sesion(self):
        self.assertEqual(self.client.get('/api/v1/matches/me').status_code, 401)
        self.client.force_authenticate(self.beto)
        datos = self.client.get('/api/v1/matches/me').json()
        self.assertEqual((datos['wins'], datos['losses'], datos['draws'], len(datos['last'])), (1, 2, 0, 3))

    def test_ranking_solo_cuenta_completo_y_empates_no_son_derrotas(self):
        empate = Match.objects.create(mode='completo')
        MatchPlayer.objects.create(match=empate, user=self.ana, sales=4000, won=False, draw=True)
        MatchPlayer.objects.create(match=empate, user=self.beto, sales=4000, won=False, draw=True)
        pelea = Match.objects.create(mode='pelea')
        MatchPlayer.objects.create(match=pelea, user=self.beto, sales=2, won=True, draw=False)
        MatchPlayer.objects.create(match=pelea, user=self.ana, sales=1, won=False, draw=False)

        top = self.client.get('/api/v1/public/vs-leaderboard').json()['top']
        ana_row = next(r for r in top if r['user_id'] == self.ana.pk)
        beto_row = next(r for r in top if r['user_id'] == self.beto.pk)
        self.assertEqual((ana_row['wins'], ana_row['losses']), (2, 1))
        self.assertEqual((beto_row['wins'], beto_row['losses']), (1, 2))

        self.client.force_authenticate(self.ana)
        me = self.client.get('/api/v1/matches/me').json()
        self.assertEqual((me['wins'], me['losses'], me['draws']), (2, 2, 1))

    def test_borrar_cuenta_conserva_el_resultado_del_rival(self):
        self.assertEqual(self.client.delete('/api/v1/account').status_code, 401)
        self.client.force_authenticate(self.ana)
        self.assertEqual(self.client.delete('/api/v1/account').status_code, 204)
        self.assertFalse(get_user_model().objects.filter(username='ana').exists())
        self.assertEqual(MatchPlayer.objects.filter(user=self.beto).count(), 3)


class SalaSocialTests(TransactionTestCase):
    """Encuentros y bloqueos dentro de las salas por internet."""

    def setUp(self):
        crear = get_user_model().objects.create_user
        self.ana, self.beto = crear(username='ana'), crear(username='beto')

    async def conectar(self, user):
        chef = WebsocketCommunicator(application, f'/ws/match/?token={RefreshToken.for_user(user).access_token}')
        conectado, _ = await chef.connect()
        self.assertTrue(conectado)
        return chef

    async def sala(self, modo='Coop'):
        ana, beto = await self.conectar(self.ana), await self.conectar(self.beto)
        await ana.send_json_to({'t': 'create', 'mode': modo, 'name': 'Ana'})
        codigo = (await ana.receive_json_from())['code']
        await beto.send_json_to({'t': 'join', 'code': codigo, 'name': 'Beto'})
        entrada = await beto.receive_json_from()
        self.assertEqual((entrada['t'], entrada['peer_id']), ('joined', self.ana.pk))
        self.assertEqual((await ana.receive_json_from())['peer_id'], self.beto.pk)
        return ana, beto, codigo

    async def bloquear(self, quien, a_quien):
        await database_sync_to_async(social.block_user)(quien, a_quien.pk)

    async def paquete(self, de, para, tipo, carga):
        datos = json.dumps({'packetType': tipo, 'payloadJson': json.dumps(carga)})
        await de.send_json_to({'t': 'pkt', 'd': datos})
        self.assertEqual((await para.receive_json_from())['t'], 'pkt')

    async def cerrar(self, *chefs):
        for chef in chefs:
            await chef.disconnect()

    async def test_compartir_sala_anota_un_solo_encuentro(self):
        for modo in ('Coop', 'Pool'):
            ana, beto, _ = await self.sala(modo)
            await ana.send_json_to({'t': 'ping'})
            await ana.receive_json_from()
            await beto.send_json_to({'t': 'ping'})
            await beto.receive_json_from()
            await self.cerrar(ana, beto)
        self.assertEqual(await Encuentro.objects.acount(), 1)
        self.assertEqual((await Encuentro.objects.aget()).mode, 'Pool')

    async def test_bloqueado_recibe_el_mismo_error_que_una_sala_inexistente(self):
        ana, beto, _ = await self.sala()
        await self.cerrar(ana, beto)
        await self.bloquear(self.ana, self.beto)
        for anfitrion, invitado in ((self.ana, self.beto), (self.beto, self.ana)):
            a, b = await self.conectar(anfitrion), await self.conectar(invitado)
            await a.send_json_to({'t': 'create', 'mode': 'Coop', 'name': 'A'})
            codigo = (await a.receive_json_from())['code']
            await b.send_json_to({'t': 'join', 'code': codigo.lower(), 'name': 'B'})
            rechazo = await b.receive_json_from()
            await b.send_json_to({'t': 'join', 'code': 'ZZZZZZ', 'name': 'B'})
            self.assertEqual(rechazo, await b.receive_json_from())
            self.assertTrue(await a.receive_nothing())
            await self.cerrar(a, b)

    async def test_bloquear_a_mitad_termina_la_sala(self):
        ana, beto, _ = await self.sala()
        await self.bloquear(self.ana, self.beto)
        self.assertEqual(await beto.receive_json_from(), {'t': 'peer_left'})
        self.assertEqual(await ana.receive_json_from(), {'t': 'peer_left'})
        await self.cerrar(ana, beto)

    async def test_con_apuesta_en_juego_el_bloqueo_espera_al_final(self):
        ana, beto, _ = await self.sala('ChefVsChef')
        await self.paquete(ana, beto, 11, {'bet': 500})
        await self.bloquear(self.beto, self.ana)
        self.assertTrue(await ana.receive_nothing())
        reloj = mock.Mock()
        reloj.monotonic.return_value = time.monotonic() + 200
        with mock.patch.object(consumers, 'time', reloj):
            await ana.send_json_to({'t': 'result', 'mine': [2], 'theirs': [1], 'won': True, 'mode': 'pelea'})
            await beto.send_json_to({'t': 'result', 'mine': [1], 'theirs': [2], 'won': False, 'mode': 'pelea'})
            self.assertEqual((await ana.receive_json_from())['t'], 'final')
            self.assertEqual(await ana.receive_json_from(), {'t': 'peer_left'})
        await self.cerrar(ana, beto)

    async def test_apuesta_de_pool_se_corta_al_pedir_revancha(self):
        ana, beto, _ = await self.sala('Pool')
        await self.paquete(ana, beto, 21, {'monto': 1000})
        await self.bloquear(self.ana, self.beto)
        self.assertTrue(await beto.receive_nothing())
        await self.paquete(beto, ana, 19, {'pideRevancha': True})
        self.assertEqual(await beto.receive_json_from(), {'t': 'peer_left'})
        await self.cerrar(ana, beto)
