# ORDEN_COMEDOR — Orden experto del comedor inicial de 02_Restaurant

- **Agente**: subq-savant (SubQ Savant 1.4 Free) vía opencode
- **Fecha**: 2026-12-17
- **Tarjeta**: VDC-L4-12 / ORDEN_COMEDOR (línea de trabajo REST)
- **Estado**: `ENTREGADA_PARA_REVISION` — plano ajustado a **4 mesas** por decisión del dueño (`Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt`).
- **Alcance**: solo código y datos del comedor. No se editó la escena `.unity`, ni arte, ni `.meta`, ni `SaveData.cs`, ni archivos de Codex u otras instancias.
- **Sin ejecutar Unity** (no se abre el Editor ni se compila): la verificación fue relectura completa de cada archivo, balance de llaves y cierre de `#if`.

---

## 1. Fuentes leídas

| Archivo | Qué se tomó |
| :--- | :--- |
| `AGENTS.md` §4.6 | Mesas iniciales humildes `table_wood` + `chair_wood`; capacidad por tamaño de mesa (2x2 = 4); sillas autovinculadas. |
| `AGENTS.md` regla 13.8 | Comedor, cuadros en paredes, pizarra de menú y buganvilias esquineras. La regla ya refleja la decisión del dueño de 4 mesas humildes (las mesas elegantes se compran después). |
| `Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt` | **Decisión del dueño**: inicio humilde con 4 mesas `table_wood` y sillas `chair_wood`; prevalece sobre las 5 mesas blancas anteriores. |
| `AGENTS.md` R15 / R18 / R37 | Cocina 16x6 debajo del comedor, muros y pisos interiores, umbral de clientes en `Entrance_DoubleDoors`. |
| `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs` | Generación del comedor (snapshot de la primera pasada): sección *Dining Tables & Chairs* (~línea 2089), `Floor_Dining` (~1887), `Entrance_DoubleDoors` (~2136), `SpawnEditorTableWithChairs` (~2365). |
| `Assets/_Projet/Scripts/Restaurant/Table.cs` | `Capacity` (línea 127), `RebindChairsToSlots` (366), `AutoDetectAdjacentChairs` (586). |
| `Assets/_Projet/Scripts/Restaurant/Chair.cs` | `UpdateChairFacing` (65), `AutoDetectAdjacentTable` (92). |
| `Assets/_Projet/Scripts/Building/GridManager.cs` | `diningBounds = RectInt(8, 7, 16, 9)` (53), `RegisterWallObstacles` (173). |
| `Assets/_Projet/Scripts/Building/BuildManager.cs` | `IsDiningDoorwayCell` (366): protege (13, 5..7) y (14..17, 15..17). |
| `Assets/_Projet/Scripts/Managers/CustomerManager.cs` | `entranceGridPos`/`exitGridPos` = (16,15) (26-28). |
| `Assets/_Projet/Scenes/02_Restaurant.unity` | `GridManager.diningBounds` serializado = (8, 7, 16, 9); estado de mesas de la primera pasada. |
| `Assets/_Projet/Resources/Furniture/table_wood.asset` / `chair_wood.asset` | `sizeX/Y = 2x2` / `1x1`, `maxDinersCapacity = 4`, zonas permitidas Comedor + Terraza. |

> Nota: `RestaurantSceneSetupEditor.cs` está siendo editado en paralelo por Codex; los números de línea son del momento de lectura y pueden desplazarse. Las referencias por nombre de método/sección son las estables.

---

## 2. Estado actual del comedor (diagnóstico de la primera pasada, previo a la decisión)

