# REV_TUTORIAL_HOY — Revisión de Primer Contacto y Tutorial

**Fecha:** 2026-12-23  
**Alcance:** Recorrido estático por código del primer contacto de un jugador nuevo (`00_Boot` → `01_MainMenu` → `03_Prologue` → `02_Restaurant` → `TutorialManager` / `TutorialUI` hasta completar) verificando compatibilidad con los cambios de hoy (cocina, ayudante, mesas, grupos, menú y pausa, `EscapeRouter`, botones agrandados, Texto grande, radio y música, cargas cacheadas, pool de vapor).  
**Nota:** No se ejecutó Unity (según restricción de la tarea).

---

## 1. Resumen Ejecutivo

**Resultado:** Sin bloqueos ni regresiones críticas detectadas en el flujo de primer contacto ni en los 5 pasos del tutorial. No fue necesario modificar código de producción; se añadió la batería EditMode [`RevTutorialHoyEditModeTests.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RevTutorialHoyEditModeTests.cs) para cubrir el recorrido completo.

---

## 2. Recorrido Paso a Paso

### 2.1 `00_Boot` (`BootManager.cs`)
- [`BootManager.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/BootManager.cs) normaliza `Time.timeScale = 1f`, instancia `SaveManager`, aplica `targetFrameRate` (30/60) y `Input.multiTouchEnabled = true`, y resuelve `"01_MainMenu"` mediante [`SceneAvailability.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/SceneAvailability.cs).

### 2.2 `01_MainMenu` (`MainMenuController.cs`, `MainMenuVisualController.cs`)
- [`MainMenuController.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/MainMenuController.cs) detiene cualquier radio activa (`CustomRadioManager.Instance?.StopRadio()`), asegura música (`AudioManager.ExistingInstance?.EnsureMusicPlaying()`), y enruta `Escape` vía `EscapeRouter.TryConsume(EscapePriority.Dialog)`.
- Al pulsar Jugar sin partida previa (o tras confirmar nueva partida), `SaveManager.StartNewGame()` limpia preferencias de tutorial (`ClearNewGameTutorialPreferences()`), resetea `SaveData` (`prologueCompleted = false`, `restaurantOpen = false`) y carga `SceneAvailability.GetInitialGameplayScene()` (`03_Prologue`).

### 2.3 `03_Prologue` (`PrologueController.cs`, `PrologueVisualController.cs`)
- [`PrologueController.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PrologueController.cs) ejecuta los pasos 0..5:
  - Paso 0: Carta de Don Mateo (`mentorContinueBtn`, Enter/Space/Tap).
  - Paso 1: Ingreso de nombre (`nameInputField`, `submitNameBtn`). `UIInputFocusGuard.IsTextInputFocused` protege `Escape` para que no dispare `SkipIntro()` mientras se escribe.
  - Paso 2: Selección de personaje (`CharacterOutfit.Normal`).
  - Paso 3: Confirmación permanente. Si `UsesStreetClothesOnly(selectedCharacter)` salta al paso 5 con `CharacterOutfit.Normal`; si no, pasa al paso 4.
  - Paso 4: Elección de uniforme (`ChefBlack` / `ChefWhite`).
  - Paso 5: Bienvenida e ingreso a `02_Restaurant` mediante `CanEnterRestaurant(...)`, guardando `prologueCompleted = true`, `hasStartedGame = true`, `restaurantOpen = false`.
- [`PrologueVisualController.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PrologueVisualController.cs) mantiene `raycastTarget = false` en fondo, overlay atmosférico y `transitionOverlay`, y llama `EnsureMusicPlaying()`.

