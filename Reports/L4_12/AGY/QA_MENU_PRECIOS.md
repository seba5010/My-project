# QA_MENU_PRECIOS — Revisión de Menú, Selección de Recetas y Cobro en `02_Restaurant`

## Resumen de Auditoría

Se revisaron los subsistemas responsables de la selección de menú, disponibilidad de estaciones/recetas, presentación de precios y cobro al comensal en `02_Restaurant`:
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs`
- `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs`
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs`
- `Assets/_Projet/Scripts/Economy/ChileanCurrency.cs`
- `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`
- `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- `Assets/_Projet/Scripts/UI/OrderCardUI.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
- `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs`
- `Assets/_Projet/Scripts/UI/HUDController.cs`

### Hallazgos por Área
1. **Selección de recetas y recetas bloqueadas (`RecipeManager`)**: `LoadUnlockedRecipes` y `CanUnlockRecipe` filtran por `unlockLevel`, prerequisitos de maestría, `hiddenInV1` y `discoveryMode == RecipeDiscoveryMode.Automatico`. `IsRecipeOrderable` excluye recetas ocultas (`hiddenInV1`), ingredientes intermedios (`outputIngredient != null`) y recetas no desbloqueadas.
2. **Estaciones faltantes (`RecipeManager` / `CustomerController`)**: `IsRecipeOrderable` valida `HasAvailableStationForCached(recipe)` (estaciones activas en `CookingStation.allActiveStations` o electrodomésticos de `ApplianceWorkstation.Active`) antes de incluir una receta en `GetAvailableMenuRecipes()` o `ChooseOrderRecipe(...)`. `CustomerController` revalida `IsRecipeOrderable(orderedDish)` tras la selección y reemplaza con `GetRandomUnlockedRecipe` si no es ordenable.
3. **Consistencia de precios mostrados vs cobrados**: `PhoneUIController.ShowDishMenu`, `PhoneUIController.ShowDishDetails` y `CookStationUI` muestran `recipe.sellPrice` mediante `ChileanCurrency.Format(recipe.sellPrice)`, coincidiendo con el monto base `orderedDish.sellPrice` cobrado en `CustomerController.TryPayForMeal`.
4. **Propinas y multiplicadores**: En `CustomerController.TryPayForMeal`, `TryBeginPayment()` impide doble cobro por comensal (`paymentCommitted`). Las bonificaciones de propina (base, grupo, comanda manual, aderezo, roscas, música y maestría 4★) y el bono de monedas de maestría 1★ (+5%), junto con `FrenzyManager.GoldMultiplier` y `MiracleManager` (`"gold"`), se aplican una sola vez y se acreditan en `EconomyManager.RecordServiceIncome`.
5. **Platos del día / Especiales diarios**: `WorldClockManager.IsDailySpecial` exige que la receta esté en `dailyMenuSpecials` y pase `IsRecipeOrderable(..., false)`, elevando el peso de demanda en `RecipeManager.ChooseOrderRecipe` (`+2.5f`). `ChefSpecialService` gestiona el especial sin modificar el precio base (`sellPrice`).
6. **Formato de textos de precio**: `ChileanCurrency.Format` formatea montos CLP con símbolo `$` y separador de miles `es-CL` (`$1.250`, `$250.000`).

---

## Bugs Confirmados y Corregidos

1. **`NullReferenceException` potencial en `CustomerController.TryPayForMeal` cuando `orderedDish.recipeID` es nulo**:
   - **Archivo**: `Assets/_Projet/Scripts/Customers/CustomerController.cs` (línea 2107)
   - **Problema**: `orderedDish.recipeID.Contains("roscas")` asumía que `orderedDish.recipeID` nunca era `null`, pudiendo lanzar `NullReferenceException` si una instancia de `RecipeSO` tenía `recipeID` nulo durante el cobro.
   - **Corrección mínima**: Se agregó la guarda `!string.IsNullOrEmpty(orderedDish.recipeID)` antes de evaluar `.Contains("roscas")`.

---

## Archivos Modificados y Creados

- **Modificado**: `Assets/_Projet/Scripts/Customers/CustomerController.cs` — Guarda de nulidad en `orderedDish.recipeID` dentro de `TryPayForMeal`.
- **Creado**: `Assets/_Projet/Scripts/Core/Editor/MenuPreciosEditModeTests.cs` — Suite de pruebas EditMode `[Category("QA_MENU_PRECIOS")]` con mock de `SaveManager`, limpieza de singletons con `DestroyImmediate`, asignación por reflexión para managers con `DontDestroyOnLoad` (`WorldClockManager`) y `TearDown` con `try/finally`.
- **Creado**: `Reports/L4_12/AGY/QA_MENU_PRECIOS.md` — Este informe.

---

## Pruebas Agregadas (`MenuPreciosEditModeTests.cs`)

> Nota: No se ejecutó Unity (prohibido por instrucciones de la tarea). Las pruebas quedan escritas para ejecución en Test Runner (EditMode).

1. `LockedRecipeByLevel_IsNotUnlockedOrOrderable`: Verifica que una receta con `unlockLevel > save.level` no se desbloquea ni aparece en `GetAvailableMenuRecipes()`.
2. `UnlockedRecipeWithoutActiveStation_IsExcludedFromMenuAndCustomerSelection`: Verifica que una receta desbloqueada sin estación activa no es ordenable ni elegida por `ChooseOrderRecipe`, y pasa a serlo al habilitar la estación correspondiente.
3. `HiddenInV1AndIntermediateRecipes_AreNeverOrderable`: Verifica que recetas con `hiddenInV1 = true` o `outputIngredient != null` nunca son ordenables ni incluidas en el menú activo.
4. `CustomerPayment_CreditsExactDishSellPriceAndManualTipOnce`: Verifica que `TryPayForMeal` cobra exactamente `sellPrice` + propina manual una única vez y rechaza un segundo cobro sobre el mismo comensal.
5. `CustomerPayment_WithNullRecipeIdDoesNotThrow_And_AppliesMasteryOnce`: Verifica la corrección de `recipeID` nulo sin excepción y que los bonos de maestría 4★ (+5% venta, +10% propina) se aplican una sola vez.
6. `WorldClockManager_DailySpecial_RequiresOrderableStationAndPreservesPrice`: Verifica que `WorldClockManager.IsDailySpecial` respeta la disponibilidad de estación y no altera `sellPrice`.
7. `ChileanCurrency_FormatsPricesConsistently`: Verifica el formato CLP (`$0`, `$1.250`, `$250.000`, `+$1.500`, `-$500`).
