# AUDITORÍA — MODO SOLO RESTAURANTE (`AUDIT_SOLO_RESTAURANTE`)

- **Fecha:** 2026-12-17
- **Modo:** Solo lectura sobre código, escenas y assets. No se editó código, escenas, sprites ni `.meta`. Este informe y la entrada al final de `Assets/_Projet/Documentation/AI_SESSION_LOG.md` son los únicos archivos escritos.
- **Escenario auditado:** el jugador nunca puede salir de `02_Restaurant` hacia `05_Vicuna` (la salida queda bloqueada con un aviso configurable de «Próximamente», por nivel o por flag).
- **Alcance de verificación:** revisión estática de scripts, ScriptableObjects (`.asset`), escenas YAML y pruebas EditMode existentes. Sin terminal ni ejecución de Unity: no se corrieron tests (`NOT_RUN`); los puntos no confirmables por lectura quedan marcados como **no verificado**.

---

## Resumen ejecutivo

1. **Ingredientes y recetas:** el catálogo de `PhoneShopService` vende todos los `IngredientSO` con `buyPrice > 0` y `preservationState != Descompuesto` (con filtro de nivel), y `BuildUI` expone todos los `FurnitureSO` (estaciones incluidas). Por tanto, **ningún ingrediente crudo ni receta automática depende de la ciudad**, salvo:
   - **`rec_pastel_choclo_abuela`** (`discoveryMode: 2`, Fragmentos): requiere 3 fragmentos y 2 de sus 3 pistas (`pastel_abue_02`, `pastel_abue_03`) solo existen en `05_Vicuna`; la cuarta pista depende de completar `quest_elena_03` (arco de mercader, ciudad). En modo solo restaurante queda **irrecolectable** (0/3).
   - Los 13 ingredientes con `buyPrice: 0` no se compran: son intermedios producibles en estaciones interiores (o subproductos experimentales). Sus cadenas de preparación se listan en la Sección 1.
   - Seis recetas marcadas `hiddenInV1: 1` están deshabilitadas para el flujo V1 (no auto-desbloqueo ni pedidos), independientemente de la ciudad.
2. **Misiones:** la cadena principal de 15 misiones de historia se **detiene en `story_03_elena`**: exige iniciar `quest_elena_01` y los 21 encargos de arco de mercaderes solo pueden aceptarse mediante diálogo con NPC / `VendorUI` en `05_Vicuna`. El generador de mensajes del teléfono (`VillageMessageService`) tiene un candidato para encargos de arco no aceptados, pero `QuestManager` nunca los carga en `activeQuests` antes de aceptarlos, por lo que ese canal no se activa en la práctica. Esto bloquea también `story_05` a `story_15`, `story_14_arcos` y todo el contenido de arcos/relaciones/actitudes.
3. **Expansiones y desbloqueos:** las 5 `ExpansionSO` (`exp_kitchen`, `exp_terrace`, `exp_crafting`, `exp_market`, `exp_crops`) se compran dentro de `02_Restaurant` con `ExpansionSign` + `ExpansionUI` (nivel + oro + estrellas de maestría). Los vendedores de ciudad no venden recetas ni muebles exclusivos; su stock de muebles/estaciones está duplicado en `BuildUI`. Lo único exclusivo de ciudad son los servicios narrativos de mercaderes, los fragmentos de `rec_pastel_choclo_abuela`, la interacción con NPCs/tiendas interiores y algunas comodidades/precios (p. ej. `crop_plot` a 50 en `vendor_sofia` frente a 2930 en `BuildUI`).
4. **Bloqueo actual de la puerta:** `RestaurantExitDoorTrigger` bloquea la salida únicamente si el tutorial no está completado (`RestaurantExitDoorTrigger.cs:44-59, 76-102`), con el texto `"Termina el tutorial para salir a Vicuña"` (`:16`). El tutorial puede saltarse desde `TutorialUI` (`SkipBtn` → `TutorialManager.SkipTutorial()` → `CompleteTutorial()`), por lo que hoy se puede salir sin completar la clase inicial. La puerta ya está serializada en `02_Restaurant.unity` sobre `Entrance_DoubleDoors` y también la agrega `RestaurantBootstrap` en tiempo de ejecución.
5. **Propuesta mínima:** extender `RestaurantExitDoorTrigger` con un modo de acceso a ciudad configurable (deshabilitado / bloqueado por nivel / bloqueado por flag de guardado) y su mensaje «Próximamente», preservando `IsExitAllowedByTutorial()` y los textos actuales por defecto; opcionalmente alinear `FastTravelStop`, persistir el flag en `SaveData` y actualizar/añadir pruebas EditMode. La Sección 5 detalla el orden exacto por archivo.

---

## 1. Ingredientes por receta desbloqueable (catálogo del teléfono / huerto interior)

### 1.1 Cómo se abastece el jugador en modo solo restaurante

| Fuente | Evidencia | Cobertura |
| :--- | :--- | :--- |
| Catálogo del teléfono | `PhoneShopService.GetCatalog()` (`Assets/_Projet/Scripts/Phone/PhoneShopService.cs:50-64`) carga todos los `IngredientSO` de `Resources/Ingredients` con `IsPurchasable`; `IngredientSO.IsPurchasable` (`Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs:118`) = `buyPrice > 0 && preservationState != Descompuesto`. | Todos los ingredientes con `buyPrice > 0`. |
| Filtro de nivel | `PhoneShopService.cs:127-131` (compra directa) y `:252-256` (carrito). | Un ingrediente de nivel alto no aparece comprable hasta alcanzar `unlockLevel`. |
| Entrega | `PhoneShopService.cs:66-96` (`GetFrozenDeliveryVariant`) puede sustituir por variante congelada según entrega. | No depende de la ciudad. |
| Progreso de misiones | `PhoneShopService.cs:191, 337` emiten progreso `CollectIngredients` al pedir/confirmar carrito; `TryClaim` (`:391-421`) no. | Los encargos `CollectIngredients` son satisfacibles por teléfono. |
| Muebles, estaciones y electrodomésticos | `BuildUI.cs:82-87, 244-248` carga todos los `FurnitureSO` de `Resources/Furniture`; `BuildManager.cs:945-1037` cablea estaciones (incluidas batidora, juguera, tostadora, hervidor, cafetera). | Todas las estaciones de cocina y decoraciones son comprables/colocables dentro del restaurante. |
| Huerto interior | 6 `CropPlot` en `02_Restaurant.unity` dentro de `Room_Huerto` (`expansionID: exp_crops`, `isUnlocked: 0`, bloqueador `Room_Huerto_LockedDoorBlocker` activo). | No es necesario para ingredientes: los 12 `CropSO` producen ingredientes con `buyPrice > 0` y por tanto comprables por teléfono. El huerto es necesario para misiones/tutorial que exigen *cosechar*. |

**Conclusión de abastecimiento:** los vendedores de ciudad (`vendor_elena`, `vendor_bruno`, `vendor_tomas`, `vendor_marina`, `vendor_condimentos`) ofrecen ingredientes que en su mayoría ya están en el catálogo telefónico; no se encontró ningún `IngredientSO` del stock de un vendedor que tenga `buyPrice: 0` o que esté excluido del teléfono. La ciudad no es la única fuente de ningún ingrediente crudo.

