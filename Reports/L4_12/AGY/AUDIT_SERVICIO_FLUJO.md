# Auditoría de Flujo Completo de Servicio — Nivel 1 (Solo Restaurante)

- **Fecha**: 2026-12-21
- **Alcance**: Lectura estática de código (sin ejecución de Unity ni shell) para un servicio completo en Nivel 1: llegada de cliente → sentado → toma de pedido → receta/estación → cocción → mostrador (`DeliveryCounter`) → entrega a mesa (chef y ayudante) → comida → pago/propina → mesa sucia → limpieza → retiro del cliente, más casos límite (mover/retirar mesa, guardar/cargar a mitad de servicio, pausa).
- **Archivos principales auditados**:
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs`
  - `Assets/_Projet/Scripts/Restaurant/Table.cs`
  - `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`
  - `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`
  - `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
  - `Assets/_Projet/Scripts/Cooking/DishInstance.cs`
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs`
  - `Assets/_Projet/Scripts/Building/BuildManager.cs`
  - `Assets/_Projet/Scripts/Save/SaveManager.cs`

---

## 1. Lo que SÍ se verificó que funciona bien

1. **Admisión y tope de nivel 1 (`CustomerManager.cs:249-284, 385-391`)**: `SpawnLoop` respeta la ventana inicial (`openGraceSeconds`, `firstServiceWindowSeconds`, `maxCustomersDuringFirstWindow`), aplica `SpawnLimit` de 2 comensales simultáneos en niveles 1–2 y verifica `HasAvailableTables()` / `HasAvailableTableForParty(pSize)` antes de instanciar.
2. **Exclusión de identidades duplicadas (`CustomerManager.cs:225-248, 306-346`)**: No se admiten como comensales al personaje del jugador, al ayudante contratado ni a un amigo ya presente en el comedor (`IsFriendCurrentlyCustomer`).
3. **Liberación atómica ante fallo de ruta al sentarse (`CustomerController.cs:1264-1290`)**: Si `WalkToRoutine` hacia la silla falla, el cliente nunca se teletransporta; libera `assignedTable.CancelCustomerReservation(this)` o `assignedChair.SetOccupied(false)` antes de retirarse.
4. **Foco exclusivo del jugador sobre cliente/mesa (`CustomerController.cs:176-195`, `Table.cs:54-79`, `WorkerController.cs:1395-1416, 1463-1474`)**: Al interactuar con una mesa o cliente, `SetPlayerFocus` notifica a todos los `WorkerController` y cancela cualquier toma de pedido en curso del ayudante sobre ese objetivo.
5. **Protección de muebles y estaciones activas en construcción (`BuildManager.cs:707-735, 922-944, 991-1009`, `Table.cs:764-767`)**: `Table.BlocksBuilding`, `Chair.isOccupied`, `CookingStation.currentState != StationState.Idle` y `DeliveryCounter` con platos/reservas impiden mover, vender o almacenar muebles mientras están en uso o sucios.
6. **Validación y descuento atómico de ingredientes en `CookingStation` (`CookingStation.cs:267-297, 325-330`)**: `CommitCooking` revalida herramientas, estación, desbloqueo e inventario tras la preparación; si falla, `ReleaseTask` devuelve la estación a `Idle` sin pérdida de estado.
7. **Pago único e idempotente (`CustomerController.cs:1726, 1877-1882`)**: `TryBeginPayment()` protege con `paymentCommitted` que el cobro de plato, propinas, experiencia, reputación y maestría culinaria se acredite una sola vez por visita.
8. **Limpieza y transición de mesas sucias (`Table.cs:1500-1560`, `CustomerController.cs:2456-2480`)**: `CancelCustomerReservation` y `ClearTable` protegen explícitamente mesas `Dirty`/`Cleaning` para no revertirlas a `Available` sin limpieza; `FinishCleaning` libera platos, slots y estado de reserva de forma limpia.
9. **Recuperación de mesas `Eating` huérfanas al cargar (`CustomerManager.cs:191-202`)**: `ConvertOrphanedEatingTablesToDirty` convierte a `Dirty` las mesas que quedaron en `Eating` sin comensal tras una carga, evitando bloqueos permanentes de mesa.

---

## 2. Recorrido resumido del flujo de servicio

1. **Cliente llega (`CustomerManager.SpawnLoop` → `InstantiateCustomer` → `CustomerController.Setup` / `CustomerLifecycleRoutine`)**: Reserva mesa y silla (`FindAvailableTable` + `ReserveForCustomer`) y camina por `GridPathfinding`.
2. **Se sienta (`SeatAtAssignedChair` → `PlaySitAnimationForAssignedChair` → `Table.CustomerSeated`)**: Pasa collider a `isTrigger = true` y cuerpo a `Kinematic` para no bloquear al jugador, y congela la pose `Sit`.
3. **Toma de pedido (`OrderAndEatRoutine` → `WaitingForOrderTaking` → `ConfirmOrderTaken`)**: El jugador (bono +10% propina), el ayudante (`WorkerController.TakeOrderTaskRoutine`) o el timeout de 25 s confirman la orden y la registran en `table.RegisterDinerOrder`.
4. **Receta / estación y cocción (`CookingStation.StartCooking` / `WorkerController.FindCustomerOrderToCook` → `KitchenActor.RequestCook` → `PrepareRoutine` → `CommitCooking` → `OnCookingFinished`)**: Se preparan pasos, se descuentan ingredientes, corre el temporizador y aparece `finishedDish` en `DishReady`.
5. **Mostrador (`KitchenActor.RequestCollect` → `DeliveryCounter.TryReserveKitchenSlot` / `DepositKitchenDish`)**: El plato pasa a `DeliveryCounter.readyDishes` y dispara `GameEvents.TriggerDishReady`.
6. **Entrega a la mesa**:
   - *Chef*: `CustomerController.Interact()` (si lleva el plato) o `Table.Interact()` → `KitchenActor.RequestServeTable` → `ServeTableRoutine`.
   - *Ayudante*: `WorkerController.FindMatchingOrderAndDish` → `DeliveryTaskRoutine`.
7. **Comer, pagar y propina (`CustomerController.WaitEatPayAndLeave`)**: `Eating` (6 s) → `Paying` (`TryBeginPayment`, `RecordServiceIncome`, `ModifyReputation`, `TriggerCustomerServed(this, true)`).
8. **Mesa sucia, limpiar y retiro (`LeaveRestaurantRoutine` → `Table.MarkDirty` → `Table.FinishCleaning` / `WorkerController.CleaningTaskRoutine`)**: Marca la mesa sucia, libera silla y mesa, camina a `exitGridPos`, dispara `TriggerCustomerLeft` y vuelve al pool.

---

## 3. Hallazgos (ordenados por severidad)

### 1. [ALTA] Ayudante queda bloqueado permanentemente con plato en mano (`kitchenControlled = true`) si falla `CollectRoutine` o `ServeTableRoutine`
- **Ubicación**: `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:270-277`, `370-377`, `544-567` y `Assets/_Projet/Scripts/Workers/WorkerController.cs:402-415`
- **Escenario paso a paso**:
  1. El ayudante (`worker != null`) inicia `KitchenActor.RequestCollect` o `RequestServeTable` y toma un plato (`CarriedDish != null`).
  2. Durante `WalkTo(reservedCounter)` o `WalkTo(servingTable)` la ruta falla (obstáculo > 8 s, activación de `BuildManager.isBuildMode`, o `DepositKitchenDish` rechazado), mientras `ServingOrderIsValid()` sigue siendo `true` (el pedido no caducó, por lo que `RecoverOrphanServingDish` no se ejecuta).
  3. `FinishTask()` ejecuta `worker.SetKitchenControl(CarriedDish != null)`, dejando `kitchenControlled = true` (`KitchenActor.cs:562`).
  4. `WorkerThinkRoutine` (`WorkerController.cs:406`) ignora cada ciclo mientras `kitchenControlled` sea `true`, y además solo inspecciona `WorkerController.carryingDish` (que sigue `null`), dejando al ayudante atascado indefinidamente con el plato en mano.
- **Arreglo sugerido**:
  En `KitchenActor.FinishTask()`, cuando `worker != null && CarriedDish != null && !RuntimeLifecycle.IsQuitting`, transferir `CarriedDish` a `worker.carryingDish` (limpiando `CarriedDish = null`) y llamar a `worker.SetKitchenControl(false)` para que `WorkerThinkRoutine` ejecute `ReturnDishRoutine()`.

### 2. [ALTA] Consumo doble de ingredientes y fallo de `RequestCook` en Mise en Place
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:786-824` (`ExecuteMiseEnPlaceCookingStage` y `ExecuteMiseEnPlaceCraftingStage`) y `Assets/_Projet/Scripts/Cooking/CookingStation.cs:281-285`
- **Escenario paso a paso**:
  1. Con `MiseEnPlacePlanner` activo, el ayudante entra a `ExecuteMiseEnPlaceCookingStage`.
  2. En `WorkerController.cs:796` llama a `InventoryManager.Instance.ConsumeIngredients(stage.requiredIngredients)` **antes** de `actor.RequestCook(station, stage.sourceRecipe)`.
  3. `RequestCook` llama a `station.CanCook`, que vuelve a exigir `InventoryManager.Instance.HasIngredients(...)`. Si solo había stock para 1 unidad, `CanCook` falla y los ingredientes ya descontados se pierden sin iniciar cocción.
  4. Si había stock para 2+ unidades, `RequestCook` pasa y luego `CookingStation.CommitCooking` (`CookingStation.cs:285`) vuelve a descontar los ingredientes, consumiendo el doble por un solo plato (mismo patrón en `ExecuteMiseEnPlaceCraftingStage`, líneas 813-819).
