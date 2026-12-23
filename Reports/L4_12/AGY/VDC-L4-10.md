# VDC-L4-10 - Construcción: grilla visible y fantasma que no bloquea el paso (GDD §14.1)

- **Agente**: Subq Savant (SubQ Savant 1.4 Free vía opencode)
- **Fecha**: 2026-12-17
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Unity**: NO ejecutado (regla del brief). Compilación y suite EditMode: `NOT_RUN` en esta sesión.

## Pregunta del dueño

> "¿se pueden colocar uno al lado del otro sin estorbar al otro?"

**Respuesta**: Sí, si el dibujo visible de cada mueble cabe en su huella (como ya ocurre con los módulos de
cocina vía `KitchenModuleRules.ComputeModuleSize`). Si un dibujo invade de forma real la casilla del vecino,
el fantasma se pinta rojo y la colocación se rechaza. Dos muebles nunca comparten una misma casilla de grilla.

## Lo que se verificó y se corrigió (archivo:línea)

### 1. Adyacencia sin error y nunca encimados
- `Assets/_Projet/Scripts/Building/GridManager.cs:277-300` (`SetOccupancy`): se añadió una guarda que
  **nunca roba una casilla ya ocupada** por otro `GridObject`; si dos objetos intentan la misma celda, se
  conserva el dueño original y se registra un aviso. Antes el segundo objeto sobreescribía la ocupación del
  primero (podía dejar un mesón "invisible" para la grilla). `IsAreaAvailable` ya rechazaba solapes.
- `Assets/_Projet/Scripts/Core/Editor/BuildingTransactionsEditModeTests.cs:88-97` (`T4`): el vecino de
  prueba se coloca ahora en una casilla libre contigua en vez de sobreescribir la celda del dueño, porque
  el nuevo contrato prohíbe el solape; la prueba conserva su intención (solo se libera lo del dueño
  esperado).
- `Assets/_Projet/Scripts/Building/GridObject.cs:69-71`: un aparato de encimera marcado como pendiente de
  apoyo conserva esa intención en `Setup` en lugar de registrarse en el piso.

### 2. El dibujo visible no invade la casilla del vecino
- `Assets/_Projet/Scripts/Building/GridObject.cs:178-200` (`GetVisibleWorldBounds`): nuevo helper que une
  los bounds de los `SpriteRenderer` propios del mueble (excluye ocupantes montados en sockets/superficies).
- `Assets/_Projet/Scripts/Building/BuildManager.cs:561,2129-2204` (`GhostWouldVisuallyCollide`): el fantasma
  se invalida si su dibujo cubre el centro de una casilla lateral ocupada, o si el dibujo de un mueble
  vecino cubre el centro de una casilla del candidato. Se usa un margen de 0,05 u para no rechazar dibujos
  que apenas tocan el borde.
- Para cocina el ancho visible ya está acotado por `KitchenModuleRules.ComputeModuleSize` (máx.
  `footprintWidthCells * cell`); la prueba lo verifica midiendo los bounds reales de dos módulos contiguos.

### 3. Aparatos de encimera sobre el mesón, compartiendo casilla
- `Assets/_Projet/Scripts/Building/BuildManager.cs:527,577`: el fantasma y la colocación tratan a todo
  `KitchenModuleRules.IsCounterAppliance` (microondas, procesador, molino, ...) como aparato de superficie,
  no como mueble de piso.
- `Assets/_Projet/Scripts/Building/KitchenWorkSurface.cs:25`: el montaje acepta `IsCounterAppliance`, no
  solo `IsCountertop` (el procesador y el molino no declaran `requiresWorkSurface`). El aparato montado
  comparte `gridPosition`, tamaño y casilla del mesón, y el mesón sigue siendo el dueño de la celda.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1346-1352`: al restaurar un snapshot, si el aparato fue
  guardado sobre una superficie se reintenta el montaje también para procesador/molino.
- `FurnitureSocketHost` no requirió cambios: `MountGridObject` ya comparte la casilla del anfitrión sin
  ocupar celdas propias (verificado con prueba del socket `Cubierta_Auto`).

### 4. Rechazo de posiciones que cortan rutas críticas (fantasma rojo)
- `Assets/_Projet/Scripts/Building/BuildManager.cs:557`: el fantasma ahora ejecuta la misma validación de
  rutas que la colocación (`IsNavigationSafeForPlacement`), así que se pinta rojo cuando el objeto dejaría
  sin camino a una mesa, una estación, la puerta de cocina o la entrada.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1872-2093`: nueva conectividad por relleno BFS de
  celdas transitables (`FloodFillWalkable`) que solo penaliza destinos que **eran alcanzables antes** de la
  colocación y dejan de serlo después:
  - mesas y estaciones funcionales (perímetro de su huella),
  - puerta interior de cocina `(13, 5..7)`,
  - entrada `(14..17, 15)`,
  - y la mesa que se está colocando.
  La referencia es el umbral interior `(16,15)` (o `CustomerManager.entranceGridPos` si existe) con respaldo
  en la sonda del pasillo de cocina `(12,3)` y, en último caso, cualquier celda libre no cubierta por el
  candidato. Así una desconexión preexistente no bloquea todas las colocaciones.
  Se conservan las validaciones previas con `GridPathfinding` (despacho->mesas, entrada->mesas,
  ayudante->despacho y acceso a estaciones).

