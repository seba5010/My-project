# QA_TUTORIAL_TACTIL — Auditoría del Tutorial Táctil de Don Mateo

## 1. Alcance
Revisión integral del tutorial de Don Mateo (`TutorialManager`, `TutorialUI`, `TutorialTargetIndicator`) y bloqueo de salida (`RestaurantExitDoorTrigger`) para juego en móvil con joystick virtual y botón de acción táctil (`MobileTouchControlsUI`), manteniendo compatibilidad con PC y los cambios recientes de layout del HUD (`Reports/L4_12/AGY/QA_HUD_RELACIONES.md`).

---

## 2. Hallazgos y Correcciones Aplicadas

### 2.1 Textos de control por plataforma (Móvil vs PC)
- **Archivo**: `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (`GetMessageForStep`)
- **Hallazgo**: Los pasos `CookFirstDish` y `ServeCustomer` decían siempre `"toca"` (incluso en PC) y no mencionaban el joystick ni el botón de acción en móvil.
- **Corrección**: Se consulta `MobileTouchControlsUI.IsMobilePlatform()` sin alterar el texto narrativo:
  - **Móvil**:
    - `CookFirstDish`: `"¡Excelente! Ahora toca la Cocina a Gas (o usa el joystick y el botón de acción) para preparar tu primer platillo."`
    - `ServeCustomer`: `"Si está cerrado, toca CERRADO para abrir. Toca la mesa (o usa el joystick y el botón de acción) para tomar el pedido. Cuando el plato esté listo, retíralo de la estación y sírvelo en la mesa; al cobrar avanzarás."`
  - **PC**:
    - `CookFirstDish`: `"¡Excelente! Ahora haz clic en la Cocina a Gas (o acércate con WASD y pulsa E) para preparar tu primer platillo."`
    - `ServeCustomer`: `"Si está cerrado, haz clic en CERRADO para abrir. Haz clic en la mesa (o acércate con WASD y pulsa E) para tomar el pedido. Cuando el plato esté listo, retíralo de la estación y sírvelo en la mesa; al cobrar avanzarás."`

- **Archivo**: `Assets/_Projet/Scripts/UI/TutorialUI.cs` (`SkipLabel`, `ShowStep`)
- **Hallazgo**: `SkipLabel` y el texto de `NextButton` usaban `Application.isMobilePlatform` en vez de `MobileTouchControlsUI.IsMobilePlatform()`, ignorando `DeviceType.Handheld` y la simulación móvil en Editor (`simulateMobileInEditor`).
- **Corrección**: Se reemplazó por `MobileTouchControlsUI.IsMobilePlatform()`, mostrando `"Saltar ✕"` y `"Siguiente"` / `"Finalizar"` limpios en móvil y los atajos `"Retroceso / LB"`, `"N / X"` y `"Enter / A"` en PC.

- **Archivo**: `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs` (`DefaultLabel`)
- **Hallazgo**: El texto flotante por defecto de la flecha mostraba `"¡TOCA AQUÍ!"` también en PC.
- **Corrección**: Se usa `DefaultLabel` (`"¡TOCA AQUÍ!"` en móvil, `"¡CLIC / E!"` en PC).

### 2.2 Punteros sobre el HUD tras `QA_HUD_RELACIONES.md`
- **Archivo**: `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs` (`RefreshServiceTarget`, `RefreshPhoneTarget`)
- **Verificación**:
  - `RefreshPhoneTarget` apunta a `PhoneUIController.PhoneTab` cuando el teléfono está cerrado y a `Tile_Tienda` cuando está abierto, usando `PointToUITransform` con `LayoutElement.ignoreLayout = true` y `raycastTarget = false`.
  - `RefreshServiceTarget` apunta a `HUDController.openCloseButton` (`CERRADO`/`ABIERTO`) cuando el restaurante está cerrado. Se unificó su creación de flecha con `PointToUITransform(hud.openCloseButton.transform, ...)` para garantizar `LayoutElement.ignoreLayout = true` también en ese botón.

### 2.3 Prevención de bloqueo si el jugador completó la acción antes del paso
- **Archivo**: `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (`HandleCookingStarted`, `HandleCustomerServed`, `ResolveEffectiveStep`, `HasActiveOrReadyDishOnStation`)
- **Hallazgo**: Si el jugador cocinaba un plato o servía y cobraba a un cliente durante `HarvestFirstCrop` antes de pasar a `CookFirstDish` o `ServeCustomer`, los eventos previos se descartaban y el paso siguiente quedaba esperando una acción ya realizada.
- **Corrección**:
  - Se registran `cookedDishBeforeStep` y `servedCustomerBeforeStep` cuando ocurren en pasos anteriores.
  - Al avanzar a `CookFirstDish` (o reanudar en `Start`), `ResolveEffectiveStep` verifica esos flags y si existe algún plato cocinándose, en preparación o listo en `CookingStation.allActiveStations`, avanzando sin bloquear al jugador.

### 2.4 Higiene de raycasts en botones `Siguiente` y `Saltar` (R20)
- **Archivo**: `Assets/_Projet/Scripts/UI/TutorialUI.cs` (`EnsureVisualHierarchy`, `SyncPhoneRaycastBlock`)
- **Verificación**: `panelBackground`, `innerParchment`, `avatarImage`, `avatarFrame`, `speakerNameText`, `stepBadgeText`, `instructionText`, `nextButtonText` y `skipButtonText` tienen `raycastTarget = false`. Los botones `NextBtn` y `SkipBtn` tienen `raycastTarget = true` y se colocan al final de la jerarquía (`SetAsLastSibling()`), por lo que reciben el toque normalmente.

### 2.5 Aviso `"Termina el tutorial para salir a Vicuña"`
- **Archivo**: `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs`
- **Verificación**: `IsCityAccessAllowed` evalúa `IsExitAllowedByTutorial()` antes de `CityAccessConfig`. Mientras `TutorialManager.isTutorialActive` sea `true` y `currentStep != Completed`, devuelve `TutorialBlockedMessage` (`"Termina el tutorial para salir a Vicuña"`) tanto en `InteractionPrompt` como en `TryExitToVicuna`.

---

## 3. Pruebas EditMode Agregadas
Se creó la suite `Assets/_Projet/Scripts/Core/Editor/QaTutorialTactilEditModeTests.cs` (`[Category("QA_TUTORIAL_TACTIL")]`):
- `MobileVsPC_InstructionsAndButtonLabels_MatchPlatform`
- `TutorialTargetIndicator_PointsToOpenCloseButton_WithIgnoreLayout`
- `PrecompletedActions_DoNotSoftlockSubsequentSteps`
- `PreexistingCookingStation_AdvancesPastCookFirstDish`
- `RaycastHygiene_ParchmentOff_NextAndSkipButtonsWorkOnTap`
- `ExitDoorWarning_TerminaElTutorialParaSalir_BlocksWhileActive`

> **Nota de ejecución**: Por restricción explícita de la tarea (`NO ejecutes Unity`), las pruebas no se ejecutaron en Unity Test Runner y quedan listas para correr en EditMode.
