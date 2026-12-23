# QA_AYUDANTE_CONTRATACION — Contratar, cambiar y despedir al ayudante

- **Proyecto**: Villa del Chef (`D:\escritorio\juego creado\My project`)
- **Fecha**: 2026-12-23
- **Alcance**: flujo de contratación (`HelperIntroDialogUI.TryHireHelper`), relevo y despido (`StaffMenuUI` / pantalla PERSONAL), ciclo de vida del NPC (`WorkerManager`) y liberación de reservas del ayudante (`WorkerController.ReleaseReservations`).
- **Ejecución de Unity**: `NOT_RUN` (prohibición explícita de la sesión; Claude ejecutará las pruebas después).
- **Archivos de producción editados**: ninguno. No fue necesario corregir bugs claros en `WorkerManager.cs`, `WorkerController.cs` ni `StaffMenuUI.cs`.
- **Pruebas agregadas**: `Assets/_Projet/Scripts/Core/Editor/QaAyudanteContratacionEditModeTests.cs` (+ `.meta`), 7 pruebas EditMode con `[Category("L4_12_QA_AYUDANTE_CONTRATACION")]`.

---

## 1. Reglas del proyecto verificadas

| Regla | Resultado | Evidencia (método actual) |
| :--- | :--- | :--- |
| El ayudante siempre es un Friend del elenco, nunca un dummy | ✅ Cumple | `HelperIntroDialogUI.GetEligibleHelperFriends()` solo carga `Resources/Characters`; `WorkerManager.SpawnWorker` rechaza un `WorkerSO` que no acredite `worker_{helper.characterID}`; `ApplyHelper` crea el NPC únicamente desde `SaveData.ResolveHelper()`. `RestaurantBootstrap.DisableRestaurantSceneDummyWorkers()` desactiva `Worker_Tomas`/`Worker_Helper` no gestionados. |
| Sin ayudante contratado no aparece ningún NPC en la cocina | ✅ Cumple | `WorkerManager.ReconcileHelper(null)` despacha todos los workers; la escena `02_Restaurant` tiene `activeWorkers: []` y `Worker_Tomas` inactivo; `RestaurantBootstrap` no instancia dummies. |
| El jugador y el ayudante activo no aparecen como clientes | ✅ Cumple | `CustomerManager.GetExcludedDinerIdentities()` agrega protagonista y `save.ResolveHelper()` (por `characterID` y nombre de asset); `GetEligibleFriends()` y `RestoreDinersAtTables()` aplican la exclusión. |
| Si se cambia de ayudante, el anterior vuelve al pool de clientes | ✅ Cumple | La exclusión es dinámica (se recalcula por llegada); el relevo despacha al anterior y crea uno nuevo con ID propio (`WorkerManager.ApplyHelper`). |
| Contratar sin oro suficiente | ⚠️ N/A por decisión pendiente | Ver sección 3. |
| Despedir con un plato en la mano libera el plato | ✅ Cumple | `WorkerManager.DespawnWorker` llama `WorkerController.ReleaseReservations()` **antes** de desactivar/destruir; el plato vuelve al mostrador (`DeliveryCounter.AddDish` → `ForceAddOverflowDish` si está lleno) o se reembolsa sin mostrador. |
| Despedir con una tarea reservada libera las reservas | ✅ Cumple | `ReleaseReservations()` detiene/dispone la tarea, libera plato reservado, orden de entrega, `isCleaningReserved`/`isOrderTakingReserved` (restaura `Dirty` si la mesa estaba `Cleaning`) y cancela `KitchenActor.CancelTask()`. |
| Guardar y cargar con ayudante | ✅ Cumple | `WorkerManager.Start` reconcilia la partida al arrancar y se suscribe a `OnLoadGame`/`OnSaveGame`; `OnLoadGame` libera reservas de la sesión anterior y reconcilia al mismo worker (sin duplicar). `SaveData.ResolveHelper()` valida elegibilidad, uniforme y que no sea el protagonista. |

## 2. Casos revisados en detalle

### 2.1 Contratar (StaffMenuUI → `HelperIntroDialogUI.TryHireHelper`)
- `StaffMenuUI.OnConfirmSelectionClicked()` valida protagonista, `selectableAsHelper`, uniforme completo y que el amigo no sea comensal activo antes de llamar a `TryHireHelper`.
- `TryHireHelper` vuelve a validar todo lo anterior (defensa en profundidad), escribe `selectedHelperCharacterID`, `helperChefOutfit`, `helperHistory`, reconcilia con `WorkerManager` y guarda.
- Con `allowReplace: false` (invitación del primer ayudante) no puede reemplazar un ayudante existente; el relevo explícito desde PERSONAL usa `allowReplace: true`.
- **Sin oro suficiente**: no hay ninguna consulta ni descuento de monedas en este flujo.

### 2.2 Cambiar
- `WorkerManager.ApplyHelper` compara `worker_{characterID}`: si el ID coincide reutiliza el worker (solo actualiza uniforme/política); si no, `DespawnWorker(anterior)` libera reservas y devuelve el plato, y se crea un worker nuevo con `workerData` propio (ID y nombre del nuevo Friend).
- El anterior deja de estar excluido del pool de comensales de inmediato.

