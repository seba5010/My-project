# QA_CIERRE_DIA — Auditoría del flujo de cierre de jornada (`02_Restaurant`)

Fecha: 2026-12-24
Alcance: Revisión estática de código, correcciones mínimas sobre bugs confirmados y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/CierreDiaEditModeTests.cs` (sin ejecutar Unity).

---

## 1. Resumen de revisión por área

1. **Cierre del restaurante (letrero ABIERTO/CERRADO) con clientes activos (`RestaurantOperatingManager`, `HUDController`, `RestaurantHUDPresentation`)**:
   - `CloseRestaurant()` transiciona a `Closing` cuando `HasActiveCustomers` es verdadero (mostrando `CERRANDO` en el HUD) y bloquea inmediatamente la admisión (`IsOpen == false`).
   - Cuando se cumple `closingMinutes` en `TickClosing()`, solicita la salida de los comensales (`RequestClosingExit()`), libera reservas del ayudante y tras `exitGraceSeconds` fuerza `FinishDeparture()`. Al quedar `ActiveCustomerCount == 0`, `CompleteCloseIfEmpty()` transiciona a `Closed`.
2. **Clientes que siguen llegando tras el cierre (`CustomerManager`)**:
   - `SpawnLoop()` verifica `RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen`, y tanto `CreateSingleCustomerInstance()` como `TrySpawnCustomerParty()` validan `CanAdmitCustomers()`, el cual exige `IsOpen == true`. No se admiten nuevos clientes ni grupos durante `Closing` ni `Closed`.
3. **Resumen del día (`DayStatsTracker`, `DaySummaryUI`, `ShiftSummaryService`)**:
   - **Bug confirmado #1** en `DaySummaryUI.cs`: `lastShownDay` no se reiniciaba al abrir un nuevo turno (`RestaurantOperatingState.Open`), por lo que abrir y cerrar el restaurante más de una vez en el mismo día de juego impedía mostrar `DaySummaryUI` a partir del segundo cierre.
   - `DayStatsTracker` reinicia contadores únicamente en apertura real (`Opening -> Open`), deduplica sesiones de clientes mediante `seenCustomerSessions` y registra el historial al completar `Closed`.
4. **Paso de medianoche (`WorldClockManager`) y reinicio de contadores**:
   - `AdvanceGameMinute()` al llegar a `1440` reinicia `currentMinutesOfDay = 0`, incrementa `currentDay`, refresca especiales diarios, llama `SyncToSave()` y dispara `GameEvents.TriggerNewDay(currentDay)`. Los contadores de servicio de `DayStatsTracker` se reinician al abrir el siguiente turno, evitando pérdida de métricas si un servicio cruza la medianoche.
5. **Ayudante con tareas o reservas al cierre (`WorkerManager`, `WorkerController`)**:
   - **Bug confirmado #2** en `WorkerController.cs` + `RestaurantOperatingManager.cs`: aunque `WorkerManager.HandleOperatingPhaseChanged(Closed)` y `TickClosing()` llaman a `ReleaseAllWorkerReservations()`, `WorkerController.CheckForWork()` no comprobaba el estado operativo del restaurante y volvía a iniciar tareas/reservas `0.4 s` después (`ThinkInterval`) estando `Closed` o en salida forzada de cierre.
6. **Comandas pendientes en `OrderBoardService` al cerrar**:
   - **Bug confirmado #3** en `OrderBoardService.cs`: `OrderBoardService` no estaba suscrito a `RestaurantOperatingManager.OnOperatingPhaseChanged`, por lo que comandas huérfanas o entradas previas en `_activeOrders` / `_readyDishes` podían permanecer activas tras alcanzar `RestaurantOperatingState.Closed`.
7. **Guardado al terminar el día (`RestaurantOperatingManager`, `SaveManager`)**:
   - `SetOperatingPhase` persiste `restaurantOpen = false` al cambiar la admisión (`Open -> Closing` o `Open -> Closed`), y `CompleteCloseIfEmpty()` vuelve a persistir al completar `Closing -> Closed` si `lastPersistFrame != Time.frameCount`.

---

## 2. Bugs confirmados y corregidos

1. **`DaySummaryUI` ocultaba el resumen en un segundo cierre del mismo día**
   - **Archivo**: `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`
   - **Causa**: `lastShownDay` quedaba fijado con el día actual tras el primer cierre y bloqueaba `Show()` si el jugador volvía a abrir y cerrar el mismo día.
   - **Corrección**: Reiniciar `lastShownDay = -1` cuando `HandleOperatingPhaseChanged` recibe `RestaurantOperatingState.Open`.

2. **`WorkerController` iniciaba nuevas tareas y reservas tras el cierre del restaurante**
   - **Archivos**: `Assets/_Projet/Scripts/Workers/WorkerController.cs`, `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
   - **Causa**: `CheckForWork()` no verificaba si `RestaurantOperatingManager.Instance` estaba en `Closed` o forzando salidas de cierre (`exitsRequested`), reactivando tareas después de `ReleaseAllWorkerReservations()`.
   - **Corrección**: Se expuso `IsForcingClosingExits` en `RestaurantOperatingManager` y se agregó guarda temprana en `WorkerController.CheckForWork()` cuando `State == Closed` o `IsForcingClosingExits`.

3. **`OrderBoardService` no cancelaba ni limpiaba comandas pendientes al cerrar el restaurante**
   - **Archivo**: `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
   - **Causa**: El servicio no escuchaba `RestaurantOperatingManager.OnOperatingPhaseChanged`.
   - **Corrección**: Suscripción a `RestaurantOperatingManager` (`AttachOperatingManager` / `DetachOperatingManager`) y método `CancelAllOrdersForClosing()` al recibir `RestaurantOperatingState.Closed`, finalizando comandas no cerradas como canceladas (`served = false`), limpiando `_activeOrders` y `_readyDishes` y notificando `OnOrdersChanged`.

---

## 3. Archivos modificados y creados

- Modificado: `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`
- Modificado: `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- Modificado: `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- Modificado: `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
- Creado: `Assets/_Projet/Scripts/Core/Editor/CierreDiaEditModeTests.cs`
- Creado: `Reports/L4_12/AGY/QA_CIERRE_DIA.md`

---

## 4. Pruebas EditMode agregadas

Archivo: `Assets/_Projet/Scripts/Core/Editor/CierreDiaEditModeTests.cs` (`[Category("QA_CIERRE_DIA")]`).
Usa `MockSaveManager` en memoria sin tocar disco, limpia singletons previos con `DestroyImmediate`, invoca `Awake`/`OnEnable` manualmente, prueba lógica directa sin corrutinas ni física y ejecuta `TearDown` con `try/finally`.

Casos implementados:
- `CloseRestaurant_WithActiveCustomers_EntersClosing_ThenClosesAndSavesWhenEmpty`
- `CustomerManager_BlocksNewArrivals_WhenClosingOrClosed`
- `DaySummaryUI_ShowsOnSecondShiftOfSameDay_AndStatsDoNotDuplicate`
- `WorldClockManager_MidnightCrossing_AdvancesDay_SyncsSave_AndFiresNewDay`
- `Worker_ReleasesReservationsOnClose_AndDoesNotStartNewWorkWhileClosed`
- `OrderBoardService_CancelsPendingOrders_WhenRestaurantCloses`

> **Nota**: No se ejecutó Unity ni el runner de pruebas por restricción explícita de la tarea; los tests quedan listos para compilación y ejecución en EditMode.
