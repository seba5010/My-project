# FIX_PASS127_AGY

## Resumen
Ambas fallas de la pasada Unity 127 correspondían a **errores en la configuración de los mocks de las pruebas EditMode**, no a bugs de producción:

1. **`VillaDelChef.EditorTests.InventarioRefriEditModeTests.InventoryUI_MutualExclusion_Phone_OrderBoard_And_CookStation`**
   - **Diagnóstico**: El código de producción (`InventoryUI.Open()`) bloquea la apertura cuando `CookStationUI.IsVisible` es `true`, y `CookStationUI.IsVisible` evalúa `_instance != null && _instance.view != null && _instance.view.activeInHierarchy`. En la prueba, `cookGo` se creaba con `cookGo.SetActive(false)` y nunca se activaba (`cookGo.SetActive(true)`), por lo que `cookView.activeInHierarchy` permanecía en `false` aunque `cookView.SetActive(true)` hubiera sido llamado.
   - **Corrección mínima** (`Assets/_Projet/Scripts/Core/Editor/InventarioRefriEditModeTests.cs`): Se agregó `cookGo.SetActive(true);` tras asignar `view` y `_instance` en el bloque de `CookStationUI`, dejando `CookStationUI.IsVisible` en `true` antes de llamar a `invUI.Open()`.

2. **`VillaDelChef.EditorTests.ResumenJornadaEditModeTests.ReglasR27_461_EscapeRouter_Y_ExclusionMutuaConTelefonoYCocina`**
   - **Diagnóstico**: El código de producción (`DaySummaryUI.Show()`) verifica `PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput` y llama a `PhoneUIController.Instance.ForceClosePhone()`. Sin embargo, `PhoneUIController.Instance` lee el campo estático privado `active` (no `_instance`). La prueba usaba `"_instance"` en `SetUp`, `TearDown` y en el test al leer/escribir por reflexión el campo estático de `PhoneUIController`, lo que no tenía efecto y dejaba a `PhoneUIController.Instance` sin apuntar al mock `phoneUI`.
   - **Corrección mínima** (`Assets/_Projet/Scripts/Core/Editor/ResumenJornadaEditModeTests.cs`): Se corrigió el nombre del campo estático de `PhoneUIController` de `"_instance"` a `"active"` en `SetUp`, `TearDown` y `ReglasR27_461_EscapeRouter_Y_ExclusionMutuaConTelefonoYCocina`.

## Archivos Modificados
- `Assets/_Projet/Scripts/Core/Editor/InventarioRefriEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/ResumenJornadaEditModeTests.cs`

## Verificación (`python Reports/Dispatch/precompila.py`)
- `Assembly-CSharp`: 0 errores (7 archivos nuevos)
- `Assembly-CSharp-Editor`: 0 errores (152 archivos nuevos)
- `Jugador-PC`: 0 errores (7 archivos nuevos)
- `Jugador-Android`: 0 errores (7 archivos nuevos)
- Exit code: `0`
