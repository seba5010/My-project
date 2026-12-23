# Villa del Chef · Correcciones 1, 4 y 8

- **1 · SaveManager.** Se exige una estadística explícita de economía, jugador o reloj (incluso cero), o algún dato de identidad o progreso reconocido, como inventario, muebles, platos o campaña. Se admiten partidas sin versión. Un objeto vacío, metadatos solos o listas vacías activan la recuperación del `.bak`. Tanto la migración como el guardado vuelven a validar el principal antes de rotarlo.
- **4 · RestaurantBootstrap.** El arranque narrativo crea y conserva `StoryEpisodeService` solo si no encuentra uno, incluyendo objetos inactivos.
- **8 · DeliveryCounter y DishInstance.** Ambos tipos de depósito comparten una única emisión por cocción. Restaurar, devolver o recalentar un plato no publica `OnDishReady`, tampoco en desborde.

## Verificación

`SaveAndDishRecoveryEditModeTests.cs` añade ocho casos con API pública para recuperación, migración, conservación del respaldo y eventos de platos. Se compilaron sin ejecutar Unity ni las pruebas.

Roslyn .NET SDK 10.0.401 con referencias y analizadores Bee 1900b0aE, fuentes actualizadas y registros en `Temp/FixReview148/`. Ambos ensamblados terminaron con código 0 y **0 errores**. Una advertencia UAC1015 en `SaveData_CharacterAffinity.cs`. Para resolver CS0246 en `TutorialTargetIndicator.cs` se infirió el tipo de la variable local desde `GetComponent<UnityEngine.UI.Image>()`.

Sin cambios en `BuildManager.cs` ni arte.
