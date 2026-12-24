# QA_RUTAS_CLIENTES — Auditoría de Movimiento de Clientes en `02_Restaurant`

**Fecha**: 2026-12-24
**Alcance**: `CustomerController`, `CustomerPartyController`, `GridPathfinding` (`Utilities`), `GridManager`, `Table` y `CustomerManager` (sin modificar velocidades, paciencia, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, fórmulas de economía ni escenas/arte).

---

## 1. Resultados de la Auditoría por Criterio

| # | Criterio Auditado | Estado | Hallazgo / Verificación |
|---|-------------------|--------|-------------------------|
| 1 | **Entrada y salida por umbral interior `Entrance_DoubleDoors (16, 15)`** | OK | `CustomerManager` define `entranceGridPos = (16, 15)` y `exitGridPos = (16, 15)` con migración automática en `Start()` desde coordenadas heredadas (`(0,15)`, `(0,0)`, `(16,20)`, `(16,16)`). `CustomerController.Setup` posiciona el spawn en `(16, 15)` y `WalkOut()` retorna a `exitGridPos = (16, 15)`. |
| 2 | **Llegada a silla sin empujones con otros clientes o ayudante** | **Bug corregido** | `CustomerController.IgnoreStaffCollisions` ignoraba colisiones con `PlayerController` y `WorkerManager.activeWorkers`, pero **no** con otros `CustomerController` activos. Al caminar con `Rigidbody2D` dinámico y `CircleCollider2D` físico (`isTrigger = false`), dos clientes que se cruzaban o un grupo que spawneaba en `(16, 15)` se empujaban y bloqueaban. Se extendió `IgnoreStaffCollisions` para ignorar también colisiones entre `CustomerController` activos (`_activeBubbleCustomers`). |
| 3 | **Grupos sentados juntos en mesa con capacidad suficiente (AGENTS.md 4.6)** | OK | `Table.Capacity` aplica la regla física de `AGENTS.md` §4.6 (`1x1 -> 2`, `2x2 -> 4`, `3x2 -> 6`, `4x2 -> 8`). `CustomerPartyController.FindBestTableForParty` selecciona la mesa disponible de menor capacidad que cumpla `CanAccommodateParty(partySize)` (o espera/se retira si no hay ninguna suficiente). |
| 4 | **Mover o vender mesa ocupada sin dejar clientes flotando** | **Bug corregido** | `BuildManager` ya bloquea mover/vender/almacenar mesas ocupadas mediante `Table.BlocksBuilding`. Sin embargo, si una mesa o silla era destruida, desactivada o marcada `RemovalPending` con clientes sentados, `CustomerController` (`OrderAndEatRoutine` / `WaitEatPayAndLeave`) no validaba `assignedTable` / `assignedChair` ni `Table.OnDestroy()` notificaba a los comensales, dejándolos flotando. Se agregó `IsAssignedSeatValid()`, `NotifySeatRemoved()`, `HandleSeatRemovedRoutine()` y notificación en `Table.OnDestroy()`. |
| 5 | **Sin ruta posible: salida de emergencia sin congelamiento** | OK | `WalkToRoutineCore` termina cuando `GridPathfinding.FindPath` retorna `null` o cuando `MovementStuckTracker` agota recálculo y `GiveUp` (o `replans > 3`). `CustomerLifecycleRoutine` libera reservas y ejecuta `LeaveRestaurantRoutine()`; `WalkOut()` intenta celdas adyacentes a la salida y ejecuta `FinishDeparture()` / `DespawnCustomer()` sin teletransporte ni bloqueo infinito. Se añadió `!departureStarted` en la espera de cierre de grupo en `WaitEatPayAndLeave`. |
| 6 | **Clientes nunca entran a la cocina ni al pasillo central** | **Bug corregido** | `GridPathfinding.FindPath` no filtraba por `ZoneType`, y la puerta interior hacia la cocina `(13, 6)` permanece transitable (`isWalkable = true`) para el jugador y el ayudante. Ante sillas cercanas al borde sur del comedor (ej. `(13, 7)`), `GetPerimeterWalkableNeighbors` y A* podían incluir `(13, 6)` o celdas de `ZoneType.Kitchen` / pasillo central (`y = 2..4`). Se agregó `cellFilter` opcional a `GridPathfinding.FindPath` y `CustomerController.IsCustomerNavigableCell` prohíbe `ZoneType.Kitchen` tanto en A* como en la validación paso a paso y salida adyacente. |

---

## 2. Archivos Modificados y Creados

- [GridPathfinding.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Utilities/GridPathfinding.cs): soporte opcional de `cellFilter` en `FindPath`, `FillNeighbors`, `GetPerimeterWalkableNeighbors` y `GetContiguousUnwalkablePerimeter` manteniendo compatibilidad binaria con la firma de 4 parámetros.
- [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs):
  - `IgnoreStaffCollisions`: ignora colisiones `Physics2D` entre clientes activos además de jugador y ayudantes.
  - `IsCustomerNavigableCell`: bloquea `ZoneType.Kitchen` en `WalkToRoutineCore` y `WalkToExitAdjacentRoutine`.
  - `IsAssignedSeatValid`, `NotifySeatRemoved`, `HandleSeatRemovedRoutine`: evacuación limpia sin quedar flotando si la mesa o silla deja de ser válida.
- [Table.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Table.cs): `OnDestroy()` notifica a `currentParty` o `currentCustomer` activos si la escena sigue cargada.
- [RutasClientesEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RutasClientesEditModeTests.cs): suite EditMode con `MockSaveManager`, limpieza previa de singletons con `DestroyImmediate`, `LogAssert.Expect` y `TearDown` en `try`/`finally`.

---

## 3. Verificación

- `python Reports/Dispatch/precompila.py` ejecutado tras los cambios finales.
