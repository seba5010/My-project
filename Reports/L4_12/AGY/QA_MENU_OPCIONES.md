# QA_MENU_OPCIONES — Revisión de flujo 00_Boot -> 01_MainMenu -> 03_Prologue -> 02_Restaurant y opciones

## 1. Resumen de revisión
Se auditó el código de:
- `Assets/_Projet/Scripts/Core/BootManager.cs`
- `Assets/_Projet/Scripts/Core/SceneAvailability.cs`
- `Assets/_Projet/Scripts/UI/MainMenuController.cs`
- `Assets/_Projet/Scripts/UI/MainMenu/MainMenuVisualController.cs`
- `Assets/_Projet/Scripts/UI/MainMenu/MainMenuJuiceController.cs`
- `Assets/_Projet/Scripts/UI/PrologueController.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs`
- `Assets/_Projet/Scripts/Managers/AudioManager.cs`
- `Assets/_Projet/Scripts/Save/SaveManager.cs`
- `ProjectSettings/EditorBuildSettings.asset`

### Escenas en EditorBuildSettings
Las escenas del flujo principal (`00_Boot`, `01_MainMenu`, `03_Prologue`, `02_Restaurant`) y las complementarias (`02_Restaurant_Plaza`, `04_ShopInterior`, `05_Vicuna`) están habilitadas (`enabled: 1`) en `ProjectSettings/EditorBuildSettings.asset` y existen en `Assets/_Projet/Scenes/`.

### Idioma
No existe selector de idioma ni sistema de localización implementado en menús, opciones ni `SaveData` (el juego está íntegramente en español).

### Botón Continuar y Salir en Android
- `MainMenuController.Start` oculta `continueButton` cuando `SaveManager.CanContinueGame()` es `false` y lo habilita cuando `hasStartedGame == true`.
- `MainMenuController.Start` oculta `quitButton` en Android/iOS; en Android, `MainMenuController.HandleBackPressed` cierra modales activos y en la raíz llama a `OnQuitClicked()` (`Application.Quit()`). `PauseMenuUI.QuitGame()` guarda con `SaveBeforeQuit()` y llama a `Application.Quit()`.

---

## 2. Bugs confirmados y corregidos

1. **Botón de pantalla completa creado/visible en móvil (`MainMenuController.cs`)**
   - `ConfigureFullscreenSelector()` llamaba incondicionalmente a `EnsureFullscreenSelector()`, creando `FullscreenBtn` dentro de `optionsPanel` también en Android/iOS (a diferencia de `PauseMenuUI`, que lo omite en móvil).
   - **Corrección**: En `ConfigureFullscreenSelector()`, si `Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer`, se oculta `fullscreenToggleButton` si existe y se retorna sin crear el botón.

2. **Volver a pantalla completa no restauraba resolución nativa en PC (`MainMenuController.cs`, `PauseMenuUI.cs`)**
   - Al pasar a modo ventana se fijaba `1280x720`, pero al volver a `FullScreenWindow` solo se cambiaba `Screen.fullScreenMode`, dejando el backbuffer en `1280x720` en lugar de la resolución del monitor.
   - **Corrección**: En `MainMenuController.ToggleFullscreenMode()` y `PauseMenuUI.ToggleFullscreen()`, al entrar en `FullScreenWindow` se llama `Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow)` cuando `Display.main` reporta dimensiones válidas.

3. **Cambio de FPS (30/60) no marcaba el guardado como dirty (`MainMenuController.cs`)**
   - Los listeners de `fpsToggle30Button` y `fpsToggle60Button` actualizaban `CurrentSave.targetFrameRate` sin llamar a `MarkDirty()`, por lo que salir con `OnQuitClicked()` (que guarda solo si `isSaveDirty`) no persistía el cambio.
   - **Corrección**: Ambos listeners llaman ahora a `MarkDirty()`.

4. **Nueva partida heredaba claves legadas de volumen en PlayerPrefs (`SaveManager.cs`)**
   - `SaveManager.StartNewGame()` reiniciaba `SaveData.musicVolume` y `sfxVolume` a `1f` y actualizaba `AudioManager`, pero no borraba `VDC_MusicVolume` ni `VDC_SfxVolume` de `PlayerPrefs`. Como `PhoneUIController.GetSavedMusicVolume()` / `GetSavedSfxVolume()` recurren a `PlayerPrefs` cuando `SaveData` vale `1f`, la UI de pausa/teléfono mostraba el volumen de la partida anterior.
   - **Corrección**: `SaveManager.ClearNewGameTutorialPreferences()` (invocado por `StartNewGame()`) elimina también `VDC_MusicVolume` y `VDC_SfxVolume`.

---

## 3. Pruebas EditMode agregadas
Archivo creado: `Assets/_Projet/Scripts/Core/Editor/MenuOpcionesEditModeTests.cs` (`[Category("VDC_QA_MENU_OPCIONES")]`, usando `MockSaveManager` y rutas temporales sin `DontDestroyOnLoad` ni tocar el save real):
- `EditorBuildSettings_IncluyeEscenasDelFlujoPrincipal`
- `BootManager_ResuelveMainMenuComoSiguienteEscena`
- `MainMenu_ContinuarReflejaEstadoDePartida`
- `StartNewGame_ReiniciaEstadoYLimpiaPrefsLegadasDeVolumen`
- `FpsToggle_MarcaSaveDirtyParaPersistirAlSalir`
- `NextFullscreenMode_AlternaEntreVentanaYPantallaCompleta`
- `Prologue_ResolveResumeStepYCanEnterRestaurant_ValidanIdentidad`

*(Unity no fue ejecutado por restricción de la tarea; las pruebas quedaron compiladas mediante Roslyn).*

---

## 4. Resultado de `python Reports/Dispatch/precompila.py`
- `Assembly-CSharp`: **0 errores** (7 archivos nuevos).
- `Assembly-CSharp-Editor`: **6 errores** preexistentes en un archivo ajeno a esta tarea (`Assets/_Projet/Scripts/Core/Editor/GuardadoIdaVueltaEditModeTests.cs` líneas 169, 170, 185, 186 por `StoryEpisodeState.storyId` / `currentState` / `StoryState`). `MenuOpcionesEditModeTests.cs` compiló sin errores. Al detenerse en `Assembly-CSharp-Editor`, `precompila.py` no llegó a ejecutar las pasadas `Jugador-PC` y `Jugador-Android`.
