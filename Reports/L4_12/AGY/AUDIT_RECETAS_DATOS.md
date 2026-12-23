# Auditoría de datos de recetas e ingredientes (niveles 1–5)

**Alcance:** lanzamiento "solo restaurante (`02_Restaurant`) + intro (`03_Prologue`), Android y PC".
**Tipo:** auditoría de **solo lectura** sobre assets y código (sin ejecutar Unity, sin modificar assets/código/escenas/QuestSO y sin operaciones Git de escritura).
**Fecha:** 2026-12-22.
**Universo revisado:** 43 `RecipeSO` `rec_*` de nivel 1–5 (4 con `hiddenInV1: 1`), 34 `prep_*` de nivel 1–5, `CraftingRecipes`, `Ingredients`, `Furniture`, y la lógica de `RecipeManager`, `PhoneShopService`, `PhoneUIController.RecipeBook`, `PreservationManager`, `ProductionContracts` y `KitchenLayoutPlan`.

**Resultado:** **7 hallazgos verificados** (1 alto, 4 medios, 2 bajos). No hay ingredientes con GUID roto ni recetas con estación inexistente; los problemas reales son compuertas de electrodomésticos, una cadena de papa rota en el alcance solo-restaurante, iconos/descripciones provisionales visibles al jugador y pulido de textos.

| ID | Severidad | Hallazgo | Evidencia principal |
|---|---|---|---|
| H-01 | Alta | 6 recetas de nivel 1 dependen de 4 electrodomésticos ausentes de la cocina inicial | `rec_cafe.asset:26,42`, `KitchenLayoutPlan.cs:46-72,81-88` |
| H-02 | Media | `rec_te` exige `ing_agua_hervida` no comprable, fabricada en el mismo Hervidor ausente | `rec_te.asset:26-30`, `ing_agua_hervida.asset:50-51`, `craft_hervir_agua.asset:23,37` |
| H-03 | Media | La papa comprada por teléfono nunca vuelve a ser `ing_potato` (ciclo congelada ↔ lavada) | `PhoneShopService.cs:36-40,221-222`, `ing_papa_congelada.asset:28`, `PreservationManager.cs:686` |
| H-04 | Media | 13 recetas de nivel 1–5 reutilizan iconos de otro producto o de etapa cruda | `rec_cafe.asset:21-23`, `rec_queque_chocolate.asset:21-23`, `rec_tostadas.asset:21-23` |
| H-05 | Media | Descripciones de QA/desarrollo visibles en el recetario del teléfono | `rec_cafe.asset:43-44`, `rec_bebida_frutilla.asset:41-42`, `PhoneUIController.RecipeBook.cs:283` |
| H-06 | Baja | `rec_chacarero`: la descripción no coincide con los ingredientes reales | `rec_chacarero.asset:28,30,32,41`, `ing_porotos.asset:16` |
| H-07 | Baja | Pulido de nombres internos, capitalización y descripciones que solo repiten el nombre | `ing_cafe_molido.asset:17`, `rec_fries.asset:35`, `rec_dulce_papaya_elqui.asset:16,44` |

> Convención: `archivo:línea` cita el dato exacto que sustenta cada afirmación. Los niveles citados son los serializados en los assets.

---

## H-01 — 6 recetas de nivel 1 requieren electrodomésticos que no existen en la cocina inicial

