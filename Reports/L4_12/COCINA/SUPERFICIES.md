# SUPERFICIES — Auditoría y correcciones (L4_12)

- **Fecha:** 2026-12-17
- **Agente:** SubQ Savant 1.4 Free (opencode)
- **Alcance:** objetos apoyados sobre muebles estilo Los Sims (mesas del comedor, mesones y estaciones de cocina), rotación/movimiento/venta del mueble anfitrión, persistencia, previsualización y estabilidad del ayudante en reposo.
- **Estado:** `ENTREGADA_PARA_REVISION`. Unity, EditMode y `dotnet build`: **NOT_RUN** (esta sesión no dispone de terminal; no se declara compilación verde).

> **Nota de concurrencia:** en el árbol de trabajo hay cambios de otra instancia (misma familia de tareas) sobre `FurnitureSocketHost.cs`, `GridObject.cs`, `Table.cs`, `BuildManager.cs` y `WorkerController.cs`. La auditoría describe el árbol tal como se verificó. Las correcciones de esta sesión se listan por separado en §4 para no atribuirme trabajo ajeno.

---

## 1. Cómo funciona hoy

### 1.1 Dos sistemas de apoyo que conviven

1. **Soporte de cubierta de cocina (`KitchenWorkSurface` / `GridObject.SurfaceHost`)**
   - Se define en `GridObject.cs:15-17`. Un aparato de cubierta se detecta con `KitchenModuleRules.IsCountertop` (`KitchenFurniturePresentation.cs:12-17`).
   - `BuildManager.CountertopTarget` (`BuildManager.cs:1431-1444`) solo busca `KitchenWorkSurface` con plaza libre (`KitchenWorkSurface.FindAt`, `KitchenWorkSurface.cs:45-49`).
   - El aparato se monta con `KitchenWorkSurface.Mount` (`KitchenWorkSurface.cs:20-27`): se desregistra de la grilla, se le asigna `SurfaceHost`/`SurfaceSlot` y se reposiciona con `Anchor` (`KitchenWorkSurface.cs:34-44`).
   - `Anchor` usa la presentación real del mesón (`KitchenFurniturePresentation.TryGetSurfaceAnchor`, `KitchenFurniturePresentation.cs:96-110`) y, si no existe, una proyección simple `+0.43*cell` sobre el mueble.
   - El aparato montado **no ocupa celdas**: `GridObject.RegisterWithGrid/UnregisterFromGrid` retornan temprano si `SurfaceHost != null` (`GridObject.cs:147-167`).

2. **Slots de socket (`FurnitureSocketHost`)**
   - Administra hijos `Socket_<id>` (`FurnitureSocketHost.cs:34-44`, prefijo en `:37`).
   - Las definiciones salen de: lista serializada del host → `FurnitureSO.sockets` → `StationSO.sockets` → socket automático `Cubierta_Auto` (`FurnitureSocketHost.cs:104-130`).
   - `FurnitureSO` y `StationSO` exponen la lista en `FurnitureSO.cs:43` y `StationSO.cs:51`.
   - El objeto se emparenta al socket con `PlaceInSlot` (`FurnitureSocketHost.cs:440-473`), se alinea su **base visual** al punto de apoyo (`ComputeSupportDeltaY`, `FurnitureSocketHost.cs:543-554`) y recibe sorting fijo (`ApplySlotSortingToOccupant`, `FurnitureSocketHost.cs:556-588`).
   - Un `GridObject` funcional se monta con `MountGridObject` (`FurnitureSocketHost.cs:477-513`) y queda marcado como objeto de esa superficie con `GridObject.AssignSocketSurface` (`GridObject.cs:223-235`), sin registrar ocupación de grilla (`GridObject.cs:147-167`).
   - Al destruirse el anfitrión, los ocupantes genéricos (`GridObject`) se desvinculan y sobreviven; los platos quedan a cargo de `Table`/`DeliveryCounter` (`FurnitureSocketHost.cs:921-944`).

### 1.2 Qué muebles son superficie

