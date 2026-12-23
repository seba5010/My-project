# Horno a leña y Huerto · 18 de diciembre de 2026

## Partida nueva

R15, el plano, la escena 02_Restaurant, BuildManager y las herramientas de generación y reparación usan Station_MesonSur, un kitchen_worktop de dos casillas en (17,1). El mesón de preparación sigue en (16,5). PositionOf admite la fila para distinguirlos y mantiene el norte por defecto. La reparación de anclajes diferencia ambas superficies. KitchenModuleJoin comparte el borde del industrial con el mesón y conserva ambos frentes. La continuidad se recalcula al retirar el mesón.

Conservé el [candidato de 64 × 64](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesRediseno/station_horno.png) del rediseño anterior. Revisé el PNG sin integrarlo ni modificar metadatos.

## Compra y guardado

Elegí el catálogo para conservar las seis parcelas del patio y no introducir una estación fuera de la grilla de cocina. BuildUI consulta ExpansionManager y actualiza el catálogo con OnExpansionUnlocked para exp_crops. BuildManager valida al seleccionar y al pagar. Amelia aplica la misma condición. Incluí station_horno_stone porque comparte nombre e icono. Se conservan las unidades ya adquiridas, tanto colocadas como pendientes. El guardado con distribución sigue la ruta RestoreFromSave sin ejecutar el plano inicial ni cambiar su versión.

## Recetas

ProductionProfiles.CanCook ya acepta HornoIndustrial para Horno. RecipeManager y CookingStation usan esa comprobación tanto para ofrecer platos como para cocinarlos. Sigue funcionando al comprar el Huerto aunque el jugador no compre el horno a leña. No hubo cambios de recetas, fórmulas, tiempos ni precios.

El recuento directo en Resources/Recipes dio 18 recetas de horno, 7 con unlockLevel igual a 1, una de ellas oculta en V1. Difiere de las 10 iniciales comunicadas. Se comprueban las 18 sin filtrar por nivel. De 51 recetas visibles de nivel 1, 45 tienen estación en el plano y 6 tienen una elaboración en aparatos de catálogo de nivel 1 (juguera, cafetera, hervidor y tostadora). Estos aparatos requieren adquisición. La comprobación cubre estaciones, no acceso a ingredientes.

## Verificación

- Roslyn C# 9 con referencias y símbolos locales, juego y editor compilados sin errores. Archivos de respuesta y DLL en RoslynHorno.
- Lectura estática de la escena y los assets. 1306 identificadores de escena únicos, 15 posiciones del plano con GUID correcto y 24 casillas sin solapamientos. Cruce de las 51 recetas visibles iniciales con tipos de estación o recetas de elaboración y mobiliario.
- Pruebas añadidas o actualizadas en KitchenContinuityEditModeTests, CharacterAndRestaurantVisualRegressionTests, QuestAndKitchenCanonEditModeTests, KitchenPlanGeometryTests, QAValidationSuiteR01R13 y KitchenStarterQA. La muestra de guardado antiguo incluye un horno en (17,1) y un mesón reubicado.
- No ejecuté Unity. Quedan sin comprobar en el motor las pruebas EditMode, el montaje visual, la compra y la carga de partidas.