**Severidad:** Alta (bloqueo de contenido de nivel 1; no hay pérdida de datos).
**Evidencia:**
- `Assets/_Projet/Resources/Recipes/rec_cafe.asset:26,42` → `requiredStation: 4` (Cafetera), `unlockLevel: 1`.
- `Assets/_Projet/Resources/Recipes/rec_te.asset:26,42` → `requiredStation: 15` (Hervidor), `unlockLevel: 1`.
- `Assets/_Projet/Resources/Recipes/rec_tostadas.asset:26,40` → `requiredStation: 14` (Tostadora), `unlockLevel: 1`.
- `Assets/_Projet/Resources/Recipes/rec_bebida_frutilla.asset:26,40`, `rec_bebida_manzana.asset:26,38` y `rec_bebida_mandarina.asset:26,38` → `requiredStation: 13` (Juguera), `unlockLevel: 1`.
- `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:46-72` y `:81-88`: ninguno de esos 4 aparatos figura en los slots de la cocina 16×6 ni en `StarterFurnitureIDs`.
- `Assets/_Projet/Resources/Furniture/station_cafetera.asset:43`, `station_juguera.asset:43`, `station_tostadora.asset:43`, `station_hervidor.asset:43`: costos 11.710 + 5.140 + 2.930 + 2.280 = **22.060 monedas**; los cuatro tienen `requiresWorkSurface: 1` (`:24` de cada archivo).
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:319-327` y `:334-355`: `IsRecipeOrderable` exige `HasAvailableStationFor`, que solo acepta una estación equivalente (o Horno Industrial para Horno, `Assets/_Projet/Scripts/Cooking/ProductionContracts.cs:12-13`); estos 4 tipos son de craft (`ProductionContracts.cs:14-26`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs:164-171`: la única señal verificada en el recetario es el texto `"Requiere: " + DishStationName(...)`.

**Escenario:** en una partida nueva de `02_Restaurant`, al llegar a nivel 1 el jugador ve como desbloqueadas Café de filtro, Infusión de té, Tostadas y los 3 jugos, pero ninguna de las 6 aparece en pedidos de clientes ni puede cocinarse hasta comprar y colocar los 4 aparatos sobre un mesón. El coste conjunto es asequible frente al capital inicial, pero si el jugador no entra a Construir y compra los aparatos, 6 recetas de nivel 1 quedan inertes y el recetario solo muestra "Requiere: Cafetera/Juguera/Tostadora/Hervidor" sin explicar que debe comprarlos y colocarlos.

**Corrección (2 líneas):**
1. Incluir Tostadora, Hervidor y Juguera (o los 4 aparatos) en el kit inicial de R15, o convertir su compra y colocación en un paso explícito del tutorial/primera compra con costo y acceso directo a Construir desde la ficha de la receta.
2. Alternativa: mostrar estas recetas con candado de estación y no como "desbloqueadas" en el recetario; añadir una prueba de que `IsRecipeOrderable` pasa a `true` al colocar cada electrodoméstico.

---

## H-02 — `rec_te` depende de un ingrediente no comprable que exige el mismo Hervidor ausente

**Severidad:** Media (doble compuerta sobre una receta de nivel 1).
**Evidencia:**
- `Assets/_Projet/Resources/Recipes/rec_te.asset:26,28-30,42`: `requiredStation: 15` (Hervidor), `unlockLevel: 1`; requiere `ing_agua_hervida` (GUID `77db0aa3…`, `:28`) e `ing_te_seco` (GUID `03d5e00f…`, `:30`).
- `Assets/_Projet/Resources/Ingredients/ing_agua_hervida.asset:50-51`: `buyPrice: 0` y `sellPrice: 0`; `Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs:118` define `IsPurchasable => buyPrice > 0 && preservationState != PreservationState.Descompuesto`, por lo que no entra al catálogo del teléfono (`Assets/_Projet/Scripts/Phone/PhoneShopService.cs:74-77`).
- `Assets/_Projet/Resources/CraftingRecipes/craft_hervir_agua.asset:23,30,37`: estación 11 (Hervidor), consume `ing_agua_potable` (GUID `e1332f9e…`, `buyPrice: 4` en `ing_agua_potable.asset:50`) y produce `ing_agua_hervida`.
- `Assets/_Projet/Resources/Ingredients/ing_te_seco.asset:50`: `buyPrice: 22` (sí comprable).
- `Assets/_Projet/Resources/CraftingRecipes/craft_te.asset:23,37`: estación 11 (Hervidor), `resultDish` = GUID `5bf89cb9…` de `rec_te`.

**Escenario:** aunque el jugador compre `ing_te_seco`, `ing_agua_potable` y el Hervidor, `rec_te` no se puede preparar en un paso: primero debe fabricar `ing_agua_hervida` en el Hervidor y luego infusionar en el mismo aparato. En la cocina inicial el Hervidor no existe (H-01), así que la receta acumula dos compuertas (aparato ausente + insumo no comprable que depende del mismo aparato) y la ficha no informa de la cadena previa.

