from django.contrib.auth.models import User
from django.db import models


class Player(models.Model):
    """Perfil de jugador 1:1 con el usuario de Django (settings.AUTH_USER_MODEL)."""
    user = models.OneToOneField(User, on_delete=models.CASCADE, related_name='player')
    google_sub = models.CharField(max_length=255, null=True, blank=True, unique=True)
    display_name = models.CharField(max_length=24, blank=True, default='')
    created_at = models.DateTimeField(auto_now_add=True)
    last_seen_at = models.DateTimeField(auto_now=True)

    def __str__(self):
        return self.display_name or f'Player#{self.pk}'


class Device(models.Model):
    player = models.ForeignKey(Player, on_delete=models.CASCADE, related_name='devices')
    device_id = models.CharField(max_length=255)
    platform = models.CharField(max_length=64, blank=True, default='')
    app_version = models.CharField(max_length=64, blank=True, default='')
    last_seen_at = models.DateTimeField(auto_now=True)

    class Meta:
        unique_together = (('player', 'device_id'),)

    def __str__(self):
        return f'Device#{self.pk}'
