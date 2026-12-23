# REV_GRUPOS · Villa del Chef

Revisión del 22 de diciembre de 2026. Rutas relativas a `Assets/_Projet/Scripts/` salvo indicación contraria. No se ejecutó Unity ni PlayMode/EditMode Test Runner; la verificación de compilación se realizó con Roslyn (`dotnet csc.dll`, `Temp/RevGrupos/`).

## Resultado de compilación

| Ensamblado | Errores | Registro |
|---|---:|---|
| `Assembly-CSharp` | 0 | `Temp/RevGrupos/Assembly-CSharp.log` |
| `Assembly-CSharp-Editor` (incluye `RevGruposEditModeTests.cs`) | 0 | `Temp/RevGrupos/Assembly-CSharp-Editor.log` |

## Hallazgos verificados por requisito

1. **Un grupo solo se sienta en una mesa con capacidad suficiente.**
   - `Customers/CustomerPartyController.cs:225-247` (`FindBestTableForParty`) filtra por `Table.CanAccommodateParty(partySize)` y selecciona la mesa disponible de menor `Capacity`.
   - `Restaurant/Table.cs:899-930` (`CanAccommodateParty`, `ReserveForParty`) rechaza mesas reservadas, sucias, en limpieza, con `partySize > Capacity` o con menos sillas desocupadas que `partySize`, devolviendo lista vacía sin mutar la mesa.
   - `Managers/CustomerManager.cs:465-466,640-646` (`HasAvailableTableForParty`, `TrySpawnCustomerParty`) exige mesa compatible antes de instanciar el grupo.
2. **Cada integrante pide y recibe su plato.**
   - `Customers/CustomerController.cs:1449-1580` (`PartySeatRoutine` → `OrderAndEatRoutine(isParty: true)`) hace que cada miembro elija receta, espere toma de comanda y la registre con `ConfirmOrderTaken` → `assignedTable.RegisterDinerOrder(this, orderedDish)` (`Customers/CustomerController.cs:2606`).
   - `Customers/CustomerController.cs:2521-2587` (`ReceiveDishFrom`) valida estado `WaitingForFood`, seguridad (`IsSafeToServe`), coincidencia exacta de `orderedDish.recipeID` y `assignedTable.PlaceDish(dish, this)`.
   - `Customers/CustomerPartyController.cs:249-268` (`NotifyMemberServed`) deduplica mediante `servedMembers` y transiciona la mesa a `TableState.Eating` al completar `PartySize`.
3. **El grupo paga una sola vez el total correcto (sin cobrar de más ni de menos, sin propina duplicada).**
   - `Customers/CustomerPartyController.cs` no realiza cobros ni aplica propinas grupales paralelas.
   - `Customers/CustomerController.cs:1770-1957,2075-2079` (`Paying`, `TryBeginPayment`) protege el cobro por integrante con `paymentCommitted`, acredita una sola vez `orderedDish.sellPrice` + propinas propias (con `+2%` social sobre el plato del integrante si `isParty && tip > 0`) en `EconomyManager.RecordServiceIncome`, sin duplicar entre miembros.
   - **Pendiente heredado de `Reports/L4_12/AGY/REV_LOOP_SERVICIO.md` (regla económica intacta):** si vence la paciencia de un integrante en `WaitingForFood` mientras otro integrante ya está en `Eating` (aún sin llegar a `Paying`), `DisbandPartyAndLeave()` detiene las corrutinas de todos (`LeaveRestaurant()`) antes de `TryBeginPayment()`, por lo que el integrante interrumpido sale sin pagar. Se mantiene intacto conforme a la restricción de no alterar comportamiento económico/fórmulas.
