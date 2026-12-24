# FIX_PASS129_AGY

## Resumen
Corrección de las 16 fallas asignadas en `Reports/L4_12/pass129/fallas_detalle.txt` sin modificar `SaveManager.cs`, `QuestSO.cs`, `SaveData.cs`, arte, escenas ni fórmulas de economía, y sin ejecutar Unity.

## 1. `TutorialUiEditModeTests` (x15 fallas en SetUp / TearDown)
- **Causa raíz**: `Assets/_Projet/Scripts/Save/SaveManager.cs` declara el backing field estático privado `private static SaveManager _instance;` (línea 13) y la propiedad `public static SaveManager Instance` (línea 29). Sin embargo, `Assets/_Projet/Scripts/Core/Editor/TutorialUiEditModeTests.cs` intentaba restaurar y asignar `"instance"` mediante reflexión (`SetStatic(typeof(SaveManager), "instance", ...)`), provocando `Miembro estático no encontrado: SaveManager.instance` en `TearDown` y `CreateMockSave`.
- **Cambio realizado** en `Assets/_Projet/Scripts/Core/Editor/TutorialUiEditModeTests.cs`:
  - Línea 97 (`TearDown`): `SetStatic(typeof(SaveManager), "instance", previousSaveManager);` -> `SetStatic(typeof(SaveManager), "_instance", previousSaveManager);`
  - Línea 127 (`CreateMockSave`): `SetStatic(typeof(SaveManager), "instance", mock);` -> `SetStatic(typeof(SaveManager), "_instance", mock);`

## 2. `QaInventarioUiEditModeTests.InventoryAndBuild_HandleEscapeAndEventDrivenRefreshInSource`
- **Verificación en código fuente**:
  - `Assets/_Projet/Scripts/UI/InventoryUI.cs`: sigue respondiendo a Atrás/Escape mediante `EscapeRouter.TryConsume(EscapePriority.Panel, IsEscapePressed())` en `Update()` (línea 93), `EscapeRouter.IsEscapePressedThisFrame()` en `IsEscapePressed()` (línea 101), y registro/desregistro LIFO `EscapeRouter.Register(this, Close)` / `EscapeRouter.Unregister(this)` (líneas 400, 73, 79, 406).
  - `Assets/_Projet/Scripts/UI/BuildUI.cs`: responde a Atrás/Escape mediante `EscapeRouter.TryConsume(EscapePriority.Panel)` en `Update()` (línea 512) y `EscapeRouter.IsEscapePressedThisFrame()` en `IsEscapePressed()` (línea 599).
  - `Assets/_Projet/Scripts/UI/EscapeRouter.cs`: `IsEscapePressedThisFrame()` evalúa tanto `Keyboard.current?.escapeKey.wasPressedThisFrame` (Input System) como `Input.GetKeyDown(KeyCode.Escape)` (Legacy Input).
- **Cambio realizado** en `Assets/_Projet/Scripts/Core/Editor/QaInventarioUiEditModeTests.cs`:
  - Se actualizó `InventoryAndBuild_HandleEscapeAndEventDrivenRefreshInSource` para comprobar el mecanismo real de `EscapeRouter` en `InventoryUI.cs` (`EscapeRouter.TryConsume` o `EscapeRouter.Register` o `KeyCode.Escape`, además de `EscapeRouter.IsEscapePressedThisFrame()` o `KeyCode.Escape`) y en `BuildUI.cs` (`EscapeRouter.TryConsume` o `KeyCode.Escape`), manteniendo intactas las aserciones de `GameEvents.OnInventoryUpdated += HandleInventoryUpdated;` y `IsBlockedByPhoneOrTutorial()`.

## Verificación
- Comando ejecutado tras las ediciones finales: `python Reports/Dispatch/precompila.py`
- Resultado (exit code 0):
  - `Assembly-CSharp: 0 errores (7 archivos nuevos)`
  - `Assembly-CSharp-Editor: 0 errores (154 archivos nuevos)`
  - `Jugador-PC: 0 errores (7 archivos nuevos)`
  - `Jugador-Android: 0 errores (7 archivos nuevos)`
