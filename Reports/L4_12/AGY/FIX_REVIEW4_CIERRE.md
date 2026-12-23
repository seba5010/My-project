# Fix Review 4 · Cierre prematuro al restaurar comensales

## Hallazgo corregido
- **#3 (Baja)** de `Reports/L4_12/AGY/REVIEW_CAMBIOS_4.md`: al cargar con admisión cerrada y comensales guardados en `waitingDiners`, `RestaurantOperatingManager.Start()` publicaba `Closed` antes de que `CustomerManager.RestoreWaitingDiners()` restaurara las mesas (restauración diferida por `yield return null`), y luego pasaba a `Closing` al reevaluar.

## Cambio aplicado (mínimo, null-safe)
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
  - En `Start()`, se detecta si el save trae `waitingDiners` pendientes (`!isOpen && SaveData.waitingDiners != null && SaveData.waitingDiners.Count > 0`), con chequeos null-safe.
  - Si hay pendientes, el estado inicial arranca en `Closing` (en vez de `Closed`) para no publicar `Closed` antes de tiempo.
  - Si finalmente no se restaura ningún comensal válido, `LateUpdate()`/`CompleteCloseIfEmpty()` o `ReevaluateOperatingState()` completan el cierre normalmente.

## Test EditMode agregado
- `Assets/_Projet/Scripts/Core/Editor/FinDeDiaRegressionEditModeTests.cs`
  - `Start_ClosedSaveWithPendingWaitingDiners_StartsInClosingWithoutPublishingClosed` (miembro público, variables declaradas antes de usarse).
  - Prepara save cerrado con un `WaitingDinerSaveEntry` pendiente, invoca `Start()` por reflexión y valida:
    - estado `Closing` y admisión cerrada;
    - no se publicó la fase `Closed`;
    - sí se publicó `Closing`.

## Verificación
- No se ejecutó Unity, compilación ni tests (pedido del usuario).
- No se tocaron `ShiftSummaryService.cs`, `QuestManager.cs` ni `PhoneUIController*.cs`.
- No se realizó ninguna operación git prohibida ni se tocó arte/instalaciones.
