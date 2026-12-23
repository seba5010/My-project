# QA_TACTIL — Auditoría de Controles Táctiles, Cámara, Gamepad y Bloqueos de Foco

Fecha: 2026-12-22
Agente: Antigravity (Gemini Hydrogen Medium)
Reglas auditadas: `AGENTS.md` R28, R32, R36, R37

## 1. Resumen de Verificación por Requisito

| Requisito | Estado | Evidencia / Hallazgos |
| :--- | :--- | :--- |
| Joystick abajo-izquierda y botón de acción abajo-derecha solo en táctil y ocultos en PC (R28.1) | **PASS** | `MobileTouchControlsUI.cs:50-81, 94-101, 234-299`: `IsMobilePlatform()` devuelve `false` en `UNITY_STANDALONE*` y `Application.isMobilePlatform \|\| DeviceType.Handheld` en Android. `Awake()` llama `gameObject.SetActive(false)` y `EnsureInstalled` llama `HideInstalledControls()` en PC. `JoystickBase` anclado en `(0,0)` (`anchoredPosition (36, 36)`, `128x128`) y `MobileActionButton` en `(1,0)` (`anchoredPosition (-46, 100)`, `80x80`). |
| Toque que empieza sobre UI nunca mueve ni hace zoom a la cámara (`EventSystem.IsPointerOverGameObject(touchId)`) (R32) | **CORREGIDO** | `TouchInputManager.cs:77-81`: `IsTouchOverUI(int touchId)` incluía respaldo `EventSystem.current.IsPointerOverGameObject()` sin ID (puntero mouse `-1`), riesgoso en multi-toque Android. Se dejó únicamente `IsPointerOverGameObject(touchId)`. Además, `HandleNewInputSystem()` (`TouchInputManager.cs:117-147`) iteraba `touch.touches.Count > 0` (siempre `true` cuando existe `Touchscreen.current` por los 10 slots fijos) y solo leía `touches[0]`; ahora detecta los slots activos (`active0`, `active1`). |
| Pellizco para zoom con límites | **PASS** | `TouchInputManager.cs:152-177, 408-427` y `CameraController2D.cs:23-25, 311-315`: pellizco de 2 dedos bloqueado si algún dedo está/inició sobre UI, y `Zoom()` acota `targetZoom` con `Mathf.Clamp(..., minZoom, maxZoom)` (`3.5f..12f`, o `3.5f..7.5f` en interior). |
| Multi-toque (joystick con un dedo y botón con otro) funciona a la vez | **PASS** | `MobileTouchControlsUI.cs:684-715`: `JoystickPointerTrigger` (`IPointerDownHandler`/`IDragHandler`/`IPointerUpHandler`) y `MobileActionButton` (`Button` + `ActionTouchFeedback`) procesan `PointerEventData` independientes por `pointerId` vía `EventSystem`, mientras `TouchInputManager` ignora ambos toques por `IsTouchOverUI(touchId)`. |
| Teléfono abierto y modo construcción bloquean movimiento y cámara (`UIInputFocusGuard`) (R36) | **CORREGIDO** | Ver sección 2 (Hallazgos B1–B4). |
| Gamepad: stick mueve, A interactúa, Y abre teléfono (R36) | **PASS (con observación fuera de alcance)** | `PlayerController.cs:274-295, 337-350`: `leftStick` + `dpad` mueven; `buttonSouth` / `JoystickButton0` interactúa (`TryInteractWithNearby()`); `buttonNorth` llama `PhoneUIController.Instance.TogglePhone()`. Observación: en `PlayerController.cs:245-253` (fuera de los archivos editables), cuando el teléfono está abierto (`BlocksWorldInput == true`), `Update()` retorna antes de llegar a `buttonNorth`, por lo que `Y` abre el teléfono pero cerrarlo con `Y` depende de `PhoneUIController`/input UI. |
| Cámara sigue al jugador dentro de los límites del restaurante y expansiones (R37) | **PASS** | `CameraController2D.cs:118-123, 141-154, 192-210, 367-450`: `dynamicRoomBounds` activa seguimiento centrado (`isFollowing = true`, `followOffset = Vector2.zero`), suscribe `GameEvents.OnExpansionUnlocked` y `RefreshInteriorRoomBounds()` expande `minBounds`/`maxBounds` con cada `RestaurantExpansionRoom` desbloqueado, acotando en `PosicionAcotada()`. |

