# Corrección de Flujo de Servicio — Nivel 1 (`FIX_SERVICIO`)

- **Fecha**: 2026-12-21
- **Base**: `Reports/L4_12/AGY/AUDIT_SERVICIO_FLUJO.md`
- **Restricciones cumplidas**: Sin ejecución de Unity ni shell, sin Git, sin cambios en arte, escenas, `QuestSO`, `SaveData` ni firmas públicas consumidas por tests existentes.

---

## 1. Hallazgos corregidos (1, 2, 3, 7, 8, 9, 10 y 11)

### Hallazgo 1 [ALTA] — Ayudante bloqueado con plato en mano (`kitchenControlled = true`) si falla `CollectRoutine` o `ServeTableRoutine`
- **Verificación**: Real. En `KitchenActor.FinishTask()`, cuando `worker != null` y `CarriedDish != null`, se llamaba `worker.SetKitchenControl(true)` dejando al ayudante ignorado por `WorkerThinkRoutine`, mientras `WorkerController.carryingDish` seguía `null`.
- **Cambio**: `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:617-629`
  - Si `worker != null && CarriedDish != null && !RuntimeLifecycle.IsQuitting && worker.carryingDish == null`, transfiere `CarriedDish` a `worker.carryingDish`, limpia `CarriedDish = null` y llama `worker.SetKitchenControl(false)` para que `WorkerThinkRoutine` ejecute `ReturnDishRoutine()`.

### Hallazgo 2 [ALTA] — Consumo doble de ingredientes y fallo de `RequestCook` en Mise en Place
- **Verificación**: Real. `ExecuteMiseEnPlaceCookingStage` y `ExecuteMiseEnPlaceCraftingStage` consumían ingredientes antes de `RequestCook`/`RequestAppliance`, provocando rechazo en `CanCook`/`Check` (si quedaba 1 unidad) o doble descuento al ejecutar `CommitCooking`/`Commit`.
- **Cambio**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:760-805`
  - Eliminado `InventoryManager.Instance.ConsumeIngredients(...)` de `ExecuteMiseEnPlaceCookingStage` y `ExecuteMiseEnPlaceCraftingStage`, delegando el descuento único a `CookingStation.CommitCooking` y `ApplianceWorkstation.Commit`.

### Hallazgo 3 [ALTA] — Bucle infinito de recogida y devolución cuando `pendingDinerOrders` está vacío
- **Verificación**: Real. `FindMatchingOrderAndDish` entraba en la rama `else if` devolviendo `matchingDiner = null`, pero `IsDeliveryOrderStillValid` exigía `order != null` y devolvía `false`, generando un ciclo continuo entre mostrador y mesa.
- **Cambio**:
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:1032-1035`: La rama `else if` de `FindMatchingOrderAndDish` exige además `table.currentCustomer != null && table.currentCustomer.currentState == CustomerState.WaitingForFood` (sin comensal esperando, `DeliveryTaskRoutine` tampoco podría entregar).
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:1251-1261`: `IsDeliveryOrderStillValid` valida el pedido a nivel de mesa cuando `order == null` (`table.currentOrder != null`, `table.servedDish == null`, estado `WaitingFood`/`Occupied` y `table.currentCustomer` en `WaitingForFood`).

### Hallazgo 7 [MEDIA] — `CustomerController.Interact()` entrega el plato sin comprobar si `KitchenActor.DefaultActor` está ocupado
- **Verificación**: Real. Si `actor.IsBusy` era `true` (en medio de `ServeTableRoutine`, `CollectRoutine` o `DepositRoutine`), `Interact()` retiraba `actor.CarriedDish` sin detener la corrutina activa.
- **Cambio**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:245-246`
  - Se exige `!actor.IsBusy` antes de entregar `actor.CarriedDish` directamente desde `Interact()`.

### Hallazgo 8 [MEDIA] — `NullReferenceException` si `InventoryManager.Instance` es nulo en `WorkerController`
- **Verificación**: Real. Faltaban guardas de nulidad sobre `InventoryManager.Instance` en los 6 puntos señalados.
- **Cambios**:
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:587-591`: Guarda `InventoryManager.Instance == null` en el reporte de fallo de `CheckForWork`.
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:654-656`: Guarda `InventoryManager.Instance == null` en `GetMissingIngredientsText`.
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:679-683`: Guarda `InventoryManager.Instance == null` en `TryExecuteNextMiseEnPlaceStage`.
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:731-735`: Guarda `InventoryManager.Instance == null` en `TryObtainMissingIngredientsForMiseEnPlace`.
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:760-762`: Guarda `InventoryManager.Instance == null` en `ExecuteMiseEnPlaceCookingStage`.
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs:783-785`: Guarda `InventoryManager.Instance == null` en `ExecuteMiseEnPlaceCraftingStage`.

