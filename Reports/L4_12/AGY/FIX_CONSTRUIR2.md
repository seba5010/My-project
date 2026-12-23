# FIX_CONSTRUIR2 — BuildManager (hallazgos 5, 6 y 7 del pedido)

Fecha: 2026-12-21  
Alcance real editado: `Assets/_Projet/Scripts/Building/BuildManager.cs`, `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Restaurant/Chair.cs` (sin cambios funcionales, revisada), más el test EditMode nuevo `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs`. No se tocó arte, escenas, prefabs, ni posiciones R15.

## Verificación en código

- **Hallazgo 5 (audit 5, verificado):** `SellObject` reembolsaba `furnitureData.sellPrice` sin tope (`BuildManager.cs`, antes línea 835-839 del audit; ahora `BuildManager.cs:1010-1015`). Riesgo real confirmado: si `sellPrice > cost`, la venta generaba ganancia.
- **Hallazgo 6 (audit 6, verificado):** al mover una mesa, `StartMovingObject` hacía `UnlinkAllChairs()` (`BuildManager.cs:731-738` antes) y al confirmar `TryPlaceObject` solo hacía `AutoDetectAdjacentChairs()` en la nueva posición (`BuildManager.cs:852-859` antes). Las sillas de la posición anterior quedaban desvinculadas sin re-evaluación; al cancelar se re-detectaba por proximidad, no se restauraba la lista original exacta.
- **Hallazgo 7 (pedido):** el informe de auditoría (`Reports/L4_12/AGY/AUDIT_CONSTRUIR.md`) solo contiene hallazgos 1-6; no existe un “Hallazgo 7” adicional. Se tomó como instrucción de verificación: se corrigió lo verificado (5 y 6) y se deja constancia explícita de que no hay un hallazgo 7 de código en ese informe. Hallazgos 1-4 del audit quedaron fuera de este alcance (1 y 4 no estaban en el fix anterior; 2 y 3 sí fueron cubiertos por `FIX_CONSTRUIR.md`).

## Cambios aplicados

### 5) Reembolso de venta limitado al costo de compra
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1010-1015`
  - `SellObject(GridObject obj)` ahora calcula:
    - `int refund = Mathf.Clamp(obj.furnitureData.sellPrice, 0, obj.furnitureData.cost);`
  - La venta nunca reembolsa más que el costo pagado por el mueble (`FurnitureSO.cost`), incluso si `sellPrice` está mal configurado por encima del costo.

### 6) Movimiento de mesa: sillas antiguas limpias y cancelación exacta
- `Assets/_Projet/Scripts/Building/BuildManager.cs:50`  
  - Nuevo estado privado: `movingTableOriginalChairs` (snapshot de sillas originales de la mesa en movimiento).
- `Assets/_Projet/Scripts/Building/BuildManager.cs:717-739`
  - `StartMovingObject(...)` limpia el snapshot y, si el objeto es una `Table`, captura las sillas originales (`tbl.chairs`) antes de `UnlinkAllChairs()`. Mantiene la lógica existente de bloqueo/ocultado/desregistro.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:562-599`
  - `RestoreMovingTableOriginalChairs(Table table)`: restaura vínculos originales; si no hay snapshot usa `AutoDetectAdjacentChairs()` como fallback defensivo.
  - `ReevaluateChairsLeftBehindAfterTableMove(Table movedTable)`: tras confirmar movimiento, recorre las sillas originales; conserva las que quedaron vinculadas a la mesa movida en su nueva posición y, para las que quedaron atrás, las desvincula limpiamente (`UnregisterChair`/`attachedTable = null`) y llama a `chair.AutoDetectAdjacentTable()` para dejar su estado/rostro consistente y permitir re-asociación válida si hay otra mesa.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:903-923`
  - `TryPlaceObject()`: al confirmar movimiento de mesa hace `AutoDetectAdjacentChairs()` en la nueva posición y luego `ReevaluateChairsLeftBehindAfterTableMove(table)`. Limpia `movingTableOriginalChairs` al finalizar un movimiento confirmado.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1203-1233`
  - `CancelSelection()`: si se cancelaba una mesa movida, ya no solo re-detecta por proximidad; ahora llama a `RestoreMovingTableOriginalChairs(table)`, recuperando exactamente las sillas originales. Limpia snapshot/restoreSupports y estado de movimiento.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1101-1112` y `Assets/_Projet/Scripts/Building/BuildManager.cs:1184-1195`
  - `StoreObject(...)` (cuando almacena el objeto en movimiento) y `SellCurrentMovingObject()` (venta exitosa) limpian `movingTableOriginalChairs` para evitar estado stale.
- `Assets/_Projet/Scripts/Restaurant/Table.cs:586-625`
  - Nuevo método público `RestoreChairLinks(IList<Chair> originalChairs)`: desvincla estado actual (`UnlinkAllChairs(reparent:false)`) y re-vincula exactamente las instancias originales en orden, con null-safety (`null`/`IsBeingDestroyed`), evitando duplicados y respetando `Capacity`. Recalcula facing (`UpdateChairFacing`) y `RebindChairsToSlots()`.

### 7) Chair.cs
- `Assets/_Projet/Scripts/Restaurant/Chair.cs` revisado: no requirió cambios para estos hallazgos; su API existente (`AutoDetectAdjacentTable`, `UnregisterChair`, `attachedTable`) se reutiliza desde `BuildManager`/`Table`.

## Test EditMode nuevo

- `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs`
  - `SellObject_ClampsRefundToPurchaseCost_WhenSellPriceIsHigher` (hallazgo 5): coloca un mueble con `cost=100` y `sellPrice=500`, vende y verifica que solo se reembolsa 100.
  - `MoveTable_LeavesBehindOldChairsCleanly_AndLinksAdjacentChairsAtNewPosition` (hallazgo 6, confirmar): mueve una mesa; las sillas originales que quedaron atrás quedan con `attachedTable == null` y fuera de la mesa, y la silla adyacente en la nueva posición queda vinculada.
  - `CancelMovingTable_RestoresExactlyOriginalChairs` (hallazgo 6, cancelar): mueve una mesa y cancela; la mesa recupera exactamente la misma lista/orden de sillas originales y la silla ajena a la nueva posición no queda vinculada.

Convenciones del test: EditMode, `#if UNITY_EDITOR`, NUnit, setup/teardown con limpieza de objetos creados y restauración de singletons estáticos; usa miembros públicos y reflexión `BindingFlags.Public | BindingFlags.NonPublic` solo para campos/singletons de test (sin InternalsVisibleTo). No ejecuta Unity runtime/PlayMode.

## Verificación de código (estática)

- No se ejecutó Unity ni tests (pedido).
- Revisión de referencias/usings afectadas:
  - `BuildManager.cs` conserva sus `using` existentes y no requiere nuevos.
  - `Table.cs` usa `System.Collections.Generic.IList` con fully-qualified name en la firma nueva (no requiere agregar using).
  - Test nuevo incluye `using` explícitos de Building/Economy/Managers/Restaurant/Save/ScriptableObjects y NUnit/Reflection.
- Cambios limitados a los 3 scripts solicitados + test nuevo + este informe.

## Restricciones respetadas

- Sin `git commit/push/reset/checkout/clean/stash/add`.
- Sin borrar archivos, sin instalar paquetes, sin tocar arte ni escenas.
- Sin cambios de firmas públicas existentes (solo se agregó un método público nuevo en `Table`: `RestoreChairLinks`).
- Sin cambios de posiciones/layout de cocina R15.
- No se ejecutó Unity.
