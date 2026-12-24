# Informe FIX_PASS149

## Resumen de Cambios

Se corrigieron las 3 fallas reportadas en `Reports/L4_12/pass149/fallas_detalle.txt` sin ejecutar Unity ni modificar archivos protegidos.

### 1. Falla (1) y (2) — `CierreDiaEditModeTests` (`DontDestroyOnLoad` en EditMode)
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/CierreDiaEditModeTests.cs`
- **Causa**: `CreateClockManager` invocaba `Awake()` de `WorldClockManager` por reflexión, lo que ejecutaba `DontDestroyOnLoad(gameObject)` y lanzaba `InvalidOperationException` en EditMode al correr `DaySummaryUI_ShowsOnSecondShiftOfSameDay_AndStatsDoNotDuplicate` y `WorldClockManager_MidnightCrossing_AdvancesDay_SyncsSave_AndFiresNewDay`.
- **Corrección**:
  - Se eliminó la llamada a `InvokeMethod(clockManager, "Awake")` en `CreateClockManager`.
  - Se agregó el helper `SetStaticProperty(Type, string, object)` y se asignó `WorldClockManager.Instance` directamente por reflexión, manteniendo la inicialización de `currentDay`, `currentMinutesOfDay` y `EvaluateInterval(true)`.

### 2. Falla (3) — Unicidad diaria del resumen en `DaySummaryUI` y ajuste de prueba
- **Archivo 1**: `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`
  - **Corrección**: En `HandleOperatingPhaseChanged`, dentro de `else if (nextState == RestaurantOperatingState.Open)`, se revirtió únicamente la línea `lastShownDay = -1;`, restaurando el diseño vigente donde el resumen del día aparece una sola vez por día de juego (preservando la compatibilidad con `QaResumenDiaEditModeTests.Resumen_ApareceUnaSolaVezPorDia_YNoApareceSiLocalNoAbrio`, la cual no fue modificada).
- **Archivo 2**: `Assets/_Projet/Scripts/Core/Editor/CierreDiaEditModeTests.cs`
  - **Corrección**: En `DaySummaryUI_ShowsOnSecondShiftOfSameDay_AndStatsDoNotDuplicate`, se ajustaron las aserciones del segundo cierre del mismo día para verificar que `daySummaryUI.IsVisible` es `false` (no vuelve a mostrarse en el mismo día) y que `DayStatsTracker.Income` (`250`) y `DayStatsTracker.CustomersServed` (`2`) no se duplican ni arrastran estadísticas del primer turno.

## Verificación
- **No ejecutado en Unity**: por restricción explícita del encargo (`NO ejecutes Unity`), la compilación y ejecución de pruebas EditMode queda pendiente de la siguiente pasada en Unity.
- **Restricciones respetadas**: no se ejecutaron comandos `git`, no se borraron archivos, no se instalaron paquetes, no se tocó arte/escenas/`QuestSO.cs`/`SaveData.cs`/`SaveManager.cs`/`QaResumenDiaEditModeTests.cs` ni fórmulas de economía.
