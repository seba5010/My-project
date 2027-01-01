from datetime import timedelta

from django.contrib.auth import get_user_model
from django.core.cache import cache
from django.test import TestCase
from django.utils import timezone
from rest_framework.test import APIClient

from .models import DailyActivity, PlayerStats


class StatsApiTests(TestCase):
    def setUp(self):
        cache.clear()
        self.client = APIClient()
        self.user = get_user_model().objects.create_user(username='chef_stats', password='clave-de-prueba-123')

    def test_requiere_jwt(self):
        resp = self.client.post('/api/v1/stats', {'session_id': 's1'}, format='json')
        self.assertEqual(resp.status_code, 401)

    def test_primer_reporte_y_deltas_por_sesion(self):
        self.client.force_authenticate(self.user)
        r1 = self.client.post(
            '/api/v1/stats',
            {
                'session_id': 's1',
                'play_seconds': 300,
                'money_earned': 5000,
                'money_spent': 1200,
                'money_now': 3800,
                'level': 3,
                'day': 4,
            },
            format='json',
        )
        self.assertEqual(r1.status_code, 200)
        stats = PlayerStats.objects.get(user=self.user)
        self.assertEqual((stats.play_seconds, stats.money_earned, stats.level), (300, 5000, 3))
        act = DailyActivity.objects.get(user=self.user)
        self.assertEqual((act.play_seconds, act.money_earned, act.money_spent, act.sessions), (300, 5000, 1200, 1))

        # Misma sesión con totales mayores: suma diferencia sin sumar sesión.
        r2 = self.client.post(
            '/api/v1/stats',
            {
                'session_id': 's1',
                'play_seconds': 360,
                'money_earned': 7500,
                'money_spent': 1500,
                'money_now': 6000,
            },
            format='json',
        )
        self.assertEqual(r2.status_code, 200)
        act.refresh_from_db()
        self.assertEqual((act.play_seconds, act.money_earned, act.money_spent, act.sessions), (360, 7500, 1500, 1))

        # Baja el total con la MISMA sesión: delta 0.
        self.client.post(
            '/api/v1/stats',
            {'session_id': 's1', 'play_seconds': 50, 'money_earned': 100, 'money_spent': 0},
            format='json',
        )
        act.refresh_from_db()
        self.assertEqual((act.play_seconds, act.money_earned, act.sessions), (360, 7500, 1))

        # Baja el total con NUEVA sesión: suma el nuevo total e incrementa sesiones.
        self.client.post(
            '/api/v1/stats',
            {'session_id': 's2', 'play_seconds': 40, 'money_earned': 500, 'money_spent': 100},
            format='json',
        )
        act.refresh_from_db()
        self.assertEqual((act.play_seconds, act.money_earned, act.money_spent, act.sessions), (400, 7900, 1600, 2))

    def test_tope_de_tiempo_desde_ultimo_reporte(self):
        self.client.force_authenticate(self.user)
        self.client.post('/api/v1/stats', {'session_id': 's1', 'play_seconds': 100}, format='json')
        # Simulamos que el último reporte fue hace 10 segundos.
        PlayerStats.objects.filter(user=self.user).update(last_report_at=timezone.now() - timedelta(seconds=10))
        r = self.client.post('/api/v1/stats', {'session_id': 's1', 'play_seconds': 10_000}, format='json')
        self.assertEqual(r.status_code, 200)
        act = DailyActivity.objects.get(user=self.user)
        # 100 + (10 + 120) = 230 como máximo.
        self.assertLessEqual(act.play_seconds, 231)

    def test_rechaza_negativos_y_fuera_de_rango(self):
        self.client.force_authenticate(self.user)
        r_neg = self.client.post('/api/v1/stats', {'session_id': 's1', 'money_earned': -5}, format='json')
        self.assertEqual(r_neg.status_code, 400)
        self.assertIn('detail', r_neg.json())

        r_max = self.client.post('/api/v1/stats', {'session_id': 's1', 'level': 999}, format='json')
        self.assertEqual(r_max.status_code, 400)

    def test_limite_de_velocidad_12_por_minuto(self):
        self.client.force_authenticate(self.user)
        for i in range(12):
            resp = self.client.post('/api/v1/stats', {'session_id': f's{i}', 'play_seconds': 1}, format='json')
            self.assertEqual(resp.status_code, 200)
        resp_13 = self.client.post('/api/v1/stats', {'session_id': 's13', 'play_seconds': 1}, format='json')
        self.assertEqual(resp_13.status_code, 429)

    def test_borrar_cuenta_elimina_stats_y_actividad(self):
        self.client.force_authenticate(self.user)
        self.client.post('/api/v1/stats', {'session_id': 's1', 'play_seconds': 60}, format='json')
        self.assertEqual(PlayerStats.objects.filter(user=self.user).count(), 1)
        self.assertEqual(DailyActivity.objects.filter(user=self.user).count(), 1)

        resp = self.client.delete('/api/v1/account')
        self.assertEqual(resp.status_code, 204)
        self.assertEqual(PlayerStats.objects.count(), 0)
        self.assertEqual(DailyActivity.objects.count(), 0)

    def test_acepta_campos_nuevos_de_personaje_y_uniforme(self):
        self.client.force_authenticate(self.user)
        r = self.client.post(
            '/api/v1/stats',
            {
                'session_id': 's1',
                'play_seconds': 10,
                'character_id': 'alex',
                'helper_character_id': 'conny',
                'chef_outfit': 'ChefBlack',
            },
            format='json',
        )
        self.assertEqual(r.status_code, 200)
        stats = PlayerStats.objects.get(user=self.user)
        self.assertEqual(stats.character_id, 'alex')
        self.assertEqual(stats.helper_character_id, 'conny')
        self.assertEqual(stats.chef_outfit, 'ChefBlack')

    def test_compatibilidad_sin_campos_nuevos(self):
        # Clientes viejos no envían helper/uniforme: debe seguir funcionando.
        self.client.force_authenticate(self.user)
        r = self.client.post(
            '/api/v1/stats',
            {'session_id': 's1', 'play_seconds': 5, 'character_id': 'zack'},
            format='json',
        )
        self.assertEqual(r.status_code, 200)
        stats = PlayerStats.objects.get(user=self.user)
        self.assertEqual(stats.character_id, 'zack')
        self.assertEqual(stats.helper_character_id, '')
        self.assertEqual(stats.chef_outfit, '')
