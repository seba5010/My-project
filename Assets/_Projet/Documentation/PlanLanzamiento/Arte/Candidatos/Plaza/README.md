# VDC-L6-02 · Plaza Gabriela Mistral

Candidatos P0 y P1 sin integrar. Desde Arte ejecutar `python -B tools/plaza.py` con Python 3.10+, Pillow 12.3 y NumPy. Usa las primitivas de tiendas.py y lee el cemento original de Vicuña para la lámina. RGBA a 4× y reducción Lanczos. Importación prevista Single, 16 PPU, Point, sin compresión. Pivote central en suelo y sombras, centro inferior en feria y carro.

## Montaje

Sobre cemento neutro a −5 alternar los cuatro interiores de 2 × 2 unidades. En la lámina, los perfiles siguen el orden recto, exterior, interior, diagonal y remate. Emparejar césped y piedra del mismo nombre y giro. Recto con jardín al sur, exterior al sureste, interior rodeando un entrante noroeste, diagonal hacia el sureste y remate hacia el oeste. La línea de junta queda a 7 px del lado de referencia. Evitar duplicar el contacto de feria y carro.

Telar en (30.5, 22), greda en (33.7, 22) y carro en (50, 15), órdenes 5–7. Para cerrar usar la pieza completa `_closed`. La cubierta suelta es una alternativa para composición, no superponerla al cierre completo.

## Color y lectura

Orden de los recuentos RGBA por archivo, incluido el fondo transparente cuando existe, de izquierda a derecha en la lámina. Amanecer `_dawn` desde 05:00, base desde 08:30, tarde `_sunset` desde 18:00 y noche `_night` desde 20:30. En feria y carro se añaden dos recuentos, `_night_lit` y `_night_unlit` (igual a `_night`). La última columna presenta ambas opciones juntas, encendida a la izquierda hasta las 23:30 y apagada a la derecha. Usar la fila cerrada durante la noche. Cada estado conserva su alfa y geometría. Evitar aplicar doble tinte.

Colores únicos en el conjunto de cuatro teselas por fase — 2493 / 2578 / 2345 / 1879

| Prefijo | px | Colores por fase | Uso |
|---|---:|---|---|
| plaza_cesped_1 | 32×32 | 969 / 976 / 937 / 867 | Interior intercambiable, orden -4 |
| plaza_cesped_2 | 32×32 | 954 / 972 / 941 / 842 | Interior intercambiable, orden -4 |
| plaza_cesped_3 | 32×32 | 964 / 977 / 933 / 852 | Interior intercambiable, orden -4 |
| plaza_cesped_4 | 32×32 | 968 / 976 / 952 / 844 | Interior intercambiable, orden -4 |
| plaza_cesped_recto | 32×32 | 819 / 820 / 802 / 750 | Perfil recto, orden -4 |
| plaza_borde_andesita_recto | 32×32 | 202 / 204 / 198 / 194 | Junta sobre perfil recto, orden -3 |
| plaza_cesped_exterior | 32×32 | 607 / 608 / 601 / 586 | Perfil exterior, orden -4 |
| plaza_borde_andesita_exterior | 32×32 | 276 / 280 / 272 / 262 | Junta sobre perfil exterior, orden -3 |
| plaza_cesped_interior | 32×32 | 967 / 974 / 941 / 867 | Perfil interior, orden -4 |
| plaza_borde_andesita_interior | 32×32 | 89 / 90 / 90 / 87 | Junta sobre perfil interior, orden -3 |
| plaza_cesped_diagonal | 32×32 | 743 / 748 / 731 / 701 | Perfil diagonal, orden -4 |
| plaza_borde_andesita_diagonal | 32×32 | 237 / 240 / 236 / 226 | Junta sobre perfil diagonal, orden -3 |
| plaza_cesped_remate | 32×32 | 533 / 533 / 530 / 522 | Perfil remate, orden -4 |
| plaza_borde_andesita_remate | 32×32 | 388 / 389 / 385 / 371 | Junta sobre perfil remate, orden -3 |
| plaza_sombra_copa | 80×40 | 297 / 297 / 297 / 297 | Orden -2, desplazar al SE |
| plaza_contacto | 48×16 | 201 / 201 / 201 / 201 | Orden -2, solo apoyos sin sombra propia |
| plaza_feria_telar | 48×48 | 1746 / 1766 / 1722 / 1696 / 1708 / 1696 | Feria oeste, venta hacia el sur |
| plaza_feria_telar_closed | 48×48 | 1630 / 1647 / 1590 / 1507 / 1553 / 1507 | Feria oeste, cierre con arpillera |
| plaza_feria_greda | 48×48 | 1714 / 1730 / 1685 / 1615 / 1650 / 1615 | Feria oeste, venta hacia el sur |
| plaza_feria_greda_closed | 48×48 | 1622 / 1639 / 1576 / 1500 / 1554 / 1500 | Feria oeste, cierre con arpillera |
| plaza_carro_mote | 48×48 | 1471 / 1503 / 1425 / 1372 / 1419 / 1372 | Sector este, venta |
| plaza_carro_mote_closed | 48×48 | 1694 / 1701 / 1668 / 1658 / 1670 / 1658 | Sector este, cerrado |
| plaza_carro_mote_cubierta | 48×48 | 816 / 820 / 809 / 802 | Sector este, cubierta independiente a igual pivote |
