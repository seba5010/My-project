"""Formularios del panel. Los textos de ayuda son para alguien que no programa."""

from django import forms

from .imagenes import (
    LADO_NOVEDAD,
    MEDIDAS_ESCENARIO,
    PESO_ESCENARIO,
    PESO_NOVEDAD,
    guardar_imagen,
    limpiar_imagen,
)
from .models import Escenario, Novedad
from .versiones import leer_version

AYUDA_ESCENARIO = 'PNG o JPG de 1600x760 exactos, máximo 4 MB.'
AYUDA_NOVEDAD = 'Opcional. PNG o JPG de hasta 1024x1024, máximo 2 MB.'
FORMATO_FECHA = '%Y-%m-%dT%H:%M'


def _campo_imagen(etiqueta, ayuda, obligatorio=False):
    return forms.FileField(
        label=etiqueta,
        help_text=ayuda,
        required=obligatorio,
        widget=forms.FileInput(attrs={'accept': 'image/png,image/jpeg'}),
    )


class ContenidoForm(forms.ModelForm):
    imagenes = ()  # (campo, carpeta, límites)

    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        self.es_nuevo = self.instance.pk is None
        self.fields['codigo'].help_text = (
            'Nombre corto para el juego, por ejemplo feria-de-noche. No se puede cambiar después.'
        )
        if not self.es_nuevo:
            self.fields['codigo'].disabled = True
        self.fields['version_min'].help_text = 'Opcional. Déjalo vacío para todas las versiones.'
        self.fields['version_max'].help_text = 'Opcional. Déjalo vacío para todas las versiones.'
        if self.instance.estado == self.instance.PUBLICADO:
            self.fields['confirmar'] = forms.BooleanField(
                label='Sí, sé que está publicado y que los jugadores verán el cambio de inmediato',
                error_messages={'required': 'Marca la casilla para guardar cambios en algo publicado.'},
            )

    def clean(self):
        datos = super().clean()
        for campo, _, limites in self.imagenes:
            archivo = datos.get(campo)
            if not archivo:
                continue
            try:
                datos[campo] = limpiar_imagen(archivo, **limites)
            except forms.ValidationError as error:
                self.add_error(campo, error)
        minima = leer_version(datos.get('version_min'))
        maxima = leer_version(datos.get('version_max'))
        if minima and maxima and minima > maxima:
            self.add_error('version_max', 'Debe ser igual o mayor que la versión inicial.')
        return datos

    def save(self, commit=True):
        objeto = super().save(commit=False)
        for campo, carpeta, _ in self.imagenes:
            imagen = self.cleaned_data.get(campo)
            if imagen:
                setattr(objeto, campo, guardar_imagen(imagen, carpeta, objeto.codigo))
                setattr(objeto, f'{campo}_sha256', imagen.sha256)
                setattr(objeto, f'{campo}_bytes', len(imagen.datos))
            elif self.cleaned_data.get(f'quitar_{campo}'):
                setattr(objeto, campo, '')
                setattr(objeto, f'{campo}_sha256', '')
                setattr(objeto, f'{campo}_bytes', 0)
        if commit:
            objeto.save()
        return objeto

    def campos_cambiados(self):
        return ', '.join(
            str(self.fields[c].label) for c in self.changed_data if c != 'confirmar'
        )


class EscenarioForm(ContenidoForm):
    dia = _campo_imagen('Imagen de día', AYUDA_ESCENARIO)
    noche = _campo_imagen('Imagen de noche', 'Opcional. ' + AYUDA_ESCENARIO)
    quitar_noche = forms.BooleanField(label='Quitar la imagen de noche actual', required=False)

    _limites = {'medidas': MEDIDAS_ESCENARIO, 'peso_maximo': PESO_ESCENARIO}
    imagenes = (('dia', 'escenarios', _limites), ('noche', 'escenarios', _limites))

    class Meta:
        model = Escenario
        fields = ['codigo', 'nombre', 'orden', 'publico', 'version_min', 'version_max']
        help_texts = {
            'nombre': 'El nombre que ve el jugador, por ejemplo LA FERIA.',
            'orden': 'Los números menores aparecen primero.',
        }

    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        if self.es_nuevo:
            self.fields['dia'].required = True
        if not self.instance.noche:
            del self.fields['quitar_noche']
        self.order_fields([
            'codigo', 'nombre', 'orden', 'dia', 'noche', 'quitar_noche',
            'publico', 'version_min', 'version_max', 'confirmar',
        ])


class NovedadForm(ContenidoForm):
    imagen = _campo_imagen('Imagen', AYUDA_NOVEDAD)
    quitar_imagen = forms.BooleanField(label='Quitar la imagen actual', required=False)
    desde = forms.DateTimeField(
        label='Se muestra desde',
        help_text='Hora de Chile.',
        widget=forms.DateTimeInput(attrs={'type': 'datetime-local'}, format=FORMATO_FECHA),
    )
    hasta = forms.DateTimeField(
        label='Se muestra hasta',
        required=False,
        help_text='Opcional, hora de Chile. Vacío = hasta que la retires.',
        widget=forms.DateTimeInput(attrs={'type': 'datetime-local'}, format=FORMATO_FECHA),
    )

    imagenes = (('imagen', 'novedades', {'lado_maximo': LADO_NOVEDAD, 'peso_maximo': PESO_NOVEDAD}),)

    class Meta:
        model = Novedad
        fields = ['codigo', 'titulo', 'texto', 'fijada', 'desde', 'hasta', 'version_min', 'version_max']

    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        if not self.instance.imagen:
            del self.fields['quitar_imagen']
        self.order_fields([
            'codigo', 'titulo', 'texto', 'imagen', 'quitar_imagen', 'fijada',
            'desde', 'hasta', 'version_min', 'version_max', 'confirmar',
        ])

    def clean(self):
        datos = super().clean()
        if datos.get('desde') and datos.get('hasta') and datos['hasta'] <= datos['desde']:
            self.add_error('hasta', 'Debe ser posterior a la fecha de inicio.')
        return datos


class InterruptoresForm(forms.Form):
    ciudad_en_linea = forms.BooleanField(label='Ver otros jugadores en la ciudad', required=False)
    ciudad_activa = forms.BooleanField(
        label='Ciudad abierta', required=False,
        help_text='Si la apagas, los jugadores no pueden salir a la ciudad.',
    )
    vs_mode_enabled = forms.BooleanField(
        label='Multijugador (Chef contra Chef) activo', required=False,
    )
    maintenance_message = forms.CharField(
        label='Mensaje de mantenimiento', required=False, max_length=255,
        help_text='Si escribes algo, el juego lo muestra. Déjalo vacío cuando todo esté normal.',
    )
    confirmar = forms.BooleanField(
        label='Sí, aplicar estos cambios ahora a todos los jugadores',
        error_messages={'required': 'Marca la casilla para aplicar los cambios.'},
    )
