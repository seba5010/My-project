# Auditoría — Movimiento de comensales (solo lectura)

**Alcance (código verificado):** `CustomerController.cs`, `GridPathfinding.cs`, `GridManager.cs`, `Chair.cs`, `Table.cs`, `CustomerManager.cs`, `BuildManager.cs`, `DoorController.cs`, `RestaurantExitDoorTrigger.cs`.  
**Contexto:** lanzamiento solo restaurante (`02_Restaurant`) + intro `03_Prologue`, Android/PC. Sin Unity, sin cambios de código/arte/escenas/QuestSO.

## Hallazgos

### 1) [ALTA] Salida/entrada convergen en una sola celda y el cliente puede atascarse y despawnearse en sitio
- **Evidencia:** `CustomerManager.cs:25-28,73-81` fija entrada/salida en `(16,15)`. `CustomerController.cs:2563-2568` intenta caminar al exit y, si falla, solo registra warning y hace despawn (`DespawnCustomer`) en el lugar; `1184-1208` aplica el mismo patrón al no alcanzar silla (cancelar reserva y luego salir).
- **Escenario:** varios comensales (o un atasco) convergen en `Entrance_DoubleDoors` (16,15); si la ruta falla, el cliente desaparece en sitio en vez de completar salida visible.
- **Arreglo (2 líneas):**
  1. En fallos de salida, reintentar con offsets de celdas adyacentes walkables a (16,15) antes de despawnear.
  2. Despawnear solo al entrar en un radio/trigger válido de salida, no por timeout de ruta.

### 2) [ALTA] Comensales caminando/saliendo son cuerpos físicos sólidos y pueden bloquear jugador/ayudante
- **Evidencia:** `CustomerController.cs:2680-2697` crea `Rigidbody2D` dinámico y `CircleCollider2D` `isTrigger=false` para navegar; `2489-2490` vuelve a poner collider no trigger al salir. Al sentarse sí se vuelve kinemático+trigger (`1221-1229`, `1260-1269`).
- **Escenario:** cliente en pasillo/puerta (16,15) o junto a mesas bloquea físicamente al jugador o al ayudante; sentado no bloquea, pero en tránsito sí.
- **Arreglo (2 líneas):**
  1. Usar capa/`Physics2D.IgnoreCollision` para que clientes en tránsito no bloqueen Player/Worker (o collider trigger + separación suave).
  2. Mantener colisión sólida solo donde sea imprescindible y con prioridad de cesión al detectar actor bloqueado.

### 3) [ALTA] Movimiento por `MovePosition` sin evitación local: depende solo de walkability de grilla y se “atasca” antes de replanificar
- **Evidencia:** `CustomerController.cs:2719-2741` mueve con `MovePosition` hacia centros de celda; solo aborta si la celda deja de ser walkable o si queda estancado (`stalledFor >= 1.5f`, `2741-2757`), luego espera 0.3s y replanifica hasta 3 reintentos (`2708,2763-2769`).
- **Escenario:** dos clientes se bloquean entre sí o contra un collider físico no previsto; quedan parados ~1.5s por nodo/reintento, generando tapón en puerta/pasillo.
- **Arreglo (2 líneas):**
  1. Añadir evitación local (desvío lateral/radio de separación o steering) cuando `OverlapCircle` detecte otro actor.
  2. Replanificar antes (menor stall) y con backoff escalonado, conservando límite global de tiempo.

### 4) [ALTA] Mover muebles durante el tránsito puede romper la ruta; al fallar, el cliente cancela o desaparece
- **Evidencia:** `BuildManager.cs:704-713` impide mover la mesa/silla ocupada o mesa `BlocksBuilding`; no bloquea mover otros muebles del camino. `CustomerController.cs:2720-2727,2763-2771` detecta celda no walkable y reintenta 3 veces; si falla camino a silla cancela reserva y va a salida (`1184-1208`); si falla salida despawnea (`2564-2568`).
- **Escenario:** jugador mueve una mesa/objeto y corta el pasillo de un cliente en camino; el cliente abandona mesa o desaparece en sitio tras agotar reintentos.
- **Arreglo (2 líneas):**
  1. Al colocar/mover objeto, invalidar rutas de clientes activos y forzar recálculo periódico hasta timeout mayor.
  2. Si no hay ruta temporalmente, poner estado “esperando ruta” (sin cancelar reserva) antes de decidir abandono.

