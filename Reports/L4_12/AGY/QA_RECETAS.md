# QA_RECETAS — Revisión estática del sistema de recetas (SOLO LECTURA)

- **Proyecto:** Villa del Chef (Unity 6, 2D) — raíz del repositorio.
- **Tarea:** QA de recetas jugables para el lanzamiento del restaurante `02_Restaurant`, con `05_Vicuna` bloqueada («Próximamente»).
- **Método:** lectura estática de código, ScriptableObjects YAML y escena; evidencia `archivo:línea`. **No se ejecutó Unity**, no se editaron archivos (salvo este informe), no se hicieron operaciones de git, borrado, movimiento ni instalación.
- **Convención:** lo marcado **SOSPECHA** no pudo verificarse en ejecución; el resto son conclusiones directas del código/assets leídos.

---

## Resumen ejecutivo

| # | Severidad | Título | Ámbito |
|---|-----------|--------|--------|
| R1 | **GRAVE** | No existe ninguna estación de cocina «Mesa de Preparación» (`StationType.MesaPreparacion`): las cadenas de papaya y churrasca son imposibles y una recompensa de reputación entrega una receta incocible | `prep_partir_papaya`, `prep_cortar_papaya`, `prep_amasar_churrasca`, `ReputationMilestones` |
| R2 | **GRAVE** | `rec_salmon_grill` es pedible por clientes pero incocible: la tienda del teléfono entrega la lechuga congelada, que al descongelarse queda «lavada» y ninguna fuente produce lechuga fresca con la ciudad bloqueada | `rec_salmon_grill`, `ing_lettuce`, `PhoneShopService` |
| R3 | **GRAVE** | La tienda del teléfono convierte el zapallo fresco en congelado → descongelado «lavado», pero 8 recetas visibles exigen `ing_zapallo` base; sin comprar `exp_crops` no se pueden cocinar | `rec_cazuela_pollo`, `rec_porotos_granados`, etc., `PhoneShopService` |
| R4 | MENOR | El recetario indica «Busca notas y objetos interactivos en Vicuña» cuando la ciudad está bloqueada y los fragmentos fueron reubicados al restaurante | `PhoneUIController.RecipeBook.cs` |
| R5 | MENOR | `quest_amelia_03` recompensa `rec_mote_con_huesillos`, que está oculta en V1 y por contrato nunca entra en pedidos de clientes | `quest_amelia_03`, `rec_mote_con_huesillos` |
| R6 | MENOR | El panel de estación lista recetas bloqueadas como si fueran utilizables; al seleccionarlas la cocina responde «Receta bloqueada» | `CookStationUI`, `CookingStation` |
| R7 | MENOR | El Recetario V1 documenta 22 recetas automáticas, pero 71 platos visibles siguen siendo automáticos por nivel | `RECETARIO_V1.md` vs `Resources/Recipes` |
| R8 | SOSPECHA | Carrera de orden de `Start` entre `RecipeManager` y `ProgressionManager`: en una partida cargada de nivel alto, recetas nuevas por nivel podrían no desbloquearse nunca | `RecipeManager.Start`, `ProgressionManager.Start` |
| R9 | SOSPECHA | La receta `rec_pastel_choclo_abuela` depende de fragmentos condicionados a `quest_elena_03`, actitud «Curioso» y relación con Elena; no es verificable estáticamente que todo eso sea alcanzable con la ciudad bloqueada | `RecipeDiscoveryWorldBootstrap`, `clue_02`, `clue_03`, `quest_elena_03` |
| R10 | MENOR | Las recetas de café, té, tostadas y licuados declaran estaciones de cocina que ningún mueble puede crear; solo funcionan por la vía alternativa de electrodomésticos de craft | `rec_cafe`, `rec_te`, `rec_tostadas`, `rec_bebida_*` |

---