- **Arreglo sugerido**:
  Eliminar `InventoryManager.Instance.ConsumeIngredients(...)` de `ExecuteMiseEnPlaceCookingStage` y `ExecuteMiseEnPlaceCraftingStage` en `WorkerController.cs`, dejando que `CookingStation.CommitCooking` y `ApplianceWorkstation.Commit` descuenten una sola vez al confirmar.

### 3. [ALTA] Bucle infinito de recogida y devolución en `WorkerController` cuando `pendingDinerOrders` está vacío
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:1114-1127`, `1185-1190` y `1291-1295`
- **Escenario paso a paso**:
  1. Una mesa está en `TableState.WaitingFood` (o `Occupied`) con `table.currentOrder != null` y `table.servedDish == null`, pero `table.pendingDinerOrders.Count == 0` (por ejemplo vía `Table.SetWaitingOrder` sin `currentCustomer`).
  2. `FindMatchingOrderAndDish` (`WorkerController.cs:1114-1124`) entra en la rama `else if` y devuelve `matchingDiner = null`.
  3. `DeliveryTaskRoutine` camina al mostrador, recoge el plato (`TakeReservedDish`) y en la línea 1185 llama `IsDeliveryOrderStillValid(targetTable, null)`.
  4. `IsDeliveryOrderStillValid` (`1293`) exige `order != null`, devolviendo `false` siempre: el ayudante guarda/devuelve el plato y vuelve a recogerlo en el siguiente ciclo en bucle continuo.
- **Arreglo sugerido**:
  En `WorkerController.IsDeliveryOrderStillValid`, si `order == null`, validar `table != null && table.currentOrder != null && table.servedDish == null && (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied)` (o requerir `pendingDinerOrders` en `FindMatchingOrderAndDish`).

### 4. [MEDIA] Cliente restaurado tras Guardar/Cargar a mitad de servicio queda de pie sobre la silla
- **Ubicación**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1456-1486` (`ResumeWaiting`) y `2540-2573` (`EnterSeatedPose`, `EnsureSeatedIdlePose`)
- **Escenario paso a paso**:
  1. Se guarda la partida con un comensal solo en `CustomerState.WaitingForFood` y se vuelve a cargar (`CustomerManager.RestoreDinersAtTables` → `diner.ResumeWaiting`).
  2. `ResumeWaiting` ejecuta `SeatAtAssignedChair()` y `EnsureSeatedIdlePose()` (`1461-1462`), pero omite llamar a `EnterSeatedPose()` y `UpdateSeatedSortingOrder()`.
  3. Como `seatedPoseActive` permanece en `false`, `EnsureSeatedIdlePose()` (`2567`) retorna al instante sin aplicar el frame `Sit`: el cliente queda visualmente de pie sobre la silla en animación idle y con sorting sin ajustar.
