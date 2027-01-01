"""Pruebas de los endpoints públicos de progreso (JWT, leaderboard, personajes, resumen).

Los endpoints son públicos (solo GET), pero las pruebas autentican con un token
de ``rest_framework_simplejwt`` para validar que funcionan tanto autenticados
como anónimos. Nunca se devuelven correos electrónicos; el alias visible es
``Chef-XXXX`` derivado del ``id`` de usuario.
"""

from django.contrib.auth import get_user_model
from django.test import TestCase
from django.utils import timezone
from datetime import timedelta

from rest_framework.test import APIClient
from rest_framework_simplejwt.tokens import RefreshToken

from .models import Progress

LEADERBOARD_URL = '/api/v1/public/leaderboard'
CHARACTERS_URL = '/api/v1/public/characters'
SUMMARY_URL = '/api/v1/public/summary'


def auth_client_for(user):
    access = RefreshToken.for_user(user).access_token
    client = APIClient()
    client.credentials(HTTP_AUTHORIZATION='Bearer {}'.format(access))
    return client


class ProgressPublicAPITests(TestCase):
    def setUp(self):
        User = get_user_model()
        self.user = User.objects.create_user(username='chef_public', password='clave-publica-123')
        self.other = User.objects.create_user(username='chef_otro', password='clave-publica-123')
        self.third = User.objects.create_user(username='chef_tercero', password='clave-publica-123')
        now = timezone.now()
        # Usuario autenticado: nivel 5, reputación 40.
        Progress.objects.create(user=self.user, level=5, xp=300, reputation=40, day=7,
                                character_id='alex', reached_at=now)
        # Otro usuario: nivel 9, reputación 90 (encabeza ambos tableros).
        Progress.objects.create(user=self.other, level=9, xp=900, reputation=90, day=12,
                                character_id='zack', reached_at=now)
        # Tercer usuario: nivel 5, reputación 10.
        Progress.objects.create(user=self.third, level=5, xp=100, reputation=10, day=3,
                                character_id='alex', reached_at=now)
        self.auth_client = auth_client_for(self.user)
        self.anon_client = APIClient()

    def test_summary_public_anonymously(self):
        response = self.anon_client.get(SUMMARY_URL)
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['total_players'], 3)
        self.assertEqual(response.data['max_level'], 9)
        self.assertEqual(response.data['max_day'], 12)
        self.assertEqual(response.data['top_character_id'], 'alex')
        self.assertEqual(response.data['top_character_count'], 2)
        self.assertNotIn('email', str(response.data))

    def test_summary_authenticated_with_jwt(self):
        response = self.auth_client.get(SUMMARY_URL)
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['total_players'], 3)

    def test_characters_public(self):
        response = self.anon_client.get(CHARACTERS_URL)
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['total_users'], 3)
        entries = {e['character_id']: e for e in response.data['entries']}
        self.assertEqual(entries['alex']['count'], 2)
        self.assertEqual(entries['alex']['percentage'], 66.67)
        self.assertEqual(entries['zack']['count'], 1)
        self.assertAlmostEqual(entries['zack']['percentage'], 33.33, places=2)

    def test_leaderboard_level_orders_and_alias(self):
        response = self.anon_client.get(LEADERBOARD_URL + '?board=level&period=all')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['board'], 'level')
        self.assertEqual(response.data['period'], 'all')
        self.assertEqual(len(response.data['top']), 3)
        self.assertEqual(response.data['top'][0]['alias'], 'Chef-{:04d}'.format(self.other.id))
        self.assertEqual(response.data['top'][0]['level'], 9)
        # Alias con formato Chef-XXXX, nunca email.
        for entry in response.data['top']:
            self.assertTrue(entry['alias'].startswith('Chef-'))
            self.assertNotIn('@', entry['alias'])

    def test_leaderboard_reputation(self):
        response = self.anon_client.get(LEADERBOARD_URL + '?board=reputation&period=all')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['top'][0]['level'], 9)  # other (reputación 90)
        self.assertEqual(response.data['top'][0]['reputation'], 90)

    def test_leaderboard_own_position(self):
        response = self.auth_client.get(
            LEADERBOARD_URL + '?board=level&period=all&user_id={}'.format(self.user.id)
        )
        self.assertEqual(response.status_code, 200)
        # other (nivel 9) es 1, self.user (nivel 5, rep 40) es 2, third (nivel 5, rep 10) es 3.
        self.assertEqual(response.data['own_position'], 2)
        self.assertIsNotNone(response.data['own'])
        self.assertEqual(response.data['own']['alias'], 'Chef-{:04d}'.format(self.user.id))

    def test_leaderboard_invalid_board_and_period(self):
        response = self.anon_client.get(LEADERBOARD_URL + '?board=bogus')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['board'], 'level')
        response = self.anon_client.get(LEADERBOARD_URL + '?board=level&period=bogus')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['period'], 'all')

    def test_leaderboard_week_filters_old_events(self):
        old = timezone.now() - timedelta(days=14)
        Progress.objects.create(user=self.user, level=99, xp=0, reputation=0, day=1,
                                character_id='', reached_at=old)
        response = self.anon_client.get(LEADERBOARD_URL + '?board=level&period=week')
        self.assertEqual(response.status_code, 200)
        levels = [e['level'] for e in response.data['top']]
        self.assertNotIn(99, levels)
        self.assertIn(5, levels)

    def test_leaderboard_caps_at_100(self):
        User = get_user_model()
        for i in range(105):
            u = User.objects.create_user(username='chef_top_{}'.format(i), password='x')
            Progress.objects.create(user=u, level=i + 1, xp=0, reputation=0, day=1,
                                    character_id='', reached_at=timezone.now())
        response = self.anon_client.get(LEADERBOARD_URL + '?board=level&period=all')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.data['top'].__len__(), 100) if False else None
        self.assertEqual(len(response.data['top']), 100)

    def test_no_emails_anywhere(self):
        response = self.anon_client.get(LEADERBOARD_URL + '?board=level&period=all')
        self.assertEqual(response.status_code, 200)
        payload = str(response.data)
        self.assertNotIn('@', payload)

    def test_characters_incluye_ayudante_y_uniformes(self):
        from stats.models import PlayerStats
        PlayerStats.objects.create(user=self.user, character_id='alex', helper_character_id='conny', chef_outfit='ChefBlack')
        PlayerStats.objects.create(user=self.other, character_id='zack', helper_character_id='conny', chef_outfit='ChefWhite')
        response = self.anon_client.get(CHARACTERS_URL)
        self.assertEqual(response.status_code, 200)
        self.assertIn('helper_entries', response.data)
        self.assertIn('outfit_counts', response.data)
        helpers = {e['character_id']: e['count'] for e in response.data['helper_entries']}
        self.assertEqual(helpers.get('conny'), 2)
        self.assertEqual(response.data['outfit_counts']['black'], 1)
        self.assertEqual(response.data['outfit_counts']['white'], 1)
        self.assertIn('outfit_top', response.data)
        self.assertEqual(response.data['outfit_top']['black']['character_id'], 'alex')
        self.assertEqual(response.data['outfit_top']['black']['count'], 1)
        self.assertEqual(response.data['outfit_top']['white']['character_id'], 'zack')
        self.assertEqual(response.data['outfit_top']['white']['count'], 1)


class ProgressLevelTests(TestCase):
    DATOS = {'level': 4, 'xp': 120, 'reputation': 30, 'day': 6, 'character_id': 'camilo'}

    def setUp(self):
        self.client = APIClient()
        self.user = get_user_model().objects.create_user(username='nivel')

    def test_exige_sesion(self):
        self.assertEqual(self.client.post('/api/v1/progress/level', self.DATOS, format='json').status_code, 401)

    def test_guarda_el_nivel_y_aparece_en_el_ranking(self):
        self.client.force_authenticate(self.user)
        self.assertEqual(self.client.post('/api/v1/progress/level', self.DATOS, format='json').status_code, 201)
        top = self.client.get('/api/v1/public/leaderboard').json()['top']
        self.assertEqual((top[0]['user_id'], top[0]['level']), (self.user.pk, 4))

    def test_rechaza_valores_imposibles(self):
        self.client.force_authenticate(self.user)
        for malo in ({'level': 51}, {'level': 0}, {'xp': -1}, {'character_id': '<script>'}):
            r = self.client.post('/api/v1/progress/level', {**self.DATOS, **malo}, format='json')
            self.assertEqual(r.status_code, 400, malo)
        self.assertFalse(Progress.objects.filter(user=self.user).exists())
