"""Pruebas del Centro de rendimiento (/panel/rendimiento/)."""

from django.contrib.auth import get_user_model
from django.test import TestCase
from django.test.client import Client
from django.urls import reverse
from unittest.mock import patch

from panel.rendimiento_views import datos_rendimiento


class RendimientoVistasTest(TestCase):
    """Sin permiso redirige a entrar; un administrador recibe 200 y el JSON
    trae todas las claves; si una medicion lanza excepcion la pagina igual
    responde."""

    def setUp(self):
        User = get_user_model()
        self.usuario = User.objects.create_superuser(
            username='chef_admin', email='admin@villadelchef.local', password='pass1234'
        )
        self.cliente = Client()

    def test_sin_permiso_redirige_a_entrar(self):
        respuesta = self.cliente.get(reverse('panel:rendimiento'))
        self.assertEqual(respuesta.status_code, 302)
        self.assertIn(reverse('panel:entrar'), respuesta['Location'])
        self.assertIn('next=' + reverse('panel:rendimiento'), respuesta['Location'])

    def test_administrador_recibe_200_y_json_con_todas_las_claves(self):
        self.assertTrue(self.cliente.login(username='chef_admin', password='pass1234'))

        respuesta_html = self.cliente.get(reverse('panel:rendimiento'))
        self.assertEqual(respuesta_html.status_code, 200)

        respuesta_json = self.cliente.get(reverse('panel:rendimiento_datos'))
        self.assertEqual(respuesta_json.status_code, 200)
        self.assertEqual(respuesta_json['Content-Type'].split(';')[0], 'application/json')

        datos = respuesta_json.json()
        claves_esperadas = [
            'cpu', 'ram', 'disco', 'base_mb', 'respaldo', 'salas', 'activos',
            'estado', 'actualizado',
            'por_segundo', 'ms_medio', 'ms_p95', 'errores_hora', 'rechazos_hora',
            'solicitudes_hora', 'porcentaje_errores', 'minutos',
        ]
        for clave in claves_esperadas:
            self.assertIn(clave, datos, 'Falta la clave ' + clave)
        self.assertEqual(len(datos['minutos']), 60)

    def test_medicion_con_excepcion_la_pagina_igual_responde(self):
        self.assertTrue(self.cliente.login(username='chef_admin', password='pass1234'))

        with patch('panel.rendimiento_views.medir_cpu', side_effect=Exception('medicion rota')):
            respuesta = self.cliente.get(reverse('panel:rendimiento'))
        self.assertEqual(respuesta.status_code, 200)

    def test_activos_devuelve_entero_no_negativo(self):
        from stats.models import PlayerStats

        ahora = __import__('django.utils.timezone', fromlist=['now']).now()
        PlayerStats.objects.create(
            user=self.usuario, last_report_at=ahora
        )

        datos = datos_rendimiento()
        self.assertIsInstance(datos['activos'], int)
        self.assertGreaterEqual(datos['activos'], 0)
