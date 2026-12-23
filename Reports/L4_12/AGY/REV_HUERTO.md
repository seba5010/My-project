# REV_HUERTO — Revisión del Ciclo del Huerto en el Restaurante

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Alcance editable**: Exclusivamente `Assets/_Projet/Scripts/Farming/` (`CropPlot.cs`).
- **Estado de ejecución Unity**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).

---

## 1. Resumen de Verificación por Requisito

| Requisito | Estado | Detalle |
|---|---|---|
| 6 parcelas solo usables con `exp_crops` comprado | **Corregido en `CropPlot.cs`** | `CropPlot` mantenía `CanInteract => true` y `BoxCollider2D` activo (`02_Restaurant.unity:329`) mientras `exp_crops` estaba bloqueado. Se agregó compuerta `IsHuertoUnlocked()` en `CanInteract`, `OnInteract()`, `Plant()`, `Harvest()` y `ApplyFertilizer()`. |
| Sembrar consume semilla | **Verificado (con nota fuera de alcance)** | `CropSelectionUI.OnPlantCropClicked` (`CropSelectionUI.cs:440-448`) valida nivel y descuenta `crop.seedCost` monedas vía `EconomyManager.Instance.SpendCoins(crop.seedCost)` antes de llamar a `targetPlot.Plant(crop)`. El fallback directo en `CropPlot.OnInteract()` (`CropPlot.cs:161-168`) cuando no existe `CropSelectionUI` llama a `Plant()` sin descontar monedas. |
| Crecer por etapas con sprite correcto | **Corregido en `CropPlot.cs`** | `UpdateVisuals()` ignoraba `currentState == PlotState.ReadyToHarvest` (recalculando `progress` con `UtcNow`) y dividía sin guardia cuando `totalGrowthTimeSeconds <= 0f`. Corregido en `CropPlot.cs:268-276`. |
| Cosechar suma al inventario y dispara `OnCropHarvested` una sola vez | **Verificado OK** | `CropPlot.Harvest()` (`CropPlot.cs:225-256`) limpia `plantedCrop`, `plantTimestampSeconds`, `isFertilized` y `currentState = PlotState.Empty` antes de llamar a `InventoryManager.Instance.AddItem(...)`, `GameEvents.TriggerCropHarvested(...)` y `GameEvents.TriggerQuestProgressMade(...)`. |
| Tiempo de crecimiento offline sin valores negativos ni cosechas duplicadas | **Corregido en `CropPlot.cs`** | `TickGrowth`, `OnInteract`, `RestoreState` y `UpdateVisuals` restaban `now - plantTimestampSeconds` sin `Math.Max(0L, ...)`, permitiendo tiempos negativos ante retroceso de reloj o timestamps inválidos. No hay auto-cosecha al restaurar ni cosechas duplicadas. |
| Guardar y cargar conserva cultivo y etapa por índice `0..5` | **Hallazgo fuera de alcance (no editable)** | `FarmingManager.RegisterPlot` (`FarmingManager.cs:110-120`) sobreescribe `plot.plotIndex` según el orden de `Start()` y `RestorePlotFromSave` (`FarmingManager.cs:177-182`) prioriza `(gridX, gridY)` antes que `plotIndex`. En `02_Restaurant.unity:309,571,833`, las 3 parcelas de la fila 2 (`CropPlot_West_Row2_1..3`, `plotIndex` 3..5) tienen `gridPosition = (0, 0)`, causando colisión al cargar. En `CropPlot.RestoreState` (`CropPlot.cs:205-223`) se corrigió la limpieza de `plantTimestampSeconds = 0` e `isFertilized = false` cuando `crop == null`. |
| Tocar en móvil una parcela funciona y no mueve la cámara | **Verificado OK** | `TouchInputManager.cs:178-221` y `442-502` distinguen tap (`dist <= dragThreshold` 12 px y duración `<= tapThreshold` 0.25 s) de arrastre de cámara (`CameraController2D.Instance.Pan`), invocando `HandleTap` -> `PickKitchenCollider` -> `IInteractable.Interact()`. |
| Sin `FindObjectOfType` ni allocaciones por frame | **Verificado OK** | `CropPlot.cs` y `FarmingManager.cs` no usan `FindObjectOfType`. `CropPlot.Update()` (`CropPlot.cs:81-100`) solo opera con tipos por valor (`Quaternion`, `Vector3`, `Mathf.Sin`), y `FarmingManager` usa corrutina de 1 Hz con `WaitForSeconds` cacheado (`FarmingManager.cs:76`). |

