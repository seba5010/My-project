from django.db import models


class Descarga(models.Model):
    """Archivo descargable por plataforma (PC, Android, iPhone)."""

    PLATAFORMA_PC = 'pc'
    PLATAFORMA_ANDROID = 'android'
    PLATAFORMA_IPHONE = 'iphone'
    PLATAFORMAS = [
        (PLATAFORMA_PC, 'PC'),
        (PLATAFORMA_ANDROID, 'Android'),
        (PLATAFORMA_IPHONE, 'iPhone'),
    ]

    plataforma = models.CharField(max_length=20, choices=PLATAFORMAS, unique=True)
    version = models.CharField(max_length=40, blank=True, default='')
    archivo = models.FileField(upload_to='descargas/', blank=True, null=True)
    tamano_bytes = models.PositiveBigIntegerField(default=0)
    actualizado_en = models.DateTimeField(null=True, blank=True)

    class Meta:
        verbose_name = 'descarga'
        verbose_name_plural = 'descargas'

    def __str__(self):
        return f'{self.get_plataforma_display()} {self.version}'.strip()

    @property
    def disponible(self):
        return bool(self.archivo and self.archivo.name)

    @property
    def nombre_archivo(self):
        if not self.archivo:
            return ''
        return self.archivo.name.rsplit('/', 1)[-1]

