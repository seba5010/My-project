# Auditoría de coherencia V1 — Villa del Chef

16 de diciembre de 2026 · Codex · Revisión estática de la copia de trabajo, incluidos cambios locales previos. Rutas relativas a `Assets/_Projet`. Se contrastaron YAML, referencias por GUID, píxeles y código. Sin ejecutar Unity ni modificar la lógica, las escenas o el arte durante la auditoría. «Bloquea» se refiere a la ruta indicada. Las correcciones son propuestas.

## Bloquea

### 1. Misiones que piden una receta oculta

En `Resources/Quests`, `quest_serve_burgers` y `quest_bruno_grill` exigen CookDishes (0) con `targetID = rec_burger`. Aunque el nombre de la primera sugiere servir, ambas cuentan cocina. En partida nueva `Resources/Recipes/rec_burger.asset` tiene hiddenInV1 activo. `RecipeManager.cs` 63–89, 135 y 193 excluye las ocultas del alta automática. `CookingStation.cs` 237 exige desbloqueo y `QuestManager.cs` 1012–1023 compara el ID exacto. Si entran en la lista activa no se completan por la vía normal. No confundir la antigua misión de Bruno con toda su cadena numerada.

Conservar los IDs de misión y migrar el objetivo a un plato visible compatible con su nivel y estación, o retirar ambas del reparto conservando el progreso. En partidas antiguas `CookStationUI.cs` 261 admite ocultas ya conocidas, pero `RecipeManager.IsRecipeOrderable` 276 las excluye incluso preparadas. El capítulo 31 de `Resources/Narrative/historias_40_datos.json` también pide rec_burger y figura como PROPUESTA_NO_IMPLEMENTADA. Cambiar esa referencia antes de activarlo, dado el filtro de `StoryEpisodeService.cs` 256 y 639.

### 2. Churrasca aprendida sin estación final en la cocina inicial

`rec_churrasca_queso_cabra` exige nivel 7, experimento Asado (1), ing_churrasca_dorada e ing_queso_cabra. `prep_dorar_churrasca` usa parrilla y la técnica se admite allí. Sin embargo, el plato exige MesaPreparacion (5). En `Scenes/02_Restaurant.unity`, Station_Mesa de Preparacion es kitchen_worktop sin CookingStation y CraftingStation_Mesa de Amasado usa otro sistema. Los cinco CookingStation tienen tipos 0, 1, 2, 3 y 11. `ProductionContracts.cs` 12–13 solo amplía Horno a HornoIndustrial. Ninguno de los seis resultDish de `Resources/CraftingRecipes` apunta a esta receta. Por ello tampoco entra en pedidos normales tras descubrirla.

`BuildManager.cs` 976–983 admite tipo explícito o ID con preparacion. Ningún FurnitureSO examinado configura tipo 5 ni se llama así. Para conservar el experimento, asignar requiredStation = Parrilla (1) al plato y comprobar su ficha. Si se exige montaje en frío, implementar la operación de emplatado en el mesón, sin eliminar sus plazas de apoyo. Probar descubrir, cocinar, recoger y servir desde partida nueva.

## Molesta

### 3. Cocina — objetos sueltos y platos por debajo de la superficie

La escena respeta las filas de R15. `KitchenLayoutPlan.cs` 48–69 sitúa cocción y despacho en y=1 (−10,5), lavado y preparación en y=5 (−6,5). El pasillo y=2..4 queda libre en esta jerarquía. El problema se reproduce en los datos de colocación.

|Objeto de 02_Restaurant.unity y línea|Soporte previsto|Desplazamiento inicial (x, y) respecto del soporte|
|---|---|---|
|Prop_CookingPot 84725|Station_Cocina a Gas 83911|(0, +0,58)|
|Prop_DishRack 42916|Prop_DishCounterBase|(0, +0,55)|
|Prop_Prep_CuttingBoard 148017|CraftingStation_Mesa de Amasado|(−0,42, +0,57)|
|Prop_Prep_ChefKnife 113112|misma mesa|(+0,38, +0,57)|
|Prop_Prep_IngredientContainers 142654|Station_Mesa de Preparacion|(−0,42, +0,57)|
|Prop_Prep_StandMixer 140345|mismo mesón|(+0,45, +0,62)|

