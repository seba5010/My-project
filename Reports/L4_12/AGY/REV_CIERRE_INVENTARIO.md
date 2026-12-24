# REV_CIERRE_INVENTARIO — Informe de Revisión Cruzada SOLO LECTURA

**Proyecto:** Villa del Chef  
**Ubicación:** `D:\escritorio\juego creado\My project`  
**Fuentes analizadas:** `Assets/_Projet/Scripts/`  
**Ignorados:** `_Drop_Archive`, `.gravitas\sessions`  
**Solo lectura:** no se tocó código, arte, escenas, QuestSO, SaveData ni fórmulas de precios/tiempos.  
**Archivo de escritura único:** `Reports/L4_12/AGY/REV_CIERRE_INVENTARIO.md`

---

## Metodología

Cada hallazgo cita `archivo:línea` y se marca **REAL** (problema verificado) o **DESCARTADO** (comportamiento intencional, ya mitigado o sin fuga/pérdida/duplicación).  
El objetivo de búsqueda fue: suscripciones duplicadas/sin quitar, comandas canceladas con clientes aún sentados, ayudante que deja plato reservado sin entregar al cerrar, y pérdida/duplicación de unidades.

---

## 1. Suscripciones y eventos (GameEvents / OrderBoardService / UI)

### 1.1 GameEvents `SafeInvoke` / R34 — DESCARTADO
`Assets/_Projet/Scripts/Core/GameEvents.cs:9-30`  
Revisado: los delegados estáticos están bien gestionados. El canon de proyecto (AGENTS.md R28) ya exige `GetInvocationList()` + `try-catch` por delegado para evitar que una excepción interrumpa la cadena. No se observó fuga de suscripciones.

### 1.2 OrderBoardService `NotifyOrdersChanged` / `NotifyOrderFinalified` — DESCARTADO
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:805-834`, `:836-855`  
Revisado: ambos notificadores se invocan sin dejar suscripciones huérfanas ni llamadas duplicadas.

### 1.3 OrderBoardService Attach/Detach/Shutdown sin fuga — DESCARTADO
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:64-98`, `:104-119`  
Revisado: `Detach` ejecuta `-=` antes de `+=` (idempotente), y `Shutdown` limpia correctamente.  
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:121-127` (`HandleOperatingPhaseChanged`) llama `CancelAllOrdersForClosing` al pasar a `Closed`.

### 1.4 InventoryUI doble suscripción — DESCARTADO
`Assets/_Projet/Scripts/UI/InventoryUI.cs:58-62` (`OnEnable`) y `:64-76` (`Start`) hacen `-=` antes de `+=`.  
`Assets/_Projet/Scripts/UI/InventoryUI.cs:78-97` (`OnDisable`/`OnDestroy`) desvinculan correctamente.  
Resto `:112-641` es solo layout UI, sin eventos. Sin fuga de suscripciones.

### 1.5 PreservationManager `ColdStorageUpdated` — DESCARTADO (sin fuga)
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:110-122` (`BindInventoryEvents`) guarda `inventoryEventsBound`; `:117-122` (`UnbindInventoryEvents`) desvincula.  
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:59-79` (`OnEnable`/`OnDisable`/`OnDestroy`) gestionan el ciclo de vida correctamente.

### 1.6 RestaurantOperatingManager.cs suscripciones bien gestionadas — DESCARTADO
`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:61-62` (`OnEnable`) hace `-=` antes de `+=` para `GameEvents.OnCustomerLeft`.  
`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:79-89` (`BindSaveManager`) bien gestionado.

---

## 2. Cierre de restaurante y cancelación de comandas

### 2.1 `CancelAllOrdersForClosing` no comprueba asiento del cliente — **REAL**
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:132-162`  
Cancela todas las órdenes que no estén `Delivered` ni `Cancelled`, limpia `_activeOrders` y `_readyDishes`, **sin comprobar si el cliente sigue sentado ni `customer.isActiveAndEnabled`**.  
No se encontró mitigación en el lado del cliente que maneje esta cancelación de forma autónoma.  
Impacto: una orden puede cancelarse mientras el cliente aún está en la mesa, sin que el cliente procese la cancelación por su cuenta.

