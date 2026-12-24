# QA_AYUDANTE_TAREAS — Revisión, Corrección y Pruebas de Selección de Tareas del Ayudante

## 1. Alcance y Restricciones Respetadas
- **Archivos revisados**: `WorkerController.cs`, `WorkerManager.cs`, `DeliveryCounter.cs`, `KitchenActor.cs`, `Table.cs`, `WorkerOrderPriority.cs`, `WorkerPolicySO.cs`, `RestaurantOperatingManager.cs`.
- **Restricciones cumplidas**:
  - Sin ejecución de Unity, sin comandos `git` destructivos ni `commit/push/add`, sin borrar archivos ni modificar arte, escenas, `SaveData`, recompensas o fórmulas de economía.
  - Intactos `MovementStuckDetector` y `_stuckTracker`, velocidades, paciencia y fórmulas.
  - Cumplimiento estricto de **R19** (`ReleaseReservations()` limpia `isCleaningReserved` e `isOrderTakingReserved` en la mesa y llama a `GetComponent<KitchenActor>()?.CancelTask()`).

---

## 2. Hallazgos Reales de Jugabilidad y Correcciones Aplicadas

### H1 — Ayudante quieto cuando `MiseEnPlacePlanner` está activo pero sin etapas ejecutables
- **Dónde**: `Assets/_Projet/Scripts/Workers/WorkerController.cs` (`CheckForWork`).
- **Problema**: Cuando `MiseEnPlacePlanner.Instance.IsExecuting` era `true` y `TryExecuteNextMiseEnPlaceStage()` devolvía `false`, `CheckForWork()` ejecutaba un `return;` temprano. Esto dejaba al ayudante completamente quieto (`Idle`) aunque hubiera platos listos en `DeliveryCounter`, mesas sucias o pedidos por tomar. Además, `MiseEnPlace` se evaluaba antes de entregar platos listos al cliente.
- **Corrección**:
  - Se extrajo la decisión de prioridad a `WorkerController.DecideNextTaskKind(...)` (`DeliverDish` -> `CollectStation` -> `CollectAppliance` -> `MiseEnPlace` -> `TakeOrder` -> `CleanTable` -> `CookOrder` -> `AutonomousPrep`).
  - En `CheckForWork()`, entregar platos listos (`DeliverDish`) y recoger estaciones/electrodomésticos pasan antes que `MiseEnPlace`, y cuando `TryExecuteNextMiseEnPlaceStage()` devuelve `false` ya no hace `return;` temprano sino que continúa evaluando toma de órdenes, limpieza, cocina y preparación.

### H2 — Ayudante quieto si `BuildManager.Instance` es nulo o si `currentState` quedó desincronizado
- **Dónde**: `Assets/_Projet/Scripts/Workers/WorkerController.cs` (`FindMatchingOrderAndDish`, `FindDirtyTable`, `TickWork`).
- **Problema**:
  - `FindMatchingOrderAndDish` y `FindDirtyTable` dependían exclusivamente de `BuildManager.Instance.activeFurniture` (a diferencia de `FindTableNeedingOrderTaking`, que ya consultaba `Table.ActiveTables`).
  - `FindDirtyTable` tampoco filtraba `table.tableState != TableState.Cleaning`, pudiendo intentar limpiar una mesa que ya estaba en estado `Cleaning`.
  - En `TickWork`, si `activeTaskRoutine == null && !kitchenControlled && carryingDish == null && currentState != WorkerState.Idle`, el ayudante no volvía a `CheckForWork()`.
- **Corrección**:
  - Se agregó `EnumerateActiveTables()` que combina `BuildManager.Instance.activeFurniture` y `Table.ActiveTables` sin duplicados.
  - `FindDirtyTable` excluye `TableState.Cleaning`.
  - `TickWork` llama a `ReleaseReservations()` si `currentState != WorkerState.Idle` sin tarea ni plato en mano antes de llamar a `CheckForWork()`.
  - Se eliminó la guarda redundante `HasMoreUrgentOrder` en `CheckForWork()` (ya resuelta por `FindMatchingOrderAndDish` con `WorkerOrderPriority.Compare`), que podía hacer saltar una entrega lista y caer a limpieza.