## R1 — GRAVE: no existe estación «Mesa de Preparación» y las cadenas de papaya/churrasca mueren ahí

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Resources/Recipes/prep_partir_papaya.asset:22` — `requiredStation: 5` (MesaPreparacion); `:30` — `outputIngredient` = papaya partida.
- `Assets/_Projet/Resources/Recipes/prep_cortar_papaya.asset:22` — `requiredStation: 5`; `:30` — salida papaya cortada.
- `Assets/_Projet/Resources/Recipes/prep_amasar_churrasca.asset:22` — `requiredStation: 5`; `:34` — salida `ing_masa_churrasca`.
- `Assets/_Projet/Scripts/Core/Editor/Lote05FoodCatalogSetup.cs:62,65,71` — las tres preparaciones se autoran explícitamente como `StationType.MesaPreparacion`.
- `Assets/_Projet/Resources/Stations/station_mesapreparacion.asset:21` — `stationType: 5` (existe el StationSO).
- Búsqueda sobre `Assets/_Projet/Resources/Furniture`: **ningún `FurnitureSO` tiene `cookingStationType: 5`** (todos los valores serializados son 0).
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1107` — la ÚNICA ruta que crea una `CookingStation` de tipo `MesaPreparacion` es `else if(fid.Contains("preparacion"))`, y no existe ningún mueble cuyo `furnitureID` contenga «preparacion».
- `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:46-72` — los 15 slots canónicos no incluyen ninguna Mesa de Preparación.
- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:2155-2180` — la cocina R15 se arma con Cocina, Freidora, Parrilla, Horno Industrial, Horno, Fregadero, Procesador, Mesa de Amasado, mesones, Congelador, Refrigerador, Molino y Microondas; no hay MesaPreparacion.
- `Assets/_Projet/Scenes/02_Restaurant.unity` — búsqueda de `stationType:` en la escena: solo aparecen valores 0, 1, 2, 3 y 11; **no hay `stationType: 5`**. El objeto llamado `Station_Mesa de Preparacion` es un `KitchenWorkSurface` (`02_Restaurant.unity:5658-5662`), no una estación de cocina.
- `Assets/_Projet/Resources/Ingredients/ing_papaya_partida.asset:38`, `ing_papaya_cortada.asset:38`, `ing_papaya_almibar.asset:38`, `ing_masa_churrasca.asset:38`, `ing_churrasca_dorada.asset:38` — `buyPrice: 0` (no son comprables en la tienda del teléfono).
- Búsqueda sobre `Assets/_Projet/Resources/CraftingRecipes`: ninguna receta de craft produce esos ingredientes (solo las `prep_` los producen).
- `Assets/_Projet/Scripts/Progression/ReputationMilestones.cs:85` — el hito de 5 estrellas entrega `rec_dulce_papaya_elqui`, que exige `ing_papaya_almibar`.

### Descripción

La cadena documentada como obligatoria en `RECETARIO_V1.md:150` («Preservar la cadena de papaya desde el nivel 4 para el dulce del 5, la de churrasca desde el 6 para el queso de cabra del 7…») no se puede ejecutar: los tres pasos intermedios piden una estación que no existe en la cocina, no se puede comprar y no tiene mueble en el catálogo. El StationSO `station_mesapreparacion` quedó huérfano.

Consecuencias verificables:
- `rec_dulce_papaya_elqui` no puede cocinarse nunca (aunque el hito de reputación la entregue directamente).
- `rec_churrasca_queso_cabra` no puede descubrirse por experimento (la mezcla exacta exige `ing_churrasca_dorada`, que no se puede producir) ni cocinarse.
- El planificador del ayudante etiqueta etapas genéricas como `StationType.MesaPreparacion` (`MiseEnPlacePlanner.cs:359`), por lo que el ayudante podría intentar una tarea en una estación inexistente (esto último es **SOSPECHA** de comportamiento en runtime).

### Cómo reproducirlo

1. Partida nueva en `02_Restaurant`.
2. Comprar `ing_papaya_entera` en el teléfono.
3. Buscar una estación donde ejecutar «Partir papaya»: no existe ni en la cocina ni en el catálogo de construcción.
4. Alternativa: alcanzar 5 estrellas de reputación y abrir en el recetario `rec_dulce_papaya_elqui`: figura como aprendida, pero `ing_papaya_almibar` no se puede producir.

### Corrección propuesta

1. Añadir un mueble/estación `MesaPreparacion` al catálogo (`FurnitureSO` con `useExplicitCookingStation: 1`, `cookingStationType: 5`, `cookingStationType` de cocina 5) y un slot canónico en `KitchenLayoutPlan` respetando el pasillo libre de y=2..4; o
2. Reapuntar las tres `prep_` a una estación existente (Cocina o un `CraftingRecipeSO` en `MesaAmasado`/`Procesador`), manteniendo el contrato de ingredientes; y
3. Mientras se decide, no entregar `rec_dulce_papaya_elqui` por hito de reputación ni ofrecer `rec_churrasca_queso_cabra` como experimento si sus intermedios no son producibles.

---

## R2 — GRAVE: `rec_salmon_grill` se pide pero la lechuga fresca no se puede obtener al lanzar

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Resources/Recipes/rec_salmon_grill.asset:28` — exige `ing_lettuce` (guid `96e7b303…`); `:33` — `unlockLevel: 9`; `:22` — `requiredStation: 1` (Parrilla, presente en la cocina).
- `Assets/_Projet/Resources/Ingredients/ing_lettuce.asset:15` — `ingredientID: ing_lettuce`; `:38` — `buyPrice: 10` (aparece en la tienda del teléfono).
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:72-81` — todo alimento perecedero o cultivable se entrega con «cadena de frío» cargando el variant `<id>_congelado`/`_congelada` incluso si `frozenVariant` del ingrediente está vacío.
- `Assets/_Projet/Resources/Ingredients/ing_lettuce_congelada.asset:28` — `thawedVariant` = `538b7a53…`.
- `Assets/_Projet/Resources/Ingredients/ing_lettuce_lavada.asset.meta:2` — `guid: 538b7a53…` (es la lechuga LAVADA, no `ing_lettuce`).
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:72-112` (normalización) y `:160-176` (`HasIngredients`) — la comparación es por ID exacto normalizado (`lettuce` ≠ `lettuce_lavada`); no hay equivalencia por variante.
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:103` — el descongelado entrega `thawedVariant`, es decir, la variante lavada.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:274-300` (`IsRecipeOrderable`) — la receta es pedible porque solo se valida la estación, no la obtenibilidad de ingredientes.
- `Assets/_Projet/Resources/Crops` — no existe `crop_lettuce` (ningún cultivo cosecha `ing_lettuce`).
- Búsqueda en `Assets/_Projet/Resources/Recipes` y `CraftingRecipes`: ninguna receta produce `ing_lettuce` como salida; `craft_lavar_lettuce` solo la consume y devuelve la variante lavada.
- `Assets/_Projet/Resources/Vendors/vendor_elena.asset:68-74` — Elena vende `ing_lettuce` fresca, pero Elena está en `05_Vicuna` (ciudad bloqueada).
- `Assets/_Projet/Scenes/02_Restaurant.unity` — no hay `NPCController`, `MerchantStall` ni `VendorBuilding` serializados que permitan abrir `MarketUI` dentro del restaurante; `MarketUI` existe como componente de UI, pero sus llamadores son comerciantes (`NPCController.cs:152`, `MerchantStall.cs:63-65`, `VendorBuilding.cs:169-171`).

