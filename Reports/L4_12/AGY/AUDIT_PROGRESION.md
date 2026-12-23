# Auditoría de Progresión — Primeras Horas (Villa del Chef)

- **Fecha:** 2026-12-21
- **Tipo:** auditoría estática de solo lectura (sin ejecutar Unity ni modificar assets/código).
- **Único archivo escrito:** `Reports/L4_12/AGY/AUDIT_PROGRESION.md`.
- **Objetivo:** detectar bloqueos reales en las primeras horas de juego: XP/niveles (`ProgressionManager`), recetas y estaciones (`RecipeManager`), muebles/estaciones comprables, expansiones (`exp_crops`, `exp_terrace`, `exp_crafting`, `exp_market`) y estrellas de maestría/reputación, partiendo de 250.000 monedas.

---

## 1. Resumen ejecutivo

**No se encontró ningún bloqueo duro (deadlock) que impida avanzar la historia principal ni dejar sin salida al jugador.** Los niveles son alcanzables, las recetas de L1–L5 usan ingredientes comprables por teléfono y estaciones que la cocina inicial ya cubre (o que se compran con dinero obtenible), y las 4 expansiones vendibles son comprables con ingresos repetibles (ventas, arcos, diarias, misiones secundarias).

Sí existen **fricciones y anomalías demostrables**, resumidas a continuación:

| ID | Severidad | Hallazgo | Evidencia principal |
|---|---|---|---|
| **H-01** | **Alta** | Costos de expansiones ×10 en runtime (300.000 / 359.100 / 220.300 / 551.600) frente a assets (30.000 / 35.910 / 22.030 / 55.160). La primera expansión (`exp_crops`, 300.000) supera el capital inicial (250.000) y `exp_terrace` (359.100, exigida por `story_09_ampliar` en L5) deja un déficit de 176.100 si se compró Huerta. | `ChileEconomyPrices.cs:17,127-130,361-365`; `exp_crops.asset:26`; `exp_terrace.asset:26`; `story_09_ampliar.asset:18-37` |
| **H-02** | **Media** | `story_04_huerta` (Huerta) es opcional de facto: está oculta por código si no se compra `exp_crops`, y su sucesora `story_05_tomas` no la exige como prerequisito (solo `quest_elena_01`). Quien compra la huerta entra al muro económico de H-01; quien la omite avanza sin ella. | `QuestManager.cs:760`; `story_04_huerta.asset:35-37`; `story_05_tomas.asset:35-37`; `QuestColumnEditModeTests.cs:648-673` |
| **H-03** | **Media** | 11 misiones secundarias legacy sin `category:` deserializan como `Secundaria`, llenan los 3 slots no-Historia desde L1, no se pueden abandonar y dos de ellas (`quest_elena_garden`, `quest_harvest_strawberries`) exigen `exp_crops` (300.000) para pagar 8.000; detrás quedan bloqueadas `quest_lucas_terrace` (exige gastar 359.100), `quest_marina_salmon` (L9) y tres misiones más que quedan inaccesibles hasta comprar expansiones. | `QuestSO.cs:120`; `QuestManager.cs:84-86,821-834,862-892`; `ChileEconomyPrices.cs:179-191,233-237`; assets legacy |
| **H-04** | **Media** | `exp_crafting` (6★, L4) y `exp_market` (12★, L5) exigen dispersar servicios pagados entre varias recetas: especializarse en una sola receta tope 5★ (40 servicios) y no alcanza para 6★/12★. Es alcanzable (mínimo 24 servicios para 6★ y 36 para 12★), pero el jugador no recibe aviso de ello. | `RecipeMasteryManager.cs:41,301-333`; `exp_crafting.asset`; `exp_market.asset` |
| **H-05** | **Baja** | Las 7 recompensas de receta de los arcos de comerciantes (`quest_*_01`) son redundantes: otorgan recetas que el jugador ya tiene auto-desbloqueadas al nivel mínimo en que puede aceptar el arco (o antes). | Assets `quest_{elena,tomas,bruno,sofia,lucas,marina,amelia}_01.asset`; `RecipeManager.cs:108-191`; `QuestManager.cs:501-506` |
| **H-06** | **Baja** | Las misiones `BuyFurniture` (`quest_lucas_01`, `quest_lucas_02`, `quest_amelia_01`) solo progresan al colocar un mueble mientras la misión está activa. `quest_lucas_02` pide un `kitchen_worktop` (36.000) que la cocina inicial ya tiene colocado: si el jugador no mueve un mesón existente durante la misión, debe comprar otro. | `BuildManager.cs:933,1841`; `quest_lucas_02.asset:17-24`; `ChileEconomyPrices.cs:117` |
| **H-07** | **Baja** | `story_11_maestria` (5★ totales, L6) no se sincroniza al activarse si el jugador ya tiene ≥5★: el evento `ReachTotalMasteryStars` solo se emite al subir una receta de estrella. No bloquea (la siguiente subida de estrella de cualquier receta lo completa). | `RecipeMasteryManager.cs:330-333,356`; `QuestManager.cs:1692-1739`; `story_11_maestria.asset:18-21` |
| **H-08** | **Baja** | Textos de misiones legacy no coinciden con su objetivo: `quest_serve_burgers` y `quest_bruno_grill` piden "hamburguesas" pero su `targetID` es `rec_completo_italiano`; `quest_lucas_terrace` pide gastar 359.100 para pagar 8.000. | `quest_serve_burgers.asset:18-21`; `quest_bruno_grill.asset:17-21`; `quest_lucas_terrace.asset:18-24` |

> Nota: las recompensas de subida de nivel (`newLevel * 5000`, `LevelUpModalUI.cs:161-166`) no figuraban en el planteamiento inicial, pero son ingresos garantizados en la partida estándar y se incluyen en todos los cálculos económicos.

---

## 2. Metodología y fuentes

- Lectura estática de scripts C#, ScriptableObjects (`.asset`), escenas (`.unity`) y tests EditMode/PlayMode existentes. **No se ejecutó Unity** ni se modificó ningún archivo del proyecto.
- **Los precios se evalúan en runtime**, porque `ChileEconomyPrices.ApplyToLoadedResources()` se ejecuta antes de cargar la primera escena (`[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`, `ChileEconomyPrices.cs:337-408`) y sobrescribe en memoria:
  - `IngredientSO.buyPrice/sellPrice` (`:339-344`),
  - `RecipeSO.sellPrice` de platos (`:345-348`),
  - `FurnitureSO.cost/sellPrice` (`:349-354`),
  - `CropSO.seedCost` (`:355-360`),
  - `ExpansionSO.costGold` (`:361-366`),
  - `WorkerSO.hireCost = 29300` (`:367-368`),
  - catálogos de vendedores (`:369-390`),
  - `EarnCoins` con objetivo < 15.000 pasa a 25.000 (`:395-400`),
  - recompensas de misiones por banda (`:404`).
- Los valores serializados en los `.asset` (p. ej. `exp_crops.asset:26 costGold: 30000`) **no son los que ve el jugador**; los tests `ChileEconomy2026EditModeTests.cs:168-185` confirman que los valores runtime son intencionales (completo 1400, cazuela 5250, `exp_crops` 300000, silla 18900/9450, horno 108000/54000, trabajador 29300).
- Cuando se cita una recompensa de misión de historia (`story_*`), se usa el valor del asset porque la banda `None` solo aplica piso 8.000 y redondeo a 500, sin alterar valores superiores (`ChileEconomyPrices.cs:182-183,233-237`).
- Se descartaron todas las hipótesis no demostrables con evidencia de código/assets (ver sección 12).

---

## 3. Curva de progresión y recompensas por nivel

