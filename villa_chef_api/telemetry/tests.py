"""Pruebas de los endpoints de telemetría (autenticación JWT y agrupación)."""

from datetime import timedelta
from io import StringIO
from unittest.mock import patch

from django.contrib import admin
from django.contrib.auth import get_user_model
from django.core.cache import cache
from django.core.management import call_command
from django.test import TestCase
from django.utils import timezone
from rest_framework.test import APIClient
from rest_framework_simplejwt.tokens import RefreshToken

from .admin import ErrorReportAdmin
from .models import ErrorOccurrence, ErrorReport, MusicaEscuchada, TelemetryEvent, compute_fingerprint

EVENTS_URL = '/api/v1/telemetry/events'
ERRORS_URL = '/api/v1/telemetry/errors'
MUSIC_URL = '/api/v1/telemetry/music'


class TelemetryTestCase(TestCase):
    def setUp(self):
        cache.clear()
        self.user = get_user_model().objects.create_user(
            username='chef_telemetria', password='clave-de-prueba-123'
        )
        access = RefreshToken.for_user(self.user).access_token
        self.auth_client = APIClient()
        self.auth_client.credentials(HTTP_AUTHORIZATION='Bearer {}'.format(access))
        self.guest_client = APIClient()
        self.ts = timezone.now().isoformat()

    def make_event(self, name='session_start', **overrides):
        event = {
            'name': name,
            'ts': self.ts,
            'props': {'level': 3, 'day': 12},
            'session_id': 'sesion-abc',
            'client_version': '1.4.0',
            'platform': 'android',
        }
        event.update(overrides)
        return event

    def make_error(self, message='NullReferenceException en Cocina', **overrides):
        error = {
            'message': message,
            'stack': (
                'NullReferenceException en Cocina\n'
                '  en ChefController.Cook()\n'
                '  en KitchenStation.Update()\n'
                '  en Update() [0x00021] en Assets/Scripts/Core.cs:line 88'
            ),
            'scene': '02_Restaurant',
            'client_version': '1.4.0',
            'platform': 'android',
            'device_model': 'Pixel 7',
            'ts': self.ts,
        }
        error.update(overrides)
        return error


class TelemetryEventsTests(TelemetryTestCase):
    def test_requires_authentication(self):
        response = self.guest_client.post(
            EVENTS_URL, {'events': [self.make_event()]}, format='json'
        )
        self.assertEqual(response.status_code, 401)
        self.assertEqual(TelemetryEvent.objects.count(), 0)

    def test_batch_of_100_is_accepted(self):
        batch = [self.make_event(name='evento_{}'.format(i)) for i in range(100)]
        response = self.auth_client.post(EVENTS_URL, {'events': batch}, format='json')
        self.assertEqual(response.status_code, 201)
        self.assertEqual(response.data, {'accepted': 100})
        self.assertEqual(TelemetryEvent.objects.count(), 100)
        stored = TelemetryEvent.objects.get(name='evento_0')
        self.assertEqual(stored.user, self.user)
        self.assertEqual(stored.session_id, 'sesion-abc')
        self.assertEqual(stored.props, {'level': 3, 'day': 12})
        self.assertEqual(stored.client_version, '1.4.0')
        self.assertEqual(stored.platform, 'android')

    def test_batch_over_limit_returns_400_and_stores_nothing(self):
        batch = [self.make_event() for _ in range(101)]
        response = self.auth_client.post(EVENTS_URL, {'events': batch}, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.data['error'], 'batch_too_large')
        self.assertIn('detail', response.data)
        self.assertEqual(TelemetryEvent.objects.count(), 0)

    def test_invalid_item_returns_400_with_canonical_error(self):
        event = self.make_event()
        del event['name']
        response = self.auth_client.post(EVENTS_URL, {'events': [event]}, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.data['error'], 'validation_error')
        self.assertEqual(TelemetryEvent.objects.count(), 0)

    def test_bare_list_payload_is_accepted(self):
        response = self.auth_client.post(
            EVENTS_URL, [self.make_event()], format='json'
        )
        self.assertEqual(response.status_code, 201)
        self.assertEqual(TelemetryEvent.objects.count(), 1)

    def test_missing_batch_key_returns_400(self):
        response = self.auth_client.post(EVENTS_URL, {}, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.data['error'], 'invalid_payload')


