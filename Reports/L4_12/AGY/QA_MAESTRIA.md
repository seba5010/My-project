# Informe QA_MAESTRIA — Maestría de Recetas y Descubrimiento Experimental

Fecha: 2026-12-24
Ámbito revisado: `02_Restaurant` (botón `MAESTRÍA` del HUD, `RecipeMasteryUI`, `RecipeMasteryManager`, `RecipeManager`, `CustomerController`, `DeliveryCounter`, `CookingStation`, `ApplianceWorkstation`, `RecipeExperimentService`, `RecipeExperimentEvaluator`).
Nota de ejecución: Unity no fue ejecutado ni se corrieron comandos de terminal por restricción explícita de la tarea; el análisis, las correcciones mínimas y las pruebas EditMode fueron realizados por inspección directa del código fuente.

---

## 1. Hallazgos y Bugs Confirmados

### Bug 1 (Confirmado y corregido): Pantalla de maestría (`RecipeMasteryUI`) desactualizada tras cocinar
- **Síntoma**: Al completar una cocción y depositar/recoger la tanda en cocina mientras la pantalla de maestría estaba abierta, el contador de tandas y estrellas de estación (`Estación: ★★★ (X tandas)`) no se actualizaba.
- **Causa raíz**:
  1. `CookingStation.OnCookingFinished()` dispara `GameEvents.OnDishReady` antes de que `DeliveryCounter.DepositKitchenDish()` llame a `RecipeManager.RecordKitchenBatch(dish)`.
  2. `DeliveryCounter.DepositKitchenDish()` llama a `AddDish(dish)` -> `PlaceDish(dish)` (que dispara `OnDishReady` si `pendingDishReady` aún era `true`) **antes** de llamar a `RecipeManager.RecordKitchenBatch(dish)`.
  3. `RecipeManager.RecordProductionBatch(string id)` (invocado por `RecordKitchenBatch`, `CookingStation.CollectPreparedIngredient` y `ApplianceWorkstation.CollectIngredient`/`TakeDish`) incrementaba `completedBatches` y `preparationCount` sin emitir ningún evento, y `RecipeMasteryManager.RecordDishPrepared(id)` es un no-op.
  4. Adicionalmente, `RecipeMasteryUI.RefreshUI()` usaba `Destroy(...)` en vez de `DestroyImmediate(...)` fuera de PlayMode al limpiar `listContainer`.
- **Corrección mínima aplicada**:
  - Se agregó `GameEvents.OnProductionBatchRecorded` + `GameEvents.TriggerProductionBatchRecorded(string recipeID)` en `Assets/_Projet/Scripts/Core/GameEvents.cs`.
  - Se invocó `GameEvents.TriggerProductionBatchRecorded(id)` al final de `RecipeManager.RecordProductionBatch(string id)` en `Assets/_Projet/Scripts/Managers/RecipeManager.cs`.
  - Se suscribió `RecipeMasteryUI` a `GameEvents.OnProductionBatchRecorded` (`HandleProductionBatchRecorded`) para llamar `RefreshUI()` cuando `IsOpen` es `true`, y se protegió la limpieza de `listContainer` con `Application.isPlaying ? Destroy(...) : DestroyImmediate(...)` en `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`.

---

## 2. Puntos Revisados Sin Bug Confirmado (Comportamiento Correcto Verificado en Código)

1. **Estrellas que suben dos veces por el mismo plato o nunca suben**:
   - `RecipeMasteryManager.RecordSuccessfulServing(string recipeID, string transactionToken)` registra y rechaza `transactionToken` duplicados en `processedTransactionTokens`.
   - `CustomerController.TryPayForMeal` protege contra doble cobro mediante `TryBeginPayment()` (`paymentCommitted`), genera `CustomerSessionId` único por visita (reiniciado en `OnSpawnFromPool`/`OnReturnToPool`) y solo acredita maestría tras el pago efectivo.
   - `OnStarUpgraded` únicamente se dispara cuando `CalculateStarsFromServings(record.successfulServings) > previousStars`.
