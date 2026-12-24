# QA_HUERTO_INTERIOR — Auditoría en Código del Huerto Interior (`exp_crops`) y Horno a Leña (`station_horno`)

## 1. Alcance y Archivos Auditados

- `Assets/_Projet/Scripts/Farming/CropPlot.cs`
- `Assets/_Projet/Scripts/Managers/FarmingManager.cs`
- `Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs`
- `Assets/_Projet/Scripts/Managers/ExpansionManager.cs`
- `Assets/_Projet/Scripts/Building/BuildManager.cs`
- `Assets/_Projet/Scripts/UI/BuildUI.cs`
- `Assets/_Projet/Scenes/02_Restaurant.unity` (solo lectura: verificación de `exp_crops`, `ExpansionSign_exp_crops` y las 6 `CropPlot` con índices `0..5`).

---

## 2. Resultado de Verificación por Requisito

### a) Bloqueo antes de comprar (`exp_crops` no desbloqueada)
- **Paso a la habitación**: En `RestaurantExpansionRoom.Start()` y `ExpansionManager.SyncSceneRoomsAndCamera()`, mientras `exp_crops` no está comprada, `ApplyLockState(false)` mantiene activo `lockedDoorBlocker` (muro sellado), desactiva `openDoorVisual`, deshabilita `openDoorTrigger` y no ignora colisiones con `Wall_Left` en `OnTriggerEnter2D`.
- **Siembra y cosecha**: En `CropPlot`, `IsHuertoUnlocked()` consulta `ExpansionManager.Instance.IsExpansionUnlocked("exp_crops")` (con respaldo en `SaveManager.ExistingInstance?.CurrentSave?.unlockedExpansions`). Mientras está bloqueado:
  - `CanInteract` retorna `false` y `InteractionPrompt` retorna `"Huerto bloqueado"`.
  - `OnInteract()` muestra aviso y retorna sin abrir selección ni plantar.
  - `Plant()`, `ApplyFertilizer()` y `Harvest()` retornan inmediatamente sin modificar estado ni inventario.

### b) Habilitación de las 6 parcelas (grilla 3×2, índices `0..5`) sin duplicar al recargar
- En `02_Restaurant.unity` existen exactamente 6 `CropPlot` con `plotIndex` `0..5` (`CropPlot_8_17` = 0, `CropPlot_13_17` = 1, `CropPlot_18_17` = 2, `CropPlot_West_Row2_1` = 3, `CropPlot_West_Row2_2` = 4, `CropPlot_West_Row2_3` = 5). Sus `SpriteRenderer` permanecen ocultos vía `hiddenWhileLocked` mientras el `GameObject` sigue activo para conservar el registro.
- Al comprar `exp_crops` (`ExpansionManager.UnlockExpansion`), se emite `GameEvents.OnExpansionUnlocked`, `RestaurantExpansionRoom` ejecuta `ApplyLockState(true)` (abre puerta interior, desactiva bloqueador, habilita visuales y trigger) y las 6 parcelas quedan interactuables.
- En `FarmingManager.RegisterPlot(CropPlot)`, la guarda `!activePlots.Contains(plot)` impide registros duplicados al recargar.

### c) Guardado, carga por índice, crecimiento y tiempo restante
- `FarmingManager.PopulateSaveData` persiste cada parcela con `plotIndex`, `gridX`, `gridY`, `cropID`, `plantTimestampSeconds`, `isPlanted` e `isFertilized`.
- `CropPlot.RestoreState` y `CropPlot.TickGrowth` utilizan `Math.Max(0L, now - plantTimestampSeconds)` y `Mathf.Max(0, ...)` para el tiempo restante, evitando saltos de maduración o valores negativos incluso ante timestamps futuros.
- **Bugs confirmados y corregidos en `FarmingManager.RestorePlotFromSave`** (`Assets/_Projet/Scripts/Managers/FarmingManager.cs`):
  1. **Colisión de respaldo en `(0, 0)`**: Las parcelas `3, 4, 5` en `02_Restaurant.unity` comparten `gridPosition = (0, 0)`. Si la parcela `3` estaba sembrada y la `4` o `5` no figuraban en `savedPlots`, el respaldo por `gridX == 0 && gridY == 0` asignaba el cultivo de la parcela `3` a las parcelas `4` y `5`. Se restringió el respaldo de coordenadas legacy exclusivamente a entradas con coordenadas no nulas y `p.plotIndex <= 0`.
  2. **Limpieza de parcela cosechada al recargar**: Si en `savedPlots` existía un registro con `isPlanted == false`, `RestorePlotFromSave` no limpiaba el estado previo en memoria. Se agregó `else if (data != null && !data.isPlanted) plot.RestoreState(null, 0, false);`.

### d) Cosecha al inventario y evento `OnCropHarvested`
- `CropPlot.Harvest()` valida `harvestInProgress` (protección contra reentrada síncrona desde `OnInventoryUpdated`), agrega `crop.harvestAmount` de `crop.harvestIngredient.ingredientID` mediante `InventoryManager.Instance.AddItem(..., out _)`, limpia el estado de la parcela (`PlotState.Empty`, `plantedCrop = null`, `plantTimestampSeconds = 0`, `isFertilized = false`) y dispara `GameEvents.TriggerCropHarvested(this, crop, amount)` **una sola vez**.

### e) Desbloqueo del horno a leña (`station_horno`) en catálogo
- `BuildManager.CanPurchaseFurniture("station_horno")` retorna `false` mientras `exp_crops` no está desbloqueada y `true` una vez comprada.
- `BuildUI.PopulateCatalog()` filtra por `BuildManager.CanPurchaseFurniture(item.furnitureID) || BuildManager.HasPendingFurniture(item.furnitureID)`, y `BuildUI.RefreshExpansion` vuelve a poblar el catálogo al recibir `GameEvents.OnExpansionUnlocked` para `"exp_crops"`.

---

## 3. Pruebas EditMode Agregadas

Archivo creado: `Assets/_Projet/Scripts/Core/Editor/HuertoInteriorEditModeTests.cs`
- Usa `MockSaveManager` en memoria sin `DontDestroyOnLoad`, sin ciclos `while` sin límite, y restaura el estado estático en `TearDown` con `try ... finally` escribiendo los campos reales (`SaveManager._instance`, `ExpansionManager.Instance`, `FarmingManager.Instance`, `InventoryManager.Instance`, `EconomyManager.Instance`, `ProgressionManager.Instance`, `RecipeMasteryManager._instance`, `BuildManager.Instance`, `CameraController2D.Instance`, `GridManager.Instance`).
- Casos cubiertos:
  1. `HuertoBloqueado_ImpideSembrarCosecharYEntrarHabitacion`
  2. `CompraHuerto_HabilitaSeisParcelas_YNoDuplicaAlRecargar`
  3. `SembrarCrecerYCosechar_GuardaYCargaPorIndice_SinSaltoTemporalNiNegativo`
  4. `Cosecha_AgregaIngredientSOCorrectoAlInventario_YDisparaOnCropHarvestedUnaVez`
  5. `HornoALena_DisponibleEnCatalogoSoloConExpCropsComprada`

---

## 4. Verificación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: **0 errores** (7 archivos nuevos)
- `Assembly-CSharp-Editor`: **0 errores** (160 archivos nuevos)
- `Jugador-PC`: **0 errores** (7 archivos nuevos)
- `Jugador-Android`: **0 errores** (7 archivos nuevos)

*(Nota: no se ejecutó Unity en esta tarea según restricción explícita; la suite EditMode queda compilada y lista para ejecución en Test Runner).*