- Los seis comparten padre 682508662 con los muebles. `RestaurantSceneSetupEditor.cs` 465–486 los crea bajo stationsRoot con coordenadas fijas. Al mover el mueble se quedan atrás. Guardar el vínculo al soporte al generar la escena y restaurarlo por instancia al cargar. Usar hijos del soporte estable, conservar inicialmente los desplazamientos de la tabla y recalcular al girar. No depender del hijo transitorio KitchenVisual. Reservar plazas de superficie para los objetos reales y ocultar la decoración de una plaza ocupada.
- Los cinco dishSpawnPoint son nulos. `CookingStation.cs` 352–389 sí emparenta el plato y la comida, pero fija el centro en Y +0,30 y +0,25 respectivamente. En la cocina a gas quedan en −10,20 y −10,25 frente a la base de la olla en −9,92. La olla tiene pivote inferior (0,5, 0) y orden 5. El ingrediente recibe 2+1=3, detrás de la olla. `DishInstance.cs` asigna 10 al plato. Estas referencias no comparten ni origen visual ni capa.
- `DeliveryCounter` 128412 tiene dishSlots vacío y orden 2. `DeliveryCounter.cs` 313–356 usa Y local +0,20 o +0,12/+0,32 y órdenes 4 o 5/3. Con centro −10,5 la fila baja cae en −10,38. Para ambos flujos usar `KitchenFurniturePresentation.TryGetSurfaceAnchor` 96–108 sobre el renderer visible tras Fit (187–190), con punto específico por hornilla o bandeja cuando corresponda. Asignar dishSpawnPoint y las plazas del mostrador, recalcular al cambiar orientación, escala o capacidad y aplicar la posición mundial tras SetParent. Para apoyar la base, restar al Y de superficie el desplazamiento mundial del borde inferior visible respecto del pivote, medido después de escalar. Para un plato visto desde arriba calibrar el centro de la base. No sumar dos veces la altura. Actualizar también la referencia de movimiento de la animación.
- Heredar sortingLayerID del mueble visible y fijar 9 para cocción y fila posterior, 10 para terminado o fila frontal. Mantener el halo detrás. Comprobar con 1, 4 y 6 platos y tras cargar. `Resources/Furniture/counter_delivery.asset` 31 ocupa dos celdas (20–21), coherente con centro X=5. R15 pide tres desde 20 y carrito en 22, que compartirían celda. Conservar dos hasta resolver la contradicción. No ensanchar el collider sobre el carrito.

### 4. Tienda — dos Amaro distintos en la misma sala

En `Scenes/04_ShopInterior.unity` la búsqueda literal encuentra el cartel «Don Amaro» en 15404. Las referencias gráficas se resuelven por GUID. No hubo coincidencias literales en prefabs de _Projet. `ShopInteriorBakeEditor.cs` 21–30 y 129 genera ocho salas mediante `ShopInteriorController`.

