"""Tests de la app saves: guardado en la nube con control de revisiones.

Cada test crea un usuario de django.contrib.auth y se autentica con un JWT
de rest_framework_simplejwt (Authorization: Bearer).
"""

import base64
import gzip
import json

from django.contrib.auth import get_user_model
from django.test import TestCase
from rest_framework.test import APIClient
from rest_framework_simplejwt.tokens import RefreshToken

from .models import SaveRevision

MAX_BYTES = 2 * 1024 * 1024


def gzip_b64(payload: bytes) -> str:
    """Codifica bytes como base64 de un flujo gzip (formato data_gzip_b64)."""
    return base64.b64encode(gzip.compress(payload)).decode('ascii')


def sample_save(level=7, day=23, name='Seba') -> bytes:
    """JSON de partida de ejemplo en el formato de villadelchef_save.json."""
    return json.dumps(
        {
            'saveVersion': 12,
            'level': level,
            'currentDay': day,
            'coins': 1500,
            'playerName': name,
        }
    ).encode('utf-8')


class SaveEndpointsBase(TestCase):
    """Usuario de prueba autenticado con token JWT."""

    def setUp(self):
        user_model = get_user_model()
        self.user = user_model.objects.create_user(
            username='chef_test', password='pass-segura-123'
        )
        self.client = APIClient()
        token = str(RefreshToken.for_user(self.user).access_token)
        self.client.credentials(HTTP_AUTHORIZATION=f'Bearer {token}')

    def upload(self, payload: bytes, base_revision: int, **extra):
        body = {
            'base_revision': base_revision,
            'save_version': 12,
            'level': 7,
            'day': 23,
            'client_updated_at': '2026-12-21T10:00:00Z',
            'data_gzip_b64': gzip_b64(payload),
        }
        body.update(extra)
        return self.client.put('/api/v1/save', body, format='json')


class SaveMetaTests(SaveEndpointsBase):
    def test_meta_sin_guardado_devuelve_revision_cero(self):
        response = self.client.get('/api/v1/save/meta')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(
            response.json(),
            {
                'revision': 0,
                'save_version': None,
                'level': None,
                'day': None,
                'client_updated_at': None,
                'size': 0,
            },
        )

    def test_endpoints_requieren_autenticacion(self):
        anon = APIClient()
        for url in ('/api/v1/save', '/api/v1/save/meta', '/api/v1/save/history'):
            response = anon.get(url)
            self.assertEqual(response.status_code, 401, url)

    def test_meta_refleja_la_ultima_revision(self):
        payload = sample_save()
        self.upload(payload, base_revision=0)
        response = self.client.get('/api/v1/save/meta')
        self.assertEqual(response.status_code, 200)
        meta = response.json()
        self.assertEqual(meta['revision'], 1)
        self.assertEqual(meta['save_version'], 12)
        self.assertEqual(meta['level'], 7)
        self.assertEqual(meta['day'], 23)
        self.assertEqual(meta['client_updated_at'], '2026-12-21T10:00:00Z')
        self.assertEqual(meta['size'], len(payload))


