# QA Estático de Primera Sesión — Villa del Chef (Lanzamiento)

**Fecha:** 2026-12-22  
**Alcance:** Recorrido estático (solo lectura de código y `.asset` reales, sin ejecutar Unity ni `git`) de la primera sesión de un jugador nuevo en el lanzamiento: `00_Boot` → `01_MainMenu` → `03_Prologue` → `02_Restaurant` (tutorial, servicio completo, nivel 2, primera misión del teléfono, guardado, salida y recarga).

---

## 1. Resumen Ejecutivo

- **¿Existe algún bloqueo duro (softlock fatal) inevitable?** **No.** El jugador nuevo parte con `$250.000 CLP`, el tutorial dispone de botón `Siguiente` en todos sus pasos activos y botón `Saltar` con confirmación, los clientes tienen timeout de seguridad para toma de comanda y filtrado de recetas por estación activa, y todos los modales principales cuentan con cierre explícito (`✕`, `Cerrar ×`, `Escape` o toque exterior).
- **Riesgos y fricciones reales detectados (priorizados):**
  1. **[ALTO — Fricción en Paso 0 del Tutorial]** `exp_crops` inicia bloqueada, por lo que el paso 0 pide comprar en la tienda del teléfono. Si el jugador elige **Paquete** en lugar de **Directo**, debe esperar 2 minutos y reclamar manualmente en la app **Paquetes** del teléfono (`PhoneUIController.ShowPaquetes`); no existe ningún `PhoneParcelPickup` instanciado en `02_Restaurant.unity` ni en `RestaurantBootstrap.cs`.
  2. **[MEDIO — Desajuste Starter Pack vs. Cocina a Gas en Paso 1]** El starter pack otorga `ing_meat`, `ing_bread`, `ing_cheese`, `ing_strawberry` e `ing_potato` (×5 c/u), mientras que el paso 1 apunta específicamente a `Cocina a Gas` (`StationType.Cocina`), cuyas recetas de nivel 1 (`rec_ensalada_chilena`, `rec_ramen`, `rec_sushi`, `rec_waffle`) exigen ingredientes que no están en el starter pack. Si el jugador compró otro ingrediente en el paso 0, verá `"Faltan ingredientes"` en `stove_01` hasta comprar en el teléfono o pulsar `Siguiente`.
  3. **[MEDIO — Primera misión del teléfono empieza en 0/3 tras el tutorial]** `story_01_abrir` ("Abrir las puertas", 3 clientes) permanece bloqueada mientras `TutorialBlocksOffers()` sea verdadero. El cliente atendido en el Paso 2 del tutorial no suma progreso a `story_01_abrir`; al completar el tutorial se activa en `0/3`.
  4. **[BAJO/MEDIO — Quiebra voluntaria antes de cocinar]** Si el jugador gasta sus `$250.000 CLP` iniciales en mobiliario caro antes de preparar platos, puede quedar sin liquidez para comprar ingredientes faltantes (no hay préstamo automático de rescate).

---

## 2. Recorrido Estático Paso a Paso

### Paso 1: Arranque y Menú Principal (`00_Boot` → `01_MainMenu`)
- **Componentes:**
  - `BootManager.Start` / `BootRoutine` (`Assets/_Projet/Scripts/Core/BootManager.cs:13-35`): asegura `SaveManager`, fija `Application.targetFrameRate = 60`, habilita multitouch y carga `01_MainMenu`.
  - `MainMenuController.Start` (`Assets/_Projet/Scripts/UI/MainMenuController.cs:53-163`): configura botones `playButton`, `continueButton`, `multiplayerButton`, `optionsButton`, `creditsButton`, `quitButton`. `continueButton.interactable` depende de `SaveManager.Instance.CanContinueGame()` (`SaveManager.cs:1225-1228`, `hasStartedGame == true`).
  - `MainMenuController.OnPlayClicked` → `StartNewGameAndLoad` (`MainMenuController.cs:243-267, 359-366`): llama a `SaveManager.Instance.StartNewGame()` (`SaveManager.cs:1266-1295`), limpia `PlayerPrefs` de tutoriales previos (`ClearNewGameTutorialPreferences`), resetea `SaveData` con `InitialWorkingCapital = 250000` (`ChileEconomyPrices.cs:15`, `SaveManager.cs:1297-1310`), marca `hasStartedGame = true`, `prologueCompleted = false`, `restaurantOpen = false` y carga `SceneAvailability.GetInitialGameplayScene()` (`03_Prologue` si está en Build Settings, o `02_Restaurant` como respaldo; `SceneAvailability.cs:10-13`).
