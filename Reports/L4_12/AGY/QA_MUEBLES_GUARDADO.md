# QA_MUEBLES_GUARDADO — Auditoría de Ida y Vuelta de Mobiliario

- **Fecha**: 2026-12-24
- **Alcance**: Auditoría estática de código en `BuildManager`, `GridObject`, `GridManager`, `KitchenWorkSurface`, `FurnitureSocketHost`, `Table`, `Chair`, `FurnitureSO`, y lectura de `SaveManager` / `SaveData` (sin modificar `SaveManager`, `SaveData`, `QuestSO`, fórmulas, precios, arte ni escenas).
- **Ejecución de Unity**: No ejecutado (cumpliendo restricción). Validación de compilación mediante `python Reports/Dispatch/precompila.py`.

---

## 1. Resultados de la Auditoría por Punto

### a) Colocar, mover, rotar 90°, 180° y 270° y vender en `placedFurniture`
- **Estado**: Conforme (sin bugs confirmados).
- **Evidencia en código**:
  - `BuildManager.TryPlaceObject` (`Assets/_Projet/Scripts/Building/BuildManager.cs`) configura `gridObj.Setup(selectedFurniture, currentHoverGrid, currentRotation)` tanto al colocar como al confirmar movimiento (`movingObject`).
  - `BuildManager.RotateSelection` avanza `currentRotation = (currentRotation + 90) % 360`.
  - `GridObject.ApplyRotationVisuals` (`Assets/_Projet/Scripts/Building/GridObject.cs`) consulta `FurnitureSO.GetDirectionalSprite(rotation, out flipX)`, asigna `sr.sprite` y `sr.flipX` (para 270° cuando `spriteSideLeft == null`, retorna `spriteSideRight` con `flipX = true`) y mantiene siempre `transform.rotation = Quaternion.identity` (regla 4.7). `KitchenFurniturePresentation.Ensure` sincroniza `visual.flipX` y `localRotation = Quaternion.identity`.
  - `BuildManager.PopulateSaveData` limpia `data.placedFurniture` y serializa `gridX`, `gridY`, `rotationDegrees`, `instanceID`, `furnitureID`, `surfaceHostID`, `surfaceSlot` e `isDirty` para cada `GridObject` activo no destruido.
  - `BuildManager.RestoreFromSave` reconstruye cada entrada con `gridObj.Setup(furnSO, new Vector2Int(entry.gridX, entry.gridY), entry.rotationDegrees)`.
  - `BuildManager.SellObject` remueve el objeto de `activeFurniture`, libera su ocupación con `UnregisterFromGrid()` y destruye el `GameObject`, por lo que `PopulateSaveData` deja de incluirlo y `RestoreFromSave` no lo recrea.

### b) Electrodoméstico montado sobre mesón (`station_cafetera`, `station_microondas`, `station_molino`)
- **Estado**: Conforme (sin bugs confirmados).
- **Evidencia en código**:
  - `KitchenModuleRules.IsCounterAppliance` (`Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs`) identifica `cafetera`, `microondas` y `molino` como aparatos de encimera.
  - `BuildManager.TryPlaceCountertop` y `KitchenWorkSurface.Mount` montan el aparato en el mesón sin registrar ocupación de suelo (`GridObject.RegisterWithGrid` y `UnregisterFromGrid` retornan si `SurfaceHost != null || SocketSurfaceHost != null || AwaitingSurface`).
  - `BuildManager.PopulateSaveData` guarda `surfaceHostID = item.SurfaceHost.instanceID` y `surfaceSlot = item.SurfaceSlot` (o el equivalente de `SocketSurfaceHost`).
  - `BuildManager.RestoreFromSave` ordena `toReconstruct` para crear primero muebles con `workSurfaceSlots > 0` (`KitchenWorkSurface`), luego crea el aparato (`Setup` deja `AwaitingSurface = true` sin ocupar grilla) y lo remonta sobre el mesón con `host.Mount(gridObj, entry.surfaceSlot)` (o `TryMountOnSocketHost` / `deferredSocketMounts` si usa `FurnitureSocketHost`).

