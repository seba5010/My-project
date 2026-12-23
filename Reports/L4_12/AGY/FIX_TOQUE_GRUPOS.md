# FIX_TOQUE_GRUPOS

## Alcance
Corrección mínima de los 6 bugs del cruce `Reports/L4_12/AGY/REV_CRUZADO_TOQUE.md` sobre el fix previo de toque mesa/cliente. No se tocó `TutorialManager`, `TutorialUI`, `SaveData`, `CustomerManager`, `WorkerManager`, arte, escenas, QuestSO original ni fórmulas de precios/tiempos. No se ejecutó Unity ni se usó git.

## Bugs corregidos

### 1 y 2. `Table.GetInteractionTargetCustomer()` (grupos)
- **Archivo:** `Assets/_Projet/Scripts/Restaurant/Table.cs`
- **#1 (plato listo en mostrador de otro comensal):** cuando el jugador no lleva plato en mano (`carried == null`) y un comensal en `WaitingForFood` tiene su plato listo en `DeliveryCounter.Instance.FindMatchingDish(...)` (no reservado), ese comensal se prioriza como `waitingFoodReadyOnCounter` sobre un `WaitingForFood` sin plato listo.
- **#2 (plato coincidente en mano):** si el jugador lleva un plato que coincide con `orderedDish.recipeID`, `waitingFoodMatch` se prioriza sobre `waitingOrder`.
- **#5 (referencia residual):** la guarda de pertenencia a mesa pasa de `assignedTable != null && assignedTable != this` a `assignedTable != this`, descartando clientes con `assignedTable == null`.
- Resultado de prioridad: `waitingFoodMatch ?? waitingOrder ?? waitingFoodReadyOnCounter ?? waitingFood ?? deciding ?? eating`.

### 3. `PickKitchenCollider()` (ayudante no roba toque)
- **Archivo:** `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
- Se mantiene la firma `(Vector2 point, float assistRadius, bool building)` para no romper usos existentes (`KitchenV4IntegrationQA`).
- Se detectan bajo el punto clientes interactuables (`CanInteract`) o mesas con acción contextual (`Dirty/needsCleaning/HasPendingOrderToTake/HasUnservedOrders`).
- Un `KitchenActor` ayudante (`IsHelper`) no se selecciona por delante cuando hay mesa/cliente accionable bajo el punto; solo se usa como fallback si no hay mejor candidato accionable.

### 4. `PlayerController.TryInteractWithNearby()` (build mode)
- **Archivo:** `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- Guarda temprana añadida: `if (Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode) return;`
- Evita interacción por E/Enter/botón móvil con mesas/clientes cuando el modo construcción está activo.

### 6. `Table` (limpieza en curso y foco residual)
- **Archivo:** `Assets/_Projet/Scripts/Restaurant/Table.cs`
- `Interact()`: si `tableState == TableState.Cleaning`, retorna sin interrumpir la limpieza en curso (no llama `FinishCleaning()`).
- `FinishCleaning()`: llama a `ClearPlayerFocus()` al finalizar para limpiar `tablePlayerFocusUntilTime` y evitar foco residual sobre mesa vacía.

## Pruebas EditMode añadidas/ajustadas
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/TableCustomerTapParityEditModeTests.cs`
- Se conservaron los 3 tests existentes y se agregaron:
  - `Table_Interact_DoesNotInterruptCleaningInProgress` (#6)
  - `Table_FinishCleaning_ClearsPlayerFocus` (#6)
  - `Table_GetInteractionTargetCustomer_PrioritizesReadyCounterDishOverOtherWaitingOrder` (#1)
  - `Table_GetInteractionTargetCustomer_PrioritizesCarriedMatchingDishOverWaitingOrderTaking` (#2)
  - `Table_GetInteractionTargetCustomer_IgnoresCustomerWithNullAssignedTableReference` (#5)
  - `Player_TryInteractWithNearby_DoesNotInteractInBuildMode` (#4)
  - `PickKitchenCollider_DoesNotPreferHelperOverActionableTable` (#3)
- Los tests usan reflexión solo para acceder a miembros privados/estáticos necesarios (`GetInteractionTargetCustomer`, `PickKitchenCollider`, setters de singleton/estado de prueba) y restauran singletons estáticos en `TearDown`.
- No ejecuté Unity/Test Runner en esta sesión (por instrucción). Las pruebas quedan listas para ejecución en Editor.

## Verificación estática
- Confirmado por grep: `PickKitchenCollider` mantiene firma usada por `KitchenV4IntegrationQA` (`(Vector2, float, bool)`).
- Confirmado por grep: `KitchenActor.IsHelper` existe y se usa como criterio de ayudante.
- Confirmado por grep: `DeliveryCounter.Instance.FindMatchingDish(...)` existe y ya filtra platos no reservados/servibles.

## Pendientes / riesgo residual
- No se validó en runtime Unity (mobile/PC) por restricción de la tarea.
- El test #3 simula ayudante con un `WorkerController` no inicializado (`FormatterServices.GetUninitializedObject`) para satisfacer `KitchenActor.IsHelper` sin ejecutar `Awake` de `WorkerController` en EditMode; valida la selección por collider, no la IA completa del ayudante.
- No se tocaron `WorkerManager`/`CustomerManager`; la regla de “ayudante no roba toque” se corrigió en la selección de toque (`PickKitchenCollider`) y no en la lógica interna de esos managers.
