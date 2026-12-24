# FIX_PASS136_AGY

## Diagnóstico con evidencia (`Reports/L4_12/pass136/editmode.xml` y `fallas_detalle.txt`)

Las 4 pruebas fallidas en la pasada 136 (`Expected: True / But was: False`) comparten la misma causa raíz en el setup de pruebas EditMode: **`ExpansionManager.UnlockExpansion(...)` rechazó la compra por falta de estrellas de maestría (`requiredMasteryStars`)**, por lo que nunca se ejecutó `ApplyExpansion` ni `GameEvents.TriggerExpansionUnlocked`. No se detectó ningún bug de producción en la apertura de vanos ni en el catálogo de construcción.

1. **`TallerTerrazaEditModeTests.Taller_BaseAppliancesRemainAvailable_AndExpCraftingUnlocksRoomAndAStarRoute` (línea 180)**
   - **Evidencia en `editmode.xml`:** `[ExpansionManager] No se puede desbloquear 'Taller de Molienda & Artesanía': Requiere 6 estrellas de maestría culinaria acumuladas (Tienes 0).`
   - **Causa:** `CreateMasteryManager(int stars)` usaba reflexión sobre el campo inexistente `"masteryStarsByRecipe"` en lugar del campo real `"records"` (`Dictionary<string, RecipeMasteryManager.RecipeMasteryRecord>`) de `RecipeMasteryManager.cs`, dejando `GetTotalMasteryStars()` en `0`. Adicionalmente, `CreateRoomWithDoorway` no invocaba `OnEnable` sobre `RestaurantExpansionRoom` en EditMode, por lo que no quedaba suscrito a `GameEvents.OnExpansionUnlocked`.
   - **Lado correcto:** Test (`TallerTerrazaEditModeTests.cs`).

2. **`TallerTerrazaEditModeTests.Terraza_BlocksBeforePurchase_CountsTablesAndOpensAStarRouteAfterPurchase` (línea 314)**
   - **Evidencia en `editmode.xml`:** `[ExpansionManager] No se puede desbloquear 'Terraza del Jardín': Requiere 1 estrellas de maestría culinaria acumuladas (Tienes 0).`
   - **Causa:** Mismo fallo en `CreateMasteryManager(int stars)` (`"masteryStarsByRecipe"` vs `"records"`) y falta de suscripción `OnEnable` en `CreateRoomWithDoorway`.
   - **Lado correcto:** Test (`TallerTerrazaEditModeTests.cs`).

3. **`HuertoInteriorEditModeTests.CompraHuerto_HabilitaSeisParcelas_YNoDuplicaAlRecargar` (línea 220)**
   - **Evidencia en `editmode.xml`:** `[ExpansionManager] No se puede desbloquear 'Huerto Alto del Valle': Requiere 1 estrellas de maestría culinaria acumuladas (Tienes 0).`
   - **Causa:** `exp_crops.asset` exige `requiredMasteryStars: 1`, pero el test no inicializaba `RecipeMasteryManager` con estrellas suficientes (`GetTotalMasteryStars()` devolvía `0`).
   - **Lado correcto:** Test (`HuertoInteriorEditModeTests.cs`).

4. **`HuertoInteriorEditModeTests.HornoALena_DisponibleEnCatalogoSoloConExpCropsComprada` (línea 451)**
   - **Evidencia en `editmode.xml`:** `[ExpansionManager] No se puede desbloquear 'Huerto Alto del Valle': Requiere 1 estrellas de maestría culinaria acumuladas (Tienes 0).`
   - **Causa:** Mismo déficit de inicialización de `RecipeMasteryManager` frente a `exp_crops.requiredMasteryStars = 1`.
   - **Lado correcto:** Test (`HuertoInteriorEditModeTests.cs`).

## Cambios realizados

- `Assets/_Projet/Scripts/Core/Editor/TallerTerrazaEditModeTests.cs`:
  - Actualizado `CreateMasteryManager(int stars)` para poblar el diccionario real `records` (`RecipeMasteryRecord.masteryStars = stars`).
  - Actualizado `CreateRoomWithDoorway(...)` para invocar `OnEnable` en `RestaurantExpansionRoom` y desuscribir `OnDisable` en `TearDown` (paridad EditMode con `OnEnable`/`OnDisable` de PlayMode).
- `Assets/_Projet/Scripts/Core/Editor/HuertoInteriorEditModeTests.cs`:
  - Agregado `CreateMasteryManager(int stars)` poblando `records` y llamado con `Mathf.Max(1, expCrops.requiredMasteryStars)` en `CompraHuerto_HabilitaSeisParcelas_YNoDuplicaAlRecargar` y `HornoALena_DisponibleEnCatalogoSoloConExpCropsComprada`.

## Verificación

- `python Reports/Dispatch/precompila.py`: ejecutado tras los cambios con **0 errores**.
- No se modificaron `SaveManager.cs`, `QuestSO.cs`, `SaveData.cs`, fórmulas de economía, arte ni escenas.