### 5) [MEDIA] El destino real es la silla, pero el path termina en perímetro y luego hace snap a la posición de sentado
- **Evidencia:** `GridPathfinding.cs:57-107` resuelve objetivo ocupado por `GridObject` usando vecinos walkables de perímetro. `CustomerController.cs:1180-1182` camina a `chairGrid`; al llegar ejecuta `SeatAtAssignedChair()` y teletransporta a `chair.GetSitPosition()` (`1218-1231`), igual en party (`1250-1271`).
- **Escenario:** silla con mesa/obstáculos alrededor: el cliente llega a celda adyacente y “salta” a la silla, cruzando visualmente el borde del mobiliario.
- **Arreglo (2 líneas):**
  1. Calcular punto de acceso al asiento (celda libre más cercana al `SitPosition`) y caminar hasta él.
  2. Hacer aproximación final corta por interpolación al `SitPosition` en vez de asignación directa de transform.

### 6) [MEDIA] La puerta no bloquea por grid/collider de trigger, pero su celda única concentra congestión física
- **Evidencia:** `GridManager.cs:176-215` no bloquea (16,15) y desbloquea vano `(14..17,16..17)`. `DoorController.cs:113-125` configura `BoxCollider2D` como `isTrigger=true`. `RestaurantExitDoorTrigger.cs:99-103` usa trigger de interacción. Aun así la navegación física de clientes usa collider sólido (`CustomerController.cs:2680-2697`).
- **Escenario:** la puerta no está “cerrada” por colisión sólida del script, pero varios NPCs se amontonan en el mismo nodo (16,15) y se bloquean por colisión entre clientes.
- **Arreglo (2 líneas):**
  1. Definir dos puntos distintos de espera/entrada-salida (o cola lateral) cercanos a (16,15).
  2. Desactivar colisión cliente-cliente en el corredor de puerta o aplicar yield de paso por orden de llegada.

### 7) [INFO] Asignación de silla/mesa evita doble reserva en flujo normal (sin carrera por yields en el mismo tramo)
- **Evidencia:** `CustomerController.cs:1163-1177` selecciona mesa, toma `GetFirstAvailableChair()`, marca silla ocupada y reserva mesa sin `yield` intermedio. `Table.cs:761-785,846-851` valida disponibilidad por `isReserved/needsCleaning/tableState` y sillas no ocupadas; `CustomerPartyController.cs:191-212` elige mesa por capacidad compatible.
- **Escenario:** llegada normal de un cliente: no se observa doble asignación en el mismo frame; el riesgo principal está en congestión/ruta (hallazgos 1-4), no en doble seat.
- **Arreglo (2 líneas):**
  1. Añadir guardia defensiva `if (assignedChair == null || assignedChair.isOccupied) { reintentar/abortar; }` antes de reservar.
  2. Registrar “owner” en la silla (`occupiedBy`) para detectar inconsistencias en depuración.

## Respuesta a la pregunta de movimiento de mesa en camino
- **Mesa/silla objetivo del cliente:** no se puede mover si está reservada/ocupada (`BuildManager.cs:704-713`, `Table.cs:756-760`), por lo que no se rompe una asignación ya tomada por mover esa misma mesa/silla.
- **Otro mueble en la ruta:** sí se puede mover; el cliente replanifica al detectar celda no walkable, pero tras 3 reintentos falla (`CustomerController.cs:2719-2727,2763-2771`). Si iba a la silla: cancela reserva y sale (`1184-1208`); si iba a la salida: se despawnea en sitio (`2564-2568`).
- **Sin evidencia de teletransporte de recuperación:** el código evita snap de escape; el snap existente es solo al sentarse (`1218-1231`).
