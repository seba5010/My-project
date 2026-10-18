# Auditoría inicial del complemento Vicuña 2026

Fecha de revisión: 2026-10-17, America/Santiago. Responsable: Codex.
Asignaciones y estados operativos: [bitácora oficial](../AI_SESSION_LOG.md), entrada `VIC26-COORD-01` y posteriores. Este informe aporta evidencia; las instrucciones se coordinan únicamente en la bitácora.

## Resultado del paquete

El ZIP contiene **100 archivos**, 9.925.590 bytes descomprimidos. CRC correcto y **99/99 hashes SHA256** coincidentes con su manifiesto; el manifiesto no se incluye a sí mismo.

- SHA256 del ZIP: `cfe637ab455decc6f461b74a6d3e42f1efecdd752386bd08657e32dc3788d676`.
- SHA256 del JSON runtime original: `a908e60dff0216f0f12e6d4fa1234de8e878d0ace41615cd1a7b8be858b6416a`.
- Consulta extraída, conservando bytes originales: `Temp/Vicuna2026Complemento/Original/Villa_del_Chef_Vicuna_2026_Complemento/`.
- Evidencia reproducible: [auditoria_paquete.json](auditoria_paquete.json).
- Ejecución desde la raíz del proyecto: `python -X utf8 .gravitas/sessions/vicuna2026-coordinacion/audit_complement.py`.

Los IDs `VIC-001` a `VIC-045` aparecen completos y sin duplicados en inventario CSV, GeoJSON, posiciones Unity, JSON master, JSON runtime y backlog. Coinciden nombres, coordenadas, categorías y evidencia entre inventario, GeoJSON y JSON. Los dos JSON completos son equivalentes. Los ocho símbolos cubren las ocho categorías. También coinciden los recuentos declarados: **14 ejes, 13 establecimientos adicionales, 9 zonas y 26 sprites**.

La evidencia original se distribuye en **12 Contrastado, 31 OSM y 2 Aproximado**. Son etiquetas conservadas del documento, sin revalidación de campo en esta auditoría. Los 13 establecimientos adicionales no deben sumarse como 13 nuevos POI georreferenciados: requieren cotejo, deduplicación y coordenadas verificadas.

## Hallazgos para la adaptación técnica

| Hallazgo | Evidencia observada | Consecuencia para N01 |
|---|---|---|
| Rutas fuera de la estructura del juego | Builder y README usan `Assets/_VicunaGeo2026` | Adaptar rutas a las reservadas dentro de `_Projet`; no copiar literalmente el pack |
| Contrato PPU distinto | Importador establece 32 para todo el arte | Marcadores urbanos documentales PPU=16; no reimportar arte ajeno |
| Cámara insuficiente | `orthographicSize=30`; **31 de 45 puntos** exceden por sí solos el límite vertical ±30 del origen | Calcular centro y encuadre por bounds y aspecto; hay posibles omisiones horizontales adicionales |
| Extensión documental grande | X ≈ -283,573 a 394,495; Y ≈ -104,645 a 273,437 unidades | No usar dimensiones de la plaza del juego para representar todo el catálogo |
| Conversión coherente con CSV | Diferencia máxima por eje ≈ 0,000496 unidades en VIC-034 | Tolerancia de 0,001 cubre redondeo a tres decimales; no equivale a precisión de campo |
| Evidencia incompleta en marker original | `VicunaGeoMarker.cs` no expone estado; el builder solo asigna evidencia | Conservar estado/evidencia y advertencias de procedencia al adaptar |
| Escala elegida para borrador | Origen (-30,03396; -70,71273), 1,5 m/unidad | No rescalar personajes, mobiliario, GridManager ni cámara del restaurante |
| Unity real distinto del resumen histórico | `ProjectSettings/ProjectVersion.txt`: **6000.0.84f1** | NVIDIA verifica editor instalado y compilación real; no asumir Unity 2022 |

El validador suministrado también terminó correctamente. Comprueba recuentos, cabeceras PNG y algunas cadenas del código. Su mensaje sobre no modificar el restaurante **no demuestra aislamiento en Unity**: no abre ni compila el proyecto. El CRC y los hashes demuestran integridad, no calidad del arte ni exactitud geográfica.

