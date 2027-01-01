from unittest import TestCase
from .reglas import canal, mover, seccion, vecinos


class Reglas(TestCase):
    def test_bordes(self):
        self.assertEqual(seccion(56, -13.4), 14)
        self.assertEqual(seccion(56, 27), 10)
        self.assertTrue(vecinos(10, 14))
        self.assertFalse(vecinos(4, 5))
        self.assertFalse(vecinos(10, 15))
        self.assertIsNone(seccion(float('nan'), 0))

    def test_velocidad(self):
        # 20 u/s permite el scooter del cliente (7 * 2.3 = 16.1 u/s) sin recortes.
        self.assertEqual(mover((0, 0), (60, 0), .25), (5, 0))
        self.assertEqual(mover((0, 0), (300, 0), 1), (0, 0))

    def test_grupos(self):
        self.assertEqual(canal({0: set(range(60))}, {10}), 1)
        self.assertEqual(canal({0: {1}, 1: {8}}, {8}), 1)
