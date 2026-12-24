# QA_INVENTARIO — Revisión, Corrección y Pruebas (02_Restaurant)

## Alcance Revisado
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs` (agregar, quitar, conteo normalizado, saturación, carga/guardado)
- `Assets/_Projet/Scripts/UI/InventoryUI.cs` (refresco tras eventos, pestaña Ingredientes y Almacén de Objetos, cumplimiento R27)
- Despensa inicial (`RestaurantBootstrap.cs`, `InventoryManager.LoadFromSaveOrDefaults`, `starterItemsGranted`)
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs` y `Assets/_Projet/Scripts/UI/PreservationUI.cs` (refrigerador, congelador, fresco, congelado, descongelando, vencido/descompuesto, caducidad en pausa y offline)
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` y `Assets/_Projet/Scripts/Crafting/CraftingStation.cs` (fregadero y procesador: transformación lavado/picado y entrega atómica)
- `Assets/_Projet/Scripts/Save/SaveManager.cs` (persistencia y restauración de inventario y almacenamiento en frío)

## Hallazgos y Correcciones Aplicadas

1. **Tarjetas duplicadas en `InventoryUI` para IDs alias (`ing_meat` / `ing_carne_vacuno`)**
   - **Archivo**: `Assets/_Projet/Scripts/UI/InventoryUI.cs`
   - **Causa**: `RefreshInventory()` iteraba todos los `IngredientSO` de `Resources/Ingredients` y consultaba `GetItemCount(ing.ingredientID)` (que normaliza alias). Al existir tanto `ing_meat.asset` como `ing_carne_vacuno.asset`, el mismo stock se renderizaba dos veces.
   - **Corrección**: Se deduplicó la selección por `InventoryManager.NormalizeItemID(ing.ingredientID)`, priorizando el `IngredientSO` cuya clave exacta existe en `InventoryManager.GetAllItems()`.

2. **Operaciones duplicadas en refrigerador/congelador (`ApplianceWorkstation`)**
   - **Archivo**: `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
   - **Causa**: `Operations()` agregaba opciones `store:` por cada `IngredientSO` sin deduplicar alias normalizados.
   - **Corrección**: Se deduplicaron los candidatos `store:` por `InventoryManager.NormalizeItemID(ing.ingredientID)`.

3. **Normalización, saneamiento en carga y respeto de pausa/desactivación en `PreservationManager`**
   - **Archivo**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
   - **Hallazgos**:
     - `StoreInColdStorage`, `RetrieveFromColdStorage`, `HasColdItem`, `RetrieveColdItemForProduction` e `IsPerishableStillTracked` comparaban `itemID` de forma literal en lugar de normalizada, pudiendo duplicar entradas en frío o fallar al retirar por alias.
     - `LoadColdStorageFromSaveData` no filtraba entradas inválidas (`amount <= 0`, `itemID` vacío) ni fusionaba duplicados.
     - `ApplyOfflineSpoilage` no verificaba `if (!enableSpoilage) return;` y podía exceder `maxSpoilOffline` en el último lote.
     - `Update()` y `TickAmbientSpoilage()` no validaban explícitamente `Time.timeScale <= 0f` / `deltaSeconds <= 0f`.
   - **Corrección**: Comparación normalizada en frío, saneamiento y fusión en carga, guarda `enableSpoilage` y tope estricto en `ApplyOfflineSpoilage`, y guarda `Time.timeScale <= 0f` / `deltaSeconds <= 0f`.

4. **Recolección atómica en `CraftingStation` (Procesador)**
   - **Archivo**: `Assets/_Projet/Scripts/Crafting/CraftingStation.cs`
   - **Causa**: `CollectCraftedItemImmediate()` reseteaba `currentState = CraftingState.Idle` antes de validar `result != null`, `amount > 0` y capacidad en `InventoryManager`.
   - **Corrección**: Validación previa de resultado, cantidad positiva y no saturación antes de limpiar el estado de la estación.

## Pruebas Agregadas
- `Assets/_Projet/Scripts/Core/Editor/InventarioFlujoEditModeTests.cs`:
  - `InventoryUI_RefreshInventory_DeduplicatesAliasIngredients_AndRefreshesOnUpdate`
  - `PreservationManager_ColdStorage_NormalizesAliasIDs_WithoutDuplication`
  - `PreservationManager_LoadColdStorage_SanitizesAndMergesDuplicates`
  - `PreservationManager_OfflineSpoilage_RespectsDisableFlag_AndZeroDeltaPause`
  - `CraftingStation_CollectCraftedItemImmediate_DoesNotLoseItemWhenSaturated`

## Verificación
- `python Reports/Dispatch/precompila.py`: **0 errores** en las 4 configuraciones (`Assembly-CSharp`, `Assembly-CSharp-Editor`, `Jugador-PC`, `Jugador-Android`).
- Nota: No se ejecutó Unity (según restricción de la tarea), por lo que las pruebas EditMode quedaron compiladas y verificadas vía Roslyn, pendientes de ejecución en TestRunner dentro de Unity.