**Corrección (2 líneas):**
1. Dar a `ing_agua_hervida` un `buyPrice > 0` para que sea comprable en el teléfono, o permitir que `rec_te`/`craft_te` consuma `ing_agua_potable` y hierva en un solo paso en el Hervidor.
2. Si se conserva la cadena de dos pasos, indicarla en la ficha de la receta ("requiere agua hervida") y cubrir el flujo compra → hervir → infusionar con una prueba de integración.

---

## H-03 — La cadena de la papa comprada por teléfono queda rota en el alcance solo restaurante

**Severidad:** Media (deja inservibles 3 `prep_*` y 2 `craft_*`; mitigado porque los derivados se venden directo).
**Evidencia:**
- `Assets/_Projet/Resources/Ingredients/ing_potato.asset:26-27,38`: `washedVariant: ing_papa_lavada`, `frozenVariant: ing_papa_congelada`, `buyPrice: 5`.
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:36-40`: solo `ing_lettuce` e `ing_zapallo` viajan frescos (`FreshDeliveryIngredientIDs`).
- `PhoneShopService.cs:221-222`: si el ítem tiene `frozenVariant`, se entrega esa variante; `:242-243` tiene además un fallback explícito `ing_potato → ing_papa_congelada`; `:307-310` aplica la cadena de frío al entregar.
- `Assets/_Projet/Resources/Ingredients/ing_papa_congelada.asset:28,38`: `thawedVariant: ing_papa_lavada`, `buyPrice: 6`.
- `Assets/_Projet/Resources/Ingredients/ing_papa_lavada.asset:27,38`: `frozenVariant: ing_papa_congelada`, `buyPrice: 7`.
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs:686-687` y `:696`: el descongelado usa primero `thawedVariant`; el fallback a `ing_potato` solo se ejecuta si `thawedVariant` es `null`. `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:110` aplica la misma regla.
- `PhoneShopService.cs:568-580`: el remapeo `ing_papa_congelada => ing_potato` es **solo** para notificar progreso de misiones (`NotifyDeliveredIngredients`), no cambia el ítem entregado al inventario.
- `Assets/_Projet/Resources/Recipes/prep_asar_ing_potato.asset:28`, `prep_cocer_ing_potato.asset:28`, `prep_freir_ing_potato.asset:28`, `Assets/_Projet/Resources/CraftingRecipes/craft_flour.asset:22` y `craft_sauce.asset:22` exigen `ing_potato` (GUID `de9123cd…`).
- Ningún `crop_*` de `Assets/_Projet/Resources/Crops` produce papa; ningún otro asset de `Resources` referencia los GUID de `ing_papa_lavada`/`ing_papa_congelada` salvo `ing_potato` y los propios ingredientes. `Assets/_Projet/Resources/Vendors/vendor_elena.asset:47` (vende `ing_potato`) pertenece a `05_Vicuna`, fuera de alcance.
- Única fuente de `ing_potato` dentro del alcance: el paquete inicial único de 5 unidades en `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:1110-1114`.

**Escenario:** el jugador compra "Papa de Campo" (`ing_potato`) por teléfono y recibe `ing_papa_congelada`; al descongelarla obtiene `ing_papa_lavada` (o si vuelve a pedir lavada/congelada, el teléfono la entrega como congelada y al descongelar regresa a lavada). Ni `ing_papa_lavada` ni `ing_papa_congelada` son aceptadas por receta o craft alguno. Gastadas las 5 papas del paquete inicial, no se pueden volver a preparar papas asadas, cocidas ni fritas, ni fabricar harina (`craft_flour`) o salsa (`craft_sauce`) con papa. Los derivados (`ing_papa_asada` 15, `ing_papa_cocida` 25, `ing_papa_frita` 18, `ing_flour` 14) sí son comprables directamente, por lo que el impacto se limita a las 3 `prep_*`, 2 `craft_*` y la expectativa de que comprar Papa de Campo sirva para cocinarla.