class TelemetryErrorsTests(TelemetryTestCase):
    def test_anonymous_batch_of_20_is_accepted(self):
        # Letras y no números: la huella ignora los números.
        batch = [self.make_error(message='Fallo {}'.format(chr(ord('A') + i))) for i in range(20)]
        response = self.guest_client.post(ERRORS_URL, {'errors': batch}, format='json')
        self.assertEqual(response.status_code, 201)
        self.assertEqual(response.data['accepted'], 20)
        self.assertEqual(response.data['groups'], 20)
        self.assertEqual(ErrorReport.objects.count(), 20)
        self.assertIsNone(ErrorReport.objects.first().user)

    def test_duplicate_errors_are_grouped_with_counter(self):
        batch = [
            self.make_error(),
            self.make_error(ts=self.ts),
            self.make_error(message='Otro error distinto'),
        ]
        response = self.guest_client.post(ERRORS_URL, {'errors': batch}, format='json')
        self.assertEqual(response.status_code, 201)
        self.assertEqual(response.data['groups'], 2)
        self.assertEqual(ErrorReport.objects.count(), 2)
        grouped = ErrorReport.objects.get(message='NullReferenceException en Cocina')
        self.assertEqual(grouped.count, 2)
        self.assertEqual(grouped.scene, '02_Restaurant')
        self.assertEqual(grouped.device_model, 'Pixel 7')
        self.assertEqual(len(grouped.fingerprint), 64)

    def test_counter_increments_on_later_batches(self):
        payload = {'errors': [self.make_error()]}
        self.assertEqual(self.guest_client.post(ERRORS_URL, payload, format='json').status_code, 201)
        self.assertEqual(self.guest_client.post(ERRORS_URL, payload, format='json').status_code, 201)
        report = ErrorReport.objects.get()
        self.assertEqual(report.count, 2)
        self.assertGreaterEqual(report.last_seen, report.first_seen)

    def test_authenticated_error_is_linked_to_user(self):
        response = self.auth_client.post(
            ERRORS_URL, {'errors': [self.make_error()]}, format='json'
        )
        self.assertEqual(response.status_code, 201)
        self.assertEqual(ErrorReport.objects.get().user, self.user)

    def test_batch_over_limit_returns_400_and_stores_nothing(self):
        batch = [self.make_error() for _ in range(21)]
        response = self.guest_client.post(ERRORS_URL, {'errors': batch}, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.data['error'], 'batch_too_large')
        self.assertEqual(ErrorReport.objects.count(), 0)

    def test_invalid_error_returns_400_with_canonical_error(self):
        error = self.make_error()
        del error['message']
        response = self.guest_client.post(ERRORS_URL, {'errors': [error]}, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.data['error'], 'validation_error')
        self.assertEqual(ErrorReport.objects.count(), 0)

    def test_fingerprint_uses_message_and_first_three_stack_lines(self):
        base = self.make_error()
        same = self.make_error(stack=base['stack'] + '\n  en LineaExtra()')
        different = self.make_error(message='Mensaje otro')
        self.assertEqual(
            compute_fingerprint(base['message'], base['stack']),
            compute_fingerprint(same['message'], same['stack']),
        )
        self.assertNotEqual(
            compute_fingerprint(base['message'], base['stack']),
            compute_fingerprint(different['message'], different['stack']),
        )


class TelemetryAdminTests(TelemetryTestCase):
    def test_error_admin_has_listing_filters_and_search(self):
        self.guest_client.post(
            ERRORS_URL, {'errors': [self.make_error()]}, format='json'
        )
        admin_obj = ErrorReportAdmin(ErrorReport, admin.site)
        self.assertEqual(admin_obj.ordering, ('-count', '-last_seen'))
        self.assertIn('platform', admin_obj.list_filter)
        self.assertIn('message', admin_obj.search_fields)

        get_user_model().objects.create_superuser(
            username='admin_telemetria', email='admin@ejemplo.test',
            password='clave-de-prueba-123',
        )
        self.assertTrue(self.client.login(
            username='admin_telemetria', password='clave-de-prueba-123'
        ))
        response = self.client.get('/admin/telemetry/errorreport/')
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'NullReferenceException')
        response = self.client.get('/admin/telemetry/errorreport/?q=NullReferenceException')
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'NullReferenceException')
        response = self.client.get('/admin/telemetry/errorreport/?platform__exact=android')
        self.assertEqual(response.status_code, 200)


