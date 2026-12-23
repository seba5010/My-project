# REV_MISIONES — Revisión de misiones (solo lectura)

**Fecha:** 2026-12-19  
**Alcance:** `Assets/_Projet/Resources/Quests/` (story 15, comerciante 21, diarias 12, historias restaurante 20, secundarias 8 = 76 assets `.asset`) + lógica de progreso en `QuestManager.cs` y emisores `TriggerQuestProgressMade`.  
**Contexto crítico:** lanzamiento SOLO RESTAURANTE; ciudad Vicuña bloqueada por defecto (`CityAccessConfig.mode = Bloqueada`, `CityAccessConfig.cs:40,96-105`, `blockedMessage` por defecto `:36-46`). `IsCityBoundDailyQuest` excluye del sorteo diario tipos de misión de comerciante cuando la ciudad está bloqueada (`QuestManager.cs:1420-1423,1483-1497,1617`).  
**Escala de recompensa acordada (referencia):** `FIX_PASS47.md` §6 / `ChileEconomyPrices.ApplyQuestRewardBands` (`ChileEconomyPrices.cs:23-24,175-266,391-405`): Diarias 8.000–20.000; Comerciantes 10.000–30.000; Historias del restaurante (`quest_hist_*` o categoría Historia no `story_*`) 15.000–45.000; Historia principal `story_*` sin reescalado (solo piso 8.000/redondeo 500); Secundarias solo piso 8.000/redondeo 500. Los valores "asset" se reescalan en runtime; la columna de recompensa abajo indica valor efectivo esperado por banda.

## Hallazgos bloqueantes (primero)

| Misión | ¿Se puede completar? | Motivo (evidencia) | Gravedad | Corrección propuesta exacta |
|---|---|---|---|---|
| `story_14_arcos` "Lazos de la villa" (Historia, Lv8, prereq `story_13_amelia`, `questType=CompleteMerchantMission(12)`, target vacío, req 3) | **NO** | Ningún código emite `TriggerQuestProgressMade(QuestType.CompleteMerchantMission, ...)`. El tipo solo está definido (`QuestSO.cs:20`) y filtrado como "city-bound daily" (`QuestManager.cs:1489-1493`); no hay emisor en gameplay (grep de `CompleteMerchantMission` en Scripts sin resultados de emisión). El progreso nunca avanza. | **Crítica (bloquea cadena story)** | Opción A (mínima, sin asset nuevo): en `QuestManager.CompleteQuest` al cerrar un arco (`arcJustCompleted == true`, `QuestManager.cs:1189-1199/1234-1249`) disparar `GameEvents.TriggerQuestProgressMade(QuestType.CompleteMerchantMission, completedArcMerchantKey, 1);` y también contar arcos ya cerrados al cargar. Opción B: cambiar `story_14_arcos.asset` a un tipo ya soportado (p. ej. `ImproveMerchantRelationship` no sirve porque tampoco se emite; mejor usar un contador manual por código). Recomendado A + test EditMode. |
| `quest_hist_02` "El sabor del choclo" (Historia restaurante, Lv1, `DescubrirRecetaExperimentando(16)`, target `ing_choclo`) | **NO** | El progreso solo llega por `HandleExperimentResolved` cuando `evaluation.outcome == Descubierta` y emite con `evaluation.recipe.recipeID` (`QuestManager.cs:1086-1090`). El `targetID` es un ingrediente (`ing_choclo`), no una receta; nunca coincidirá (`HandleQuestProgress` compara targetID, `QuestManager.cs:1101-1107`). | **Alta** | Cambiar `targetID` a la receta descubrible pretendida (p. ej. `rec_humitas` si la intención era choclo/humitas) o cambiar la mecánica a `CollectIngredients/CookDishes` según diseño. Definir el `recipeID` exacto canónico antes de editar el asset. |
| `quest_hist_08` "El choclo en su punto" (Lv4, tipo 16, target `ing_choclo`) | **NO** | Mismo desajuste: `DescubrirRecetaExperimentando` compara contra `recipe.recipeID` (`QuestManager.cs:1086-1090`) pero target es ingrediente `ing_choclo`. | **Alta** | Igual que `quest_hist_02`: alinear `targetID` con un `recipeID` real descubrible o cambiar tipo de objetivo. |
| `quest_hist_14` "Choclo asado de la cosecha" (Lv6, tipo 16, target `ing_choclo`) | **NO** | Mismo desajuste tipo/target (evento receta vs target ingrediente). | **Alta** | Igual que `quest_hist_02/08`. |

