"""Modelos de telemetría: eventos de juego y reportes de errores agrupados."""

import hashlib

from django.conf import settings
from django.db import models
from django.utils import timezone


def compute_fingerprint(message, stack=''):
    """Huella estable de un error a partir de su mensaje y las 3 primeras líneas del stack.

    Se normaliza el mensaje (espacios colapsados, máximo 2000 caracteres) y se
    ignoran las líneas vacías del stack, de modo que variaciones cosméticas en
    el resto del stack no generen grupos nuevos.
    """
    normalized_message = ' '.join((message or '').strip().split())[:2000]
    stack_lines = [
        line.strip()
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

    class Meta:
        ordering = ('-count', '-last_seen')

    def __str__(self):
        return '[{}x] {}'.format(self.count, self.message[:80])
