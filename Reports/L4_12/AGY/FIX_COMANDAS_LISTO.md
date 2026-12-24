# FIX_COMANDAS_LISTO

**Fecha:** 2026-12-24  
**Alcance (único):** `Assets/_Projet/Scripts/UI/OrderBoardService.cs` + `Assets/_Projet/Scripts/Core/Editor/FixComandasListoEditModeTests.cs` (nuevo)  
**No tocado:** tienda del teléfono / `PhoneShopService`, arte, escenas, `SaveData`, fórmulas de precios/tiempos, QuestSO original. Sin git commit/push/reset/checkout/clean/stash/add.

## Hallazgos aplicados (según `Reports/L4_12/AGY/REV_COMANDAS_LISTO.md`)

### H4 (Alta) — Plato quemado tras `Ready` no revertía si no estaba en `_readyDishes`
- `ActiveOrderInfo` ahora guarda la referencia runtime `[System.NonSerialized] public DishInstance readyDish` al plato que habilitó la comanda (`OnDishReadyHandler` la asigna al marcar `Ready`).
- `OnDishBurntHandler` **ya no retorna temprano** solo por `!_readyDishes.Remove(burntDish)`. Primero quita el plato del set (si estaba), luego busca la comanda `Ready` **vinculada** (`readyDish == burntDish`) y la revierte a `Pending` aunque el plato no estuviera en `_readyDishes`.
- Fallback legacy conservado solo si el plato sí estaba rastreado pero no había vínculo explícito (datos antiguos en memoria): revierte la primera comanda `Ready` de la misma receta con ticket válido, limpiando su `readyDish`.
- Al revertir se limpia `readyDish` y se remueve del set, evitando inconsistencia.

### H6 (Media) — `_readyDishes` crecía sin limpieza en jornadas largas
- `OnCustomerServedHandler`: al pasar a `Delivered`/`Cancelled` elimina `readyDish` del set y limpia la referencia.
- `OnCustomerLeftHandler`: al cancelar/remover la orden por salida elimina `readyDish` del set y limpia la referencia.
- `PurgeStaleOrders()`: al purgar órdenes huérfanas elimina su `readyDish` del set; además reconcilia órdenes `Ready` con plato faltante/reservado/inseguro (revierte a `Pending`) y limpia referencias de órdenes finalizadas; mantiene la limpieza de platos destruidos (`RemoveWhere(d => d == null)`). Sigue retornando la cantidad de órdenes huérfanas removidas y notifica si hubo cambios.
- `ClearAllOrders()` y `Shutdown()` ya limpiaban el set (sin cambios).

### H3 (Media) — Plato reservado por el ayudante no siempre considerado
- `GetActiveOrders()` (bajo lock, sin notificación para evitar loop UI) reconcilia: si una orden está `Ready` pero su `readyDish` es `null`, está reservado (`isReserved`) o ya no es seguro/cocinado (`!isCooked || !IsSafeToServe()`), revierte la orden a `Pending`, quita el plato del set y limpia la referencia antes de proyectar. Esto cubre el caso de reserva posterior por el ayudante (`KitchenActor`/`DeliveryCounter` ponen `isReserved = true`).
- `PurgeStaleOrders()` aplica la misma reconciliación (para limpieza en cambio de escena/llamadas explícitas).
- `OnDishReadyHandler` ya bloqueaba platos reservados al momento de marcar listo (`!dish.isReserved`); se mantuvo.

## Pruebas EditMode agregadas
Archivo: `Assets/_Projet/Scripts/Core/Editor/FixComandasListoEditModeTests.cs` (`Category("FIX_COMANDAS_LISTO")`)

1. `H4_BurntAfterReady_RevertsLinkedOrderEvenWhenDishMissingFromReadySet`  
   - Marca una comanda como `Ready` por flujo normal (`OnDishReady`).
   - Remueve el plato de `_readyDishes` por reflexión (desincronización) manteniendo la orden `Ready` vinculada.
   - Dispara `OnDishBurnt` y verifica que la comanda vuelve a `Pending` y el set no retiene el plato.
2. `H6_DeliveredOrder_RemovesDishFromReadySet`  
   - Marca listo, verifica que el plato está en `_readyDishes`, sirve al cliente (`OnCustomerServed` satisfecho) y verifica que el set queda vacío/sin el plato.
3. `H3_HelperReservedReadyDish_RevertsOrderToPending`  
   - Marca listo, luego simula reserva del ayudante (`dish.isReserved = true`), llama `GetActiveOrders()` y verifica que la comanda vuelve a `Pending` y el plato sale de `_readyDishes`.

Usings incluidos en la prueba: `System.Collections.Generic`, `System.Linq`, `System.Reflection`, `NUnit.Framework`, `UnityEngine`, `VillaDelChef.Cooking`, `VillaDelChef.Core`, `VillaDelChef.Customers`, `VillaDelChef.Restaurant`, `VillaDelChef.ScriptableObjects`, `VillaDelChef.UI`.

## Compatibilidad / firmas
- No se cambiaron firmas públicas existentes de `OrderBoardService` (métodos/eventos). Búsqueda de usos en `Assets/_Projet/Scripts/Core/Editor/` realizada antes de editar (`OrderBoardService`/handlers/_readyDishes); las pruebas existentes siguen compatibles (el test `CoccionFlujoEditModeTests.OrderBoard_MarksSingleOrderReadyOnDishReady_AndRevertsIfBurnt` sigue válido porque el flujo Ready->Burn mantiene el vínculo y la reversión).
- Cambio de datos interno aditivo: `ActiveOrderInfo.readyDish` (`[NonSerialized]`).

## Verificación
- **`python Reports/Dispatch/precompila.py`**: **NO ejecutado** en este entorno (no hay herramienta de shell disponible en la sesión; el subagente tampoco pudo ejecutar comandos). Pendiente que Claude lo corra.
- Revisión estática: compilación mental de tipos/namespaces/campos usados (`DishInstance.isReserved/isCooked/IsSafeToServe/Setup`, `CookingStation.currentRecipe/FinishedDish` + campo privado `finishedDish`, `GameEvents.TriggerDishReady/TriggerDishBurnt/TriggerCustomerServed`, `OrderBoardService` API existente).

## Riesgos / notas
- `GetActiveOrders()` ahora muta estado interno solo para reconciliar Ready inconsistente (self-healing); no dispara `OnOrdersChanged` desde ahí para evitar reentrancia UI (`Refresh -> GetActiveOrders`).
- No se agregó suscripción a un evento de reserva (no existe); la reconciliación cubre el caso dentro de `OrderBoardService` sin tocar `KitchenActor`/`DeliveryCounter`.
- Pendiente externo: correr precompila (4 configs) y ejecutar/confirmar las pruebas EditMode en Unity/CI por parte de Claude.
