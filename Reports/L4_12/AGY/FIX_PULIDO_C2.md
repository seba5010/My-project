# FIX_PULIDO_C2 — Pulido de guardado Android, memoria en comandas y resumen de turno

**Fecha:** 2026-12-22  
**Agente:** Antigravity (Gemini Hydrogen Medium)  
**Estado:** `ENTREGADA_PARA_REVISION`  
**Fuente:** `Reports/L4_12/PENDIENTES_LANZAMIENTO.md` (Sección C: Pulido opcional)

---

## 1. Resumen de cambios

### 1.1 Protección de ruta persistente en `SaveManager.cs`
- **Archivo:** `Assets/_Projet/Scripts/Save/SaveManager.cs` (`ResolveSaveFilePath`, `TryEnsurePersistentDirectory`, `HasSaveFile`, `LoadOrCreateData`, `SaveGame`, `ResetSaveData`).
- **Problema:** Ante un fallo o vacío de `Application.persistentDataPath` (líneas 126 y 1084), `SaveManager` redirigía silenciosamente el guardado hacia `Path.GetTempPath()`, exponiendo la partida a pérdida al limpiar temporales en Android.
- **Solución:**
  - `ResolveSaveFilePath()` ya no usa `Path.GetTempPath()` como respaldo en ejecución normal; valida `Application.persistentDataPath` y reintenta una vez crear/verificar el directorio mediante `TryEnsurePersistentDirectory(...)`.
  - Si tras el reintento el directorio sigue fallando (o la ruta está vacía), registra `Debug.LogError(...)` y devuelve `null`.
  - `SaveGame()` y `ResetSaveData()` abortan sin usar `Path.GetTempPath()` y sin borrar ni sobrescribir archivos existentes si no hay directorio persistente válido; `LoadOrCreateData()` mantiene datos en memoria sin sobrescribir disco.
  - Se conserva intacto el formato de `SaveData.cs` y el aislamiento en `Application.isBatchMode` para CI/pruebas.

### 1.2 Reutilización de listas temporales en `OrderBoardService.cs`
- **Archivo:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs` (`OnCustomerLeftHandler`, `PurgeStaleOrders`).
- **Problema:** `OnCustomerLeftHandler` (líneas 189-199) creaba enumeradores LINQ (`.Where(...).Select(...).ToList()`) y listas temporales cada vez que un cliente abandonaba el restaurante.
- **Solución:**
  - Se añadieron listas reutilizables `_keysToRemoveScratch` y `_outcomesScratch` (con guardia de reentrancia `_isDispatchingOutcomes`).
  - `OnCustomerLeftHandler` y `PurgeStaleOrders` recorren `_activeOrders` con bucles explícitos dentro de `lock (_lock)` reutilizando `_keysToRemoveScratch`, y despachan `OnOrderFinalized` reutilizando `_outcomesScratch`.

### 1.3 Espera promedio y pedidos atendidos en `ShiftSummaryService.cs` y `DaySummaryUI.cs`
- **Archivos:** `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs`, `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`.
- **Problema:** `ShiftSummaryService` calculaba `servedOrders` y `averageWaitSeconds` al cerrar el turno, pero `DaySummaryUI` no consumía ni mostraba estos datos junto con las propinas.
- **Solución:**
  - En `ShiftSummaryService.cs` se añadió `GetCurrentSummarySnapshot()` para entregar `LatestSummary` o, mientras el cierre diferido de fin de frame está pendiente, una instantánea con `servedOrders` y `averageWaitSeconds` acumulados.
  - En `DaySummaryUI.cs` se suscribió `ShiftSummaryService.OnSummaryReady`, se añadieron `ServedOrdersText` (`Pedidos atendidos: X`) y `AverageWaitText` (`Espera promedio: X s` / `Xm XXs`), ampliando la grilla a 2×4 filas (`720x290`, `HorizontalWrapMode.Wrap`, `VerticalWrapMode.Truncate`) con fuente `16 >= MinFontSize (14)` y sin tocar las etiquetas esperadas por `DaySummaryUIEditModeTests` y `MobileLayoutEditModeTests`.

---

## 2. Pruebas y verificación
- Revisión por grep de referencias en `Assets/_Projet/Scripts/Core/Editor/*.cs` (`SaveManager`, `OrderBoardService`, `ShiftSummaryService`, `DaySummaryUI`, `DaySummaryUIEditModeTests`, `ShiftSummaryServiceEditModeTests`, `OrderBoardServiceEditModeTests`, `MobileLayoutEditModeTests`) para preservar firmas públicas, nombres de campos y formatos esperados.
- Nuevas pruebas EditMode agregadas en `Assets/_Projet/Scripts/Core/Editor/PulidoC2EditModeTests.cs`:
  1. `SaveManager_PersistentDirEmpty_DoesNotFallbackToTemp_AndCancelsSave`
  2. `SaveManager_PersistentDirRetriesOnce_AndSucceedsOnSecondAttempt`
  3. `SaveManager_PersistentDirFailsAfterRetry_PreservesExistingSaveFile`
  4. `OrderBoardService_OnCustomerLeft_ReusesScratchLists_AndCancelsOrders`
  5. `DaySummaryUI_DisplaysServedOrdersAndAverageWait_WithTips_MinFont14`
- **Estado de ejecución Unity:** `NOT_RUN` (por restricción explícita de no ejecutar Unity en esta sesión).