### Descripción

La lechuga comprada por teléfono llega congelada y, al descongelarse, se convierte en lechuga lavada. Las recetas que piden `ing_lettuce` base no la aceptan. No hay cultivo ni preparación que produzca `ing_lettuce`, y el único vendedor está en la ciudad bloqueada. Por tanto `rec_salmon_grill` (nivel 9) entra en la cola de pedidos de clientes (Parrilla activa) pero es imposible de cocinar; además está en los recomendados de Cena (`WorldClockManager.cs:216`), lo que aumenta su probabilidad de ser el especial del día. `rec_burger` también lo padece, pero está oculta en V1.

### Cómo reproducirlo

1. Partida nueva, subir a nivel 9 para desbloquear `rec_salmon_grill`.
2. Comprar lechuga en el teléfono y descongelarla en el microondas: el inventario muestra `ing_lettuce_lavada`.
3. Ir a la Parrilla y elegir Salmón Grill: el panel indica «Faltan ingredientes».
4. Dejar que un cliente pida la receta: la comanda queda imposible de servir.

### Corrección propuesta

1. Aceptar variantes equivalentes al validar ingredientes (p. ej., `ing_lettuce_lavada` como sustituta canónica de `ing_lettuce`) o normalizar `washedVariant` en `InventoryManager.HasIngredients`.
2. Alternativamente, añadir `crop_lettuce` o un vendedor de hortalizas accesible en `02_Restaurant`.
3. Y filtrar `IsRecipeOrderable` por obtenibilidad real de ingredientes (ver R3).