class TelemetryThrottlingTests(TelemetryTestCase):
    """Verifica que los endpoints de telemetría limiten la tasa de peticiones (429)."""

    def test_events_returns_429_after_rate_limit(self):
        """60 eventos/min: la 61ª petición a /events debe devolver 429."""
        cache.clear()
        for i in range(60):
            resp = self.auth_client.post(
                EVENTS_URL, {'events': [self.make_event(name=f'ev-{i}')]}, format='json'
            )
            self.assertIn(resp.status_code, (201, 429), resp.content)
        resp = self.auth_client.post(
            EVENTS_URL, {'events': [self.make_event(name='ev-extra')]}, format='json'
        )
        self.assertEqual(resp.status_code, 429, resp.content)

    def test_errors_returns_429_after_rate_limit(self):
        """30 errores/min (anon): la 31ª petición a /errors debe devolver 429."""
        cache.clear()
        for i in range(30):
            resp = self.guest_client.post(
                ERRORS_URL, {'errors': [self.make_error(message=f'err-{i}')]}, format='json'
            )
            self.assertIn(resp.status_code, (201, 429), resp.content)
        resp = self.guest_client.post(
            ERRORS_URL, {'errors': [self.make_error(message='err-extra')]}, format='json'
        )
        self.assertEqual(resp.status_code, 429, resp.content)

    def test_authenticated_errors_returns_429_after_rate_limit(self):
        """30 errores/min (usuario autenticado): la 31ª petición a /errors debe devolver 429."""
        cache.clear()
        for i in range(30):
            resp = self.auth_client.post(
                ERRORS_URL, {'errors': [self.make_error(message=f'err-auth-{i}')]}, format='json'
            )
            self.assertIn(resp.status_code, (201, 429), resp.content)
        resp = self.auth_client.post(
            ERRORS_URL, {'errors': [self.make_error(message='err-auth-extra')]}, format='json'
        )
        self.assertEqual(resp.status_code, 429, resp.content)


class ErroresAmpliadosTests(TelemetryTestCase):
    def enviar(self, *errores):
        cache.clear()
        response = self.guest_client.post(ERRORS_URL, {'errors': list(errores)}, format='json')
        self.assertEqual(response.status_code, 201, response.content)

    def test_huella_ignora_numeros_ids_y_direcciones(self):
        a = compute_fingerprint('Falta el cliente 12 (0x7fa3b1c0)', 'en A:line 88\nid 3f2a9c1d44e1')
        b = compute_fingerprint('Falta el cliente 7 (0x11aa22bb)', 'en A:line 90\nid aa01bb02cc03')
        self.assertEqual(a, b)
        self.assertNotEqual(a, compute_fingerprint('Falta la mesa 12', 'en A:line 88'))

    def test_cuenta_equipos_distintos_con_hash(self):
        self.enviar(self.make_error(install_id='equipo-a', count=3))
        self.enviar(self.make_error(install_id='equipo-a'))
        self.enviar(self.make_error(install_id='equipo-b'))
        report = ErrorReport.objects.get()
        self.assertEqual((report.count, report.equipos), (5, 2))
        hashes = list(report.devices.values_list('install_hash', flat=True))
        self.assertNotIn('equipo-a', hashes)

    def test_guarda_las_ultimas_20_apariciones(self):
        for i in range(23):
            self.enviar(self.make_error(previous_log='linea {}'.format(i), ram_mb=4096, game_day=3))
        report = ErrorReport.objects.get()
        self.assertEqual(report.occurrences.count(), 20)
        ultima = report.occurrences.first()
        self.assertEqual((ultima.previous_log, ultima.ram_mb, ultima.game_day), ('linea 22', 4096, 3))

    def test_arreglado_que_reaparece_vuelve_a_nuevo(self):
        self.enviar(self.make_error(client_version='1.4.0'))
        ErrorReport.objects.update(estado=ErrorReport.ARREGLADO, version_arreglado='1.5')
        self.enviar(self.make_error(client_version='1.4.9'))
        report = ErrorReport.objects.get()
        self.assertEqual((report.estado, report.volvio), (ErrorReport.ARREGLADO, False))
        self.enviar(self.make_error(client_version='1.5.0'))
        report = ErrorReport.objects.get()
        self.assertEqual((report.estado, report.volvio), (ErrorReport.NUEVO, True))

    def test_ignorado_sigue_ignorado(self):
        self.enviar(self.make_error())
        ErrorReport.objects.update(estado=ErrorReport.IGNORADO)
        self.enviar(self.make_error(client_version='9.0'))
        self.assertEqual(ErrorReport.objects.get().estado, ErrorReport.IGNORADO)

    def test_campos_nuevos_con_tope(self):
        cache.clear()
        response = self.guest_client.post(
            ERRORS_URL, {'errors': [self.make_error(previous_log='x' * 12001)]}, format='json'
        )
        self.assertEqual(response.status_code, 400)

    def test_limpieza_borra_apariciones_viejas(self):
        self.enviar(self.make_error())
        report = ErrorReport.objects.get()
        ErrorOccurrence.objects.update(created_at=timezone.now() - timedelta(days=91))
        ErrorOccurrence.objects.create(report=report)
        call_command('limpiar_registros', stdout=StringIO())
        self.assertEqual(ErrorOccurrence.objects.count(), 1)
        self.assertEqual(ErrorReport.objects.count(), 1)

    def test_entrar_informes_limpia_una_vez_al_dia(self):
        self.enviar(self.make_error())
        ErrorOccurrence.objects.update(created_at=timezone.now() - timedelta(days=91))
        self.enviar(self.make_error())  # enviar() vacía la caché: vuelve a limpiar
        self.assertEqual(ErrorOccurrence.objects.count(), 1)


