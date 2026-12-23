# REV_COMPILA_DESPACHO · Villa del Chef

Revisión de solo lectura del 19 de diciembre de 2026 sobre `FIX_DESPACHO.md`.
No se ejecutó Unity, no se compiló, no se hizo git y no se editó ningún archivo del proyecto.
La validación es estática: lectura completa de cada rango citado y `grep` de cada símbolo usado
contra su declaración real.

## Alcance revisado

| Archivo | Zonas |
|---|---|
| `Assets/_Projet/Scripts/Save/SaveData.cs` | 60-74 (`ReadyDishSaveEntry`), 202-227, 251, 330-331, 526-556 |
| `Assets/_Projet/Scripts/Cooking/DishInstance.cs` | Archivo completo (método nuevo 250-284) |
| `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs` | Archivo completo (145-156, 166-177, 184-214) |
| `Assets/_Projet/Scripts/Cooking/KitchenActor.cs` | Archivo completo (269-341, 649-664) |
| `Assets/_Projet/Scripts/Core/Editor/DespachoPersistenciaEditModeTests.cs` | Archivo completo |
| `Assets/_Projet/Scripts/Save/SaveManager.cs` | 20-55, 79-92, 150-218, 330-355, 864-921, 934-990 |

## 1. Compilación C#

**No se encontraron errores de compilación** en los archivos y rangos revisados.

Verificaciones realizadas:

- **Usings**: `DishInstance` ya importa `VillaDelChef.Save` (`PreparedDishState`); `KitchenActor`
  importa `VillaDelChef.Save`, `VillaDelChef.Managers`, `VillaDelChef.Restaurant` y `VillaDelChef.UI`
  (todo lo que usa el código nuevo); la prueba importa `VillaDelChef.{Cooking,Customers,Managers,
  Restaurant,Save,ScriptableObjects,UI}`, `NUnit.Framework`, `System`, `System.Collections.Generic`
  y `System.Reflection`.
- **Miembros existentes** (grep contra su declaración): `DishInstance.RestoreThermalState`
  (`DishInstance.cs:255`), `PreparedDishState` (`SaveData.cs:202`), `ReadyDishSaveEntry` y sus 3
  campos nuevos (`SaveData.cs:61-74`), `SaveData.kitchenCarriedDishes/deliveryCounterDishes`
  (`SaveData.cs:330-331`), `DeliveryCounter.{Instance,AddDish,FindMatchingDish,RestoreFromSave,
  PopulateSaveData,readyDishes,HasSpace}` (`DeliveryCounter.cs:15,184,216-281`),
  `PreservationManager.{Instance,FreshServingWindowSeconds,MaxReheatCount,StorePreparedDish}`
  (`PreservationManager.cs:15,17,22,508`), `KitchenActor.{CarriedDish,ReleaseServingReservations,
  RecoverOrphanServingDish,ServingOrderIsValid,PopulateCarrySaveData}`,
  `Table.{pendingDinerOrders,DinerOrderInfo}` (`Table.cs:847-857`),
  `CustomerController.{assignedTable,orderedDish,currentState}` y `CustomerState.Leaving`
  (`CustomerController.cs:19-41`).
- **Firmas**: la llamada `newDish.RestoreThermalState(entry.preservationState, entry.heatLevel,
  entry.reheatCount, entry.stateChangedTimestampSeconds)` (`DeliveryCounter.cs:207`) calza exacto
  con `(PreparedDishState, float, int, long)`. `Mathf.Max(0, int)`, `Mathf.Clamp01(float)` y
  `Mathf.Max(0, savedReheatCount)` resuelven a sobrecargas existentes.
- **Ternarios en interpolación**: no hay ningún `$"{cond ? a : b}"` sin paréntesis en el código
  nuevo. La única interpolación con ternario (`DeliveryCounter.cs:265`) está parentizada.
- **Llaves**: los cuatro archivos .cs revisados completos (`DishInstance`, `DeliveryCounter`,
  `KitchenActor` y la prueba) cierran balanceados; los bloques nuevos también.
- **Reflexión de la prueba**: `InstanceField` busca `<Instance>k__BackingField` (existe en
  `DeliveryCounter`, `PreservationManager`, `FloatingTextManager`), `_instance` (existe en
  `SaveManager`) y los 5 campos privados `serving*` de `KitchenActor` existen con esos nombres
  exactos (`KitchenActor.cs:43-47`).