4. **Si un integrante se va por paciencia, qué pasa con el resto y con la mesa.**
   - `Customers/CustomerController.cs:1644-1675` remueve su comanda, guarda excedentes en `DeliveryCounter.StoreUnclaimedDishesForRecipe`, aplica una penalización de reputación (`ModifyReputation`) y llama a `partyController.DisbandPartyAndLeave()`.
   - `Customers/CustomerPartyController.cs:314-335` (`DisbandPartyAndLeave`) marca `isDisbanding = true`, libera la reserva de la mesa (`ReleaseReservation` → `CancelPartyReservation`), limpia todas las órdenes pendientes del grupo, desocupa sillas y llama a `m.LeaveRestaurant()` en todos los integrantes activos.
   - Si algún plato ya fue servido (`dishesServedCount > 0` o slots ocupados), `ReleaseReservation()` (`Customers/CustomerPartyController.cs:294-303`) marca la mesa como `Dirty` (`needsCleaning = true`); si no se sirvió nada, queda `Available`.
5. **La mesa queda libre y sucia al irse todos.**
   - En finalización normal (`Customers/CustomerController.cs:1978-1985` → `Customers/CustomerPartyController.cs:270-303`), solo cuando todos los integrantes originales completan o salen (`completedSessions` / `Leaving`), `NotifyMemberFinishedEating` fija `hasFinishedEating = true`, ejecuta `ReleaseReservation()` (liberando `currentParty`, `isReserved` y todas las sillas, y llamando `targetTable.MarkDirty()`), y desparenta a los miembros para que ejecuten `LeaveRestaurantRoutine()`.
6. **Respeta el máximo de 2 clientes en niveles 1–2.**
   - `Managers/CustomerManager.cs:553-569` (`SpawnLimit`, `CanAdmitCustomers`) limita `SpawnLimit` a `Mathf.Min(2, maxSimultaneousCustomers)` cuando `CurrentLevel <= 2`, y exige `count <= SpawnLimit - ActiveCustomerCount`.
   - `Managers/CustomerManager.cs:424-447,640-646` impide admitir grupos de 3+ en niveles 1–2 y grupos de 2 si ya hay 1 cliente activo, haciendo fallback a cliente individual o esperando a que baje `ActiveCustomerCount`.
7. **Un grupo no queda atascado esperando una silla.**
   - `Customers/CustomerPartyController.cs:166-210` (`PartyLifecycleRoutine`) espera como máximo `0.2s + 4s` por una mesa completa y se disuelve si no hay disponibilidad o si `ReserveForParty` devuelve menos sillas que `PartySize`.
   - `Customers/CustomerController.cs:2920-3005` (`WalkToRoutine`) acota replanificaciones (`replans <= 3`) y atascos (`1.5s`) sin bucle infinito.

## Correcciones aplicadas (mínimas)

1. **`Customers/CustomerController.cs:1418-1438` (`PartySeatRoutine`)**: si `chair == null && assignedTable == null` o falla el desplazamiento (`!reached`) cuando `partyController == null` (por ejemplo si el controlador de grupo fue destruido externamente), ahora ejecuta `LeaveRestaurantRoutine()` en lugar de hacer `yield break` y dejar al comensal congelado en `WalkingToTable`.
2. **`Customers/CustomerPartyController.cs:179-192` (`PartyLifecycleRoutine`)**: se mueve la guarda `if (isDisbanding || hasFinishedEating) yield break;` antes de `if (eligibleTable == null)` para evitar que un grupo ya disuelto o finalizado durante la espera de 4 s vuelva a registrar logs y ejecutar `DisbandPartyAndLeave()`.

## Pruebas EditMode agregadas

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs` (`[Category("VDC_REV_GRUPOS")]`, 7 pruebas):
- `T1_GroupOnlySitsAtTableWithSufficientCapacity`
- `T2_EachMemberOrdersAndReceivesOwnDish`
- `T3_EachMemberCommitsPaymentOnce_WithoutDuplicateCharge`
- `T4_PatienceDisband_ReleasesTableAndMarksDirtyOnlyIfServed`
- `T5_AllMembersFinishEating_FreesChairsAndMarksTableDirty`
- `T6_Level1And2_CapsSimultaneousCustomersAtTwo`
- `T7_PartySeatRoutine_WithoutChairTableOrParty_DoesNotStall`