### 3.1 Curva de XP (`ProgressionManager.cs:45-54`)

`GetExperienceRequiredForLevel(level) = 180 + (level-1)*200 + (level-1)^2 * 35`.

| Transición | XP requerida | XP acumulada | Bonificación de monedas al subir (`nivel * 5000`, `LevelUpModalUI.cs:161-166`) |
|---|---:|---:|---:|
| L1 → L2 | 180 | 180 | 10.000 |
| L2 → L3 | 415 | 595 | 15.000 |
| L3 → L4 | 720 | 1.315 | 20.000 |
| L4 → L5 | 1.095 | 2.410 | 25.000 |
| L5 → L6 | 1.540 | 3.950 | 30.000 |
| L6 → L7 | 2.055 | 6.005 | 35.000 |
| L7 → L8 | 2.640 | 8.645 | 40.000 |
| L8 → L9 | 3.295 | 11.940 | 45.000 |
| L9 → L10 | 4.020 | 15.960 | 50.000 |

Acumulado de bonificaciones: L2–L5 = **70.000**; L2–L9 = **220.000**; L2–L10 = **270.000**.

- `AddExperience` (`ProgressionManager.cs:56-87`) aplica multiplicador de XP si existe, itera subidas de nivel, guarda nivel/XP y dispara `OnLevelUp`.
- `LevelUpModalUI.HandleLevelUp` (`:161-166`) acredita `newLevel * 5000` con `CoinSource.Recompensa`. El componente existe inactivo en `02_Restaurant.unity` (GO `LevelUpModal`, `m_IsActive: 0`) y se instala/suscribe al arrancar `QuestHUDTrackerUI.Start` → `LevelUpModalUI.Install` (`QuestHUDTrackerUI.cs:80-84`; `LevelUpModalUI.cs:25-45`), tracker creado por `HUDController`/`RestaurantBootstrap.cs:526-528`.

### 3.2 Fuentes de XP verificadas

| Fuente | XP | Evidencia |
|---|---|---|
| Tutorial completado | +25 XP (y +15.000 monedas) | `TutorialManager.cs:262-293` |
| Plato servido y pagado | `orderedDish.experienceReward + masteryXPBonus` | `CustomerController.cs:1754` |
| Receta de ingrediente preparado (no plato) recogida | `r.experienceReward` | `CookingStation.cs:316-325` (`CollectPreparedIngredient`) |
| Recetas de elaboración (`craft_*`) | `experienceReward` | `CraftingRecipeSO` / estación de crafteo |
| Historia (`story_*`) | 60–180 XP cada una (suma 1.700 XP) | assets `story_01..15` |
| Expansiones | `exp_crops` 100, `exp_terrace` 60, `exp_crafting` 150, `exp_market` 250 | `ExpansionManager.cs:195-198`; assets |
| Arcos de comerciantes / diarias | XP de cada asset (p. ej. 30–55 por misión) | assets `quest_*`, `Daily/*` |
| Racha de diarias | Bono de monedas `2000 * racha` hasta 20.000 | `QuestManager.cs:1551-1555` |

**Precisión importante (hipótesis descartada):** el XP de un plato **no se cuenta doble**. `CollectPreparedIngredient` (`CookingStation.cs:316-325`) solo aplica a recetas con `outputIngredient != null` (ingredientes preparados); `TakeFinishedDish` (`:326-332`) no otorga XP; el plato terminado otorga su `experienceReward` una sola vez al pagarse en `CustomerController.cs:1754`. Un completo italiano (`rec_completo_italiano`, `XP 28`) servido y pagado da 28 XP (más el bono de maestría correspondiente).

### 3.3 ¿Hay niveles inalcanzables?

**No.** Escenario con solo lo mínimo obligatorio + platillos:
- Para llegar a **L5** (requisito de `story_09_ampliar`): se necesitan 2.410 XP. Historia 01–08 + tutorial = 650 + 25 = 675 XP. Faltan 1.735 XP. Los servicios pagados obligatorios por historia hasta ese punto son 21 (3 de `story_01` + 15 de `story_06` + 3 de `sofia_01`/`story_08`): con completos (28 XP c/u) son 588 XP. Restan ~1.147 XP, cubribles con ~41 completos adicionales (41 × 28 = 1.148), más XP de arcos/diarias/crafteo.
- Para **L6** (3.950 XP): historia 01–11 + tutorial = 1.040 + 25 = 1.065 XP; faltan 2.885 XP (~103 completos adicionales sobre los 21 obligatorios, menos lo aportado por arcos/diarias).
- Para **L9** (11.940 XP): historia completa + tutorial = 1.700 + 25 = 1.725 XP; faltan 10.215 XP. Es alcanzable con ventas repetibles, arcos, diarias y crafteo, pero convierte L6–L9 en una fase de grinding largo. Se registra como observación de ritmo, **no como bloqueo** (no hay nivel inalcanzable).

---

## 4. Recetas y estaciones

### 4.1 Reglas de desbloqueo y pedido

- `RecipeManager.cs:108-191`: auto-desbloquea solo recetas con `discoveryMode == Automatico` (0 por defecto), `!hiddenInV1`, nivel ≥ `unlockLevel` y prerequisitos de maestría cumplidos (`requiredMasteryRecipeID`/`requiredMasteryStars`, `requiredTotalMasteryStars`).
- `GetAvailableMenuRecipes` / `IsRecipeOrderable` (`RecipeManager.cs:304-327`): un plato solo entra al menú de pedidos de clientes si no es `hiddenInV1`, está desbloqueado y existe una estación activa que pueda cocinarlo (`HasAvailableStationFor`, `:334-356`; `ProductionProfiles.CanCook`, p. ej. el Horno Industrial cubre recetas de Horno).
- `IngredientSO.IsPurchasable => buyPrice > 0 && preservationState != Descompuesto`. Todos los ingredientes tienen `unlockLevel: 1` salvo `ing_cabrito_*` (L10), `ing_churrasca_*` (L6), `ing_papaya_*` (L4), `ing_queso_cabra` (L6). Los ingredientes solo-elaborables (`buyPrice: 0`) son derivados de crafteo, no aparecen como requisito directo de las recetas tempranas.
- Recetas fijadas como ocultas en V1 (`hiddenInV1`): `rec_mote_con_huesillos`, `rec_pastel_de_choclo`, `rec_cazuela`, `rec_apple_pie`, `rec_hotdog`, `rec_burger`. No son bloqueos: es una decisión de catálogo V1.

### 4.2 Recetas automáticas por nivel (ordenadas por `unlockLevel`)

