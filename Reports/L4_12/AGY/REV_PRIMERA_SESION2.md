# REV_PRIMERA_SESION2 — Revisión de Código de la Primera Sesión (Móvil y PC)

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Alcance**: Revisión estática de código (sin ejecutar Unity, sin `git`, sin tocar arte, escenas, `SaveData`, fórmulas, `Input/`, `UIInputFocusGuard.cs`, `SaveManager.cs` ni pruebas).
- **Resultado**: **0 bloqueos críticos encontrados; 0 archivos C# modificados.** El recorrido completo desde el menú principal hasta guardar y continuar en móvil y PC está correctamente conectado y protegido. Se documentan 3 observaciones menores de riesgo bajo para seguimiento.

---

## 1. Recorrido paso a paso (Móvil y PC)

### 1.1 Menú Principal (`01_MainMenu`)
- **Archivo**: `Assets/_Projet/Scripts/UI/MainMenuController.cs`
- **Sin partida guardada**: `Start()` consulta `SaveManager.Instance.CanContinueGame()` (`SaveManager.cs:1234`, `currentSaveData != null && currentSaveData.hasStartedGame`) y oculta/desactiva `continueButton` (`MainMenuController.cs:96-103`). `multiplayerButton` queda oculto y desactivado (`MainMenuController.cs:106-112`). `quitButton` solo se muestra en PC (`!isMobile`, `MainMenuController.cs:123-128`).
- **Partida nueva**: `OnPlayClicked()` (`MainMenuController.cs:260-284`) verifica `sceneTransitionRunning`. Si existe partida activa, abre `confirmNewGamePanel` (o `ShowFallbackConfirmationModal()`) enfocando `Cancelar` por defecto; si no existe, llama a `StartNewGameAndLoad()` (`MainMenuController.cs:367-374`).
- **Carga de escena**: `RequestScene()` (`MainMenuController.cs:385-391`) valida `SceneAvailability.CanLoad(targetScene)`, bloquea `sceneTransitionRunning = true` y desactiva botones (`SetTransitionButtonsInteractable(false)`) para evitar dobles cargas en toques/clics rápidos.

### 1.2 Intro / Prólogo (`03_Prologue`)
- **Archivo**: `Assets/_Projet/Scripts/UI/PrologueController.cs`
- **Pasos**:
  - Paso 0: Carta de Don Mateo (`OnMentorContinue`, `Space`/`Enter`/`Submit`/tap fuera de botones).
  - Paso 1: Nombre del chef (`OnSubmitName`, 1–20 caracteres; `UIInputFocusGuard.IsTextInputFocused` protege atajos mientras se escribe, `PrologueController.cs:197`).
  - Paso 2–3: Selección de personaje con ropa normal y confirmación permanente (`OnConfirmCharacter`).
  - Paso 4: Elección de uniforme (`ChefBlack` / `ChefWhite`, o salto automático a paso 5 si el personaje solo usa ropa de calle).
  - Paso 5: Bienvenida y transición a `02_Restaurant` (`CompletePrologueAndEnterRestaurant()`, `PrologueController.cs:1031-1060`), dejando `prologueCompleted = true`, `hasStartedGame = true` y `restaurantOpen = false`.
- **Saltar intro**: `SkipIntro()` (`PrologueController.cs:622-691`) funciona desde botón HUD, `Escape` o `Start` en mando (`PrologueController.cs:200-210`). Selecciona el primer personaje/uniforme válido, guarda y carga `02_Restaurant`. `lastAdvanceFrame` e `isEnteringRestaurant` evitan avances o cargas dobles.

### 1.3 Llegada a `02_Restaurant`, Cámara y Movimiento
- **Bootstrap**: `RestaurantBootstrap.SetupMVP()` (`RestaurantBootstrap.cs:76-103`) inicializa managers, campaña, muebles/datos, avatar del jugador, ayudante (si ya estaba contratado), caja registradora, `SanitizeAllButtons()`, `DayStatsTracker` y `DaySummaryUI`.
- **Cámara (`CameraController2D.cs`)**: `Start()` (`CameraController2D.cs:126-168`) enlaza al jugador (`FindAndFollowPlayer`) y configura `SetupInteriorFollowCamera` con `dynamicRoomBounds`. `IsCameraInputBlocked` delega en `UIInputFocusGuard.BlocksWorldMovementAndCamera` (`CameraController2D.cs:29`).
- **Jugador (`PlayerController.cs`)**: `Update()` (`PlayerController.cs:285-336`) bloquea movimiento e interacción si `UIInputFocusGuard.BlocksWorldMovementAndCamera` es verdadero. Lee teclado (`WASD`/flechas), mando (`leftStick`/`dpad`), eje legacy y `VirtualJoystick.OnDrag` (`VirtualJoystick.cs:69-94` -> `SetTouchInput`) en móvil.
- **Toque y ratón (`TouchInputManager.cs`)**: Soporta pan con un dedo / arrastre, pinch zoom con dos dedos (sin bloquear el joystick por separado gracias a `IsTouchOverUI`), y `HandleTap()` (`TouchInputManager.cs:563-645`) con `PickKitchenCollider` para estaciones, mesas, parcelas y clientes.

