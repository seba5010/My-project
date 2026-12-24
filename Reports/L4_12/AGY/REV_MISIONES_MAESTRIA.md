 # REV MISIONES MAESTRIA — Informe de revisión cruzada SOLO LECTURA

**Objetivo:** Revisión cruzada SOLO LECTURA de cambios de otro agente en misiones y maestría. No se modifica ningún archivo de código/asset. Este informe es el único archivo escrito.
**Directorio de trabajo:** `D:\escritorio\juego creado\My project`
**Ruta del reporte:** `Reports/L4_12/AGY/REV_MISIONES_MAESTRIA.md`
**Rutas canónicas:** solo `Assets/_Projet/`. No tocar `_Drop_Archive` ni `.gravitas\sessions\`.
**No ejecutar Unity. No git.**

---

## Resumen ejecutivo

Se revisaron 6 cambios reportados de otro agente sobre los sistemas de misiones y maestría. De ellos:
- **4 cambios REALES** verificados en código fuente (#1, #4, #5, #6).
- **1 cambio DESCARTADO** (afirmación no implementada: el código no hace lo que se reporta, #2).
- **1 cambio PARCIAL** (#3: `SelectDailyQuests` sí filtra acceso a ciudad/huerto, pero no filtra "recetas ocultas" ni "sin estación"; `EvaluateArcOffer` no tiene ninguno de esos filtros).
- **2 hallazgos pendientes / observaciones propias** no atribuibles como cambios del otro agente, documentados a continuación para trazabilidad.

Ningún archivo de código fuente fue modificado.

---

## Tabla de verificación de cambios del otro agente

| # | Cambio reportado | Archivo:línea | Método exacto | Estado | Razón |
|---|------------------|---------------|---------------|--------|-------|
| 1 | Bloqueo ciudad cerrada para `UnlockMerchantRecipe` e `ImproveMerchantRelationship` | `Assets/_Projet/Scripts/Managers/QuestManager.cs:807–811` | `AreUnlockRequirementsMet(QuestSO quest, int playerLevel)` | **Real** | Cuando `!CityAccessConfig.IsCityAccessAllowed(out _)`, los tipos `QuestType.UnlockMerchantRecipe` y `QuestType.ImproveMerchantRelationship` retornan `false` (líneas 807–811). Coincide con el cambio reportado. |
| 2 | `GetQuestRecipe` soporta `ServeCustomers`, `MasterRecipe`, `ReachRecipeStars` | `Assets/_Projet/Scripts/Managers/QuestManager.cs:522–537` | `GetQuestRecipe(QuestSO quest)` | **Descartado** | El `switch` solo procesa `QuestType.CookDishes` y `QuestType.DescubrirRecetaExperimentando`; `default` retorna `null`. `ServeCustomers`, `MasterRecipe` y `ReachRecipeStars` caen en `default` y devuelven `null`. No hay soporte para esos tipos. La afirmación del cambio no se cumple. |
| 3 | Filtro recetas ocultas / sin estación en `EvaluateArcOffer` y `SelectDailyQuests` | `Assets/_Projet/Scripts/Managers/QuestManager.cs:581 / 1749` | `EvaluateArcOffer` / `SelectDailyQuests` | **Parcial** | `SelectDailyQuests` (línea 1764–1765) filtra diarias de cosecha si no hay huerto (`IsHarvestDailyQuest`) y diarias de ciudad si no hay acceso (`IsCityBoundDailyQuest`), pero no filtra "recetas ocultas" ni "sin estación" por nombre. `EvaluateArcOffer` (línea 581–639) no filtra recetas ocultas ni sin estación: solo valida tutorial, misión nula, ya aceptada, orden de arco, prerequisitos, nivel requerido y actitud. No existe filtro de recetas ocultas/sin estación en ese método. |
| 4 | `targetID` de receta en progreso al servir al cliente | `Assets/_Projet/Scripts/Customers/CustomerController.cs:2238` | `...` (envío de `GameEvents.TriggerQuestProgressMade`) | **Real** | Línea 2238: `GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, servedRecipeID, 1, $"customer:{CustomerSessionId}")` donde `servedRecipeID` proviene de `orderedDish`. El targetID de receta se envía en el progreso de `ServeCustomers`. |
| 5 | Suscripción `PhoneUIController` a `OnQuestsChanged` para `RefreshBadge` | `Assets/_Projet/Scripts/UI/PhoneUIController.cs:297, 312` | `OnEnable` / `OnDisable` / `HandleQuestsChanged` | **Real** | Línea 297 suscribe `OnQuestsChanged` en `OnEnable`; línea 312 la desuscribe en `OnDisable`. `HandleQuestsChanged` (línea 317) llama `RefreshBadge()`. Bien quitada en `OnDisable`. |
| 6 | Refresco `RecipeMasteryUI` tras cocinar (`HandleDishReady`) | `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:120–123` | `HandleDishReady` | **Real** | `HandleDishReady` llama `RefreshUI()` si `IsOpen`. `Awake` suscribe y `OnDestroy` desuscribe. |

---

## Hallazgos pendientes (observaciones propias, no cambios del otro agente)

### PF-1 — Posible fuga de suscripciones en `RecipeMasteryUI.OnDisable`
**Archivo:** `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:86–89`
**Método:** `OnDisable`
**Hallazgo:** `OnDisable` solo ejecuta `SetBackdropActive(false)` y **no** llama `UnsubscribeEvents()`. Si el GameObject se desactiva sin destruirse, las 5 suscripciones a `GameEvents` (líneas 91–98) permanecen activas, lo que puede provocar llamadas a `RefreshUI()` sobre un objeto inactivo y retener referencias. `UnsubscribeEvents()` solo se invoca desde `OnDestroy` (línea 80). No se confirma si `OnDestroy` siempre se ejecuta tras una desactivación.
**Recomendación:** revisar si se debe llamar `UnsubscribeEvents()` también en `OnDisable`, o garantizar que el objeto siempre se destruye en lugar de desactivarse. **(Solo lectura: no se modifica.)**

### PF-2 — `SelectDailyQuests` retorna lista vacía sin fallback cuando `eligible.Count == 0`
**Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs:1770`
**Método:** `SelectDailyQuests`
**Hallazgo:** Si no hay misiones diarias elegibles (por nivel, expansión de huerto, acceso a ciudad o IDs ya vistas), el método retorna `result` vacío (línea 1770) sin fallback. Esto puede dejar al jugador sin diarias disponibles ese día.
**Recomendación:** evaluar si se necesita un pool de respaldo o mensaje al jugador. **(Solo lectura: no se modifica.)**