- **Qué necesita para avanzar:** Pulsar `Jugar` (`playButton`) en el menú principal.
- **Riesgos / Bloqueos:** Ninguno. Si `confirmNewGamePanel` no estuviera asignado al haber partida previa, `ShowFallbackConfirmationModal` cubre el caso (`MainMenuController.cs:256-260`).

### Paso 2: Intro (`03_Prologue`), Elección de Personaje y Uniforme
- **Componentes:**
  - `PrologueController.Start` (`Assets/_Projet/Scripts/UI/PrologueController.cs:132-194`): carga `CharacterSO` desde `Resources/Characters` con `selectableAsPlayer` y uniforme `Normal` completo (`LoadAvailableCharacters`, `PrologueController.cs:367-389`), o crea un fallback `alex` si no hubiera ninguno.
  - **Paso 0 (Carta de Don Mateo):** `UpdateMentorIntroDisplay` / `OnMentorContinue` (`PrologueController.cs:654-680`). Avanza con botón `Empezar ▶`, `Enter`/`Space` o tap en pantalla (`PrologueController.cs:196-247`).
  - **Paso 1 (Nombre):** `OnSubmitName` (`PrologueController.cs:695-720`). Valida 1–20 caracteres (`nameInputField.characterLimit = 20`) y guarda `playerName` + `prologueStep = 2`.
  - **Paso 2 (Selección de personaje `rnormal`):** `UpdateCharacterDisplay` / `OnSelectCharacterClicked` (`PrologueController.cs:725-777`).
  - **Paso 3 (Confirmación permanente):** `OnConfirmCharacter` (`PrologueController.cs:799-831`). Bloquea `selectedPlayerCharacterID` (`playerCharacterLocked = true`). Si el personaje solo tiene ropa de calle (`UsesStreetClothesOnly`), salta directo al Paso 5.
  - **Paso 4 (Elección de uniforme):** `UpdateOutfitDisplay` / `OnOutfitChosen` / `ConfirmOutfitSelection` (`PrologueController.cs:840-965`). Permite elegir `ChefBlack` o `ChefWhite`, marca `prologueCompleted = true`, `hasStartedGame = true` y guarda.
  - **Paso 5 (Bienvenida e ingreso):** `OnEnterRestaurant` → `CompletePrologueAndEnterRestaurant` (`PrologueController.cs:985-1019`). Valida con `CanEnterRestaurant` (`PrologueController.cs:319-354`), fija `restaurantOpen = false`, `currentSceneName = "02_Restaurant"` y llama a `PrologueVisualController.TransitionToScene` (`PrologueVisualController.cs:167-213`), que verifica `SceneAvailability.CanLoad` con respaldo a `02_Restaurant` → `01_MainMenu` y restaura el botón de reintento si todo falla (`ResetEntryStateForRetry`, `PrologueController.cs:1021-1030`).
  - **Atajo siempre disponible:** `SkipIntro` (`PrologueController.cs:596-646`) selecciona el primer personaje con atuendo válido y completa el prólogo.
- **Qué necesita para avanzar:** Completar pasos 0→5 o pulsar `Saltar intro`.
- **Riesgos / Bloqueos:** Ninguno en condiciones normales; si un personaje no tuviera ningún uniforme completo, `OutfitErrorText` y `backFromOutfitBtn` permiten volver al selector (`PrologueController.cs:882-890`).