### H3 — Reserva de entrega mal evaluada al interrumpir tarea antes del pickup (`ReleaseReservations`)
- **Dónde**: `Assets/_Projet/Scripts/Workers/WorkerController.cs` (`ReleaseReservations`, `CheckForWork`, `DeliveryTaskRoutine`).
- **Problema**:
  - Durante la entrega, `currentlyReservedTable` era `null`, por lo que `IsDeliveryOrderStillValid(currentlyReservedTable, currentlyReservedDinerOrder)` siempre devolvía `false` aunque el comensal siguiera esperando en su mesa.
  - Además, `currentlyReservedDinerOrder.isDeliveryReserved = false` se limpiaba *después* de consultar `DeliveryCounter.Instance.IsRecipeStillNeeded(...)`, provocando que un pedido válido fuera ignorado y el plato se enviara innecesariamente a conservación en frío.
- **Corrección**:
  - Se agregó `currentlyReservedDeliveryTable` para validar `IsDeliveryOrderStillValid(reservedDeliveryTable, reservedOrder)` con la mesa real de entrega.
  - Se liberan `reservedDish.isReserved = false` y `reservedOrder.isDeliveryReserved = false` antes de evaluar `IsRecipeStillNeeded(...)`.

### H4 — Reservas colgadas al cerrar el restaurante
- **Dónde**: `Assets/_Projet/Scripts/Managers/WorkerManager.cs` (`Start`, `OnDestroy`, `HandleOperatingPhaseChanged`, `ReleaseAllWorkerReservations`).
- **Problema**: Ni `WorkerManager` ni `WorkerController` escuchaban `RestaurantOperatingManager.OnOperatingPhaseChanged`. Al pasar el restaurante a `RestaurantOperatingState.Closed`, un ayudante con reserva de mesa o plato pendiente podía dejarla colgada.
- **Corrección**: `WorkerManager` se suscribe a `RestaurantOperatingManager.Instance.OnOperatingPhaseChanged` y al recibir `RestaurantOperatingState.Closed` ejecuta `ReleaseAllWorkerReservations()` sobre todos los `activeWorkers`.

### H5 — Exclusión mutua Jugador vs Ayudante y entrega a mesa correcta
- **Verificación**:
  - Tanto `KitchenActor.TryFindReadyOrder` como `WorkerController.FindMatchingOrderAndDish` verifican `!order.isServed && !order.isDeliveryReserved` y `!dish.isReserved`, y marcan ambos flags de forma síncrona antes de caminar.
  - `DeliveryTaskRoutine` valida en cada paso `MatchesCustomer(targetTable, customer, targetDish.recipeData)` (`customer.assignedTable == targetTable` y coincidencia de `recipeID`), impidiendo entrega a una mesa equivocada.

---

## 3. Pruebas EditMode Agregadas
Archivo creado: `Assets/_Projet/Scripts/Core/Editor/AyudanteTareasEditModeTests.cs`
- `DecideNextTaskKind_DeliversReadyDishBeforeCleaningOrPrepOrOrderTaking`
- `DecideNextTaskKind_FallsThroughToCleaningWhenNoDeliveryOrOrdersAndMiseEnPlaceBlocked`
- `PlayerAndWorker_DoNotReserveSameDishOrSameOrder`
- `ReleaseReservations_ClearsTableFlagsAndDeliveryReservations_R19`
- `ReleaseReservations_ValidOrderLeavesDishOnCounterForReassignment`
- `WorkerManager_ClosingRestaurant_ReleasesAllWorkerReservations`
- `FindMatchingOrderAndDish_And_FindDirtyTable_WorkWithoutBuildManager`

---

## 4. Verificación de Compilación (`precompila.py`)
Comando ejecutado: `python Reports/Dispatch/precompila.py`
Resultado (código de salida `0`):
- `Assembly-CSharp`: **0 errores** (7 archivos nuevos)
- `Assembly-CSharp-Editor`: **0 errores** (111 archivos nuevos)
- `Jugador-PC`: **0 errores** (7 archivos nuevos)
- `Jugador-Android`: **0 errores** (7 archivos nuevos)
