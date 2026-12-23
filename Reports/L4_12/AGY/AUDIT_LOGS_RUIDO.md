# AUDIT_LOGS_RUIDO — Ruido de `Debug.Log*` en hot paths de `02_Restaurant`

**Tipo:** Reporte de auditoría (solo lectura, sin edición de código fuente).  
**Ámbito:** `02_Restaurant` gameplay hot paths (`Update`/`LateUpdate`/`FixedUpdate`, corrutinas de bucle, por cliente, por pedido, por tick de reloj, por frame de cocina, flujo normal sin ser errores).  
**Motor:** Unity 2022.3+, C#.  
**Base:** `Assets/_Projet/Scripts/`  
**Salida:** `Assets/_Projet/Reports/L4_12/AGY/AUDIT_LOGS_RUIDO.md`  
**Regla:** Report-only. No se edita ningún archivo `.cs`. Se excluyen subtrees `Editor/`, `Urban/`, `Network/`, logs tras `#if UNITY_EDITOR`, flags de depuración y logs de carga única.

---

## Metodología

Se revisaron los candidatos del grep sobre `Debug.Log*`/`Debug.LogWarning*`/`Debug.LogError*` bajo `Assets/_Projet/Scripts/`. Cada candidato se abrió en su archivo fuente y se clasificó según:

1. **Hot path de `02_Restaurant`**: ¿se ejecuta repetidamente durante el flujo normal de juego (clientes, pedidos, cocina, trabajadores)?
2. **Exclusiones aplicadas**: tras `#if UNITY_EDITOR`, detrás de flag de depuración, carga única/inicio, UI marginal, escena urbana (`05_Vicuna`), tienda interior (`04_ShopInterior`).
3. **Frecuencia estimada**: Alta / Media / Media-baja / Baja / Muy baja, en función de cuántas veces por sesión de juego puede dispararse.

---

## Excluidos (no forman parte de la tabla)

| Motivo | Archivos/áreas |
|--------|---------------|
| Detrás de `#if UNITY_EDITOR` | `Scripts/Managers/PreservationManager.cs` (líneas 249, 315, 676, 705) |
| Carga única / bootstrap / startup | `Core/BootManager.cs`, `Core/GameManager.cs`, `Core/RestaurantBootstrap.cs`, `Core/MiseEnPlacePlanner.cs`, `RestaurantBootstrap.cs`, `GameEvents.cs`, `GridManager.cs` |
| Economía / progresión / capítulos (eventos esporádicos) | `Economy/*`, `Progression/*`, `Narrative/Chapters/*`, `ReviewService.cs` |
| Editor / validación / descubrimiento | `Core/Editor/*`, `Validation/*`, `Core/Discovery/*`, `Core/ObjectPoolManager.cs` |
| Personajes (startup mayormente) | `Characters/*` |
| Urban / red vial (escena `05_Vicuna`) | `Urban/*` (excluido por alcance R37) |
| Network | `Network/*` (excluido por alcance) |

---

## Tabla de candidatos (ordenada por frecuencia estimada descendente)

