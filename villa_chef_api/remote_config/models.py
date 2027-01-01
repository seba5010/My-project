from django.db import models


class RemoteConfig(models.Model):
    """Configuración remota de una sola fila (singleton), editable desde el admin."""
    vs_mode_enabled = models.BooleanField(
        default=True, help_text='Habilita el modo Chef vs Chef'
    )
    ciudad_en_linea = models.BooleanField(default=True)
    ciudad_activa = models.BooleanField(
        default=True, help_text='Habilita la ciudad'
    )
    maintenance_message = models.CharField(
        max_length=255, default='', blank=True,
        help_text='Mensaje de mantenimiento mostrado al cliente',
    )
    min_client_version = models.CharField(
        max_length=32, default='0.1.0',
        help_text='Versión mínima del cliente',
    )
    updated_at = models.DateTimeField(auto_now=True)

    class Meta:
        verbose_name = 'configuración remota'
        verbose_name_plural = 'configuración remota'

    def save(self, *args, **kwargs):
        self.pk = 1  # Fuerza una única fila de configuración
        super().save(*args, **kwargs)

    def delete(self, *args, **kwargs):
        # Evita borrar la única fila de configuración
        pass

    @classmethod
    def load(cls):
        obj, _ = cls.objects.get_or_create(pk=1)
        return obj

    def __str__(self):
        return 'Configuración remota'