### 1.2 Los 13 ingredientes no comprables (`buyPrice: 0`) y sus cadenas interiores

`grep` sobre `Resources/Ingredients`: 13 assets con `buyPrice: 0`. Todos tienen cadena de producción en estaciones interiores o son subproductos de fallo/experimentación:

| Ingrediente (asset, línea) | Cómo se obtiene en modo solo restaurante | Receta que lo consume |
| :--- | :--- | :--- |
| `ing_agua_hervida` (`ing_agua_hervida.asset:50`) | `craft_hervir_agua` (`Resources/CraftingRecipes/craft_hervir_agua.asset`): `ing_agua_potable` → `ing_agua_hervida`. | `rec_te` (estación Hervidor, nivel 1) y `craft_te`. |
| `ing_masa_churrasca` (`ing_masa_churrasca.asset:38`) | `prep_amasar_churrasca` (estación 5 `MesaPreparacion`, nivel 6): `ing_flour` + `ing_agua_potable` + `ing_sal_mar`. | `prep_dorar_churrasca`. |
| `ing_churrasca_dorada` (`ing_churrasca_dorada.asset:38`) | `prep_dorar_churrasca` (estación 1 `Parrilla`, nivel 6): `ing_masa_churrasca` → `ing_churrasca_dorada`. | `rec_churrasca_queso_cabra` (Experimentación, nivel 7). |
| `ing_papaya_partida` (`ing_papaya_partida.asset:38`) | `prep_partir_papaya` (estación 5, nivel 4): `ing_papaya_entera` (`buyPrice: 70`, nivel 4) → `ing_papaya_partida`. | `prep_cortar_papaya`. |
| `ing_papaya_cortada` (`ing_papaya_cortada.asset:38`) | `prep_cortar_papaya` (estación 5, nivel 4): `ing_papaya_partida` → `ing_papaya_cortada`. | `prep_almibar_papaya`. |
| `ing_papaya_almibar` (`ing_papaya_almibar.asset:38`) | `prep_almibar_papaya` (estación 0 `Cocina`, nivel 4): `ing_papaya_cortada` + `ing_azucar` + `ing_agua_potable`. | `rec_dulce_papaya_elqui` (Experimentación, nivel 5; también recompensa de hito 5★ de reputación). |
| `ing_cabrito_guisado` (`ing_cabrito_guisado.asset:38`) | `prep_guisar_cabrito` (estación 0 `Cocina`, nivel 10): `ing_cabrito_crudo` (`buyPrice: 135`, nivel 10) + `ing_cebolla_picada` (`buyPrice: 19`) + `ing_caldo` (`buyPrice: 50`). | `rec_cabrito_al_jugo` (Experimentación, nivel 11). |
| `ing_comida_descompuesta` (`ing_comida_descompuesta.asset:38`) | Estado de deterioro (`preservationState: 4`, `Descompuesto`); no comprable, subproducto de mala conservación. | Sin receta objetivo; no bloquea recetas. |
| `ing_comida_quemada_experimental` (`:38`) | Subproducto de experimentación fallida. | No bloquea recetas. |
| `ing_masa_amorfa` (`:38`) | Subproducto de experimentación fallida. | No bloquea recetas. |
| `ing_masa_cruda_experimental` (`:38`) | Subproducto de experimentación fallida. | No bloquea recetas. |
| `ing_mezcolanza_experimental` (`:38`) | Subproducto de experimentación fallida. | No bloquea recetas. |
| `ing_plato_imperfecto_experimental` (`:38`) | Subproducto de experimentación fallida. | No bloquea recetas. |

Todas las estaciones requeridas por estas cadenas (`Cocina`, `Parrilla`, `MesaPreparacion`, `Hervidor`, etc.) se adquieren en `BuildUI` dentro del restaurante. No hay dependencia de la ciudad.

### 1.3 Recetas con descubrimiento especial, recetas ocultas V1 y recetas exclusivas de ciudad

| Receta | `discoveryMode` / `hiddenInV1` (archivo:línea) | ¿Alcanzable en solo restaurante? | Observación |
| :--- | :--- | :--- | :--- |
| `rec_cabrito_al_jugo` | `discoveryMode: 1` (Experimentación), `rec_cabrito_al_jugo.asset:40` | Sí | Cadena `ing_cabrito_guisado` interior (nivel 10/11). |
| `rec_churrasca_queso_cabra` | `discoveryMode: 1`, `rec_churrasca_queso_cabra.asset:40` | Sí | Cadena `ing_masa_churrasca` → `ing_churrasca_dorada` interior (nivel 6/7). |
| `rec_dulce_papaya_elqui` | `discoveryMode: 1`, `rec_dulce_papaya_elqui.asset:40` | Sí | Cadena papaya interior (nivel 4/5) y además recompensa de hito 5★ (`ReputationMilestones.cs:79-85`). |
| `rec_empanada_secreta_elqui` | `discoveryMode: 1`, `rec_empanada_secreta_elqui.asset:37` | Sí (experimentación) | No requiere ciudad. |
| `rec_pastel_choclo_abuela` | `discoveryMode: 2` (Fragmentos), nivel 10, `rec_pastel_choclo_abuela.asset:37` | **No — exclusiva de ciudad** | Ver 1.4. |
| `rec_apple_pie`, `rec_burger`, `rec_cazuela`, `rec_hotdog`, `rec_mote_con_huesillos`, `rec_pastel_de_choclo` | `hiddenInV1: 1` (`*.asset` líneas 37-43) | Deshabilitadas en V1 | Excluidas de auto-desbloqueo y pedidos (`RecipeManager.cs:79, 88, 135, 193, 211-222`). No es un problema de ciudad, sino de alcance V1. |

**Recetas recompensa de arcos de mercaderes:** las 21 recetas de recompensa de los arcos (`rec_ensalada_chilena`, `rec_humitas`, `rec_kuchen_de_manzana`, `rec_dobladitas`, `rec_roscas`, `rec_queque_chocolate`, `rec_chacarero`, `rec_carbonada`, `rec_lomito_italiano`, `rec_pebre`, `rec_milcao`, `rec_tomatican`, `rec_sopaipillas`, `rec_empanada_queso`, `rec_empanada_pino`, `rec_pescado_frito`, `rec_caldillo_de_congrio`, `rec_paila_marina`, `rec_arroz_con_leche`, `rec_leche_asada`, `rec_mote_con_huesillos`) son, salvo la última, recetas sin `discoveryMode` serializado (por defecto `Automatico = 0`, `RecipeSO.cs:31-37`) y sin `hiddenInV1`, por lo que se desbloquean por nivel aunque no se haga el arco. La excepción es `rec_mote_con_huesillos` (`hiddenInV1: 1`), que queda deshabilitada en V1. En consecuencia, la ciudad no impide cocinar esas recetas, pero sí impide recibirlas como recompensa temprana y todo el contenido narrativo del arco (Sección 2).

