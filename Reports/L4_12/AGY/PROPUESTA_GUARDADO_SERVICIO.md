# Propuesta de Arreglo: Guardado y Flujo de Servicio (Hallazgos 4, 5, 6 y 12)

- **Fecha**: 2026-12-21
- **Base**: `Reports/L4_12/AGY/AUDIT_SERVICIO_FLUJO.md` (hallazgos 4, 5, 6 y 12)
- **Alcance**: Verificación estática en código fuente y propuesta técnica de corrección (sin modificar código, escenas, arte ni `SaveData.cs`).

---

## Resumen de clasificación

| # | Hallazgo | Clasificación | ¿Cambia `SaveData`? | Riesgo de regresión |
|---|---|---|---|---|
| 4 | Cliente restaurado queda de pie sobre la silla | **SEGURO DE IMPLEMENTAR DE INMEDIATO** | No | Bajo |
| 5 | Pérdida de comensales en estados intermedios y grupos al guardar/cargar | **REQUIERE DECISIÓN DEL DUEÑO** | Sí (campos con default retrocompatible si se persisten estados/grupos) | Medio-Alto |
| 6 | `OnApplicationPause` avanza cocción solo en `CookingStation` y puede quemar platos sin avanzar paciencia | **REQUIERE DECISIÓN DEL DUEÑO** | No | Bajo-Medio |
| 12 | `DeliveryCounter.DiscardUnsafeDishes` destruye platos vencidos en silencio dentro de `HasSpace()` | **SEGURO DE IMPLEMENTAR DE INMEDIATO** | No | Bajo |

---

## Hallazgo 4 — Cliente restaurado tras Guardar/Cargar queda de pie sobre la silla

### 1. Verificación en el código (confirmado)
- `Assets/_Projet/Scripts/Customers/CustomerController.cs:1450-1478` (`ResumeWaiting`): llama a `SeatAtAssignedChair()` (`1456`) y `EnsureSeatedIdlePose()` (`1457`), pero **omite** calcular `seatedDirection`, llamar a `UpdateSeatedSortingOrder()` y activar `EnterSeatedPose()`.
- `Assets/_Projet/Scripts/Customers/CustomerController.cs:2633-2639` (`EnsureSeatedIdlePose`): comienza con `if (!seatedPoseActive) return;`. Como `EnterSeatedPose()` (`2603-2615`) nunca se ejecutó, `seatedPoseActive` permanece en `false` y el frame fijo de `CharacterExtendedAction.Sit` nunca se aplica.
- Resultado: a diferencia de `PlaySitAnimationForAssignedChair()` (`2588-2598`), el comensal restaurado queda con el `Animator` de pie, sin orden de sorting ajustado respecto a la mesa/silla y sin congelar la calibración de `appearanceController`.

### 2. Propuesta de arreglo concreta
- **Archivos y métodos**: `Assets/_Projet/Scripts/Customers/CustomerController.cs` → `ResumeWaiting(Save.WaitingDinerSaveEntry entry, Table table, Chair chair, RecipeSO recipe)`.
- **Pseudocódigo**:
```csharp
// Dentro de CustomerController.ResumeWaiting, tras SeatAtAssignedChair():
seatedDirection = Characters.CharacterExtendedAnimationPlayer.DirectionFromChairRotation(
    assignedChair != null ? assignedChair.rotationDegrees : 0);
UpdateSeatedSortingOrder();
EnterSeatedPose();
EnsureSeatedIdlePose();
```

### 3. Riesgo de regresión
- **Bajo**: replica exactamente la inicialización visual de `PlaySitAnimationForAssignedChair()` únicamente en el camino de restauración `ResumeWaiting`. No altera el flujo normal de llegada ni la lógica de grupos.

### 4. ¿Requiere cambiar `SaveData`?
- **No**. Utiliza `chair.rotationDegrees`, `assignedTable` y `assignedChair` ya restaurados por `CustomerManager.RestoreDinersAtTables`.

### 5. Tests de EditMode propuestos
- `CustomerRestorePose_SetsSeatedPoseActive_AndDisablesAppearanceController`: invocar `ResumeWaiting(...)` sobre un `CustomerController` con mesa/silla y verificar que `seatedPoseActive` queda en `true` y `appearanceController.enabled == false`.
- `CustomerRestorePose_AppliesNorthSouthSortingOrder`: restaurar en silla norte y silla sur y verificar que `characterRenderer.sortingOrder` coincide con `tableOrder - 1` (norte) y `tableOrder + 4` (sur).

### 6. Estado de implementación
- **SEGURO DE IMPLEMENTAR DE INMEDIATO**.

---

## Hallazgo 5 — Pérdida de comensales en estados intermedios y grupos al Guardar/Cargar a mitad del servicio

