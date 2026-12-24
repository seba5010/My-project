# QA_HUERTO — Revisión de la expansión Huerto (`exp_crops`) en `02_Restaurant`

**Fecha:** 2026-12-24  
**Alcance:** Parcelas `CropPlot` (índices 0..5), siembra, crecimiento, fertilización/riego, cosecha e inventario, crecimiento offline, bloqueo previo a `exp_crops`, cobro de semillas, desbloqueo de `station_horno` en catálogo y ciclo de vida de `FarmingManager`.  
**Nota de entorno:** No se ejecutó Unity (prohibido por instrucción explícita). Las pruebas EditMode se redactaron y verificaron por inspección estática del código y contratos de API.

---

## 1. Hallazgos y Bugs Confirmados

### Bug 1 — `FarmingManager`: la corrutina `CentralizedFarmingTickRoutine` no se reinicia tras `OnDisable` / `OnEnable`
- **Archivo:** `Assets/_Projet/Scripts/Managers/FarmingManager.cs`
- **Descripción:** `CentralizedFarmingTickRoutine()` se iniciaba únicamente en `Start()`. Si el `GameObject` de `FarmingManager` se desactiva y vuelve a activarse (`OnDisable` detiene todas las corrutinas en Unity), `Start()` no vuelve a ejecutarse, dejando el tick de crecimiento detenido permanentemente.
- **Corrección mínima aplicada:** Se agregó control de referencia (`tickCoroutine` y `hasStarted`) con `StartTickRoutine()` llamado desde `Start()` y desde `OnEnable()` cuando `hasStarted == true`, y detención limpia en `OnDisable()`. Al cambiar de escena (`OnDestroy`), los eventos `OnCropPlanted`, `OnCropHarvested` y `OnCropFertilized` siguen desuscribiéndose y `Instance` queda en `null`.

### Bug 2 — `CropPlot.IsHuertoUnlocked()`: comparación sensible a mayúsculas en el fallback de `SaveData`
- **Archivo:** `Assets/_Projet/Scripts/Farming/CropPlot.cs`
- **Descripción:** Cuando `ExpansionManager.Instance` es `null` y existe `SaveManager.ExistingInstance`, `IsHuertoUnlocked()` usaba `save.unlockedExpansions.Contains("exp_crops")` (sensible a mayúsculas), a diferencia de `ExpansionManager`, `RestaurantExpansionRoom` y `ExpansionRoomController`, que comparan `expansionID` con `StringComparison.OrdinalIgnoreCase`.
- **Corrección mínima aplicada:** Se reemplazó `Contains(HuertoExpansionId)` por `Exists(id => string.Equals(id, HuertoExpansionId, StringComparison.OrdinalIgnoreCase))`.

---

## 2. Áreas Verificadas sin Bugs Adicionales

1. **6 parcelas `CropPlot` (índices 0..5):**
   - En `02_Restaurant.unity` existen 6 parcelas con `plotIndex` `0..5` (`CropPlot_8_17`, `CropPlot_13_17`, `CropPlot_18_17`, `CropPlot_West_Row2_1..3`).
   - `FarmingManager.RegisterPlot` preserva `plotIndex >= 0` único y `RestorePlotFromSave` busca primero por `plotIndex` único (evitando colisiones en parcelas 3..5 con `gridPosition = (0,0)`).
2. **Cosecha, ID/cantidad y doble toque:**
   - `CropPlot.Harvest()` valida `harvestInProgress`, `IsHuertoUnlocked()`, `currentState == PlotState.ReadyToHarvest`, `plantedCrop != null`, `amount > 0` y saturación de inventario antes de llamar `InventoryManager.AddItem(ingredient.ingredientID, amount, out _)`, limpiando la parcela inmediatamente después para impedir duplicación en doble toque.
3. **Crecimiento offline:**
   - `CropPlot.RestoreState` y `CropPlot.TickGrowth` usan `Math.Max(0L, now - timestamp)`, evitando tiempos negativos si el reloj retrocede y permitiendo madurar al completar `totalGrowthTimeSeconds`.
4. **Bloqueo antes de comprar `exp_crops`:**
   - `CanInteract`, `OnInteract()`, `Plant()`, `ApplyFertilizer()` y `Harvest()` verifican `IsHuertoUnlocked()`.
5. **Cobro de semillas:**
   - `CropPlot.Plant()` valida bloqueo, estado `Empty`, `crop != null` y saldo (`HasCoins`) antes de `SpendCoins(..., CoinSpendSource.Siembra)`. `CropSelectionUI.OnPlantCropClicked` delega en `targetPlot.Plant(crop)` sin cobro adicional.
6. **Horno a leña (`station_horno`):**
   - `BuildManager.CanPurchaseFurniture("station_horno")` y `"station_horno_stone"` requieren `ExpansionManager.Instance.IsExpansionUnlocked("exp_crops")`.
   - `BuildUI` escucha `GameEvents.OnExpansionUnlocked` (`RefreshExpansion`) y `OnBuildModeToggled` para repoblar el catálogo; `station_horno` pertenece a `FurnitureCategory.Cocina`, visible en `Cocina`, `Disponibles` y `Todos`.

---

## 3. Archivos Cambiados / Creados

- [FarmingManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/FarmingManager.cs) — Gestión segura de `tickCoroutine` en `OnEnable` / `OnDisable` / `Start`.
- [CropPlot.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Farming/CropPlot.cs) — Comparación `OrdinalIgnoreCase` en el fallback de `SaveData` dentro de `IsHuertoUnlocked()`.
- [HuertoEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/HuertoEditModeTests.cs) — Nuevas pruebas unitarias EditMode (`[Category("QA_HUERTO")]`).
- [QA_HUERTO.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/QA_HUERTO.md) — Este informe.

---

## 4. Pruebas EditMode Agregadas (`HuertoEditModeTests.cs`)

- `AllSixPlots_ZeroToFive_PlantGrowFertilizeHarvest_AndSaveRoundTrip`: Siembra, fertilización (`+50%`), crecimiento, guardado en `SaveData` y cosecha exacta de las 6 parcelas (`plotIndex` 0..5, incluyendo `(0,0)` en índices 3..5).
- `Harvest_DeliversExactIdAndAmount_AndDoubleTapDoesNotDuplicate`: Verifica ID/cantidad exacta y ausencia de duplicación ante doble toque consecutivo.
- `OfflineGrowth_NegativeElapsedTimeClampsToZero_AndEventuallyMatures`: Verifica clamping a `0` ante timestamp futuro, maduración posterior y maduración inmediata tras tiempo offline suficiente.
- `PlotsLockedBeforeExpCrops_CannotPlantFertilizeOrHarvest`: Verifica bloqueo previo a `exp_crops` y fallback case-insensitive de `SaveData`.
- `SeedsNotCharged_WhenPlantFails`: Verifica que no se descuentan monedas si falta saldo, el cultivo es `null` o la parcela está ocupada.
- `StationHorno_LockedBeforeExpCrops_UnlockedAndInCatalogAfterPurchase`: Verifica bloqueo de `station_horno` / `station_horno_stone` antes de `exp_crops`, desbloqueo posterior y aparición en `BuildUI` (`Cocina`).
- `FarmingManager_OnDisableAndDestroy_CleansSingletonAndEventsSafely`: Verifica limpieza de `Instance` y desuscripción de eventos al destruirse `FarmingManager`.
