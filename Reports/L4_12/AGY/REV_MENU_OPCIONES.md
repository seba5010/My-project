# REV_MENU_OPCIONES — Revisión crítica (QA_MENU_OPCIONES)

## Alcance revisado
- `Reports/L4_12/AGY/QA_MENU_OPCIONES.md`
- `Assets/_Projet/Scripts/UI/MainMenuController.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/Save/SaveManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/MenuOpcionesEditModeTests.cs`

Verificaciones de soporte (solo lectura/grep):
- Usos runtime de `VDC_MusicVolume` / `VDC_SfxVolume`: `Assets/_Projet/Scripts/Managers/AudioManager.cs` (migración legacy en `Start`/`ResolveInitialVolume`), `Assets/_Projet/Scripts/Save/SaveManager.cs` (`ClearNewGameTutorialPreferences`), `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs` (`GetSavedMusicVolume/SfxVolume`, `SetMusicVolumeSetting/SetSfxVolumeSetting`). No hay otros consumidores runtime en `Assets/_Projet/Scripts`.
- Firmas afectadas (`ToggleFullscreenMode` en MainMenu, `ToggleFullscreen` en PauseMenu, `StartNewGame/ClearNewGameTutorialPreferences` en SaveManager) no tienen usos externos en `Assets/_Projet/Scripts/Core/Editor/` que dependan de la firma; solo llamadas internas/por UI.

No ejecuté Unity ni pruebas en Editor (restricción de la tarea). No se modificó `SaveData`, fórmulas, arte ni escenas.

## Hallazgos solicitados

### 1) `Screen.SetResolution` con `Display.main` en editor / multiscreen — BUG CONFIRMADO (corregido)
**Evidencia:** antes del cambio, ambos toggles usaban `Display.main.systemWidth/systemHeight` para volver a pantalla completa:
- `MainMenuController.ToggleFullscreenMode()` (`Assets/_Projet/Scripts/UI/MainMenuController.cs`, antes de la corrección).
- `PauseMenuUI.ToggleFullscreen()` (`Assets/_Projet/Scripts/UI/PauseMenuUI.cs`, antes de la corrección).

**Riesgo real:** `Display.main` apunta a la pantalla principal del sistema, no necesariamente a la pantalla donde está la ventana del juego. En configuración multimonitor podía aplicar una resolución ajena al display actual. En Editor el uso de resolución del display principal también es innecesariamente frágil para el Game View.

**Corrección mínima aplicada:** reemplazo por `Screen.currentResolution` (resolución del display actual) con fallback a `Screen.fullScreenMode = FullScreenMode.FullScreenWindow` solo si la resolución reportada no es válida. No se tocó la ruta de ventana (sigue usando `1280x720` windowed como antes).

### 2) Botón de pantalla completa oculto en móvil pero referenciado después (NullReference) — NO CONFIRMADO
**Evidencia:** `MainMenuController.ConfigureFullscreenSelector()` oculta `fullscreenToggleButton` y retorna en Android/iOS, sin crear ni suscribir listener. `OnOptionsClicked()` pasa `fullscreenToggleButton` como fallback a `SelectUiButton(closeOptionsButton, fullscreenToggleButton)`, pero `SelectUiButton` protege null/inactivo/no interactable antes de seleccionar. `RefreshFullscreenSelectorLabel()` también es null-safe. `ToggleFullscreenMode()` no dereferencia el botón.
**Resultado:** no hay NRE confirmado; no se cambió código.

### 3) `MarkDirty()` en FPS que dispare guardados en momentos malos — NO CONFIRMADO como bug introducido
**Evidencia:** los listeners de 30/60 FPS marcan `CurrentSave.targetFrameRate` y llaman `MarkDirty()`. `MarkDirty()` marca dirty para autosave (mismo patrón usado por `AudioManager.SetMusicVolume/SetSFXVolume`, que también llaman `MarkDirty()` para persistencia A6). `OnQuitClicked()` ya guardaba solo si `isSaveDirty`; el cambio alinea FPS con ese contrato.
**Resultado:** no se observó guardado inmediato ni ruta de corrupción; es consistente con el patrón existente. No se cambió código.

### 4) Borrar `VDC_MusicVolume` y `VDC_SfxVolume` en nueva partida rompiendo volumen en otra parte — NO CONFIRMADO
**Evidencia de usos:** solo AudioManager (migración legacy), SaveManager (limpieza en nueva partida) y PhoneUIController (fallback lectura/escritura compat). `AudioManager.ResolveInitialVolume` consume/elimina la clave legacy al migrar a `SaveData`; `PhoneUIController.GetSaved*Volume()` usa PlayerPrefs solo como fallback cuando `SaveData` está en default `1f` o falta contexto. `StartNewGame()` reinicia `SaveData.musicVolume/sfxVolume` a `1f` y aplica a `AudioManager.ExistingInstance`; borrar las claves evita que un PlayerPrefs viejo (de partida anterior) gane sobre el default de nueva partida en la UI.
**Resultado:** la eliminación es coherente con el reset de partida y no rompe los consumidores encontrados. No se cambió código.

### 5) Pruebas frágiles — BUG CONFIRMADO en test (corregido)
**Evidencia:** `MainMenu_ContinuarReflejaEstadoDePartida` invocaba `Start()` dos veces sobre la misma instancia de `MainMenuController`. Eso registraba listeners duplicados y relanzaba la coroutine de limpieza de labels, haciendo la prueba más frágil y con efectos secundarios innecesarios.

**Corrección mínima aplicada:** el segundo escenario usa una instancia fresca de menú (se destruye la primera y se crea otra) para mantener el mismo assertion sin duplicar wiring.

## Cambios realizados
- `Assets/_Projet/Scripts/UI/MainMenuController.cs`: toggle fullscreen usa `Screen.currentResolution` en vez de `Display.main`.
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`: toggle fullscreen usa `Screen.currentResolution` en vez de `Display.main`.
- `Assets/_Projet/Scripts/Core/Editor/MenuOpcionesEditModeTests.cs`: evita doble `Start()` sobre la misma instancia en `MainMenu_ContinuarReflejaEstadoDePartida`.

## No corregido / pendiente (no bugs confirmados o fuera de alcance)
- No se agregó prueba de plataforma móvil para el hide de fullscreen (requeriría contexto de plataforma/editor test más específico; no era bug confirmado).
- La ruta windowed sigue fijando `1280x720` (comportamiento preexistente, no introducido por este cambio).
- No se ejecutó compilación Unity/PlayMode/EditMode en Unity por restricción de la tarea.
