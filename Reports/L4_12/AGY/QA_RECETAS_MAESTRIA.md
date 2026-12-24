# QA_RECETAS_MAESTRIA — Informe de Auditoría y Correcciones

Fecha: 2026-12-24  
Ámbito: Flujo de recetas, menú de clientes por estación/electrodoméstico, maestría culinaria (estrellas, guardado y misiones retroactivas), botón `MAESTRÍA` del HUD y pruebas EditMode.

---

## 1. Resumen de Revisión por Área

| Área auditada | Estado | Hallazgos |
|---|---|---|
| Compra / desbloqueo de recetas (`VendorController`, `RecipeManager`, `RecipeDiscoveryService`, `RecipeExperimentService`, `ReputationMilestones`) | Corregido | **Bug 3**: si `RecipeManager.Instance == null` (p. ej. en escena de villa o sin manager activo), `VendorController` cobraba monedas sin registrar la receta en `SaveData.unlockedRecipes` y `IsCatalogEntryPurchasable` no detectaba la receta ya guardada (permitiendo recompra/doble cobro). |
| Menú de clientes y ocultamiento de café, té, tostadas y jugos sin aparato (`RecipeManager.IsRecipeOrderable`, `HasAvailableStationFor`, `ProductionProfiles`, `CustomerController`) | Sin bugs | `rec_cafe` (`Cafetera`), `rec_te` (`Hervidor`), `rec_tostadas` (`Tostadora`) y `rec_bebida_*` (`Juguera`) quedan excluidos de `GetAvailableMenuRecipes()` y `SelectDishFromMenu()` cuando no existe un `ApplianceWorkstation` + `CraftingStation` compatible activo, y aparecen al colocarse. |
| Estrellas de maestría: acumulación, tope y recarga (`RecipeMasteryManager`, `SaveData`) | Sin bugs | Umbrales `{0, 3, 8, 15, 25, 40}` con tope en `5★`, protección contra duplicados por `transactionToken` (`CustomerSessionId`), y persistencia/rehidratación en `SaveData.recipeMastery` (`PopulateSaveData` / `ReadRecords`). |
| Platos quemados vs. maestría (`CookingStation`, `CraftingStation`, `DeliveryCounter`, `CustomerController`) | Sin bugs | Al quemarse (`StationState.Burnt` / `CraftingState.Burnt`), `finishedDish.isCooked` pasa a `false`, `TakeFinishedDish` / `TakeCraftedDishImmediate` / `ReservePickup` rechazan la recogida, `CustomerController.ReceiveDishFrom` exige `isCooked && IsSafeToServe()`, y `RecordKitchenBatch` exige `isCooked`. |
| Misiones retroactivas de maestría (`QuestManager.SyncOneTimeQuestProgress`, `RecipeMasteryManager`) | Corregido | **Bug 2**: `ReachRecipeStars` y `MasterRecipe` consultaban `RecipeMasteryManager.Instance.GetStars()` / `IsRecipeMastered()` directamente en lugar de leer `SaveData` cuando `QuestManager.Start()` corre antes que `RecipeMasteryManager.Start()`; además `MasterRecipe` con `targetID` vacío se omitía. |
| Botón `MAESTRÍA` del HUD (`HUDController`, `RecipeMasteryUI`) | Corregido | **Bug 1**: cuando `RecipeMasteryUI.Instance == null`, `CreateFallbackModal()` creaba la ventana ya abierta (`IsOpen == true`) y `HUDController` llamaba inmediatamente a `mastery.Toggle()`, cerrándola en el primer clic. |

---

## 2. Bugs Confirmados y Correcciones Mínimas Aplicadas

1. **Botón `MAESTRÍA` del HUD cerraba el modal en el primer clic**
   - Archivos: `Assets/_Projet/Scripts/UI/HUDController.cs` (líneas ~162 y ~819).
   - Cambio: se reemplazó `RecipeMasteryUI.Instance ?? CreateFallbackModal()` seguido de `Toggle()` por:
     `if (RecipeMasteryUI.Instance != null) RecipeMasteryUI.Instance.Toggle(); else RecipeMasteryUI.CreateFallbackModal();` (paridad con `staffButton`).

2. **Misiones retroactivas `ReachRecipeStars` y `MasterRecipe` dependían del orden de `Start()`**
   - Archivos:
     - `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs`: se agregaron `StarsForSave(SaveData save, string recipeID)` y `MasteredCountForSave(SaveData save)` siguiendo el patrón de `TotalStarsForSave(SaveData save)`.
     - `Assets/_Projet/Scripts/Managers/QuestManager.cs`: `SyncOneTimeQuestProgress()` ahora usa `StarsForSave` y `MasteredCountForSave` (soportando también `MasterRecipe` con `targetID` vacío).

3. **Compra de recetas en `VendorController` con `RecipeManager.Instance == null`**
   - Archivo: `Assets/_Projet/Scripts/NPC/VendorController.cs`.
   - Cambio:
     - `IsCatalogEntryPurchasable()` verifica `IsRecipeAlreadyUnlocked(recipe.recipeID)` (tanto `RecipeManager.Instance` como `SaveManager.Instance.CurrentSave.unlockedRecipes`), evitando doble cobro.
     - `TryPurchaseItemInternal()` valida disponibilidad de `RecipeManager.Instance` o `SaveData` antes de cobrar y, si `RecipeManager.Instance == null`, registra `recipeToDeliver.recipeID` en `SaveData.unlockedRecipes`.

---

## 3. Pruebas EditMode Agregadas

Archivo: `Assets/_Projet/Scripts/Core/Editor/RecetasMaestriaEditModeTests.cs` (`[Category("QA_RECETAS_MAESTRIA")]`, sin `DontDestroyOnLoad`, con `MockSaveManager` y limpieza en `TearDown`):

- `T1_RecipeMastery_AccumulationCapAndReloadPreservesStars`: verifica acumulación por servicios, rechazo de token duplicado, tope en `5★` y conservación de estrellas tras recarga.
- `T2_BurntDish_CannotBeCollectedOrGrantMastery`: verifica que un plato quemado en `CookingStation` no se puede recoger ni acredita tandas/estrellas.
- `T3_ClientMenu_HidesApplianceRecipesWithoutAppliance_AndShowsWhenPlaced`: verifica que `rec_cafe`, `rec_te`, `rec_tostadas` y `rec_bebida_frutilla` quedan ocultos sin su electrodoméstico y aparecen al colocar el aparato correspondiente.
- `T4_VendorRecipePurchase_UnlocksWithoutRecipeManagerAndBlocksDoubleCharge`: verifica compra de receta sin `RecipeManager`, persistencia en `SaveData.unlockedRecipes` y bloqueo de doble cobro.
- `T5_RetroactiveMasteryQuests_SyncFromSaveBeforeMasteryHydration`: verifica sincronización retroactiva de `ReachTotalMasteryStars`, `ReachRecipeStars` y `MasterRecipe` (con y sin `targetID`) desde `SaveData` antes de hidratar `RecipeMasteryManager`.
- `T6_HUDMasteryButton_FirstClickOpensModalWithoutClosing`: verifica que el primer clic en `HUDController.masteryButton` abre `RecipeMasteryUI` y el segundo lo cierra.

---

## 4. Validación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: 0 errores
- `Assembly-CSharp-Editor`: 0 errores
- `Jugador-PC`: 0 errores
- `Jugador-Android`: 0 errores
