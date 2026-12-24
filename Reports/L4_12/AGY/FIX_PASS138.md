# FIX_PASS138 — Corrección de 13 fallas en EditMode (pasada 138)

## Resumen
Se analizaron las 13 fallas reportadas en `Reports/L4_12/pass138/fallas_detalle.txt` y se corrigieron los 3 suites de pruebas EditMode junto con la guarda solicitada en `PlayerController.cs`. No se modificó `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, `GridManager.cs`, ni ningún asset de arte, escenas o fórmulas de economía.

---

## 1. `GamepadEditModeTests` (3 fallas) + `PlayerController.cs`

### Causas raíz
1. **`MissingReferenceException` en `TearDown` (`LeftStick` y `StartAndNorth`)**:
   En EditMode, `DestroyImmediate` sobre el `GameObject` de `PlayerController` no invoca `OnDisable()` automáticamente. Cuando `SimulatedGamepad_DisconnectMidGameplay_ClearsInputWithoutExceptions` invocaba `OnEnable()` por reflexión, `PlayerController` quedaba suscrito al evento estático `InputSystem.onDeviceChange` tras destruirse; al ejecutarse `InputSystem.RemoveDevice` en el `TearDown` de las pruebas siguientes, el callback intentaba acceder al componente destruido (`UpdateAnimation` -> `GetComponent<Animator>()`).
2. **Fallas en los `Assert` de botón `B` (línea 155) y `Start + North` (línea 186)**:
   `GamepadState` es un `struct` (tipo por valor). En `QueueGamepadState`, la llamada `state.WithButton(pressedButton.Value, true);` descartaba la copia devuelta por `WithButton` sin reasignarla a `state`, por lo que ningún botón se enviaba como presionado y `wasPressedThisFrame` era siempre `false`.
   Adicionalmente, en `SimulatedGamepad_StartAndNorth_OpenPauseAndTogglePhone` se enviaban dos `QueueGamepadState(pad, pressedButton: GamepadButton.North)` consecutivos sin soltar el botón en el medio, lo que habría mantenido el botón presionado sin disparar `wasPressedThisFrame` en el segundo pulso.

### Cambios aplicados
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`:
  - Agregada guarda al inicio de `HandleInputDeviceChange`: `if (this == null) return;` para evitar acceso a un componente ya destruido si el evento `InputSystem.onDeviceChange` se dispara sobre una instancia destruida.
- `Assets/_Projet/Scripts/Core/Editor/GamepadEditModeTests.cs`:
  - En `TearDown`: antes de remover dispositivos y destruir `spawned`, se invoca `OnDisable` por reflexión sobre cualquier `PlayerController` presente en `spawned`.
  - En `QueueGamepadState`: se asigna el retorno del struct `state = state.WithButton(pressedButton.Value, true);`.
  - En `SimulatedGamepad_StartAndNorth_OpenPauseAndTogglePhone`: se intercala `QueueGamepadState(pad);` entre los dos pulsos consecutivos de `GamepadButton.North` para liberar el botón antes del segundo pulso.

---

## 2. `JornadaCompletaEditModeTests` (4 fallas)

### Causa raíz
En `SetUp()`, se ejecutaba `Bind(grid);` (asignando `GridManager.Instance = grid`) **antes** de `InvokeLifecycle(grid, "Awake");`. Al ejecutarse `GridManager.Awake()`, `Instance == null` evaluaba `false`, por lo que `GridManager` interpretaba una instancia duplicada y llamaba `Destroy(gameObject)`, generando el error de EditMode: `Destroy may not be called from edit mode! Use DestroyImmediate instead.`

### Cambios aplicados
- `Assets/_Projet/Scripts/Core/Editor/JornadaCompletaEditModeTests.cs`:
  - En `SetUp()`, antes de crear `grid` e invocar `Awake`, se destruyen con `DestroyImmediate` los `GridManager` existentes en escena (`FindObjectsOfType<GridManager>(true)`) y se limpia `GridManager.Instance` mediante `Bind<GridManager>(null)`. Luego se crea `grid`, se invoca `Awake` (donde `Instance == null` es verdadero) y finalmente se enlaza con `Bind(grid)`. No se modificó `GridManager.cs`.

---

## 3. `MueblesGuardadoEditModeTests` (6 fallas)

### Causa raíz
En `PlaceAt(FurnitureSO furniture, Vector2Int origin)` y en `PlaceMoveRotate90_180_270_RoundTripPreservesGridAndVisualFlipXWithoutTransformRotation` (línea 195), la prueba pasaba `grid.GridToWorld(origin, furniture.GridWidth, furniture.GridDepth)` a `build.UpdateHoverPosition(...)`.
- `GridManager.GridToWorld(pos, sizeX, sizeY)` devuelve el **centro** de la huella (`pos + size * 0.5f`).
- `BuildManager.UpdateHoverPosition(worldPos)` llama a `GridManager.WorldToGrid(worldPos)` (`FloorToInt`), que espera la posición de la **celda origen** (`pos + 0.5f`, es decir `GridToWorld(origin)` con `sizeX = 1, sizeY = 1`).
- Para muebles de ancho/profundidad 2 (`table_wood` 2x2 y `kitchen_worktop` 2x1), pasar `GridWidth`/`GridDepth` desplazaba el `currentHoverGrid` resultante en `+1` celda en X (y `+1` en Y para 2x2), colocando el mueble en `(origin.x + 1, origin.y + 1)` o `(origin.x + 1, origin.y)` en lugar de `origin`. Por ello `grid.GetCell(origin.x, origin.y).occupyingObject` devolvía `null` en las pruebas afectadas.

### Cambios aplicados
- `Assets/_Projet/Scripts/Core/Editor/MueblesGuardadoEditModeTests.cs`:
  - En `PlaceAt`: se reemplaza `grid.GridToWorld(origin, furniture.GridWidth, furniture.GridDepth)` por `grid.GridToWorld(origin)`.
  - En `PlaceMoveRotate90_180_270_RoundTripPreservesGridAndVisualFlipXWithoutTransformRotation` (línea 195): se reemplaza `grid.GridToWorld(movedPos, tableWoodSO.GridWidth, tableWoodSO.GridDepth)` por `grid.GridToWorld(movedPos)`.

---

## Verificación (`precompila.py`)
Ejecutado `python Reports/Dispatch/precompila.py` tras los cambios finales (código de salida `0`):
- `Assembly-CSharp`: `0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (165 archivos nuevos)`
- `Jugador-PC`: `0 errores (7 archivos nuevos)`
- `Jugador-Android`: `0 errores (7 archivos nuevos)`
