# VIAS_248 — Ensanche de calles, línea central, pasos de cebra y cruces reales en Vicuña

## 1. Resumen de cambios realizados

### A. Ancho de calles y veredas
- **`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`**:
  - `ResolveOsmRoadWidthTiles` + `IsSegmentInCenter`: las calles dentro de `CiudadSecciones.LimitesCentro` pasan a medir **5 casillas** de calzada (2 pistas de 2 casillas + 1 casilla central con línea amarilla); las calles pavimentadas fuera del centro miden **3 casillas** con línea central amarilla; pasajes y senderos (`IsMinorPassage`, `footway`, `path`, `track`, `steps`, `alley`) conservan su comportamiento anterior sin asfalto.
  - `RasterizeExactWidthRoadSegment`: agregado soporte para `WidthTiles >= 5` con `offsets = { -2f, -1f, 0f, 1f, 2f }` y `WidthTiles >= 3` con `{ -1f, 0f, 1f }`.
  - `MergeCloseParallelSegments`: ajustado `minSep` para vías perimetrales de 5 casillas (`5.0f`).
- **`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.CiudadViva.cs`**:
  - `BuildSidewalkCellsFromRoads`: primera pasada de 1 casilla de vereda alrededor de todas las calzadas y segunda pasada de 2 casillas en calles del centro cuando hay espacio (excluyendo plaza `26..86, 2..52` y la franja comercial de Chacabuco `X 26..83, Y -12..-6` donde `RestaurantFacade`, `Store_Supermercado_Unimarc` y `Store_BancoPatito_Vicuna` llegan hasta `Y=-6`, manteniendo libre la vereda sur en `Y=-5`).

### B. Ejes de la plaza, Torre Bauer y frentes
- **`PlazaCompositionBuilder.VicunaCity2026.cs`**:
  - `CityVerticalAxes` y `CityHorizontalAxes` + segmentos perimetrales en `BuildCleanedRoadSegments`:
    - **Chacabuco** = `-1.5f` (filas `-4..0`, línea en `-2`).
    - **Gabriela Mistral** = `55.5f` (filas `53..57`, línea en `55`).
    - **San Martín** = `22.5f` (columnas `20..24`, línea en `22`).
    - **Arturo Prat** = `89.5f` (columnas `87..91`, línea en `89`).
    - Resto de ejes conservados en sus coordenadas actuales.
  - `City2026StorefrontPositions`: `Tienda_Queseria_Sofia` movida a `(16f, 11f, 0f)` y `Tienda_Bazar_Amelia` a `(16f, 19f, 0f)` dejando 2 casillas de vereda (`X=18..19`) al oeste de San Martín; actualizadas sus reservas y veredas frontales (`X=14..19, Y=9..10` y `Y=17..18`).
  - `City2026TorreBauerPosition`: nueva constante propia `new Vector3(15.5f, 48.5f, 0f)` (costado oeste de San Martín, justo al sur de la esquina con Gabriela Mistral, base en vereda/plazoleta sin tapar calzada); actualizada reserva en `BlockPlan` (`12, 46, 7, 6`) y `AdjustPoiPositionToAvoidConflicts` para `VIC-001`, `VIC-002` `(14.5f, 41f)` y `VIC-007` `(14.5f, 29.5f)`.
  - `POI_esquina_mistral_prat`: movido a `(80, 60, 5, 5)` para respetar la vereda norte de Gabriela Mistral (`Y=58..59`) y oeste de Arturo Prat (`X=85..86`).
  - Frente sur de Chacabuco (`RestaurantFacade` en `56,-11`, puerta en `Y=-5.6`, `Unimarc`, `Banco Patito`, `Elena`, `Marina`, etc.) intacto; `VeredaComercial_Banca_*` y `VeredaComercial_Farol_*` desplazados a `Y=-4.6f` (vereda `Y=-5`); `Manzana_Chacabuco_91` (ahora calzada/vereda de Prat) sustituida por `Chacabuco_Jardinera_94` en `94.5f`.

### C. Línea central amarilla
- **`PlazaCompositionBuilder.VicunaCity2026.cs` (`BuildCity2026Tilemaps`)**:
  - Se aplica `road_asphalt_vicuna` en el eje central de todas las calles de 3 o más casillas y se suprime mediante `IsNearIntersection(cell, isHoriz)` tanto dentro de los cruces (`mask == 3`) como en las 2 casillas previas a cada cruce a lo largo del eje de la calle.

### D. Pasos de cebra
- **`PlazaCompositionBuilder.VicunaCity2026.cs` (`BuildCity2026CrosswalksAndStreetSigns`)**:
  - `PasoCebra_Restaurante_Plaza` actualizado a `City2026CrosswalkCenter` (`56f, -1.5f`), `rotZ = 90f` y escala adaptada al ancho completo de 5 casillas.
  - Detección automática de componentes conexos de cruces (`roadOrientMask == 3`) dentro de `LimitesCentro` para colocar pasos de cebra en sus cuatro bocacalles (1 casilla antes del cruce, alineados con la vereda, girados `90°` o `0°` según la calle y escalados al ancho completo de la calzada), omitiendo cualquier celda dentro de la plaza (`26..86, 2..52`).