- **Arreglo sugerido**:
  En `CustomerController.ResumeWaiting`, calcular `seatedDirection = CharacterExtendedAnimationPlayer.DirectionFromChairRotation(chair.rotationDegrees)`, invocar `UpdateSeatedSortingOrder()`, `EnterSeatedPose()` y finalmente `EnsureSeatedIdlePose()`.

### 5. [MEDIA] Pérdida de comensales en estados intermedios y grupos al Guardar/Cargar a mitad del servicio
- **Ubicación**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1439-1443` (`CaptureWaitingDiner`) y `Assets/_Projet/Scripts/Managers/CustomerManager.cs:191-202`
- **Escenario paso a paso**:
  1. El jugador guarda la partida mientras existen grupos (`isParty == true`) o comensales individuales en `WalkingToTable`, `DecidingOrder`, `WaitingForOrderTaking`, `Eating` o `Paying`.
  2. `CaptureWaitingDiner()` devuelve `null` para todos esos casos (`if (isParty || currentState != CustomerState.WaitingForFood ...)`).
  3. Al recargar la partida, esos comensales desaparecen sin pagar; si estaban en `Eating`, `ConvertOrphanedEatingTablesToDirty` pasa la mesa a `Dirty` (evita bloqueo de mesa, pero se pierde el cobro y propina).
- **Arreglo sugerido**:
  Extender `WaitingDinerSaveEntry` para incluir `WaitingForOrderTaking` y `Eating` (o acreditar el pago pendiente antes de marcar `Dirty` si se guarda durante `Eating`/`Paying`), documentando el comportamiento para grupos.

### 6. [MEDIA] `OnApplicationPause` avanza cocción solo en `CookingStation` y puede quemar platos sin avanzar la paciencia
- **Ubicación**: `Assets/_Projet/Scripts/Save/SaveManager.cs:306-326` (`OnApplicationPause`) y `Assets/_Projet/Scripts/Cooking/CookingStation.cs:215-227` (`AdvanceSuspendedTime`)
- **Escenario paso a paso**:
  1. El jugador pausa/minimiza la aplicación con un plato cocinándose en `CookingStation` y otro en un `ApplianceWorkstation` (ej. freidora/procesador).
  2. Al reanudar (`pauseStatus == false`), `OnApplicationPause` llama `station.AdvanceSuspendedTime(elapsed)` únicamente sobre `CookingStation.allActiveStations`.
  3. Si el tiempo en segundo plano supera `totalCookTime + GraceSeconds`, el plato de `CookingStation` aparece quemado mientras la paciencia del cliente estuvo detenida, y `ApplianceWorkstation` no avanzó.
- **Arreglo sugerido**:
  Unificar el contrato en `SaveManager.OnApplicationPause(false)`: o bien no avanzar `AdvanceSuspendedTime` durante pausas de app, o aplicarlo también a `ApplianceWorkstation` limitando el avance para no quemar platos durante la pausa.

### 7. [MEDIA] `CustomerController.Interact()` entrega el plato sin comprobar si `KitchenActor.DefaultActor` está ocupado en otra entrega
- **Ubicación**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:225-243` (`Interact`)
- **Escenario paso a paso**:
  1. `KitchenActor.DefaultActor` (chef o ayudante seleccionado) tiene `IsBusy == true` porque está caminando hacia la Mesa A en `ServeTableRoutine` con `CarriedDish`.
  2. El jugador toca a un comensal de la Mesa B que pidió la misma receta.
  3. `CustomerController.Interact()` no comprueba `actor.IsBusy` ni `CarriedDish.targetTable`: entrega `actor.CarriedDish` a la Mesa B (`ReceiveDishFrom` + `ConsumeCarriedDish` + `TriggerDishDelivered`), dejando la corrutina `ServeTableRoutine` de la Mesa A corriendo hasta llegar y fallar al ver `CarriedDish == null`.