### 1.4 Único caso de receta estrictamente inalcanzable en solo restaurante: `rec_pastel_choclo_abuela`

- La receta exige `discoveryMode: 2` (Fragmentos), nivel 10 (`Resources/Recipes/rec_pastel_choclo_abuela.asset:37`).
- `RecipeDiscoveryWorldBootstrap.cs:42-71` crea las pistas:
  - `pastel_abue_01` (`clue_01_caja_pastel`): en `02_Restaurant` en `(6.0, 2.5)`, oculta hasta aceptar `quest_elena_01`. **Obtenible en solo restaurante** una vez aceptada la misión (aunque la aceptación de `quest_elena_01` es de ciudad; ver Sección 2), por lo que en la práctica también queda trabada.
  - `pastel_abue_02` (`clue_02_atril_elena`): **solo en `05_Vicuna`**.
  - `pastel_abue_03` (`clue_03_tarro_elena`, relación 2, horario 09:00-19:00): **solo en `05_Vicuna`**.
  - `clue_04_pista_mision` entrega `pastel_abue_04_quest` al completar `quest_elena_03` (arco de mercader, ciudad).
- Resultado: en modo solo restaurante el jugador no puede reunir 3 fragmentos → la receta **no se descubre**.

### 1.5 Notas sobre ingredientes y recetas en modo solo restaurante

- Los cultivos (`CropSO`) no son ingrediente exclusivo: todos sus ítems cosechados tienen `buyPrice > 0` y se compran en el teléfono. El bloqueo del huerto (`exp_crops`) afecta a **cosechar** (tutorial, `story_04_huerta`, diarias de cosecha y dos secundarias), no a la disponibilidad de ingredientes para recetas.
- Existe un posible atajo no canónico para cosechar sin desbloquear `exp_crops`: comprar `crop_plot` (`cost: 2930`, `category: 4`, `allowedZones` Exterior/Farming, `unlockLevel: 1`) desde `BuildUI` y colocarlo en una celda exterior de la grilla de construcción. `GridManager` tiene 32×24 celdas con `isUnlocked = true` por defecto (`GridManager.cs:23, 80-104`) y `BuildManager` valida zona/espacio/navegación (`BuildManager.cs:542-550`). **No verificado en juego**; no debe considerarse camino canónico. El vendedor de ciudad `vendor_sofia` lo vende a 50, pero esa diferencia de precio no lo hace exclusivo.

---

## 2. Misiones (`QuestSO`) que requieren ciudad / NPC / evento de plaza

### 2.1 Misiones de historia (15, categoría 0) — bloqueo de la progresión principal

Cadena secuencial con prerrequisitos (`Resources/Quests/story_*.asset`):

| # | Misión | Objetivo | Requisito de ciudad / bloqueo en solo restaurante |
| :--- | :--- | :--- | :--- |
| 1 | `story_01_abrir` | Servir 3 clientes | No. |
| 2 | `story_02_completo` | Cocinar `rec_completo_italiano` ×3 | No. |
| 3 | `story_03_elena` | `StartMerchantMission` → `quest_elena_01` | **SÍ — BLOQUEO DURO.** `quest_elena_01` es un encargo de arco de mercader y solo se acepta en ciudad (ver 2.2). |
| 4 | `story_04_huerta` | Cosechar `crop_tomate` ×4, nivel 2 | No es exclusivo de ciudad, pero requiere huerto desbloqueado (`exp_crops`, comprable dentro del restaurante si se cumple nivel 2 + 30 000 + 1★). Si no se desbloquea, bloquea. |
| 5 | `story_05_tomas` | `StartMerchantMission` → `quest_tomas_01` | **SÍ — ciudad** (aceptación de arco). |
| 6 | `story_06_reputacion` | Servir 15 clientes | No. |
| 7 | `story_07_bruno` | `StartMerchantMission` → `quest_bruno_01` | **SÍ — ciudad**. |
| 8 | `story_08_sofia` | `StartMerchantMission` → `quest_sofia_01` | **SÍ — ciudad**. |
| 9 | `story_09_ampliar` | `UnlockExpansion` `exp_terrace` | No (comprable en restaurante). |
| 10 | `story_10_lucas` | `StartMerchantMission` → `quest_lucas_01` | **SÍ — ciudad**. |
| 11 | `story_11_maestria` | Alcanzar 5 estrellas de maestría totales | No (cocina interior). |
| 12 | `story_12_marina` | `StartMerchantMission` → `quest_marina_01` | **SÍ — ciudad**. |
| 13 | `story_13_amelia` | `StartMerchantMission` → `quest_amelia_01` | **SÍ — ciudad**. |
| 14 | `story_14_arcos` | Completar 3 misiones de mercader (`CompleteMerchantMission` ×3) | **SÍ — ciudad**. |
| 15 | `story_15_gran_cena` | Servir 40 clientes | No (pero queda detrás de todo lo anterior). |

**Conclusión:** la progresión principal se detiene en **`story_03_elena`** (y por cadena, `story_05` a `story_15` quedan inalcanzables). `story_04_huerta` no es un bloqueo de ciudad, pero sí depende de `exp_crops`; conviene tenerlo presente porque el tutorial también empuja a cosechar.

### 2.2 Arcos de mercaderes (21 misiones, categoría 1, `isPartOfArc: 1`)

**Mecanismo de aceptación (clave del bloqueo):**

- `QuestManager.CanAcceptArcQuest` (`Assets/_Projet/Scripts/Managers/QuestManager.cs:435-478`) valida orden, actitud y nivel.
- `QuestManager.AcceptArcQuest` (`QuestManager.cs:483-506`) marca `isAccepted = true` y dispara `StartMerchantMission`.
- La aceptación se invoca desde la UI de ciudad: `NPCConversationDialogueUI.OnAcceptQuestClicked` (`NPCConversationDialogueUI.cs:424-440`) y `VendorUI` (`VendorUI.cs:761-796`).
- `PhoneMessageUI.OnAcceptQuestClicked` (`PhoneMessageUI.cs:739-769`) también puede aceptar si el mensaje trae `linkedQuestId`. Pero `VillageMessageService.GenerateMessageFromEvents` candidato #4 (`VillageMessageService.cs:533-554`) recorre `QuestManager.Instance.activeQuests` buscando `isPartOfArc && !isAccepted`; y `QuestManager.LoadQuests` (`QuestManager.cs:918-927`) **no agrega a `activeQuests` encargos de arco no aceptados**, `CollectEligibleQueuedQuests` (`QuestManager.cs:734`) los excluye y `AcceptArcQuest` los marca aceptados. Por tanto, en la práctica **los mensajes del teléfono no llevan `linkedQuestId` de arcos de mercader** y la aceptación de arcos solo ocurre en ciudad. (Si en el futuro se corrigiera ese candidato para recorrer todas las misiones del arco, el teléfono podría convertirse en canal de aceptación; hoy no lo es.)

**Contenido de los 21 encargos** (todos los objetivos mecánicos son realizables dentro del restaurante: `CollectIngredients` vía teléfono, cocinar, `CraftItems`, servir, `BuyFurniture`, `UnlockExpansion`, `EarnCoins`; lo inaccesible es aceptarlos y la narrativa/actitud/relación):

