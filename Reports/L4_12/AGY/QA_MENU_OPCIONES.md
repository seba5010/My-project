# QA_MENU_OPCIONES — Auditoría y Correcciones (00_Boot, 01_MainMenu, Pausa y Opciones)

**Fecha:** 2026-12-23  
**Ámbito:** `00_Boot`, `01_MainMenu`, menú de pausa/opciones en `02_Restaurant` (`Assets/_Projet/Scripts/Core/`, `Assets/_Projet/Scripts/UI/`).  
**Restricciones aplicadas:** Sin ejecución de Unity, sin operaciones `git`, sin cambios a `SaveData`, escenas, arte, `CustomRadioManager`, `MusicTasteTipPolicy`, `MusicProviders`, `PhoneUIController`, `Customers/`, `Workers/` ni `Farming/`.

---

## 1. Resumen de Verificación por Requisito

| Requisito | Estado | Evidencia / Hallazgo |
|---|---|---|
| **Jugar/Continuar abre `03_Prologue` la primera vez y `02_Restaurant` si ya hay partida** | Verificado OK | `MainMenuController.OnPlayClicked` sin partida previa llama a `StartNewGameAndLoad()` → `SceneAvailability.GetInitialGameplayScene()` (`03_Prologue` si está disponible). `OnContinueClicked()` usa `SaveManager.GetTargetGameplayScene()`, que devuelve `03_Prologue` si `!prologueCompleted` y `02_Restaurant` (o `05_Vicuna` si corresponde) cuando ya hay partida y prólogo completado. |
| **Nueva partida pide confirmación antes de borrar y no borra sin confirmar** | Verificado OK | `MainMenuController.OnPlayClicked` con `canContinue == true` abre `confirmNewGamePanel` (o `ShowFallbackConfirmationModal()`) seleccionando `cancelNewGameBtn`. `SaveManager.StartNewGame()` solo se invoca dentro de `ConfirmNewGame()`. `CancelNewGame()` y Back/ESC cierran el modal sin tocar `SaveData`. |
| **Volumen de música y efectos se guardan y se aplican al abrir** | Verificado OK (+ ajuste FPS) | `AudioManager.Start()` lee `SaveData.musicVolume` y `SaveData.sfxVolume` y llama a `SetMusicVolume`/`SetSFXVolume`. `MainMenuController.Start()` inicializa ambos sliders desde `SaveData`, sus callbacks actualizan `AudioManager` y marcan `SaveManager` sucio, y `OnCloseOptionsClicked()` persiste con `SaveManager.SaveGame()`. En `PauseMenuUI`, los sliders de Música y Radio se sincronizan al abrir pausa vía `SyncVolumeControls()`. Adicionalmente se corrigió que `BootManager` y `MainMenuController` también apliquen `SaveData.targetFrameRate` (30/60) al abrir. |
| **Pausa silencia música y radio y al reanudar vuelven** | Verificado OK | `PauseMenuUI.Pause()` activa `Time.timeScale = 0f`, `CustomRadioManager.SetMenuPaused(true)`, `AudioManager.MenuPaused = true` (`AudioListener.pause = true`), `audio.PauseMusic()` y `audio.PauseSFX()`. `ReleasePause()`/`Resume()` restauran `Time.timeScale = 1f`, `MenuPaused = false`, `radio.SetMenuPaused(false)`, `audio.ResumeMusic()` y `audio.ResumeSFX()`. |
| **Botón Atrás de Android y ESC respetan `EscapeRouter`** | **Corregido** | `PauseMenuUI.Update()` leía `Input.GetKeyDown(KeyCode.Escape)` directamente sin consultar `EscapeRouter`, lo que permitía abrir la pausa sobre paneles (`InventoryUI`, `BuildUI`, etc.) o en el mismo frame en que otro modal consumía Escape. Se extrajo `PauseMenuUI.ProcessEscapeAndBack(...)` usando `EscapeRouter.TryConsume(EscapePriority.Pause)` al abrir y `EscapeRouter.ConsumeEscape()` al cerrar. `MainMenuController.Update()` pasó a usar `EscapeRouter.IsEscapePressedThisFrame()` para cubrir Input System y Legacy Input. |
| **Salir del juego guarda antes** | Verificado OK (+ mejora en menú) | `PauseMenuUI.QuitGame()` y `SaveAndReturnToMenu()` llaman a `SaveManager.SaveGame()` antes de salir/volver al menú. `SaveManager.OnApplicationQuit()` guarda al cerrar la app. Se añadió en `MainMenuController.OnQuitClicked()` el guardado preventivo si `SaveManager.Instance.isSaveDirty` es verdadero. |
| **Nada queda con un fondo que bloquee toques** | Verificado OK | En `MainMenuController`, `optionsPanel`, `creditsPanel` y `confirmNewGamePanel` inician y cierran desactivados; `menuButtonsCanvasGroup` habilita `blocksRaycasts` solo cuando el menú está revelado y sin modales; `MainMenuVisualController.transitionOverlay` desactiva `raycastTarget` y su `GameObject` tras el fade. En `PauseMenuUI`, `modalRoot` y `touchSettingsModalRoot` quedan desactivados al iniciar y tras `Resume()`. |

