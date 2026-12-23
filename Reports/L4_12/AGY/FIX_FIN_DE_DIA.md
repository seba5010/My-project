# Fix fin de día / turno (L4-12)

**Fecha:** 2026-12-20  
**Alcance:** correcciones mínimas para hallazgos 1, 4 y 5 (Alta) de `Reports/L4_12/AGY/AUDIT_FIN_DE_DIA.md`.  
**Restricciones respetadas:** no se ejecutó Unity; no se tocó `OrderBoardService.cs`, `BuildManager.cs` ni `SaveManager.cs`; no se usaron comandos git destructivos; sin cambios de arte/assets.

## Hallazgo 1 — ShiftSummaryService perdía el último outcome al cerrar

**Archivos:** `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs`

- El cierre por cambio de fase a `Closed` ya no se ejecuta en el mismo callback: se difiere al final del frame (`ScheduleClose` + `WaitForEndOfFrame`), de modo que no depende del orden de suscripción entre `RestaurantOperatingManager` y `OrderBoardService` sobre `OnCustomerLeft`.
- Mientras el cierre está pendiente, `RecordOutcome(...)` sigue aceptando outcomes del mismo cierre (`shiftOpen || pendingCloseRoutine != null`), evitando perder el último pedido servido/abandonado.
- `CloseShift(...)` (API pública) mantiene cierre inmediato y cancela un cierre pendiente para preservar el comportamiento directo de tests/llamadas explícitas.
- `HandleOperatingPhaseChanged` también trata `Closing` como turno activo (si no estaba iniciado) para no perder tracking en restauraciones de cierre.
- `OnDisable` finaliza un cierre pendiente para no perder el resumen si el servicio se deshabilita.

## Hallazgo 4 — Carga en `Closing` con `waitingDiners` dejaba el local en `Closed`

**Archivos:** `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs`

- `RestaurantOperatingManager.Start()` ahora detecta saves cerrados para admisión (`restaurantOpen == false`) que aún traen `waitingDiners` y arranca en `RestaurantOperatingState.Closing` (no `Closed`), manteniendo `isOpen == false`.
- Se agregó `ReevaluateOperatingState()` (público, null-safe): si el local está cerrado para admisión pero hay clientes activos, vuelve a `Closing`; si ya no hay clientes en `Closing`, completa el cierre.
- `CustomerManager.RestoreWaitingDiners()` llama `RestaurantOperatingManager.Instance?.ReevaluateOperatingState()` al final de la restauración, re-evaluando el estado real después de rehidratar comensales.

## Hallazgo 5 — Diarias del mismo día se regeneraban si `dailyQuestIDs` estaba vacío

**Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs`

- En `EnsureDailyQuestsForDay(...)`, si `dailyQuestsDay == targetDay` y `dailyQuestIDs` está vacío (estado inconsistente), se regenera el sorteo **sin** limpiar `dailyCompletedQuestIDs` ni `dailyBonusClaimedToday` y **sin** aplicar la lógica de ruptura de racha de “nuevo día”.
- Se preserva `dailyQuestsDay = targetDay`; solo se limpia/reconstruye la lista de IDs sorteados.
- Al materializar las misiones seleccionadas se respeta defensivamente cualquier ID ya presente en `dailyCompletedQuestIDs` (sin efecto en día nuevo porque ahí sí se limpia).
- El caso normal de nuevo día mantiene el comportamiento anterior: limpia completadas/bono del día anterior y evalúa ruptura de racha.

## Tests EditMode agregados

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FinDeDiaRegressionEditModeTests.cs` (`VDC_L4_12_FIN_DE_DIA_REGRESSION`)

- `EnsureDailyQuestsForDay_SameDayEmptyIds_RegeneratesWithoutClearingCompletionOrBonus`: mismo día con IDs vacíos regenera 3 diarias y conserva `dailyCompletedQuestIDs`, `dailyBonusClaimedToday`, racha y `lastDailyStreakDay`.
- `EnsureDailyQuestsForDay_SameDayEmptyIds_DoesNotCreateDuplicateDailyActiveQuests`: la regeneración del mismo día no duplica diarias activas.
- `EnsureDailyQuestsForDay_NewDay_ClearsCompletionAndBonus`: un día nuevo sí limpia progreso/bono diario.
- `ReevaluateOperatingState_ClosedWithoutCustomers_StaysClosedAndDoesNotThrow`: API pública null-safe.
- `ShiftSummary_BeginShiftWhileOpen_KeepsCurrentShiftData`: regresión básica del contrato público de `ShiftSummaryService`.

## Verificación estática

- Revisados con lectura/grep los miembros usados (`ReevaluateOperatingState`, `HasActiveCustomers`, `RestaurantOperatingState`, `waitingDiners`, `dailyQuestIDs`, `dailyCompletedQuestIDs`, `dailyBonusClaimedToday`, `dailyStreak`, `lastDailyStreakDay`, `OnOrderFinalized`, `RecordOutcome`, `CloseShift`).
- No se ejecutaron tests EditMode/PlayMode ni Unity (restricción del entorno/pedido).

## Notas

- No se tocó `OrderBoardService.cs`; el fix de hallazgo 1 se resolvió del lado de `ShiftSummaryService`/flujo de cierre.
- `SaveManager.cs` y `BuildManager.cs` no fueron modificados.