- El comedor es el piso de madera de 16x9: `Floor_Dining`, `x = 8..23`, `y = 7..15` (`RestaurantSceneSetupEditor.cs` ~1887-1896; `GridManager.diningBounds`).
- La puerta batiente de cocina está en la celda (13,6) (world ≈ (-2.5, -5.35); el umbral del lado comedor es (13,7) = world (-2.5, -5.0), la coordenada que usa la tarjeta).
- La entrada de clientes `Entrance_DoubleDoors` ocupa el vano `x = 14..17` en el muro norte (`y = 16`); el umbral interior es la fila `y = 15` y `CustomerManager` aparece/sale en **(16,15)**.
- El generador colocaba las mesas con `SpawnEditorTableWithChairs`:
  - 4 sillas por mesa con offsets fijos ±1.20 desde el centro de la mesa;
  - la `gridPosition` declarada de cada silla no coincide con su celda física (p. ej. silla sur declarada (10,7) pero dibujada en (11,7)); la orientación cardinal igual funciona, pero complica vincular sillas por casilla;
  - las mesas de `y = 8` quedaban con silla sur pegada al muro divisor de cocina y las de `y = 13` con silla norte pegada al muro de entrada;
  - no hay cuadros, pizarra de menú ni buganvilias interiores: la decoración del generador es solo exterior.
- La escena está desincronizada con el generador: tenía 4 mesas (`Table_10_8`, `Table_18_8`, `Table_10_12`, `Table_18_12`) y sin la mesa central. Codex es dueño de regenerarla.

---

## 3. Decisión del dueño (2026-12-17) — resuelta

- **El comedor inicial parte con 4 mesas humildes `table_wood` y sillas `chair_wood`** (AGENTS.md §4.6, inicio progresivo). Las mesas de mantel blanco (`table_dining_white`), la redonda de caoba (`table_round_wood`) y la bistró (`table_bistro_small`) se compran después en el catálogo conforme el restaurante progresa.
- Se **retira la mesa central (14,11)**: el centro del comedor queda como cruce de circulación, no como isla de mesa.
- Las 4 mesas se redistribuyen en un **anillo simétrico** alrededor del centro para que la sala no quede vacía en el medio ni apretada en las esquinas (ver §4 y §5).

---

## 4. Plano aprobado (4 mesas)

### 4.1 Vista de grilla del comedor (norte arriba, `y = 15` … `y = 7`, `x = 8` … `x = 23`)

```
y15:   P.....EEEE.....P
y14:   ...cc......cc...
y13:   ..cTT......TTc..
y12:   ..cTT......TTc..
y11:   ................
y10:   ..cTT......TTc..
y9:    ..cTT......TTc..
y8:    ...cc......cc...
y7:    P....D.........P
```

Leyenda: `T` mesa 2x2 · `c` silla · `P` decoración de esquina · `E` umbral de entrada · `D` umbral puerta de cocina · `.` piso libre.

La misma vista se genera desde el código con `DiningLayoutPlan.ToAsciiMap()` para que nunca se desincronice del dato.

### 4.2 Mesas (4 × `table_wood` 2x2)

| id | N.º | Origen (grilla) | Huella | Posición en la sala |
| :--- | :---: | :--- | :--- | :--- |
| `table_1` | 1 | (11, 9) | x 11..12, y 9..10 | Suroeste, junto al muro de cocina |
| `table_2` | 2 | (19, 9) | x 19..20, y 9..10 | Sureste, junto al muro de cocina |
| `table_3` | 3 | (11, 12) | x 11..12, y 12..13 | Noroeste |
| `table_4` | 4 | (19, 12) | x 19..20, y 12..13 | Noreste |

- Filas `y = 9..10` y `y = 12..13`: 2 filas de margen hacia cada muro (sin mesas en las esquinas).
- Columnas `x = 11..12` y `x = 19..20`: lo más cerca del centro que permite el eje de servicio `x = 13`, simétricas respecto a `x = 15.5`.
- El plano es invariante bajo un giro de 180° respecto al centro del comedor (lo valida una prueba).

### 4.3 Sillas (16 × `chair_wood`, 4 por mesa — presupuesto máximo)

