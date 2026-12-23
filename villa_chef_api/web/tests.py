from django.test import TestCase
from django.urls import reverse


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

    def test_index_200_contains_gsap(self):
        """El view importa/usa GSAP (animaciones)."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'gsap')

    def test_index_200_contains_three(self):
        """El view importa/usa three.js (pódium 3D)."""
        response = self.client.get(reverse('web:index'))
        self.assertEqual(response.status_code, 200)
        self.assertContains(response, 'three')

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
