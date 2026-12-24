# AUDIT_TACTIL.md — Auditoría táctil (solo lectura) L4_12 AGY

**Proyecto:** Villa del Chef  
**Directorio de trabajo:** `D:\escritorio\juego creado\My project`  
**Política de archivos:** `workspace-write` (solo lectura estricta — este informe no modifica código, arte, escenas ni SaveData)  
**Estado:** Informe de auditoría redactado, sin modificaciones aplicadas  

---

## 1. Alcance y objetivo

Auditoría **estrictamente de solo lectura** de los controles de entrada táctil (táctil móvil + PC legacy + Input System), cámara ortográfica, joystick virtual, guarda de foco de UI y paridad de controles PC/táctil/gamepad, conforme a los requisitos **R28, R32 y R36** de AGENTS.md.

**No se ha modificado ningún archivo del repositorio.** Este informe solo documenta hallazgos, clasifica gravedad y sugiere correcciones.

**Archivo de destino del informe:** `Reports/L4_12/AGY/AUDIT_TACTIL.md`

---

## 2. Archivos inspeccionados

| Archivo | Ruta | Líneas | Estado |
|---|---|---|---|
| TouchInputManager.cs | `Assets/_Projet/Scripts/Input/TouchInputManager.cs` | 745 | Leído completo |
| CameraController2D.cs | `Assets/_Projet/Scripts/Input/CameraController2D.cs` | 478 | Leído completo |
| PlayerController.cs | `Assets/_Projet/Scripts/Characters/PlayerController.cs` | 743 | Leído completo |
| MobileTouchControlsUI.cs | `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs` | 766 | Leído completo |
| UIInputFocusGuard.cs | `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs` | 309 | Leído completo |
| EscapeRouter.cs | `Assets/_Projet/Scripts/UI/EscapeRouter.cs` | 262 | Leído completo |
| VirtualJoystick.cs | `Assets/_Projet/Scripts/UI/VirtualJoystick.cs` | 119 | Leído completo |

**Tests relevantes en `Assets/_Projet/Scripts/Core/Editor/`:**
- `MobilePassL403EditModeTests.cs` (R32: toque sobre UI no mueve cámara)
- `QaTactilEditModeTests.cs` (`TouchInputManager_ProcessSingleTouch_OverUI_NeverPansCamera`)
- `MobileAndCameraQualityEditModeTests.cs` (clamp input táctil, default settings mobile UX)
- `MobileLayoutEditModeTests.cs` (`ProcessSingleTouch` con `isOverUI`)
- `FixPrimera2BajosEditModeTests.cs` (`BlocksPanWhenModalOpen`)
- `TableCustomerTapParityEditModeTests.cs`, `PlayerAndCameraControlsTest.cs`, `Protocol26Uat.cs`, `KitchenV4IntegrationQA.cs`

---

## 3. Requisitos auditados

| Requisito | Descripción |
|---|---|
| **R28** | Joystick virtual esquina inferior izquierda + botón acción circular inferior derecho en móvil; ocultos/desactivados en PC (`SetActive(false)`). |
| **R32** | En `TouchInputManager`, cada toque en `Began/Started` debe auditar `EventSystem.current.IsPointerOverGameObject(touchId)`; si inició sobre UI, prohibido transferir delta/movimiento a la cámara ortográfica. |
| **R36** | Paridad PC (WASD+click/E/Enter), Táctil (joystick inferior izquierdo + tap contextual), Gamepad. Todo respeta `UIInputFocusGuard` y bloqueo de teléfono. |

---

## 4. Hallazgos de arquitectura (funcionan correctamente)

### 4.1 TouchInputManager.cs — R32 implementado correctamente (legacy + Input System)

