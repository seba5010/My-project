# Atribución OpenStreetMap y Documentación de Transformación — Vicuña 2026

## Atribución ODbL
- **Fuente de datos geográficos:** © OpenStreetMap contributors (`https://www.openstreetmap.org/copyright`), licencia **Open Database License (ODbL 1.0)**.
- **Endpoint consultado:** `https://overpass-api.de/api/interpreter` (1 solicitud única con `User-Agent: VillaDelChefMapTool/1.0`).
- **Fecha de descarga:** 2026-12-16T16:46:05Z
- **Bounding box consultado:** `south=-30.0445, west=-70.7295, north=-30.0215, east=-70.693` (radio urbano completo de Vicuña R2B: Los Guindos, Néstor Iribarren, Maipú y poblaciones poniente/norte, Hospital San Juan de Dios, ex-Línea Férrea, Cerro de La Virgen y sendero peatonal al Mirador, sector oriente La Purísima, Hierro Viejo y Av. San Isidro, Ruta 41, Av. Las Delicias, Puente Fiscal y Río Elqui).

## Proyección, Rotación y Escala por Anillos (R2B)
1. **Proyección local a metros:** Equirectangular centrada en la Plaza Gabriela Mistral (`ref_lat=-30.033960, ref_lon=-70.712730`), con `110852 m/°lat` y `111320 * cos(ref_lat) m/°lon`.
2. **Rotación de alineación:** Se rotó la trama en `5.88°` calculada a partir de los tramos OSM de Calle Gabriela Mistral y Calle Chacabuco para alinear el damero colonial a los ejes X/Y de Unity (Norte arriba).
3. **Escala por anillos con transición continua C1 (sin cortes en calles):**
   - **Plaza Gabriela Mistral (`60×50` tiles):** caja real OSM `108.4 m × 108.0 m`, interpolada linealmente a `X: [26, 86]`, `Y: [2, 52]`, centro `(56, 27)`.
   - **Anillo Central (`1 tile = 3.0 m`):** hasta `240 m` (`80` tiles) alrededor de la plaza (`X: -54.0..166.0`, `Y: -78.0..132.0`), preservando idénticas todas las coordenadas de R2 (plaza, restaurante, 7 tiendas, comercios céntricos y Terminal de Buses).
   - **Zona de Transición Suave (`60 m`):** rampa continua C1 de densidad desde `1/3` hasta `1/5` tiles/m (`X: -70.0..182.0`, `Y: -94.0..148.0`), ensamblando sin cortes ni huecos todas las calles que cruzan entre anillos.
   - **Anillo Exterior (`1 tile = 5.0 m`):** poblaciones y barrios periféricos (Los Guindos, Néstor Iribarren, Maipú, La Purísima, Hierro Viejo, Av. San Isidro, sur hasta Av. Las Delicias / Río Elqui, Ruta 41 y Cerro de La Virgen con sendero peatonal al Mirador).

## Dimensiones Resultantes y Rendimiento Móvil (R2B)
- **Área total en `vicuna_trama.json` (incluyendo bordes escénicos no caminables):** `862.3 × 679.7` tiles (`X: -349.8..512.5`, `Y: -287.2..392.5`).
- **Área caminable principal (`playable_bounds`):** `699.4 × 479.6` tiles (`X: -274.3..425.1`, `Y: -176.6..303.0`).
- **Estadísticas extraídas:** `395` tramos de calles/pasajes/senderos (`250` calles con nombre único), `53` huellas de edificios OSM, `442` manzanas, `56` puntos de interés, `5` paraderos de micro/colectivo y `24` elementos de borde no caminable.
- **Rendimiento móvil:** Suelo, veredas y calzadas se renderizan mediante 3 `Tilemap` continuos (`Tilemap_GroundBase`, `Tilemap_Sidewalks`, `Tilemap_Roads`) y las manzanas, casas genéricas variadas y arbolado periférico se agrupan en chunks de `32×32` tiles controlados por `VicunaChunkCuller`. La compresión `1 tile = 5 m` en barrios exteriores reduce en ~64% el área periférica respecto a `3 m/tile` manteniendo conectividad BFS completa y tiempos de viaje ágiles.
