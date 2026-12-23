# ORDEN_COCINA · 17 de diciembre de 2026

## Resultado y excepción de R15

El generador y la reparación usan las 14 posiciones de KitchenLayoutPlan.cs:49–76. RestaurantSceneSetupEditor.cs:473–510,682–916,2055–2087 aplica la huella de catálogo, la presentación y los colliders. El acceso (13,5) queda libre y la puerta (13,6) queda en mundo (-2.5,-5), según RestaurantSceneSetupEditor.cs:544,2035. El tabique se dibuja detrás de las estaciones.

R15 superpone la última casilla de un mostrador de 3×1 con el carrito. Se conserva counter_delivery de 2×1 del catálogo, centrado en (5,-10.5), y el carrito independiente en (22,1). Juntos cubren tres casillas. Coincide con ScenePositioningAndTilemapRepairEditor.cs:1340. La franja completa la superficie de descanso entre parrilla y hornos sin añadir colisión ni estación en (14,1).

El frío queda al este, el lavado al oeste y la preparación entre ambos. Las distancias entre centros de refrigerador, fregadero y cocina son 10, 4 y aproximadamente 10,8 casillas. El tramo de frío a lavado es largo por R15. Se mantiene el paso directo por la fila 4 y el cruce hacia cocción por las tres filas libres. La salida de hornos queda junto a vajilla y despacho.

## Inventario de cocina

| ID | Casilla inicial | Huella |
|---|---|---|
| Prop_SpiceShelf_Low | 8,1 | 1×1 |
| stove_01 con Prop_CookingPot | 9,1 | 2×1 |
| station_freidora | 11,1 | 1×1 |
| grill_01 | 12,1 | 2×1 |
| KitchenRunVisual_South (solo cubierta) | 14,1 | 1×1 visual |
| station_horno_industrial | 15,1 | 2×1 |
| station_horno | 17,1 | 2×1 |
| Prop_DishCounterBase con Prop_DishRack | 19,1 | 1×1 |
| counter_delivery | 20,1 | 2×1 |
| Prop_CartService | 22,1 | 1×1 |
| Prop_Plant_Dispatch | 23,1 | 1×1 |
| Prop_Plant_Wash | 8,5 | 1×1 |
| station_fregadero | 9,5 | 2×1 |
| station_procesador | 11,5 | 1×1 |
| Prop_WasteBin | 12,5 | 1×1 |
| station_mesaamasado con tabla y cuchillo | 14,5 | 2×1 |
| kitchen_worktop con recipientes y batidora | 16,5 | 2×1 |
| station_congelador | 18,5 | 1×1 |
| station_refrigerador | 19,5 | 2×1 |
| station_molino | 21,5 | 1×1 |
| station_microondas | 22,5 | 1×1 |
| Prop_Plant_Storage | 23,5 | 1×1 |
| Door_Kitchen | 13,6 | 1×1 de paso |

Las huellas de accesorios indican espacio visual. Los objetos de encimera comparten la huella del anfitrión. RestaurantSceneSetupEditor.cs:560–641 ajusta el dibujo del carrito y la papelera sin desplazar sus raíces.

## Cierre de COCINA_APOYO

- KitchenFurniturePresentation.cs:240–267,297–330 apoya los tres aparatos en la cubierta de acero o en su mesón local mientras se instala la franja. Ajusta los frentes por sus píxeles visibles.
- KitchenRunContinuity.cs:93–132,183–237,252–268 crea tramos sin colliders, por detrás del orden mínimo de cada fila. Base a 0,06, borde a 1,45 y apoyo a 1,31 sobre el suelo. No crea datos de guardado.
- Verificadas las guardas previas de FurnitureSocketHost.cs:292–295,486,625,657 y KitchenFurniturePresentation.cs:256. Se conserva el informe anterior COCINA_APOYO.md. No se modificó el menú en esta tarea.

## Comedor y verificación

DiningLayoutPlan.cs no existía al integrar. RestaurantSceneSetupEditor.cs:2098–2102 conserva las cinco mesas table_wood de 2×2 con sus sillas originales en (10,8), (18,8), (14,11), (10,13) y (18,13).

- Roslyn aislado con respuestas de Bee y salidas redirigidas a Temp. Assembly-CSharp y Assembly-CSharp-Editor terminaron con código 0.
- Comprobación independiente del catálogo y las dos rutas del generador. Las 14 estaciones cubren 23 casillas sin duplicados. Las 48 del corredor y (13,5) quedan libres.
- EditMode compilado, pendiente de ejecución en Unity. RestaurantSceneSetupEditor.cs:28–110 comprueba coordenadas, dimensiones, cobertura de tramos y orden. KitchenContinuityEditModeTests.cs:34–96,210–276 comprueba contacto del dibujo, orden, ausencia de colisiones, puerta y corredor.
- Pendientes de Claude la generación y captura de 02_Restaurant, la inspección de apoyos y el recorrido jugable. No se abrió Unity ni se editaron escenas, arte o metadatos.
