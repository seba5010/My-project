from django.conf import settings
from django.db import models


class Match(models.Model):
    """Chef VS Chef terminado por internet, con el mismo resultado en los dos equipos."""

    MODOS = [
        ('completo', 'Completo'),
        ('conecta3', 'Conecta 3'),
        ('pelea', 'Pelea'),
    ]

    ended_at = models.DateTimeField(auto_now_add=True, db_index=True)
    fight = models.BooleanField(default=False, help_text='Empataron y se decidió a puños')
    mode = models.CharField(max_length=16, choices=MODOS, default='completo')

    class Meta:
        ordering = ['-ended_at', '-id']
        verbose_name = 'partida'
        verbose_name_plural = 'partidas'

    def __str__(self):
        return f'Partida {self.pk}'


class MatchPlayer(models.Model):
    match = models.ForeignKey(Match, on_delete=models.CASCADE, related_name='players')
    user = models.ForeignKey(settings.AUTH_USER_MODEL, on_delete=models.CASCADE, related_name='match_results')
    sales = models.PositiveIntegerField()
    won = models.BooleanField()
    draw = models.BooleanField(default=False)

    class Meta:
        constraints = [models.UniqueConstraint(fields=['match', 'user'], name='un_resultado_por_chef')]
        verbose_name = 'resultado'
        verbose_name_plural = 'resultados'

    def __str__(self):
        estado = 'empató' if self.draw else ('ganó' if self.won else 'perdió')
        return f'{self.user_id}: {estado} con {self.sales}'


def record_for(user_id, mode=None):
    """Partidas ganadas, perdidas y empatadas de un jugador."""
    qs = MatchPlayer.objects.filter(user_id=user_id)
    if mode is not None:
        qs = qs.filter(match__mode=mode)
    return qs.aggregate(
        wins=models.Count('id', filter=models.Q(won=True)),
        losses=models.Count('id', filter=models.Q(won=False, draw=False)),
        draws=models.Count('id', filter=models.Q(draw=True)),
    )