- **Mesas del comedor:** `table_wood`, `table_round_wood`, `table_bistro_small`, `table_dining_white`, `table_round`, `table_terrace_wicker`. `Table` genera en runtime sus propios sockets: `West/East/North/South` + `Center` (`Table.cs:223-273`, `Center` en `:272`). La `Center` es la plaza dedicada a objetos que no son vajilla.
- **Mesones y estaciones de cocina:** `kitchen_worktop` (3 sockets), `stove_01`, `grill_01`, `station_horno`, `station_freidora`, `station_horno_industrial`, `station_fregadero`, `station_refrigerador`, `station_congelador`, `station_mesaamasado`, `station_microondas`, `station_molino`, `station_procesador`, `station_batidora`, `station_juguera`, `station_cafetera`, `station_hervidor`, `station_tostadora`, `kitchen_spice_shelf`, `kitchen_drawer_cabinet`, `kitchen_ingredient_containers`, `kitchen_dish_rack`, `counter_delivery`, etc. (definidos en sus `.asset` de `Resources/Furniture`).
- Cualquier `FurnitureSocketHost` sin sockets configurados obtiene `Cubierta_Auto` calculado con los bounds del renderer (`FurnitureSocketHost.cs:170-202`, `:251-294`).

### 1.3 Qué objetos pueden ir encima

- **Platos/vajilla:** `Table.PlaceDishOnSlotInternal` (`Table.cs:1029-1095`) vía `PlaceInSlot`, con capas B+1..B+6 de Emplatado (`Table.cs:1173-1273`); `DeliveryCounter` (`DeliveryCounter.cs:309-315`, `:509-...`) y `CookingStation` con sockets `Hornilla`/`Cubierta` (`CookingStation.cs:156-178`).
- **Aparatos de cubierta:** solo los que `IsCountertop` acepta y solo sobre `KitchenWorkSurface` (`BuildManager.cs:1431-1444`): tostadora, cafetera, hervidor, batidora, juguera/licuadora, microondas, y los `requiresWorkSurface` (freidora de platos, contenedores de ingredientes, etc.).
- **Props decorativos:** `AttachDecorativeProp` (`FurnitureSocketHost.cs:865-898`), usado por el setup de escena (`ScenePositioningAndTilemapRepairEditor.cs:1287` y siguientes).
- **Cualquier `GameObject`/`GridObject`:** por API pública `Place`/`PlaceInSlot`/`MountGridObject`. **No hay una ruta de UI del jugador** que monte un aparato o planta arbitraria en una mesa del comedor: el fantasma de construcción solo busca `KitchenWorkSurface` (`BuildManager.cs:526-535`).

### 1.4 Altura y punto de apoyo

- **Mesas:** altura por tipo, calculada sobre el centro visual del sprite: `baseH = 0.25` (madera/redonda), `0.484375` (mantel blanco), mitad para 1x1 (`Table.cs:184-221`). Ahora es configurable por `FurnitureSO.surfaceSupportHeight` (`Table.cs:189-191`). Los offsets X/Y se escalan con los bounds reales del sprite (`scaleX`, `scaleY`, dentro de la misma función `Table.cs:184-221`).
- **Mesas 2x2:** sockets a `heightH` (Center), `±0.125` para N/S y `±0.5` en X para W/E (`Table.cs:262-272`).
- **Mesón:** ancla desde los bounds del `KitchenVisual`/renderer con inset 0.12 (frente) o 0.28 (otras vistas) (`KitchenFurniturePresentation.cs:96-110`).
- **Socket automático:** `bounds.max.y - autoTopMargin` (0.22 por defecto), hoy configurable por `FurnitureSO/StationSO.surfaceTopMargin` (`FurnitureSocketHost.cs:136-147`, `:276`).
- **Punto de apoyo del ocupante:** se alinea `bounds.min.y` del ocupante con la Y del socket, no su pivote (`FurnitureSocketHost.cs:462-466`, `:543-554`).

### 1.5 Sorting

- El anfitrión se resuelve en `KitchenSurfaceAnchor.TryResolveHostVisual` (`KitchenSurfaceAnchor.cs:172-247`), que prefiere `KitchenVisual` activo y excluye vajilla, sombras, platos y slots (`:249-278`).
- Ocupante de socket: `sortingOrder = host + sortingOffset` (`FurnitureSocketHost.cs:556-588`). En mesas: +4 para puestos y +6 para `Center` (`Table.cs:230-272`).
- Plato servido: B+4 (`Table.cs:1040-1048`, capas B+1..B+6 en `:1250-1273`). Mostrador de entrega: 10 fijo (`DeliveryCounter.cs:530`).
- Prop decorativo hijo de socket: `host + offset`, recursivo a sus piezas (`FurnitureSocketHost.cs:296-313`).

