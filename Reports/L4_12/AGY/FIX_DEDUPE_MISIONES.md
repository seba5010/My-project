# FIX_DEDUPE_MISIONES

## Alcance
- Revisión de `Assets/_Projet/Scripts/Managers/QuestManager.cs` (`ApplyQuestProgress`), `Assets/_Projet/Scripts/Core/GameEvents.cs`, emisores de progreso de misión, `FirstSessionFlowTests.cs` y pruebas `[Category("QA_MISIONES_COBRO")]` (`QuestClaimFlowEditModeTests.cs`).
- No se ejecutó Unity (pendiente corrida EditMode por el usuario).
- No se editó `QuestSO.cs`, `SaveData`, fórmulas de economía/recompensas, arte ni escenas.
- No se ejecutaron comandos destructivos de Git.

## Causa raíz identificada
1. En `QA_MISIONES_COBRO` (sección 4) se agregó una guarda por `Time.frameCount` + `(type, targetID, amount, linkedQuestID)` en `QuestManager.ApplyQuestProgress` para evitar que un mismo evento emitido dos veces avanzara doble.
2. Esa guarda por frame descartaba progreso legítimo cuando ocurrían múltiples eventos idénticos en el mismo frame:
   - Un grupo de 4 comensales pagando en el mismo frame contaba 1 servicio en lugar de 4.
   - Dos platos iguales cocinados/entregados en el mismo frame contaban 1.
   - Múltiples parcelas del mismo cultivo cosechadas en el mismo frame contaban 1.
   - `FirstSessionFlowTests` y `PacienciaYMesasEditModeTests` tuvieron que usar reflexión para limpiar `lastProgressFrame`.
3. En la revisión de emisores y suscripciones:
   - `QuestManager.Start()` ya desuscribe antes de suscribir (`-=`, `+=`), evitando suscripciones dobles.
   - `CustomerController` ya protege el pago único con `TryBeginPayment()` y posee `CustomerSessionId` por visita.
   - `QuestManager.HandleDishDelivered` ya remueve `DishInstance` de `pendingDeliveries` en la primera entrega.
   - `BuildManager` emite `BuyFurniture` en `PlaceObject` y `PlaceCountertopObject`, ya cubierto de forma idempotente en `QuestManager` mediante `CountsPlacedFurniture` (`Mathf.Max`).
   - `CraftingStation` emite `CraftItems` en dos rutas mutuamente excluyentes (`CollectCraftedItemImmediate` para ingredientes y `TakeCraftedDishImmediate` para platos).

## Cambios realizados

### 1) Deduplicación por origen en lugar de por frame
- `Assets/_Projet/Scripts/Core/GameEvents.cs`:
  - Se agregó `SafeInvokeAction<T1, T2, T3, T4>`.
  - Se agregó `OnQuestProgressMadeWithOrigin` y la sobrecarga `TriggerQuestProgressMade(QuestType type, string targetID, int amount, string originID)`.
  - `TriggerQuestProgressMade(type, targetID, amount)` delega a la sobrecarga con `originID = null`, y ambos eventos (`OnQuestProgressMadeWithOrigin` y `OnQuestProgressMade`) siguen disparándose para mantener compatibilidad total con `DayStatsTracker`, `QuestHUDTrackerUI`, `QuestUI` y pruebas existentes.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs`:
  - Se eliminó por completo la deduplicación por frame (`lastProgressFrame`, `lastProgressType`, `lastProgressTargetID`, `lastProgressAmount`, `lastProgressLinkedQuestID`).
  - `QuestManager` se suscribe a `GameEvents.OnQuestProgressMadeWithOrigin` (`HandleQuestProgressWithOrigin`) y mantiene `HandleQuestProgress` por compatibilidad.
  - `ApplyQuestProgress(..., string originID = null)` usa `TryRegisterProgressOrigin(type, originID)` con cola acotada (`MaxTrackedProgressOrigins = 1024`) + `HashSet<string>` indexado por `"{(int)type}:{originID}"`.
  - Si `originID` es nulo/vacío, no se deduplica por frame; si `originID` ya fue procesado para ese `QuestType`, se ignora el duplicado.
  - `HandleDishDelivered` pasa `$"dish_delivery:{dish.GetInstanceID()}"` como origen.

### 2) Origen explícito en emisores de progreso
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`: asegura `CustomerSessionId` y emite `ServeCustomers` con origen `$"customer:{CustomerSessionId}"`.
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs`: emite `CookDishes` con origen `$"dish:{finishedDish.GetInstanceID()}"` cuando `finishedDish != null`.
- `Assets/_Projet/Scripts/Farming/CropPlot.cs`: agrega `harvestSequence` por parcela y emite `HarvestCrops` con origen `$"crop:{GetInstanceID()}:{++harvestSequence}"`.
- `Assets/_Projet/Scripts/Crafting/CraftingStation.cs`: agrega `craftCollectSequence` por estación y emite `CraftItems` con origen `$"craft:{GetInstanceID()}:{++craftCollectSequence}"` en `CollectCraftedItemImmediate` y `TakeCraftedDishImmediate`.

### 3) Pruebas EditMode actualizadas y nuevas
- `Assets/_Projet/Scripts/Core/Editor/FirstSessionFlowTests.cs`:
  - Se eliminó el hack `ResetQuestProgressDedupeGuard` y los 3 servicios en el mismo frame usan orígenes distintos (`$"first_session_customer_{i}"`) sumando 3/3 naturalmente.
- `Assets/_Projet/Scripts/Core/Editor/QuestClaimFlowEditModeTests.cs` (`[Category("QA_MISIONES_COBRO")]`):
  - Se actualizó `DuplicateQuestProgressEvent_SameFrame_DoesNotDoubleCount` a `DuplicateQuestProgressEvent_SameOrigin_DoesNotDoubleCount` para exigir deduplicación por origen.
  - Se agregó `SameFrameFourServices_CountFour_AndDuplicateCustomerOrigin_CountsOne`: valida que 4 servicios distintos en el mismo frame suman 4, y que un mismo evento emitido dos veces por el mismo cliente suma 1.

## Verificación pendiente
- No se ejecutó Unity. Queda pendiente ejecutar en EditMode:
  - `VillaDelChef.EditorTests.FirstSessionFlowTests`
  - `VillaDelChef.EditorTests.QuestClaimFlowEditModeTests` (`[Category("QA_MISIONES_COBRO")]`)
  - `VillaDelChef.EditorTests.PacienciaYMesasEditModeTests`
