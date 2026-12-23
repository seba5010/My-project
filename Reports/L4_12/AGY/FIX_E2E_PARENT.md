# FIX_E2E_PARENT · 2026-12-19

## Origen encontrado

La aserción `t.GetParent() == nullptr` se dispara al salir de PlayMode, cuando la jerarquía se
desactiva y destruye. La guarda existente en `KitchenActor.CancelTask`
(`Assets/_Projet/Scripts/Cooking/KitchenActor.cs:550-555`) comprueba `RuntimeLifecycle.IsQuitting`,
pero **llama a `StopCoroutine(routine)` antes de retornar**. Detener la corrutina dispone su
iterador y ejecuta el bloque `finally { FinishTask(); }` (`KitchenActor.cs:170`, también
210/294/411/453/485/503/521/544), de modo que la guarda no cubre el camino real.

Cadena concreta:

1. `KitchenActor.OnDisable` (`KitchenActor.cs:72`) → `CancelTask()` (`74`), alcanzado desde
   `CookingStation.OnDisable` (`CookingStation.cs:72`), `ApplianceWorkstation.OnDisable`
   (`ApplianceWorkstation.cs:72`) y `WorkerController.ReleaseReservations` (`WorkerController.cs:222`).
2. `StopCoroutine` → `finally` → `FinishTask()` (`KitchenActor.cs:559`).
3. `ReleaseServingReservations()` (`297`) → `RecoverOrphanServingDish()` (`330`).
4. `PreservationManager.StorePreparedDish()` (`PreservationManager.cs:508`) o
   `DeliveryCounter.AddDish()` → `FloatingTextManager.Show()`.
5. `FloatingTextManager.Show` hace `obj.transform.SetParent(worldCanvas.transform, true)`
   (`FloatingTextManager.cs:113`, antes línea 108): ese reparent durante el cierre es el que produce la aserción.

## Cambios aplicados

| Archivo:línea | Cambio |
| :--- | :--- |
| `Cooking/KitchenActor.cs:321` | `ReleaseServingReservations` no recupera el plato huérfano si `RuntimeLifecycle.IsQuitting` (corta la cadena de mostrador/texto flotante). |
| `UI/FloatingTextManager.cs:90` | `Show` retorna sin crear ni reparentar textos flotantes durante el cierre. |
| `Core/RuntimeLifecycle.cs:32-52` | Hook `[InitializeOnLoad]` que marca `IsQuitting` en `ExitingPlayMode`, antes de `Application.quitting`, para que las guardas sean efectivas también en el lote batch. |
| `Customers/CustomerPartyController.cs:240` | `DetachDepartingMembers` no reparenta miembros durante el cierre. |
| `Customers/CustomerController.cs:966` | `OnSpawnFromPool` no desvincula al comensal de su contenedor de pool durante el cierre. |
| `Restaurant/FurnitureSocketHost.cs:672, 701, 734` | `Remove`/`DetachAllOccupants` no se desvinculan (ni hacen `SetParent(null)`) durante el cierre. |
| `Core/ObjectPoolManager.cs:226` | No se reemparenta un contenedor de pool nuevo al manager que se está destruyendo. |

No se modificó el runner: la aserción sigue siendo un fallo real de la sesión si vuelve a
aparecer. No se cambió lógica de juego, tiempos, precios ni el formato de guardado.

No se ejecutó Unity (prohibido por la tarea); verificación estática de C# (llaves, usings y
miembros usados).