### 2.4 Llegada a `02_Restaurant` y Pasos del Tutorial (`TutorialManager.cs`, `TutorialUI.cs`, `TutorialTargetIndicator.cs`)
1. **Paso 0 (`HarvestFirstCrop`)**:
   - Con `QuestManager.IsCropsExpansionUnlocked() == false`, [`TutorialManager.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/TutorialManager.cs) muestra `HarvestPhoneShopMessage` y [`TutorialTargetIndicator.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs) apunta a `PhoneTab` y luego a `Tile_Tienda`.
   - Al entregar pedido directo o reclamar paquete, [`PhoneShopService.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Phone/PhoneShopService.cs) dispara `GameEvents.TriggerPhoneShopDelivered`, avanzando a `CookFirstDish`.
2. **Paso 1 (`CookFirstDish`)**:
   - `TutorialTargetIndicator` apunta a la estación `StationType.Cocina`.
   - [`CookStationUI.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/CookStationUI.cs) (`sortingOrder = 10000`) llama `CookingStation.StartCooking(selectedRecipe)` → `KitchenActor.DefaultActor.RequestCook(...)` → `CookingStation.CommitCooking(...)`, disparando `GameEvents.TriggerCookingStarted` y avanzando a `ServeCustomer`.
   - El pool de vapor en [`FoodMotionAnimator.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/FoodMotionAnimator.cs) (`SetupSteam` / `inactiveSteamPuffs`) reutiliza puffs sin interferir con la estación.
3. **Paso 2 (`ServeCustomer`)**:
   - El restaurante inicia cerrado (`restaurantOpen = false`); `TutorialTargetIndicator` apunta a `HUDController.openCloseButton` (no bloqueado por el tutorial).
   - Al abrir, clientes y grupos se sientan en [`Table.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Table.cs) (`OrderedTableCache` en [`TableOrderNotesUI.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs) sincroniza con `Table.ActiveTables`), y al cobrar [`CustomerController.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs) dispara `GameEvents.TriggerCustomerServed(this, true)`, avanzando a `ExplainMarketAndFarming`.
4. **Pasos 3 y 4 (`ExplainMarketAndFarming`, `ExplainQuestsAndFinish`)**:
   - Avanzan por botón `NextBtn` o atajos `N` / `Enter` / `A` (`TutorialUI.ShortcutsAllowed()`).
5. **Finalización (`Completed`)**:
   - `CompleteTutorial()` desactiva `isTutorialActive`, otorga recompensas, llama `QuestManager.Instance.ReloadQuests()` (desbloqueando `story_01_abrir` «Abrir las puertas» y encargos al quedar `TutorialBlocksOffers() == false`), guarda progreso y dispara `OnTutorialFinished`.
   - `TutorialUI.HideTutorialPanel()` desactiva `tutorialRaycaster`, `canvasGroup.blocksRaycasts`, `canvasGroup.interactable` y `panelRoot`, desbloqueando `InventoryUI`, `Build` y `Almacén`.

---

## 3. Verificación de Raycasts, `EscapeRouter`, Texto Grande y Audio

- **Raycasts:** `TutorialUI` (`sortingOrder = 300`) mantiene `raycastTarget = false` en fondo, pergamino, avatar y textos; solo `NextBtn` y `SkipBtn` reciben toques. Al abrir el teléfono (`sortingOrder = 850`), `SyncPhoneRaycastBlock()` desactiva `tutorialRaycaster` y `canvasGroup`. `CookStationUI` (`10000`) y `PauseMenuUI` (`5000`) dibujan por encima.
- **`EscapeRouter`:** [`EscapeRouter.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/EscapeRouter.cs) consume `Escape` una vez por frame respetando prioridades (`Dialog = 60 > Kitchen = 50 > Phone = 40 > Panel = 30 > Pause = 20`). `TutorialUI` no consume `Escape`, evitando saltos accidentales del tutorial.
- **Texto grande / Botones agrandados:** `TutorialUI.LayoutPanel()` recalcula alturas con `preferredHeight` y `RelocateIfOverlappingTarget()` evita tapar `PhoneTab`, `openCloseButton` o estaciones.
- **Música y Radio:** `MainMenuController` detiene la radio y asegura música; `PrologueVisualController` asegura música; `PauseMenuUI` respeta volumen de música y radio sin bloquear el flujo del tutorial.

---

## 4. Pruebas Añadidas

- [`RevTutorialHoyEditModeTests.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RevTutorialHoyEditModeTests.cs) (`[Category("VDC_REV_TUTORIAL_HOY")]`):
  1. `NewGame_FirstContact_StartsAtPrologueAndRejectsIncompleteEntry`
  2. `TutorialManager_FullFiveStepProgression_AdvancesAndCompletesCleanly`
  3. `TutorialUI_LargeTextAndRaycasts_KeepButtonsInteractableAndUnblocked`
  4. `EscapeRouter_PriorityConsumesOncePerFrame`
  5. `FoodMotionAnimator_SteamPool_TogglesWithoutErrors`
