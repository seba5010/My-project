# QA_TRANSICIONES — Auditoría de Transiciones de Escena (Lanzamiento)

**Alcance R37**: `00_Boot` -> `01_MainMenu` -> `03_Prologue` (Partida Nueva) / `02_Restaurant` (Continuar) y Pausa (`02_Restaurant`) -> `01_MainMenu`.

**Archivos editados**:
- `Assets/_Projet/Scripts/Core/BootManager.cs`
- `Assets/_Projet/Scripts/UI/MainMenuController.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` (solo la parte de cambio de escena)
- `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs` (nuevo)

---

## Hallazgos y Correcciones

### 1. `BootManager.cs` (`00_Boot` -> `01_MainMenu`)
- **Hallazgo (`BootManager.cs:15-36` original)**:
  - `BootRoutine()` usaba `new WaitForSeconds(splashDelay)` (tiempo escalado) sin garantizar `Time.timeScale = 1f`, por lo que un `Time.timeScale == 0` residual habría congelado la pantalla de arranque.
  - Llamaba directamente a `SceneManager.LoadScene(nextSceneName)` sin validar `SceneAvailability.CanLoad(nextSceneName)` ni tener fallback/aviso si la escena faltaba en Build Settings, pudiendo dejar pantalla negra sin salida.
  - No tenía guardia `isLoading` ante reentrada.
- **Corrección (`BootManager.cs:21-101`)**:
  - Agregada guardia `isLoading`, asignación explícita `Time.timeScale = 1f` y espera con `WaitForSecondsRealtime(splashDelay)`.
  - Agregado `ResolveNextSceneName()` con verificación `SceneAvailability.CanLoad(nextSceneName)`, fallback a `"01_MainMenu"` si existe, y `ShowMissingSceneNotice()` (canvas de aviso visible) si ninguna escena está disponible en Build Settings.

### 2. `MainMenuController.cs` (`01_MainMenu` -> `03_Prologue` / `02_Restaurant`)
- **Hallazgo 2.1 — Doble carga / botones activos durante transición (`MainMenuController.cs:289-301, 386-405` original)**:
  - `ConfirmNewGame()`, `CancelNewGame()`, `OnOptionsClicked()`, `OnCreditsClicked()` y `OnQuitClicked()` no comprobaban `sceneTransitionRunning`.
  - Si `visualController` o `menuButtonsCanvasGroup` era nulo, o mientras estaba abierto `confirmNewGamePanel`, los botones (`playButton`, `continueButton`, `confirmNewGameBtn`, `cancelNewGameBtn`, etc.) permanecían interactuables durante `FadeToBlackRoutine()`, permitiendo dobles clics y doble sonido/acción.
- **Corrección (`MainMenuController.cs:300-314, 400-443, 738-785`)**:
  - Guardias `if (sceneTransitionRunning) return;` en `ConfirmNewGame()`, `CancelNewGame()`, `OnOptionsClicked()`, `OnCreditsClicked()` y `OnQuitClicked()`.
  - Agregado `SetTransitionButtonsInteractable(bool)` llamado al iniciar `RequestScene()` (`false`) y al revertir un fallo en `TransitionAndLoad()` (`true`, respetando `CanContinueGame()`).

- **Hallazgo 2.2 — Pantalla negra / sin mensaje si la escena falta en Build Settings (`MainMenuController.cs:378-405` original)**:
  - `CanLoadScene()` solo emitía `Debug.LogError(...)` sin mostrar ningún mensaje visible al jugador ni cerrar `confirmNewGamePanel`.
  - Si `SceneManager.LoadSceneAsync(targetScene)` devolvía `null` o lanzaba excepción tras `FadeToBlackRoutine()`, volvía de negro pero sin informar el motivo al usuario ni reactivar los botones.
- **Corrección (`MainMenuController.cs:391-497`)**:
  - Agregado `ShowSceneLoadError(string sceneName)` con modal visible (`SceneErrorModal`) y botón `"VOLVER"` que cierra el aviso y devuelve el foco al menú principal.
  - Invocado tanto cuando `!SceneAvailability.CanLoad(sceneName)` (cerrando `confirmNewGamePanel`) como en la rama de fallo de `TransitionAndLoad()`.

