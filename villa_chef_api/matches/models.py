from django.conf import settings
from django.db import models


class Match(models.Model):
    """Chef VS Chef terminado por internet, con el mismo resultado en los dos equipos."""

    ended_at = models.DateTimeField(auto_now_add=True, db_index=True)
    fight = models.BooleanField(default=False, help_text='Empataron y se decidió a puños')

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

    class Meta:
        constraints = [models.UniqueConstraint(fields=['match', 'user'], name='un_resultado_por_chef')]
        verbose_name = 'resultado'
        verbose_name_plural = 'resultados'

    def __str__(self):
        return f'{self.user_id}: {"ganó" if self.won else "perdió"} con {self.sales}'


def record_for(user_id):
    """Partidas ganadas y perdidas de un jugador."""
    return MatchPlayer.objects.filter(user_id=user_id).aggregate(
        wins=models.Count('id', filter=models.Q(won=True)),
        losses=models.Count('id', filter=models.Q(won=False)),
    )
