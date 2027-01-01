"""Pruebas de transferencias de plata del juego entre amigos (banco del teléfono)."""

import threading
from datetime import timedelta

from django.contrib.auth import get_user_model
from django.core.cache import cache
from django.db import connection
from django.test import TransactionTestCase
from django.utils import timezone
from rest_framework.test import APITestCase

from accounts.models import Player
from progress.models import Progress

from . import services
from .models import Block, Friendship, Transferencia


def _usuario(username):
    return get_user_model().objects.create_user(username=username, password='clave-de-prueba-123')


def _amistad(a, b, edad):
    low, high = sorted((a.pk, b.pk))
    amistad = Friendship.objects.create(user_low_id=low, user_high_id=high)
    Friendship.objects.filter(pk=amistad.pk).update(created_at=timezone.now() - edad)
    amistad.refresh_from_db()
    return amistad


def _nivel(user, level=6):
    Progress.objects.create(user=user, level=level, reached_at=timezone.now())


def _saldo(user):
    return Player.objects.get(user=user).game_balance


class TransferenciasApiTests(APITestCase):
    def setUp(self):
        cache.clear()
        self.ana = _usuario('ana')
        self.beto = _usuario('beto')
        self.carla = _usuario('carla')
        _nivel(self.ana, 6)
        _nivel(self.beto, 6)
        _amistad(self.ana, self.beto, timedelta(days=2))
        services.get_or_create_profile(self.ana)
        services.get_or_create_profile(self.beto)

    def enviar(self, amount=10000, client_id='envio-1', balance=60000, destino=None):
        return self.client.post('/api/v1/social/transfers', {
            'to_user_id': (destino or self.beto).pk,
            'amount': amount,
            'client_id': client_id,
            'balance': balance,
        }, format='json')

    def test_envio_feliz_cobro_unico_e_historial(self):
        self.client.force_authenticate(self.ana)
        r = self.enviar()
        self.assertEqual(r.status_code, 201, r.content)
        self.assertEqual(r.json()['estado'], 'pendiente')
        self.assertEqual(r.json()['amount'], 10000)
        self.assertEqual(_saldo(self.ana), 50000)
        transfer_id = r.json()['id']

        self.client.force_authenticate(self.beto)
        cobro = self.client.post(
            f'/api/v1/social/transfers/{transfer_id}/receive', {'balance': 5000}, format='json')
        self.assertEqual(cobro.status_code, 200, cobro.content)
        self.assertTrue(cobro.json()['acreditado'])
        self.assertEqual(cobro.json()['transfer']['estado'], 'recibida')
        self.assertEqual(_saldo(self.beto), 15000)

        # Un segundo cobro no acredita de nuevo.
        cobro2 = self.client.post(
            f'/api/v1/social/transfers/{transfer_id}/receive', {'balance': 15000}, format='json')
        self.assertEqual(cobro2.status_code, 200)
        self.assertFalse(cobro2.json()['acreditado'])
        self.assertEqual(_saldo(self.beto), 15000)

        historial = self.client.get('/api/v1/social/transfers')
        self.assertEqual(historial.status_code, 200)
        self.assertEqual(len(historial.json()['transfers']), 1)
        fila = historial.json()['transfers'][0]
        self.assertEqual((fila['from_user_id'], fila['to_user_id']), (self.ana.pk, self.beto.pk))
        self.assertEqual(fila['estado'], 'recibida')
        self.assertEqual(historial.json()['saldo'], 15000)

        # La emisora nunca puede cobrar su propio envío.
        self.client.force_authenticate(self.ana)
        ajeno = self.client.post(
            f'/api/v1/social/transfers/{transfer_id}/receive', {'balance': 50000}, format='json')
        self.assertEqual(ajeno.status_code, 404)

    def test_duplicado_mismo_client_id_no_descuenta_dos_veces(self):
        self.client.force_authenticate(self.ana)
        r1 = self.enviar(client_id='reintento-1')
        self.assertEqual(r1.status_code, 201)
        self.assertEqual(_saldo(self.ana), 50000)

        # Reintentar tras perder la conexión, aun con el saldo de antes del descuento.
        r2 = self.enviar(client_id='reintento-1')
        self.assertEqual(r2.status_code, 201)
        self.assertEqual(r2.json()['id'], r1.json()['id'])
        self.assertEqual(Transferencia.objects.count(), 1)
        self.assertEqual(_saldo(self.ana), 50000)

        # El mismo identificador con otro monto o destino es un conflicto.
        choque = self.enviar(amount=20000, client_id='reintento-1')
        self.assertEqual(choque.status_code, 409)
        self.assertEqual(choque.json()['error'], 'client_id_duplicado')
        self.assertEqual(Transferencia.objects.count(), 1)
        self.assertEqual(_saldo(self.ana), 50000)

    def test_limites_monto_saldo_minimo_y_diario(self):
        self.client.force_authenticate(self.ana)
        self.assertEqual(self.enviar(amount=999, client_id='bajo').status_code, 400)
        self.assertEqual(self.enviar(amount=50001, client_id='alto').status_code, 400)
        self.assertEqual(self.enviar(amount='10000', client_id='texto').status_code, 400)
        self.assertEqual(self.enviar(amount=True, client_id='bool').status_code, 400)
        self.assertEqual(Transferencia.objects.count(), 0)

        # Quedar bajo los $10.000 se rechaza; quedar exacto en $10.000 pasa.
        bajo = self.enviar(amount=1000, client_id='saldo-bajo', balance=10999)
        self.assertEqual(bajo.status_code, 400)
        self.assertEqual(bajo.json()['error'], 'saldo_minimo')
        justo = self.enviar(amount=1000, client_id='saldo-justo', balance=11000, destino=self.beto)
        self.assertEqual(justo.status_code, 201, justo.content)
        self.assertEqual(_saldo(self.ana), 10000)

        # Tope diario de $100.000 entre todos los envíos del día.
        self.assertEqual(self.enviar(amount=50000, client_id='dia-1', balance=200000).status_code, 201)
        self.assertEqual(self.enviar(amount=48000, client_id='dia-2', balance=150000).status_code, 201)
        tope = self.enviar(amount=1000, client_id='dia-3', balance=101000)
        ex = self.enviar(amount=1000, client_id='dia-4', balance=101000)
        self.assertEqual(tope.status_code, 201, tope.content)
        self.assertEqual(ex.status_code, 409)
        self.assertEqual(ex.json()['error'], 'limite_diario')

    def test_nivel_amistad_reciente_no_amigo_y_bloqueo(self):
        beto_bajo = _usuario('beto_bajo')
        _nivel(beto_bajo, 4)
        _amistad(beto_bajo, self.carla, timedelta(days=3))
        _nivel(self.carla, 6)

        self.client.force_authenticate(beto_bajo)
        r = self.client.post('/api/v1/social/transfers', {
            'to_user_id': self.carla.pk, 'amount': 10000,
            'client_id': 'nivel', 'balance': 60000,
        }, format='json')
        self.assertEqual(r.status_code, 403)
        self.assertEqual(r.json()['error'], 'nivel_insuficiente')

        # Amistad aceptada hace menos de 24 horas.
        reciente = _usuario('reciente')
        _nivel(reciente, 6)
        _amistad(reciente, self.carla, timedelta(hours=5))
        self.client.force_authenticate(reciente)
        r = self.client.post('/api/v1/social/transfers', {
            'to_user_id': self.carla.pk, 'amount': 10000,
            'client_id': 'reciente', 'balance': 60000,
        }, format='json')
        self.assertEqual(r.status_code, 403)
        self.assertEqual(r.json()['error'], 'amistad_reciente')

        # Sin amistad.
        self.client.force_authenticate(self.ana)
        r = self.enviar(destino=self.carla)
        self.assertEqual(r.status_code, 403)
        self.assertEqual(r.json()['error'], 'no_son_amigos')

        # Bloqueado en cualquier sentido, aunque exista la fila de amistad.
        Block.objects.create(blocker=self.beto, blocked=self.ana)
        r = self.enviar(client_id='bloqueado')
        self.assertEqual(r.status_code, 403)
        self.assertEqual(r.json()['error'], 'bloqueado')
        self.assertEqual(Transferencia.objects.count(), 0)

    def test_devolucion_a_los_siete_dias(self):
        self.client.force_authenticate(self.ana)
        r = self.enviar()
        self.assertEqual(r.status_code, 201)
        transfer_id = r.json()['id']
        self.assertEqual(_saldo(self.ana), 50000)

        Transferencia.objects.filter(pk=transfer_id).update(
            created_at=timezone.now() - timedelta(days=8))

        # Al listar, el receptor ve la transferencia ya devuelta y no puede cobrarla.
        self.client.force_authenticate(self.beto)
        historial = self.client.get('/api/v1/social/transfers')
        self.assertEqual(historial.json()['transfers'][0]['estado'], 'devuelta')
        cobro = self.client.post(
            f'/api/v1/social/transfers/{transfer_id}/receive', {'balance': 0}, format='json')
        self.assertEqual(cobro.status_code, 200)
        self.assertFalse(cobro.json()['acreditado'])
        self.assertEqual(cobro.json()['transfer']['estado'], 'devuelta')

        # El monto volvió una sola vez al saldo de la emisora.
        self.assertEqual(_saldo(self.ana), 60000)
        self.client.force_authenticate(self.ana)
        historial_ana = self.client.get('/api/v1/social/transfers')
        self.assertEqual(historial_ana.json()['transfers'][0]['estado'], 'devuelta')
        self.assertEqual(_saldo(self.ana), 60000)


