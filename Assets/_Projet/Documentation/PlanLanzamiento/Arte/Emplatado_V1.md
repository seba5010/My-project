# Emplatado V1 ? Villa del Chef

Propuesta frontal para Antigravity ? 16 de diciembre de 2026 ? Sin integrar.

![Despacho y mesas servidas](Candidatos/Emplatado_V1/lamina_emplatado.png)

## Qu? se sirve

Cada silla ocupada recibe su propio individual, loza, cubiertos y vaso. Encima de la loza se ve la receta original, incluso si ya viene en paila o canastilla. La loza funciona como bajoplato. La l?mina usa rec_completo_italiano, rec_cazuela, rec_anticuchos y rec_arroz_con_leche de Food/InUse/PreparedDishes. Los originales y sus metadatos permanecen intactos, incluidos los lotes 01?08. La panera es decoraci?n compartida, sin inventario ni receta nueva.

La captura 04 muestra table_wood con camino claro y sillas laterales. La 03 muestra el mostrador met?lico. La mesa blanca es una variante propuesta. La l?mina representa comensales por sus servicios y ampl?a las superficies para revisar el apoyo.

## Coordenadas de referencia

En los .meta le?dos, table_wood y table_dining_white miden 64?64 y counter_delivery 48?32, todos a 32 PPU con pivote central. A escala 1 sus rect?ngulos miden 2?2 y 1.5?1 unidades respectivamente. La huella de construcci?n R15 se conserva. Medir el renderer activo, no la cantidad de casillas. No mover muebles, paredes, carros ni pasillos.

Usar KitchenSurfaceAnchor.TryResolveHostVisual y su bounds.center C. Todos los pares son unidades mundiales desde C, +X derecha, +Y arriba, Z local 0. Para FurnitureSocket.localPos pasar el par directamente, el host aplica el espejo X. Para TableSurfaceSlot.localOffset usar transform.InverseTransformPoint(C + desplazamiento) con Z del root. Aplicar el espejo una sola vez y vincular por boundChair. Recalcular al cambiar presentaci?n. Conservar el root estable de K2, sin anclar de nuevo por K1. Sin collider, luces ni halos (K3, R10).

## Tabla de implementaci?n

B es sortingOrder del renderer visible en su misma sortingLayer. P es el centro del individual o de la plaza en bandeja. La tabla da localPosition de P y orden del plato con comida (renderer de receta). Usar los nombres West, East, North y South de Table. O significa West. En las mesas largas numerar de izquierda a derecha. Cada valor de X genera un id ?nico.

| Mueble | Silla o id | SocketKind | localPosition (x,y) | sortingOrder comida |
|---|---|---|---|---|
| 1?1 | O, E | Cubierta | (?0.25, H), (+0.25, H) | B+4 |
| 1?1 | N, S | Cubierta | (0, H+0.0625), (0, H?0.0625) | B+4 |
| 2?2 | O, E | Cubierta | (?0.5, H), (+0.5, H) | B+4 |
| 2?2 | N, S | Cubierta | (0, H+0.125), (0, H?0.125) | B+4 |
| 3?2 | O, E | Cubierta | (?1, H), (+1, H) | B+4 |
| 3?2 | N1, N2 | Cubierta | (?0.25, H+0.125) | B+4 |
| 3?2 | S1, S2 | Cubierta | (?0.25, H?0.125) | B+4 |
| 4?2 | O, E | Cubierta | (?1.5, H), (+1.5, H) | B+4 |
| 4?2 | N1?N3 | Cubierta | (x, H+0.125), x ? {?0.5, 0, 0.5} | B+4 |
| 4?2 | S1?S3 | Cubierta | (x, H?0.125), x ? {?0.5, 0, 0.5} | B+4 |
| Mostrador | bandeja_1?3 | Bandeja | (x, 0.140625), x ? {?0.4375, 0, 0.4375} | 10 |

H para 2?2 es 0.25 en madera y 0.484375 en blanca. Son las alturas de las superficies dibujadas. En 1?1 usar H/2 y reducir tambi?n todos los tama?os y deltas de servicio al 50 %. Para 3?2 y 4?2 se propone prolongar ?nicamente el ancho de referencia, misma H y vajilla que 2?2. Son plantillas para esas dimensiones, sin validaci?n visual de otros modelos. Si el renderer cambia de tama?o respecto del perfil elegido, multiplicar posiciones y dimensiones por bounds.size / tama?o de referencia por eje. Calibrar por separado las vistas laterales y traseras.

## Despiece por plaza