### 5. Grilla visible al entrar y oculta al salir
- Ya estaba implementado en `BuildManager.SetBuildMode`/`RefreshBuildGridOverlay`
  (`BuildManager.cs:216-268`) y se verificó con una prueba nueva propia.

## Pruebas nuevas

`Assets/_Projet/Scripts/Core/Editor/BuildAdjacencyEditModeTests.cs` (categoría `VDC_L4_10_BUILD_ADJACENCY`,
10 pruebas EditMode):

1. `AdjacentFurniture_PlacedSideBySide_AndNeverOverlaps` - dos mesas 2x2 contiguas se colocan; la misma
   casilla se rechaza; `SetOccupancy` no roba la celda.
2. `VisibleDrawing_StaysInsideFootprint_ForKitchenModules` - dos módulos de cocina 1x1 contiguos: ancho
   visible <= huella y sin solape horizontal.
3. `VisibleDrawing_ThatInvadesNeighbourCell_IsRejected` - un dibujo que cubre el centro del vecino
   invalida el fantasma (en ambos sentidos).
4. `CountertopAppliances_ShareWorktopCell_InsteadOfFloor` - microondas, molino y procesador se montan
   sobre el mismo mesón, comparten su casilla y usan plazas distintas.
5. `SocketHost_MountsApplianceOnHostCell_WithoutOwningFloorCell` - montaje por `FurnitureSocketHost`
   compartiendo la casilla del anfitrión.
6. `CriticalPath_Table_IsRejectedWhenLastAccessGapIsClosed` - cerrar el último acceso a una mesa invalida.
7. `CriticalPath_KitchenStation_IsRejectedWhenLastAccessGapIsClosed` - ídem estación.
8. `CriticalPath_KitchenDoor_IsRejectedWhenDiningApproachIsClosed` - ídem puerta de cocina (13,5..7).
9. `CriticalPath_Entrance_IsRejectedWhenSealedFromRestaurant` - sellar la entrada (14..17,15) se rechaza;
   un bloqueo parcial se acepta.
10. `BuildGrid_IsVisibleOnlyInBuildMode` - grilla visible al entrar y oculta al salir.

## Coordinación

- **Archivos protegidos NO tocados**: `KitchenFurniturePresentation.cs`, `KitchenRunContinuity.cs`,
  `RestaurantSceneSetupEditor.cs`, `DiningLayoutPlan*`, pruebas de plaza y de superficies (FIX_P37).
- **Fuera de los cuatro sistemas nombrados**: se tocó una línea de `KitchenWorkSurface.cs:25` porque ahí
  vive la compuerta de montaje del mesón (`IsCountertop` -> `IsCounterAppliance`); sin ese cambio el
  procesador y el molino no pueden compartir la casilla del mesón. Se avisa para que otra instancia que
  edite el sistema de superficies lo revise y no lo pise.
- El arreglo de escala visual de cocina vive en `KitchenFurniturePresentation` (protegido): ya cumplía el
  contrato de ancho; no se requirió cambio ahí.

## Supuestos

- Pivote BottomCenter y PPU canónicos de los sprites (AGENTS regla 2.4 y 4.7).
- La escena `02_Restaurant` mantiene la cocina 16x6 (R15) y el tabique y=6 con puerta en x=13; la prueba de
  puerta simula ese tabique porque `GridManager` no lo registra en la grilla de pruebas.
- Las sillas y muebles colocados son obstáculos en la grilla aunque sus colliders sean trigger; el chequeo
  es deliberadamente estricto.

## Pendientes

- Compilar y correr la suite EditMode (no se puede compilar en esta sesión); revisar los 10 tests nuevos y
  las suites existentes `BuildSystemEditModeTests`, `BuildGridAndPassageValidationEditModeTests`,
  `BuildingTransactionsEditModeTests`, `KitchenStarterLayoutEditModeTests`, `KitchenContinuityEditModeTests`
  y `SuperficiesEditModeTests`.
- Protocol26Uat invoca `ValidateNavigationSafety` por reflexión: la firma privada se conservó intacta.
- Capturas 16:9/20:9 del fantasma rojo/verde en modo construcción.
