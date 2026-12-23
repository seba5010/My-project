# QA_AYUDANTE — Ayudante de restaurante (L4_12)

## Alcance
- Revisado (solo lectura/validación): `Assets/_Projet/Scripts/Workers/WorkerController.cs`, `WorkerManager.cs` (Managers), `WorkerSupplyMonitor.cs`, `WorkerProductionPlanner.cs`, `WorkerPolicySO.cs`, `WorkerOrderPriority.cs`, `WorkerBlockReason.cs`, `HelperIntroDialogUI.cs` (UI), `Table.cs` (flags/reservas), `KitchenActor.cs` (CancelTask/IsBusy), pruebas existentes relacionadas (`WorkerLifecycleEditModeTests.cs`, `WorkerManagerDummyAndBlockReasonTests.cs`).
- Editado (únicos archivos): `Assets/_Projet/Scripts/Workers/WorkerController.cs` y `Assets/_Projet/Scripts/Core/Editor/QaAyudanteEditModeTests.cs` (nueva).
- No se ejecutó Unity. No se tocaron escenas, arte, SaveData, Customers/, Cooking/ (fuera de lectura), MusicTasteTipPolicy ni radio.

## Hallazgos verificados

### 1) Solo personaje del elenco y nunca dummy / sin contratación no hay NPC en cocina (AGENTS 4.5)
- **WorkerManager**: `SpawnWorker` rechaza WorkerSO que no corresponda al ayudante contratado (`worker_{helper.characterID}`) y reconcilia con el save; no instancia dummies. `ReconcileHelper`/`ApplyHelper` eliminan workers activos cuando no hay helper válido (`ResolveHelper()` null) y solo crean el worker del Friend contratado (`characterID` de elenco). `ApplyHelper` (QA) solo acepta helper que coincide con el contrato del save actual.
- **HelperIntroDialogUI**: `GetEligibleHelperFriends()` filtra por `selectableAsHelper`, excluye protagonista y exige outfit de chef completo. `ResolveStrangerCandidate()` solo devuelve Friends elegibles no visitando. `TryHireHelper` valida candidato, outfit, no protagonista, no comensal visitando y flag `allowReplace`; guarda `selectedHelperCharacterID` y reconcilia. `RejectStrangerOffer()` marca intro pospuesto y **no** instancia NPC.
- **Fuera de alcance (ya cubierto)**: `RestaurantBootstrap.DisableRestaurantSceneDummyWorkers()` desactiva dummies de escena (`Worker_Tomas`/`Worker_Helper` no gestionado) — cubierto por `WorkerManagerDummyAndBlockReasonTests`.
- **Resultado**: sin bug claro dentro de Workers/contratación revisada. No se cambió lógica de contratación.

### 2) ReleaseReservations limpia flags y cancela KitchenActor (R19)
- `WorkerController.ReleaseReservations()` ya limpiaba `currentlyReservedDish`, `currentlyReservedDinerOrder`, `currentlyReservedTable` (vía `ReleaseTableReservation()`), ponía `isCleaningReserved=false`, `isOrderTakingReserved=false` y, si estaba en limpieza, restauraba `TableState.Dirty`. También llamaba `GetComponent<KitchenActor>()?.CancelTask()` y devolvía plato cargado de forma segura.
- **Resultado**: cumple R19. No se modificó este comportamiento; se añadió prueba pública que lo cubre.

### 3) Sin atasco si mesa/cliente desaparece a mitad de tarea
- Toma de orden: `WalkToTarget` valida objetivo vivo/activo/posición y condición (`CanTakeOrder`). `CanTakeOrder` exige mesa/cliente activos, asignación correcta, reserva de orden y estado `WaitingForOrderTaking`. Tras espera de 0.8s vuelve a validar antes de confirmar. `RunTaskRoutine` ejecuta `finally` y dispara liberación de reservas aunque la corrutina termine por yield break/cancelación normal.
- Limpieza: `WalkToTarget` valida reserva/dirty; tras caminar revalida; durante espera solo termina limpieza si la misma mesa sigue reservada en `Cleaning`; siempre libera reserva y vuelve a idle.
- Entrega: `OrderValid()` exige mesa activa, pedido válido, cliente coincidente, plato reservado/cocinado/no expirado y receta correcta. Si falla tras recoger, libera reserva de comensal y devuelve/conserva plato (`ReturnDishRoutine` / preservación / reembolso fallback en `ReleaseReservations`).
- **Resultado**: no se encontró atasco claro reproducible por código en estos flujos. Las pruebas existentes cubren desaparición de mesa/cliente/grid, cancelación de limpieza y entrega invalidada.