---

## Detalle por archivo revisado

### `Assets/_Projet/Scripts/Managers/QuestManager.cs`

**Líneas 515–537 — `GetArcRequiredLevel` / `GetQuestRecipe` (cambio #2, DESCARTADO).**
`GetArcRequiredLevel` (515) toma `Mathf.Max(1, quest.requiredLevel)` y lo eleva con `target.unlockLevel` si `GetQuestRecipe(quest)` no es null. `GetQuestRecipe` (522) solo acepta `CookDishes` y `DescubrirRecetaExperimentando`; para cualquier otro tipo (`ServeCustomers`, `MasterRecipe`, `ReachRecipeStars`, etc.) retorna `null`. Por tanto, no se impone `unlockLevel` de receta para esos tipos. La afirmación de que `GetQuestRecipe` soporta `ServeCustomers`/`MasterRecipe`/`ReachRecipeStars` no se cumple en el código leído.

**Líneas 799–821 — `AreUnlockRequirementsMet` (cambio #1, REAL).**
Al inicio (807–811), si `!CityAccessConfig.IsCityAccessAllowed(out _)` y el tipo es `UnlockMerchantRecipe` o `ImproveMerchantRelationship`, retorna `false`. Esto impide que esas misiones aparezcan disponibles cuando la ciudad está cerrada. Coincide exactamente con el cambio reportado.

**Líneas 581–639 — `EvaluateArcOffer` (cambio #3, parcial).**
Valida: `TutorialBlocksOffers()`, quest nulo, ya aceptada/completada, orden de arco previo, `HasCompletedPrerequisites`, `GetArcRequiredLevel` vs nivel del jugador, y actitud requerida. No hay filtro de recetas ocultas (`hiddenInV1`) ni de "sin estación". El filtro de recetas ocultas existe en `ResolveVisibleRecipeReward` (líneas 1549–1575) para recompensas, no en la evaluación de ofertas de arco.

**Líneas 1749–1789 — `SelectDailyQuests` (cambio #3, parcial; PF-2).**
Filtra por `QuestCategory.Diaria`, `GetArcRequiredLevel`, `IsHarvestDailyQuest` (si no hay huerto, línea 1764), `IsCityBoundDailyQuest` (si no hay acceso ciudad, línea 1765) y IDs ya vistas. Si `eligible.Count == 0` retorna lista vacía (línea 1770) sin fallback. `IsCityBoundDailyQuest` (líneas 1950–1964) clasifica como ciudad-bloqueada a `StartMerchantMission`, `CompleteMerchantMission`, `UnlockMerchantRecipe`, `ImproveMerchantRelationship` solo dentro de categoría Diaria.

**Líneas 1252–1409 — `IsReadyToClaim` / `ApplyQuestProgress`.**
Progreso de misiones sin doble cobro: una misión se marca `isCompleted = true` solo en `CompleteQuest` (línea 1423), y el cobro de recompensa (monedas, XP, reputación, receta desbloqueada) se ejecuta una vez en `CompleteQuest` (líneas 1486–1502) antes de `SyncToSave()` (1513) y `RaiseQuestRewardClaimed` (1518). `IsReadyToClaim` retorna false si `q.isCompleted` (línea 1248). No se evidencia doble cobro de recompensas en las rutas leídas.

**Líneas 178–233 — suscripciones de eventos en QuestManager.**
Suscripciones en `Start` (188–197) y desuscripciones en `OnDestroy` (227–231). Coherente: cada `-=` tiene su `+=` correspondiente.

### `Assets/_Projet/Scripts/Customers/CustomerController.cs`

**Línea 2238 — cambio #4, REAL.**
`GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, servedRecipeID, 1, $"customer:{CustomerSessionId}")` con `servedRecipeID` proveniente de `orderedDish`. El `targetID` de la receta servida viaja en el progreso de `ServeCustomers`.

**Líneas 3203–3216 — `OnEnable` / `OnDisable`.**
Suscriben/desuscriben `WorkerManager.OnWorkersChanged` y gestionan `_activeBubbleCustomers`. No hay suscripciones a `GameEvents` pendientes en este archivo relacionadas con misiones.

### `Assets/_Projet/Scripts/UI/PhoneUIController.cs`

**Líneas 297, 312 — cambio #5, REAL.**
`OnQuestsChanged` se suscribe en `OnEnable` (297) y se desuscribe en `OnDisable` (312). `HandleQuestsChanged` (317) invoca `RefreshBadge()`. No queda fuga de suscripción.

### `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`

**Líneas 77–133 — cambio #6, REAL.**
`Awake` (77) llama `SubscribeEvents()`; `OnDestroy` (80) llama `UnsubscribeEvents()`. `HandleDishReady` (120–123) llama `RefreshUI()` si `IsOpen`. Los 5 eventos de `GameEvents` se suscriben (91–98) y desuscriben (101–108) correctamente en `Awake`/`OnDestroy`.

**Líneas 86–89 — PF-1 (pendiente).**
`OnDisable` solo hace `SetBackdropActive(false)` y no llama `UnsubscribeEvents()`. Posible fuga de suscripciones si el objeto se desactiva sin destruirse.

---

## Conclusión

De los 6 cambios reportados por el otro agente, 3 se confirman como reales en el código fuente (#1, #4, #5, #6 = en realidad 4 reales; el #2 está descartado y el #3 es parcial). Se detallan dos observaciones propias (PF-1, PF-2) que no constituyen cambios del otro agente pero son relevantes para la calidad de misiones y maestría.

**Estado final:** revisión completada en modo SOLO LECTURA. Ningún archivo de código o asset fue modificado. El único artifacto generado es este informe.

---

*Informe generado por el agente de revisión cruzada (solo lectura).*
