# QA_ARRANQUE_ESCENAS — Auditoría de Arranque y Transición de Escenas

**Fecha:** 2026-12-24  
**Ámbito:** `00_Boot` → `01_MainMenu` → (`03_Prologue` →) `02_Restaurant` (Partida Nueva, Continuar Partida, y retorno al menú desde `PauseMenuUI` con reingreso).

---

## 1. Resumen del Recorrido Auditado

1. **Arranque (`00_Boot.unity`)**:
   - `BootManager.Start()` inicializa `Time.timeScale = 1f`, crea `SaveManager` (`DontDestroyOnLoad`) si no existe, aplica `targetFrameRate` desde `CurrentSave` y carga `01_MainMenu`.
2. **Menú Principal (`01_MainMenu.unity`)**:
   - La escena contiene `SaveManager` (descartado en `Awake` por F01 si ya existe desde `00_Boot`) y `AudioManager` (`DontDestroyOnLoad`, `backgroundMusic = cozy_restaurant_bgm`).
   - `MainMenuController.Start()` restablece `Time.timeScale = 1f`, `AudioManager.MenuPaused = false`, detiene `CustomRadioManager` si estuviera activo y llama `AudioManager.ExistingInstance.EnsureMusicPlaying()`.
   - **Partida Nueva**: `StartNewGameAndLoad()` llama `SaveManager.StartNewGame()`, `ResetStaticAndNoticeStateForNewGame()` y transiciona a `SceneAvailability.GetInitialGameplayScene()` (`03_Prologue` si disponible, o `02_Restaurant`).
   - **Continuar Partida**: `OnContinueClicked()` llama `SaveManager.GetTargetGameplayScene()` (va directo a `02_Restaurant` si `prologueCompleted == true`, o retoma `03_Prologue` si no se completó).
3. **Prólogo (`03_Prologue.unity`)**:
   - `PrologueManagers` contiene `AudioManager` y `SaveManager`; ambos detectan que ya existe instancia persistente y se destruyen como componente (`Destroy(this)`) sin destruir el GameObject compartido.
   - Al completar el prólogo, `PrologueController` guarda y transiciona a `02_Restaurant`.
4. **Restaurante (`02_Restaurant.unity`)**:
   - `AudioManager` de la escena detecta el singleton previo, copia los clips SFX no nulos al singleton y destruye el duplicado.
   - `--- GAME SYSTEMS ---` contiene `RestaurantBootstrap`, `SaveManager` (descartado en `Awake` si ya viene de `00_Boot`), `EconomyManager` (sin `DontDestroyOnLoad`, vive en la escena) y otros sistemas de escena.
   - `RestaurantBootstrap.EnsureCoreManagers()` y `EnsureCampaignSystem()` verifican si ya existen los managers (`FindAnyObjectByType` / `Instance`) antes de crearlos, evitando duplicación al reingresar desde el menú.
5. **Retorno al Menú desde Pausa (`PauseMenuUI.SaveAndReturnToMenu`)**:
   - Guarda la partida, detiene `CustomRadioManager`, libera la pausa (`ReleasePause()`, `Time.timeScale = 1f`) y carga `01_MainMenu`.

---

## 2. Verificación por Puntos Críticos

| Punto Auditado | Estado | Observación |
|---|---|---|
| **Managers duplicados (`SaveManager`, `AudioManager`, `EconomyManager`, `WorldClockManager`)** | OK | `SaveManager`, `AudioManager` y `WorldClockManager` destruyen duplicados en `Awake`. `EconomyManager` vive en `02_Restaurant` (sin `DontDestroyOnLoad`) y destruye duplicados si existieran. |
| **Managers recreados por `RestaurantBootstrap`** | OK | `EnsureCoreManagers()` y `EnsureCampaignSystem()` comprueban `Instance` / `FindAnyObjectByType` antes de instanciar. |
| **Suscripciones acumuladas (`SceneManager.sceneLoaded` / `GameEvents`)** | OK / Corregido | Los hooks estáticos usan patrón `-=` seguido de `+=` y los `DontDestroyOnLoad` desuscriben en `OnDisable`/`OnDestroy`. Se añadieron suscripciones limpias en `ServiceRecoveryPresenter`, `ContextualTutorialManager` y `WorkerSupplyMonitor`. |
| **Música del menú sonando en el restaurante** | OK | Tanto `01_MainMenu` como `02_Restaurant` comparten el mismo `AudioManager` persistente y el mismo BGM (`cozy_restaurant_bgm`), y `AudioManager.Awake` reemplaza el clip si la nueva escena define otro distinto. No hay `AudioSource` extra de menú con clip propio. |
| **Referencias a objetos destruidos / UI residual tras volver al menú desde la pausa** | Corregido (6 bugs) | Detallados en la Sección 3. |

---