| # | archivo:linea | mensaje | frecuencia estimada | propuesta |
|---|---------------|---------|---------------------|-----------|
| 1 | `Scripts\Crafting\CraftingStation.cs:216` | `[CraftingStation] Iniciada elaboración de {recipeName} ({craftTimeSeconds}s).` | Alta (por cada inicio de elaboración en cocina) | Envolver en bandera de depuración o `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` |
| 2 | `Scripts\Crafting\CraftingStation.cs:235` | `[CraftingStation] ¡{recipeName} completado! Listo para recolectar.` | Alta (por cada elaboración completada en cocina) | Envolver en bandera de depuración o `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` |
| 3 | `Scripts\Crafting\CraftingStation.cs:279` | `[CraftingStation] Recolectado {amount}x {recipeName}. Recompensa: +{xp} XP` | Alta (por cada recolección en cocina) | Envolver en bandera de depuración o `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` |
| 4 | `Scripts\Restaurant\ChefSpecialService.cs:181` | `[ChefSpecialService] Especial seleccionado: {recipeName} ({recipeId})` | Media (una vez por selección de especial del día) | Envolver en bandera de depuración |
| 5 | `Scripts\Restaurant\ChefSpecialService.cs:150` | `[ChefSpecialService] Receta no encontrada: {recipeId}` | Media-baja (por intento de selección fallido) | Quitar o envolver en bandera de depuración |
| 6 | `Scripts\Restaurant\ChefSpecialService.cs:157` | `[ChefSpecialService] Receta no ordenable: {recipeId}` | Media-baja (por intento de selección fallido) | Quitar o envolver en bandera de depuración |
| 7 | `Scripts\Restaurant\ChefSpecialService.cs:164` | `[ChefSpecialService] No hay estación disponible para: {recipeId}` | Media-baja (por intento de selección fallido) | Quitar o envolver en bandera de depuración |
| 8 | `Scripts\Restaurant\ChefSpecialService.cs:171` | `[ChefSpecialService] Ingredientes insuficientes para: {recipeId}` | Media-baja (por intento de selección fallido) | Quitar o envolver en bandera de depuración |
| 9 | `Scripts\Customers\CustomerController.cs:1639` | `[CustomerController] Plato '{recipeName}' no es ordenable (sin estación activa). Buscando alternativa...` | Media-baja (por pedido cuando no hay estación) | Envolver en bandera de depuración |
| 10 | `Scripts\Customers\CustomerController.cs:2629` | `[CustomerController] Cliente no está esperando comida (Estado actual: {currentState}).` | Media (por intento de entrega de plato en estado incorrecto) | Quitar (es un flujo de guardia esperado) |
| 11 | `Scripts\Customers\CustomerController.cs:2635` | `[CustomerController] Intento de entrega con plato o receta nula.` | Media (por intento de entrega con datos nulos) | Quitar (es un flujo de guardia esperado) |
| 12 | `Scripts\Customers\CustomerController.cs:2641` | `[CustomerController] Se rechazó un plato frío, vencido o recalentado más de una vez.` | Media (por entrega de plato no apto) | Quitar (el FloatingText ya avisa al jugador) |
| 13 | `Scripts\Customers\CustomerController.cs:2647` | `[CustomerController] Pedido no coincide. Esperado: {recipeID}, Recibido: {recipeID}` | Media (por entrega de plato incorrecto) | Quitar (el FloatingText ya avisa al jugador) |
| 14 | `Scripts\Restaurant\DeliveryCounter.cs:397` | `[DeliveryCounter] Plato {recipeName} añadido en búfer de desborde seguro del mostrador.` | Media-baja (por orden que desborda el mostrador) | Envolver en bandera de depuración |
| 15 | `Scripts\Customers\CustomerController.cs:1395` | `[CustomerController] Cliente habitual reconocido: {characterID} (visitas: {visitCount})` | Baja (una vez por cliente al configurarse) | Quitar (log de inicio, no hot path) |
| 16 | `Scripts\Customers\CustomerPartyController.cs:174` | `[CustomerParty] No hay mesa con {PartySize} sillas disponibles para {partyName}. Esperando...` | Baja (una vez por grupo sin mesa completa) | Quitar (reintento implícito, no ruido crítico) |
| 17 | `Scripts\Customers\CustomerPartyController.cs:183` | `[CustomerParty] {partyName} no encontró mesa completa y se retira.` | Baja (una vez por grupo que se retira) | Quitar (evento de partida, esperado) |
| 18 | `Scripts\Customers\CustomerController.cs:3099` | `[CustomerController] STALLED at cell {cell} destination {destination} current pos {position} overlap: [{hitNames}]` | Muy baja (solo cuando cliente está estancado ≥1.5s) | Envolver en bandera de depuración |
| 19 | `Scripts\Customers\CustomerController.cs:1460` | `[CustomerController] No se pudo alcanzar la mesa en {chairGrid} tras reintento. Cancelando reserva de mesa de forma segura.` | Muy baja (caso extremo de navegación) | Quitar (manejo de error esperado) |
| 20 | `Scripts\Customers\CustomerController.cs:2860` | `[CustomerController] No se pudo alcanzar la salida ni celdas adyacentes. Despawn en sitio sin teletransporte.` | Muy baja (caso extremo de salida) | Quitar (manejo de error esperado) |
| 21 | `Scripts\Customers\CustomerController.cs:3121` | `[CustomerController] Ruta física bloqueada hasta {targetGrid}; reservas serán liberadas sin teletransporte.` | Muy baja (caso extremo de ruta) | Quitar (manejo de error esperado) |
| 22 | `Scripts\Workers\WorkerController.cs:142` | `[WorkerController] {workerID} en estado {state} bloqueado: {reason} | Destino: {context} | Acción: Espera / Recálculo de ruta` | Baja (solo cuando cambia motivo de bloqueo, protegido por detección de cambio) | Envolver en bandera de depuración |
| 23 | `Scripts\Workers\WorkerController.cs:493` | `[WorkerController] {workerID}: DeliveryCounter.Instance es nulo, reembolsando ingredientes...` | Muy baja (caso extremo: DeliveryCounter no instanciado) | Quitar (recupero de error) |
| 24 | `Scripts\Workers\WorkerController.cs:1153` | `[WorkerController] Cliente no disponible o pedido inválido. Liberando reserva y conservando el plato preparado.` | Muy baja (caso extremo de entrega) | Quitar (manejo de error esperado) |
| 25 | `Scripts\Workers\WorkerController.cs:1524` | `[WorkerController] No se encontró ruta transitable desde {startGrid} hasta {targetGrid}. Tarea cancelada sin teletransporte.` | Muy baja (caso extremo de pathfinding) | Quitar (manejo de error esperado) |
| 26 | `Scripts\Workers\WorkerController.cs:1621` | `[WorkerController] Ruta bloqueada permanentemente hasta {targetGrid}; tarea cancelada de forma segura sin teletransporte.` | Muy baja (caso extremo de ruta permanente) | Quitar (manejo de error esperado) |
| 27 | `Scripts\Managers\CustomerManager.cs:417` | `[CustomerManager] RestaurantOperatingManager.Instance no encontrado. El restaurante permanece cerrado por seguridad.` | Muy baja (una vez al iniciar si falta el manager) | Quitar (inicio/fallo de configuración) |
| 28 | `Scripts\UI\HUDController.cs:465` | `[HUDController] Aviso al jugador: {message}` | Muy baja (fallback de UI cuando no hay HUD vivo) | Quitar (fallback de UI, no gameplay) |
| 29 | `Scripts\UI\HUDController.cs:624` | `[HUDController] No fue posible crear o localizar RestaurantOperatingManager.` | Muy baja (recupero de UI al clic) | Quitar (recupero de UI) |
| 30 | `Scripts\UI\HUDController.cs:644` | `[HUDController] RestaurantOperatingManager faltaba; se instaló una instancia de recuperación.` | Muy baja (recupero de UI al clic) | Quitar (recupero de UI) |
| 31 | `Scripts\UI\PhoneUIController.cs:3867` | `[Teléfono de la Villa] {msg}` | Baja (por cambio de estado del teléfono) | Quitar (UI del teléfono, no hot path de restaurante) |
| 32 | `Scripts\Narrative\VillageMessageService.cs:270` | `[VillageMessageService] Mensaje duplicado ignorado: {messageId}` | Baja (por mensaje duplicado del pueblo) | Quitar (evento narrativo esporádico) |
| 33 | `Scripts\Narrative\VillageMessageService.cs:284` | `[VillageMessageService] Nuevo mensaje de {senderName}: {preview}...` | Baja (por mensaje nuevo del pueblo) | Quitar (evento narrativo esporádico) |

