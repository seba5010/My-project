# FIX_PASS159 — Corrección de Regresiones de QA_PEDIDOS_TELEFONO

**Fecha**: 2026-12-24  
**Restricciones respetadas**: Sin ejecución de Unity ni comandos de terminal; sin uso de Git; sin cambios en pruebas antiguas, `QuestSO.cs`, `SaveData.cs`, `SaveManager.cs`, arte, escenas ni fórmulas de economía/recompensas.

---

## 1. Causa Raíz de las Regresiones

1. **`MisionesN15FixEditModeTests` (`Historias_NivelDeRecetaYVistaPrevia`, `Tutorial_OcultaOfertasYRechazaAceptacionDirecta`) y `QuestColumnEditModeTests` (`AutomaticRecipe_RequiresTheSameDishCookedAndDeliveredAfterAcceptance`, `ExperimentalRecipe_DeliveryDoesNotReplaceDiscovery`, `MerchantIntroduction_RequiresPreviousMilestoneAndAllowsItsOwnTarget`)**:
   - El filtro de estación disponible (`RecipeManager.Instance.HasAvailableStationFor(targetRecipe)`) agregado en `QuestManager.EvaluateArcOffer` rechazaba ofertas y aceptaciones cuando no había estaciones físicas en escena (como ocurre en pruebas EditMode de historias/columnas y en arcos previos a colocar la estación).
   - Asimismo, la ampliación de `QuestManager.GetQuestRecipe` a `ServeCustomers`, `MasterRecipe` y `ReachRecipeStars` y el filtro de recetas en `SelectDailyQuests` alteraban el contrato previo de nivel/ofertas.
2. **`RevMisionesRestauranteEditModeTests.RestaurantSideQuest_AutoActivates_WhenCityClosed_WithoutCityPhysicalRequirement`**:
   - La condición `!quest.isPartOfArc && GetEffectiveCategory(quest) == QuestCategory.Comerciante` en `QuestManager.AreUnlockRequirementsMet` bloqueaba misiones laterales de comerciantes resolubles en el restaurante (`CollectIngredients`, etc.) cuando la ciudad estaba cerrada.
3. **`PedidosTelefonoEditModeTests.CompleteQuest_NoEntregaRecompensaDosVeces_AlCobrarRapidoORecargar`**:
   - El helper `CreateEconomyManager` de la prueba intentaba asignar el campo inexistente `"currentCoins"` en lugar de `"coins"`, dejando el saldo inicial en el capital por defecto (`250000`) y produciendo `250300` en lugar de `400` (el cobro doble ya estaba correctamente bloqueado en producción).

---

## 2. Qué se Revirtió

- En [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs):
  - `GetQuestRecipe`: revertido al contrato original (`CookDishes` y `DescubrirRecetaExperimentando`).
  - `EvaluateArcOffer`: eliminado el bloqueo por `RecipeManager.Instance.HasAvailableStationFor` y `hiddenInV1`.
  - `SelectDailyQuests`: eliminado el filtrado adicional por `RecipeManager.Instance.HasAvailableStationFor` / `hiddenInV1`.
  - `AreUnlockRequirementsMet`: eliminado el bloqueo amplio a `!quest.isPartOfArc && GetEffectiveCategory(quest) == QuestCategory.Comerciante`.
  - `IsCityBoundDailyQuest`: revertido `GetEffectiveCategory(quest)` a `quest.category`.

---

## 3. Qué se Conservó y Qué se Corrigió

- **Conservado en [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs)**:
  - En `AreUnlockRequirementsMet`, se conserva únicamente el bloqueo con ciudad cerrada para tipos que exigen interacción física en ciudad (`QuestType.UnlockMerchantRecipe` y `QuestType.ImproveMerchantRelationship`).
- **Conservado en [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs)**:
  - Emisión de `servedRecipeID` en `GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, servedRecipeID, 1, ...)` en `TryPayForMeal` (no interfiere con `DescubrirRecetaExperimentando` de recetas automáticas ni experimentales, ni con misiones `ServeCustomers` sin `targetID`).
- **Conservado en [PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs)**:
  - Suscripción a `QuestManager.OnQuestsChanged` en `OnEnable`/`OnDisable` para actualizar `RefreshBadge()` al instante.
- **Corregido en [PedidosTelefonoEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/PedidosTelefonoEditModeTests.cs)**:
  - `CreateEconomyManager` ahora asigna `"coins"` (el campo real de `EconomyManager`), corrigiendo `CompleteQuest_NoEntregaRecompensaDosVeces_AlCobrarRapidoORecargar`.
  - `PedidoPorTelefono_RechazaPlatoNoPreparablePorNivelOEstacion` se ajustó a `PedidoPorTelefono_RechazaPlatoConNivelSuperiorAlDelJugador` usando `QuestType.CookDishes` para validar el contrato real de `GetArcRequiredLevel` sin exigir el bloqueo por estación revertido.
