# MUEBLES_PULIDO · Villa del Chef · 18 de diciembre de 2026

[Lámina a 4×](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesRediseno/lamina_pulido.png) · [Inventario de rutas, dimensiones y SHA-256](MUEBLES_PULIDO.csv) · [Guía de cocina](GUIA_ESTILO_COCINA.md)

## Integración

Se sustituyeron 63 PNG existentes con el mismo ancho y alto que sus originales. El inventario asocia cada candidato con su destino y registra las huellas del PNG anterior, del nuevo y de su .meta. Los archivos del juego y los respaldos se cotejaron de nuevo tras la copia.

| Destino bajo Assets/_Projet | PNG | Alcance |
|---|---:|---|
| Art/Furniture | 20 | Siete frentes, siete espaldas y seis retoques exclusivamente posteriores |
| Resources/Furniture/Unidos | 34 | Mesón y despacho, nueve cada uno. Parrilla y amasado, ocho cada uno |
| Resources/Furniture/KitchenMotion | 9 | Ocho hojas de parrilla y una de molino para conservar el dibujo al cocinar |

[Respaldo del juego](../MUEBLES/respaldo_pulido_1218/) conserva la ruta completa desde Assets. Para recuperar una pieza, su ruta dentro del respaldo coincide con la columna Destino del inventario. [Candidatos anteriores](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesRediseno/_v1/) conserva el rediseño anterior de los PNG intervenidos. Para las parejas y hojas de animación que aún no existían en esa carpeta de candidatos se tomó la versión integrada al inicio del trabajo. La columna anterior de la lámina muestra por eso el arcón crema. El pulido partió del acero ya integrado por MUEBLES_FUSION.

## Decisiones de arte

- Mesón de preparación. Canto satinado, tabla con cuchillo, herrajes, puertas con tiradores empotrados y zócalo. La tabla se concentra en el primer tramo. Los recipientes y la batidora se mantienen como accesorios independientes.
- Congelador. Se conservaron el perfil y el acabado de acero. Se añadieron burlete, tirador, brillo de escarcha, ventilación y lectura de −18.
- Refrigerador. Del borrador del director se conservaron la nota imantada y las dos puertas. Se trabajaron los reflejos de cada hoja, los sellos, los tiradores, las bisagras, el visor y el condensador trasero.
- Molino. Se retomaron la tolva y las muelas del borrador. El bastidor de roble lleva pernos, rueda lateral con manivela, aspas de refuerzo atrás y saco cosido con espiga bajo la caída de harina.
- Despacho y carrito. Roble miel, timbre de latón, comandas y pilas de platos en el mostrador. Campana de acero, paño, vajilla, tazas, cesta y ruedas en el carrito.
- Parrilla. Rejilla de hierro, brasas, dos cortes marcados, chimenea corta, rueda y leña. La pareja comparte la chimenea y los apoyos exteriores.
- Amasado. Se conservaron el frente, el reverso y la variante solo del director. En las uniones se ajustaron los cantos, las fijaciones y los nudos de las tablas de prolongación.
- Los retoques de fogón, freidora, horno industrial, fregadero, procesador y microondas se limitaron a los paneles posteriores, con ventilación, conexiones, abrazaderas o etiquetas según la pieza. Se preservaron la olla, los frentes de esos equipos, la papelera y los atlas.

## Revisión y alcance de las pruebas

Se usó un estudio visual generado como referencia y se ajustaron los píxeles a los lienzos de destino. Se examinó la lámina por tramos a 4×, incluyendo las dos paredes y el detalle del carrito de 256 × 256. Se corrigieron el contraste entre carnes y brasas, la separación entre comandas y platos, el apoyo del arcón y la lectura de la tabla. La comparación de amasado muestra las dos mitades juntas.

En las 34 variantes se verificaron las 19 filas de contacto. Los 24 extremos hacia otras familias coinciden en RGBA con el perfil de acero y los 22 interiores coinciden con su respectiva pareja. Las nueve hojas mantienen ocho cuadros distintos por hoja, con la base fija desde la fila 35 en parrilla y 44 en molino, contando desde cero. Se conservaron los .meta y se comprobaron sus huellas.

La composición usa 32 px por casilla, el auxiliar en x14, el despacho de dos casillas y el carrito en x22. Los soportes de aparatos, el especiero y la posición de la olla son aproximaciones. Se omiten las plantas, la puerta y accesorios de escena independientes. No se ejecutó Unity. Falta confirmar en el juego la superposición de accesorios, el escalado y la transición de reposo a cocción. No se editaron scripts, escenas ni archivos de importación.
