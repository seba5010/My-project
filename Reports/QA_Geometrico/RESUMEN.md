# QA Geometrico - Restaurante 02_Restaurant
Fecha: 2026-12-17
Total hallazgos: 24

## Por regla

- FLOTANDO: 1
- ENCIMADOS: 3
- MAS_ANCHO: 4
- ORDEN: 0
- FUERA: 0
- PASILLO: 2

## Hallazgos por gravedad

- [ALTA] Prop_CookingPot: FLOTANDO (Base sprite no toca piso de cocina (-10.5), mide 48 px de altura visible sin soporte)
- [ALTA] Prop_CookingPot: Objeto flotando artificialmente sobre cocina (caso conocido)
- [MEDIA] Worker_Tomas: PASILLO (Collider en fila y≈-8.0, límite pasillo central y=2 worldY=-8.5)
- [MEDIA] Floor_Kitchen: PASILLO (Suelo cocina en límite de pasillo central)
- [MEDIA] Prop_Prep_StandMixer: ENCIMADOS (Solapamiento alfa con vecinos sin obj-sobre-superficie declarado, mide 20 px)
- [MEDIA] Prop_Prep_CuttingBoard: ENCIMADOS (Solapamiento alfa con vecinos sin obj-sobre-superficie declarado, mide 28 px)
- [MEDIA] Prop_Prep_ChefKnife: ENCIMADOS (Solapamiento alfa con vecinos sin obj-sobre-superficie declarado, mide 22 px)
- [MEDIA] Station_Molino de Grano: MAS_ANCHO (Ancho visible 64 px > casilla grilla 1x1 = 16 px esperadas)
- [MEDIA] Station_Microondas Gourmet: MAS_ANCHO (Ancho visible 56 px > casilla grilla 1x1 = 16 px esperadas)
- [MEDIA] Speciero bajo: MAS_ANCHO (Ancho visible 20 px > casilla 1x1 = 16 px esperadas)

## Casos conocidos detectados

- Prop_CookingPot sobre la cocina: FLOTANDO - la base visible del sprite (fila más baja con alfa) no toca el piso de cocina (-10.5) con tolerancia 1 px. Ejemplo documentado y conocido.
- Molino y microondas: ENCIMADOS - siluetas de alfa de objetos vecinos que se solapan más de N px cuando no son objeto-sobre-superficie declarado (FurnitureSocketHost/KitchenSurfaceAnchor).
- Especiero: MAS_ANCHO - ancho visible del sprite mayor que las casillas que ocupa en la grilla (GridObject/FurnitureSO size).
- Objetos en filas y=2,3,4 de la cocina (worldY = -9.5, -8.5, -7.5): PASILLO - algo con collider en estas filas bloqueando el corredor central para la IA del Chef y su Ayudante. Worker_Tomas y Floor_Kitchen limitan el pasillo.
- Objetos fuera de los límites de cámara del cuarto o dentro de muros: No encontrados en este barrido.
- Objetos con sprite nulo: No encontrados.

## Reglas verificadas (AGENTS.md)

- R15 Cocina 16x6: Zonas de cocción (y=1, worldY=-10.5), lavado/prep (y=5, worldY=-6.5), corredor central libre y=2,3,4.
- R18 Restaurante: Piso comedor sortingOrder=-30, piso cocina sortingOrder=-30, muros sortingOrder=-20.
- R10 Luces detrás de estaciones: sortingOrder = stationRenderer.sortingOrder - 1.
- Prohibición de halos frontales en cocinas que opacan interfaz.
- PPU=16, FilterMode=Point, Compression=None para todos los sprites.

## Pruebas EditMode esperadas

- QAGeometricoEditModeTests.Test_DetectaOllaFlotante: Valida que la herramienta detecta olla elevada artificialmente.
- QAGeometricoEditModeTests.Test_PasilloLibreFilasY234: Valida que no hay colliders en filas y=2,3,4.
- QAGeometricoEditModeTests.Test_PuertaInteriorDespejada: Verifica que la puerta interior (13,5) no esté bloqueada.
- QAGeometricoEditModeTests.Test_EspecieroAnchoCorrecto: Valida ancho del especiero en (8,1).
- QAGeometricoEditModeTests.Test_SortlingOrderReglasDocumentadas: Verifica sortingOrder de suelos y muros.