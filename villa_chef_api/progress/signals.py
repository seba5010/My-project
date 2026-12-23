"""Señales del app de progreso.

Dispara una actualización WebSocket al grupo ``ranking`` cada vez que se
guarda un registro de :model:`progress.Progress`.
"""

from django.db.models.signals import post_save
from django.dispatch import receiver

from .consumers import broadcast_ranking_update
from .models import Progress


@receiver(post_save, sender=Progress)
def notify_progress_saved(sender, instance, **kwargs):  # noqa: ARG001
    broadcast_ranking_update()