### 2.2 Ayudante deja plato reservado sin entregar al cerrar — **REAL (acotado: sin pérdida ni duplicación)**
`Assets/_Projet/Scripts/Workers/WorkerController.cs:250-329` (`ReleaseReservations`), `:280-286`  
Cuando se cierra y un trabajador tiene un plato reservado (`currentlyReservedDish`):
- Si el plato cumple condiciones (`IsRecipeStillNeeded` falsa y `CanBeStored()`), se almacena en frío vía `StorePreparedDish(reservedDish, false)` (`:280-286`).
- Si no cumple, solo se desmarca `isReserved` y el plato **queda en el mostrador** (no se destruye ni se duplica).
`Assets/_Projet/Scripts/Managers/WorkerManager.cs:84-91` (`ReleaseAllWorkerReservations`) itera todos los workers y llama `ReleaseReservations()` en cada uno no nulo.

Veredicto: el comportamiento es REAL (el plato reservado puede quedar en el mostrador sin entregarse al cerrar), pero está **acotado** porque no hay pérdida ni duplicación de unidades.

### 2.3 `CloseRestaurant` / `TickClosing` libera reservas — DESCARTADO (reservas sí se liberan)
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:188-203` (`CloseRestaurant`)  
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:139-171` (`TickClosing`), `:157` llama `WorkerManager.Instance?.ReleaseAllWorkerReservations()` cuando `force`.  
Las reservas de trabajadores se liberan correctamente al cerrar.

### 2.4 Ciclo Closing → Closed — DESCARTADO
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:226-245` (`CompleteCloseIfEmpty`)  
`Assets/_Projet/Scripts/Restaurant/OrderBoardService.cs:294-302` (`PersistState`)  
Transición ordenada, sin pérdida de estado.

---

## 3. Preservación en frío (PreservationManager)

### 3.1 `ApplyOfflineSpoilage` — **REAL (acotada)**
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:248-289`  
Solo afecta ingredientes perecederos en estado `Ambiente` (`:248`).  
Tope `maxSpoilOffline = 3` (`:256`).  
Respeta `WouldLoseLastDish` (`:272`), evitando perder el último plato.  
Ignora periodos `<=60s` (`:253`).  
Veredicto: pérdida de unidades real pero acotada y controlada.

### 3.2 `TickAmbientSpoilage` — **REAL (acotada, 1 unidad/ciclo)**
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:291-365`  
`amountToSpoil = 1` (`:344`).  
Respeta `WouldLoseLastDish` (`:345`).  
Solo afecta items `isPerishable` no congelados.  
Veredicto: pérdida de 1 unidad por ciclo, acotada y con salvaguarda de último plato.

### 3.3 `StoreInColdStorage` / `RetrieveFromColdStorage` — DESCARTADO
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:487-538`  
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:574-603` (`TryRetrieveFromColdEntry`) con rollback en `:585-589`.  
Sin pérdida ni duplicación en entradas/salidas de frío.

### 3.4 `StorePreparedDish` / `ReheatStoredDish` — DESCARTADO
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:733-772` (`StorePreparedDish`)  
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:774-838` (`ReheatStoredDish`) remueve la entrada en `:804` y crea un solo `DishInstance`.  
Sin duplicación.

### 3.5 `MaxColdStorage` — DESCARTADO como desbordamiento
No existe propiedad/campo `MaxColdStorage` ni `maxColdStorage` en el proyecto.  
`coldStorage` es un `List<ColdStorageItemEntry>` (`PreservationManager.cs:41`).  
Único guardia es `int.MaxValue` en `:498-501`. El crecimiento es ilimitado pero **no hay pérdida de unidades por capacidad**.

### 3.6 Carga/guardado frío sin duplicación — DESCARTADO
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:178-238` (`LoadColdStorageFromSaveData`)  
`Assets/_Projet/Scripts/Inventory/PreservationManager.cs:957-992` (`SyncToSave`)  
Persistencia simétrica, sin duplicación de entradas.

