# Villa del Chef · Correcciones B2 y B7

22 de diciembre de 2026. Rutas de código relativas a `Assets/_Projet/Scripts/`.

## B2 · Plato listo en la estación

`Save/SaveData.cs:57` añade el campo opcional `CookingStationSaveEntry.readyDish` de tipo `ReadyDishSaveEntry`. Se mantiene la versión 16. En partidas anteriores se conserva el comportamiento de creación del plato y el temporizador de la estación. Sin fecha ni IDs guardados no se puede reconstruir la antigüedad exacta ni acreditar una misión por coincidencia de receta.

`Cooking/CookingStation.cs:458-534` captura el plato en estado `DishReady`. Al restaurar comprueba la receta y recupera mediante `RestoreThermalState` el estado, calor, recalentamientos y fecha original. También conserva `kitchenMasteryCredited`. El tiempo de gracia y la decisión de quemar el plato siguen las reglas existentes.

Los IDs proceden de `QuestManager.GetLinkedQuestIDs`. Si la estación carga primero, conserva los IDs incluso ante otro guardado. Al finalizar la carga de misiones, `Managers/QuestManager.cs:214-215` solicita a las estaciones activas que registren los vínculos mediante `RestoreDishLinks`. Una estación desactivada lo reintenta al habilitarse. Se reutilizan la validación y el consumo único de FIX_PLATOS_MISION.

## B7 · Historia 11, Mano de chef

`Managers/QuestManager.cs:1819-1823` sincroniza los objetivos de tipo `ReachTotalMasteryStars` al activarse o recargarse. El progreso inicial llega como máximo al objetivo, nunca reduce el valor registrado y aprovecha el aviso existente al quedar lista para cobrar. El cobro sigue siendo manual.

`Managers/RecipeMasteryManager.cs:118-166` consulta el gestor si ya cargó la misma partida. Si todavía no cargó o conserva otra partida, lee los registros del guardado actual con la misma lógica de carga y suma. Conserva el mayor progreso por receta duplicada, la compatibilidad con `preparationCount` y los umbrales originales. No se modificaron fórmulas ni assets.

## Verificación

`Core/Editor/PendientesB2B7EditModeTests.cs` aporta siete casos EditMode.

- Dos recorridos de guardado JSON, recarga y entrega con distinto orden de carga, plato fresco o recalentado, otra misión de la misma receta y consumo único del vínculo.
- Una partida antigua sin el campo opcional.
- Tres activaciones de Historia 11 con 3, 5 y 6 estrellas, incluidas filas duplicadas, progreso antiguo y comprobación de que el aviso no se repite al recargar.
- Un cambio de partida con Historia 11 ya aceptada a cero y el gestor de maestría todavía asociado a la partida anterior.

Roslyn externo del SDK .NET 10.0.401, C# 9. Se reutilizaron las referencias y símbolos de `Temp/PlatosMisionRoslyn/Correccion2/` y se añadieron las fuentes nuevas. El editor se compiló contra la DLL de ejecución recién generada. Respuestas, registros y ensamblados en `Temp/B2B7Roslyn/`.

| Ensamblado | Salida | Errores | Advertencias |
| --- | ---: | ---: | ---: |
| Assembly-CSharp | 0 | 0 | 55 |
| Assembly-CSharp-Editor | 0 | 0 | 0 |

Ninguna advertencia corresponde a los archivos modificados. Los siete casos se compilaron y quedan pendientes de ejecución en Unity. No se abrió Unity.
