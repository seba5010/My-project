# RESUMEN CALLES1 — Limpieza de Red Vial OSM en `05_Vicuna.unity` (Pasada 23)

- **Fecha:** 2026-12-16
- **Escena horneada:** `Assets/_Projet/Scenes/05_Vicuna.unity` (vía `BuildVicunaCity2026Batch`)
- **Escenas/activos intocados:** `02_Restaurant.unity`, Plaza Gabriela Mistral V3, Memorial Gabriela Mistral v5 (`SHA-256 D15DF0B9...`), Torre Bauer v4 (`SHA-256 18DC504A...`), Lotes de comida 01–08, ningún `.png` de arte generado ni modificado.
- **Comparativa visual entregada:** `Reports/QA_Arte/calles_osm_vs_unity.png` (OSM izquierda vs Unity `11_ciudad_barrios.png` derecha) + capturas regeneradas `08_mapa_general.png`, `09_ciudad_general.png` y `11_ciudad_barrios.png`.

---

## Tabla de Vueltas (`Reports/L4_12/pass23`)

| Vuelta | `BuildVicunaCity2026Batch` | EditMode Tests | Passed | Failed | Skipped | `capture.ps1` | Diagnóstico / Corrección |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **1** | `EXIT 0` | `EXIT 2` | 1000 | 2 | 3 | `EXIT 0` | Trama vial limpia validada visualmente (`08`, `09`, `11`). 2 fallos heredados por eliminar `UrbanBase_SRPBatch_Tilemap` bajo `[City_Vicuna_World]` y por falta de `SpriteRenderer` de respaldo de suelo bajo `Tilemap_GroundBase`. Se detectó además franja extra de cemento al sur de Chacabuco (`Y = -5..-3`). |
| **2 (Final)** | `EXIT 0` | **`EXIT 0`** | **1002** | **0** | **3** | **`EXIT 0`** | Restaurado `UrbanBase_SRPBatch_Tilemap` vacío (`Mode.SRPBatch`, `sortingOrder = -90`) bajo `[City_Vicuna_World]`, agregado `City2026_ElquiGroundBackdrop` en tierra elquina (`sortingOrder = -65`), y retirada la franja extra de cemento al sur de Chacabuco. **0 fallos**. |

*(Los 3 tests `Skipped` corresponden a `RadioElquiTimelineFunctionalQaTests` omitidos intencionalmente en batchmode sin audio, R18).*

---

## Resolución de los 6 Problemas Reportados

1. **Manchones oscuros de asfalto (columna oeste, noreste y suroeste):**
   - Causa raíz doble: los 209 `living_street` se rasterizaban con `halfWidth = 2` (5 tiles de asfalto + 4 de vereda) y los sprites `32×32` (PPU 16 = 2×2 u) se colocaban sin escala `0.5f` sobre celdas `1×1`.
   - Corrección: escala `0.5f` exacta (`1 celda = 1×1 tile`) + fusión iterativa de segmentos duplicados o paralelos demasiado cercanos (`MergeCloseParallelSegments`, 2 pasadas), colapsando solapamientos en columna oeste, NE, SO y doble calzada paralela de Alameda Las Delicias.
2. **Tramos cortos sueltos e intersecciones abiertas:**
   - Corrección: `SnapEndpointsToIntersections` cierra cruces reales en T o en cruz (sin invadir la plaza) y `PruneDisconnectedShortSegments` elimina tramos sueltos `< 4` tiles que no conectan por ambos extremos (y tramos aislados `< 8` tiles).
3. **Anchos exactos según clase OSM y línea amarilla:**
   - `primary` / `secondary`: **3 tiles** de asfalto con **línea amarilla discontinua solo en el carril central** (orientada H/V y omitida en cruces).
   - `tertiary` / `residential` / `unclassified`: **2 tiles** de asfalto liso sin línea amarilla.
   - `service` / `living_street`: **1 tile** de asfalto liso sin línea amarilla.
   - `footway` / `path` / `track` / `steps`: **sin asfalto**, rasterizados como sendero de tierra (`maicillo` en `Tilemap_Trails`, omitiendo tramos `< 4` tiles o internos a la plaza).
4. **Vereda de cemento de 1 tile con solera de andesita y eliminación de doble calle al sur de la plaza:**
   - Causa raíz de la doble calle al sur de la plaza: en OSM existe **una sola calle** (`Chacabuco`, `tertiary`, 2 tiles); la segunda calle paralela (`Infante_Road` en `Y = -18`) y las franjas grises sobrantes provenían de restos legados de `01_Streets_Calzadas_Veredas` y `02_EastMarket_Expansion_Bulevar` que no se limpiaban.
   - Corrección: limpieza completa de `01_Streets_Calzadas_Veredas` y `02_EastMarket_Expansion_Bulevar` + dilatación morfológica exacta de **1 tile** alrededor de `roadCells` (`Tilemap_Sidewalks` en cemento gris + `Tilemap_Curbs` con `floor_solera_vicuna.png` orientada en los bordes N/S/E/O), sin veredas dobles ni franjas sobrantes.
5. **Pasos de cebra:**
   - Eliminados los 12 `Crosswalk` legados; conservados únicamente `PasoCebra_Restaurante_Plaza` frente al restaurante y los cruces perimetrales alrededor de la Plaza Gabriela Mistral, escalados limpiamente a 2 tiles (`0.50 × 0.90`).
6. **Fondo de manzanas sin construir (sin papel cuadriculado de cemento ni relleno de manzanas):**
   - `Tilemap_GroundBase` y `City2026_ElquiGroundBackdrop` dentro de `playable_bounds` usan tierra/pasto seco elquino (`maicillo.png` con tinte cálido `(0.84, 0.79, 0.68)`). El cemento queda restringido estrictamente a las veredas de 1 tile.
   - Desactivado el relleno genérico de manzanas (`BuildCity2026BlockInteriorsInChunks`), dejando las manzanas libres para el diseño cuadra por cuadra posterior (`Chunks=6/29, RenderersActivos=8/37, CeldasTilemap=664737, MemAprox=30,50 MB`).