### 1.4 Tutorial de Don Mateo paso a paso (`TutorialManager.cs`, `TutorialUI.cs`, `TutorialTargetIndicator.cs`)
- **Guardas activas durante el tutorial**:
  - `InventoryUI.IsBlockedByPhoneOrTutorial()` (`InventoryUI.cs:105-112`) y `RecipeMasteryUI.IsBlockedByPhoneOrTutorial()` (`RecipeMasteryUI.cs:130-137`) devuelven `true` mientras `TutorialUI` está activo. Esto bloquea abrir `Inventario`, `Almacén`, `Construir` (`HUDController.cs:94, 832, 936`; `BuildUI.cs:207`) y `Maestría`. **No** bloquea el teléfono, la cocina, las mesas ni el botón `CERRADO/ABIERTO`.
- **Paso 0 — `HarvestFirstCrop` (Tienda del teléfono para jugador nuevo sin `exp_crops`)**:
  - **Qué pide tocar**: Pestaña del teléfono (`PhoneTab`) y luego el ícono `Tile_Tienda` (`TutorialTargetIndicator.RefreshPhoneTarget`, `TutorialTargetIndicator.cs:171-208`).
  - **Qué evento lo completa**: `GameEvents.OnPhoneShopDelivered` (`TutorialManager.cs:115-120`) al comprar con entrega **Directo** (`PhoneShopService.cs:589`) o al reclamar un **Paquete** en la app `Paquetes` tras 2 minutos.
  - **Si abre teléfono o pausa**: El teléfono (`sortingOrder = 850`) abre normalmente; `BlocksWorldInput = true` bloquea movimiento/cámara y desactiva atajos de teclado del tutorial (`TutorialUI.ShortcutsAllowed`, `TutorialUI.cs:115-126`). La pausa (`sortingOrder = 5000`, `Time.timeScale = 0`) bloquea todo detrás de su `blocker` a pantalla completa.
- **Paso 1 — `CookFirstDish`**:
  - **Qué pide tocar**: La `Cocina a Gas` (`CookingStation` con `StationType.Cocina`, `TutorialTargetIndicator.cs:451-472`).
  - **Qué evento lo completa**: `GameEvents.OnCookingStarted` cuando `ProducesDish(recipe)` es verdadero (`recipe.outputIngredient == null`, `TutorialManager.cs:122-131`).
  - **Si abre teléfono o pausa**: Ambos pausan/bloquean el mundo limpiamente; al cerrar, el jugador retoma la cocina.
- **Paso 2 — `ServeCustomer`**:
  - **Qué pide tocar**: Si el restaurante está cerrado, el botón `CERRADO` (`HUDController.openCloseButton`, sin guarda de tutorial); luego la mesa con pedido (`Table.Interact()`), la estación con plato listo, y servir en la mesa.
  - **Qué evento lo completa**: `GameEvents.OnCustomerServed(this, true)` al finalizar la comida y cobrar (`CustomerController.cs:2032`, `TutorialManager.cs:148-152`).
- **Paso 3 — `ExplainMarketAndFarming`**:
  - **Qué pide tocar**: Botón `Siguiente` (o `N` / `X` / `Enter` / `A`, `TutorialUI.CanUseSubmit()`, `TutorialUI.cs:128-135`).
- **Paso 4 — `ExplainQuestsAndFinish`**:
  - **Qué pide tocar**: Botón `Finalizar` (o `N` / `X` / `Enter` / `A`). Llama a `CompleteTutorial()` (`TutorialManager.cs:225-240`), otorga 15.000 monedas (`CoinSource.Recompensa`) y 25 XP, guarda y oculta `TutorialUI`.

