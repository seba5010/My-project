# QA_REPUTACION_PROPINAS — Auditoría de Reputación, Propinas, XP, Reseñas y Textos Flotantes

**Fecha:** 2026-12-24  
**Alcance:** Revisión estática de código, corrección mínima de bugs de flujo confirmados, pruebas EditMode y precompilación Roslyn sin ejecutar Unity.

---

## 1. Resumen de flujo auditado

### 1.1 Pago del plato y propinas (`CustomerController.TryPayForMeal`)
- **Ubicación:** `Assets/_Projet/Scripts/Customers/CustomerController.cs` (`TryPayForMeal`, `TryBeginPayment`, `ReceiveDishFrom`).
- **Pago base:** `orderedDish.sellPrice` (respaldo `15` si `orderedDish == null`), más bono de maestría de monedas (`GetCoinBonusMultiplier`), multiplicadores de Frenesí (`FrenzyManager.GoldMultiplier`) y Milagros (`MiracleManager`), acreditado una sola vez mediante `paymentCommitted` (`TryBeginPayment()`) y `EconomyManager.Instance.RecordServiceIncome(...)`.
- **Propina según satisfacción y arquetipo (`CustomerSO`):**
  - Propina regular: `satisfactionRatio > 0.6f && Random.value < customerData.tipProbability`, usando `ChileEconomyPrices.SuggestedTipPercent / 100f * customerData.tipMultiplier`.
  - Bono grupal opcional: `+2%` (`payAmount * 0.02f`) si `isParty && tip > 0`.
  - Bono comanda manual (`manualOrderBonus`): `+10%`.
  - Bono aderezo artesanal (`DishInstance.appliedDressing` / `IngredientCategory.Aderezo`): `dressingTipBonus` o `+15%`.
  - Bono repostería (`roscas`): `+20%` si `satisfactionRatio > 0.5f`.
  - Propina musical (`MusicTasteTipPolicy.CalculateBonus`): `+5%` (tope `$1.500` CLP) si `satisfactionRatio > 0.50f` y escuchó `>= 8s` de música compatible.
  - Bono de maestría en propina (`GetTipBonusMultiplier`): si `satisfactionRatio > 0.5f`.

### 1.2 Reputación (`EconomyManager`, `CustomerController`, `ReputationMilestones`)
- **Subida:** `CustomerController.TryPayForMeal` suma `customerData.reputationReward` (respaldo `1`) + `masteryRepBonus`, escalado por `MiracleManager` (`"reputation"`), solo tras `TryBeginPayment()`.
- **Bajada por impaciencia:** `CustomerController.WaitEatPayAndLeave` llama `AdvancePatience(Time.deltaTime)`; cuando `currentPatience <= 0`, marca `patienceTimeoutHandled = true` (una sola vez) y descuenta `customerData.reputationPenalty` (respaldo `2`) vía `EconomyManager.ModifyReputation(-repPenalty)`.
- **Plato malo / erróneo:** `CustomerController.ReceiveDishFrom` rechaza platos crudos (`!dish.isCooked`), no seguros (`!dish.IsSafeToServe()`) o de receta distinta (`dish.recipeData.recipeID != orderedDish.recipeID`) devolviendo `false`, sin iniciar comida ni penalizar reputación.
- **Rango de reputación:** `EconomyManager.ModifyReputation`, `LoadFromSaveData` y `RestoreReputationSnapshot` fijan el mínimo en `0` (`Mathf.Max(0, ...)`). No existe tope máximo en `EconomyManager`; `ReputationMilestones.StarsFromReputation` acota las estrellas del restaurante a `[0, 5]` (`ReputationPerStar = 20f`).

### 1.3 XP y subida de nivel (`ProgressionManager`, `LevelUpModalUI`, `RecipeManager`)
- **XP por cliente:** Solo se otorga dentro de `TryPayForMeal` después de `TryBeginPayment()` y `RecordServiceIncome(...)` (`orderedDish.experienceReward + masteryXPBonus` y `customerData.bonusXP`). Clientes que se retiran sin pagar no otorgan XP.
- **Curva y subida:** `ProgressionManager.AddExperience` descuenta `GetExperienceRequiredForLevel(currentLevel)` en bucle hasta `MaxLevel = 50`.
- **Recarga (`HydrateFromSave` / `HandleLoadGame`):** Solo restaura `level`/`experience` y dispara `GameEvents.TriggerExperienceChanged`; no dispara `OnLevelUp`, por lo que no repite la subida de nivel al recargar.

### 1.4 Estrellas de reseña (`ReviewService`)
- `ReviewService.OnCustomerServedHandler`: solo genera reseñas positivas/neutras cuando `satisfied == true` (`rating = Mathf.Clamp(Mathf.RoundToInt(satisfaction * 5f), 1, 5)`), máx 3/día y 10 almacenadas, sin otorgar reputación extra.
- `ReviewService.OnCustomerLeftHandler`: genera reseña negativa de 1★ (15% probabilidad) para clientes que se van sin comer.