| Mercader | Misiones (_01 → _02 → _03) | Objetivos y nivel mínimo | Actitud requerida en _03 | Recompensa de receta |
| :--- | :--- | :--- | :--- | :--- |
| Elena | `quest_elena_01` "La caja justa" | `CollectIngredients ing_lettuce` ×3, nivel 1 | — | `rec_ensalada_chilena` |
| Elena | `quest_elena_02` "Antes de que se eche a perder" | Cocinar `rec_ensalada_chilena` ×1, nivel 2 | — | `rec_humitas` |
| Elena | `quest_elena_03` "La lista compartida" | `CollectIngredients ing_apple` ×3, nivel 2 | Actitud 1 (Curioso) | `rec_kuchen_de_manzana` |
| Tomás | `quest_tomas_01` "La primera hornada" | Cocinar `rec_pan_amasado` ×1, nivel 2 | — | `rec_dobladitas` |
| Tomás | `quest_tomas_02` "Una once con horario" | `CraftItems craft_te` ×2, nivel 2 | — | `rec_roscas` |
| Tomás | `quest_tomas_03` "Promesas anotadas" | Cocinar `rec_hallulla` ×3, nivel 3 | Actitud 2 (Acogedor) | `rec_queque_chocolate` |
| Bruno | `quest_bruno_01` "Corte y cuenta" | `CollectIngredients ing_carne_vacuno` ×2, nivel 3 | — | `rec_chacarero` |
| Bruno | `quest_bruno_02` "La cadena de frío" | `CraftItems craft_congelar_vacuno` ×1, nivel 3 | — | `rec_carbonada` |
| Bruno | `quest_bruno_03` "El pedido difícil" | Cocinar `rec_churrasco_italiano` ×1, nivel 4 | Actitud 0 (Pragmático) | `rec_lomito_italiano` |
| Sofía | `quest_sofia_01` "El pedido no es un número" | Servir 3 clientes, nivel 4 | — | `rec_pebre` |
| Sofía | `quest_sofia_02` "Un error recuperable" | `CraftItems craft_chimichurri` ×1, nivel 4 | — | `rec_milcao` |
| Sofía | `quest_sofia_03` "Lo que se ve al final" | `EarnCoins` 350, nivel 5 | Actitud 1 (Curioso) | `rec_tomatican` |
| Lucas | `quest_lucas_01` "La mesa atravesada" | `BuyFurniture table_bistro_small` ×1, nivel 5 | — | `rec_sopaipillas` |
| Lucas | `quest_lucas_02` "Cada cosa a su escala" | `BuyFurniture kitchen_worktop` ×1, nivel 5 | — | `rec_empanada_queso` |
| Lucas | `quest_lucas_03` "Una mejora con sentido" | `UnlockExpansion exp_crops` ×1, nivel 6 | Actitud 0 (Pragmático) | `rec_empanada_pino` |
| Marina | `quest_marina_01` "Dos maneras correctas" | `CollectIngredients ing_salmon` ×2, nivel 6 | — | `rec_pescado_frito` |
| Marina | `quest_marina_02` "Preparar antes de prender" | `CraftItems craft_salsa_tartara` ×1, nivel 6 | — | `rec_caldillo_de_congrio` |
| Marina | `quest_marina_03` "La versión del barrio" | Cocinar `rec_pescado_frito` ×2, nivel 7 | Actitud 0 (Pragmático) | `rec_paila_marina` |
| Amelia | `quest_amelia_01` "Listo el espacio" | `BuyFurniture table_round` ×1, nivel 7 | — | `rec_arroz_con_leche` |
| Amelia | `quest_amelia_02` "Se acabó el ingrediente" | Cocinar `rec_cazuela_pollo` ×1, nivel 8 | — | `rec_leche_asada` |
| Amelia | `quest_amelia_03` "Que quede tiempo para conversar" | Servir 5 clientes, nivel 8 | Actitud 2 (Acogedor) | `rec_mote_con_huesillos` (hiddenInV1) |

#### Matiz importante sobre la narrativa vs. la mecánica
`quest_bruno_01` y `quest_marina_01` mencionan en su texto comprar en carnicería/pescadería, pero su objetivo es `CollectIngredients`, que también progresa comprando por teléfono (`PhoneShopService.cs:191/337`). La dependencia de ciudad de estos encargos es **la aceptación/entrega narrativa con el mercader**, no la obtención del ingrediente. Todas las recompensas de receta son auto-desbloqueables por nivel salvo `rec_mote_con_huesillos` (deshabilitada en V1), así que el bloqueo afecta sobre todo a historia, contenido de arcos, relación/actitud de mercaderes y recompensas tempranas.

### 2.3 Misiones diarias (12, categoría 2)

`quest_daily_*` / `Resources/Quests/Daily/daily_*.asset`; selección por nivel en `QuestManager.SelectDailyQuests` (`QuestManager.cs:1321-1358`); cierre de racha/bono en `TryAdvanceDailyStreak` (`QuestManager.cs:1521-1569`).

| Misión | Objetivo | Nivel | Solo restaurante |
| :--- | :--- | :--- | :--- |
| `daily_01_serve_3` | Servir 3 | 1 | Sí |
| `daily_02_earn_5000` | Ganar 5 000 | 1 | Sí |
| `daily_03_cook_completo` | Cocinar `rec_completo_italiano` ×2 | 1 | Sí |
| `daily_04_cook_pan_amasado` | Cocinar `rec_pan_amasado` ×2 | 1 | Sí |
| `daily_05_harvest_tomate` | Cosechar `crop_tomate` ×3 | 1 | **No sin huerto** (`exp_crops`); no es ciudad, pero es inaccesible con el huerto bloqueado. |
| `daily_06_cook_ensalada` | Cocinar `rec_ensalada_chilena` ×2 | 1 | Sí |
| `daily_07_serve_6` | Servir 6 | 2 | Sí |
| `daily_08_cook_sopaipillas` | Cocinar `rec_sopaipillas` ×3 | 3 | Sí |
| `daily_09_harvest_any` | Cosechar 4 cualquiera | 2 | **No sin huerto** (mismo caso). |
| `daily_10_cook_ave_palta` | Cocinar `rec_ave_palta` ×2 | 3 | Sí |
| `daily_11_earn_15000` | Ganar 15 000 | 4 | Sí |
| `daily_12_serve_10` | Servir 10 | 5 | Sí |

**Efecto:** si el sorteo diario incluye `daily_05` o `daily_09` antes de desbloquear `exp_crops`, el jugador no puede completar las 3 diarias ni mantener el bono/racha. No bloquea la historia, pero sí la economía diaria. Con `exp_crops` desbloqueado (`ExpansionSign` + `ExpansionUI`) ambas son realizables en el huerto interior.

### 2.4 Misiones secundarias (11, categoría 3 por defecto)

No tienen `category` serializado → `QuestSO.QuestCategory.Secundaria` (`QuestSO.cs:118`); `QuestManager.cs:725-795` las encola automáticamente (hasta 3 activas) y están disponibles desde nivel 1 si no tienen prerrequisitos.

