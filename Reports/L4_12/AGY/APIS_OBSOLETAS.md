# Informe APIS_OBSOLETAS (Unity 6000.6.2f1)

## 1. Resumen Ejecutivo

Se realizó la auditoría de APIs obsoletas (`CS0618` / `CS0612`) en `Assets/_Projet/Scripts` (excluyendo carpetas `Editor`) compilando directamente contra los ensamblados de **Unity 6000.6.2f1** mediante `Reports/Dispatch/precompila.py` y `csc.dll`, además de búsqueda textual de patrones obsoletos (`FindObjectOfType`, `FindObjectsOfType`, `FindObjectsOfTypeAll`, `FindObjectsSortMode`, `GetInstanceID`, `.velocity`, `.isKinematic`).

No se modificaron `AudioManager`, `HelperIntroDialogUI`, `PrologueController`, escenas, arte, `SaveData`, fórmulas de economía ni recompensas.

## 2. Conteo Antes y Después

### Advertencias del compilador (`CS0618` / `CS0612` en `Assets/_Projet/Scripts` sin `Editor`)

| Configuración | Antes | Después | Errores (Antes / Después) |
|---|---:|---:|---:|
| `Assembly-CSharp` | 28 | 0 | 0 / 0 |
| `Jugador-PC` | 28 | 0 | 0 / 0 |
| `Jugador-Android` | 28 | 0 | 0 / 0 |
| `Assembly-CSharp-Editor` (código runtime) | 0 | 0 | 0 / 0 |

> Nota: Cada llamada a `FindObjectsByType<T>(..., FindObjectsSortMode.None)` generaba 2 advertencias `CS0618` (una por `FindObjectsSortMode` y otra por la sobrecarga de `FindObjectsByType`). En total había **14 llamadas** activas (28 advertencias) en código runtime.

### Patrones encontrados por búsqueda textual (código inactivo en `#else` / `#elif` de compatibilidad)

Los siguientes patrones aparecen en `Assets/_Projet/Scripts` (sin `Editor`), pero **exclusivamente dentro de ramas `#elif` / `#else` protegidas por `#if UNITY_6000_6_OR_NEWER`, `#if UNITY_6000_0_OR_NEWER` o `#if UNITY_2023_1_OR_NEWER`**, por lo que no se compilan en Unity 6000.6 y mantienen comportamiento idéntico:

- `FindObjectOfType`: 10 ocurrencias (todas en ramas `#else` de singletons/UI, p. ej. `RecipeMasteryManager`, `SaveManager`, `MultiplayerManager`, `MainMenuController`, `MainMenuJuiceController`, `AudioManager`, etc.).
- `FindObjectsOfType`: 7 ocurrencias (todas en ramas `#else` de `KitchenRunContinuity`, `DeliveryCounter`, `FurnitureSocketHost`, `Table`).
- `GetInstanceID`: 1 ocurrencia (`DishInstance.cs:335`, dentro de `#else` de `#if UNITY_6000_6_OR_NEWER`; la rama activa usa `gameObject.GetEntityId().ToString()`).
- `.velocity`: 2 ocurrencias (`WorkerController.cs:354`, dentro de `#else` de `#if UNITY_6000_0_OR_NEWER`; la rama activa usa `linearVelocity`).
- `FindObjectsSortMode`: 6 ocurrencias restantes en ramas `#elif UNITY_2023_1_OR_NEWER` (`KitchenRunContinuity.cs`, `FurnitureSocketHost.cs`, `Table.cs`), todas precedidas por `#if UNITY_6000_6_OR_NEWER` sin `FindObjectsSortMode`.

## 3. Cambios Realizados (14 reemplazos en 3 archivos)

En Unity 6000.6, `FindObjectsSortMode` y las sobrecargas de `FindObjectsByType` que reciben `FindObjectsSortMode` están marcados como `[Obsolete]` (`CS0618`). Se reemplazaron por las sobrecargas equivalentes sin `FindObjectsSortMode` (`FindObjectsByType<T>(FindObjectsInactive)` o `FindObjectsByType<T>()`), manteniendo exactamente el mismo filtro de inactivos y comportamiento:

1. **`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`** (11 reemplazos):
   - Línea 883: `Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)`
   - Línea 1335: `FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include)`
   - Línea 1345: `FindObjectsByType<CropPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<CropPlot>(FindObjectsInactive.Include)`
   - Línea 1364: `FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include)`
   - Línea 1371: `FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<Transform>(FindObjectsInactive.Include)`
   - Línea 1403: `FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude)`
   - Línea 1644: `FindObjectsByType<CropPlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `FindObjectsByType<CropPlot>(FindObjectsInactive.Exclude)`
   - Línea 1663: `FindObjectsByType<CraftingStation>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `FindObjectsByType<CraftingStation>(FindObjectsInactive.Exclude)`
   - Línea 1684: `FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include)`
   - Línea 1779: `FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `FindObjectsByType<Transform>(FindObjectsInactive.Exclude)`
   - Línea 1860: `FindObjectsByType<ExpansionSign>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `FindObjectsByType<ExpansionSign>(FindObjectsInactive.Exclude)`

2. **`Assets/_Projet/Scripts/Managers/ExpansionManager.cs`** (2 reemplazos):
   - Línea 260: `FindObjectsByType<RestaurantExpansionRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<RestaurantExpansionRoom>(FindObjectsInactive.Include)`
   - Línea 268: `FindObjectsByType<ExpansionRoomController>(FindObjectsInactive.Include, FindObjectsSortMode.None)` → `FindObjectsByType<ExpansionRoomController>(FindObjectsInactive.Include)`

3. **`Assets/_Projet/Scripts/Workers/WorkerController.cs`** (1 reemplazo):
   - Línea 1416: `UnityEngine.Object.FindObjectsByType<WorkerController>(FindObjectsSortMode.None)` → `UnityEngine.Object.FindObjectsByType<WorkerController>()`

## 4. Verificación Final

Ejecución de `python Reports/Dispatch/precompila.py` tras las ediciones:
- `Assembly-CSharp`: **0 errores** (6 archivos nuevos)
- `Assembly-CSharp-Editor`: **0 errores** (104 archivos nuevos)
- `Jugador-PC`: **0 errores** (6 archivos nuevos)
- `Jugador-Android`: **0 errores** (6 archivos nuevos)

Verificación directa con `csc.dll` sobre los `.rsp` generados en `Reports/L4_12/precompila/`:
- `Assembly-CSharp` CS0618/CS0612 (non-Editor): **0**
- `Jugador-PC` CS0618/CS0612 (non-Editor): **0**
- `Jugador-Android` CS0618/CS0612 (non-Editor): **0**
- `Assembly-CSharp-Editor` CS0618/CS0612 (non-Editor): **0**
