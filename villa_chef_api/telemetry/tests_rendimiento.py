"""Pruebas de RendimientoMiddleware (django.test.SimpleTestCase).

Cubre: conteo por minuto, p95 de tiempos, 5xx por excepcion de la vista
y los tres estados de salud.
"""

from django.test import SimpleTestCase

from .rendimiento import (
    CARGADO,
    CRITICO,
    CONTADOR,
    ESTABLE,
    Contador,
    RendimientoMiddleware,
    estado,
    resumen,
)


class _PeticionFalsa:
    pass


class _RespuestaFalsa:
    def __init__(self, status_code: int) -> None:
        self.status_code = status_code


class RendimientoMiddlewareTestCase(SimpleTestCase):
    def setUp(self) -> None:
        self.cont = Contador()
        self.mw = RendimientoMiddleware(lambda request: _RespuestaFalsa(200), self.cont)

    def test_middleware_registra_respuesta_normal(self):
        request = _PeticionFalsa()
        respuesta = self.mw(request)
        self.assertEqual(respuesta.status_code, 200)
        s = self.cont.resumen()
        self.assertEqual(s["solicitudes_hora"], 1)
        self.assertGreaterEqual(s["ms_medio"], 0.0)
        self.assertEqual(len(s["minutos"]), 60)

    def test_conteo_5xx_y_429_por_minuto(self):
        base = 1_700_000_000.0  # minuto fijo, inyectado
        self.cont.registrar(ahora=base, tiempo_ms=10.0, status=200)
        self.cont.registrar(ahora=base, tiempo_ms=20.0, status=200)
        self.cont.registrar(ahora=base + 30, tiempo_ms=30.0, status=500)  # 5xx
        self.cont.registrar(ahora=base + 60, tiempo_ms=5.0, status=429)  # minuto siguiente, 429

        s = self.cont.resumen(ahora=base + 120)
        self.assertEqual(s["solicitudes_hora"], 4)
        self.assertEqual(s["errores_hora"], 1)
        self.assertEqual(s["rechazos_hora"], 1)
        self.assertEqual(s["porcentaje_errores"], 25.0)

    def test_p95_de_tiempos(self):
        base = 1_700_000_000.0
        for i in range(100):
            self.cont.registrar(ahora=base, tiempo_ms=float(i + 1), status=200)
        s = self.cont.resumen(ahora=base)
        self.assertEqual(s["solicitudes_hora"], 100)
        self.assertAlmostEqual(s["ms_medio"], 50.5)
        self.assertAlmostEqual(s["ms_p95"], 95.05)

    def test_maximo_500_tiempos_por_minuto(self):
        base = 1_700_000_000.0
        for i in range(700):
            self.cont.registrar(ahora=base, tiempo_ms=1.0, status=200)
        self.assertEqual(len(self.cont._cubos[-1].tiempos), 500)

    def test_guarda_solo_ultimos_60_minutos(self):
        base = 1_700_000_000.0
        for i in range(70):
            self.cont.registrar(ahora=base + i * 60, tiempo_ms=1.0, status=200)
        self.assertLessEqual(len(self.cont._cubos), 60)

    def test_excepcion_de_la_vista_es_5xx_y_se_relanza(self):
        def get_response_que_falla(request):
            raise ValueError("algo salio mal en la vista")

        mw = RendimientoMiddleware(get_response_que_falla, self.cont)
        request = _PeticionFalsa()
        with self.assertRaises(ValueError):
            mw(request)
        s = self.cont.resumen()
        self.assertEqual(s["solicitudes_hora"], 1)
        self.assertEqual(s["errores_hora"], 1)
        self.assertEqual(s["porcentaje_errores"], 100.0)

    def test_estado_estables_cargados_y_criticos(self):
        self.assertEqual(
            estado(cpu=50, ram=50, p95=100, errores=0.01), ESTABLE
        )
        self.assertEqual(estado(cpu=70, ram=50, p95=100, errores=0.01), CARGADO)
        self.assertEqual(estado(cpu=50, ram=75, p95=100, errores=0.01), CARGADO)
        self.assertEqual(estado(cpu=50, ram=50, p95=300, errores=0.01), CARGADO)
        self.assertEqual(estado(cpu=50, ram=50, p95=100, errores=0.1), CARGADO)

        self.assertEqual(estado(cpu=90, ram=50, p95=100, errores=0.01), CRITICO)
        self.assertEqual(estado(cpu=50, ram=90, p95=100, errores=0.01), CRITICO)
        self.assertEqual(estado(cpu=50, ram=50, p95=1000, errores=0.01), CRITICO)
        self.assertEqual(estado(cpu=50, ram=50, p95=100, errores=1.0), CRITICO)
        self.assertEqual(estado(cpu=95, ram=50, p95=100, errores=0.01), CRITICO)

        # Los valores None se ignoran.
        self.assertEqual(estado(cpu=None, ram=None, p95=None, errores=None), ESTABLE)
        self.assertEqual(estado(cpu=80, ram=None, p95=None, errores=None), CARGADO)
        self.assertEqual(estado(cpu=None, ram=95, p95=None, errores=None), CRITICO)

    def test_resumen_sin_datos_devuelve_ceros(self):
        s = self.cont.resumen(ahora=1_700_000_000.0)
        self.assertEqual(s["solicitudes_hora"], 0)
        self.assertEqual(s["errores_hora"], 0)
        self.assertEqual(s["rechazos_hora"], 0)
        self.assertEqual(s["porcentaje_errores"], 0.0)
        self.assertEqual(s["ms_medio"], 0.0)
        self.assertEqual(s["ms_p95"], 0.0)
        self.assertEqual(s["por_segundo"], 0.0)
        self.assertEqual(len(s["minutos"]), 60)

    def test_las_horas_viejas_no_cuentan(self):
        base = 1_700_000_000.0
        self.cont.registrar(ahora=base, tiempo_ms=9000.0, status=500)
        self.cont.registrar(ahora=base + 3 * 3600, tiempo_ms=10.0, status=200)
        s = self.cont.resumen(ahora=base + 3 * 3600)
        self.assertEqual((s["solicitudes_hora"], s["errores_hora"], s["ms_p95"]), (1, 0, 10.0))
        self.assertEqual(s["minutos"][-1], 1)

    def test_el_panel_lee_lo_que_cuenta_el_middleware(self):
        antes = resumen()["solicitudes_hora"]
        RendimientoMiddleware(lambda request: _RespuestaFalsa(200))(_PeticionFalsa())
        self.assertEqual(resumen()["solicitudes_hora"], antes + 1)
        self.assertEqual(resumen(), CONTADOR.resumen())