- **Hallazgo 2.3 — `Time.timeScale`, `MenuPaused`, Radio y música al entrar/volver al menú (`MainMenuController.cs:54` original)**:
  - `MainMenuController.Start()` no restablecía `Time.timeScale = 1f` ni `AudioManager.MenuPaused = false`, ni detenía una instancia persistente de `CustomRadioManager` ni aseguraba `AudioManager.ExistingInstance.EnsureMusicPlaying()`.
- **Corrección (`MainMenuController.cs:55-65`)**:
  - `Start()` fija `Time.timeScale = 1f`, `AudioManager.MenuPaused = false`, llama a `CustomRadioManager.Instance?.StopRadio()` y a `AudioManager.ExistingInstance?.EnsureMusicPlaying()`.

### 3. `PauseMenuUI.cs` (`02_Restaurant` Pausa -> `01_MainMenu`)
- **Hallazgo 3.1 — Radio Elqui reanudada al volver al menú y BGM muda (`PauseMenuUI.cs:897-902` original)**:
  - `SaveAndReturnToMenu()` llamaba a `ReleasePause()` sin detener antes `CustomRadioManager.Instance`. Cuando Radio Elqui estaba sonando antes de pausar, `ReleasePause()` llamaba `radio.SetMenuPaused(false)` y reanudaba la radio en `01_MainMenu`, manteniendo bloqueada la música del menú (`BlocksGameMusic == true`).
- **Hallazgo 3.2 — Doble clic, `Time.timeScale`, guardado y escena faltante (`PauseMenuUI.cs:897-902` original)**:
  - No había guardia `isReturningToMenu` ni bloqueo de `saveMenuButton`.
  - Si `SaveManager.SaveGame()` lanzaba una excepción, no se ejecutaba `ReleasePause()` ni se restauraba `Time.timeScale = 1f`.
  - No verificaba `SceneAvailability.CanLoad("01_MainMenu")` antes de llamar `SceneManager.LoadScene("01_MainMenu")`.
- **Corrección (`PauseMenuUI.cs:20, 62-63, 347-348, 895-924`)**:
  - Agregada guardia `isReturningToMenu` y bloqueo/restauración de `saveMenuButton`.
  - `SaveManager.SaveGame()` protegido en `try/catch` antes de salir.
  - Verificación de `VillaDelChef.Core.SceneAvailability.CanLoad(MainMenuSceneName)` con mensaje visible en `Subtitle` si falta en Build Settings.
  - `Phone.CustomRadioManager.Instance?.StopRadio()` ejecutado **antes** de `ReleasePause()`, seguido de `Time.timeScale = 1f` incondicional y `SceneManager.LoadScene(MainMenuSceneName)`.

### 4. Verificación de `DontDestroyOnLoad` y Guardado previo al Menú
- `BootManager.cs:29-33` y `MainMenuController.cs:68-72` solo instancian `SaveManager` si `SaveManager.Instance == null`; `SaveManager.Awake()` (`SaveManager.cs:238-242`) destruye únicamente el componente duplicado (`Destroy(this)`).
- `AudioManager.Awake()` (`AudioManager.cs:89-118`) fusiona clips y destruye duplicados entrantes.
- `PauseMenuUI` no usa `DontDestroyOnLoad` y se destruye al salir de `02_Restaurant`.
- `SaveAndReturnToMenu()` ejecuta `SaveManager.Instance.SaveGame()` antes de detener la radio, liberar la pausa y cargar `01_MainMenu`.

---

## Pruebas EditMode Agregadas
- `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs` (`[Category("VDC_QA_TRANSICIONES")]`):
  1. `BootManager_ResolveNextSceneName_FallsBackAndShowsNotice_WhenMissing`
  2. `MainMenuController_RequestScene_LocksButtonsAndPreventsDoubleLoad`
  3. `MainMenuController_CanLoadScene_ShowsErrorModal_WhenSceneUnavailable`
  4. `PauseMenuUI_SaveAndReturnToMenu_ResetsTimeScale_SavesAndHandlesMissingMenu`
  5. `MainMenuController_Start_ResetsTimeScale_MenuPaused_AndDoesNotDuplicateSaveManager`

- **Estado de ejecución**: `NOT_RUN` (prohibición de ejecutar Unity en esta sesión).
