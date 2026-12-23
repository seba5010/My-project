# QA_AYUDANTE_TAREAS — Tareas del ayudante durante el servicio

- **Proyecto**: Villa del Chef (`D:\escritorio\juego creado\My project`)
- **Fecha**: 2026-12-23
- **Alcance**: comportamiento del ayudante contratado durante el servicio en `WorkerController` y `KitchenActor`.
- **Ejecución de Unity**: `NOT_RUN` (prohibición explícita de la sesión; Claude ejecutará las pruebas después).
- **Archivos de producción**: **ninguno editado** (no se encontró un bug real y reproducible dentro del alcance).
- **Pruebas agregadas**: `Assets/_Projet/Scripts/Core/Editor/QaAyudanteTareasEditModeTests.cs` (+ `.meta`), 12 pruebas EditMode con `[Category("L4_12_QA_AYUDANTE_TAREAS")]`.

---

## 1. Resultado del checklist

| # | Requisito | Resultado |
| :--- | :--- | :--- |
| 1 | Toma pedidos, lleva platos del mostrador a la mesa correcta y limpia mesas sucias sin quedarse pegado | ✅ Cumple por código |
| 2 | `ReleaseReservations` limpia `isCleaningReserved` e `isOrderTakingReserved` y llama `KitchenActor.CancelTask` (R19) | ✅ Cumple por código |
| 3 | Si el cliente se va mientras el ayudante lleva su plato, el plato no se pierde ni queda reservado para siempre | ✅ Cumple por código |
| 4 | No camina por encima de muebles ni se queda atascado en el corredor de la cocina | ✅ Cumple por código |
| 5 | Al pausar o cerrar el local se detiene sin dejar reservas | ✅ Cumple por código |

No se modificó ningún archivo de producción: cada punto se verificó en el código actual y no se encontró un defecto real que corregir con un cambio mínimo. Los límites conocidos que sí se observaron quedan documentados en la sección 4.

---

## 2. Verificación detallada

### 2.1 Toma de pedidos (`WorkerController`)

- `FindTableNeedingOrderTaking` (líneas ~1442-1485) exige mesa activa, sin reservas de limpieza/orden, sin foco del jugador, `HasPendingOrderToTake` y un comensal activo asignado a la mesa.
- `TryReserveOrderTaking` (~1487-1500) solo reserva si `IsAvailableForKitchenCommand` (Idle, sin tarea, sin plato, sin control de cocina), marca `isOrderTakingReserved` y guarda la mesa/comensal objetivo.
- `TakeOrderTaskRoutine` (~1502-1526) camina con `WalkToTarget` revalidando `CanTakeOrder` en cada paso; tras la espera vuelve a validar antes de `ConfirmOrderTaken`; después libera la reserva y regresa a su puesto.
- Si la mesa o el comensal desaparecen a mitad de camino, `WalkToTarget` termina y la limpieza final de `RunTaskRoutine` invoca `ReleaseReservations` (R19).

### 2.2 Entrega de platos del mostrador a la mesa correcta (`WorkerController`)

- `FindMatchingOrderAndDish` (~1046-1096) empareja mesa + comanda + plato: la comanda debe ser accionable (`WorkerOrderPriority.IsActionable`), el cliente de la comanda debe seguir asignado a esa mesa con la misma receta (`MatchesCustomer`) y el plato debe existir en el mostrador y no estar reservado.
- `DeliveryTaskRoutine` (~1114-1198) reserva plato y comanda, camina al mostrador y vuelve a validar mesa, cliente, receta, reserva, presencia del plato y vigencia antes de retirarlo (`TakeReservedDish`); al llegar a la mesa entrega **solo al comensal original** (`customer.ReceiveDishFrom`) y marca la comanda servida (`FulfillDinerOrder`).

### 2.3 Limpieza de mesas sucias (`WorkerController`)

- `FindDirtyTable` (~1098-1112) solo ofrece mesas `Dirty`/`needsCleaning` sin `isCleaningReserved`; `CheckForWork` fija la reserva antes de lanzar la tarea y la revierte si el arranque es rechazado.
- `CleaningTaskRoutine` (~1358-1394) revalida reserva y estado al llegar, ejecuta `StartCleaning`, espera `cleanDuration` y solo ejecuta `FinishCleaning` si la misma mesa sigue reservada y en `Cleaning`; siempre libera la reserva y vuelve a Idle.

