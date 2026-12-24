# QA_SEGUNDO_PLANO — Auditoría de Ciclo de Vida en Segundo Plano (Android)

**Fecha:** 2026-12-24  
**Alcance:** `SaveManager`, `WorldClockManager`, `AudioManager`, `CustomRadioManager` (`VillaDelChef.Phone` y `VillaDelChef.Narrative`), `CustomerManager` / `CustomerController`, `CookingStation`, `PauseMenuUI` y `TouchInputManager`.

---

## 1. Resumen Ejecutivo

Se auditó en código el comportamiento ante `OnApplicationPause`, `OnApplicationFocus` y `OnApplicationQuit` para los cuatro requisitos solicitados:

- **a) Guardado en segundo plano (`SaveManager`):** Se detectó y corrigió un hueco en `OnApplicationPause(true)`, `SaveOnBackground()` y `FinishSession(bool)` donde solo se bloqueaba `Application.isBatchMode && !ForceIgnoreBatchModeForTests`, permitiendo que una invocación en **EditMode** interactivo (`!Application.isPlaying`, `!Application.isBatchMode`) sin aislamiento de ruta (`saveFilePathOverride` / `PersistentDataPathProviderForTests`) ni `ForceIgnoreBatchModeForTests` intentara persistir. El resto del contrato (guardado único mediante `AppInterruption.SaveOnce` + `MatchesLastSave()`, bloqueo durante `LoadingSession` o `hasStartedGame == false`, y escritura atómica `.tmp` + `.bak`) es sólido.
- **b) Reloj, clientes y estaciones (`WorldClockManager`, `CustomerManager`, `CustomerController`, `CookingStation`):** Cumplen. Todos avanzan en runtime con `Time.deltaTime` (escalado y acotado por `Time.maximumDeltaTime` al volver de segundo plano) y `SaveManager.OnApplicationPause(false)` limpia `kitchenPauseTimestamp = 0` sin aplicar tiempo real transcurrido en segundo plano.
- **c) Audio y radio (`AudioManager`, `VillaDelChef.Phone.CustomRadioManager`, `PauseMenuUI`):** Cumplen. `AudioManager` coordina `AppInterruption` + `AudioListener.pause` + `MenuPaused` + `radio.SetAppSuspended(...)`. `CustomRadioManager` mantiene banderas independientes (`menuPaused` y `appSuspended`) para que al volver de segundo plano con el menú de pausa abierto no se reanude el audio ni la radio. `PauseMenuUI` auto-pausa en `02_Restaurant` en móvil cuando pierde foco/pausa.
- **d) Entrada táctil (`TouchInputManager`):** Cumple. `OnApplicationPause(true)` y `OnApplicationFocus(false)` ejecutan `ResetInputOnFocusLoss()`, que invoca `CancelTouch()`, limpia `singleTouchActive`, `isDragging`, `isLongPressTriggered`, `touchStartedOnUI`, `touchStartedOnDraggedFurniture`, `prevNewInputPinchDistance` y marca `mousePressConsumed = true`. Al volver, `ProcessSingleTouch` ignora eventos residuales sin un nuevo `TouchPhase.Began`.

---

## 2. Hallazgos por Sistema

