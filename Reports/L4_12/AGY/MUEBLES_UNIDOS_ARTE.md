# Muebles unidos | Arte frontal R15

[Ver comparativa 3x](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesUnidos/lamina_paredes.png)

## Inventario

Cada ID corresponde a `Assets/_Projet/Resources/Furniture/<ID>.asset`. PNG frontal verificado por GUID de shopIcon. Rutas relativas a Assets/_Projet. Anchos en celdas de kitchenModuleWidth. T es la primera fila de empalme desde arriba, numerada desde cero.

|Pared / x|ID|Mueble|Tipo|Ancho|PNG|T|
|---|---|---|---|---|---|---|
|Sur 9|stove_01|Cocina a Gas|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_stove_pro.png|14|
|Sur 11|station_freidora|Freidora Profesional|Piso con cubierta|1|Art/Furniture/Kitchen/Stations/station_fryer_basket.png|20|
|Sur 12|grill_01|Parrilla de Hierro|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_grill_iron.png|19|
|Sur 15|station_horno_industrial|Horno Industrial|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_oven_industrial.png|20|
|Sur 17|station_horno|Horno a la Piedra|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_oven_stone.png|27|
|Sur 20|counter_delivery|Mostrador de Despacho|Piso con cubierta|2|Art/Furniture/Counters/counter_delivery.png|6|
|Norte 9|station_fregadero|Fregadero Doble|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_sink_double.png|10|
|Norte 11|station_procesador|Procesador Culinario|Sobremesa|1|Art/Furniture/Kitchen/Stations/station_procesador.png|-|
|Norte 14|station_mesaamasado|Mesa de Amasado|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_mesaamasado.png|25|
|Norte 16|kitchen_worktop|Mesa de Preparación|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_prep_table_steel.png|7|
|Norte 18|station_congelador|Arcón Congelador|Piso con cubierta|1|Art/Furniture/Kitchen/Stations/station_freezer.png|17|
|Norte 19|station_refrigerador|Refrigerador Alto|Piso con cubierta|2|Art/Furniture/Kitchen/Stations/station_refrigerator_tall.png|23|
|Norte 21|station_molino|Molino de Grano|Sobremesa|1|Art/Furniture/Kitchen/Stations/station_molino.png|-|
|Norte 22|station_microondas|Microondas Gourmet|Sobremesa|1|Art/Furniture/Kitchen/Stations/station_microwave.png|-|

## Contrato de arte

Raiz de candidatos `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesUnidos/<ID>/<ID>_<sufijo>.png`. Son candidatos fuera de Resources. Para integrarlos se necesitan referencias de sprites o una etapa de importacion posterior.

- `solo` es copia binaria del original. Sin vecinos o si falta la variante solicitada, usar `_solo`. Si tampoco existe, conservar el sprite original.
- `izq` conserva el canto izquierdo y une a la derecha. `med` une ambos lados. `der` conserva el derecho y une a la izquierda. Evaluar vecinos por extremos de huella en la misma fila, excluyendo aparatos sobre la cubierta.
- Mantener lienzo completo, 32 PPU, Point, sin compresion y pivote original centrado salvo kitchen_worktop (0.5, 0.15). Los PNG no almacenan el pivote Unity. No se generaron meta ni rotaciones.
- Solo cambian los extremos de las filas T a T+8. El perfil de acero procede de la columna 25, filas 7 a 15 del meson. Los hornos, la parrilla y el refrigerador reciben remates laterales sin atravesar la boca ni las puertas.

## Lectura de la prueba

Comparacion compuesta, sin captura de Unity. La referencia aproxima FitFront con los originales. Para reproducir la prueba unida, alinear la banda de nueve pixeles a una altura comun, con 34 px debajo a escala de 32 px/celda. Ajustar el ancho a la huella completa, sin el factor 0.985. En cada lado unido usar el limite alfa original mas un pixel de margen si cabe. En el extremo libre usar el limite alfa original. La parte superior se ajusta por separado para conservar los salientes. Cambiar solo el PNG manteniendo los recortes fijos actuales no garantiza continuidad.

Sur de x8 a x21. El especiero (Art/Furniture/Kitchen/Stations/shelf_kitchen_spices.png) y el escurridor (Art/Kitchen/BasicPack/dish_rack.png, vista superior izquierda de la hoja) se muestran sobre bases de meson de una celda. En x14 se propone otro tramo de meson para cubrir la casilla vacia entre parrilla y horno industrial. No existe ese modulo en el plano actual. El mostrador usa dos celdas segun su asset, frente a tres descritas en R15. Queda libre x22 para el carrito.

Norte en dos tramos, x9 a x11 y x14 a x22. Se preserva el corte de papelera y acceso en x12 y x13. Las bases de procesador, molino y microondas son recortes ajustados del meson solo para la muestra. Se excluyen plantas, papelera y carrito de la comparativa de cubiertas.

Control realizado sobre 44 PNG de variantes. Se verificaron dimensiones, identidad binaria de los once originales y coincidencia RGBA de los nueve pixeles de cada borde unido. Sin cambios en el plano ni prueba en Unity.