**Corrección (2 líneas):**
1. Añadir `"ing_potato"` a `FreshDeliveryIngredientIDs` (como ya se hizo con lechuga y zapallo) o cambiar `ing_papa_congelada.thawedVariant` a `ing_potato`, y decidir si `ing_papa_lavada` se mantiene como variante de lavado o se retira de la cadena de compra.
2. Añadir una prueba de cadena de frío que verifique el inventario real tras descongelar (`ing_potato → ing_papa_congelada → ing_potato`), no solo la notificación de misión.

---

## H-04 — 13 recetas de nivel 1–5 reutilizan iconos de otro producto o de etapa cruda

**Severidad:** Media (presentación del catálogo; el jugador ve platos que no corresponden).
**Evidencia:**
- `Assets/_Projet/Resources/Recipes/rec_cafe.asset:21-23`: `icon`, `cookingPhaseSprite` y `finishedDishSprite` = GUID `b843c9ac…` = `ing_leche.png` (botella de leche). `Assets/_Projet/Resources/CraftingRecipes/craft_cafe.asset:24` repite el mismo icono.
- `Assets/_Projet/Resources/Recipes/rec_queque_chocolate.asset:21-23` = GUID `48c394bc…` = `26_chocolate.png` (chocolate en rama/barra). `ing_cafe_molido.asset:23` e `ing_mezcla_chocolate.asset:21` también reutilizan ese icono/texto provisional.
- `Assets/_Projet/Resources/Recipes/rec_bebida_frutilla.asset:21-23` = `prep_strawberry_cake.png` (GUID `d5234164…`); `rec_bebida_manzana.asset:21-23` = `apple_red.png` (`053b1536…`); `rec_bebida_mandarina.asset:21-23` = `mandarin.png` (`bbed67ae…`). Los `craft_bebida_*.asset:24` replican el mismo icono.
- `Assets/_Projet/Resources/Recipes/rec_chacarero.asset:17-19`, `rec_churrasco_italiano.asset:17-19` y `rec_lomito_italiano.asset:17-19` = GUID `dfc7a2ff…` / `8acffe6a…` = `15_burger.png` / `16_burger_dish.png`, los mismos de `rec_burger.asset:17,19`.
- `Assets/_Projet/Resources/Recipes/rec_completo_completo.asset:17-19` y `rec_completo_dinamico.asset:17-19` = GUID `66189e68…` / `13085de2…` = `54_hotdog.png` / `56_hotdog_dish.png`, los mismos de `rec_hotdog.asset:17,19`.
- `Assets/_Projet/Resources/Recipes/rec_tostadas.asset:21-23`, `rec_hallulla.asset:17-19` y `rec_dobladitas.asset:17-19` = GUID `13772b44…` = `65_loafbread.png` (hogaza entera).
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs:124,250` muestran `finishedDishSprite` (o `icon`) como imagen principal de la receta en el recetario, por lo que los iconos provisionales son directamente visibles.
- `rec_te.asset:21-23` sí tiene sprite propio (`rec_te.png`, GUID `00494ee3…`); en té el problema es la descripción (H-05), no el icono.

**Escenario:** al abrir el recetario o la ficha de receta en el teléfono, el jugador ve 13 recetas de nivel 1–5 con arte que no corresponde: Café de filtro con botella de leche, Queque de Chocolate con chocolate crudo, los 3 jugos con fruta cruda o una torta de frutilla, Chacarero/Churrasco Italiano/Lomito Italiano con la hamburguesa genérica, Completo Completo/Dinámico con el perro caliente y Tostadas/Hallulla/Dobladitas con una hogaza cruda. Se confunden entre sí recetas distintas y se degrada el estándar de catálogo sin placeholders.

**Corrección (2 líneas):**
1. Asignar sprites propios `rec_<id>.png` a `icon`, `cookingPhaseSprite` y `finishedDishSprite` de las 13 recetas afectadas (y el icono equivalente en los `craft_bebida_*`), con PPU 16, FilterMode Point y compresión None.
2. Añadir una validación de catálogo que detecte `finishedDishSprite` compartido entre recetas no equivalentes y un estado explícito "sin arte final" para que los provisionales no lleguen a Release.

---

## H-05 — Descripciones de QA/desarrollo visibles para el jugador en el recetario

**Severidad:** Media (texto de desarrollo visible; rompe inmersión y contradice el arte actual).
**Evidencia:**
- `Assets/_Projet/Resources/Recipes/rec_cafe.asset:43-44`, `rec_te.asset:43-44` y `rec_tostadas.asset:41-42`: "V4. Se prepara en su aparato y el chef lo lleva al mesón. Icono de alimento provisional reutilizado." (en `rec_te` el icono ya es propio, así que además está desactualizado).
- `Assets/_Projet/Resources/Recipes/rec_bebida_frutilla.asset:41-42`, `rec_bebida_manzana.asset:39-40`, `rec_bebida_mandarina.asset:39-40` y `rec_queque_chocolate.asset:39-40`: "Elaboración nueva V3 a partir de variantes existentes. Tiempo y balance iniciales; validar en Play Mode."
- Mismo texto de QA en 31 assets `prep_*` (p. ej. `prep_asar_ing_potato.asset:38-39`, `prep_cocer_ing_potato.asset:38-39`, `prep_freir_ing_potato.asset:38-39`, `prep_asar_ing_cebolla.asset:38-39`, `prep_cocer_ing_egg.asset:38-39`, `prep_elaborar_craft_caldo.asset:40-41`) y en 17 assets `craft_*` (p. ej. `craft_cafe.asset:21-22`, `craft_bebida_frutilla.asset:21-22`, `craft_hervir_agua.asset:21-22`, `craft_te.asset:21-22`, `craft_tostadas.asset:21-22`, `craft_mezcla_chocolate.asset:21-22`, `craft_preparar_ing_tomate_lavado.asset:21-22`).
- En ingredientes: `ing_cafe_molido.asset:21` ("Insumo V4. Compra en contenedores de ingredientes."), `ing_mezcla_reposteria.asset:21` e `ing_mezcla_chocolate.asset:21` ("Nuevo insumo V3. Icono provisional reutilizado; ajustar balance y arte…").
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs:283` y `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1556` renderizan `recipe.description` en la ficha del recetario.

