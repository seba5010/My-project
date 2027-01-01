"""Modelos de telemetría: eventos de juego y reportes de errores agrupados."""

import hashlib
import re

from django.conf import settings
from django.db import models
from django.utils import timezone


# Lo que cambia de una vez a otra sin ser otro error: direcciones, ids y números.
_VARIABLES = re.compile(
    r'0x[0-9a-f]+'
    r'|[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}'
    r'|\b(?=[a-f]*[0-9])[0-9a-f]{8,}\b'
    r'|[0-9]+',
    re.IGNORECASE,
)


def _estable(texto):
    return _VARIABLES.sub('#', ' '.join((texto or '').split()))


def compute_fingerprint(message, stack=''):
    """Huella estable de un error a partir de su mensaje y las 3 primeras líneas del stack.

    Se normaliza el mensaje (espacios colapsados, máximo 2000 caracteres) y se
    ignoran las líneas vacías del stack, de modo que variaciones cosméticas en
    el resto del stack no generen grupos nuevos.
    """
    normalized_message = _estable(message)[:2000]
    stack_lines = [
        _estable(line)
        for line in (stack or '').splitlines()
        if line.strip()
    ][:3]
    raw = normalized_message + '\n' + '\n'.join(stack_lines)
    return hashlib.sha256(raw.encode('utf-8')).hexdigest()


class TelemetryEvent(models.Model):
    """Un evento de telemetría enviado por el cliente (lote de hasta 100)."""

    user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        null=True,
        blank=True,
        on_delete=models.SET_NULL,
        related_name='telemetry_events',
    )
    name = models.CharField(max_length=128, db_index=True)
    ts = models.DateTimeField(db_index=True)
    props = models.JSONField(default=dict, blank=True)
    session_id = models.CharField(max_length=128, db_index=True)
    client_version = models.CharField(max_length=32, blank=True, default='')
    platform = models.CharField(max_length=32, blank=True, default='')
    received_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        ordering = ('-ts', '-id')

    def __str__(self):
        return '{} @ {}'.format(self.name, self.ts.isoformat())


class ErrorReport(models.Model):
    """Error agrupado por huella: ``count`` acumula reportes repetidos."""

    NUEVO = 'nuevo'
    REVISANDO = 'revisando'
    ARREGLADO = 'arreglado'
    IGNORADO = 'ignorado'
    ESTADOS = (
        (NUEVO, 'Nuevo'),
        (REVISANDO, 'Revisando'),
        (ARREGLADO, 'Arreglado'),
        (IGNORADO, 'Ignorado'),
    )
    ABIERTOS = (NUEVO, REVISANDO)

    user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        null=True,
        blank=True,
        on_delete=models.SET_NULL,
        related_name='error_reports',
    )
    fingerprint = models.CharField(max_length=64, unique=True, db_index=True)
    message = models.TextField()
    stack = models.TextField(blank=True, default='')
    scene = models.CharField(max_length=128, blank=True, default='')
    client_version = models.CharField(max_length=32, blank=True, default='')
    platform = models.CharField(max_length=32, blank=True, default='')
    device_model = models.CharField(max_length=128, blank=True, default='')
    ts = models.DateTimeField(null=True, blank=True)
    count = models.PositiveIntegerField(default=1)
    first_seen = models.DateTimeField(default=timezone.now)
    last_seen = models.DateTimeField(default=timezone.now)
    estado = models.CharField(max_length=16, choices=ESTADOS, default=NUEVO, db_index=True)
    nota = models.TextField(blank=True, default='')
    version_arreglado = models.CharField(max_length=32, blank=True, default='')
    volvio = models.BooleanField(default=False)
    equipos = models.PositiveIntegerField(default=0)

    class Meta:
        ordering = ('-count', '-last_seen')

    def __str__(self):
        return '[{}x] {}'.format(self.count, self.message[:80])


class ErrorDevice(models.Model):
    """Instalaciones distintas que vieron un error. Solo se guarda el hash del id al azar."""

    report = models.ForeignKey(ErrorReport, on_delete=models.CASCADE, related_name='devices')
    install_hash = models.CharField(max_length=64)

    class Meta:
        constraints = [
            models.UniqueConstraint(fields=('report', 'install_hash'), name='error_equipo_unico'),
        ]


class ErrorOccurrence(models.Model):
    """Una aparición de un error. Se guardan las últimas 20 por grupo, a lo más 90 días."""

    report = models.ForeignKey(ErrorReport, on_delete=models.CASCADE, related_name='occurrences')
    created_at = models.DateTimeField(default=timezone.now, db_index=True)
    previous_log = models.TextField(blank=True, default='')
    device_model = models.CharField(max_length=128, blank=True, default='')
    os = models.CharField(max_length=128, blank=True, default='')
    ram_mb = models.PositiveIntegerField(null=True, blank=True)
    memory_mb = models.PositiveIntegerField(null=True, blank=True)
    resolution = models.CharField(max_length=32, blank=True, default='')
    session_minutes = models.PositiveIntegerField(null=True, blank=True)
    game_day = models.PositiveIntegerField(null=True, blank=True)
    level = models.PositiveIntegerField(null=True, blank=True)
    scene = models.CharField(max_length=128, blank=True, default='')
    client_version = models.CharField(max_length=32, blank=True, default='')
    platform = models.CharField(max_length=32, blank=True, default='')
    count = models.PositiveIntegerField(default=1)

    class Meta:
        ordering = ('-created_at', '-id')


def _normalizar_texto_musica(texto, max_len):
    """Normaliza texto musical para agrupar sin guardar basura ni datos raros."""
    limpio = ' '.join((texto or '').split()).strip().lower()
    return limpio[:max_len]


class MusicaEscuchada(models.Model):
    """Conteo agregado de música escuchada por jugadores (solo referencia).

    No guarda archivos, rutas, cuentas ni identificadores de usuario.
    """

    title = models.CharField(max_length=200)
    artist = models.CharField(max_length=200, blank=True, default='')
    genre = models.CharField(max_length=80, blank=True, default='')
    title_norm = models.CharField(max_length=200, db_index=True)
    artist_norm = models.CharField(max_length=200, blank=True, default='', db_index=True)
    genre_norm = models.CharField(max_length=80, blank=True, default='', db_index=True)
    escuchas = models.PositiveIntegerField(default=1)
    first_seen = models.DateTimeField(default=timezone.now)
    last_seen = models.DateTimeField(default=timezone.now, db_index=True)

    class Meta:
        ordering = ('-escuchas', '-last_seen')
        constraints = [
            models.UniqueConstraint(
                fields=('title_norm', 'artist_norm', 'genre_norm'),
                name='musica_escuchada_unica',
            ),
        ]

    def save(self, *args, **kwargs):
        self.title = ' '.join((self.title or '').split()).strip()[:200]
        self.artist = ' '.join((self.artist or '').split()).strip()[:200]
        self.genre = ' '.join((self.genre or '').split()).strip()[:80]
        self.title_norm = _normalizar_texto_musica(self.title, 200)
        self.artist_norm = _normalizar_texto_musica(self.artist, 200)
        self.genre_norm = _normalizar_texto_musica(self.genre, 80)
        super().save(*args, **kwargs)

    def __str__(self):
        artista = self.artist or 'Artista desconocido'
        return '{} - {} ({}x)'.format(self.title, artista, self.escuchas)
