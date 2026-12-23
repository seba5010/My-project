# FIX_COCINA — L4.12 (AGY)

**Alcance:** correcciones aplicadas por código (sin ejecutar Unity).  
**Restricciones respetadas:** no se ejecutó Unity; no se tocaron `PreservationManager.cs`, `CustomerManager.cs`, `EconomyManager.cs`, `BuildManager.cs` ni `InventoryManager.cs`; no se tocaron arte/escenas; no se usaron comandos git destructivos ni de commit/push.

## Verificación previa (antes de cambiar)

- **H-03 confirmado:** `CustomerController.OnMouseDown` entregaba el plato en mano del actor (`ReceiveDishFrom` + `FulfillDinerOrder`) sin limpiar `KitchenActor.CarriedDish` (`Assets/_Projet/Scripts/Customers/CustomerController.cs:247-270`). `KitchenActor.CarriedDish` solo tenía setter privado y no existía método de consumo (`Assets/_Projet/Scripts/Cooking/KitchenActor.cs:26`). `RequestDeposit` no rechazaba platos ya servidos (`Assets/_Projet/Scripts/Cooking/KitchenActor.cs:490-497`).
- **H-01 confirmado:** `FurnitureSocketHost.IsManagedByDedicatedPersistence()` solo excluía `Table` y `DeliveryCounter` (`Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:1074-1078`), por lo que estaciones de cocina con persistencia dedicada también entraban al guardado/restauración genérico de sockets (`...:1259-1320`).
- **H-02 confirmado:** `DeliveryCounter` no eliminaba platos caducados; solo salían por `TakeSpecificDish`/`TakeNextDish` y ambos evitaban servir inseguros (`Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:301-343`). `HasSpace()` contaba platos caducados (`...:257`).
- **H-06 confirmado:** al fallar `RequestDeposit` el mostrador solo mostraba warning (`...:24-25`) y `WorkerController.ReturnDishRoutine` reintentaba `AddDish` en bucle con espera, sin intentar conservar (`Assets/_Projet/Scripts/Workers/WorkerController.cs:1182-1217`).
- **H-07 confirmado:** `DepositKitchenDish` quitaba la reserva y luego fallaba si `AddDish` no cabía, perdiendo la reserva (`Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:267-274`).
- **Guardado 1 confirmado:** `DeliveryCounter.PopulateSaveData` guardaba platos de `WorkerManager.activeWorkers[].carryingDish` en `deliveryCounterDishes` (`...:178-199`) y `KitchenActor.PopulateCarrySaveData` guardaba `CarriedDish` en `kitchenCarriedDishes` (`Assets/_Projet/Scripts/Cooking/KitchenActor.cs:689-708`). `RestoreFromSave` fusionaba `kitchenCarriedDishes` dentro de `deliveryCounterDishes` (`Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:209-218`). El riesgo real de duplicación era doble fuente de serialización para platos en mano.

## Correcciones aplicadas

### H-03 — Entrega directa no limpiaba el plato en mano
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:580-591`: se agregó `public bool ConsumeCarriedDish(DishInstance dish)`. Solo limpia si el plato coincide con `CarriedDish`; al consumir fuera de rutina libera control de cocina del ayudante, marca `IsCarrying=false`, actualiza estado y marca guardado sucio.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:490-499`: `RequestDeposit` ahora rechaza antes de reservar slot si `CarriedDish.targetCustomer != null` o si el plato ya está parentado bajo una `Table` (`GetComponentInParent<Table>() != null`).
- `Assets/_Projet/Scripts/Customers/CustomerController.cs:262`: tras una entrega directa exitosa al comensal, se llama `actor.ConsumeCarriedDish(dish)`.

### H-01 — Sockets de estaciones de cocina persistidos una sola vez
- `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:1074-1081`: `IsManagedByDedicatedPersistence()` ahora también excluye `CookingStation` y `ApplianceWorkstation`, evitando que su estado de sockets se duplique en `surfaceSlotHosts` además de su persistencia dedicada.