| Mesa | Oeste | Este | Sur | Norte |
| :--- | :--- | :--- | :--- | :--- |
| `table_1` | (10,9), (10,10) | — | (11,8), (12,8) | — |
| `table_2` | — | (21,9), (21,10) | (19,8), (20,8) | — |
| `table_3` | (10,12), (10,13) | — | — | (11,14), (12,14) |
| `table_4` | — | (21,12), (21,13) | — | (19,14), (20,14) |

Todas miran a su mesa según `Chair.UpdateChairFacing` (0° frente/sur, 90° este, 180° espalda/norte, 270° oeste). Las sillas se ubican en la banda exterior y en la banda que mira al muro más cercano; el lado que da al pasillo central queda libre para servir. Ninguna silla toca muros: la más cercana está a 1 casilla (y = 8 / y = 14 / x = 10 / x = 21).

### 4.4 Decoración (8 piezas, sin cambios)

| id | Pieza | Tipo | Celda(s) | Muro | Bloquea paso | Nota |
| :--- | :--- | :--- | :--- | :--- | :---: | :--- |
| `decor_menu_board` | Pizarra de menú | Muro 2x1 | (18,16)-(19,16) | Norte | No | Falta arte/SO (TODO). |
| `decor_painting_north` | Cuadro | Muro 2x1 | (11,16)-(12,16) | Norte | No | Falta arte/SO (TODO). |
| `decor_painting_west` | Cuadro | Muro 1x2 | (7,10)-(7,11) | Oeste | No | Falta arte/SO (TODO). |
| `decor_painting_east` | Cuadro | Muro 1x2 | (24,10)-(24,11) | Este | No | Falta arte/SO (TODO). |
| `decor_planter_sw` | Buganvilia | Piso 1x1 | (8,7) | — | Sí | Esquinera, junto a cocina. |
| `decor_planter_se` | Buganvilia | Piso 1x1 | (23,7) | — | Sí | Esquinera. |
| `decor_planter_nw` | Buganvilia | Piso 1x1 | (8,15) | — | Sí | Esquinera. |
| `decor_planter_ne` | Buganvilia | Piso 1x1 | (23,15) | — | Sí | Esquinera. |

---

## 5. Criterios de diseño (ojo experto)

1. **Anillo centrado**: las 4 mesas rodean el centro; sus centros (11.5, 9.5), (19.5, 9.5), (11.5, 12.5) y (19.5, 12.5) son simétricos respecto al centro de la sala (15.5, 11). La sala no queda vacía al medio ni acumulada en esquinas.
2. **Eje de servicio limpio `x = 13`**: columna completa libre de `y = 7` a `y = 15`; conecta la puerta de cocina con la entrada sin rodeos. Las mesas oeste terminan en `x = 12` y las este empiezan en `x = 19`, de modo que el pasillo central `x = 13..18` queda expedito.
3. **Entrada despejada**: la fila `y = 15`, `x = 14..17` queda 100 % libre (coherente con `BuildManager.IsDiningDoorwayCell` y con el umbral canónico de clientes (16,15)).
4. **Sin sillas contra muros**: ninguna silla ocupa la banda pegada a muro (`x = 8`, `x = 23`, `y = 7`, `y = 15`); la holgura mínima es de 1 casilla.
5. **Sillas mirando a su mesa**, en pares por lado, con los lados que dan al pasillo central libres para el servicio del mesero.
6. **Pasillos ≥1 casilla** desde la entrada y desde la puerta de cocina a cada mesa (verificado por búsqueda de camino BFS en grilla). La fila `y = 11` es un pasillo transversal completo entre la fila sur y la norte.
7. **Separación entre mesas**: ≥1 celda libre entre huellas en todos los pares (1 fila entre la sur y la norte de la misma columna; 6 celdas entre oeste y este).
8. **Mostrador de despacho accesible desde el comedor**: el `DeliveryCounter` está en la cocina en (20,1) (R15). El comedor garantiza su puerta (13,7) libre y conectada a la entrada; el tramo interior de cocina lo valida el plano de cocina de Codex.
9. **Decoración en muros y esquinas**: las piezas de muro no ocupan piso; las 4 de piso van a las esquinas exactas, fuera de todos los pasillos.

