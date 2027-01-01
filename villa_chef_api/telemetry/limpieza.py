"""Borrado de apariciones antiguas (los grupos de error se conservan)."""

from datetime import timedelta

from django.utils import timezone

from .models import ErrorOccurrence

DIAS_APARICIONES = 90


def limpiar_apariciones(ahora=None):
    limite = (ahora or timezone.now()) - timedelta(days=DIAS_APARICIONES)
    borradas, _ = ErrorOccurrence.objects.filter(created_at__lt=limite).delete()
    return borradas
