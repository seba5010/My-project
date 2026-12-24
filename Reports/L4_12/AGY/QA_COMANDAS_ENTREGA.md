# QA_COMANDAS_ENTREGA — Auditoría de Pedidos y Entrega del Comedor

**Fecha**: 2026-12-24  
**Alcance**: `OrderBoardService`, `OrderBoardUI`, `OrderCardUI`, `TableOrderNotesUI`, `DeliveryCounter`, `Table.FulfillDinerOrder`, `CustomerController.ReceiveDishFrom`, `CustomerPartyController`, `WorkerController`, `KitchenActor`.

---

## 1. Resumen de Auditoría por Escenario

1. **2+ mesas pidiendo el mismo plato (orden correcto y prioridad)** — **OK**  
   - `OrderBoardService.TryAssignReadyDishToBestOrder` / `CompareByUrgency` ordena por menor paciencia restante (`patienceRemaining`), luego `orderTime` más antiguo y `orderId`.
   - `WorkerOrderPriority.Compare` ordena por menor `PatienceRatio`, luego mayor `WaitedSeconds` y `CustomerSessionId`.
   - `Table.PlaceDish` resuelve la orden por `targetCustomer`, `dish.targetCustomer`, `dish.targetDinerOrder` o primera orden coincidente.

2. **Plato equivocado o no pedido (no cobra, no sirve y no se pierde)** — **OK**  
   - `CustomerController.ReceiveDishFrom` rechaza (`false`) si el cliente no está en `WaitingForFood`, si el plato no está cocido/seguro o si `dish.recipeData.recipeID != orderedDish.recipeID`. No cambia estado, no marca `isServed` y no llama `TryPayForMeal`.
   - En `KitchenActor.ServeTableRoutine`, si `ReceiveDishFrom` devuelve `false`, `CarriedDish` se conserva en manos del jugador para devolverlo al mostrador (`RequestDeposit`).
   - En `WorkerController.DeliveryTaskRoutine`, si `ReceiveDishFrom` devuelve `false`, el ayudante conserva `carryingDish` y ejecuta `TryPreserveCarriedDish()` / `ReturnDishRoutine()` para devolverlo al mostrador.

3. **Grupo de 4 recibe sus 4 platos y paga una sola vez al final** — **OK**  
   - Cada miembro registra su propia entrada en `Table.pendingDinerOrders`; `Table.FulfillDinerOrder` marca cada suborden individualmente y solo cambia `tableState = TableState.Eating` cuando todas las subórdenes tienen `isServed == true`.
   - `CustomerPartyController.NotifyMemberServed` lleva el conteo de miembros únicos (`servedMembers`).
   - `CustomerController.TryPayForMeal` está protegido por `TryBeginPayment()` (`paymentCommitted`), impidiendo doble cobro por comensal, y cada miembro espera a `partyController.hasFinishedEating` tras `NotifyMemberFinishedEating`.

4. **Cliente se va enojado antes de recibir su plato (reutilización o descarte limpio)** — **BUG CORREGIDO**  
   - `CustomerController.WaitEatPayAndLeave` remueve la orden de la mesa (`RemoveDinerOrder`) y llama `DeliveryCounter.StoreUnclaimedDishesForRecipe`, que conserva en mostrador los platos necesarios para otros pedidos iguales y guarda en frío los excedentes.
   - **Bug confirmado**: en `OrderBoardService`, cuando un cliente con un plato asignado en estado `OrderState.Ready` se iba enojado (`OnCustomerServedHandler(..., false)` / `OnCustomerLeftHandler`), el servicio liberaba `readyDish` pero no reasignaba ese plato (que seguía disponible en `DeliveryCounter.readyDishes`) a otro pedido pendiente de la misma receta.

5. **Comandas en pantalla coinciden con pedidos reales (sin fantasmas ni faltantes)** — **BUGS CORREGIDOS**  
   - **Bug confirmado**: `OrderBoardService` no estaba suscrito a `GameEvents.OnDishDelivered`, por lo que al entregar un plato (antes de que el cliente termine de comer y dispare `OnCustomerServed`), la pizarra y las notas no recibían notificación inmediata de cambio y cualquier `readyDish` huérfano en un ticket recién servido no se liberaba/reasignaba hasta después.
   - **Bug confirmado**: `OrderBoardService.RegisterOrUpdateOrder` no garantizaba `EnsureCustomerSessionId()` antes de construir la clave `_activeOrders`, arriesgando colisión bajo `"sin_cliente_..."` si un cliente se registraba antes de inicializar su ID de sesión.
   - **Bug confirmado**: `TableOrderNotesUI.RefreshNotes()` iteraba `pendingDinerOrders` sin validar que `order.customer` estuviera activo y no en estado `CustomerState.Leaving` ni asignado a la mesa, lo que podía mostrar fichas fantasma.

6. **Ayudante y jugador no entregan el mismo plato dos veces** — **OK**  
   - Tanto `WorkerController` como `KitchenActor.RequestServeTable` reservan síncronamente `dish.isReserved = true` y `order.isDeliveryReserved = true` antes de caminar.
   - `DeliveryCounter.FindMatchingDish` excluye platos con `isReserved == true`, `KitchenActor.TryFindReadyOrder` excluye órdenes con `isDeliveryReserved == true`, y `DeliveryCounter.TakeReservedDish` verifica propiedad de la reserva (`OwnsDishReservation`).

---

## 2. Correcciones Aplicadas

- [OrderBoardService.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/OrderBoardService.cs):
  - Suscripción/desuscripción a `GameEvents.OnDishDelivered` (`OnDishDeliveredHandler`).
  - Extracción de `TryAssignReadyDishToBestOrder(DishInstance)` y `ReassignReleasedCounterDishes(List<DishInstance>)` para reasignar platos listos que siguen disponibles en `DeliveryCounter.readyDishes` cuando un cliente cancela, abandona o se sirve con otro plato.
  - Llamada a `dinerOrder.customer.EnsureCustomerSessionId()` en `RegisterOrUpdateOrder`.
- [TableOrderNotesUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs):
  - Validación en `RefreshNotes()` de `order.customer != null && order.customer.isActiveAndEnabled && order.customer.currentState != CustomerState.Leaving && order.customer.assignedTable == t`.

---

## 3. Pruebas y Verificación

- Archivo creado: [ComandasEntregaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/ComandasEntregaEditModeTests.cs) (`T1` a `T6`) con mock de `SaveManager`, limpieza previa de singletons con `DestroyImmediate`, invocación manual de `Awake`/`OnEnable` y `TearDown` con `try`/`finally`.
- Verificación de compilación con `python Reports/Dispatch/precompila.py` (no se ejecutó Unity):
  - `Assembly-CSharp: 0 errores (7 archivos nuevos)`
  - `Assembly-CSharp-Editor: 0 errores (176 archivos nuevos)`
  - `Jugador-PC: 0 errores (7 archivos nuevos)`
  - `Jugador-Android: 0 errores (7 archivos nuevos)`