---

## Notas de verificación por archivo

### `Scripts\Crafting\CraftingStation.cs`
- **L216, L235, L279**: logs en `StartCrafting`, `OnCraftFinished` y `CollectCraftedItemImmediate`. Se disparan en cada ciclo de cocina (inicio, completa, recolección). Son los logs de mayor frecuencia en el hot path de cocina. No están tras `#if` ni flag de depuración.
- **L151–L197**: validaciones de receta (warnings). Se disparan por intento de elaboración con receta inválida (caso edge). No son hot path continuo.

### `Scripts\Restaurant\ChefSpecialService.cs`
- **L113**: hidratación al cargar (una vez). Excluido de hot path.
- **L150, L157, L164, L171**: validaciones al seleccionar especial. Ocurren por intento fallido de selección.
- **L181**: log de éxito al seleccionar especial. Ocurren una vez por selección del especial del día.
- **L360**: limpieza de especial (una vez por cierre de turno).

### `Scripts\Customers\CustomerController.cs`
- **L1395**: reconocimiento de cliente habitual al configurarse (una vez por cliente).
- **L1460**: mesa inalcanzable tras reintento (caso edge de navegación).
- **L1639**: plato no ordenable sin estación activa (por pedido, edge case).
- **L2629, L2635, L2641, L2647**: validaciones en `ReceiveDishFrom` (por intento de entrega). Son guardas de flujo, no errores críticos.
- **L2860**: salida inalcanzable (caso edge de despawn).
- **L3099**: detección de cliente estancado (solo si lleva ≥1.5s estancado).
- **L3121**: ruta física bloqueada (caso edge de pathfinding).

