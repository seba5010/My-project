# FIX_PASS140 — Diagnóstico y Corrección de 7 Fallas (Pasada 140)

## Resumen de Precompilación (`python Reports/Dispatch/precompila.py`)
- `Assembly-CSharp`: 0 errores (7 archivos nuevos)
- `Assembly-CSharp-Editor`: 0 errores (168 archivos nuevos)
- `Jugador-PC`: 0 errores (7 archivos nuevos)
- `Jugador-Android`: 0 errores (7 archivos nuevos)

---

## Análisis y Correcciones por Falla

### 1. `GanchosSfxServicioEditModeTests.PlayServiceSfx_CuandoClipFalta_SegundaLlamadaNoRepiteCargaDeResources`
- **Síntoma**: `Expected: 1, But was: 0` en `audio.ServiceSfxResourceLoadCount` tras la primera llamada a `PlayServiceSfx(ServiceSfx.CustomerArrived)`.
- **Causa real**: No fue un bug de producción ni de `ArranqueEscenasEditModeTests`. La prueba nueva `GamepadEditModeTests.SimulatedGamepad_StartAndNorth_OpenPauseAndTogglePhone` (que se ejecuta alfabéticamente justo antes de `GanchosSfxServicioEditModeTests`) abre la pausa mediante `pause.ProcessEscapeAndBack(..., startPressedOverride: true, ...)`, lo que activa `AudioManager.MenuPaused = true`. `GamepadEditModeTests.TearDown()` limpiaba `PauseMenuUI.instance` por reflexión sin restaurar `AudioManager.MenuPaused` ni `AudioManager.backgroundSuspended`. Al quedar `AudioManager.PlaybackPaused == true`, `AudioManager.PlayServiceSfx` retornaba en la primera línea sin invocar `GetCachedServiceSfxResource`.
- **Corrección**: En [GamepadEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/GamepadEditModeTests.cs), `SetUp()` guarda y limpia `AudioManager.MenuPaused` y `AudioManager.backgroundSuspended`, y `TearDown()` los restaura. No se modificó `GanchosSfxServicioEditModeTests.cs` ni `AudioManager.cs`.

---

### 2. `GamepadEditModeTests.SimulatedGamepad_StartAndNorth_OpenPauseAndTogglePhone`
- **Síntoma**: `Unhandled log message: '[Error] Failed setting EventSystem.current to unknown EventSystem'` en `GamepadEditModeTests.cs:183`.
- **Causa real**: En EditMode, al crear `EventSystem` con `new GameObject(..., typeof(EventSystem))`, `OnEnable()` no se ejecuta automáticamente, por lo que la instancia no queda registrada en `EventSystem.m_EventSystems`. Asignar `EventSystem.current = createdEventSystem` emitía el `LogError` de Unity.
- **Corrección**: En [GamepadEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/GamepadEditModeTests.cs), `SetUp()` crea el `EventSystem` cuando `EventSystem.current == null` y lo registra en `EventSystem.m_EventSystems` antes de asignarlo a `EventSystem.current`; `TearDown()` lo remueve del registro, restaura `EventSystem.current` y destruye el `GameObject` vía `spawned`.

---