**Escenario:** el jugador abre la ficha de una receta o de una preparación en el teléfono y lee "validar en Play Mode", "Elaboración nueva V3 a partir de variantes existentes" o "Icono de alimento provisional reutilizado" como si fuera la descripción del plato. Afecta a 7 de las 43 `rec_*` de nivel 1–5, a los 31 `prep_*`, a los 17 `craft_*` y a 3 ingredientes; en el caso de `rec_te` el texto además afirma algo falso (icono provisional cuando ya tiene sprite propio).

**Corrección (2 líneas):**
1. Sustituir las descripciones de QA por textos gastronómicos breves (1–2 frases) en los 7 `rec_*`, 31 `prep_*`, 17 `craft_*` y 3 ingredientes, eliminando "V3/V4", "provisional", "ajustar balance y arte" y "validar en Play Mode".
2. Añadir una prueba de contenido que falle si `description` contiene "Play Mode", "provisional", "Icono de alimento" o "V3"/"V4" en assets visibles del recetario.

---

## H-06 — `rec_chacarero`: la descripción no coincide con los ingredientes reales

**Severidad:** Baja (desorientación al comprar; no rompe la receta).
**Evidencia:**
- `Assets/_Projet/Resources/Recipes/rec_chacarero.asset:41`: `"Churrasco con porotos verdes, rodajas de tomate y ají verde."`
- Ingredientes reales: `:24` `ing_bread`; `:26` `ing_vacuno_asado`; `:28` `ing_porotos` (GUID `2a0afed2…` → `ing_porotos.asset:16` "Porotos Granados", `buyPrice: 30`); `:30` `ing_tomate_picado` (GUID `b0cb4d11…` → `ing_tomate_picado.asset:16` "Tomate Limachino Picado"); `:32` `ing_aji_chileno` (GUID `e460f3a7…` → `ing_aji_chileno.asset:16` "Pasta de Ají Chileno" rojo).
- `ing_tomate_picado.asset:34` (`preparationStage: 1`, picado) e `ing_aji_chileno.asset:17-18` (pasta de ajíes rojos, `category: 6`).

