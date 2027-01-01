"""Contenido que el dueño publica sin sacar otra versión del juego (solo datos e imágenes)."""

from django.conf import settings
from django.core.validators import RegexValidator
from django.db import models
from django.db.models import F
from django.utils import timezone

validar_codigo = RegexValidator(
    r'\A[a-z0-9-]{3,40}\Z',
    'Usa de 3 a 40 caracteres: letras minúsculas sin tilde, números y guion.',
)
validar_version = RegexValidator(
    r'\A[0-9]{1,5}(\.[0-9]{1,5}){0,3}\Z',
    'Escribe la versión con números y puntos, por ejemplo 1.2.0.',
)


class Contenido(models.Model):
    BORRADOR = 'borrador'
    PUBLICADO = 'publicado'
    RETIRADO = 'retirado'
    ESTADOS = [(BORRADOR, 'Borrador'), (PUBLICADO, 'Publicado'), (RETIRADO, 'Retirado')]

    codigo = models.CharField('código', max_length=40, unique=True, validators=[validar_codigo])
    estado = models.CharField(max_length=10, choices=ESTADOS, default=BORRADOR, db_index=True)
    version_min = models.CharField(
        'desde la versión del juego', max_length=32, blank=True, default='', validators=[validar_version]
    )
    version_max = models.CharField(
        'hasta la versión del juego', max_length=32, blank=True, default='', validators=[validar_version]
    )
    creado = models.DateTimeField(auto_now_add=True)
    actualizado = models.DateTimeField(auto_now=True)

    class Meta:
        abstract = True


class Escenario(Contenido):
    tipo = 'escenario'

    nombre = models.CharField(max_length=40)
    orden = models.PositiveSmallIntegerField(default=1)
    publico = models.BooleanField('mostrar público mirando la pelea', default=True)
    dia = models.FileField(max_length=200)
    dia_sha256 = models.CharField(max_length=64)
    dia_bytes = models.PositiveIntegerField()
    noche = models.FileField(max_length=200, blank=True)
    noche_sha256 = models.CharField(max_length=64, blank=True, default='')
    noche_bytes = models.PositiveIntegerField(default=0)

    class Meta:
        ordering = ['orden', 'codigo']

    @property
    def titulo_visible(self):
        return self.nombre


class Novedad(Contenido):
    tipo = 'novedad'

    titulo = models.CharField('título', max_length=80)
    texto = models.TextField(max_length=1000)
    fijada = models.BooleanField('fijar arriba de las demás', default=False)
    desde = models.DateTimeField('se muestra desde', default=timezone.now)
    hasta = models.DateTimeField('se muestra hasta', null=True, blank=True)
    imagen = models.FileField(max_length=200, blank=True)
    imagen_sha256 = models.CharField(max_length=64, blank=True, default='')
    imagen_bytes = models.PositiveIntegerField(default=0)

    class Meta:
        ordering = ['-fijada', '-desde', 'codigo']

    @property
    def titulo_visible(self):
        return self.titulo


class RevisionContenido(models.Model):
    """Contador de una sola fila: sube cada vez que cambia lo que ve el juego."""
    numero = models.PositiveIntegerField(default=0)

    @classmethod
    def actual(cls):
        return cls.objects.filter(pk=1).values_list('numero', flat=True).first() or 0

    @classmethod
    def subir(cls):
        cls.objects.get_or_create(pk=1)
        cls.objects.filter(pk=1).update(numero=F('numero') + 1)
        return cls.actual()


class Publicacion(models.Model):
    """Historial: quién, cuándo, qué cambió y en qué revisión quedó."""
    usuario = models.ForeignKey(
        settings.AUTH_USER_MODEL, null=True, blank=True, on_delete=models.SET_NULL, related_name='+'
    )
    fecha = models.DateTimeField(auto_now_add=True)
    tipo = models.CharField(max_length=20)
    codigo = models.CharField(max_length=40, blank=True, default='')
    accion = models.CharField('qué hizo', max_length=30)
    detalle = models.TextField(blank=True, default='')
    revision = models.PositiveIntegerField()

    class Meta:
        ordering = ['-id']
        verbose_name = 'publicación'
        verbose_name_plural = 'publicaciones'
