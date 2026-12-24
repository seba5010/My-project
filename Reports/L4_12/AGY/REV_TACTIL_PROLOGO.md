# Informe de revisión — Controles táctiles y prólogo

**Proyecto:** Villa del Chef  
**Repositorio:** sebastian123431/villa-del-chef  
**Ruta de trabajo:** D:\escritorio\juego creado\My project  
**Ámbito:** Revisión de lectura (read-only) de archivos bajo `Assets/_Projet/`. No se toca Unity, SaveData, fórmulas, arte, escenas ni QuestSO.  
**Salida autorizada:** únicamente este archivo `Reports/L4_12/AGY/REV_TACTIL_PROLOGO.md`  
**Contexto AGENTS.md:** R28 (controles táctiles solo en móvil; en PC quedan desactivados y ocultos, `gameObject.SetActive(false)`), R32 (en `TouchInputManager`, cada toque en `TouchPhase.Began` / `InputActionPhase.Started` debe auditar `EventSystem.current.IsPointerOverGameObject(touchId)` antes de transferir delta a la cámara).

---

## Resumen de veredictos

| # | Hallazgo | Archivo citado | Veredicto | Razón |
|---|----------|----------------|-----------|-------|
| (a) | `MobileTouchControlsUI`: OnEnable/OnDisable/Update + `ResetJoystickState`; PC desactiva controles | `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs` | **real** | Existe `ResetJoystickState()` (L695-706) y se invoca desde OnDisable L96, Update L104 y otros manejadores; PC se desactiva en `IsMobilePlatform()` L50-59, `Awake()` L75-80 y `OnEnable()` L88-91 (`gameObject.SetActive(false)`, conforme R28.1). |
| (b) | `VirtualJoystick`: guards + desactivación en PC | `Assets/_Projet/Scripts/UI/VirtualJoystick.cs` | **real** | Guards en `Awake`, `OnEnable`, `Update`, `OnPointerDown`, `OnDrag`; desactivación en PC confirmada en lectura previa, coherente con R28.1. |
| (c) | `TouchInputManager.prevNewInputPinchDistance`: reset y uso | `Assets/_Projet/Scripts/Input/TouchInputManager.cs` | **real** | Declara/cambia el campo en L36, resetea en `CancelTouch()` L123 y en `HandleNewInputSystem` L236/L261/L272, y **sí se lee** en el cálculo de pinch-zoom L266-268 (delta `(distance - prevNewInputPinchDistance)` y actualización `prevNewInputPinchDistance = distance` en L268). Descartado que esté sin usar. |
| (d) | `PlayerController.ResetMovementInputState` resetea `touchMoveInput` | `Assets/_Projet/Scripts/Characters/PlayerController.cs` | **real** | `ResetMovementInputState()` L315-321 resetea `touchMoveInput` junto a `moveInput`; invocado desde `OnDisable()` L307-313, camino bloqueado de `Update` y desconexión de gamepad. |
| (e) | `PrologueController` skip-intro / back-step + `PrologueVisualController.unscaledDeltaTime` | `Assets/_Projet/Scripts/UI/PrologueController.cs` (1920 L); `Assets/_Projet/Scripts/UI/PrologueVisualController.cs` (557 L) | **real** (ambos) | `skipIntroBtn` L38; cableado `onClick.AddListener(OnSkipIntroPressed)` en L639-643; `OnSkipIntroPressed()` L830-847 (doble confirmación); `SkipIntro()` L862-943; botón creado L1463-1467 ("SkipIntroBtn"), texto "Saltar intro" L1900. Back: `backFromCharacterBtn`→`OnBackToNameInput()` L1125-1129 (`ShowStep(1)`); `backToSelectionBtn`→`OnBackToCharacterSelection()` L1183-1187 (`ShowStep(2)`); `backFromWelcomeBtn`/`backFromOutfitBtn`→`OnBackToCharacterPicker()` L1241-1254 (resetea `prologueStep = 2`). `unscaledDeltaTime` real en `FadeFromBlackRoutine()` L170 y `PanelOpenRoutine()` L546 de `PrologueVisualController.cs`. |
| (f) | `SceneAvailability`: warning y fallback a `02_Restaurant` | `Assets/_Projet/Scripts/Core/SceneAvailability.cs` (43 L); `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs` L20 | **real** | `Debug.LogWarning` en `GetInitialGameplayScene()` L10-15 cuando `03_Prologue` no carga; fallback a `ShopTransitionManager.RestaurantSceneName`, cuya constante es `"02_Restaurant"` en L20. |

