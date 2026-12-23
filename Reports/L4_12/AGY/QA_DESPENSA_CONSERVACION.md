# QA_DESPENSA_CONSERVACION

**Fecha:** 2026-12-23  
**Ámbito:** `InventoryManager`, `PreservationManager`, `station_refrigerador` / `station_congelador` (`ColdStorageStation`, `ApplianceWorkstation`, `PreservationUI`), `InventoryUI`, `DeliveryCounter` / `DishInstance`, `CropPlot` y `PhoneShopService`.  
**Nota de ejecución:** Por instrucción explícita, **no se ejecutó Unity** en esta sesión; las correcciones y pruebas EditMode fueron verificadas por inspección estática del código.

---

## 1. Hallazgos y Correcciones Aplicadas

### 1.1 Aviso poco claro al caducar ingredientes (`PreservationManager.TickAmbientSpoilage`)
- **Problema:** Al vencer un ingrediente a temperatura ambiente, `PreservationManager.TickAmbientSpoilage` mostraba en `FloatingTextManager` el identificador interno crudo (`spoilID`, p. ej. `ing_tomate` o `ing_carne_vacuno`) en lugar del nombre legible del ingrediente (`ing.ingredientName`).
- **Corrección:** En [PreservationManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/PreservationManager.cs#L311-L320), se resuelve `FindIngredient(spoilID)` y se usa `spoiledIng.ingredientName` (con fallback a `spoilID` si no existe asset) para mostrar `⚠️ 1x {displayName} caducó a temp. ambiente`.

### 1.2 Pérdida de cantidades al retirar del refrigerador/congelador o por desbordamiento en almacenamiento (`PreservationManager`)
- **Problema:**
  1. `PreservationManager.RetrieveFromColdStorage` descontaba `amount` de `coldStorage` (e incluso eliminaba la entrada) antes de comprobar si `InventoryManager.Instance != null` y usando `AddItem(itemID, amount)` sin verificar `out int added`. Si el inventario estaba saturado en `int.MaxValue`, las unidades se perdían del almacenamiento en frío sin ingresar al inventario.
  2. `PreservationManager.RetrieveColdItemForProduction` presentaba el mismo problema de pérdida de unidades cuando `InventoryManager.AddItem` saturaba.
  3. `PreservationManager.StoreInColdStorage` acumulaba `existing.amount += amount` sin validar `existing.amount > int.MaxValue - amount` antes de retirar del inventario.
- **Corrección:** En [PreservationManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/PreservationManager.cs#L442-L545) y [PreservationManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/PreservationManager.cs#L807-L814):
  - Se añadió guardia contra overflow en `StoreInColdStorage` antes de llamar a `RemoveItem`.
  - Se extrajo el helper `TryRetrieveFromColdEntry(ColdStorageItemEntry entry, int amount)` usado por `RetrieveFromColdStorage` y `RetrieveColdItemForProduction`: valida `InventoryManager.Instance != null`, inserta con `AddItem(..., out int added)` y revierte con `RemoveItem` si `added < amount`, descontando de `coldStorage` únicamente cuando el ingreso completo tuvo éxito.

---

## 2. Revisión de Casos (Sin Cambios en Fórmulas, Tiempos ni `SaveData`)

| Caso | Estado | Evidencia en código |
| :--- | :--- | :--- |
| **1. Ingredientes que se echan a perder y claridad del aviso** | **Corregido** | `PreservationManager.TickAmbientSpoilage` ahora muestra `ingredientName`. `ApplyOfflineSpoilage` ya mostraba aviso legible (`⚠️ {spoiledCount} alimentos caducaron por falta de frío.`). |
| **2. Guardar y sacar en refrigerador / congelador sin duplicar ni perder cantidades** | **Corregido** | `ApplianceWorkstation` separa `IsFreezer` (`station_congelador` vs `station_refrigerador`) y opera con `StoreInColdStorage` / `RetrieveColdItemForProduction`. `PreservationManager` ahora valida saturación/nulos antes de descontar en `coldStorage`. |
| **3. Platos preparados que se enfrían o vencen en mostrador** | **OK** | `DishInstance.IsSafeToServe` / `IsExpiredForDelivery` validan `FreshServingWindowSeconds` y `ReheatedServingWindowSeconds`. `DeliveryCounter.FindMatchingDish` y `TakeNextDish` rechazan platos vencidos; `DiscardUnsafeDishes` (llamado también por `HasSpace()`) los retira y avisa `¡{dishName} venció en mostrador!`. `StorePreparedDish` exige `CanBeStored()`. |
| **4. Stock que llega a cero con pedidos activos** | **OK** | `InventoryManager.RemoveItem` y `ConsumeIngredients` son atómicos y eliminan entradas en `0`. `CookingStation.CanCook` y `CommitCooking` revalidan `HasIngredients` / `ConsumeIngredients`. `WorkerSupplyMonitor` detecta pedidos pendientes sin stock (`severity = 2`) y notifica al jugador. |
| **5. Inventario lleno al comprar en teléfono o al cosechar** | **OK** | `PhoneShopService` (`ExecuteOrder`, `ExecuteCheckoutCart`, `ExecuteClaim`) usa `AddItem(..., out added)` y revierte monedas (`RestoreCoinsSnapshot`), carrito y `phoneShopOrders` si `added < quantity`. `CropPlot.Harvest` valida `GetItemCount > int.MaxValue - amount` y `AddItem(..., out _)` antes de vaciar la parcela. |

---

## 3. Pruebas EditMode Agregadas (Sin Escribir Save Real)

Archivo creado: [DespensaConservacionQAEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/DespensaConservacionQAEditModeTests.cs)

Cobertura implementada (usando `SaveManager` en memoria vía reflexión y restaurando singletons en `[TearDown]`):
1. `ColdStorage_StoreAndRetrieve_RefrigeratorAndFreezer_PreservesExactQuantitiesWithoutDuplication`
2. `ColdStorage_RetrieveWhenInventorySaturated_DoesNotLoseItems`
3. `CounterDishes_ExpiredOnCounter_AreRejectedAndDiscarded`
4. `ActiveOrderStockZero_ConsumeIngredients_RejectsAtomicallyWithoutPartialSpend`
5. `FullInventory_CropHarvest_PreservesReadyCropWithoutLoss`
6. `FullInventory_PhoneShopDirectOrder_RollsBackCoinsAndOrder`
