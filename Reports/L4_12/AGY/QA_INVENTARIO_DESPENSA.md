# QA_INVENTARIO_DESPENSA — Informe de Revisión y Correcciones

## Alcance
Revisión estática de inventario, despensa, contenedores de frío (refrigerador/congelador), interfaz `InventoryUI` y manejo de platos sobrantes en `02_Restaurant` (sin ejecutar Unity ni modificar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas o fórmulas de economía).

---

## Bugs Confirmados y Corregidos

1. **`InventoryUI` no se suscribía a `GameEvents.OnInventoryUpdated` en `OnEnable`/`OnDisable`**
   - **Archivo**: `Assets/_Projet/Scripts/UI/InventoryUI.cs`
   - **Causa**: La suscripción ocurría solo en `Start()`. Si `InventoryUI` se abría antes de `Start()` o se cerraba/reabría desactivando su `GameObject` (`panelRoot == null`), la lista quedaba desactualizada tras comprar, cocinar o vender.
   - **Corrección**: Suscripción en `OnEnable()` (con `-=` previo) y desuscripción en `OnDisable()`. Se verificó que `CreateItemCard` y `CreateFurnitureCard` ya cumplen R27 (`iconImg.enabled = icon != null`).

2. **Ítems almacenados en frío con alias de ID quedaban ocultos/irrecuperables en `ApplianceWorkstation` y `PreservationManager`**
   - **Archivos**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs`, `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
   - **Causa**: `InventoryManager` conserva la clave original (ej. `ing_papa`, `ing_pan`, `ing_viena`), mientras `Resources.Load<IngredientSO>("Ingredients/" + itemID)` solo busca por nombre exacto de asset (`ing_potato`, `ing_bread`, `ing_vienesa`). Al guardar un alias en refrigerador/congelador, `ApplianceWorkstation.Operations()` devolvía `null` y omitía el botón de retiro.
   - **Corrección**: Se agregó `PreservationManager.ResolveIngredientByIdOrAlias(string itemID)` con fallback por `InventoryManager.NormalizeItemID`, usado tanto en `PreservationManager.FindIngredient` como en `ApplianceWorkstation.Operations()`.

3. **`PreservationManager.RetrieveFromColdStorage` fallaba cuando el stock estaba dividido entre refrigerador y congelador**
   - **Archivo**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
   - **Causa**: Buscaba una única entrada con `entry.amount >= amount`, fallando si las unidades estaban repartidas entre lote refrigerado (`isFrozen = false`) y congelado (`isFrozen = true`).
   - **Corrección**: Suma el stock total normalizado entre entradas coincidentes, valida capacidad en `InventoryManager` antes de retirar, y extrae de forma secuencial sin duplicar ni perder unidades.

4. **Posible pérdida de ingredientes en lavado/congelación/descongelación/compost si el destino estaba saturado (`int.MaxValue`)**
   - **Archivo**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
   - **Causa**: `WashIngredient`, `FreezeIngredient`, `ThawIngredient`, `RecycleSpoiledFoodToFertilizer` y `QuickDefrostInMicrowave` ejecutaban `RemoveItem` antes de validar si `target` cabía sin saturar.
   - **Corrección**: Se agregó validación `GetItemCount(targetID) > int.MaxValue - amount` previa a `RemoveItem`.

5. **NRE potencial al cargar `storedPreparedDishes` con entradas nulas desde guardado**
   - **Archivo**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
   - **Causa**: `LoadColdStorageFromSaveData` usaba `storedDishes.AddRange(save.storedPreparedDishes)` sin filtrar elementos `null`.
   - **Corrección**: Filtrado explícito `if (entry == null) continue;` al cargar.

---

## Verificaciones Sin Cambios Necesarios
- **Cantidades negativas / consumo y cancelación al cocinar**: `InventoryManager.AddItem`/`RemoveItem`/`ConsumeIngredients` operan de forma atómica con saturación segura; `CookingStation` y `ApplianceWorkstation` solo consumen ingredientes al hacer `CommitCooking`/`Commit` tras validar requisitos, por lo que cancelar en `Preparing` no pierde insumos.
- **Venta de platos sobrantes**: No existe venta directa de platos cocinados en mercado; los sobrantes de `DeliveryCounter` se conservan en frío (`TryStoreCounterDish` / `StoreAllUnclaimedDishesInColdStorage`), se recalientan para servicio (`ReheatStoredDish`) o se descartan (`DiscardDish`).

---

## Archivos Modificados / Creados
- `Assets/_Projet/Scripts/UI/InventoryUI.cs`
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
- `Assets/_Projet/Scripts/Core/Editor/InventarioDespensaEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/QA_INVENTARIO_DESPENSA.md` (nuevo)

---

## Pruebas EditMode Agregadas (`InventarioDespensaEditModeTests.cs`)
- `InventoryManager_AliasIdsAndNegativeQuantities_StackWithoutNegatives`
- `InventoryManager_ConsumeIngredients_IsAtomicWhenAnyRequirementMissing`
- `InventoryUI_OnEnableBeforeStart_RefreshesOnInventoryUpdate_AndHidesNullIconR27`
- `ColdStorage_StoreAndRetrieveSplitBatchesAndAliases_PreservesExactCount`
- `PreservationManager_WashAndFreeze_DoNotLoseSourceOnTargetSaturation`
- `PreservationManager_LoadSaveWithNullStoredDish_DoesNotThrow`
- `DeliveryCounter_StoreLeftoverDishInColdStorage_MovesWithoutDuplicating`

*Nota: No se ejecutó Unity por restricción explícita de la tarea.*
