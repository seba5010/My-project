# REV_CRUZADO_RECARGA

## Resumen Ejecutivo

Revisión estática cruzada (sin ejecutar Unity) del cambio de `iceman` documentado en `Reports/L4_12/AGY/QA_RECARGA_SERVICIO.md` sobre `Assets/_Projet/Scripts/Restaurant/Table.cs` (`RestoreServingFromEntry`) y las pruebas en `Assets/_Projet/Scripts/Core/Editor/QaRecargaServicioEditModeTests.cs`.

**Veredicto:** El cambio en `Table.RestoreServingFromEntry` **no rompe** ninguno de los 5 flujos operativos revisados en carga normal de escena/app, pero **sí invalida una prueba EditMode preexistente** en `ServingAndFacadesV2EditModeTests.cs` que asumía el contrato anterior (restaurar platos `Served` activos sin cliente). No se aplicaron cambios de código; se documentan los hallazgos para decisión/actualización de la suite.

---

## Verificación de Flujos Solicitados

### 1. Carga normal de una mesa con clientes que siguen vivos
- **Estado:** Sin regresión en el flujo normal de carga de escena/app.
- **Análisis:** En `Villa del Chef`, `SaveData` no serializa `CustomerController` ni `CustomerPartyController` sentados (`CustomerManager.RestoreWaitingDiners` solo restaura comensales en espera exterior). `Table.TryRestoreServingFromSaveManager()` se ejecuta una sola vez en `Table.Start()` (protegido por `hasRestoredServingFromSave`) y `Table.RestoreAllTablesFromSave(data)` se ejecuta en `BuildManager.RestoreLayoutFromSave(data)` tras reconstruir el mobiliario, antes de que existan clientes sentados.
- **Nota de alcance:** Si en el futuro se implementara una recarga *in-place* sin reiniciar escena mientras hay clientes sentados vivos, `RestoreServingFromEntry` limpiaría `currentCustomer`, `currentParty`, `pendingDinerOrders` y reservas dejando huérfanos a esos `CustomerController` (y sin limpiar `chair.isOccupied`). En la arquitectura actual de reinicio de escena/app esto no ocurre.

### 2. Grupos de varios comensales (`CustomerPartyController`)
- **Estado:** OK.
- **Análisis:** Si un grupo de 2 a 4+ comensales cierra la app con parte o la totalidad de sus plazas en `Served` o `EmptyDirty`, `PopulateServingSaveEntry` guarda todos los slots activos. Al recargar, `RestoreServingFromEntry` limpia `currentParty` y `pendingDinerOrders`, convierte todos los slots `Served` a `EmptyDirty` mediante `TransitionSlotToEmptyDirty(slot)` (manteniendo las visuales de vajilla sucia por puesto y la panera si aplica) y deja `needsCleaning = true`, `tableState = TableState.Dirty`, `isCleaningReserved = false`. Al limpiar (`FinishCleaning`), `ClearAllPlacedDishes()` libera todos los slots y la mesa vuelve a `TableState.Available` apta para `CanAccommodateParty`.

### 3. Limpieza por el ayudante (`WorkerController`)
- **Estado:** OK.
- **Análisis:** `WorkerController.FindDirtyTable()` busca mesas activas con `(table.tableState == TableState.Dirty || table.needsCleaning) && !table.isCleaningReserved`. `RestoreServingFromEntry` establece exactamente `needsCleaning = true`, `tableState = TableState.Dirty` e `isCleaningReserved = false`. Luego `CleaningTaskRoutine` reserva la mesa, llama a `StartCleaning()` (`TableState.Cleaning`) y al finalizar llama a `FinishCleaning()`, que ejecuta `ClearAllPlacedDishes()` y restaura `TableState.Available`.

### 4. Vinculación de sillas (`chairs`, `boundChair`, `RebindChairsToSlots`)
- **Estado:** OK.
- **Análisis:** `RestoreServingFromEntry` llama a `EnsureSurfaceSlots()` (`SyncTableSocketsAndSlots()`), el cual preserva los `TableSurfaceSlot` existentes por `slotId` y ejecuta `RebindChairsToSlots()` sin vaciar `chairs` ni perder `boundChair`. En `BuildManager.RestoreLayoutFromSave`, `LinkAllTablesToAdjacentChairs()` corre antes de `Table.RestoreAllTablesFromSave(data)`, por lo que el vínculo mesa-silla queda intacto.

