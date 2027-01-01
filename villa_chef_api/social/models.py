from django.conf import settings
from django.db import models


class SocialProfile(models.Model):
    """Perfil social 1:1 con el usuario; se crea la primera vez que hace falta."""

    user = models.OneToOneField(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='social_profile',
    )
    code = models.CharField(max_length=8, unique=True)
    name = models.CharField(max_length=24, blank=True, default='')
    character_id = models.CharField(max_length=64, blank=True, default='')
    accept_requests = models.BooleanField(default=True)
    created_at = models.DateTimeField(auto_now_add=True)
    updated_at = models.DateTimeField(auto_now=True)

    class Meta:
        verbose_name = 'perfil social'
        verbose_name_plural = 'perfiles sociales'

    def __str__(self):
        return f'{self.name or self.code} ({self.user_id})'


class Friendship(models.Model):
    """Amistad mutua: una fila por pareja con user_low < user_high."""

    user_low = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='friendships_low',
    )
    user_high = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='friendships_high',
    )
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        constraints = [
            models.UniqueConstraint(
                fields=['user_low', 'user_high'],
                name='social_unique_friendship',
            ),
        ]
        verbose_name = 'amistad'
        verbose_name_plural = 'amistades'

    def __str__(self):
        return f'{self.user_low_id} <-> {self.user_high_id}'


class FriendRequest(models.Model):
    """Solicitud de amistad dirigida."""

    from_user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='sent_friend_requests',
    )
    to_user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='received_friend_requests',
    )
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        constraints = [
            models.UniqueConstraint(
                fields=['from_user', 'to_user'],
                name='social_unique_friend_request',
            ),
        ]
        verbose_name = 'solicitud de amistad'
        verbose_name_plural = 'solicitudes de amistad'

    def __str__(self):
        return f'{self.from_user_id} -> {self.to_user_id}'


class Block(models.Model):
    """Bloqueo de un usuario hacia otro."""

    blocker = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='blocks_made',
    )
    blocked = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='blocks_received',
    )
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        constraints = [
            models.UniqueConstraint(
                fields=['blocker', 'blocked'],
                name='social_unique_block',
            ),
        ]
        verbose_name = 'bloqueo'
        verbose_name_plural = 'bloqueos'

    def __str__(self):
        return f'{self.blocker_id} bloquea a {self.blocked_id}'


class Message(models.Model):
    """Mensaje privado entre amigos."""

    from_user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='messages_sent',
    )
    to_user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='messages_received',
    )
    text = models.TextField(max_length=500)
    client_id = models.CharField(max_length=64)
    created_at = models.DateTimeField(auto_now_add=True)
    read_at = models.DateTimeField(null=True, blank=True)

    class Meta:
        constraints = [
            models.UniqueConstraint(
                fields=['from_user', 'client_id'],
                name='social_unique_message_client_id',
            ),
        ]
        indexes = [
            models.Index(
                fields=['from_user', 'to_user', '-id'],
                name='social_msg_conv_idx',
            ),
            models.Index(
                fields=['to_user', 'from_user', 'read_at'],
                name='social_msg_unread_idx',
            ),
        ]
        verbose_name = 'mensaje'
        verbose_name_plural = 'mensajes'

    def __str__(self):
        return f'{self.from_user_id} -> {self.to_user_id} ({self.pk})'


class Report(models.Model):
    """Reporte de abuso para moderación."""

    REASON_CHOICES = [
        ('spam', 'Spam'),
        ('insultos', 'Insultos'),
        ('acoso', 'Acoso'),
        ('nombre', 'Nombre inapropiado'),
        ('otro', 'Otro'),
    ]

    reporter = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='reports_made',
    )
    reported = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='reports_received',
    )
    reason = models.CharField(max_length=16, choices=REASON_CHOICES)
    message = models.ForeignKey(
        Message,
        on_delete=models.SET_NULL,
        null=True,
        blank=True,
        related_name='reports',
    )
    message_text = models.TextField(blank=True, default='')
    text = models.TextField(max_length=500, blank=True, default='')
    created_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        ordering = ['-created_at', '-id']
        verbose_name = 'reporte'
        verbose_name_plural = 'reportes'

    def __str__(self):
        return f'Reporte {self.pk}: {self.reason} ({self.reporter_id} -> {self.reported_id})'


class Encuentro(models.Model):
    """Dos cuentas que compartieron sala por internet: una fila por pareja, con la última vez."""

    user_low = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='encounters_low',
    )
    user_high = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='encounters_high',
    )
    mode = models.CharField(max_length=16)
    last_at = models.DateTimeField(db_index=True)

    class Meta:
        constraints = [
            models.UniqueConstraint(
                fields=['user_low', 'user_high'],
                name='social_unique_encounter',
            ),
        ]
        verbose_name = 'encuentro'
        verbose_name_plural = 'encuentros'

    def __str__(self):
        return f'{self.user_low_id} <-> {self.user_high_id} ({self.mode})'


class Transferencia(models.Model):
    """Transferencia de plata del juego entre dos amigos, con cobro único.

    ``client_id`` lo genera el teléfono al confirmar el envío: repetir el envío
    con el mismo ``client_id`` devuelve esta misma fila y nunca descuenta dos
    veces. Estados: ``pendiente`` (creada, sin cobrar), ``recibida`` (cobrada
    una sola vez) y ``devuelta`` (nadie la cobró en 7 días: vuelve al que envió).
    La plata del juego nunca se compra con dinero real: no hay ningún precio ni
    pago externo asociado a esta fila.
    """

    ESTADO_CHOICES = [
        ('pendiente', 'Pendiente'),
        ('recibida', 'Recibida'),
        ('devuelta', 'Devuelta'),
    ]

    from_user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='transfers_sent',
    )
    to_user = models.ForeignKey(
        settings.AUTH_USER_MODEL,
        on_delete=models.CASCADE,
        related_name='transfers_received',
    )
    amount = models.PositiveIntegerField()
    client_id = models.CharField(max_length=64)
    estado = models.CharField(max_length=16, choices=ESTADO_CHOICES, default='pendiente')
    created_at = models.DateTimeField(auto_now_add=True)
    resolved_at = models.DateTimeField(null=True, blank=True)

    class Meta:
        ordering = ['-created_at', '-id']
        constraints = [
            models.UniqueConstraint(
                fields=['from_user', 'client_id'],
                name='social_unique_transfer_client_id',
            ),
        ]
        indexes = [
            models.Index(
                fields=['from_user', '-created_at'],
                name='social_transfer_sent_idx',
            ),
            models.Index(
                fields=['to_user', 'estado', '-id'],
                name='social_transfer_inbox_idx',
            ),
        ]
        verbose_name = 'transferencia'
        verbose_name_plural = 'transferencias'

    def __str__(self):
        return f'{self.from_user_id} -> {self.to_user_id} ({self.amount}, {self.estado})'
