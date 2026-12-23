# MANZANAS2 · Vicuña · 17 de diciembre de 2026

## Patio del Pueblito Artesanal

El builder de 05_Vicuna ubica el patio desde la fachada VIC-005. Con el frente del bake anterior, el zaguán queda entre X 50 y 52 desde Y 57 hasta 64 y el patio de 30 × 22 ocupa X [36,66), Y [64,86). La caja de la fachada se divide en dos jambas. Al crear el perímetro de 2026 se desactiva el antiguo WorldBounds_North de 00_World_Boundaries en Y 60,5 porque atravesaba el paso. Se conserva el límite norte exterior de 2026.

Tres talleres con techumbre al fondo muestran telar, greda y lapislázuli. A los lados quedan papayas y pisco con dulces. El circuito de adoquín rodea un pimiento central con bancas, faroles y macetas de lavanda. Los cinco módulos tienen toldo y colisión. Son elementos de ambientación sin vendedores ni compras. Si cambia la orientación o el ancho del portón, o aparece una reserva dentro del patio, el builder avisa con una excepción para evitar solapamientos.

## Casco y rendimiento

BlockPlan conserva los componentes cerrados de MANZANAS1 de al menos 120 celdas. Prolonga las fachadas registradas con crujías de 2 a 5 casillas cuando caben. Distribuye solares de 5 × 6 a 8 × 9 con tejado, pircas laterales o en L, parrón, galpón o pimiento por hash de posición. El adoquín cubre los intersticios y el suelo bajo los jardines. Conserva las reservas de calles, veredas, tiendas, paraderos, senderos, agua y plaza. Se prolonga el paso del terminal desde Y −25 hasta el acceso (78,−22).

Tilemap_PavimentoPatios recibe el suelo en una escritura por lote. Tilemap_Patios agrupa los módulos con su transformación de escala y pivote. Las cajas se asignan por centro a los sectores de 32 × 32 existentes. No hay Renderer individual por módulo.

## Inventario y arte

- Art/Environment/SectoresV1 aporta tejado_manzana_arcilla, tejado_manzana_ocre, pirca_baja_recta, pirca_baja_vertical, patio_parron, parronal_borde y galpon_huerto.
- Resources/Decorations aporta PlazaV2/adoquin, decor_arbol_pimiento, street_lamp_vicuna y decor_banca_vicuna. Art/Furniture/Plants aporta plant_lavanda. Se conserva facade_pueblito_artesanos_vicuna de Art/Exterior/Facades.
- Se revisaron los stall_* de Art/Exterior/Storefronts y los toldo_feria_* de SectoresV1. Faltaban las cinco mercancías específicas. Se dibujaron puesto_telares, puesto_greda, puesto_papayas, puesto_pisco_dulces y puesto_lapislazuli en Art/Environment/Manzanas2, con luz superior izquierda, madera biselada, tejido, mercancía y sombra de contacto. Dibujo a 384 × 320 y reducción Lanczos a 96 × 80 RGBA. Metadatos nuevos verificados en Single, 16 PPU, Point y sin compresión. El builder usa AssetDatabase, sin duplicados en Resources.
- [Lámina QA de los cinco sprites](../../QA_Arte/manzanas2_sprites.png) revisada a 3×.

## Comprobaciones y riesgos

- Roslyn del SDK .NET 10.0.401 con referencias Bee de 1900b0aE.dag, sin analizadores de Unity. Assembly-CSharp y Assembly-CSharp-Editor terminaron con código 0. Salidas temporales en Temp/M2.
- La lectura externa de las capas serializadas del bake anterior identificó 29 componentes cerrados con interior candidato. El rectángulo del patio y su conexión no cruzaron calles, veredas, senderos, agua ni fachadas de relleno de ese bake. Es una comprobación previa, sin medición de píxeles del resultado final.
- Nueva prueba EditMode Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral. Recompone las cuadras desde las capas, exige al menos 75 % de cobertura por superficie en celdas, comprueba huellas completas contra calzada y vereda, cuenta techos y puestos y recorre el zaguán hasta los cinco mostradores con radio 0,35.
- Pendiente en la sesión licenciada de Claude. Ejecutar BuildVicunaCity2026Batch y EditMode, capturar el conjunto y el patio, probar el acceso desde Gabriela Mistral y el giro del terminal. Revisar la visibilidad del personaje bajo el arco, la escala de pircas y crujías estrechas, las capas de interior estáticas de noche y el coste físico de las cajas adicionales. La cobertura lógica incluye superficies pavimentadas y no mide transparencias de los sprites.
- Esta pasada no abrió Unity, no ejecutó tests de Unity ni modificó escenas, sprites existentes o sus metadatos. Sin commit ni push.