### `Scripts\Customers\CustomerPartyController.cs`
- **L174, L183**: grupo sin mesa completa (una vez por grupo, reintento implícito a los 4s).

### `Scripts\Restaurant\DeliveryCounter.cs`
- **L397**: plato añadido en búfer de desborde (por orden que desborda). Flujo excepcional, no normal.

### `Scripts\Managers\PreservationManager.cs`
- **L249, L315, L676, L705**: todos dentro de bloques `#if UNITY_EDITOR`. Excluidos del alcance de producción.

### `Scripts\Managers\CustomerManager.cs`
- **L417**: `RestaurantOperatingManager.Instance` no encontrado (una vez, fallo de configuración).

### `Scripts\UI\HUDController.cs`
- **L465, L624, L644**: fallbacks y recuperos de UI. No son hot path de juego.

### `Scripts\UI\PhoneUIController.cs`
- **L3867** (`SetStatus`): llamado al cambiar estado del teléfono. UI marginal, no hot path de restaurante.

### `Scripts\Narrative\VillageMessageService.cs`
- **L270, L284**: mensajes del pueblo (duplicado / nuevo). Eventos narrativos esporádicos, no gameplay de cocina.

### `Scripts\Workers\WorkerController.cs`
- **L142**: bloqueo de trabajador, protegido por `reason.IsCritical() \|\| hasChanged` (no se repite si no cambia).
- **L493, L1153, L1524, L1621**: casos extremos de entrega/pathfinding (manejo de error esperado).

---

## Recomendación resumida

1. **Prioridad alta (envolver en `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`):** `CraftingStation.cs:216`, `:235`, `:279`.
2. **Prioridad media (envolver en bandera de depuración o quitar):** `ChefSpecialService.cs:150, :157, :164, :171, :181`; `CustomerController.cs:1639`; `DeliveryCounter.cs:397`.
3. **Prioridad baja (quitar, son guardas de flujo o fallbacks):** `CustomerController.cs:2629, :2635, :2641, :2647`; `CustomerController.cs:1395, :1460, :2860, :3121`; `CustomerPartyController.cs:174, :183`; `WorkerController.cs:493, :1153, :1524, :1621`; `CustomerManager.cs:417`; `HUDController.cs:465, :624, :644`; `PhoneUIController.cs:3867`; `VillageMessageService.cs:270, :284`.
4. **Prioridad muy baja (envolver en depuración o quitar):** `CustomerController.cs:3099` (solo si estancado); `WorkerController.cs:142` (protegido por cambio de estado).

No se editó ningún archivo `.cs`. Este reporte es solo informativo.