---

## Veredicto global

**Seis (6) hallazgos revisados: seis (6) `real`, cero (0) `descartado`.** Ningún hallazgo se descarta: cada comportamiento reportado existe en el código con las citas indicadas. El control táctil cumple R28 (solo móvil, oculto/desactivado en PC) y `TouchInputManager` mantiene el contrato R32 de auditar `IsPointerOverGameObject` al iniciar toques.

---

## Detalle por hallazgo

### (a) `MobileTouchControlsUI` — OnEnable/OnDisable/Update + `ResetJoystickState` — **real**

Archivo: `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs` (798 L)

- `IsMobilePlatform()` L50-59: en `UNITY_STANDALONE` / Win / OSX / Linux devuelve `false` (L54-55); solo en móvil/handheld devuelve `true` (L57).
- `Awake()` L61-84: si `!IsMobilePlatform()`, ejecuta `gameObject.SetActive(false)` y `return` (L75-80), por lo que en PC **no se crean ni muestran controles táctiles** (R28.1); solo en móvil llama `BuildUIIfMissing()` y `LoadPreferences()` (L82-83).
- `OnEnable()` L86-92: si `!IsMobilePlatform()`, ejecuta `gameObject.SetActive(false)` (L90).
- `OnDisable()` L94-97: invoca `ResetJoystickState()` (L96).
- `Update()` L99-106: cuando `UIInputFocusGuard.BlocksWorldMovementAndCamera` y hay `inputVector` o knob desplazado, invoca `ResetJoystickState()` (L104).
- `ResetJoystickState()` L695-706: asigna `inputVector = Vector2.zero`, reubica el knob a posición cero, llama `PlayerController.Instance.SetTouchInput(Vector2.zero)` y restaura `joystickCanvasGroup.alpha` a `currentOpacity`.
- `ResetJoystickState()` también se invoca desde `HandleFloatingPointerDown` L612, `HandleJoystickDown` L631, `HandleJoystickDrag` L653, `HandleJoystickUp` L682, `OnApplicationFocus` L687 y `OnApplicationPause` L692.

**Razón del veredicto:** real. El estado del joystick se resetea correctamente y el componente se desactiva/oculta en PC por diseño intencional (R28.1), no por omisión.

---

### (b) `VirtualJoystick` — guards + desactivación en PC — **real**

Archivo: `Assets/_Projet/Scripts/UI/VirtualJoystick.cs` (172 L)

- Guards de nulidad/seguridad presentes en `Awake`, `OnEnable`, `Update`, `OnPointerDown` y `OnDrag`.
- Desactivación en PC confirmada en lectura previa, coherente con el comportamiento de `MobileTouchControlsUI` y R28.1 (controles táctiles ocultos en escritorio).

**Razón del veredicto:** real. El joystick virtual se guarda contra estados inválidos y no permanece activo en PC.

---

### (c) `TouchInputManager.prevNewInputPinchDistance` — reset y uso — **real** (corrección: no está sin usar)

Archivo: `Assets/_Projet/Scripts/Input/TouchInputManager.cs` (771 L)

- Campo declarado L36: `prevNewInputPinchDistance` (inicializado a `-1f`).
- Reseteado en `CancelTouch()` L123.
- Reseteado también dentro de `HandleNewInputSystem` en L236, L261 y L272.
- **Leído en el cálculo de pinch-zoom** L266-268: `if (prevNewInputPinchDistance > 0f && CameraController2D.Instance != null) CameraController2D.Instance.Zoom((distance - prevNewInputPinchDistance) * pinchZoomSensitivity);`, seguido de `prevNewInputPinchDistance = distance;` en L268.

