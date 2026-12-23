# REV_PROLOGO_FLUJO — Revisión flujo prólogo (código)

**Alcance (únicos archivos editados):**
- `Assets/_Projet/Scripts/UI/PrologueController.cs`
- `Assets/_Projet/Scripts/UI/PrologueVisualController.cs`
- `Assets/_Projet/Scripts/Core/SceneAvailability.cs` (revisado; sin cambios)

**No ejecuté Unity.** No se tocaron escenas, SaveData, arte, fórmulas de precios/tiempos ni QuestSO. No se usó git. Verificación por inspección de código + búsqueda de usos en `Assets/_Projet/Scripts/Core/Editor/`.

## Flujo revisado (código)

- **Menú principal → partida nueva:** `MainMenuController.StartNewGameAndLoad()` (`Assets/_Projet/Scripts/UI/MainMenuController.cs:359-366`) llama `SaveManager.StartNewGame()` y carga `SceneAvailability.GetInitialGameplayScene()`.
- **Inicio de partida nueva:** `SaveManager.StartNewGame()` (`Assets/_Projet/Scripts/Save/SaveManager.cs:1266-1295`) pone `hasStartedGame=true`, `prologueCompleted=false`, guarda.
- **Escena inicial:** `SceneAvailability.GetInitialGameplayScene()` (`Assets/_Projet/Scripts/Core/SceneAvailability.cs:10-13`) devuelve `03_Prologue` si `CanLoad("03_Prologue")`, si no `02_Restaurant`.
- **Continuar partida:** `MainMenuController.OnContinueClicked()` (`MainMenuController.cs:269-278`) usa `SaveManager.GetTargetGameplayScene()`.
- **Partida guardada no repite prólogo:** `SaveManager.GetTargetGameplayScene()` (`SaveManager.cs:1230-1247`) devuelve prólogo solo si no hay save iniciada o `!prologueCompleted`; si está completado devuelve `02_Restaurant` (o `05_Vicuna` solo si config/escena lo permiten). Además `PrologueController.Start()` (`PrologueController.cs:133-148`) redirige de inmediato si `save.prologueCompleted` es true (y normaliza `hasStartedGame` si faltaba).
- **Prólogo → restaurante:** `CompletePrologueAndEnterRestaurant()` (`PrologueController.cs:999-1045`) valida identidad/outfit (`CanEnterRestaurant`), guarda `prologueCompleted=true`, `hasStartedGame=true`, `currentSceneName=02_Restaurant`, `prologueStep=5`, `restaurantOpen=false` y llama `TransitionToTargetScene(restaurantSceneName)`.
- **Elección de personaje:** pasos 2-4 en `PrologueController` (selección + confirmación + outfit). Personajes solo-calle se resuelven con `CharacterOutfit.Normal` y saltan a paso 5 (`PrologueController.cs:828-857, 870-874`).

## Hallazgos

### 1) REAL — Botón "Saltar intro" no tenía atajo de teclado/gamepad (solo click/táctil UI)
- **Evidencia:** `PrologueController.Update()` solo procesaba avance narrativo (Enter/Espacio/Submit/JoystickButton0/gamepad south) en pasos 0/5 (`PrologueController.cs:202-264` antes del cambio). No había ruta para saltar intro por teclado/gamepad. La navegación de gamepad solo llegaba al botón saltar desde el paso 5 (`ConfigureButtonNavigation`, `PrologueController.cs:1351-1363`).
- **Impacto:** en PC/gamepad el botón saltar no era accionable por teclado y en gamepad no era alcanzable en pasos 0-4.
- **Corrección (mínima):** en `PrologueController.Update()` se añadió hotkey global de salto (con guards de `isEnteringRestaurant`, foco de texto y `lastAdvanceFrame`): `Escape` / `JoystickButton7` y `gamepad.startButton` bajo `ENABLE_INPUT_SYSTEM` (`PrologueController.cs:209-218`). El click/táctil del botón existente se mantiene.

### 2) REAL (robustez) — Doble pulsación rápida de "Saltar intro" podía reentrar lógica antes del bloqueo final
- **Evidencia:** `SkipIntro()` comprobaba `isEnteringRestaurant` pero no deshabilitaba el botón ni bloqueaba reentradas mientras resolvía defaults/personaje antes de `CompletePrologueAndEnterRestaurant()` (`PrologueController.cs:610-676`).
- **Riesgo:** doble invocación rápida podía repetir lógica/SFX y competir con la transición. La carga real ya tenía defensa en `PrologueVisualController.TransitionToScene()` (`isTransitioning`) (`PrologueVisualController.cs:179-189`) y la prueba `PrologoCargaSeguraEditModeTests.DoblePulsacionTransitionToScene_EvitaDobleEjecucion` cubre ese guard.
- **Corrección (mínima):** `SkipIntro()` deshabilita `skipIntroBtn` al entrar y lo rehabilita solo en retorno temprano por falta de outfit jugable o si `CompletePrologueAndEnterRestaurant()` rechaza la entrada (`PrologueController.cs:610-676`).

