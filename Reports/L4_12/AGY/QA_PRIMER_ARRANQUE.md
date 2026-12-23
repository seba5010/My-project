# QA_PRIMER_ARRANQUE — Revisión del Flujo de Jugador Nuevo (Sin Save)

Fecha: 2026-12-23
Alcance: Revisión estática de código de `00_Boot`, `01_MainMenu`, `03_Prologue`, llegada a `02_Restaurant` y arranque del tutorial de Don Mateo, cubriendo `MainMenuController`, `PrologueController`, `TutorialManager`, `ShopTransitionManager`, `BootManager` y `SaveManager`. (Unity no fue ejecutado por restricción explícita de la tarea.)

---

## 1. Recorrido del Flujo Completo (Jugador Nuevo Sin Save)

1. **`00_Boot` (`BootManager.cs`)**:
   - `BootRoutine()` normaliza `Time.timeScale = 1f`, instancia `SaveManager` si no existe, configura `Application.targetFrameRate` (30/60, por defecto 60) e `Input.multiTouchEnabled = true`, espera `splashDelay` y carga `01_MainMenu` (con fallback seguro si falta en Build Settings).
   - `SaveManager.Awake()` ejecuta `LoadOrCreateData()`, que al no encontrar archivo crea un `SaveData` inicial (`CreateDefaultSave()`) con `hasStartedGame = false`, `prologueCompleted = false`, `restaurantOpen = false`.

2. **`01_MainMenu` (`MainMenuController.cs`)**:
   - `Start()` consulta `SaveManager.Instance.CanContinueGame()`, que retorna `false` porque `hasStartedGame == false`.
   - El botón `continueButton` queda oculto (`SetActive(false)`) y deshabilitado (`interactable = false`).
   - El botón `playButton` ("Jugar") queda habilitado; al pulsarlo sin save activo invoca `StartNewGameAndLoad()` -> `SaveManager.StartNewGame()` -> `RequestScene(SceneAvailability.GetInitialGameplayScene())` -> `03_Prologue`.

3. **`03_Prologue` (`PrologueController.cs`)**:
   - Paso 0: Carta de Don Mateo (`mentorIntroPanel`), avanza a Paso 1 (`OnMentorContinue()`).
   - Paso 1: Ingreso de nombre (`nameInputPanel`, validación 1–20 caracteres), persiste `playerName` y `prologueStep = 2`.
   - Paso 2: Selección de personaje (`characterSelectPanel`, preview `Normal` estricto sin fallback).
   - Paso 3: Confirmación permanente (`confirmCharacterPanel`), bloquea `selectedPlayerCharacterID` y `playerCharacterLocked = true`.
   - Paso 4: Selección de uniforme (`ChefBlack` / `ChefWhite`, o salto a Paso 5 si `UsesStreetClothesOnly`).
   - Paso 5: Bienvenida (`welcomeStoryPanel`) -> `CompletePrologueAndEnterRestaurant()` valida con `CanEnterRestaurant(...)`, fija `prologueCompleted = true`, `hasStartedGame = true`, `restaurantOpen = false`, guarda y transiciona a `02_Restaurant`.

4. **Llegada a `02_Restaurant` y Tutorial de Don Mateo (`RestaurantBootstrap.cs`, `TutorialManager.cs`, `TutorialUI.cs`)**:
   - `RestaurantBootstrap.SetupMVP()` asegura los managers centrales y de campaña (`EnsureCoreManagers()`, `EnsureCampaignSystem()`) y posiciona al avatar del jugador.
   - `TutorialManager.Start()` lee `SaveData`: al ser partida nueva (`tutorialCompleted = false`, `tutorialStep = 0`), activa `isTutorialActive = true`, `currentStep = TutorialStep.HarvestFirstCrop`, registra eventos de progreso y emite `OnTutorialStepChanged` con la instrucción inicial de Don Mateo.

---

## 2. Verificación de Casos Críticos

