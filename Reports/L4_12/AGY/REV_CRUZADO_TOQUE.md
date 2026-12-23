# REV_CRUZADO_TOQUE — Revisión cruzada de `FIX_TOQUE_MESA_CLIENTE`

- **Alcance**: Revisión de solo lectura sobre el cambio descrito en `Reports/L4_12/AGY/FIX_TOQUE_MESA_CLIENTE.md` (`Table.Interact` en `Assets/_Projet/Scripts/Restaurant/Table.cs`, `CustomerController.Interact` en `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `TouchInputManager.cs`, `PlayerController.cs` y `TableCustomerTapParityEditModeTests.cs`).
- **Estado de R32**: **Cumplido** (sin regresiones ni transferencias de toque UI a cámara/mundo).

---

## Verificación por eje solicitado

1. **Doble acción con un solo toque (servir dos veces / cobrar dos veces)**: **Sin bugs encontrados.**
   - `Table.Interact()` (`Table.cs:96-127`) limpia la mesa sucia y retorna, o delega a un único `target.Interact()` y retorna.
   - `CustomerController.Interact()` (`CustomerController.cs:221-289`) valida y transiciona estado de forma atómica (`ConfirmOrderTaken` pasa a `WaitingForFood`; `ReceiveDishFrom` valida `WaitingForFood`, pasa a `Eating` y llama `actor.ConsumeCarriedDish(dish)`).
   - `Paying` no está en `CanInteract` (`CustomerController.cs:216-219`) ni en `GetInteractionTargetCustomer()`; el cobro es automático.
   - No hay `OnMouseDown` ni `IPointerClickHandler` duplicados en `Table` ni en `CustomerController`.

2. **Ayudante o modo construcción recibiendo el toque por error**: **2 bugs preexistentes detectados** (ver #3 y #4 abajo).

3. **Mesas de grupo con varios comensales**: **2 bugs en `Table.GetInteractionTargetCustomer()` + 1 guarda débil** (ver #1, #2 y #5 abajo).

4. **Mesa sucia sin cliente**: **Funciona la limpieza básica**, con **1 bug preexistente** de limpieza en curso / foco residual (ver #6 abajo).

5. **Cumplimiento de R32**: **Respetado.**
   - `TouchInputManager.cs` no fue modificado.
   - `ProcessSingleTouch` (`TouchInputManager.cs:393-411`), `HandleTouches` (`TouchInputManager.cs:364-391`), `HandleNewInputSystem` (`TouchInputManager.cs:206-358`) y `HandleMouseInput` (`TouchInputManager.cs:441-534`) verifican `IsTouchOverUI` / `EventSystem.current.IsPointerOverGameObject` en `Began`/inicio de clic y bloquean `Pan`, `Zoom` y `HandleTap` cuando el toque/clic inicia sobre UI o `IsWorldGestureBlocked()` es `true`.

---

## Bugs reales detectados (`archivo:linea` y arreglo sugerido)

### 1. [Regresión en grupo] Tocar mesa con plato listo en mostrador falla si otro comensal del grupo va primero y su plato no está listo
- **Ubicación**: `Assets/_Projet/Scripts/Restaurant/Table.cs:130-191` (`GetInteractionTargetCustomer`) y `Assets/_Projet/Scripts/Customers/CustomerController.cs:273-283` (`Interact`).
- **Causa**: Cuando el jugador no lleva plato en mano (`carried == null`) y un grupo tiene varios comensales en `WaitingForFood` (ej. Comensal 1 espera Sopa no lista; Comensal 2 espera Completo sí listo en `DeliveryCounter`), `GetInteractionTargetCustomer()` selecciona siempre al primer `WaitingForFood` (`waitingFood` = Comensal 1). Al delegar a `Comensal1.Interact()`, `DeliveryCounter.Instance.FindMatchingDish(Comensal1.orderedDish)` devuelve `null`, por lo que abre diálogo/recordatorio en vez de despachar el plato del Comensal 2. Antes del cambio, `Table.Interact()` llamaba `KitchenActor.DefaultActor.RequestServeTable(this)`, que buscaba entre todos los `pendingDinerOrders` mediante `KitchenActor.TryFindReadyOrder`.
- **Arreglo sugerido**: En `GetInteractionTargetCustomer()`, al evaluar `CustomerState.WaitingForFood`, agregar un nivel intermedio `waitingFoodReadyOnCounter`: si `carried == null` y `DeliveryCounter.Instance != null`, comprobar `DeliveryCounter.Instance.FindMatchingDish(c.orderedDish)` (con `!readyDish.isReserved`) y priorizar ese comensal sobre `waitingFood`.

### 2. [Grupo] `WaitingForOrderTaking` bloquea entregar un plato coincidente que el jugador ya lleva en la mano
- **Ubicación**: `Assets/_Projet/Scripts/Restaurant/Table.cs:190` (`GetInteractionTargetCustomer`).
- **Causa**: El retorno actual es `waitingOrder ?? waitingFoodMatch ?? waitingFood ?? deciding ?? eating;`. Si en una mesa de grupo un miembro ya está en `WaitingForFood` y otro aún está en `WaitingForOrderTaking`, y el jugador toca la mesa llevando en mano el plato exacto del primer miembro (`waitingFoodMatch != null`), se prioriza tomar la orden en lugar de entregar el plato en mano.
- **Arreglo sugerido**: Priorizar `waitingFoodMatch` sobre `waitingOrder` cuando el actor lleva un plato coincidente en mano: `return waitingFoodMatch ?? waitingOrder ?? waitingFood ?? deciding ?? eating;`.

### 3. [Preexistente — Ayudante] Ayudante cercano roba el toque dirigido a una mesa o cliente
- **Ubicación**: `Assets/_Projet/Scripts/Input/TouchInputManager.cs:548` (`PickKitchenCollider`), `Assets/_Projet/Scripts/Input/TouchInputManager.cs:579-580` (`HandleTap`) y `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:77-81`.
- **Causa**: `PickKitchenCollider` asigna prioridad `100` a cualquier `KitchenActor` (incluido el ayudante con `CircleCollider2D` trigger de radio `0.35f`), por encima de `CustomerController` (`95`) y `Table` (`30`). Cuando el ayudante camina o se detiene junto a una mesa/cliente dentro del punto de toque o `assistRadius = 0.45f`, el toque selecciona al ayudante (`kitchenActor.Select()`, cambiando `KitchenActor.DefaultActor` al ayudante) en vez de atender la mesa/cliente.
- **Arreglo sugerido**: En `PickKitchenCollider`, si el toque cae directamente sobre una mesa con acción contextual (`HasPendingOrderToTake`, `HasUnservedOrders()`, `Dirty`) o un `CustomerController` interactuable (`CanInteract`), no dejar que un ayudante (`actor.IsHelper`) en tránsito robe el foco por encima del cliente/mesa salvo toque directo centrado en el ayudante sin cliente/mesa interactuable bajo el punto.

### 4. [Preexistente — Modo construcción] `PlayerController.TryInteractWithNearby()` permite interactuar con mesas/clientes en modo construcción sin selección activa
- **Ubicación**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:325-351` (`Update`) y `Assets/_Projet/Scripts/Characters/PlayerController.cs:520-550` (`TryInteractWithNearby`), invocado también por `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:682`.
- **Causa**: `TouchInputManager.HandleTap()` (`TouchInputManager.cs:559-574`) bloquea correctamente el mundo cuando `BuildManager.Instance.isBuildMode` es `true`. Sin embargo, `TryInteractWithNearby()` no verifica `BuildManager.Instance != null && BuildManager.Instance.isBuildMode`, por lo que si `isBuildMode` está activo con `HasSelection == false` y el usuario pulsa `E`/`Return`/botón de acción móvil, igualmente ejecuta `Table.Interact()` o `CustomerController.Interact()`.
- **Arreglo sugerido**: Añadir al inicio de `PlayerController.TryInteractWithNearby()`:
  `if (Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode) return;`

### 5. [Menor — Grupo/Referencias] `Consider()` no descarta clientes con `assignedTable == null`
- **Ubicación**: `Assets/_Projet/Scripts/Restaurant/Table.cs:145` (`GetInteractionTargetCustomer` -> `Consider`).
- **Causa**: `if (c.assignedTable != null && c.assignedTable != this) return;` permite considerar un cliente con `assignedTable == null` si quedara alguna referencia residual en `currentCustomer`, `currentParty.members` o `pendingDinerOrders`.
- **Arreglo sugerido**: Usar `if (c.assignedTable != this) return;` (tanto en runtime como en `TableCustomerTapParityEditModeTests.cs` los comensales sentados tienen `assignedTable` asignado a la mesa).

### 6. [Preexistente — Mesa sucia] Tocar mesa en estado `Cleaning` interrumpe al ayudante y `FinishCleaning()` no limpia `tablePlayerFocusUntilTime`
- **Ubicación**: `Assets/_Projet/Scripts/Restaurant/Table.cs:99-111` (`Interact`), `Assets/_Projet/Scripts/Restaurant/Table.cs:1810-1838` (`StartCleaning` / `FinishCleaning`).
- **Causa**:
  1. `StartCleaning()` cambia `tableState = TableState.Cleaning` pero mantiene `needsCleaning = true`. Como `Interact()` evalúa `tableState == TableState.Dirty || needsCleaning`, tocar una mesa mientras el ayudante la limpia ejecuta `FinishCleaning()` de inmediato y anula la reserva.
  2. `Interact()` llama `SetPlayerFocus(20f)` antes de `FinishCleaning()`, pero `FinishCleaning()` no invoca `ClearPlayerFocus()`, dejando `HasPlayerFocus == true` durante 20 s sobre la mesa vacía.
- **Arreglo sugerido**: Evaluar si `tableState == TableState.Cleaning` debe respetar la limpieza en curso (o limpiar `ClearPlayerFocus()` al final de `FinishCleaning()` para no dejar foco residual en mesa vacía).
