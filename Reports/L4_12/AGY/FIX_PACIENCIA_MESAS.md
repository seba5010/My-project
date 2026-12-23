# Paciencia y mesas de Lucas y Amelia

22 de diciembre de 2026 · Revisión de los apartados B y C de `PENDIENTES_LANZAMIENTO.md`.

## Preparación según existencias

`Assets/_Projet/Scripts/Cooking/RecipePreparationTime.cs` conserva la entrada pública `ComputeSeconds(RecipeSO)` que usa el cliente. Cada pedido consulta inventario y almacenamiento en frío. Solo se conserva en caché el catálogo. Las cantidades se descuentan de una copia local con los alias del inventario.

El cálculo aprovecha primero las unidades listas, incluidas las refrigeradas. Para lo que falta, sigue las variantes desde el insumo disponible hasta el solicitado. Usa `thawedVariant` o, en su defecto, `previousStage` para descongelar y `washedVariant` para lavar. Si el descongelado ya produce el insumo lavado, solo suma la descongelación. La marca de congelación del almacén y la variante congelada del mismo lote cuentan una sola vez.

Se mantienen los 3 s de lavado genérico y los 8 s de descongelación del planificador. Una receta específica de fregadero para el mismo origen y destino sustituye al lavado genérico. Se conserva el criterio por lotes, sin estimar desplazamientos ni tiempos de compra. Sin gestores se mantiene la estimación de catálogo. No se modificaron las fórmulas de cocción, la paciencia base ni el multiplicador de desgaste de 0,6 mientras la cocina trabaja.

## Mesas colocadas antes de aceptar

`Assets/_Projet/Scripts/Managers/QuestManager.cs` comprueba los muebles activos al aceptar y al sincronizar el diario. Al recibir el evento de colocación vuelve a contar los muebles coincidentes, conserva el mayor progreso alcanzado y limita el recuento a la meta. Mover una mesa o repetir el evento no genera otra unidad ni otro aviso. El cobro sigue siendo manual.

| Encargo | Identificador exacto | Meta |
| --- | --- | --- |
| Lucas · `quest_lucas_01` | `table_bistro_small` | 1 |
| Amelia · `quest_amelia_01` | `table_round` | 1 |

Se reutiliza la sincronización del mesón de Lucas. Se omiten objetos inactivos y en destrucción. Los muebles pendientes de colocar no aportan progreso. No fue necesario cambiar `BuildManager`.

## Verificación

`Assets/_Projet/Scripts/Core/Editor/PacienciaYMesasEditModeTests.cs` contiene 14 casos EditMode. Incluyen existencias parciales, inventario combinado con refrigerador y congelador, variantes, tiempos específicos del fregadero, preparación intermedia, alias, aceptación con mesas previas, objetivos de una y dos unidades, eventos repetidos y progreso guardado en memoria.

Roslyn del SDK 10.0.401 con las referencias y constantes del proyecto. Registros y archivos de respuesta en `Temp/PacienciaMesasRoslyn/`.

| Alcance | Juego | Editor |
| --- | --- | --- |
| Fuentes de los proyectos y pruebas nuevas de este encargo (`Proyecto/`) | 0 errores | 0 errores |
| Con todos los archivos nuevos de pruebas (`./`) | 0 errores | 16 errores CS0117 en `PulidoC2EditModeTests.cs` |
| Mismo conjunto excluyendo únicamente `PulidoC2EditModeTests.cs` (`SinPulidoC2/`) | 0 errores | 0 errores |

El bloqueo del conjunto ampliado se debe a referencias de otra prueba a miembros internos o privados de `SaveManager` (`PersistentDataPathProviderForTests`, `EnsureDirectoryForTests`, `ForceIgnoreBatchModeForTests` y `SAVE_FILE_NAME`). Ambos archivos quedaron intactos. La compilación de juego emitió 58 advertencias ajenas a los archivos modificados. No se ejecutaron Unity ni las pruebas EditMode.
