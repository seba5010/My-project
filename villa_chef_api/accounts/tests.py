from django.core.cache import cache
from django.test import TestCase, override_settings
from django.contrib.auth.models import User
from rest_framework.test import APIClient
from rest_framework_simplejwt.tokens import RefreshToken

from accounts.models import Player, Device


class GuestAuthTests(TestCase):
    def setUp(self):
        self.client = APIClient()

    def test_guest_crea_usuario_y_devuelve_tokens(self):
        resp = self.client.post('/api/v1/auth/guest', {'device_id': 'dev123'}, format='json')
        self.assertEqual(resp.status_code, 200, resp.content)
        data = resp.json()
        self.assertIn('access', data)
        self.assertIn('refresh', data)
        user = User.objects.get(username='guest:dev123')
        self.assertTrue(user.is_active)
        self.assertTrue(Player.objects.filter(user=user).exists())
        self.assertTrue(Device.objects.filter(player=user.player, device_id='dev123').exists())

    def test_guest_mismo_device_reutiliza_usuario(self):
        self.client.post('/api/v1/auth/guest', {'device_id': 'dev123'}, format='json')
        resp = self.client.post('/api/v1/auth/guest', {'device_id': 'dev123'}, format='json')
        self.assertEqual(resp.status_code, 200, resp.content)
        self.assertEqual(User.objects.filter(username='guest:dev123').count(), 1)

    def test_guest_sin_device_id_devuelve_400(self):
        resp = self.client.post('/api/v1/auth/guest', {}, format='json')
        self.assertEqual(resp.status_code, 400, resp.content)
        data = resp.json()
        self.assertEqual(data['error']['code'], 'device_id_requerido')


class GoogleAuthTests(TestCase):
    def setUp(self):
        self.client = APIClient()
        self.token_payload = {'sub': 'google-sub-123', 'iss': 'https://accounts.google.com'}

    @override_settings(DEBUG=True)
    def test_google_vincula_al_invitado(self):
        # Creamos un invitado previo con el mismo device_id
        self.client.post('/api/v1/auth/guest', {'device_id': 'dev-google'}, format='json')
        with override_settings():
            import accounts.views as av
            self.addCleanup(self._stop_patch)
            self._patcher = self._patch_verify(av, self.token_payload)
            self._patcher.start()
            resp = self.client.post(
                '/api/v1/auth/google',
                {'id_token': 'fake-token', 'device_id': 'dev-google'},
                format='json',
            )
        self.assertEqual(resp.status_code, 200, resp.content)
        data = resp.json()
        self.assertIn('access', data)
        self.assertIn('refresh', data)
        player = Player.objects.get(google_sub='google-sub-123')
        self.assertEqual(player.user.username, 'guest:dev-google')

    def _patch_verify(self, av_module, payload):
        from unittest import mock
        return mock.patch.object(av_module, 'verify_oauth2_token', return_value=payload)

    def _stop_patch(self):
        if hasattr(self, '_patcher') and self._patcher is not None:
            self._patcher.stop()

    def test_google_sin_id_token_devuelve_400(self):
        resp = self.client.post(
            '/api/v1/auth/google', {'device_id': 'dev-x'}, format='json'
        )
        self.assertEqual(resp.status_code, 400, resp.content)

    def test_google_id_token_invalido_devuelve_401(self):
        from unittest import mock
        import accounts.views as av
        with mock.patch.object(av, 'verify_oauth2_token', side_effect=Exception('bad')):
            resp = self.client.post(
                '/api/v1/auth/google',
                {'id_token': 'bad', 'device_id': 'dev-y'},
                format='json',
            )
        self.assertEqual(resp.status_code, 401, resp.content)
        self.assertEqual(resp.json()['error']['code'], 'id_token_invalido')


class RefreshTokenTests(TestCase):
    def test_refresh_devuelve_nuevo_access(self):
        user = User.objects.create_user(username='user_refresh', password='x')
        Player.objects.get_or_create(user=user)
        refresh = RefreshToken.for_user(user)
        resp = self.client.post('/api/v1/auth/refresh', {'refresh': str(refresh)}, format='json')
        self.assertEqual(resp.status_code, 200, resp.content)
        self.assertIn('access', resp.json())

    def setUp(self):
        from rest_framework.test import APIClient
        self.client = APIClient()


class ThrottlingTests(TestCase):
    """Verifica que los endpoints de auth limiten la tasa de peticiones (429)."""

    def test_guest_returns_429_after_rate_limit(self):
        cache.clear()
        client = APIClient()
        # 30 peticiones a auth/guest dentro de la ventana (30/min)
        for i in range(30):
            resp = client.post('/api/v1/auth/guest', {'device_id': f'dev-throttle-{i}'}, format='json')
            self.assertIn(resp.status_code, (200, 400), resp.content)
        # La siguiente debe ser 429
        resp = client.post('/api/v1/auth/guest', {'device_id': 'dev-throttle-extra'}, format='json')
        self.assertEqual(resp.status_code, 429, resp.content)
        self.assertIn('throttled', resp.json()['detail'].lower())

    def test_google_returns_429_after_rate_limit(self):
        cache.clear()
        client = APIClient()
        # 30 peticiones a auth/google dentro de la ventana (30/min)
        for i in range(30):
            resp = client.post('/api/v1/auth/google', {'device_id': f'dev-g-throttle-{i}'}, format='json')
            self.assertIn(resp.status_code, (400, 401, 429), resp.content)
        resp = client.post('/api/v1/auth/google', {'device_id': 'dev-g-throttle-extra'}, format='json')
        self.assertEqual(resp.status_code, 429, resp.content)

    def test_refresh_returns_429_after_rate_limit(self):
        cache.clear()
        client = APIClient()
        user = User.objects.create_user(username='user_refresh_throttle', password='x')
        Player.objects.get_or_create(user=user)
        refresh = RefreshToken.for_user(user)
        for i in range(100):
            resp = client.post('/api/v1/auth/refresh', {'refresh': str(refresh)}, format='json')
            self.assertIn(resp.status_code, (200, 401, 429), resp.content)
        resp = client.post('/api/v1/auth/refresh', {'refresh': str(refresh)}, format='json')
        self.assertEqual(resp.status_code, 429, resp.content)


