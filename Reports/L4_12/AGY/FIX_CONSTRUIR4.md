# FIX_CONSTRUIR4 — pass63 (BuildManager / movimiento de mesas)

## Contexto
- No se ejecutó Unity (pedido explícito).
- Fallos analizados desde:
  - `Reports/L4_12/pass63/editmode.xml`
  - `Reports/L4_12/pass63/tests.log`
- Restricción respetada: solo se editaron
  - `Assets/_Projet/Scripts/Building/BuildManager.cs`
  - `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs`
- No se tocó `SuperficiesEditModeTests.cs`, ni arte, ni escenas, ni git.

## Fallos de pass63 (3)

### 1) `SuperficiesEditModeTests.MovingTable_DetachesSurfaceObject_BeforeRelocating`
- Error: `Colocar la mesa no debe re-emparentar el objeto desvinculado. Expected: null But was: < <empty> >`
- Stack: `Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs:302`
- Causa real (código): al confirmar el movimiento (`TryPlaceObject`) se llamaba `RemountPendingSupportsIfAny()` para cualquier objeto movido. `RememberSupports()` captura ocupantes de `FurnitureSocketHost` (incluye mesas), por lo que al recolocar una **mesa** (host no-`KitchenWorkSurface`) el microondas desvinculado se volvía a montar. Esto contradice el diseño original: mover una mesa desacopla sus objetos apoyados y quedan `AwaitingSurface` sin remontarse.

**Corrección (código, mínima):** el remonte automático tras confirmar movimiento/almacenar-vender un objeto en movimiento se aplica **solo** cuando el host es `KitchenWorkSurface` (mesón con aparatos). Para mesas y otros `FurnitureSocketHost` se conserva el comportamiento original (sin remonte al confirmar).
- `Assets/_Projet/Scripts/Building/BuildManager.cs:917-928` (`TryPlaceObject`): remonta solo si `gridObj is KitchenWorkSurface`; si no, `restoreSupports.Clear()` (confirmación de movimiento = no remontar).
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1123-1131` (`StoreCurrentMovingObject`): remonta solo si `target is KitchenWorkSurface`; si no, no remonta y conserva `restoreSupports` para que `CancelSelection()` pueda restaurar si el guardado falla.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1148-1156` (`SellCurrentMovingObject`): remonta solo si `target is KitchenWorkSurface`; si no, no remonta y conserva `restoreSupports` para que `CancelSelection()` pueda restaurar si la venta falla.

**Nota de compatibilidad (decisión del usuario):** la decisión pedía limitar remonte/guardado al caso `KitchenWorkSurface`. Para no romper `SuperficiesEditModeTests.CancelMove_RestoresSocketOccupant` (pasaba en pass63 y espera que cancelar movimiento de una mesa restaure el ocupante), se mantuvo `RememberSupports()`/restauración de cancelación (`CancelSelection`, `BuildManager.cs:1180-1200`) y se limitó el **remonte en confirmación** (place/store/sell-moving) a `KitchenWorkSurface`. Resultado: mesa movida -> se desacopla al mover, **no** se remonta al confirmar, pero sí se restaura al cancelar (comportamiento original observado por los tests existentes).

### 2) `BuildManagerSellRefundAndTableMoveEditModeTests.MoveTable_LeavesBehindOldChairsCleanly_AndLinksAdjacentChairsAtNewPosition`
- Error: `La silla de la nueva posición debe colocarse. Expected: True But was: False`
- Stack: `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs:175` (pass63)

### 3) `BuildManagerSellRefundAndTableMoveEditModeTests.CancelMovingTable_RestoresExactlyOriginalChairs`
- Error: `La silla de la nueva posición debe colocarse. Expected: True But was: False`
- Stack: `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs:221` (pass63)

**Causa real (test):** ambas pruebas colocaban `newLeftChairPos` en `(13,5)`. Esa celda es la puerta interior cocina↔comedor y queda bloqueada por `BuildManager.IsDiningDoorwayCell/BlocksRestrictedPassage` (`x == 13 && y >= 5 && y <= 7`) — ver `Assets/_Projet/Scripts/Building/BuildManager.cs:410-417` y `388-401`. Por eso `PlaceAt()` devolvía `false` antes de llegar a la lógica de mover/cancelar mesa. No es un bug del código de movimiento; es un montaje inválido del test.

**Corrección (test):** se movió la silla de "nueva posición" a `(16,5)`, que sigue siendo adyacente al destino de la mesa `(14,5)` (2x2 ocupa hasta x=15, por lo que `(16,5)` es vecino derecho) y no cae en puerta/corredor ni en zona bloqueada.
- `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs:167-168`
- `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs:214-215`

## Avisos de `tests.log`
- `tests.log` muestra muchos avisos de metadatos `.meta` corruptos/sin GUID (avatares/UI/serving, líneas ~256-445 del log). Son problemas de assets/meta preexistentes del entorno, no relacionados con estos cambios de C#.

## Verificación esperada (sin ejecutar Unity aquí)
- `SuperficiesEditModeTests.MovingTable_DetachesSurfaceObject_BeforeRelocating`: al recolocar mesa, ya no se remonta el ocupante de socket (solo se remonta en `KitchenWorkSurface`).
- `CancelMove_RestoresSocketOccupant` (Superficies, ya pasaba): mantiene restauración al cancelar porque `CancelSelection` sigue aplicando `restoreSupports`.
- Los dos tests de `BuildManagerSellRefundAndTableMoveEditModeTests` ya no usan la celda de puerta `(13,5)` y pueden colocar la silla adyacente al destino.

## Archivos tocados
- `Assets/_Projet/Scripts/Building/BuildManager.cs` (líneas 917-927, 1123-1132, 1149-1158)
- `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs` (líneas 167-168, 214-215)
- `Reports/L4_12/AGY/FIX_CONSTRUIR4.md` (este reporte)