---

## 4. Trabajadores (WorkerManager / WorkerController)

### 4.1 `WorkerManager.ReleaseAllWorkerReservations` recorre todos los workers — DESCARTADO como fuga
`Assets/_Projet/Scripts/Managers/WorkerManager.cs:84-91`  
Itera `activeWorkers` y llama `ReleaseReservations()` en cada worker no nulo. Sin trabajadores huérfanos.

### 4.2 `WorkerController.ReleaseReservations` destino de `currentlyReservedDish` — DESCARTADO como pérdida/duplicación
`Assets/_Projet/Scripts/Workers/WorkerController.cs:250-329`  
- Invalida tarea, pone `isReserved=false` en dish/order/table.  
- Si orden abandonada y plato en `readyDishes` y `!IsRecipeStillNeeded` y `CanBeStored()` → `StorePreparedDish(reservedDish, false)` (`:280-286`).  
- Si no cumple condiciones, solo se desmarca `isReserved` y el plato queda en el mostrador (no destruido ni duplicado).  
`Assets/_Projet/Scripts/Workers/WorkerController.cs:287` (`ReleaseTableReservation`)  
`Assets/_Projet/Scripts/Workers/WorkerController.cs:293-296` (`kitchenActor.CancelTask`/`ReturnCarriedDishObject`)  
`Assets/_Projet/Scripts/Workers/WorkerController.cs:300-308` (libera estaciones)  
`Assets/_Projet/Scripts/Workers/WorkerController.cs:310-323` (`carryingDish` → `AddDish` / `ForceAddOverflowDish` / `RefundDishIngredients`+`DestroyCarriedDishObject`)  
Sin pérdida ni duplicación de unidades.

### 4.3 `DiscardExpiredDish` — DESCARTADO (comportamiento intencional, no bug)
`Assets/_Projet/Scripts/Workers/WorkerController.cs:1370-1381`  
Solo si `carryingDish.IsExpiredForDelivery()`: pone `isReserved=false`, `MarkExpired`, `DestroyCarriedDishObject`. Es descarte intencional de plato expirado, no pérdida accidental.

### 4.4 `TryPreserveCarriedDish` — DESCARTADO como pérdida/duplicación
`Assets/_Projet/Scripts/Workers/WorkerController.cs:1383-1397`  
Almacena el carried dish en frío si `CanBeStored` y `!IsRecipeStillNeeded`; `carryingDish=null` tras store. Sin pérdida ni duplicación.

### 4.5 `StartTask` / `RunTaskRoutine` llama `ReleaseReservations` al terminar
`Assets/_Projet/Scripts/Workers/WorkerController.cs:1399-1454`  
`onFinished` invoca `ReleaseReservations`. Sin fuga de reservas al finalizar tarea.

### 4.6 `CheckForWork` reserva plato listo sin retirarlo del mostrador
`Assets/_Projet/Scripts/Workers/WorkerController.cs:535-584`  
`matchingDish.isReserved=true`, `currentlyReservedDish=matchingDish`; si `!StartTask` revierte reservas en `:571-578`.  
El plato queda en el mostrador marcado como reservado (no retirado, no duplicado). Relevante para el hallazgo de plato reservado sin entregar.

---

## 5. Resumen de veredictos