## Misiones con texto/instrucción de ciudad (mecánicamente posibles por teléfono, pero engañosas con ciudad bloqueada)

| Misión | ¿Se puede completar? | Motivo (evidencia) | Gravedad | Corrección propuesta exacta |
|---|---|---|---|---|
| `story_03_elena` (Historia, Lv1, `StartMerchantMission(11)`, target `quest_elena_01`) | **Sí mecánicamente / NO por instrucción** | La descripción/hint dice "Visita a Elena en la Verdulería del bulevar norte..." (`story_03_elena.asset:17,41`) pero la ciudad está bloqueada (`CityAccessConfig.cs:40`). Mecánicamente se completa al aceptar `quest_elena_01` vía teléfono: `PhoneUIController.Missions.cs:629-642` llama `QuestManager.AcceptArcQuest`, que dispara `TriggerQuestProgressMade(StartMerchantMission, quest.questID, 1)` (`QuestManager.cs:558`). | **Alta UX** | Cambiar texto/hint a instrucción válida en restaurante: "Acepta el encargo de Elena desde el teléfono (Misiones)." Mantener tipo/target. |
| `story_05_tomas` (Lv2, tipo 11, target `quest_tomas_01`) | **Sí mecánicamente / NO por instrucción** | Texto/hint: "Tomás, el panadero..." (`story_05_tomas.asset:17,41`) implica visita; aceptación real por teléfono (`QuestManager.cs:558`, `PhoneUIController.Missions.cs:629-642`). | **Alta UX** | "Acepta el encargo de Tomás desde el teléfono (Misiones)." |
| `story_07_bruno` (Lv3, tipo 11, target `quest_bruno_01`) | **Sí mecánicamente / NO por instrucción** | Texto: "Bruno, de la Carnicería, quiere conocerte." (`story_07_bruno.asset:17,41`). Carnicería está en bulevar/city context; ciudad bloqueada. Aceptación por teléfono posible. | **Alta UX** | "Acepta el encargo de Bruno desde el teléfono (Misiones)." |
| `story_08_sofia` (Lv4, tipo 11, target `quest_sofia_01`) | **Sí mecánicamente / NO por instrucción** | Texto: "Sofía, de Especias y Condimentos..." (`story_08_sofia.asset:17,41`), local en bulevar. Mecánica por teléfono OK. | **Alta UX** | "Acepta el encargo de Sofía desde el teléfono (Misiones)." |
| `story_10_lucas` (Lv5, tipo 11, target `quest_lucas_01`) | **Sí mecánicamente / NO por instrucción** | Texto: "Lucas te propone ordenar el salón." (`story_10_lucas.asset:17,41`) no nombra ciudad pero está ligado a comerciante; aceptación por teléfono OK. | **Media UX** | Aclarar "Acepta el encargo de Lucas desde el teléfono (Misiones)". |
| `story_12_marina` (Lv6, tipo 11, target `quest_marina_01`) | **Sí mecánicamente / NO por instrucción** | Texto: "Marina llegó con pescado fresco a la Pescadería." (`story_12_marina.asset:17,41`) ubica en pescadería (ciudad/bulevar). Mecánica por teléfono OK. | **Alta UX** | "Acepta el encargo de Marina desde el teléfono (Misiones)." |
| `story_13_amelia` (Lv7, tipo 11, target `quest_amelia_01`) | **Sí mecánicamente / NO por instrucción** | Texto: "Amelia, del Hotel Terral..." (`story_13_amelia.asset:17,41`) referencia lugar ciudad. Mecánica por teléfono OK. | **Alta UX** | "Acepta el encargo de Amelia desde el teléfono (Misiones)." |
| `quest_bruno_01` "Corte y cuenta" (Comerciante arco, Lv3, `CollectIngredients`, target `ing_carne_vacuno`, req 2) | **Sí mecánicamente / texto de ciudad** | Descripción pide "Compra 2 cortes de carne de vacuno en la carnicería..." (`quest_bruno_01.asset:17`). Progreso `CollectIngredients` se emite por compra en MarketUI (`MarketUI.cs:466,490`), entrega de tienda teléfono (`PhoneShopService.cs:428`) y VendorController (`VendorController.cs:449`); no exige ir físicamente a carnicería. | **Media UX** | Reescribir a "Consigue 2 cortes de carne de vacuno (tienda/mercado/teléfono)." |
| `quest_marina_01` "Dos maneras correctas" (Comerciante arco, Lv6, `CollectIngredients`, target `ing_salmon`, req 2) | **Sí mecánicamente / texto de ciudad** | Descripción pide "Compra 2 salmones frescos del día en la pescadería." (`quest_marina_01.asset:17`). Mismo progreso por MarketUI/PhoneShop/VendorController. | **Media UX** | Reescribir a "Consigue 2 salmones frescos (tienda/mercado/teléfono)." |