Los PNG son maestros RGBA a 4? interno con reducci?n Lanczos (Pillow). Para futura importaci?n, Sprite Single, 16 PPU, Point, sin compresi?n, pivote central. Ajustar escala por tama?o mundial deseado / sprite.bounds.size y compensar lossyScale absoluto del padre. No usar tama?o nativo del PNG como tama?o sobre la mesa. En la tabla, d = ?1 para O y +1 para las dem?s sillas.

| PNG o contenido | SocketKind asociado | localPosition respecto a P | tama?o mundial del lienzo | sortingOrder |
|---|---|---|---|---|
| individual_greda (madera) o individual_elqui (blanca) | Cubierta | (0,0) | 0.3125 ? 0.21875 | B+1 |
| cubiertos | Cubierta | (?d?0.196875,0) | 0.0625 ? 0.16875 | B+2 |
| plato_loza | Cubierta | (0,0) | 0.25 ? 0.25 | B+3 |
| receta | Cubierta | (0,0.0140625) | visible ? 0.21 ? 0.18125 | B+4 |
| vaso_agua | Cubierta | (d?0.20625,0.015625) | 0.125 ? 0.15625 | B+6 |
| panera_amasado | Cubierta central | (0,H) desde C | 0.34375 ? 0.34375 | B+3 |
| bandeja_despacho | Cubierta com?n | (0,0.140625) desde C | 1.3125 ? 0.1875 | 8 |
| plato_loza | Bandeja | (0,0) | 0.28125 ? 0.28125 | 9 |
| receta | Bandeja | (0,0.0140625) | visible ? 0.23625 ? 0.203125 | 10 |

Un ?nico ocupante l?gico por P. Los adornos son renderers hermanos del plato bajo el ancla, fuera de la jerarqu?a de DishInstance para evitar que se les reasigne el orden de sus hijos. Reservar B+5 para detalle de receta y B+7 para suciedad al retirar el servicio. En despacho conservar el 10 expl?cito de DeliveryCounter y mantener bandeja y loza detr?s, sin tapar la comida.

## Secuencia y l?mites

- **Uno**. Usar la silla real y dejar libres los otros puestos. Panera solo con pareja lateral en mesa de dos unidades o m?s.
- **Dos**. Preferir O/E, con panera centrada en 2?2. Retirarla antes de activar cualquier N/S. En 1?1 elegir O/E o N/S de manera excluyente, sin panera y m?ximo dos. Center no es una silla adicional.
- **Cuatro**. En 2?2 activar la cruz completa. Separaci?n vertical N/S de 0.25 para individuales de 0.21875. Entre columnas hay 0.5 y el servicio ocupa menos de 0.49. En mesas largas priorizar pares N/S enfrentados, despu?s cabeceras. Respetar Capacity y sillas reales, hasta seis u ocho. Si no hay plaza libre, esperar, sin reutilizar la primera ocupada.
- **Despacho**. Una bandeja com?n y tres plazas independientes en orden izquierda, centro, derecha. La escena tiene x = ?0.65 y 0, y = 0.30. En el frontal de 48?32 eso deja los extremos a 2.2 px del borde y el centro a 6.4 px desde arriba, sobre la baranda. La propuesta centra los apoyos en la franja met?lica a 11.5 px desde arriba. Actualizar conjuntamente definiciones y generador en una futura integraci?n. Mantener la cuarta entrega en espera. Liberar solo la plaza retirada.
- **Migraci?n**. Table a?n usa surfaceSlots y su propio placemat a ?0.02. Sustituir ese visual y actualizar slots ya serializados por id, evitando duplicar el sistema. No basta con EnsureSurfaceSlots si la lista ya existe. En mesas usar la silla asignada, no GetFreeSocket por orden. En despacho conservar Occupy/Release para Bandeja. No a?adir valores al enum.
- **Escala de comida**. Sustituir para estas superficies el ajuste general de 0.55 de RefreshPresentationScale, tambi?n despu?s de reparentar. Encuadrar el alfa visible de cada sprite, centrarlo compensando su pivote y aplicar min(anchoDisponible/anchoVisible, altoDisponible/altoVisible) sin deformar. La l?mina lo hace en memoria. Evitar el rebote de 1.35 sobre la mesa. Ocultar elementos sin sprite y resolver el icono can?nico antes de mostrarlo (R27). Al liberar silla limpiar todo su servicio.
- **QA**. Revisados los siete maestros y las cuatro composiciones en Pillow. Se ampliaron los paneles y se bajaron los vasos para respetar la curva blanca. Pendiente comprobar en Unity la escala din?mica, los personajes sentados, las rotaciones y la lectura a zoom de juego.


