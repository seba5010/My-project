# Check cierre / LateUpdate (Review 4)

## Verificación de orden real (código)

- `RestaurantOperatingManager.Start()` (`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`)
  - Si el save está cerrado y trae `waitingDiners` pendientes, arranca en `Closing` (fix previo) y publica `Closing`.
- `CustomerManager.Start()` (`Assets/_Projet/Scripts/Managers/CustomerManager.cs`)
  - Lanza `RestoreWaitingDiners()` como corrutina.
- `CustomerManager.RestoreWaitingDiners()`
  - Hace `yield return null;` y luego espera `while (!build.FurnitureLayoutInitialized) yield return null;`.
  - Solo después instancia/rehidrata comensales y al final llama a `RestaurantOperatingManager.Instance?.ReevaluateOperatingState()`.
- `RestaurantOperatingManager.LateUpdate()` llama `CompleteCloseIfEmpty()` en cada frame.

**Conclusión:** sí ocurre la carrera. En los primeros frames (antes de que la corrutina restaure clientes) `ActiveCustomerCount` es 0, por lo que `CompleteCloseIfEmpty()` podía pasar de `Closing` a `Closed` y publicar/guardar el cierre prematuro, anulando el intento del fix (publicación espuria de `Closed` antes de la restauración).

## Cambio mínimo aplicado

Archivo: `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`

- Se agregó guarda de restauración pendiente:
  - `awaitingWaitingDinersRestore` + `awaitingWaitingDinersRestoreSince`.
  - `public const float WaitingDinersRestoreTimeoutSeconds = 10f;`
  - `public bool IsAwaitingWaitingDinersRestore` (observabilidad/test).
- En `Start()`: si hay `waitingDiners` pendientes, se marca la guarda con timestamp.
- En `CompleteCloseIfEmpty()`: si está en `Closing`, no hay clientes activos y la guarda sigue pendiente (sin timeout), **no** completa el cierre.
- En `ReevaluateOperatingState()`: se limpia la guarda (señal de fin de restauración) y luego aplica la reevaluación normal (si no hay clientes válidos restaurados, cierra).
- Timeout de seguridad: si pasan 10 s sin señal, `CompleteCloseIfEmpty()` puede cerrar para no quedar en `Closing` para siempre.
- Acciones explícitas de usuario (`OpenRestaurant` / cierre explícito desde estado no-`Closing`) limpian la guarda para no bloquear intención manual.
- Cambio null-safe y sin tocar flujo de guardado existente.

## Test EditMode agregado (miembros públicos)

Archivo: `Assets/_Projet/Scripts/Core/Editor/FinDeDiaRegressionEditModeTests.cs`

- `Start_ClosedSaveWithPendingWaitingDiners_DoesNotCompleteCloseBeforeRestoreSignal()`
  - Arrange: save cerrado con `waitingDiners` pendiente.
  - Act: `Start()` por reflexión; luego `CloseRestaurant()` (dispara `CompleteCloseIfEmpty()` estando en `Closing`).
  - Assert: sigue en `Closing`, no publica `Closed`, `IsAwaitingWaitingDinersRestore == true`.
  - Act: `ReevaluateOperatingState()` (simula fin de restauración sin clientes válidos).
  - Assert: limpia guarda y completa a `Closed`.
- `Start_ClosedSaveWithPendingWaitingDiners_TimeoutAllowsCloseAsSafetyNet()`
  - Fuerza vencimiento de la guarda (reflexión sobre timestamp privado) y valida que el timeout permite cerrar.

## Verificación / alcance

- No se ejecutó Unity ni tests (pedido).
- No se tocaron `ShiftSummaryService.cs`, `QuestManager.cs`, `PhoneUIController*.cs` ni `DaySummaryUI.cs`.
- No se realizaron operaciones git prohibidas; no se borró nada; no se instaló nada; no se tocó arte.