### 4) No tomar dos tareas a la vez
- `TickWork` solo actúa cuando no hay `kitchenControlled`, no hay `activeTaskRoutine` y no hay plato cargado; si hay plato cargado inicia rutina de devolución.
- `CheckForWork` retorna al iniciar/encargar una tarea (entrega, recoger estación/electrodoméstico, toma de orden, limpieza, cocinar, producción autónoma).
- `TryReserveOrderTaking` solo reserva si `IsAvailableForKitchenCommand` (Idle, sin tarea activa, sin plato, sin control de cocina).
- **Bug defensivo corregido**: `StartTask` podía sobrescribir `activeTaskRoutine` sin proteger identidad del callback; una rutina vieja completada tarde podía limpiar reservas/estado de una tarea nueva. Se hizo mínimo y seguro: guard si ya hay tarea activa (`null`/busy), callback identity-safe (`solo limpia si activeTaskRoutine == routine`) y retorno `bool` para no filtrar reservas si el arranque es rechazado.

### 5) Pasillo central libre (R15)
- El ayudante no coloca muebles/estaciones; usa pathfinding por grilla (`GridPathfinding.FindPath`) y valida walkability por paso (`GridManager.IsWalkable`). `idleGridPos` se valida a cocina (`8..23, 1..6`); fila 4 es corredor transitable por diseño (R15 prohíbe colocar objetos, no transitar). No se detectó código que bloquee el corredor.
- **Resultado**: sin cambio.

### 6) Recarga de partida: contratado y sin reservas colgando
- `WorkerManager.OnLoadGame` obtiene el helper activo del save cargado, llama `ReleaseReservations()` y luego `ReconcileHelper(data)`. `ReconcileHelper`/`ApplyHelper` deduplica referencias, reemplaza worker inválido/deshabilitado, aplica outfit/política guardada y despacha `OnWorkersChanged` solo al crear. `OnSaveGame` sincroniza `workerBlockReasons` por `workerID`.
- **Resultado**: comportamiento esperado por código y cubierto por pruebas existentes.

## Corrección aplicada (mínima)
- `Assets/_Projet/Scripts/Workers/WorkerController.cs`
  - `StartTask` ahora es defensivo: rechaza tarea nula o doble arranque, usa callback con identidad de rutina y devuelve `bool`.
  - Sitios de arranque (entrega, toma de orden, limpieza) revierten reserva local si `StartTask` no puede iniciar (camino defensivo; no debería ocurrir por el guard de `TickWork`).

## Prueba nueva
- `Assets/_Projet/Scripts/Core/Editor/QaAyudanteEditModeTests.cs`
  - Cubre con API pública: liberación de reserva de toma de orden + retorno a Idle; `ReleaseReservations` cancela control KitchenActor y deja disponible; `CancelOrderTakingIfTargeting` libera al atender jugador; rechazo de reserva por mesa/cliente inválido; no doble reserva del mismo pedido; `SyncWorkerBlockReasonsToSave` persiste motivo y limpia stale.

## Pendientes / fuera de alcance
- No se pudo ejecutar EditMode tests en Unity en este entorno (instrucción del usuario). Validación por inspección de código + coherencia con pruebas existentes.
- No se tocaron `Table`, `KitchenActor`, `CustomerController`, `RestaurantBootstrap`, escenas ni bootstrap; si apareciera un caso externo (objeto de escena no registrado en `WorkerManager.activeWorkers` fuera de los nombres ya cubiertos), queda fuera de Workers.
- No se modificaron firmas públicas usadas por tests/editor fuera de Workers (solo cambio de retorno `private void StartTask` -> `private bool StartTask` en WorkerController; sin referencias externas).
