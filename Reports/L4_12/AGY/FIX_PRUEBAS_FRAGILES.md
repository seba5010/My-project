# Fix Pruebas Fragiles — L4_12 AGY

Resumen: se aplicaron `Assert.IsNotNull` inmediatamente después de cada llamada de reflexión (`GetMethod`/`GetField`/`GetProperty`) y se convirtieron inicializadores de campo estático + cadenas `?.SetValue` a variables nulas con aserción antes del uso. No se cambiaron valores esperados, no se borró/ignoró ningún test, y no se editó fuera de los 5 archivos de alcance.

## PrologoCargaSeguraEditModeTests.cs

- **Línea 21-34 (antes):** inicializadores de campo estático que llamaban `GetField`/`GetMethod` sin verificar nulidad.
  - `Assets/_Projet/Scripts/Core/Editor/PrologoCargaSeguraEditModeTests.cs:21` — `CanLoadProbeField` (`SceneAvailability.CanLoadForTests`)
  - `Assets/_Projet/Scripts/Core/Editor/PrologoCargaSeguraEditModeTests.cs:24` — `LoadAsyncProbeField` (`PrologueVisualController.LoadSceneAsyncForTests`)
  - `Assets/_Projet/Scripts/Core/Editor/PrologoCargaSeguraEditModeTests.cs:27` — `IsTransitioningField` (`PrologueVisualController.isTransitioning`)
  - `Assets/_Projet/Scripts/Core/Editor/PrologoCargaSeguraEditModeTests.cs:30` — `FadeRoutineMethod` (`PrologueVisualController.FadeToBlackAndLoadRoutine`)
  - `Assets/_Projet/Scripts/Core/Editor/PrologoCargaSeguraEditModeTests.cs:33` — `IsEnteringRestaurantField` (`PrologueController.isEnteringRestaurant`)

**Fix:** campos pasados a declaración sola + constructor estático `static PrologoCargaSeguraEditModeTests()` que asigna cada miembro y ejecuta `Assert.IsNotNull(member, "…member not found")` inmediatamente después de cada `GetField`/`GetMethod`.

## EconomiaPrimeraHoraEditModeTests.cs

- **Línea 69** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:69`: `Assert.IsNotNull(inventoryField, "InventoryManager.inventory field not found")` tras `GetField("inventory", Fields)`.
- **Línea 74** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:74`: `Assert.IsNotNull(unlockedField, "RecipeManager.unlockedRecipeIDs field not found")` tras `GetField("unlockedRecipeIDs", Fields)`.
- **Línea 90-91** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:90-91`: `Assert.IsNotNull(coinsField, "EconomyManager.coins field not found")` tras `GetField("coins", Fields)` antes de `SetValue`.
- **Línea 92-93** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:92-93`: `Assert.IsNotNull(canProceedMethod, "CashConfirmation.CanProceed method not found")` tras `GetMethod("CanProceed", Fields)` antes de `Invoke`.
- **Línea 99** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:99`: `Assert.IsNotNull(warningProp, "CashConfirmation.Warning property not found")` tras `GetProperty("Warning", Fields)` antes de `GetValue`.
- **Línea 101** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:101`: `Assert.IsNotNull(warningFrameField, "CashConfirmation.warningFrame field not found")` tras `GetField("warningFrame", Fields)` antes de `SetValue`.
- **Línea 115** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:115`: `Assert.IsNotNull(catalogField, "PhoneShopService.catalog field not found")` tras `GetField("catalog", Fields)` antes de `GetValue`.
- **Línea 116** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:116`: `Assert.IsNotNull(catalogLoadedField, "PhoneShopService.catalogLoaded field not found")` tras `GetField("catalogLoaded", Fields)` antes de `SetValue`.
- **Línea 141** — `Assets/_Projet/Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:141`: `Assert.IsNotNull(applySalesGoalMethod, "ChileEconomyPrices.ApplySalesGoal method not found")` tras `GetMethod("ApplySalesGoal", Fields)` antes de `Invoke`.

## UiCocinaHudFixEditModeTests.cs

