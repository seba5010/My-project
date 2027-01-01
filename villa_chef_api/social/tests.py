"""Pruebas HTTP, de consultas, de máquina de llamadas y de WebSocket para ``social``."""

from datetime import timedelta
from unittest import mock

from channels.db import database_sync_to_async
from channels.testing import WebsocketCommunicator
from django.contrib.auth import get_user_model
from django.core.cache import cache
from django.test import TestCase, TransactionTestCase
from django.test.utils import CaptureQueriesContext
from django.db import connection
from django.utils import timezone
from rest_framework.test import APITestCase
from rest_framework_simplejwt.tokens import RefreshToken

from matches.models import Match, MatchPlayer
from progress.models import Progress
from villa_chef_api.asgi import application

from . import consumers, services
from .consumers import CallManager
from .models import Block, Encuentro, FriendRequest, Friendship, Message, Report, SocialProfile


def _crear_usuario(username):
    return get_user_model().objects.create_user(username=username, password='clave-de-prueba-123')


class SocialApiTests(APITestCase):
    def setUp(self):
        cache.clear()
        self.ana = _crear_usuario('ana')
        self.beto = _crear_usuario('beto')
        self.carla = _crear_usuario('carla')

    def test_flujo_feliz_perfil_solicitud_mensaje_y_lectura(self):
        self.client.force_authenticate(self.ana)
        me_ana = self.client.get('/api/v1/social/me')
        self.assertEqual(me_ana.status_code, 200)
        code_ana = me_ana.json()['code']
        self.assertEqual(len(code_ana), 8)

        patch = self.client.patch('/api/v1/social/me', {'name': '  Chef\u202e Ana  ', 'character_id': 'seba'})
        self.assertEqual(patch.status_code, 200)
        self.assertEqual(patch.json()['name'], 'Chef Ana')
        self.assertEqual(patch.json()['character_id'], 'seba')

        self.client.force_authenticate(self.beto)
        req = self.client.post('/api/v1/social/requests', {'code': code_ana}, format='json')
        self.assertEqual(req.status_code, 201)
        req_id = req.json()['id']

        self.client.force_authenticate(self.ana)
        acc = self.client.post(f'/api/v1/social/requests/{req_id}/accept')
        self.assertEqual(acc.status_code, 200)
        self.assertEqual(acc.json()['friend']['user_id'], self.beto.pk)

        # Aceptar dos veces no da 500 ni duplica
        acc2 = self.client.post(f'/api/v1/social/requests/{req_id}/accept')
        self.assertEqual(acc2.status_code, 404)
        self.assertEqual(Friendship.objects.count(), 1)

        # Mensaje y client_id repetido
        msg1 = self.client.post(
            f'/api/v1/social/messages/{self.beto.pk}',
            {'text': 'Hola \u2066Beto\x07', 'client_id': 'cid-1'},
            format='json',
        )
        self.assertEqual(msg1.status_code, 201)
        self.assertEqual(msg1.json()['text'], 'Hola Beto')
        msg_dup = self.client.post(
            f'/api/v1/social/messages/{self.beto.pk}',
            {'text': 'Otro texto', 'client_id': 'cid-1'},
            format='json',
        )
        self.assertEqual(msg_dup.status_code, 201)
        self.assertEqual(msg_dup.json()['id'], msg1.json()['id'])
        self.assertEqual(Message.objects.count(), 1)

        self.client.force_authenticate(self.beto)
        lista = self.client.get(f'/api/v1/social/messages/{self.ana.pk}')
        self.assertEqual(lista.status_code, 200)
        self.assertEqual(len(lista.json()['messages']), 1)
        self.assertFalse(lista.json()['messages'][0]['read'])

        leido = self.client.post(
            f'/api/v1/social/messages/{self.ana.pk}/read',
            {'up_to': msg1.json()['id']},
            format='json',
        )
        self.assertEqual(leido.status_code, 204)
        lista2 = self.client.get(f'/api/v1/social/messages/{self.ana.pk}')
        self.assertTrue(lista2.json()['messages'][0]['read'])

    def test_solicitudes_cruzadas_forman_amistad(self):
        code_ana = services.get_or_create_profile(self.ana).code
        code_beto = services.get_or_create_profile(self.beto).code

        self.client.force_authenticate(self.ana)
        r1 = self.client.post('/api/v1/social/requests', {'code': code_beto}, format='json')
        self.assertEqual(r1.status_code, 201)

        self.client.force_authenticate(self.beto)
        r2 = self.client.post('/api/v1/social/requests', {'code': code_ana}, format='json')
        self.assertEqual(r2.status_code, 201)
        self.assertIn('friend', r2.json())
        self.assertEqual(Friendship.objects.count(), 1)
        self.assertEqual(FriendRequest.objects.count(), 0)

    def test_friends_consultas_constantes_al_crecer_amigos(self):
        def agregar_amigos(n):
            for i in range(n):
                u = _crear_usuario(f'amigo_{n}_{i}')
                services.get_or_create_profile(u)
                low, high = (self.ana.pk, u.pk) if self.ana.pk < u.pk else (u.pk, self.ana.pk)
                Friendship.objects.create(user_low_id=low, user_high_id=high)
                Progress.objects.create(user=u, level=i + 2, reached_at=timezone.now())
                m = Match.objects.create()
                MatchPlayer.objects.create(match=m, user=u, sales=100, won=True)
                Message.objects.create(from_user=u, to_user=self.ana, text='Hola', client_id=f'c-{n}-{i}')

        services.get_or_create_profile(self.ana)
        agregar_amigos(2)
        self.client.force_authenticate(self.ana)
        with CaptureQueriesContext(connection) as ctx_2:
            res2 = self.client.get('/api/v1/social/friends')
        self.assertEqual(res2.status_code, 200)
        self.assertEqual(len(res2.json()['friends']), 2)

        agregar_amigos(8)
        with CaptureQueriesContext(connection) as ctx_10:
            res10 = self.client.get('/api/v1/social/friends')
        self.assertEqual(res10.status_code, 200)
        self.assertEqual(len(res10.json()['friends']), 10)
        self.assertEqual(len(ctx_2), len(ctx_10))

    def test_abusos_permisos_bloqueos_textos_y_reportes(self):
        code_ana = services.get_or_create_profile(self.ana).code
        code_beto = services.get_or_create_profile(self.beto).code

        # Extrano que escribe
        self.client.force_authenticate(self.carla)
        r = self.client.post(
            f'/api/v1/social/messages/{self.ana.pk}',
            {'text': 'Hola', 'client_id': 'c1'},
            format='json',
        )
        self.assertEqual(r.status_code, 403)

        # Tercero intenta aceptar o borrar solicitud ajena
        self.client.force_authenticate(self.ana)
        req = self.client.post('/api/v1/social/requests', {'code': code_beto}, format='json')
        req_id = req.json()['id']

        self.client.force_authenticate(self.carla)
        self.assertEqual(self.client.post(f'/api/v1/social/requests/{req_id}/accept').status_code, 404)
        self.assertEqual(self.client.delete(f'/api/v1/social/requests/{req_id}').status_code, 404)

        # Auto-solicitud, auto-bloqueo, auto-reporte
        self.client.force_authenticate(self.ana)
        self.assertEqual(self.client.post('/api/v1/social/requests', {'code': code_ana}, format='json').status_code, 400)
        self.assertEqual(self.client.post('/api/v1/social/blocks', {'user_id': self.ana.pk}, format='json').status_code, 400)
        self.assertEqual(
            self.client.post('/api/v1/social/reports', {'user_id': self.ana.pk, 'reason': 'spam'}, format='json').status_code,
            400,
        )

        # Bloqueado que insiste recibe 404 codigo_no_existe igual que codigo inventado
        self.assertEqual(self.client.post('/api/v1/social/blocks', {'user_id': self.carla.pk}, format='json').status_code, 404)
        FriendRequest.objects.create(from_user=self.carla, to_user=self.ana)
        self.assertEqual(self.client.post('/api/v1/social/blocks', {'user_id': self.carla.pk}, format='json').status_code, 204)
        self.client.force_authenticate(self.carla)
        insiste = self.client.post('/api/v1/social/requests', {'code': code_ana}, format='json')
        inventado = self.client.post('/api/v1/social/requests', {'code': 'ZZZZ9999'}, format='json')
        self.assertEqual(insiste.status_code, 404)
        self.assertEqual(insiste.json()['error'], 'codigo_no_existe')
        self.assertEqual(inventado.status_code, 404)
        self.assertEqual(inventado.json()['error'], 'codigo_no_existe')

        # Texto vacio o de 501 caracteres
        self.client.force_authenticate(self.beto)
        self.client.post(f'/api/v1/social/requests/{req_id}/accept')
        self.assertEqual(
            self.client.post(
                f'/api/v1/social/messages/{self.ana.pk}',
                {'text': '  \u202e\x00  ', 'client_id': 'c-vacio'},
                format='json',
            ).status_code,
            400,
        )
        self.assertEqual(
            self.client.post(
                f'/api/v1/social/messages/{self.ana.pk}',
                {'text': 'a' * 501, 'client_id': 'c-largo'},
                format='json',
            ).status_code,
            400,
        )

        # Reporte con mensaje ajeno rechazado; con mensaje propio guarda copia
        msg = self.client.post(
            f'/api/v1/social/messages/{self.ana.pk}',
            {'text': 'Ofensa', 'client_id': 'c-ok'},
            format='json',
        ).json()
        self.client.force_authenticate(self.carla)
        rep_ajeno = self.client.post(
            '/api/v1/social/reports',
            {'user_id': self.beto.pk, 'reason': 'insultos', 'message_id': msg['id']},
            format='json',
        )
        self.assertEqual(rep_ajeno.status_code, 404)

        self.client.force_authenticate(self.ana)
        rep_ok = self.client.post(
            '/api/v1/social/reports',
            {'user_id': self.beto.pk, 'reason': 'insultos', 'message_id': msg['id']},
            format='json',
        )
        self.assertEqual(rep_ok.status_code, 201)
        self.assertEqual(Report.objects.get(pk=rep_ok.json()['id']).message_text, 'Ofensa')

        # Borrar cuenta elimina todo lo del usuario
        self.assertEqual(self.client.delete('/api/v1/account').status_code, 204)
        self.assertFalse(SocialProfile.objects.filter(user_id=self.ana.pk).exists())
        self.assertEqual(Friendship.objects.count(), 0)
        self.assertEqual(Message.objects.count(), 0)
        self.assertEqual(Block.objects.count(), 0)
        self.assertEqual(Report.objects.count(), 0)


