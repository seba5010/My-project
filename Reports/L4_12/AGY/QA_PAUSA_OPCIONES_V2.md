# QA_PAUSA_OPCIONES_V2 — Auditoría de Pausa, Opciones y Audio

Fecha: 2026-12-24  
Alcance: `PauseMenuUI.cs`, `MainMenuController.cs`, `AudioManager.cs`, `CustomRadioManager.cs`, `PhoneUIController.cs`, `PhoneUIController.Apps.cs`, `WorldClockManager.cs`, `EscapeRouter.cs`.  
Nota de ejecución: Por restricción de la tarea, **no se ejecutó Unity**; la auditoría y las pruebas EditMode fueron verificadas por inspección de código.

---

## 1. Resumen por Punto de Auditoría

1. **`Time.timeScale` al reanudar, volver al menú o abrir el teléfono durante la pausa**
   - Reanudar (`PauseMenuUI.Resume` / `ReleasePause`) y volver al menú (`PauseMenuUI.SaveAndReturnToMenu`, `MainMenuController.Start`) restauran `Time.timeScale = 1f`.
   - **Bug encontrado (corregido):** `PhoneUIController.Update()` permitía abrir el teléfono con la tecla `P` mientras `PauseMenuUI.IsPaused` era `true` (`Time.timeScale == 0f`), y `PhoneUIController.TogglePhone()` / `OpenToView()` no bloqueaban su apertura durante la pausa.
2. **Silenciamiento de música y Radio Elqui en pausa y restauración de volumen previo**
   - `PauseMenuUI.Pause()` activa `AudioManager.MenuPaused = true` (`AudioListener.pause = true`), llama a `PauseMusic()` / `PauseSFX()` y a `CustomRadioManager.SetMenuPaused(true)`.
   - `PauseMenuUI.ReleasePause()` desactiva `AudioManager.MenuPaused = false`, llama a `CustomRadioManager.SetMenuPaused(false)` y reanuda música/SFX respetando si Radio Elqui está bloqueando el BGM (`MusicBlocked`), conservando los volúmenes previos de ambos canales.
3. **Sliders de volumen (persistencia y canal)**
   - `PauseMenuUI` conecta `musicVolumeSlider` a `PhoneUIController.SetMusicVolumeSetting` (`AudioManager.SetMusicVolume` + `SaveData.musicVolume`) y `radioVolumeSlider` a `PhoneUIController.SetRadioVolumeSetting` (`CustomRadioManager.SetVolume` + `VDC_RadioVolume`).
   - `MainMenuController` conecta `musicVolumeSlider` a `AudioManager.SetMusicVolume` y `sfxVolumeSlider` a `AudioManager.SetSFXVolume`, persistiendo al cerrar opciones (`PersistMenuSettings` -> `SaveManager.SaveGame()`).
4. **Abrir la pausa sobre otro modal (cocina, construcción, inventario)**
   - **Bug encontrado (corregido):** `PauseMenuUI.Pause()` no cerraba modales abiertos previamente (`CookStationUI`, `InventoryUI`, `BuildManager`/`BuildUI`, `PhoneUIController`). En particular, `CookStationUI` (`CookingReferenceOverlay`, `sortingOrder = 10000`) quedaba por encima de `PauseCanvas` (`sortingOrder = 5000`) bloqueando los clics a la pausa mientras `EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Kitchen)` bloqueaba cerrar la cocina por `PauseMenuUI.IsPaused == true` (bloqueo total de entrada). Además, `InventoryUI` y `BuildUI` quedaban visibles simultáneamente detrás de la pausa.
5. **Botón Atrás de Android / ESC en la pausa**
   - `PauseMenuUI.ProcessEscapeAndBack` respeta `EscapeRouter` (`EscapePriority.Pause`), cierra primero el modo edición táctil o `touchSettingsModalRoot` si están abiertos, y luego reanuda la partida.
   - `MainMenuController.Update()` / `HandleBackPressed()` cierra primero modales abiertos (`optionsPanel`, `creditsPanel`, `confirmNewGamePanel`, `sceneErrorModal`) antes de salir en móvil.