**Escenario:** el jugador lee que el Chacarero Tradicional lleva porotos verdes, rodajas de tomate y ají verde, pero la receta exige Porotos Granados, tomate picado en cubitos y pasta de ají rojo. Puede comprar los insumos equivocados (por ejemplo, tomate entero o ají verde) y descubrir al cocinar que no le sirven; además la descripción contradice el plato real serializado.

**Corrección (2 líneas):**
1. Reescribir `rec_chacarero.asset:41` para reflejar los insumos reales ("Churrasco con porotos granados, tomate picado y pasta de ají chileno") o, si se busca el chacarero tradicional con porotos verdes, cambiar los ingredientes de la receta.
2. En la misma pasada, contrastar las descripciones de los demás sándwiches (`rec_churrasco_italiano`, `rec_lomito_italiano`, `rec_as_italiano`, `rec_ave_palta`, `rec_barros_*`) contra sus GUID de ingredientes.

---

## H-07 — Pulido de nombres internos, capitalización y descripciones redundantes

**Severidad:** Baja (cosmético y de mantenimiento; sin impacto en jugabilidad).
**Evidencia:**
- `Assets/_Projet/Resources/Ingredients/ing_cafe_molido.asset:17` tiene `m_Name: ing_leche`, aunque `ingredientID` en `:19` sí es `ing_cafe_molido` (`ingredientName: Café molido` en `:20`).
- Descripciones que solo repiten el nombre del plato: `Assets/_Projet/Resources/Recipes/rec_fries.asset:35` ("Papas Fritas Crujientes"), `rec_steak.asset:35` ("Bife de Lomo Jugoso"), `rec_lemon_pie.asset:37` ("Pie de Limón Merengado"), `rec_pizza.asset:37` ("Pizza Margarita") y `rec_waffle.asset:39` ("Waffles con Frutas").
- Capitalización dispar en nombres: `rec_dulce_papaya_elqui.asset:16` ("Dulce de papaya del Elqui"), `rec_cafe.asset:20` ("Café de filtro") y `rec_te.asset:20` ("Infusión de té"), frente al formato Título del resto (`rec_queque_chocolate.asset:20` "Queque de Chocolate", `rec_empanada_queso.asset:16` "Empanada de Queso Frita").
- `rec_dulce_papaya_elqui.asset:44` incluye la nota de diseño "Receta de experimentación por nivel." dentro de la descripción visible.

**Escenario:** el recetario muestra descripciones redundantes que no aportan información del plato, nombres con capitalización inconsistente y una nota de mecánica en la descripción del dulce de papaya. En mantenimiento, un `m_Name` que no coincide con el `ingredientID` (`ing_cafe_molido` aparece como `ing_leche`) dificulta búsquedas en el Inspector y puede inducir a error en herramientas que localicen assets por nombre interno.

**Corrección (2 líneas):**
1. Corregir `m_Name` de `ing_cafe_molido.asset:17` a `ing_cafe_molido`, normalizar a formato Título los nombres de `rec_dulce_papaya_elqui`, `rec_cafe` y `rec_te`, y sacar la nota "Receta de experimentación por nivel." de `rec_dulce_papaya_elqui.asset:44`.
2. Escribir descripciones de 1–2 frases para `rec_fries`, `rec_steak`, `rec_lemon_pie`, `rec_pizza` y `rec_waffle`, y revisar que ninguna descripción sea idéntica a su `recipeName`.

---

## Verificaciones sin hallazgo (positivas)