---

## 2. Cambios Realizados (Mínimos y Quirúrgicos)

1. **`Assets/_Projet/Scripts/UI/PauseMenuUI.cs`**
   - Se reemplazó el manejo directo de `Input.GetKeyDown(KeyCode.Escape)` en `Update()` por el método público `ProcessEscapeAndBack(...)`:
     - Si `!isPaused`: respeta `IsKitchenPanelOpen()` y usa `EscapeRouter.TryConsume(EscapePriority.Pause, escapePressedOverride)` (y verifica `!EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause)` para `Start`), evitando abrir la pausa sobre modales de prioridad superior o en el mismo frame ya consumido.
     - Si `isPaused`: consume Escape mediante `EscapeRouter.ConsumeEscape()` si no fue consumido en el frame, cierra en orden edición táctil → ajustes táctiles → pausa.
2. **`Assets/_Projet/Scripts/UI/MainMenuController.cs`**
   - `Start()`: aplica `SaveData.targetFrameRate` guardado (30 o 60) al iniciar el menú.
   - `Update()`: usa `EscapeRouter.IsEscapePressedThisFrame()` para detectar Escape / Atrás de Android tanto en Input System como en Legacy Input.
   - `OnQuitClicked()`: si `SaveManager.Instance != null && SaveManager.Instance.isSaveDirty`, ejecuta `SaveManager.Instance.SaveGame()` antes de `Application.Quit()`.
3. **`Assets/_Projet/Scripts/Core/BootManager.cs`**
   - `BootRoutine()`: aplica `SaveData.targetFrameRate` (30 o 60, por defecto 60) tras inicializar `SaveManager`.

---

## 3. Pruebas EditMode Creadas

- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/QaMenuOpcionesEditModeTests.cs`
- **Tests incluidos (`[Category("VDC_QA_MENU_OPCIONES")]`):**
  1. `JugarSinPartida_OcultaContinuar_YTargetInicialEsPrologo`
  2. `ContinuarConPartidaYPrologoCompletado_HabilitaContinuar_YTargetEsRestaurante`
  3. `NuevaPartida_ConPartidaExistente_PideConfirmacionYNoBorraSinConfirmar`
  4. `VolumenMusicaYEfectos_SeAplicaAlAbrirYSeGuardaAlCerrarOpciones`
  5. `Pausa_SilenciaAudioYAlReanudarRestaura_YSinBloqueadoresActivos`
  6. `EscapeYAtras_RespetanEscapeRouter_NoAbrenPausaSobrePanel`
  7. `SalirDelJuego_GuardaAntes`
  8. `MainMenu_SinModalesAbiertos_NoDejaFondosBloqueandoToques`

> **Nota de ejecución:** Unity no fue ejecutado por restricción explícita de la tarea; la compilación y ejecución en Test Runner EditMode queda pendiente de corrida en el entorno Unity.

---

## 4. Pendientes / Observaciones en Módulos Restringidos

- **`PauseMenuUI` vs `PhoneUIController` (Efectos / Radio):** `PauseMenuUI` expone sliders de **Música** y **Radio** (delegando en `PhoneUIController.GetSavedMusicVolume` / `SetMusicVolumeSetting` y `GetSavedRadioVolume` / `SetRadioVolumeSetting`), mientras que el slider de **Efectos (SFX)** vive en `MainMenuController` y en el teléfono (`PhoneUIController`). No se modificó `PhoneUIController` ni `CustomRadioManager` por restricción de alcance.
- **Verificación en PlayMode (Unity):** Confirmar en dispositivo/PlayMode la reproducción real de `CustomRadioManager` tras pausar y reanudar en `02_Restaurant` y la corrida de `QaMenuOpcionesEditModeTests`.
