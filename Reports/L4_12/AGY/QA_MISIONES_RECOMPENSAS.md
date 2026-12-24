# QA_MISIONES_RECOMPENSAS — Auditoría de Misiones, Cobro y Recompensas

**Fecha:** 2026-12-24  
**Alcance:** Misiones del restaurante, cobro en la app Misiones del teléfono (`PhoneUIController.ShowMissions`), seguimiento en `QuestHUDTrackerUI`, bloqueo de misiones de ciudad, persistencia y limpieza de encargos/pedidos expirados.  
**Restricciones respetadas:** Sin ejecución de Unity; sin cambios en `QuestSO.cs`, `SaveData.cs`, `SaveManager.cs`, arte, escenas, fórmulas de economía ni recompensas; sin comandos `git` destructivos.

---

## 1. Resumen Ejecutivo

La auditoría del código fuente confirma que el sistema de misiones del restaurante, su cobro desde la app Misiones del teléfono y la actualización del tracker HUD cumplen los contratos revisados sin requerir parches en scripts de runtime:

- **Avance por evento correcto y deduplicación por origen:** `QuestManager.ApplyQuestProgress` filtra por `QuestType` y `targetID` (o `targetID` vacío) y deduplica mediante `TryRegisterProgressOrigin(type, originID)` usando `processedProgressOrigins` (`{(int)type}:{originID}`), evitando conteo doble si llegan dos eventos del mismo origen en el mismo frame mientras permite eventos legítimos con distinto origen.
- **Cobro único (idempotente):** `QuestManager.CompleteQuest(ActiveQuest)` marca `q.isCompleted = true` al inicio antes de acreditar recompensas, sincronizar el guardado (`SyncToSave()`) y emitir eventos. `PhoneUIController.CreateMissionItemCard` protege el botón `"Cobrar"` con `claimTriggered`, `claimButton.interactable = false` y `CanClaimMissionInPhone`, además de reconstruir la vista al cerrar y reabrir el teléfono.
- **Oro y reputación exactos:** `QuestManager.CompleteQuest` acredita `rewardCoins` vía `EconomyManager.AddCoins(..., CoinSource.Recompensa)` (sin disparar `EarnCoins`), `rewardXP` vía `EconomyManager.AddExperience`, y `rewardReputation` vía `EconomyManager.ModifyReputation`. El bono diario de racha se calcula en `CalculateDailyStreakBonus` y se acredita una sola vez por día (`dailyBonusClaimedToday`).
- **Persistencia al guardar y recargar:** `SyncToSave()` persiste `quests` (`questID`, `currentProgress`, `isCompleted`, `isAccepted`, campos de comerciante) y `LoadQuests()` / `ReloadQuestsFromSave()` restauran misiones cobradas como `isCompleted = true` y misiones en curso con su `currentProgress`.
- **Bloqueo por nivel y ciudad:** `AreUnlockRequirementsMet`, `GetArcRequiredLevel`, `EvaluateArcOffer` y `SelectDailyQuests` impiden que misiones de nivel superior se activen o sorteen antes de tiempo. Con `CityAccessConfig` bloqueada, `PhoneUIController.IsCityAccessLockedForPhone()` es `true` y `QuestManager.IsCityBoundDailyQuest` queda excluida de `SelectDailyQuests`, `CanClaimMissionInPhone` y `FilterMissionsForTab(..., MissionTab.Diarias)`.
- **Limpieza de diarias expiradas y pedidos entregados:** `QuestManager.EnsureDailyQuests` limpia las diarias del día anterior al cambiar de día (`activeQuests.RemoveAll(...)`) y resetea `dailyBonusClaimedToday`; `PhoneShopService.ClearDeliveredOrders()` limpia los pedidos con estado `PhoneOrderStatus.Entregado` preservando los pendientes (`EnCamino` / `ListoParaRetirar`).

---

## 2. Hallazgos Detallados por Archivo

| Componente | Archivo | Verificación | Estado |
|---|---|---|---|
| Gestor de misiones | [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs) | `ApplyQuestProgress`, `TryRegisterProgressOrigin`, `HandleDishDelivered`, `CompleteQuest`, `AreUnlockRequirementsMet`, `LoadQuests`, `SyncToSave`, `EnsureDailyQuests` | Sin bugs confirmados |
| App Misiones teléfono | [PhoneUIController.Missions.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs) | `ShowMissions`, `CanClaimMissionInPhone`, `FilterMissionsForTab`, `CreateMissionItemCard` (botón `"Cobrar"` y guardia anti doble toque) | Sin bugs confirmados |
| Tracker HUD | [QuestHUDTrackerUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs) | `RefreshDisplay`, `ShowRewardClaimedToast`, `SelectPrimaryActiveQuest`, `OnCardClicked` (solo abre teléfono, no cobra) | Sin bugs confirmados |
| Economía | [EconomyManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Economy/EconomyManager.cs) | `AddCoins` (`CoinSource.Recompensa`), `AddExperience`, `ModifyReputation` | Sin bugs confirmados |
| Pedidos por teléfono | [PhoneShopService.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Phone/PhoneShopService.cs) | `RefreshParcelStates`, `TryClaim`, `ClearDeliveredOrders` | Sin bugs confirmados |

---

## 3. Pruebas EditMode Agregadas

Archivo creado: [MisionesRecompensasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/MisionesRecompensasEditModeTests.cs) (`[Category("QA_MISIONES_RECOMPENSAS")]`).

Convenciones aplicadas:
- `MockSaveManager : SaveManager` en memoria sin tocar disco.
- Limpieza previa de singletons existentes con `DestroyImmediate` antes de invocar `Awake` y `Start` manualmente por reflexión.
- Uso de reflexión sobre campos reales (`_instance`, `active`, `coins`, `reputation`, `currentLevel`, `screenContent`, `allQuests`, `activeQuests`).
- `TearDown` estructurado con `try { ... } finally { ... }`.

Casos cubiertos:
1. `Progress_AdvancesOnlyWithMatchingEvent_AndDeduplicatesSameOriginInSameFrame`
2. `DishDelivery_ExperimentDiscovery_AdvancesOncePerDishInstance`
3. `ClaimInPhoneAndDoubleTapOrReopen_PaysExactGoldAndReputationOnceOnly`
4. `SaveAndReload_PreservesClaimedAndInProgressQuests`
5. `HigherLevelQuests_DoNotAppearBeforeRequiredLevel_AndCityMissionsRemainLocked`
6. `ExpiredDailyQuestsAndDeliveredPhoneOrders_AreCleanedUp`

---

## 4. Validación de Compilación (`precompila.py`)

Resultado de `python Reports/Dispatch/precompila.py` tras la última edición:

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (167 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```

Nota: No se ejecutó el editor de Unity ni la ejecución en vivo del Test Runner (prohibido por instrucciones de la tarea).
