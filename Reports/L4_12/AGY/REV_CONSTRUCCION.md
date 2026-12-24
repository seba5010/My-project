# REV_CONSTRUCCION — Revisión de código del modo construcción (Antigravity)

**Objeto (solo lectura):** `Assets/_Projet/Scripts/Building/BuildManager.cs`  
**Fuente de los 3 arreglos esperados:** `Reports/L4_12/AGY/QA_CONSTRUCCION.md`  
**Archivos relacionados revisados:** `GridManager.cs`, `GridObject.cs`, `Table.cs`, `Chair.cs`, `CustomerController.cs`, `BuildUI.cs`  
**Método:** revisión de código estática contra código real, línea por línea.  
**Estado:** solo lectura — **ningún archivo fue editado, movido ni borrado.** Ningún commit de git.

Escala de gravedad usada: Crítica / Alta / Media / Baja / N/A (ausente o ya corregido).

---

## 1. Veredicto general

**No se encontraron hallazgos reales que requieran corrección.**

Los 3 arreglos de Antigravity están implementados correctamente en código real, con las comprobaciones de guardia y limpiezas esperadas. Los 4 escenarios de regresión buscados se verificaron uno por uno y se declaran como **falsos positivos** (sección 3). No se sugiere modificación de `BuildManager.cs` ni de ninguno de los archivos relacionados.

---

## 2. Estado de los 3 arreglos esperados

### Arreglo 1 — No colocar/rotar mobiliario sobre cliente activo (`HasCustomerInFootprint`)

**Veredicto:** implementado correctamente.  
**Gravedad:** N/A (ya corregido en código).  
**Corrección sugerida:** ninguna.

| Comprobación | Archivo:línea | Qué hace |
|---|---|---|
| Detección de cliente en la huella | `Assets/_Projet/Scripts/Building/BuildManager.cs:L449-468` | `HasCustomerInFootprint` recorre clientes activos, salta `customer == null` o `!customer.isActiveAndEnabled`, y compara `grid.WorldToGrid(customer.transform.position)` y `customer.assignedChair.gridPosition` contra las celdas objetivo. No depende de referencias destruidas. |
| Fantasma de colocación | `BuildManager.cs:L866-867` | `UpdateGhostPosition` integra `customerInFootprint = !isFloor && HasCustomerInFootprint(...)` en `isCurrentPosValid`. |
| Colocación final | `BuildManager.cs:L924-928` | `TryPlaceObject` re-chequea `HasCustomerInFootprint` sobre el mueble a colocar y retorna `false` si hay cliente en la huella. |
| Rotación de mueble existente | `Assets/_Projet/Scripts/Building/GridObject.cs:L211-245` | `TryRotate` valida `customerInFootprint` (L230-231); si falla, rechaza la rotación, restaura la rotación previa y re-registra en la grilla. |

### Arreglo 2 — `SellObject` sobre `movingObject` (limpieza simétrica a `StoreObject`)

**Veredicto:** implementado correctamente.  
**Gravedad:** N/A (ya corregido en código).  
**Corrección sugerida:** ninguna.

| Comprobación | Archivo:línea | Qué hace |
|---|---|---|
| Entrada y guarda de sillas | `BuildManager.cs:L1062-1108` | `SellObject` marca `RemovalPending = true` (L1101); lista de sillas `movingObject == obj ? movingTableOriginalChairs : tbl.chairs` (L1105), clonado antes de `UnlinkAllChairs` (L1107). |
| Limpieza de estado de movimiento | `BuildManager.cs:L1130-1141` | Cuando `movingObject == obj`: limpia `restoreSupports`, `movingTableOriginalChairs`, pone `movingObject = null`, `selectedFurniture = null`, destruye el fantasma. |
| Destrucción y reevaluación | `BuildManager.cs:L1145-1146` | `DestroyBuildObject(obj.gameObject)` luego `ReevaluateReleasedChairs(releasedChairs)`. |
| Simetría con `StoreObject` | `BuildManager.cs:L1166+` | `StoreObject` usa el mismo patrón (L1196 `movingObject == obj ? movingTableOriginalChairs : tbl.chairs`, misma limpieza y `ReevaluateReleasedChairs` al final de su cuerpo). |
| Venta del mueble en movimiento | `BuildManager.cs:L1290-1329` | `SellCurrentMovingObject()` copia `movingTableOriginalChairs` antes de limpiar (L1310-1312) para no perder las sillas al reevaluar; en fallo llama `CancelSelection()` (L1327). |
| Cancelación | `BuildManager.cs:L1331-1363` | `CancelSelection` reactiva el mueble, `RegisterWithGrid()`, `UpdateWorldPosition()`, restaura soportes y sillas, y deja `movingObject = null`. |
| Guardia de sillas liberadas | `BuildManager.cs:L1155-1164` | `ReevaluateReleasedChairs` salta `chair == null`, `chair.IsBeingDestroyed` y `!chair.gameObject.activeInHierarchy` antes de `AutoDetectAdjacentTable`. |

### Arreglo 3 — Solapamiento de pisos multicelda en `IsFloorPlacementAreaValid` (AABB completo)

**Veredicto:** implementado correctamente.  
**Gravedad:** N/A (ya corregido en código).  
**Corrección sugerida:** ninguna.

