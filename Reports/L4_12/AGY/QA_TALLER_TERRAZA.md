# QA_TALLER_TERRAZA — Auditoría de Expansiones Taller (`exp_crafting`) y Terraza (`exp_terrace`) en `02_Restaurant`

**Fecha**: 2026-12-24  
**Ámbito**: `02_Restaurant.unity` (R37), `RestaurantExpansionRoom`, `ExpansionManager`, `ExpansionSign`, `GridManager`, `BuildManager`, `CraftingManager`, `CraftingStation`, `ApplianceWorkstation`, `CustomerManager`, `CustomerPartyController`, `GridPathfinding`.  
**Restricciones respetadas**: Sin ejecutar Unity, sin comandos git destructivos ni commits, sin tocar arte, escenas, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, recompensas ni fórmulas de economía.

---

## 1. Hallazgos de Auditoría y Bugs Confirmados

### BUG-01 — Compra de estaciones de elaboración sin `exp_crafting` (`BuildManager.cs`)
- **Diagnóstico**: `BuildManager.CanPurchaseFurniture` únicamente bloqueaba `station_horno` y `station_horno_stone` cuando faltaba `exp_crops`. Ninguna estación de elaboración (`FurnitureCategory.EstacionCrafting`: `station_molino`, `station_mesaamasado`, `station_procesador`, `station_prensalactea`, `station_marmitadulce`, `station_batidora`, `station_juguera`, `station_tostadora`, `station_cafetera`, `station_hervidor`) estaba condicionada a `exp_crafting`.
- **Corrección mínima**: Se añadió `BuildManager.IsCraftingStationFurnitureId(string id)` y se actualizó `CanPurchaseFurniture` para exigir `exp_crafting` desbloqueada al comprar estaciones de elaboración, conservando la firma previa de 2 argumentos por compatibilidad.

### BUG-02 — Uso de estaciones de elaboración sin `exp_crafting` (`CraftingStation.cs`, `ApplianceWorkstation.cs`)
- **Diagnóstico**: `CraftingStation.CanInteract`, `CraftingStation.StartCraftingImmediate`, `ApplianceWorkstation.Interact` y `ApplianceWorkstation.CheckForActor` no validaban si `exp_crafting` estaba comprada.
- **Corrección mínima**: Se añadió `CraftingStation.IsCraftingUsageAllowed()`. Cuando `ExpansionManager.Instance != null` y `exp_crafting` no está desbloqueada, se bloquea el uso e interacción de cualquier estación ubicada en `ZoneType.Crafting` o en celda bloqueada, así como de todas las estaciones exclusivas de expansión (`PrensaLactea`, `MarmitaDulce`, `Batidora`, `Juguera`, `Tostadora`, `Cafetera`, `Hervidor`), manteniendo operativas únicamente las 3 estaciones iniciales de la cocina (`Molino`, `MesaAmasado`, `Procesador`) cuando están dentro de la cocina inicial desbloqueada.

### BUG-03 — Colocación de estaciones y mesones dentro de `ZoneType.Crafting` (`BuildManager.cs`)
- **Diagnóstico**: Tras comprar `exp_crafting`, `ExpansionManager.ApplyExpansion` desbloquea `(25, 10, 7, 7)` con `ZoneType.Crafting`. Sin embargo, los assets `station_*.asset` y `kitchen_worktop.asset` solo declaran `ZoneType.Kitchen` (o `Exterior`) en `allowedZones`, por lo que `GridManager.IsAreaInAllowedZones` rechazaba colocar estaciones de elaboración y mesones dentro del Taller.
- **Corrección mínima**: Se añadió `BuildManager.IsFurnitureZoneAllowed` para aceptar `ZoneType.Crafting` (previamente desbloqueada en `GridManager`) en muebles de categoría `EstacionCrafting` o encimeras (`workSurfaceSlots > 0`), aplicándolo en `UpdateGhostPreview`, `TryPlaceCountertop` y `EnsureCountertopSupport`.