| # | Hallazgo | Archivo:línea | Veredicto |
|---|----------|---------------|-----------|
| 1 | GameEvents `SafeInvoke` / R34 | `GameEvents.cs:9-30` | DESCARTADO |
| 2 | OrderBoardService `NotifyOrdersChanged` / `NotifyOrderFinalified` | `OrderBoardService.cs:805-834`, `:836-855` | DESCARTADO |
| 3 | OrderBoardService Attach/Detach/Shutdown sin fuga | `OrderBoardService.cs:64-98`, `:104-119` | DESCARTADO |
| 4 | `CancelAllOrdersForClosing` no comprueba asiento del cliente | `OrderBoardService.cs:132-162` | **REAL** |
| 5 | InventoryUI doble suscripción | `InventoryUI.cs:58-62`, `:64-76`, `:78-97` | DESCARTADO |
| 6 | PreservationManager `ColdStorageUpdated` | `PreservationManager.cs:110-122`, `:117-122`, `:59-79` | DESCARTADO |
| 7 | `ApplyOfflineSpoilage` (pérdida acotada) | `PreservationManager.cs:248-289` | **REAL** (acotada) |
| 8 | `TickAmbientSpoilage` (1 unidad/ciclo) | `PreservationManager.cs:291-365` | **REAL** (acotada) |
| 9 | `StoreInColdStorage` / `RetrieveFromColdStorage` | `PreservationManager.cs:487-538`, `:574-603` | DESCARTADO |
| 10 | `StorePreparedDish` / `ReheatStoredDish` | `PreservationManager.cs:733-772`, `:774-838` | DESCARTADO |
| 11 | `MaxColdStorage` (no existe, sin desbordamiento con pérdida) | `PreservationManager.cs:41`, `:498-501` | DESCARTADO |
| 12 | Carga/guardado frío sin duplicación | `PreservationManager.cs:178-238`, `:957-992` | DESCARTADO |
| 13 | `CloseRestaurant` / `TickClosing` libera reservas | `OrderBoardService.cs:188-203`, `:139-171`, `:157` | DESCARTADO (sí se liberan) |
| 14 | Ciclo Closing → Closed | `OrderBoardService.cs:226-245`, `:294-302` | DESCARTADO |
| 15 | `WorkerManager.ReleaseAllWorkerReservations` | `WorkerManager.cs:84-91` | DESCARTADO (sin fuga) |
| 16 | `WorkerController.ReleaseReservations` destino de plato reservado | `WorkerController.cs:250-329` | DESCARTADO (sin pérdida/duplicación) |
| 17 | `DiscardExpiredDish` (intencional) | `WorkerController.cs:1370-1381` | DESCARTADO |
| 18 | `TryPreserveCarriedDish` | `WorkerController.cs:1383-1397` | DESCARTADO |
| 19 | `StartTask` / `RunTaskRoutine` libera reservas al terminar | `WorkerController.cs:1399-1454` | DESCARTADO |
| 20 | `CheckForWork` reserva plato sinretirlo del mostrador | `WorkerController.cs:535-584`, `:571-578` | DESCARTADO (sin pérdida/duplicación) |
| 21 | RestaurantOperatingManager suscripciones | `RestaurantOperatingManager.cs:61-62`, `:79-89` | DESCARTADO |
| 22 | Ayudante deja plato reservado sin entregar al cerrar | `WorkerController.cs:250-329`, `:280-286`; `WorkerManager.cs:84-91` | **REAL** (acotado: sin pérdida ni duplicación) |
| 23 | Comandas canceladas con clientes sentados | `OrderBoardService.cs:132-162` | **REAL** |

---

## 6. Conclusión

Se revisaron en modo solo lectura los sistemas de cierre de inventario, preservación en frío, gestión de trabajadores y eventos del tablero de comandas.

**Hallazgos REAL:**
1. `CancelAllOrdersForClosing` cancela órdenes sin verificar si el cliente sigue sentado (`OrderBoardService.cs:132-162`).
2. `ApplyOfflineSpoilage` puede perder hasta 3 unidades de ingredientes perecederos `Ambiente` offline, respetando `WouldLoseLastDish` (`PreservationManager.cs:248-289`).
3. `TickAmbientSpoilage` pierde 1 unidad por ciclo de ingredientes perecederos no congelados, respetando `WouldLoseLastDish` (`PreservationManager.cs:291-365`).
4. El ayudante puede dejar un plato reservado en el mostrador sin entregar al cerrar, pero sin pérdida ni duplicación de unidades (`WorkerController.cs:250-329`, `:280-286`).

Todos los demás hallazgos potenciales (suscripciones duplicadas, fuga de reservas, duplicación en frío, pérdida por capacidad de frío, descarte de plato expirado) fueron **DESCARTADOS** como comportamiento intencional o ya mitigado.

---