class EntradasRarasTests(APITestCase):
    def setUp(self):
        cache.clear()
        self.ana, self.beto = _crear_usuario('ana'), _crear_usuario('beto')
        services.get_or_create_profile(self.beto)
        Friendship.objects.create(user_low=self.ana, user_high=self.beto)
        self.client.force_authenticate(self.ana)

    def test_texto_con_saltos_y_signos_rotos(self):
        r = self.client.post(f'/api/v1/social/messages/{self.beto.pk}', r'{"text": "hola\nchef \ud800 ñ 😀", "client_id": "x"}', content_type='application/json')
        self.assertEqual((r.status_code, r.json()['text']), (201, 'hola chef  ñ 😀'))

    def test_numeros_gigantes_no_rompen_el_servidor(self):
        enorme = 10 ** 30
        for pedido in (
            self.client.get(f'/api/v1/social/messages/{enorme}'),
            self.client.get(f'/api/v1/social/messages/{self.beto.pk}?before={enorme}'),
            self.client.post(f'/api/v1/social/messages/{self.beto.pk}/read', {'up_to': enorme}, format='json'),
            self.client.post('/api/v1/social/blocks', {'user_id': enorme}, format='json'),
            self.client.post(f'/api/v1/social/requests/{enorme}/accept'),
            self.client.delete(f'/api/v1/social/friends/{enorme}'),
        ):
            self.assertLess(pedido.status_code, 500)

    def test_dejar_de_seguir_quita_a_los_dos(self):
        self.assertEqual(self.client.delete(f'/api/v1/social/friends/{self.beto.pk}').status_code, 204)
        self.client.force_authenticate(self.beto)
        self.assertEqual(self.client.get('/api/v1/social/friends').json()['friends'], [])