| Misión | Objetivo | Dependencia en solo restaurante |
| :--- | :--- | :--- |
| `quest_amelia_kitchen` | Cocinar `rec_fries` ×5 | No |
| `quest_bake_pizzas` | Cocinar `rec_pizza` ×3 | No |
| `quest_bruno_grill` | Cocinar `rec_completo_italiano` ×4 | No |
| `quest_earn_coins` | Ganar 500 | No |
| `quest_elena_garden` | Cosechar `crop_strawberry` ×6 | **Requiere huerto** (`exp_crops`); no ciudad, pero no cosechable con huerto bloqueado. |
| `quest_harvest_strawberries` | Cosechar `crop_strawberry` ×8 | **Requiere huerto** (mismo caso). |
| `quest_lucas_terrace` | Desbloquear `exp_terrace` | No (comprable en restaurante). |
| `quest_marina_salmon` | Cocinar `rec_salmon_grill` ×2 | No |
| `quest_serve_burgers` | Cocinar `rec_completo_italiano` ×5 | No |
| `quest_sofia_prestige` | Ganar 600 | No |
| `quest_tomas_flour` | `CraftItems craft_flour` ×3 | No |

`VillageMessageService` está presente también en `02_Restaurant` (`RestaurantBootstrap.cs:279-282`) y los mensajes sin `linkedQuestId` de arco son accesibles desde el teléfono; solo los mensajes ligados a aceptación de arcos dependen del problema descrito en 2.2.

### 2.5 Resumen de bloqueos de misión

| Bloqueo | Tipo | Misiones afectadas |
| :--- | :--- | :--- |
| Aceptación de encargos de arco solo por NPC/`VendorUI` en `05_Vicuna` | **Duro de ciudad** | `story_03_elena`, `story_05_tomas`, `story_07_bruno`, `story_08_sofia`, `story_10_lucas`, `story_12_marina`, `story_13_amelia`, `story_14_arcos` y, por cadena, `story_15_gran_cena`; los 21 `quest_*_01..03`. |
| Fragmentos `pastel_abue_02/03/04` y `clue_04_pista_mision` | **Duro de ciudad** | `rec_pastel_choclo_abuela` (receta, no misión). |
| Huerto bloqueado (`exp_crops` no comprado) | Blando (comprable en restaurante) | Tutorial paso 0, `story_04_huerta`, `daily_05`, `daily_09`, `quest_elena_garden`, `quest_harvest_strawberries`. |

---

## 3. Desbloqueos y expansiones que solo se compran en la ciudad

### 3.1 Expansiones (`ExpansionSO`) — todas comprables dentro del restaurante

| Expansión | Nivel | Coste | Estrellas | `targetZone` | Evidencia |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `exp_kitchen` | 2 | 47 630 | 2★ | 0 | `Resources/Expansions/exp_kitchen.asset` |
| `exp_terrace` | 2 | 35 910 | 1★ | 6 | `Resources/Expansions/exp_terrace.asset` |
| `exp_crafting` | 4 | 22 030 | 6★ | 5 | `Resources/Expansions/exp_crafting.asset` |
| `exp_market` | 5 | 55 160 | 12★ | 4 | `Resources/Expansions/exp_market.asset` |
| `exp_crops` | 2 | 30 000 | 1★ | 3 (Farming) | `Resources/Expansions/exp_crops.asset` |

- `ExpansionManager.ApplyInitialLockState` (`Assets/_Projet/Scripts/Managers/ExpansionManager.cs:55-67`) bloquea las zonas de expansión al inicio.
- `ExpansionManager.CanUnlockExpansion` (`ExpansionManager.cs:91-131`) solo comprueba nivel del restaurante, oro y estrellas de maestría; `UnlockExpansion` (`:168-211`) descuenta oro y emite progreso `UnlockExpansion` para misiones. Sin dependencia de ciudad.
- En `02_Restaurant.unity` existen 4 carteles `ExpansionSign` (`ExpansionSign_exp_crops`, `_terrace`, `_crafting`, `_market` en líneas 3243, 5669, 11031 y 20048) y un `ExpansionUI` (línea 14528). `ExpansionSign.Interact()` busca `ExpansionUI` con `FindAnyObjectByType<ExpansionUI>(FindObjectsInactive.Include)` y llama `ui.Open(expansionData)` (`ExpansionSign.cs:70-83`). El `Room_Huerto` está bloqueado inicialmente (`isUnlocked: 0`, `Room_Huerto_LockedDoorBlocker`) y se abre al desbloquear `exp_crops` (`RestaurantExpansionRoom`).
- **Nota:** no se localizó un `ExpansionSign` para `exp_kitchen` en la búsqueda de la escena (solo hay 4 carteles). No se determinó si `exp_kitchen` es contenido legacy o si se desbloquea por otra vía; **punto pendiente de verificación**. No es una dependencia de ciudad, pero conviene revisarlo si se espera que las 5 expansiones sean comprables.
- **Ninguna expansión es exclusiva de ciudad.**

### 3.2 Catálogo de vendedores de ciudad frente a `BuildUI`

Revisión de `Resources/Vendors/*.asset` y `VendorController.cs`:

| Vendedor | Stock | ¿Exclusivo de ciudad? |
| :--- | :--- | :--- |
| `vendor_elena` | `ing_strawberry`, `ing_lemon`, `ing_watermelon`, `ing_apple`, `ing_potato`, `ing_banana`, `ing_blueberry`, `ing_lettuce` | No: ingredientes con `buyPrice > 0` disponibles por teléfono. |
| `vendor_bruno` | `ing_carne_vacuno`, `ing_carne_cerdo`, `ing_carne_pollo`, `ing_vienesa`, `ing_bacon`, `ing_egg` | No. |
| `vendor_tomas` | `ing_bread`, `ing_cheese`, `ing_leche`, `ing_arroz`, `ing_flour`, `ing_polvo_hornear`, `ing_levadura`, `ing_chocolate`, `ing_walnut` | No. |
| `vendor_marina` | `ing_salmon`, `ing_nori` | No. |
| `vendor_condimentos` | `ing_oregano_elqui`, `ing_comino_molido`, `ing_aji_color`, `ing_sal_mar` | No. |
| `vendor_amelia` | Estaciones: `station_cocina`, `station_parrilla`, `station_horno`, `station_horno_industrial`, `station_microondas`, `station_congelador`, `station_freidora`, `station_refrigerador`, `station_fregadero`, `door_kitchen_steel` | No: mismos `FurnitureSO` en `BuildUI` (`BuildUI.cs:244-248`). |
| `vendor_lucas` | Muebles/puertas: `table_wood`, `chair_wood`, `counter_delivery`, `door_kitchen_wood`, `door_kitchen_rustic`, `door_kitchen_bistro`, `door_kitchen_steel`, `door_restaurant_double` | No: mismos `FurnitureSO` en `BuildUI`. |
| `vendor_sofia` | `crop_plot` a 50 | No exclusivo: `crop_plot.asset` está en `BuildUI` a 2930 (diferencia de precio, no exclusividad). |