## Contraste documental externo

Fuentes consultadas el 17 de octubre de 2026. Las descripciones se resumen, sin incorporar fotografías o mapas de terceros al juego.

| Fuente primaria o institucional | Hecho respaldado | Límite y uso |
|---|---|---|
| [Camino a Gabriela Mistral — plaza principal](https://www.caminoagabrielamistral.cl/ruta-cultural/vicuna/plaza-gabriela-mistral-de-vicuna) | Bordes: Prat E, Chacabuco S, San Martín O y Gabriela Mistral N. Describe escenario, esculturas cerámicas y rostro de piedra de la poeta orientado al cielo en el centro | Respalda topología y naturaleza del memorial; no mide cada sendero, árbol o puerta en octubre de 2026 |
| [Camino a Gabriela Mistral — sitios de interés](https://www.caminoagabrielamistral.cl/ruta-cultural/vicuna/sitios-de-interes) | Iglesia en la esquina Gabriela Mistral/San Martín frente a la plaza; torre próxima al cruzar la calle; Museo de Arte Sacro en Gabriela Mistral 359 | Relaciones documentales, sin certificar coordenadas del ZIP ni huellas |
| [Gobierno Regional de Coquimbo — restauración Torre Bauer](https://www.gorecoquimbo.cl/noticias/es-inaugurada-la-restauracion-de-la-emblematica-torre-bauer-en-vicuna) | Describe mirador con almenas y conservación del Cabildo | Respalda revisar el remate de torre previo; proporciones y detalles requieren fotos localizadas |
| [Corporación Cultural Municipal de Vicuña](https://vicunacultura.cl/) | Casa de la Cultura en Chacabuco 334, frente al costado sur de la plaza; biblioteca integrada en el conjunto histórico | Dirección y relación comprobadas; no certifica el sprite actual ni la ubicación individual de accesos |
| [Museo Gabriela Mistral — programación patrimonial 2026](https://www.mgmistral.gob.cl/noticias/vicuna-desplegara-atractiva-programacion-en-el-dia-del-patrimonio-cultural-2026) | Publicación del 25/05/2026 con circuito plaza/iglesia/torre/Casa de Cultura; página institucional indica Museo Gabriela Mistral en Gabriela Mistral 759 | Fuente contemporánea para el circuito; programa de mayo, sin prueba de funcionamiento de cada local en octubre |

El artículo municipal sobre Plaza Adolfo Bauer apareció en búsqueda, pero la apertura directa devolvió error. No se usa aquí para certificar detalles adicionales. Conviene distinguir esa plaza de la principal en fichas posteriores.

## Conflictos con el estado actual del juego

`VicunaCityWorldManager.cs` sitúa `Fountain_Pileta_Mistral` y un `Monument_Busto_Gabriela_Mistral` separado. La descripción institucional del memorial central exige revisar esa interpretación. La sesión 046 habla de mansarda/aguja en la torre, mientras la fuente del GORE describe almenas. Esto identifica discrepancias documentales; **no es una inspección visual de los PNG actuales ni una autorización para sobrescribirlos**.

Los pavimentos contemporáneos del paquete y su PPU global tampoco sustituyen las directivas de AGENTS.md. Hasta resolver materiales por sector, se conserva el arte existente y el contrato de importación del proyecto. No se deduce geometría de calles uniendo POI ni se rellena el parque con comercios ficticios.

## Estado de esta entrega

Codex completó extracción, auditoría de consistencia y contraste inicial de fuentes. Quedan asignados a NVIDIA la herramienta/escena independiente y su QA Unity, y a Antigravity las cuatro fichas visuales y candidatos separados si tienen referencia suficiente. La toma de tareas y sus entregas deben constar en la bitácora.

Codex no ejecutó Unity, no generó escenas, no aprobó visualmente arte y no modificó código, sprites ni configuración del juego en esta ronda. La validación del paquete no certifica una ciudad terminada.
