# FIX_PASS124_AGY

## Resumen
Correcciones aplicadas tras la pasada Unity 124 según `Reports/L4_12/pass124/fallas_detalle.txt` y la revisión de texto visible de Nemotron.

## 1. Ajuste de `BindStatic` en `AperturaDiaEditModeTests`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/AperturaDiaEditModeTests.cs`
- **Causa**: En `RecipeManager.cs`, la instancia estática se almacena en el campo privado `private static RecipeManager _instance;` (en lugar del backing field autogenerado `<Instance>k__BackingField`), por lo que `BindStatic<RecipeManager>(null)` fallaba en `QuestManager_OnNewDay_RefreshesDailyQuests` y `WorldClockManager_AdvanceGameMinute_ChangesDayOnceAtMidnight`.
- **Cambio**:
  - Se actualizó `BindStatic<T>(T value, string fieldName = null)` para aceptar `fieldName = null` por defecto.
  - Cuando `fieldName` no se especifica, busca en orden `<Instance>k__BackingField`, `_instance`, `instance`, y como respaldo cualquier campo estático en `typeof(T)` cuyo `FieldType == typeof(T)`.
  - Se mantiene el registro de restauración en `restoreActions`, por lo que `TearDown()` restaura el valor previo de `_instance` al finalizar cada prueba.

## 2. Corrección de tilde: `"Tomas el Ayudante"` → `"Tomás el Ayudante"`
- **Verificación previa en pruebas**: Búsqueda en `Assets` (`*.cs, *.asset, *.txt, *.json, *.md`) confirmó que ninguna prueba ni otro archivo comparaba el texto exacto `"Tomas el Ayudante"` fuera de los tres archivos reportados.
- **Archivos actualizados**:
  - `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (línea 1132): `workerSO.workerName = "Tomás el Ayudante";`
  - `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs` (línea 2335): `wc.workerData.workerName = "Tomás el Ayudante";`
  - `Assets/_Projet/Resources/Workers/worker_tomas.asset` (línea 16): `workerName: Tomás el Ayudante` (conservando codificación YAML válida y sin modificar sprites ni otros campos).
- **Verificación posterior**: Una nueva búsqueda en `Assets` confirmó 0 ocurrencias restantes de `"Tomas el Ayudante"`.

## 3. Verificación de precompilación
Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: 0 errores (7 archivos nuevos)
- `Assembly-CSharp-Editor`: 0 errores (139 archivos nuevos)
- `Jugador-PC`: 0 errores (7 archivos nuevos)
- `Jugador-Android`: 0 errores (7 archivos nuevos)

Nota: No se ejecutó Unity ni se modificaron escenas, arte, `SaveData`, recompensas, fórmulas de economía ni el estado de Git.
