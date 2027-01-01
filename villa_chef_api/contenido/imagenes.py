"""Valida las imágenes que sube el dueño y las vuelve a guardar limpias, sin metadatos."""

import hashlib
import io
import warnings
from dataclasses import dataclass

from django.core.exceptions import ValidationError
from django.core.files.base import ContentFile
from django.core.files.storage import default_storage
from PIL import Image, ImageOps

MB = 1024 * 1024
MEDIDAS_ESCENARIO = (1600, 760)
PESO_ESCENARIO = 4 * MB
LADO_NOVEDAD = 1024
PESO_NOVEDAD = 2 * MB

FORMATOS = {'PNG': 'png', 'JPEG': 'jpg'}


@dataclass
class ImagenLimpia:
    datos: bytes
    extension: str

    @property
    def sha256(self):
        return hashlib.sha256(self.datos).hexdigest()


def _abrir(datos):
    # El formato sale del contenido, nunca del nombre del archivo.
    return Image.open(io.BytesIO(datos), formats=list(FORMATOS))


def limpiar_imagen(archivo, *, peso_maximo, medidas=None, lado_maximo=None):
    peso_texto = f'{peso_maximo // MB} MB'
    if archivo.size > peso_maximo:
        raise ValidationError(f'La imagen pesa demasiado. El máximo es {peso_texto}.')
    datos = archivo.read()

    def revisar_medidas(ancho, alto):
        if medidas and (ancho, alto) != medidas:
            raise ValidationError(
                f'La imagen debe medir exactamente {medidas[0]}x{medidas[1]}. Esta mide {ancho}x{alto}.'
            )
        if lado_maximo and (ancho > lado_maximo or alto > lado_maximo):
            raise ValidationError(
                f'La imagen puede medir hasta {lado_maximo}x{lado_maximo}. Esta mide {ancho}x{alto}.'
            )

    try:
        with warnings.catch_warnings():
            warnings.simplefilter('error', Image.DecompressionBombWarning)
            with _abrir(datos) as prueba:
                # Las medidas se leen de la cabecera, antes de descomprimir: así
                # una imagen gigante se rechaza sin ocupar memoria. Un JPG de
                # teléfono puede venir girado, por eso se acepta también al revés.
                ancho, alto = prueba.size
                try:
                    revisar_medidas(ancho, alto)
                except ValidationError:
                    revisar_medidas(alto, ancho)
                if getattr(prueba, 'is_animated', False):
                    raise ValidationError('No se aceptan imágenes animadas.')
                prueba.verify()

            with _abrir(datos) as original:
                formato = original.format
                original.load()
                imagen = ImageOps.exif_transpose(original)
                revisar_medidas(*imagen.size)

                transparencia = imagen.info.get('transparency')
                if formato == 'JPEG':
                    if imagen.mode not in ('RGB', 'L'):
                        imagen = imagen.convert('RGB')
                elif imagen.mode not in ('RGB', 'RGBA', 'L', 'LA', 'P'):
                    imagen = imagen.convert('RGBA')
                    transparencia = None

                imagen.info = {}  # fuera EXIF, comentarios, perfiles y textos
                salida = io.BytesIO()
                if formato == 'JPEG':
                    imagen.save(salida, 'JPEG', quality=92)
                elif transparencia is not None:
                    imagen.save(salida, 'PNG', optimize=True, transparency=transparencia)
                else:
                    imagen.save(salida, 'PNG', optimize=True)
    except ValidationError:
        raise
    except (Image.DecompressionBombError, Image.DecompressionBombWarning):
        raise ValidationError('La imagen es demasiado grande.')
    except Exception:
        # Pillow lanza errores de muchos tipos con archivos rotos o disfrazados.
        raise ValidationError('El archivo no es una imagen PNG o JPG válida.')

    limpios = salida.getvalue()
    if len(limpios) > peso_maximo:
        raise ValidationError(f'La imagen pesa demasiado al guardarla. El máximo es {peso_texto}.')
    return ImagenLimpia(limpios, FORMATOS[formato])


def guardar_imagen(imagen, carpeta, codigo):
    """El nombre lleva el sha256: un dibujo nuevo nunca pisa a uno anterior."""
    nombre = f'contenido/{carpeta}/{codigo}-{imagen.sha256}.{imagen.extension}'
    if default_storage.exists(nombre):
        return nombre
    return default_storage.save(nombre, ContentFile(imagen.datos))