| Nivel | Recetas (estación; XP de plato; notas) |
|---|---|
| **L1** | `rec_completo_italiano` (Parrilla 1; XP 28), `rec_ensalada_chilena` (Cocina 0; XP 18), `rec_fries` (Freidora 3; XP 15), `rec_hallulla` (Horno 2; XP 14), `rec_lemon_pie` (Horno 2; XP 32), `rec_pan_amasado` (Horno 2; XP 15), `rec_pizza` (Horno 2; XP 40), `rec_ramen` (Cocina 0; XP 38), `rec_steak` (Parrilla 1; XP 45), `rec_strawberry_cake` (Horno 2; XP 50), `rec_sushi` (Cocina 0; XP 42), `rec_tacos` (Parrilla 1; XP 30), `rec_waffle` (Cocina 0; XP 24), `rec_queque_chocolate` (Horno 2; XP 20); bebidas (`rec_bebida_frutilla` Juguera 13, `rec_bebida_mandarina/manzana`), `rec_cafe` (Cafetera 4), `rec_te` (Hervidor 15), `rec_tostadas` (Tostadora 14). |
| **L2** | `rec_as_italiano` (Parrilla 1), `rec_completo_completo` (Parrilla 1), `rec_pebre` (Cocina 0; XP 16), `rec_dobladitas` (Horno 2; requiere `rec_pan_amasado` 1★). |
| **L3** | `rec_ave_palta` (Cocina 0), `rec_barros_jarpa` (Parrilla 1), `rec_completo_dinamico` (Parrilla 1), `rec_sopaipillas` (Freidora 3; XP 18), `rec_sopaipillas_pasadas` (Cocina 0). |
| **L4** | `rec_arroz_con_leche` (Cocina 0; XP 30), `rec_barros_luco` (Parrilla 1), `rec_chacarero` (Parrilla 1; XP 36), `rec_churrasco_italiano` (Parrilla 1). |
| **L5** | `rec_empanada_queso` (Freidora 3), `rec_leche_asada` (Horno 2), `rec_lomito_italiano` (Parrilla 1), `rec_mote_huesillos` (Cocina 0), `rec_pollo_frito` (Freidora 3); `rec_dulce_papaya_elqui` (`discoveryMode 1`, se descubre experimentando). |
| **L6** | `rec_calzones_rotos`, `rec_empanada_pino`, `rec_roscas`. |
| **L7** | `rec_carbonada`, `rec_churrasca_queso_cabra` (`disc 1`), `rec_pescado_frito` (Freidora 3; XP 45), `rec_charquican_con_huevo`. |
| **L8** | `rec_cazuela_pollo` (Cocina 0), `rec_cazuela_vacuno`, `rec_empanada_secreta_elqui` (`disc 1`), `rec_tomatican`. |
| **L9** | `rec_longaniza_con_papas`, `rec_pantrucas`, `rec_porotos_con_riendas`, `rec_porotos_granados`, `rec_salmon_grill`. |
| **L10+** | `rec_humitas`, `rec_lentejas_con_longaniza`, `rec_pastel_choclo_abuela` (`disc 2`), `rec_prietas_con_papas`, `rec_anticuchos`, etc. |

**Estaciones iniciales en `02_Restaurant.unity` (R15):** Cocina a gas (`stove_01`), Parrilla (`grill_01`), Freidora, Horno Industrial (cubre Horno), Fregadero, mesones (`kitchen_worktop`), Mesa de amasado, Molino, Procesador, Congelador/Refrigerador/Microondas. **No** hay Cafetera, Juguera, Tostadora, Hervidor ni Batidora al inicio: las recetas que las requieren simplemente no se ofrecen a clientes hasta comprar la estación (p. ej. `station_hervidor` 23.000, `station_cafetera` 90.000, `station_juguera` 36.000, `station_tostadora` 29.000, `station_batidora` 36.000; `ChileEconomyPrices.cs:117-123`). No bloquea la historia; solo reduce el menú inicial.

**Prerequisitos de maestría entre recetas:** solo 3 casos en todo el catálogo: `rec_dobladitas` → `rec_pan_amasado` 1★ (L2; 3 servicios pagados, factible), `rec_cazuela_vacuno` → `rec_cazuela_pollo` 2★ (L8), `rec_empanada_camaron_queso` → `rec_empanada_pino` 2★ (L13). No hay deadlock de maestría a bajo nivel.

### 4.3 Ingredientes comprables y precios runtime relevantes

`ChileEconomyPrices.cs:58-83` (por porción, CLP): `bread 80`, `meat/carne_vacuno 180`, `vienesa 160`, `vienesa_cocida 150`, `palta_molida 100`, `tomate_picado 60`, `mayonesa 50`, `lettuce 100`, `cheese 160`, `flour/leche 140/150`, `dough 200`, `sauce 200`, `ketchup 80`, `papa_frita 180`, `salmon 700`, `egg 80`, `tomate 60`, `papa_cocida 250`, `choclo_cocido 300`, `pollo_cocido 650`, `arroz 220`, `zapallo 240`, etc. IDs no catalogados pero comprables: 650 (`:166-167`). Ingrediente `buyPrice <= 0` no se toca (solo crafteo).

- **Completo italiano** (`rec_completo_italiano`): pan 80 + vienesa cocida 150 + palta molida 100 + tomate picado 60 + mayonesa 50 = **440** de insumos; precio de venta runtime **1.400** (`DishMenuPrices`, `:91-92`); margen bruto **960** por unidad.
- **Ensalada chilena**: tomate picado 60×2 + cebolla picada 190 = 310; venta runtime **950**.
- Todos los ingredientes de las recetas L1–L5 son comprables por el teléfono (`PhoneShopService` entrega directa o paquete buzón), y la entrega dispara `OnPhoneShopPurchased` / `NotifyDeliveredIngredients` → progreso de `CollectIngredients` de arcos (`PhoneShopService.cs:547-603`). La ciudad está bloqueada por defecto (`CityAccessConfig` modo `Bloqueada`, sin asset en `Resources/Config`), pero el teléfono cubre compras y aceptación de arcos (`PhoneUIController.Missions.cs:286-289,525-547,598-657`).

### 4.4 Muebles/estaciones relevantes (precio runtime vs asset)

| Mueble | Precio runtime | Nivel asset | Notas |
|---|---:|---:|---|
| `chair_wood` | 18.900 | 1 | Silla inicial |
| `station_hervidor` | 23.000 | 1 | Necesaria para `craft_te` (opcional, `tomas_02`) |
| `station_tostadora` | 29.000 | 1 | Recetas desayuno |
| `station_juguera` / `station_batidora` / `station_mesaamasado` / `station_procesador` / `station_microondas` / `kitchen_worktop` | 36.000 | 1–3 | `kitchen_worktop` es objetivo de `quest_lucas_02` |
| `table_wood` / `table_round` / `table_bistro_small` / `table_dining_white` / `table_round_wood` / `table_terrace_wicker` | 36.000 | 1–3 | `table_bistro_small` L2, `table_round` L1, `table_round_wood` L2, `table_dining_white` L3 |
| `station_cafetera` | 90.000 | 1 | — |
| `station_freidora` | 92.000 | 1 | Inicial en cocina |
| `station_fregadero` | 95.000 | 1 | Inicial |
| `station_congelador` / `station_horno` / `grill_01` | 100.000 | 1–2 | Congelador/Parrilla iniciales |
| `stove_01` | 105.000 | 1 | Inicial |
| `station_horno_industrial` | 108.000 | 3 | Inicial en cocina (cubre Horno) |
| `worker` (contratación) | 29.300 | — | `ChileEconomyPrices.cs:367-368` |

`BuildManager` gasta `selectedFurniture.cost` al colocar (`BuildManager.cs:868`, `:1794`) y emite `TriggerQuestProgressMade(QuestType.BuyFurniture, ...)` solo al completar la colocación (`:933`, `:1841`).

---

## 5. Expansiones: asset vs runtime

`ChileEconomyPrices.cs:127-130,361-366` sobrescribe `costGold` en memoria. Los assets conservan el valor original (10× menor):

| Expansión | Nivel | ★ requeridas | Costo asset | **Costo runtime** | XP | Vendible | Evidencia |
|---|---:|---:|---:|---:|---:|---|---|
| `exp_crops` (Huerto) | 2 | 1 | 30.000 | **300.000** | 100 | Sí | `exp_crops.asset:25-28`; `ChileEconomyPrices.cs:128` |
| `exp_terrace` (Terraza) | 2 | 1 | 35.910 | **359.100** | 60 | Sí | `exp_terrace.asset:25-28`; `ChileEconomyPrices.cs:129` |
| `exp_crafting` (Taller) | 4 | 6 | 22.030 | **220.300** | 150 | Sí | `ExpansionPrices`, `:128` |
| `exp_market` (Mercado) | 5 | 12 | 55.160 | **551.600** | 250 | Sí | `ExpansionPrices`, `:129` |
| `exp_kitchen` | 2 | 2 | 47.630 | 476.300 | — | **No** (`ExpansionCatalogGate.KitchenExpansionSellable = false`) | `ChileEconomyPrices.cs:128` |
| **Total 4 vendibles** | — | — | 143.100 | **1.431.000** | 560 | — | — |