Los vendedores de ciudad están regulados por horario (`VendorController.cs:302-303`, `VendorBuilding.IsTradingOpen`; `VendorScheduleController` 06:00-20:30 según R21) y solo operan en `05_Vicuna`; pero ningún ítem de su stock es la única forma de obtenerlo en modo solo restaurante.

### 3.3 Desbloqueos realmente dependientes de ciudad

| Elemento | Evidencia | Impacto en solo restaurante |
| :--- | :--- | :--- |
| Aceptación de encargos de arco y relación/actitud/chapters de mercaderes | `QuestManager.cs:435-518`; `NPCConversationDialogueUI.cs:424-440`; `VendorUI.cs:761-796`; `PhoneMessageUI.cs:739-769`; `VillageMessageService.cs:533-554` | Todo el contenido de arcos de mercaderes y las misiones de historia 3, 5, 7, 8, 10, 12, 13 y 14. |
| Fragmentos de `rec_pastel_choclo_abuela` | `RecipeDiscoveryWorldBootstrap.cs:42-71` (`pastel_abue_02/03` solo en `05_Vicuna`; `clue_04_pista_mision` con `quest_elena_03`) | Receta inalcanzable. |
| Tiendas interiores (`04_ShopInterior`) y compra física con `NPC_Merchant` | `ShopTransitionManager`, `VendorUI`, `MarketUI` | Canal de comercio físico inaccesible; el teléfono (`PhoneUIController.ShowShop` / `PhoneShopService`) cubre ingredientes y `BuildUI` cubre mobiliario/estaciones. |
| Viaje rápido urbano (`FastTravelStop`) | `FastTravelStop.cs:71-74`, `TutorialLockedMessage` línea 22 | Sin ciudad no se usa; no afecta al restaurante. |
| Comodidad de precios: `crop_plot` a 50 en `vendor_sofia` | Stock de `vendor_sofia` frente a `crop_plot.asset` (`cost: 2930`) | No bloquea; `BuildUI` lo ofrece más caro. |

No se encontró ningún `ExpansionSO`, receta (fuera de `rec_pastel_choclo_abuela`), mueble, estación o ingrediente crudo que sea exclusivo de la ciudad.

---

## 4. Bloqueo actual de salida a Vicuña y condición/texto para «Próximamente»

### 4.1 Estado actual del bloqueo por tutorial

