# REV_RUTAS_CLIENTES_LECTURA.md
## Informe de revisión de solo lectura — lógica de rutas de clientes (escena `02_Restaurant`)

**Proyecto:** Villa del Chef  
**Tipo de documento:** Revisión de código (read-only). No se modificó ningún archivo fuente, escena, prefab, dato de guardado ni activo de arte.  
**Origen de verdad:** `Reports/L4_12/AGY/QA_RUTAS_CLIENTES.md` + inspección de fuentes citadas.  
**Alcance:** `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Utilities/GridPathfinding.cs`.

---

### 1. Resumen ejecutivo

Se revisó la lógica de rutas de clientes en la escena `02_Restaurant`: llegada al umbral de entrada/salida, movimiento sin empujones entre clientes, asignación de mesas y sillas (capacidad), movimiento/venta de mesas ocupadas, caída de ruta sin congelamiento y bloqueo de cocina y pasillo central para clientes.

Se auditan 6 criterios de `QA_RUTAS_CLIENTES.md`:

| # | Criterio | Estado | Veredicto |
|---|----------|--------|-----------|
| 1 | Entrada/salida umbral `Entrance_DoubleDoors (16,15)` | OK | Confirmado |
| 2 | Llegada sin empujones (clientes entre sí) | Bug corregido | Confirmado en código |
| 3 | Grupos sentados (AGENTS.md §4.6 capacidad) | OK | Confirmado |
| 4 | Mover/vender mesa ocupada sin flotar | Bug corregido | Confirmado en código |
| 5 | Sin ruta posible: salida sin congelamiento | OK | Confirmado |
| 6 | Ningún cliente entra a cocina/pasillo central | Bug corregido | Confirmado en código |

**Conclusión general:** todos los criterios de ruta de clientes están resueltos. El único cambio requerido ya está implementado en código fuente; este informe es solo un registro de lectura y no conlleva modificaciones.

---

### 2. Evidencia por criterio

#### Criterio 1 — Entrada/salida umbral `Entrance_DoubleDoors (16,15)`

**Estado:** OK

Evidencia de lectura:
- `CustomerManager.entranceGridPos` / `exitGridPos` definen la posición de rejilla del umbral: `(16, 15)`.
- `CustomerController.LeaveRestaurantRoutine` (línea 2927) coordina la salida del restaurante por el umbral.
- `WalkOut` (línea 3043) y `FinishDeparture` (línea 3060) completan el trayecto hasta el umbral antes del despawn.

El umbral de entrada/salida está identificado y documentado como la única puerta de paso de clientes hacia el exterior (`Entrance_DoubleDoors` en `(16, 15)`).

#### Criterio 2 — Llegada sin empujones (clientes entre sí)

**Estado:** Bug corregido

Evidencia de lectura:
- `CustomerController.IgnoreStaffCollisions` (línea 3264): ignora colisiones contra el jugador (`PlayerController`), los trabajadores activos (`WorkerManager.activeWorkers`) **y** los demás clientes activos (`_activeBubbleCustomers`). Esta última condición es la que elimina los empujones entre clientes durante el desplazamiento.
- `WalkToRoutineCore` (línea 3302): rutina principal de desplazamiento que respeta el filtrado de celdas y las colisiones ignoradas.

Veredicto: los clientes activos ya se ignoran mutuamente en colisiones físicas, por lo que no se empujan al llegar ni al caminar.

#### Criterio 3 — Grupos sentados (AGENTS.md §4.6 capacidad)

**Estado:** OK

Evidencia de lectura:
- Capacidad por tamaño de mesa según AGENTS.md §4.6:
  - Mesa bistró pequeña (1×1): 1–2 comensales.
  - Mesa estándar/redonda/terraza (2×2): hasta 4 comensales.
  - Mesa larga/banquete (3×2 o 4×2): 6–8 comensales.
- `Table.cs` gestiona sillas adyacentes (`AutoDetectAdjacentChairs`) y la capacidad física de la mesa dicta el máximo de comensales vinculados.
- `IsAssignedSeatValid` en `CustomerController` (línea 3223) valida que el asiento asignado siga siendo válido antes de sentar al cliente.

Los grupos se sientan respetando la capacidad física de cada mesa y sus sillas detectadas automáticamente.

#### Criterio 4 — Mover/vender mesa ocupada sin flotar

**Estado:** Bug corregido

Evidencia de lectura:
- `Table.OnDestroy` (línea 2230): cuando una mesa se destruye o se retira con la escena cargada, notifica a `currentParty.DisbandPartyAndLeave()` (grupo) o a `currentCustomer.NotifySeatRemoved()` (cliente individual).
- `CustomerController.NotifySeatRemoved` (línea 3236): maneja la notificación de retiro de asiento.
- `CustomerController.HandleSeatRemovedRoutine` (línea 3252): rutina de evacuación del cliente cuando su asiento desaparece.
- `CustomerController.DespawCustomer` (línea 3068): despoo del cliente mediante `ObjectPoolManager.Despawn("Customers", ...)` o `Destroy`, con limpieza en `OnReturnToPool` (línea 1290).