### BUG-04 — Puertas de `RestaurantExpansionRoom` no desbloqueaban el vano en `GridManager` para A* (`RestaurantExpansionRoom.cs`, `GridManager.cs`)
- **Diagnóstico**: En `02_Restaurant.unity`, `Room_Terraza` (`exp_terrace`) y `Room_Taller` (`exp_crafting`) usan `RestaurantExpansionRoom`. Al desbloquearse, `ApplyLockState(true)` activaba `openDoorTrigger` (solo `Physics2D.IgnoreCollision` para el jugador), pero **no** llamaba a `GridManager` para desbloquear las celdas de muro compartido (`Wall_Top_Left` en `x: 9..11, y: 16..17` para Terraza; `Wall_Right` en `x: 24, y: 12..14` para Taller), que además tenían `ZoneType.Exterior`. Como resultado, `GridPathfinding.FindPath` (A*) devolvía `null` hacia mesas en Terraza y hacia estaciones en Taller, y `GridManager.IsCellFreeForCharacter(..., requireInterior: true)` las rechazaba.
- **Corrección mínima**: Se añadió `GridManager.UnblockDoorwayCell(int x, int y)` (marca `isStaticObstacle = false`, `isWalkable = true`, `isUnlocked = true`, y promueve `ZoneType.Exterior` a `ZoneType.Dining`) y `RestaurantExpansionRoom.UnblockDoorwayGridCells()` invocado desde `ApplyLockState(true)` usando los bounds de `openDoorTrigger`.

---

## 2. Verificación de Requerimientos Auditados

### a) Taller (`exp_crafting`)
- **Compra y uso condicionados a `exp_crafting`**: Verificado tras BUG-01, BUG-02 y BUG-03.
- **Persistencia en curso sin duplicación ni pérdida**: `CraftingManager.PopulateSaveData` y `RestoreStationFromSave` (y `ApplianceWorkstation.PopulateSaveData` / `Restore`) serializan por `instanceID` (con respaldo de coordenadas), preservando `currentCraftID`, `remainingTime` y `totalDuration` con `CookingRules.MarkLiveSnapshot` / `OfflineForSnapshot`.
- **Entrada única al inventario**: `CraftingStation.CollectCraftedItemImmediate()` limpia el estado a `Idle` y anula `currentRecipe` antes de llamar a `InventoryManager.AddItem` y guardar, impidiendo doble recolección.

### b) Terraza (`exp_terrace`)
- **Bloqueo previo a la compra**: `ExpansionManager.ApplyInitialLockState()` bloquea `(7, 18, 7, 6)` con `ZoneType.Terrace` e `isUnlocked = false`; `BuildManager.UpdateGhostPreview` exige `isAreaUnlocked == true`, impidiendo colocar muebles o pisos antes de comprar.
- **Capacidad del comedor**: `CustomerManager.HasAvailableTables()`, `CustomerManager.HasAvailableTableForParty()` y `CustomerPartyController.FindBestTableForParty()` evalúan todas las `Table` de `BuildManager.activeFurniture` sin filtrar por `ZoneType.Dining`, contabilizando las mesas de `ZoneType.Terrace`.
- **Ruta interior A\***: Corregido en BUG-04; `GridPathfinding.FindPath` atraviesa `Wall_Top_Left` por el vano desbloqueado (`x: 9..11, y: 16..17`) y llega a las mesas de la terraza por celdas interiores válidas (`IsCellFreeForCharacter(..., true) == true`).

### c) Recarga de partida con ambas expansiones compradas
- `ExpansionManager.LoadFromSaveData` restaura `unlockedIDs`, desbloquea ambas zonas en `GridManager`, sincroniza `RestaurantExpansionRoom.ApplyLockState(true)` (puertas abiertas, blockers inactivos, vanos A* desbloqueados), actualiza `CameraController2D.RefreshInteriorRoomBounds()`, y oculta ambos `ExpansionSign` sin duplicarlos (`RestaurantBootstrap.SpawnInitialExpansionSigns` omite expansiones ya desbloqueadas).

---

## 3. Archivos Modificados / Creados

- `Assets/_Projet/Scripts/Building/GridManager.cs` (`UnblockDoorwayCell`)
- `Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs` (`UnblockDoorwayGridCells`)
- `Assets/_Projet/Scripts/Building/BuildManager.cs` (`IsCraftingStationFurnitureId`, `CanPurchaseFurniture`, `IsFurnitureZoneAllowed`)
- `Assets/_Projet/Scripts/Crafting/CraftingStation.cs` (`IsCraftingUsageAllowed`, `CanInteract`, `StartCraftingImmediate`)
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` (`Interact`, `CheckForActor`)
- `Assets/_Projet/Scripts/Core/Editor/TallerTerrazaEditModeTests.cs` (pruebas EditMode con `MockSaveManager`, sin `DontDestroyOnLoad`, sin `while` sin límite, restaurando estado estático en `TearDown` con `try/finally`)

---

## 4. Precompilación

Resultado de `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (161 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
