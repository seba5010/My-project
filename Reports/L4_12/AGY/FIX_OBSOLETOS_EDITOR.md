# L4-12 · Corrección de advertencias CS0618 (`FindObjectsSortMode`) en Core/Editor

**Fecha:** 2026-12-20
**Ámbito:** `Assets/_Projet/Scripts/Core/Editor/` únicamente.
**Motivo:** `FindObjectsSortMode` y la sobrecarga `Object.FindObjectsByType<T>(FindObjectsInactive, FindObjectsSortMode)` están obsoletos en Unity 6000.6. Se reemplazaron por las sobrecargas sin `FindObjectsSortMode`, conservando exactamente el mismo comportamiento de inclusión de inactivos.

## Archivos modificados

| Archivo | Ocurrencias corregidas | Reemplazo aplicado |
| :--- | :---: | :--- |
| `Assets/_Projet/Scripts/Core/Editor/CoinSourceRefundEditModeTests.cs` | 1 | `FindObjectsByType<EconomyManager>(FindObjectsSortMode.None)` → `FindObjectsByType<EconomyManager>()` |
| `Assets/_Projet/Scripts/Core/Editor/P0QuestClaimAndClockEditModeTests.cs` | 2 | `FindObjectsByType<SaveManager>(…)` / `FindObjectsByType<WorldClockManager>(…)` → sobrecarga sin argumentos |
| `Assets/_Projet/Scripts/Core/Editor/PhoneAppsCaptureRunner.cs` | 1 | `FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)` |
| `Assets/_Projet/Scripts/Core/Editor/QAGeometricoRestaurante.cs` | 3 | `FindObjectsByType<SpriteRenderer/Collider2D/Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)` → `(FindObjectsInactive.Exclude)` |
| `Assets/_Projet/Scripts/Core/Editor/QASceneCaptureTool.cs` | 2 | `GridObject` con `FindObjectsInactive.Exclude` y `Transform` con `FindObjectsInactive.Include`, sin `FindObjectsSortMode` |
| `Assets/_Projet/Scripts/Core/Editor/QuestColumnEditModeTests.cs` | 3 | `FindObjectsByType<SaveManager/ProgressionManager/QuestManager>(FindObjectsSortMode.None)` → sobrecarga sin argumentos |
| `Assets/_Projet/Scripts/Core/Editor/QuestSourcesEditModeTests.cs` | 3 | `FindObjectsByType<SaveManager/ProgressionManager/QuestManager>(FindObjectsSortMode.None)` → sobrecarga sin argumentos |

**Total:** 15 ocurrencias en 7 archivos.

## Criterio de reemplazo

- Todas las ocurrencias usaban `FindObjectsSortMode.None`; **ninguna dependía del orden `SortMode.InstanceID`**, por lo que no fue necesario añadir un ordenamiento explícito con `OrderBy(x => x.GetInstanceID())`.
- Donde el código ya pasaba `FindObjectsInactive.Exclude`, se conservó el parámetro explícito (`FindObjectsByType<T>(FindObjectsInactive.Exclude)`); donde pasaba `FindObjectsInactive.Include`, se mantuvo `Include`.
- Donde solo se pasaba `FindObjectsSortMode.None` (con exclusión de inactivos por defecto), se usó la sobrecarga sin argumentos `FindObjectsByType<T>()`, equivalente exacto.

## Verificación

- `grep 'FindObjectsSortMode' Assets/_Projet/Scripts/Core/Editor/` → **0 coincidencias** tras la corrección.
- Las sobrecargas usadas (`FindObjectsByType<T>()` y `FindObjectsByType<T>(FindObjectsInactive)`) ya se emplean en otros archivos compilables del proyecto (p. ej. `ExpKitchenEditModeTests.cs`, `CodexPlayModeUat.cs`), confirmando su existencia en la API instalada.
- Sin cambios fuera de `Core/Editor`; no se tocaron `SaveManager.cs`, `SaveData*.cs`, `Table.cs`, `Chair.cs`, `ServiceRecoveryPresenter.cs`, `StoryEpisodeService.cs` ni `PhoneUIController*.cs`. No se modificó arte ni PNG, no se ejecutó Unity y no se realizaron operaciones de Git.