### H-02 — Plato caducado del mostrador descartable/liberable
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:243-266`: se agregó `public int DiscardUnsafeDishes()` que elimina y destruye platos no reservados y no seguros (`!IsSafeToServe()`), realineando el mostrador.
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:267-271`: `HasSpace()` poda caducados antes de calcular capacidad, liberando espacio bloqueado.
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:336-345`: se agregó `public bool DiscardDish(DishInstance dish)` para retirar un plato concreto no reservado y liberar su espacio.

### H-06 — Con mostrador lleno, salida para plato en mano y sin bucle del ayudante
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:19-43`: si falla el depósito con mostrador lleno y el plato puede conservarse en frío, se abre la UI de preservación (`PreservationUI.OpenTab(Congelador)`) como salida; el mensaje distingue mostrador lleno vs. falta de acceso/ocupación.
- `Assets/_Projet/Scripts/Workers/WorkerController.cs:1202-1217`: `ReturnDishRoutine` intenta `TryPreserveCarriedDish()` antes de entrar en espera cuando `AddDish` falla; si conserva, sale limpiamente. Además, `HasSpace()`/`AddDish` ahora podan caducados (H-02), lo que evita bloqueo permanente por mostrador lleno de vencidos.

### H-07 — Un desborde no invalida una reserva ya concedida
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:279-294`: `DepositKitchenDish` mantiene la reserva válida: si `AddDish` falla por desborde ajeno, intenta `PlaceDish(dish)` (respetando la reserva ya concedida) y solo restaura la reserva y retorna `false` si tampoco puede colocar el plato.

### Guardado 1 — Plato en mano del ayudante guardado una sola vez y sin duplicado al restaurar
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:178-198`: se eliminó la captura de `WorkerManager.activeWorkers[].carryingDish` desde `DeliveryCounter.PopulateSaveData`; el mostrador solo serializa platos realmente en mostrador.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:704-753`: `PopulateCarrySaveData` ahora centraliza la captura de platos en mano (una sola fuente: `kitchenCarriedDishes`), incluyendo `actor.CarriedDish` y `worker.carryingDish` con deduplicación por referencia (`HashSet<DishInstance>`). Así el plato del ayudante se guarda una sola vez.
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:209-218` se mantiene sin cambios: la restauración sigue fusionando `kitchenCarriedDishes` al mostrador al cargar, pero ahora sin doble origen.

## Pruebas EditMode agregadas

Archivo: `Assets/_Projet/Scripts/Core/Editor/KitchenBugFixesEditModeTests.cs`

- `H03_ConsumeCarriedDish_ClearsOnlyMatchingDish`: valida que `ConsumeCarriedDish` solo limpia el plato correcto.
- `H03_RequestDeposit_RejectsAlreadyServedDish`: valida rechazo de depósito si el plato ya tiene `targetCustomer`.
- `H03_RequestDeposit_RejectsDishParentedUnderTable`: valida rechazo de depósito si el plato ya está parentado bajo una mesa.
- `H02_ExpiredCounterDish_CanBeDiscardedAndFreesSpace`: valida que platos caducados se descartan y liberan capacidad.
- `H02_DiscardDish_RemovesUnsafeDishAndFreesSlot`: valida descarte explícito de un plato inseguro.
- `Save1_HelperCarriedDish_IsSavedOnce_AndRestoreDoesNotDuplicate`: simula el camino de guardado (`DeliveryCounter.PopulateSaveData` + `KitchenActor.PopulateCarrySaveData`) y comprueba una sola entrada en `kitchenCarriedDishes` y ninguna en `deliveryCounterDishes`; luego restaura y comprueba que no se duplica.

Notas de pruebas:
- Sin InternalsVisibleTo: se usan miembros públicos y reflexión (`BindingFlags.Public | BindingFlags.NonPublic`) solo para preparar estado privado necesario.
- EditMode: no se depende de `Awake/Start` ni de corrutinas; las pruebas llaman métodos públicos directamente.

## Validación estática

- No se ejecutó Unity ni compilación/test runner (restricción del encargo).
- Revisión manual de firmas públicas existentes: no se cambiaron firmas públicas; solo se agregaron métodos públicos (`ConsumeCarriedDish`, `DiscardUnsafeDishes`, `DiscardDish`).
- Revisión de `using`: no se añadieron dependencias nuevas en scripts modificados; los tipos nuevos usados (`Table` en `KitchenActor`) ya estaban cubiertos por `using VillaDelChef.Restaurant`.
- Archivos prohibidos no tocados: `PreservationManager.cs`, `CustomerManager.cs`, `EconomyManager.cs`, `BuildManager.cs`, `InventoryManager.cs`.
