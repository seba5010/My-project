from django.conf import settings
from django.db import models


class SaveRevision(models.Model):
    """Una revisión completa de la partida de un usuario en la nube.

    El JSON de la partida se guarda tal cual (bytes originales, sin re-serializar),
    con un límite de 2 MB. El servidor conserva solo las últimas 5 revisiones
    por usuario (contrato PLAN_BACKEND_DJANGO.md secciones 4 y 5).
    """

    MAX_SAVE_BYTES = 2 * 1024 * 1024  # 2 MB exactos, límite del contrato.
    MAX_KEPT_REVISIONS = 5

    user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='save_revisions',
    )
    revision = models.PositiveIntegerField()
    save_version = models.IntegerField()
    level = models.IntegerField()
    day = models.IntegerField()
    # Se conserva tal cual lo envió el cliente (texto, número o null).
    client_updated_at = models.JSONField(null=True, blank=True)
    data = models.BinaryField()
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        ordering = ['-revision']
        constraints = [
            models.UniqueConstraint(
                fields=['user', 'revision'],
                name='saves_unique_user_revision',
            ),
        ]

    @property
    def size_bytes(self) -> int:
        """Tamaño en bytes del JSON guardado (campo `size` de los metadatos)."""
        return len(self.data)

    @classmethod
    def latest_for(cls, user) -> 'SaveRevision | None':
        return cls.objects.filter(user=user).order_by('-revision').first()

    @classmethod
    def latest_revision_number(cls, user) -> int:
        """Número de la última revisión; 0 si el usuario aún no tiene guardado."""
        last = (
            cls.objects.filter(user=user)
            .order_by('-revision')
            .values_list('revision', flat=True)
            .first()
        )
        return last or 0

    @classmethod
    def prune_old(cls, user) -> None:
        """Conserva solo las últimas MAX_KEPT_REVISIONS revisiones del usuario."""
        keep = list(
            cls.objects.filter(user=user)
            .order_by('-revision')
            .values_list('pk', flat=True)[: cls.MAX_KEPT_REVISIONS]
        )
        cls.objects.filter(user=user).exclude(pk__in=keep).delete()

    def __str__(self) -> str:
        return f'user#{self.user_id} — revisión {self.revision}'
