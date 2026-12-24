# QA_PROLOGO_FLUJO — Informe de Revisión y Correcciones

- **Fecha**: 2026-12-24
- **Alcance revisado**: `00_Boot` (`BootManager`), `01_MainMenu` (`MainMenuController`, `MainMenuVisualController`), `03_Prologue` (`PrologueController`, `PrologueVisualController`), `02_Restaurant` (`RestaurantBootstrap`, `TutorialManager`, `TutorialUI`), `SceneAvailability`, `SaveManager` (solo lectura).
- **Restricciones respetadas**: Sin ejecución de Unity, sin comandos de terminal/git, sin cambios en `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, escenas, arte ni fórmulas. No se reordenaron los mensajes de error existentes de `PrologueController`.

---

## 1. Bugs Confirmados y Corregidos

1. **Escena `03_Prologue` ausente en Build Settings sin aviso al caer a `02_Restaurant`**
   - **Archivo**: `Assets/_Projet/Scripts/Core/SceneAvailability.cs`
   - **Causa**: `SceneAvailability.GetInitialGameplayScene()` devolvía `"02_Restaurant"` silenciosamente cuando `CanLoad("03_Prologue")` era `false`, sin emitir ningún aviso (`Debug.LogWarning`), dificultando detectar builds sin la escena de prólogo.
   - **Corrección**: Se emite `Debug.LogWarning` explícito al hacer fallback a `"02_Restaurant"`.

2. **Saltar la intro o usar Atrás de Android podía dejar `Time.timeScale`, `AudioManager.MenuPaused` o el foco de texto en mal estado, y bloqueaba Atrás en el Paso 1**
   - **Archivo**: `Assets/_Projet/Scripts/UI/PrologueController.cs`
   - **Causa**:
     - En `PrologueController.Update()`, `if (UIInputFocusGuard.IsTextInputFocused && currentStep == 1) return;` se ejecutaba antes de comprobar `EscapeRouter.IsEscapePressedThisFrame()`, impidiendo retroceder con el botón Atrás de Android mientras `nameInputField` tenía foco.
     - `Start()`, `SkipIntro()`, `CompletePrologueAndEnterRestaurant()` y `HandleBackPressed()` (al volver a `01_MainMenu`) no garantizaban `Time.timeScale = 1f`, `AudioManager.MenuPaused = false` ni `UIInputFocusGuard.ReleaseTextFocus()`.
   - **Corrección**:
     - Se evalúa `EscapeRouter.IsEscapePressedThisFrame()` antes del retorno por foco de texto en el paso 1, liberando el foco de texto con `UIInputFocusGuard.ReleaseTextFocus()` antes de llamar a `HandleBackPressed()`.
     - Se asegura `Time.timeScale = 1f`, `AudioManager.MenuPaused = false` y `UIInputFocusGuard.ReleaseTextFocus()` en `Start()`, `SkipIntro()`, `CompletePrologueAndEnterRestaurant()` y el retorno al menú principal en `HandleBackPressed()`.

3. **Animación de apertura de paneles en prólogo acoplada a `Time.deltaTime`**
   - **Archivo**: `Assets/_Projet/Scripts/UI/PrologueVisualController.cs`
   - **Causa**: `PanelOpenRoutine` usaba `Time.deltaTime` en lugar de `Time.unscaledDeltaTime`, a diferencia de `FadeFromBlackRoutine` y `FadeToBlackAndLoadRoutine`.
   - **Corrección**: Se cambió a `Time.unscaledDeltaTime`.

---

## 2. Verificaciones Sin Bug Confirmado (Estado OK)

- **Partida nueva que salta o duplica la intro**: `MainMenuController.StartNewGameAndLoad()` llama a `SaveManager.StartNewGame()` (deja `prologueCompleted = false`, `prologueStep = 0`) y carga `03_Prologue` vía `SceneAvailability.GetInitialGameplayScene()`. `PrologueController.Awake()` mantiene singleton único.
- **Continuar partida existente**: `SaveManager.GetTargetGameplayScene()` solo envía a `03_Prologue` si `!started || !currentSaveData.prologueCompleted`; con prólogo completado va directo a `02_Restaurant`.
- **Selección de protagonista y ayudante**: `PrologueController.OnConfirmCharacter()`, `ConfirmOutfitSelection()` y `CompletePrologueAndEnterRestaurant()` persisten `selectedPlayerCharacterID` y `selectedChefOutfit`, y `RestaurantBootstrap.EnsurePlayerAvatarAndHelper()` + `WorkerManager.ReconcileHelper()` restauran tanto protagonista como ayudante desde `SaveData`.
- **Tutorial vs. fundido de llegada en `02_Restaurant`**: `MainMenuVisualController` y `PrologueVisualController` realizan el fundido a negro en la escena de origen antes de `LoadSceneAsync`; `02_Restaurant` no posee un overlay de fundido de entrada propio que compita con `TutorialManager`/`TutorialUI`.

---

## 3. Archivos Modificados y Creados

- **Modificados**:
  - `Assets/_Projet/Scripts/Core/SceneAvailability.cs`
  - `Assets/_Projet/Scripts/UI/PrologueController.cs`
  - `Assets/_Projet/Scripts/UI/PrologueVisualController.cs`
- **Creados**:
  - `Assets/_Projet/Scripts/Core/Editor/PrologoFlujoEditModeTests.cs`
  - `Reports/L4_12/AGY/QA_PROLOGO_FLUJO.md`

---

## 4. Pruebas EditMode Agregadas (`PrologoFlujoEditModeTests.cs`)

1. `PartidaNueva_ConPrologoDisponible_IniciaEnPrologoPaso0`: Verifica que con `03_Prologue` disponible, `GetInitialGameplayScene()` devuelve `"03_Prologue"` y `ResolveResumeStep` inicia en paso `0`.
2. `PrologoAusenteEnBuildSettings_CaeARestauranteConAviso`: Verifica con `LogAssert.Expect(LogType.Warning, ...)` que la ausencia de `03_Prologue` cae a `"02_Restaurant"` emitiendo aviso.
3. `ContinuarPartidaExistente_ConPrologoCompletado_VaDirectoARestaurante`: Verifica que una partida existente con `prologueCompleted = true` resuelve `"02_Restaurant"`.
4. `SaltarIntro_LimpiaTimeScalePausaYFocoDeTextoYGuardaProtagonista`: Verifica que `SkipIntro()` restaura `Time.timeScale = 1f`, `AudioManager.MenuPaused = false`, libera el foco de texto y persiste protagonista y uniforme en el mock de `SaveManager`.
5. `AtrasDesdePaso0_RestauraTimeScaleYPausaAlVolverAlMenu`: Verifica que `HandleBackPressed()` en paso 0 restaura `Time.timeScale = 1f`, `AudioManager.MenuPaused = false` y transiciona a `"01_MainMenu"`.
6. `SeleccionDeProtagonistaYAyudante_SePreservaEnSaveDataAlLlegar`: Verifica la validación de entrada (`CanEnterRestaurant`) y preservación de `selectedPlayerCharacterID` y `selectedHelperCharacterID` en `SaveData`.

> **Nota**: No se ejecutaron las pruebas ni Unity por restricción explícita de la tarea (sin permisos de terminal ni ejecución de Unity).