### 5. Modo construcción al mover una mesa (`BuildManager`)
- **Estado:** OK (mejora respecto al estado previo).
- **Análisis:** `BuildManager.StartMovingObject` bloquea mover una mesa si `table.BlocksBuilding` es `true` (lo cual incluye `tableState != TableState.Available || needsCleaning || ... || surfaceSlots.Exists(slot => slot != null && slot.IsOccupied)`). Con el cambio de `iceman`, una mesa que quedó con plato `Served` huérfano ahora pasa a `Dirty` y puede limpiarse; una vez limpia (`FinishCleaning`), `BlocksBuilding` pasa a `false` y el jugador puede moverla normalmente (`UnlinkAllChairs` -> `Setup` -> `AutoDetectAdjacentChairs` -> `ReevaluateChairsLeftBehindAfterTableMove`). `hasRestoredServingFromSave` evita re-restauraciones indeseadas tras moverla.

---

## Revisión de Pruebas (`QaRecargaServicioEditModeTests.cs` y suite existente)

### `Assets/_Projet/Scripts/Core/Editor/QaRecargaServicioEditModeTests.cs`
- **`using`s y compilación:** Correctos (`System`, `System.Collections.Generic`, `NUnit.Framework`, `UnityEngine`, `VillaDelChef.Cooking`, `VillaDelChef.Restaurant`, `VillaDelChef.Save`, `VillaDelChef.ScriptableObjects`).
- **Cobertura revisada:**
  - `Table_RestoreServedDishWithoutCustomer_BecomesDirtyAndUnblocksTable`: valida round-trip JSON, conversión de `Served` a `EmptyDirty`, `TableState.Dirty`, `needsCleaning == true`, limpieza de `isReserved`, `isOrderTakingReserved`, `isCleaningReserved`, `currentCustomer` y `pendingDinerOrders`.
  - `Table_RestoreDirtyEntry_ClearsTransientReservations`: valida que restaurar una entrada sucia limpia reservas transitorias previas.
  - `DeliveryCounter_RestoreFromSave_IsGuardedAgainstDoubleRestore` y `DeliveryCounter_RestoreFromSave_EmptySave_DoesNotCreateDishes`: validan idempotencia y guardia en save vacío.

### Conflicto detectado en prueba existente (`ServingAndFacadesV2EditModeTests.cs`)
- **Hallazgo:** En `Assets/_Projet/Scripts/Core/Editor/ServingAndFacadesV2EditModeTests.cs` (líneas 173-180), la prueba `Table_ServeSaveLoad_PersistsDishAndDirtyPlate_AndCleanRemovesEverything` espera el comportamiento anterior:
  - `Assert.AreEqual(TableSlotServingState.Served, restoredSlot.servingState, ...)`
  - `Assert.IsNotNull(restoredSlot.placedDish, ...)`
- Con el cambio actual de `RestoreServingFromEntry`, esa prueba fallará en Unity Test Runner porque `restoredSlot.servingState` ahora pasa a `EmptyDirty` y `placedDish` se destruye (`null`). Se requiere alinear esa prueba con el nuevo contrato `QA_RECARGA_SERVICIO` si se desea mantener verde la suite completa.

---

## Observaciones Menores (No bloqueantes) en `Table.cs`

1. **Instanciación y destrucción inmediata en `RestoreServingFromEntry` (líneas 1910-1996):** Para slots `Served` con `recipeID` válido, el método primero instancia `Dish_{recipeName}` y llama a `PlaceDishOnSlotInternal`, y líneas más abajo (en `if (anyRestoredServed)`) destruye `slot.placedDish.gameObject` y llama a `TransitionSlotToEmptyDirty(slot)`.
2. **Orden de liberación de socket en PlayMode:** En `if (anyRestoredServed)`, se destruye `slot.placedDish.gameObject` y se asigna `slot.placedDish = null` *antes* de llamar a `TransitionSlotToEmptyDirty(slot)`, por lo que `TransitionSlotToEmptyDirty` omite `socketHost.ReleaseItem(d.gameObject)`. En PlayMode (`Destroy` diferido al fin de frame), el slot de `FurnitureSocketHost` retiene la referencia hasta el siguiente frame (`CleanupDestroyedOccupant`) o hasta `FinishCleaning()`. No rompe la limpieza ni la restauración, pero llamar directamente a `TransitionSlotToEmptyDirty(slot)` (sin destruir manualmente antes) evitaría esa omisión.

---

## Archivos Modificados

- Ninguno en código ni tests; solo se generó este informe en `Reports/L4_12/AGY/REV_CRUZADO_RECARGA.md`.
