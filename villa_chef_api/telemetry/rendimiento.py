"""Middleware de Django que cuenta, en memoria y por minuto, solicitudes,
respuestas 5xx, respuestas 429 y tiempos de respuesta en milisegundos.

No almacena direcciones IP, usuarios ni parametros de peticion.
"""

from __future__ import annotations

import threading
import time
from collections import deque
from typing import Callable, Optional


class _CuboMinuto:
    """Metrica agregada de un minuto."""

    __slots__ = ("minuto", "solicitudes", "errores_5xx", "rechazos_429", "tiempos")

    def __init__(self, minuto: int) -> None:
        self.minuto = minuto
        self.solicitudes = 0
        self.errores_5xx = 0
        self.rechazos_429 = 0
        self.tiempos: list[float] = []


def _percentil(valores: list[float], p: float) -> float:
    """Percentil con interpolacion lineal (sin dependencias externas)."""
    if not valores:
        return 0.0
    ordenado = sorted(valores)
    k = (len(ordenado) - 1) * (p / 100.0)
    inferior = int(k)
    superior = min(inferior + 1, len(ordenado) - 1)
    if inferior == superior:
        return float(ordenado[int(k)])
    fraccion = k - inferior
    return float(
        ordenado[inferior] * (1.0 - fraccion) + ordenado[superior] * fraccion
    )


class Contador:
    """Cuenta solicitudes, 5xx, 429 y tiempos de respuesta por minuto."""

    def __init__(self) -> None:
        self._lock = threading.Lock()
        # Maximo 60 cubos (ultimos 60 minutos). Cada cubo guarda como maximo 500 tiempos.
        self._cubos: deque[_CuboMinuto] = deque(maxlen=60)

    def _minuto(self, ahora: Optional[float] = None) -> int:
        momento = time.time() if ahora is None else float(ahora)
        return int(momento) // 60 * 60

    def _cubo_para(self, ahora: Optional[float] = None) -> _CuboMinuto:
        minuto = self._minuto(ahora)
        if self._cubos and self._cubos[-1].minuto == minuto:
            return self._cubos[-1]
        cubo = _CuboMinuto(minuto)
        self._cubos.append(cubo)
        return cubo

    def registrar(
        self,
        ahora: Optional[float] = None,
        tiempo_ms: Optional[float] = None,
        status: Optional[int] = None,
        excepcion: bool = False,
    ) -> None:
        """Registra una medicion. Cualquier falla del contador se ignora."""
        try:
            with self._lock:
                cubo = self._cubo_para(ahora)
                cubo.solicitudes += 1
                if excepcion or (status is not None and 500 <= status < 600):
                    cubo.errores_5xx += 1
                if status == 429:
                    cubo.rechazos_429 += 1
                if (
                    tiempo_ms is not None
                    and not excepcion
                    and len(cubo.tiempos) < 500
                ):
                    cubo.tiempos.append(float(tiempo_ms))
        except Exception:
            pass

    def resumen(self, ahora: Optional[float] = None) -> dict:
        try:
            with self._lock:
                momento = time.time() if ahora is None else float(ahora)
                minuto_actual = int(momento) // 60 * 60
                # Con poco uso quedan cubos de horas pasadas: solo cuentan los ultimos 60 minutos.
                cubos = [c for c in self._cubos if minuto_actual - 59 * 60 <= c.minuto <= minuto_actual]

            por_segundo = 0.0
            minuto_completo = minuto_actual - 60
            for cubo in cubos:
                if cubo.minuto == minuto_completo:
                    por_segundo = cubo.solicitudes / 60.0
                    break

            solicitudes_hora = 0
            errores_hora = 0
            rechazos_hora = 0
            todos_tiempos: list[float] = []
            solicitudes_por_minuto: dict[int, int] = {}
            for cubo in cubos:
                solicitudes_hora += cubo.solicitudes
                errores_hora += cubo.errores_5xx
                rechazos_hora += cubo.rechazos_429
                todos_tiempos.extend(cubo.tiempos)
                solicitudes_por_minuto[cubo.minuto] = cubo.solicitudes

            if todos_tiempos:
                ms_medio = sum(todos_tiempos) / len(todos_tiempos)
                ms_p95 = _percentil(todos_tiempos, 95)
            else:
                ms_medio = 0.0
                ms_p95 = 0.0

            porcentaje_errores = (
                errores_hora / solicitudes_hora * 100.0 if solicitudes_hora else 0.0
            )

            minutos = [
                solicitudes_por_minuto.get(minuto_actual - (59 - i) * 60, 0) for i in range(60)
            ]

            return {
                "por_segundo": por_segundo,
                "ms_medio": ms_medio,
                "ms_p95": ms_p95,
                "errores_hora": errores_hora,
                "rechazos_hora": rechazos_hora,
                "solicitudes_hora": solicitudes_hora,
                "porcentaje_errores": porcentaje_errores,
                "minutos": minutos,
            }
        except Exception:
            return {
                "por_segundo": 0.0,
                "ms_medio": 0.0,
                "ms_p95": 0.0,
                "errores_hora": 0,
                "rechazos_hora": 0,
                "solicitudes_hora": 0,
                "porcentaje_errores": 0.0,
                "minutos": [0] * 60,
            }