class CobroSimultaneoTests(TransactionTestCase):
    def setUp(self):
        if connection.is_in_memory_db():
            self.skipTest('La base en memoria no admite dos conexiones escribiendo; correr con TEST NAME en archivo.')
        cache.clear()
        self.ana = _usuario('ana')
        self.beto = _usuario('beto')
        _nivel(self.ana, 6)
        _amistad(self.ana, self.beto, timedelta(days=2))
        services.get_or_create_profile(self.ana)
        services.get_or_create_profile(self.beto)
        creada = services.send_transfer(self.ana, {
            'to_user_id': self.beto.pk, 'amount': 10000,
            'client_id': 'cobro-simultaneo', 'balance': 60000,
        })
        self.transfer_id = creada['id']

    def test_dos_cobros_a_la_vez_acreditan_una_sola_vez(self):
        resultados = []
        errores = []
        barrera = threading.Barrier(2)

        def cobrar():
            try:
                barrera.wait(timeout=10)
                res = services.receive_transfer(self.beto, self.transfer_id, {'balance': 5000})
                resultados.append(res['acreditado'])
            except Exception as exc:  # se revisa abajo, con el hilo ya cerrado
                errores.append(exc)
            finally:
                connection.close()

        hilos = [threading.Thread(target=cobrar) for _ in range(2)]
        for hilo in hilos:
            hilo.start()
        for hilo in hilos:
            hilo.join(timeout=30)

        self.assertEqual(errores, [])
        self.assertEqual(sorted(resultados), [False, True])
        self.assertEqual(_saldo(self.beto), 15000)
        self.assertEqual(Transferencia.objects.get(pk=self.transfer_id).estado, 'recibida')