### 1.6 Orientación / perspectiva (regla 4.7)

- `GridObject.ApplyRotationVisuals` cambia el sprite direccional (`GetDirectionalSprite`), aplica `flipX` y notifica al socket host; nunca rota el Transform en Z (`GridObject.cs:92-114`, `FurnitureSO.cs:88-114`).
- `FurnitureSocketHost` **solo espeja X en 270°** (`FurnitureSocketHost.cs:266` y `:281`); en 90° y 180° los `localPos` no se transforman (no hay intercambio de ejes ni inversión de profundidad).
- `Table.ApplyRotationVisuals` reconstruye los sockets y (desde esta sesión) resincroniza las plazas y sillas al rotar (`Table.cs:281-299`).
- Al rotar se conserva el ocupante porque `EnsureSockets` reutiliza el estado por `id` (`FurnitureSocketHost.cs:207-246`).

### 1.7 Rotar, mover y vender una mesa con objetos encima

- **Rotar:** el hijo del socket acompaña la rotación del padre; la geometría se recalcula (`Table.cs:281-299`). El ocupante conserva su `localPosition` y su sorting; su sprite **no** adopta la perspectiva del mueble.
- **Mover:** `BuildManager.StartMovingObject` oculta el mueble y su jerarquía, y bloquea si la superficie tiene `GridObject` montados (`BuildManager.cs:453-457`, guard `:815-820`). Los platos no bloquean el movimiento.
- **Vender/guardar:** mismos guards (`BuildManager.cs:681-685`, `:732-740`). Si se vende una mesa con platos sucios, `Table.OnDestroy` los limpia (`Table.cs:1837-1843`). Si se destruye el mueble por otra vía, `FurnitureSocketHost.OnDestroy` desvincula los `GridObject` no-plato (`FurnitureSocketHost.cs:915-944`).
- **Guardado/carga:** los `GridObject` montados persisten dentro de `placedFurniture` reutilizando `surfaceHostID`/`surfaceSlot` (`BuildManager.cs:1173-1196`, restauración en `:1335-1358` y `TryMountOnSocketHost` `:1482-1500`). Los platos de mesa persisten en `tableServings` (`Table.cs:1628-1757`, `SaveManager.cs:918-919`). Los props genéricos de host no-Table persisten en `surfaceSlotHosts` (`FurnitureSocketHost.cs:949-1010`, `:1134-1193`).

---

## 2. Matriz de cobertura

Leyenda: **OK** = ruta de juego + apoyo + sorting; **PARCIAL** = funciona por API o en un caso, falta ruta/UI/persistencia/perspectiva; **FALTA** = no cubierto.

