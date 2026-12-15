# Recetario V1 de Villa del Chef

**VDC-L3-09 · Propuesta del 15 de diciembre de 2026.** Reducir de 24 a 3 las recetas automáticas de nivel 1 y ofrecer un plato nuevo por nivel hasta el 20. Conservar todos los archivos, identificadores y avances de partidas existentes.

## 1. Inventario actual

Se leyeron los YAML de 82 platos y 37 preparaciones en `Assets/_Projet/Resources/Recipes`. Los nombres corresponden a `recipeName`. La estación traduce `requiredStation` según `StationType` en `StationSO.cs`. Cada insumo muestra su `ingredientID` y cantidad. «Todos» confirma que cada GUID apunta a un IngredientSO en `Resources/Ingredients`. «Icono» indica si `icon` tiene una referencia asignada.

| ID | Nombre | unlockLevel | Estación | Ingredientes | Todos | Icono |
|---|---|---:|---|---|:---:|:---:|
| `rec_anticuchos` | Anticuchos Parrilleros Criollos | 11 | Parrilla | ing_vacuno_asado ×1, ing_cerdo_asado ×1, ing_longaniza ×1, ing_cebolla_asada ×1 | Sí | Sí |
| `rec_apple_pie` | Pie de Manzana Horneado | 1 | Horno | ing_dough ×1, ing_apple ×3 | Sí | Sí |
| `rec_arroz_con_leche` | Arroz con Leche Cremoso | 4 | Cocina | ing_arroz ×1, ing_leche ×2, ing_azucar ×1 | Sí | Sí |
| `rec_as_italiano` | As Italiano | 2 | Parrilla | ing_bread ×1, ing_vacuno_frito ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_asado_parrillero` | Asado Criollo a la Parrilla | 8 | Parrilla | ing_vacuno_asado ×1, ing_cerdo_asado ×1, ing_bacon ×1, ing_papa_asada ×1, ing_pebre ×1 | Sí | Sí |
| `rec_ave_palta` | Ave Palta | 3 | Cocina | ing_bread ×1, ing_pollo_desmenuzado ×1, ing_palta_molida ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_barros_jarpa` | Barros Jarpa | 3 | Parrilla | ing_bread ×1, ing_cerdo_cocido ×1, ing_cheese ×2 | Sí | Sí |
| `rec_barros_luco` | Barros Luco | 4 | Parrilla | ing_bread ×1, ing_vacuno_asado ×1, ing_cheese ×2 | Sí | Sí |
| `rec_bebida_frutilla` | Licuado de Frutilla | 1 | Juguera | ing_strawberry ×2, ing_leche ×1 | Sí | Sí |
| `rec_bebida_mandarina` | Jugo de Mandarina | 1 | Juguera | ing_orange ×2 | Sí | Sí |
| `rec_bebida_manzana` | Jugo de Manzana | 1 | Juguera | ing_apple ×2 | Sí | Sí |
| `rec_burger` | Hamburguesa Clásica | 1 | Parrilla | ing_bread ×1, ing_vacuno_asado ×1, ing_cheese ×1, ing_lettuce ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_cabrito_al_jugo` | Cabrito al jugo | 11 | Cocina | ing_cabrito_guisado ×1, ing_zanahoria ×1 | Sí | Sí |
| `rec_cafe` | Café de filtro | 1 | Cafetera | ing_agua_potable ×1, ing_cafe_molido ×1 | Sí | Sí |
| `rec_caldillo_de_congrio` | Caldillo de Congrio | 13 | Cocina | ing_congrio ×1, ing_tomate_picado ×1, ing_cebolla_picada ×1, ing_caldo ×1 | Sí | Sí |
| `rec_calzones_rotos` | Calzones Rotos Tradicionales | 6 | Freidora | ing_flour_con_polvo ×1, ing_egg ×1, ing_azucar ×1, ing_lemon ×1 | Sí | Sí |
| `rec_carbonada` | Carbonada Casera | 6 | Cocina | ing_vacuno_picado ×1, ing_papa_cocida ×1, ing_zapallo ×1, ing_arroz ×1, ing_zanahoria ×1 | Sí | Sí |
| `rec_cazuela` | Cazuela de Campo Tradicional | 8 | Cocina | ing_vacuno_cocido ×1, ing_papa_cocida ×1, ing_choclo_cocido ×1, ing_zapallo ×1, ing_arroz ×1 | Sí | Sí |
| `rec_cazuela_pollo` | Cazuela de Pollo de Campo | 7 | Cocina | ing_pollo_cocido ×1, ing_papa_cocida ×1, ing_choclo_cocido ×1, ing_zapallo ×1, ing_arroz ×1 | Sí | Sí |
| `rec_cazuela_vacuno` | Cazuela de Vacuno | 8 | Cocina | ing_vacuno_cocido ×1, ing_papa_cocida ×1, ing_choclo_cocido ×1, ing_zapallo ×1, ing_arroz ×1 | Sí | Sí |
| `rec_chacarero` | Chacarero Tradicional | 4 | Parrilla | ing_bread ×1, ing_vacuno_asado ×1, ing_porotos ×1, ing_tomate_picado ×1, ing_aji_chileno ×1 | Sí | Sí |
| `rec_chapaleles` | Chapaleles Chiloé | 12 | Cocina | ing_papa_cocida ×2, ing_flour ×1 | Sí | Sí |
| `rec_charquican` | Charquicán Campesino | 7 | Cocina | ing_vacuno_cocido ×1, ing_papa_cocida ×1, ing_zapallo ×1, ing_cebolla_frita ×1 | Sí | Sí |
| `rec_charquican_con_huevo` | Charquicán con Huevo Frito | 7 | Cocina | ing_vacuno_cocido ×1, ing_papa_cocida ×1, ing_zapallo ×1, ing_huevo_frito ×1, ing_cebolla_frita ×1 | Sí | Sí |
| `rec_chupe_de_jaiba` | Chupe de Jaiba Gratinado | 15 | Horno | ing_jaiba ×2, ing_bread ×1, ing_leche ×1, ing_cheese ×1 | Sí | Sí |
| `rec_churrasca_queso_cabra` | Churrasca con queso de cabra | 7 | MesaPreparacion | ing_churrasca_dorada ×1, ing_queso_cabra ×1 | Sí | Sí |
| `rec_churrasco_italiano` | Churrasco Italiano | 4 | Parrilla | ing_bread ×1, ing_vacuno_asado ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_completo_completo` | Completo Completo | 2 | Parrilla | ing_bread ×1, ing_vienesa_cocida ×1, ing_tomate_picado ×1, ing_chucrut ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_completo_dinamico` | Completo Dinámico | 3 | Parrilla | ing_bread ×1, ing_vienesa_cocida ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_chucrut ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_completo_italiano` | Completo Italiano | 1 | Parrilla | ing_bread ×1, ing_vienesa_cocida ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_costillar_de_cerdo` | Costillar de Cerdo al Horno | 11 | Horno | ing_cerdo_asado ×2, ing_aji_chileno ×1, ing_papa_cocida ×1 | Sí | Sí |
| `rec_curanto_en_olla` | Curanto en Olla (Pulmay) | 15 | Cocina | ing_mariscos ×1, ing_cerdo_cocido ×1, ing_longaniza ×1, ing_papa_cocida ×1 | Sí | Sí |
| `rec_dobladitas` | Dobladitas Criollas | 2 | Horno | ing_flour_con_polvo ×1, ing_leche ×1 | Sí | Sí |
| `rec_dulce_papaya_elqui` | Dulce de papaya del Elqui | 5 | Cocina | ing_papaya_almibar ×1, ing_lemon ×1 | Sí | Sí |
| `rec_empanada_camaron_queso` | Empanada Camarón Queso | 13 | Freidora | ing_masa_amasada ×1, ing_camaron ×1, ing_cheese ×1 | Sí | Sí |
| `rec_empanada_mariscos` | Empanada de Mariscos | 12 | Freidora | ing_masa_amasada ×1, ing_mariscos ×1, ing_cebolla_frita ×1 | Sí | Sí |
| `rec_empanada_pino` | Empanada de Pino al Horno | 6 | Horno | ing_masa_amasada ×1, ing_pino_carne ×1, ing_huevo_cocido ×1 | Sí | Sí |
| `rec_empanada_queso` | Empanada de Queso Frita | 5 | Freidora | ing_masa_amasada ×1, ing_cheese ×2 | Sí | Sí |
| `rec_empanada_secreta_elqui` | Empanada Secreta del Valle | 8 | Horno | ing_masa_amasada ×1, ing_pino_carne ×1, ing_huevo_cocido ×1 | Sí | Sí |
| `rec_ensalada_chilena` | Ensalada Chilena Fresca | 1 | Cocina | ing_tomate_picado ×2, ing_cebolla_picada ×1 | Sí | Sí |
| `rec_fries` | Papas Fritas Crujientes | 1 | Freidora | ing_papa_frita ×2, ing_ketchup ×1 | Sí | Sí |
| `rec_hallulla` | Hallulla Tradicional | 1 | Horno | ing_flour ×1, ing_leche ×1 | Sí | Sí |
| `rec_hotdog` | Hot Dog Americano | 1 | Parrilla | ing_bread ×1, ing_vienesa_asada ×1, ing_sauce ×1 | Sí | Sí |
| `rec_humitas` | Humitas Chilenas con Albahaca | 10 | Cocina | ing_choclo_pastelera ×2, ing_cebolla_frita ×1, ing_albahaca ×1 | Sí | Sí |
| `rec_kuchen_de_manzana` | Kuchen de Manzana Sureño | 12 | Horno | ing_apple ×2, ing_dough ×1, ing_leche ×1, ing_egg ×1 | Sí | Sí |
| `rec_leche_asada` | Leche Asada Casera | 5 | Horno | ing_leche ×2, ing_egg ×2, ing_azucar ×1 | Sí | Sí |
| `rec_lemon_pie` | Pie de Limón Merengado | 1 | Horno | ing_dough ×1, ing_lemon ×3, ing_egg ×1 | Sí | Sí |
| `rec_lentejas_con_longaniza` | Lentejas con Longaniza | 10 | Cocina | ing_lentejas ×1, ing_longaniza ×1, ing_arroz ×1, ing_zapallo ×1 | Sí | Sí |
| `rec_lomito_italiano` | Lomito Italiano | 5 | Parrilla | ing_bread ×1, ing_cerdo_asado ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_mayonesa ×1 | Sí | Sí |
| `rec_longaniza_con_papas` | Longaniza con Papas y Pebre | 9 | Parrilla | ing_longaniza ×2, ing_papa_cocida ×1, ing_pebre ×1 | Sí | Sí |
| `rec_machas_a_la_parmesana` | Machas a la Parmesana | 14 | Horno | ing_machas ×2, ing_cheese ×2 | Sí | Sí |
| `rec_milcao` | Milcao Frito Chilote | 11 | Freidora | ing_papa_cocida ×2, ing_cerdo_frito ×1 | Sí | Sí |
| `rec_mote_con_huesillos` | Mote con Huesillos Helado | 5 | Cocina | ing_mote ×1, ing_huesillo ×1 | Sí | Sí |
| `rec_mote_huesillos` | Mote con Huesillos Helado | 5 | Cocina | ing_mote ×1, ing_huesillo ×1 | Sí | Sí |
| `rec_paila_marina` | Paila Marina Tradicional | 14 | Cocina | ing_mariscos ×2, ing_salmon_cocido ×1, ing_caldo ×1 | Sí | Sí |
| `rec_pan_amasado` | Pan Amasado Calentito | 1 | Horno | ing_flour_con_polvo ×1, ing_leche ×1 | Sí | Sí |
| `rec_pantrucas` | Pantrucas Criollas | 9 | Cocina | ing_caldo ×1, ing_flour ×1, ing_huevo_cocido ×1, ing_cebolla_picada ×1 | Sí | Sí |
| `rec_pastel_choclo` | Pastel de Choclo en Greda | 10 | Horno | ing_choclo_pastelera ×2, ing_pino_carne ×1, ing_huevo_cocido ×1 | Sí | Sí |
| `rec_pastel_choclo_abuela` | Pastel de Choclo de la Abuela | 10 | Horno | ing_choclo_pastelera ×2, ing_pino_carne ×1, ing_huevo_cocido ×1 | Sí | Sí |
| `rec_pastel_de_choclo` | Pastel de Choclo en Greda | 10 | Horno | ing_choclo_pastelera ×2, ing_pino_carne ×1, ing_huevo_cocido ×1 | Sí | Sí |
| `rec_pebre` | Pebre Cuchareado | 1 | Cocina | ing_tomate_picado ×1, ing_cebolla_picada ×1, ing_aji_chileno ×1 | Sí | Sí |
| `rec_pescado_frito` | Pescado Frito con Papas Fritas | 7 | Freidora | ing_pescado_frito ×1, ing_papa_frita ×1, ing_salsa_tartara ×1, ing_tomate_picado ×1 | Sí | Sí |
| `rec_pizza` | Pizza Margarita | 1 | Horno | ing_dough ×1, ing_sauce ×1, ing_cheese ×2 | Sí | Sí |
| `rec_pollo_frito` | Pollo Frito Crujiente | 5 | Freidora | ing_pollo_frito ×1, ing_papa_frita ×1 | Sí | Sí |
| `rec_porotos_con_riendas` | Porotos con Riendas | 9 | Cocina | ing_porotos ×1, ing_fideos_ramen ×1, ing_zapallo ×1, ing_longaniza ×1 | Sí | Sí |
| `rec_porotos_granados` | Porotos Granados con Mazamorra | 8 | Cocina | ing_porotos ×2, ing_choclo_cocido ×1, ing_zapallo ×1, ing_cebolla_frita ×1 | Sí | Sí |
| `rec_prietas_con_papas` | Prietas con Papas Cocidas | 10 | Parrilla | ing_prieta ×2, ing_papa_cocida ×1 | Sí | Sí |
| `rec_pulmay` | Pulmay Costero | 15 | Cocina | ing_mariscos ×1, ing_pollo_cocido ×1, ing_longaniza ×1, ing_caldo ×1 | Sí | Sí |
| `rec_queque_chocolate` | Queque de Chocolate | 1 | Horno | ing_mezcla_chocolate ×1 | Sí | Sí |
| `rec_ramen` | Ramen Tradicional | 1 | Cocina | ing_cerdo_asado ×1, ing_huevo_cocido ×1, ing_fideos_ramen ×1, ing_caldo ×1 | Sí | Sí |
| `rec_roscas` | Roscas Dulces Tradicionales | 6 | Freidora | ing_flour_con_polvo ×1, ing_egg ×1, ing_leche ×1, ing_lemon ×1 | Sí | Sí |
| `rec_salmon_grill` | Salmón Grill con Papa Asada | 9 | Parrilla | ing_salmon_asado ×1, ing_papa_asada ×1, ing_lettuce ×1 | Sí | Sí |
| `rec_sopaipillas` | Sopaipillas Tradicionales | 2 | Freidora | ing_flour_con_polvo ×1, ing_zapallo_lavado ×1 | Sí | Sí |
| `rec_sopaipillas_pasadas` | Sopaipillas Pasadas | 3 | Cocina | ing_flour_con_polvo ×1, ing_zapallo_lavado ×1, ing_chancaca ×1 | Sí | Sí |
| `rec_steak` | Bife de Lomo Jugoso | 1 | Parrilla | ing_vacuno_asado ×2, ing_papa_asada ×1 | Sí | Sí |
| `rec_strawberry_cake` | Tarta de Frutillas Frescas | 1 | Horno | ing_dough ×1, ing_strawberry ×3, ing_cheese ×1, ing_leche ×1 | Sí | Sí |
| `rec_sushi` | Rolls de Salmón | 1 | Cocina | ing_salmon ×1, ing_arroz ×1, ing_nori ×1 | Sí | Sí |
| `rec_tacos` | Tacos con Carne y Queso | 1 | Parrilla | ing_tortilla ×1, ing_vacuno_asado ×1, ing_cheese ×1 | Sí | Sí |
| `rec_te` | Infusión de té | 1 | Hervidor | ing_agua_hervida ×1, ing_te_seco ×1 | Sí | Sí |
| `rec_tomatican` | Tomaticán de Campo | 8 | Cocina | ing_tomate_picado ×2, ing_choclo_cocido ×1, ing_vacuno_picado ×1, ing_cebolla_picada ×1 | Sí | Sí |
| `rec_tostadas` | Tostadas | 1 | Tostadora | ing_bread ×1 | Sí | Sí |
| `rec_waffle` | Waffles con Frutas | 1 | Cocina | ing_dough ×1, ing_strawberry ×1, ing_banana ×1, ing_leche ×1 | Sí | Sí |

## 2. Duplicados y variantes

Cinco grupos coinciden al comparar estación y lista de ingredientes con cantidades, sin importar el orden. Ocultar significa excluir de la oferta nueva en 1.0. Antes de hacerlo, comprobar pedidos, misiones y partidas que usen cada ID.

| Familia | Conservar en 1.0 | Ocultar en 1.0 | Motivo |
|---|---|---|---|
| Mote | `rec_mote_huesillos` | `rec_mote_con_huesillos` | Mismo nombre y nivel. RestaurantIdentityEvaluator reconoce el ID corto. |
| Pastel | `rec_pastel_choclo` y `rec_pastel_choclo_abuela` | `rec_pastel_de_choclo` | Los dos nombres en greda coinciden. Mantener la versión de la abuela como recompensa por fragmentos de RecipeDiscoveryWorldBootstrap, después del plato base. |
| Cazuela | `rec_cazuela_pollo` y `rec_cazuela_vacuno` | `rec_cazuela` | La genérica repite el vacuno y permite saltar las dos estrellas de pollo. Antes de ocultarla, reconocer el vacuno en RestaurantIdentityEvaluator, NotebookService y CustomRadioManager, que consultan el ID genérico. |
| Panes | `rec_pan_amasado` y `rec_dobladitas` | Ninguna | Reservar las dobladitas para la primera estrella de pan amasado y enseñar el plegado como diferencia. |
| Pino | `rec_empanada_pino` y `rec_empanada_secreta_elqui` | Ninguna | Mantener la secreta como descubrimiento por experimentación tras aprender la clásica. |

Conservar como variantes opcionales los completos con chucrut, el charquicán con huevo y las sopaipillas pasadas. Cambian los insumos. También conservar el pulmay y el curanto en olla por sus diferencias de caldo, proteína y papa.

## 3. Cocina internacional y oferta complementaria

| Recetas | Papel propuesto en 1.0 |
|---|---|
| `rec_ramen`, `rec_sushi` | Conservar para una semana de cocina japonesa. Mantener los fideos disponibles para `rec_porotos_con_riendas` fuera del evento. |
| `rec_tacos`, `rec_pizza` | Conservar como especiales rotativos de cocina invitada. |
| `rec_waffle`, `rec_strawberry_cake`, `rec_lemon_pie` | Conservar para una once de fin de semana. |
| `rec_apple_pie`, `rec_hotdog`, `rec_burger` | Ocultar para dar prioridad al kuchen de manzana, los completos y los sánguches locales. |
| `rec_fries`, `rec_steak`, `rec_pollo_frito`, `rec_salmon_grill` | Conservar como especiales de acompañamiento, fritura o parrilla. Son preparaciones genéricas. |
| `rec_kuchen_de_manzana` | Conservar en la repostería regional del sur. |

## 4. Curva propuesta de unlockLevel

La columna actual permite revisar cada traslado. Solo estas 22 recetas se incorporarían automáticamente por nivel. Las demás quedarían para encargos opcionales, maestría, descubrimientos y especiales según las decisiones anteriores. Los niveles sin cambios también se muestran.

| Nivel | Receta nueva | Nivel actual | Estación |
|---:|---|---:|---|
| 1 | Ensalada Chilena Fresca (`rec_ensalada_chilena`) | 1 | Cocina |
| 1 | Pan Amasado Calentito (`rec_pan_amasado`) | 1 | Horno |
| 1 | Completo Italiano (`rec_completo_italiano`) | 1 | Parrilla |
| 2 | Pebre Cuchareado (`rec_pebre`) | 1 | Cocina |
| 3 | Sopaipillas Tradicionales (`rec_sopaipillas`) | 2 | Freidora |
| 4 | Barros Luco (`rec_barros_luco`) | 4 | Parrilla |
| 5 | Mote con Huesillos Helado (`rec_mote_huesillos`) | 5 | Cocina |
| 6 | Empanada de Pino al Horno (`rec_empanada_pino`) | 6 | Horno |
| 7 | Carbonada Casera (`rec_carbonada`) | 6 | Cocina |
| 8 | Cazuela de Pollo de Campo (`rec_cazuela_pollo`) | 7 | Cocina |
| 9 | Porotos Granados con Mazamorra (`rec_porotos_granados`) | 8 | Cocina |
| 10 | Humitas Chilenas con Albahaca (`rec_humitas`) | 10 | Cocina |
| 11 | Anticuchos Parrilleros Criollos (`rec_anticuchos`) | 11 | Parrilla |
| 12 | Charquicán Campesino (`rec_charquican`) | 7 | Cocina |
| 13 | Caldillo de Congrio (`rec_caldillo_de_congrio`) | 13 | Cocina |
| 14 | Machas a la Parmesana (`rec_machas_a_la_parmesana`) | 14 | Horno |
| 15 | Curanto en Olla (Pulmay) (`rec_curanto_en_olla`) | 15 | Cocina |
| 16 | Pastel de Choclo en Greda (`rec_pastel_choclo`) | 10 | Horno |
| 17 | Chupe de Jaiba Gratinado (`rec_chupe_de_jaiba`) | 15 | Horno |
| 18 | Asado Criollo a la Parrilla (`rec_asado_parrillero`) | 8 | Parrilla |
| 19 | Paila Marina Tradicional (`rec_paila_marina`) | 14 | Cocina |
| 20 | Costillar de Cerdo al Horno (`rec_costillar_de_cerdo`) | 11 | Horno |

La apertura combina cocina, horno y parrilla. Garantizar esas estaciones al inicio y ofrecer tomate y cebolla picados, palta molida, vienesa cocida y los demás insumos iniciales en despensa o mediante preparaciones accesibles. Habilitar la freidora como máximo en el nivel 3. Verificar en una partida nueva que se puedan servir los tres platos antes de ganar experiencia.

Mantener las preparaciones fuera del cupo de platos. Preservar la cadena de papaya desde el nivel 4 para el dulce del 5, la de churrasca desde el 6 para el queso de cabra del 7 y el guiso de cabrito del 10 para el plato del 11. Mantener las dos estrellas de pino para camarón queso. En una futura implementación, probar los pedidos y las pistas con los nuevos niveles antes de activar la curva.


## 5. Recetas rotas

No se detectaron referencias faltantes en los 119 archivos.

| Fallo buscado | Platos afectados | Preparaciones afectadas |
|---|---|---|
| Estación ausente, inválida o sin tipo correspondiente en Resources/Stations | Ninguno | Ninguna |
| Insumo ausente en Resources/Ingredients | Ninguno | Ninguna |
| Icono, sprite de cocción o sprite final ausente | Ninguno | Ninguna |

Los 357 campos `icon`, `cookingPhaseSprite` y `finishedDishSprite` apuntan a 136 GUID distintos con archivo y metadatos de sprite individual. Las 37 salidas `outputIngredient` también se resolvieron. La revisión estática no comprueba el renderizado, el acceso a estaciones ni el abastecimiento en una partida.

## Anexo. Preparaciones actuales

| ID | Nombre | unlockLevel | Estación | Ingredientes | Todos | Icono |
|---|---|---:|---|---|:---:|:---:|
| `prep_almibar_papaya` | Cocer papaya en almíbar | 4 | Cocina | ing_papaya_cortada ×1, ing_azucar ×1, ing_agua_potable ×1 | Sí | Sí |
| `prep_amasar_churrasca` | Amasar churrasca | 6 | MesaPreparacion | ing_flour ×1, ing_agua_potable ×1, ing_sal_mar ×1 | Sí | Sí |
| `prep_asar_ing_carne_cerdo` | Asar Costillar de Cerdo Asado | 1 | Parrilla | ing_carne_cerdo ×1 | Sí | Sí |
| `prep_asar_ing_carne_pollo` | Asar Presa de Pollo Asada / Dorada | 1 | Parrilla | ing_carne_pollo ×1 | Sí | Sí |
| `prep_asar_ing_carne_vacuno` | Asar Bife de Vacuno Asado | 1 | Parrilla | ing_carne_vacuno ×1 | Sí | Sí |
| `prep_asar_ing_cebolla` | Preparar Cebolla Asada Caramelizada | 1 | Parrilla | ing_cebolla ×1 | Sí | Sí |
| `prep_asar_ing_choclo` | Preparar Choclo Asado a las Brasas | 1 | Parrilla | ing_choclo ×1 | Sí | Sí |
| `prep_asar_ing_choclo_lavado` | Preparar Choclo Asado a las Brasas | 1 | Parrilla | ing_choclo_lavado ×1 | Sí | Sí |
| `prep_asar_ing_meat` | Preparar Bife de Vacuno Asado | 1 | Parrilla | ing_meat ×1 | Sí | Sí |
| `prep_asar_ing_potato` | Preparar Papa Asada a las Brasas | 1 | Parrilla | ing_potato ×1 | Sí | Sí |
| `prep_asar_ing_salmon` | Preparar Salmón a la Plancha Grill | 1 | Parrilla | ing_salmon ×1 | Sí | Sí |
| `prep_asar_ing_vienesa` | Preparar Vienesa Asada a la Parrilla | 1 | Parrilla | ing_vienesa ×1 | Sí | Sí |
| `prep_cocer_ing_carne_cerdo` | Preparar Pulpa de Cerdo Cocida | 1 | Cocina | ing_carne_cerdo ×1 | Sí | Sí |
| `prep_cocer_ing_carne_pollo` | Preparar Presa de Pollo Cocida en Caldo | 1 | Cocina | ing_carne_pollo ×1 | Sí | Sí |
| `prep_cocer_ing_carne_vacuno` | Preparar Vacuno Cocido de Olla | 1 | Cocina | ing_carne_vacuno ×1 | Sí | Sí |
| `prep_cocer_ing_choclo` | Preparar Choclo Cocido Tierno | 1 | Cocina | ing_choclo ×1 | Sí | Sí |
| `prep_cocer_ing_choclo_lavado` | Preparar Choclo Cocido Tierno | 1 | Cocina | ing_choclo_lavado ×1 | Sí | Sí |
| `prep_cocer_ing_egg` | Preparar Huevo Duro Cocido | 1 | Cocina | ing_egg ×1 | Sí | Sí |
| `prep_cocer_ing_meat` | Preparar Vacuno Cocido de Olla | 1 | Cocina | ing_meat ×1 | Sí | Sí |
| `prep_cocer_ing_potato` | Preparar Papa Cocida de Olla | 1 | Cocina | ing_potato ×1 | Sí | Sí |
| `prep_cocer_ing_salmon` | Preparar Salmón Cocido al Vapor | 1 | Cocina | ing_salmon ×1 | Sí | Sí |
| `prep_cocer_ing_vienesa` | Preparar Vienesa Cocida en Agua | 1 | Cocina | ing_vienesa ×1 | Sí | Sí |
| `prep_cortar_papaya` | Cortar papaya en cubos | 4 | MesaPreparacion | ing_papaya_partida ×1 | Sí | Sí |
| `prep_dorar_churrasca` | Dorar churrasca | 6 | Parrilla | ing_masa_churrasca ×1 | Sí | Sí |
| `prep_elaborar_craft_caldo` | Caldo Concentrado de Campo | 1 | Cocina | ing_meat ×1, ing_cebolla ×1 | Sí | Sí |
| `prep_elaborar_craft_pino` | Pino Tradicional Chileno | 1 | Cocina | ing_meat ×1, ing_cebolla_picada ×1 | Sí | Sí |
| `prep_freir_ing_carne_cerdo` | Preparar Chicharrón de Cerdo Frito | 1 | Freidora | ing_carne_cerdo ×1 | Sí | Sí |
| `prep_freir_ing_carne_pollo` | Preparar Pollo Frito Crujiente | 1 | Freidora | ing_carne_pollo ×1 | Sí | Sí |
| `prep_freir_ing_carne_vacuno` | Preparar Tiras de Vacuno Salteadas / Fritas | 1 | Freidora | ing_carne_vacuno ×1 | Sí | Sí |
| `prep_freir_ing_cebolla` | Preparar Sofrito de Cebolla Frita | 1 | Freidora | ing_cebolla ×1 | Sí | Sí |
| `prep_freir_ing_egg` | Preparar Huevo Frito a la Sartén | 1 | Freidora | ing_egg ×1 | Sí | Sí |
| `prep_freir_ing_meat` | Preparar Tiras de Vacuno Salteadas / Fritas | 1 | Freidora | ing_meat ×1 | Sí | Sí |
| `prep_freir_ing_potato` | Preparar Papas Fritas Crujientes | 1 | Freidora | ing_potato ×1 | Sí | Sí |
| `prep_freir_ing_salmon` | Preparar Pescado Frito Crocante | 1 | Freidora | ing_salmon ×1 | Sí | Sí |
| `prep_freir_ing_vienesa` | Preparar Vienesa Frita Dorada | 1 | Freidora | ing_vienesa ×1 | Sí | Sí |
| `prep_guisar_cabrito` | Guisar cabrito | 10 | Cocina | ing_cabrito_crudo ×1, ing_cebolla_picada ×1, ing_caldo ×1 | Sí | Sí |
| `prep_partir_papaya` | Partir papaya | 4 | MesaPreparacion | ing_papaya_entera ×1 | Sí | Sí |
