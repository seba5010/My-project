# QA_MESAS_COMEDOR

- **Fecha**: 2026-12-23
- **Ámbito**: `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Chair.cs`, `DeliveryCounter.cs`, `Assets/_Projet/Scripts/Building/BuildManager.cs`, `DiningLayoutPlan.cs`, `GridObject.cs` y assets `Assets/_Projet/Resources/Furniture/table_*.asset`.
- **Restricciones respetadas**: Sin ejecución de Unity, sin cambios en `Customers/`, `Workers/`, `Farming/`, radio/música, `PhoneUIController`, `SaveData`, precios, arte o escenas.

## 1. Hallazgos por Punto Revisado

1. **Capacidad según tamaño (`Table.Capacity`)**:
   - `Table.Capacity` (`Assets/_Projet/Scripts/Restaurant/Table.cs#L133-L150`) calcula `footprintMax` (`1x1 -> 2`, `2x2 -> 4`, `3x2 -> 6`, `4x2 -> 8`) y aplica `Mathf.Min(furnitureData.maxDinersCapacity, footprintMax)` cuando `maxDinersCapacity > 0`.
   - Verificados los `FurnitureSO` en `Assets/_Projet/Resources/Furniture/table_*.asset`: `table_bistro_small` (`1x1`, `maxDinersCapacity: 2`), `table_wood` / `table_round` / `table_round_wood` / `table_dining_white` / `table_terrace_wicker` (`2x2`, `maxDinersCapacity: 4`).

2. **Vinculación de sillas sin exceder capacidad (`AutoDetectAdjacentChairs` / `AutoDetectAdjacentTable`)**:
   - `Table.RegisterChair` (`Table.cs#L636-L663`) rechaza vínculos cuando `chairs.Count >= Capacity`.
   - `Chair.AutoDetectAdjacentTable` (`Chair.cs#L121-L192`) ordena mesas vecinas por distancia y usa `RegisterChair`; si todas están llenas, deja `attachedTable = null` y orienta la silla hacia la más cercana.
   - **Corrección mínima aplicada**: en `Table.RegisterChair` se añadió `chairs.RemoveAll(c => c == null);` antes de comprobar `chairs.Count >= Capacity` para que referencias destruidas no reduzcan artificialmente el cupo.

3. **Orientación de sillas sin rotar en Z (`AGENTS.md` §4.7)**:
   - `Chair.UpdateChairFacing` (`Chair.cs#L80-L99`) asigna `0`, `90`, `180` o `270` según la posición relativa respecto al centro de la mesa y delega en `GridObject.ApplyRotationVisuals` (`GridObject.cs#L93-L116`), que actualiza sprite/`flipX` y mantiene `transform.rotation = Quaternion.identity`.
   - `Chair.ApplyDefaultFacing` (`Chair.cs#L209-L214`) y `BuildManager` (`CreateOrUpdateGhost`) también mantienen `Quaternion.identity`.

4. **Bloqueo de mover / vender / guardar mesa ocupada o con pedido abierto**:
   - `BuildManager.StartMovingObject`, `SellObject` y `StoreObject` verifican `table.BlocksBuilding` (`Table.cs#L898-L901`), `chair.isOccupied` y en `DeliveryCounter` (`readyDishes.Count > 0 || HasKitchenReservations`).
   - Al mover/vender/guardar una mesa libre se llama `UnlinkAllChairs()` y al finalizar o cancelar se reevalúan o restauran los vínculos (`RestoreMovingTableOriginalChairs`, `ReevaluateChairsLeftBehindAfterTableMove`, `ReevaluateReleasedChairs`).
   - **Corrección mínima aplicada**: `Table.BlocksBuilding` incluye ahora `|| chairs.Exists(c => c != null && c.isOccupied)` como salvaguarda adicional ante sillas ocupadas.

5. **Mesa sucia y limpieza**:
   - `Table.MarkDirty()` (`Table.cs#L1666`) establece `tableState = TableState.Dirty`, `needsCleaning = true` y libera `chair.SetOccupied(false)`, manteniendo `BlocksBuilding == true` hasta limpiar.
   - `Table.Interact()` (`Table.cs#L96-L112`) y `FinishCleaning()` (`Table.cs#L1720`) limpian platos/indicadores y devuelven `tableState = TableState.Available`.
   - **Corrección mínima aplicada**: `Table.FinishCleaning()` limpia ahora `currentParty = null;` además de `currentCustomer = null;` para evitar que una mesa quede bloqueada en `BlocksBuilding` si se limpia sin pasar por `CancelPartyReservation`.

6. **Re-vinculación de sillas al recargar partida (`BuildManager.RestoreFromSave`)**:
   - El flujo principal de snapshot (`BuildManager.cs#L1792-L1798`) re-vincula las mesas tras reconstruir el mobiliario.
   - **Corrección mínima aplicada**: se extrajo `BuildManager.LinkAllTablesToAdjacentChairs()` y se invocó también en las rutas de respaldo/legado de `RestoreFromSave` (`!data.hasSavedFurnitureLayout` y `snapshot.Count == 0`) para garantizar la re-vinculación inmediata sin depender del orden de `Start()`.

7. **4 mesas iniciales humildes (`table_wood`)**:
   - Confirmado en `DiningLayoutPlan.Tables` (`DiningLayoutPlan.cs#L159-L165`) y `BuildManager.EnsureStarterDiningSet()` (`BuildManager.cs#L2278-L2304`): 4 mesas `table_wood` (`2x2`) con 16 sillas `chair_wood`.

## 2. Pendientes Fuera de Alcance (Otros Agentes)

- **`Customers/`**: Cuando un comensal individual reserva una mesa (`Table.ReserveForCustomer`), no marca `chair.isOccupied = true` hasta sentarse, por lo que una silla libre de una mesa reservada podría moverse mientras el cliente camina hacia ella. Sin cambios realizados por restricción de alcance.
- **`Workers/`**: No se modificó la lógica de limpieza ni servicio de empleados.

## 3. Archivos Modificados / Creados

- `Assets/_Projet/Scripts/Restaurant/Table.cs`
- `Assets/_Projet/Scripts/Building/BuildManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaMesasComedorEditModeTests.cs`
- `Reports/L4_12/AGY/QA_MESAS_COMEDOR.md`

## 4. Verificación

- **Unity**: No ejecutado (restricción explícita `NO ejecutes Unity`).
- **Compilación / símbolos**: Todos los miembros públicos utilizados en `QaMesasComedorEditModeTests.cs` fueron verificados con `Select-String` en `Table.cs`, `Chair.cs`, `BuildManager.cs`, `SaveData.cs` y `FurnitureSO.cs`, sin uso de `GetInstanceID`, sin acceso a miembros `private`/`internal` y con invocación explícita de `Awake` para EditMode.
