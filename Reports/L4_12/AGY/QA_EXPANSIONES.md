# QA_EXPANSIONES — Revisión de Compra de las 4 Expansiones del Restaurante (R37)

- **Fecha**: 2026-12-23
- **Alcance**: Revisión estática de código, escena (`02_Restaurant.unity`), assets (`Resources/Expansions/*.asset`, `Resources/Construction/sign_expansion_*.png`) y pruebas EditMode para las 4 expansiones vendibles: `exp_crops` (Huerto), `exp_terrace` (Terraza), `exp_crafting` (Taller) y `exp_market` (Mercado).
- **Nota de ejecución**: No se ejecutó Unity (restricción explícita de la tarea). La verificación corresponde a inspección de código, assets, escena y ampliación de pruebas EditMode.

## Resultado por Requisito

| # | Requisito | Estado | Evidencia verificada |
|---|-----------|--------|----------------------|
| 1 | Sin dinero no se compra y no se cobra | PASA | `ExpansionManager.CanUnlockExpansion` valida `currentCoins < exp.costGold` y retorna `false` sin debitar; `ExpansionManager.UnlockExpansion` retorna `false` antes de `SpendCoins` si `CanUnlockExpansion` falla, y aborta si `SpendCoins` retorna `false`. |
| 2 | Al comprar se cobra una sola vez, se abre la puerta interior, la cámara amplía sus límites y el cartel desaparece | PASA | `ExpansionManager.UnlockExpansion` cobra `exp.costGold` una vez, agrega `expansionID` a `unlockedIDs` (impidiendo doble compra), dispara `GameEvents.TriggerExpansionUnlocked(exp)` una vez, llama a `sign.OnExpansionPurchased()` (`isPurchased = true` y `DisappearRoutine()` -> `SetActive(false)`). `RestaurantExpansionRoom.HandleExpansionUnlocked` llama a `ApplyLockState(true, notifyCamera: true)` (desactiva `lockedDoorBlocker` y `lockedInteriorOverlay`, activa `openDoorVisual`, `openDoorTrigger` y `unlockedInteriorGroup`, habilita `hiddenWhileLocked`) y actualiza `CameraController2D.Instance.RefreshInteriorRoomBounds()`. |
| 3 | Al recargar la partida la expansión sigue abierta | PASA | `ExpansionManager.PopulateSaveData` persiste `unlockedIDs` en `SaveData.unlockedExpansions`; `LoadFromSaveData` restaura `unlockedIDs`, oculta los carteles registrados (`SetActive(false)`) sin re-disparar `OnExpansionUnlocked` y llama a `SyncSceneRoomsAndCamera()`. `RestaurantExpansionRoom.Start()` también consulta `ExpansionManager` y `SaveData.unlockedExpansions`. |
| 4 | El horno a leña se desbloquea con el Huerto | PASA | `BuildManager.CanPurchaseFurniture("station_horno")` (y `"station_horno_stone"`) exige `ExpansionManager.Instance.IsExpansionUnlocked("exp_crops")`. `BuildUI.RefreshExpansion` refresca el catálogo al desbloquear `exp_crops`. |
| 5 | Las 6 parcelas del Huerto funcionan tras comprarlo | PASA | En `02_Restaurant.unity` existen 6 `CropPlot` activos con `plotIndex` 0..5 (`CropPlot_8_17`, `CropPlot_13_17`, `CropPlot_18_17`, `CropPlot_West_Row2_1..3`), con sus renderers en `hiddenWhileLocked` de `exp_crops`. `CropPlot.IsHuertoUnlocked()` bloquea `CanInteract`, `OnInteract`, `Plant`, `Harvest` y `ApplyFertilizer` hasta que `exp_crops` esté desbloqueado; tras desbloquearse, quedan visibles, interactuables, plantables y cosechables. |
| 6 | Carteles con título, nunca en blanco (R17), y textos de 14 pt o más | PASA | Los 4 `ExpansionSign` en `02_Restaurant.unity` referencian los sprites dedicados `sign_expansion_crops.png`, `sign_expansion_terrace.png`, `sign_expansion_crafting.png` y `sign_expansion_market.png` en `Assets/_Projet/Resources/Construction/`. Los 4 `ExpansionSO` tienen `displayName` y `description` no vacíos. `ExpansionUI` aplica `UIFontHelper.ApplyCozyStyle` con tamaños 22, 14, 14, 16, 14, 16 y 22 pt (todos `>= 14 pt`). |

## Cambios Realizados

- **Código de producción**: Sin cambios (no se detectaron bugs reales en `ExpansionSign`, `RestaurantExpansionRoom`, `ExpansionManager`, `GameEvents.OnExpansionUnlocked`, `CameraController2D`, `BuildManager` ni `CropPlot`).
- **Pruebas EditMode**: Se amplió [QaExpansionesEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/QaExpansionesEditModeTests.cs) con 3 pruebas adicionales:
  - `AllFourExpansions_PurchaseAndExpandBounds_Sequentially`
  - `HuertoSixPlots_BlockedBeforePurchase_AndAllSixWorkAfterUnlockingExpCrops`
  - `ExpansionSignsAndUI_HaveTitlesR17Sprites_AndFontsAtLeast14Pt`
