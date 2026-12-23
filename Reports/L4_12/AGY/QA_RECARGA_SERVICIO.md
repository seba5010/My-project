# QA_RECARGA_SERVICIO

## Alcance

Revisión estática (sin ejecutar Unity) de recarga/cierre de app en medio del servicio.
Archivos revisados: `CustomerController.cs`, `Table.cs`, `DeliveryCounter.cs`, `CookingStation.cs`, `SaveManager.cs` (solo lectura).
No se modificó `SaveData`, ni `PauseMenuUI`, `CustomerManager`, `WorkerManager`, `CharacterSO`.
No se ejecutó Unity, no se hicieron commits ni cambios de assets/escenas.

## Hallazgos

### 1) Cliente sentado que ya comió pero no pagó (BUG REAL CORREGIDO - parcial)

**Flujo verificado:** `CustomerController` marca `HadEatenMeal` y pasa a `Paying`, luego cobra (`TryBeginPayment` + economía/reputación/XP), marca el slot comido (`table.MarkSlotEaten`) y recién al salir marca la mesa sucia / libera referencias (`LeaveRestaurantRoutine`). El pago se confirma antes de la rutina de salida.

**Caso de recarga/cierre (reinicio de escena/app):** los `CustomerController` no se serializan en `SaveData`; al reiniciar la escena se pierden. La mesa sí persiste por `tableServings` (`Table.PopulateAllTablesSaveData` / `RestoreServingFromEntry`).

- Si el cierre ocurre **después** de `MarkSlotEaten` y después de que economía guardó, el slot queda persistido como `EmptyDirty`: al recargar la mesa queda sucia (limpiable), no bloqueada. El cobro ya no se pierde porque ya fue aplicado al save.
- Si el cierre ocurre **después de comer pero antes de `MarkSlotEaten`/pago** (ventana del coroutine entre comer y confirmar cobro), el slot queda persistido como `Served` sin cliente vivo. Antes del arreglo, `RestoreServingFromEntry` restauraba ese slot como `TableState.Eating` con plato servido pero sin `CustomerController`, dejando la mesa bloqueada y sin cobro.

**Corrección mínima (Table.cs):** al restaurar una mesa, se limpian reservas/runtime transitorio (`isReserved`, `isOrderTakingReserved`, `isCleaningReserved`, `currentCustomer`, `currentParty`, `pendingDinerOrders`, `currentOrder`, `tableCoordinatedDish`). Si se restauran slots `Served` huérfanos, se convierten a vajilla sucia (`EmptyDirty`) y la mesa pasa a `Dirty`/limpiable, evitando bloqueo permanente.

**Límite no corregido (requiere SaveData):** si la app se cierra en la ventana exacta “ya comió, pero aún no se ejecutó el cobro”, ese cobro no puede recuperarse sin persistir una sesión/transacción de pago de cliente. No se agregó ningún campo a `SaveData`. Efecto tras el arreglo: se pierde esa venta puntual, pero **no** queda la mesa bloqueada.

### 2) Plato en estación o en mostrador de entrega

**CookingStation:** `SaveManager` captura `activeCookingStations` (`PopulateAllStationsSaveData`) y cada estación restaura en `Start` con `RestoreStationState`, solo si está `Idle` y encuentra su entrada por `instanceID`/grid. Los estados `Preparing` no se guardan (no consumen insumos) y el guard evita sobrescribir una estación ya activa. No se observó ruta de duplicado por restauración normal de escena.

**DeliveryCounter:** `PopulateSaveData` guarda `deliveryCounterDishes` con índice/estado térmico/links. `Start` llama `RestoreFromSave`; `RestoreFromSave` tiene guard `restoredFromSave` para no duplicar. También migra `kitchenCarriedDishes` al mostrador en memoria y limpia esa lista para no perder el plato en mano. No se encontró duplicación por doble restauración.