| Superficie | Objeto encimable | Estado | Detalle |
|---|---|---|---|
| `table_wood` (2x2) | Plato servido | OK | 4 puestos + Center; apoyo y B+4 (`Table.cs:1029-1095`) |
| `table_wood` | Microondas / aparato de cubierta | PARCIAL | Solo por API/restauración en `Center` (`Table.cs:272`, `FurnitureSocketHost.cs:477-513`); no hay UI de construcción para mesas (`BuildManager.cs:1431-1444`) |
| `table_wood` | Frasco / planta pequeña / prop | PARCIAL | Funciona por `AttachDecorativeProp`; **no se persiste** si es prop simple (Table queda excluida de `surfaceSlotHosts`, `FurnitureSocketHost.cs:949-953`) |
| `table_wood` | Molino / procesador (estación de piso) | PARCIAL | Solo por API; `IsCountertop` es falso (`KitchenFurniturePresentation.cs:12-17`), así que no hay ruta de construcción |
| `table_wood` | Objeto más ancho que la mesa | FALTA | `PlaceInSlot` no valida tamaño (`FurnitureSocketHost.cs:440-473`); sobresale sin aviso |
| `table_round_wood` (2x2) | Plato / microondas / props | Igual que `table_wood` | Misma lógica de `Table`; el `.asset` tiene West/East/North/South (`table_round_wood.asset:27-43`) pero `Table` los reconstruye |
| `table_bistro_small` (1x1) | Plato | OK | `Center` existe pero `FindSlotForCustomer` la excluye; 4 puestos de 1x1 (`Table.cs:230-237`, `TableSurfaceSlotsEditModeTests.cs:276-313`) |
| `table_bistro_small` | Microondas / prop | PARCIAL | `Center` en mesa 1x1 tiene poco espacio físico; apoyo y sorting OK, sin ruta de UI |
| `table_dining_white` (2x2) | Plato | OK | Altura de mantel 0.484375 (`Table.cs:189-191`); vajilla Elqui (`Table.cs:162-182`) |
| `table_dining_white` | Microondas / props | PARCIAL | Misma limitación de ruta y persistencia que `table_wood` |
| `table_round`, `table_terrace_wicker` | Plato / props | OK/PARCIAL | Misma lógica de `Table`; props simples sin persistencia |
| `kitchen_worktop` (mesón) | Microondas, batidora, cafetera, tostadora, hervidor, juguera, freidora de platos, contenedores | OK | `KitchenWorkSurface` + `Anchor` (`BuildManager.cs:1431-1444`, `KitchenWorkSurface.cs:20-44`, `KitchenFurniturePresentation.cs:96-110`) |
| `kitchen_worktop` | Frasco, plato, batidora decorativa | OK | 3 sockets propios (`kitchen_worktop.asset:27-39`) |
| `kitchen_worktop` | Procesador / molino | PARCIAL | No son `IsCountertop`; son estaciones de piso (`station_procesador.asset`, `station_molino.asset`). Por socket API sí se pueden montar |
| `stove_01`, `grill_01`, hornos, freidora | Comida en cocción / plato listo | OK | Sockets `Hornilla`/`Cubierta` (`CookingStation.cs:156-178`) |
| `station_mesaamasado` | Tabla, cuchillo, props | OK | Sockets `tabla`, `cuchillo` (`station_mesaamasado.asset:27-35`) |
| `counter_delivery` | Platos listos | OK | 3 sockets `Bandeja`, sorting 10 (`DeliveryCounter.cs:509-...`) |
| `station_fregadero`, `station_congelador`, `station_refrigerador`, `kitchen_spice_shelf`, `kitchen_drawer_cabinet`, etc. | Props decorativos / utensilios | OK/PARCIAL | Sockets definidos por asset; apoyo y sorting genéricos. La perspectiva del prop no se adapta a la rotación |
| Estaciones sin sockets propios | Cualquier prop | PARCIAL | `Cubierta_Auto` con margen global o por SO (`FurnitureSocketHost.cs:136-171`, `:263-294`) |
| Cualquier superficie | Objeto con collider sólido | PARCIAL | El `GridObject` montado no ocupa grilla (`GridObject.cs:147-167`), pero su `Collider2D` no siempre se normaliza a trigger: solo la presentación de cocina lo hace (`KitchenFurniturePresentation.cs:185`, `:207`) |

---

## 3. Casos borde

