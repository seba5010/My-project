# QA_PAUSA_AJUSTES — Menú de Pausa y Pantalla de Ajustes (`02_Restaurant`, PC y Android)

- **Fecha**: 2026-12-23
- **Alcance**: Revisión estática de código y pruebas EditMode sobre `PauseMenuUI`, `PhoneUIController` (`ShowAjustes`), `EscapeRouter`, `AudioManager`, `WorldClockManager`, `SaveManager`, `CookingStation`, `ApplianceWorkstation`, `CustomerController`, `DayNightClockUI` y `RestaurantHUDPresentation`.
- **Restricciones respetadas**: Sin ejecutar Unity, sin comandos git destructivos/de escritura, sin modificar arte/escenas/`SaveData`/`CustomerManager`/`WorkerManager`/`CharacterSO`/`QuestManager`/fórmulas de economía.

## Tabla de Verificación

| # | Punto Verificado | Estado | Evidencia en Código |
|---|---|---|---|
| 1 | Pausar detiene reloj, clientes, cocción y audio; reanudar los restaura sin saltos de tiempo | **APROBADO** | `PauseMenuUI.Pause()` fija `Time.timeScale = 0f`, `AudioManager.MenuPaused = true` (`AudioListener.pause = true`), `PauseMusic()`, `PauseSFX()` y `CustomRadioManager.SetMenuPaused(true)`. `WorldClockManager`, `CookingStation` y `ApplianceWorkstation` avanzan con `Time.deltaTime`; `CustomerController` protege `TrackMusicEnjoyment` con `Time.timeScale > 0f`. `ReleasePause()` restaura `Time.timeScale = 1f`, `MenuPaused = false`, `ResumeMusic()`, `ResumeSFX()` y `SetMenuPaused(false)`. |
| 2 | Ajustes de volumen de música y efectos se guardan y se aplican al reabrir el juego | **APROBADO** | `PhoneUIController.ShowAjustes()` expone `MusicVolumeSlider`, `RadioVolumeSlider` y `SfxVolumeSlider` (`SetMusicVolumeSetting` / `SetSfxVolumeSetting`), escribiendo en `AudioManager` (`SetMusicVolume` / `SetSFXVolume`), `SaveData` y `SaveManager.MarkDirty()`. `PauseMenuUI` expone `MusicVolumeRow` y `RadioVolumeRow`. Al reabrir, `AudioManager.Start()` lee `SaveData.musicVolume` y `SaveData.sfxVolume` y los aplica a `musicSource` y `sfxSource`. |
| 3 | Botón atrás de Android y tecla ESC cierran primero el panel abierto y luego abren o cierran la pausa, sin doble acción | **APROBADO** | `EscapeRouter` aplica prioridades (`Dialog: 60` > `Kitchen: 50` > `Phone: 40` > `Panel: 30` > `Pause: 20`) y guarda de frame único (`consumedFrame == Time.frameCount`). `PauseMenuUI.ProcessEscapeAndBack()` no abre pausa si hay paneles/teléfono/cocina activos; estando en pausa, cierra primero el modo edición táctil o `touchSettingsModalRoot` antes de reanudar. |
| 4 | Guardar y salir al menú no deja managers duplicados al volver a entrar | **APROBADO** | `PauseMenuUI.SaveAndReturnToMenu()` guarda (`SaveManager.SaveGame()`), detiene radio, libera pausa y carga `01_MainMenu`. `PauseMenuUI` no usa `DontDestroyOnLoad` (se destruye al salir y se recrea limpio al reentrar); `AudioManager`, `WorldClockManager`, `SaveManager`, `ContextualTutorialManager`, `RecipeDiscoveryService`, `RecipeExperimentService`, `SecretRecipeQuestHooks`, `OrderBoardInitializer` y `PhoneUIController` destruyen duplicados en `Awake()` o validan instancia previa. |
| 5 | Textos mínimo 14 pt, sin cuadros blancos (R27) y sin solapes con el reloj (R28) | **APROBADO** | Todos los `Text` de `PauseMenuUI` (14–34 pt, incluido `TouchSettingsModalRoot`) y `PhoneUIController.ShowAjustes()` (15–16 pt) cumplen `>= 14 pt`. Todos los fondos/botones usan sprites 9-slice o colores temáticos no blancos. `PauseMenuUI.PauseReservePixels` reserva `(104 + 16) * scale` px y `RestaurantHUDPresentation` ubica `DayNightClockUI` en `width - margin - pauseReserve - clockWidth` sin solape. |

## Cambios Realizados

- **Correcciones de código de producción**: Ninguna requerida (no se detectaron bugs reales en los 5 puntos revisados).
- **Pruebas EditMode agregadas**:
  - `Assets/_Projet/Scripts/Core/Editor/QaPausaAjustesEditModeTests.cs` (`VDC_QA_PAUSA_AJUSTES`): 5 pruebas que cubren los puntos 1 al 5. (Nota: no ejecutadas porque la instrucción prohíbe ejecutar Unity).
