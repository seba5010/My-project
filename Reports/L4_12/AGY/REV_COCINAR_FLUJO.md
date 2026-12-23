# REV_COCINAR_FLUJO — Revisión Integral del Flujo de Cocina (Móvil y PC)

**Fecha**: 2026-12-22  
**Alcance revisado**: `Assets/_Projet/Scripts/Cooking/`, `Assets/_Projet/Scripts/UI/CookStationUI.cs`, `Assets/_Projet/Scripts/UI/KitchenStationView.cs`, `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`, `Assets/_Projet/Scripts/Crafting/CraftingStation.cs`, `Assets/_Projet/Scripts/Preservation/WashStation.cs`, `Assets/_Projet/Scripts/Preservation/ColdStorageStation.cs`, `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`, `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`, `Assets/_Projet/Scripts/Input/TouchInputManager.cs`, `Assets/_Projet/Scripts/Characters/PlayerController.cs`.

---

## 1. Cobertura de las 11 Estaciones de la Cocina Inicial

| Estación | Controlador | UI de Selección | Preparación / Temporizador | Recolección |
| :--- | :--- | :--- | :--- | :--- |
| Cocina a gas (`stove_01`) | `CookingStation` | `CookStationUI.OpenForStation` | `KitchenStationView` + `Station_CookingFX` | `DeliveryCounter` / `InventoryManager` |
| Freidora (`station_freidora`) | `CookingStation` | `CookStationUI.OpenForStation` | `KitchenStationView` + `Station_CookingFX` | `DeliveryCounter` |
| Parrilla (`grill_01`) | `CookingStation` | `CookStationUI.OpenForStation` | `KitchenStationView` + `Station_CookingFX` | `DeliveryCounter` |
| Horno industrial (`station_horno_industrial`) | `CookingStation` | `CookStationUI.OpenForStation` | `KitchenStationView` + `Station_CookingFX` | `DeliveryCounter` |
| Mesa de amasado (`station_mesaamasado`) | `CraftingStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` / `DeliveryCounter` |
| Fregadero (`station_fregadero`) | `WashStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` |
| Procesador (`station_procesador`) | `CraftingStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` / `DeliveryCounter` |
| Congelador (`station_congelador`) | `ColdStorageStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` / `PreservationManager` |
| Refrigerador (`station_refrigerador`) | `ColdStorageStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` / `PreservationManager` |
| Molino (`station_molino`) | `CraftingStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` |
| Microondas (`station_microondas`) | `MicrowaveStation` + `ApplianceWorkstation` | `CookStationUI.OpenForAppliance` | `KitchenStationView` | `InventoryManager` / `DeliveryCounter` |

---

## 2. Hallazgos Verificados por Punto de Flujo

1. **Acercarse y tocar abre la UI correcta**:
   - `TouchInputManager.cs:662` y `PlayerController.cs:485` invocan `CookStationUI.TryReopenPreparation` (si está en `Preparing` en `CookingStation`) o `interactable.Interact()`.
   - `CookingStation.cs:243-249` y `ApplianceWorkstation.cs:82-88` abren `CookStationUI.OpenForStation` / `OpenForAppliance` cuando están en `Idle`.
   - **Hallazgo menor (fuera de bug crítico)**: en `CookStationUI.cs:410`, si `targetStation` o `targetAppliance` era destruido mientras el overlay estaba abierto (`view.activeSelf`), `Update()` retornaba sin llamar a `Close()`, dejando la UI abierta hasta pulsar X o ESC. **Corregido** en `CookStationUI.cs:410-411`.

2. **Elegir receta con ingredientes suficientes / aviso claro si faltan**:
   - `CookingStation.cs:264-272` (`CanCook`) y `ApplianceWorkstation.cs:242-286` (`CheckForActor`) retornan `"Faltan ingredientes"` si falta stock.
   - `CookStationUI.cs:695-698` (PC) y `CookStationUI.cs:800-808` (Móvil) muestran el stock `{stock}/{amount}`, deshabilitan `¡Comenzar!`, muestran `"No disponible: Faltan ingredientes"` y al tocar el ingrediente muestran el faltante exacto en `guideText` (`ShowIngredient`).

3. **El chef o el ayudante cocina**:
   - `CookStationUI.cs:513-518` (`SelectActor`) y `KitchenStationView.cs:111-116` (`SelectRole`) seleccionan Chef o Ayudante (`KitchenActor.Selected`).
   - En `KitchenActor.cs:149-157` y `438-445`, si `worker != null` (Ayudante), avanza automáticamente los pasos de preparación tras llegar a la estación; si `worker == null` (Chef), el jugador toca los círculos iluminados en `KitchenStationView.cs`.

4. **Temporizador visible**:
   - `KitchenStationView.cs:158, 256-269` muestra `clockGroup`, `timerText` (`K.Duration(seconds)`) y `progressRing` tanto para `CookingStation` como para `ApplianceWorkstation` (`CraftingStation`, `WashStation`, `MicrowaveStation`, `ColdStorageStation`).

5. **Plato listo se recoge una sola vez y descuenta ingredientes una sola vez**:
   - Descuento único: `CookingStation.cs:325-330` (`CommitCooking`) y `ApplianceWorkstation.cs:319-330` (`Commit`) consumen los ingredientes una única vez al pasar a `Cooking`.
   - Recogida única de plato: `CookingStation.cs:342-364` (`ReservePickup` / `TakeFinishedDish`) y `ApplianceWorkstation.cs:349-394` (`ReserveCollection` / `TakeDish`) limpian el plato y pasan a `Idle` antes de entregarlo al actor.

