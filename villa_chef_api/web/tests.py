from django.core.files.uploadedfile import SimpleUploadedFile
from django.test import TestCase
from django.urls import reverse
from django.utils import timezone

from .models import Descarga


class IndexViewTests(TestCase):
    def test_index_200_contains_title(self):
        """GET / devuelve 200 y contiene el título 'Villa del Chef'."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'Villa del Chef')

    def test_index_200_contains_podio(self):
        """El view contiene 'podio' (sección pódium Top 3)."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'podio')

    def test_index_200_contains_ranking(self):
        """El view contiene 'ranking' (tabla de clasificación)."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'ranking')

    def test_index_200_contains_en_vivo(self):
        """El view contiene 'En vivo' (indicador de estado en vivo)."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'En vivo')

    def test_index_200_sin_librerias_externas(self):
        """La página pública no depende de librerías externas."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertNotContains(response, 'fonts.googleapis.com')
        self.assertNotContains(response, 'cdn.jsdelivr.net')
        self.assertNotContains(response, '<script src="https://')
        self.assertNotContains(response, '<link href="https://')

    def test_index_200_contains_footer_brand(self):
        """El pie de página muestra la marca 'Villa del Chef'."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'Villa del Chef')
        self.assertContains(response, '<footer')

    def test_index_200_contains_footer_aviso(self):
        """El pie de página incluye el aviso de actualización."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'Aviso de actualización')

    def test_index_200_contains_descargas(self):
        """La portada muestra la sección de descargas."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'Descargar')
        self.assertContains(response, 'Pronto')

    def test_personajes_page_200(self):
        """La página de personajes carga y muestra métricas."""
        response = self.client.get(reverse('web:personajes'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'Personajes')
        self.assertContains(response, 'ayudante')
        self.assertContains(response, 'uniforme')
        self.assertNotContains(response, 'fonts.googleapis.com')
        self.assertNotContains(response, 'Courier New')
        self.assertContains(response, 'favicon.svg')

    def test_index_sin_frases_viejas_y_con_logo(self):
        """La portada no dice Portal público ni muestra el aviso de demo."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertNotContains(response, 'Portal público')
        self.assertNotContains(response, 'Sin conexión (demo)')
        self.assertNotContains(response, 'demo-banner')
        self.assertNotContains(response, 'Courier New')
        self.assertContains(response, 'favicon.svg')
        self.assertContains(response, 'personajes/alex_rnormal.png')

    def test_iphone_siempre_dice_pronto(self):
        """Aunque exista un archivo, iPhone muestra Pronto y ningún botón."""
        for clave in ('pc', 'android', 'iphone'):
            Descarga.objects.get_or_create(plataforma=clave, defaults={
                'version': '1.0.0',
                'archivo': SimpleUploadedFile('juego.bin', b'PKcontenido', content_type='application/octet-stream'),
                'tamano_bytes': 11,
            })
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'Pronto')
        self.assertNotContains(response, '/descargar/iphone/')

    def test_descargar_iphone_bloqueado_aunque_exista_archivo(self):
        """iPhone dice Pronto, así que la URL directa no entrega archivo."""
        Descarga.objects.create(
            plataforma=Descarga.PLATAFORMA_IPHONE,
            version='1.0.0',
            archivo=SimpleUploadedFile('juego.ipa', b'PKcontenido', content_type='application/octet-stream'),
            tamano_bytes=11,
        )
        response = self.client.get(reverse('web:descargar', args=['iphone']))
        self.assertEqual(response.status_code, 404)

    def test_descargar_sin_archivo_404(self):
        """Si no hay archivo publicado, la descarga responde 404."""
        response = self.client.get(reverse('web:descargar', args=['pc']))
        self.assertEqual(response.status_code, 404)

    def test_descargar_archivo_disponible(self):
        """Sirve el archivo publicado como adjunto."""
        d = Descarga.objects.create(
            plataforma=Descarga.PLATAFORMA_PC,
            version='1.2.3',
            archivo=SimpleUploadedFile('juego.zip', b'PKcontenido', content_type='application/zip'),
            tamano_bytes=11,
            actualizado_en=timezone.now(),
        )
        response = self.client.get(reverse('web:descargar', args=['pc']))
        self.assertEqual(response.status_code, 200)
        self.assertIn('attachment', response.get('Content-Disposition', ''))
        contenido = b''.join(response.streaming_content)
        self.assertEqual(contenido, b'PKcontenido')
        d.archivo.delete(save=False)
