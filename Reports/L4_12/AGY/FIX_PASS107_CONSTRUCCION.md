# FIX_PASS107_CONSTRUCCION

## Resumen
Análisis y corrección de las 5 fallas reportadas en `Reports/L4_12/pass107/editmode.xml` sin ejecutar Unity y respetando las restricciones de no modificar `SaveManager`, `RuntimeLifecycle`, `DeliveryCounter`, `QuestManager`, `HUDController`, arte, escenas, `SaveData` ni fórmulas de economía.

## Diagnóstico y Resolución por Caso

### 1. `BuildModeQASuiteEditModeTests.Case2_KitchenCorridorOccupiedCellAndOutsideWalls_AreBlockedForPlacementAndRotation` (línea 192)
- **Falla observada**: `Debe permitir colocar cocina en (9,1). Expected: True, But was: False`.
- **Clasificación**: Bug en **producción** (`Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs`).
- **Causa raíz**: En `KitchenModuleRules.Dimensions(FurnitureSO f)` (línea 85), la rama por defecto devolvía `new Vector2Int(Mathf.Max(2, f.sizeX), Mathf.Max(2, f.sizeY))`. Esto forzaba la profundidad de módulos `2x1` (como `stoveSO`, con `sizeX = 2, sizeY = 1`) a `2x2`. Al intentar colocar la cocina en `(9, 1)` sobre la pared sur, ocupaba también `y = 2`, invadiendo el corredor libre de cocina (`KitchenCorridorMinY = 2..4`), por lo que `BuildManager` rechazaba la colocación.
- **Corrección**: Se cambió `Mathf.Max(2, f.sizeY)` por `Mathf.Max(1, f.sizeY)` en `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs` (línea 85), preservando la huella canónica `2x1` en módulos de cocina y bloqueando correctamente la rotación `1x2` hacia `y = 2`.

### 2 y 3. `SuperficiesEditModeTests.CancelMove_RestoresSocketOccupant` (línea 245) y `SuperficiesEditModeTests.MovingTable_DetachesSurfaceObject_BeforeRelocating` (línea 287)
- **Fallas observadas**:
  - `CancelMove_RestoresSocketOccupant`: `Expected: True, But was: False` en `Assert.IsTrue(microwave.AwaitingSurface)`.
  - `MovingTable_DetachesSurfaceObject_BeforeRelocating`: `La mesa en movimiento se oculta mientras se recoloca. Expected: False, But was: True` en `Assert.IsFalse(table.gameObject.activeSelf)`.
- **Clasificación**: Bug de aislamiento en **la prueba vieja** (`Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs`).
- **Causa raíz**: `BuildManager.StartMovingObject` valida `IsBuildModeAllowedInActiveScene()` (R1/R37: solo `02_Restaurant` o escenas temporales EditMode sin nombre / `InitTestScene*`). Pruebas previas de la suite (`PhoneHUDVerificationEditModeTests`, `QuestAndKitchenCanonEditModeTests`, etc.) abren escenas no-restaurante (`05_Vicuna`, `Prototype`) con `OpenSceneMode.Single` sin restaurar una escena vacía al terminar, por lo que al llegar a `SuperficiesEditModeTests` la escena activa bloqueaba `StartMovingObject(table)` con retorno temprano. En contraste, `SellObject` y `StoreObject` no llaman a `IsBuildModeAllowedInActiveScene()`, por eso esas pruebas sí pasaban.
- **Corrección**: Se agregó `[SetUp]` en `Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs` usando `EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)` para garantizar aislamiento de escena sin debilitar la restricción R1/R37 de `BuildManager`.

### 4. `PacienciaYMesasEditModeTests.Accept_CountsPlacedOnce_AndMovingDoesNotDuplicate` (2 casos `required = 2`, línea 196)
- **Falla observada**: `Expected: 2, But was: 1` para `("quest_lucas_01","table_bistro_small",2)` y `("quest_amelia_01","table_round",2)`.
- **Clasificación**: Bug de temporización en **la prueba vieja** (`Assets/_Projet/Scripts/Core/Editor/PacienciaYMesasEditModeTests.cs`).
- **Causa raíz**: `QuestManager.ApplyQuestProgress` deduplica llamadas idénticas dentro del mismo `Time.frameCount` (`lastProgressFrame == Time.frameCount`). En EditMode `[Test]`, `Time.frameCount` no avanza entre llamadas. Tras el primer `NotifyPlacement()` (cuando `second` aún estaba inactivo y el conteo era `1`), la prueba activaba `second.SetActive(true)` y volvía a invocar `NotifyPlacement()` en el mismo `Time.frameCount`, activando la guarda anti-duplicado de `QuestManager`.
- **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/PacienciaYMesasEditModeTests.cs`, tras `second.SetActive(true)`, se reinicia `lastProgressFrame` a `-1` por reflexión para simular el frame siguiente de la segunda colocación, manteniendo intactas todas las aserciones y las dos llamadas consecutivas de verificación de no duplicación.

### 5. `QaPrimerArranqueEditModeTests.DobleToqueEnJugar_NoDisparaDobleCarga` (línea 191)
- **Falla observada en pass107**: `El primer toque en Jugar debe bloquear nuevas transiciones. Expected: True, But was: False` (con `InvalidOperationException` de `SceneManager.LoadSceneAsync` en EditMode en `MainMenuController.RequestScene`).
- **Clasificación**: Ya corregido en el árbol de trabajo actual (`MainMenuController.cs` + `QaPrimerArranqueEditModeTests.cs`).
- **Estado actual**: `MainMenuController.RequestScene` (líneas 417-422) ya intercepta `!Application.isPlaying && transitionForTests != null` después de fijar `sceneTransitionRunning = true` y deshabilitar los botones de transición (`SetTransitionButtonsInteractable(false)`), evitando que `LoadSceneAsync` falle en EditMode y reinicie `sceneTransitionRunning` a `false`. No requirió cambios adicionales.

## Archivos Modificados
- `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs`
- `Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/PacienciaYMesasEditModeTests.cs`
- `Reports/L4_12/AGY/FIX_PASS107_CONSTRUCCION.md`

## Nota de Verificación
No se ejecutó Unity ni el runner EditMode por restricción explícita de la tarea (`NO ejecutes Unity`).