- `HandleTouches` (línea 380): verifica `IsWorldGestureBlocked()` al inicio (línea 382); si está bloqueado, cancela toque y retorna sin panning ni zoom.
- `IsTouchOverUI` (línea 85): usa `EventSystem.current.IsPointerOverGameObject(touchId)` + `GraphicRaycaster` como fallback al soltar.
- `ProcessSingleTouch` (línea 411): en `Began` fija `touchStartedOnUI = isOverUI`; cualquier fase posterior con `touchStartedOnUI || isOverUI` cancela y retorna **sin panning**. Panning solo en `else if (isDragging && phase == Moved)` a `CameraController2D.Instance.Pan(...)` (línea 427-431).
- `HandleNewInputSystem` (línea 188): `IsWorldGestureBlocked()` antes de procesar (línea 222); pinch con `IsTouchOverUI` por toqueId (líneas 229-245); single touch delega a `ProcessSingleTouch`; mouse como fallback (línea 260).
- `HandleMouseInput` (líneas 281-376): `mouseStartedOnUI` se marca; `if (mouseStartedOnUI || pointerOverUI) return;` (línea 324) bloquea pan/clic sobre UI.

**R32 parece implementado correctamente para legacy + Input System.**

### 4.2 MobileTouchControlsUI.cs — R28 implementado correctamente

- `IsMobilePlatform` (líneas 50-59): Editor usa `simulateMobileInEditor`; standalone falso; resto `Application.isMobilePlatform`.
- `Awake` (líneas 61-84): si no es móvil, `gameObject.SetActive(false)` y return. R28 implementado para PC.
- `BuildUIIfMissing` (líneas 235-319): joystick base anclado inferior izquierda (128×128, pos 36,36) y botón acción inferior derecha (80×80, pos -46,100); `actionButton.onClick.AddListener(OnActionButtonClicked)` (línea 314).
- `HandleJoystickDrag` (líneas 616-655): chequea `UIInputFocusGuard.BlocksWorldMovementAndCamera` y resetea si está bloqueado; llama `PlayerController.Instance.SetTouchInput(inputVector)`.
- `HandleFloatingPointerDown` (línea 585) y `HandleJoystickDown` (línea 604): también chequean `BlocksWorldMovementAndCamera`.
- `OnActionButtonClicked` (líneas 676-684): chequea `BlocksWorldMovementAndCamera`, llama `TryInteractWithNearby`.

---

## 5. Hallazgos pendientes — bugs identificados

Se identifica **1 hallazgo crítico**, **1 alto**, **2 medios** y **3 bajos**. Todos detallados con `archivo:línea`, gravedad y corrección sugerida.

### 5.1 [CRÍTICA] VirtualJoystick.cs no chequea UIInputFocusGuard ni plataforma móvil

**Archivo:** `Assets/_Projet/Scripts/UI/VirtualJoystick.cs` (119 líneas)  
**Líneas clave:** `OnDrag` (alimenta directamente `PlayerController.Instance.SetTouchInput(inputVector)`); `Awake`/`OnPointerDown`/`OnPointerUp` sin controles.

**Descripción:** `VirtualJoystick.cs` es una implementación **separada** del joystick de `MobileTouchControlsUI.cs`. Su `OnDrag` alimenta directamente al jugador **sin ningún chequeo de `UIInputFocusGuard.BlocksWorldMovementAndCamera`**. Tampoco verifica plataforma móvil ni hace `SetActive(false)` en PC. Si este joystick está activo en PC o durante modales/teléfono, puede mover al jugador sin restricciones, rompiendo R28 y R32.

**Gravedad:** Crítica (afecta directamente R28 y R32, permite movimiento sin restricciones sobre UI y en PC).

**Corrección sugerida:**
1. En `Awake`, validar `IsMobilePlatform` (o equivalente) y `gameObject.SetActive(false)` si no es móvil.
2. En `OnDrag` y `OnPointerDown`, chequear `UIInputFocusGuard.BlocksWorldMovementAndCamera` y resetear/ignorar input si está bloqueado (paralelamente a `MobileTouchControlsUI.HandleJoystickDrag`).
3. Coordinar con `MobileTouchControlsUI` para evitar dos joysticks activos simultáneamente (duplicación de input).

---

### 5.2 [ALTA] HandleTap y TryInteractWithNearby solo chequean KitchenBlocksInput, no todos los modales

**Archivo:** `Assets/_Projet/Scripts/Input/TouchInputManager.cs`  
**Líneas clave:** `HandleTap` línea 639 (`if (UIInputFocusGuard.KitchenBlocksInput) return;`); `TryInteractWithNearby` en `PlayerController.cs` líneas 527-561.