- Cada sala contiene Shopper_Browsing, creado en `ShopInteriorController.cs` 918–953 en (−3,5, −1,55) con amaro normal. Es cliente ambiental. Usa movimientos_rnormal.png, GUID fbd1e438a6849be49993723014fbcb08, fileID 4394596835177049022. Su esquina tiene alfa 0. Shopper_InQueue usa conny. Excluir al protagonista y al vendedor de la selección ambiental. Regenerar las ocho salas para quitar las copias serializadas.
- Merchant_condimentos (25979) usa el mismo amaro_Normal_Controller (d036079691f1eaa4c86329840d3d83ae, habilitado en 26054–56). Su SpriteRenderer 26134–35 es blanco opaco, sin tinte gris. Apunta a `Art/Characters/Friends/amaro/amaro_rnormal.png` (5737d1ea82314204383c7ac316af227d), 1086×1448, esquina RGBA (192,193,194,255), con grandes zonas grises opacas. Ambos PNG tienen alphaIsTransparency=1. Esta opción no elimina píxeles opacos. `Resources/NPC/npc_condimentos.asset` usa el retrato tanto para portrait como para worldSprite. `ShopInteriorController.cs` 595–604 lo asigna directamente. `NPCController.UpdateVisuals` 72–94 habilita el animador o repite ese sprite si no hay controlador. Los clips normales consultados apuntan a la hoja transparente. El gris está probado en la imagen inicial y de reserva. Su persistencia después de evaluar el Animator requiere observación en Play Mode.
- Según el vínculo vendorData d11b00f08eeb4d50a56ba2911e7f48ae con `Resources/Vendors/vendor_condimentos.asset`, Especias del Valle corresponde a npc_condimentos, **Don Amaro**. El dato actual contradice la expectativa de otro personaje. No hay un sustituto nominal autorizado en ese vínculo. Las otras salas corresponden a Marina (pescadería), Bruno (carnicería), Elena (verdulería), Tomás (panadería), Lucas (carpintería), Amelia (bazar) y Sofía (quesería). Si la captura pertenece a otra sala, distinguir al cliente de la persona tras el mostrador.
- Conservar npcID y vendorData. Asignar una identidad visual de mercader aprobada y coherente en characterReference, animatorController y worldSprite. `NPCSO.GetAnimator` prioriza characterReference. Mientras tanto usar un cuadro transparente de reposo validado y llamar a GetWorldSprite() en la construcción y en la reserva, evitando el retrato de interfaz. Verificar el primer fotograma y el reposo sin animador, además del nombre y catálogo al comprar. No modificar hojas de personajes durante esta auditoría.

### 5. Recetario, descubrimiento y encargos

- `RECETARIO_V1.md` propone tres platos automáticos iniciales. De 119 RecipeSO hay 37 preparaciones, 82 platos, seis ocultos y **20** platos visibles automáticos de nivel 1 sin requisitos de maestría. Es un desfase con la propuesta, no una medida de los platos realmente servibles. Alinear el calendario con los encargos antes de reducirlo.
- `PhoneUIController.cs` 1396 y 1520–26 alimenta Carta y `PhoneUIController.RecipeBook.cs` 62–84 sin excluir rec_apple_pie, rec_burger, rec_cazuela, rec_hotdog, rec_mote_con_huesillos y rec_pastel_de_choclo. «Secretas» acepta cualquier receta desconocida, incluso automáticas de nivel futuro. Filtrar con ExcludeHiddenInV1, distinguir nivel de descubrimiento y separar el historial antiguo. `DoBookExperiment` 383–389 solo recomienda acudir a una estación aunque el botón diga «Consultar combinación». Rotularlo «Dónde experimentar» o dar una pista sin consumir inventario.
- `RecipeExperimentEvaluator.cs` 98–114 y `RecipeExperimentService.cs` 197–219 exigen modo experimental, combinación, técnica y requisitos. No se encontró doble desbloqueo automático por nivel. rec_dulce_papaya_elqui (5, Cocido) usa prep_almibar_papaya, rec_cabrito_al_jugo (11, Cocido) usa prep_guisar_cabrito y rec_empanada_secreta_elqui (8, Horneado) admite horno de piedra. En el switch de RecipeExperimentService 57–81 falta HornoIndustrial pese a la compatibilidad de cocción de ProductionProfiles. Compartir la regla Horno para experimentar.
- `RecipeDiscoveryWorldBootstrap.cs` 43–59 crea pastel_abue_01/02/03. `Resources/RecipeDiscovery` añade pastel_abue_04_quest. `SecretRecipeQuestHooks.cs` 62–67 concede la cuarta por quest_elena_03 (ing_apple, nivel 2), que también habilita el atril 02. El tarro 03 pide relación 2 con elena. Caja, atril y premio pueden completar tres sin tarro. Si la relación debe ser obligatoria, compartir el ID del atril con el premio. `RecipeDiscoveryService.cs` 47–85 reevalúa al subir de nivel. rec_pastel_choclo_abuela exige tres y nivel 10, modo Fragmentos. No compite con rec_pastel_choclo automático de nivel 16.
- `QuestManager.cs` 1328–1356 filtra diarias por nivel de misión. daily_08_cook_sopaipillas admite 2 y rec_sopaipillas pide 3. quest_amelia_02 admite 7 frente a 8 de rec_cazuela_pollo. quest_marina_salmon no declara requiredLevel frente a 9 de rec_salmon_grill. Elevar mínimos a 3, 8 y 9 y revisar elegibilidad por receta antes del sorteo. El riesgo de caducidad afecta especialmente a la diaria. story_02_completo, daily_03_cook_completo, daily_04_cook_pan_amasado y daily_06_cook_ensalada tienen plato visible de nivel 1. No se encontraron objetivos directos de historia o diarios con receta oculta.

