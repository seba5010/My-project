# REV_CRUZADO_DEDUPE

## Alcance
- Revisión cruzada SOLO en código (sin modificar Assets). No se ejecutó Unity.
- Archivos revisados:
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs`
  - `Assets/_Projet/Scripts/Core/GameEvents.cs`
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs`
  - `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
  - `Assets/_Projet/Scripts/Farming/CropPlot.cs`
  - `Assets/_Projet/Scripts/Crafting/CraftingStation.cs`
  - `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` (emisor relacionado)
  - `Assets/_Projet/Scripts/Building/BuildManager.cs` (emisores BuyFurniture)
  - Referencia: `Reports/L4_12/AGY/FIX_DEDUPE_MISIONES.md`

## Resultado
- **No se detectaron bugs confirmados de doble conteo** en los 4 emisores con origen revisados (cliente/cocción/cosecha/crafting) ni en la regeneración de `CustomerSessionId` al reutilizar pool.
- **Sí hay riesgos/revestimientos a vigilar**: el nuevo esquema no deduplica eventos sin `originID` (antes el guard por frame los enmascaraba parcialmente) y la caché de orígenes es acotada (sin fuga), pero con evicción FIFO global.

## Hallazgos

### 1) Reutilización de clientes del pool / `CustomerSessionId` — OK
**Evidencia**
- `CustomerController.CustomerSessionId` es `public string CustomerSessionId { get; private set; }` (línea 101).
- `OnSpawnFromPool()` asigna un GUID nuevo: `CustomerSessionId = System.Guid.NewGuid().ToString("N");` (líneas 1196-1206). También limpia estado de pago/orden (`paymentCommitted=false`, `orderEventPublished=false`, etc.) y termina diálogo previo con el sessionId anterior (1205).
- `EnsureCustomerSessionId()` solo crea GUID si está nulo/vacío (2234-2237). No hay otras asignaciones al campo (búsqueda de `CustomerSessionId =` solo da esas 2).
- El progreso de misión se emite al pagar con origen estable de la visita: `GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1, $"customer:{CustomerSessionId}");` (2098-2100).
- `TryBeginPayment()` evita doble pago por la misma visita (`paymentCommitted` guard, 2220-2225); el pago se hace una vez en el flujo de cobro.

**Conclusión**: un cliente reutilizado del pool recibe un `CustomerSessionId` nuevo en spawn, por lo que no colisiona con el origen de su visita anterior. No se ve repetición de origen entre visitas pooled.

**Riesgo residual (bajo, no confirmado)**: si algún flujo externo llamara el cobro/progreso sin pasar por `TryBeginPayment()`/rutina normal, el guard sería solo el origen; pero el código actual sí pasa por `TryBeginPayment()`.

### 2) Conjunto de orígenes vistos / fuga de memoria — NO HAY CRECIMIENTO SIN LÍMITE
**Evidencia**
- `QuestManager` define caché acotada:
  - `MaxTrackedProgressOrigins = 1024` (117)
  - `HashSet<string> processedProgressOrigins` (118)
  - `Queue<string> processedProgressOriginOrder` (119)
- `TryRegisterProgressOrigin` (1319-1336):
  - Clave `"{(int)type}:{originID}"`.
  - Si ya existe, retorna `false` (dedupe).
  - Si es nueva, la agrega a HashSet + cola y mientras `Count > 1024` hace `Dequeue()` y `Remove()` del más antiguo.

**Conclusión**: no hay fuga sin límite; la memoria queda acotada a ~1024 claves (+ estructuras). 

**Riesgo residual (semántico, bajo/medio según duración)**: la evicción es FIFO global entre todos los tipos/orígenes. En una partida muy larga, al superar 1024 orígenes únicos, un origen antiguo podría volver a aceptarse si se reemitiera. Con los orígenes actuales (GUID por sesión de cliente, `GetEntityId()` de `DishInstance` por plato, secuencia por parcela/estación de crafting) es improbable en juego normal; aun así, no es "memoria infinita" sino "dedupe con ventana deslizante de 1024".

### 3) Eventos sin origen que ahora pueden contar doble — RIESGO REAL (sin origen = sin dedupe)
**Evidencia clave del nuevo comportamiento**
- `GameEvents.TriggerQuestProgressMade(type,target,amount)` delega a overload con `originID=null` (159-166).
- `QuestManager.TryRegisterProgressOrigin` retorna `true` cuando `originID` es nulo/vacío (1321-1323): **no se deduplica**.
- Antes existía guard por frame (eliminado según FIX). Ahora los duplicados solo se bloquean si hay `originID` repetido.

**Emisores sin origen encontrados (búsqueda `TriggerQuestProgressMade`):**
- `Building/BuildManager.cs:1011` y `1978` — `BuyFurniture` (sin origen).
- `Cooking/ApplianceWorkstation.cs:362` — `CraftItems` (sin origen, ruta craft sin `CraftingStation`).
- `NPC/VendorController.cs:449` — `CollectIngredients`.
- `Economy/EconomyManager.cs:261` — `EarnCoins`.
- `Managers/ExpansionManager.cs:219` — `UnlockExpansion`.
- `Managers/RecipeMasteryManager.cs:381/382/386` — `ReachRecipeStars`, `ReachTotalMasteryStars`, `MasterRecipe`.
- `Managers/QuestManager.cs:238/656` — `StartMerchantMission`.
- `Managers/QuestManager.cs:1248` — `DescubrirRecetaExperimentando`.
- `Managers/QuestManager.cs:1465` — `CompleteMerchantMission`.
- `Managers/MiracleManager.cs:233` — `UseMiracle`.
- `MiracleQuest/NicoMiracleFragmentWorldGate.cs:98` — `CollectIngredients`.
- `Phone/PhoneShopService.cs:588` — `CollectIngredients`.
- `UI/MarketUI.cs:484/509` — `CollectIngredients`.

**Impacto real depende del tipo de quest (mitigación existente en QuestManager):**
- Idempotentes/seguros ante duplicado por lógica actual: `UnlockExpansion` (se marca `expansionsPurchasedSinceLoad` y se sincroniza; progreso objetivo suele 1), `ReachRecipeStars`/`ReachTotalMasteryStars` usan `Mathf.Max(currentProgress, amount)` (1371-1374), `BuyFurniture` para quests especiales `CountsPlacedFurniture()` usa `Mathf.Max` con conteo real en escena (1367-1370), progreso se capea al required (1365/1377).
- Potencialmente sensibles si llega un evento duplicado real: `BuyFurniture` de quests no cubiertas por `CountsPlacedFurniture()` (usa incremento `currentProgress + amount`, 1376-1378), `MasterRecipe` (incremental), `EarnCoins` (incremental), `CollectIngredients` (incremental), `CraftItems` desde `ApplianceWorkstation` ruta inline (incremental), `StartMerchantMission`/`CompleteMerchantMission`/`DescubrirRecetaExperimentando`/`UseMiracle` (incrementales; normalmente 1 vez, pero sin red de origen).

**Caso concreto revisado (Crafting)**
- `CraftingStation.CollectCraftedItemImmediate()` emite `CraftItems` con origen `craft:{GetEntityId()}:{++craftCollectSequence}` y protege con reset de estado antes de efectos (257-289). `TakeCraftedDishImmediate()` también con origen (292-299).
- `ApplianceWorkstation.CollectIngredient()`:
  - si `Craft != null` delega a `Craft.CollectCraftedItemImmediate()` (343-345) y no emite progreso propio (solo batch/reset en 367) => no duplica.
  - si `Craft == null` (ruta inline) emite `CraftItems` sin origen (362). Tiene guards locales (`completing`, estado/reset), pero ya no hay dedupe por origen ni por frame.

**Sugerencia (pendiente, no aplicada por restricción de tarea):**
- Añadir `originID` determinista en emisores incrementales sensibles (p.ej. compra de mueble por instancia/operación, craft inline por job/instancia+secuencia, recolecta/compra por transacción). Alternativa mínima: restaurar dedupe solo para `originID==null` en casos específicos **no** de mismo frame legítimo (requiere diseño cuidadoso; el fix actual eliminó correctamente el sobre-dedupe por frame).

### 4) Grupo de 4 clientes que paga junto suma 4 — OK
**Evidencia**
- Cada cliente es un `CustomerController` con su propio `CustomerSessionId` (GUID por spawn, 1206) y su propio `paymentCommitted` (2220-2225).
- Cada pago dispara un solo evento `ServeCustomers` con origen por cliente: `$"customer:{CustomerSessionId}"` (2100).
- La dedupe es por `(QuestType, originID)` (1319-1324), no por frame; por tanto 4 orígenes distintos en el mismo frame cuentan 4 veces.
- `ApplyQuestProgress` suma `currentProgress + amount` para quests incrementales como `ServeCustomers` (1366-1378), capando a required.

**Conclusión**: el caso "4 pagan junto en el mismo frame" queda soportado por diseño (4 orígenes distintos). Esto coincide con la prueba nueva mencionada en FIX.

## Nota de compatibilidad observada (no bug funcional confirmado)
- `QuestManager` se suscribe solo a `GameEvents.OnQuestProgressMadeWithOrigin` (190-191, 227) y ya no a `OnQuestProgressMade`; `HandleQuestProgress` existe pero no está suscrito (1309-1312). `GameEvents.TriggerQuestProgressMade` sigue disparando ambos eventos (162-166), así que UI/trackers que escuchan `OnQuestProgressMade` (DayStatsTracker/QuestHUDTrackerUI/QuestUI, vistos en grep) siguen recibiendo notificaciones. No hay doble aplicación en `QuestManager`.

## Verificación / pruebas
- No se ejecutó Unity ni EditMode (solo revisión estática).
- Recomendado ejecutar en Unity (usuario): `FirstSessionFlowTests`, `QuestClaimFlowEditModeTests` (`QA_MISIONES_COBRO`), `PacienciaYMesasEditModeTests`.
- Prueba manual sugerida: grupo de 4 comensales pagando en la misma ventana/frame -> progreso +4; mismo cliente reusado del pool en visita posterior -> cuenta una vez por visita; partida larga con muchas acciones -> sin crecimiento de memoria observable por orígenes (acotado a 1024). 

## Conclusión
El fix cumple el objetivo principal (eliminar sobre-dedupe por frame y dedupe por origen real para cliente/plato/cosecha/crafting). El punto a vigilar es que **los eventos sin origen quedaron sin dedupe** y algunos son incrementales; conviene añadir origen a emisores incrementales sensibles si se observan dobles conteos en QA. No se recomienda cambio de código en esta pasada por restricción de tarea.