- **Integridad de GUID:** las 43 `rec_*` de nivel 1–5 resuelven todos sus ingredientes (`requiredIngredients`), su estación existe en el enum y todos los `icon`/`cookingPhaseSprite`/`finishedDishSprite` apuntan a sprites existentes (ningún `fileID: 0` en esos campos). Las 34 `prep_*`, los `craft_*` y los `ing_*` referenciados también resuelven.
- **Tiempos y precios:** no se hallaron `cookTimeSeconds` en 0 ni `sellPrice` en 0 entre las `rec_*` de nivel 1–5. El `sellPrice: 0` de las `prep_*` (p. ej. `prep_freir_ing_potato.asset:35`) corresponde a preparaciones intermedias que no se venden como plato, y no es un error.
- **IDs duplicados:** los `recipeID` de las 43 `rec_*` son únicos. La coexistencia de `rec_mote_huesillos` y `rec_mote_con_huesillos` (`rec_mote_con_huesillos.asset:15,37` con `hiddenInV1: 1`) es migración intencional: `RecipeManager.cs:321` excluye `hiddenInV1` de pedidos y flujos V1.
- **`rec_empanada_queso` es obtenible:** `rec_empanada_queso.asset:24-27` requiere `ing_masa_amasada` (GUID `24ab1aab…`, `ing_masa_amasada.asset:38,40`: `buyPrice: 35`, nivel 1) e `ing_cheese` (GUID `8b0d8780…`, `ing_cheese.asset:38,40`: `buyPrice: 16`, nivel 1); su estación 3 (Freidora) está en la cocina inicial (`KitchenLayoutPlan.cs:50`).
- **`ing_queso_cabra` no afecta niveles 1–5:** `ing_queso_cabra.asset:40` tiene `unlockLevel: 6` y solo lo usa `rec_churrasca_queso_cabra.asset:26` (receta de nivel fuera del alcance).
- **Salidas de craft bien enlazadas:** `craft_cafe.asset:37`, `craft_te.asset:37`, `craft_tostadas.asset:35`, `craft_bebida_frutilla.asset:32`, `craft_bebida_manzana.asset:30` y `craft_bebida_mandarina.asset:30` apuntan a los GUID de sus respectivos `rec_*.asset.meta` (`bd388628…`, `5bf89cb9…`, `d5c0a555…`, `587b8f67…`, `34521680…`, `ee901748…`).
- **Cadena de papaya del Elqui:** `rec_dulce_papaya_elqui.asset:24-27` requiere `ing_papaya_almibar` (`d5865df5…`) e `ing_lemon` (`3429ccd3…`), ambos assets existentes, y su estación 0 (Cocina) está en la cocina inicial.
- **Papas de platos principales:** `rec_fries.asset:24` usa `ing_papa_frita` (GUID `ab011be5…`, `buyPrice: 18`), `rec_pollo_frito.asset:26` también, y `rec_steak.asset:26` usa `ing_papa_asada` (GUID `252e2001…`, `buyPrice: 15`). Al ser comprables directamente, H-03 no bloquea estos platos.
- **Jugo de mandarina:** `rec_bebida_mandarina.asset:28` usa `ing_orange` (`70b9463c…`), cuyo `ingredientName` es "Mandarina" (`ing_orange.asset:16`, `buyPrice: 12`, nivel 1); el identificador inglés no es un error funcional.
- **Harina con polvo:** `rec_dobladitas.asset:24` usa `ing_flour_con_polvo` (GUID `a7b6c5d4…`), que resuelve a un `IngredientSO` existente (`ing_flour_con_polvo.asset.meta:2`).
- **Recetas ocultas:** `rec_apple_pie`, `rec_burger`, `rec_hotdog` y `rec_mote_con_huesillos` tienen `hiddenInV1: 1` y quedan filtradas de pedidos; no se reportan como duplicados ni como bloqueos.

---

## Método y limitaciones

- Revisión estática de archivos YAML de `Assets/_Projet/Resources` y código C# de `Assets/_Projet/Scripts`; no se ejecutó Unity ni Play Mode.
- Los efectos de UI (recetario, ficha de receta) se deducen del código que puebla los paneles (`PhoneUIController.RecipeBook.cs`, `PhoneUIController.cs`), no de una captura en dispositivo.
- El alcance se limita a `02_Restaurant` y `03_Prologue`: los vendedores de `05_Vicuna` (como `vendor_elena.asset:47`) se citan solo como fuente fuera de alcance. Las expansiones interiores de `02_Restaurant` no aportan cultivo de papa (no existe `crop_*` de papa en `Resources/Crops`).
- No se modificó ningún asset, escena, `QuestSO`, script ni archivo de configuración; el único archivo escrito es este informe.