class CallManagerUnitTests(TestCase):
    def setUp(self):
        self.timers = []
        self.dispatched = []

    def _fake_schedule(self, delay, callback):
        timer = mock.Mock()
        timer.delay = delay
        timer.callback = callback
        self.timers.append(timer)
        return timer

    def test_ciclo_llamada_y_cancelacion_de_timers(self):
        mgr = CallManager(
            schedule_fn=self._fake_schedule,
            on_timeout_dispatch=self.dispatched.extend,
        )
        evs = mgr.start_call(1, 'ch1', 2, {'name': 'Ana', 'character_id': ''}, True)
        call_id = evs[0][2]['call']
        self.assertEqual(len(self.timers), 1)
        self.assertEqual(self.timers[0].delay, 30)

        # Ocupado si un tercero llama a 2
        busy = mgr.start_call(3, 'ch3', 2, {'name': 'Carla', 'character_id': ''}, True)
        self.assertEqual(busy[0][2]['reason'], 'ocupado')

        # Aceptar cancela timer de 30 s y crea timer de 60 min
        acc = mgr.accept_call(2, 'ch2', call_id)
        self.timers[0].cancel.assert_called_once()
        self.assertEqual(len(self.timers), 2)
        self.assertEqual(self.timers[1].delay, 3600)
        self.assertEqual(mgr.peer_channel_for_audio('ch1'), 'ch2')
        self.assertEqual(mgr.peer_channel_for_audio('ch2'), 'ch1')
        self.assertEqual(acc[2][3]['reason'], 'ocupado')

        # Colgar cancela timer de 60 min
        mgr.end_call(1, call_id, reason='colgada')
        self.timers[1].cancel.assert_called_once()
        self.assertIsNone(mgr.peer_channel_for_audio('ch1'))

    def test_timeouts_sin_respuesta_y_limite(self):
        mgr = CallManager(
            schedule_fn=self._fake_schedule,
            on_timeout_dispatch=self.dispatched.extend,
        )
        evs = mgr.start_call(1, 'ch1', 2, {'name': 'Ana', 'character_id': ''}, True)
        call_id = evs[0][2]['call']
        self.timers[0].callback()
        self.assertEqual(self.dispatched[-1][2]['reason'], 'sin_respuesta')

        evs2 = mgr.start_call(1, 'ch1', 2, {'name': 'Ana', 'character_id': ''}, True)
        cid2 = evs2[0][2]['call']
        mgr.accept_call(2, 'ch2', cid2)
        self.timers[-1].callback()
        self.assertEqual(self.dispatched[-1][2]['reason'], 'limite')