- `ExpansionManager.CanUnlockExpansion` (`:91-140`) valida no nulo, no duplicado, vendible, nivel, monedas (`:123-125`) y estrellas totales. `UnlockExpansion` (`:177-220`) revalida, hace `SpendCoins(exp.costGold)` (`:187-188`), otorga `rewardXP`, aplica la sala, dispara `OnExpansionUnlocked`, `TriggerQuestProgressMade(UnlockExpansion, id, 1)` (`:210`) y guarda.
- `ExpansionUI.cs:176-242` muestra el costo runtime y bloquea el botón con motivos ("Monedas Insuficientes", nivel, estrellas). `ExpansionSign` abre la UI. El cartel de `exp_crops` está en `(-8.2, -0.5)` dentro del restaurante base y es accesible.
- `Room_Huerto` (`02_Restaurant.unity:22116,22140-22183`) es una habitación interior pegada al edificio con `isUnlocked: 0`, muro/puerta bloqueados y los 6 `CropPlot` ocultos hasta comprar `exp_crops`. Las cosechas (incluidas las misiones de fresas/tomate) requieren `exp_crops`.
- `ExpansionManager.LoadFromSaveData` no pasa por el gate (carga partidas antiguas sin revalidar).

---

## 6. Misiones de historia (`Resources/Quests/story_*.asset`)

Todas son `category: 0` (Historia), `isPartOfArc: 0`, recompensa +5 de reputación y se encolan con `MaxActiveHistoriaQuests = 1` (`QuestManager.cs:84`).

| ID | Nivel | Prerequisito | Tipo y objetivo | Monedas | XP | Evidencia / nota |
|---|---:|---|---|---:|---:|---|
| `story_01_abrir` | 1 | — | `ServeCustomers` ×3 | 12.000 | 60 | Bloqueada mientras el tutorial está activo (`QuestManager.cs:751-758`) |
| `story_02_completo` | 1 | `story_01_abrir` | `CookDishes` `rec_completo_italiano` ×3 | 14.000 | 65 | — |
| `story_03_elena` | 1 | `story_02_completo` | `StartMerchantMission` `quest_elena_01` ×1 | 15.000 | 70 | Se completa al **aceptar** el arco de Elena (`QuestManager.cs:609`) |
| `story_04_huerta` | 2 | `story_03_elena` | `HarvestCrops` `crop_tomate` ×4 | 16.000 | 75 | Oculta si no se compró `exp_crops` (`QuestManager.cs:760`); el tomate da 5 por cosecha (1 cosecha basta) |
| `story_05_tomas` | 2 | **`quest_elena_01`** (no `story_04`) | `StartMerchantMission` `quest_tomas_01` ×1 | 18.000 | 80 | `story_05_tomas.asset:35-37`; hueco narrativo H-02 |
| `story_06_reputacion` | 3 | `story_05_tomas` | `ServeCustomers` ×15 | 20.000 | 90 | — |
| `story_07_bruno` | 3 | `story_06_reputacion` | `StartMerchantMission` `quest_bruno_01` ×1 | 25.000 | 100 | Se completa al aceptar `quest_bruno_01` |
| `story_08_sofia` | 4 | `story_07_bruno` | `StartMerchantMission` `quest_sofia_01` ×1 | 28.000 | 110 | Se completa al aceptar `quest_sofia_01` |
| `story_09_ampliar` | 5 | `story_08_sofia` | `UnlockExpansion` `exp_terrace` ×1 | 35.000 | 120 | `story_09_ampliar.asset:18-37`; exige comprar Terraza (359.100) |
| `story_10_lucas` | 5 | `story_09_ampliar` | `StartMerchantMission` `quest_lucas_01` ×1 | 38.000 | 130 | Se completa al aceptar `quest_lucas_01` |
| `story_11_maestria` | 6 | `story_10_lucas` | `ReachTotalMasteryStars` 5 (target vacío) | 42.000 | 140 | `story_11_maestria.asset:18-21`; ver H-07 |
| `story_12_marina` | 6 | `story_11_maestria` | `StartMerchantMission` `quest_marina_01` ×1 | 45.000 | 150 | — |
| `story_13_amelia` | 7 | `story_12_marina` | `StartMerchantMission` `quest_amelia_01` ×1 | 50.000 | 160 | — |
| `story_14_arcos` | 8 | `story_13_amelia` | `CompleteMerchantMission` ×3 (target vacío) | 55.000 | 170 | Única `questType 12` real; requiere cerrar 3 arcos completos (`QuestManager.cs:1326-1331`) |
| `story_15_gran_cena` | 9 | `story_14_arcos` | `ServeCustomers` ×40 | 60.000 | 180 | — |
| **Suma** | — | — | — | **473.000** | **1.700** | 01–03 = 41.000; 01–04 = 57.000; 01–08 = 148.000; 01–10 = 221.000 |

`CompleteQuest` (`QuestManager.cs:1269-1387`) exige que la misión esté lista, marca completada, actualiza relación, acredita monedas con `CoinSource.Recompensa` (no `EarnCoins`), suma XP y reputación, desbloquea receta visible si la hay, intenta racha diaria, rellena slots y guarda.

### 6.1 Arcos de comerciantes (`quest_{merchant}_{01..03}.asset`)

`MaxActiveNonHistoriaQuests = 3`, las misiones de arco tienen `isPartOfArc: 1`, `category: 1` y se excluyen de la cola automática (`CollectEligibleQueuedQuests`); se aceptan desde el teléfono (`PhoneUIController.Missions.cs:525-657`) o desde el mundo si la ciudad estuviera abierta. `CheckArcOffer` (`QuestManager.cs:537-587`) exige prerequisitos, nivel `GetArcRequiredLevel = max(requiredLevel, unlockLevel de la receta objetivo)` (`:501-506`) y actitud si aplica.

| Misión `_01` | Nivel | Prereq | Objetivo | Recompensa de receta | ¿Ya auto-desbloqueada? | Recompensa runtime |
|---|---:|---|---|---|---|---|
| `quest_elena_01` | 1 | `story_02_completo` | `CollectIngredients` `ing_lettuce` ×3 | `rec_ensalada_chilena` | Sí, L1 | Banda Comerciante (10.000–30.000) |
| `quest_tomas_01` | 2 | `quest_elena_01` | `CookDishes` `rec_pan_amasado` ×1 | `rec_dobladitas` | Sí, L2 (si `rec_pan_amasado` 1★) | Banda Comerciante |
| `quest_bruno_01` | 3 | `story_06_reputacion` | `CollectIngredients` `ing_carne_vacuno` ×2 | `rec_chacarero` | Sí, L4 | Banda Comerciante |
| `quest_sofia_01` | 4 | `story_07_bruno` | `ServeCustomers` ×3 | `rec_pebre` | Sí, L2 | Banda Comerciante |
| `quest_lucas_01` | 5 | `story_09_ampliar` | `BuyFurniture` `table_bistro_small` ×1 | `rec_sopaipillas` | Sí, L3 | Banda Comerciante |
| `quest_marina_01` | 6 | `story_11_maestria` | `CollectIngredients` `ing_salmon` ×2 | `rec_pescado_frito` | Sí, L7 (se acepta en L6; requiere subir a L7 para usarla) | Banda Comerciante |
| `quest_amelia_01` | 7 | `story_12_marina` | `BuyFurniture` `table_round` ×1 | `rec_arroz_con_leche` | Sí, L4 | Banda Comerciante |

