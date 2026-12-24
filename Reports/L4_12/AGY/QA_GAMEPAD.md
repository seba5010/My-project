# QA_GAMEPAD — Auditoría de Regla R36 (Paridad PC, Táctil y Gamepad)

**Fecha**: 2026-12-24  
**Regla auditada**: R36 (`AGENTS.md` §2.30) — Paridad de controles PC, Táctil y Gamepad (`Gamepad.current` vía Input System, con protección cuando no hay mando conectado).

---

## 1. Alcance Auditado

Se auditaron en código los siguientes scripts:
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
- `Assets/_Projet/Scripts/UI/InventoryUI.cs`
- `Assets/_Projet/Scripts/UI/TutorialUI.cs`
- `Assets/_Projet/Scripts/UI/EscapeRouter.cs`
- Apoyos relacionados: `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`, `Assets/_Projet/Scripts/UI/HUDController.cs`

---

## 2. Matriz de Verificación (a–e)

### a) Movimiento con stick analógico 360° con zona muerta, sin deriva y respeto a `UIInputFocusGuard`
- **Estado**: **OK**.
- `PlayerController.ApplyStickDeadzone(Vector2, float = 0.2f)` aplica zona muerta radial (`StickDeadzone = 0.2f`) y reescala el rango activo para evitar deriva, tanto en `Gamepad.current.leftStick` como en ejes legacy.
- `PlayerController.Update()` consulta `UIInputFocusGuard.BlocksWorldMovementAndCamera` (`IsTextInputFocused || KitchenBlocksInput || IsPhoneBlockingWorld || IsModalBlockingWorld`); si es `true`, llama a `ResetMovementInputState()` y `UpdateAnimation(Vector2.zero)` y retorna sin mover al jugador ni leer `moveInput`.
- `TouchInputManager.IsWorldGestureBlocked()` respeta igualmente `UIInputFocusGuard` para gestos táctiles y ratón.

### b) Botón A (`buttonSouth`): interacción con el mundo y navegación/selección en paneles abiertos
- **Estado**: **Parcial -> Corregido**.
- **Mundo**: `PlayerController.Update()` evalúa `Gamepad.current?.buttonSouth.wasPressedThisFrame == true` (respetando `!TutorialUI.ConsumesWorldSubmit` y `BlocksWorldMovementAndCamera`) para invocar `TryInteractWithNearby()`, con el mismo radio (`1.2f`) y lógica que `KeyCode.E` o el toque contextual. En modo construcción con selección activa, `buttonSouth` invoca `build.SubmitPlacement()`.
- **Paneles abiertos**:
  - `PauseMenuUI`, `CookStationUI`, `OrderBoardUI`, `InventoryUI`, `StaffMenuUI`, `RecipeMasteryUI` y `BuildUI` aseguran selección de `EventSystem` (`EnsureModalSelection` / `BindKitchenButtons`) y navegación por cruceta/stick (`HandleDpadNavigation` / `MoveKitchenFocus`), mientras `StandaloneInputModule` procesa `Submit` (`joystick button 0` / A) y `UIInputFocusGuard.BlocksWorldMovementAndCamera` impide interactuar con el mundo detrás.
  - **Bug confirmado #1 (`PhoneUIController`)**: `PhoneUIController` no invocaba `UIInputFocusGuard.EnsureModalSelection` ni `UIInputFocusGuard.HandleDpadNavigation` cuando el teléfono estaba abierto (`HUDController.HandleGamepadModalInput()` tampoco lo hacía para el teléfono). **Corregido** en `PhoneUIController.Update()` para garantizar foco inicial y navegación D-Pad dentro de `panel.gameObject`.
  - **Bug menor #2 (`UIInputFocusGuard.MoveKitchenFocus`)**: no comprobaba `EventSystem.current == null` ni `current == null` antes de acceder a `EventSystem.current.currentInputModule`. **Corregido**.

