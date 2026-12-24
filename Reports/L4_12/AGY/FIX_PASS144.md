# FIX_PASS144 — Diagnóstico y Corrección de `GuardarYRecargar_ConEstacionCocinandoYLista_NoDuplicaNiPierdePlato`

## 1. Falla reportada (Pass 144)

Archivo de detalle: `Reports/L4_12/pass144/fallas_detalle.txt`

```
VillaDelChef.EditorTests.CoccionEstadosEditModeTests.GuardarYRecargar_ConEstacionCocinandoYLista_NoDuplicaNiPierdePlato
  Expected: 1
  But was:  0

at VillaDelChef.EditorTests.CoccionEstadosEditModeTests.GuardarYRecargar_ConEstacionCocinandoYLista_NoDuplicaNiPierdePlato () [0x00183] in D:\escritorio\juego creado\My project\Assets\_Projet\Scripts\Core\Editor\CoccionEstadosEditModeTests.cs:423
```

## 2. Causa real

**Es una falla de la prueba en EditMode, no un bug de producción.**

1. En producción (PlayMode), al instanciar o activar un `CookingStation`, Unity ejecuta automáticamente `CookingStation.OnEnable()`, lo que registra la estación en `CookingStation.allActiveStations`. Cuando `SaveManager` guarda la partida, invoca `CookingStation.PopulateAllStationsSaveData(currentSaveData)`, que recorre `allActiveStations` y serializa todas las estaciones en estado `Cooking`, `DishReady` o `Burnt`/`Cleaning` (incluyendo `readyDish = s.CaptureReadyDish()`). Al recargar la escena, la instancia previa se destruye (`OnDisable()` la elimina de `allActiveStations`) y la nueva estación ejecuta `RestoreStationState(SaveManager.Instance.CurrentSave)`, restaurando el plato listo en `RestoreReadyDish(recipe)`.
2. En `CoccionEstadosEditModeTests.cs`:
   - `CookingStation` no tiene `[ExecuteAlways]` ni `[ExecuteInEditMode]`, por lo que en pruebas **EditMode** (`Application.isPlaying == false`), `AddComponent<CookingStation>()` **no** invoca `OnEnable()` automáticamente.
   - El helper `CreateStation(...)` no invocaba `InvokeLifecycle(station, "OnEnable")` (a diferencia de `CreateManager` y `CreateActor`, que sí invocan `Awake`).
   - Como resultado, `CookingStation.allActiveStations` permanecía vacío (`Count == 0`), haciendo que `CookingStation.PopulateAllStationsSaveData(mockSave.CurrentSave)` retornara inmediatamente sin guardar ninguna estación, y la aserción de la línea 423 (`Assert.AreEqual(1, mockSave.CurrentSave.activeCookingStations.Count);`) fallara con `Expected: 1, But was: 0`.
   - Adicionalmente, al habilitar `OnEnable()` en `CreateStation(...)`, la prueba mantenía activas simultáneamente en `allActiveStations` las instancias anteriores (`station`, `stationReloaded`, `stationReadyReloaded`) con el mismo `instanceID = "qa_station_save_1"` y la misma celda `(8, 0)`, lo que habría provocado entradas duplicadas en `activeCookingStations` al volver a guardar en `DishReady` y que `RestoreStationState` tomara la primera entrada (`Cooking`) en lugar de la última (`DishReady`).

## 3. Cambios realizados

Se modificó únicamente `Assets/_Projet/Scripts/Core/Editor/CoccionEstadosEditModeTests.cs`:
- En `CreateStation(...)`: se agregó `InvokeLifecycle(station, "OnEnable");` para registrar la estación en `CookingStation.allActiveStations` en EditMode, replicando el ciclo de vida real.
- En `GuardarYRecargar_ConEstacionCocinandoYLista_NoDuplicaNiPierdePlato`: se simuló la descarga de escena invocando `InvokeLifecycle(..., "OnDisable")` y `UnityEngine.Object.DestroyImmediate(...gameObject)` sobre `station` antes de crear `stationReloaded`, y sobre `stationReloaded` antes de crear `stationReadyReloaded`, evitando colisiones de `instanceID` en `allActiveStations`.

No se modificaron archivos de producción (`SaveData.cs`, `SaveManager.cs`, `CookingStation.cs`, `QuestSO.cs`, etc.), ni arte ni escenas.

## 4. Verificación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`, duración `12s`):

- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (172 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
