# 10 — Preparación para versiones 2 y 3

## Propuesta, no implementación

La versión 1.0 mantiene un único sector jugable. `VicunaWorldCoordinateSystem` prepara el origen y conversión, pero no se implementó streaming ni mundo abierto.

Una expansión futura puede incorporar:

- `WorldSectorDefinition`: ID, bounds, dependencias y puntos de conexión.
- `SectorStreamingManager`: carga aditiva por distancia con presupuesto de memoria.
- `WorldPOIRegistry`: POI persistentes y su clasificación A–D.
- `WorldNPCState`: identidad, sector, agenda y estado persistente.
- reloj, economía, misiones y guardado globales únicos.

## Restricciones

- No duplicar managers por sector.
- No convertir los 45 POI documentales en edificios instanciados automáticamente.
- No implementar streaming hasta medir el sector plaza/restaurante completo.
- No comprometer Android ni publicación en esta fase.

La única prueba arquitectónica actual es que anclas y bounds no dependen de posiciones repetidas en generadores. Todo lo demás permanece fuera del alcance 1.0.
