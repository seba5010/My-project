# QA_PEDIDOS_TELEFONO — Auditoría de Misiones y Pedidos por Teléfono

**Fecha**: 2026-12-24  
**Alcance**: `PhoneUIController.ShowMissions`, `QuestManager`, `CustomerController`, `PhoneUIController` (badge HUD) y `QuestHUDTrackerUI` (R14).  
**Restricciones respetadas**: Sin ejecución de Unity ni comandos de terminal; sin cambios en `QuestSO.cs`, `SaveData.cs`, `SaveManager.cs`, arte, escenas ni fórmulas de economía/recompensas.

---

## 1. Hallazgos y Estado por Área Auditada

1. **Doble cobro al tocar rápido o recargar**:
   - **Estado**: Ya protegido. `PhoneUIController.Missions.cs` (`CreateMissionItemCard`) usa guarda `claimTriggered` + deshabilitación del botón `Cobrar`, y `QuestManager.CompleteQuest` valida `q.isCompleted` e `IsReadyToClaim(q)` antes de acreditar recompensas, persistiendo inmediatamente con `SyncToSave()` y `RequestSaveSoon()`. Al recargar (`LoadQuests` / `EnsureDailyQuests`), `isCompleted` y `dailyCompletedQuestIDs` se restauran de forma idempotente.

2. **Misión completada que no aparece en Completadas**:
   - **Estado**: Ya correcto. `MissionTab.Completadas` normaliza a `MissionTab.Hechas`, `FilterMissionsForTab` incluye todas las misiones con `q.isCompleted == true` presentes en `activeQuests`, y `LoadQuests` restaura misiones completadas (incluyendo arcos y diarias del día).

3. **Misiones de la ciudad que se cuelan como disponibles en el restaurante (BUG CORREGIDO)**:
   - **Causa**: `QuestManager.AreUnlockRequirementsMet` no validaba `CityAccessConfig.IsCityAccessAllowed` para misiones no-arco de categoría `Comerciante` ni para tipos de interacción exclusiva de ciudad (`UnlockMerchantRecipe`, `ImproveMerchantRelationship`). Además, `IsCityBoundDailyQuest` consultaba `quest.category` directo en lugar de `GetEffectiveCategory(quest)`.
   - **Corrección**: En [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs), `AreUnlockRequirementsMet` bloquea misiones no-arco de `Comerciante` y tipos `UnlockMerchantRecipe` / `ImproveMerchantRelationship` cuando la ciudad está bloqueada, y `IsCityBoundDailyQuest` usa `GetEffectiveCategory(quest)`.

4. **Pedido por teléfono que exige un plato no preparable por nivel o estación (BUG CORREGIDO)**:
   - **Causa**:
     - `QuestManager.GetQuestRecipe` solo resolvía recetas para `CookDishes` y `DescubrirRecetaExperimentando`, ignorando `ServeCustomers`, `MasterRecipe` y `ReachRecipeStars`, por lo que `GetArcRequiredLevel` no aplicaba `recipe.unlockLevel` en esos pedidos.
     - `QuestManager.EvaluateArcOffer` (usado por `AcceptArcQuest` y `PhoneUIController.CollectMerchantArcOffers`) y `SelectDailyQuests` no validaban si la receta objetivo estaba oculta (`hiddenInV1`) o si el jugador disponía de la estación de cocina requerida (`RecipeManager.Instance.HasAvailableStationFor(targetRecipe)`).
   - **Corrección**: En [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs), `GetQuestRecipe` ahora contempla `ServeCustomers`, `MasterRecipe` y `ReachRecipeStars`; `EvaluateArcOffer` y `SelectDailyQuests` rechazan recetas `hiddenInV1` o sin estación disponible cuando `RecipeManager.Instance` está presente.

5. **Progreso de misión que no avanza al entregar el plato pedido (BUG CORREGIDO)**:
   - **Causa**: En `CustomerController.TryPayForMeal`, `GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1, ...)` enviaba `targetID = ""` (vacío) en lugar del `recipeID` del plato servido (`orderedDish.recipeID`), impidiendo que cualquier misión `ServeCustomers` con `targetID` específico avanzara.
   - **Corrección**: En [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs), se pasa `orderedDish != null ? orderedDish.recipeID : ""` como `targetID`.

6. **Contador de misiones del HUD desactualizado (BUG CORREGIDO)**:
   - **Causa**: `PhoneUIController` actualizaba el badge del teléfono (`RefreshBadge`) solo cada 1 segundo en `Update()` o al abrir/cobrar manualmente, sin suscribirse a `QuestManager.OnQuestsChanged`.
   - **Corrección**: En [PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs), `OnEnable`/`OnDisable` se suscriben/desuscriben a `QuestManager.OnQuestsChanged` para refrescar `RefreshBadge()` de inmediato. Se verificó que `QuestHUDTrackerUI` permanece anclado en la esquina superior derecha (`anchorMin = anchorMax = (1, 1)`, regla R14).

---

## 2. Archivos Modificados y Creados

- [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs): Bloqueo de misiones de ciudad no-arco en restaurante, resolución de receta en `GetQuestRecipe` para `ServeCustomers`/`MasterRecipe`/`ReachRecipeStars`, validación de estación y `hiddenInV1` en `EvaluateArcOffer` y `SelectDailyQuests`, y uso de `GetEffectiveCategory` en `IsCityBoundDailyQuest`.
- [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs): Emisión de `orderedDish.recipeID` en `TriggerQuestProgressMade(QuestType.ServeCustomers, ...)`.
- [PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs): Suscripción a `QuestManager.OnQuestsChanged` para mantener `RefreshBadge()` actualizado al instante.
- [PedidosTelefonoEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/PedidosTelefonoEditModeTests.cs): Suite EditMode nueva (sin ejecutar Unity por restricción de la tarea) con 6 pruebas unitarias cubriendo cobro único, pestaña Completadas, bloqueo de misiones de ciudad, validación nivel/estación en pedidos por teléfono, avance de progreso al entregar plato pedido y actualización inmediata del badge HUD + anclaje R14.