2. **Bonos de maestría (+5% monedas a 1★, +10% propina a 4★) aplicados a recetas sin estrellas o dos veces**:
   - `CustomerController.TryPayForMeal` consulta `GetCoinBonusMultiplier(orderedDish.recipeID)` (0.05f solo si `GetStars >= 1`) y `GetTipBonusMultiplier(orderedDish.recipeID)` (0.10f solo si `GetStars >= 4` y `satisfactionRatio > 0.5f`), aplicados una única vez sobre `payAmount` y `tip`.
3. **Receta experimental que no queda guardada o se redescubre al recargar**:
   - `RecipeExperimentService.TryExperiment` llama a `recipes.UnlockRecipe(evaluated.recipe.recipeID)` (que actualiza `unlockedRecipeIDs` y ejecuta `SyncToSave()` hacia `SaveData.unlockedRecipes`) y a `SaveManager.Instance.MarkDirty()`.
   - Al recargar (`RecipeManager.LoadUnlockedRecipes`), `unlockedRecipes` restaura el ID en `unlockedRecipeIDs`.
   - `RecipeExperimentEvaluator.Evaluate` verifica `isUnlocked(target)` antes de evaluar nivel/técnica/maestría, devolviendo `ExperimentOutcome.YaConocida` sin redescubrirla.
4. **Recetas con prerrequisito de maestría desbloqueadas antes de tiempo**:
   - `RecipeManager.LoadUnlockedRecipes`, `OnPlayerLevelUp`, `EvaluateMasteryUnlocks`, `RecipeExperimentEvaluator.Evaluate` (`satisfiesMastery` -> `CanUnlockRecipe`) y `RecipeDiscoveryService.TryUnlock` validan `RecipeManager.CanUnlockRecipe(recipe, out _)`, el cual exige `requiredMasteryRecipeID` / `requiredMasteryStars` y `requiredTotalMasteryStars`.

---

## 3. Archivos Modificados y Creados

- Modificado: `Assets/_Projet/Scripts/Core/GameEvents.cs`
- Modificado: `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- Modificado: `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`
- Creado: `Assets/_Projet/Scripts/Core/Editor/MaestriaEditModeTests.cs`
- Creado: `Reports/L4_12/AGY/QA_MAESTRIA.md`

---

## 4. Pruebas EditMode Agregadas (`Assets/_Projet/Scripts/Core/Editor/MaestriaEditModeTests.cs`)

Categoría: `[Category("QA_MAESTRIA")]`. No ejecutadas en Unity por restricción de la tarea (Unity no ejecutado / sin comandos de terminal).

1. `Estrellas_NoSubenDosVecesPorMismoPlato_YSubenAlAlcanzarUmbral`: verifica rechazo de token duplicado (`LogAssert.Expect`), idempotencia de `CustomerController.TryPayForMeal` en una misma visita, subida exacta a 1★ en el 3er servicio y no-reemisión en el 4to servicio.
2. `BonosMaestria_UnoPorCientoCincoMonedas_CuatroEstrellasPropina_NoAplicanAOtrasRecetas`: verifica que una receta con 0★ recibe 0% de bono, una receta con 1★ recibe exactamente +5% en monedas sin propina extra, y a 4★ recibe +5% en monedas y +10% en propina.
3. `RecetaExperimental_SeGuardaYNoSeRedescubreAlRecargar`: verifica descubrimiento con `RecipeExperimentService.TryExperiment`, persistencia en `SaveData.unlockedRecipes`, preservación tras `LoadUnlockedRecipes` y resultado `ExperimentOutcome.YaConocida` al reintentar.
4. `PrerequisitosDeMaestria_BloqueanDesbloqueoHastaCumplirEstrellas`: verifica que una receta con `requiredMasteryRecipeID` y `requiredMasteryStars = 1` permanece bloqueada con 0, 1 y 2 servicios y se desbloquea automáticamente al alcanzar 1★ en el 3er servicio.
5. `PantallaMaestria_SeActualizaTrasCocinarTanda`: verifica que `RecipeMasteryUI` abierta actualiza el texto de tandas de `(0 tandas)` a `(1 tandas)` al ejecutarse `RecipeManager.RecordProductionBatch`.
