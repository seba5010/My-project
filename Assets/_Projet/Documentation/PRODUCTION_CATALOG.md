# Catálogo de elaboración — Villa del Chef V4

Fuente: `seba5010/My-project`, commit `499c87b676c56843599fd007056c62cbcaeec37f`, más los assets nuevos preparados en esta revisión. No es un catálogo gastronómico supuesto: los ingredientes se resolvieron desde sus GUID de Unity.

## Cobertura y disponibilidad

Base revisada: 24 platos, 31 crafteos y 107 ingredientes. Resultado preparado: **105 elaboraciones de receta**, **28 conversiones adicionales** y 4 tipos de acción contextual de conservación. Se añaden 6 insumos y 6 definiciones de platos/bebidas respecto de la base; esas definiciones de salida no se cuentan dos veces como otra forma de cocinar.

“Se puede elaborar” significa que existe una receta o transformación configurada; en partida exige nivel, stock exacto, aparato colocado y ruta accesible. Los cinco aparatos nuevos incluyen sprites de frente, espalda y ambos perfiles y requieren un mesón físico. Los utensilios se reutilizan en los pasos de preparación. No se ha ejecutado Unity aquí.

| Aparato / menú | Elaboraciones de receta |
| --- | ---: |
| Batidora | 2 |
| Cafetera | 1 |
| Cocina | 19 |
| Congelador | 3 |
| Fregadero | 5 |
| Freidora | 13 |
| Hervidor | 2 |
| Horno / Horno industrial | 7 |
| Juguera | 3 |
| Marmita dulce | 2 |
| Mesa de amasado | 5 |
| Molino | 1 |
| Parrilla | 20 |
| Prensa láctea | 1 |
| Procesador | 20 |
| Tostadora | 1 |

La cafetera recibe café de filtro; la tostadora, tostadas; el hervidor, agua hervida e infusión. Los contenedores permiten comprar agua potable, café molido y té. La mesa de preparación genérica sigue sin un menú final propio; amasado y procesador sí conservan sus recetarios.

## Cadenas que ya quedan expresadas

- Carne de vacuno → procesador (corte) → parrilla (asado) → inventario → parrilla (hamburguesa/asado/tacos) → personaje → pase. También se conservan los enlaces directos de cocción autorados en los ingredientes.
- Carne + cebolla picada → cocina (pino) → inventario → horno (empanada).
- Harina + huevo + leche → batidora (mezcla) → batidora (+ chocolate) → horno (queque) → pase.
- Mandarina → juguera → personaje lleva jugo al pase. El ID base `ing_orange` corresponde a **Mandarina**, por eso no se rotula naranja.
- Plato del pase → personaje lo guarda en frío → microondas → personaje lo devuelve al pase.

## Criterios de filtrado

- Cada receta exige un tipo de estación concreto. El horno industrial admite además el recetario de horneado del horno normal. Ningún aparato recibe un menú universal.
- Los requisitos conservan IDs y cantidades: tomate entero, tomate lavado y tomate picado son insumos diferentes; la interfaz informa su stock por separado.
- Batidora: mezclas de repostería. Juguera: jugos/licuado. Molino: molienda. Procesador: cortes/salsas. Los resultados intermedios se recogen en inventario.
- Una receta bloqueada por nivel o por ingredientes continúa visible dentro de su aparato, con motivo de bloqueo. Las transferencias en frío se generan a partir del stock real.
- Se evita duplicar la conversión dinámica cuando existe una receta explícita para la misma entrada/salida en lavado o congelado.

## Reasignaciones y datos que conviene revisar

Pino y caldo estaban asignados al Procesador aunque representan cocción. Sus nuevas acciones se ubican en Cocina con las mismas entradas, cantidades de salida, tiempo y XP. Los dos CraftingRecipeSO antiguos permanecen ocultos para poder restaurar y recoger tandas de partidas anteriores.

Se conservan dos particularidades originales de balance: `craft_flour` usa papa para harina y `craft_sauce` usa papa para salsa. No se ha sustituido silenciosamente por trigo/tomate. La etapa numérica original de algunos insumos tampoco coincide siempre con su nombre; el CSV muestra ambas para que se puedan revisar.

## Detalle por aparato

### Batidora

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Batir Mezcla de Chocolate `craft_mezcla_chocolate` | 1 × Mezcla de Repostería [ing_mezcla_reposteria; Molido/procesado] + 1 × Chocolate Dulce [ing_chocolate; Entero/crudo] | Mezcla de Queque de Chocolate [ing_mezcla_chocolate; Molido/procesado] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Batir Mezcla de Repostería `craft_mezcla_reposteria` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] + 1 × Leche Fresca de Granja [ing_leche; Entero/crudo] | Mezcla de Repostería [ing_mezcla_reposteria; Molido/procesado] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |

### Cafetera

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Café de filtro `craft_cafe` | 1 × Agua potable [ing_agua_potable; Entero/crudo] + 1 × Café molido [ing_cafe_molido; Entero/crudo] | Café de filtro | 1 | 10 | 1 | Mesón de servicio | Nueva V3/V4 |

### Cocina

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Preparar Pulpa de Cerdo Cocida `prep_cocer_ing_carne_cerdo` | 1 × Carne de Cerdo [ing_carne_cerdo; Entero/crudo] | Pulpa de Cerdo Cocida [ing_cerdo_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Presa de Pollo Cocida en Caldo `prep_cocer_ing_carne_pollo` | 1 × Carne de Pollo de Granja [ing_carne_pollo; Entero/crudo] | Presa de Pollo Cocida en Caldo [ing_pollo_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Vacuno Cocido de Olla `prep_cocer_ing_carne_vacuno` | 1 × Carne de Vacuno [ing_carne_vacuno; Entero/crudo] | Vacuno Cocido de Olla [ing_vacuno_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Choclo Cocido Tierno `prep_cocer_ing_choclo` | 1 × Choclo Tierno [ing_choclo; Entero/crudo] | Choclo Cocido Tierno [ing_choclo_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Choclo Cocido Tierno `prep_cocer_ing_choclo_lavado` | 1 × Choclo Tierno Lavado [ing_choclo_lavado; Lavado] | Choclo Cocido Tierno [ing_choclo_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Huevo Duro Cocido `prep_cocer_ing_egg` | 1 × Huevo de Granja [ing_egg; Entero/crudo] | Huevo Duro Cocido [ing_huevo_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Vacuno Cocido de Olla `prep_cocer_ing_meat` | 1 × Carne Fresca (Vacuno) [ing_meat; Entero/crudo] | Vacuno Cocido de Olla [ing_vacuno_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Papa Cocida de Olla `prep_cocer_ing_potato` | 1 × Papa de Campo [ing_potato; Entero/crudo] | Papa Cocida de Olla [ing_papa_cocida; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Salmón Cocido al Vapor `prep_cocer_ing_salmon` | 1 × Salmón Fresco [ing_salmon; Entero/crudo] | Salmón Cocido al Vapor [ing_salmon_cocido; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Vienesa Cocida en Agua `prep_cocer_ing_vienesa` | 1 × Salchicha Vienesa Sureña [ing_vienesa; Entero/crudo] | Vienesa Cocida en Agua [ing_vienesa_cocida; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Caldo Concentrado de Campo `prep_elaborar_craft_caldo` | 1 × Carne Fresca (Vacuno) [ing_meat; Entero/crudo] + 1 × Cebolla Criolla [ing_cebolla; Entero/crudo] | Caldo Concentrado de Campo [ing_caldo; Cocinado final] | 2 | 12 | 1 | Inventario | Migrada desde Procesador |
| Pino Tradicional Chileno `prep_elaborar_craft_pino` | 1 × Carne Fresca (Vacuno) [ing_meat; Entero/crudo] + 1 × Cebolla Criolla Picada [ing_cebolla_picada; Pelado/cortado] | Pino Tradicional Chileno [ing_pino_carne; Cocinado final] | 2 | 10 | 1 | Inventario | Migrada desde Procesador |
| Cazuela de Campo Tradicional `rec_cazuela` | 1 × Vacuno Cocido de Olla [ing_vacuno_cocido; Cocinado final] + 1 × Papa Cocida de Olla [ing_papa_cocida; Cocinado final] + 1 × Choclo Cocido Tierno [ing_choclo_cocido; Cocinado final] + 1 × Zapallo Camote [ing_zapallo; Entero/crudo] + 1 × Arroz Blanco Graneado [ing_arroz; Entero/crudo] | Cazuela de Campo Tradicional | 1 | 18 | 1 | Mesón de servicio | Repositorio base |
| Charquicán con Huevo Frito `rec_charquican` | 1 × Vacuno Cocido de Olla [ing_vacuno_cocido; Cocinado final] + 1 × Papa Cocida de Olla [ing_papa_cocida; Cocinado final] + 1 × Zapallo Camote [ing_zapallo; Entero/crudo] + 1 × Huevo Frito a la Sartén [ing_huevo_frito; Cocinado final] + 1 × Sofrito de Cebolla Frita [ing_cebolla_frita; Cocinado final] | Charquicán con Huevo Frito | 1 | 16 | 1 | Mesón de servicio | Repositorio base |
| Mote con Huesillos Helado `rec_mote_huesillos` | 1 × Mote de Trigo [ing_mote; Entero/crudo] + 1 × Huesillos Secos [ing_huesillo; Entero/crudo] | Mote con Huesillos Helado | 1 | 11 | 1 | Mesón de servicio | Repositorio base |
| Porotos Granados `rec_porotos_granados` | 2 × Porotos Granados [ing_porotos; Entero/crudo] + 1 × Choclo Cocido Tierno [ing_choclo_cocido; Cocinado final] + 1 × Zapallo Camote [ing_zapallo; Entero/crudo] + 1 × Sofrito de Cebolla Frita [ing_cebolla_frita; Cocinado final] | Porotos Granados | 1 | 19 | 1 | Mesón de servicio | Repositorio base |
| Ramen Tradicional `rec_ramen` | 1 × Costillar de Cerdo Asado [ing_cerdo_asado; Cocinado final] + 1 × Huevo Duro Cocido [ing_huevo_cocido; Cocinado final] + 1 × Fideos Ramen Artesanales [ing_fideos_ramen; Pelado/cortado] + 1 × Caldo Concentrado de Campo [ing_caldo; Cocinado final] | Ramen Tradicional | 1 | 16 | 1 | Mesón de servicio | Repositorio base |
| Rolls de Salmón `rec_sushi` | 1 × Salmón Fresco [ing_salmon; Entero/crudo] + 1 × Arroz Blanco Graneado [ing_arroz; Entero/crudo] + 1 × Alga Nori Tostada [ing_nori; Entero/crudo] | Rolls de Salmón | 1 | 15 | 1 | Mesón de servicio | Repositorio base |
| Waffles con Frutas `rec_waffle` | 1 × Masa Artesanal con Levadura [ing_dough; Molido/procesado] + 1 × Frutilla [ing_strawberry; Entero/crudo] + 1 × Plátano [ing_banana; Entero/crudo] + 1 × Leche Fresca de Granja [ing_leche; Entero/crudo] | Waffles con Frutas | 1 | 10 | 1 | Mesón de servicio | Repositorio base |

### Congelador

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Ultracongelación de Cerdo `craft_congelar_cerdo` | 1 × Carne de Cerdo [ing_carne_cerdo; Entero/crudo] | Cerdo Congelado [ing_cerdo_congelado; Congelado] | 1 | 3 | 1 | Inventario | Repositorio base |
| Ultracongelación de Pollo `craft_congelar_pollo` | 1 × Carne de Pollo de Granja [ing_carne_pollo; Entero/crudo] | Pollo Congelado [ing_pollo_congelado; Congelado] | 1 | 3 | 1 | Inventario | Repositorio base |
| Ultracongelación de Vacuno `craft_congelar_vacuno` | 1 × Carne de Vacuno [ing_carne_vacuno; Entero/crudo] | Vacuno Congelado [ing_vacuno_congelado; Congelado] | 1 | 3 | 1 | Inventario | Repositorio base |

### Fregadero

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Pelado y Lavado de Cebollas `craft_lavar_cebolla` | 1 × Cebolla Criolla [ing_cebolla; Entero/crudo] | Cebolla Criolla Lavada [ing_cebolla_lavada; Lavado] | 1 | 2 | 1 | Inventario | Repositorio base |
| Lavado de Mazorcas de Choclo `craft_lavar_choclo` | 1 × Choclo Tierno [ing_choclo; Entero/crudo] | Choclo Tierno Lavado [ing_choclo_lavado; Lavado] | 1 | 2 | 1 | Inventario | Repositorio base |
| Lavado de Lechuga Costina `craft_lavar_lettuce` | 1 × Lechuga Costina Fresca [ing_lettuce; Entero/crudo] | Lechuga Costina Lavada [ing_lettuce_lavada; Lavado] | 1 | 2 | 1 | Inventario | Repositorio base |
| Lavado de Paltas Hass `craft_lavar_palta` | 1 × Palta Hass [ing_palta; Entero/crudo] | Palta Hass Lavada [ing_palta_lavada; Lavado] | 1 | 2 | 1 | Inventario | Repositorio base |
| Lavado de Tomates Frescos `craft_lavar_tomate` | 1 × Tomate Limachino [ing_tomate; Entero/crudo] | Tomate Limachino Lavado [ing_tomate_lavado; Lavado] | 1 | 2 | 1 | Inventario | Repositorio base |

### Freidora

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Preparar Chicharrón de Cerdo Frito `prep_freir_ing_carne_cerdo` | 1 × Carne de Cerdo [ing_carne_cerdo; Entero/crudo] | Chicharrón de Cerdo Frito [ing_cerdo_frito; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Pollo Frito Crujiente `prep_freir_ing_carne_pollo` | 1 × Carne de Pollo de Granja [ing_carne_pollo; Entero/crudo] | Pollo Frito Crujiente [ing_pollo_frito; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Tiras de Vacuno Salteadas / Fritas `prep_freir_ing_carne_vacuno` | 1 × Carne de Vacuno [ing_carne_vacuno; Entero/crudo] | Tiras de Vacuno Salteadas / Fritas [ing_vacuno_frito; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Sofrito de Cebolla Frita `prep_freir_ing_cebolla` | 1 × Cebolla Criolla [ing_cebolla; Entero/crudo] | Sofrito de Cebolla Frita [ing_cebolla_frita; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Huevo Frito a la Sartén `prep_freir_ing_egg` | 1 × Huevo de Granja [ing_egg; Entero/crudo] | Huevo Frito a la Sartén [ing_huevo_frito; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Tiras de Vacuno Salteadas / Fritas `prep_freir_ing_meat` | 1 × Carne Fresca (Vacuno) [ing_meat; Entero/crudo] | Tiras de Vacuno Salteadas / Fritas [ing_vacuno_frito; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Papas Fritas Crujientes `prep_freir_ing_potato` | 1 × Papa de Campo [ing_potato; Entero/crudo] | Papas Fritas Crujientes [ing_papa_frita; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Pescado Frito Crocante `prep_freir_ing_salmon` | 1 × Salmón Fresco [ing_salmon; Entero/crudo] | Pescado Frito Crocante [ing_pescado_frito; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Vienesa Frita Dorada `prep_freir_ing_vienesa` | 1 × Salchicha Vienesa Sureña [ing_vienesa; Entero/crudo] | Vienesa Frita Dorada [ing_vienesa_frita; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Papas Fritas Crujientes `rec_fries` | 2 × Papas Fritas Crujientes [ing_papa_frita; Cocinado final] + 1 × Kétchup Casero de Tomate [ing_ketchup; Molido/procesado] | Papas Fritas Crujientes | 1 | 8 | 1 | Mesón de servicio | Repositorio base |
| Pescado Frito con Papas Fritas `rec_pescado_frito` | 1 × Pescado Frito Crocante [ing_pescado_frito; Cocinado final] + 1 × Papas Fritas Crujientes [ing_papa_frita; Cocinado final] + 1 × Salsa Tártara Casera [ing_salsa_tartara; Molido/procesado] + 1 × Tomate Limachino Picado [ing_tomate_picado; Pelado/cortado] | Pescado Frito con Papas Fritas | 1 | 14 | 1 | Mesón de servicio | Repositorio base |
| Pollo Frito Crujiente `rec_pollo_frito` | 1 × Pollo Frito Crujiente [ing_pollo_frito; Cocinado final] + 1 × Papas Fritas Crujientes [ing_papa_frita; Cocinado final] | Pollo Frito Crujiente | 1 | 13 | 1 | Mesón de servicio | Repositorio base |
| Roscas Dulces Tradicionales `rec_roscas` | 1 × Harina Con Polvos de Hornear [ing_flour_con_polvo; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] + 1 × Leche Fresca de Granja [ing_leche; Entero/crudo] + 1 × Limón [ing_lemon; Entero/crudo] | Roscas Dulces Tradicionales | 1 | 10 | 1 | Mesón de servicio | Repositorio base |

### Hervidor

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Hervir agua `craft_hervir_agua` | 1 × Agua potable [ing_agua_potable; Entero/crudo] | Agua hervida [ing_agua_hervida; Cocinado final] | 1 | 6 | 1 | Inventario | Nueva V3/V4 |
| Infusión de té `craft_te` | 1 × Agua hervida [ing_agua_hervida; Cocinado final] + 1 × Hojas de té [ing_te_seco; Entero/crudo] | Infusión de té | 1 | 5 | 1 | Mesón de servicio | Nueva V3/V4 |

### Horno / Horno industrial

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Pie de Manzana Horneado `rec_apple_pie` | 1 × Masa Artesanal con Levadura [ing_dough; Molido/procesado] + 3 × Manzana Roja [ing_apple; Entero/crudo] | Pie de Manzana Horneado | 1 | 18 | 1 | Mesón de servicio | Repositorio base |
| Empanada de Pino al Horno `rec_empanada_pino` | 1 × Masa de Empanada Amasada [ing_masa_amasada; Cocinado final] + 1 × Pino Tradicional Chileno [ing_pino_carne; Cocinado final] + 1 × Huevo Duro Cocido [ing_huevo_cocido; Cocinado final] | Empanada de Pino al Horno | 1 | 15 | 1 | Mesón de servicio | Repositorio base |
| Pie de Limón Merengado `rec_lemon_pie` | 1 × Masa Artesanal con Levadura [ing_dough; Molido/procesado] + 3 × Limón [ing_lemon; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] | Pie de Limón Merengado | 1 | 16 | 1 | Mesón de servicio | Repositorio base |
| Pastel de Choclo en Greda `rec_pastel_choclo` | 2 × Pastelera de Choclo con Albahaca [ing_choclo_pastelera; Molido/procesado] + 1 × Pino Tradicional Chileno [ing_pino_carne; Cocinado final] + 1 × Huevo Duro Cocido [ing_huevo_cocido; Cocinado final] | Pastel de Choclo en Greda | 1 | 20 | 1 | Mesón de servicio | Repositorio base |
| Pizza Margarita `rec_pizza` | 1 × Masa Artesanal con Levadura [ing_dough; Molido/procesado] + 1 × Salsa Casera [ing_sauce; Entero/crudo] + 2 × Queso Fundido [ing_cheese; Entero/crudo] | Pizza Margarita | 1 | 20 | 1 | Mesón de servicio | Repositorio base |
| Queque de Chocolate `rec_queque_chocolate` | 1 × Mezcla de Queque de Chocolate [ing_mezcla_chocolate; Molido/procesado] | Queque de Chocolate | 1 | 20 | 1 | Mesón de servicio | Nueva V3/V4 |
| Tarta de Frutillas Frescas `rec_strawberry_cake` | 1 × Masa Artesanal con Levadura [ing_dough; Molido/procesado] + 3 × Frutilla [ing_strawberry; Entero/crudo] + 1 × Queso Fundido [ing_cheese; Entero/crudo] + 1 × Leche Fresca de Granja [ing_leche; Entero/crudo] | Tarta de Frutillas Frescas | 1 | 22 | 1 | Mesón de servicio | Repositorio base |

### Juguera

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Licuado de Frutilla `craft_bebida_frutilla` | 2 × Frutilla [ing_strawberry; Entero/crudo] + 1 × Leche Fresca de Granja [ing_leche; Entero/crudo] | Licuado de Frutilla | 1 | 6 | 1 | Mesón de servicio | Nueva V3/V4 |
| Jugo de Mandarina `craft_bebida_mandarina` | 2 × Mandarina [ing_orange; Entero/crudo] | Jugo de Mandarina | 1 | 6 | 1 | Mesón de servicio | Nueva V3/V4 |
| Jugo de Manzana `craft_bebida_manzana` | 2 × Manzana Roja [ing_apple; Entero/crudo] | Jugo de Manzana | 1 | 6 | 1 | Mesón de servicio | Nueva V3/V4 |

### Marmita dulce

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Dulce de Manzana `craft_apple_jam` | 2 × Manzana Roja [ing_apple; Entero/crudo] | Mermelada Dulce [ing_jam; Entero/crudo] | 1 | 14 | 1 | Inventario | Repositorio base |
| Mermelada de Frutilla `craft_strawberry_jam` | 2 × Frutilla [ing_strawberry; Entero/crudo] | Mermelada Dulce [ing_jam; Entero/crudo] | 1 | 15 | 1 | Inventario | Repositorio base |

### Mesa de amasado

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Amasado con Levadura `craft_dough` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Levadura Activa de Panadería [ing_levadura; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] | Masa Artesanal con Levadura [ing_dough; Molido/procesado] | 2 | 10 | 1 | Inventario | Repositorio base |
| Fideos Ramen Artesanales `craft_fideos` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] | Fideos Ramen Artesanales [ing_fideos_ramen; Pelado/cortado] | 2 | 8 | 1 | Inventario | Repositorio base |
| Preparación de Harina Leudante `craft_flour_con_polvo` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Polvos de Hornear [ing_polvo_hornear; Entero/crudo] | Harina Con Polvos de Hornear [ing_flour_con_polvo; Entero/crudo] | 2 | 6 | 1 | Inventario | Repositorio base |
| Masa de Empanada Amasada `craft_masa` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] | Masa de Empanada Amasada [ing_masa_amasada; Cocinado final] | 2 | 8 | 1 | Inventario | Repositorio base |
| Tortillas de Maíz al Comal `craft_tortillas` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Huevo de Granja [ing_egg; Entero/crudo] | Tortillas de Maíz Tradicionales [ing_tortilla; Cocinado final] | 2 | 8 | 1 | Inventario | Repositorio base |

### Molino

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Molienda de Harina Sin Polvos `craft_flour` | 2 × Papa de Campo [ing_potato; Entero/crudo] | Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] | 2 | 8 | 1 | Inventario | Repositorio base |

### Parrilla

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Asar Costillar de Cerdo Asado `prep_asar_corte_ing_cerdo_trozado` | 1 × Pulpa de Cerdo Trozada [ing_cerdo_trozado; Pelado/cortado] | Costillar de Cerdo Asado [ing_cerdo_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Asar Presa de Pollo Asada / Dorada `prep_asar_corte_ing_pollo_desmenuzado` | 1 × Pollo Desmenuzado [ing_pollo_desmenuzado; Pelado/cortado] | Presa de Pollo Asada / Dorada [ing_pollo_dorado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Asar Bife de Vacuno Asado `prep_asar_corte_ing_vacuno_picado` | 1 × Posta de Vacuno Picada [ing_vacuno_picado; Pelado/cortado] | Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Costillar de Cerdo Asado `prep_asar_ing_carne_cerdo` | 1 × Carne de Cerdo [ing_carne_cerdo; Entero/crudo] | Costillar de Cerdo Asado [ing_cerdo_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Presa de Pollo Asada / Dorada `prep_asar_ing_carne_pollo` | 1 × Carne de Pollo de Granja [ing_carne_pollo; Entero/crudo] | Presa de Pollo Asada / Dorada [ing_pollo_dorado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Bife de Vacuno Asado `prep_asar_ing_carne_vacuno` | 1 × Carne de Vacuno [ing_carne_vacuno; Entero/crudo] | Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Cebolla Asada Caramelizada `prep_asar_ing_cebolla` | 1 × Cebolla Criolla [ing_cebolla; Entero/crudo] | Cebolla Asada Caramelizada [ing_cebolla_asada; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Choclo Asado a las Brasas `prep_asar_ing_choclo` | 1 × Choclo Tierno [ing_choclo; Entero/crudo] | Choclo Asado a las Brasas [ing_choclo_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Choclo Asado a las Brasas `prep_asar_ing_choclo_lavado` | 1 × Choclo Tierno Lavado [ing_choclo_lavado; Lavado] | Choclo Asado a las Brasas [ing_choclo_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Bife de Vacuno Asado `prep_asar_ing_meat` | 1 × Carne Fresca (Vacuno) [ing_meat; Entero/crudo] | Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Papa Asada a las Brasas `prep_asar_ing_potato` | 1 × Papa de Campo [ing_potato; Entero/crudo] | Papa Asada a las Brasas [ing_papa_asada; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Salmón a la Plancha Grill `prep_asar_ing_salmon` | 1 × Salmón Fresco [ing_salmon; Entero/crudo] | Salmón a la Plancha Grill [ing_salmon_asado; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Vienesa Asada a la Parrilla `prep_asar_ing_vienesa` | 1 × Salchicha Vienesa Sureña [ing_vienesa; Entero/crudo] | Vienesa Asada a la Parrilla [ing_vienesa_asada; Cocinado final] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Asado Criollo a la Parrilla `rec_asado_parrillero` | 1 × Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] + 1 × Costillar de Cerdo Asado [ing_cerdo_asado; Cocinado final] + 1 × Tocino Crujiente [ing_bacon; Cocinado final] + 1 × Papa Asada a las Brasas [ing_papa_asada; Cocinado final] + 1 × Pebre Chileno Tradicional [ing_pebre; Molido/procesado] | Asado Criollo a la Parrilla | 1 | 17 | 1 | Mesón de servicio | Repositorio base |
| Hamburguesa Clásica `rec_burger` | 1 × Pan de Campo [ing_bread; Entero/crudo] + 1 × Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] + 1 × Queso Fundido [ing_cheese; Entero/crudo] + 1 × Lechuga Costina Fresca [ing_lettuce; Entero/crudo] + 1 × Mayonesa Casera al Huevo [ing_mayonesa; Molido/procesado] | Hamburguesa Clásica | 1 | 12 | 1 | Mesón de servicio | Repositorio base |
| Completo Italiano `rec_completo_italiano` | 1 × Pan de Campo [ing_bread; Entero/crudo] + 1 × Vienesa Cocida en Agua [ing_vienesa_cocida; Cocinado final] + 1 × Palta Molida para Completos [ing_palta_molida; Molido/procesado] + 1 × Tomate Limachino Picado [ing_tomate_picado; Pelado/cortado] + 1 × Mayonesa Casera al Huevo [ing_mayonesa; Molido/procesado] | Completo Italiano | 1 | 10 | 1 | Mesón de servicio | Repositorio base |
| Hot Dog Americano `rec_hotdog` | 1 × Pan de Campo [ing_bread; Entero/crudo] + 1 × Vienesa Asada a la Parrilla [ing_vienesa_asada; Cocinado final] + 1 × Salsa Casera [ing_sauce; Entero/crudo] | Hot Dog Americano | 1 | 10 | 1 | Mesón de servicio | Repositorio base |
| Salmón Grill con Papa Asada `rec_salmon_grill` | 1 × Salmón a la Plancha Grill [ing_salmon_asado; Cocinado final] + 1 × Papa Asada a las Brasas [ing_papa_asada; Cocinado final] + 1 × Lechuga Costina Fresca [ing_lettuce; Entero/crudo] | Salmón Grill con Papa Asada | 1 | 15 | 1 | Mesón de servicio | Repositorio base |
| Bife de Lomo Jugoso `rec_steak` | 2 × Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] + 1 × Papa Asada a las Brasas [ing_papa_asada; Cocinado final] | Bife de Lomo Jugoso | 1 | 16 | 1 | Mesón de servicio | Repositorio base |
| Tacos con Carne y Queso `rec_tacos` | 1 × Tortillas de Maíz Tradicionales [ing_tortilla; Cocinado final] + 1 × Bife de Vacuno Asado [ing_vacuno_asado; Cocinado final] + 1 × Queso Fundido [ing_cheese; Entero/crudo] | Tacos con Carne y Queso | 1 | 14 | 1 | Mesón de servicio | Repositorio base |

### Prensa láctea

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Prensado de Queso `craft_prensar_queso` | 2 × Leche Fresca de Granja [ing_leche; Entero/crudo] | Queso Fundido [ing_cheese; Entero/crudo] | 1 | 12 | 1 | Inventario | Nueva V3/V4 |

### Procesador

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Pasta de Ají Chileno `craft_aji_chileno` | 1 × Tomate Limachino [ing_tomate; Entero/crudo] + 1 × Limón [ing_lemon; Entero/crudo] | Pasta de Ají Chileno [ing_aji_chileno; Molido/procesado] | 2 | 6 | 1 | Inventario | Repositorio base |
| Picado de Cebolla Criolla `craft_cebolla_picada` | 1 × Cebolla Criolla [ing_cebolla; Entero/crudo] | Cebolla Criolla Picada [ing_cebolla_picada; Pelado/cortado] | 1 | 4 | 1 | Inventario | Repositorio base |
| Chimichurri Campesino `craft_chimichurri` | 1 × Cebolla Criolla Picada [ing_cebolla_picada; Pelado/cortado] + 1 × Limón [ing_lemon; Entero/crudo] | Chimichurri Campesino [ing_chimichurri; Molido/procesado] | 2 | 6 | 1 | Inventario | Repositorio base |
| Pastelera de Choclo con Albahaca `craft_choclo_pastelera` | 2 × Choclo Tierno [ing_choclo; Entero/crudo] | Pastelera de Choclo con Albahaca [ing_choclo_pastelera; Molido/procesado] | 2 | 8 | 1 | Inventario | Repositorio base |
| Compostaje en Fertilizante Orgánico `craft_compost_organico` | 3 × Comida Descompuesta [ing_comida_descompuesta; Entero/crudo] | Fertilizante Orgánico [ing_fertilizante_organico; Cocinado final] | 1 | 5 | 1 | Inventario | Repositorio base |
| Kétchup Casero de Tomate `craft_ketchup` | 2 × Tomate Limachino [ing_tomate; Entero/crudo] + 1 × Limón [ing_lemon; Entero/crudo] | Kétchup Casero de Tomate [ing_ketchup; Molido/procesado] | 2 | 6 | 1 | Inventario | Repositorio base |
| Mayonesa Casera al Huevo `craft_mayonesa` | 1 × Huevo de Granja [ing_egg; Entero/crudo] + 1 × Limón [ing_lemon; Entero/crudo] | Mayonesa Casera al Huevo [ing_mayonesa; Molido/procesado] | 2 | 6 | 1 | Inventario | Repositorio base |
| Mostaza Criolla en Grano `craft_mostaza` | 1 × Harina Sin Polvos de Hornear [ing_flour; Entero/crudo] + 1 × Limón [ing_lemon; Entero/crudo] | Mostaza Criolla en Grano [ing_mostaza; Molido/procesado] | 2 | 6 | 1 | Inventario | Repositorio base |
| Molienda de Palta para Completos `craft_palta_molida` | 1 × Palta Hass [ing_palta; Entero/crudo] | Palta Molida para Completos [ing_palta_molida; Molido/procesado] | 1 | 5 | 1 | Inventario | Repositorio base |
| Pebre Chileno Tradicional `craft_pebre` | 1 × Tomate Limachino Picado [ing_tomate_picado; Pelado/cortado] + 1 × Cebolla Criolla Picada [ing_cebolla_picada; Pelado/cortado] + 1 × Limón [ing_lemon; Entero/crudo] | Pebre Chileno Tradicional [ing_pebre; Molido/procesado] | 2 | 7 | 1 | Inventario | Repositorio base |
| Preparar Pulpa de Cerdo Trozada `craft_preparar_ing_carne_cerdo` | 1 × Carne de Cerdo [ing_carne_cerdo; Entero/crudo] | Pulpa de Cerdo Trozada [ing_cerdo_trozado; Pelado/cortado] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Pollo Desmenuzado `craft_preparar_ing_carne_pollo` | 1 × Carne de Pollo de Granja [ing_carne_pollo; Entero/crudo] | Pollo Desmenuzado [ing_pollo_desmenuzado; Pelado/cortado] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Posta de Vacuno Picada `craft_preparar_ing_carne_vacuno` | 1 × Carne de Vacuno [ing_carne_vacuno; Entero/crudo] | Posta de Vacuno Picada [ing_vacuno_picado; Pelado/cortado] | 1 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Cebolla Criolla Picada `craft_preparar_ing_cebolla_lavada` | 1 × Cebolla Criolla Lavada [ing_cebolla_lavada; Lavado] | Cebolla Criolla Picada [ing_cebolla_picada; Pelado/cortado] | 1 | 4 | 1 | Inventario | Nueva V3/V4 |
| Preparar Pastelera de Choclo con Albahaca `craft_preparar_ing_choclo_lavado` | 2 × Choclo Tierno Lavado [ing_choclo_lavado; Lavado] | Pastelera de Choclo con Albahaca [ing_choclo_pastelera; Molido/procesado] | 2 | 8 | 1 | Inventario | Nueva V3/V4 |
| Preparar Palta Molida para Completos `craft_preparar_ing_palta_lavada` | 1 × Palta Hass Lavada [ing_palta_lavada; Lavado] | Palta Molida para Completos [ing_palta_molida; Molido/procesado] | 1 | 5 | 1 | Inventario | Nueva V3/V4 |
| Preparar Tomate Limachino Picado `craft_preparar_ing_tomate_lavado` | 1 × Tomate Limachino Lavado [ing_tomate_lavado; Lavado] | Tomate Limachino Picado [ing_tomate_picado; Pelado/cortado] | 1 | 4 | 1 | Inventario | Nueva V3/V4 |
| Salsa Tártara Casera `craft_salsa_tartara` | 1 × Mayonesa Casera al Huevo [ing_mayonesa; Molido/procesado] + 1 × Cebolla Criolla Picada [ing_cebolla_picada; Pelado/cortado] + 1 × Limón [ing_lemon; Entero/crudo] | Salsa Tártara Casera [ing_salsa_tartara; Molido/procesado] | 2 | 6 | 1 | Inventario | Repositorio base |
| Salsa Especial de la Casa `craft_sauce` | 2 × Papa de Campo [ing_potato; Entero/crudo] | Salsa Casera [ing_sauce; Entero/crudo] | 2 | 12 | 1 | Inventario | Repositorio base |
| Picado de Tomate Limachino `craft_tomate_picado` | 1 × Tomate Limachino [ing_tomate; Entero/crudo] | Tomate Limachino Picado [ing_tomate_picado; Pelado/cortado] | 1 | 4 | 1 | Inventario | Repositorio base |

### Tostadora

| Producto / ID | Ingredientes exactos | Resultado | Cant. | Seg. | Nivel | Destino | Origen |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Tostadas `craft_tostadas` | 1 × Pan de Campo [ing_bread; Entero/crudo] | Tostadas | 1 | 8 | 1 | Mesón de servicio | Nueva V3/V4 |

## Conservación dinámica

| Aparato | Acción | Entrada/salida |
| --- | --- | --- |
| Fregadero | Lavar | Solo ingredientes con washedVariant o receta de lavado |
| Congelador | Congelar | Solo ingredientes con frozenVariant o receta de congelado |
| Microondas / congelador | Descongelar | Congelado → thawedVariant, o previousStage válido |
| Refrigerador / congelador | Guardar y retirar | Conserva identidad y cantidad; distingue refrigerado y congelado |
| Microondas | Recalentar | Quita una entrada de plato guardado y produce un plato para traslado físico |

El CSV incluye cada conversión concreta y todas las recetas. Los tiempos son los valores base; la maestría de recetas reduce 5/10/15% a 1/2/3 estrellas. Conservación contextual no genera maestría. Las nuevas recetas usan tiempos iniciales de balance, señalados como “Nueva V3/V4”.
