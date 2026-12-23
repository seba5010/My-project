# QA Huerto (L4_12 / AGY)

## Alcance revisado
- `Assets/_Projet/Scripts/Farming/CropPlot.cs`
- `Assets/_Projet/Scripts/Managers/FarmingManager.cs` (solo revisión, fuera del alcance editable)
- `Assets/_Projet/Scripts/Save/SaveData.cs` (solo lectura; no se modificó)
- `Assets/_Projet/Scripts/ScriptableObjects/CropSO.cs` (solo lectura)
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs` (solo lectura para confirmar `SpendCoins`/`HasCoins`)
- `Assets/_Projet/Scripts/Save/SaveManager.cs` (solo lectura para confirmar `MarkDirty`/suscripción a eventos de cultivo)
- `Assets/_Projet/Scripts/Core/Editor/HuertoFix2EditModeTests.cs` (referencia de convención)
- `Assets/_Projet/Scripts/UI/CropSelectionUI.cs` (solo lectura por contexto; **no modificado** por restricción de tarea)

No se tocaron escenas, arte, `QuestSO`, `SaveData`, UI, Customers, Workers, teléfono ni radio. No se cambiaron tiempos de crecimiento ni fórmulas de precios.

## Checklist verificado

### 1) Sembrar descuenta semilla o dinero una sola vez
- `CropPlot.Plant()` valida unlock + parcela vacía + cultivo no nulo.
- Si hay costo (`seedCost > 0`) y `EconomyManager`, comprueba saldo con `HasCoins` y cobra con `SpendCoins` una sola vez.
- Tras sembrar cambia a `PlotState.Growing`, por lo que un segundo intento de siembra es rechazado (`currentState != PlotState.Empty`).
- `CropSelectionUI` (no tocado) planta llamando a `CropPlot.Plant()`, que es la única fuente de cobro/SFX de siembra; no se detectó doble descuento por doble ruta en código.

### 2) Crecimiento por etapas avanza con el reloj del juego
- El crecimiento usa timestamps UTC (`plantTimestampSeconds`, `DateTimeOffset.UtcNow.ToUnixTimeSeconds()`) y `totalGrowthTimeSeconds` del `CropSO`.
- `FarmingManager.CentralizedFarmingTickRoutine()` hace tick cada 1s real y llama `TickGrowth(now)` a parcelas en crecimiento.
- `TickGrowth()`/`UpdateVisuals()`/`RestoreState()` calculan progreso con el mismo elapsed (con multiplicador de fertilizante cuando aplica) y avanzan sprites por etapas (25/50/75/100%).
- No se cambió el modelo de tiempo ni los tiempos de cultivo. Se considera consistente con el diseño actual (tiempo real persistido por timestamp); no se migró al reloj de minutos de `WorldClockManager` porque alteraría semántica/compatibilidad de `totalGrowthTimeSeconds` y guardados existentes (cambio no mínimo/riesgoso).

### 3) Cosechar suma al inventario una sola vez (sin doble toque)
- `Harvest()` valida unlock + `ReadyToHarvest` + cultivo no nulo.
- Limpia la parcela antes de añadir inventario y antes de disparar eventos (evita reentrada/doble captura de estado).
- La segunda llamada retorna por guard (`currentState != PlotState.ReadyToHarvest`).
- Añade `harvestAmount` al inventario una sola vez (`InventoryManager.AddItem`) y dispara `OnCropHarvested`/progreso de quest.

### 4) Parcela no se puede sembrar si está ocupada
- `Plant()` rechaza si `currentState != PlotState.Empty`.
- `OnInteract()` solo intenta sembrar en estado `Empty`; en `Growing` muestra estado/fertilizante y en `ReadyToHarvest` cosecha.

### 5) Estado y tiempo restante se guardan y recargan correctamente
- `FarmingManager.PopulateSaveData()` guarda `plotIndex`, `gridX/gridY`, `cropID`, `plantTimestampSeconds`, `isPlanted` e `isFertilized`.
- `SavePlotStates()` se ejecuta en plant/harvest/fertilize (handlers de eventos).
- `SaveManager` marca dirty en `OnCropPlanted` y `OnCropHarvested`; `CropPlot.ApplyFertilizer()` marca dirty al fertilizar. Persistencia de dirty state cubierta.
- `RestorePlotFromSave()` prioriza `plotIndex` y usa grid como fallback (fix previo). `RestoreState()` recalcula estado por elapsed desde timestamp: queda `Growing` o `ReadyToHarvest` según corresponda (sin salto instantáneo por recarga normal, sin congelar el cálculo).
- `RegisterPlot()` restaura al registrar y `LoadPlotStates()` restaura en Start; doble restore es idempotente con el mismo timestamp.

### 6) Sin la expansión comprada no se puede usar
- `IsHuertoUnlocked()` exige `ExpansionManager.IsExpansionUnlocked("exp_crops")` cuando existe; si no, usa fallback de `SaveManager.CurrentSave.unlockedExpansions`.
- Gates aplicados en `CanInteract`, `InteractionPrompt`, `OnInteract`, `Plant`, `Harvest` y `ApplyFertilizer`.
- Caso aislado sin gestores (tests): retorna `true` por diseño explícito en código (comentario existente), no afecta gameplay real con gestores.

## Bugs claros corregidos (mínimos)

1. **`Plant()` ignoraba el retorno de `SpendCoins`** (`Assets/_Projet/Scripts/Farming/CropPlot.cs`)
   - Riesgo: si `SpendCoins` fallaba tras el `HasCoins`, podía sembrarse sin cobrar.
   - Fix: si `SpendCoins` devuelve `false`, `Plant()` retorna `false` y no siembra.

2. **`Plant()` no reseteaba `isFertilized`** (`Assets/_Projet/Scripts/Farming/CropPlot.cs`)
   - Riesgo: una parcela podía heredar fertilizante de un estado previo inconsistente.
   - Fix: al sembrar se fuerza `isFertilized = false`.

3. **`ApplyFertilizer()` permitía fertilizar fuera de crecimiento** (`Assets/_Projet/Scripts/Farming/CropPlot.cs`)
   - Riesgo: consumo de fertilizante en parcela vacía/lista (uso inválido por API pública), dejando estado fertilizado inconsistente.
   - Fix: solo permite fertilizar cuando `currentState == PlotState.Growing` y hay `plantedCrop`; en caso contrario retorna `false` con feedback.

## No bugs / falsos positivos
- No se encontró doble descuento de siembra en `CropPlot.Plant()` ni doble cosecha en `Harvest()`.
- No se encontró mutación de `SaveData` ni cambio de tiempos de crecimiento.
- `FarmingManager` ya carga crops antes de `LoadPlotStates()` y también restaura al registrar parcelas; el flujo cubre orden de Start variable.
- El no-guardado de transición a `ReadyToHarvest` por tick no congela recarga: `RestoreState()` recalcula por timestamp.

## Prueba agregada
- `Assets/_Projet/Scripts/Core/Editor/QaHuertoEditModeTests.cs` (`VDC_QA_HUERTO`)
  - Siembra descuenta una vez y bloquea parcela ocupada.
  - Siembra sin saldo no planta ni descuenta.
  - Cosecha suma una vez y segunda cosecha no duplica.
  - Crecimiento por etapas/tick hasta listo.
  - Guardado/recarga conserva timestamp y estado en crecimiento (sin salto ni congelación).
  - Sin expansión `exp_crops` bloquea sembrar/cosechar/fertilizar/interactuar.
  - Fertilizante solo funciona en cultivo en crecimiento.

## Pendientes (fuera de alcance permitido)
- No se tocó `CropSelectionUI.cs` (restringido). Se revisó solo para confirmar que delega en `CropPlot.Plant()`.
- No se tocó `FarmingManager.cs` (está en `Managers/`, fuera de la carpeta permitida). No se identificó bug claro que requiriera cambio dentro del alcance permitido.
- No se ejecutó Unity/compilación (restricción del entorno). Los cambios son mínimos y localizados a `Farming/CropPlot.cs` + prueba nueva.