### E. Dependencias de las calles
- **`Assets/_Projet/Scripts/Urban/CiudadSecciones.cs`**: `LimitesFilasNorteASur` actualizado de `0` a `-2` (`{ 193, 97, 55, -2, -88 }`) para seguir el centro de Chacabuco sin huecos ni traslapes.
- **`Assets/_Projet/Scripts/Urban/GuiaCiudad.cs`**: actualizados `xs`, `ys` (rutas por veredas y pasos de cebra), `ManzanasBloqueadas` (Sofía/Amelia), `TiendasCanonicas` (`shop_sofia`, `shop_amelia`), `DocToWorld`/`WorldToDoc` y `VIC-001`.
- **`Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs`**: actualizadas etiquetas `MainStreetLabels` a los nuevos ejes.
- **`Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs`**: actualizados `sidewalkWaypointsNorth`, `sidewalkWaypointsWest`, `plazaWaypoints` y `plazaToRestaurantPath` a las veredas y paso de cebra vigentes.

### F. Corrección de 3 fallas adicionales
1. **`GuiaCiudad.cs` (`ConstruirGrafoCalles`)**: cada tramo en `rawSegments` ahora se parte en **todas** sus intersecciones reales con el resto de los tramos (`TrySegmentIntersection` + `AddEndpointSplitIfNear` para uniones en T dentro de `1.25f`) antes de crear nodos, corrigiendo el desvío de `VIC-042` a `VIC-044`.
2. **`PlazaCompositionBuilder.VicunaCity2026.cs` (`DeduplicateAndSeparateStreetFurniture` y `ResolveStreetSignPosition`)**: todo `Paradero_*` (incluido `Paradero_terminal`) y `Cartel_Calle_*` exige quedar sobre una celda válida de `sidewalkCells` (fuera de `roadCells` y fuera de colisionadores sólidos), reubicando al punto de vereda más cercano cuando su posición inicial cae dentro de una manzana o sobre calzada.
3. **`CiudadFachadas243EditModeTests.cs` (`LetrerosYMueblesSinEncimar_Y_TorreBauerIntacta`)**: compara la Torre Bauer contra `PlazaCompositionBuilder.City2026TorreBauerPosition` en lugar de `(25f, 51f)`.

### Pruebas nuevas
- **`Assets/_Projet/Scripts/Core/Editor/CiudadCallesEditModeTests.cs`** (`[Category("VDC_VIAS_248")]`):
  - `AnchoDe5YLineaCentral_EnCallesPlaza_Carrera_Condell_OHiggins_YYungay`
  - `CebrasCompletasEnCrucesPlaza_Y_CeroAsfaltoOCebraEnPlaza`
  - `NingunColisionadorSolidoSobreCalzada_Y_EdificiosYPuntosVicExisten`
  - `CaminarDesdePuertaRestaurante_AlcanzaLas16Secciones`
  - `GuiaCiudad_CrucesRealesVic042AVic044_Y_ParaderosYCartelesEnVereda`

---

## 2. Pruebas viejas ajustadas y motivo

1. **`Assets/_Projet/Scripts/Core/Editor/CiudadFachadas243EditModeTests.cs`**:
   - `LetrerosYMueblesSinEncimar_Y_TorreBauerIntacta`: comparaba la Torre Bauer con `(25f, 51f)`; actualizada a `PlazaCompositionBuilder.City2026TorreBauerPosition` (F.3).
   - `ChacabucoSinHuecos`: `AssertNoWideGaps(91, 112)` ajustado a `AssertNoWideGaps(92, 112)` porque la columna `91` pasó a ser calzada de Arturo Prat (`87..91`).
2. **`Assets/_Projet/Scripts/Core/Editor/CiudadVivaEditModeTests.cs`**:
   - `TopeDeObjetos_Y_ProtegidosSinMoverse`: comparaba la Torre Bauer con `(16f, 53f)`; actualizada a `PlazaCompositionBuilder.City2026TorreBauerPosition`.
3. **`Assets/_Projet/Scripts/Core/Editor/CiudadSeccionesEditModeTests.cs`**:
   - `DebenEstarCargadas_HisteresisCarga22YDescarga34`: ajustado el punto de prueba de descarga de `-35f` a `-37f` porque el corte sur de `S10`/`S14` se movió de `y=0` a `y=-2` (`-2 - 35 = -37`, distancia `> 34`).
4. **`Assets/_Projet/Scripts/Core/Editor/VicunaCity2026EditModeTests.cs`**:
   - `NoGroundVoids_WalkableConnectivityBfs_AndMobileChunkCulling`: destinos BFS de `Quesería Sofía` y `Bazar Amelia` actualizados de `(23, 13)` y `(23, 21)` (ahora calzada de San Martín `X=20..24`) a `(18, 13)` y `(18, 21)` (su nueva vereda oeste).

---

## 3. Riesgos y pendientes

- **Compilación y ejecución en Unity**: al estar prohibidos la consola, Unity y git en esta sesión, queda pendiente compilar, ejecutar `BuildVicunaCity2026Batch()`, `CiudadSeccionesBuilder.GenerarSeccionesBatch()` y correr las suites `CiudadCallesEditModeTests`, `CiudadFachadas243EditModeTests`, `CiudadVivaEditModeTests`, `CiudadSeccionesEditModeTests`, `VicunaCity2026EditModeTests` y `GuiaCiudadEditModeTests`.
- **Re-horneado de escenas**: las escenas `05_Vicuna.unity` y `Assets/_Projet/Scenes/Ciudad/*.unity` no fueron tocadas directamente; deben regenerarse ejecutando `BuildVicunaCity2026Batch()` y `GenerarSeccionesBatch()` en Unity.
- **Lotes en `BuildSidewalkCellsFromRoads`**: al ampliar las veredas del centro a 2 casillas, algunas manzanas pequeñas o en esquina reducen su profundidad en 1 casilla; conviene verificar en la pasada de Unity que `Manzanas2`, `Manzanas3` y `Manzanas5` en `VicunaCity2026EditModeTests` sigan en verde.
