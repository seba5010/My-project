# FIX_ENTREGA — L4_12 (Hallazgos 3 y 9)

## Alcance
- Archivos modificados: `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- Prueba EditMode agregada: `Assets/_Projet/Scripts/Core/Editor/ManualDeliveryQuestFixEditModeTests.cs`
- No se ejecutó Unity. No se tocaron escenas, arte, QuestSO originales, `DeliveryCounter.cs`, `KitchenActor.cs`, `PreservationManager.cs`, `CustomerManager.cs` ni `SaveManager.cs`.
- No se ejecutaron comandos git de escritura.

## Verificación de hallazgos (código)

### Hallazgo 3 — CONFIRMADO
**Fuente:** `Reports/L1_04/codex_review8.log` (líneas 162-179).

En `CustomerController.Interact()` (antes del fix) la entrega manual hacía:
1. `ReceiveDishFrom(dish, ...)` → `ReceiveDishFrom` llamaba `assignedTable.PlaceDish(dish, this)`.
2. `Table.PlaceDish(...)` ya resolvía el pedido correcto del comensal objetivo y llamaba `FulfillDinerOrder(...)`.
3. Luego `Interact()` volvía a buscar por receta (`FindUnreservedOrderForRecipe` / `FindPendingOrderForRecipe`) y llamaba `FulfillDinerOrder` sobre otro pedido pendiente de la misma receta.

Resultado: un solo plato podía completar el pedido de otro comensal que esperaba el mismo plato.

Nota de verificación: `Table.FulfillDinerOrder` ya es idempotente para el mismo objeto de pedido (`isServed` + contiene pedido), pero no impedía completar un pedido distinto de la misma receta. La centralización real debía eliminar la segunda búsqueda por receta.

### Hallazgo 9 — CONFIRMADO (con matiz de viabilidad en persistencia)
**Fuente:** `Reports/L1_04/codex_review8.log` (líneas 276-293).

1. **Evento de entrega manual faltante (confirmado):** `CustomerController.ReceiveDishFrom()` confirmaba la entrega (colocaba plato, pasaba a `Eating`, disparaba `TriggerDishAccepted`) pero no emitía `GameEvents.TriggerDishDelivered`. Los caminos de ayudante/chef ya emiten `TriggerDishDelivered` (`WorkerController.cs:1162`, `KitchenActor.cs:294`), por eso la vía manual era la que perdía el progreso de misión.
2. **Elegibilidad CWT se pierde al guardar/cargar (confirmado en código):** `QuestManager.RecordCookedDish()` registra elegibilidad en `ConditionalWeakTable<DishInstance, List<ActiveQuest>>` (`QuestManager.cs:111-113,1221-1233`). `HandleDishDelivered()` consume esa entrada (`1236-1244`). Al cargar, los platos se recrean como nuevas instancias (`CookingStation.RestoreReadyDish`, `DeliveryCounter`/`Table` restauran platos) y la asociación CWT se pierde.
3. **Restricción de persistencia (limitación por alcance):** no se puede persistir la elegibilidad en `SaveData`/`SaveManager`/`DeliveryCounter`/`Table` restore porque esos archivos están fuera del alcance permitido y la instrucción prohíbe cambiar firmas públicas/quitar campos de `SaveData` (y no permite tocar SaveData.cs). La re-registro conservadora al restaurar tampoco es segura sin un marcador persistido: registraría platos cocinados antes de aceptar la misión en el caso “quest aceptada después, plato viejo aún presente, cargar partida”.

## Cambios aplicados

### 1) Centralización de confirmación manual (Hallazgo 3)
**Archivo:** `Assets/_Projet/Scripts/Customers/CustomerController.cs` (`Interact`)

- Se eliminó la segunda búsqueda por receta y el `FulfillDinerOrder` redundante posterior a `ReceiveDishFrom`.
- La entrega manual ahora confirma en un solo lugar: `ReceiveDishFrom(...)` → `Table.PlaceDish(dish, this)` → `FulfillDinerOrder(matchingOrder, dish)`.
- Efecto: un plato confirma exactamente el pedido del comensal atendido; no puede completar el pedido de otro comensal con la misma receta.

### 2) Evento de entrega confirmada en vía manual (Hallazgo 9, parte 1)
**Archivo:** `Assets/_Projet/Scripts/Customers/CustomerController.cs` (`Interact`)

- Tras `ReceiveDishFrom(...) == true` (entrega confirmada) y `ConsumeCarriedDish(dish)`, se emite `GameEvents.TriggerDishDelivered(dish, assignedTable)`.
- Se emite solo en la vía manual de `Interact`. Las vías de ayudante/chef ya emiten el evento (`WorkerController` / `KitchenActor`), evitando duplicados.
- El evento se dispara una vez por entrega manual confirmada y mantiene la semántica usada por `QuestManager.HandleDishDelivered`.

### 3) Prueba EditMode
**Archivo:** `Assets/_Projet/Scripts/Core/Editor/ManualDeliveryQuestFixEditModeTests.cs`

Pruebas:
- `ManualInteract_DeliversOnlyTargetDiner_AndFiresDishDeliveredOnce`: dos comensales en la misma mesa piden la misma receta; el jugador entrega manualmente al comensal A; solo A queda servido, B no; `DishDelivered` se emite exactamente una vez.
- `AutomaticRecipeDelivery_ManualPathCountsOnlyEligibleCookedAfterAccept`: receta automática de misión; un plato no registrado (cocinado antes de aceptar) no cuenta; un plato registrado por `RecordCookedDish` tras aceptar cuenta al entregarse por la vía manual y no duplica al reenviar el evento.

Notas de la prueba:
- Sin `InternalsVisibleTo`.
- Usa reflexión `BindingFlags.Public|NonPublic`.
- Singleton auto-property `QuestManager.Instance` se asigna por `<Instance>k__BackingField`.
- `KitchenActor.Selected` (auto-property con private set) se asigna por `<Selected>k__BackingField`.
- `KitchenActor.CarriedDish` se asigna por setter privado/backing field según disponibilidad.
- `SaveManager` se mockea como subclase (`MockSaveManager`) y se asigna a `_instance` (R19).
- No depende de `Awake`.

## Qué no se pudo completar (y por qué)

- **Persistencia completa de elegibilidad CWT en save/load:** no viable dentro del alcance permitido. Requeriría al menos uno de estos cambios fuera de alcance: persistir marcador en `SaveData/ReadyDishSaveEntry` (SaveData no permitido), o reenganchar elegibilidad en restauración de `DeliveryCounter`/`Table`/`SaveManager` (no permitidos). Se preserva la regla “no contar platos cocinados antes de aceptar la misión”.
- No se modificó `KitchenActor.cs`/`WorkerController.cs`; ya emiten `TriggerDishDelivered`, por lo que no se añadió emisión duplicada.

## Riesgos / falsos positivos del review
- El hallazgo 3 es real en código (doble confirmación por búsqueda por receta).
- El hallazgo 9 es real en la parte de evento faltante para entrega manual y en la pérdida CWT por recreación de instancias. La parte de “persistir elegibilidad” es parcialmente viable: la regla puede preservarse, pero la restauración exacta post-load no puede garantizarse sin tocar SaveData/restauradores fuera de alcance.

## Validación
- No se ejecutó Unity/EditMode runner (prohibido por instrucciones). Las pruebas se añadieron para cubrir los dos casos reportados.
- Revisión manual de compilación: solo se añadieron `using` ya presentes (`System`, `System.Collections.Generic`, `System.Reflection`, `NUnit.Framework`, `UnityEngine`, namespaces del proyecto) y no se introdujeron tipos nuevos externos.
