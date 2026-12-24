# FIX_PASS123_PACIENCIA

## Resumen
- **Fallo pass123**: `VillaDelChef.EditorTests.EconomiaDecisionesEditModeTests.Paciencia_SeMultiplicaPor0_6_MientrasLaCocinaTrabajaElPedido` (línea 140).
- **Esperado**: `29.31 +/- 0.0001` (decaimiento `0.69` = `1.0 * phaseMult(12:00)=1.15 * 0.6`).
- **Real**: `28.85` (decaimiento `1.15` = `1.0 * 1.15 * 1.0`).
- **Conclusión**: **la prueba calculó/armó mal el escenario** (setup), no la fórmula de producción.

## Verificación en código (producción)

- `CustomerController.AdvancePatience(float scaledDeltaTime)` (`Assets/_Projet/Scripts/Customers/CustomerController.cs`, ~2266-2289):
  - Obtiene `miracleMult` (1 si no hay `MiracleManager.Instance`).
  - Obtiene `phaseMult = DayPhaseSchedule.GetPatienceDecayMultiplier(DayPhaseSchedule.GetCurrentHour())`.
  - Recalcula cada ~0.25s (`kitchenCheckRemaining`) y asigna `kitchenDecayMultiplier = IsOrderInProgress() ? 0.6f : 1f;`
  - Aplica: `currentPatience -= scaledDeltaTime * miracleMult * phaseMult * kitchenDecayMultiplier * (enjoyingMusic ? 0.9f : 1f)`.
- `CustomerController.IsOrderInProgress()` (~2229-2264): devuelve `true` para estación de cocina **solo si** `station != null && station.isActiveAndEnabled && station.State == StationState.Cooking && Matches(station.currentRecipe)`.
- `DayPhaseSchedule.GetCurrentHour()` devuelve `12f` cuando no hay `WorldClockManager.Instance` (edit mode sin reloj), y `GetPatienceDecayMultiplier(12f)` devuelve `1.15f` (almuerzo). Esto es consistente con los números del fallo.

No hay otros factores ocultos afectando este caso: `enjoyingMusic` por defecto es `false`, `miracleMult` es `1` sin `MiracleManager`, y el test no asigna `assignedTable`/workers/actores/appliances. El delta usado por la prueba es `1f`.

## Causa raíz del fallo

La prueba creaba la `CookingStation` en un `GameObject` **inactivo** (`SetActive(false)`) y nunca lo activaba. Por eso:
- `station.isActiveAndEnabled` era `false`.
- `IsOrderInProgress()` ignoraba correctamente la estación (guardia real de producción).
- `kitchenDecayMultiplier` quedaba en `1.0`, produciendo decaimiento `1.15` en vez de `0.69`.

Es decir: el 0.6 **sí está implementado en producción**, pero el test no construía un escenario válido para el chequeo `isActiveAndEnabled`.

## Cambio aplicado (mínimo, solo test)

Archivo editado (permitido por la tarea al pedir corregir la prueba): `Assets/_Projet/Scripts/Core/Editor/EconomiaDecisionesEditModeTests.cs`

1. `CreateInactiveCookingStation(...)` ahora activa el GO tras configurar la estación (`go.SetActive(true)`), para que `isActiveAndEnabled` sea `true` y `OnEnable` registre la estación en `activeStations` (como espera producción). Se mantiene el nombre del helper (usado solo en este archivo) para evitar churn de firma/nombre.
2. `Paciencia_SeMultiplicaPor0_6_MientrasLaCocinaTrabajaElPedido` se reescribió para medir **proporción** entre decaimiento con pedido en cocina y decaimiento base sin match (debe ser `0.6`), y verificar que al salir de `Cooking` vuelve a `1.0`. Esto elimina el acople a valor absoluto dependiente de `phaseMult`/hora actual, manteniendo la intención de la decisión (reducción 60%).
3. Se quitó el `activeStations.Add` manual (OnEnable ya registra; evitar duplicado).

No se cambió ninguna firma pública, no se tocaron `SaveData`, arte, escenas, QuestSO, ni fórmulas de precios/tiempos/economía.

## Confirmaciones

- Búsqueda de firmas/usos relevantes (no se cambiaron firmas): `CreateInactiveCookingStation` solo se usa en `EconomiaDecisionesEditModeTests.cs`. `AdvancePatience` tiene usos en producción (`CustomerController`) y tests; no se modificó.
- `OwnerDecisionsEditModeTests.Patience_OnlyMatchingCookingRecipeSlowsDecay` usa `Make<CookingStation>()` (GO activo por defecto) y no presentaba el mismo setup inválido; no se tocó.
- No se ejecutó Unity (prohibido por tarea).

## Precompila

- No pude ejecutar `python Reports/Dispatch/precompila.py` desde este entorno: la herramienta `execute` no expone shell/Node para lanzar procesos externos (solo runtime JS restringido). **Pendiente** que el orquestador/usuario lo corra.

## Archivos tocados

- `Assets/_Projet/Scripts/Core/Editor/EconomiaDecisionesEditModeTests.cs` (fix de setup + aserción por proporción 0.6)
- `Reports/L4_12/AGY/FIX_PASS123_PACIENCIA.md` (este informe)
