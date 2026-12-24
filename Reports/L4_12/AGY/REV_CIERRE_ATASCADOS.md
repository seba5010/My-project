# REV_CIERRE_ATASCADOS

Revisión crítica del cierre por watchdog descrito en `Reports/L4_12/AGY/CIERRE_SIN_CLIENTES_ATASCADOS.md`.

## Alcance

- Revisado en código:
  - `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs`
  - `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` (solo lectura; no editable por tarea)
  - `Assets/_Projet/Scripts/UI/OrderBoardService.cs` (solo lectura)
  - `Assets/_Projet/Scripts/Managers/WorkerManager.cs` / `Workers/WorkerController.cs` (solo lectura de reserva)
  - `Assets/_Projet/Scripts/Core/Editor/CierreClientesAtascadosEditModeTests.cs`
- No ejecuté Unity ni pruebas EditMode (instrucción del usuario).
- No pude ejecutar `git diff` CLI porque este runtime no expone shell; la revisión se hizo contra el código actual y el reporte de Codex.
- No se tocaron arte, escenas, SaveData, fórmulas de precios/tiempos ni QuestSO.

## Hallazgos verificados (sin bug / falso positivo)

- **Doble cobro:** protegido. `TryBeginPayment()` usa `paymentCommitted` y retorna `false` si ya se cobró (`CustomerController.cs`, ~2286). `RequestClosingExit()` solo intenta cobro en `Eating` o `Paying` y no repite si ya estaba comprometido.
- **Paga sin haber comido:** no confirmado para clientes en espera/entrada/pedido. El cierre solo cobra en estados `Eating` o `Paying`; los estados previos (`Entering/FindingTable/WalkingToTable/DecidingOrder/WaitingForOrderTaking/WaitingForFood`) no entran en la rama de cobro.
- **Penalización de impaciencia por cierre:** no se aplica en la ruta de cierre. La penalización de reputación y `TriggerCustomerServed(false)` están en la rama de timeout de `WaitEatPayAndLeave()`; `RequestClosingExit()` detiene corrutinas y libera/saca al cliente sin ejecutar esa rama.
- **Watchdog solo en Closing / reabrir reinicia:** `TickClosing()` retorna si `State != Closing`. `SetOperatingPhase()` resetea `closingElapsed` y `exitsRequested` en cualquier cambio de fase, por lo que al reabrir se reinicia. Repetir cierre en `Closing` solo llama `CompleteCloseIfEmpty()`.
- **Pausa / tiempo real:** el watchdog usa `Time.deltaTime` desde `LateUpdate()`. Con pausa (`timeScale = 0`) no acumula. La primera fase convierte a minutos de juego con `realSecondsPerGameMinute`; la fase de gracia usa segundos de simulación (`exitGraceSeconds`). No usa tiempo real no escalado.
- **Reservas de ayudante:** el watchdog llama `WorkerManager.ReleaseAllWorkerReservations()` antes de solicitar salidas; `WorkerController.ReleaseReservations()` limpia delivery reservado, flags de limpieza/toma de orden y cancela tarea de `KitchenActor` (verificado por lectura).
- **Comandas huérfanas:** `RequestClosingExit()` llama `OrderBoardService.CancelForClosing()`. Además `OrderBoardService` escucha `OnCustomerLeft`; el pase de fuerza usa `FinishDeparture()` que dispara `TriggerCustomerLeft`, por lo que la limpieza del tablero queda cubierta incluso en force.
- **Mesas/sillas:** la ruta de cierre libera comida/asiento con `ReleaseSeatAndMeal()` y, para cliente solo no comido, usa `CancelCustomerReservation()` (libera silla/estado). Para comido marca mesa sucia por flujo normal de mesa.
- **Pase forzado:** `FinishDeparture()` es más agresivo (despawnea), pero solo se ejecuta tras el pase de gracia que ya pidió salida; además `OnReturnToPool/OnCustomerLeft` cubren limpieza base. No encontré evidencia de doble cobro por este pase.

## Bug confirmado y corregido

### 1) Grupo podía ser re-asentado después de iniciar cierre

- **Archivo:** `Assets/_Projet/Scripts/Customers/CustomerController.cs` (`RequestClosingExit`).
- **Problema confirmado:** al cerrar, cada miembro detenía sus corrutinas y comenzaba a salir, pero no se detenía la corrutina del `CustomerPartyController` (`PartyLifecycleRoutine`). Esa rutina puede estar esperando (`0.2s` / reintento `4s`) y luego reservar mesa y llamar `AssignPartySeat()`, lo que reactivaría miembros que ya estaban en salida/cierre. Riesgo real para grupos en espera de mesa o durante la ventana previa a asignación.
- **Corrección mínima:** si el cliente pertenece a un grupo y no está ya en salida caminando, se detienen las corrutinas del `partyController` antes de pagar/liberar/sacar al miembro. No se cambia firma pública.
- **Por qué es seguro:** la reserva/asignación de asientos del grupo ocurre dentro de la corrutina del party; detenerla evita reasignación tardía. La liberación de reserva/cleanup del grupo sigue ocurriendo cuando los miembros notifican finalización (`NotifyMemberFinishedEating` / `ReleaseReservation`) durante la salida forzada.

## Pendientes / no concluyentes

- **Cobertura de grupos en test:** `CierreClientesAtascadosEditModeTests.cs` cubre cliente solo (espera, comanda/mesa/silla, cobro Eating/Paying, no doble cobro, reapertura). No hay caso de `CustomerPartyController` (grupo esperando mesa / grupo parcialmente comiendo). No agregué test de grupo para evitar montaje frágil en EditMode sin poder ejecutar Unity; queda pendiente validar en Unity con un caso de grupo.
- **OrderBoardService no editable por alcance:** revisado solo para confirmar limpieza; no requirió cambio.
- **Verificación runtime:** faltó correr EditMode/PlayMode en Unity por restricción explícita.

## Resultado

- Cambio de código: 1 bug confirmado corregido (grupo/reasignación tardía durante cierre).
- Sin cambios en SaveData, fórmulas, arte, escenas o QuestSO.
- Recomendación: ejecutar en Unity la suite `CIERRE_SIN_CLIENTES_ATASCADOS` y una prueba manual de cierre con grupo esperando mesa + grupo comiendo.