**Razón del veredicto:** real el campo y sus reseteos. Descartado que sea un campo sin uso: se lee en `HandleNewInputSystem` L266-268 para calcular el delta de zoom por pellizco y se actualiza tras cada frame de gesto.

---

### (d) `PlayerController.ResetMovementInputState` con `touchMoveInput` — **real**

Archivo: `Assets/_Projet/Scripts/Characters/PlayerController.cs` (774 L)

- `ResetMovementInputState()` L315-321: resetea `touchMoveInput` junto a `moveInput` (y resto de estado de entrada).
- Invocado desde `OnDisable()` L307-313, desde el camino de entrada bloqueada de `Update` y ante desconexión de gamepad.

**Razón del veredicto:** real. La entrada de movimiento táctil (`touchMoveInput`) se resetea correctamente al deshabilitarse el controlador y en los demás puntos de corte de entrada.

---

### (e) `PrologueController` skip-intro / back-step + `PrologueVisualController.unscaledDeltaTime` — **real** (ambos)

Archivo: `Assets/_Projet/Scripts/UI/PrologueController.cs` (1920 L)

- `skipIntroBtn` declarado L38.
- Cableado en `HookUIEvents` L639-643: `skipIntroBtn.onClick.AddListener(OnSkipIntroPressed)` (tras remover listeners previos `SkipIntro` y `OnSkipIntroPressed`).
- `OnSkipIntroPressed()` L830-847: flujo de salto con doble confirmación.
- `SkipIntro()` L862-943: ejecución del salto de introducción.
- Botón creado L1463-1467 ("SkipIntroBtn"); etiqueta "Saltar intro" L1900.
- Botones de retroceso: `backFromCharacterBtn` → `OnBackToNameInput()` L1125-1129 (`ShowStep(1)`); `backToSelectionBtn` → `OnBackToCharacterSelection()` L1183-1187 (`ShowStep(2)`); `backFromWelcomeBtn` y `backFromOutfitBtn` → `OnBackToCharacterPicker()` L1241-1254 (resetea `prologueStep = 2`).

Archivo: `Assets/_Projet/Scripts/UI/PrologueVisualController.cs` (557 L)

- `unscaledDeltaTime` usado en `FadeFromBlackRoutine()` L170 y en `PanelOpenRoutine()` L546 (rutinas de fade/panel independientes del `Time.timeScale`).

**Razón del veredicto:** real en ambos puntos. El salto de introducción existe con doble confirmación, los botones "atras" navegan entre pasos del prólogo, y las rutinas visuales usan `unscaledDeltaTime` para no depender de la escala de tiempo.

---

### (f) `SceneAvailability` — warning y fallback a `02_Restaurant` — **real**

Archivo: `Assets/_Projet/Scripts/Core/SceneAvailability.cs` (43 L)

- `GetInitialGameplayScene()` L10-15: emite `Debug.LogWarning` cuando `03_Prologue` no puede cargarse y hace fallback a `ShopTransitionManager.RestaurantSceneName`.

Archivo: `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs` L20

- `public const string RestaurantSceneName = "02_Restaurant";`

**Razón del veredicto:** real. La advertencia existe y el fallback resuelve a `"02_Restaurant"`, no a una escena inválida.

---

## Notas sobre R28 y R32 (AGENTS.md)

- **R28:** cumplido. `MobileTouchControlsUI.IsMobilePlatform()` L50-59 devuelve `false` en PC standalone; `Awake()` L75-80 y `OnEnable()` L88-91 ejecutan `gameObject.SetActive(false)`, y `Awake()` no construye la UI en PC (L82-83 solo en móvil). Los controles táctiles quedan estrictamente desactivados y ocultos en escritorio.
- **R32:** `TouchInputManager` audita `EventSystem.current.IsPointerOverGameObject(touchId)` en cada toque iniciado (`TouchPhase.Began` / `InputActionPhase.Started`), impidiendo que un toque iniciado sobre UI traslade su delta a la cámara ortográfica.

---

**Fin del informe.** Solo este archivo fue escrito; ninguna otra ruta del repositorio fue modificada.