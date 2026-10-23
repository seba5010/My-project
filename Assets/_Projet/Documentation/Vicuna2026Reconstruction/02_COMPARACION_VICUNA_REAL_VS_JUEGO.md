# 02 — Comparación Vicuña real versus juego

## Fuentes verificadas

- Mapa documental versionado: `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json`.
- Extracción vial OpenStreetMap/Overpass: 132 elementos, obtenida el 2026-10-18; consulta y hash conservados en `Vicuna2026Complemento/Mapa/osm_procedencia.json`. Licencia ODbL 1.0, © OpenStreetMap contributors.
- [OpenStreetMap — centro de Vicuña](https://www.openstreetmap.org/#map=18/-30.0329/-70.7086), usado para relaciones viales; no se interpreta como huella arquitectónica exacta.
- [Chile Travel — Vicuña](https://chile.travel/atractivos/vicuna/), referencia territorial y cultural actualizada en 2026.
- [Chile Travel — ruta de Gabriela Mistral](https://chile.travel/itinerarios/ruta-patrimonial-4-dias-tras-los-pasos-de-gabriela-mistral-en-coquimbo/), confirma Plaza Gabriela Mistral, Torre Bauer, iglesia y Casa de la Cultura en el entorno.
- Fotografías de referencia versionadas: `ref_foto_torre_bauer_thumb.jpg`, `ref_foto_memorial_mistral_thumb.jpg` y comparativas QA bajo `Vicuna2026Complemento/Arte/QA/`.

## Comparación

| Elemento | Real / documental | Juego antes | Fidelidad | Decisión |
|---|---|---|---|---|
| Manzana de plaza | Norte Gabriela Mistral; sur Chacabuco; oeste San Martín; este Arturo Prat. | Maqueta 28×28 con calles incompletas o fuera de encuadre. | A para topología, B para medidas | Prototipo 84 unidades entre ejes; recalibrar con recorrido. |
| Torre Bauer | Fuera del interior, sector San Martín/Gabriela Mistral. | Puede aparecer como decoración serializada y como hito procedural. | B | Una sola autoridad/ancla; conservar v4. |
| Iglesia | Hito independiente frente al sector noroccidental. | Generador la coloca con coordenadas literales propias. | B | Ancla separada; nunca fusionarla visualmente con Torre. |
| Memorial | Rostro pétreo reclinado en zona central. | Arte v5 recuperado, pero con autoridades potencialmente duplicadas. | B | Una instancia, circulación libre, hash protegido. |
| Escenario cultural | Elemento requerido por referencias del propietario. | Candidato existe pero no está integrado. | D | No fijar posición final hasta contraste fotográfico. |
| Pavimentos | Calzada, vereda, solera, senderos y jardines diferenciados. | Repetición dominante de dos sprites en 1.164 renderers. | C | Diseñar capa de terreno por zonas; no deformar texturas. |
| Vegetación | Árboles maduros y jardines distribuidos orgánicamente. | Pircas/macetas repetidas simétricamente. | C/D | Componer desde fotografías; prohibidos placeholders geométricos. |
| Recorrido | Plaza supera un encuadre y se experimenta caminando. | Bounds de jugador 44×32; cámara 50×43. | C | Bounds del prototipo 120×120 y velocidad exterior inicial 1,8. |

## Límites de certeza

Los 45 POI son puntos documentales, no puertas ni huellas. Los 132 registros viales no constituyen una malla de navegación. El prototipo clasifica como C cualquier adaptación de acceso al restaurante y mantiene D para el escenario cultural hasta revisión visual. Ninguna de estas decisiones se presenta como reproducción métrica exacta.
