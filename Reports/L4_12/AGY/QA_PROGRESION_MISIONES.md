# QA_PROGRESION_MISIONES — Revisión, Corrección y Pruebas

## 1. Alcance Revisado
Se auditaron los sistemas de progresión y misiones del restaurante sin ejecutar Unity ni modificar `SaveData`, `QuestSO.cs`, `PhoneShopService`, montos de recompensas, fórmulas de economía ni curva de XP:
- `ProgressionManager` (`Assets/_Projet/Scripts/Progression/ProgressionManager.cs`): curva XP, tope nivel 50, subida de nivel y persistencia.
- `LevelUpModalUI` (`Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`): anclaje R14, bonificación de nivel, descripción de desbloqueos y cierre.
- `QuestManager` (`Assets/_Projet/Scripts/Managers/QuestManager.cs`): progresión por eventos, cobro idempotente, persistencia al recargar, cupo 1+3, arcos de comerciantes, misiones diarias y sincronización retroactiva.
- `PhoneUIController.ShowMissions` (`Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`): pestañas (`Historia`/`EnCurso`, `Comerciantes`, `Diarias`, `Hechas`/`Completadas`), cobro de oro/reputación/XP, bloqueo de ciudad (`CityAccessConfig`) y arcos de comerciantes por teléfono.
- `QuestHUDTrackerUI` (`Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`): anclaje arriba a la derecha (regla R14), sin modal central, toast de cobro.
- `RecipeMasteryManager` (`Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs`) y `RecipeManager` (`Assets/_Projet/Scripts/Managers/RecipeManager.cs`): estrellas de maestría, eventos de subida y desbloqueos por nivel/maestría.

## 2. Hallazgos y Correcciones Aplicadas

### Bug 1: `LevelUpModalUI` se autocerraba en el mismo frame al subir de nivel por un clic de UI
- **Archivo**: `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`
- **Causa**: Al subir de nivel tras pulsar un botón de UI (por ejemplo, **Cobrar** en `PhoneUIController.ShowMissions`), `HandleLevelUp` activa `panelRoot` durante el `Update()` del frame actual, mientras `Input.GetMouseButtonDown(0)` sigue siendo `true` para todo ese frame. En el `LateUpdate()` del mismo frame, la condición de cierre por clic fuera del rectángulo se cumplía inmediatamente y cerraba el modal antes de renderizarse.
- **Corrección mínima**: Se registró `openedFrame = Time.frameCount` en `HandleLevelUp` y se condicionó el cierre por clic externo/Escape en `LateUpdate()` a `Time.frameCount > openedFrame`, manteniendo `PositionPanel()` y `ApplyPendingDescription()` en el frame de apertura.

### Bug 2: Misiones de maestría por receta (`ReachRecipeStars`, `MasterRecipe`) no se sincronizaban retroactivamente
- **Archivo**: `Assets/_Projet/Scripts/Managers/QuestManager.cs`
- **Causa**: `SyncOneTimeQuestProgress()` sincronizaba `StartMerchantMission`, `UnlockExpansion`, `BuyFurniture` colocado, `ReachTotalMasteryStars` y `CompleteMerchantMission`, pero omitía `ReachRecipeStars` y `MasterRecipe`. Si el jugador ya había alcanzado las estrellas requeridas en una receta antes de que la misión entrara a `activeQuests`, el evento `OnStarUpgraded` no volvía a dispararse para ese umbral.
- **Corrección mínima**: Se agregaron los casos `QuestType.ReachRecipeStars` y `QuestType.MasterRecipe` en `SyncOneTimeQuestProgress()` consultando `RecipeMasteryManager.Instance`.

## 3. Puntos Verificados sin Regresiones
- **Cobro doble**: `QuestManager.CompleteQuest` marca `q.isCompleted = true` y persiste antes de emitir eventos; `PhoneUIController.Missions` agrega guardia `claimTriggered` y deshabilita el botón.
- **Recarga de misiones completadas**: `QuestManager.LoadQuests()` y `EnsureDailyQuests()` restauran `isCompleted = true` desde `SaveData.quests` y `SaveData.dailyCompletedQuestIDs`.
- **Subida de nivel / desbloqueos**: `ProgressionManager.AddExperience` dispara `OnLevelUp` una sola vez por invocación incluso en saltos multinivel; `RecipeManager.OnPlayerLevelUp` evalúa `CanUnlockRecipe` sobre todas las recetas automáticas hasta el nivel actual.
- **Reinicio diario**: `QuestManager.EnsureDailyQuests` limpia `dailyQuestIDs`, `dailyCompletedQuestIDs`, `dailyBonusClaimedToday` y remueve las diarias previas al cambiar `gameDay` (`GameEvents.OnNewDay`).
- **Ciudad bloqueada y R14**: `CityAccessConfig` permanece en `Bloqueada`, ocultando diarias ligadas a ciudad y canalizando los encargos de comerciantes por el teléfono; `QuestHUDTrackerUI` y `LevelUpModalUI` quedan anclados a `Vector2.one` (arriba a la derecha), sin modal central.

## 4. Pruebas EditMode Agregadas
Archivo creado: `Assets/_Projet/Scripts/Core/Editor/ProgresionMisionesFlujoEditModeTests.cs` (`[Category("VDC_L4_12_QA_PROGRESION_MISIONES")]`):
1. `Progression_LevelUp_FiresOnceAndUnlocksRecipes`
2. `LevelUpModal_AnchoredTopRight_AndDoesNotSelfCloseOnOpeningFrame`
3. `Quest_ClaimReward_GoldAndReputation_OnceOnly_AndPersistsOnReload`
4. `PhoneMissions_TabsFilter_AndCityRemainsLocked`
5. `DailyQuests_NewDay_ResetsProgressAndBonusFlag`
6. `RecipeMastery_StarsUpgrade_AndQuestSyncsRetroactively`
7. `QuestHUDTrackerUI_AnchoredTopRight_NoCentralModal`

## 5. Verificación de Compilación (`precompila.py`)
Comando ejecutado: `python Reports/Dispatch/precompila.py`
Resultado:
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (119 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