class SocialWebSocketTests(TransactionTestCase):
    def setUp(self):
        cache.clear()
        consumers._conexiones.clear()
        consumers._por_usuario.clear()
        consumers._llamadas_hechas.clear()
        consumers._calls = CallManager(on_timeout_dispatch=consumers._dispatch_from_timeout)

        self.ana = _crear_usuario('ana_ws')
        self.beto = _crear_usuario('beto_ws')
        self.carla = _crear_usuario('carla_ws')
        services.get_or_create_profile(self.ana)
        services.get_or_create_profile(self.beto)
        services.get_or_create_profile(self.carla)
        low, high = (self.ana.pk, self.beto.pk) if self.ana.pk < self.beto.pk else (self.beto.pk, self.ana.pk)
        Friendship.objects.create(user_low_id=low, user_high_id=high)

        self.tok_ana = str(RefreshToken.for_user(self.ana).access_token)
        self.tok_beto = str(RefreshToken.for_user(self.beto).access_token)
        self.tok_carla = str(RefreshToken.for_user(self.carla).access_token)

    async def _conectar(self, token):
        ws = WebsocketCommunicator(application, f'/ws/social/?token={token}')
        ok, _ = await ws.connect()
        self.assertTrue(ok)
        hello = await ws.receive_json_from()
        self.assertEqual(hello['t'], 'hello')
        return ws

    async def test_sin_pase_cierra_4401(self):
        ws = WebsocketCommunicator(application, '/ws/social/?token=malo')
        await ws.connect()
        self.assertEqual(await ws.receive_output(), {'type': 'websocket.close', 'code': 4401})

    async def test_llamada_audio_bidireccional_y_abusos(self):
        ana_ws = await self._conectar(self.tok_ana)
        beto_ws = await self._conectar(self.tok_beto)
        carla_ws = await self._conectar(self.tok_carla)
        try:
            # Presencia online de Beto llego a Ana
            pres = await ana_ws.receive_json_from()
            self.assertEqual(pres, {'t': 'presence', 'user_id': self.beto.pk, 'online': True})

            # Audio fuera de llamada se ignora
            await ana_ws.send_to(bytes_data=b'\x7f' * 100)

            # Extrano intenta llamar a Ana
            await carla_ws.send_json_to({'t': 'call.start', 'to': self.ana.pk})
            err = await carla_ws.receive_json_from()
            self.assertEqual(err['t'], 'error')
            self.assertEqual(err['err'], 'no_son_amigos')

            # Ana llama a Beto (con timer mockeado)
            fake_timer = mock.Mock()
            with mock.patch.object(consumers._calls, '_schedule', return_value=fake_timer):
                await ana_ws.send_json_to({'t': 'call.start', 'to': self.beto.pk})
                ringing = await ana_ws.receive_json_from()
                incoming = await beto_ws.receive_json_from()
                self.assertEqual(ringing['t'], 'call.ringing')
                self.assertEqual(incoming['t'], 'call.incoming')
                call_id = incoming['call']

                await beto_ws.send_json_to({'t': 'call.accept', 'call': call_id})
                self.assertEqual((await ana_ws.receive_json_from())['t'], 'call.accepted')
                self.assertEqual((await beto_ws.receive_json_from())['t'], 'call.accepted')

            # Trama gigante (> 2048) se descarta; tramas validas pasan en ambos sentidos
            await ana_ws.send_to(bytes_data=b'X' * 2049)
            await ana_ws.send_to(bytes_data=b'AUDIO_A_B')
            self.assertEqual(await beto_ws.receive_from(), b'AUDIO_A_B')

            await beto_ws.send_to(bytes_data=b'AUDIO_B_A')
            self.assertEqual(await ana_ws.receive_from(), b'AUDIO_B_A')

            # Bloquear corta la llamada y avisa
            await database_sync_to_async(services.block_user)(self.ana, self.beto.pk)
            ev_a = await ana_ws.receive_json_from()
            ev_b1 = await beto_ws.receive_json_from()
            ev_b2 = await beto_ws.receive_json_from()
            self.assertEqual(ev_a['t'], 'call.ended')
            self.assertEqual({ev_b1['t'], ev_b2['t']}, {'call.ended', 'removed'})
        finally:
            await ana_ws.disconnect()
            await beto_ws.disconnect()
            await carla_ws.disconnect()

    async def test_no_se_puede_insistir_con_llamadas(self):
        ana_ws = await self._conectar(self.tok_ana)
        try:
            for _ in range(consumers.MAX_LLAMADAS_POR_MINUTO):
                await ana_ws.send_json_to({'t': 'call.start', 'to': self.beto.pk})
                self.assertEqual((await ana_ws.receive_json_from())['reason'], 'no_conectado')
            await ana_ws.send_json_to({'t': 'call.start', 'to': self.beto.pk})
            self.assertEqual((await ana_ws.receive_json_from())['err'], 'muchas_llamadas')
        finally:
            await ana_ws.disconnect()