## 2. Criterios lógicos solicitados

### 2.1 Dos cargas seguidas no recalentan el plato — CUMPLE

`DeliveryCounter.RestoreFromSave` ya no llama a `FreezeDish/ChillDish/ReheatDish`; llama a
`RestoreThermalState` (`DeliveryCounter.cs:207`), que asigna estado, calor, `reheatCount` y
timestamp guardados sin incrementar nada (`DishInstance.cs:255-284`). La única ruta que incrementa
`reheatCount` sigue siendo `ReheatDish()` (`DishInstance.cs:216`), que ahora solo se invoca por
acción deliberada del jugador (`PreservationManager.ReheatStoredDish`, `ApplianceWorkstation`,
`PreservationUI`, `MicrowaveUI`) y nunca desde una carga. `Setup()` fija `MarkFresh()` pero
`RestoreThermalState` se ejecuta inmediatamente después y sobrescribe los 3 valores.
La prueba `TwoConsecutiveLoads_DoNotReheatOrResetAgeOfCounterDish` simula carga → guardado →
destrucción → carga y lo verifica (`DespachoPersistenciaEditModeTests.cs:64-110`).

### 2.2 Plato huérfano vuelve a quedar disponible — CUMPLE (con la salvedad F-01)

`ReleaseServingReservations` evalúa el abandono antes de limpiar las banderas
(`KitchenActor.cs:273`), libera `isReserved`/`isDeliveryReserved` (`:275-276`) e identifica el
huérfano en mostrador o en mano (`:278-283`). `RecoverOrphanServingDish` intenta conservarlo en
frío y, si no, lo devuelve al mostrador con `AddDish` o lo deja sin reserva (`:301-341`). La prueba
`AbandonedServingReservation_LeavesReservedDishAvailableForAnotherOrder` cubre la rama del
mostrador y `FindMatchingDish` la encuentra (`DespachoPersistenciaEditModeTests.cs:157-195`).
Salvedad: la rama del plato **llevado en mano** tiene un caso de pérdida descrito en F-01 y no
tiene prueba propia (F-03).

### 2.3 Saves viejos cargan igual — CUMPLE

`ReadyDishSaveEntry` es aditivo: `Legacy = 0` es el valor por defecto del enum, el timestamp y
`reheatCount` quedan en 0, y `heatLevel` ya existía en el formato anterior, por lo que siempre
viene en el JSON viejo. `ReadSave` parte de `new SaveData { saveVersion = -1 }` en cada carga
(`SaveManager.cs:341-355`), así que no hay contaminación entre partidas; `NormalizeCollections`
garantiza las listas no nulas (`SaveManager.cs:871,875`) y ninguna migración reconstruye
`ReadyDishSaveEntry`. Un `Legacy` con calor 1.0 migra a `Fresh` (no a `Reheated`) y un timestamp 0
recibe `UtcNowSeconds()` (`DishInstance.cs:257-272`). La prueba
`LegacyEntryWithoutThermalFields_LoadsAsFreshWithoutReheatPenalty` lo cubre
(`DespachoPersistenciaEditModeTests.cs:140-155`).

## 3. Hallazgos

