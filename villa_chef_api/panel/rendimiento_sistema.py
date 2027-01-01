"""Medidas puras de rendimiento del equipo sin paquetes externos.

Aunque psutil este instalado no se usa. Ninguna funcion lanza excepcion:
ante cualquier falla devuelven None.
"""

import ctypes
import os
import platform
import shutil
import threading
import time
from datetime import datetime
from glob import glob


_CPU_LOCK = threading.Lock()
_CPU_PREVIO = None


def _muestra_cpu_windows():
    """Devuelve (tiempo_ocioso, tiempo_total) en unidades de 100 ns."""
    class FILETIME(ctypes.Structure):
        _fields_ = [
            ("dwLowDateTime", ctypes.c_ulong),
            ("dwHighDateTime", ctypes.c_ulong),
        ]

    idle = FILETIME()
    kernel = FILETIME()
    user = FILETIME()
    if ctypes.windll.kernel32.GetSystemTimes(
        ctypes.byref(idle), ctypes.byref(kernel), ctypes.byref(user)
    ) == 0:
        return None

    def a_enteros(ft):
        return (ft.dwHighDateTime << 32) | ft.dwLowDateTime

    # El tiempo de kernel de Windows incluye el tiempo ocioso.
    return a_enteros(idle), a_enteros(kernel) + a_enteros(user)


def _muestra_cpu_linux():
    """Devuelve (tiempo_ocioso, tiempo_total) en ticks de usuario."""
    try:
        with open('/proc/stat', 'r', encoding='utf-8', errors='ignore') as manejador:
            partes = manejador.readline().split()
    except OSError:
        return None
    if len(partes) < 5 or partes[0] != 'cpu':
        return None
    numeros = []
    for token in partes[1:]:
        try:
            numeros.append(int(token))
        except ValueError:
            break
    if len(numeros) < 4:
        return None
    return numeros[3], sum(numeros)


def _muestra_cpu():
    sistema = platform.system()
    if sistema == 'Windows':
        return _muestra_cpu_windows()
    if sistema == 'Linux':
        return _muestra_cpu_linux()
    return None


def _calcular_cpu(previa, actual):
    idle_pre, total_pre = previa
    idle_act, total_act = actual
    delta_total = total_act - total_pre
    delta_idle = idle_act - idle_pre
    if delta_total <= 0:
        return None
    uso = 1.0 - (delta_idle / delta_total)
    if uso < 0.0:
        uso = 0.0
    elif uso > 1.0:
        uso = 1.0
    return round(uso * 100.0, 2)


def medir_cpu():
    """Porcentaje de CPU entre 0 y 100 usando la diferencia desde la llamada anterior.

    La primera llamada espera 0.1 segundos y mide dos veces para poder calcular
    el delta. _CPU_LOCK protege la muestra anterior.
    """
    global _CPU_PREVIO
    muestra = _muestra_cpu()
    if muestra is None:
        return None
    with _CPU_LOCK:
        previa = _CPU_PREVIO
        _CPU_PREVIO = muestra
        if previa is None:
            time.sleep(0.1)
            muestra2 = _muestra_cpu()
            if muestra2 is None:
                return None
            _CPU_PREVIO = muestra2
            return _calcular_cpu(muestra, muestra2)
    return _calcular_cpu(previa, muestra)


class MEMORYSTATUSEX(ctypes.Structure):
    _fields_ = [
        ("dwLength", ctypes.c_ulong),
        ("dwMemoryLoad", ctypes.c_ulong),
        ("ullTotalPhys", ctypes.c_ulonglong),
        ("ullAvailPhys", ctypes.c_ulonglong),
        ("ullTotalPageFile", ctypes.c_ulonglong),
        ("ullAvailPageFile", ctypes.c_ulonglong),
        ("ullTotalVirtual", ctypes.c_ulonglong),
        ("ullAvailVirtual", ctypes.c_ulonglong),
        ("ullAvailExtendedVirtual", ctypes.c_ulonglong),
    ]


