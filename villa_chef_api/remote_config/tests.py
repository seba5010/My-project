from django.test import TestCase
from rest_framework.test import APIClient

from remote_config.models import RemoteConfig


class RemoteConfigTests(TestCase):
    def setUp(self):
        self.client = APIClient()

    def test_config_devuelve_valores_por_defecto(self):
        resp = self.client.get('/api/v1/config')
        self.assertEqual(resp.status_code, 200, resp.content)
        data = resp.json()
        self.assertEqual(data['vs_mode_enabled'], True)
        self.assertEqual(data['ciudad_activa'], True)
        self.assertEqual(data['maintenance_message'], '')
        self.assertEqual(data['min_client_version'], '0.1.0')

    def test_config_es_singleton_una_fila(self):
        RemoteConfig.objects.create(vs_mode_enabled=True, maintenance_message='mantenimiento')
        resp = self.client.get('/api/v1/config')
        self.assertEqual(resp.status_code, 200, resp.content)
        data = resp.json()
        self.assertEqual(data['vs_mode_enabled'], True)
        self.assertEqual(data['maintenance_message'], 'mantenimiento')
        # Solo debe existir una fila en la base de datos
        self.assertEqual(RemoteConfig.objects.count(), 1)

    def test_config_respeta_valores_modificados(self):
        RemoteConfig.objects.create(
            vs_mode_enabled=False, ciudad_activa=False, min_client_version='1.2.3'
        )
        resp = self.client.get('/api/v1/config')
        self.assertEqual(resp.status_code, 200, resp.content)
        data = resp.json()
        self.assertFalse(data['vs_mode_enabled'])
        self.assertFalse(data['ciudad_activa'])
        self.assertEqual(data['min_client_version'], '1.2.3')