---

## 6. Entregables de código

### 6.1 `Assets/_Projet/Scripts/Building/DiningLayoutPlan.cs`

Clase estática de datos y consultas puras (namespace `VillaDelChef.Building`, sin tocar escena ni instanciar nada):

- Constantes: `StarterTableFurnitureId = "table_wood"`, `StarterChairFurnitureId = "chair_wood"`, `Version = 2` (ajuste a 4 mesas).
- Geometría: `DiningBounds (8,7,16,9)`, `KitchenDoorCell (13,6)`, `KitchenDoorApproach (13,7)`, `EntranceThreshold (14,15,4,1)`, `CustomerEntranceProbe (16,15)`, `DeliveryCounterKitchenCell (20,1)`.
- Especificaciones: `TableSpec` (id, etiqueta, mueble, origen, tamaño, número de mesa), `ChairSpec` (id, mesa, mueble, celda, lado), `DecorationSpec` (id, etiqueta, mueble + fallback, tipo muro/piso, muro, celda, tamaño, bloquea paso, requiere arte).
- Listas canónicas: `Tables` (4), `Chairs` (16), `Decorations` (8).
- Consultas: `FindTable`, `IsInsideDining`, `IsDecorWallCell`, `IsEntranceThreshold`, `IsKitchenDoorClearance`, `IsOccupiedByFurniture`, `BlocksMovement`, `TableCenter`, `RotationDegreesFor`, `ToAsciiMap`.

### 6.2 `Assets/_Projet/Scripts/Core/Editor/DiningLayoutPlanEditModeTests.cs`

Suite EditMode (`#if UNITY_EDITOR`, categoría `VDC_L4_12_DINING_LAYOUT`), **22 pruebas**:

| Prueba | Qué verifica |
| :--- | :--- |
| `Tables_MatchOwnerDecisionFourTableLayout` | Exactamente 4 mesas en (11,9), (19,9), (11,12), (19,12) y tamaño 2x2. |
| `Tables_UseHumbleStarterFurniture_AndFourChairs` | 4 mesas `table_wood`, 16 sillas como máximo (`LessOrEqual`), 4 sillas por mesa y todas `chair_wood`. |
| `Center_IsKeptAsCirculation_WithoutTables` | Ninguna mesa invade el centro (13..16, 10..11): la mesa central fue retirada. |
| `Layout_IsSymmetricUnderHalfTurnAboutRoomCenter` | Mesas y sillas son invariantes bajo giro de 180° respecto al centro del comedor. |
| `Tables_AreInsideDiningRoom` | Huella completa dentro de (8,7,16,9). |
| `Tables_KeepAtLeastOneCellBetweenThem` | ≥1 celda entre huellas de cualquier par de mesas. |
| `Chairs_AreInsideDiningRoom` | Cada silla dentro del comedor. |
| `Chairs_KeepClearOfWalls` | Ninguna silla en la banda pegada a muro. |
| `Chairs_AreAdjacentToTheirOwnTable_AndMatchDeclaredSide` | Adyacencia ortogonal a SU mesa y lado declarado consistente. |
| `Chairs_FacingRotation_MatchesChairRuntimeRule` | Réplica de `Chair.UpdateChairFacing` coincide con la rotación del plano. |
| `NothingBlocksKitchenDoor` | (13,6)/(13,7) libres y protegidos por `BuildManager`. |
| `NothingBlocksMainEntrance` | Fila (14..17,15) libre y (16,15) canónica libre. |
| `ServiceSpine_X13_IsCompletelyClear` | Columna de servicio `x = 13` libre en todo el comedor. |
| `PathFromCustomerEntrance_ReachesEveryTable` | BFS desde (16,15) llega a borde de cada mesa. |
| `PathFromKitchenDoor_ReachesEveryTable` | BFS desde (13,7) llega a borde de cada mesa. |
| `PathFromEntrance_ReachesKitchenDoor_ForServiceAndDeliveryCounter` | La entrada conecta con la puerta de cocina. |
| `NoFurnitureOverlaps` | Mesas, sillas y decoración de piso no comparten celdas. |
| `Ids_AreUnique` | Sin ids duplicados. |
| `FloorDecorations_AreInsideDiningRoom` | Decoración de piso dentro del comedor (≥4 esquineras). |
| `WallDecorations_AreAnchoredOnWalls_NotInDoorway` | Decoración de muro colgada de muro real y fuera del vano. |
| `DiningBounds_MatchGridManagerDefaults` | `DiningBounds` == `GridManager.diningBounds` por defecto. |
| `AsciiMap_ShowsFourTablesSixteenChairsAndClearDoorways` | El mapa ASCII dibuja 16 celdas de mesa, ≤16 sillas, 4 esquinas, 4 de entrada y 1 puerta en 9 filas. |