### Paso 3: Llegada al Restaurante (`02_Restaurant`)
- **Componentes:**
  - `RestaurantBootstrap.Start` → `SetupMVP` (`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:40-97`): instancia managers faltantes (`EnsureCoreManagers`), inicializa campaña (`EnsureCampaignSystem`), construye/registra mobiliario y estaciones (`CreateDefaultDataAndObjects`), entrega el **starter pack por única vez** (`ing_meat: 5`, `ing_bread: 5`, `ing_cheese: 5`, `ing_strawberry: 5`, `ing_potato: 5`; `RestaurantBootstrap.cs:1100-1112`), instancia avatar del jugador y ayudante si fue contratado (`EnsurePlayerAvatarAndHelper`), asegura caja registradora (`EnsureRestaurantCashRegister`) y sanea botones (`SanitizeAllButtons`).
  - `RestaurantOperatingManager.Start` (`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:62-84`): inicia con `isOpen = false` (`State = Closed`), cumpliendo la regla de restaurante cerrado tras el prólogo.
  - `RecipeManager.LoadUnlockedRecipes` (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:99-121`): desbloquea automáticamente todas las recetas de nivel 1 con `discoveryMode == Automatico` y `!hiddenInV1`.
- **Qué necesita para avanzar:** Ninguna acción manual; la escena queda lista para el tutorial.
- **Riesgos / Bloqueos:** Ninguno en la carga.

### Paso 4: Cada Paso del `TutorialManager` hasta Completarlo
- **Componentes:** `TutorialManager` (`Assets/_Projet/Scripts/Managers/TutorialManager.cs:10-271`), `TutorialUI` (`Assets/_Projet/Scripts/UI/TutorialUI.cs:12-741`), `TutorialTargetIndicator` (`Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:358-410`).
- **Pasos secuenciales:**
  1. **Paso 0 — `HarvestFirstCrop` (`TutorialManager.cs:12, 47-50, 99-125`):**
     - Como `QuestManager.IsCropsExpansionUnlocked()` es `false` al inicio, muestra `HarvestPhoneShopMessage` ("Compra en la tienda del teléfono. Directo te permite avanzar al instante. Con Paquete, espera 2 min y retira la compra en Paquetes") y `TutorialTargetIndicator` apunta al teléfono (`TutorialTargetIndicator.cs:365-369`).
     - Avanza al recibir `GameEvents.OnPhoneShopDelivered` con `quantity > 0` y stock > 0 (`TutorialManager.cs:120-125`), o al pulsar `Siguiente` (`TutorialUI.cs:401-420`, `TutorialManager.cs:195-206`).
  2. **Paso 1 — `CookFirstDish` (`TutorialManager.cs:13, 127-131, 221`):**
     - Indica tocar la **Cocina a Gas** (`stove_01`). `TutorialTargetIndicator` apunta a la estación `StationType.Cocina` (`TutorialTargetIndicator.cs:390-408`).
     - Avanza al dispararse `GameEvents.OnCookingStarted` con una receta que produzca plato (`recipe.outputIngredient == null`, `TutorialManager.cs:127-136`), o con `Siguiente`.
  3. **Paso 2 — `ServeCustomer` (`TutorialManager.cs:14, 138-141, 222-226`):**
     - Indica abrir el restaurante si está cerrado (`CERRADO` → `ABIERTO`), tomar el pedido en la mesa, retirar el plato listo y servirlo.
     - Avanza cuando se cobra con satisfacción (`GameEvents.OnCustomerServed(..., satisfied == true)` → `ShouldAdvanceAfterPaidService`, `TutorialManager.cs:138-141, 152-156`), o con `Siguiente`.
  4. **Paso 3 — `ExplainMarketAndFarming` (`TutorialManager.cs:15, 227-230`):**
     - Paso informativo sobre reposición de ingredientes en tienda del teléfono (o puestos de la villa si `CityAccessConfig` lo permite). Avanza con botón `Siguiente` (`N`/`X` o `Enter`/`A`; `TutorialUI.cs:88-144, 697-704`).
  5. **Paso 4 — `ExplainQuestsAndFinish` (`TutorialManager.cs:16, 231-232`):**
     - Indica buscar `"Abrir las puertas"` en Misiones del teléfono (`story_01_abrir`). Avanza con botón `Finalizar` (`NextStepFromButton` → `CompleteTutorial`, `TutorialManager.cs:195-206, 238-257`).
  - **Cierre (`CompleteTutorial`, `TutorialManager.cs:238-257`):** otorga `$15.000 CLP` (`CoinSource.Recompensa`), `+25 XP`, reproduce `PlayLevelUp()`, llama `QuestManager.Instance.ReloadQuests()`, guarda `tutorialCompleted = true` en `SaveData` y `VillaDelChef_TutorialCompleted = 1` en `PlayerPrefs`, y oculta `TutorialUI`.
  - **Salida a Vicuña bloqueada durante el tutorial:** `RestaurantExitDoorTrigger.IsExitAllowedByTutorial()` (`Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:54-69`) impide salir por `Entrance_DoubleDoors` mientras el tutorial siga activo.
- **Riesgos / Bloqueos:** Ver **Riesgo 1** (Paquete sin buzón físico en escena) y **Riesgo 2** (starter pack no cubre recetas de `Cocina a Gas` en Paso 1). Ambos son mitigables con `Siguiente` (`TutorialUI.cs:697-700`) o comprando con `Directo` en el teléfono.

### Paso 5: Primeros Clientes
- **Componentes:** `RestaurantOperatingManager.OpenRestaurant` / `ToggleOperatingState` (`RestaurantOperatingManager.cs:93-136`), `CustomerManager.SpawnLoop` (`Assets/_Projet/Scripts/Managers/CustomerManager.cs:357-409`).
- **Flujo:** Al abrir el restaurante (`IsOpen == true`), `CustomerManager.SpawnLoop` espera `openGraceSeconds` (`3f`, `CustomerManager.cs:34, 359`) y luego genera comensales individuales durante la ventana inicial de `30f` s (`firstServiceWindowSeconds`, tope `maxCustomersDuringFirstWindow = 2`, `partyChance = 0f`, `CustomerManager.cs:36-38, 376-386`) para evitar oleadas iniciales. El cliente busca mesa/silla libre, se sienta (`CustomerController.SeatAtAssignedChair`, `CustomerController.cs:1357-1370`) y elige una receta ordenable (`IsRecipeOrderable`, `CustomerController.cs:1491-1519`, `RecipeManager.cs:316-323`).
- **Qué necesita para avanzar:** Que el restaurante esté abierto y exista al menos una mesa con silla disponible (el comedor inicial trae 4 mesas rústicas `table_wood`).
- **Riesgos / Bloqueos:** Ninguno; `IsRecipeOrderable` evita que pidan recetas de estaciones ausentes (`rec_cafe`, `rec_te`, `rec_tostadas`).

### Paso 6: Tomar Pedido
- **Componentes:** `CustomerController.Interact` (`Assets/_Projet/Scripts/Customers/CustomerController.cs:220-239`) y `CustomerController.OrderAndEatRoutine` (`CustomerController.cs:1523-1556`).
- **Flujo:** Al sentarse, el comensal entra en `CustomerState.WaitingForOrderTaking` y muestra la burbuja de pedido. El jugador toca al cliente/mesa para ejecutar `ConfirmOrderTaken` (obteniendo `+10%` bono de atención personalizada; `CustomerController.cs:1760-1769`). Si el jugador no lo toca en `25.0f` s, el timeout de seguridad ejecuta `ConfirmOrderTaken(null, isAutoTimeout: true)` (`CustomerController.cs:1530-1540`) para no bloquear la partida.
- **Qué necesita para avanzar:** Tocar la mesa/cliente o esperar el timeout de 25 s.
- **Riesgos / Bloqueos:** Ninguno.

### Paso 7: Cocinar con las Estaciones Iniciales
- **Componentes:** `KitchenLayoutPlan` (`Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:38-75`), `CookingStation` (`Assets/_Projet/Scripts/Cooking/CookingStation.cs:14-430`), `CookStationUI` (`Assets/_Projet/Scripts/UI/CookStationUI.cs:12-250`).
- **Flujo:** La cocina inicial 16×6 incluye `stove_01` (Cocina a Gas), `station_freidora`, `grill_01` (Parrilla), `station_horno_industrial` (cubre recetas de Horno), `station_fregadero`, `station_procesador`, `station_mesaamasado`, `station_congelador`, `station_refrigerador`, `station_molino` y `station_microondas`. Al interactuar con una estación `Idle`, se abre `CookStationUI.OpenForStation` (`CookingStation.cs:233`). Al pulsar `¡Comenzar!`, `StartCooking` despacha al `KitchenActor` (`CookingStation.cs:272-279`), consume ingredientes en `CommitCooking` (`CookingStation.cs:295-308`), avanza `currentCookTimer` en `Update` y pasa a `StationState.DishReady` (`OnCookingFinished`, `CookingStation.cs:367-375`).
- **Qué necesita para avanzar:** Tener los ingredientes requeridos por la receta (comprables en `PhoneUIController.ShowShop` con los `$250.000 CLP` iniciales) y que el actor llegue a la estación.
- **Riesgos / Bloqueos:** El desajuste del starter pack en Paso 1 ya descrito (**Riesgo 2**). `CookStationUI` tiene botón `CloseBtn` (`✕`), `shadeBtn` exterior y soporte de cierre sin bloqueos (`CookStationUI.cs:76-123, 212-233`).

### Paso 8: Servir
- **Componentes:** `CookingStation.CollectFinishedDish` (`CookingStation.cs:361-366`), `DeliveryCounter.Interact` (`Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:18-45`) y `CustomerController.Interact` (`CustomerController.cs:247-281`).
- **Flujo:** El jugador toca la estación con `DishReady` para recoger el `DishInstance` en manos del actor (`TakeFinishedDish`, `CookingStation.cs:322-327`). Luego puede tocar directamente al comensal en `WaitingForFood` para entregarlo (`ReceiveDishFrom` + `ConsumeCarriedDish`, `CustomerController.cs:251-269`), o depositarlo en `DeliveryCounter` y tocar al cliente para que el actor lo sirva (`RequestServeTable`, `CustomerController.cs:272-280`).
- **Qué necesita para avanzar:** Recoger el plato listo antes de que expire `GraceSeconds` (si se quema, se limpia con `RequestClean`; `CookingStation.cs:236`) y entregarlo en la mesa correcta.
- **Riesgos / Bloqueos:** Ninguno.

### Paso 9: Cobrar
- **Componentes:** `CustomerController.WaitEatPayAndLeave` (`CustomerController.cs:1624-1840`).
- **Flujo:** Tras comer (`CustomerState.Eating`), el cliente pasa a `CustomerState.Paying`, llama a `TryBeginPayment()`, suma `sellPrice` + propinas (base `SuggestedTipPercent = 10%`, bono manual `+10%`, aderezos, música y maestría) a `EconomyManager`, otorga XP a `ProgressionManager`, dispara `GameEvents.TriggerCustomerServed(this, true)` y se retira hacia `exitGridPos` `(16, 15)`.
  - Al llegar a `customersServedTotal >= 3` sin ayudante contratado, `CustomerManager.HandleCustomerServed` (`CustomerManager.cs:316-339`) dispara `HelperIntroDialogUI.ShowIfAvailable()`.
- **Qué necesita para avanzar:** Esperar a que termine la animación de comer.
- **Riesgos / Bloqueos:** Ninguno.

### Paso 10: Subir de Nivel
- **Componentes:** `ProgressionManager.AddExperience` (`Assets/_Projet/Scripts/Progression/ProgressionManager.cs:54-85`), `LevelUpModalUI` (`Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:11-204`), `RecipeManager.OnPlayerLevelUp` (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:162-177`).
- **Flujo:** Para pasar de Nivel 1 a Nivel 2 se requieren `180 XP` (`GetExperienceRequiredForLevel(1)`, `ProgressionManager.cs:44-52`). Al superarlos, `currentLevel++`, dispara `GameEvents.TriggerLevelUp(2)`, `RecipeManager` desbloquea recetas de nivel 2 y `LevelUpModalUI.HandleLevelUp` muestra el aviso en la esquina superior derecha con `newLevel * 5000` CLP (`$10.000 CLP`) y botón `Cerrar ×` (también cierra con `Escape` o clic fuera del panel; `LevelUpModalUI.cs:161-202`).
- **Qué necesita para avanzar:** Acumular `180 XP` cocinando, sirviendo platos y cobrando misiones.
- **Riesgos / Bloqueos:** Ninguno; `LevelUpModalUI` no bloquea el centro de la pantalla ni impide seguir jugando.

