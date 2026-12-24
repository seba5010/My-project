# FIX_TACTIL.md — Verificación y Corrección Táctil (L4_12 AGY)

**Proyecto:** Villa del Chef  
**Auditoría base:** `Reports/L4_12/AGY/AUDIT_TACTIL.md` (sección 5, hallazgos 5.1 a 5.7)  
**Reglas respetadas:** R28 (joystick solo en móvil, oculto en PC), R32 (toques sobre UI no mueven cámara), R36 (paridad y respeto a `UIInputFocusGuard`). Sin ejecución de Unity, sin cambios en arte, escenas, `SaveData`, recompensas ni fórmulas de economía.

---

## 1. Verificación de hallazgos (5.1 a 5.7)

| Hallazgo | Estado | Evidencia y resolución |
|---|---|---|
| **5.1** `VirtualJoystick.cs` no chequea `UIInputFocusGuard` ni plataforma móvil | **DESCARTADO** | Búsqueda (`Select-String`) en `Assets/` (`*.cs`, `*.unity`, `*.prefab`, `*.asset`) por `VirtualJoystick` y su GUID `ffd9d36b153b28f4aa06a89ebcb9bb13` arrojó **0 referencias** fuera de `Assets/_Projet/Scripts/UI/VirtualJoystick.cs`. El joystick real en `02_Restaurant`, `03_Prologue` y `05_Vicuna` es `MobileTouchControlsUI` (instanciado por `HUDController.cs` vía `MobileTouchControlsUI.EnsureInstalled`), que ya verifica `IsMobilePlatform()`, `gameObject.SetActive(false)` en PC y `UIInputFocusGuard.BlocksWorldMovementAndCamera`. No se modificó `VirtualJoystick.cs`. |
| **5.2** `HandleTap` y `TryInteractWithNearby` solo chequean `KitchenBlocksInput` | **CONFIRMADO** | `TouchInputManager.HandleTap` (`TouchInputManager.cs:639`) y `PlayerController.TryInteractWithNearby` (`PlayerController.cs:528`) solo verificaban `UIInputFocusGuard.KitchenBlocksInput`, permitiendo interacciones con el mundo a través de otros paneles/modales abiertos (teléfono, inventario, pausa, etc.). Corregido a `IsWorldGestureBlocked()` en `TouchInputManager.HandleTap` y `UIInputFocusGuard.BlocksWorldMovementAndCamera` en `PlayerController.TryInteractWithNearby`. |
| **5.3** Multitouch: joystick + pellizco simultáneos sin arbitraje | **DESCARTADO** | `MobileTouchControlsUI` construye la base del joystick (y `floatingTouchAreaGO` en modo flotante) como `Image` uGUI con `raycastTarget = true`. Tanto `TouchInputManager.HandleTouches()` como `HandleNewInputSystem()` evalúan `IsTouchOverUI(touchId, ...)` (`EventSystem.current.IsPointerOverGameObject(touchId)`) en `Began` y en multitouch (`touchCount >= 2` / `pressedCount >= 2`), marcando `pinchBlocked = true` y `singleTouchActive = false` si cualquiera de los toques cae sobre UI. Ya existe arbitraje vía `EventSystem`. |
| **5.4** Toque que interactúa a través de panel abierto (duplicado de 5.2) | **CONFIRMADO** | Mismo origen y corrección que 5.2 (`TouchInputManager.HandleTap` y `PlayerController.TryInteractWithNearby`). |
| **5.5** Botón de acción sin objetivo / gap en `TryInteractWithNearby` | **CONFIRMADO (parcial)** | `MobileTouchControlsUI.OnActionButtonClicked` ya verificaba `UIInputFocusGuard.BlocksWorldMovementAndCamera`, pero delegaba en `PlayerController.TryInteractWithNearby()`, que solo chequeaba `KitchenBlocksInput`. Cerrado al actualizar `TryInteractWithNearby()` a `UIInputFocusGuard.BlocksWorldMovementAndCamera`. |
| **5.6** Pérdida de foco de app con dedo apretado — joystick/toque "pegado" | **CONFIRMADO** | Ni `MobileTouchControlsUI`, ni `TouchInputManager`, ni `PlayerController` implementaban `OnApplicationFocus(bool)` / `OnApplicationPause(bool)`. Si la app perdía el foco o se pausaba con el dedo presionado, el estado de arrastre y `touchMoveInput` podían quedar pegados. Corregido agregando `OnApplicationFocus` y `OnApplicationPause` en los tres scripts para resetear joystick, estado táctil/ratón y `touchMoveInput`. |
| **5.7** Zoom con rueda ignora el bloqueo general de UI | **CONFIRMADO (parcial)** | `CameraController2D.HandleMouseWheelZoom()` solo verificaba `IsPointerOverGameObject()` y `PhoneUIController.BlocksWorldInput`, sin comprobar `IsCameraInputBlocked` (`UIInputFocusGuard.BlocksWorldMovementAndCamera`) antes de leer la rueda. El clamp de `targetZoom` y `ClampPosition()` ya estaban implementados en `Zoom()` y los caminos de movimiento. Corregido agregando `if (IsCameraInputBlocked) return;` al inicio de `HandleMouseWheelZoom()`. |

---

## 2. Archivos modificados y creados

- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`:
  - `HandleTap`: usa `IsWorldGestureBlocked()` en lugar de `UIInputFocusGuard.KitchenBlocksInput`.
  - `ResetInputOnFocusLoss()` + `OnApplicationFocus(bool)` + `OnApplicationPause(bool)`: resetea `CancelTouch()`, `pinchBlocked`, `isMousePanDragging`, `mouseStartedOnUI` y `mousePressConsumed`.
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`:
  - `TryInteractWithNearby`: usa `UIInputFocusGuard.BlocksWorldMovementAndCamera` en lugar de `UIInputFocusGuard.KitchenBlocksInput`.
  - `OnApplicationFocus(bool)` + `OnApplicationPause(bool)`: resetea `touchMoveInput = Vector2.zero`.
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`:
  - `OnApplicationFocus(bool)` + `OnApplicationPause(bool)`: llama a `ResetJoystickState()` al perder foco o pausar.
- `Assets/_Projet/Scripts/Input/CameraController2D.cs`:
  - `HandleMouseWheelZoom`: agrega `if (IsCameraInputBlocked) return;` al inicio.
- `Assets/_Projet/Scripts/Core/Editor/FixTactilEditModeTests.cs` (nuevo):
  - 6 pruebas EditMode cubriendo bloqueo de `HandleTap` y `TryInteractWithNearby` con panel abierto, reseteo de `MobileTouchControlsUI` y `TouchInputManager` en `OnApplicationFocus(false)` / `OnApplicationPause(true)`, bloqueo de `HandleMouseWheelZoom`, y visibilidad R28 en PC.

---

## 3. Validación de compilación (`precompila.py`)

Ejecutado `python Reports/Dispatch/precompila.py` tras todas las ediciones (código de salida `0`):

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (128 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```
