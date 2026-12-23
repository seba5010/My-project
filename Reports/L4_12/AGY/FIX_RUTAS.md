# FIX_RUTAS.md — Corrección de rutas de clientes (hallazgos 1, 2, 4)

## Proyecto y alcance

- Proyecto: Villa del Chef (`D:\escritorio\juego creado\My project`)
- Archivo modificado: `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- Hallazgo 3: documentado únicamente, **sin corregir** (pendiente de decisión de diseño sobre capas físicas)
- Política DSH: `workspace-write`; sin ejecutar Unity, sin git commit/push/reset/checkout/clean/stash/add, sin tocar arte/escenas/QuestSO original, sin cambiar SaveData ni fórmulas de precios/tiempos.

---

## Hallazgo 1 — Entrada/salida convergen en (16,15); fallo de salida despawnea in situ

### Verificación en código

- `LeaveRestaurantRoutine` (~línea 2574–2591) llama a `WalkToRoutine(exitGridPos)`; si `!reachedExit` solo emitía un `Debug.LogWarning` y proseguía a `DespawnCustomer()`.
- `DespawnCustomer` (~línea 2593) desactiva/destruye el GameObject en su posición actual, sin teletransporte pero sin intentar alternativas de salida.
- El umbral de salida canónico es `(16,15)` (`Entrance_DoubleDoors` en `02_Restaurant.unity`).

### Cambio realizado

Se agregó `WalkToExitAdjacentRoutine(out bool reachedExit)` (después de `WalkToRoutine`, ~línea 2792) que prueba las 4 celdas walkables adyacentes al umbral de salida:

- `(16,14)`, `(16,16)`, `(15,15)`, `(17,15)`

Flujo actualizado en `LeaveRestaurantRoutine`:

1. `WalkToRoutine(exitGridPos)` — intento directo a `(16,15)`.
2. Si falla → `WalkToExitAdjacentRoutine` reintenta con cada vecino walkable.
3. Si ningún vecino funciona → `Debug.LogWarning` y `DespawnCustomer()` en sitio (sin teletransporte).

### Estado

✅ Corregido.

---

## Hallazgo 2 — Collider sólido al caminar/salir bloquea al Player/Worker

### Verificación en código

- `EnsureNavigationPhysics` (~línea 2680) pone `RigidbodyType2D.Dynamic` y `CircleCollider2D.isTrigger = false`.
- `ExitSeatedPose` (~línea 2489) devolvía a `isTrigger = false` al levantarse de la silla.
- Al sentarse (`SeatAtAssignedChair`, ~línea 1221–1229) se usa `RigidbodyType2D.Kinematic` + `isTrigger = true`.
- No hay callbacks `OnCollisionEnter2D`/`OnTriggerEnter2D` en `CustomerController.cs`, por lo que cambiar a trigger no rompe lógica de colisión existente.
- `GridManager.Instance.IsWalkable(x,y)` (línea 331) solo consulta `cells[x,y].isWalkable`; no usa capas físicas.

### Cambio realizado

- `EnsureNavigationPhysics`: `feet.isTrigger = true` (mientras camina/sale).
- `ExitSeatedPose`: `leavingCol.isTrigger = true` (se mantiene trigger al salir).

Razonamiento: el cliente no necesita collider sólido para navegar (la grilla ya gestiona walkability); el trigger evita que empuje o bloquee al Player/Worker. Al sentarse ya se usaba este mismo esquema (kinematic + trigger), por lo que es consistente.

### Estado

✅ Corregido.

---

## Hallazgo 4 — WalkToRoutine falla ante mueble movido; no hay replan extra antes de cancelar

### Verificación en código

- `WalkToRoutine` (~línea 2718) hace hasta 3 reintentos internos con espera 0.3 s entre ellos.
- En el flujo de mesa (`TakeSeatRoutine`, ~línea 1184–1208), si `!reachedChair` se cancela la reserva y se despawnea inmediatamente tras el primer intento fallido de `WalkToRoutine(chairGrid)`.
- No hay espera ni segundo intento antes de liberar la reserva de la mesa.

### Cambio realizado

En `TakeSeatRoutine`, tras el primer `!reachedChair`:

1. `WaitForSeconds(0.5f)` — da tiempo a que un mueble/persona transitoria se mueva.
2. Segundo `WalkToRoutine(chairGrid)` — replanificación una vez más.
3. Si el reintento falla → cancela reserva, libera silla, camina a salida y despawnea (comportamiento original, regla crítica FASE 7.0.2: nunca teletransportar).
4. Si el reintento tiene éxito → `reachedChair = true` y se continúa con `SeatAtAssignedChair()`.

### Estado

✅ Corregido.

---

## Hallazgo 3 — Detección de Player/Worker por capas LayerMask (solo documentado)

### Verificación pendiente

No se confirmó uso de `LayerMask`, `Physics2D.IgnoreCollision` ni tags `"Player"`/`"Worker"` directamente en `CustomerController.cs` para la detección de clientes entre sí o con el personal. El buffer `_stallOverlapBuffer` usa `ContactFilter2D.noFilter` (sin filtro de capa).

### Decisión

**No corregido en este cambio.** Requiere análisis de diseño separado:

- ¿Se debe usar `LayerMask` para filtrar Player/Worker en el overlap de stalled?
- ¿O se prefiere seguir confiando en la grilla (`IsWalkable`) para evitar colisiones cliente-cliente?

Se deja como pendiente para que el equipo de diseño defina si se añade filtrado por capa o tag en una futura iteración.

### Estado

⏳ Pendiente (documentado, sin corrección).

---

## Resumen de cambios en CustomerController.cs

| Ubicación | Cambio | Hallazgo |
|-----------|--------|----------|
| `ExitSeatedPose` (~línea 2500) | `leavingCol.isTrigger = true` (antes `false`) + comentario H2 | H2 |
| `EnsureNavigationPhysics` (~línea 2715) | `feet.isTrigger = true` (antes `false`) + comentario H2 | H2 |
| `LeaveRestaurantRoutine` (~línea 2579–2584) | Reintento con `WalkToExitAdjacentRoutine` antes de despawnear | H1 |
| Nueva corrutina `WalkToExitAdjacentRoutine` (~línea 2792) | Prueba 4 celdas adyacentes a `(16,15)` | H1 |
| `TakeSeatRoutine` (~línea 1188–1217) | Espera 0.5 s + segundo `WalkToRoutine` antes de cancelar reserva | H4 |

---

## Archivos no tocados (pendiente de inspección futura)

- `CustomerManager.cs`, `BuildManager.cs`, `DoorController.cs` — no modificados; solo se consultó vía auditoría previa.
- Cualquier archivo fuera de la lista editable de la tarea — documentado como pendiente, no tocado.
