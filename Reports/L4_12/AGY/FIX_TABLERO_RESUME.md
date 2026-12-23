# Fix hallazgo 5: comanda recuperada ausente del tablero

## Causa

Al continuar una partida, `CustomerController.ResumeWaiting` registraba el pedido en la mesa y marcaba `orderEventPublished = true`, pero no reconstruía la entrada de `OrderBoardService`. La única vía a `RegisterOrUpdateOrder` era el manejador de `OnCustomerOrdered`, evento que no se vuelve a publicar al restaurar. Por eso faltaba la tarjeta y, al servir, el tablero no encontraba la sesión y no emitía `OnOrderFinalized`.

## Cambio realizado

1. `Assets/_Projet/Scripts/UI/OrderBoardService.cs` (nuevo método público `RestoreOrderFromTable`, líneas 249-263):
   - Busca en `table.pendingDinerOrders` la comanda del cliente y receta indicados que aún no fue servida.
   - Si existe, llama al interno `RegisterOrUpdateOrder` y a `NotifyOrdersChanged`.
   - Devuelve `false` ante `table`, `customer`, `recipe` o `pendingDinerOrders` nulos, o si no hay comanda que restaurar.
   - **No** publica `OnCustomerOrdered`, por lo que no se re-acredita comanda, estadísticas ni misiones.

2. `Assets/_Projet/Scripts/Customers/CustomerController.cs` (`ResumeWaiting`, líneas 1454-1460):
   - Tras `table.RegisterDinerOrder(this, recipe)` y con guarda `OrderBoardService.Instance != null`, llama a `RestoreOrderFromTable(table, this, recipe)`.

## Verificación con grep de cada miembro usado

- `OrderBoardService.Instance`: público en `OrderBoardService.cs:20`.
- `OrderBoardService.RestoreOrderFromTable`: nuevo método público en `OrderBoardService.cs:254`.
- `OrderBoardService.OnOrderFinalized`: evento público en `OrderBoardService.cs:29`.
- `OrderBoardService.GetActiveOrders()`: público en `OrderBoardService.cs:216`.
- `OrderBoardService.ActiveOrderInfo.orderId` / `customerSessionId`: públicos en `OrderBoardService.cs:458-459`.
- `OrderBoardService.OrderOutcome.outcomeId` / `served`: públicos en `OrderBoardService.cs:445-447`.
- `Table.pendingDinerOrders`: campo público en `Table.cs:867`.
- `Table.RegisterDinerOrder(...)`: público en `Table.cs:869`.
- `Table.DinerOrderInfo.customer/recipe/isServed`: campos públicos en `Table.cs:856-865`.
- `CustomerController.CustomerSessionId`: propiedad pública en `CustomerController.cs:101`.
- `CustomerController.currentPatience` / `maxPatience`: campos públicos en `CustomerController.cs:61-62`.
- `RecipeSO.recipeID`: campo público en `RecipeSO.cs:44`.
- `GameEvents.OnCustomerOrdered`: evento público en `GameEvents.cs:115`.
- `GameEvents.TriggerCustomerServed(...)`: público en `GameEvents.cs:122`.

## Test EditMode agregado

En `Assets/_Projet/Scripts/Core/Editor/OrderBoardServiceEditModeTests.cs`:

- `T10_RestoredWaitingDiner_RebuildsBoardEntryWithoutRepublishingOrderEvent` (líneas 204-248).
- Registra la comanda en la mesa (como hace `ResumeWaiting`), llama a `RestoreOrderFromTable` y verifica:
  - Devuelve `false` con mesa o receta nulas.
  - Devuelve `true` con datos válidos y crea exactamente una proyección con la sesión y `orderId` correctos.
  - No se publicó `OnCustomerOrdered` (contador en 0).
  - Al servir, se emite exactamente un `OnOrderFinalized` con `served = true` y el `outcomeId` esperado, y la orden deja la vista activa.
- Solo usa miembros públicos; cada variable local se declara antes de usarse.

## Notas

- No se ejecutó Unity (según instrucción), por lo que el test queda pendiente de ejecución en el editor.
- No se tocó `BuildManager.cs`, ni arte, ni se realizaron operaciones git.