### c) Venta de mesón con electrodoméstico montado bloqueada y sin celdas fantasma
- **Estado**: Conforme (sin bugs confirmados).
- **Evidencia en código**:
  - `BuildManager.SellObject` (`Assets/_Projet/Scripts/Building/BuildManager.cs`) bloquea la venta cuando `obj is KitchenWorkSurface worktop` y `worktop.HasMounted || (sockets != null && sockets.HasMountedGridObjects())`, retornando `false` antes de marcar `RemovalPending` o liberar grilla.
  - `BuildManager.SellCurrentMovingObject` remonta temporalmente los aparatos (`RemountPendingSupportsIfAny()`) antes de llamar a `SellObject(target)` y, si la venta es bloqueada, restaura el mesón con `CancelSelection()`.
  - Al retirar/vender primero el aparato (`SellObject(cafetera)` llama `kitchenWorkSurfaceRef.Detach(obj)` y no toca la huella del mesón) y luego vender el mesón (`SellObject(worktop)`), `worktop.UnregisterFromGrid()` llama `GridManager.ClearOccupancyForObject`, dejando `occupyingObject == null` y `isWalkable = true`.

### d) Revinculación de sillas y mesas recargadas y conservación de capacidad (regla 4.6)
- **Estado**: Conforme (sin bugs confirmados).
- **Evidencia en código**:
  - `Table.Capacity` (`Assets/_Projet/Scripts/Restaurant/Table.cs`) calcula `Mathf.Min(furnitureData.maxDinersCapacity, footprintMax)` (2 para 1x1, 4 para 2x2, 6 para 3x2, 8 para 4x2), invariante tras recargar porque usa el mismo `FurnitureSO` y `CurrentSizeX`/`CurrentSizeY`.
  - `BuildManager.RestoreFromSave` llama `LinkAllTablesToAdjacentChairs()`, que ejecuta `table.AutoDetectAdjacentChairs()` en cada mesa reconstruida, vinculando las sillas adyacentes hasta `Capacity` y orientándolas hacia el centro de la mesa con `Chair.UpdateChairFacing(this)` sin rotar `transform.rotation`.

### e) Reembolso al vender consistente antes y después de recargar
- **Estado**: Conforme (sin bugs confirmados).
- **Evidencia en código**:
  - `BuildManager.SellObject` calcula `int refund = Mathf.Clamp(obj.furnitureData.sellPrice, 0, obj.furnitureData.cost);` y abona mediante `EconomyManager.Instance.AddCoins(refund, CoinSource.VentaMueble)`.
  - Al recargar con `RestoreFromSave`, se carga el mismo `FurnitureSO` desde `Resources/Furniture/{entry.furnitureID}`, manteniendo idénticos `sellPrice` y `cost`.

---

## 2. Pruebas Agregadas

Se creó `Assets/_Projet/Scripts/Core/Editor/MueblesGuardadoEditModeTests.cs` (`[Category("VDC_QA_MUEBLES_GUARDADO")]`) con:
- `MockSaveManager` (subclase de `SaveManager` en memoria sin persistencia a disco ni `DontDestroyOnLoad`).
- `TearDown` con `try / finally` restaurando campos estáticos reales (`SaveManager._instance`, `GridManager.<Instance>k__BackingField`, `BuildManager.<Instance>k__BackingField`, `EconomyManager.<Instance>k__BackingField`, `CustomerManager.<Instance>k__BackingField`, `BuildManager.testPendingFurniture` y `KitchenRunContinuity.Clear()`).
- Sin bucles `while` sin límite.
- 6 pruebas EditMode cubriendo los incisos a, b, c, d y e:
  1. `PlaceMoveRotate90_180_270_RoundTripPreservesGridAndVisualFlipXWithoutTransformRotation`
  2. `SellFurniture_ReflectsInSaveAndDoesNotReappearOnReload`
  3. `MountedCounterAppliances_CafeteraMicroondasMolino_SaveAndReloadOnSameWorktopWithoutFloorOrDuplicates`
  4. `SellWorktopWithMountedAppliance_RemainsBlockedAndLeavesNoPhantomCells`
  5. `ReloadedTableAndChairs_RelinkAccordingTo46AndPreserveCapacity`
  6. `SellRefund_MatchesFormulaAndDoesNotChangeAfterReload`

---

## 3. Verificación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (162 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`

*(Nota: no se ejecutó Unity Test Runner; los tests quedan listos para ejecutarse en Unity EditMode).*