### 2.4 R19: `ReleaseReservations` (`WorkerController` + `KitchenActor`)

- `ReleaseReservations` (~213-283) detiene y dispone la tarea activa antes de limpiar (evita doble liberación), libera plato reservado y comanda de entrega, y `ReleaseTableReservation` (~285-295) limpia **ambas** flags `isCleaningReserved` e `isOrderTakingReserved` (restaurando `Dirty` si la mesa estaba en `Cleaning`).
- Si el `KitchenActor` está ocupado, bajo control de cocina o con plato, se llama `CancelTask()`; `KitchenActor.CancelTask` (~673-685) detiene la corrutina y ejecuta `FinishTask`, que libera estación/electrodoméstico, plaza reservada del mostrador, reservas de servicio (`isDeliveryReserved`, `isReserved`) y devuelve el plato a un destino seguro.
- También se ejecuta desde `OnDisable` y `OnDestroy` (~203-211), por lo que despedir, recargar la escena o cerrar el local no deja reservas colgando.

### 2.5 Cliente que se va mientras el ayudante lleva su plato

- En la caminata a la mesa, `OrderValid` exige que la comanda siga pendiente, reservada y con el cliente en `WaitingForFood`; cuando el comensal abandona (o la mesa se libera) la caminata se detiene.
- Rama `!reachedTable` (~1155-1161): libera `isDeliveryReserved`, anula la referencia y ejecuta `ReturnDishRoutine`.
- Rama con `carryingDish != null` tras un rechazo del cliente (~1183-1193): libera la comanda e intenta conservar el plato en frío (`TryPreserveCarriedDish`); si no, lo devuelve al mostrador (`ReturnDishRoutine`).
- `ReturnDishRoutine` (~1200-1249) revalida el mostrador tras caminar, reintenta 3 veces y al final usa el búfer de desborde; el `finally` de `ReleaseReservations` vuelve a depositar, conservar o reembolsar el plato como último recurso.
- En el canal de cocina, `KitchenActor.ReleaseServingReservations` (~343-372) detecta la comanda abandonada **antes** de limpiar banderas y recupera el plato huérfano (frío o mostrador).

### 2.6 Navegación: muebles y corredor de cocina

- `WalkToRoutine` (~1559-1687) calcula la ruta con `GridPathfinding.FindPath` y valida `GridManager.IsWalkable` antes de cada celda y en cada paso físico: nunca avanza sobre una casilla ocupada por un mueble.
- Si el destino se bloquea o el trazado cambia, replanifica hasta 3 veces; detecta estancamiento por colisión (oscilación sin acercarse) y aborta de forma segura con `onComplete(false)` sin teletransportar.
- `GridPathfinding.FindPath` busca el perímetro transitable de muebles multicelda; un mueble encerrado devuelve `null` (el ayudante aborta en vez de atravesarlo).
- El corredor central de cocina (filas `y = 2..4`, R15) es transitable por diseño; el ayudante no coloca muebles y su ruta lo respeta.

### 2.7 Pausa y cierre del local

- `TickWork` (~429-438) recibe `Time.deltaTime`: en pausa (`Time.timeScale = 0`) el delta es 0 y retorna sin consumir el temporizador ni iniciar otra tarea; las reservas de la tarea en curso se mantienen para reanudar.
- Los movimientos usan `WaitForFixedUpdate`/`WaitForSeconds`, que se congelan con la pausa (`PauseMenuUI` solo fija `Time.timeScale = 0`).
- Cerrar el local (`CloseRestaurant`) solo deja de admitir clientes: los comensales actuales terminan su ciclo. El ayudante completa sus tareas y las libera normalmente; al desactivarse/destruirse (volver al menú, recargar) `OnDisable`/`OnDestroy` ejecutan `ReleaseReservations`.

---

## 3. Pruebas EditMode agregadas

`Assets/_Projet/Scripts/Core/Editor/QaAyudanteTareasEditModeTests.cs` (categoría `L4_12_QA_AYUDANTE_TAREAS`):