---

# Versión válida para implementación · UTF-8

Descartar el bloque anterior por pérdida de signos al codificar. Usar exclusivamente las coordenadas siguientes.

# Emplatado V1 · Villa del Chef

Propuesta frontal para Antigravity · 16 de diciembre de 2026 · Sin integrar.

![Despacho y mesas servidas](Candidatos/Emplatado_V1/lamina_emplatado.png)

## Qué se sirve

Cada silla ocupada recibe su propio individual, loza, cubiertos y vaso. Encima de la loza se ve la receta original, incluso si ya viene en paila o canastilla. La loza funciona como bajoplato. La lámina usa rec_completo_italiano, rec_cazuela, rec_anticuchos y rec_arroz_con_leche de Food/InUse/PreparedDishes. Los originales y sus metadatos permanecen intactos, incluidos los lotes 01–08. La panera es decoración compartida, sin inventario ni receta nueva.

La captura 04 muestra table_wood con camino claro y sillas laterales. La 03 muestra el mostrador metálico. La mesa blanca es una variante propuesta. La lámina representa comensales por sus servicios y amplía las superficies para revisar el apoyo.

## Coordenadas de referencia

En los .meta leídos, table_wood y table_dining_white miden 64×64 y counter_delivery 48×32, todos a 32 PPU con pivote central. A escala 1 sus rectángulos miden 2×2 y 1.5×1 unidades respectivamente. La huella de construcción R15 se conserva. Medir el renderer activo, no la cantidad de casillas. No mover muebles, paredes, carros ni pasillos.

Usar KitchenSurfaceAnchor.TryResolveHostVisual y su bounds.center C. Todos los pares son unidades mundiales desde C, +X derecha, +Y arriba, Z local 0. Para FurnitureSocket.localPos pasar el par directamente, el host aplica el espejo X. Para TableSurfaceSlot.localOffset usar transform.InverseTransformPoint(C + desplazamiento) con Z del root. Aplicar el espejo una sola vez y vincular por boundChair. Recalcular al cambiar presentación. Conservar el root estable de K2, sin anclar de nuevo por K1. Sin collider, luces ni halos (K3, R10).

## Tabla de implementación

B es sortingOrder del renderer visible en su misma sortingLayer. P es el centro del individual o de la plaza en bandeja. La tabla da localPosition de P y orden del plato con comida (renderer de receta). Usar los nombres West, East, North y South de Table. O significa West. En las mesas largas numerar de izquierda a derecha. Cada valor de X genera un id único.

| Mueble | Silla o id | SocketKind | localPosition (x,y) | sortingOrder comida |
|---|---|---|---|---|
| 1×1 | O, E | Cubierta | (−0.25, H), (+0.25, H) | B+4 |
| 1×1 | N, S | Cubierta | (0, H+0.0625), (0, H−0.0625) | B+4 |
| 2×2 | O, E | Cubierta | (−0.5, H), (+0.5, H) | B+4 |
| 2×2 | N, S | Cubierta | (0, H+0.125), (0, H−0.125) | B+4 |
| 3×2 | O, E | Cubierta | (−1, H), (+1, H) | B+4 |
| 3×2 | N1, N2 | Cubierta | (±0.25, H+0.125) | B+4 |
| 3×2 | S1, S2 | Cubierta | (±0.25, H−0.125) | B+4 |
| 4×2 | O, E | Cubierta | (−1.5, H), (+1.5, H) | B+4 |
| 4×2 | N1…N3 | Cubierta | (x, H+0.125), x ∈ {−0.5, 0, 0.5} | B+4 |
| 4×2 | S1…S3 | Cubierta | (x, H−0.125), x ∈ {−0.5, 0, 0.5} | B+4 |
| Mostrador | bandeja_1…3 | Bandeja | (x, 0.140625), x ∈ {−0.4375, 0, 0.4375} | 10 |

H para 2×2 es 0.25 en madera y 0.484375 en blanca. Son las alturas de las superficies dibujadas. En 1×1 usar H/2 y reducir también todos los tamaños y deltas de servicio al 50 %. Para 3×2 y 4×2 se propone prolongar únicamente el ancho de referencia, misma H y vajilla que 2×2. Son plantillas para esas dimensiones, sin validación visual de otros modelos. Si el renderer cambia de tamaño respecto del perfil elegido, multiplicar posiciones y dimensiones por bounds.size / tamaño de referencia por eje. Calibrar por separado las vistas laterales y traseras.

