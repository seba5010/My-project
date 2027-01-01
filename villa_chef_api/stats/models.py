"""Modelos de estadísticas acumuladas y actividad diaria por jugador."""

from django.conf import settings
from django.db import models


class PlayerStats(models.Model):
    """Últimos totales reportados por un jugador (una fila por usuario)."""

    user = models.OneToOneField(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='stats',
    )
    play_seconds = models.PositiveBigIntegerField(default=0)
    money_earned = models.PositiveBigIntegerField(default=0)
    money_spent = models.PositiveBigIntegerField(default=0)
    money_now = models.PositiveBigIntegerField(default=0)
    level = models.PositiveIntegerField(default=1)
    xp = models.PositiveBigIntegerField(default=0)
    day = models.PositiveIntegerField(default=1)
    customers_served = models.PositiveIntegerField(default=0)
    dishes_cooked = models.PositiveIntegerField(default=0)
    vs_cpu_wins = models.PositiveIntegerField(default=0)
    vs_cpu_losses = models.PositiveIntegerField(default=0)
    vs_cpu_draws = models.PositiveIntegerField(default=0)
    character_id = models.CharField(max_length=64, blank=True, default='')
    helper_character_id = models.CharField(max_length=64, blank=True, default='')
    chef_outfit = models.CharField(max_length=16, blank=True, default='')
    client_version = models.CharField(max_length=32, blank=True, default='')
    platform = models.CharField(max_length=32, blank=True, default='')
    last_session_id = models.CharField(max_length=128, blank=True, default='')
    last_report_at = models.DateTimeField(null=True, blank=True, db_index=True)
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        verbose_name = 'estadística de jugador'
        verbose_name_plural = 'estadísticas de jugadores'

    def __str__(self):
        return f'Stats usuario {self.user_id} (nivel {self.level})'


class DailyActivity(models.Model):
    """Actividad acumulada de un jugador en un día calendario (hora de Chile)."""

    user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='daily_activities',
    )
    date = models.DateField(db_index=True)
    play_seconds = models.PositiveBigIntegerField(default=0)
    money_earned = models.PositiveBigIntegerField(default=0)
    money_spent = models.PositiveBigIntegerField(default=0)
    sessions = models.PositiveIntegerField(default=0)

    class Meta:
        ordering = ['-date', '-id']
        constraints = [
            models.UniqueConstraint(fields=['user', 'date'], name='stats_actividad_unica_por_dia'),
        ]
        verbose_name = 'actividad diaria'
        verbose_name_plural = 'actividades diarias'

    def __str__(self):
        return f'Usuario {self.user_id} @ {self.date}'