| Caso | Estado actual | Evidencia / problema |
|---|---|---|
| Colocar en modo construcción | Cubierto solo para mesones | `CountertopTarget` busca `KitchenWorkSurface` (`BuildManager.cs:1431-1444`); no hay objetivo “mesa del comedor” |
| Previsualización fantasma | Parcial | El fantasma es un único `SpriteRenderer` (`BuildManager.cs:1811-1850`); no muestra sockets, ocupantes ni altura de apoyo. Para mesones llama `PreviewSurface` (`BuildManager.cs:526-535`) |
| Rotar mesa con objeto encima | Parcial | El hijo se mueve con el socket y el apoyo se conserva (`SuperficiesEditModeTests.RotatingTable_...`), pero solo se espeja X a 270° (`FurnitureSocketHost.cs:266`); a 90/180 no hay proyección de perspectiva y el sprite del ocupante no cambia |
| Retirar mesa con objeto encima | OK para `GridObject`, con guardas | Ventas/movimientos bloqueados si hay aparatos montados (`BuildManager.cs:457`, `:685`, `:740`); destrucción externa los desvincula (`FurnitureSocketHost.cs:921-944`). Platos: los limpia `Table.OnDestroy` (`Table.cs:1837-1843`) |
| Guardado/carga de apilados | Parcial | `GridObject` montados: OK vía `surfaceHostID` (`BuildManager.cs:1173-1196`, `:1482-1500`). Props simples sobre mesa: **no persisten**; sobre otros hosts: sí (`FurnitureSocketHost.cs:949-953`, `:955-1012`). Al restaurar un prop genérico se recrea como `SpriteRenderer` plano sin comportamiento (`FurnitureSocketHost.cs:1057-1115`) |
| Colisiones y caminabilidad | Parcial | El objeto montado no ocupa grilla, pero su collider puede seguir siendo sólido si no lo administra `KitchenFurniturePresentation` (`:185`, `:207`). No se probó el paso de clientes alrededor de una mesa con microondas |
| Objeto más ancho que la mesa | FALTA | Sin validación de huella del ocupante contra los bounds del socket/anfitrión (`FurnitureSocketHost.cs:440-473`) |
| Silla ↔ socket tras rotación | Parcial | `RebindChairsToSlots` asigna por posición mundial de la silla (`Table.cs:366-395`), pero a 270° el socket `West` se espeja al lado opuesto (`FurnitureSocketHost.cs:266`): el plato de la silla oeste puede quedar al lado contrario. Falta una matriz de proyección por rotación |
| Cambio de perspectiva del ocupante | FALTA (diseño) | El ocupante conserva su sprite frontal; las mesas y el microondas sí tienen frente/espalda/perfil en sus `.asset`, pero no se aplica al ocupante |

---

## 4. Correcciones aplicadas en esta sesión

| Archivo | Cambio |
|---|---|
| `ScriptableObjects/FurnitureSO.cs:45-51` | Nuevos datos por superficie: `surfaceTopMargin`, `surfaceSortingOffset`, `surfaceSupportHeight` (defaults retrocompatibles). |
| `ScriptableObjects/StationSO.cs:53-57` | Nuevos `surfaceTopMargin` y `surfaceSortingOffset`. |
| `Restaurant/FurnitureSocketHost.cs:136-164` | `ResolveAutoTopMargin()` y `CreateAutoSocketDefinition()`: el socket automático usa los datos del `FurnitureSO`/`StationSO` antes que el margen global. |
| `Restaurant/FurnitureSocketHost.cs:276`, `:1262` | Posición y gizmo del socket automático usan el margen resuelto por superficie. |
| `Restaurant/FurnitureSocketHost.cs:590-642` | `Remove(GameObject)` / `Remove(string)` ahora limpian `GridObject.SocketSurfaceHost` antes de desemparentar. |
| `Restaurant/Table.cs:189-191` | La altura de apoyo de la mesa usa `FurnitureSO.surfaceSupportHeight` cuando está configurado. |
| `Restaurant/Table.cs:447-490` | `FindSlotForCustomer` descarta plazas cuyo socket ya está ocupado por un objeto genérico (antes el plato se solapaba encima). |
| `Restaurant/Table.cs:281-299` | Al rotar, si las plazas ya existen se resincronizan offsets locales y vínculo de sillas (antes quedaban obsoletos). |
| `Workers/WorkerController.cs:69`, `:321-365` | Histéresis de dirección para el blend tree (`QuantizeCardinalDirection`), evitando alternancia horizontal/vertical cerca de waypoints. |
| `Core/Editor/SuperficiesEditModeTests.cs` | Se conservaron los 3 tests existentes y se agregaron 5: altura por superficie, margen/sorting automático, plaza con objeto montado, `Remove` limpia el vínculo e histéresis de dirección. |

**Correcciones ya presentes en el árbol (no de esta sesión, verificadas):** punto de apoyo del ocupante (`FurnitureSocketHost.cs:462-466`, `:543-554`), `MountGridObject` + `SocketSurfaceHost` (`:477-513`, `GridObject.cs:21-23`, `:223-246`), socket `Center` de mesa y resync de sockets al rotar (`Table.cs:272`, `:281-299`), guardas de construcción (`BuildManager.cs:457`, `:685`, `:740`, `:815-820`), persistencia de montados por `surfaceHostID` (`BuildManager.cs:1173-1196`, `:1482-1500`), anulación de velocidad residual del ayudante en reposo (`WorkerController.cs:297-314`).

