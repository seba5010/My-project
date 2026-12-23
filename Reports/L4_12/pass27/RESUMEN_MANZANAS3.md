# MANZANAS3 · Vicuña · 17 de diciembre de 2026

## Distribución

En PlazaCompositionBuilder.VicunaCity2026.cs, BlockPlan.Populate usa las fachadas registradas por MANZANAS1 como origen de los lotes. Cada frente toma el mayor tramo libre de su primera fila trasera. Las fachadas avanzan por turnos una fila perpendicular a la calle hasta encontrar otra parcela, una reserva o el límite del interior. El orden de registro resuelve empates. Se eliminó el barrido que sembraba tejados independientes en los huecos.

La crujía frontal ocupa el ancho disponible y comparte tono con las de la misma alineación. El ala lateral gira el caballete 90° conservando el centro y el pivote. Desde ocho casillas de ancho se añade la segunda ala. Los fondos de tres filas o menos y las franjas de una sola casilla de ancho quedan como crujías sin patio. Una fachada sin espacio detrás conserva su reserva. Los huecos irregulares entre solares quedan embaldosados.

El suelo privado reutiliza PlazaV2/adoquin con tinte de greda en un Tile independiente. El Pueblito conserva su adoquín original, el zaguán y pisco_dulces en dy 4. Se reutilizan pircas, parrones, pimientos y galpones con el nombre Interior_galpon_patio. No hizo falta arte nuevo ni lámina de sprites. Se mantienen las capas Tilemap_Patios y Tilemap_PavimentoPatios, la escritura agrupada del piso y las cajas sólidas por módulo bajo sectores de 32 × 32.

## Evidencia y límites

- Roslyn del SDK .NET 10.0.401 con referencias Bee 1900b0aE.dag, sin analizadores Unity. Assembly-CSharp y Assembly-CSharp-Editor compilaron con salida 0, con advertencias. Archivos temporales en Temp/M3. git diff --check pasó en ambos archivos C#.
- Simulación externa orientativa sobre el bake anterior. Se reconstruyó el interior desde pavimento y cajas de techos, se infirieron normales de fachadas genéricas por contacto con calle o vereda y se simuló el reparto por turnos. En 29 cuadras se contaron 321 componentes de techo anteriores y 59 estimados. La estimación omite frentes POI y techos de talleres del mercado, y puede resolver esquinas de otra forma. No es una medición del bake final.
- Nueva prueba EditMode Manzanas3_TechosConcentradosEnPocosBloquesPorCuadra en VicunaCity2026EditModeTests.cs. Reconstruye las cuadras cerradas desde calles y veredas y mide las huellas de las cajas por vecindad de cuatro lados. Para cuadras de al menos 120 celdas con 100 o más de techo exige como máximo nueve componentes y al menos 80 % de la superficie en los cuatro mayores. Exige al menos 20 cuadras evaluadas. El margen contempla reservas y talleres. No mide píxeles transparentes.
- Claude debe ejecutar BuildVicunaCity2026Batch y EditMode, incluidos Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral, RestaurantFrontage_…_NoOldHuertoRemnants y la nueva prueba. Revisar la vista general, juntas de teja, patios estrechos, color de greda, tránsito del Pueblito y terminal, y coste de las cajas por sector.
- No se lanzó Unity ni se editaron escenas, sprites o metadatos. Sin operaciones de escritura en Git.