## Riesgos de completitud / balance (no bloqueos duros por ciudad)

| Misión | ¿Se puede completar? | Motivo (evidencia) | Gravedad | Corrección propuesta exacta |
|---|---|---|---|---|
| `story_04_huerta` (Lv2, `HarvestCrops`, target `crop_tomate`, req 4, prereq `story_03_elena`) | **Condicional** | Requiere cosechar tomates (evento `CropPlot.cs:244`). `exp_crops` requiere nivel 2, 30000 oro, 1 estrella de maestría (`exp_crops.asset:25-27`). `crop_plot` es colocable (unlockLevel 1, `crop_plot.asset`). Las diarias de cosecha sí se bloquean si no hay `exp_crops` (`QuestManager.cs:1438,1469-1474,1515`), pero esta story no tiene esa protección. Si el jugador no compró huerto/parcelas, se atasca. | **Media** | Añadir protección equivalente: en `AreUnlockRequirementsMet` o en gating de story, exigir `IsCropsExpansionUnlocked()` para `HarvestCrops` (o bajar costo/requisito de `exp_crops` y guiar compra). Alternativa: cambiar prereq/texto para dirigir a comprar/desbloquear huerto antes. |
| `story_09_ampliar` / `quest_lucas_terrace` (UnlockExpansion `exp_terrace`) | **Sí** | `exp_terrace` comprable en restaurante, nivel req 2, 35910 oro (`exp_terrace.asset:25-26`). Evento `ExpansionManager.cs:210`. No requiere ciudad. | **Baja (balance)** | Verificar economía: a Lv5 el jugador debe poder pagar 35910; si no, ajustar coste o recompensa previa. |
| `quest_lucas_03` (Lv6, UnlockExpansion `exp_crops`) | **Sí, pero orden narrativo raro** | Desbloquea `exp_crops` en Lv6 (`quest_lucas_03.asset:35`) mientras `story_04_huerta` ya pide cosecha en Lv2. No bloquea ciudad, pero la progresión de huerto queda invertida. | **Media** | Mover desbloqueo de huerto antes (Lv2) o hacer que `story_04` dependa explícitamente de `exp_crops`/lucas_03. |
| `quest_hist_*` (20 misiones, tipo 16 `DescubrirRecetaExperimentando`, `isPartOfArc=1`, `parentArcID=historias_restaurante`, `category=Historia` en asset pero `GetEffectiveCategory` devuelve Comerciante por `isPartOfArc`) | **Parcialmente dudoso** | Son arco (`isPartOfArc=1`) sin `merchantID` real y con `parentArcID=historias_restaurante` (`quest_hist_01..20`). Los arcos no entran en cola 1+3 (`QuestManager.cs:779,803`) y requieren aceptación manual de arco (`AcceptArcQuest`/`CanAcceptArcQuest`, `QuestManager.cs:493-565`). No hay comerciante "historias_restaurante" en UI de vendedores; podrían ser aceptables solo por teléfono si la UI los lista. Además `GetEffectiveCategory` las trata como Comerciante por `isPartOfArc` (`QuestManager.cs:589-597`), lo que choca con la banda de recompensa "Historias del restaurante" de economía (que clasifica por `quest_hist_*` o categoría Historia no story, `ChileEconomyPrices.cs:175-223`). | **Media** | Confirmar canal de aceptación en teléfono para `parentArcID=historias_restaurante`. Si no aparece, añadir ruta de aceptación o marcar `isPartOfArc=0` y gestionarlas por cola. Alinear categoría efectiva con clasificación económica (no depender de `isPartOfArc` para categoría visible). |
| `quest_marina_salmon` (Secundaria, Lv9, `CookDishes` target `rec_salmon_grill`) | **Sí** | Receta existe (`rec_salmon_grill.asset`) con `unlockLevel 9` (`Recipes/rec_salmon_grill.asset:31`). Quest nivel 9. Estación parrilla/cocina base disponible (`R15`). | **Baja** | Sin cambio funcional. |
| `quest_bake_pizzas` (Secundaria, `CookDishes` `rec_pizza`) | **Sí** | `rec_pizza` existe, unlockLevel 1 (`Recipes/rec_pizza.asset:33`). Horno industrial está en cocina base (`R15`/`station_horno_industrial` en escena base). | **Baja** | Sin cambio. |
| `quest_serve_burgers` (Secundaria, `CookDishes` target `rec_completo_italiano`) | **Sí, pero texto incoherente** | Título/descr dicen "hamburguesas" pero target real es `rec_completo_italiano` (`quest_serve_burgers.asset:16-20`). Completable porque completo italiano existe (unlockLevel 1). | **Baja** | Alinear texto con target o cambiar target a receta de hamburguesa real. |

