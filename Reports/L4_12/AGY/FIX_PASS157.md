# FIX_PASS157 — Corrección de fallas en `NivelesEditModeTests` y `ProgressionManager`

## Resumen
Se analizaron y corrigieron las 3 fallas reportadas en `Reports/L4_12/pass157/fallas_detalle.txt` sin ejecutar Unity ni comandos de terminal, y sin modificar arte, escenas, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, recompensas ni la curva de XP.

---

## Detalle de fallas y correcciones

### 1. `BuildUI_OpenCatalog_RefreshesFurnitureImmediatelyOnLevelUp`
- **Causa**: `BuildUI.PopulateCatalog()` carga automáticamente todos los `FurnitureSO` desde `Resources.LoadAll<FurnitureSO>("Furniture")` además de los ítems inyectados en la prueba, por lo que `containerGo.transform.childCount` en nivel 1 era `51` en lugar de `1`.
- **Corrección (solo test)**: En `Assets/_Projet/Scripts/Core/Editor/NivelesEditModeTests.cs`, se reemplazó el conteo total por la verificación directa de las tarjetas de prueba (`"Mesa N1"` presente y `"Horno N2"` ausente en nivel 1; ambos presentes tras subir a nivel 2).

### 2. `CookStationUI_OpenStation_UnlocksNewRecipeOnLevelUpWithoutReopening`
- **Causa**: `CookStationUI.FitToSafeArea()` (línea 652 de `Assets/_Projet/Scripts/UI/CookStationUI.cs`) requiere `Canvas` y `CanvasScaler` en `view`, pero `View_QA` se creaba únicamente con `RectTransform`, provocando `NullReferenceException` al invocar `Update()`.
- **Corrección (solo test)**: En `Assets/_Projet/Scripts/Core/Editor/NivelesEditModeTests.cs`, se agregaron `Canvas` y `CanvasScaler` a `View_QA` y se inicializaron `_lastFitSafeArea`, `_lastFitScreenWidth`, `_lastFitScreenHeight` y `_lastFitScaleFactor` en `cookUI` para evitar la dependencia de layout móvil en EditMode.

### 3. `MaxLevel50_DoesNotAddMoreXP_AndDoesNotOverflow`
- **Diagnóstico**: Bug real en producción en `ProgressionManager.AddExperience(int amount)` (`Assets/_Projet/Scripts/Progression/ProgressionManager.cs`). Al calcular:
  ```csharp
  int effectiveAmount = Mathf.RoundToInt(amount * miracleXP);
  ```
  con `amount = int.MaxValue` (`2147483647`), la conversión implícita a `float` redondea el valor a `2147483648f` (`2^31`). `Mathf.RoundToInt(2147483648f)` desborda `int` y retorna `int.MinValue` (`-2147483648`), haciendo que `if (effectiveAmount <= 0) return;` aborte la función antes de sumar XP o subir del nivel 49 al 50.
- **Corrección mínima en producción**: En `Assets/_Projet/Scripts/Progression/ProgressionManager.cs`, dentro de `AddExperience`, se reemplazó el cálculo por:
  ```csharp
  long effectiveAmount = Mathf.Approximately(miracleXP, 1f)
      ? amount
      : (long)System.Math.Round(System.Math.Min((double)amount * miracleXP, int.MaxValue));
  ```
  Esto evita el redondeo por precisión de `float` cuando el multiplicador es `1f` y evita el desbordamiento a negativo con multiplicadores activos, sin alterar `GetExperienceRequiredForLevel` ni la curva de XP.

---

## Archivos modificados / creados
- `Assets/_Projet/Scripts/Progression/ProgressionManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/NivelesEditModeTests.cs`
- `Reports/L4_12/AGY/FIX_PASS157.md`

## Verificación
- Pendiente de ejecución en Unity (EditMode Test Runner) según restricción de no ejecutar Unity ni comandos de terminal en esta tarea.