class RecientesTests(APITestCase):
    def setUp(self):
        cache.clear()
        self.ana, self.beto, self.carla = _crear_usuario('ana'), _crear_usuario('beto'), _crear_usuario('carla')
        services.registrar_encuentro(self.ana.pk, self.beto.pk, 'Coop')
        self.client.force_authenticate(self.ana)

    def recientes(self):
        return self.client.get('/api/v1/social/recent').json()['recent']

    def pedir(self, user_id):
        return self.client.post('/api/v1/social/requests', {'user_id': user_id}, format='json')

    def test_lista_sin_datos_privados_y_con_la_relacion(self):
        fila = self.recientes()[0]
        self.assertEqual(
            set(fila), {'user_id', 'name', 'character_id', 'level', 'mode', 'played_at', 'relacion'})
        self.assertEqual((fila['user_id'], fila['relacion']), (self.beto.pk, 'ninguna'))
        self.assertEqual(self.pedir(self.beto.pk).status_code, 201)
        self.assertEqual(self.recientes()[0]['relacion'], 'pendiente_enviada')
        self.client.force_authenticate(self.beto)
        self.assertEqual(self.recientes()[0]['relacion'], 'pendiente_recibida')
        self.assertEqual(self.pedir(self.ana.pk).json()['friend']['user_id'], self.ana.pk)
        self.assertEqual(self.recientes()[0]['relacion'], 'amigos')

    def test_sin_encuentro_no_se_puede_agregar_ni_bloquear_por_numero(self):
        self.assertEqual(self.pedir(self.carla.pk).status_code, 404)
        self.assertEqual(self.pedir('x').status_code, 400)
        self.assertEqual(self.pedir(10**30).status_code, 400)
        r = self.client.post('/api/v1/social/blocks', {'user_id': self.carla.pk}, format='json')
        self.assertEqual(r.status_code, 404)

    def test_bloqueo_y_reporte_con_encuentro_lo_sacan_de_los_dos_lados(self):
        rep = self.client.post('/api/v1/social/reports', {'user_id': self.beto.pk, 'reason': 'insultos'}, format='json')
        self.assertEqual(rep.status_code, 201)
        r = self.client.post('/api/v1/social/blocks', {'user_id': self.beto.pk}, format='json')
        self.assertEqual(r.status_code, 204)
        self.assertEqual(self.recientes(), [])
        self.client.force_authenticate(self.beto)
        self.assertEqual(self.recientes(), [])
        inexistente = self.pedir(999999)
        bloqueado = self.pedir(self.ana.pk)
        self.assertEqual((bloqueado.status_code, bloqueado.json()), (inexistente.status_code, inexistente.json()))

    def test_se_borra_a_los_30_dias(self):
        Encuentro.objects.update(last_at=timezone.now() - timedelta(days=31))
        self.assertEqual(self.pedir(self.beto.pk).status_code, 404)
        self.assertEqual(self.recientes(), [])
        self.assertEqual(Encuentro.objects.count(), 0)

    def test_maximo_veinte(self):
        for i in range(25):
            services.registrar_encuentro(_crear_usuario(f'x{i}').pk, self.ana.pk, 'Pool')
        self.assertEqual(len(self.recientes()), 20)