**Descripción:** `HandleTap` (línea 639) solo verifica `KitchenBlocksInput`, no todos los modales bloqueantes (teléfono, pantallas abiertas, diálogos, etc.). Lo mismo ocurre con `TryInteractWithNearby` en `PlayerController.cs`. Esto permite que un toque interactúe a través de un panel abierto (ej. cocinar, abrir estaciones, limpiar mesas) mientras hay una UI modal visible, violando el espíritu de R32 (input no debe atravesar UI bloqueante).

**Gravedad:** Alta (interacción a través de paneles abiertos).

**Corrección sugerida:** Reemplazar `UIInputFocusGuard.KitchenBlocksInput` por `UIInputFocusGuard.BlocksWorldMovementAndCamera` (o `IsWorldGestureBlocked()` equivalente) en `HandleTap` y `TryInteractWithNearby`, para que también bloqueen teléfono, modales, texto enfocado, etc.

---

### 5.3 [MEDIA] Multitouch: joystick + pellizco simultáneos — sistemas separados, potencial conflicto

**Descripción:** El joystick virtual (`MobileTouchControlsUI` o `VirtualJoystick`) y el pellizco de cámara (`TouchInputManager.HandleTouches` / `HandleNewInputSystem`) son sistemas independientes. Un toque en el joystick y otro para pellizcar podrían entrar en conflicto: el joystick mueve al jugador mientras la cámara hace zoom/pan, o ambos reclaman el mismo dedo. No hay arbitraje entre "dedo en joystick" y "dedo para gesto de cámara".

**Gravedad:** Media (conflicto de UX en gestos multitouch).

**Corrección sugerida:** Marcar toques que inician sobre el joystick como "capturados" (`touchStartedOnUI` o similar) para que `HandleTouches`/`HandleNewInputSystem` no los use para pan/zoom de cámara, o arbitrar prioridad en `Update`.

---

### 5.4 [MEDIA] Toque que interactúa a través de panel abierto — HandleTap / TryInteractWithNearby solo chequean KitchenBlocksInput

**Archivo:** `TouchInputManager.cs:639` y `PlayerController.cs:527-561`  
(Duplica el hallazgo 5.2 desde otro ángulo: interacción de mundo a través de UI modal.)

**Descripción:** Un tap sobre el mundo mientras hay un panel/modal abierto (inventario, misión, diálogo, tienda) puede disparar `Interact()` en una estación, cocinar, seleccionar actor o limpiar mesa, porque solo se chequea `KitchenBlocksInput`.

**Gravedad:** Media.

**Corrección sugerida:** Ver hallazgo 5.2 — usar `UIInputFocusGuard.BlocksWorldMovementAndCamera`.

---

### 5.5 [BAJA] Botón de acción sin objetivo asignado — mismo gap que 5.2

**Archivo:** `MobileTouchControlsUI.cs:676-684` (`OnActionButtonClicked`)

**Descripción:** `OnActionButtonClicked` chequea `BlocksWorldMovementAndCamera` (bien) pero llama `TryInteractWithNearby` (que internamente solo chequea `KitchenBlocksInput`, ver 5.2). Si hay un modal abierto que no es de cocina, el botón de acción podría disparar interacción de mundo.

**Gravedad:** Baja (el botón ya chequea `BlocksWorldMovementAndCamera`, pero el método al que llama tiene el gap).

**Corrección sugerida:** Ver hallazgo 5.2.

---

### 5.6 [BAJA] Pérdida de foco de app con dedo apretado — joystick "pegado"

**Descripción:** No se vio manejo de `OnApplicationFocus` / `OnApplicationPause` en `TouchInputManager` ni en los controles móviles. Si la app pierde foco con el dedo apretado (joystick o toque largo), al regresar el input puede quedar "pegado" (`singleTouchActive`, `isDragging`, `isLongPressTriggered` no se resetean), haciendo que el personaje siga moviéndose o la cámara siga panning sin dedo.

**Gravedad:** Baja (solo en escenario de pérdida de foco).

