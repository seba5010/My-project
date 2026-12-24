# QA_COCCION_FLUJO — Revisión, Corrección y Pruebas del Ciclo de Cocina (`02_Restaurant`)

**Fecha:** 2026-12-24  
**Alcance:** `CookingStation`, `CookStationUI`, `InventoryManager` (consumo de ingredientes), `DishInstance`, `KitchenActor`, `DeliveryCounter`, `Table`, `CustomerController`, `OrderBoardService`.  
**Restricciones respetadas:** Sin ejecutar Unity, sin comandos git destructivos ni commits, sin tocar arte/escenas/`SaveData`/fórmulas de economía ni `WorkerController`/`MovementStuckDetector`.

---

## 1. Resumen de Hallazgos

### Bug real encontrado y corregido

1. **Comandas en `OrderBoardService` nunca pasaban a `OrderState.Ready` ("Listo")**
   - **Archivo:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
   - **Causa:** `OrderBoardService.Initialize()` solo se suscribía a `GameEvents.OnCustomerOrdered`, `GameEvents.OnCustomerServed` y `GameEvents.OnCustomerLeft`. Ningún suscriptor ni llamada externa invocaba `OrderState.Ready`, pese a que `CreateProjection` ya preservaba `OrderState.Ready` cuando no había reserva de entrega (`else if (orderInfo.state != OrderState.Ready) orderInfo.state = OrderState.Pending;`).
   - **Impacto:** Las comandas permanecían en `Pendiente` en la pizarra aunque el plato hubiera terminado de cocinarse o estuviera en el `DeliveryCounter`.
   - **Corrección mínima aplicada:**
     - Suscripción en `OrderBoardService.Initialize()` / `Shutdown()` a `GameEvents.OnDishReady` y `GameEvents.OnDishBurnt`.
     - Nuevo `HashSet<DishInstance> _readyDishes` (limpiado en `Shutdown()`, `ClearAllOrders()` y depurado en `PurgeStaleOrders()`) para evitar que un mismo `DishInstance` (que dispara `OnDishReady` al finalizar en `CookingStation.OnCookingFinished` y luego al depositarse en `DeliveryCounter.PlaceDish`) marque dos comandas distintas como `Ready`.
     - `OnDishReadyHandler`: valida que el plato sea `isCooked`, no reservado (`!dish.isReserved`) y `IsSafeToServe()`, y transiciona a `OrderState.Ready` la comanda activa más urgente (`CompareByUrgency`) con la misma `recipeID` cuyo ticket no esté servido ni reservado para entrega.
     - `OnDishBurntHandler`: si un `CookingStation` quema un plato previamente contabilizado en `_readyDishes`, revierte la comanda `Ready` correspondiente a `OrderState.Pending`.

---

## 2. Verificación de los demás puntos del ciclo de cocina

| Aspecto revisado | Estado | Evidencia en código |
|---|---|---|
| Consumo único / cancelación o fallo | Correcto | `CookingStation.CommitCooking` revalida stock y consume dentro de `committing = true` vía `InventoryManager.ConsumeIngredients`; si falla o se cancela durante `Preparing`, `ReleaseTask` llama `ResetStation()` sin descontar ingredientes. |
| Cierre de `CookStationUI` a mitad | Correcto | `CookStationUI.Close()` solo oculta `view` y limpia referencias de UI (`targetStation`, `selectedRecipe`); no cancela la estación ni destruye `DishInstance`. |
| Quemado y pausa | Correcto | `CookingStation.Update()` retorna temprano si `Time.timeScale <= 0f`; al reanudar y superar `GraceSeconds` con `canSpoilOnStation`, `BurnDish()` marca `StationState.Burnt` y `finishedDish.isCooked = false`. |
| Retiro concurrente (jugador / ayudante) | Correcto | `CookingStation.ReservePickup` exige `TaskOwner == null` y `TakeFinishedDish` exige `TaskOwner == actor`; en `DeliveryCounter`, `TakeSpecificDish` rechaza `dish.isReserved` y `TakeReservedDish` valida `OwnsDishReservation(dish)`. |
| Estación ocupada tras cancelar | Correcto | `KitchenActor.CancelTask()` ejecuta `FinishTask()`, que llama `station.ReleaseTask(this)` y `ResetStation()` dejando `StationState.Idle` si estaba en `Preparing`. |
| Receta distinta al pedido | Correcto | `CustomerController.ReceiveDishFrom` y `Table.FulfillDinerOrder` validan `dish.recipeData.recipeID == orderedDish.recipeID` / `order.recipe.recipeID` y rechazan discrepancias. |

---

## 3. Pruebas EditMode Agregadas

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/CoccionFlujoEditModeTests.cs` (`[Category("QA_COCCION_FLUJO")]`), sin duplicar las suites existentes (`CookingTransactionEditModeTests`, `DeliveryCounterServingSafetyEditModeTests`, `KitchenBugFixesEditModeTests`, `OrderBoardServiceEditModeTests`, `ServiceLoopEditModeTests`):

1. `CancelDuringPreparation_ResetsStationToIdleWithoutConsumingIngredients`
2. `ClosingCookStationUI_DoesNotCancelActiveStationOrLoseDish`
3. `Burn_RespectsPause_AndMarksDishUnusableAfterGrace`
4. `OrderBoard_MarksSingleOrderReadyOnDishReady_AndRevertsIfBurnt`
5. `CustomerAndTable_RejectWrongRecipe_AndAcceptMatchingRecipe`

---

## 4. Verificación de Compilación (`precompila.py`)

Comando ejecutado después de la última edición:

```text
python Reports/Dispatch/precompila.py
```

Resultado observado (código de salida `0`):

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (112 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```

*(Nota: no se ejecutó Unity Test Runner por restricción explícita de la tarea.)*
