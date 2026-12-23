# QA_GAMEPAD — Auditoría y Corrección de Control por Gamepad (R36 / R28 / R32)

**Fecha**: 2026-12-22
**Agente**: Antigravity (Gemini Hydrogen Medium)
**Alcance editado**:
- `Assets/_Projet/Scripts/Characters/PlayerController.cs` (solo lectura de entrada)
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/UI/HUDController.cs` (solo entrada de gamepad)
- `Assets/_Projet/Scripts/Core/Editor/QaGamepadEditModeTests.cs` (nuevo)

---

## Hallazgos y Correcciones

1. **Botón A (interacción) ejecutaba `TryInteractWithNearby()` dos veces en el mismo frame**
   - **Hallazgo**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:269-287` (antes de la edición). Con `Active Input Handling = Both`, pulsar A en el gamepad disparaba simultáneamente `Input.GetKeyDown(KeyCode.JoystickButton0)` y `Gamepad.current.buttonSouth.wasPressedThisFrame`, llamando dos veces a `TryInteractWithNearby()` (o junto a `E`/`Enter`).
   - **Corrección**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:316-328`. Unificada la detección de `KeyCode.E`, `KeyCode.Return`, `KeyCode.JoystickButton0` y `Gamepad.current.buttonSouth.wasPressedThisFrame` en un único `bool interactPressed` para garantizar como máximo una interacción por pulsación/frame.

2. **Botón Y abría el teléfono, pero no podía cerrarlo**
   - **Hallazgo**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:245-253` y `288-295` (antes de la edición). Cuando el teléfono estaba abierto (`PhoneUIController.Instance.BlocksWorldInput == true`), `PlayerController.Update()` retornaba antes de leer `pad.buttonNorth.wasPressedThisFrame`, impidiendo cerrar el teléfono con el botón Y.
   - **Corrección**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:283-292` y `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:81-90`. Se movió la lectura de `UIInputFocusGuard.IsGamepadNorthPressed()` (`buttonNorth` / `JoystickButton3`) antes del retorno temprano por bloqueo de mundo, manteniendo el bloqueo si hay campo de texto enfocado, cocina abierta, otro modal abierto o pausa (`Time.timeScale == 0f`).

3. **Stick analógico: deriva residual en ejes legacy y falta de limpieza al desconectar el gamepad**
   - **Hallazgo**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:355-375` y `397-417` (antes de la edición). `Input.GetAxisRaw("Horizontal"/"Vertical")` podía introducir deriva pequeña que `MoveCharacter()` aplicaba en interiores sin umbral de `isMoving`, y al desconectar el gamepad o deshabilitar el componente no se limpiaba `moveInput`/`isMoving`.
   - **Corrección**: `Assets/_Projet/Scripts/Characters/PlayerController.cs:226-277` y `378-408`. Agregado `ApplyStickDeadzone(Vector2, float = 0.2f)` (zona muerta radial de `0.2f` con reescalado suave y puesta a cero explícita si `!isMoving`), aplicada tanto a `Gamepad.current.leftStick` como a `Input.GetAxisRaw`; además `OnEnable`/`OnDisable` y `InputSystem.onDeviceChange` limpian `moveInput`, `velocidadActual` e `isMoving` cuando un `Gamepad` se desconecta o remueve.

4. **`UIInputFocusGuard` no bloqueaba el movimiento del chef con modales abiertos (pausa, inventario, maestría, comandas, personal, etc.)**
   - **Hallazgo**: `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:20-21` y `Assets/_Projet/Scripts/Characters/PlayerController.cs:245` (antes de la edición). `BlocksWorldMovementAndCamera` y `PlayerController.Update()` solo comprobaban texto, cocina y teléfono, permitiendo mover al chef o interactuar detrás de Pausa, Inventario, Maestría, Comandas o Personal.
   - **Corrección**: `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:21-36` y `Assets/_Projet/Scripts/Characters/PlayerController.cs:294-299`. Agregado `UIInputFocusGuard.IsModalBlockingWorld` (incluyendo `PauseMenuUI.IsPaused`, `InventoryUI`, `RecipeMasteryUI`, `OrderBoardUI`, `StaffMenuUI` vía `GetStaffMenuRoot()`, `DaySummaryUI`, `CropSelectionUI`, `NPCConversationDialogueUI`, `VendorUI`, `MarketUI` y `CraftingUI`) e integrado en `BlocksWorldMovementAndCamera` y `PlayerController.Update()`.