---

## 2. Hallazgos Detallados (`archivo:línea`)

### A. Corregidos en `Assets/_Projet/Scripts/Farming/CropPlot.cs`

1. **`Assets/_Projet/Scripts/Farming/CropPlot.cs:21-41, 121-123, 152-160, 194-196, 227-229` — Parcelas usables sin haber comprado `exp_crops`**:
   - **Problema**: `RestaurantExpansionRoom` (`RestaurantExpansionRoom.cs:40-41`) desactiva únicamente el `SpriteRenderer` mediante `hiddenWhileLocked` mientras mantiene activo el `BoxCollider2D` (`02_Restaurant.unity:329`). Como `CropPlot.CanInteract` devolvía `true` de forma incondicional y `OnInteract()`, `Plant()`, `Harvest()` y `ApplyFertilizer()` no validaban `exp_crops`, un toque/clic en la zona bloqueada permitía sembrar o cosechar sin comprar la expansión.
   - **Corrección**: Añadida helper privada `IsHuertoUnlocked()` que consulta `ExpansionManager.Instance.IsExpansionUnlocked("exp_crops")` (con respaldo en `SaveManager.ExistingInstance.CurrentSave.unlockedExpansions`, y retorno `true` cuando no existen gestores activos para preservar pruebas unitarias aisladas). Aplicada en `CanInteract`, `InteractionPrompt`, `OnInteract()` (mostrando aviso `"Desbloquea el Huerto primero"`), `Plant()`, `Harvest()` y `ApplyFertilizer()`.

2. **`Assets/_Projet/Scripts/Farming/CropPlot.cs:104-108, 179-181, 212-214, 268-276` — Tiempo offline negativo y división por cero en `UpdateVisuals()`**:
   - **Problema**: `now - plantTimestampSeconds` no tenía cota inferior en `0`, produciendo valores negativos si el reloj del dispositivo retrocedía o si llegaba un timestamp futuro. Además, `UpdateVisuals()` recalculaba el progreso con `DateTimeOffset.UtcNow` incluso cuando `currentState == PlotState.ReadyToHarvest` (desincronizando pruebas o llamadas a `TickGrowth(futureNow)`) y dividía por `plantedCrop.totalGrowthTimeSeconds` sin verificar `<= 0f`.
   - **Corrección**: Aplicado `Math.Max(0L, ...)` en el cálculo de `elapsed` en `TickGrowth`, `OnInteract`, `RestoreState` y `UpdateVisuals`. En `UpdateVisuals()`, si `currentState == PlotState.ReadyToHarvest || plantedCrop.totalGrowthTimeSeconds <= 0f`, se fija `progress = 1f` y se muestra `readyStageSprite` + `readyVFX`.

3. **`Assets/_Projet/Scripts/Farming/CropPlot.cs:205-223` — Residuos en `RestoreState` con `crop == null`**:
   - **Problema**: Al restaurar una parcela vacía (`crop == null`), `plantTimestampSeconds` e `isFertilized` conservaban los valores pasados al método.
   - **Corrección**: Cuando `crop == null`, se reinician explícitamente `plantTimestampSeconds = 0` e `isFertilized = false`.

### B. Hallazgos Fuera de Alcance (NO editados por restricción de carpeta)

1. **`Assets/_Projet/Scripts/Managers/FarmingManager.cs:110-120` (`RegisterPlot`)**:
   - Sobreescribe `plot.plotIndex = nextIndex` usando el menor entero libre en `activePlots` según el orden de ejecución de `Start()`, descartando el `plotIndex` (`0..5`) configurado en la escena cuando la parcela aún no colisiona con otra.
2. **`Assets/_Projet/Scripts/Managers/FarmingManager.cs:177-182` (`RestorePlotFromSave`) y `Assets/_Projet/Scenes/02_Restaurant.unity:309,571,833`**:
   - `RestorePlotFromSave` busca primero por `p.gridX == plot.gridPosition.x && p.gridY == plot.gridPosition.y` y solo usa `plotIndex` como respaldo. En `02_Restaurant.unity`, `CropPlot_West_Row2_1`, `CropPlot_West_Row2_2` y `CropPlot_West_Row2_3` (`plotIndex` 3, 4, 5) tienen todas `gridPosition: {x: 0, y: 0}`, por lo que las 3 recuperan el primer registro `(0, 0)` en lugar de su `plotIndex` único `3..5`.