| ID | Archivo:línea | Gravedad | Hallazgo | Corrección exacta propuesta |
|---|---|---|---|---|
| F-01 | `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:308-314` | Media | Si `dish.CanBeStored()` da verdadero, `CarriedDish` se pone en `null` (310-311) **antes** de `StorePreparedDish` (313). Si la conservación falla (receta nula o el plato cruza el límite de frescura entre las dos llamadas a `CanBeStored(now)`), el plato queda huérfano en el mundo sin dueño y el aviso dice «quedó disponible en el mostrador», lo que es falso (`:337`). | Mover el limpiado dentro del éxito:<br>`stored = PreservationManager.Instance.StorePreparedDish(dish, false);`<br>`if (stored && CarriedDish == dish) { CarriedDish = null; SetBool("IsCarrying", false); }` |
| F-02 | `Assets/_Projet/Scripts/Core/Editor/DespachoPersistenciaEditModeTests.cs:89` y `:107` | Baja | `CanBeStored(firstDish.stateChangedTimestampSeconds)` pasa el propio timestamp como «ahora», así que la edad calculada siempre es 0 y la aserción no prueba la antigüedad: pasaría igual si la carga hubiera rejuvenecido el plato. | Usar `Assert.IsTrue(firstDish.CanBeStored())` y `Assert.IsTrue(secondDish.CanBeStored())` (sin argumento). |
| F-03 | `Assets/_Projet/Scripts/Core/Editor/DespachoPersistenciaEditModeTests.cs:157-195` | Baja | Solo se prueba la rama del huérfano en el mostrador (`servingReservedDish`). La rama nueva del plato llevado en mano (`KitchenActor.cs:282,308-327`) y la ruta de conservación en frío (`:313`) quedan sin cobertura. | Añadir una prueba con `CarriedDish` asignado por reflexión y `PreservationManager.Instance == null`: verificar que `DeliveryCounter.AddDish` lo recupera y que `CarriedDish` queda nulo. Otra variante con un `PreservationManager` real para verificar que se guarda en frío. |
| F-04 | `Assets/_Projet/Scripts/Core/Editor/DespachoPersistenciaEditModeTests.cs:32-37` | Baja | `SetUp` limpia `DeliveryCounter`, `PreservationManager` y `FloatingTextManager`, pero no `WorkerManager.Instance`, que `DeliveryCounter.PopulateSaveData` recorre (`DeliveryCounter.cs:160`). Si la escena abierta en el editor tiene un `WorkerManager` con un ayudante llevando un plato, `Assert.AreEqual(1, secondLoadData.deliveryCounterDishes.Count)` (`:94`) falla por contaminación externa. | Añadir `typeof(WorkerManager)` al arreglo de `SetUp` (su `Instance` es auto-propiedad y `InstanceField` ya sabe resolverla) o filtrar la aserción por `recipeID`. |
| F-05 | `Assets/_Projet/Scripts/Restaurant/Table.cs:1698-1706` · `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:1176` | Baja (fuera del parche) | Los platos restaurados sobre mesas y superficies siguen recibiendo solo `heatLevel` después de `Setup()`: la edad se reinicia y `reheatCount` vuelve a 0. Es la misma familia del Bug 1/4 que este parche cierra para el mostrador. | Persistir `preservationState`, `stateChangedTimestampSeconds` y `reheatCount` en `TableSlotSaveEntry`/`SurfaceSlotItemSaveEntry` y restaurarlos con `RestoreThermalState`, igual que en `DeliveryCounter.cs:207`. |
| F-06 | `Reports/L4_12/AGY/FIX_DESPACHO.md:31` | Info | Cita `SaveData.cs:246` para `saveVersion`, pero los 5 renglones nuevos de `ReadyDishSaveEntry` lo desplazaron a `SaveData.cs:251`. El resto de las referencias del informe sí calzan con el código actual. | Actualizar la referencia a `SaveData.cs:251`. |

## 4. Observaciones menores (sin acción obligatoria)

- `DishInstance.cs:276-278`: un plato `Expired` restaurado recibe `Color.white`, es decir, se ve
  fresco aunque `IsSafeToServe()` sea falso. `MarkExpired` tampoco lo tiñe, así que es coherente
  con el comportamiento previo; si se quiere señal visual, añadir un tinte grisáceo en la rama
  `preservationState == PreparedDishState.Expired`.
- `DishInstance.cs:269`: en estado `Thawing` se marca `isChilled = true`, mientras `BeginThaw`
  deja `isChilled = false`. Ningún código lee esos flags fuera de la clase, así que no tiene
  efecto hoy.
- `DeliveryCounter.cs:160-180` + `KitchenActor.cs:649-664`: ambos capturan platos llevados. Hoy no
  se solapan (el flujo de mesero usa `WorkerController.carryingDish` y el de cocina
  `KitchenActor.CarriedDish`), pero si en el futuro un mismo plato quedara en ambos campos se
  restauraría duplicado desde `deliveryCounterDishes` + `kitchenCarriedDishes`
  (`DeliveryCounter.cs:188-190`). Conviene un comentario o una aserción de exclusividad.

## 5. Veredicto

- Compilación: **sin errores detectados**.
- Bug 1 (dos cargas no recalentan): **corregido**.
- Bug 2 (plato huérfano disponible): **corregido** en mostrador y en mano, con la salvedad F-01.
- Bug 4 (edad preservada): **corregido** para el mostrador; queda pendiente en mesas y
  superficies (F-05).
- Saves viejos: **compatibles** por campos aditivos con defaults seguros.
- Antes de autorizar el parche: corregir F-01 y F-02, y validar en EditMode/PlayMode dentro de
  Unity (esta revisión fue solo estática).