class InvitacionTests(TransactionTestCase):
    def setUp(self):
        consumers._invitaciones_hechas.clear()
        self.ana, self.beto, self.carla = _crear_usuario('ana'), _crear_usuario('beto'), _crear_usuario('carla')
        low, high = sorted((self.ana.pk, self.beto.pk))
        Friendship.objects.create(user_low_id=low, user_high_id=high)

    async def conectar(self, user):
        chef = WebsocketCommunicator(application, f'/ws/social/?token={RefreshToken.for_user(user).access_token}')
        conectado, _ = await chef.connect()
        self.assertTrue(conectado)
        self.assertEqual((await chef.receive_json_from())['t'], 'hello')
        return chef

    async def test_solo_amigos_conectados_y_con_limite(self):
        ana = await self.conectar(self.ana)
        invitar = {'t': 'invite', 'to': self.beto.pk, 'room': 'ABC234', 'mode': 'Coop'}
        await ana.send_json_to(invitar)
        self.assertEqual((await ana.receive_json_from())['err'], 'no_conectado')
        beto = await self.conectar(self.beto)
        self.assertEqual((await ana.receive_json_from())['t'], 'presence')
        await ana.send_json_to(invitar)
        llego = await beto.receive_json_from()
        self.assertEqual(
            (llego['t'], llego['user_id'], llego['room'], llego['mode']), ('invite', self.ana.pk, 'ABC234', 'Coop'))
        await ana.send_json_to({**invitar, 'to': self.carla.pk})
        self.assertEqual((await ana.receive_json_from())['err'], 'no_son_amigos')
        await ana.send_json_to({**invitar, 'room': '<x>'})
        self.assertEqual((await ana.receive_json_from())['err'], 'invitacion_invalida')
        for _ in range(3):
            await ana.send_json_to(invitar)
            await beto.receive_json_from()
        await ana.send_json_to(invitar)
        self.assertEqual((await ana.receive_json_from())['err'], 'muchas_invitaciones')
        await ana.disconnect()
        await beto.disconnect()
