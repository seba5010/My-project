# VDC-L3-07-ART · Milagros

Candidatos para revisión. Desde Arte ejecutar `python -B tools/milagros.py` con Python 3 y Pillow. Dibujo RGBA a 4× con luz superior izquierda y reducción Lanczos. La lámina `miracle_contact_sheet.png` muestra cada fila en orden de estado y al pie el marco y la secuencia.

Cada familia `miracle_manos_rapidas`, `miracle_enfoque_total`, `miracle_tiempo_lento` y `miracle_servicio_impecable` incluye cuatro PNG de 32 × 32. La base indica disponibilidad. El borde de oro de `_active` conserva el alfa de la base. La gota azul identifica `_fatigue` sobre colores apagados. La silueta con candado identifica `_locked`.

Importación prevista a 16 PPU, Point, sin compresión ni mipmaps, con transparencia. Usar Single para iconos y marco `miracle_button_frame.png` de 48 × 48. Centrar el icono en la abertura. Conservar libre la vista de cocina y los controles móviles.

Para `miracle_aura_sheet.png` usar Multiple y cortar de izquierda a derecha seis celdas de 32 × 32 en una fila de 192 × 32. Pivote central. Reproducir en bucle a 8 fps como punto de partida, alineado al centro visual del personaje. Usar la misma capa y orden del personaje menos uno, detrás de su cuerpo, sin luz frontal. La tira y el marco se entregan sin integrar.