- **Líneas 31-32** — `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs:31-32`: helper `Set` ahora almacena el `FieldInfo` en variable, ejecuta `Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name}")`, y solo entonces llama `SetValue`.
- **Línea ~64-65** — `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs:64-65`: `Assert.IsNotNull(bind, "UIInputFocusGuard.BindKitchenButtons method not found")` tras `GetMethod("BindKitchenButtons", Static)`.
- **Línea ~74-75** — `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs:74-75`: `Assert.IsNotNull(frame, "UIInputFocusGuard.kitchenClosedFrame field not found")` tras `GetField("kitchenClosedFrame", Static)`.
- **Línea ~79** — `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs:79`: cubierto por el null-check del helper `Set` en `GetField("view", Instance)`.
- **Línea ~82** — `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs:82`: `Assert.IsNotNull(kitchenBlocksInputProp, "UIInputFocusGuard.KitchenBlocksInput property not found")` tras `GetProperty("KitchenBlocksInput", Static)`.
- **Línea ~153-157** — `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs:153-157`:
  - `Assert.IsNotNull(thawLabelsField, "CookStationUI.thawLabels field not found")` tras `GetField("thawLabels", Instance)`.
  - `Assert.IsNotNull(thawDeadlinesField, "CookStationUI.thawDeadlines field not found")` tras `GetField("thawDeadlines", Instance)`.
  - `Assert.IsNotNull(tick, "CookStationUI.TickColdView method not found")` tras `GetMethod("TickColdView", Instance)`.
  - `Assert.IsNotNull(pending, "CookStationUI.refreshPending field not found")` tras `GetField("refreshPending", Instance)`.
  - `Assert.IsNotNull(buildUIMethod, "PauseMenuUI.BuildUI method not found")` tras `GetMethod("BuildUI", Instance)`.
  - `Assert.IsNotNull(pauseReservePixelsMethod, "PauseMenuUI.PauseReservePixels method not found")` tras `GetMethod("PauseReservePixels", Static)`.

## PlatosMisionPersistenciaEditModeTests.cs

- **TearDown** — `Assets/_Projet/Scripts/Core/Editor/PlatosMisionPersistenciaEditModeTests.cs:44-52`: añadido `KitchenActor.ActiveActors.Clear();` al final de `TearDown` (dentro del `using (scope)`).
- **Línea 65** — `Assets/_Projet/Scripts/Core/Editor/PlatosMisionPersistenciaEditModeTests.cs:65`: helper `Invoke` ahora guarda el `MethodInfo` en variable, ejecuta `Assert.IsNotNull(methodInfo, $"QuestManager.{method} method not found")`, y solo entonces llama `Invoke`.
- **Línea 71** — `Assets/_Projet/Scripts/Core/Editor/PlatosMisionPersistenciaEditModeTests.cs:71`: `ReadSave` ahora guarda el `MethodInfo` en variable, ejecuta `Assert.IsNotNull(readSaveMethod, "SaveManager.ReadSave method not found")`, y solo entonces llama `Invoke`.

## RevGruposEditModeTests.cs

- **Línea 242** — `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs:242`: `typeof(BuildManager).GetProperty("Instance")?.SetValue(null, build)` → variable `buildInstanceProp` + `Assert.IsNotNull(buildInstanceProp, "BuildManager.Instance property not found")` + `SetValue(null, build)`.
- **Línea 247** — `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs:247`: `typeof(ProgressionManager).GetProperty("Instance")?.SetValue(null, progression)` → variable `progressionInstanceProp` + `Assert.IsNotNull` + `SetValue`.
- **Línea 248** — `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs:248`: `typeof(ProgressionManager).GetField("currentLevel", PrivateInstance)?.SetValue(progression, 1)` → variable `progressionLevelField` + `Assert.IsNotNull` + `SetValue`.
- **Línea 251** — `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs:251`: `typeof(RestaurantOperatingManager).GetProperty("Instance")?.SetValue(null, operating)` → variable `operatingInstanceProp` + `Assert.IsNotNull` + `SetValue`.
- **Línea 252** — `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs:252`: `typeof(RestaurantOperatingManager).GetField("isOpen", PrivateInstance)?.SetValue(operating, true)` → variable `operatingIsOpenField` + `Assert.IsNotNull` + `SetValue`.
- **Línea 253** — `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs:253`: `typeof(RestaurantOperatingManager).GetProperty("State")?.SetValue(operating, RestaurantOperatingState.Open)` → variable `operatingStateProp` + `Assert.IsNotNull` + `SetValue`.

Nota: también se aplicó el mismo patrón en la ocurrencia idéntica de `BuildManager.Instance` en la línea 96 del mismo archivo (mismo test fixture).

## Pendientes

Los patrones `?.SetValue` / reflexión sin `Assert.IsNotNull` que quedan en otros archivos de `Assets/_Projet/Scripts/Core/Editor/` están **fuera de alcance** de esta tarea (solo se corrigen los códigos A, C, E, H en los 5 archivos listados arriba). Ejemplos no tocados: `BuildGridAndPassageValidationEditModeTests.cs`, `BuildAdjacencyEditModeTests.cs`, `BuildSystemEditModeTests.cs`, `CoinSourceRefundEditModeTests.cs`, `CookingTransactionEditModeTests.cs`, `DayNightVisualQARunner.cs`, `EconomyBalanceSimulationTests.cs`, `FirstHelperEditModeTests.cs`, `GameplayEvidenceCaptureRunner.cs`, `GameplayMasterQA25Tests.cs`, y varios más.