## 2. Hallazgos y Correcciones Aplicadas

1. **B1 — `TouchInputManager.cs:77-81` (`IsTouchOverUI`) y `117-147` (`HandleNewInputSystem`)**:
   - *Hallazgo*: `IsTouchOverUI(int touchId)` llamaba `IsPointerOverGameObject(touchId) || IsPointerOverGameObject()`, mezclando el puntero de mouse `-1` en evaluaciones táctiles. En `HandleNewInputSystem()`, `touch.touches.Count > 0` era siempre verdadero con `Touchscreen.current != null` y solo consultaba `touch.touches[0]`.
   - *Corrección*: `IsTouchOverUI` usa exclusivamente `EventSystem.current.IsPointerOverGameObject(touchId)`. `HandleNewInputSystem()` ahora busca los slots activos reales (`active0`, `active1`) en `touch.touches`.

2. **B2 — `UIInputFocusGuard.cs:15-22`**:
   - *Hallazgo*: `UIInputFocusGuard` solo exponía `KitchenBlocksInput` e `IsTextInputFocused`, sin un guard unificado para teléfono abierto ni modo construcción.
   - *Corrección*: Se agregaron `IsPhoneBlockingWorld`, `IsBuildModeActive` y `BlocksWorldMovementAndCamera` (`IsTextInputFocused || KitchenBlocksInput || IsPhoneBlockingWorld || IsBuildModeActive`).

3. **B3 — `CameraController2D.cs:29, 177, 302, 311`**:
   - *Hallazgo*: `EntradaExteriorBloqueada` solo bloqueaba la cámara cuando `enVicuna == true`, dejando sin bloqueo `Pan()`, `Zoom()` y atajos de teclado dentro de `02_Restaurant` cuando el teléfono estaba abierto o en modo construcción.
   - *Corrección*: Reemplazado por `IsCameraInputBlocked => UIInputFocusGuard.BlocksWorldMovementAndCamera` en `Update()`, `Pan()` y `Zoom()`.

4. **B4 — `TouchInputManager.cs:83-88, 145, 224, 279, 326, 399, 411, 502, 553, 608` y `MobileTouchControlsUI.cs:588, 607, 629, 663, 679`**:
   - *Hallazgo*: `TouchInputManager` seguía haciendo `Pan()` de cámara en modo construcción cuando `selectedFurniture == null` y no bloqueaba gestos de mouse cuando `PhoneUIController.BlocksWorldInput` estaba activo. `MobileTouchControlsUI` no bloqueaba el joystick ni el botón de acción cuando el teléfono o el modo construcción estaban activos.
   - *Corrección*: `TouchInputManager` bloquea gestos del mundo ante `IsWorldGestureBlocked()` y suprime `Pan()`/`Zoom()` en `UIInputFocusGuard.IsBuildModeActive` (conservando colocación/movimiento de muebles). `MobileTouchControlsUI` reinicia el joystick y bloquea `OnActionButtonClicked()` cuando `UIInputFocusGuard.BlocksWorldMovementAndCamera` es verdadero.

5. **Observación fuera de alcance (no editable en esta tarea)**:
   - `PlayerController.cs:245-253` bloquea movimiento ante `KitchenBlocksInput`, `IsTextInputFocused` y `PhoneUIController.BlocksWorldInput`, pero no consulta `BuildManager.isBuildMode` para bloquear WASD/stick analógico en PC/Gamepad durante el modo construcción.

## 3. Archivos Tocados y Pruebas

- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs` (EDITADO)
- `Assets/_Projet/Scripts/Input/CameraController2D.cs` (EDITADO)
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs` (EDITADO)
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs` (EDITADO)
- `Assets/_Projet/Scripts/Core/Editor/QaTactilEditModeTests.cs` (NUEVO — 5 pruebas EditMode `[Category("VDC_QA_TACTIL")]`)
- `Reports/L4_12/AGY/QA_TACTIL.md` (NUEVO)

**Ejecución de Unity**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).


## 4. FIX_CAMARA_CONSTRUCCION

Fecha: 2026-12-22
Agente: Antigravity (Gemini Hydrogen Medium)

### Diagnóstico (BuildManager, BuildUI, CameraController2D y PlayerController)
- En `02_Restaurant`, `PlazaCompositionBuilder.SceneSplitR1.cs:559` configura la cámara mediante `CameraController2D.SetupInteriorFollowCamera` (`CameraController2D.cs:362-383`) con `isFollowing = true`, `dynamicRoomBounds = true`, `defaultZoom = 5.0f` (`minZoom = 3.5f`, `maxZoom = 7.5f`) y límites base `(-9, -12)..(9, 6)` (`18x18` unidades), expandidos por cada `RestaurantExpansionRoom` desbloqueada (`CameraController2D.cs:389-412`). Con `orthographicSize = 5.0f` en móvil apaisado (`10` unidades visibles en vertical), el comedor, la cocina y las expansiones desbloqueadas **no caben** completos en pantalla.
- Además, `PlayerController.cs:245-256` no bloquea el movimiento en modo construcción, mientras que `UIInputFocusGuard.BlocksWorldMovementAndCamera` (`UIInputFocusGuard.cs:21`) sí bloqueaba el joystick móvil, el paneo y el zoom cuando `BuildManager.isBuildMode == true`, impidiendo al jugador desplazarse o encuadrar todas las casillas válidas en construcción (`BuildManager.cs:260-275`, `BuildUI.cs:81-87`).

### Decisión Tomada y Cambios Aplicados
Se habilita el desplazamiento (pan) y zoom de cámara durante el modo construcción siempre que el toque **no** comience sobre la UI (R32) ni sobre el mueble/fantasma que se está arrastrando, dejando el bloqueo global de cámara y movimiento únicamente para texto enfocado, UI de cocina y teléfono abierto:

1. **`Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:21-22`**:
   - Se removió `IsBuildModeActive` de `BlocksWorldMovementAndCamera` (conservando la propiedad pública `IsBuildModeActive` en línea `18-19`), dejando el bloqueo en `IsTextInputFocused || KitchenBlocksInput || IsPhoneBlockingWorld`.
2. **`Assets/_Projet/Scripts/Input/CameraController2D.cs:29-30, 177, 302, 311`**:
   - `IsCameraInputBlocked` ahora depende de `UIInputFocusGuard.BlocksWorldMovementAndCamera` sin bloquear `Pan()` ni `Zoom()` en modo construcción.
3. **`Assets/_Projet/Scripts/Input/TouchInputManager.cs:33, 84-127, 190-313, 449-590, 650-680`**:
   - Agregado `touchStartedOnDraggedFurniture` y `IsTouchOverDraggedFurniture(Vector2 screenPos)` para detectar al inicio del toque si el usuario tocó el `ghostPreviewInstance` activo en `BuildManager`.
   - En `HandleNewInputSystem()` y `ProcessSingleTouch()`: si el toque inició sobre el mueble arrastrado, el arrastre actualiza `BuildManager.UpdateHoverPosition()` y al soltar llama `TryPlaceObject()`; si inició fuera de la UI y fuera del mueble, el arrastre hace `Pan()` de la cámara (sin colocar el mueble por accidente al soltar) y el toque corto (tap) sin arrastre coloca el mueble en la casilla tocada.
   - En pellizco de 2 dedos (`HandleNewInputSystem()` y `HandleTouches()`): se removió `UIInputFocusGuard.IsBuildModeActive`, manteniendo el bloqueo por `touchStartedOnUI`, `IsTouchOverUI` (R32) y `touchStartedOnDraggedFurniture`.
   - En entrada de ratón (`HandleNewInputSystem()` y `HandleMouseInput()`): removido `if (!UIInputFocusGuard.IsBuildModeActive)` del arrastre izquierdo para permitir paneo cuando no hay mueble seleccionado.

### Pruebas en `Core/Editor` Detectadas
- `Assets/_Projet/Scripts/Core/Editor/QaTactilEditModeTests.cs` contiene 3 pruebas de la pasada anterior (`UIInputFocusGuard_BlocksWorld_WhenPhoneOpenOrBuildModeActive` en línea `65`, `CameraController2D_BlocksPanAndZoom_WhenPhoneOpenOrBuildModeActive` en líneas `99-104` y `MobileTouchControlsUI_BlocksJoystickAndAction_WhenBuildModeActive` en línea `169`) que aún esperan el bloqueo en modo construcción. No fueron modificadas por restricción estricta de archivos editables en esta tarea; quedan pendientes de actualización en una pasada de pruebas.
- **Ejecución de Unity**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