## 3. Bugs Reales Confirmados y Corregidos

1. **`ServiceRecoveryPresenter` mantenía referencia a `CustomerController` destruido y panel abierto al volver al menú**  
   - **Archivo:** `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs`  
   - **Causa:** `ServiceRecoveryPresenter` usa `DontDestroyOnLoad`, pero no escuchaba `SceneManager.sceneLoaded`. Al volver a `01_MainMenu` desde `PauseMenuUI`, `_currentCustomer` quedaba apuntando a un objeto destruido de `02_Restaurant` y `panelRoot` podía permanecer visible sobre el menú.  
   - **Corrección:** Suscripción idempotente a `SceneManager.sceneLoaded` (desuscrita en `OnDestroy`) que invoca `ResetForSceneExit()` al cargar cualquier escena distinta de `02_Restaurant`/`Restaurant`, cerrando el panel y limpiando `_currentCustomer`, `_currentRecipe`, `_missingIngredientId` y `_currentOptions`.

2. **`ContextualTutorialManager` podía mostrar banners de gameplay sobre `01_MainMenu` o `03_Prologue`**  
   - **Archivo:** `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs`  
   - **Causa:** `CanShowContextualBanner()` comprobaba UIs exclusivas del restaurante (`TutorialManager`, `TutorialUI`, `HelperIntroDialogUI`, `PhoneUIController`), que son `null` en menú/prólogo. Si quedaban banners en cola al volver al menú, se disparaban en `01_MainMenu` y marcaban la preferencia `PlayerPrefs` como vista.  
   - **Corrección:** `CanShowContextualBanner()` bloquea las escenas `00_Boot`, `01_MainMenu` y `03_Prologue`, y `HandleSceneLoaded` vacía `pendingBanners` y `pendingKeys` al entrar en ellas.

3. **`WorkerSupplyMonitor` podía dejar su overlay activo sobre `01_MainMenu` y no limpiaba corrutinas/estado**  
   - **Archivo:** `Assets/_Projet/Scripts/Workers/WorkerSupplyMonitor.cs`  
   - **Causa:** El objeto `DontDestroyOnLoad` mantenía `overlay` visible si estaba en pantalla al salir del restaurante y acumulaba la corrutina `PeriodicCheck` sin referencia en `OnEnable`/`OnDisable`.  
   - **Corrección:** Se controla `periodicRoutine` y `hideRoutine` en `OnEnable`/`OnDisable`, y `HandleSceneLoaded` oculta `overlay` y limpia `alreadyReported` al salir de `02_Restaurant`.

4. **`OrderBoardService` no limpiaba `_activeOrders` ni `_readyDishes` explícitamente al volver a `01_MainMenu` o `03_Prologue`**  
   - **Archivo:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs`  
   - **Causa:** `HandleSceneLoaded` solo llamaba `ClearAllOrders()` cuando `SaveManager.IsNonRestaurantGameplayScene(scene.name)` era `true` (`05_Vicuna` / `04_ShopInterior`), dejando fuera `01_MainMenu` y `03_Prologue`.  
   - **Corrección:** Se incluye `00_Boot`, `01_MainMenu` y `03_Prologue` en la limpieza completa `ClearAllOrders()`.

5. **`PauseMenuUI.SaveAndReturnToMenu` no limpiaba `EscapeRouter`, foco de texto ni `DayStatsTracker`**  
   - **Archivo:** `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`  
   - **Causa:** Al volver al menú para luego **Continuar**, no se ejecutaba `ResetStaticAndNoticeStateForNewGame()`, dejando `DayStatsTracker.attachedOperatingManager` apuntando al manager destruido y la pila de `EscapeRouter` con entradas previas.  
   - **Corrección:** `SaveAndReturnToMenu()` llama `EscapeRouter.ClearBackStack()`, `UIInputFocusGuard.ReleaseTextFocus()` y `DayStatsTracker.DetachOperatingManager()` antes de cargar `01_MainMenu`.

6. **`WorldClockManager.ReloadFromSave` no restablecía `isClockPaused`**  
   - **Archivo:** `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`  
   - **Causa:** Al ser `DontDestroyOnLoad`, `Start()` no vuelve a ejecutarse al reingresar al restaurante; si `isClockPaused` hubiera quedado en `true`, persistía entre sesiones.  
   - **Corrección:** `ReloadFromSave()` restablece `isClockPaused = false`.

---

## 4. Pruebas Agregadas y Precompilación

- **Pruebas EditMode:** `Assets/_Projet/Scripts/Core/Editor/ArranqueEscenasEditModeTests.cs` (con `SaveManagerMock` y `TearDown` en bloque `try ... finally`).
- **Precompilación (`python Reports/Dispatch/precompila.py`):** Verificada con **0 errores** en `Assembly-CSharp` y `Assembly-CSharp-Editor`.
