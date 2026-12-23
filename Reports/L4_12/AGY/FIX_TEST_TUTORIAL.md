# FIX_TEST_TUTORIAL — Paso 0 del tutorial: compra Directa vs Paquete

## Fecha: 2026-12-19
## Autor: Agente opencode

---

## 1. Síntoma

En la pasada de Unity fallaba la prueba
`Assets/_Projet/Scripts/Core/Editor/Lanz2EditModeTests.cs` →
`TutorialStep0_AdvancesOnPhonePurchase_WhenCropsLocked`:

> «Sin huerto, comprar un ingrediente en la tienda del teléfono debe cumplir el paso 0.»

## 2. Diagnóstico

- La prueba disparaba `GameEvents.TriggerPhoneShopPurchased("ing_tomate", 1)` **sin crear
  `InventoryManager` y sin agregar el ingrediente al inventario**.
- `TutorialManager.HandlePhoneShopPurchased` (corrección C-03 de `FIX_UI_MENORES.md`) exige
  `InventoryManager.Instance != null` **y** `GetItemCount(itemID) > 0`, porque en el flujo real:
  - **Modo Directo**: `PhoneShopService.ExecuteOrder` llama `AddItem` **antes** de
    `TriggerPhoneShopPurchased` (`PhoneShopService.cs:184` → `205`).
  - **Modo Paquete**: no hay `AddItem` al comprar; el pedido queda `EnCamino` y el ingrediente
    solo entra al inventario en `TryClaim` (`PhoneShopService.cs:441`).
- Adicionalmente se detectó que `TryClaim` **no emitía ningún evento**, por lo que la regla
  «Paquete avanza recién cuando se reclama» no estaba implementada en el juego: el paso 0
  nunca podría cumplirse comprando un paquete con el huerto bloqueado.

## 3. Cambios realizados

### 3.1. Juego (lógica faltante: notificación al reclamar el paquete)

- `Assets/_Projet/Scripts/Core/GameEvents.cs:80-82` — nuevo evento
  `OnPhoneShopParcelClaimed` + `TriggerPhoneShopParcelClaimed(itemID, quantity)`
  (invocado con `SafeInvokeAction`, patrón R34).
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:457-459` — `TryClaim` dispara
  `GameEvents.TriggerPhoneShopParcelClaimed(order.itemID, order.quantity)` **solo después**
  de guardar con éxito y de `NotifyDeliveredIngredients` (si el guardado falla, el reclamo se
  revierte y no se anuncia nada).
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:106` — alta de la suscripción a
  `OnPhoneShopParcelClaimed`.
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:124-130` — `HandlePhoneShopPurchased`
  delega en la lógica común (se mantiene el guard C-03 de inventario).
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:132-139` — nuevo
  `HandlePhoneShopParcelClaimed`.
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:141-148` — `TryAdvanceHarvestStepFromPhone`:
  avanza solo si `ShouldAdvanceAfterPhonePurchase(...)` y el ingrediente ya está en el inventario.
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:187` — baja de la suscripción en `OnDestroy`.

### 3.2. Prueba corregida y cobertura nueva

`Assets/_Projet/Scripts/Core/Editor/Lanz2EditModeTests.cs`:

- `:8-11` — `using VillaDelChef.Economy;`, `VillaDelChef.Inventory;`, `VillaDelChef.Phone;`.
- `:48-50` y `:53-54`, `:58` — campos de inventario, tienda y `previousInMemoryFirstSession`.
- `:78-95` (SetUp) — se crea `InventoryManager` real en memoria, `EconomyManager`
  (requerido por `PhoneShopService.EnsureData`) y `PhoneShopService`, registrando sus
  singletons por reflexión sobre objetos inactivos (mismo patrón que
  `PhoneCheckoutTransactionEditModeTests`).
- `:123-129` (TearDown) — limpieza de esos objetos/singletons y restauración de
  `SessionState` (`VDC.FirstSession.Memory`).
- `:141-154` (`TutorialStep0_AdvancesOnPhonePurchase_WhenCropsLocked`) — ahora simula la
  **compra Directa real**: `inventory.AddItem("ing_tomate", 1)` (`:149`) y luego el evento
  (`:150`), igual que `PhoneShopService.ExecuteOrder`.
- `:156-190` (`TutorialStep0_PackagePurchase_AdvancesOnlyWhenParcelClaimed`, **nueva**) —
  con una compra Paquete el evento de compra **no** avanza (`:164-166`); luego se crea un
  pedido `ListoParaRetirar` (`:169-179`) y se ejecuta el **`TryClaim` real** (`:185`),
  verificando que el ingrediente entra al inventario (`:186-187`) y que recién ahí el paso 0
  pasa a `CookFirstDish` (`:188-189`).
- `:361-372` — helper `SetInstanceField` (recorre la jerarquía de tipos para el campo privado
  `currentSaveData` del `SaveManager` base).

### 3.3. Endurecimiento adicional presente en el archivo

- `Lanz2EditModeTests.cs:199-201` — `TutorialStep0_StillRequiresHarvest_WhenCropsUnlocked`
  agrega el ingrediente al inventario antes de comprar, para aislar la regla del huerto de la
  del guard C-03 (con el huerto desbloqueado igual debe exigir cosecha). Se conservó intacto.

## 4. Regla del juego verificada

1. **Compra Directa** → el ingrediente ya está en inventario → el paso 0 avanza.
2. **Compra Paquete** → el ingrediente aún no llega → el paso 0 **no** avanza.
3. **Reclamo del Paquete** (`TryClaim`) → el ingrediente entra al inventario y se anuncia →
   el paso 0 avanza.

No se debilitó ninguna verificación: la prueba directa ahora reproduce el precondición real
del flujo y la prueba de Paquete exige el comportamiento completo (no avanzar antes,
avanzar al reclamar).

## 5. Verificación

- No se ejecutó Unity (indicación expresa).
- Cambios revisados línea por línea; sin cambios en `.meta`, `.asset`, escenas, arte ni en los
  archivos reservados (`BuildManager.cs`, `KitchenModuleJoin.cs`, `KitchenFurniturePresentation.cs`,
  `GridObject.cs`, `KitchenActor.cs`, `FirstSessionSoloRestaurantePlayModeRunner.cs`,
  `Scripts/Backend`).
- Pruebas que deben pasar en la próxima pasada de Unity (categoría `LANZ2`):
  - `TutorialStep0_AdvancesOnPhonePurchase_WhenCropsLocked`
  - `TutorialStep0_PackagePurchase_AdvancesOnlyWhenParcelClaimed`
  - `TutorialStep0_StillRequiresHarvest_WhenCropsUnlocked`
  - `TutorialStep0_PurePredicate_MatchesBothStates`
  - `TutorialStep0_Message_GuidesToPhoneShop_OnlyWhenCropsLocked`