---

## R3 — GRAVE: el zapallo del teléfono no sirve para 8 recetas visibles hasta comprar el huerto

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Resources/Ingredients/ing_zapallo.asset:18` (`category: 0`, cultivable), `:27` (`frozenVariant` = `cd9bb1cb…`), `:38` (`buyPrice: 24`).
- `Assets/_Projet/Resources/Ingredients/ing_zapallo_congelado.asset:28` — `thawedVariant` = `a5dedf63…`.
- `Assets/_Projet/Resources/Ingredients/ing_zapallo_lavado.asset.meta:2` — `guid: a5dedf63…` (zapallo LAVADO).
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:72-81` y `:154` — la compra se entrega como congelada y el mensaje pide descongelar.
- Recetas visibles que exigen el zapallo BASE:
  - `rec_carbonada.asset:28` (nivel 7)
  - `rec_cazuela_pollo.asset:30` (nivel 8)
  - `rec_cazuela_vacuno.asset:30` (nivel 8)
  - `rec_charquican.asset:28` (nivel 12)
  - `rec_charquican_con_huevo.asset:28` (nivel 7)
  - `rec_lentejas_con_longaniza.asset:30` (nivel 10)
  - `rec_porotos_con_riendas.asset:28` (nivel 9)
  - `rec_porotos_granados.asset:28` (nivel 9)
  - (además `rec_cazuela.asset:30`, oculta en V1)
- `Assets/_Projet/Resources/Expansions/exp_crops.asset:25-27` — el huerto cuesta 30.000 de oro y exige nivel 2 y 1 estrella de maestría; sus 6 parcelas son la única fuente de `ing_zapallo` fresco (hay `crop_zapallo`, sin `crop_lettuce`).
- Las 6 `CropPlot` de la escena viven dentro de la habitación `exp_crops`, bloqueada hasta comprarla (contrato R37 de AGENTS.md).

### Descripción

Las recetas chilenas centrales (cazuelas, charquicán, porotos, carbonada, lentejas) se desbloquean entre nivel 7 y 12, pero el zapallo comprado por teléfono llega congelado y se descongela como `ing_zapallo_lavado`, que solo usan las sopaipillas. Hasta que el jugador compre el huerto y siembre zapallo, esas recetas quedan en el menú pero son incocibles. No hay aviso en el recetario ni en la tienda. Es recuperable (el huerto es comprable), pero rompe el flujo principal del menú chileno en el lanzamiento.

### Cómo reproducirlo

1. Partida nueva sin comprar `exp_crops`.
2. Alcanzar nivel 7-9 y desbloquear `rec_cazuela_pollo` / `rec_porotos_granados`.
3. Comprar zapallo en el teléfono, descongelarlo y comprobar que el inventario tiene `ing_zapallo_lavado`.
4. Intentar cocinar la receta en la Cocina: «Faltan ingredientes».

### Corrección propuesta

1. Permitir que las recetas acepten la variante lavada del zapallo (equivalencia de variantes), o
2. Hacer que el teléfono entregue el zapallo fresco (sin cadena de frío) o añadir una conversión simple «lavado → base»; y
3. Añadir una pista en el recetario («requiere comprar el Huerto») cuando falte `exp_crops`.
4. Adicional: que `IsRecipeOrderable` no ofrezca recetas cuyos ingredientes no sean obtenibles en el estado actual.

---

## R4 — MENOR: el recetario manda a Vicuña cuando la ciudad está bloqueada

### Evidencia

- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs:272` — para recetas de descubrimiento por fragmentos imprime: «Fragmentos de hoja encontrados: X / Y. Busca notas y objetos interactivos en Vicuña.»
- `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs:113-120` — con la ciudad no accesible, los fragmentos `pastel_abue_02/03` se instalan dentro del comedor de `02_Restaurant`.

### Descripción / reproducción

Abrir el teléfono → Recetario → hoja de `rec_pastel_choclo_abuela` con la ciudad bloqueada: el texto indica buscar en Vicuña, pero los fragmentos están en el restaurante. Confunde al jugador y contradice el trabajo de reubicación LANZ2.

### Corrección propuesta

Usar `CityAccessConfig.IsCityAccessAllowed(out _)` para elegir el texto: «Busca notas en el restaurante» cuando esté bloqueada, «en Vicuña» cuando esté abierta.

---

## R5 — MENOR: una misión recompensa una receta oculta que nunca genera pedidos

### Evidencia

- `Assets/_Projet/Resources/Quests/quest_amelia_03.asset:26` — `unlockedRecipeReward` apunta a `rec_mote_con_huesillos`.
- `Assets/_Projet/Resources/Recipes/rec_mote_con_huesillos.asset:36` — `hiddenInV1: 1`.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:276` — `IsRecipeOrderable` rechaza siempre las recetas ocultas, incluso desbloqueadas.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:213-222` y `RecipeBookV1EditModeTests.cs:95-110` documentan el contrato: las ocultas no entran en pedidos.

### Descripción

Completar el arco de Amelia entrega una receta que se puede cocinar pero que ningún cliente pedirá; además su gemela visible `rec_mote_huesillos` ya existe. La recompensa se percibe vacía.

### Corrección propuesta

Cambiar la recompensa a `rec_mote_huesillos` (visible) o marcar la misión con una recompensa distinta que no sea una receta oculta de V1.

---

## R6 — MENOR: el panel de estación ofrece recetas bloqueadas

### Evidencia

- `Assets/_Projet/Scripts/UI/CookStationUI.cs:261` — el filtro solo excluye `hiddenInV1`; no exige `IsRecipeUnlocked` para las recetas visibles.
- `Assets/_Projet/Scripts/UI/CookStationUI.cs:265` — la selección inicial busca la primera desbloqueada, pero el jugador puede navegar a las demás.
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:262,294-296` — al iniciar/confirmar responde «Receta bloqueada» y no consume.

### Descripción / reproducción

Abrir la Cocina y desplazarse por la tira de recetas: aparecen platos aún bloqueados por nivel; al elegirlos e intentar cocinar se rechazan. No rompe la partida, pero es ruido en la UI y contradice el contrato del Recetario V1 de mostrar solo lo disponible.

### Corrección propuesta

Añadir `&& RecipeManager.Instance.IsRecipeUnlocked(r.recipeID)` al filtro de `CookStationUI.cs:261`, o mostrar las bloqueadas atenuadas y no seleccionables con su nivel.

---

## R7 — MENOR: la curva V1 de 22 recetas no es la que efectivamente abre por nivel

### Evidencia