5. **Botón `Start` no pausaba y botón `B` no cerraba la pausa ni los modales abiertos como `ESC`**
   - **Hallazgo**:
     - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:150` (antes de la edición) solo leía `KeyCode.Escape`.
     - `Assets/_Projet/Scripts/UI/InventoryUI.cs:97-103`, `RecipeMasteryUI.cs:180-186`, `OrderBoardUI.cs:170`, `StaffMenuUI.cs:106-112` y `PhoneUIController.cs:531` no leían el botón `B` del gamepad (`buttonEast` / `JoystickButton1`).
   - **Corrección**:
     - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:148-193`: `Start` (`IsGamepadStartPressed()`) alterna pausa igual que `Escape`; `B` (`IsGamepadBackPressed()`) cierra edición táctil, ajustes táctiles o `Resume()` solo cuando ya está abierto (sin pausar desde el juego).
     - `Assets/_Projet/Scripts/UI/HUDController.cs:329-406` y `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:92-108`: `HandleGamepadModalInput()` intercepta `B` cuando está abierto el teléfono (`TryNavigatePhoneBack()`) o los modales de Personal, Maestría, Inventario, Comandas o Construcción para cerrarlos igual que `ESC`.

6. **Paneles abiertos sin botón seleccionado inicial ni navegación con cruceta (D-pad)**
   - **Hallazgo**: `PauseMenuUI.cs`, `InventoryUI.cs`, `RecipeMasteryUI.cs`, `OrderBoardUI.cs` y `StaffMenuUI.cs` no asignaban selección inicial en `EventSystem.current`, y `StandaloneInputModule` (usado en todo el proyecto) no navega con `Gamepad.current.dpad`.
   - **Corrección**:
     - `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:110-154`: agregados `EnsureModalSelection(GameObject)` (selecciona el primer `Selectable` activo e interactuable dentro del modal) y `HandleDpadNavigation(GameObject)` (navega con la cruceta restringido al árbol del modal).
     - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:140-146`, `317`, `325`, `845` y `Assets/_Projet/Scripts/UI/HUDController.cs:348-405`: aplican selección inicial y navegación con cruceta en Pausa, Ajustes Táctiles, Personal, Maestría, Inventario, Comandas y Construcción.

---

## Pruebas EditMode Agregadas (`QaGamepadEditModeTests.cs`)

Suite `[Category("VDC_QA_GAMEPAD")]` en `Assets/_Projet/Scripts/Core/Editor/QaGamepadEditModeTests.cs` (6 pruebas):
1. `StickDeadzone_EliminatesDriftAndRescalesActiveRange`
2. `PlayerController_OnDisable_ResetsMovementInput_NoStuckWalkOnDisconnect`
3. `PauseMenuUI_PauseAndResume_SetsInitialSelectionAndBlocksWorld`
4. `UIInputFocusGuard_BlocksWorldAndSelectsInitialButton_ForRestaurantModals`
5. `PhoneUIController_TogglePhone_OpensAndCloses_AndBlocksWorldWhenOpen`
6. `HUDController_HandleGamepadModalInput_SelectsInitialButtonInOpenModal`

**Estado de ejecución**:
- Unity EditMode/PlayMode: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- Verificación estática de balance de llaves `{}` en los 5 archivos C# tocados: `PASS` (`diff = 0`).
