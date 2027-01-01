import os
import tempfile
import time
from datetime import datetime

from django.test import SimpleTestCase

from .rendimiento_sistema import (
    fecha_ultimo_archivo,
    medir_cpu,
    medir_disco,
    medir_ram,
    tamano_archivo_mb,
)


class RendimientoSistemaTests(SimpleTestCase):
    def test_cpu_entre_0_y_100_o_none(self):
        valor = medir_cpu()
        self.assertTrue(
            valor is None or (isinstance(valor, (int, float)) and 0 <= valor <= 100)
        )

    def test_ram_porcentaje_entre_0_y_100_o_none(self):
        ram = medir_ram()
        self.assertTrue(ram is None or 0 <= ram['porcentaje'] <= 100)

    def test_ruta_inexistente_devuelve_none(self):
        inexistente = os.path.join(tempfile.gettempdir(), 'panel_no_existe_xyz_98765')
        self.assertIsNone(medir_disco(inexistente))
        self.assertIsNone(tamano_archivo_mb(inexistente))

    def test_fecha_ultimo_archivo_elige_el_mas_nuevo(self):
        with tempfile.TemporaryDirectory() as carpeta:
            self.assertIsNone(fecha_ultimo_archivo(carpeta, '*.dat'))
            ahora = time.time()
            nombres = ['uno.dat', 'dos.dat', 'tres.log']
            for indice, nombre in enumerate(nombres):
                ruta = os.path.join(carpeta, nombre)
                with open(ruta, 'w', encoding='utf-8') as manejador:
                    manejador.write('contenido {}'.format(indice))
                os.utime(ruta, (ahora + indice, ahora + indice))
            esperada = ahora + 1  # dos.dat es el mas nuevo que coincide con *.dat
            fecha = fecha_ultimo_archivo(carpeta, '*.dat')
            self.assertIsNotNone(fecha)
            self.assertEqual(fecha, datetime.fromtimestamp(esperada))

    def test_medir_disco_ruta_existente_devuelve_metricas(self):
        disco = medir_disco(tempfile.gettempdir())
        self.assertIsNotNone(disco)
        self.assertIn('total_gb', disco)
        self.assertIn('libre_gb', disco)
        self.assertIn('porcentaje', disco)
        self.assertTrue(0 <= disco['porcentaje'] <= 100)