### c) Botón Y (teléfono), Botón B (Atrás vía `EscapeRouter`) y Start (Pausa)
- **Estado**: **Parcial -> Corregido**.
- **Botón Y (`buttonNorth`)**: `PlayerController.Update()` llama a `PhoneUIController.Instance.TogglePhone()` cuando `UIInputFocusGuard.IsGamepadNorthPressed()` es `true` (y no hay texto enfocado, cocina, modal ni `Time.timeScale == 0`). Se añadió respaldo en `PhoneUIController.Update()` únicamente cuando `PlayerController.Instance == null` para no depender de la presencia del jugador sin provocar doble toggle.
- **Start (`startButton`)**: `PauseMenuUI.ProcessEscapeAndBack()` lee `UIInputFocusGuard.IsGamepadStartPressed()` respetando `EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause)` y abre/cierra la pausa correctamente.
- **Botón B (`buttonEast`) vía `EscapeRouter`**:
  - **Bug confirmado #3**: `EscapeRouter.IsEscapePressedThisFrame()` y `EscapeRouter.HandleBackPress()` solo evaluaban `Keyboard.current?.escapeKey` / `KeyCode.Escape`, ignorando `Gamepad.current?.buttonEast`. Tampoco `OrderBoardUI.Update()`, `InventoryUI.IsEscapePressed()` ni `PhoneUIController.Update()` aceptaban `buttonEast` vía `EscapeRouter`, y `HUDController.HandleGamepadModalInput()` cerraba modales/teléfono con `IsGamepadBackPressed()` sin consumir el evento en `EscapeRouter` (riesgo de doble cierre en el mismo frame).
  - **Corregido**:
    - Se agregó `EscapeRouter.IsBackOrEscapePressedThisFrame()` (`IsEscapePressedThisFrame() || UIInputFocusGuard.IsGamepadBackPressed()`), manteniendo `IsEscapePressedThisFrame()` sin B para que pulsar B en el mundo no abra `PauseMenuUI`.
    - `EscapeRouter.HandleBackPress()`, `PhoneUIController.Update()` y `OrderBoardUI.Update()` ahora usan `EscapeRouter.IsBackOrEscapePressedThisFrame()`.
    - `InventoryUI.IsEscapePressed()` ahora retorna `EscapeRouter.IsEscapePressedThisFrame() || UIInputFocusGuard.IsGamepadBackPressed()`.
    - `HUDController.HandleGamepadModalInput()` ahora consume el cierre en `EscapeRouter.TryConsume(...)` antes de cerrar teléfono o modales.

### d) Conexión / desconexión de mando a mitad de partida
- **Estado**: **OK**.
- Todos los accesos a `Gamepad.current` usan comprobación de nulo (`!= null` o `?.`).
- `PlayerController.OnEnable()` / `OnDisable()` suscriben/desuscriben `InputSystem.onDeviceChange`; al desconectar o quitar un `Gamepad`, `HandleInputDeviceChange` limpia `moveInput`, `velocidadActual`, `isMoving` y actualiza la animación a reposo (`Vector2.zero`).

### e) Paridad en PC sin mando
- **Estado**: **OK**.
- Cuando `Gamepad.current == null`, todas las rutas de gamepad retornan `false` o `Vector2.zero` sin alterar teclado/ratón (`WASD`, flechas, `E`, `Return`, `Escape`, `P`, `H`) ni los controles táctiles en `TouchInputManager`.

---

## 3. Archivos Modificados y Creados

### Modificados (cambios mínimos)
- `Assets/_Projet/Scripts/UI/EscapeRouter.cs`
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`
- `Assets/_Projet/Scripts/UI/HUDController.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
- `Assets/_Projet/Scripts/UI/InventoryUI.cs`

### Creados (Pruebas EditMode con simulación de Gamepad)
- `Assets/_Projet/Scripts/Core/Editor/GamepadEditModeTests.cs`:
  - `Unity.InputSystem.dll` está referenciado en el proyecto (`InputSystem.AddDevice<Gamepad>()`, `InputSystem.QueueStateEvent`, `InputSystem.Update()`, `InputSystem.RemoveDevice()`).
  - Verifica movimiento con stick y deadzone + bloqueo por `UIInputFocusGuard`, botón B vía `EscapeRouter` (sin abrir pausa), botón Y y Start, y desconexión a mitad de partida sin excepciones ni deriva.
  - `TearDown` usa `try / finally` para eliminar dispositivos agregados, reiniciar `EscapeRouter.ResetForTests()`, restaurar `Time.timeScale`, `EventSystem.current` y campos estáticos reales.

---

## 4. Verificación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py`  
Resultado: **0 errores** (exit code `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (163 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