class SecurityHardeningTests(TestCase):
    def setUp(self):
        cache.clear()
        self.client = APIClient()

    def test_guest_rechaza_device_id_corto_y_no_lo_expone(self):
        resp = self.client.post('/api/v1/auth/guest', {'device_id': 'abc'}, format='json')
        self.assertEqual(resp.status_code, 400, resp.content)
        self.assertEqual(resp.json()['error']['code'], 'device_id_invalido')

        with override_settings(DEVICE_ID_MIN_LENGTH=16):
            corto = 'corto12345'
            resp = self.client.post('/api/v1/auth/guest', {'device_id': corto}, format='json')
            self.assertEqual(resp.status_code, 400, resp.content)
            self.assertNotIn(corto, resp.content.decode('utf-8'))

            guid = 'a1b2c3d4e5f60718293a4b5c6d7e8f90'
            resp = self.client.post('/api/v1/auth/guest', {'device_id': guid}, format='json')
            self.assertEqual(resp.status_code, 200, resp.content)
            device = Device.objects.get(device_id=guid)
            self.assertNotIn(guid, str(device))
            self.assertNotIn(guid, str(device.player))

    @override_settings(DEBUG=False)
    def test_google_rechaza_sin_client_ids_en_produccion(self):
        from unittest import mock
        import accounts.views as av
        with mock.patch.dict('os.environ', {'GOOGLE_CLIENT_IDS': ''}):
            with mock.patch.object(av, 'verify_oauth2_token') as mock_verify:
                resp = self.client.post(
                    '/api/v1/auth/google',
                    {'id_token': 'fake-token', 'device_id': 'a1b2c3d4e5f60718293a4b5c6d7e8f90'},
                    format='json',
                )
        self.assertEqual(resp.status_code, 401, resp.content)
        self.assertEqual(resp.json()['error']['code'], 'id_token_invalido')
        mock_verify.assert_not_called()

    def test_google_rechaza_emisor_invalido(self):
        from unittest import mock
        import accounts.views as av
        payload = {'sub': 'google-sub-iss', 'iss': 'https://otro.ejemplo'}
        with mock.patch.dict('os.environ', {'GOOGLE_CLIENT_IDS': 'cliente-prueba'}):
            with mock.patch.object(av, 'verify_oauth2_token', return_value=payload):
                resp = self.client.post(
                    '/api/v1/auth/google',
                    {'id_token': 'fake-token', 'device_id': 'a1b2c3d4e5f60718293a4b5c6d7e8f91'},
                    format='json',
                )
        self.assertEqual(resp.status_code, 401, resp.content)
        self.assertEqual(resp.json()['error']['code'], 'id_token_invalido')

    def test_google_no_sobrescribe_cuenta_ya_vinculada(self):
        from unittest import mock
        import accounts.views as av
        guid = 'b1b2c3d4e5f60718293a4b5c6d7e8f92'
        with mock.patch.dict('os.environ', {'GOOGLE_CLIENT_IDS': 'cliente-prueba'}):
            with mock.patch.object(
                av, 'verify_oauth2_token', return_value={'sub': 'sub-1', 'iss': 'https://accounts.google.com'}
            ):
                r1 = self.client.post(
                    '/api/v1/auth/google', {'id_token': 'tok1', 'device_id': guid}, format='json'
                )
            self.assertEqual(r1.status_code, 200, r1.content)
            with mock.patch.object(
                av, 'verify_oauth2_token', return_value={'sub': 'sub-2', 'iss': 'https://accounts.google.com'}
            ):
                r2 = self.client.post(
                    '/api/v1/auth/google', {'id_token': 'tok2', 'device_id': guid}, format='json'
                )
        self.assertEqual(r2.status_code, 409, r2.content)
        self.assertEqual(r2.json()['error']['code'], 'cuenta_ya_vinculada')
        self.assertEqual(Player.objects.get(user__username=f'guest:{guid}').google_sub, 'sub-1')

    def test_google_cuenta_existente_en_nuevo_dispositivo(self):
        from unittest import mock
        import accounts.views as av
        guid1 = 'c1b2c3d4e5f60718293a4b5c6d7e8f93'
        guid2 = 'd1b2c3d4e5f60718293a4b5c6d7e8f94'
        payload = {'sub': 'sub-reingreso', 'iss': 'https://accounts.google.com'}
        with mock.patch.dict('os.environ', {'GOOGLE_CLIENT_IDS': 'cliente-prueba'}):
            with mock.patch.object(av, 'verify_oauth2_token', return_value=payload):
                r1 = self.client.post(
                    '/api/v1/auth/google', {'id_token': 'tok1', 'device_id': guid1}, format='json'
                )
                r2 = self.client.post(
                    '/api/v1/auth/google', {'id_token': 'tok2', 'device_id': guid2}, format='json'
                )
        self.assertEqual(r1.status_code, 200, r1.content)
        self.assertEqual(r2.status_code, 200, r2.content)
        player = Player.objects.get(google_sub='sub-reingreso')
        self.assertTrue(Device.objects.filter(player=player, device_id=guid2).exists())