6. **Cancelar devuelve o no ingredientes de forma coherente**:
   - Cerrar `CookStationUI` antes de iniciar o cancelar durante `Preparing` (`KitchenStationView.cs:81`, `KitchenActor.cs:578-590, 743-748`) no descuenta ingredientes porque el consumo ocurre recién en `CommitCooking` / `Commit`.

7. **Cerrar la UI con X, toque afuera y ESC**:
   - Botón X: `CookStationUI.cs:204-224` (PC `CloseBtn` con `SetAsLastSibling()`) y `CookStationUI.cs:760-764` (Móvil `CloseCooking` con `SetAsLastSibling()`).
   - Toque afuera: `CookStationUI.cs:97-102` (`RestaurantDim` `shadeBtn` -> `Close()`).
   - ESC: `CookStationUI.cs:409` (`UIInputFocusGuard.KitchenBackPressed` -> `Close()`), protegido contra doble cancelación en el mismo frame mediante `UIInputFocusGuard.KitchenClosed()` (`UIInputFocusGuard.cs:11-33`).

8. **Estación ocupada no acepta otra receta**:
   - `CookingStation.cs:266` (`currentState != StationState.Idle` -> `"Estación ocupada"`), `ApplianceWorkstation.cs:245` (`State != StationState.Idle || completing` -> `"Estación ocupada"`), y `CookStationUI.cs:412` cierra el panel si la estación deja de estar disponible.

9. **Dos estaciones a la vez funcionan**:
   - Una vez que `CommitCooking` / `Commit` inicia la cocción, `FinishTask()` libera a `KitchenActor` (`IsBusy = false`) para operar una segunda estación mientras la primera sigue su `Update()` y `KitchenStationView` independientes.

10. **Recoger plato con inventario o mostrador lleno no lo pierde (BUG REAL EN INVENTARIO LLENO)**:
    - **Mostrador lleno**: `KitchenActor.cs:167-176` (`TryRequestCollect`) y `KitchenActor.cs:465-470` (`RequestApplianceCollect`) validan `DeliveryCounter.TryReserveKitchenSlot(this)` antes de reservar o retirar el plato; si el mostrador está lleno, el plato permanece seguro en la estación (`DishReady`).
    - **Inventario lleno (BUG CORREGIDO)**:
      - `CookingStation.cs:348-356` (`CollectPreparedIngredient`) llamaba a `ResetStation()` y `DestroyRuntimeObject(visual.gameObject)` **antes** de `InventoryManager.Instance.AddItem(r.outputIngredient.ingredientID, r.outputAmount)` (que además retorna `true` incluso cuando `SaturatingAdd` agrega `0` unidades). Si el inventario estaba saturado, el insumo producido se perdía y la estación volvía a `Idle`.
      - `ApplianceWorkstation.cs:350-377` (`CollectIngredient`) llamaba a `Reset()` **antes** de `InventoryManager.Instance.AddItem(op.output.ingredientID, op.amount)` cuando `Craft == null` (`WashStation`, `ColdStorageStation`), y delegaba a `CraftingStation.CollectCraftedItemImmediate()` (`CraftingStation.cs:245-263`) sin verificar capacidad cuando `Craft != null` (`MesaAmasado`, `Procesador`, `Molino`).
      - `KitchenActor.cs:181-190` (`CollectRoutine`) y `486-491` (`ApplianceCollectRoutine`) no mostraban aviso cuando la recolección de ingrediente fallaba con la estación aún en `DishReady`.

---

## 3. Correcciones Aplicadas

1. `Assets/_Projet/Scripts/Cooking/CookingStation.cs` (`CollectPreparedIngredient`):
   - Validación previa con `InventoryManager.Instance.AddItem(r.outputIngredient.ingredientID, r.outputAmount, out int addedAmount)`. Si `!added || addedAmount < r.outputAmount`, revierte cualquier agregado parcial con `RemoveItem` y retorna `false` manteniendo `DishReady` y `finishedDish` intactos.
2. `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` (`CollectIngredient`):
   - Validación previa de `op.output == null || op.amount <= 0`.
   - Para `Craft != null`, verificación previa de saturación (`currentStock > int.MaxValue - op.amount`) antes de invocar `Craft.CollectCraftedItemImmediate()` (sin modificar `CraftingStation.cs` fuera de alcance).
   - Para `Craft == null`, uso de `AddItem(..., out int addedAmount)` con reversión parcial antes de `Reset()`.
3. `Assets/_Projet/Scripts/Cooking/KitchenActor.cs` (`CollectRoutine`, `ApplianceCollectRoutine`):
   - Aviso claro `"Inventario lleno. Libera espacio y vuelve a recoger"` si la recolección retorna `false` permaneciendo la estación en `DishReady`.
4. `Assets/_Projet/Scripts/UI/CookStationUI.cs` (`Update`):
   - Cierre automático (`Close()`) si el overlay está visible pero tanto `targetStation` como `targetAppliance` pasaron a `null` (ej. estación destruida).

---

## 4. Pruebas EditMode Agregadas

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/RevCocinarFlujoEditModeTests.cs` (`[Category("VDC_REV_COCINAR_FLUJO")]`, 6 pruebas):
- `T1_CookingStation_FullInventory_DoesNotLoseOutputOrResetStation`
- `T2_ApplianceWorkstation_FullInventory_DoesNotLoseOutputOrResetStation`
- `T3_FullDeliveryCounter_DoesNotLoseReadyDishOnStation`
- `T4_BusyStation_RejectsSecondRecipe_AndTwoStationsRunSimultaneously`
- `T5_CancelDuringPreparation_DoesNotConsumeIngredients_AndCommitConsumesOnce`
- `T6_MissingIngredients_ReportsClearWarning_AndCraftingStationFullInventoryProtected`

*Nota*: Unity no fue ejecutado por restricción explícita de la tarea.