- Las misiones `_02`/`_03` encadenan `_01 → _02 → _03`. Ejemplos relevantes para el gasto: `quest_tomas_02` pide `craft_te` ×2 (requiere comprar `station_hervidor`, 23.000, no inicial); `quest_lucas_02` pide `BuyFurniture` `kitchen_worktop` ×1 (36.000, ver H-06); `quest_lucas_03` pide `UnlockExpansion` `exp_crops` (300.000); `quest_sofia_03` pide `EarnCoins` (reescalado a 25.000, `ChileEconomyPrices.cs:395-400`); `quest_marina_03` pide cocinar `rec_pescado_frito` ×2 en L7.
- `AcceptArcQuest` (`QuestManager.cs:592-616`) dispara `TriggerQuestProgressMade(QuestType.StartMerchantMission, quest.questID, 1)` (`:609`), por eso las 7 misiones de historia basadas en `StartMerchantMission` pasan a "Lista" en cuanto se acepta el arco correspondiente (comportamiento intencional avalado por `QuestColumnEditModeTests`). Solo `story_14_arcos` exige completar arcos (`CompleteMerchantMission` se emite al completarse las 3 misiones de un arco con `merchantID` no vacío, `QuestManager.cs:1318-1331`).

---

## 7. Misiones secundarias legacy y diarias

### 7.1 Legacy (11 assets sin `category:` en `Resources/Quests/`)

`QuestSO.category` tiene inicializador `QuestCategory.Secundaria` (`QuestSO.cs:120`), por lo que estos assets deserializan como Secundaria (no Historia), `chapter: 0`, `sortOrder: 0`. En `ClassifyQuestReward` (`ChileEconomyPrices.cs:179-191`) caen a banda `None` → piso 8.000 (`:233-237`). Se ordenan por `CompareQuestOrder` (`QuestManager.cs:821-834`: capítulo, sortOrder, ID natural) y `CollectEligibleQueuedQuests`/`FillAvailableQuestSlots` (`:862-939`) llenan los 3 slots no-Historia automáticamente. **No existe código de abandono/eliminación de misiones.**

Orden real de la cola no-Historia (ID natural dentro de capítulo 0 / sortOrder 0):

| # | ID | Objetivo (asset) | Requisito real | Recompensa runtime | ¿Completable al inicio? |
|---:|---|---|---|---:|---|
| 1 | `quest_amelia_kitchen` | `CookDishes` `rec_fries` ×5 | Freidora inicial; `ing_papa_frita` 180 + `ing_ketchup` 80 comprables | 8.000 + 45 XP | Sí, L1 |
| 2 | `quest_bake_pizzas` | `CookDishes` `rec_pizza` ×3 | Horno cubierto por Horno Industrial; `ing_dough` 200, `ing_sauce` 200, `ing_cheese` 160×2 comprables | 8.000 + 45 XP | Sí, L1 |
| 3 | `quest_bruno_grill` | `CookDishes` `rec_completo_italiano` ×4 | Parrilla inicial; insumos comprables | 8.000 + 50 XP | Sí, L1 (texto dice "hamburguesas", H-08) |
| 4 | `quest_earn_coins` | `EarnCoins` 500 → **25.000** | `ChileEconomyPrices.cs:395-400` | 8.000 + 60 XP | Sí (con ventas) |
| 5 | `quest_elena_garden` | `HarvestCrops` `crop_strawberry` ×6 | **`exp_crops` 300.000** (`Room_Huerto` bloqueada) | 8.000 + 40 XP | **No** hasta comprar Huerta |
| 6 | `quest_harvest_strawberries` | `HarvestCrops` `crop_strawberry` ×8 | **`exp_crops` 300.000** | 8.000 + 35 XP | **No** hasta comprar Huerta |
| 7 | `quest_lucas_terrace` | `UnlockExpansion` `exp_terrace` ×1 | **Gastar 359.100** | 8.000 + 80 XP | **No** hasta comprar Terraza |
| 8 | `quest_marina_salmon` | `CookDishes` `rec_salmon_grill` ×2 | `requiredLevel: 9` (`quest_marina_salmon.asset:28`) | 8.000 + 60 XP | **No** hasta L9 |
| 9 | `quest_serve_burgers` | `CookDishes` `rec_completo_italiano` ×5 | Texto: "hamburguesas" (H-08) | 8.000 + 40 XP | Bloqueada tras #5–#8 en la cola |
| 10 | `quest_sofia_prestige` | `EarnCoins` 600 → **25.000** | `ChileEconomyPrices.cs:395-400` | 8.000 + 70 XP | Bloqueada tras #5–#8 en la cola |
| 11 | `quest_tomas_flour` | `Craft` `craft_flour` ×3 | `craft_flour`: `ing_potato`×2 → `ing_flour`×2, estación 0, L1 (`craft_flour.asset:18-27`); factible desde L1 | 8.000 + 45 XP | Bloqueada tras #5–#8 en la cola |

**Consecuencia numérica:** al completar el tutorial y activarse la cola, los 3 slots no-Historia quedan ocupados por #1–#3 (factibles). Al completarlas entran #4 (factible) y luego #5/#6, que exigen comprar `exp_crops` (300.000) para obtener 8.000 cada una. Una vez comprada la Huerta y completadas #5/#6, los slots pasan a #7 (`exp_terrace` 359.100 por 8.000) y #8 (bloqueada hasta L9). Por lo tanto, **desde L1 y hasta comprar Terraza y alcanzar L9, al menos 2 de los 3 slots no-Historia quedan permanentemente ocupados por misiones no abandonables**, y #9–#11 (que sí serían factibles) no llegan a mostrarse. No bloquea la historia (que tiene su propio slot) ni el progreso, pero degrada la columna de misiones y la percepción de recompensa (gastar 359.100 para recibir 8.000).

### 7.2 Diarias (`Resources/Quests/Daily/`)

12 assets `daily_*` (categoría Diaria, banda 8.000–20.000). `SelectDailyQuests` (`QuestManager.cs:1599-1640`) filtra por nivel, excluye diarias de cosecha si no hay `exp_crops` (`:1614`) y las ligadas a la ciudad si está bloqueada (`:1615`). Ejemplos: `daily_01_serve_3` (L1), `daily_02_earn_5000` (objetivo runtime 25.000, L1), `daily_03_cook_completo` (L1), `daily_04_cook_pan_amasado` (L1), `daily_06_cook_ensalada` (L1), `daily_07_serve_6` (L2), `daily_08_cook_sopaipillas` (L3), `daily_09_harvest_any` (L2, excluida sin Huerta), `daily_11_earn_15000` (runtime 25.000, L4), `daily_12_serve_10` (L5). No bloquean; son fuente repetible de monedas/XP y alimentan la racha (`2000 * racha`, tope 20.000).

---

## 8. Escenarios económicos numéricos (runtime)

**Supuestos:** capital inicial 250.000 (`ChileEconomyPrices.cs:17`); solo ingresos garantizados (tutorial, nivel, historia), **sin contar** ventas, arcos, diarias, misiones secundarias ni descuentos por insumos/equipamiento. Un completo italiano aporta 1.400 de ingreso y 440 de insumos → **960 de margen neto** (28 XP).

