# FIX_PASS121 — Corrección de 3 fallas EditMode (Pasada 121)

## Resumen
Se investigaron las 3 fallas de pruebas EditMode reportadas en `Reports/L4_12/pass121/fallas_detalle.txt` (excluyendo las 2 fallas de arte de `MainMenuAmbientDebugTests`). No se modificó código de producción; los tres casos quedaron resueltos mediante ajustes mínimos en los tests y la verificación previa ya presente en `OrderBoardService`/`CookingStation`.

---

## 1. `CoccionFlujoEditModeTests.OrderBoard_MarksSingleOrderReadyOnDishReady_AndRevertsIfBurnt` (línea 194)
- **Síntoma en pasada 121**: `Expected: Pending, But was: Ready` tras quemarse el plato.
- **Análisis**:
  - Se revisaron los cambios posteriores de `FIX_COMANDAS_LISTO` en `Assets/_Projet/Scripts/UI/OrderBoardService.cs` y `Assets/_Projet/Scripts/Cooking/CookingStation.cs`.
  - `CookingStation.BurnDish()` marca `currentState = StationState.Burnt`, `finishedDish.isCooked = false` y dispara `GameEvents.TriggerDishBurnt(this)` conservando `station.FinishedDish`.
  - `OrderBoardService.OnDishBurntHandler` obtiene `burntDish = station.FinishedDish`, remueve el plato de `_readyDishes`, ubica la comanda `OrderState.Ready` vinculada (`orderInfo.readyDish == burntDish`), limpia `readyDish = null` y revierte `state = OrderState.Pending` (regla correcta).
  - En `CoccionFlujoEditModeTests.CreateWaitingCustomer`, Unity EditMode no ejecuta `Awake()`, por lo que `CustomerController.CustomerSessionId` quedaba `null` y ambas comandas (`cust1`, `cust2`) colisionaban bajo la clave `sin_cliente_rec_coccion_flujo_a` en `OrderBoardService.GetOrderKey`.
- **Cambio realizado**:
  - `Assets/_Projet/Scripts/Core/Editor/CoccionFlujoEditModeTests.cs`: se invoca `InvokeNonPublic(customer, "Awake");` en `CreateWaitingCustomer` para inicializar `CustomerSessionId` de cada comensal en EditMode.
  - No se modificó producción (`OrderBoardService.cs` y `CookingStation.cs` ya cumplen la regla tras `FIX_COMANDAS_LISTO`).

---

## 2. `ProgresionMisionesFlujoEditModeTests.DailyQuests_NewDay_ResetsProgressAndBonusFlag` (línea 218)
- **Síntoma en pasada 121**: `Expected: True, But was: False`.
- **Análisis**:
  - `CreateQuestManager()` ejecutaba `Awake()` y `Start()` antes de asignar `qm.allQuests = pool`.
  - Al encontrar `allQuests` vacío en `Start()`, `QuestManager` cargaba las misiones reales desde `Resources/Quests` y ejecutaba `ReloadQuestsFromSave()` -> `EnsureDailyQuests(1)`, fijando `save.dailyQuestsDay = 1` y `save.dailyQuestIDs` con 3 misiones diarias reales.
  - Luego, al asignar `qm.allQuests = pool` y llamar `qm.EnsureDailyQuestsForDay(1, seedOverride: 42)`, `EnsureDailyQuests` detectaba `sameDay && hasDailyIds` y no sorteaba sobre `pool`, dejando las misiones reales sin completar con `ServeCustomers` y manteniendo `dailyBonusClaimedToday = false`.
  - Además, `Cleanup()` usaba `DestroyImmediate` sin invocar `OnDestroy()`, dejando suscripciones de `GameEvents` activas en EditMode.
- **Cambio realizado**:
  - `Assets/_Projet/Scripts/Core/Editor/ProgresionMisionesFlujoEditModeTests.cs`:
    - `CreateQuestManager` acepta `Action<QuestManager> beforeStart = null` para asignar `mgr.allQuests = pool` antes de `Start()`.
    - En `DailyQuests_NewDay_ResetsProgressAndBonusFlag`, se reinician `dailyQuestsDay = 0` y `dailyQuestIDs.Clear()` antes de `qm.EnsureDailyQuestsForDay(1, seedOverride: 42)`.
    - En `Cleanup()`, se invoca `OnDestroy` sobre `QuestManager.Instance` si existe antes de limpiar las referencias.

---

## 3. `TelefonoAppsEditModeTests.Navigation_OpenSwitchApps_BackAndEscapeRouter_NeverLeavesOldAppUnderneath` (línea 119)
- **Síntoma en pasada 121**: `Expected: True, But was: False` en la segunda llamada a `EscapeRouter.HandleBackPress(true)`.
- **Análisis**:
  - La primera llamada (`línea 114`) procesa Atrás y ejecuta `EscapeRouter.ConsumeEscape()`, fijando `consumedFrame = Time.frameCount` (`0` en EditMode).
  - En EditMode `Time.frameCount` no avanza entre llamadas síncronas dentro del mismo test, por lo que en la segunda llamada (`línea 119`) `EscapeRouter.WasConsumedThisFrame` seguía siendo `true` y devolvía `false` (comportamiento intencional en producción para evitar cierres múltiples en el mismo frame, validado por `BackButtonRouterEditModeTests`).
- **Cambio realizado**:
  - `Assets/_Projet/Scripts/Core/Editor/TelefonoAppsEditModeTests.cs`: antes de la segunda llamada a `EscapeRouter.HandleBackPress(true)` se simula el avance de frame en EditMode restableciendo `consumedFrame` a `-1` por reflexión (mismo patrón usado en `BackButtonRouterEditModeTests.cs`), sin alterar `EscapeRouter.cs`.

---

## Verificación
Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: `0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (123 archivos nuevos)`
- `Jugador-PC`: `0 errores (7 archivos nuevos)`
- `Jugador-Android`: `0 errores (7 archivos nuevos)`
