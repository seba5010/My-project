"""Modelos del app de progreso de Villa del Chef.

- ``Progress``: registro de progreso (nivel, XP, reputación, día y personaje)
  de un usuario en un momento dado. Múltiples registros por usuario forman el
  historial de niveles; el registro más reciente por usuario es el estado
  actual usado en los tableros públicos.
"""

from django.conf import settings
from django.db import models


class Progress(models.Model):
    """Instantánea de progreso de un usuario (historial de niveles).

    Cada vez que el jugador sube de nivel o se guarda una partida se crea un
    registro. El registro con ``reached_at`` más reciente por usuario es el
    estado actual.
    """

    user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='progress_records',
        verbose_name='usuario',
    )
    level = models.PositiveIntegerField(default=1, verbose_name='nivel')
    xp = models.PositiveIntegerField(default=0, verbose_name='experiencia')
    reputation = models.PositiveIntegerField(default=0, verbose_name='reputación')
    day = models.PositiveIntegerField(default=1, verbose_name='día')
    character_id = models.CharField(
        max_length=64, blank=True, default='', verbose_name='personaje'
    )
    reached_at = models.DateTimeField(verbose_name='alcanzado en')

    class Meta:
        ordering = ['-reached_at', '-id']
        indexes = [
            models.Index(fields=['user', '-reached_at']),
            models.Index(fields=['-level', '-reputation', '-reached_at']),
            models.Index(fields=['-reputation', '-level', '-reached_at']),
        ]
        verbose_name = 'progreso'
        verbose_name_plural = 'progresos'

    def __str__(self):
        return '{} - nivel {} (día {})'.format(self.user_id, self.level, self.day)

    @classmethod
    def latest_per_user(cls):
        """Devuelve el registro más reciente de cada usuario (estado actual)."""
        latest = cls.objects.filter(user=models.OuterRef('user')).order_by('-reached_at', '-id')
        return cls.objects.filter(id=models.Subquery(latest.values('id')[:1]))