## Misiones verificadas sin bloqueo de ciudad (OK)

| Misión | ¿Se puede completar? | Motivo (evidencia) | Gravedad | Corrección propuesta exacta |
|---|---|---|---|---|
| `story_01_abrir` (ServeCustomers, req 3, Lv1) | **Sí** | Evento `CustomerController.cs:1764` `TriggerQuestProgressMade(ServeCustomers,"",1)`. Sin ciudad. | Ninguna | — |
| `story_02_completo` (CookDishes `rec_completo_italiano`, req 3, Lv1) | **Sí** | Evento `CookingStation.cs:370`. Receta existe `rec_completo_italiano` unlock 1. | Ninguna | — |
| `story_06_reputacion` (ServeCustomers req 15, Lv3) | **Sí** | `CustomerController.cs:1764`. | Ninguna | — |
| `story_09_ampliar` (UnlockExpansion `exp_terrace`, Lv5) | **Sí** | `ExpansionManager.cs:210`; expansión en restaurante (`exp_terrace.asset`). | Ninguna | — |
| `story_11_maestria` (ReachTotalMasteryStars req 5, Lv6) | **Sí** | `RecipeMasteryManager.cs:320-321` emite `ReachTotalMasteryStars`. | Ninguna | — |
| `story_15_gran_cena` (ServeCustomers req 40, Lv9) | **Sí** | `CustomerController.cs:1764`. | Ninguna | — |
| `daily_01_serve_3` (Lv1) | **Sí** | ServeCustomers (`CustomerController.cs:1764`). Recompensa efectiva banda diaria 8.000 (FIX_PASS47 §6.1). | Ninguna | — |
| `daily_02_earn_5000` (EarnCoins 5000, Lv1) | **Sí** | EarnCoins se emite en `EconomyManager.cs:210` por `AddCoins` (ventas). | Ninguna | — |
| `daily_03_cook_completo` (Cook `rec_completo_italiano`, Lv1) | **Sí** | `CookingStation.cs:370`, receta unlock 1. | Ninguna | — |
| `daily_04_cook_pan_amasado` (Cook `rec_pan_amasado`, Lv1) | **Sí** | Receta unlock 1. | Ninguna | — |
| `daily_05_harvest_tomate` (Harvest `crop_tomate`, req 3, Lv1) | **Sí cond. a huerto** | Harvest evento `CropPlot.cs:244`. Además el sorteo diario la excluye si no hay `exp_crops` (`QuestManager.cs:1438,1469-1474`), evitando asignarla cuando no se puede cumplir. | Baja | Mantener filtro; considerar también filtrar por parcelas colocadas. |
| `daily_06_cook_ensalada` (Cook `rec_ensalada_chilena`, Lv1) | **Sí** | Receta existe (unlock 1). | Ninguna | — |
| `daily_07_serve_6` (Lv2) | **Sí** | ServeCustomers. | Ninguna | — |
| `daily_08_cook_sopaipillas` (Cook `rec_sopaipillas`, Lv3) | **Sí** | `rec_sopaipillas` unlock 3 (`Recipes/rec_sopaipillas.asset:31`), coincide con nivel de quest. | Ninguna | — |
| `daily_09_harvest_any` (Harvest any, req 4, Lv2) | **Sí cond. a huerto** | Filtrada si no hay `exp_crops` (`QuestManager.cs:1438`). Evento cosecha OK. | Baja | — |
| `daily_10_cook_ave_palta` (Cook `rec_ave_palta`, Lv3) | **Sí** | `rec_ave_palta` unlock 3. | Ninguna | — |
| `daily_11_earn_15000` (EarnCoins 15000, Lv4) | **Sí** | `EconomyManager.cs:210`. | Ninguna | — |
| `daily_12_serve_10` (ServeCustomers 10, Lv5) | **Sí** | `CustomerController.cs:1764`. | Ninguna | — |
| `quest_elena_01/02/03` (arco, Lv1/2/2) | **Sí** | `01` CollectIngredients `ing_lettuce` por MarketUI/PhoneShop (`MarketUI.cs:466,490`, `PhoneShopService.cs:428`); `02` CookDishes `rec_ensalada_chilena`; `03` CollectIngredients `ing_apple`. Aceptación por teléfono posible. | Media (texto ciudad en story) | Ajustar textos de story que mandan a ciudad. |
| `quest_tomas_01/02/03` (Lv2/2/3) | **Sí** | Cook `rec_pan_amasado`; Craft `craft_te` (`CraftingStation.cs:237/ApplianceWorkstation.cs:271`, craft existe); Cook `rec_hallulla`. | Ninguna | — |
| `quest_bruno_02/03` (Lv3/4) | **Sí** | Craft `craft_congelar_vacuno` existe; Cook `rec_churrasco_italiano` unlock 4. | Ninguna | — |
| `quest_sofia_01/02/03` (Lv4/4/5) | **Sí** | ServeCustomers; Craft `craft_chimichurri`; EarnCoins 350. | Ninguna | — |
| `quest_lucas_01/02/03` (Lv5/5/6) | **Sí** | BuyFurniture `table_bistro_small`/`kitchen_worktop` (`BuildManager.cs:738,1584`); UnlockExpansion `exp_crops` (`ExpansionManager.cs:210`). | Ninguna | — |
| `quest_marina_02/03` (Lv6/7) | **Sí** | Craft `craft_salsa_tartara`; Cook `rec_pescado_frito` unlock 7. | Ninguna | — |
| `quest_amelia_01/02/03` (Lv7/8/8) | **Sí** | BuyFurniture `table_round`; Cook `rec_cazuela_pollo` unlock 8; ServeCustomers 5. | Ninguna | — |
| `quest_earn_coins` (EarnCoins 500, secundaria) | **Sí** | `EconomyManager.cs:210`. Recompensa efectiva piso 8.000 (secundaria). | Ninguna | — |
| `quest_harvest_strawberries` (Harvest `crop_strawberry` 8) | **Condicional** | Requiere huerto/parcelas; no filtrada por `exp_crops` al no ser diaria gestionada. | Media | Añadir prereq de expansión/huerto o requiredLevel/gating. |
| `quest_elena_garden` (Harvest `crop_strawberry` 6) | **Condicional** | Igual que anterior. | Media | Igual. |
| `quest_tomas_flour` (Craft `craft_flour` 3) | **Sí** | Craft existe; molino en cocina base (R15). | Ninguna | — |
| `quest_bruno_grill` (Cook `rec_completo_italiano` 4) | **Sí** | Receta unlock 1. Texto menciona hamburguesas pero target es completo italiano. | Baja | Alinear texto/target. |
| `quest_amelia_kitchen` (Cook `rec_fries` 5) | **Sí** | `rec_fries` unlock 1; freidora en cocina base. | Ninguna | — |
| `quest_lucas_terrace` (UnlockExpansion `exp_terrace`) | **Sí** | `ExpansionManager.cs:210`. | Ninguna | — |
| `quest_sofia_prestige` (EarnCoins 600) | **Sí** | `EconomyManager.cs:210`. | Ninguna | — |
| `quest_marina_salmon` (Cook `rec_salmon_grill` 2, Lv9) | **Sí** | `rec_salmon_grill` unlock 9. | Ninguna | — |

