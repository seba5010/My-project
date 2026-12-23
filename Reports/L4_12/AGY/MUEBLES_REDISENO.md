# Muebles de cocina · candidatos 18/12

[Guía de estilo](GUIA_ESTILO_COCINA.md) · [Comparativa a 4×](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesRediseno/lamina_antes_despues.png) · [Espaldas](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesRediseno/lamina_espaldas.png)

La primera fila muestra el arte direccional del catálogo. La segunda usa el nuevo frente solo donde existe módulo y la tercera arma sur y norte de izquierda a derecha, con el damero aclarado. Las vistas están escaladas a su tamaño de presentación. Son composiciones de PNG. El juego ya puede mostrar las uniones V2 en lugar de los originales de la primera fila.

Se repintaron los originales y las bases recortadas V2 mediante asignación de tonos por material y luminosidad, edición de píxeles y reconstrucción de detalles. Cada módulo comparte su nuevo frente maestro entre el candidato direccional y las cuatro uniones. La vajilla y su gabinete son dos capas independientes. Se conservan las espaldas propias, con tinta común, remaches y ventilación donde corresponde.

## Intervenciones

| Pieza | Tratamiento |
|---|---|
| Especiero | Frascos ámbar, repisa con filo claro y ménsulas oscuras. Solo existe frente con este nombre. |
| Fogón | Olla con asas y tapa, llama turquesa, quemadores, perillas de cobre, vidrio con parrillas y reflejos. |
| Freidora | Rejilla doble, mangos de cobre, ventilación y zócalo. |
| Parrilla | Barras de hierro sobre brasas, rueda y bandeja de leña conservadas. |
| Mesón | Reflejo diagonal en acero y tres tiradores cálidos. |
| Horno industrial | Frente sin lateral, mandos de esmalte y tirador sobre vidrio. |
| Horno a leña | Bóveda en tonos de cobre, juntas frías en mampostería, fuego interior y pala conservados. |
| Vajilla | Cerámica crema y bastidor oscuro sobre gabinete de acero V2. |
| Despacho | Tres paneles con veta, canto continuo y estante de platos. |
| Carrito | Roble, ruedas oscuras y reflejos en vajilla y campana. |
| Fregadero | Dos grifos con brillo, cubetas y tubos traseros diferenciados. |
| Procesador | Cuerpo satinado, controles en cobre y esmalte. |
| Papelera | Tapa en acero oscuro, cuerpo con reflejo vertical y pedal contrastado. |
| Amasado | Tablas con vetas, filo de acero y estante abierto. |
| Congelador | Tapa frontal, tirador, junta y panel oscuro. |
| Refrigerador | Doble puerta frontal, tiradores iluminados y visor verde. |
| Molino | Tolva cobriza, soporte de acero y rueda lateral oscura. |
| Microondas | Vidrio frontal, reflejo diagonal, bandeja y botonera. |

## Verificación y límites

- 18 frentes y 17 espaldas. Dimensiones verificadas contra cada fuente o rectángulo de la hoja. Atlas/ conserva las hojas completas de papelera y escurridor con laterales intactos. En la raíz se entregan también las vistas de 627 × 627 por separado.
- 36 variantes en Unidos/ organizadas por ID según KitchenModuleJoin. Los 36 extremos conectables coinciden byte por byte en las 19 filas. Única diferencia de lienzo modular respecto a V2 en el fogón, de 64 × 44 a 64 × 56 por la olla. El frente individual sigue en 64 × 64. Las medidas exactas de cubierta corresponden a las uniones. Las vistas sueltas y posteriores dependen del escalado de presentación.
- 69 respaldos cotejados byte por byte en Reports/L4_12/MUEBLES/respaldo_rediseno_1218/ con ruta relativa, incluidos los 36 V2. Se usó shopIcon cuando spriteFront estaba vacío y el PNG hermano para espaldas sin enlace.
- Revisión a 4× por tramos. Se corrigieron cruces del borde trasero con olla y grifos, mandos, reflejos, contraste del fondo y color de tuberías.
- R15 con el auxiliar de x14 y despacho de dos celdas de V2 para dejar libre x22. Las bases de aparatos y el especiero son aproximaciones visuales. Se omiten las plantas y la puerta ajenas al encargo. Pendientes de revisión del director la lectura de las vistas reducidas, las sombras y los apoyos en escena, en especial la altura adicional de la olla. Sin integración, ejecución de Unity ni cambios de metadatos.

## Fuentes y dimensiones de las vistas

| Candidato | PNG fuente | px |
|---|---|---|
| wall_shelf_spices.png | Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_shelf_spices.png | 48 � 24 |
| stove_01.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_stove_pro.png | 64 � 64 |
| stove_01_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_stove_pro_back.png | 64 � 64 |
| station_freidora.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_fryer_basket.png | 32 � 48 |
| station_freidora_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_fryer_basket_back.png | 32 � 48 |
| grill_01.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_grill_iron.png | 64 � 64 |
| grill_01_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_grill_iron_back.png | 64 � 64 |
| kitchen_worktop.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_prep_table_steel.png | 48 � 32 |
| kitchen_worktop_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_prep_table_steel_back.png | 48 � 40 |
| station_horno_industrial.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_oven_industrial.png | 64 � 64 |
| station_horno_industrial_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_oven_industrial_back.png | 64 � 64 |
| station_horno.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_oven_stone.png | 64 � 64 |
| station_horno_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_oven_stone_back.png | 64 � 64 |
| kitchen_dish_rack.png | Assets/_Projet/Art/Kitchen/BasicPack/dish_rack.png | 627 � 627 |
| kitchen_dish_rack_back.png | Assets/_Projet/Art/Kitchen/BasicPack/dish_rack.png | 627 � 627 |
| counter_delivery.png | Assets/_Projet/Art/Furniture/Counters/counter_delivery.png | 48 � 32 |
| counter_delivery_back.png | Assets/_Projet/Art/Furniture/Counters/counter_delivery_back.png | 48 � 32 |
| cart_service_wood_front.png | Assets/_Projet/Art/Furniture/Kitchen/Lote04/cart_service_wood_front.png | 256 � 256 |
| cart_service_wood_back.png | Assets/_Projet/Art/Furniture/Kitchen/Lote04/cart_service_wood_back.png | 256 � 256 |
| station_fregadero.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_sink_double.png | 48 � 48 |
| station_fregadero_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_sink_double_back.png | 48 � 48 |
| station_procesador.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_procesador.png | 64 � 64 |
| station_procesador_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_procesador_back.png | 64 � 64 |
| waste_bin.png | Assets/_Projet/Art/Kitchen/BasicPack/waste_bin.png | 627 � 627 |
| waste_bin_back.png | Assets/_Projet/Art/Kitchen/BasicPack/waste_bin.png | 627 � 627 |
| station_mesaamasado.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_mesaamasado.png | 64 � 64 |
| station_mesaamasado_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_mesaamasado_back.png | 64 � 64 |
| station_congelador.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_freezer.png | 64 � 64 |
| station_congelador_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_freezer_back.png | 64 � 64 |
| station_refrigerador.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_refrigerator_tall.png | 64 � 64 |
| station_refrigerador_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_refrigerator_tall_back.png | 64 � 64 |
| station_molino.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_molino.png | 64 � 64 |
| station_molino_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_molino_back.png | 64 � 64 |
| station_microondas.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_microwave.png | 64 � 64 |
| station_microondas_back.png | Assets/_Projet/Art/Furniture/Kitchen/Stations/station_microwave_back.png | 64 � 64 |