### 1.5 Primer cliente, cocinar, entregar y cobrar
- `HUDController.OnOpenCloseClicked()` -> `RestaurantOperatingManager.OpenRestaurant()` cambia a `Open`.
- `CustomerManager` admite hasta 2 clientes en nivel 1–2.
- `Table.Interact()` (`Table.cs:96-123`) toma pedido pendiente (`TakePendingOrderManual()`).
- `CookingStation.Interact()` abre `CookStationUI.OpenForStation(station)` (`CookStationUI.cs:273`); tras preparar y cocinar, `OnCookingFinished()` deja el plato listo (`DishReady`), el jugador lo recoge (`CollectFinishedDish`) y lo entrega en mesa.
- Al terminar de comer, `CustomerController` registra ingresos en `EconomyManager.RecordServiceIncome`, maestría y dispara `GameEvents.TriggerCustomerServed(this, true)` (`CustomerController.cs:2002-2033`).

### 1.6 Contratar ayudante
- En `CustomerManager.HandleCustomerServed` (`CustomerManager.cs:355-380`), al alcanzar `helperIntroCustomersRequired` con `!saveData.helperIntroTriggered`, se abre automáticamente `HelperIntroDialogUI.ShowIfAvailable()`.
- También puede gestionarse desde el teléfono (`PhoneUIController.Apps.cs:250-270`, app `Personal` -> `StaffMenuUI`).

### 1.7 Fin del primer día y resumen
- Al pulsar `ABIERTO` para cerrar, `RestaurantOperatingManager.CloseRestaurant()` (`RestaurantOperatingManager.cs:111-123`) pasa a `Closing` mientras queden comensales activos y a `Closed` cuando todos salen (`CompleteCloseIfEmpty()`, `RestaurantOperatingManager.cs:145-163`).
- `DaySummaryUI` escucha `OnOperatingPhaseChanged` (`DaySummaryUI.cs:348`) y muestra el panel anclado abajo-centro con `CloseBtn`, `OutsideCloseCatcher` y cierre con `Escape` (`DaySummaryUI.cs:117-128`).

### 1.8 Guardar y Continuar
- Desde la pausa (`PauseMenuUI.SaveAndReturnToMenu`, `PauseMenuUI.cs:895-925`), guarda con `SaveManager.Instance.SaveGame()`, restaura `Time.timeScale = 1f` y carga `01_MainMenu`.
- En `01_MainMenu`, `ContinueButton` aparece activo y `OnContinueClicked()` (`MainMenuController.cs:286-295`) llama a `SaveManager.Instance.GetTargetGameplayScene()` (`SaveManager.cs:1239-1255`), entrando directo a `02_Restaurant` sin repetir el prólogo.

---

## 2. Riesgos y hallazgos (`archivo:linea` y gravedad)

1. **[Bajo]** `Assets/_Projet/Scripts/Input/TouchInputManager.cs:102-107` — `IsWorldGestureBlocked()` verifica `IsTextInputFocused || KitchenBlocksInput || IsPhoneBlockingWorld`, pero no incluye `UIInputFocusGuard.IsModalBlockingWorld`. En la práctica los modales actuales (`PauseMenuUI`, `DaySummaryUI`, `InventoryUI`, `OrderBoardUI`, `StaffMenuUI`) crean un backdrop/catcher a pantalla completa con `raycastTarget = true` que intercepta `IsPointerOverGameObject()`/`IsTouchOverUI()`. Riesgo solo si un modal futuro carece de backdrop completo. *(No se edita por regla explícita de no tocar `Input/`).*
2. **[Bajo]** `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:325-328` — `PointToTransform()` llama a `CameraController2D.Instance.FocusOn(target.position)`, lo cual fija `isFollowing = false`. En PC/móvil la cámara vuelve a seguir al jugador en cuanto mueve el joystick o pulsa teclas (`PlayerController.cs:402-405`), o al pulsar `Espacio`/`C` en PC (`CameraController2D.cs:180-188`). Si en móvil el jugador toca un objeto cercano sin tocar el joystick, la cámara permanece enfocada en el objetivo hasta que camine.
3. **[Bajo]** `Assets/_Projet/Scripts/UI/TutorialUI.cs:44-45, 381-387` — `TutorialSortingOrder = 300` está correctamente por debajo del teléfono (`850`) y la pausa (`5000`), y los atajos de teclado se bloquean mientras el teléfono está abierto (`TutorialUI.cs:123`). En pantallas muy anchas, si el teléfono está abierto a la derecha, el banner superior del tutorial sigue siendo clicable en sus botones `Siguiente`/`Saltar`, aunque esto no rompe ningún estado porque `AdvanceStep` es monótono y seguro.

---

## 3. Correcciones realizadas
- **Ninguna**: no se detectaron bloqueos seguros que impidan completar el flujo de primera sesión en móvil o PC.