1. `OrderTakingTask_TakesOrderAndReleasesTableReservation` — el ayudante toma la comanda, deja al cliente en `WaitingForFood`, registra el pedido y libera la reserva.
2. `DeliveryTask_DeliversReservedDishToCorrectTable` — entrega el plato reservado a su comensal/mesa y **no** toca otro pedido pendiente de otra mesa.
3. `CleaningTask_CleansDirtyTableAndReturnsToIdle` — limpia la mesa sucia y la deja `Available` sin flags colgando.
4. `ReleaseReservations_ClearsBothTableFlagsAndRestoresDirtyState` — R19: limpia `isCleaningReserved`/`isOrderTakingReserved` y restaura `Dirty` desde `Cleaning`.
5. `ReleaseReservations_CancelsKitchenActorAndReleasesServingReservation` — R19: cancela `KitchenActor` y libera `isDeliveryReserved`/`isReserved` del servicio.
6. `ReleaseReservations_ReleasesKitchenSlotReservedByActor` — R19: libera la plaza reservada en el mostrador.
7. `ReleaseReservations_WhenCustomerLeftWhileCarrying_ReturnsDishToCounter` — cliente ido: el plato vuelve al mostrador y la comanda queda libre.
8. `ReleaseReservations_WithFullCounter_KeepsDishInOverflowInsteadOfLosingIt` — mostrador lleno: el plato se conserva en el búfer de desborde.
9. `DeliveryTask_AbortedAfterPickup_ReturnsDishAndReleasesOrder` — entrega abortada tras recoger el plato (mesa inalcanzable): el plato vuelve, sin reservas y sin teletransporte.
10. `Navigation_RoutesAroundFurnitureAndNeverCrossesBlockedCells` — la ruta rodea muebles y nunca pisa casillas no transitables.
11. `Navigation_EnclosedFurnitureHasNoPath` — un mueble encerrado no tiene ruta.
12. `PausedTick_KeepsReservationAndDoesNotStartAnotherTask` — la pausa no consume el temporizador ni suelta reservas, y un ciclo normal no inicia una segunda tarea.

Las pruebas usan API pública (`RunTaskRoutine`, `ReturnDishRoutine`, `ReleaseReservations`, `TryReserveOrderTaking`, `IsAvailableForKitchenCommand`, `RegisterWithGrid`, `GridPathfinding.FindPath`) y conducen las corrutinas privadas de tarea con `RunTaskRoutine` (misma convención que `WorkerLifecycleEditModeTests`); no llaman miembros `internal`.

Ejecución: Unity → Window → General → Test Runner → EditMode → filtrar por `L4_12_QA_AYUDANTE_TAREAS` (regresión recomendada: `WorkerLifecycleEditModeTests`, `WorkerTaskSafetyEditModeTests`, `WorkerTaskRoutineEditModeTests`, `QaAyudanteEditModeTests`, `QaAyudanteContratacionEditModeTests`).

---

## 4. Hallazgos investigados y límites conocidos (no corregidos)

Ninguno de los siguientes es un defecto confirmado; se documentan para no reinterpretarlos como bugs en una futura revisión:

1. **Reintento de objetivos inalcanzables**: si una mesa sucia o un pedido quedan permanentemente inaccesibles por muebles, el ayudante reserva, falla la ruta, libera y vuelve a intentar en el siguiente ciclo. No se cuelga (cada intento termina y libera reservas), pero podría retrasar tareas de menor prioridad mientras el objetivo siga inalcanzable. Filtrar por accesibilidad en la selección cambiaría comportamiento sin poder validarlo en Unity; queda como decisión de diseño.
2. **Custodia doble con mostrador ausente**: si `KitchenActor` conserva un plato y el ayudante ya lleva otro, `FinishTask` no puede devolver el del actor cuando no hay mostrador; el plato sigue custodiado (no se pierde) y se recupera al reincorporarse el mostrador. Caso límite fuera del flujo normal (el mostrador es objeto central de la escena).

---

## 5. Pendientes / fuera de alcance

- No se pudo ejecutar Unity ni los tests en esta sesión (instrucción del usuario); la validación es estática y las pruebas quedan pendientes de ejecución.
- No se tocaron `Table.cs`, `DayStatsTracker`, la UI del resumen diario, `OrderBoard`, `CustomerManager`, `CharacterSO`, `QuestManager` ni `SaveData`.
- Sin operaciones git (commit/push/reset/checkout/clean/stash/add) ni cambios en arte o escenas.