| Sistema | Archivo | Estado | Detalle |
|---|---|---|---|
| `SaveManager` | `Assets/_Projet/Scripts/Save/SaveManager.cs` | **Corregido** | `AppInterruption.SaveOnce` evita doble guardado entre `OnApplicationPause(true)` / `OnApplicationFocus(false)` / `OnApplicationQuit`. `SaveLifecycleSnapshot` exige `hasStartedGame` y `!LoadingSession`. Se añadió `ShouldSkipBackgroundOrEditModeSave()` para bloquear escrituras en EditMode sin aislamiento de pruebas. |
| `WorldClockManager` | `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` | OK | `Update()` valida `ShouldTickClock()` (`isClockPaused`, `PauseMenuUI.IsPaused`, `Time.timeScale <= 0f`) y acumula `Time.deltaTime` (sin `UtcNow` ni `realtimeSinceStartup`). |
| `CustomerManager` / `CustomerController` | `Assets/_Projet/Scripts/Managers/CustomerManager.cs`, `Assets/_Projet/Scripts/Customers/CustomerController.cs` | OK | `CustomerManager` usa `Time.time` y `WaitForSeconds`; la paciencia en `CustomerController` avanza exclusivamente con `AdvancePatience(Time.deltaTime)`. |
| `CookingStation` | `Assets/_Projet/Scripts/Cooking/CookingStation.cs` | OK | `Update()` corta si `Time.timeScale <= 0f` y avanza `currentCookTimer`/`readyElapsed` con `Time.deltaTime`. Al reanudar desde pausa de app no se invoca `AdvanceSuspendedTime`. |
| `AudioManager` | `Assets/_Projet/Scripts/Managers/AudioManager.cs` | OK | `SuspendAudioForBackground()` pausa `AudioListener`, música, SFX y radio; `ResumeAudioFromBackground()` respeta `MenuPaused` antes de reanudar. |
| `CustomRadioManager` (Phone) | `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs` | OK | `SetAppSuspended` y `SetMenuPaused` no se pisan entre sí; `ApplyPlaybackPause` solo libera la pista cuando ambas banderas están en `false`. |
| `CustomRadioManager` (Narrative) | `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs` | N/A audio | Gestiona titulares narrativos al cierre de turno; no reproduce audio ni usa timers de tiempo real. |
| `PauseMenuUI` | `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` | OK | `OnApplicationPause(true)` / `OnApplicationFocus(false)` llaman `TryAutoPauseForAppInterruption()` (`ShouldAutoPauseOnAppInterruption`), manteniendo `isPaused` y `AudioManager.MenuPaused` activos al volver. |
| `TouchInputManager` | `Assets/_Projet/Scripts/Input/TouchInputManager.cs` | OK | `ResetInputOnFocusLoss()` cancela cualquier toque/arrastre/pellizco activo y exige un nuevo `TouchPhase.Began` tras volver del segundo plano. |

---

## 3. Cambios Realizados

1. **`Assets/_Projet/Scripts/Save/SaveManager.cs`**
   - Se agregó `ShouldSkipBackgroundOrEditModeSave()` para omitir el guardado en segundo plano cuando `Application.isBatchMode && !ForceIgnoreBatchModeForTests`, o cuando `!Application.isPlaying` sin `saveFilePathOverride`, `PersistentDataPathProviderForTests` ni `ForceIgnoreBatchModeForTests`.
   - Aplicado en `OnApplicationPause(true)`, `SaveOnBackground()` y `FinishSession(bool)`.
2. **`Assets/_Projet/Scripts/Core/Editor/SegundoPlanoEditModeTests.cs`**
   - Suite EditMode (`[Category("QA_SEGUNDO_PLANO")]`) con `MockSaveManager : SaveManager`, invocando `OnApplicationPause` / `OnApplicationFocus` por reflexión, sin `DontDestroyOnLoad` y sin bucles `while` sin límite.
   - Cubre: guardado único ante pausa+pérdida de foco, bloqueo durante `LoadingSession`, bloqueo sin `hasStartedGame`, bloqueo en EditMode sin aislamiento, no avance de reloj/cocción al reanudar tras 1 hora simulada, paciencia acotada de `CustomerController`, suspensión y reanudación de `AudioManager` + `CustomRadioManager` respetando `PauseMenuUI`, y limpieza de toque activo en `TouchInputManager`.

---

## 4. Verificación

Comando ejecutado tras los cambios finales:
```bash
python Reports/Dispatch/precompila.py
```
Resultado observado (exit code `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (151 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`

*(Nota: Unity no fue ejecutado por instrucción explícita; la ejecución de los tests NUnit en Unity Test Runner queda pendiente para corrida en Editor/CI.)*