### 3) REAL — Ruta de carga inmediata podía congelar el prólogo si la escena destino no era cargable
- **Evidencia:** `TransitionToTargetScene()` usaba `SceneManager.LoadScene(targetScene)` directo en ruta inmediata/sin visual (`PrologueController.cs:1100-1118` antes del cambio). `Start()` marcaba `isEnteringRestaurant=true` y retornaba al redirigir partidas con prólogo completado (`PrologueController.cs:133-148` antes del cambio). Si la escena fallaba/no estaba disponible, no había fallback ni restauración de estado.
- **Impacto:** pantalla congelada/negra lógica (sin interacción, `Update` bloqueado por `isEnteringRestaurant`).
- **Corrección (mínima):** `TransitionToTargetScene()` resuelve escena cargable con `SceneAvailability.CanLoad` (`02_Restaurant`/`01_MainMenu` como respaldo), registra warning, restaura estado con `ResetEntryStateForRetry()` y muestra error (`PrologueController.cs:1100-1146`). `Start()` solo retorna si la redirección realmente queda en curso; si falla, cae a inicialización normal del prólogo (`PrologueController.cs:133-149`).

### 4) REAL (UX de recuperación) — Restauración tras fallo de transición forzaba visible el botón "Abrir mi restaurante"
- **Evidencia:** `PrologueVisualController.RestoreOverlayAndRetryButton()` reactivaba `enterRestaurantBtn` siempre (`PrologueVisualController.cs:306-335` antes del cambio). `ResetEntryStateForRetry()` también lo forzaba activo (`PrologueController.cs:1032-1042` antes del cambio).
- **Impacto:** tras fallo de carga desde pasos no finales, podía mostrarse un CTA de paso 5 fuera de contexto.
- **Corrección (mínima):** `RestoreOverlayAndRetryButton()` delega en `ResetEntryStateForRetry()` (`PrologueVisualController.cs:306-322`) y `ResetEntryStateForRetry()` solo muestra `enterRestaurantBtn` cuando `currentStep == 5` (`PrologueController.cs:1047-1057`).

## Comprobaciones sin bug confirmado (no cambiadas)

- **Doble carga de escena por doble tap en "Abrir mi restaurante":** protegido por `isEnteringRestaurant` en `OnEnterRestaurant/CompletePrologueAndEnterRestaurant` (`PrologueController.cs:1006-1045`) y por `isTransitioning` en `PrologueVisualController.TransitionToScene()` (`PrologueVisualController.cs:179-189`). Cubierto por `PrologoCargaSeguraEditModeTests`.
- **Tap/click en botón saltar:** el botón se crea con `Image.raycastTarget=true` y se engancha en `HookUIEvents()` (`PrologueController.cs:1110-1140, 417-422, 1305-1323`). `Update()` ignora taps que caen sobre botones (`IsPointerOverAnyButton`).
- **Texto Vicuña/ciudad prometiendo viaje:** no se encontraron menciones a Vicuña/ciudad en los 3 archivos revisados; solo "villa" en nombres de asset/variable de fondo visual y "ropa de calle" en copy de personaje.
- **Audio tras escena:** no hay reproducción de audio específica del prólogo salvo clicks SFX puntuales y `AudioManager.EnsureMusicPlaying()` (`PrologueVisualController.cs:73-78`). No se detectó audio en loop iniciado por estos scripts.
- **Cierre de app durante prólogo:** hay guardado incremental. `SaveManager.StartNewGame()` deja save iniciada no completada (`SaveManager.cs:1288-1294`). El prólogo guarda en paso 1 (`OnMentorContinue`), nombre/paso 2 (`OnSubmitName`), confirmación de personaje (paso 4/5 según outfit) y selección de outfit marca `prologueCompleted=true` (`PrologueController.cs:674-680, 735-743, 831-845, 956-966`). Si se cierra antes de completar, `GetTargetGameplayScene()` devuelve prólogo; si se cierra tras completar outfit/entrada (ya guardado), devuelve restaurante y `Start()` redirige.

## Pendientes fuera de alcance (no editados)

- No revisé/edité la escena `03_Prologue.unity` ni la configuración de build/UI en Unity Editor; la validación final requiere correr el flujo en Android/PC en Unity como indicó la tarea.
- `SceneAvailability.cs` no requirió cambios: la lógica de `03_Prologue` como escena inicial ya estaba correcta.
- No ejecuté tests EditMode/PlayMode en Unity (prohibido ejecutar Unity en esta tarea). Los tests de editor relacionados con estos métodos existen (`PrologoCargaSeguraEditModeTests`, `PrologoMejorasEditModeTests`, `AndroidSoloRestauranteEditModeTests`) y no se cambiaron firmas usadas por ellos.
