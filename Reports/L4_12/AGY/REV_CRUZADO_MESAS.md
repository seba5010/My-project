# REV_CRUZADO_MESAS

**Fecha:** 2026-12-23  
**Alcance de revisión:** `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs`, `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` y referencia de solo lectura `Assets/_Projet/Scripts/Economy/MusicTasteTipPolicy.cs`.  
**Reportes leídos:** `Reports/L4_12/AGY/FIX_GRUPOS_Y_LLEGADAS.md`, `Reports/L4_12/AGY/QA_GRUPOS_CLIENTES.md`.  
**Restricciones:** sin Unity, sin git de escritura, sin tocar arte/escenas/SaveData/QuestSO/fórmulas de precios o tiempos. No se editó `MusicTasteTipPolicy.cs` ni archivos de Phone/música (Codex). No se ejecutó `git diff` por shell (este entorno no expone shell); la revisión se hizo sobre el código actual y el diff descrito por los reportes.

## Archivos editados por esta revisión

- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` (fix claro de reserva de grupo huérfana al liberar clientes al pool).

`Table.cs` fue revisado; no requirió cambio adicional.

## Verificaciones solicitadas

### 1) La mesa nunca queda reservada ni sucia para siempre
- `Table.CancelPartyReservation` (`Table.cs:965-999`) solo actúa cuando `currentParty == party`. Limpia `currentParty`, `isReserved` e `isOrderTakingReserved`, elimina comandas pendientes del grupo y libera sillas antes de decidir estado final.
- Si la mesa tuvo servicio real (`HasServedTableState()`, `Table.cs:1006-1013`: plato servido, platos colocados, slot ocupado o comanda entregada) y no quedan comandas sin servir de otros comensales, pasa por `MarkDirty()` (`Table.cs:986-992`) en vez de quedar `Available`. `MarkDirty()` deja `needsCleaning=true` y `Dirty`; `StartCleaning()`/`FinishCleaning()` devuelven a `Available` (`Table.cs:1692-1767`).
- Si no hubo servicio, vuelve a `Available`/`WaitingFood` según comandas pendientes (`Table.cs:994-996`), sin marcar sucia.
- Si ya estaba `Dirty/Cleaning/needsCleaning`, no la revive a `Available`; igualmente limpia reserva/flags de grupo y libera sillas (`Table.cs:977-983,986`).
- `CustomerPartyController.ReleaseReservation/DisbandPartyAndLeave` siguen llamando `CancelPartyReservation` (`CustomerPartyController.cs:295-338`), coherente con el fix.
- **Bug claro corregido:** `CustomerManager.ReleaseAllActiveCustomersToPool()` (`CustomerManager.cs:313-360`) despawnaba clientes pero no liberaba la reserva de `CustomerPartyController` (GO separado creado en `TrySpawnCustomerParty`). Eso podía dejar `Table.isReserved/currentParty` bloqueados al salir de `02_Restaurant`/destruir el manager. Se agregó liberación de reservas de grupo únicas (`HashSet<CustomerPartyController>`) y destrucción del GO del party antes de despawnear miembros, usando `CancelPartyReservation` (ya cubre dirty/available).

### 2) No se marca sucia una mesa que nadie usó
- `HasServedTableState()` requiere evidencia de servicio (no basta con reserva). Para cancelación sin servicio, `hadService` es falso y la mesa no entra a `MarkDirty()`; queda `Available` si no hay comandas pendientes. Esto coincide con la prueba nueva `CancelacionDeGrupoSinServicio_MesaQuedaDisponible` del reporte FIX.

### 3) Limpiar sigue funcionando para jugador y ayudante
- Jugador: `Table.Interact()` permite interactuar siempre (`CanInteract() => true`, `Table.cs:95-96`) y, si está sucia/necesita limpieza, llama `FinishCleaning()` (`Table.cs:100-112`).
- Ayudante: `WorkerController` busca mesas `Dirty/needsCleaning` no reservadas para limpieza y ejecuta rutina de limpieza que termina en `FinishCleaning()` (revisado por inspección previa de `WorkerController`: reserva `isCleaningReserved`, `StartCleaning`, espera `cleanDuration`, `FinishCleaning`; libera reservas en `finally`).
- `CancelPartyReservation` libera `isOrderTakingReserved` y sillas; no deja la mesa en estado no limpiable.

### 4) El pago del grupo no se duplica
- El pago se compromete por integrante en `CustomerController` con `TryBeginPayment()` (guard atómico `paymentCommitted`, revisado en código/QA previo). `CustomerPartyController` no cobra dinero; solo coordina servicio/comida y libera reserva (`NotifyMemberServed/NotifyMemberFinishedEating/ReleaseReservation`).
- La corrección de mesa no toca rutas de pago/propina.

### 5) El peso de llegada no rompe máximo de 2 clientes en niveles 1 y 2 ni desbloquea tipos bloqueados
- `CustomerManager.SpawnLimit` mantiene `<=2` en niveles 1-2 (`CustomerManager.cs:558-566`).
- `CanAdmitCustomers` sigue siendo la puerta de admisión (`CustomerManager.cs:568-574`) y `TrySpawnCustomerParty` la usa (`CustomerManager.cs:640-646`); `SelectPartySize()` puede elegir 2-8 pero no admite si excede límite.
- `SelectCustomerType` solo arma `eligible` con `unlockLevel <= currentLevel` (`CustomerManager.cs:769-779`).
- La preferencia musical solo aplica dentro de elegibles: `musicPlaying` se calcula una vez por selección (`CustomerManager.cs:783-784`) y llama `ApplyMusicPreferenceWeight` (`CustomerManager.cs:817-821,850-860`).
- `ApplyMusicPreferenceWeight` no desbloquea: si `baseWeight <= 0` retorna el mismo 0; si no hay género/gustos/coincidencia retorna `baseWeight`; solo multiplica por `MusicTasteTipPolicy.ArrivalGenreWeightMultiplier` (1.25f, constante en `MusicTasteTipPolicy.cs:61`, no editada) cuando hay compatibilidad.
- Sin música (`IsRadioPlaybackEffective` false), no entra al ajuste y el camino queda igual al anterior.

### 6) Sin música todo queda igual
- Confirmado por la guarda `if (musicPlaying)` en `SelectCustomerType` y por las condiciones de salida de `ApplyMusicPreferenceWeight`/`IsRadioPlaybackEffective`.

## Riesgos / notas (sin cambio)
- `CancelPartyReservation` en caso mixto excepcional (hubo servicio pero quedan comandas sin servir de otros comensales) conserva `WaitingFood` y deja la mesa sin reserva. Es el comportamiento documentado por FIX; no se cambió por no ser bug claro y por riesgo de romper flujo mixto.
- No se pudo ejecutar Unity/EditMode tests en esta sesión. Pruebas relevantes existentes/nuevas mencionadas por reportes: `FixGruposYLlegadasEditModeTests`, `QaGruposClientesEditModeTests`, `MesasHuerfanasEditModeTests`, `RestaurantServicePartyEditModeTests`.
- `MusicTasteTipPolicy.cs` no fue modificado.
