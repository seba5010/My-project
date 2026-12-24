# FIX_PASS134_AGY

## Resumen
Corrección de las 7 fallas reportadas en `Reports/L4_12/pass134/fallas_detalle.txt` sin ejecutar Unity, sin modificar `SaveManager.cs`, `SaveData.cs` ni `QuestSO.cs`, y verificando 0 errores mediante `python Reports/Dispatch/precompila.py`.

## 1. Regresión en `FarmingManager.RestorePlotFromSave` (`HuertoFix2EditModeTests.Requirement2_RestorePlotFromSave`)
- **Archivo modificado**: `Assets/_Projet/Scripts/Managers/FarmingManager.cs`
- **Causa raíz**: El respaldo por coordenadas (`gridX`/`gridY`) exigía `p.plotIndex <= 0`. Un guardado antiguo sin coincidencia de `plotIndex` pero con `plotIndex` arbitrario (p. ej. `99` en la prueba `Requirement2_RestorePlotFromSave_PrioritizesPlotIndexForRow2AtZeroZero_AndFallsBackToGridForOldSaves` con coordenadas `(8, 17)`) quedaba excluido del respaldo legacy.
- **Solución aplicada**:
  - Se mantiene la búsqueda prioritaria por `p.plotIndex == plot.plotIndex`.
  - Cuando no hay coincidencia por `plotIndex` y la parcela de escena tiene coordenadas no nulas (`plot.gridPosition.x != 0 || plot.gridPosition.y != 0`), el respaldo por `gridX`/`gridY` busca entradas con las mismas coordenadas que **no pertenezcan por `plotIndex` a otra parcela activa** en `activePlots` (`!activePlots.Exists(ap => ap != null && ap != plot && ap.plotIndex == p.plotIndex)`).
  - De este modo, las parcelas 3, 4 y 5 que comparten `(0, 0)` nunca copian el cultivo de otra parcela, y los guardados antiguos con coordenadas no nulas y sin coincidencia de `plotIndex` vuelven a restaurarse por `gridX`/`gridY`.

## 2. Fallas en `MenuPartidasEditModeTests` (A1, A2, B, C, D, E)
- **Archivo modificado**: `Assets/_Projet/Scripts/Core/Editor/MenuPartidasEditModeTests.cs`
- **Causa raíz**:
  1. `MockSaveManager` sobrescribía `CurrentSave` y `SaveData` con un campo privado `mockData`, dejando `SaveManager.currentSaveData` en `null`. Como `SaveManager.CanContinueGame()`, `GetTargetGameplayScene()` y `StartNewGame()` leen y modifican `currentSaveData` directamente, `CanContinueGame()` devolvía siempre `false` en las pruebas (ocultando/deshabilitando `continueButton`, evitando el modal de confirmación y el modal de respaldo, y dejando 0 cargas de escena en `A2` y `D`).
  2. La suite no fijaba `SaveManager.ForceIgnoreBatchModeForTests`, `_applicationQuitting = false`, `saveFilePath` en el mock ni el gancho `SceneAvailability.CanLoadForTests` para aislar la disponibilidad de escenas en EditMode.
- **Solución aplicada**:
  - Se eliminó el sombreado `mockData` en `MockSaveManager` para que `CurrentSave` y `SaveData` usen `currentSaveData` de `SaveManager`.
  - En `CreateMockSave`, se inyecta `saveFilePath` mediante reflexión sobre `typeof(SaveManager)`.
  - En `SetUp`/`TearDown`, se configura y restaura `SaveManager.ForceIgnoreBatchModeForTests = true`, `_applicationQuitting = false` y `SceneAvailability.CanLoadForTests = _ => true` mediante reflexión.

## 3. Verificación
- Comando ejecutado tras la última edición: `python Reports/Dispatch/precompila.py`
- Resultado (código de salida `0`):
  - `Assembly-CSharp`: 0 errores (7 archivos nuevos)
  - `Assembly-CSharp-Editor`: 0 errores (161 archivos nuevos)
  - `Jugador-PC`: 0 errores (7 archivos nuevos)
  - `Jugador-Android`: 0 errores (7 archivos nuevos)