---

## 5. Datos nuevos y calibración pendiente (capturas)

| Dato | Valor por defecto | Significado | ¿Calibrar con captura? |
|---|---|---|---|
| `FurnitureSO.surfaceTopMargin` | `-1` | Usa `FurnitureSocketHost.autoTopMargin` (0.22) | Sí, para muebles sin sockets explícitos |
| `FurnitureSO.surfaceSortingOffset` | `1` | Capa del socket automático sobre el mueble | Solo si el objeto queda tapado |
| `FurnitureSO.surfaceSupportHeight` | `-1` | Usa la calibración por tipo de `Table` | **Sí, prioritario** en `table_wood`, `table_round_wood`, `table_bistro_small`, `table_dining_white` |
| `StationSO.surfaceTopMargin` | `-1` | Igual que el anterior para estaciones | Sí, en estaciones sin sockets |
| `StationSO.surfaceSortingOffset` | `1` | Capa del socket automático | Solo si hace falta |
| `Table` altura base | 0.25 madera / 0.484375 mantel / mitad 1x1 | Plano de apoyo sobre el centro visual | Sí: confirmar contra el borde dibujado de cada mesa |
| `FurnitureSocketHost.autoTopMargin` | 0.22 | Respaldo global | Solo para hosts sin datos propios |

Los valores actuales son los que ya usaba el juego (no se cambió ningún comportamiento por defecto). La calibración fina requiere capturas en 16:9 y 20:9.

---

## 6. Pendientes para Codex (arte)

No se dibujó ni modificó ningún PNG. Faltantes de perspectiva detectados en los `.asset`:

- `table_wood`, `table_round_wood`, `table_bistro_small`, `table_dining_white`, `table_round`, `table_terrace_wicker`: `spriteSideLeft` vacío. Hoy se reutiliza `spriteSideRight` con `flipX` (`FurnitureSO.cs:102-105`), por lo que **no es un bloqueo**, pero una variante izquierda dedicada mejoraría la luz.
- `station_microondas`, `station_procesador`, `station_molino`: `spriteSideLeft` vacío (mismo fallback con flipX).
- `station_fregadero`, `station_refrigerador`, `stove_01`: falta `spriteBack` y/o `spriteSideRight`; al rotarlas se reutiliza el frente.
- Props pequeños (frascos, plantas, utensilios) que se monten sobre mesas: si se decide que acompañen la perspectiva de la mesa, necesitan variantes frente/espalda/perfil. Queda a decisión de diseño.

---

## 7. Persistencia: justificación de un cambio en `SaveData.cs` (NO aplicado)

Los props simples montados en sockets de **mesa** no se guardan: `Table` está excluida de `surfaceSlotHosts` (`FurnitureSocketHost.cs:949-953`) y `tableServings` solo serializa platos/vajilla (`Table.cs:1586-1626`). Los `GridObject` montados sí persisten por `placedFurniture.surfaceHostID/surfaceSlot` (`BuildManager.cs:1173-1196`).

Si el dueño quiere conservar plantas/frascos sobre mesas, el cambio mínimo sería añadir a `TableServingSaveEntry` una lista de ocupantes de socket (slotId, itemKind, itemID, spriteResourcePath) y restaurarlos con la misma API de `FurnitureSocketHost`. **No se aplicó** porque el alcance del encargo prohíbe `SaveData.cs` salvo justificación previa y porque el prop restaurado seguiría perdiendo su comportamiento (se recrea como sprite plano, `FurnitureSocketHost.cs:1057-1115`). Queda como decisión del dueño/Dirección.

---

## 8. Ayudante quieto (Parte 4)

Hallazgos en `WorkerController.cs` y su animación:

