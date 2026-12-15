# VDC-L4-06-ART · Tiendas de Vicuña

Bazar con conservas de tapa a cuadros, velas, greda, taza esmaltada, lana y mimbre. Piso de tablas con veta continua y juntas alternadas. Usar `--write --correcciones` para renovar solo estas tres piezas, la lámina y el inventario.

17 candidatos para revisión del propietario. La lámina QA muestra de izquierda a derecha verdulería, carnicería, panadería, pescadería, especias, bazar y quesería. Cada columna empareja la estantería con su exhibidor. El fondo repite la baldosa. Ampliación 4× con vecino más cercano.

## Distribución e importación

Colocar las estanterías contra los muros, los exhibidores en el pasillo dejando libre el acceso y el mostrador al fondo con el comerciante detrás. Usar la puerta en la entrada y repetir el piso cada 2 unidades en ambos ejes.

Para los 17 sprites usar Sprite (2D and UI), Single, PPU 16, Point, Compression None, Alpha Is Transparency y pivot BottomCenter (0.5, 0). Excluir la lámina de la integración.

## Inventario

Valores RGBA distintos por PNG, incluido el transparente cuando existe. Dibujo a 4× y reducción LANCZOS con alfa premultiplicado en Pillow. El generador `../../tools/tiendas.py` (Python 3 y Pillow 12.3) emite una vista previa en base64 por defecto. La opción `--write` exige destinos libres.

| PNG | Tamaño (px) | Colores RGBA |
|---|---:|---:|
| `shop_floor_tile_wood.png` | 32 × 32 | 56 |
| `shop_counter_wood_front.png` | 64 × 48 | 1639 |
| `shop_door_wood_front.png` | 32 × 48 | 1103 |
| `shop_shelf_wall_verduleria.png` | 48 × 64 | 2087 |
| `shop_crate_display_verduleria.png` | 32 × 32 | 731 |
| `shop_shelf_wall_carniceria.png` | 48 × 64 | 2145 |
| `shop_crate_display_carniceria.png` | 32 × 32 | 726 |
| `shop_shelf_wall_panaderia.png` | 48 × 64 | 1649 |
| `shop_crate_display_panaderia.png` | 32 × 32 | 713 |
| `shop_shelf_wall_pescaderia.png` | 48 × 64 | 2225 |
| `shop_crate_display_pescaderia.png` | 32 × 32 | 752 |
| `shop_shelf_wall_especias.png` | 48 × 64 | 1924 |
| `shop_crate_display_especias.png` | 32 × 32 | 740 |
| `shop_shelf_wall_bazar.png` | 48 × 64 | 1931 |
| `shop_crate_display_bazar.png` | 32 × 32 | 769 |
| `shop_shelf_wall_queseria.png` | 48 × 64 | 2183 |
| `shop_crate_display_queseria.png` | 32 × 32 | 730 |
| `tiendas_contact_sheet.png` | 1664 × 640 | 18361 |
