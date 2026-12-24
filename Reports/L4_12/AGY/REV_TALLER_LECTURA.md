# REV_TALLER_LECTURA — Revisión crítica de solo lectura (TAREA REV_TALLER_LECTURA)

**Proyecto:** Villa del Chef (`D:\escritorio\juego creado\My project`)
**Alcance:** Revisión de solo lectura. Sin modificar código, sin ejecutar Unity, sin git, sin instalar nada, sin tocar arte/escenas/QuestSO/SaveData/fórmulas.
**Fecha de revisión:** 2026 (registro de lectura estática de fuentes C#)

---

## Objetivo

Verificar tres puntos sobre la expansión `exp_crafting` (Taller de Molienda & Artesanía) y la conservación de BUG-04 (vano de expansión):

- **(a)** Compra de muebles/estaciones: ¿bloqueo por `exp_crafting` en `BuildManager.CanPurchaseFurniture`?
- **(b)** Vano de expansión: bloqueado antes de comprar, abierto después (incluido al cargar partida), ¿conserva BUG-04?
- **(c)** Corredor central de cocina y puerta `(13,5)`-`(13,6)`: ¿intactos y no bloqueados?

---

## Metodología

Lectura estática de los siguientes archivos fuente (sin ejecución):

| Archivo | Líneas clave |
|---|---|
| `Assets\_Projet\Scripts\Building\BuildManager.cs` | 528-533, 415-444, 1016 |
| `Assets\_Projet\Scripts\Building\GridManager.cs` | 224-234, 343-347, 459-530 |
| `Assets\_Projet\Scripts\Restaurant\RestaurantExpansionRoom.cs` | 85-126, 128-154 |
| `Assets\_Projet\Scripts\Utilities\GridPathfinding.cs` | 40-61 |
| `Assets\_Projet\Scripts\Crafting\CraftingStation.cs` | 27, 137-143 |
| `Assets\_Projet\Scripts\Cooking\ApplianceWorkstation.cs` | 83-89, 259-269 |
| `Assets\_Projet\Scripts\Managers\ExpansionManager.cs` | 58-70 |
| `Assets\_Projet\Scripts\Core\Editor\PosicionesInicioEditModeTests.cs` | 280-287 |

---

## Hallazgos y veredictos

### Punto (a) — Compra de estaciones de taller: sin bloqueo por `exp_crafting`

**Veredicto: DESCARTADO**

Evidencia en `BuildManager.cs`:

- **Línea 528-529:**
  ```csharp
  public static bool CanPurchaseFurniture(string id, bool cropsUnlocked) =>
      cropsUnlocked || (id != "station_horno" && id != "station_horno_stone");
  ```
  Solo `station_horno` y `station_horno_stone` exigen `exp_crops`. Ninguna estación de taller (`station_procesador`, `station_molino`, `station_microondas`) figura como restringida.

- **Línea 531-533:** la sobrecarga sin parámetros delega usando `exp_crops` (no `exp_crafting`) como referencia de desbloqueo.

- **Línea 1016:** `CanPurchaseFurniture(selectedFurniture.furnitureID)` se invoca al comprar directamente desde el catálogo; el único gating de expansión es `exp_crops` para los dos hornos.

- **Búsqueda de `exp_crafting` en runtime (grep en `*.cs`):** cero apariciones como guarda de compra/uso/colocación. Solo aparece en precios (`ChileEconomyPrices.cs` línea 128), herramientas de Editor (`AssetDatabasePopulator.cs`, `ArtAssetGenerator.cs`) y tests de Editor.

**Conclusión:** La hipótesis se confirma — `CanPurchaseFurniture` está restaurada a su comportamiento original, sin exigir `exp_crafting` para ninguna estación de taller. No hay bloqueo de compra por `exp_crafting`.

---

### Punto (b) — Vano de expansión: bloqueado antes, abierto después, conservado al cargar

**Veredicto: CONFIRMADO (BUG-04 conservado)**

Evidencia:

- **`GridManager.LockZoneArea` (líneas 517-530):** establece `isUnlocked = false` y `zone = zoneType` sobre los bounds de una zona. Invocado por `ExpansionManager.ApplyInitialLockState()` (línea 67) para **todas** las expansiones por defecto al iniciar, incluyendo `exp_crafting` (bounds `RectInt(18, 16, 14, 3)` según `AssetDatabasePopulator.cs` líneas 1071-1072).

- **`GridManager.IsWalkable` (líneas 343-347):** retorna `isWalkable && isUnlocked`. Una celda de vano bloqueada (`isUnlocked = false`) no es transitable.

- **`GridPathfinding.FindPath` (líneas 57-61):** si `targetCell != null && !targetCell.isUnlocked` retorna `null`. A* no puede entrar a un vano de expansión bloqueado.

- **`RestaurantExpansionRoom.ApplyLockState(true)` (líneas 96-126):** al comprar/desbloquear una expansión, establece `isUnlocked = true` y, en la línea 119, invoca `UnblockDoorwayGridCells()`.

- **`RestaurantExpansionRoom.UnblockDoorwayGridCells` (líneas 128-154):** usa los bounds del `openDoorTrigger` para recorrer las celdas del vano y llamar a `GridManager.Instance.UnblockDoorwayCell(x, y)` (líneas 224-234), que establece `isWalkable = true`, `isUnlocked = true` y `isStaticObstacle = false`.

- **Carga de partida:** `ApplyInitialLockState` bloquea todo al inicio; `HandleExpansionUnlocked` → `ApplyLockState(true)` se dispara vía `GameEvents.OnExpansionUnlocked` al comprar, y al recargar (`LoadFromSaveData` / `ExpansionManager.LoadFromSaveData`) las expansiones desbloqueadas se marcan y vuelven a aplicar su estado, reabriendo el vano. El test `TallerTerrazaEditModeTests.cs` línea 406-426 valida específicamente que tras recargar con `exp_crafting` la ruta A* hacia el taller sigue abierta.

- **Sin guardas `exp_crafting` en uso:** `CraftingStation.CanInteract => true` (línea 27) y `StartCraftingImmediate` (línea 143) no consultan `exp_crafting`. `ApplianceWorkstation.Interact` (líneas 83-89) y `CheckForActor` (líneas 259-269) no tienen guarda de `exp_crafting`.

**Conclusión:** BUG-04 (vano de expansión/bloqueo de puerta) está conservado: las 4 expansiones (crops, terrace, crafting, market) inician bloqueadas (`LockZoneArea` sobre sus `gridBounds`), se abren al comprar (`ApplyLockState(true)` → `UnblockDoorwayGridCells`), y el estado persiste al cargar. A* respeta `isUnlocked` y retorna null si el objetivo está bloqueado.

---

### Punto (c) — Corredor central y puerta (13,5)-(13,6): intactos

**Veredicto: CONFIRMADO**

Evidencia en `BuildManager.cs`:

- **Líneas 415-429 (`BlocksRestrictedPassage`):**
  ```csharp
  if (IsKitchenCentralCorridorCell(grid, x, y)) return true;
  if (!allowDoorways && IsDiningDoorwayCell(x, y)) return true;
  ```
  Cualquier celda del corredor central devuelve `true` (bloqueado para colocación de muebles).

- **Líneas 431-435 (`IsKitchenCentralCorridorCell`):** `grid.IsInsideKitchen(x, y) && y >= KitchenCorridorMinY && y <= KitchenCorridorMaxY`. El corredor (filas y=2,3,4) está protegido.

- **Líneas 437-444 (`IsDiningDoorwayCell`):**
  ```csharp
  // Puerta interior cocina <-> comedor (R15: x = 13, y = 5..7)
  if (x == 13 && y >= 5 && y <= 7) return true;
  ```
  Las celdas `(13,5)`, `(13,6)`, `(13,7)` son puerta protegida.

- **Test `PosicionesInicioEditModeTests.cs` (líneas 280-287):** valida explícitamente que `IsWalkable(13,5)`, `IsWalkable(13,6)`, `IsWalkable(13,7)` son true, que `BlocksRestrictedPassage(13,5)` y `(13,6)` son true (protegidas contra colocación), y que `GridPathfinding.FindPath` del ayudante a `(13,7)` no es null (ruta cruzando la puerta abierta).

**Conclusión:** El corredor central (y=2,3,4) y la puerta interior `(13,5)`-`(13,6)` están intactos: no se pueden colocar muebles sobre ellos y permanecen transitables para la IA.

---

## Resumen de veredictos

| Punto | Veredicto | Archivo y línea |
|---|---|---|
| (a) Compra de estaciones: ¿bloqueo por `exp_crafting`? | **DESCARTADO** | `BuildManager.cs` 528-533, 1016 |
| (b) Vano de expansión: bloqueado/abierto/cargado (BUG-04) | **CONFIRMADO** | `GridManager.cs` 224-234, 343-347, 517-530; `RestaurantExpansionRoom.cs` 96-154; `GridPathfinding.cs` 57-61; `ExpansionManager.cs` 58-70 |
| (c) Corredor central y puerta (13,5)-(13,6) intactos | **CONFIRMADO** | `BuildManager.cs` 415-444; `PosicionesInicioEditModeTests.cs` 280-287 |

---

## Propuesta mínima

No se requiere modificación de código. El estado actual cumple con los tres requisitos:

1. No hay bloqueo de `exp_crafting` en compra de estaciones de taller (solo `station_horno`/`station_horno_stone` exigen `exp_crops`).
2. BUG-04 está conservado: los vanos de las 4 expansiones inician bloqueados, se abren al comprar y el estado se respeta al cargar; A* no atraviesa vanos bloqueados.
3. El corredor central de cocina y la puerta `(13,5)`-`(13,6)` permanecen intactos y transitables.

**Estado final:** revisión completada sin modificaciones.