## Despiece por plaza

Los PNG son maestros RGBA a 4× interno con reducción Lanczos (Pillow). Para futura importación, Sprite Single, 16 PPU, Point, sin compresión, pivote central. Ajustar escala por tamaño mundial deseado / sprite.bounds.size y compensar lossyScale absoluto del padre. No usar tamaño nativo del PNG como tamaño sobre la mesa. En la tabla, d = −1 para O y +1 para las demás sillas.

| PNG o contenido | SocketKind asociado | localPosition respecto a P | tamaño mundial del lienzo | sortingOrder |
|---|---|---|---|---|
| individual_greda (madera) o individual_elqui (blanca) | Cubierta | (0,0) | 0.3125 × 0.21875 | B+1 |
| cubiertos | Cubierta | (−d×0.196875,0) | 0.0625 × 0.16875 | B+2 |
| plato_loza | Cubierta | (0,0) | 0.25 × 0.25 | B+3 |
| receta | Cubierta | (0,0.0140625) | visible ≤ 0.21 × 0.18125 | B+4 |
| vaso_agua | Cubierta | (d×0.20625,0.015625) | 0.125 × 0.15625 | B+6 |
| panera_amasado | Cubierta central | (0,H) desde C | 0.34375 × 0.34375 | B+3 |
| bandeja_despacho | Cubierta común | (0,0.140625) desde C | 1.3125 × 0.1875 | 8 |
| plato_loza | Bandeja | (0,0) | 0.28125 × 0.28125 | 9 |
| receta | Bandeja | (0,0.0140625) | visible ≤ 0.23625 × 0.203125 | 10 |

Un único ocupante lógico por P. Los adornos son renderers hermanos del plato bajo el ancla, fuera de la jerarquía de DishInstance para evitar que se les reasigne el orden de sus hijos. Reservar B+5 para detalle de receta y B+7 para suciedad al retirar el servicio. En despacho conservar el 10 explícito de DeliveryCounter y mantener bandeja y loza detrás, sin tapar la comida.

## Secuencia y límites

- **Uno**. Usar la silla real y dejar libres los otros puestos. Panera solo con pareja lateral en mesa de dos unidades o más.
- **Dos**. Preferir O/E, con panera centrada en 2×2. Retirarla antes de activar cualquier N/S. En 1×1 elegir O/E o N/S de manera excluyente, sin panera y máximo dos. Center no es una silla adicional.
- **Cuatro**. En 2×2 activar la cruz completa. Separación vertical N/S de 0.25 para individuales de 0.21875. Entre columnas hay 0.5 y el servicio ocupa menos de 0.49. En mesas largas priorizar pares N/S enfrentados, después cabeceras. Respetar Capacity y sillas reales, hasta seis u ocho. Si no hay plaza libre, esperar, sin reutilizar la primera ocupada.
- **Despacho**. Una bandeja común y tres plazas independientes en orden izquierda, centro, derecha. La escena tiene x = ±0.65 y 0, y = 0.30. En el frontal de 48×32 eso deja los extremos a 2.2 px del borde y el centro a 6.4 px desde arriba, sobre la baranda. La propuesta centra los apoyos en la franja metálica a 11.5 px desde arriba. Actualizar conjuntamente definiciones y generador en una futura integración. Mantener la cuarta entrega en espera. Liberar solo la plaza retirada.
- **Migración**. Table aún usa surfaceSlots y su propio placemat a −0.02. Sustituir ese visual y actualizar slots ya serializados por id, evitando duplicar el sistema. No basta con EnsureSurfaceSlots si la lista ya existe. En mesas usar la silla asignada, no GetFreeSocket por orden. En despacho conservar Occupy/Release para Bandeja. No añadir valores al enum.
- **Escala de comida**. Sustituir para estas superficies el ajuste general de 0.55 de RefreshPresentationScale, también después de reparentar. Encuadrar el alfa visible de cada sprite, centrarlo compensando su pivote y aplicar min(anchoDisponible/anchoVisible, altoDisponible/altoVisible) sin deformar. La lámina lo hace en memoria. Evitar el rebote de 1.35 sobre la mesa. Ocultar elementos sin sprite y resolver el icono canónico antes de mostrarlo (R27). Al liberar silla limpiar todo su servicio.
- **QA**. Revisados los siete maestros y las cuatro composiciones en Pillow. Se ampliaron los paneles y se bajaron los vasos para respetar la curva blanca. Pendiente comprobar en Unity la escala dinámica, los personajes sentados, las rotaciones y la lectura a zoom de juego.