3. **`Assets/_Projet/Scripts/UI/CropSelectionUI.cs:440-455` y `Assets/_Projet/Scripts/Farming/CropPlot.cs:161-168`**:
   - El cobro de semillas (`crop.seedCost` monedas) ocurre únicamente en `CropSelectionUI.OnPlantCropClicked`. Si `CropSelectionUI.Instance` no existiera y `CropPlot.OnInteract()` usara el fallback `FarmingManager.Instance.GetSelectedOrAvailableCrop()`, sembraría sin cobrar `seedCost`.
4. **`Assets/_Projet/Scripts/Managers/FarmingManager.cs:112`**:
   - `RegisterPlot` instancia `new HashSet<int>()` cada vez que se registra una parcela (una sola vez al inicio, no por frame).

---

## 3. Verificación Estática

- Balance de llaves en `Assets/_Projet/Scripts/Farming/CropPlot.cs`: verificado sin desbalance (`diff = 0`).
- No se ejecutó Unity ni comandos `git` prohibidos, ni se modificaron archivos fuera de `Assets/_Projet/Scripts/Farming/CropPlot.cs` (más este reporte y `AI_SESSION_LOG.md`).

---

## 4. FIX_HUERTO2 — Correcciones Aplicadas en `FarmingManager`, `CropPlot` y `CropSelectionUI`

- **Fecha**: 2026-12-22
- **Alcance editable**: `Assets/_Projet/Scripts/Managers/FarmingManager.cs`, `Assets/_Projet/Scripts/Farming/CropPlot.cs`, `Assets/_Projet/Scripts/UI/CropSelectionUI.cs` y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/HuertoFix2EditModeTests.cs`.

1. **Preservación de `plotIndex` válido y único en `Assets/_Projet/Scripts/Managers/FarmingManager.cs:103-135` (`IsPlotIndexUsed`, `RegisterPlot`)**:
   - `RegisterPlot` ahora conserva cualquier `plot.plotIndex >= 0` que no colisione con otra parcela ya registrada en `activePlots`, evitando sobrescribir los índices `0..5` configurados en `02_Restaurant.unity`. Solo reasigna el menor índice libre cuando `plot.plotIndex < 0` o ya está ocupado en `activePlots`, eliminando además la asignación de `new HashSet<int>()`.
2. **Prioridad de `plotIndex` con respaldo `gridX/gridY` en `Assets/_Projet/Scripts/Managers/FarmingManager.cs:186-210` (`RestorePlotFromSave`)**:
   - `RestorePlotFromSave` busca primero por `p.plotIndex == plot.plotIndex` y recurre a `p.gridX == plot.gridPosition.x && p.gridY == plot.gridPosition.y` únicamente cuando el `plotIndex` no aparece en `savedPlots`. De este modo, las parcelas `3`, `4` y `5` (con `gridPosition (0, 0)` en `02_Restaurant.unity`) recuperan cada una su propio cultivo, manteniendo compatibilidad con saves antiguos.
3. **Cobro único de `seedCost` también en la ruta de respaldo en `Assets/_Projet/Scripts/Farming/CropPlot.cs:3, 193-219` (`Plant`) y `Assets/_Projet/Scripts/UI/CropSelectionUI.cs:431-449` (`OnPlantCropClicked`)**:
   - La validación de saldo y el descuento `EconomyManager.Instance.SpendCoins(crop.seedCost, CoinSpendSource.Siembra)` se centralizaron en `CropPlot.Plant(CropSO)` (con aviso `"Saldo insuficiente (...)"` y retorno `false` si no alcanza). `CropSelectionUI.OnPlantCropClicked` ahora delega el cobro a `targetPlot.Plant(crop)` y retorna sin cerrar el modal si devuelve `false`, evitando cobrar dos veces en la ruta normal y garantizando el cobro en la ruta de respaldo sin `CropSelectionUI`.
4. **Pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/HuertoFix2EditModeTests.cs:1-257`**:
   - Agregadas 4 pruebas unitarias en `HuertoFix2EditModeTests` (`[Category("VDC_HUERTO_FIX2")]`) para verificar: preservación/reasignación de `plotIndex` en `RegisterPlot`, restauración de parcelas `3..5` en `(0,0)` + respaldo de saves viejos en `RestorePlotFromSave`, cobro único y bloqueo por saldo insuficiente en la ruta de respaldo, y cobro único (sin doble descuento) desde `CropSelectionUI`.
