# QA_GRUPOS_MESAS — Auditoría de Grupos de Comensales y Capacidad de Mesas (`02_Restaurant`)

Fecha: 2026-12-24
Alcance: `CustomerPartyController.cs`, `CustomerManager.cs`, `CustomerController.cs`, `Table.cs`, `Chair.cs`.

---

## 1. Resumen de Revisión por Criterio

1. **Grupos asignados a mesas con menos sillas que integrantes** — **Sin bug**:
   - `Table.Capacity` acota la capacidad física por huella (`1x1 -> 2`, `2x2 -> 4`, `3x2 -> 6`, `4x2 -> 8`) y `Mathf.Min(furnitureData.maxDinersCapacity, footprintMax)`.
   - `Table.CanAccommodateParty(int partySize)` exige `partySize <= Capacity`, estado `Available` sin reservas ni suciedad, y `availableChairs >= partySize`.
   - `CustomerPartyController.FindBestTableForParty(int partySize)` filtra estrictamente por `CanAccommodateParty(partySize)` y selecciona la mesa compatible de menor capacidad.
   - `CustomerPartyController.PartyLifecycleRoutine()` verifica `assignedChairs.Count < PartySize` tras `ReserveForParty` y cancela la reserva si faltan sillas.

2. **Integrante del grupo sin silla queda de pie o bloqueado** — **Sin bug**:
   - `PartyLifecycleRoutine()` asigna `assignedChairs[i]` a cada `members[i]` únicamente cuando `assignedChairs.Count >= PartySize`.
   - Si no hay mesa elegible o `PartySeatRoutine` no logra alcanzar la silla (`!reached`), se invoca `DisbandPartyAndLeave()` para retirar al grupo completo.

3. **El grupo paga de más o de menos (cobro por comensal)** — **Sin bug**:
   - Cada integrante ejecuta su propio ciclo `OrderAndEatRoutine(isParty: true)` -> `WaitEatPayAndLeave(isParty: true)` -> `TryPayForMeal(isParty: true, out _)`.
   - El cobro es individual por plato pedido (`orderedDish.sellPrice`) + propina/bonos propios, protegido contra doble cobro por `TryBeginPayment()` (`paymentCommitted`).

4. **Integrante que se va enojado deja la mesa reservada para siempre** — **Sin bug**:
   - Al agotarse la paciencia en `WaitEatPayAndLeave(isParty: true)`, el integrante llama a `partyController.DisbandPartyAndLeave()`, que detiene la rutina del grupo, invoca `ReleaseReservation()` -> `targetTable.CancelPartyReservation(this)` (liberando `currentParty`, `isReserved`, `isOrderTakingReserved`, sillas `SetOccupied(false)` y marcando `Dirty` si ya hubo platos servidos o `Available` en caso contrario), y retira a todos los miembros.

5. **Tope de 2 clientes en niveles 1 y 2 contado mal con grupos** — **Sin bug**:
   - `CustomerManager.SpawnLimit` devuelve `Mathf.Min(2, maxSimultaneousCustomers)` cuando `CurrentLevel <= 2`.
   - `CustomerManager.CanAdmitCustomers(int count)` valida `count > SpawnLimit - ActiveCustomerCount`, contabilizando el tamaño completo del grupo (`partySize`) contra el cupo disponible.

6. **Sillas compartidas entre dos mesas** — **BUG CONFIRMADO Y CORREGIDO**:
   - **Bug A (`Table.RegisterChair`)**: No verificaba si `chair.attachedTable` ya apuntaba a otra mesa que aún conservaba la silla en `chairs`. Llamar `tableB.RegisterChair(chair)` agregaba la misma silla a `tableB.chairs` y sobreescribía `chair.attachedTable = tableB`, dejando la silla compartida en ambas listas (`tableA.chairs` y `tableB.chairs`).
   - **Bug B (`Table.AutoDetectAdjacentChairs`)**: Al iniciar la iteración sobre `this.chairs` precargadas o serializadas, asignaba incondicionalmente `seat.attachedTable = this` sin comprobar si `seat` ya pertenecía activamente a otra mesa (`seat.attachedTable != this && seat.attachedTable.chairs.Contains(seat)`), pudiendo apropiarse de una silla ya vinculada a otra mesa.

---

## 2. Archivos Cambiados

- [Table.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Table.cs)
  - `RegisterChair(Chair chair)`: rechaza registrar una silla que ya pertenece activamente a otra mesa (`chair.attachedTable != null && chair.attachedTable != this && chair.attachedTable.chairs.Contains(chair)`), removiéndola de `chairs` si existiera como referencia obsoleta y retornando `false`; limpia `chair.attachedTable` solo si la referencia previa ya no está registrada en la otra mesa.
  - `AutoDetectAdjacentChairs(Chair excludeChair = null)`: depura de `chairs` cualquier asiento que ya pertenezca activamente a otra mesa antes de re-orientar los asientos propios.
- [GruposMesasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/GruposMesasEditModeTests.cs)
  - Nueva suite de pruebas EditMode con `MockSaveManager` (sin escritura en disco real ni llamadas a `Awake` con `DontDestroyOnLoad`), limpieza de singletons con `DestroyImmediate` y `TearDown` con `try/finally`.

---

## 3. Pruebas Agregadas (`GruposMesasEditModeTests.cs`)

1. `TableCapacity_MatchesFootprintRules`: valida capacidad máxima 1x1 (2), 2x2 (4), 3x2 (6), 4x2 (8) y tope por huella.
2. `FindBestTableForParty_DoesNotAssignTableWithFewerChairsThanMembers`: valida que grupos de 3+ no se asignen a mesas de 2 sillas y se elija la mesa compatible más pequeña.
3. `DisbandPartyAndLeave_ReleasesTableAndChairs_WhenMemberLeavesAngry`: valida liberación de mesa y sillas al disolver un grupo reservado.
4. `CustomerManager_SpawnLimit_CapsAtTwoInLevels1And2_WithGroups`: valida vía reflexión que `SpawnLimit` y `CanAdmitCustomers` respetan el tope de 2 clientes en niveles 1 y 2 incluyendo grupos.
5. `RegisterChair_And_AutoDetectAdjacentChairs_NeverShareChairBetweenTwoTables`: valida que una silla vinculada a `tableA` no pueda registrarse ni quedar compartida en `tableB`.
6. `AutoDetectAdjacentChairs_StopsAtCapacity`: valida que `AutoDetectAdjacentChairs` se detenga al alcanzar `Capacity`.

> **Nota de ejecución**: Por restricción explícita de la tarea (prohibido ejecutar Unity y comandos de terminal), las pruebas no fueron ejecutadas en esta sesión y quedan listas para correr en Unity Test Runner (EditMode).
