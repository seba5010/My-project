# FIX_PASS153 — Corrección de 5 fallas en `HuertoEditModeTests`

- **Fecha**: 2026-12-24
- **Fuente de fallas**: `Reports/L4_12/pass153/fallas_detalle.txt`
- **Archivo modificado**: `Assets/_Projet/Scripts/Core/Editor/HuertoEditModeTests.cs`
- **Código de producción modificado**: Ninguno (las 5 fallas correspondieron a preparación/aserciones de prueba en EditMode).

---

## Diagnóstico y Correcciones

### 1. Tres pruebas fallan por `StartCoroutine` sobre `QA_CropPlot_0` inactivo
- **Pruebas afectadas**:
  - `AllSixPlots_ZeroToFive_PlantGrowFertilizeHarvest_AndSaveRoundTrip`
  - `Harvest_DeliversExactIdAndAmount_AndDoubleTapDoesNotDuplicate`
  - `SeedsNotCharged_WhenPlantFails`
- **Causa raíz**: `CreatePlot` creaba los `GameObject` de las parcelas mediante `CreateInactiveHost` (`SetActive(false)`). Al invocar `CropPlot.Plant(...)`, se llama a `WorldObjectJuice.PlayTouchFeedback(...)` → `WorldObjectJuice.Punch(...)` → `StartCoroutine(PunchRoutine(...))`, lo cual dispara el error de Unity `[Error] Coroutine couldn't be started because the the game object 'QA_CropPlot_0' is inactive!` en EditMode.
- **Corrección aplicada**: En `CreatePlot(int index, Vector2Int gridPos)` se agregó `go.SetActive(true);` para que las parcelas de prueba estén activas en la jerarquía al ejecutar `Plant()`. No se modificó código de producción.

### 2. `FarmingManager_OnDisableAndDestroy_CleansSingletonAndEventsSafely` (`Instance` no queda `null`)
- **Causa raíz**: `QA_Huerto_FarmingManager` se crea inactivo en `SetupCoreManagers` (`CreateInactiveHost`). En Unity EditMode, `Object.DestroyImmediate(farmingManager.gameObject)` sobre un `GameObject` inactivo que nunca ejecutó `Awake` no invoca `OnDestroy()`. Por ello, aunque el objeto nativo se destruye (`But was: <null>` en NUnit), la referencia manejada en `FarmingManager.Instance` no pasa por `OnDestroy()` y no queda en `null` C#.
- **Verificación en producción**: `FarmingManager.OnDestroy()` (`Assets/_Projet/Scripts/Managers/FarmingManager.cs:96-102`) sí desuscribe `OnCropPlanted`, `OnCropHarvested`, `OnCropFertilized` y ejecuta `if (Instance == this) Instance = null;`. No es bug de producción.
- **Corrección aplicada**: En el test, se invoca `InvokeMethod(farmingManager, "OnDestroy");` antes de `UnityEngine.Object.DestroyImmediate(farmingManager.gameObject);`.

### 3. `StationHorno_LockedBeforeExpCrops_UnlockedAndInCatalogAfterPurchase` (`Expected: 1 / But was: 33`)
- **Causa raíz**: No es un bug de producción. `BuildUI.PopulateCatalog()` (`Assets/_Projet/Scripts/UI/BuildUI.cs:287-292`) carga automáticamente todos los `FurnitureSO` desde `Resources.LoadAll<FurnitureSO>("Furniture")` y los agrega a `catalogItems` si no estaban presentes. Luego filtra por `BuildFilter.Cocina` (`KitchenModuleRules.IsKitchen(item)`) y `BuildManager.CanPurchaseFurniture(...)`. Al desbloquear `exp_crops`, `station_horno` sí aparece en el catálogo junto con los otros 32 ítems de cocina desbloqueados (33 tarjetas en total).
- **Verificación en producción**: `BuildManager.CanPurchaseFurniture` (`Assets/_Projet/Scripts/Building/BuildManager.cs:528-533`) bloquea `station_horno` y `station_horno_stone` hasta que `exp_crops` esté desbloqueado, y `BuildUI.PopulateCatalog()` lo incluye correctamente al desbloquear `exp_crops`.
- **Corrección aplicada**: Se reemplazó `Assert.AreEqual(1, itemsGO.transform.childCount, ...)` por `Assert.IsNotNull(itemsGO.transform.Find(hornoSO.furnitureName), ...)` y `Assert.GreaterOrEqual(itemsGO.transform.childCount, 1)`.

---

## Verificación
- **Nota**: No se ejecutó Unity ni el runner de pruebas, cumpliendo la restricción explícita de no ejecutar Unity en esta tarea.
- Se verificó mediante `git status` / diff que únicamente se modificó `HuertoEditModeTests.cs` y se creó este informe `FIX_PASS153.md`.