| Hito | Supuesto | Saldo garantizado | Compromiso | Resultado |
|---|---|---:|---:|---|
| Inicio | L1, sin tutorial | 250.000 | `exp_crops` 300.000 | **Insuficiente: faltan 50.000** (≈53 completos netos o 36 ventas brutas) |
| Fin `story_03` (L2) | 250.000 + 15.000 tutorial + 41.000 historia 01–03 + 10.000 bono L2 | **316.000** | `exp_crops` 300.000 | Alcanza con 16.000 de margen **solo si no se gastó nada más**. Comprar `station_hervidor` (23.000) o un trabajador (29.300) o una mesa (36.000) reabre un déficit de 7.000 / 13.300 / 20.000 |
| Antes de `story_09` (L5), con Huerta comprada | 250.000 + 15.000 + 148.000 (historia 01–08) + 70.000 (bonos L2–L5) − 300.000 (`exp_crops`) | **183.000** | `exp_terrace` 359.100 + 1★ | **Déficit de 176.100** (≈184 completos netos; 126 ventas brutas de 1.400) |
| Antes de `story_09` (L5), sin comprar Huerta (bypass H-02) | 250.000 + 15.000 + 132.000 (historia 01–03, 05–08) + 70.000 | **467.000** | `exp_terrace` 359.100 + 1★ | Alcanza, quedan 107.900 (pero se pierde `story_04`: −16.000, −75 XP, −5 rep, y no se accede a la Huerta) |
| Tras comprar Terraza y cobrar `story_09` (con Huerta) | 183.000 − 359.100 + 35.000 | **−141.100** | — | El jugador necesitó generar al menos 176.100 adicionales antes de comprar y queda en negativo contable hasta nuevas ventas |
| Acumulado hasta `story_15` (L9) | 250.000 + 15.000 + 220.000 (bonos L2–L9) + 473.000 (historia) | **958.000** | 4 expansiones vendibles = 1.431.000 | **Déficit de 473.000** (≈493 completos netos) a cubrir con ventas, arcos (10.000–30.000 c/u), diarias (8.000–20.000) y secundarias (8.000) |

**Lectura:** no hay deadlock económico porque las ventas de platos son repetibles y los márgenes son positivos (completo: +960 neto por unidad), pero el salto de costos ×10 coloca dos muros de grind: la primera expansión (300.000, justo por encima del capital inicial de 250.000) y, sobre todo, la Terraza obligatoria de `story_09` (359.100) que, si se compró la Huerta que pide `story_04`, deja 176.100 de déficit incluso sin contar ningún otro gasto. El jugador que sigue la ruta de la Huerta (cosechar, misiones de fresas, tutorial por vía agrícola) es penalizado económicamente frente al que la omite (H-02).

---

## 9. Hallazgos detallados

### H-01 — Costos de expansiones ×10 en runtime y muros económicos de 300.000 / 359.100 · **Severidad: Alta**

- **Evidencia:**
  - `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:17` (`InitialWorkingCapital = 250000`), `:127-130` (`ExpansionPrices`: `exp_crafting:220300;exp_crops:300000;exp_kitchen:476300;exp_market:551600;exp_terrace:359100`), `:361-366` (sobrescritura de `costGold`), `:407-408` (aplicación antes de cargar escenas).
  - `Assets/_Projet/Resources/Expansions/exp_crops.asset:26` (`costGold: 30000`), `exp_terrace.asset:26` (`costGold: 35910`).
  - `Assets/_Projet/Resources/Quests/story_09_ampliar.asset:18-37` (`questType: 7`, `targetID: exp_terrace`, `requiredLevel: 5`, prereq `story_08_sofia`).
  - `Assets/_Projet/Scripts/Managers/ExpansionManager.cs:123-125,187-188`.
  - `Assets/_Projet/Scripts/Core/Editor/ChileEconomy2026EditModeTests.cs:168-185` (asserta `exp_crops` 300000: el override es intencional en tests, pero contradice el capital inicial y el valor de los assets).
- **Escenario concreto:** partida nueva con 250.000. El cartel de `exp_crops` ya es accesible en el restaurante base, pero `CanUnlockExpansion` (`ExpansionManager.cs:123-125`) rechaza la compra por saldo insuficiente: faltan 50.000. Tras tutorial + `story_01..03` + bono L2 el saldo garantizado es 316.000: alcanza con 16.000 de margen solo sin ningún otro gasto. Al llegar a L5 y `story_08`, con Huerta comprada (−300.000), el saldo garantizado es 183.000 y `story_09_ampliar` exige desembolsar 359.100 por `exp_terrace` (1★): déficit de **176.100** (≈184 completos netos a 960). El total de las 4 expansiones vendibles asciende a 1.431.000 frente a 958.000 de ingresos garantizados máximos hasta L9 (déficit 473.000).
- **Impacto:** muro de grind en las primeras horas y desincentivo a comprar la Huerta; el jugador que compra la primera expansión queda sin liquidez para la Terraza obligatoria de la historia. No es deadlock porque las ventas repetibles cubren la diferencia.
- **Severidad:** Alta (fricción económica grave en ruta obligatoria; no bloqueo absoluto).

### H-02 — `story_04_huerta` omitible y salto narrativo a `story_05_tomas` · **Severidad: Media**

- **Evidencia:**
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:760`: `if (quest.questID == HuertaStoryID && !HasPurchasedExpansion("exp_crops")) return false;`
  - `Assets/_Projet/Resources/Quests/story_04_huerta.asset:35-37`: `requiredLevel: 2`, prereq `story_03_elena`.
  - `Assets/_Projet/Resources/Quests/story_05_tomas.asset:35-37`: `requiredLevel: 2`, prereq `quest_elena_01` (no `story_04_huerta`).
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:84,894-939` (`MaxActiveHistoriaQuests = 1`; `FillAvailableQuestSlots` salta la historia no elegible y toma la siguiente elegible).
  - Test que codifica el comportamiento: `QuestColumnEditModeTests.cs:648-673` (`LockedHuerta_DefersUntilPurchaseAndFreeSlot`).
- **Escenario concreto:** jugador completa `story_03_elena` y acepta `quest_elena_01` (L1/L2) sin comprar `exp_crops`. `story_04_huerta` queda inelegible por código; `story_05_tomas` cumple prereq `quest_elena_01` + nivel 2 y se activa/completa al aceptar `quest_tomas_01`. La trama de la Huerta nunca se muestra hasta comprarla. Inversamente, quien sí compra `exp_crops` (300.000) debe cosechar 4 tomates y queda expuesto al déficit de H-01.
- **Impacto:** la progresión narrativa y la economía divergen según una decisión opcional; la "misión de la Huerta" no es obligatoria pese a formar parte del capítulo 2. No bloquea.
- **Severidad:** Media.

### H-03 — Cola de misiones secundarias legacy: slots copados, no abandonables, con misiones que exigen expansiones · **Severidad: Media**