### 3. `JornadaCompletaEditModeTests.JornadaCompleta_AperturaLlegadaPedidoCoccionEntregaPagoSalidaCierreYResumen`
- **Síntoma**: `Expected: False, But was: True` en `Assert.IsFalse(table.isReserved)` (línea 373).
- **Causa real (bug de producción)**: Cuando un comensal termina de comer y se retira, `CustomerController.ReleaseSeatAndMeal(hadEaten: true)` llama a `assignedTable.MarkDirty()`. `Table.MarkDirty()` limpiaba `currentCustomer = null`, `isCleaningReserved = false`, `isOrderTakingReserved = false` y liberaba las sillas (`chair.SetOccupied(false)`), pero omitía limpiar `isReserved = false`. (Las nuevas llegadas ya quedan bloqueadas por `needsCleaning = true` y `tableState = TableState.Dirty`).
- **Corrección (producción)**: En [Table.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Table.cs#L1788-L1796), se añadió `isReserved = false;` dentro de `Table.MarkDirty()`.

---

### 4. `JornadaCompletaEditModeTests.CierreConClientesYAyudante_SinEstadosHuerfanos`
- **Síntoma**: `Expected: Idle, But was: Preparing` en `Assert.AreEqual(StationState.Idle, station.currentState)` (línea 439).
- **Causa real (bug de producción)**: Al cerrar el restaurante (`TickClosing`), `WorkerManager.ReleaseAllWorkerReservations()` llama a `WorkerController.ReleaseReservations()`. Dicho método solo invocaba `kitchenActor.CancelTask()` si `kitchenActor.IsBusy || kitchenControlled || kitchenActor.CarriedDish != null`. Si una `CookingStation` tenía `TaskOwner == kitchenActor` reservado directamente (por ejemplo vía `station.ReservePreparation(workerActor, recipe)` sin rutina activa en `KitchenActor`), `IsBusy` era `false` y `kitchenActor.station` era `null`, dejando la estación en `StationState.Preparing` con `TaskOwner` asignado.
- **Corrección (producción)**: En [WorkerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Workers/WorkerController.cs#L257-L276), `ReleaseReservations()` ahora también recorre `CookingStation.allActiveStations` y ejecuta `station.ReleaseTask(kitchenActor)` para cualquier estación cuyo `TaskOwner == kitchenActor`.

---

### 5, 6 y 7. `MisionesRecompensasEditModeTests` (3 fallas)
1. **`ClaimInPhoneAndDoubleTapOrReopen_PaysExactGoldAndReputationOnceOnly` (línea 265)**: `QuestHUDTrackerUI debe mostrar el toast al cobrar. Expected: True, But was: False`.
   - **Causa real**: En `MisionesRecompensasEditModeTests.SetUp()`, `trackerGO` se creaba con `SetActive(false)` para invocar `Awake`/`Start` manualmente y nunca se reactivaba. `QuestHUDTrackerUI.IsRewardToastVisible` comprueba `rewardToastPanel.gameObject.activeInHierarchy`, que resultaba `false` al estar desactivado el padre.
   - **Corrección**: Se agregó `trackerGO.SetActive(true);` tras `InvokeNonPublic(trackerUI, "Start");` en [MisionesRecompensasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/MisionesRecompensasEditModeTests.cs).
2. **`HigherLevelQuests_DoNotAppearBeforeRequiredLevel_AndCityMissionsRemainLocked` (línea 356)** y **`ExpiredDailyQuestsAndDeliveredPhoneOrders_AreCleanedUp` (línea 375)**: `Expected: not null, But was: null` para `daily_rest_test` y `daily_day1`.
   - **Causa real**: En `MisionesRecompensasEditModeTests.SetUp()`, `questManager.allQuests` estaba vacío cuando se invocó `QuestManager.Start()`, lo que provocó que `Start()` cargara todas las misiones reales desde `Resources/Quests` y ejecutara `ReloadQuestsFromSave()` -> `EnsureDailyQuests(1)`, poblando `saveManager.CurrentSave.dailyQuestIDs` con 3 diarias reales y fijando `dailyQuestsDay = 1`. Luego, al asignar los `QuestSO` de prueba y llamar a `ReloadQuestsFromSave()` / `EnsureDailyQuestsForDay(1, ...)`, `EnsureDailyQuests` veía `sameDay && hasDailyIds` y retornaba temprano intentando restaurar los IDs reales (ausentes del pool de prueba).
   - **Corrección**: En `MisionesRecompensasEditModeTests.SetUp()` de [MisionesRecompensasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/MisionesRecompensasEditModeTests.cs), tras `InvokeNonPublic(questManager, "Start");`, se limpian `questManager.allQuests`, `questManager.activeQuests`, `save.quests`, `save.dailyQuestIDs`, `save.dailyCompletedQuestIDs` y `save.dailyQuestsDay = 0` para aislar cada prueba.