### 1. Verificación en el código (confirmado)
- `Assets/_Projet/Scripts/Customers/CustomerController.cs:1430-1448` (`CaptureWaitingDiner`): descarta explícitamente cualquier grupo o estado distinto de `WaitingForFood`:
  `if (isParty || currentState != CustomerState.WaitingForFood || ... ) return null;`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs:1372-1409` (`OrderAndEatRoutine`) y `1589-1607` (`WaitEatPayAndLeave`): los comensales en `WaitingForOrderTaking`, `Eating` o `Paying` quedan excluidos de `SaveData.waitingDiners`.
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:190-243` (`RestoreDinersAtTables` y `ConvertOrphanedEatingTablesToDirty`): al recargar, solo restaura comensales individuales en `WaitingForFood` (`SaveData.cs:81-87`). Las mesas que quedaron en `TableState.Eating` pasan a `Dirty` para no bloquearse, perdiendo el cobro, propina, XP y reputación del cliente que estaba comiendo.

### 2. Propuesta de arreglo concreta
- **Opción A (persistencia completa de estados intermedios y grupos)** — **Archivos**: `SaveData.cs` (`WaitingDinerSaveEntry`), `CustomerController.cs` (`CaptureWaitingDiner`, `ResumeWaiting`), `CustomerManager.cs` (`RestoreDinersAtTables`).
- **Pseudocódigo (Opción A, compatible con saves antiguos)**:
```csharp
// En WaitingDinerSaveEntry (SaveData.cs): campos nuevos con defaults retrocompatibles
public int savedState = (int)CustomerState.WaitingForFood; // 0/default => WaitingForFood
public float remainingEatSeconds = 0f;
public bool isPartyMember = false;
public string partyID = "";

// En CustomerController.CaptureWaitingDiner():
if (patienceTimeoutHandled || assignedTable == null || assignedChair == null) return null;
if (currentState != CustomerState.WaitingForOrderTaking &&
    currentState != CustomerState.WaitingForFood &&
    currentState != CustomerState.Eating) return null;
// Serializar savedState, remainingEatSeconds (si Eating) y datos de grupo (si isPartyMember).
// En ResumeWaiting(): restaurar según entry.savedState (si Eating, reanudar espera restante y pago).
```
- **Alternativa B (mínima sin tocar grupos)**: liquidar automáticamente el pago pendiente (`TryBeginPayment`) al guardar si está en `Eating`/`Paying`, y ampliar `CaptureWaitingDiner` solo a `WaitingForOrderTaking` y `Eating` individual.

### 3. Riesgo de regresión
- **Medio-Alto**: modifica `SaveData.cs` (requiere reserva exclusiva), la máquina de estados de `CustomerController` y la coordinación con `CustomerPartyController`. Existe riesgo de doble cobro si `paymentCommitted` no se valida al reanudar `Eating`/`Paying`, o de desincronización de sillas en grupos parcialmente restaurados.

### 4. ¿Requiere cambiar `SaveData`?
- **Sí** (para persistir estado y datos de grupo). Los campos nuevos (`savedState` con default `WaitingForFood`, `remainingEatSeconds = 0f`, `isPartyMember = false`, `partyID = ""`) son aditivos y compatibles con saves antiguos serializados sin ellos.

### 5. Tests de EditMode propuestos
- `SaveLoad_LegacyWaitingDinerEntry_DefaultsToWaitingForFood`: deserializar JSON antiguo sin `savedState`/`isPartyMember` y confirmar que `ResumeWaiting` lo restaura en `WaitingForFood`.
- `CaptureAndRestore_WaitingForOrderTakingAndEating_PreservesOrderAndPayment`: capturar un cliente en `WaitingForOrderTaking` y otro en `Eating`, restaurarlos y validar que no se pierde la orden ni se duplica el pago.
- `CaptureAndRestore_PartyDiners_RestoresAllMembersAtSameTable`: capturar y restaurar un grupo sentado manteniendo silla asignada y `partyID`.

### 6. Estado de implementación
- **REQUIERE DECISIÓN DEL DUEÑO**.
- **Pregunta (Sí/No)**: *¿Desea persistir y restaurar por completo a los comensales en estados intermedios (`WaitingForOrderTaking`, `Eating`, `Paying`) y grupos completos tras guardar y cargar a mitad de servicio (con nuevos campos en `SaveData`), o prefiere únicamente liquidar el pago pendiente al guardar durante `Eating`/`Paying` y descartar grupos?*

---

## Hallazgo 6 — `OnApplicationPause` avanza cocción solo en `CookingStation` y puede quemar platos sin avanzar paciencia

### 1. Verificación en el código (confirmado)
- `Assets/_Projet/Scripts/Save/SaveManager.cs:307-325` (`OnApplicationPause`): al pausar (`pauseStatus == true`) guarda `kitchenPauseTimestamp`; al reanudar (`pauseStatus == false`), calcula `elapsed` y llama únicamente a `station.AdvanceSuspendedTime(elapsed)` sobre `CookingStation.allActiveStations`.
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:215-227` (`AdvanceSuspendedTime`): suma `seconds` completos a `currentCookTimer` y `readyElapsed`, pudiendo ejecutar `BurnDish()` si `readyElapsed >= GraceSeconds` y `currentRecipe.canSpoilOnStation`.
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:20, 65-72` (`Active`, `TickProduction`): no implementa `AdvanceSuspendedTime`, por lo que sus procesos permanecen congelados durante la pausa. Mientras tanto, la paciencia de los comensales en `CustomerController` tampoco avanza en segundo plano.