- `Assets/_Projet/Documentation/PlanLanzamiento/RECETARIO_V1.md:3` y `:121` — «Reducir de 24 a 3 las recetas automáticas de nivel 1» y «Solo estas 22 recetas se incorporarían automáticamente por nivel».
- `Assets/_Projet/Scripts/Core/Editor/RecipeBookV1Applier.cs:33-57` y `:88-100` — la herramienta solo ajusta niveles de esas 22 y oculta 6; no cambia el `discoveryMode` del resto.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:130-146` — cualquier receta `Automatico` con `unlockLevel` cumplido se desbloquea, no solo las 22.
- Recuento de assets: `RECETARIO_V1.md:7` documenta 82 platos y 37 preparaciones (119 archivos, coincide con los 119 `requiredStation` encontrados). De los 82 platos: 6 ocultos (`hiddenInV1`), 5 con descubrimiento no automático (`discoveryMode` 1 o 2: `rec_cabrito_al_jugo`, `rec_churrasca_queso_cabra`, `rec_dulce_papaya_elqui`, `rec_empanada_secreta_elqui`, `rec_pastel_choclo_abuela`) ⇒ **71 platos visibles siguen siendo automáticos por nivel**, muy por encima de los 22 de la curva (p. ej. `rec_lemon_pie` nivel 1, `rec_pizza` nivel 1, `rec_sushi` nivel 1, `rec_ramen` nivel 1).

### Descripción

El documento aprobado describe un lanzamiento con 3 platos automáticos en nivel 1 y uno por nivel; el estado de los assets mantiene decenas de recetas automáticas adicionales. No es un fallo de código, sino una divergencia documento-datos que afecta el balance del menú y del flujo de pedidos.

### Corrección propuesta

Decidir la fuente de verdad: o se aplica la tabla completa del Recetario V1 (cambiando `discoveryMode`/`hiddenInV1` del resto), o se actualiza el documento para reflejar que el resto también es automático.

---

## R8 — SOSPECHA: desbloqueos por nivel perdidos por orden de `Start`

### Evidencia

- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:47-55` — `Start()` carga el catálogo y llama `LoadUnlockedRecipes()`.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:87-90` — el segundo bucle evalúa `CanUnlockRecipe`, que consulta `ProgressionManager.Instance.CurrentLevel`.
- `Assets/_Projet/Scripts/Progression/ProgressionManager.cs:35-43` — el nivel guardado se carga recién en su propio `Start()`.
- No hay `[DefaultExecutionOrder]` en ninguno de los dos (búsqueda sobre `Scripts`).

### Descripción

Si `RecipeManager.Start` corre antes que `ProgressionManager.Start`, `CanUnlockRecipe` ve nivel 1 aunque el guardado sea de nivel 15. Las recetas por nivel no se desbloquean al cargar; solo se recuperarían en el siguiente `OnLevelUp` (`RecipeManager.cs:130-146`). Un jugador ya en nivel máximo podría no recibir nunca las recetas añadidas por una actualización.

### Cómo reproducirlo (cuando se ejecute Unity)

Cargar una partida guardada de nivel alto con una receta nueva en `Resources/Recipes` cuyo `unlockLevel` sea menor o igual al nivel del jugador: comprobar si figura desbloqueada al abrir sin subir de nivel.

### Corrección propuesta

En `RecipeManager.LoadUnlockedRecipes`, tomar el nivel máximo entre `ProgressionManager.CurrentLevel` y `SaveManager.CurrentSave.level` (el mismo patrón defensivo ya usado en `QuestManager.GetPlayerLevel`, `QuestManager.cs:678-693`).

---

## R9 — SOSPECHA: la receta secreta `rec_pastel_choclo_abuela` podría ser imposible de descubrir con la ciudad bloqueada

### Evidencia

- `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs:106-120` — la caja `pastel_abue_01` se crea con `activationQuestID: quest_elena_01`; las hojas 02/03 se reubican al comedor cuando la ciudad está bloqueada.
- `Assets/_Projet/Resources/RecipeDiscovery/Clues/clue_02_atril_elena.asset` — `completedQuestID: quest_elena_03` (configurado en `SecretRecipeAssetSetup.cs:38`).
- `Assets/_Projet/Resources/RecipeDiscovery/Clues/clue_03_tarro_elena.asset` — `merchantID: elena`, `minimumRelationship: 2` (`SecretRecipeAssetSetup.cs:39`).
- `Assets/_Projet/Resources/Quests/quest_elena_03.asset:33-34` — `requiredAttitude: 1`, `requiresSpecificAttitude: 1`.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:120` — actitud inicial `Pragmatico` (0); `:522` bloquea la oferta si la actitud no coincide.
- `Assets/_Projet/Scripts/Characters/DialogueManager.cs:305-325` — la actitud solo cambia por diálogos (`SetPlayerAttitude`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:522-542` — con la ciudad bloqueada la app Misiones ofrece arcos aceptables por teléfono.
- `Assets/_Projet/Resources/Quests/story_03_elena.asset:16-20,36-37` — la historia de Elena depende de `story_02_completo` y apunta a `quest_elena_01`.

### Descripción

El reubicado de fragmentos garantiza la POSICIÓN de los objetos, pero no que sus requisitos (misión `quest_elena_03`, relación ≥2 y actitud «Curioso») sean alcanzables con la ciudad bloqueada. La aceptación por teléfono existe, pero no pude verificar estáticamente que haya diálogos que cambien la actitud a «Curioso» sin visitar Vicuña. Si no los hay, `rec_pastel_choclo_abuela` queda permanentemente descubrible.

### Corrección propuesta

Verificar en runtime; si se confirma, relajar los requisitos de `clue_02`/`clue_03` (o la actitud de `quest_elena_03`) cuando `CityAccessConfig` esté bloqueada, o añadir un diálogo de actitud en el restaurante.

---

## R10 — MENOR: estaciones de cocina declaradas por recetas que ningún mueble puede crear

### Evidencia

- `rec_cafe.asset:26` (`requiredStation: 4`, Cafetera), `rec_te.asset:26` (`15`, Hervidor), `rec_tostadas.asset:26` (`14`, Tostadora), `rec_bebida_frutilla/mandarina/manzana` (`13`, Juguera).
- `Assets/_Projet/Resources/Furniture/station_cafetera.asset:21-23`, `station_hervidor.asset:21-23`, `station_tostadora.asset:21-23`, `station_juguera.asset:21-23` — todos son `CraftingStation` de cocina (`useExplicitCraftStation: 1`, `craftStationType` 10/11/9/8), no `CookingStation` de tipo 4/15/14/13.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:287-299` — la vía alternativa de craft sí las hace pedibles si el electrodoméstico está colocado.
- `Assets/_Projet/Resources/CraftingRecipes/craft_cafe.asset:23,37`, `craft_te.asset:23,37`, `craft_tostadas.asset:23,35`, `craft_bebida_frutilla.asset:23,32` — las recetas de craft producen los mismos platos.

### Descripción

Las recetas siguen siendo funcionales por la vía del electrodoméstico de craft (comprándolo), pero el recetario muestra «Estación: Hervidor/Cafetera/…» y «La receta se cocina en su estación física» (`PhoneUIController.RecipeBook.cs:255-259`), cuando no existe ninguna estación de cocina de ese tipo. Es confuso, no bloqueante.

### Corrección propuesta

Unificar la nomenclatura: mostrar «Se prepara en el electrodoméstico Hervidor» cuando la receta solo sea producible por craft, o añadir el electrodoméstico como estación de cocina si se quiere esa vía.

---

## Verificado sin hallazgo

- **Sin IDs duplicados de receta:** `RecipeAuditEditModeTests.T1` pasa en los reportes existentes (`Reports/L0_02/editmode_20261215_c.xml`).
- **Sin ingredientes rotos:** `T7`/`T8` (cada GUID de ingrediente resuelve a un `IngredientSO` de `Resources/Ingredients`) pasan en el mismo reporte del 2026-12-15.
- **Todas las estaciones declaradas tienen `StationSO`:** T9 pasa; la única estación sin MUEBLE es MesaPreparacion (R1).
- **Prerrequisitos de maestría:** `rec_cazuela_vacuno → rec_cazuela_pollo`, `rec_dobladitas → rec_pan_amasado`, `rec_empanada_camaron_queso → rec_empanada_pino`; todas las recetas referenciadas existen y son visibles, y las estrellas exigidas (1-2) son alcanzables con los umbrales de `RecipeMasteryManager.CumulativeThresholds` (3 servicios = 1 estrella).
- **Menú por franja nunca vacío si hay estaciones:** `WorldClockManager.GetRecommendedRecipes` devuelve al menos una receta por franja (`MenuFranjaEditModeTests.EveryRecommendedRecipeID_ResolvesInResources`) y `EnsureDailyMenuSpecials` cae a todas las recetas pedibles (`WorldClockManager.cs:229-251`); no encontré un caso estático de menú vacío con la cocina inicial.
- **Recetas ocultas fuera de la carta y de pedidos:** `PhoneUIController.cs:1531-1539`, `RecipeManager.cs:213-222,276`.
- **No hay nivel máximo que impida los desbloqueos:** `ProgressionManager.AddExperience` sube indefinidamente (`ProgressionManager.cs:56-87`), y la receta de mayor nivel es 20.

---

## No verificado (transparencia)

- No se ejecutó Unity ni tests; ninguna reproducción se confirmó en runtime.
- No se inspeccionó el estado de ejecución de `MarketUI` en `02_Restaurant` más allá de la ausencia estática de `NPCController`/`MerchantStall`/`VendorBuilding` en la escena.
- No se comprobó si algún sistema crea por código un mueble `MesaPreparacion` fuera de `Resources/Furniture`; la búsqueda estática no encontró ninguno.
- No se verificó si la actitud del jugador puede cambiar a «Curioso» sin la ciudad (R9).
- No se verificó el orden real de ejecución de `Start` (R8).
- `05_Vicuna` quedó fuera de alcance por instructivo.