## Menor y controles de coherencia

- `NotebookService.cs` 191–201 consulta porciones servidas, no descubrimientos. vc_nota_02 conserva rec_cazuela oculta pero tiene cinco alternativas visibles, entre ellas rec_carbonada (7) y rec_cazuela_vacuno (8). Mantener el ID histórico para guardados y actualizar el texto. Ningún plato visible exige maestría de una receta oculta.
- `PhoneShopService.cs` 50–62, 128 y 252 y `IngredientSO.cs` 118 dan 131 ingredientes comprables de 144 antes del filtro de nivel. Los ocho VendorSO contienen 47 IDs distintos, 29 coinciden con ingredientes. `rec_completo_italiano` solo tiene ing_bread en esos catálogos físicos. El teléfono cubre también ing_vienesa_cocida, ing_palta_molida, ing_tomate_picado e ing_mayonesa desde nivel 1. Esto permite saltarse preparaciones. Mostrar la vía digital y el coste al jugador. Comprobar la variante congelada en envíos antes de prometer uso inmediato.
- Cuatro platos visibles requieren alguna entrada sin compra telefónica directa. Además de los tres preparados regionales citados, rec_te necesita ing_agua_hervida. El cierre iterativo por ingredientes de Recipes y CraftingRecipes, partiendo de tiendas y cosechas, cubre las entradas de los 76 platos visibles. No garantiza estación instalada, técnica, stock ni nivel. Las tres rec_bebida_*, rec_cafe, rec_te y rec_tostadas dependen de sus craft_* con resultDish y aparato activo según RecipeManager 287–297.
- `CropPlot.cs` 226–240 entrega harvestIngredient. story_04_huerta y daily_05_harvest_tomate apuntan a crop_tomate, quest_elena_garden y quest_harvest_strawberries a crop_strawberry. Ambos cultivos existen. De 12 cosechas, ing_tomate, ing_rosas, ing_uva, ing_watermelon, ing_blueberry e ing_pineapple no entran directamente en los 119 RecipeSO. Distinguir usos intermedios de falta de uso. Indicar en la huerta qué se procesa, por ejemplo tomate frente a tomate picado.
- `MiracleManager.cs` 274 y `PhoneShopModels.cs` 64–72 aplican reducción a compras digitales con redondeo y mínimo 1. milagro_cosecha_dorada reduce 15 % y milagro_gracia_culinaria 20 %. `VendorController.cs` 133–134 aplica relación en tienda. Aclarar alcance del beneficio, pues no es un descuento uniforme. `ChileEconomyPrices.cs` 190–238 recalcula compras, reventa, semillas y catálogo. Los precios YAML por sí solos no prueban margen ni arbitraje. Ensayar una unidad y un carrito con entrega directa y buzón antes, durante y después del milagro, contrastando saldo y cantidad recibida.


## Anexo de abastecimiento por plato visible