class SaveDetailTests(SaveEndpointsBase):
    def test_primer_guardado_post_guarda_json_tal_cual(self):
        payload = sample_save()
        body = {
            'base_revision': 0,
            'save_version': 12,
            'level': 7,
            'day': 23,
            'client_updated_at': 1766300000000,
            'data_gzip_b64': gzip_b64(payload),
        }
        response = self.client.post('/api/v1/save', body, format='json')
        self.assertEqual(response.status_code, 201)
        self.assertEqual(response.json()['revision'], 1)

        # GET devuelve exactamente los mismos bytes que subió el cliente.
        detail = self.client.get('/api/v1/save')
        self.assertEqual(detail.status_code, 200)
        self.assertEqual(detail.content, payload)
        self.assertEqual(detail['Content-Type'], 'application/json')

    def test_get_save_sin_guardado_devuelve_404(self):
        response = self.client.get('/api/v1/save')
        self.assertEqual(response.status_code, 404)
        self.assertEqual(response.json()['error'], 'save_not_found')

    def test_put_con_base_revision_correcta_crea_siguiente_revision(self):
        primero = sample_save(level=7, day=23)
        self.upload(primero, base_revision=0)
        segundo = sample_save(level=8, day=30, name='Otro')
        response = self.upload(segundo, base_revision=1, level=8, day=30)
        self.assertEqual(response.status_code, 201)
        meta = response.json()
        self.assertEqual(meta['revision'], 2)
        self.assertEqual(meta['level'], 8)
        self.assertEqual(meta['day'], 30)

        detail = self.client.get('/api/v1/save')
        self.assertEqual(detail.content, segundo)

    def test_conflicto_de_revision_devuelve_409_con_meta_del_servidor(self):
        payload = sample_save()
        self.upload(payload, base_revision=0)  # revisión 1 en el servidor

        conflicto = self.upload(sample_save(level=9), base_revision=0)
        self.assertEqual(conflicto.status_code, 409)
        body = conflicto.json()
        self.assertEqual(body['error'], 'revision_conflict')
        self.assertIn('detail', body)
        meta = body['meta']
        self.assertEqual(meta['revision'], 1)
        self.assertEqual(meta['save_version'], 12)
        self.assertEqual(meta['level'], 7)
        self.assertEqual(meta['day'], 23)
        self.assertEqual(meta['size'], len(payload))

        # La revisión del servidor no cambió por el intento fallido.
        self.assertEqual(SaveRevision.objects.filter(user=self.user).count(), 1)

    def test_base_revision_invalida_o_ausente_devuelve_400(self):
        body = {
            'save_version': 12,
            'level': 7,
            'day': 23,
            'data_gzip_b64': gzip_b64(sample_save()),
        }
        response = self.client.put('/api/v1/save', body, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.json()['error'], 'invalid_payload')
        self.assertIn('base_revision', response.json()['detail'])

    def test_payload_no_json_devuelve_400(self):
        body = {
            'base_revision': 0,
            'save_version': 12,
            'level': 7,
            'day': 23,
            'data_gzip_b64': gzip_b64(b'Esto no es JSON'),
        }
        response = self.client.put('/api/v1/save', body, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.json()['error'], 'invalid_json')

    def test_payload_base64_invalido_devuelve_400(self):
        body = {
            'base_revision': 0,
            'save_version': 12,
            'level': 7,
            'day': 23,
            'data_gzip_b64': '%%%esto-no-es-base64%%%',
        }
        response = self.client.put('/api/v1/save', body, format='json')
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.json()['error'], 'invalid_base64')

    def test_json_plano_sin_gzip_tambien_se_acepta(self):
        body = {
            'base_revision': 0,
            'save_version': 12,
            'level': 7,
            'day': 23,
            'data_gzip_b64': base64.b64encode(sample_save()).decode('ascii'),
        }
        response = self.client.put('/api/v1/save', body, format='json')
        self.assertEqual(response.status_code, 201)


class SaveSizeLimitTests(SaveEndpointsBase):
    def _payload_of_size(self, size: int) -> bytes:
        # json.dumps genera '{"blob": "<N letras>"}' (con espacio): 12 + N bytes.
        return json.dumps({'blob': 'a' * (size - 12)}).encode('utf-8')

    def test_payload_de_2mb_exactos_se_acepta(self):
        payload = self._payload_of_size(MAX_BYTES)
        self.assertEqual(len(payload), MAX_BYTES)
        response = self.upload(payload, base_revision=0)
        self.assertEqual(response.status_code, 201)
        self.assertEqual(response.json()['size'], MAX_BYTES)

    def test_payload_mayor_a_2mb_se_rechaza(self):
        payload = self._payload_of_size(MAX_BYTES + 1)
        response = self.upload(payload, base_revision=0)
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.json()['error'], 'payload_too_large')
        self.assertEqual(SaveRevision.objects.filter(user=self.user).count(), 0)


class SaveHistoryTests(SaveEndpointsBase):
    def test_historia_vacia(self):
        response = self.client.get('/api/v1/save/history')
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json(), {'revisions': []})

    def test_historia_conserva_solo_las_ultimas_5_sin_el_json(self):
        for i in range(1, 8):
            response = self.upload(sample_save(level=i), base_revision=i - 1, level=i)
            self.assertEqual(response.status_code, 201, f'revisión {i}')

        # Solo quedan 5 revisiones en la base de datos.
        self.assertEqual(SaveRevision.objects.filter(user=self.user).count(), 5)

        response = self.client.get('/api/v1/save/history')
        self.assertEqual(response.status_code, 200)
        items = response.json()['revisions']
        self.assertEqual(len(items), 5)
        # Orden descendente: de la más nueva a la más antigua conservada.
        self.assertEqual([item['revision'] for item in items], [7, 6, 5, 4, 3])
        # Solo metadatos: nunca el JSON de la partida ni bytes de datos.
        for item in items:
            self.assertNotIn('data', item)
            self.assertNotIn('data_gzip_b64', item)
            self.assertTrue(
                set(item)
                <= {
                    'revision',
                    'save_version',
                    'level',
                    'day',
                    'client_updated_at',
                    'size',
                    'created_at',
                }
            )
        self.assertEqual(items[0]['level'], 7)
        self.assertEqual(items[0]['size'], len(sample_save(level=7)))

    def test_historia_conserva_el_tipo_de_client_updated_at(self):
        self.upload(sample_save(), base_revision=0, client_updated_at=1766300000000)
        items = self.client.get('/api/v1/save/history').json()['revisions']
        self.assertEqual(items[0]['client_updated_at'], 1766300000000)
        self.assertIsInstance(items[0]['client_updated_at'], int)