| Caso | Estado | Resultado / Observación |
| :--- | :--- | :--- |
| **Doble toque en Jugar** | OK | `MainMenuController.OnPlayClicked()` y `RequestScene()` verifican `sceneTransitionRunning`, lo activan de forma síncrona antes de `StartCoroutine(TransitionAndLoad(...))` y deshabilitan los botones con `SetTransitionButtonsInteractable(false)`. |
| **Saltar intro sin dejar personaje sin elegir** | OK | `PrologueController.SkipIntro()` bloquea doble pulsación (`isEnteringRestaurant` + `skipIntroBtn.interactable = false`), selecciona el primer personaje jugable de `availableCharacters` si `selectedCharacter` es nulo, elige uniforme válido (`ChefBlack` → `ChefWhite` → `Normal`), bloquea identidad y entra a `02_Restaurant` con `restaurantOpen = false`. |
| **Botón Atrás de Android en `03_Prologue`** | **Corregido** | **Bug detectado**: `PrologueController.Update()` capturaba `KeyCode.Escape` / `keyboard.escapeKey` como `skipPressed` y llamaba a `SkipIntro()`, saltando la selección de personaje/uniforme hacia el restaurante cuando el usuario pulsaba Atrás en Android. Se separó `EscapeRouter.IsEscapePressedThisFrame()` hacia `HandleBackPressed()`, que retrocede paso a paso (5/4→2, 3→2, 2→1, 1→0) y desde el paso 0 vuelve a `01_MainMenu` sin completar el prólogo. `JoystickButton7` / `Start` sigue llamando a `SkipIntro()`. |
| **Volver al menú y entrar otra vez (managers persistentes y estado)** | OK + **Mejora** | Los managers persistentes (`SaveManager`, `AudioManager`, `ObjectPoolManager`, `FloatingTextManager`, `ChapterEventBridge`, `CharacterAffinityService`, `PreservationManager`, `WorldClockManager`, `MiracleManager`, etc.) poseen guardias de singleton en `Awake()` y comprobaciones previas en `RestaurantBootstrap`. **Bug menor corregido**: `SaveManager.StartNewGame()` no limpiaba el estado estático/PlayerPrefs de `ShopTransitionManager`, pudiendo arrastrar `HasReturnPosition` de una partida previa; ahora invoca `ShopTransitionManager.ResetTransitionStateForTests()`. |
| **Continuar con save corrupto o vacío** | OK | `SaveManager.LoadOrCreateDataCore()` captura excepciones de JSON vacío/corrupto, preserva copia `.corrupt-*`, intenta `.bak` y ante fallo llama `CreateDefaultSave()` (`hasStartedGame = false`), dejando Continuar deshabilitado sin lanzar excepciones. Con un guardado mínimo válido (`hasStartedGame = true`, `prologueCompleted = true`, `currentSceneName = ""`), `GetTargetGameplayScene()` retorna `"02_Restaurant"` sin excepciones. |

---

## 3. Cambios Realizados

- `Assets/_Projet/Scripts/UI/PrologueController.cs`:
  - Separación de `EscapeRouter.IsEscapePressedThisFrame()` (botón Atrás de Android / `Escape`) respecto de `SkipIntro()` (botón Start de gamepad y botón UI `Saltar intro`).
  - Agregado `internal void HandleBackPressed()` para retroceder entre los pasos del prólogo o volver a `01_MainMenu` desde el paso 0.
- `Assets/_Projet/Scripts/Save/SaveManager.cs`:
  - En `StartNewGame()`, se limpia el estado de transición pendiente mediante `ShopTransitionManager.ResetTransitionStateForTests()`.
- `Assets/_Projet/Scripts/Core/Editor/QaPrimerArranqueEditModeTests.cs`:
  - Nuevas pruebas EditMode (`[Category("VDC_QA_PRIMER_ARRANQUE")]`) usando ruta temporal aislada con `SaveManager.SetSaveFilePathForTests(...)` (sin tocar el save real):
    1. `SinSave_MainMenuDeshabilitaContinuar_YJugarIniciaPrologo`
    2. `DobleToqueEnJugar_NoDisparaDobleCarga`
    3. `SaltarIntro_NoDejaPersonajeSinElegir_YBloqueaDobleEntrada`
    4. `BotonAtrasAndroidEnPrologo_RetrocedePasoAPasoSinSaltarARestaurante`
    5. `SaveCorruptoOVacio_RecuperaSinExcepcion_YContinuarMinimoArrancaEnRestaurante`
    6. `ReingresoDesdeMenu_NoDuplicaManagersPersistentes`
    7. `TutorialDonMateo_ArrancaEnPasoInicialSinSave`

---

## 4. Verificación Pendiente en Unity

- Por restricción de la tarea (`NO ejecutes Unity`), las pruebas de `QaPrimerArranqueEditModeTests.cs` no fueron ejecutadas en Unity Test Runner; quedan listas para validación en el editor.
