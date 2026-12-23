# COCINA_ARTE · 17 de diciembre de 2026

**ENTREGADA_PARA_REVISION** · Nueve PNG candidatos para Claude. Sin integración.

[Comparativa de las nueve estaciones](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/CocinaV2/Comparativa.png) · [Paredes norte y sur](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/CocinaV2/Paredes.png)

## Qué se dibuja

Crucé los 14 slots de `Scripts/Building/KitchenLayoutPlan.cs` con los FurnitureSO de `Resources/Furniture`, el GUID y fileID del SpriteRenderer de `Scenes/02_Restaurant.unity` y los metadatos de Art. Contrasté el resultado con 03_cocina y 04_comedor_cocina. Todos tienen useKitchenModules activo. En los tres casos marcados con * falta spriteFront y GetDirectionalSprite recurre a shopIcon. El recurso coincide con la escena en los 14 casos.

KitchenFurniturePresentation.Refresh copia source.sprite, color y reflejos al visual hijo y ajusta su escala uniforme por los límites de los vértices. No sustituye la ilustración por otra de módulo. El ancho máximo es 0,90 por casilla y el alto 1,55, salvo el refrigerador (2,30) y el microondas de sobremesa (0,72 × 0,80). El soporte Worktop adicional corresponde a la previsualización sin GridObject. Las notas son una valoración visual de los **originales** por volumen, legibilidad, acabado y coherencia con las cinco referencias.

|Slot (x,y)|Sprite real|Píxeles|PPU|Nota /10 y motivo|
|---|---|---|---|---|
|stove_01 (9,1)*|station_stove_pro.png + lidded_pot_back|64×64|32|9 · vidrio y olla bien separados|
|station_freidora (11,1)|station_fryer_basket.png|32×48|32|5 · cestas legibles, gabinete plano|
|grill_01 (12,1)|station_grill_iron.png|64×64|32|10 · hierro, brasas y ruedas|
|station_horno_industrial (15,1)|station_oven_industrial.png|64×64|32|6 · cristal borroso y perforado|
|station_horno (17,1)|station_oven_stone.png|64×64|32|10 · bóveda, fuego y piedra|
|counter_delivery (20,1)|counter_delivery.png|48×32|32|5 · bandejas y estantes poco diferenciados|
|station_fregadero (9,5)*|station_sink_double.png|48×48|32|3 · acero gris sin profundidad|
|station_procesador (11,5)|station_procesador.png|64×64|32|8 · controles y tolva definidos|
|station_mesaamasado (14,5)|station_mesaamasado.png|64×64|32|9 · vetas y herrajes|
|kitchen_worktop (16,5)|station_prep_table_steel.png|48×32|32|4 · cantos y patas difusos|
|station_congelador (18,5)|station_freezer.png|64×64|32|7 · tapa y panel claros, frente liso|
|station_refrigerador (19,5)*|station_refrigerator_tall.png|64×64|32|5 · puertas sin contraste|
|station_molino (21,5)|station_molino.png|64×64|32|8 · tolva y mecanismo bien definidos|
|station_microondas (22,5)|station_microwave.png|64×64|32|7 · panel visible, solape con molino en captura|

## Elementos independientes

|Posición|Sprite real|Píxeles|PPU|Nota /10|
|---|---|---|---|---|
|Norte (12,5)|waste_bin.png · waste_bin_back|1254×1254, celda 627×627|32|5 · tapa poco definida|
|Sur (8,1)|wall_shelf_spices.png|48×24|32|4 · frascos deslavados|
|Sur (19,1)|counter_kitchen_steel_cabinet.png + dish_rack_back|32×32 + celda 627×627|32|4 base, 8 vajilla|
|Sur (22,1)|cart_service_wood_front.png|256×256|32|10 · tres niveles y ruedas|
|Esquinas|plant_potted.png|32×32|32|8|

La olla, el escurridor, la tabla, el cuchillo, los recipientes y la batidora usan el recorte _back de sus hojas BasicPack de 1254×1254 a 32 PPU. Se conservan. Solo cambia la base bajo la vajilla. Las referencias quedan intactas.

## Candidatos y comprobaciones

Directorio `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/CocinaV2/`. Los nombres coinciden con Art/Furniture/Kitchen/Stations para lavado, preparación, refrigerador, horno y freidora. Las demás rutas relativas a Art son Furniture/Kitchen/Counters/counter_kitchen_steel_cabinet.png, Furniture/Counters/counter_delivery.png, Furniture/Kitchen/Shelves/wall_shelf_spices.png y Kitchen/BasicPack/waste_bin.png.

Dibujé acero con ocho valores de sombra a brillo, reflejos desde arriba a la izquierda, juntas, tiradores, rejillas y sombras de apoyo. El fregadero tiene dos cubas y escurridor, la freidora dos cestas con mandos, y el horno muestra ventilador y guías tras el cristal. Elegí madera cálida para el frente del despacho y el especiero. Sin halos ni capas de iluminación.

- Verifiqué los nueve PNG RGBA reabiertos. Coinciden dimensiones y rectángulo visible con alfa ≥128, incluidas las cuatro vistas de papelera. El contorno y la franja tenue exterior pueden variar.
- Cero píxeles de alfa cero encerrados tras inundar el exterior por cuatro vecinos. En el horno (32,36) y (32,38), origen superior izquierdo, el alfa pasa de 0 a 255.
- Para integrar, conservar los .meta originales. El pivote efectivo es central por alignment 0 en los ocho sprites individuales y centro inferior en cada recorte de la papelera. La comparación muestra la vista trasera que usa la escena. Los PNG por sí solos no fijan PPU ni pivote.
- Paredes.png reproduce a escala de pantalla 1:1 las dimensiones visibles estimadas de 03_cocina (1920 px, unas 120 px por casilla), con fondo de damero de comparación. Se separan las filas para lectura. No es una captura de Unity. Conservé el paso de entrada libre y las posiciones observadas de los accesorios, incluida la olla elevada. El mostrador usa kitchenModuleWidth 2 aunque R15 describe 3. Se aprecia el desnivel entre vajilla y despacho y entre preparación y amasado. Igualar exactamente las bases y cubiertas requiere revisar anclajes o escalas durante la integración. No alteré la ocupación para compensarlo.
- Sin ejecución de Unity. Queda por confirmar el ajuste de malla y escala en ejecución. Sin cambios de escena, scripts, metadatos, originales ni operaciones de escritura en Git.