- **Arreglo sugerido**:
  En `CustomerController.Interact()`, si `actor.IsBusy` es `true`, cancelar primero la tarea activa (`actor.CancelTask()`) tras validar que la receta coincide, o impedir la entrega directa mientras el actor sirve otra mesa.

### 8. [MEDIA] `NullReferenceException` probable si `InventoryManager.Instance` es nulo en `WorkerController`
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:643`, `697`, `745`, `769`, `793`, `813`
- **Escenario paso a paso**:
  1. En una escena parcial, transición o prueba donde `InventoryManager.Instance == null`, el ayudante ejecuta `CheckForWork()`.
  2. Al entrar en `GetMissingIngredientsText` (`697`), `TryExecuteNextMiseEnPlaceStage` (`745`), `TryObtainMissingIngredientsForMiseEnPlace` (`769`), `ExecuteMiseEnPlaceCookingStage` (`793`), `ExecuteMiseEnPlaceCraftingStage` (`813`) o el diagnóstico de fallo en `643`, se invoca `InventoryManager.Instance` sin comprobar nulidad.
  3. Lanza `NullReferenceException` y detiene `WorkerThinkRoutine` si no hay manejo externo, dejando al ayudante inactivo permanentemente.
- **Arreglo sugerido**:
  Agregar guardas `if (InventoryManager.Instance == null) return ...;` al comienzo de `GetMissingIngredientsText`, `TryExecuteNextMiseEnPlaceStage`, `TryObtainMissingIngredientsForMiseEnPlace`, `ExecuteMiseEnPlaceCookingStage`/`CraftingStage` y en la línea 643.

### 9. [MEDIA] `Table.PlaceDish` puede rechazar el plato mientras `CustomerController.ReceiveDishFrom` asume éxito
- **Ubicación**: `Assets/_Projet/Scripts/Restaurant/Table.cs:1112-1135` (`PlaceDish`) y `Assets/_Projet/Scripts/Customers/CustomerController.cs:2354-2369` (`ReceiveDishFrom`)
- **Escenario paso a paso**:
  1. Si `assignedTable.pendingDinerOrders` contiene entradas pero ninguna cumple `OrderMatchesDish(o, dish)` (por ejemplo, `isServed` ya estaba marcado o el pedido cambió), `Table.PlaceDish` registra un warning y hace `return` en la línea 1134 sin colocar el plato en la mesa.
  2. `ReceiveDishFrom` no recibe confirmación de `PlaceDish`: asigna igualmente `personalDish = dish`, cambia `currentState = CustomerState.Eating`, dispara `TriggerDishAccepted` y devuelve `true`, dejando el plato huérfano sin slot ni padre.
- **Arreglo sugerido**:
  Hacer que `Table.PlaceDish` devuelva `bool` (`false` cuando rechace el plato en la línea 1134) y que `CustomerController.ReceiveDishFrom` retorne `false` sin cambiar a `Eating` si `PlaceDish` falla.

### 10. [BAJA] `NullReferenceException` en `CustomerController.PartySeatRoutine` si `chair` y `assignedTable` son nulos
- **Ubicación**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1299`
- **Escenario paso a paso**:
  1. Si se invoca `AssignPartySeat(table, chair)` con ambos nulos o la mesa se destruye antes del primer paso de `PartySeatRoutine`.
  2. La línea 1299 evalúa `chair != null ? chair.gridPosition : assignedTable.gridPosition` sin verificar `assignedTable != null`, lanzando `NullReferenceException` sin disolver el grupo.