### 1.5 Textos flotantes de monedas y reputación (`FloatingTextManager`)
- En `TryPayForMeal`: muestra `ShowGold(totalGold, ...)` y `ShowReputation(repReward, ...)`, además de avisos específicos para bonos (`manualTip`, `dressingTip`, `roscasBonus`, `musicTip`).
- En `WaitEatPayAndLeave` (timeout): muestra `ShowReputation(-repPenalty, ...)` y `ShowWarning("¡Paciencia agotada!", ...)`.

### 1.6 Grupos (`CustomerPartyController`)
- Cada miembro posee su propio `CustomerController`, `orderedDish` y `paymentCommitted`.
- `TryPayForMeal(isParty: true, ...)` se ejecuta una vez por cada comensal que completa `Eating`, sin cobros duplicados al cerrar el restaurante (`RequestClosingExit` respeta `TryBeginPayment()`) ni cobros a miembros que salen sin comer (`DisbandPartyAndLeave`).

---

## 2. Bugs de flujo confirmados y corregidos (cambios mínimos)

1. **Propina pagada a clientes insatisfechos y división por cero en `CustomerController.TryPayForMeal` (`Assets/_Projet/Scripts/Customers/CustomerController.cs`):**
   - `satisfactionRatio` se calculaba como `currentPatience / maxPatience` sin proteger `maxPatience <= 0f` (riesgo de `NaN`/`Infinity`). Se corrigió a `maxPatience > 0f ? Mathf.Clamp01(currentPatience / maxPatience) : 0f;`.
   - `manualOrderBonus` y `dishForBonus.appliedDressing != null` otorgaban propina aunque `satisfactionRatio <= 0.5f` (cliente insatisfecho), a diferencia del resto de propinas (`> 0.5f` o `> 0.6f`). Se agregó la guarda `satisfactionRatio > 0.5f` en ambos bloques sin alterar porcentajes ni fórmulas.

2. **Subida de nivel saltaba niveles intermedios en `ProgressionManager.AddExperience` (`Assets/_Projet/Scripts/Progression/ProgressionManager.cs`):**
   - Cuando una ganancia de XP avanzaba más de 1 nivel (ej. nivel 1 → 3), `OnLevelUp()` solo emitía `GameEvents.TriggerLevelUp(currentLevel)` para el nivel final (`3`), saltando el evento para el nivel `2` y haciendo perder su bonificación de monedas en `LevelUpModalUI.HandleLevelUp`.
   - Se corrigió para emitir `OnLevelUp(level)` secuencialmente desde `startLevel + 1` hasta `currentLevel`.

3. **Reseña negativa de 1★ a clientes que sí comieron al salir (`Assets/_Projet/Scripts/Restaurant/ReviewService.cs`):**
   - `CustomerController.FinishDeparture()` emite `GameEvents.TriggerCustomerLeft(this)` para todos los clientes al salir, incluidos los satisfechos que ya comieron y pagaron.
   - `ReviewService.OnCustomerLeftHandler` no verificaba `customer.HadEatenMeal`, pudiendo generar una reseña negativa *"Esperé demasiado y me tuve que ir"* para un cliente atendido. Se agregó `if (customer.HadEatenMeal) return;`.

---

## 3. Observaciones de diseño/fórmulas (sin modificar)

- `EconomyManager.ModifyReputation` no tiene cota superior (`MaxReputation`), a diferencia de `ReputationMilestones.StarsFromReputation` que sí acota a 5 estrellas (`100` de reputación). No se modificó por regla de alcance.
- `CustomerController.TryPayForMeal` muestra textos flotantes individuales para `manualTip`, `dressingTip`, `roscasBonus` y `musicTip` además de `ShowGold(totalGold)` (que ya incluye esos montos); no afecta la contabilidad, solo es redundancia visual informativa.

---

## 4. Pruebas EditMode agregadas

Archivo creado: `Assets/_Projet/Scripts/Core/Editor/ReputacionPropinasEditModeTests.cs` (sin `DontDestroyOnLoad`, usando `MockSaveManager` en memoria y reflexión `Public | NonPublic | Instance`):
- `TryPayForMeal_DissatisfiedCustomer_PaysBaseDishButNoTips`
- `TryPayForMeal_SatisfiedCustomer_PaysOnceAndGrantsRepAndXP`
- `TryPayForMeal_ZeroMaxPatience_DoesNotProduceNaNOrPayTip`
- `AdvancePatience_TimeoutTriggersOnce_AndReputationClampsAtZero`
- `ProgressionManager_MultiLevelJump_FiresEveryIntermediateLevelAndDoesNotRepeatOnReload`
- `CustomerPartyController_EachMemberPaysOnceForOwnDish`
- `ReviewService_CustomerWhoAte_DoesNotGenerateNegativeReviewOnLeave`

---

## 5. Verificación de compilación (`python Reports/Dispatch/precompila.py`)

Resultado observado tras los cambios finales (código de salida `0`):
- `Assembly-CSharp`: `0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (144 archivos nuevos)`
- `Jugador-PC`: `0 errores (7 archivos nuevos)`
- `Jugador-Android`: `0 errores (7 archivos nuevos)`