Cada fila procede de Resources/Recipes. Se indican el nivel de receta y el tipo de StationSO. V identifica presencia en VendorSO, T seguida del nivel indica compra por teléfono, H indica cosecha y P indica producto de una preparación o elaboración. Se comparan IDs, sin simular cantidades ni horarios.

|Receta|Nivel|Estación|Insumos y canales|
|---|---:|---|---|
|rec_anticuchos|11|1|ing_vacuno_asado (T1 P), ing_cerdo_asado (T1 P), ing_longaniza (T1), ing_cebolla_asada (T1 P)|
|rec_arroz_con_leche|4|0|ing_arroz (V T1), ing_leche (V T1), ing_azucar (T1)|
|rec_as_italiano|2|1|ing_bread (V T1), ing_vacuno_frito (T1 P), ing_palta_molida (T1 P), ing_tomate_picado (T1 P), ing_mayonesa (T1 P)|
|rec_asado_parrillero|18|1|ing_vacuno_asado (T1 P), ing_cerdo_asado (T1 P), ing_bacon (V T1), ing_papa_asada (T1 P), ing_pebre (T1 P)|
|rec_ave_palta|3|0|ing_bread (V T1), ing_pollo_desmenuzado (T1 P), ing_palta_molida (T1 P), ing_mayonesa (T1 P)|
|rec_barros_jarpa|3|1|ing_bread (V T1), ing_cerdo_cocido (T1 P), ing_cheese (V T1 P)|
|rec_barros_luco|4|1|ing_bread (V T1), ing_vacuno_asado (T1 P), ing_cheese (V T1 P)|
|rec_bebida_frutilla|1|13|ing_strawberry (V T1 H), ing_leche (V T1)|
|rec_bebida_mandarina|1|13|ing_orange (T1)|
|rec_bebida_manzana|1|13|ing_apple (V T1 H)|
|rec_cabrito_al_jugo|11|0|ing_cabrito_guisado (P), ing_zanahoria (T1)|
|rec_cafe|1|4|ing_agua_potable (T1), ing_cafe_molido (T1)|
|rec_caldillo_de_congrio|13|0|ing_congrio (T1), ing_tomate_picado (T1 P), ing_cebolla_picada (T1 P), ing_caldo (T1 P)|
|rec_calzones_rotos|6|3|ing_flour_con_polvo (T1 P), ing_egg (V T1), ing_azucar (T1), ing_lemon (V T1 H)|
|rec_carbonada|7|0|ing_vacuno_picado (T1 P), ing_papa_cocida (T1 P), ing_zapallo (T1 H), ing_arroz (V T1), ing_zanahoria (T1)|
|rec_cazuela_pollo|8|0|ing_pollo_cocido (T1 P), ing_papa_cocida (T1 P), ing_choclo_cocido (T1 P), ing_zapallo (T1 H), ing_arroz (V T1)|
|rec_cazuela_vacuno|8|0|ing_vacuno_cocido (T1 P), ing_papa_cocida (T1 P), ing_choclo_cocido (T1 P), ing_zapallo (T1 H), ing_arroz (V T1)|
|rec_chacarero|4|1|ing_bread (V T1), ing_vacuno_asado (T1 P), ing_porotos (T1 H), ing_tomate_picado (T1 P), ing_aji_chileno (T1 P)|
|rec_chapaleles|12|0|ing_papa_cocida (T1 P), ing_flour (V T1 P)|
|rec_charquican|12|0|ing_vacuno_cocido (T1 P), ing_papa_cocida (T1 P), ing_zapallo (T1 H), ing_cebolla_frita (T1 P)|
|rec_charquican_con_huevo|7|0|ing_vacuno_cocido (T1 P), ing_papa_cocida (T1 P), ing_zapallo (T1 H), ing_huevo_frito (T1 P), ing_cebolla_frita (T1 P)|
|rec_chupe_de_jaiba|17|2|ing_jaiba (T1), ing_bread (V T1), ing_leche (V T1), ing_cheese (V T1 P)|
|rec_churrasca_queso_cabra|7|5|ing_churrasca_dorada (P), ing_queso_cabra (T6)|
|rec_churrasco_italiano|4|1|ing_bread (V T1), ing_vacuno_asado (T1 P), ing_palta_molida (T1 P), ing_tomate_picado (T1 P), ing_mayonesa (T1 P)|
|rec_completo_completo|2|1|ing_bread (V T1), ing_vienesa_cocida (T1 P), ing_tomate_picado (T1 P), ing_chucrut (T1), ing_mayonesa (T1 P)|
|rec_completo_dinamico|3|1|ing_bread (V T1), ing_vienesa_cocida (T1 P), ing_palta_molida (T1 P), ing_tomate_picado (T1 P), ing_chucrut (T1), ing_mayonesa (T1 P)|
|rec_completo_italiano|1|1|ing_bread (V T1), ing_vienesa_cocida (T1 P), ing_palta_molida (T1 P), ing_tomate_picado (T1 P), ing_mayonesa (T1 P)|
|rec_costillar_de_cerdo|20|2|ing_cerdo_asado (T1 P), ing_aji_chileno (T1 P), ing_papa_cocida (T1 P)|
|rec_curanto_en_olla|15|0|ing_mariscos (T1), ing_cerdo_cocido (T1 P), ing_longaniza (T1), ing_papa_cocida (T1 P)|
|rec_dobladitas|2|2|ing_flour_con_polvo (T1 P), ing_leche (V T1)|
|rec_dulce_papaya_elqui|5|0|ing_papaya_almibar (P), ing_lemon (V T1 H)|
|rec_empanada_camaron_queso|13|3|ing_masa_amasada (T1 P), ing_camaron (T1), ing_cheese (V T1 P)|
|rec_empanada_mariscos|12|3|ing_masa_amasada (T1 P), ing_mariscos (T1), ing_cebolla_frita (T1 P)|
|rec_empanada_pino|6|2|ing_masa_amasada (T1 P), ing_pino_carne (T1 P), ing_huevo_cocido (T1 P)|
|rec_empanada_queso|5|3|ing_masa_amasada (T1 P), ing_cheese (V T1 P)|
|rec_empanada_secreta_elqui|8|2|ing_masa_amasada (T1 P), ing_pino_carne (T1 P), ing_huevo_cocido (T1 P)|
|rec_ensalada_chilena|1|0|ing_tomate_picado (T1 P), ing_cebolla_picada (T1 P)|
|rec_fries|1|3|ing_papa_frita (T1 P), ing_ketchup (T1 P)|
|rec_hallulla|1|2|ing_flour (V T1 P), ing_leche (V T1)|
|rec_humitas|10|0|ing_choclo_pastelera (T1 P), ing_cebolla_frita (T1 P), ing_albahaca (T1)|
|rec_kuchen_de_manzana|12|2|ing_apple (V T1 H), ing_dough (T1 P), ing_leche (V T1), ing_egg (V T1)|
|rec_leche_asada|5|2|ing_leche (V T1), ing_egg (V T1), ing_azucar (T1)|
|rec_lemon_pie|1|2|ing_dough (T1 P), ing_lemon (V T1 H), ing_egg (V T1)|
|rec_lentejas_con_longaniza|10|0|ing_lentejas (T1), ing_longaniza (T1), ing_arroz (V T1), ing_zapallo (T1 H)|
|rec_lomito_italiano|5|1|ing_bread (V T1), ing_cerdo_asado (T1 P), ing_palta_molida (T1 P), ing_tomate_picado (T1 P), ing_mayonesa (T1 P)|
|rec_longaniza_con_papas|9|1|ing_longaniza (T1), ing_papa_cocida (T1 P), ing_pebre (T1 P)|
|rec_machas_a_la_parmesana|14|2|ing_machas (T1), ing_cheese (V T1 P)|
|rec_milcao|11|3|ing_papa_cocida (T1 P), ing_cerdo_frito (T1 P)|
|rec_mote_huesillos|5|0|ing_mote (T1), ing_huesillo (T1)|
|rec_paila_marina|19|0|ing_mariscos (T1), ing_salmon_cocido (T1 P), ing_caldo (T1 P)|
|rec_pan_amasado|1|2|ing_flour_con_polvo (T1 P), ing_leche (V T1)|
|rec_pantrucas|9|0|ing_caldo (T1 P), ing_flour (V T1 P), ing_huevo_cocido (T1 P), ing_cebolla_picada (T1 P)|
|rec_pastel_choclo|16|2|ing_choclo_pastelera (T1 P), ing_pino_carne (T1 P), ing_huevo_cocido (T1 P)|
|rec_pastel_choclo_abuela|10|2|ing_choclo_pastelera (T1 P), ing_pino_carne (T1 P), ing_huevo_cocido (T1 P)|
|rec_pebre|2|0|ing_tomate_picado (T1 P), ing_cebolla_picada (T1 P), ing_aji_chileno (T1 P)|
|rec_pescado_frito|7|3|ing_pescado_frito (T1 P), ing_papa_frita (T1 P), ing_salsa_tartara (T1 P), ing_tomate_picado (T1 P)|
|rec_pizza|1|2|ing_dough (T1 P), ing_sauce (T1 P), ing_cheese (V T1 P)|
|rec_pollo_frito|5|3|ing_pollo_frito (T1 P), ing_papa_frita (T1 P)|
|rec_porotos_con_riendas|9|0|ing_porotos (T1 H), ing_fideos_ramen (T1 P), ing_zapallo (T1 H), ing_longaniza (T1)|
|rec_porotos_granados|9|0|ing_porotos (T1 H), ing_choclo_cocido (T1 P), ing_zapallo (T1 H), ing_cebolla_frita (T1 P)|
|rec_prietas_con_papas|10|1|ing_prieta (T1), ing_papa_cocida (T1 P)|
|rec_pulmay|15|0|ing_mariscos (T1), ing_pollo_cocido (T1 P), ing_longaniza (T1), ing_caldo (T1 P)|
|rec_queque_chocolate|1|2|ing_mezcla_chocolate (T1 P)|
|rec_ramen|1|0|ing_cerdo_asado (T1 P), ing_huevo_cocido (T1 P), ing_fideos_ramen (T1 P), ing_caldo (T1 P)|
|rec_roscas|6|3|ing_flour_con_polvo (T1 P), ing_egg (V T1), ing_leche (V T1), ing_lemon (V T1 H)|
|rec_salmon_grill|9|1|ing_salmon_asado (T1 P), ing_papa_asada (T1 P), ing_lettuce (V T1)|
|rec_sopaipillas|3|3|ing_flour_con_polvo (T1 P), ing_zapallo_lavado (T1)|
|rec_sopaipillas_pasadas|3|0|ing_flour_con_polvo (T1 P), ing_zapallo_lavado (T1), ing_chancaca (T1)|
|rec_steak|1|1|ing_vacuno_asado (T1 P), ing_papa_asada (T1 P)|
|rec_strawberry_cake|1|2|ing_dough (T1 P), ing_strawberry (V T1 H), ing_cheese (V T1 P), ing_leche (V T1)|
|rec_sushi|1|0|ing_salmon (V T1), ing_arroz (V T1), ing_nori (V T1)|
|rec_tacos|1|1|ing_tortilla (T1 P), ing_vacuno_asado (T1 P), ing_cheese (V T1 P)|
|rec_te|1|15|ing_agua_hervida (P), ing_te_seco (T1)|
|rec_tomatican|8|0|ing_tomate_picado (T1 P), ing_choclo_cocido (T1 P), ing_vacuno_picado (T1 P), ing_cebolla_picada (T1 P)|
|rec_tostadas|1|14|ing_bread (V T1)|
|rec_waffle|1|0|ing_dough (T1 P), ing_strawberry (V T1 H), ing_banana (V T1), ing_leche (V T1)|