ESTABLE = "ESTABLE"
CARGADO = "CARGADO"
CRITICO = "CRITICO"


def estado(cpu=None, ram=None, p95=None, errores=None):
    """Devuelve ESTABLE, CARGADO o CRITICO segun umbrales.

    Umbrales (carga / critico): CPU 70/90, RAM 75/90, p95 300/1000 ms,
    errores 0.1/1.0. Los valores None se ignoran.
    """
    nivel = 0
    umbrales = (
        (cpu, 70.0, 90.0),
        (ram, 75.0, 90.0),
        (p95, 300.0, 1000.0),
        (errores, 0.1, 1.0),
    )
    for valor, bajo, alto in umbrales:
        if valor is None:
            continue
        try:
            v = float(valor)
        except (TypeError, ValueError):
            continue
        if v >= alto:
            nivel = max(nivel, 2)
        elif v >= bajo:
            nivel = max(nivel, 1)
    if nivel >= 2:
        return CRITICO
    if nivel >= 1:
        return CARGADO
    return ESTABLE


# Un solo contador por proceso: lo llena el middleware y lo lee el panel.
CONTADOR = Contador()


class RendimientoMiddleware:
    """Mide cada solicitud y la anota en el contador compartido."""

    def __init__(self, get_response: Callable, contador: Optional[Contador] = None) -> None:
        self.get_response = get_response
        self.contador = contador or CONTADOR

    def registrar(
        self,
        ahora: Optional[float] = None,
        tiempo_ms: Optional[float] = None,
        status: Optional[int] = None,
        excepcion: bool = False,
    ) -> None:
        self.contador.registrar(
            ahora=ahora, tiempo_ms=tiempo_ms, status=status, excepcion=excepcion
        )

    def resumen(self, ahora: Optional[float] = None) -> dict:
        return self.contador.resumen(ahora)

    @property
    def _cubos(self):
        return self.contador._cubos

    def __call__(self, request):
        t0 = time.perf_counter()
        try:
            response = self.get_response(request)
        except Exception:
            # Vista lanza excepcion: se cuenta como 5xx y se vuelve a lanzar.
            self.contador.registrar(excepcion=True)
            raise
        self.contador.registrar(
            tiempo_ms=(time.perf_counter() - t0) * 1000.0,
            status=getattr(response, "status_code", 0),
        )
        return response


def resumen(ahora=None):
    return CONTADOR.resumen(ahora)


__all__ = [
    "Contador",
    "CONTADOR",
    "RendimientoMiddleware",
    "resumen",
    "estado",
    "ESTABLE",
    "CARGADO",
    "CRITICO",
]
