# COCINA_VISUAL · 17 de diciembre de 2026

- **Tarea:** COCINA_VISUAL (subq, solo codigo)
- **Agente:** subq-savant (SubQ Savant 1.4 Free via opencode)
- **Estado:** `ENTREGADA_PARA_REVISION`
- **Entrada:** `Reports/QA_Capturas/16_cocina_runtime_pass38.png` e informe `Reports/L4_12/COCINA/ORDEN_COCINA.md` de Codex.
- **Limites respetados:** no se abrio Unity, no se editaron escenas `.unity`, arte, `.png`, `.meta`, `SaveData.cs` ni se hicieron operaciones de Git. Sin commit ni push.
- **Coordinacion:** no se tocaron `Table.cs`, `CustomerController`, `DaySummary*`, `DiningLayoutPlan*`, la celebracion L2-08 ni las pruebas de plaza/superficies.

## 1. Diagnostico y correcciones

### 1.1 Puerta gigante (`Door_Kitchen`)

`door_kitchen_closed.png` mide 32x64 px a PPU 16, es decir, 2x4 celdas de mundo. Ambas rutas que crean la puerta la instanciaban con escala 1:

- `RestaurantSceneSetupEditor.cs:542-563` (ruta de reparacion `EnsureCanonicalKitchenShell`).
- `RestaurantSceneSetupEditor.cs:2094-2105` (ruta de generacion `SetupPhysicalWorldEntities`).

A 2 celdas de ancho cubria la casilla vecina y a 4 de alto invadia toda la fila 5 (meson, papelera y mesa de amasado).

**Correccion:** nueva regla `KitchenModuleRules.ComputeDoorScale` (`KitchenFurniturePresentation.cs:69-80`) que devuelve una escala uniforme para que la puerta mida como maximo 1 celda de ancho y `DoorHeightCells = 2` celdas de alto (`KitchenFurniturePresentation.cs:15`). Para el sprite actual devuelve 0,5 (1x2 celdas). Se aplica en ambas rutas (`RestaurantSceneSetupEditor.cs:559` y `:2094-2095`). El collider trigger existente (1,2x1,8) se conserva.

### 1.2 Aparatos flotando en la pared (procesador 11,5 · molino 21,5 · microondas 22,5)

`KitchenFurniturePresentation.cs:258-269` apoyaba la base visible en `KitchenRunContinuity.TryGetCounterTop`, que devuelve el borde **trasero** de la franja de acero, pegado a la pared (worldY -5,69 en la fila 5). Los frascos y la batidora del generador viven en la linea frontal del meson (-6,30 y -6,27, `RestaurantSceneSetupEditor.cs:629-634`).

**Correccion:**

- `KitchenRunContinuity.CounterSurfaceInset = 0.5` (`KitchenRunContinuity.cs:26-30`): media celda, del borde trasero al borde frontal visible de una cubierta de 1 celda de profundidad.
- Cada tramo guarda `surfaceY = topY - CounterSurfaceInset * cell` (`KitchenRunContinuity.cs:226-234`).
- Nuevo `KitchenRunContinuity.TryGetCounterSurface` (`KitchenRunContinuity.cs:82-98`); `TryGetCounterTop` se conserva para el borde trasero.
- `KitchenFurniturePresentation.cs:258-269` usa la superficie frontal. La base visible de los tres aparatos queda en -6,19 en la fila 5, a 0,04-0,11 de la linea de frascos/batidora, y 0,5 por debajo del borde trasero anterior.
- `KitchenRunContinuity.SupportHeight` pasa de `internal` a `public` (`KitchenRunContinuity.cs:262`) para que las pruebas EditMode puedan fijar el plano esperado.

### 1.3 Escurridor de platos flotando (`Prop_DishRack` sobre `Prop_DishCounterBase` en 19,1)

El escurridor se asentaba por `KitchenSurfaceAnchor` sobre `bounds.max.y` del mueble base. Como el sprite del mueble tiene padding transparente y esta escalado a 1,53 en Y, ese maximo queda muy por encima de la cubierta visible y el prop aparecia en el pasillo. Tampoco habia un margen calibrado: el anclaje canonico lo dejaba en `topMargin = 0,20`.

**Correccion:** `RestaurantSceneSetupEditor.SeatCountertopProp` (`RestaurantSceneSetupEditor.cs:675-700`) apoya el prop en la altura declarada del socket `Socket_escurridor` (espacio local del mueble, escalado por su lossyScale) y configura el `KitchenSurfaceAnchor` con el margen exacto `bounds.max.y - targetY`, de modo que el runtime reproduce la misma altura. Se invoca despues del anclaje canonico (`RestaurantSceneSetupEditor.cs:663-665`) para que no sea sobrescrito. La posicion del escurridor viene ahora del mueble (`RestaurantSceneSetupEditor.cs:619`), no de una coordenada fija.

### 1.3bis Papelera

`Prop_WasteBin` pasa a `sortingOrder = 6` (`RestaurantSceneSetupEditor.cs:650-652`), por delante de la puerta (orden 4) y del resto de props de cocina. Su base visible queda dentro de la fila 5 (calculada en -6,82..-6,15 con `SeatFloorProp`), sin solaparse con la puerta ya encogida (x -3..-2, y -6..-4).

## 2. Pruebas EditMode

En `Assets/_Projet/Scripts/Core/Editor/KitchenContinuityEditModeTests.cs`:

- `GeneratedCounterStation_RestsOnCounterSurface` (`:31-70`): los tres aparatos quedan en la superficie frontal, media celda por debajo del borde trasero, apoyados sobre el dibujo del meson.
- `CounterSurface_IsHalfCellInFrontOfSteelTop` (`:72-84`): separacion exacta entre superficie frontal y borde trasero.
- `DoorScale_FitsOneCellWideAndDoorHeight` (`:86-98`): la puerta nunca supera 1 celda de ancho ni 2 de alto, con 4 casos (incluido un sprite 4x8).
- `DishRack_SeatsOnDeclaredSocketPlane_OfItsBase` (`:100-137`): el escurridor queda en la altura del socket, por debajo del maximo del sprite del mueble y con el margen del ancla igual al padding.

En `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs`:

- `KitchenDoorSpriteFitsOneCellWideAndNormalDoorHeight` (`:112-124`): valida el sprite real `door_kitchen_closed.png` contra la regla.

## 3. Supuestos

- `cellSize = 1` en la escena y en las pruebas sin `GridManager`.
- La cubierta de una celda de profundidad se proyecta en media celda: borde trasero (pared) y borde frontal (plano de apoyo de props).
- El `localPosition.y` del socket `Socket_escurridor` (0,28-0,311) es la altura declarada de la cubierta del mueble base; el padding transparente del sprite justifica el margen calculado.
- El sprite de la puerta abierta comparte lienzo con el cerrado.

## 4. Pendientes

- Claude: aplicar `RepairRestaurantSceneStations` y capturar 16:9 y 20:9 para revisar visualmente. Las pruebas de escena existentes asumen la escena regenerada.
- Calibrar `KitchenRunContinuity.CounterSurfaceInset` si el propietario quiere la linea exacta de frascos/batidora (-6,30): con 0,5 queda en -6,19.
- Codex (arte): si el padding transparente del mueble base o de la puerta cambia, recalibrar el margen del ancla y la escala de la puerta respectivamente. No se genero ni modifico ningun PNG.
