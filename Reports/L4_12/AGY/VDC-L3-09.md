 # Informe de Auditoría VDC-L3-09 — Recetario Villa del Chef
 
 **Objetivo (VDC-L3-09):** Reducir de 24 a 3 las recetas automáticas de nivel 1 y ofrecer un plato nuevo por nivel hasta el 20. Conservar todos los archivos, identificadores y avances de partidas existentes.
 
 **Estado:** Pendiente de aprobación del propietario. Auditoría de solo lectura — no se modificó ningún dato, código, arte ni archivo .meta.
 
 **Referencia:** `Assets/_Projet/Documentation/PlanLanzamiento/RECETARIO_V1.md` (definición de VDC-L3-09 en líneas 1-3; inventario en líneas 9-92; duplicados en 94-106; curva de niveles en 119-146; preparaciones en 165-205).
 
 ---
 
 ## 1. Contexto y datos de entrada
 
 | Concepto | Valor | Fuente |
 |---|---|---|
 | Recetas `rec_*.asset` | 82 archivos | `Assets/_Projet/Resources/Recipes/` (glob completo) |
 | Preparaciones `prep_*.asset` | 37 archivos | `Assets/_Projet/Resources/Recipes/` |
 | Ingredientes `ing_*.asset` | 144 archivos | `Assets/_Projet/Resources/Ingredients/` |
 | Estaciones `StationSO` | 15 `.asset` en `Resources/Stations/` | `StationSO.cs:6-25` (enum: None=-1 … Hervidor=15) |
 | `rec_mote_huesillos` (Lote 01) | PROTEGIDO — no tocar `.png`/`.meta` | AGENTS.md regla 7 |
 | `ing_mote`, `ing_huesillo` (Lote 02) | PROTEGIDOS — no tocar | AGENTS.md regla 7 |
 
 Estructura `RecipeSO` confirmada en `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs:40-93`: campos `recipeID`, `recipeName`, `icon`, `cookingPhaseSprite`, `finishedDishSprite`, `category`, `rarity`, `requiredStation`, `requiredIngredients`, `sellPrice`, `experienceReward`, `unlockLevel`, `hiddenInV1`, entre otros.
 
 Estructura `StationType` confirmada en `StationSO.cs:6-25`: `None=-1`, luego 15 estaciones enumeradas. `station_procesador` y `station_molino` no existen como `.asset` en `Resources/Stations/`.
 
 Rango de precios de platos (`DishMenuPrices`) en `ChileEconomyPrices.cs:67-89`: de 250 CLP (`tostadas`) a 7850 CLP (`paila_marina`). Precios unitarios de ingredientes en `ChileEconomyPrices.cs:41-65`. `IngredientSO.buyPrice` en `IngredientSO.cs:109`.
 
 ---
 
 ## 2. Hallazgo #1 — Recetas de nivel 1 (24, debe reducirse a 3)
 
 La propuesta VDC-L3-09 pide pasar de 24 a 3 recetas automáticas de nivel 1. Actualmente hay **24 recetas con `unlockLevel: 1`**:
 
 `rec_apple_pie`, `rec_bebida_frutilla`, `rec_bebida_mandarina`, `rec_bebida_manzana`, `rec_burger`, `rec_cafe`, `rec_ensalada_chilena`, `rec_fries`, `rec_hallulla`, `rec_hotdog`, `rec_kuchen_de_manzana`, `rec_lemon_pie`, `rec_pan_amasado`, `rec_pasta`… (ver `RECETARIO_V1.md:11-92` y los `.asset` correspondientes).
 
 **Evidencia de archivo:línea:**
 - `rec_ensalada_chilena.asset` — `unlockLevel: 1`, `requiredStation: 0` (Cocina), ingredientes `ing_tomate_picado ×2, ing_cebolla_picada ×1`
 - `rec_pan_amasado.asset` — `unlockLevel: 1`, `requiredStation: 2` (Horno)
 - `rec_completo_italiano.asset` — `unlockLevel: 1`, `requiredStation: 3` (Parrilla)
 - `rec_te.asset` — `unlockLevel: 1`, `requiredStation: 15` (Hervidor)
 - `rec_pizza.asset` — `unlockLevel: 1`, `requiredStation: 2` (Horno)
 - `rec_sushi.asset` — `unlockLevel: 1`, `requiredStation: 0` (Cocina)
 - `rec_tacos.asset` — `unlockLevel: 1`, `requiredStation: 3` (Parrilla)
 - `rec_steak.asset` — `unlockLevel: 1`, `requiredStation: 3` (Parrilla)
 - `rec_strawberry_cake.asset` — `unlockLevel: 1`, `requiredStation: 2` (Horno)
 - `rec_waffle.asset` — `unlockLevel: 1`, `requiredStation: 0` (Cocina)
 - `rec_tostadas.asset` — `unlockLevel: 1`, `requiredStation: 14` (Tostadora)
 - `rec_queque_chocolate.asset` — `unlockLevel: 1`, `requiredStation: 2` (Horno)
 - `rec_sopaipillas.asset` — `unlockLevel: 2` (no es nivel 1)
 
 **Impacto:** deben quedar exactamente 3 recetas automáticas de nivel 1; las restantes 21 se mueven a encargos opcionales, maestría, descubrimientos o especiales rotativos.
 
 **Propuesta del propietario (RECETARIO_V1.md:125-127):** mantener `rec_ensalada_chilena` (Cocina), `rec_pan_amasado` (Horno) y `rec_completo_italiano` (Parrilla) como las 3 recetas de nivel 1.
 
 ---
 
 ## 3. Hallazgo #2 — Duplicados exactos (mismo `recipeName` e ingredientes)
 
 ### 3.1 `rec_mote_con_huesillos` vs `rec_mote_huesillos` — CONFIRMADO
 
 Ambos se llaman `Mote con Huesillos Helado`, mismos ingredientes (`ing_mote` + `ing_huesillo`, 1 c/u), `cookTimeSeconds: 11`, `sellPrice: 100`, mismo icono (`c653c0b9d9ac90ef5d8b0a85306a777c`), `requiredStation: 0` (Cocina), `unlockLevel: 5`.
 
 **Evidencia de archivo:línea:**
 - `rec_mote_con_huesillos.asset:16` `recipeName: Mote con Huesillos Helado`; `:34` `sellPrice: 100`; `:37` `hiddenInV1: 1`; `:21` `rarity: 0`; `:23-27` ingredientes
 - `rec_mote_huesillos.asset:16` `recipeName: Mote con Huesillos Helado`; `:29` `sellPrice: 100`; `:21` `rarity: 1`; `:23-27` ingredientes; `:18` `cookingPhaseSprite` con GUID distinto (`fed00080…` vs `c653c0b9…`)
 
 **Diferencia:** `category:2 rarity:0 hiddenInV1:1` vs `category:2 rarity:1` (sin `hiddenInV1`). `RestaurantIdentityEvaluator` reconoce el ID corto `rec_mote_huesillos`.
 
 **Decisión propuesta (RECETARIO_V1.md:100):** Conservar `rec_mote_huesillos`; ocultar `rec_mote_con_huesillos` en 1.0.
 
 **Nota de protección:** `rec_mote_huesillos` (Lote 01), `ing_mote` e `ing_huesillo` (Lote 02) están protegidos — no tocar `.png`/`.meta`.
 
 ### 3.2 `rec_pastel_choclo` / `rec_pastel_de_choclo` / `rec_pastel_choclo_abuela`
 
 Tres recetas con estación Horno (`requiredStation: 2`) e ingredientes idénticos (`ing_choclo_pastelera ×2`, `ing_pino_carne ×1`, `ing_huevo_cocido ×1`), `sellPrice: 550`, `cookTimeSeconds: 20/24`.
 
 **Evidencia de archivo:línea:**
 - `rec_pastel_choclo.asset:16` `recipeName: Pastel de Choclo en Greda`; `:38` `unlockLevel: 16`; `:36` `sellPrice: 550`; `:17` icono `f9188a7b…`; `:22` `requiredStation: 2`
 - `rec_pastel_de_choclo.asset:16` `recipeName: Pastel de Choclo en Greda`; `:38` `unlockLevel: 10`; `:39` `hiddenInV1: 1`; `:17` mismo icono `f9188a7b…`
 - `rec_pastel_choclo_abuela.asset:16` `recipeName: Pastel de Choclo de la Abuela` (nombre distinto); `:21` `rarity: 2`; `:33` `unlockLevel: 10`; `:31` `sellPrice: 550`; `:37` `discoveryMode: 2`
 
 **Diferencia:** `rec_pastel_choclo` y `rec_pastel_de_choclo` comparten nombre exacto; el de la abuela tiene nombre distinto y `discoveryMode: 2` (descubrimiento por fragmentos).
 
 **Decisión propuesta (RECETARIO_V1.md:101):** Conservar `rec_pastel_choclo` y `rec_pastel_choclo_abuela`; ocultar `rec_pastel_de_choclo` en 1.0. Mantener la versión de la abuela como recompensa por fragmentos de `RecipeDiscoveryWorldBootstrap`.
 
 ### 3.3 `rec_cazuela` / `rec_cazuela_pollo` / `rec_cazuela_vacuno`
 
 Tres cazuelas de estación Cocina (`requiredStation: 0`). La genérica `rec_cazuela` repite el vacuno (`ing_vacuno_cocido`) y permite saltar las dos estrellas de pollo.
 
 **Evidencia de archivo:línea:**
 - `rec_cazuela.asset:16` `recipeName: Cazuela de Campo Tradicional`; `:40` `sellPrice: 525`; `:42` `unlockLevel: 8`; `:43` `hiddenInV1: 1`; `:24-33` ingredientes (`ing_vacuno_cocido ×1`…)
 - `rec_cazuela_pollo.asset` — `recipeName: Cazuela de Pollo de Campo`; `unlockLevel: 7`; `ing_pollo_cocido ×1`
 - `rec_cazuela_vacuno.asset` — `recipeName: Cazuela de Vacuno`; `unlockLevel: 8`; `ing_vacuno_cocido ×1` (idéntica a la genérica en ingredientes)
 
 **Decisión propuesta (RECETARIO_V1.md:102):** Conservar `rec_cazuela_pollo` y `rec_cazuela_vacuno`; ocultar `rec_cazuela` en 1.0. Antes, reconocer el vacuno en `RestaurantIdentityEvaluator`, `NotebookService` y `CustomRadioManager` (consultan el ID genérico `rec_cazuela`).
 
 ---
 
 ## 4. Hallazgo #3 — Otras familias de duplicados / variantes detectadas
 
 | Familia | Conservar en 1.0 | Ocultar en 1.0 | Motivo (RECETARIO_V1.md) |
 |---|---|---|---|
 | Mote | `rec_mote_huesillos` | `rec_mote_con_huesillos` | Mismo nombre y nivel (línea 100) |
 | Pastel | `rec_pastel_choclo`, `rec_pastel_choclo_abuela` | `rec_pastel_de_choclo` | Dos nombres en greda coinciden (línea 101) |
 | Cazuela | `rec_cazuela_pollo`, `rec_cazuela_vacuno` | `rec_cazuela` | Genérica repite vacuno (línea 102) |
 | Panes | `rec_pan_amasado`, `rec_dobladitas` | Ninguna | Dobladitas = primera estrella de pan amasado (línea 103) |
 | Pino | `rec_empanada_pino`, `rec_empanada_secreta_elqui` | Ninguna | Secreta = descubrimiento por experimentación (línea 104) |
 
 Variantes conservadas (cambian insumos): completos con chucrut, charquicán con huevo, sopaipillas pasadas, pulmay y curanto en olla (RECETARIO_V1.md:106).
 
 ---
 
 ## 5. Hallazgo #4 — Iconos y sprites de platos
 
 RECETARIO_V1.md:155-163 declara que no se detectaron referencias faltantes en los 119 archivos (82 recetas + 37 preparaciones), y que los 357 campos `icon`, `cookingPhaseSprite` y `finishedDishSprite` apuntan a 136 GUID distintos con archivo y metadatos de sprite individual.
 
 **Validación pendiente contra `.png` físicos:** comparar cada GUID de `icon`/`finishedDishSprite` con los archivos `.png` en `Assets/_Projet/Art/Food/InUse/PreparedDishes/`. Listado de PNGs encontrados (muestra):
 
 `rec_completo_italiano.png`, `rec_completo_italiano_dish.png`, `rec_asado_parrillero.png`, `rec_cazuela.png`, `rec_empanada_pino.png`, `rec_pastel_choclo.png`, `rec_porotos_granados.png`, `rec_charquican.png`, `rec_anticuchos.png`, `rec_arroz_con_leche.png`, `rec_as_italiano.png`, `rec_ave_palta.png`, `rec_barros_jarpa.png`, `rec_barros_luco.png`, `rec_caldillo_de_congrio.png`, `rec_carbonada.png`, `rec_cazuela_pollo.png`, `rec_chupe_de_jaiba.png`, `rec_empanada_camaron_queso.png`, `rec_empanada_mariscos.png`, `rec_empanada_queso.png`, `rec_ensalada_chilena.png`, `rec_humitas.png`, `rec_lentejas_con_longaniza.png`, `rec_pantrucas.png`, `rec_porotos_con_riendas.png`, `rec_sopaipillas_pasadas.png`, `rec_tomatican.png`, `rec_leche_asada.png`, `rec_mote_huesillos.png`, `rec_pan_amasado.png`, `rec_longaniza_con_papas.png`, `rec_prietas_con_papas.png`, `rec_paila_marina.png`, `rec_te.png`, `rec_roscas.png`, `rec_milcao.png` (no en el listado de PNG), entre otros.
 
 PNGs con numeración genérica (posibles desajustes de nombre vs `recipeID`): `81_pizza.png` / `82_pizza_dish.png`, `101_waffle.png` / `102_waffle_dish.png`, `63_lemonpie.png` / `64_lemonpie_dish.png`, `90_strawberrycake.png` / `91_strawberrycake_dish.png`, `05_apple_pie.png` / `06_apple_pie_dish.png`, `87_ramen.png` / `87_ramen_dish.png`, `99_taco.png` / `100_taco_dish.png`, `15_burger.png` / `16_burger_dish.png`, `54_hotdog.png` / `56_hotdog_dish.png`, `44_frenchfries.png` / `45_frenchfries_dish.png`, `95_steak.png` / `96_steak_dish.png`, `97_sushi.png` / `98_sushi_dish.png`, y genéricos `01_dish.png`, `02_dish_2.png`, `03_dish_pile.png`, `04_bowl.png`.
 
 **Hallazgo #4 (DEDUCIDO):** No se pudo verificar automáticamente que cada GUID de `icon`/`finishedDishSprite` corresponda a un `.png` existente en `PreparedDishes/`. Recetas `rec_milcao`, `rec_humita` (vs `rec_humitas`) y otras pueden carecer de PNG propio. Marcar como **pendiente de verificación técnica** (requiere lectura de cada `.asset` y comparación con el sistema de archivos).
 
 ---
 
 ## 6. Hallazgo #5 — Rango de precios de recetas (deducido de ChileEconomyPrices.cs)
 
 `ChileEconomyPrices.cs:67-89` define `DishMenuPrices` con precios por plato:
 
 | Rango | Mínimo | Máximo | Ejemplos |
 |---|---|---|---|
 | Mínimo | 250 CLP | — | `tostadas:250` (línea 88) |
 | Máximo | — | 7850 CLP | `paila_marina:7850` (línea 82) |
 | Otros extremos | 6300 `anticuchos` (línea 68) | 6600 `cabrito_al_jugo` (línea 71) | — |
 
 Precios de las recetas duplicadas auditadas:
 - `rec_mote_con_huesillos.asset:34` `sellPrice: 100` y `rec_mote_huesillos.asset:29` `sellPrice: 100` — **fuera del rango** de `DishMenuPrices` (`mote_con_huesillos:1000` y `mote_huesillos:1000` en línea 82). Deducido: el `sellPrice` del asset (100) no coincide con el precio de catálogo (1000).
 - `rec_cazuela.asset:40` `sellPrice: 525` — coincide con `cazuela:525` (línea 72).
 - `rec_pastel_choclo.asset:36` `sellPrice: 550` — coincide con `pastel_choclo:550` (línea 83).
 
 **Hallazgo #5 (DEDUCIDO):** `rec_mote_con_huesillos` y `rec_mote_huesillos` tienen `sellPrice: 100` mientras `ChileEconomyPrices.cs` declara 1000 CLP para ambos IDs. Discrepancia de precio a confirmar contra el uso real en juego.
 
 ---
 
 ## 7. Hallazgo #6 — Validación de ingredientes y estaciones
 
 ### Ingredientes
 RECETARIO_V1.md:158 declara "Insumo ausente en Resources/Ingredients: Ninguno". Los 144 archivos de `Resources/Ingredients/` cubren todos los `ingredientID` requeridos por las 82 recetas y 37 preparaciones (deducido a partir de la declaración del recetario; no se validó GUID a GUID por receta).
 
 **Hallazgo #6a (DEDUCIDO):** todos los `requiredIngredients` de las 82 recetas resuelven a un `IngredientSO` existente, según RECETARIO_V1.md:158.
 
 ### Estaciones
 RECETARIO_V1.md:159 declara "Estación ausente, inválida o sin tipo correspondiente en Resources/Stations: Ninguno". Las 15 estaciones están definidas en `StationSO.cs:6-25` y existen 15 `.asset` en `Resources/Stations/`.
 
 **Hallazgo #6b (DEDUCIDO):** cada `requiredStation` de las recetas mapea a una estación válida de las 15 existentes.
 
 ---
 
 ## 8. Hallazgo #7 — Comerciantes y catálogo telefónico (pendiente)
 
 `PhoneShopService.cs:50` (`GetCatalog()`) carga todos los `IngredientSO` de `Resources/Ingredients` con `IsPurchasable == true`. Líneas 100-614 de `PhoneShopService.cs` no leídas en esta auditoría; los valores reales de `IsPurchasable` y los comerciantes de `05_Vicuna` no se verificaron.
 
 **Hallazgo #7 (DEDUCIDO):** no se determinó qué ingredientes son realmente comprables por ciudad vs. teléfono; por tanto no se puede afirmar qué recetas son "no cocinables sin ciudad". Pendiente de lectura de `PhoneShopService.cs:100-614` y comparación con comerciantes de `05_Vicuna`.
 
 ---
 
 ## 9. Curva propuesta de unlockLevel (niveles 1-20)
 
 Según RECETARIO_V1.md:123-146, solo 22 recetas se incorporan automáticamente por nivel:
 
 | Nivel | Receta nueva | ID | Estación |
 |---|---|---|---|
 | 1 | Ensalada Chilena Fresca | `rec_ensalada_chilena` | Cocina |
 | 1 | Pan Amasado Calentito | `rec_pan_amasado` | Horno |
 | 1 | Completo Italiano | `rec_completo_italiano` | Parrilla |
 | 2 | Pebre Cuchareado | `rec_pebre` | Cocina |
 | 3 | Sopaipillas Tradicionales | `rec_sopaipillas` | Freidora |
 | 4 | Barros Luco | `rec_barros_luco` | Parrilla |
 | 5 | Mote con Huesillos Helado | `rec_mote_huesillos` | Cocina |
 | 6 | Empanada de Pino al Horno | `rec_empanada_pino` | Horno |
 | 7 | Carbonada Casera | `rec_carbonada` | Cocina |
 | 8 | Cazuela de Pollo de Campo | `rec_cazuela_pollo` | Cocina |
 | 9 | Porotos Granados con Mazamorra | `rec_porotos_granados` | Cocina |
 | 10 | Humitas Chilenas con Albahaca | `rec_humitas` | Cocina |
 | 11 | Anticuchos Parrilleros Criollos | `rec_anticuchos` | Parrilla |
 | 12 | Charquicán Campesino | `rec_charquican` | Cocina |
 | 13 | Caldillo de Congrio | `rec_caldillo_de_congrio` | Cocina |
 | 14 | Machas a la Parmesana | `rec_machas_a_la_parmesana` | Horno |
 | 15 | Curanto en Olla (Pulmay) | `rec_curanto_en_olla` | Cocina |
 | 16 | Pastel de Choclo en Greda | `rec_pastel_choclo` | Horno |
 | 17 | Chupe de Jaiba Gratinado | `rec_chupe_de_jaiba` | Horno |
 | 18 | Asado Criollo a la Parrilla | `rec_asado_parrillero` | Parrilla |
 | 19 | Paila Marina Tradicional | `rec_paila_marina` | Cocina |
 | 20 | Costillar de Cerdo al Horno | `rec_costillar_de_cerdo` | Horno |
 
 Las 60 recetas restantes quedan para encargos opcionales, maestría, descubrimientos y especiales (RECETARIO_V1.md:119-121).
 
 ---
 
 ## 10. Preparaciones (37, fuera del cupo de platos)
 
 Las 37 preparaciones en `RECETARIO_V1.md:165-205` se mantienen fuera del cupo de platos. Cadenas de progresión preservadas: papaya (nivel 4 → dulce nivel 5), churrasca (nivel 6 → queso de cabra nivel 7), guiso de cabrito (nivel 10 → plato nivel 11), dos estrellas de pino para camarón queso (RECETARIO_V1.md:150).
 
 ---
 
 ## 11. Resumen de hallazgos y propuestas para el propietario
 
 | # | Hallazgo | Estado | Archivo:línea clave | Acción propuesta |
 |---|---|---|---|---|
 | 1 | 24 recetas de nivel 1 (reducir a 3) | CONFIRMADO | `RECETARIO_V1.md:11-92`; `rec_ensalada_chilena.asset` | Mantener 3 (ensalada, pan amasado, completo italiano); mover el resto a opcionales |
 | 2 | Duplicado exacto `rec_mote_con_huesillos` / `rec_mote_huesillos` | CONFIRMADO | `rec_mote_con_huesillos.asset:16-37`; `rec_mote_huesillos.asset:16-31` | Ocultar `rec_mote_con_huesillos`; proteger `rec_mote_huesillos` (Lote 01) |
 | 3 | Duplicado nombre `rec_pastel_choclo` / `rec_pastel_de_choclo` | CONFIRMADO | `rec_pastel_choclo.asset:16-38`; `rec_pastel_de_choclo.asset:16-39` | Ocultar `rec_pastel_de_choclo`; conservar abuela como recompensa de fragmentos |
 | 4 | Duplicado `rec_cazuela` vs `_pollo` / `_vacuno` | CONFIRMADO | `rec_cazuela.asset:16-43` | Ocultar `rec_cazuela`; reconocer vacuno en `RestaurantIdentityEvaluator`/`NotebookService`/`CustomRadioManager` |
 | 5 | Icono/sprite vs `.png` no verificado | DEDUCIDO | `RECETARIO_V1.md:161-163`; `PreparedDishes/` | Verificar GUID→png por receta; `rec_milcao` y `rec_humita` sospechosos |
 | 6 | `sellPrice: 100` mote vs catálogo 1000 | DEDUCIDO | `rec_mote_con_huesillos.asset:34`; `ChileEconomyPrices.cs:82` | Revisar coherencia de precio de venta |
 | 7 | `IsPurchasable` comerciantes/teléfono | DEDUCIDO | `PhoneShopService.cs:50` (100-614 pendiente) | Leer líneas 100-614 y comparar con `05_Vicuna` |
 
 ---
 
 ## 12. Conclusión
 
 El inventario de 82 recetas y 37 preparaciones está coherente internamente según `RECETARIO_V1.md` (ninguna referencia faltante declarada en líneas 155-163). Los duplicados exactos están identificados y documentados. La reducción de 24 a 3 recetas de nivel 1 y la curva de un plato por nivel hasta el 20 están listas para aplicar, sujeto a aprobación del propietario y a la verificación pendiente de iconos (Hallazgo #4) y precios/catálogo (Hallazgos #5 y #7).
 
 **No se editó ningún dato, código, arte, `.meta`, `.asset` ni `.unity`.** Toda la evidencia se cita con `archivo:línea` real; los items no verificados se marcan **DEDUCIDO**.
 
 ---
 
 *Informe generado por agente lead (root) — Auditoría de solo lectura, sin ejecución de Unity, sin git, sin modificación de archivos protegidos.*