La búsqueda de camino es un BFS de 4 vecinos sobre `DiningBounds` que evita `DiningLayoutPlan.BlocksMovement` (mesas, sillas y decoración de piso que bloquea).

---

## 7. Supuestos

- El comedor es exactamente `x = 8..23`, `y = 7..15` (Floor_Dining y `GridManager.diningBounds` serializado).
- La puerta de cocina es la única conexión cocina-comedor (`x = 13`, muro divisor `y = 6`).
- Los clientes entran y salen por (16,15) (`CustomerManager.entranceGridPos/exitGridPos`).
- Las sillas en juego son triggers no bloqueantes (`Chair.EnsureNonBlockingColliders`); el plano es más estricto y las trata como obstáculo para garantizar pasillos reales.
- Las decoraciones de esquina se integrarán como mobiliario 1x1 con collider; si fueran triggers, los pasillos siguen siendo válidos (el plano sería más estricto que el juego).
- `DeliveryCounter` sigue en (20,1) según R15 y el corredor central de cocina `y = 2..4` sigue libre.

---

## 8. Pendientes / TODO (para Codex o el dueño)

1. **Integración en el generador** (`RestaurantSceneSetupEditor.cs`, sección *Dining Tables & Chairs*): reemplazar el bucle actual por `DiningLayoutPlan.Tables/Chairs` (silla por casilla de grilla, no por offset ±1.2) y añadir las decoraciones. No lo hice yo: el archivo es de Codex.
2. **Arte faltante** (regla de arte de la tarjeta): no existe sprite ni `FurnitureSO` de cuadro de pared ni de pizarra de menú (`requiresArt: true` en el plano). Codex debe dibujarlos/crearlos o mapearlos a la mejor pieza existente.
3. **SO de buganvilia**: la imagen existe (`Art/Environment/Decorations/decor_planter_bougainvillea.png`) pero no hay `FurnitureSO`. Fallback propuesto en el plano: `plant_potted` (SO 1x1 existente).
4. **Revisión visual en Unity** del plano integrado (no se ejecutó Unity en esta tarea).

---

## 9. Verificación y límites

- Archivos modificados releídos completos tras guardarlos; llaves balanceadas; `#if UNITY_EDITOR` cerrado con `#endif`; solo tipos existentes (`RectInt`, `Vector2Int`, `Vector2`, `Mathf`, `HashSet`, `Queue`, `Dictionary`, `StringBuilder`, `BuildManager.IsDiningDoorwayCell`, `GridManager.diningBounds`).
- Cada aserción de la suite se contrastó a mano contra los datos del plano (posiciones, adyacencia y lado de las 16 sillas, rotaciones, eje `x = 13`, BFS entrada/cocina→cada mesa, simetría de 180°, mapa ASCII).
- Comparaciones explícitas sobre objetos Unity donde aplica (`UnityEngine.Object.DestroyImmediate`, sin `== null` implícito sobre `UnityEngine.Object`).
- **No se ejecutó Unity ni se compiló.** La validación de compilación queda para el turno único de compilación.
- No se hicieron operaciones git, no se borraron archivos, no se tocó arte ni `.meta`.