### Paso 11: Primera Misión del Teléfono (`story_01_abrir`)
- **Componentes:** `QuestManager` (`Assets/_Projet/Scripts/Managers/QuestManager.cs:694-800`), `PhoneUIController.Missions` (`Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:1-750`), `QuestHUDTrackerUI` (`Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:1-250`), `Assets/_Projet/Resources/Quests/story_01_abrir.asset`.
- **Flujo:** Una vez completado el tutorial (`TutorialBlocksOffers() == false`), `QuestManager.ReloadQuests()` activa `story_01_abrir` ("Abrir las puertas": atender 3 clientes; recompensa `$12.000 CLP`, `60 XP`, `+5` reputación). El progreso se sigue en `QuestHUDTrackerUI` (esquina superior derecha, R14) y en la app **Misiones** del teléfono (`PhoneUIController.ShowMissions`), donde al completar 3/3 aparece el botón para cobrar la recompensa.
- **Qué necesita para avanzar:** Completar el tutorial y luego atender a 3 clientes adicionales y cobrar en la app Misiones del teléfono.
- **Riesgos / Bloqueos:** **Riesgo 3** (el cliente del tutorial no cuenta hacia los 3 de `story_01_abrir`, ya que la misión se desbloquea recién al terminar el tutorial).

### Paso 12: Guardar, Salir y Volver a Cargar
- **Componentes:** `PauseMenuUI` (`Assets/_Projet/Scripts/UI/PauseMenuUI.cs:798-873`), `SaveManager.SaveGame` / `LoadOrCreateData` / `OnApplicationPause` / `OnApplicationQuit` (`Assets/_Projet/Scripts/Save/SaveManager.cs:362-395, 468-540, 1072-1145`), `MainMenuController.OnContinueClicked` (`Assets/_Projet/Scripts/UI/MainMenuController.cs:269-278`).
- **Flujo:**
  - Desde `PauseMenuUI` (`PAUSA` o `Escape`), `"Guardar y volver al menú"` (`SaveAndReturnToMenu`, `PauseMenuUI.cs:847-852`) ejecuta `SaveManager.Instance.SaveGame()`, restaura `Time.timeScale = 1f` y carga `01_MainMenu`. `"Guardar y salir"` (`QuitGame`, `PauseMenuUI.cs:866-873`) guarda y cierra la aplicación (`OnApplicationQuit` también guarda).
  - `SaveGame()` serializa mobiliario, estaciones, mostrador, mesas, comensales esperando (`waitingDiners`), inventario, progreso de tutorial, misiones y reloj en `Application.persistentDataPath/villadelchef_save.json` (con respaldo `.bak`, sin fallback silencioso a `Temp`; `SaveManager.cs:132-177`).
  - Al volver a abrir o pulsar `Continuar` en `01_MainMenu`, `GetTargetGameplayScene()` (`SaveManager.cs:1230-1247`) retorna `"02_Restaurant"` (ya que `prologueCompleted == true`), restaurando estado, nivel, dinero, tutorial completado y misiones.
- **Qué necesita para avanzar:** Usar el menú de pausa para guardar y salir, y luego `Continuar` en `01_MainMenu`.
- **Riesgos / Bloqueos:** Ninguno observado en el flujo de guardado/recarga.

---

## 3. Verificación y Límites

- **Método:** Inspección estática directa de scripts C#, prefabs/escena y `.asset` en el repositorio.
- **Unity EditMode / PlayMode:** `NOT_RUN` (tarea de solo lectura con prohibición explícita de ejecutar Unity y `git`).