6. **Guardar y salir al menú**
   - `PauseMenuUI.SaveAndReturnToMenu()` guarda la partida, detiene `CustomRadioManager`, limpia `EscapeRouter.ClearBackStack()`, libera foco de texto (`UIInputFocusGuard.ReleaseTextFocus()`), desengancha `DayStatsTracker.DetachOperatingManager()`, libera la pausa (`ReleasePause()`) y restaura `Time.timeScale = 1f` antes de cargar `01_MainMenu`. Si la escena no está disponible, restablece `isReturningToMenu` y el botón.
7. **Reloj del juego durante la pausa**
   - `WorldClockManager.ShouldTickClock()` verifica `isClockPaused || PauseMenuUI.IsPaused || Time.timeScale <= 0f` y `WorldClockManager.Update()` usa `Time.deltaTime`, por lo que el reloj no avanza durante la pausa.

---

## 2. Bugs Confirmados y Corregidos

1. **Apertura del teléfono durante la pausa (`Assets/_Projet/Scripts/UI/PhoneUIController.cs`)**
   - `Update()` no comprobaba `!PauseMenuUI.IsPaused` al leer `Input.GetKeyDown(KeyCode.P)`.
   - `TogglePhone()` y `OpenToView(View)` no comprobaban `PauseMenuUI.IsPaused`.
   - **Corrección:** Se agregó `!PauseMenuUI.IsPaused` en el atajo `KeyCode.P` y `if (IsBuildModeBlocked || PauseMenuUI.IsPaused) return;` en `TogglePhone()` y `OpenToView(View)`.
2. **Doble panel y bloqueo de entrada al pausar sobre cocina/construcción/inventario (`Assets/_Projet/Scripts/UI/PauseMenuUI.cs`)**
   - `Pause()` dejaba activos `CookStationUI`, `InventoryUI`, `BuildManager`/`BuildUI` y `PhoneUIController`.
   - **Corrección:** Se agregó `CloseBlockingModalsBeforePause()` al inicio de `Pause()` para cerrar limpiamente `CookStationUI`, `InventoryUI`, `BuildManager` / `BuildUI` y `PhoneUIController` antes de activar `PauseModalRoot`.

---

## 3. Archivos Modificados y Agregados

- Modificados:
  - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
  - `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- Agregados:
  - `Assets/_Projet/Scripts/Core/Editor/PausaOpcionesEditModeTests.cs`
  - `Reports/L4_12/AGY/QA_PAUSA_OPCIONES_V2.md`

---

## 4. Pruebas EditMode Agregadas

Archivo: `Assets/_Projet/Scripts/Core/Editor/PausaOpcionesEditModeTests.cs` (namespace `VillaDelChef.Core.Editor`, con `MockSaveManager`, limpieza de singletons con `DestroyImmediate`, sin invocar `Awake` en managers `DontDestroyOnLoad`, reflexión con recorrido de clases base y `TearDown` con `try/finally` restaurando `AudioManager.MenuPaused = false` y `Time.timeScale = 1f`):

1. `PauseAndResume_RestoresTimeScaleAndAudioMenuPaused`
2. `Pause_PreservesMusicAndRadioVolumesOnResume`
3. `PhoneCannotOpenWhilePaused_KeepsTimeScaleZeroAndPhoneClosed`
4. `PauseOverOpenModals_ClosesCookInventoryAndBuildBeforeOpeningPause`
5. `ProcessEscapeAndBack_OpensAndClosesPauseAndRespectsTouchSettingsModal`
6. `WorldClockManager_DoesNotTickDuringPause`
7. `VolumeSettings_PersistAndApplyToCorrectChannels`
8. `SaveAndReturnToMenu_WhenSceneUnavailable_ResetsStateAndOnDestroyReleasesPause`