| Elemento | Archivo:línea | Detalle |
| :--- | :--- | :--- |
| Componente de puerta | `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:14-118` | `IInteractable` sobre `Entrance_DoubleDoors`; serializado en `02_Restaurant.unity` (componente en líneas 2640-2643: `defaultCitySpawn: {x: 0, y: -1.25, z: 0}`, `entryGraceSeconds: 0.6`, `blockedToastCooldown: 1.5`; objeto `Entrance_DoubleDoors` en línea 2484). |
| Texto actual de bloqueo | `RestaurantExitDoorTrigger.cs:16` | `public const string TutorialBlockedMessage = "Termina el tutorial para salir a Vicuña";` |
| Prompt | `RestaurantExitDoorTrigger.cs:29-31` | Si `IsExitAllowedByTutorial()` es true: `"Salir a Vicuña\n[Tocar]"`; si no, `TutorialBlockedMessage`. |
| Condición tutorial | `RestaurantExitDoorTrigger.cs:44-59` | `IsExitAllowedByTutorial()`: si existe `TutorialManager.Instance` → `!tm.isTutorialActive || tm.currentStep == TutorialStep.Completed`; si no, `SaveManager.Instance.CurrentSave.tutorialCompleted`; si no, `PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1`. |
| Intento de salida | `RestaurantExitDoorTrigger.cs:76-102` | `TryExitToVicuna(out blockedReason)`: si `!IsExitAllowedByTutorial()` asigna `blockedReason = TutorialBlockedMessage`, llama `ShowBlockedFeedback()` y retorna false. Si se permite, guarda partida, libera clientes y llama `ShopTransitionManager.ExitRestaurantToVicuna(...)`. |
| Feedback | `RestaurantExitDoorTrigger.cs:104-117` | Texto flotante amarillo `(1, 0.85, 0.35)` + `AudioManager.PlayButtonClick()` con cooldown `blockedToastCooldown`. |
| Disparadores | `RestaurantExitDoorTrigger.cs:61-71` | `Interact()` y `OnTriggerEnter2D` con tag `Player` y gracia `entryGraceSeconds`. |
| Alta en bootstrap | `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:1797-1816` | Agrega `RestaurantExitDoorTrigger` si falta (con `entryGraceSeconds`/`blockedToastCooldown`). |
| Serialización en builder | `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.SceneSplitR1.cs:505-523` | Configura el componente en la escena dividida. |
| Reutilización en ciudad | `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:22, 71-74, 124-175` | `IsUnlockedByTutorial()` delega en `RestaurantExitDoorTrigger.IsExitAllowedByTutorial()`; mensaje propio `"Termina el tutorial para usar los paraderos de Vicuña"` (línea 22). |
| Tutorial saltable | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:10-18, 148-164, 193-210`; `TutorialUI.cs:337-397` | Pasos: `HarvestFirstCrop=0`, `CookFirstDish=1`, `ServeCustomer=2`, `ExplainMarketAndFarming=3`, `ExplainQuestsAndFinish=4`, `Completed=5`. `SkipBtn` ("Saltar ✕") llama `tm.SkipTutorial()` → `CompleteTutorial()` (fija `tutorialCompleted = true`, PlayerPrefs = 1, recompensa 50 monedas/25 XP). Por eso el bloqueo actual no es una cárcel permanente: se puede saltar el tutorial y salir. |
| Paso inicial de cosecha | `TutorialManager.cs:174-191` (mensajes) y `:86-117` (eventos) | El paso 0 espera `OnCropHarvested`; el huerto canónico está bloqueado hasta `exp_crops`. El jugador puede saltar el tutorial; el paso no es un deadlock permanente, pero sí una fricción de onboarding. |
| Datos de guardado | `SaveData.cs:256` (`level`), `:275` (`hasStartedGame`), `:283` (`prologueCompleted`), `:355` (`unlockedExpansions`), `:365` (`currentSceneName`), `:372` (`tutorialCompleted`) | No existe hoy un flag de desbloqueo de ciudad. |

**Pruebas existentes que fijan el comportamiento actual:**

- `Assets/_Projet/Scripts/Core/Editor/SceneSplitR1EditModeTests.cs:216-248` (`RestaurantExitDoor_BlockedBeforeTutorialCompleted_AllowedAfterTutorialCompleted`): espera `TryExitToVicuna` falso con `TutorialManager` activo, `blockedReason == RestaurantExitDoorTrigger.TutorialBlockedMessage` (línea 235) y `IsExitAllowedByTutorial()` verdadero al completar el tutorial. Referencias a objetos de escena en `:111-123`.
- `Assets/_Projet/Scripts/Core/Editor/VicunaCity2026EditModeTests.cs:450-506`: pruebas de `FastTravelStop` (comprobación en línea 506). Cualquier cambio de gate debe mantener compatibilidad o actualizar estas expectativas.
- Otras pruebas mencionadas en la revisión del repositorio y que deben re-ejecutarse tras el cambio (no modificadas): `FirstSessionFlowTests.cs`, `TutorialToStoryEditModeTests.cs`, `GameplayMasterQA25Tests.cs`.

### 4.2 Condición y texto necesarios para un bloqueo configurable de «Próximamente»

Se requiere que el bloqueo de ciudad sea **independiente del tutorial** y configurable por **nivel**, por **flag** o **desactivado** (comportamiento actual), con mensaje propio «Próximamente». Condición recomendada:

1. **Campos serializables nuevos en `RestaurantExitDoorTrigger`** (con valores por defecto que preserven el comportamiento actual):
   - `public enum CityAccessLockMode { None, ComingSoon, RequireLevel, RequireFlag, RequireLevelAndFlag }` (o equivalentes).
   - `public CityAccessLockMode cityAccessLockMode = CityAccessLockMode.None;`
   - `[Min(1)] public int cityRequiredLevel = 1;`
   - `public string cityUnlockFlagKey = "";` (clave lógica del flag; valor por defecto vacío = no exigir flag).
   - `public const string ComingSoonMessage = "Próximamente: Vicuña aún no está disponible";` (texto ajustable si el usuario prefiere otra redacción; se sugiere exactamente `"Próximamente"` como prefijo inequívoco).
2. **Nuevo método estático/público de evaluación**:
   - `public static bool IsCityAccessAllowed(out string blockedReason)` (o `IsCityUnlocked()` + `GetCityBlockedReason()`).
   - Orden de precedencia propuesto:
     1. Si el tutorial no está completo/permitido (`!IsExitAllowedByTutorial()`): `blockedReason = TutorialBlockedMessage`. Se mantiene la compatibilidad con `SceneSplitR1EditModeTests` y con el flujo de onboarding.
     2. Si el tutorial está permitido pero el modo de bloqueo de ciudad no se cumple:
        - `ComingSoon`: siempre bloqueado mientras el modo sea ese.
        - `RequireLevel`: bloqueado si `save.level < cityRequiredLevel` (o nivel 1 si no hay save).
        - `RequireFlag`: bloqueado si el flag `cityUnlockFlagKey` no está activo (por ejemplo, `SaveData` nuevo `cityUnlocked` o un flag de misión/expansión).
        - `RequireLevelAndFlag`: bloqueado si falla nivel **o** flag.
        - `blockedReason = ComingSoonMessage`.
     3. Si pasa ambos: permitido; `blockedReason = string.Empty`.
   - `IsExitAllowedByTutorial()` se conserva tal cual para no romper `FastTravelStop` ni las pruebas existentes. Se puede añadir `IsCityAccessAllowed()` que combine tutorial + gate de ciudad, y hacer que `TryExitToVicuna`, `InteractionPrompt` y `ShowBlockedFeedback` usen el nuevo método.
   - Alternativa si se prefiere que «Próximamente» aparezca desde el primer segundo (incluso antes de completar el tutorial): invertir el orden de precedencia (ciudad primero, tutorial después). Debe decidirse explícitamente; el orden 1→2 conserva los textos actuales en partidas nuevas y vuelve el mensaje de ciudad visible en cuanto el tutorial se completa o se salta.
3. **Cambios de presentación asociados**:
   - `InteractionPrompt`: si `!IsCityAccessAllowed(out reason)` devolver `reason`; si no, el prompt actual `"Salir a Vicuña\n[Tocar]"`.
   - `TryExitToVicuna`: usar `IsCityAccessAllowed(out blockedReason)`; en bloqueo, mostrar `blockedReason` (no siempre `TutorialBlockedMessage`) y feedback flotante con ese texto.
   - `ShowBlockedFeedback(string message)` para parametrizar el texto mostrado; conservar cooldown y sonido.
4. **Persistencia del flag (solo si el modo `RequireFlag`/`RequireLevelAndFlag` se usa)**:
   - Añadir en `SaveData.cs` (junto a los campos de escena/tutorial, líneas 363-373) un campo booleano con valor por defecto seguro para saves antiguos, p. ej. `public bool cityUnlocked = false;` o un método `HasCityUnlockFlag(string key)` que consulte `cityUnlocked` / `unlockedExpansions` / misión completada. No requiere subir `saveVersion` si el valor por defecto conserva el comportamiento; documentar la compatibilidad con saves antiguos.
   - Si el desbloqueo por nivel se gestiona sin flag, basta `save.level` (ya existe, `SaveData.cs:256`) y no hace falta tocar `SaveData.cs`.
5. **Escena y bootstrap**:
   - Definir el modo por defecto en la escena `02_Restaurant.unity` (componente `RestaurantExitDoorTrigger` en `Entrance_DoubleDoors`, líneas 2640-2643) y/o en los puntos de alta (`RestaurantBootstrap.cs:1797-1816` y `PlazaCompositionBuilder.SceneSplitR1.cs:505-523`). Mientras no se edite la escena, los campos nuevos toman sus valores por defecto (`None`), preservando el comportamiento actual hasta que se configure explícitamente el bloqueo.
   - Si se quiere que el cartel de la puerta o el prompt muestren el texto «Próximamente» sin editar la escena, puede configurarse por código en `RestaurantBootstrap` o mediante un ScriptableObject de configuración; la opción mínima es serializar los campos en el componente ya presente.

---

## 5. Propuesta mínima ordenada (archivo → cambio)

Orden pensado para que cada paso sea compilable, reversible y con el mínimo de archivos. **Nada de esto fue aplicado en esta auditoría.**

| Orden | Archivo | Cambio mínimo propuesto | Riesgo / pruebas |
| :--- | :--- | :--- | :--- |
| 1 | `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs` | Agregar `enum CityAccessLockMode` y campos serializables `cityAccessLockMode = None`, `cityRequiredLevel = 1`, `cityUnlockFlagKey = ""`; constante `ComingSoonMessage = "Próximamente: Vicuña aún no está disponible"`; método `IsCityAccessAllowed(out string blockedReason)` con precedencia tutorial → gate de ciudad; conservar `TutorialBlockedMessage` e `IsExitAllowedByTutorial()`. Actualizar `InteractionPrompt`, `TryExitToVicuna` y `ShowBlockedFeedback(string)` para usar el motivo real. Si se requiere flag y no existe en `SaveData`, evaluar `SaveData.cityUnlocked` (o un predicado estático configurable) con valor por defecto `false`. | Bajo si los valores por defecto son `None` (comportamiento actual intacto). Mantener firma de `IsExitAllowedByTutorial()` y `TryExitToVicuna(out string)` para no romper llamadas ni pruebas. |
| 2 | `Assets/_Projet/Scripts/Urban/FastTravelStop.cs` | (Opcional, coherencia) Reutilizar el nuevo helper de acceso a ciudad en `IsUnlockedByTutorial()`/`InteractionPrompt`, o dejar el texto propio de paraderos si la ciudad está totalmente inaccesible. No es imprescindible para el bloqueo de la puerta. | Bajo. Pruebas de `VicunaCity2026EditModeTests.cs:450-506` deben seguir pasando. |
| 3 | `Assets/_Projet/Scripts/Save/SaveData.cs` | (Solo si se usa desbloqueo por flag) añadir `public bool cityUnlocked = false;` cerca de `tutorialCompleted` (`SaveData.cs:372`), con valor por defecto compatible con saves antiguos. Si el desbloqueo es solo por nivel, **omitir este paso**. | Muy bajo; default `false` no altera saves existentes. No tocar `RadioElqui` ni otros subsistemas. |
| 4 | `Assets/_Projet/Scenes/02_Restaurant.unity` (+ `RestaurantBootstrap.cs:1797-1816`, `PlazaCompositionBuilder.SceneSplitR1.cs:505-523` si aplica) | Configurar `cityAccessLockMode` (p. ej. `ComingSoon` o `RequireLevel` con `cityRequiredLevel = N`) y el mensaje si se desea exponerlo en el Inspector. Si se evita tocar la escena en esta fase, dejar los defaults y configurarlo desde bootstrap. | Medio si se edita YAML a mano; preferir editor/serialización de Unity o configurar en bootstrap. Coordinar con R18/R37 (no alterar jerarquía de pisos/muros). |
| 5 | `Assets/_Projet/Scripts/Core/Editor/SceneSplitR1EditModeTests.cs` (y `VicunaCity2026EditModeTests.cs` si se toca `FastTravelStop`) | Ajustar/ampliar pruebas: (a) mantener el caso tutorial actual; (b) con tutorial completo y `ComingSoon`, `TryExitToVicuna` debe devolver false y `blockedReason == ComingSoonMessage`; (c) con `RequireLevel`, bloqueado por debajo del nivel y permitido en/por encima (usar dobles de prueba o inyectar `level`); (d) si hay flag, bloqueado sin flag y permitido con flag. No modificar expectativas existentes sin justificarlo. | Bajo; ejecutar EditMode completo (no ejecutado aquí). |
| 6 | `Reports/L4_12/LANZ/AUDIT_SOLO_RESTAURANTE.md` y `AI_SESSION_LOG.md` | Este informe + entrada de bitácora (ya creados). | Solo documentación. |

### 5.1 Fuera del alcance mínimo de la puerta, pero recomendado antes de lanzar «solo restaurante»

Si el lanzamiento va a mantener la ciudad bloqueada durante toda la sesión, estos puntos deben decidirse aparte del simple aviso «Próximamente»:

1. **Tutorial / huerto:** el paso `HarvestFirstCrop` dirige a cosechar, pero los 6 `CropPlot` canónicos están dentro de `Room_Huerto` bloqueado hasta `exp_crops` (nivel 2 + 30 000 + 1★). Opciones: (a) permitir saltar el tutorial (ya existe `SkipBtn`), (b) desbloquear `exp_crops` automáticamente/regalarlo en solo restaurante, o (c) cambiar el paso 0 para que use compra por teléfono/mesa. Sin decisión, el tutorial no es un deadlock por el botón Saltar, pero sí una mala primera experiencia.
2. **Historia bloqueada en `story_03_elena`:** si se quiere progresión completa sin ciudad, habría que habilitar la aceptación de encargos de arco por teléfono (corregir `VillageMessageService.cs:533-554` para recorrer todos los `QuestSO` de arco no aceptados o exponer un canal de aceptación en el teléfono) o rediseñar la cadena de historia para saltar los pasos de mercaderes. No es un cambio mínimo de puerta.
3. **`rec_pastel_choclo_abuela`:** si debe ser obtenible en solo restaurante, reubicar/duplicar `pastel_abue_02`, `pastel_abue_03` y la pista de `quest_elena_03` dentro de `02_Restaurant` o cambiar su `discoveryMode`. No se tocó arte ni assets.
4. **Diarias de cosecha (`daily_05`, `daily_09`) y secundarias de cosecha:** con `exp_crops` comprable en el restaurante no son un bloqueo duro, pero conviene verificar que el jugador pueda pagar/desbloquear el huerto antes de que el sorteo diario exija cosechar.
5. **`exp_kitchen` sin cartel localizado:** verificar si es contenido legacy o si le falta `ExpansionSign` en `02_Restaurant.unity`.

---

## Anexo: evidencia principal consultada (solo lectura)

- `AGENTS.md`, `Assets/_Projet/Documentation/PROTOCOLO_DIRECCION_BITACORA.md` §13, `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`.
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`; `Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs`; `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs`; `Assets/_Projet/Scripts/Managers/RecipeManager.cs`; `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs`.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs`; `Assets/_Projet/Scripts/ScriptableObjects/QuestSO.cs`; `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`; `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs`; `Assets/_Projet/Scripts/UI/VendorUI.cs`; `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs`; `Assets/_Projet/Scripts/NPC/VendorController.cs`.
- `Assets/_Projet/Scripts/Managers/ExpansionManager.cs`; `Assets/_Projet/Scripts/Interaction/ExpansionSign.cs`; `Assets/_Projet/Scripts/UI/BuildUI.cs`; `Assets/_Projet/Scripts/Building/BuildManager.cs`; `Assets/_Projet/Scripts/Building/GridManager.cs`.
- `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs`; `Assets/_Projet/Scripts/Urban/FastTravelStop.cs`; `Assets/_Projet/Scripts/Managers/TutorialManager.cs`; `Assets/_Projet/Scripts/UI/TutorialUI.cs`; `Assets/_Projet/Scripts/Save/SaveData.cs`.
- `Assets/_Projet/Scenes/02_Restaurant.unity`; `Assets/_Projet/Resources/Recipes/*.asset`; `Assets/_Projet/Resources/Ingredients/*.asset`; `Assets/_Projet/Resources/Quests/*.asset`; `Assets/_Projet/Resources/Quests/Daily/*.asset`; `Assets/_Projet/Resources/Expansions/*.asset`; `Assets/_Projet/Resources/Vendors/*.asset`; `Assets/_Projet/Resources/Furniture/*.asset`.
- `Assets/_Projet/Scripts/Core/Editor/SceneSplitR1EditModeTests.cs`; `Assets/_Projet/Scripts/Core/Editor/VicunaCity2026EditModeTests.cs`.
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (últimas entradas; append-only).

### Limitaciones de esta auditoría

- No se ejecutó Unity, compilación, EditMode ni PlayMode (`NOT_RUN`); las referencias de línea corresponden al estado leído en esta sesión.
- La comprobación de que un `FurnitureSO`/estación sea colocable en la grilla del restaurante se basa en `BuildUI`/`BuildManager`/`GridManager`; no se simuló colocación real en escena.
- El atajo de `crop_plot` por `BuildUI` en una celda exterior de la grilla es una inferencia estática y queda marcado como **no verificado**; no debe usarse como base de diseño sin prueba en juego.
- `exp_kitchen` sin `ExpansionSign` localizado queda como punto a verificar (posible contenido legacy/no expuesto).