**Corrección sugerida:** Implementar `OnApplicationFocus(bool focus)` que llame a `CancelTouch()` y resetee estado de toque cuando `focus == false`.

---

### 5.7 [BAJA] Zoom fuera de límites y wheel zoom no chequea IsWorldGestureBlocked

**Archivo:** `Assets/_Projet/Scripts/Input/CameraController2D.cs`  
**Líneas clave:** `LateUpdate` línea 219 (`Lerp` sin clamp directo de posición); `HandleMouseWheelZoom` línea 226 (chequea `IsPointerOverGameObject()` sin touchId y `PhoneUIController.BlocksWorldInput`, **no** `IsWorldGestureBlocked()`); `Zoom` línea 339 (clamp de `targetZoom` a `[minZoom, maxZoom]`, sí presente).

**Descripción:**
- En `LateUpdate`, `transform.position = Vector3.Lerp(...)` (línea 219) interpola sin clamp directo en cada frame; el clamp solo aplica en `ClampPosition()` (líneas 442-476) que se llama en `Pan`, `Zoom`, `SetTarget`, `SnapToPosition`, `SetupInteriorCamera`, etc. Durante el `Lerp` intermedio la cámara podría estar momentáneamente fuera de bounds si `targetPosition` fue seteado sin clamp previo en algún camino de código.
- `HandleMouseWheelZoom` (línea 226) no usa `IsWorldGestureBlocked()`, así que con modales o cocina bloqueando el mundo, el zoom de rueda sigue funcionando (inconsistencia con el pan táctil que sí se bloquea). Además usa `IsPointerOverGameObject()` sin `touchId` (válido solo para mouse, no para toque).

**Gravedad:** Baja (el zoom ya tiene clamp en `Zoom`; la inconsistencia de bloqueo es de UX).

**Corrección sugerida:**
- Asegurar que todo camino que modifique `targetPosition` llame `ClampPosition()` inmediatamente después (ya ocurre en la mayoría; revisar caminos directos).
- En `HandleMouseWheelZoom`, añadir `IsWorldGestureBlocked()` como condición de retorno temprano, para consistencia con el pan táctil.

---

## 6. Resumen de gravedad

| Gravedad | Cantidad | Hallazgos |
|---|---|---|
| Crítica | 1 | VirtualJoystick.cs sin chequeo UIInputFocusGuard ni plataforma (5.1) |
| Alta | 1 | HandleTap / TryInteractWithNearby solo KitchenBlocksInput (5.2, 5.4) |
| Media | 2 | Multitouch joystick+pellizco conflicto (5.3); duplicado 5.4 |
| Baja | 3 | Botón de acción gap (5.5); joystick pegado por pérdida de foco (5.6); zoom/wheel inconsistencias (5.7) |

**Hallazgo más crítico:** `VirtualJoystick.cs` permite movimiento del jugador sin chequear `UIInputFocusGuard` ni desactivarse en PC. Debe abordarse primero si se decide corregir código (este informe es solo lectura).

---

## 7. Próximos pasos (si se autoriza corrección)

1. Corregir `VirtualJoystick.cs`: chequeo de plataforma + `SetActive(false)` en PC + `UIInputFocusGuard.BlocksWorldMovementAndCamera` en `OnDrag`/`OnPointerDown`.
2. Corregir `TouchInputManager.cs:639` (`HandleTap`) y `PlayerController.cs` (`TryInteractWithNearby`) para usar `UIInputFocusGuard.BlocksWorldMovementAndCamera` en lugar de solo `KitchenBlocksInput`.
3. Revisar `CameraController2D.cs:HandleMouseWheelZoom` para añadir `IsWorldGestureBlocked()`.
4. Evaluar arbitraje multitouch joystick + pellizco.
5. Evaluar `OnApplicationFocus` para resetear estado de toque.
6. Volver a ejecutar tests de `Assets/_Projet/Scripts/Core/Editor/` tras cualquier cambio (aunque este informe es solo lectura, los tests existentes validan R32 y R28).

---

*Fin del informe. No se ha modificado código, arte, escenas ni SaveData.*