### 2. Propuesta de arreglo concreta
- **Archivos y métodos**: `Assets/_Projet/Scripts/Save/SaveManager.cs` → `OnApplicationPause(bool pauseStatus)` (y opcionalmente `ApplianceWorkstation.cs` si se decidiera avanzar).
- **Pseudocódigo (alineando cocción con paciencia congelada en pausa)**:
```csharp
private void OnApplicationPause(bool pauseStatus)
{
    if (Application.isBatchMode) return;
    if (pauseStatus)
    {
        kitchenPauseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (VillaDelChef.Building.BuildManager.Instance is var buildMgr &&
            buildMgr != null && buildMgr.IsMovingExistingObject)
        {
            buildMgr.CancelSelection();
        }
        SaveGame();
    }
    else
    {
        // Contrato unificado: la pausa de app congela tanto paciencia como cocción/electrodomésticos.
        kitchenPauseTimestamp = 0;
    }
}
```

### 3. Riesgo de regresión
- **Bajo-Medio**: eliminar el salto de `AdvanceSuspendedTime` en `OnApplicationPause(false)` evita quemaduras sorpresa y alinea `CookingStation`, `ApplianceWorkstation` y `CustomerController`. El único cambio de comportamiento es que el jugador no puede usar minimizar la app para acelerar cocciones largas.

### 4. ¿Requiere cambiar `SaveData`?
- **No**. El cambio es puramente de ciclo de vida en runtime (`kitchenPauseTimestamp` no se serializa en `SaveData`).

### 5. Tests de EditMode propuestos
- `OnApplicationPause_Resume_DoesNotBurnCookingStationDish`: iniciar cocción en `CookingStation` con `canSpoilOnStation = true`, simular pausa larga (`OnApplicationPause(true)` / `OnApplicationPause(false)`) y verificar que el estado no pasa a `StationState.Burnt`.
- `OnApplicationPause_CookingAndAppliance_StaySynchronized`: validar que ni `CookingStation` ni `ApplianceWorkstation` avanzan sus temporizadores durante una pausa de aplicación.

### 6. Estado de implementación
- **REQUIERE DECISIÓN DEL DUEÑO**.
- **Pregunta (Sí/No)**: *¿Debe congelarse completamente el tiempo de cocción (sin avanzar ni quemar platos) mientras la aplicación está en pausa/segundo plano, manteniendo paridad con los electrodomésticos y la paciencia de los clientes?*

---

## Hallazgo 12 — `DeliveryCounter.DiscardUnsafeDishes` destruye platos vencidos en silencio dentro de `HasSpace()`

### 1. Verificación en el código (confirmado)
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:244-272` (`DiscardUnsafeDishes` y `HasSpace`): `HasSpace()` invoca `DiscardUnsafeDishes()` en cada consulta de espacio disponible (incluyendo chequeos periódicos de ayudantes o reservas de cocina).
- Cuando un plato en `readyDishes` no está reservado y `!dish.IsSafeToServe()`, `DiscardUnsafeDishes()` lo elimina de la lista y destruye su `GameObject` (`Destroy` / `DestroyImmediate`) sin emitir aviso visual en pantalla ni feedback al jugador.

### 2. Propuesta de arreglo concreta
- **Archivos y métodos**: `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs` → `DiscardUnsafeDishes()`.
- **Pseudocódigo**:
```csharp
public int DiscardUnsafeDishes()
{
    if (readyDishes.Count == 0) return 0;
    int removed = 0;
    for (int i = readyDishes.Count - 1; i >= 0; i--)
    {
        DishInstance dish = readyDishes[i];
        if (dish == null) { readyDishes.RemoveAt(i); removed++; continue; }
        if (dish.isReserved || dish.IsSafeToServe()) continue;
        string dishName = dish.recipeData != null ? dish.recipeData.recipeName : "Plato";
        readyDishes.RemoveAt(i);
        if (Application.isPlaying)
        {
            Destroy(dish.gameObject);
            if (FloatingTextManager.Instance != null)
                FloatingTextManager.Instance.ShowWarning($"¡{dishName} venció en mostrador!", transform.position + Vector3.up);
        }
        else DestroyImmediate(dish.gameObject);
        removed++;
    }
    if (removed > 0) RealignDishes();
    return removed;
}
```

### 3. Riesgo de regresión
- **Bajo**: la destrucción de platos vencidos ya ocurre hoy; solo se añade notificación visual en `Application.isPlaying` cuando `FloatingTextManager.Instance != null`. No afecta la capacidad, reservas ni tests en EditMode.

### 4. ¿Requiere cambiar `SaveData`?
- **No**.

### 5. Tests de EditMode propuestos
- `DiscardUnsafeDishes_RemovesExpiredUnreservedDish_AndPreservesSafeOrReserved`: agregar un plato vencido no reservado, uno vencido reservado y uno vigente en `DeliveryCounter`, invocar `HasSpace()` y verificar que solo se elimina el vencido no reservado y se realinean los restantes.

### 6. Estado de implementación
- **SEGURO DE IMPLEMENTAR DE INMEDIATO**.