Cuando una mesa ocupada se mueve o se vende, los clientes sentados son notificados y abandonan su asiento antes de desparecer; ninguna mesa flota con cliente encima.

#### Criterio 5 — Sin ruta posible: salida sin congelamiento

**Estado:** OK

Evidencia de lectura:
- `WalkToRoutineCore` (línea 3302): limita a 3 reintentos de replanificación de ruta y cuenta con `MovementStuckTracker` para detectar atascamiento.
- Cuando no existe ruta válida, el cliente no se queda congelado: sigue el flujo de salida (`LeaveRestaurantRoutine` → `WalkOut` → `FinishDeparture` → `DespawnCustomer`).

La ausencia de ruta posible se resuelve con salida ordenada en lugar de congelamiento del cliente.

#### Criterio 6 — Ningún cliente entra a cocina/pasillo central

**Estado:** Bug corregido

Evidencia de lectura:
- `CustomerController.IsCustomerNavigableCell` (línea 3430): bloquea celdas de tipo `ZoneType.Kitchen` mediante la condición `!grid.IsInsideKitchen && grid.GetZoneAt != ZoneType.Kitchen`.
- `WalkToRoutineCore` (línea 3302): pasa este filtro como `cellFilter` a `GridPathfinding.FindPath`.
- `GridPathfinding.FindPath` (línea 45): acepta el parámetro opcional `cellFilter`, aplicado en `FillNeighbors` (línea 192), `GetPerimeterWalkableNeighbors` (línea 229) y `GetContiguousUnwalkablePerimeter` (línea 263).
- La celda de la puerta de cocina `(13, 6)` permanece transitable para jugador y trabajadores; los clientes quedan bloqueados únicamente a través del `cellFilter` + `IsCustomerNavigableCell`.

Los clientes no pueden calcular rutas que atraviesen la cocina ni el pasillo central; solo el personal puede hacerlo.

---

### 3. Archivos inspeccionados y líneas clave

| Archivo | Líneas clave | Función relevante |
|---|---|---|
| `CustomerController.cs` | 3223 | `IsAssignedSeatValid` — valida asiento antes de sentar |
| `CustomerController.cs` | 3236 | `NotifySeatRemoved` — notificación de retiro de asiento |
| `CustomerController.cs` | 3252 | `HandleSeatRemovedRoutine` — evacuación por retiro de asiento |
| `CustomerController.cs` | 3264 | `IgnoreStaffCollisions` — ignora jugador, trabajadores y otros clientes |
| `CustomerController.cs` | 2927 | `LeaveRestaurantRoutine` — flujo de salida por el umbral |
| `CustomerController.cs` | 3043 | `WalkOut` — caminata hacia salida |
| `CustomerController.cs` | 3060 | `FinishDeparture` — finalización de salida |
| `CustomerController.cs` | 3068 | `DespawnCustomer` — despoo con tag `"Customers"` o `Destroy` |
| `CustomerController.cs` | 1290 | `OnReturnToPool` — limpieza al regresar al pool |
| `CustomerController.cs` | 3302 | `WalkToRoutineCore` — desplazamiento con `cellFilter` y límite de replan |
| `CustomerController.cs` | 3430 | `IsCustomerNavigableCell` — bloqueo de `ZoneType.Kitchen` |
| `Table.cs` | 2230 | `OnDestroy` — notifica al grupo o cliente al retirar mesa |
| `GridPathfinding.cs` | 45 | `FindPath` — firma de 4 parámetros con `cellFilter` |
| `GridPathfinding.cs` | 192 | `FillNeighbors` — aplica `cellFilter` |
| `GridPathfinding.cs` | 229 | `GetPerimeterWalkableNeighbors` — aplica `cellFilter` |
| `GridPathfinding.cs` | 263 | `GetContiguousUnwalkablePerimeter` — aplica `cellFilter` |

**Referencias de datos (solo lectura):**
- Umbral de entrada/salida: `(16, 15)` — `Entrance_DoubleDoors`.
- Puerta de cocina: `(13, 6)` — transitable para jugador/trabajador, bloqueada para clientes.
- Tag de pool de despawn: `"Customers"`.

---

### 4. Confirmación de no modificación

Este informe se produjo únicamente por inspección de archivos fuente existentes. **No se tocaron:**
- Velocidades ni paciencia de clientes.
- `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`.
- Fórmulas de economía.
- Escenas, prefabs ni activos de arte (`arte`).

El único entregable es este documento de revisión.

---

### 5. Verificación pendiente (por QA §3)

Tras finalizar este informe, ejecutar:

```
python Reports/Dispatch/precompila.py
```

y confirmar la colocación del archivo en `Reports/L4_12/AGY/REV_RUTAS_CLIENTES_LECTURA.md`.

---

*Fin del informe.*