## Notas de sistema (no son assets de misión)

- **Pedidos por teléfono:** no existen "misiones por teléfono" en `QuestSO`; los pedidos de la tienda telefónica son `PhoneShopOrder` (estado `EnCamino/ListoParaRetirar/Entregado`, `PhoneShopService.cs:180,321,401-471`, `PhoneShopModels.cs`). No requieren ciudad y no usan `QuestManager`.
- **Diarias de comerciante/tipo ciudad:** el pool diario actual (12 quests) no usa tipos mercantiles; además `IsCityBoundDailyQuest` + `SelectDailyQuests(..., cityAccessAllowed:false)` las excluiría (`QuestManager.cs:1423-1497`).
- **`CompleteMerchantMission`, `UnlockMerchantRecipe`, `ImproveMerchantRelationship`:** no tienen emisores de progreso en gameplay (solo definición/filtrado). Hoy ningún asset diario/mercante usa 13/14, pero `story_14_arcos` usa 12 y queda bloqueada.
- **Escala de recompensas:** las recompensas efectivas quedan cubiertas por `ChileEconomyPrices.ApplyQuestRewardBands` (FIX_PASS47 §6). Los assets muestran valores "antes" bajos; no se detecta desborde sobre banda tras escalado. Secundarias quedan en piso 8.000 (acordado como piso).

## Resumen ejecutivo

- **Imposibles de completar (código):** `story_14_arcos` (sin emisor `CompleteMerchantMission`), `quest_hist_02/08/14` (tipo `DescubrirRecetaExperimentando` con `targetID` de ingrediente, no `recipeID`).
- **Bloqueo narrativo por ciudad bloqueada (texto dirige a Vicuña):** `story_03/05/07/08/10/12/13` y textos de compra en `quest_bruno_01`, `quest_marina_01`.
- **Riesgo de diseño:** `story_04_huerta` pide cosecha en Lv2 sin gate explícito de huerto mientras `exp_crops` se desbloquea narrativamente en Lv6 (`quest_lucas_03`); diarias de cosecha sí están protegidas.
- **Sin hallazgos de evento incorrecto en cocina/servir/cosechar/ganar/comprar/craftear/expansión/maestría:** los emisores corresponden a los tipos usados. 

*Revisión estática, sin editar archivos del proyecto.*