def _ram_windows():
    estado = MEMORYSTATUSEX()
    estado.dwLength = ctypes.sizeof(MEMORYSTATUSEX)
    if ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(estado)) == 0:
        return None
    total_mb = estado.ullTotalPhys / (1024.0 * 1024.0)
    usado_mb = (estado.ullTotalPhys - estado.ullAvailPhys) / (1024.0 * 1024.0)
    return {
        'total_mb': round(max(total_mb, 0.0), 2),
        'usado_mb': round(max(usado_mb, 0.0), 2),
        'porcentaje': float(estado.dwMemoryLoad),
    }


def _claves_enteros(ruta, claves):
    """Lee pares 'clave: valor' enteros de un archivo tipo /proc/meminfo."""
    try:
        with open(ruta, 'r', encoding='utf-8', errors='ignore') as manejador:
            lineas = manejador.readlines()
    except OSError:
        return {}
    resultado = {}
    buscadas = set(claves)
    for linea in lineas:
        if ':' not in linea:
            continue
        clave, _, resto = linea.partition(':')
        clave = clave.strip()
        if clave not in buscadas:
            continue
        try:
            resultado[clave] = int(resto.split()[0])
        except (ValueError, IndexError):
            continue
        if len(resultado) == len(buscadas):
            break
    return resultado


def _ram_linux():
    valores = _claves_enteros('/proc/meminfo', ('MemTotal', 'MemAvailable', 'MemFree', 'Buffers', 'Cached'))
    total_kb = valores.get('MemTotal')
    if not total_kb:
        return None
    disponible_kb = valores.get('MemAvailable')
    if disponible_kb is None:
        disponible_kb = (
            valores.get('MemFree', 0)
            + valores.get('Buffers', 0)
            + valores.get('Cached', 0)
        )
    total_mb = total_kb / 1024.0
    usado_mb = (total_kb - disponible_kb) / 1024.0
    if usado_mb < 0.0:
        usado_mb = 0.0
    porcentaje = round(usado_mb / total_mb * 100.0, 2) if total_mb > 0 else None
    return {
        'total_mb': round(total_mb, 2),
        'usado_mb': round(usado_mb, 2),
        'porcentaje': porcentaje,
    }


def medir_ram():
    """Devuelve {'total_mb', 'usado_mb', 'porcentaje'} o None."""
    sistema = platform.system()
    try:
        if sistema == 'Windows':
            return _ram_windows()
        if sistema == 'Linux':
            return _ram_linux()
    except Exception:
        return None
    return None


def medir_disco(ruta):
    """Devuelve {'total_gb', 'libre_gb', 'porcentaje'} con shutil.disk_usage o None."""
    try:
        uso = shutil.disk_usage(ruta)
    except Exception:
        return None
    try:
        total_gb = uso.total / (1024.0 ** 3)
        libre_gb = uso.free / (1024.0 ** 3)
        usado_gb = uso.used / (1024.0 ** 3)
        if total_gb <= 0:
            return None
        return {
            'total_gb': round(total_gb, 3),
            'libre_gb': round(libre_gb, 3),
            'porcentaje': round(usado_gb / total_gb * 100.0, 2),
        }
    except Exception:
        return None


def tamano_archivo_mb(ruta):
    """Tamano del archivo en mebibytes o None."""
    try:
        return round(os.path.getsize(ruta) / (1024.0 * 1024.0), 3)
    except OSError:
        return None


def fecha_ultimo_archivo(carpeta, patron):
    """Fecha del archivo mas nuevo que coincide con el patron o None."""
    try:
        candidatos = [
            ruta for ruta in glob(os.path.join(carpeta, patron))
            if os.path.isfile(ruta)
        ]
    except Exception:
        return None
    if not candidatos:
        return None
    try:
        mas_nuevo = max(candidatos, key=os.path.getmtime)
        return datetime.fromtimestamp(os.path.getmtime(mas_nuevo))
    except Exception:
        return None