- **Arreglo sugerido**:
  Añadir al inicio de `PartySeatRoutine`: `if (chair == null && assignedTable == null) { partyController?.DisbandPartyAndLeave(); yield break; }`.

### 11. [BAJA] `CustomerManager.SelectCustomerType` puede lanzar `ArgumentOutOfRangeException` si `availableCustomerTypes` está vacío
- **Ubicación**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:548`
- **Escenario paso a paso**:
  1. Si `Resources.LoadAll<CustomerSO>("Customers")` no encuentra arquetipos válidos y `availableCustomerTypes` queda vacío (`Count == 0`), `eligible` queda vacío.
  2. La línea 548 ejecuta `return availableCustomerTypes[0];` sin comprobar `availableCustomerTypes.Count > 0`.
- **Arreglo sugerido**:
  Comprobar `if (availableCustomerTypes == null || availableCustomerTypes.Count == 0) return null;` antes de devolver `availableCustomerTypes[0]`.

### 12. [BAJA] `DeliveryCounter.DiscardUnsafeDishes` destruye platos vencidos en silencio dentro de `HasSpace()`
- **Ubicación**: `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:256-277` (`DiscardUnsafeDishes`) y `279` (`HasSpace`)
- **Escenario paso a paso**:
  1. Un plato en `DeliveryCounter.readyDishes` se enfría/caduca (`!dish.IsSafeToServe()`).
  2. En la siguiente consulta a `HasSpace()` (invocada periódicamente por `WorkerController.CheckForWork`), `DiscardUnsafeDishes()` destruye el plato sin notificar al jugador ni registrar desperdicio.
- **Arreglo sugerido**:
  Mostrar un aviso breve en `FloatingTextManager` (o intentar conservar en frío antes si `PreservationManager` admite el plato) cuando `DiscardUnsafeDishes` elimine un plato vencido.