| Línea | Hallazgo |
|---|---|
| `WorkerController.cs:297-314` | `Update()` anula la velocidad residual del `Rigidbody2D` dinámico y fuerza `Speed = 0` cuando el ayudante está `Idle` sin tarea ni control de cocina. Corrige el “derrape” al ser empujado. |
| `WorkerController.cs:321-340` | `SetWalkVisual` centraliza `Speed`, `MoveX/MoveY` e `IsCarrying`. |
| `WorkerController.cs:1445-1560` | `WalkToRoutine` llama `SetWalkVisual(0f)` en **todas** las salidas (ruta nula, ya en destino, fin de ruta, replanificación y bloqueo permanente). Antes una salida fallida podía dejar la animación de caminata activa estando quieto. |
| `WorkerController.cs:1501` | Umbral de llegada `0.08`. Adecuado porque `Vector2.MoveTowards` no sobrepasa el objetivo. |
| `WorkerController.cs:1525` | Detección de atasco con `0.8 s`; razonable para no abortar por empujones cortos. |
| `WorkerController.cs:1458`, `:1533-1534` | Hasta 3 replanificaciones con espera de `0.3 s`. Si `idleGridPos` está bloqueado, el ayudante puede verse yendo y viniendo al reintentar. **No se cambió**: conviene validar que la celda de reposo esté libre al asignarla (`WorkerManager`). |
| `WorkerController.cs:1514-1519` | `flipX` solo se invierte si `|dx| > 0.05` (histéresis). |
| `WorkerController.cs:348-365` | **Añadido en esta sesión:** histéresis de eje cardinal para el blend tree; si las componentes X/Y están casi empatadas se conserva la dirección previa. |
| `Cooking/KitchenActor.cs:491-521` | Observación relacionada: su `WalkTo` usa umbral `0.06` y no anula velocidad residual. No se tocó por estar fuera del alcance “WorkerController”. |

No se detectó una rutina de deambulación en reposo: el `WorkerThinkRoutine` solo busca trabajo cada 0.4 s (`WorkerController.cs:367-387`) y no mueve al ayudante si no hay tarea. La impresión del video se explica por las animaciones/velocidad residual ya corregidas y la alternancia de dirección, mitigada con la histéresis nueva.

---

## 9. Tests EditMode

`Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs` (categoría `VDC_SUPERFICIES`, ya registrada en `Assembly-CSharp-Editor.csproj:236`):

1. `Microwave_OnTable_RestsOnSupport_AndSortsAboveTable` (existente)
2. `RemovingTable_DetachesSurfaceObject` (existente)
3. `RotatingTable_KeepsSurfaceObjectAttached_AndSupported` (existente)
4. `Table_UsesPerSurfaceSupportHeight_WhenFurnitureSOProvidesIt` (nuevo)
5. `AutoSocket_UsesPerSurfaceTopMarginAndSortingOffset_FromFurnitureSO` (nuevo)
6. `Table_FindSlotForCustomer_SkipsSocketWithGenericObject` (nuevo)
7. `Remove_FromHost_ClearsGridObjectSurfaceLink` (nuevo)
8. `WorkerCardinalDirection_Hysteresis_PreventsAxisFlickerNearDiagonal` (nuevo)

**Ejecución:** `NOT_RUN`. Sin terminal en esta sesión no se pudo correr `dotnet build` ni Unity EditMode. Verificación estática: lectura de firmas y tipos usados (`Table`, `FurnitureSocketHost`, `GridObject`, `WorkerController`, `FurnitureSO`), comprobación de que los métodos referenciados existen en el árbol actual (`GetSocket`, `MountGridObject`, `IsOccupied`, `QuantizeCardinalDirection`) y de que el `.csproj` ya incluye el archivo.

Al ejecutar la pasada de Unity conviene correr además: `VDC_K1_KITCHEN_SURFACE_ANCHOR`, `VDC_K2_FURNITURE_SOCKETS`, `VDC_K5_SURFACE_SLOTS`, `TableSurfaceSlotsEditModeTests`, `VDC_K4_SERVING_AND_FACADES` y `MobileAndCamera`.

---

## 10. Archivos tocados por esta sesión

- `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs`
- `Assets/_Projet/Scripts/ScriptableObjects/StationSO.cs`
- `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs`
- `Assets/_Projet/Scripts/Restaurant/Table.cs`
- `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- `Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs`
- `Reports/L4_12/COCINA/SUPERFICIES.md` (este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada al final)

Sin cambios en escenas `.unity`, arte, `.meta` existentes, `SaveData.cs`, `.csproj`, ni operaciones de Git.