### Hallazgo 9 [MEDIA] — `Table.PlaceDish` puede rechazar el plato mientras `CustomerController.ReceiveDishFrom` asume éxito
- **Verificación**: Real. `Table.PlaceDish` retornaba sin indicar rechazo y `ReceiveDishFrom` asignaba `personalDish` y pasaba a `CustomerState.Eating`.
- **Cambios**:
  - `Assets/_Projet/Scripts/Restaurant/Table.cs:1011, 1036, 1099`: `PlaceDish` ahora devuelve `bool` (`false` cuando no hay pedido pendiente coincidente, `true` en caso exitoso).
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs:2365-2382`: `ReceiveDishFrom` verifica `if (!assignedTable.PlaceDish(dish, this)) return false;` antes de asignar `personalDish` y cambiar a `Eating`.

### Hallazgo 10 [BAJA] — `NullReferenceException` en `CustomerController.PartySeatRoutine` si `chair` y `assignedTable` son nulos
- **Verificación**: Real. `PartySeatRoutine` evaluaba `assignedTable.gridPosition` cuando `chair == null` sin comprobar `assignedTable != null`.
- **Cambio**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1232-1237`
  - Guarda inicial `if (chair == null && assignedTable == null) { if (partyController != null) partyController.DisbandPartyAndLeave(); yield break; }`.

### Hallazgo 11 [BAJA] — `CustomerManager.SelectCustomerType` puede lanzar `ArgumentOutOfRangeException` si `availableCustomerTypes` está vacío
- **Verificación**: Real. Si `availableCustomerTypes` estaba vacío, `eligible.Count == 0` accedía a `availableCustomerTypes[0]`.
- **Cambio**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:729-731`
  - Guarda inicial `if (availableCustomerTypes == null || availableCustomerTypes.Count == 0) return null;`.

---

## 2. Hallazgos pendientes (sin tocar, según instrucción)

- **Hallazgo 4 [MEDIA]**: Cliente restaurado tras Guardar/Cargar a mitad de servicio queda de pie sobre la silla (`CustomerController.ResumeWaiting` no llama `EnterSeatedPose()` ni `UpdateSeatedSortingOrder()`).
- **Hallazgo 5 [MEDIA]**: Pérdida de comensales en estados intermedios y grupos al Guardar/Cargar a mitad del servicio (`CustomerController.CaptureWaitingDiner`).
- **Hallazgo 6 [MEDIA]**: `OnApplicationPause` avanza cocción solo en `CookingStation` y puede quemar platos sin avanzar la paciencia ni `ApplianceWorkstation`.
- **Hallazgo 12 [BAJA]**: `DeliveryCounter.DiscardUnsafeDishes` destruye platos vencidos en silencio dentro de `HasSpace()`.

---

## 3. Tests de EditMode agregados

Archivo: `Assets/_Projet/Scripts/Core/Editor/ServicioFlujoFixEditModeTests.cs` (`[Category("L4_12_SERVICIO_FLUJO")]`, `NOT_RUN` en esta sesión):
1. `Finding01_FinishTask_WithWorkerCarryingDish_TransfersToWorkerAndReleasesKitchenControl`
2. `Finding02_ExecuteMiseEnPlaceCookingStage_DoesNotConsumeIngredientsBeforeCommit`
3. `Finding03_IsDeliveryOrderStillValid_HandlesNullOrderWithoutInfiniteLoop`
4. `Finding07_CustomerInteract_DoesNotHijackDish_WhenActorIsBusy`
5. `Finding08_WorkerController_NullInventoryManager_DoesNotThrow`
6. `Finding09_TablePlaceDish_ReturnsFalseOnMismatch_AndReceiveDishFromStaysWaiting`
7. `Finding10_PartySeatRoutine_WithNullChairAndTable_ExitsSafely`
8. `Finding11_SelectCustomerType_WhenEmpty_ReturnsNullWithoutException`