class MusicaEscuchadaTests(TelemetryTestCase):
    def test_registra_solo_titulo_artista_genero_y_agrupa(self):
        payload = {'title': 'Mi canción', 'artist': 'Mi artista', 'genre': 'Pop latino'}
        r1 = self.guest_client.post(MUSIC_URL, payload, format='json')
        r2 = self.guest_client.post(MUSIC_URL, payload, format='json')
        self.assertEqual(r1.status_code, 201)
        self.assertEqual(r2.status_code, 201)
        self.assertEqual(MusicaEscuchada.objects.count(), 1)
        item = MusicaEscuchada.objects.get()
        self.assertEqual((item.title, item.artist, item.genre, item.escuchas), ('Mi canción', 'Mi artista', 'Pop latino', 2))

    def test_rechaza_payload_sin_titulo_y_lote_grande(self):
        bad = self.guest_client.post(MUSIC_URL, {'artist': 'x', 'genre': 'pop'}, format='json')
        self.assertEqual(bad.status_code, 400)
        lote = self.guest_client.post(MUSIC_URL, {'items': [{'title': f't{i}'} for i in range(11)]}, format='json')
        self.assertEqual(lote.status_code, 400)

    def test_lleno_solo_suma_a_las_conocidas(self):
        conocida = {'title': 'Conocida', 'artist': 'A', 'genre': 'Pop'}
        self.guest_client.post(MUSIC_URL, conocida, format='json')
        with patch('telemetry.musica_referencia.MAX_CANCIONES', 1):
            self.guest_client.post(MUSIC_URL, conocida, format='json')
            r = self.guest_client.post(MUSIC_URL, {'title': 'Otra'}, format='json')
        self.assertEqual(r.data['accepted'], 0)
        self.assertEqual(MusicaEscuchada.objects.get().escuchas, 2)

    def test_la_planilla_no_lleva_formulas(self):
        from panel.musica_views import celda_segura
        self.assertEqual(celda_segura('=1+1'), "'=1+1")
        self.assertEqual(celda_segura('Gracias a la vida'), 'Gracias a la vida')

    def test_limpieza_borra_registros_de_90_dias(self):
        MusicaEscuchada.objects.create(title='Vieja', artist='A', genre='Pop', title_norm='vieja', artist_norm='a', genre_norm='pop')
        MusicaEscuchada.objects.update(last_seen=timezone.now() - timedelta(days=91))
        # Un envío nuevo dispara la limpieza (una vez por día de caché).
        cache.clear()
        self.guest_client.post(MUSIC_URL, {'title': 'Nueva', 'artist': 'B', 'genre': 'Rock'}, format='json')
        titulos = list(MusicaEscuchada.objects.values_list('title_norm', flat=True))
        self.assertNotIn('vieja', titulos)
        self.assertIn('nueva', titulos)