| Comprobación | Archivo:línea | Qué hace |
|---|---|---|
| AABB completo | `BuildManager.cs:L2777-2815` | `IsFloorPlacementAreaValid` compara `origin.x < obj.gridPosition.x + objSizeX && origin.x + sizeX > obj.gridPosition.x` (idem Y) con `obj.CurrentSizeX`/`obj.CurrentSizeY` y `obj.gridPosition` (L2802-2807), así un piso existente de más de 1x1 con origen fuera del rango sigue bloqueando por solapamiento de huella. |
| Exclusiones | `BuildManager.cs:L2800` | Salta `obj == null`, `obj == movingObject` y `obj.IsBeingDestroyed`. |
| Celdas válidas | `BuildManager.cs:L2786-2793` | Rechaza celdas nulas, bloqueadas (`!isUnlocked`) o con obstáculo estático (`category == Pared`). |
| Tamaño rotación-aware | `Assets/_Projet/Scripts/Building/GridObject.cs:L32-62` | `CurrentSizeX`/`CurrentSizeY` intercambian ancho/alto según `rotationDegrees % 180`, y respetan `SurfaceHost`/`SocketSurfaceHost`. |

---

## 3. Falsos positivos declarados (regresiones buscadas y descartadas)

Cada escenario se verificó contra código real; **no son hallazgos** y se descartan explícitamente.

### FP-1 — Detección de cliente demasiado amplia que impida colocar cualquier mueble

**Veredicto:** DESCARTADO.  
**Motivo:** la detección es estrictamente por-celda del cliente (`grid.WorldToGrid(customer.transform.position)`) más la celda de su silla asignada (`customer.assignedChair.gridPosition`). No hay detección por radio, área amplia ni por todos los clientes a la vez.  
**Soporte:** `BuildManager.cs:L449-468`; `GridObject.cs:L230-231`.  
**Impacto:** ninguno — no hay regresión de "no se puede colocar nada".

### FP-2 — Detección que dependa de objetos destruidos o referencias nulas

**Veredicto:** DESCARTADO.  
**Motivo:** `HasCustomerInFootprint` salta clientes nulos o inactivos; `ReevaluateReleasedChairs` (L1161) y `ReevaluateChairsLeftBehindAfterTableMove` (L645) guardan contra `null`, `IsBeingDestroyed` e `!activeInHierarchy`; `CustomerController.ReleaseTableReference` hace null-check de `assignedChair` antes de `SetOccupied(false)` y lo nula después (L1379-1394); `CustomerController.OnDestroy` (L1368-1377) guarda `RuntimeLifecycle.IsQuitting`; `GridObject.OnDestroy` (L249) setea `IsBeingDestroyed` y llama `UnregisterFromGrid`.  
**Soporte:** `BuildManager.cs:L1155-1164, L638-664`; `Assets/_Projet/Scripts/Customers/CustomerController.cs:L1368-1394`; `GridObject.cs:L249`.  
**Impacto:** ninguno.

### FP-3 — Mover y soltar mueble en su propio lugar falle

**Veredicto:** DESCARTADO.  
**Motivo:** `GridObject.TryRotate` usa `ignoreObject=this` en `IsAreaAvailable` y re-registra tras rotar; `CancelSelection` restaura el mueble, re-registra en grilla y recupera posición y enlaces (L1331-1363); `IsFloorPlacementAreaValid` salta `movingObject` (L2800).  
**Soporte:** `GridObject.cs:L211-245`; `BuildManager.cs:L1331-1363, L2800`.  
**Impacto:** ninguno.

### FP-4 — Vender mientras se mueve: reembolso doble o celda queda ocupada

**Veredicto:** DESCARTADO.  
**Motivo:** `SellObject` protege con `obj.RemovalPending` (L1064) y el reembolso está acotado `Mathf.Clamp(sellPrice, 0, cost)` (L1119). Al vender el mueble en movimiento: `movingObject = null` (L1134), `DestroyBuildObject(obj.gameObject)` (L1145), `ReevaluateReleasedChairs` (L1146). `SellCurrentMovingObject` limpia estado tras éxito (L1306-1322) y llama `CancelSelection` en fallo (L1327). `UnregisterFromGrid` se ejecuta antes de destruir (L1128), así la celda no queda ocupada.  
**Soporte:** `BuildManager.cs:L1062-1148, L1290-1329`.  
**Impacto:** ninguno — no hay reembolso doble ni celda huérfana.

---

## 4. Observación fuera del alcance de los 3 arreglos (no es defecto confirmado)

`SellObject` bloquea la venta de un `KitchenWorkSurface` con aparatos montados y avisa al jugador (`BuildManager.cs:L1066-1075`), mientras `StoreObject` no repite esa comprobación (`BuildManager.cs:L1170-1177`). Es una asimetría entre vender y almacenar; **no se clasifica como defecto de los 3 arreglos de Antigravity ni como regresión de ellos**, y se deja a criterio del dueño decidir si `StoreObject` debería aplicar la misma restricción. No se propone cambio en este reporte.

---

## 5. Conclusión y recomendación

Los 3 arreglos de Antigravity (`HasCustomerInFootprint`, limpieza simétrica de `SellObject` sobre `movingObject`, y AABB completo en `IsFloorPlacementAreaValid`) están presentes y correctos en código real, con las comprobaciones de nulo/destruido, re-registro en grilla y re-evaluación de sillas correspondientes. Las 4 regresiones buscadas son falsos positivos declarados.

**Recomendación:** no modificar ningún archivo. Este reporte cubre el deliverable único pendiente de la tarea `TAREA_REV_CONSTRUCCION`. No se ejecutó Unity Editor ni Test Runner (revisión estática únicamente, de acuerdo con las restricciones de la tarea).

---
*Fin del reporte. Solo lectura.*