### 2.3 Despedir
- `StaffMenuUI.OnDismissHelperClicked()` limpia `selectedHelperCharacterID`, reconcilia (despacha al NPC) y guarda.
- El despido llega a `WorkerController.ReleaseReservations()` antes de `SetActive(false)`/`Destroy`, por lo que la devolución del plato ocurre con el objeto aún activo.

### 2.4 Guardar / cargar
- `WorkerManager.OnLoadGame` libera reservas del ayudante activo y reconcilia con la partida cargada (mismo worker si el Friend coincide, reemplazo si cambió, retiro si la partida no tiene ayudante).
- `ResolveHelper()` devuelve null para IDs inválidos o para el protagonista: no se instancia nada y el filtro de clientes tampoco excluye a ese personaje.

## 3. Hallazgos

### 3.1 Sin bug claro en el flujo revisado
Tras verificar cada caso contra el código actual, no encontré un defecto claro y accionable en `WorkerManager`, `WorkerController` ni `StaffMenuUI` que deba corregirse en esta tarea. Los problemas antiguos de `AUDIT_AYUDANTE.md` que tocaban este flujo ya están resueltos en el árbol actual (relevo con ID propio, deduplicación de `activeWorkers`, reconciliación en carga, dummy de escena desactivado, invitación protegida).

### 3.2 Contratación sin cargo de oro (decisión pendiente, no se cambia)
- `WorkerSO.hireCost` se calibra a 29.300 CLP (`ChileEconomyPrices.cs`), pero ningún flujo lo descuenta; `TryHireHelper` no consulta `EconomyManager`.
- Es una decisión de producto abierta registrada en `Reports/L4_12/PENDIENTES_LANZAMIENTO.md` («Decidir si el primer ayudante es gratis»). Cobrarlo cambiaría la economía y el flujo del primer ayudante del tutorial, algo expresamente fuera de «cambios mínimos y seguros» y de la prohibición de alterar precios.
- **Estado del caso “contratar sin oro suficiente”**: hoy no puede fallar ni dejar saldo negativo porque no se cobra nada. Queda pendiente de decisión del dueño.

### 3.3 Pendientes fuera de alcance (no se tocaron)
- **H21**: `OrderBoardUI.GetStateText` sigue mostrando “Desconocido” para `WalkingToTakeOrder` y `TakingOrder` (archivo fuera del alcance permitido).
- **H12 (latente)**: reactivar el `GameObject` del ayudante sin pasar por `ApplyHelper` no reinicia sus corrutinas; el flujo de contratación/relevo/despido siempre pasa por `DespawnWorker` o `CreateWorker`, por lo que no es alcanzable desde PERSONAL.
- **Código muerto**: `RestaurantBootstrap` crea un `WorkerSO` «Tomas el Ayudante» que nunca se usa ni se instancia (no produce NPC). Fuera del alcance de esta tarea.

## 4. Pruebas EditMode agregadas

`Assets/_Projet/Scripts/Core/Editor/QaAyudanteContratacionEditModeTests.cs`

1. `HireFromStaffMenu_CreatesSingleFriendHelper_NotDummy_AndExcludesPlayerAndHelperFromCustomers` — contrata desde PERSONAL; verifica un solo worker, identidad del Friend real (no dummy) y exclusión de protagonista/ayudante del pool de comensales.
2. `ChangeHelperFromStaffMenu_ReplacesWorker_AndReturnsPreviousFriendToPool` — relevo: un solo worker con la nueva identidad y el anterior de vuelta al pool.
3. `Hire_WhenFriendIsVisitingAsCustomer_IsRejected_AndNoNpcSpawns` — no se contrata a un comensal activo.
4. `DismissHelperFromStaffMenu_WithCarriedDish_ReturnsDishToCounter_AndLeavesNoNpc` — despido con plato en la mano: el plato queda en el mostrador, sin reserva y sin quedar colgando del ayudante destruido.
5. `DismissHelperFromStaffMenu_WithReservedOrderTask_ReleasesTableFlags` — despido con reserva de toma de orden: libera `isOrderTakingReserved`/`isCleaningReserved`.
6. `DismissHelperFromStaffMenu_WhileCleaningTable_RestoresTableToDirty` — despido a medio limpiar: la mesa vuelve a `Dirty` y no queda bloqueada.
7. `LoadGame_WithHelper_ReusesWorkerAndReleasesStaleReservation_ThenEmptySaveRemovesNpc` — carga con el mismo ayudante: reutiliza el worker y libera reservas viejas; una partida cargada sin ayudante retira el NPC.

**Ejecución**: Unity → Window → General → Test Runner → EditMode → filtrar por categoría `L4_12_QA_AYUDANTE_CONTRATACION` (junto con `VDC_QA_PERSONAL`, `L4_12_AYUDANTE_INVITACION` y `WorkerLifecycleEditModeTests` como regresión del ayudante).
