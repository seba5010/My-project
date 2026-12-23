# AFUERAS1 · Vicuña · 17 de diciembre de 2026

## Generación

En PlazaCompositionBuilder.VicunaCity2026.cs, BlockPlan.Populate limita el barrido urbano a los frentes del casco. PopulateOutskirts trabaja al final con las reservas ya ocupadas. Rechaza cualquier solar rural que cruce el rectángulo [-100,206) × [-95,169), vías, veredas, senderos, agua, paraderos o el entorno del mirador. Conserva el suelo base y WorldBounds. No se editó Market() ni el reparto interior.

- Casas aisladas con cuatro variantes de fachada y sus horarios, incluidos portón y zaguán. Pirca partida con acceso de maicillo de dos celdas, pimiento o parrón lateral y galpones ocasionales. El portón forma parte de la fachada. La probabilidad por frente pasa de 1/4 a 1/23 con la distancia. Las esquinas estrechas y las diagonales pueden quedar sin casa si no cabe el solar entero.
- Cuarteles de 24 × 24 con parronal_borde, patio_parron, uva madura y plantas en flor. El eje de la calle más cercana al centro determina la orientación horizontal o vertical. En diagonales se aproxima por el eje de la vereda rasterizada. Separación entre filas de 5 a 7 celdas y caminos de maicillo. Se usó la vid como frutal. No se encontró algarrobo ni se creó arte nuevo.
- Tilemap_Afueras para módulos, Tilemap_CaminosAgricolas por lote y capas Manzanas para casas. Una caja por tramo continuo de cultivo y por módulo sólido de vivienda, agrupadas en Afueras_Solidos por sector de 32 × 32. Variación determinista mediante Mix.

## Verificación

Roslyn SDK 10.0.401 con referencias Bee 1900b0aE.dag y sin analizadores Unity. Assembly-CSharp y Assembly-CSharp-Editor compilaron con salida 0, con 2 y 20 advertencias CS respectivamente. git diff --check pasó en los dos C#. Temporales en Temp/AF1.

Estimación externa con estimate.py sobre las capas de la escena anterior. Se leyeron 21.476 celdas de calzada y 20.576 de vereda. Sobre 224.881 celdas periféricas elegibles se estimaron 226 viviendas, 1.510 tramos de cultivo y 57,9 % sin cobertura. La aproximación omite reservas puntuales, solares que cruzan desde el casco y diferencias en el frente disponible. No mide píxeles opacos ni sustituye el bake.

La nueva prueba EditMode Afueras1_CoberturaYRespetoDeVias exige más de 100 casas y menos del 65 % descubierto sobre suelo periférico jugable, descontando calzada, vereda, agua y senderos. Usa rectángulos transformados de Tilemap_Afueras y deja fuera del crédito de cobertura las casas y caminos. Comprueba invasiones en cajas, módulos y caminos.

Claude tiene pendientes BuildVicunaCity2026Batch, EditMode completo y capturas de barrios y detalle. Comprobar los cruces diagonales, el acceso al mirador y paraderos, las hileras verticales, las transiciones de horario y el coste de colisiones. El log [AFUERAS1] informa casas, tramos y sectores. No se lanzó Unity ni se modificaron escenas, sprites o metadatos.