- **Evidencia:**
  - `Assets/_Projet/Scripts/ScriptableObjects/QuestSO.cs:120`: `public QuestCategory category = QuestCategory.Secundaria;`
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:84-86` (`MaxActiveHistoriaQuests=1`, `MaxActiveNonHistoriaQuests=3`, `DailyQuestsPerDay=3`), `:821-834` (`CompareQuestOrder`), `:862-892` (`CollectEligibleQueuedQuests`), `:894-939` (`FillAvailableQuestSlots`).
  - `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:179-191` (`ClassifyQuestReward` devuelve `None` para estas misiones), `:233-237` (piso 8.000).
  - Assets: `quest_elena_garden.asset:18-24` (`HarvestCrops crop_strawberry ×6`, asset reward 180), `quest_harvest_strawberries.asset:18-24` (`crop_strawberry ×8`, asset 160), `quest_lucas_terrace.asset:18-24` (`UnlockExpansion exp_terrace`, asset 350), `quest_marina_salmon.asset:18-28` (`rec_salmon_grill ×2`, `requiredLevel: 9`), `quest_earn_coins.asset:21-23` (`requiredAmount: 500`, asset 250), `quest_sofia_prestige.asset:21-23` (`requiredAmount: 600`, asset 300); `ChileEconomyPrices.cs:395-400` fuerza `requiredAmount = 25000` en `EarnCoins` con objetivo < 15.000.
  - `Room_Huerto` bloqueada (`02_Restaurant.unity:22140-22183`): sin `exp_crops` no hay parcelas accesibles para cosechar fresas.
- **Escenario concreto:** desde el arranque de la partida (el tutorial solo bloquea `story_01_abrir`, no la cola no-Historia), los 3 slots no-Historia se llenan con #1 `quest_amelia_kitchen`, #2 `quest_bake_pizzas`, #3 `quest_bruno_grill` (todas factibles, 8.000 cada una). Al completarlas entran #4 `quest_earn_coins` (25.000 de ventas → 8.000) y #5/#6 de fresas, que exigen comprar `exp_crops` (300.000) para cobrar 8.000 cada una. Después quedan #7 `quest_lucas_terrace` (gastar 359.100 → 8.000) y #8 `quest_marina_salmon` (L9). Resultado: 2 de los 3 slots quedan tomados durante horas por misiones no abandonables, y #9–#11 (`quest_serve_burgers`, `quest_sofia_prestige`, `quest_tomas_flour`) no aparecen hasta resolver las anteriores.
- **Impacto:** columna de misiones secundarias saturada con objetivos de bajo retorno y dependientes de expansiones; el jugador no puede liberar slots ni acceder a las misiones factibles restantes. No afecta a la historia principal ni a la posibilidad de ganar dinero.
- **Severidad:** Media (diseño/UX de misiones).

### H-04 — Gates de maestría de `exp_crafting` (6★) y `exp_market` (12★) castigan la especialización · **Severidad: Media**

- **Evidencia:** `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs:41` (`CumulativeThresholds = {0,3,8,15,25,40}`), `:301-338` (`RecordSuccessfulServing`: 1★ a las 3, 2★ a las 8, 3★ a las 15, 4★ a las 25, 5★ a las 40, tope 5★ por receta), `:354-356` (emisión de eventos); `exp_crafting` requiere nivel 4 y 6★; `exp_market` requiere nivel 5 y 12★ (assets de expansión).
- **Escenario concreto:** un jugador que sirve 100 completos italianos obtiene como máximo 5★ en esa receta (tope 40 servicios) y **no cumple** las 6★ de `exp_crafting` (L4) ni las 12★ de `exp_market` (L5). Para 6★ el mínimo es 24 servicios pagados repartidos en 3 recetas (2★+2★+2★ = 8+8+8); para 12★ el mínimo es 36 servicios en 12 recetas (12 × 1★ × 3) o 48 en 6 recetas (6 × 2★ × 8). Los servicios obligatorios por historia antes de L5 son 21 (3 de `story_01`, 15 de `story_06`, 3 de `sofia_01`/`story_08`). Al L4 existen 27 recetas pedibles con estaciones iniciales (L1: 14; L2: 4; L3: 5; L4: 4), suficientes para repartir 6★/12★.
- **Impacto:** ambos gates son alcanzables y no bloquean (las expansiones no son exigidas por la historia principal salvo Huerta/Terraza), pero un jugador especializado queda bloqueado sin explicación visible. La UI no informa que las estrellas deben repartirse entre recetas.
- **Severidad:** Media (fricción de diseño; no bloqueo).

### H-05 — Recompensas de receta de los arcos `_01` redundantes · **Severidad: Baja**

- **Evidencia:** `RecipeManager.cs:108-191` (auto-desbloqueo por nivel), `QuestManager.cs:501-506` (`GetArcRequiredLevel = max(requiredLevel, target recipe unlockLevel)`), assets de recompensa en `quest_elena_01`, `quest_tomas_01`, `quest_bruno_01`, `quest_sofia_01`, `quest_lucas_01`, `quest_marina_01`, `quest_amelia_01`.
- **Escenario concreto:** al aceptar `quest_tomas_01` (L2) la recompensa `rec_dobladitas` (unlockLevel 2, requiere `rec_pan_amasado` 1★) ya está disponible por auto-desbloqueo; `quest_marina_01` se acepta en L6 y entrega `rec_pescado_frito` (unlockLevel 7), que el jugador desbloquea igual al subir a L7; `quest_amelia_01` (L7) entrega `rec_arroz_con_leche` (unlockLevel 4), ya disponible desde L4. Los 7 casos son redundantes.
- **Impacto:** la recompensa prometida por el arco no aporta valor real; solo las monedas/XP/relación lo hacen.
- **Severidad:** Baja.

### H-06 — `BuyFurniture` solo progresa al colocar el mueble durante la misión · **Severidad: Baja**

- **Evidencia:** `Assets/_Projet/Scripts/Building/BuildManager.cs:933,1841` (`TriggerQuestProgressMade(QuestType.BuyFurniture, ...)` al completar colocación); `Assets/_Projet/Resources/Quests/quest_lucas_02.asset:17-24` (`targetID: kitchen_worktop`, `requiredAmount: 1`, `rewardCoins: 190`); `quest_lucas_01.asset` (`targetID: table_bistro_small`); `quest_amelia_01.asset` (`targetID: table_round`); `ChileEconomyPrices.cs:117,124-125` (cada mueble cuesta 36.000 en runtime).
- **Escenario concreto:** la cocina inicial ya incluye mesones `kitchen_worktop` (R15, `02_Restaurant.unity`). Al activarse `quest_lucas_02` (L5), si el jugador no mueve/coloca un mesón existente durante la misión, debe comprar otro por 36.000. En `quest_lucas_01` (L5) y `quest_amelia_01` (L7) debe comprar `table_bistro_small` y `table_round` (36.000 cada uno) si no los tenía; comprarlos antes de aceptar la misión no cuenta.
- **Impacto:** gasto extra no anticipado en misiones de arco; mitigable porque las mesas compradas quedan en el restaurante y el dinero es obtenible.
- **Severidad:** Baja.

### H-07 — `story_11_maestria` no sincroniza estrellas ya obtenidas al activarse · **Severidad: Baja**

- **Evidencia:** `Assets/_Projet/Resources/Quests/story_11_maestria.asset:18-21` (`questType: 9`, `requiredAmount: 5`, target vacío); `RecipeMasteryManager.cs:330-333,356` (el evento `ReachTotalMasteryStars` solo se emite cuando `newStars > previousStars`); `QuestManager.cs:1692-1739` (`SyncOneTimeQuestProgress` solo sincroniza `StartMerchantMission`, `UnlockExpansion` y `CompleteMerchantMission`).
- **Escenario concreto:** jugador llega a L6 con 8+8+5 = 5★ totales antes de activar `story_11_maestria`. Al activarse, la misión queda en 0/5 (no se sincroniza); la siguiente subida de estrella de cualquier receta emite `GetTotalMasteryStars() ≥ 5` y la completa. No hay deadlock porque siempre quedan recetas por subir (el tope de 5★ exige 40 servicios en una misma receta).
- **Impacto:** la misión puede aparecer sin progreso pese a cumplirse el requisito; se resuelve sirviendo una receta hasta su próxima estrella.
- **Severidad:** Baja.

### H-08 — Textos y objetivos inconsistentes en misiones legacy · **Severidad: Baja**

- **Evidencia:** `quest_bruno_grill.asset:17-21` ("Asa 4 hamburguesas..." → `targetID: rec_completo_italiano`), `quest_serve_burgers.asset:18-21` (título/descripción de hamburguesas → `rec_completo_italiano` ×5), `quest_marina_salmon.asset:18-28` (`requiredLevel: 9`), `quest_lucas_terrace.asset:18-24` (recompensa asset 350 → runtime 8.000 frente a 359.100 de gasto).
- **Escenario concreto:** completar `quest_bruno_grill` cocinando completos italianos, aunque el texto pida hamburguesas; `quest_serve_burgers` igual. `quest_lucas_terrace` paga 8.000 por comprar la Terraza de 359.100.
- **Impacto:** confusión del jugador y percepción de recompensa inversa; no bloquea.
- **Severidad:** Baja.

---

## 10. Reputación y maestría: verificación de alcanzabilidad

- **Maestría (`RecipeMasteryManager.cs:41,301-338`):** umbrales acumulados de servicios pagados por receta: 1★ = 3, 2★ = 8, 3★ = 15, 4★ = 25, 5★ = 40. Las estrellas totales son la suma por receta (`GetTotalMasteryStars`).
  - `exp_crops` y `exp_terrace` (1★): 3 servicios pagados de una receta (se cumplen con los primeros clientes de `story_01`). Factible.
  - `exp_crafting` (6★, L4): mínimo 24 servicios en 3 recetas. Factible.
  - `exp_market` (12★, L5): mínimo 36 servicios en 12 recetas (o 48 en 6). Factible; requiere variedad (H-04).
  - `story_11_maestria` (5★, L6): alcanzable con 8+8+5 servicios en 3 recetas; los servicios obligatorios de historia antes de L6 son 21 (`story_01` 3 + `story_06` 15 + `sofia_01` 3). Factible.
- **Reputación (verificado en pasada previa):** hitos cada 20 puntos, hasta 5★ (100 de reputación). Recompensas: 1★ → `rec_empanada_pino` (L6), 2★ → `chair_cushion`, 3★ → `rec_curanto_en_olla`, 4★ → `table_round_wood`, 5★ → `rec_dulce_papaya_elqui`. Inicio con 10 de reputación; cada servicio pagado suma la reputación de la receta/cliente (por defecto 2) y cada fallo resta 3. Las 15 historias suman +75 de reputación (5 cada una) además de servicios y arcos, por lo que los 100 son alcanzables sin depender de maestría. No se encontró bloqueo.
- **Nota de alcance:** el detalle línea a línea de los hitos de reputación no se releyó en esta pasada; se mantiene como verificación de la ronda anterior y no se usa como evidencia de ningún hallazgo.

---

## 11. Flujo inicial verificado (sin bloqueos)

1. Inicio: 250.000 monedas, L1, 0 XP, rep 10, tutorial activo. Pack inicial (`RestaurantBootstrap.cs:1104-1120`): `ing_meat`×5, `ing_bread`×5, `ing_cheese`×5, `ing_strawberry`×5, `ing_potato`×5 (todos comprables).
2. Tutorial (`TutorialManager.cs:113-179`): paso 0 (cosechar) avanza con `OnCropHarvested` o, mientras `exp_crops` esté bloqueada, con compra/entrega del teléfono (`OnPhoneShopPurchased`/`OnPhoneShopParcelClaimed`); paso 1 con `OnCookingStarted` de cualquier plato; paso 2 con `OnCustomerServed(satisfied=true)`; pasos 3–4 por botón. `CompleteTutorial` (`:262-293`) da +15.000 monedas, +25 XP, recarga misiones y guarda.
3. `story_01_abrir` se activa al terminar el tutorial (`QuestManager.cs:751-758`); `story_01..03` son completables con `rec_completo_italiano` (Parrilla inicial) y `rec_ensalada_chilena` (Cocina inicial). La salida a la ciudad está bloqueada, pero el teléfono cubre compras y misiones.
4. La primera sesión puede llegar a L2 y a `story_03_elena`; el cartel de `exp_crops` es accesible y `ExpansionUI` informa correctamente el costo runtime de 300.000, el nivel 2 y la 1★.

---

## 12. Hipótesis descartadas (verificaciones negativas)

| Hipótesis | Veredicto | Razón / evidencia |
|---|---|---|
| Las misiones secundarias sin `category:` se clasifican como Historia y reciben 15.000–45.000 | **Falso** | `QuestSO.cs:120` inicializa `Secundaria`; `ClassifyQuestReward` (`ChileEconomyPrices.cs:179-191`) las manda a banda `None` → piso 8.000 (`:233-237`). |
| Las recompensas de arcos `story_03/05/...` esperan a que el comerciante complete su misión | **Falso** | Son `questType: 11` (`StartMerchantMission`) y completan al aceptar la misión `_01` (`QuestManager.cs:609`; `story_05_tomas.asset:18`). Solo `story_14_arcos` es `questType: 12` (`CompleteMerchantMission`). |
| `story_05_tomas` exige `story_04_huerta` | **Falso** | Su prerequisito es `quest_elena_01` (`story_05_tomas.asset:36-37`). |
| El XP de cocina se cuenta doble (estación + pago) | **Falso** | `CollectPreparedIngredient` (`CookingStation.cs:316-325`) solo aplica a recetas con `outputIngredient != null`; `TakeFinishedDish` (`:326-332`) no da XP; el plato da XP una vez al pagarse (`CustomerController.cs:1754`). |
| Hay niveles inalcanzables por la curva de XP | **Falso** | Cálculo en 3.3: L5 alcanzable con ~62 completos servidos (21 obligatorios + 41 extra); L6–L9 son grindy pero alcanzables con ventas, arcos, diarias y crafteo. |
| Las recetas L1–L5 exigen estaciones o ingredientes inobtenibles | **Falso** | Ingredientes comprables por teléfono; Cocina/Parrilla/Freidora/Horno Industrial (cubre Horno)/mesones/Molino/Procesador/Congelador iniciales. Las recetas de Cafetera/Juguera/Hervidor/Tostadora/Batidora no se ofrecen a clientes hasta comprar la estación (`RecipeManager.cs:304-356`), pero no son exigidas por la historia. |
| No hay dinero suficiente para comprar las expansiones (deadlock económico) | **Falso, pero con muro de grind** | Las ventas son repetibles y rentables (completo +960 neto). El déficit existe (H-01) pero se cubre vendiendo; no hay deadlock. |
| El `LevelUpModal` no otorga monedas / no está activo | **Falso** | `LevelUpModalUI.cs:161-166` otorga `newLevel * 5000`; el GO está inactivo en escena pero `QuestHUDTrackerUI.Start` llama `LevelUpModalUI.Install` (`QuestHUDTrackerUI.cs:80-84`; `LevelUpModalUI.cs:25-45`). |
| Los costos de expansión de los assets (30.000, etc.) son los que ve el jugador | **Falso** | `ChileEconomyPrices.cs:127-130,361-366` los sobrescribe ×10 en runtime antes de cargar escenas (`:407-408`). |

---

## 13. Limitaciones de la auditoría

- No se ejecutó Unity ni se validó en tiempo real el balance de paciencia/propinas de clientes (`CustomerController`), el tiempo de cocina ni la frecuencia de aparición de clientes; el análisis económico usa precios y recompensas de assets y código.
- Los valores de recompensa runtime de los arcos de comerciantes están en banda 10.000–30.000 (`ChileEconomyPrices.cs:25-26,201-203`) y no se calculó el valor exacto por misión; por eso no se incluyeron en los saldos "garantizados", solo como fuente adicional.
- Los hitos de reputación se tomaron de la verificación de la ronda anterior y no se releyeron en esta pasada.
- No se modificó ningún asset, script, escena, test ni archivo de git; el único archivo creado es este informe.