**Riesgo residual (no cambiado):** ambos restauran en `Start` y no se rehidratan en una recarga in-place por `OnLoadGame`; además `DeliveryCounter` queda marcado como restaurado por el guard. En reinicio real de app/escena esto es seguro. Una recarga in-place (si existiera) necesitaría wiring adicional; no se detectó llamada runtime a `LoadOrCreateData` fuera de bootstrap/tests.

### 3) Reservas de mesa, limpieza y toma de pedido

**En reinicio de app/escena:** los objetos de escena se recrean con valores por defecto (`isReserved/isCleaningReserved/isOrderTakingReserved = false`, sin cliente). `WorkerManager/WorkerController` no fueron tocados; sus reservas runtime también se reconstruyen limpias en una escena nueva.

**Corrección defensiva en Table:** `RestoreServingFromEntry` ahora limpia reservas transitorias y referencias runtime al restaurar una entrada guardada, cubriendo también restauraciones aplicadas sobre mesas existentes.

**No arreglado por alcance:** no se agregó suscripción global de mesas a `OnLoadGame` para recarga in-place completa. Sin cambio en SaveData/otros managers, el caso soportado con seguridad es el reinicio de escena/app.

### 4) Reloj del día y resumen del día

**WorldClockManager:** carga minutos/día desde `SaveData` (`LoadClockFromSave`) y solo avanza con `Update`; al cruzar medianoche dispara `TriggerNewDay` una vez por avance. No se observó doble avance por carga.

**DayStatsTracker:** suscripción idempotente (`Initialize` desuscribe antes de suscribir), historial de `PlayerPrefs` se registra solo en transición `Open/Closing -> Closed` real (`wasActiveService`), y el primer attach/primer evento usa `hasObservedPhase` para no contar cierre fantasma. En reinicio de app el estado estático se reinicia.

**RestaurantOperatingManager:** `SaveManager.ApplySessionLoadPolicy` fuerza `restaurantOpen=false` al cargar; el manager inicia cerrado/cerrando según clientes pendientes y no reabre solo. No se encontró doble conteo del resumen por la ruta de carga/reinicio revisada.

## Cambios realizados

- `Assets/_Projet/Scripts/Restaurant/Table.cs`: limpieza de reservas/runtime en restauración y conversión de platos servidos huérfanos a estado sucio limpiable (anti-mesa bloqueada).
- `Assets/_Projet/Scripts/Core/Editor/QaRecargaServicioEditModeTests.cs`: pruebas EditMode para restauración de mesa servida huérfana, limpieza de reservas y guardia de restauración de `DeliveryCounter`.

## Pruebas

- No ejecutadas (instrucción del usuario: no ejecutar Unity; Claude las correrá después).
- Pruebas agregadas:
  - `QaRecargaServicioEditModeTests.Table_RestoreServedDishWithoutCustomer_BecomesDirtyAndUnblocksTable`
  - `QaRecargaServicioEditModeTests.Table_RestoreDirtyEntry_ClearsTransientReservations`
  - `QaRecargaServicioEditModeTests.DeliveryCounter_RestoreFromSave_IsGuardedAgainstDoubleRestore`
  - `QaRecargaServicioEditModeTests.DeliveryCounter_RestoreFromSave_EmptySave_DoesNotCreateDishes`

## Riesgos / pendientes

- **Cobro perdido en crash exacto antes de confirmar pago:** requiere persistir sesión de pago/cliente o transacción idempotente en `SaveData` (fuera de alcance por restricción).
- **Recarga in-place sin reiniciar escena:** DeliveryCounter/CookingStation/Table no tienen un flujo completo de rehidratación por `OnLoadGame` para todos los casos; la corrección cubre el reinicio de escena/app y la restauración de mesa al cargar su entry.
- No se tocaron `CustomerManager`/`WorkerManager`; si hay reservas runtime en esos managers durante una recarga in-place futura, habría que revisarlos. En reinicio de escena/app se reconstruyen limpios.
