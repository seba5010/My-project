# Trama Urbana Real de Vicuña 2026 (OpenStreetMap → Grilla Unity)

Este directorio contiene la extracción geoespacial real del centro de **Vicuña** (Valle de Elqui, Región de Coquimbo, Chile) usada por `PlazaCompositionBuilder.BuildVicunaCity2026Batch()` para construir la escena `Assets/_Projet/Scenes/05_Vicuna.unity`.

## Archivos en esta carpeta

| Archivo | Propósito |
|---|---|
| `overpass_raw.json` | Respuesta cruda en JSON descargada desde Overpass API (1 sola consulta, `User-Agent: VillaDelChefMapTool/1.0`, licencia ODbL). |
| `vicuna_trama.json` | Trama proyectada, rotada y convertida a coordenadas de grilla del juego (`streets`, `named_streets`, `major_axes`, `blocks`, `buildings`, `plaza`, `pois`, `borders`, `meta`). Consumida directamente por `BuildVicunaCity2026Batch`. |
| `vicuna_trama_preview.png` | Vista previa plana de verificación (calle negro, vereda gris, edificio marrón, plaza verde, río azul, POIs rojos/azules, nombres de calles). |
| `ATRIBUCION_OSM.md` | Atribución legal ODbL (`© OpenStreetMap contributors`), parámetros matemáticos de proyección/rotación/exageración de la plaza y análisis de rendimiento móvil. |
| `README_TRAMA.md` | Este documento de referencia de esquema y regeneración. |

## Regeneración

El script fuente vive en `Assets/_Projet/Tools/Map/vicuna_osm_to_grid.py`:

```powershell
# Reprocesar desde el caché local overpass_raw.json (sin red):
python Assets/_Projet/Tools/Map/vicuna_osm_to_grid.py

# Forzar una nueva descarga desde Overpass API:
python Assets/_Projet/Tools/Map/vicuna_osm_to_grid.py --force
```

## Sistema de coordenadas y exageración local de la Plaza

- **Origen de referencia:** Centro de Plaza Gabriela Mistral (`lat = -30.03396, lon = -70.71273`).
- **Rotación:** `+5.875°` calculada exclusivamente sobre los tramos urbanos de *Gabriela Mistral* y *Chacabuco* para alinear el damero colonial exactamente a los ejes X/Y de Unity (Norte arriba).
- **Escala comprimida:** `1 tile = 3.0 m` (manzana ~110 m ≈ 36 tiles; calzada = 4 tiles; vereda = 2 tiles).
- **Exageración local controlada de la Plaza Gabriela Mistral (`60×50` tiles):**
  - La manzana real de la plaza (`108.4 m × 107.95 m`) se mapea linealmente a `X: [26, 86]` y `Y: [2, 52]`, centro `(56, 27)`.
  - Fuera del rectángulo de la plaza, cada eje continúa con `1 tile = 3.0 m` desde el borde exterior de la plaza (`piecewise-linear`), desplazando las 4 calles perimetrales (*San Martín*, *Arturo Prat*, *Gabriela Mistral*, *Chacabuco*) y sus manzanas contiguas sin romper la ortogonalidad ni la pertenencia de ningún edificio o POI a su manzana real.

## Esquema de `vicuna_trama.json`

- `meta`: `source`, `attribution`, `generated_utc`, `bbox`, `ref_lat`, `ref_lon`, `rotation_deg`, `meters_per_tile`, `road_width_tiles`, `sidewalk_width_tiles`, `plaza_osm_width_m`, `plaza_osm_height_m`, `playable_bounds`, `world_bounds`.
- `plaza`: `name`, `min_x`, `max_x`, `min_y`, `max_y`, `center_x`, `center_y`, `width_tiles`, `height_tiles`, `polygon[]`.
- `named_streets`: lista ordenada de los nombres únicos de calles extraídos (`249`).
- `major_axes`: ejes promedio por calle (`name`, `orientation` `"H"`/`"V"`, `coord`).
- `streets`: `375` tramos (`id`, `name`, `highway`, `kind` `"road"`/`"alley"`, `width_tiles`, `points[{x,y}]`).
- `blocks`: `392` polígonos/rectángulos de manzanas (`id`, `min_x`, `max_x`, `min_y`, `max_y`, `is_plaza`).
- `buildings`: `53` huellas reales OSM (`id`, `name`, `building`, `amenity`, `shop`, `cx`, `cy`, `min_x..max_y`, `points[]`).
- `pois`: `55` puntos de interés (`45` de la leyenda del Word `VIC-001..VIC-045` + `10` hitos extra del dueño `EXT-01..EXT-10`).
- `borders`: `24` trazos no caminables de contexto escénico (`waterway` Río Elqui, `railway` ex-Línea Férrea, `ruta_41` Ruta 41).
