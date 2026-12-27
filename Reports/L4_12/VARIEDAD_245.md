# VARIEDAD_245 — Resumen de cambios

## Archivos modificados
1. `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`
2. `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.CiudadViva.cs`
3. `Assets/_Projet/Scripts/Core/Editor/CiudadFachadas243EditModeTests.cs`

---

## Cambios línea por línea (referencia en `PlazaCompositionBuilder.VicunaCity2026.cs`)

- **~1735–1739 (`BuildCity2026RestaurantAndSuppliers`)**: Se agregaron `Chacabuco_Jardinera_99` (`99.5f`) y `Chacabuco_Jardinera_104` (`104.5f`) para cerrar los huecos de 1 casilla entre Tomás (`95..99`), Bruno (`100..104`) y Condimentos (`105..109`).
- **~2060 (`BuildCity2026LandmarksAndPois`)** y **`PlazaCompositionBuilder.CiudadViva.cs:542` (`LocateCiudadVivaPoisPure`)**: Se reemplazó `BlockPlan.Mix(...) % GenericSignlessFacadePaths.Length` por `BlockPlan.MixIndex(..., GenericSignlessFacadePaths.Length)` usando mezcla de bits altos sin negativos.
- **~2297–2301 (`BlockPlan` constructor)**: Se reservaron `(91, -12, 4, 5)`, `(99, -12, 1, 5)`, `(104, -12, 1, 5)` y `(109, -12, 4, 5)` para el relleno de la cuadra al este de Arturo Prat en Chacabuco.
- **~2450–2545 (`BlockPlan.MixIndex`, `PaintAtCell`, `GetCroppedTile`, `PaintRoofTiled`, `PaintTree`)**:
  - `MixIndex(x, y, modulo)`: mezcla de 32 bits sin signo (`uint` Murmur3/Wang finalizer) desplazando bits altos (`h >> 8`).
  - `PaintRoofTiled`: divide cualquier techo en submódulos del tamaño nativo del sprite y recorta los bordes con `Sprite.Create` (cacheados por `(Tile, wTiles, hTiles)`) a escala `1:1` (16 px/casilla) sin deformación, anclando siempre una pieza en `centerCell`.
  - `PaintTree`: dibuja `decor_arbol_pimiento` conservando exactamente la proporción ancho/alto de su PNG, apoyado en la base (`bed.yMin`), centrado, permitiendo sobresalir hasta 1 casilla arriba si no tapa una fachada o calle (`CanTreeOverhangTop`), y colocando 2 árboles proporcionados lado a lado cuando el rectángulo es lo bastante ancho (`bed.width >= 2 && th2 >= 2f && tw1 <= halfW + 0.01f`).
- **~2680–2745 (`BlockPlan.Place`)**: Usa `PaintRoofTiled` para techos y `PaintTree` para `tree` en `patios` y sus 4 capas horarias, manteniendo intactos `Reserve(r)` y `AddSolidBox`.
- **~2840–2915 (`BlockPlan.Populate`, bucle `houses`)** y **~3520–3590 (`ComputePureBlockPlans`)**: Usa `MixIndex` y un historial por vereda (`sidewalkHistory` / `simSidewalkHistory`) que evita repetir el mismo dibujo dentro de las últimas 3 casas de la misma vereda (relajando a 2, luego 1, luego 0 para nunca dejar huecos vacíos), conservando la regla de no dejar sobrantes de 1 celda.
- **~3215 (`BlockPlan.Populate`, bucle `parcels`)**: Agrega guarda `garden.width < 2 || garden.height < 2` antes de elegir `tree` y usa `MixIndex`.
- **~3255–3295 (`BlockPlan.Populate`, franja Chacabuco)**: Coloca techos traseros (`FillChacabucoBackRoof`) en `Y = -7..-6` detrás de Farmacia, Casa de la Cultura, Museo Entomológico, Elena y Marina, y casas de relleno `Manzana_Chacabuco_91` y `Manzana_Chacabuco_109` (con `BoxCollider2D` sólido y sus 4 capas horarias) + techos traseros en `Y = -7` al este de Prat, sin mover locales, `RestaurantFacade`, `RestaurantDoor`, NPCs ni triggers.
- **~3345–3395 (`BlockPlan.PopulateOutskirts`)**: `Draw` usa `PaintTree` cuando recibe `tree` y `variant` usa `MixIndex`.

---

## Pruebas agregadas (`CiudadFachadas243EditModeTests.cs`)
- `CasasDeRellenoVariadas`
- `ArbolesConProporcion`
- `ChacabucoSinHuecos`

---

## Riesgos detectados
1. **Compilación y EditMode no ejecutados**: Al estar prohibida la consola y abrir Unity en esta sesión, falta verificar la compilación C#, re-hornear `05_Vicuna.unity` con `BuildVicunaCity2026Batch()` y correr `CiudadFachadas243EditModeTests` y `VicunaCity2026EditModeTests`.
2. **Ancho de `GenericSignlessFacadePaths` en `PlaceChacabucoFillerHouse(91/109, 4)`**: Si ninguna casa de `GenericSignlessFacadePaths` tuviera ancho `<= 4` casillas, `PlaceChacabucoFillerHouse` retornaría sin colocar nada; actualmente existen variantes de 4 casillas (`casa_hoy_porton`, `casa_hoy_celeste`, etc.), por lo que se recomienda confirmar en la corrida de `ChacabucoSinHuecos`.
3. **`Tilemap_Manzanas` y `Tilemap_Patios` con `PaintTree`/`PaintRoofTiled`**: Al almacenar el ancla en `centerCell` de `bed` / `r`, los extremos visuales de árboles altos o de 2 árboles en un mismo `bed` dependen de `chunkCullingBounds = (6, 6, 0)` (ya configurado en `CreateTilemapLayer`). Conviene revisar visualmente en la captura de Chacabuco y esquinas de barrio tras re-hornear.
