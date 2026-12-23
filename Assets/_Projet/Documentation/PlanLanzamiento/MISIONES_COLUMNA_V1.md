# Columna de misiones v1.1 - pase de datos (VDC-L2-05)

**Estado:** `ENTREGADA_PARA_REVISION`. El propietario aprueba esta tabla antes de tocar cualquier asset de misión.
**Fecha:** 2026-12-17. **Agente:** SubQ Savant 1.4 Free (opencode). **Base:** borrador de dirección del 2026-12-15 (reglas §1) + lectura directa de los 59 QuestSO de `Assets/_Projet/Resources/Quests/` (47 en la raíz + 12 en `Daily/`).
**Alcance:** solo diseño. Este documento NO aplica cambios: ningún `.asset`, `.meta`, escena, código ni arte fue modificado.

---

## 0. Resumen ejecutivo

| Métrica | Resultado |
|---|---|
| QuestSO leídos | **59** = 15 Historia + 21 arcos de comerciante + 11 secundarias generales + 12 diarias |
| "Las 32 misiones" del encargo | **21 arcos + 11 secundarias generales = 32**. La Historia Cap. 1-5 son las 15 `story_*` y las 12 diarias van en el anexo A |
| Misiones que exigen físicamente `05_Vicuna` | **0** |
| Misiones que dependen del canal teléfono con la ciudad bloqueada | **28** (7 entradas de Historia + 21 encargos de arco) |
| Duplicados reales de objetivo | **3** (D1, D2, D3) + solapes del pool diario (D4) |
| Secundarias sin campos L2 serializados | **11** (10 sin ningún campo L2; `quest_marina_salmon` solo tiene `requiredLevel`) |
| Dato del borrador anterior desactualizado | `quest_amelia_02` es **N8** (asset, receta y generador), no N7 |

---

## 1. Reglas de diseño (heredadas del borrador 2026-12-15)

1. **Una historia, siempre visible:** exactamente 1 misión de Historia activa; el tracker la muestra como "Próximo objetivo".
2. **Como máximo 3 secundarias activas:** las demás quedan en cola (`Disponible`) y se ven en la app Misiones del teléfono.
3. **Nada imposible:** una misión no se activa si su receta, cultivo, mueble o expansión objetivo no se puede conseguir al nivel del jugador (`requiredLevel` >= `unlockLevel` del objetivo).
4. **Los comerciantes se presentan de a uno:** cada arco se abre con una misión de Historia que lleva al jugador al puesto (o a la app del teléfono cuando la ciudad está bloqueada).
5. **Nada de duplicados:** dos misiones activas nunca piden el mismo objetivo.
6. **Las recompensas pesan:** valores explícitos en CLP, recalibrados con `VDC-L3-02`. Los montos actuales de los assets son los que se listan abajo, sin cambios.

---

## 2. Cómo leer este documento

- **Actual:** lo que dice el asset, con archivo y línea cuando importa. Es la fuente de verdad.
- **Propuesta:** diseño a aprobar. No está aplicado.
- **Tipo:** nombre del enum y su número (`QuestType`: 0 CookDishes, 1 HarvestCrops, 2 ServeCustomers, 3 EarnCoins, 4 BuyFurniture, 5 CollectIngredients, 6 CraftItems, 7 UnlockExpansion, 8 MasterRecipe, 9 ReachTotalMasteryStars, 10 ReachRecipeStars, 11 StartMerchantMission, 12 CompleteMerchantMission, 13 UnlockMerchantRecipe, 14 ImproveMerchantRelationship, 15 UseMiracle; `QuestSO.cs:5-25`).
- **Categoría:** 0 Historia, 1 Comerciante, 2 Diaria, 3 Secundaria (`QuestSO.cs:27-33`).
- **Recompensa:** `oro / XP / reputación`. Cuando hay receta desbloqueada se indica su nombre; el GUID se resolvió contra los `.meta` de `Resources/Recipes`.
- **Ciudad bloqueada (05_Vicuna cerrada por `CityAccessConfig`):**

| Código | Significado |
|---|---|
| `R` | Se completa dentro de `02_Restaurant` (cocina, comedor, construcción, expansiones interiores, tienda del teléfono y buzón). |
| `T` | La interacción con el comerciante (aceptar encargo, diálogo) se hace por la app Misiones del teléfono mientras la ciudad está bloqueada (R12; `PhoneUIController.Missions.cs:501-507,519,538-539`). |
| `H` | Depende del huerto interior `exp_crops` (no de la ciudad). |
| `C` | El capítulo final del arco exige actitud; se elige en `QuestUI` del restaurante (`QuestUI.cs:476-483`). |
| `D` | Duplicado: retirar o fusionar. |
| `X` | Dependería físicamente de la ciudad. **Ninguna misión tiene X.** |

---

## 3. Historia Capítulo 1-5 (15 assets existentes, `category = Historia`)

Los 15 `story_*` ya existen, están completos y son generados por `StoryQuestGenerator.cs:75-211`. Cap. 1 = misiones 1-3, Cap. 2 = 4-6, Cap. 3 = 7-9, Cap. 4 = 10-12, Cap. 5 = 13-15.

| # | Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Cap/Orden | Ciudad |
|---|---|---|---|---|---|---|---|---|
| 1 | `story_01_abrir.asset` | Abrir las puertas | ServeCustomers (2) -> cualquiera x3 | 1 | - | 12.000 / 60 / 5 | 1 / 1 | `R` |
| 2 | `story_02_completo.asset` | Completos de la casa | CookDishes (0) -> `rec_completo_italiano` x3 | 1 | `story_01_abrir` | 14.000 / 65 / 5 | 1 / 2 | `R` |
| 3 | `story_03_elena.asset` | Visita a Elena | StartMerchantMission (11) -> `quest_elena_01` x1 | 1 | `story_02_completo` | 15.000 / 70 / 5 | 1 / 3 | `T` (el texto nombra el bulevar norte) |
| 4 | `story_04_huerta.asset` | Tomates de la huerta | HarvestCrops (1) -> `crop_tomate` x4 | 2 | `story_03_elena` | 16.000 / 75 / 5 | 2 / 4 | `R+H` |
| 5 | `story_05_tomas.asset` | La hornada de Tomás | StartMerchantMission (11) -> `quest_tomas_01` x1 | 2 | `quest_elena_01` | 18.000 / 80 / 5 | 2 / 5 | `T` |
| 6 | `story_06_reputacion.asset` | De boca en boca | ServeCustomers (2) -> cualquiera x15 | 3 | `story_05_tomas` | 20.000 / 90 / 5 | 2 / 6 | `R` |
| 7 | `story_07_bruno.asset` | El corte de Bruno | StartMerchantMission (11) -> `quest_bruno_01` x1 | 3 | `story_06_reputacion` | 25.000 / 100 / 5 | 3 / 7 | `T` |
| 8 | `story_08_sofia.asset` | Lección de Sofía | StartMerchantMission (11) -> `quest_sofia_01` x1 | 4 | `story_07_bruno` | 28.000 / 110 / 5 | 3 / 8 | `T` |
| 9 | `story_09_ampliar.asset` | Abrir la terraza | UnlockExpansion (7) -> `exp_terrace` x1 | 5 | `story_08_sofia` | 35.000 / 120 / 5 | 3 / 9 | `R` |
| 10 | `story_10_lucas.asset` | Ordenar el salón | StartMerchantMission (11) -> `quest_lucas_01` x1 | 5 | `story_09_ampliar` | 38.000 / 130 / 5 | 4 / 10 | `T` |
| 11 | `story_11_maestria.asset` | Mano de chef | ReachTotalMasteryStars (9) -> x5 | 6 | `story_10_lucas` | 42.000 / 140 / 5 | 4 / 11 | `R` |
| 12 | `story_12_marina.asset` | Pescado fresco | StartMerchantMission (11) -> `quest_marina_01` x1 | 6 | `story_11_maestria` | 45.000 / 150 / 5 | 4 / 12 | `T` |
| 13 | `story_13_amelia.asset` | Alianza con el Terral | StartMerchantMission (11) -> `quest_amelia_01` x1 | 7 | `story_12_marina` | 50.000 / 160 / 5 | 5 / 13 | `T` |
| 14 | `story_14_arcos.asset` | Lazos de la villa | CompleteMerchantMission (12) -> x3 | 8 | `story_13_amelia` | 55.000 / 170 / 5 | 5 / 14 | `T+R` |
| 15 | `story_15_gran_cena.asset` | La gran cena de Vicuña | ServeCustomers (2) -> cualquiera x40 | 9 | `story_14_arcos` | 60.000 / 180 / 5 | 5 / 15 | `R` |

Notas verificadas:

- `story_01_abrir` es la única con una guarda especial: queda bloqueada mientras el tutorial esté activo (`QuestManager.cs:685-692`).
- `story_05_tomas` tiene como prerrequisito `quest_elena_01`, no `story_04_huerta`: Cap. 2 se bifurca y, con el límite de 1 Historia activa, una de las dos espera en cola. Es un dato real del asset, no un error de lectura.
- `story_03_elena` pide iniciar `quest_elena_01` y `quest_elena_01` tiene prerrequisito `story_03_elena`: el par es circular a propósito. Funciona porque `CheckArcOffer` no evalúa `prerequisiteQuestIDs` (`QuestManager.cs:478-522`). No "corregir" esto gateando el arco por prerrequisito completado: produciría un deadlock (ver §7.3).

---

## 4. Las 32 misiones (21 arcos + 11 secundarias generales)

### 4.1 Arcos de comerciante (21 assets, `category = Comerciante`)

Los 21 tienen `merchantID`, `isPartOfArc = 1`, `parentArcID = <comerciante>`, `relationshipChange = 1` y cadena `_01 -> _02 -> _03` en `prerequisiteQuestIDs`. El generador canónico de contenido es `MerchantQuestArcGenerator.cs`; los niveles y prerrequisitos los fija `StoryQuestGenerator.cs:213-249`.

#### Elena - entra con `story_03_elena` (N1)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_elena_01.asset` | La caja justa | CollectIngredients (5) -> `ing_lettuce` x3 | 1 | `story_03_elena` | 110 / 30 / 3 · `rec_ensalada_chilena` | - | `T+R` |
| `quest_elena_02.asset` | Antes de que se eche a perder | CookDishes (0) -> `rec_ensalada_chilena` x1 | 2 | `quest_elena_01` | 160 / 45 / 4 · `rec_humitas` | - | `T+R` |
| `quest_elena_03.asset` | La lista compartida | CollectIngredients (5) -> `ing_apple` x3 | 2 | `quest_elena_02` | 240 / 65 / 5 · `rec_kuchen_de_manzana` | Curioso (1) | `T+R+C` |

#### Tomás - entra con `story_05_tomas` (N2)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_tomas_01.asset` | La primera hornada | CookDishes (0) -> `rec_pan_amasado` x1 | 2 | `story_05_tomas` | 110 / 35 / 3 · `rec_dobladitas` | - | `T+R` |
| `quest_tomas_02.asset` | Una once con horario | CraftItems (6) -> `craft_te` x2 | 2 | `quest_tomas_01` | 170 / 50 / 4 · `rec_roscas` | - | `T+R` |
| `quest_tomas_03.asset` | Promesas anotadas | CookDishes (0) -> `rec_hallulla` x3 | 3 | `quest_tomas_02` | 250 / 70 / 5 · `rec_queque_chocolate` | Acogedor (2) | `T+R+C` |

#### Bruno - entra con `story_07_bruno` (N3)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_bruno_01.asset` | Corte y cuenta | CollectIngredients (5) -> `ing_carne_vacuno` x2 | 3 | `story_07_bruno` | 120 / 35 / 3 · `rec_chacarero` | - | `T+R` |
| `quest_bruno_02.asset` | La cadena de frío | CraftItems (6) -> `craft_congelar_vacuno` x1 | 3 | `quest_bruno_01` | 170 / 50 / 4 · `rec_carbonada` | - | `T+R` |
| `quest_bruno_03.asset` | El pedido difícil | CookDishes (0) -> `rec_churrasco_italiano` x1 | 4 | `quest_bruno_02` | 260 / 70 / 5 · `rec_lomito_italiano` | Pragmático (0) | `T+R+C` |

#### Sofía - entra con `story_08_sofia` (N4)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_sofia_01.asset` | El pedido no es un número | ServeCustomers (2) -> cualquiera x3 | 4 | `story_08_sofia` | 120 / 40 / 3 · `rec_pebre` | - | `T+R` |
| `quest_sofia_02.asset` | Un error recuperable | CraftItems (6) -> `craft_chimichurri` x1 | 4 | `quest_sofia_01` | 180 / 55 / 4 · `rec_milcao` | - | `T+R` |
| `quest_sofia_03.asset` | Lo que se ve al final | EarnCoins (3) -> x350 | 5 | `quest_sofia_02` | 280 / 80 / 6 · `rec_tomatican` | Curioso (1) | `T+R+C` |

#### Lucas - entra con `story_10_lucas` (N5)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_lucas_01.asset` | La mesa atravesada | BuyFurniture (4) -> `table_bistro_small` x1 | 5 | `story_10_lucas` | 130 / 40 / 3 · `rec_sopaipillas` | - | `T+R` |
| `quest_lucas_02.asset` | Cada cosa a su escala | BuyFurniture (4) -> `kitchen_worktop` x1 | 5 | `quest_lucas_01` | 190 / 55 / 4 · `rec_empanada_queso` | - | `T+R` |
| `quest_lucas_03.asset` | Una mejora con sentido | UnlockExpansion (7) -> `exp_crops` x1 | 6 | `quest_lucas_02` | 270 / 75 / 5 · `rec_empanada_pino` | Pragmático (0) | `T+R+C` |

#### Marina - entra con `story_12_marina` (N6)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_marina_01.asset` | Dos maneras correctas | CollectIngredients (5) -> `ing_salmon` x2 | 6 | `story_12_marina` | 120 / 40 / 3 · `rec_pescado_frito` | - | `T+R` |
| `quest_marina_02.asset` | Preparar antes de prender | CraftItems (6) -> `craft_salsa_tartara` x1 | 6 | `quest_marina_01` | 180 / 55 / 4 · `rec_caldillo_de_congrio` | - | `T+R` |
| `quest_marina_03.asset` | La versión del barrio | CookDishes (0) -> `rec_pescado_frito` x2 | 7 | `quest_marina_02` | 270 / 75 / 5 · `rec_paila_marina` | Pragmático (0) | `T+R+C` |

#### Amelia - entra con `story_13_amelia` (N7)

| Archivo | Título | Tipo -> objetivo | N | Prerrequisito | Recompensa | Actitud | Ciudad |
|---|---|---|---|---|---|---|---|
| `quest_amelia_01.asset` | Listo el espacio | BuyFurniture (4) -> `table_round` x1 | 7 | `story_13_amelia` | 130 / 40 / 3 · `rec_arroz_con_leche` | - | `T+R` |
| `quest_amelia_02.asset` | Se acabó el ingrediente | CookDishes (0) -> `rec_cazuela_pollo` x1 | 8 | `quest_amelia_01` | 200 / 60 / 4 · `rec_leche_asada` | - | `T+R` |
| `quest_amelia_03.asset` | Que quede tiempo para conversar | ServeCustomers (2) -> cualquiera x5 | 8 | `quest_amelia_02` | 250 / 70 / 5 · `rec_mote_con_huesillos` | Acogedor (2) | `T+R+C` |

**Propuesta para los 21 arcos: sin cambios de nivel ni de prerrequisito.** Los niveles actuales son monótonos y coinciden con la escalera pedida. El nivel efectivo de aceptación es `max(requiredLevel, unlockLevel de la receta objetivo)` (`QuestManager.cs:467-476`): `quest_bruno_03` = N4 (`rec_churrasco_italiano`), `quest_marina_03` = N7 (`rec_pescado_frito`), `quest_amelia_02` = N8 (`rec_cazuela_pollo`).

### 4.2 Secundarias generales (11 assets)

Las 11 se cargan en la cola automática 1+3 (`QuestManager.CollectEligibleQueuedQuests`, `QuestManager.cs:779-809`) salvo `quest_lucas_terrace` si se retira. **Ninguna tiene hoy prerrequisito ni categoría serializados.**

| Archivo | Título | Actual (tipo -> objetivo; N; prerreq.; recompensa) | Propuesta | Ciudad | Motivo/evidencia |
|---|---|---|---|---|---|
| `quest_serve_burgers.asset` | ¡Especialidad de la Casa! | CookDishes (0) -> `rec_completo_italiano` x5; N1 (default); -; 200 / 40 / 0 | CookDishes (0) -> `rec_burger` x5; **N1**; prerreq. `story_01_abrir` | `R` | El texto dice "5 hamburguesas" (l. 17) pero el target es el completo (l. 20); su generador define `ServeCustomers`/`rec_burger` (`AssetDatabasePopulator.cs:769-770`). `rec_burger` existe y desbloquea en N1 |
| `quest_amelia_kitchen.asset` | Cocina a Toda Marcha | CookDishes (0) -> `rec_fries` x5; N1 (default); -; 220 / 45 / 5 | Sin cambio de objetivo; **N1**; prerreq. `story_02_completo` | `R` | `rec_fries` desbloquea en N1; es el lateral de Amelia usado como icono de su arco (`MerchantQuestArcGenerator.cs:352`) |
| `quest_bake_pizzas.asset` | Fiebre de Pizza | CookDishes (0) -> `rec_pizza` x3; N1 (default); -; 220 / 45 / 0 | Sin cambio; **N2**; prerreq. `story_04_huerta` | `R` | `rec_pizza` desbloquea en N1 |
| `quest_harvest_strawberries.asset` | Cosecha Frutal | HarvestCrops (1) -> `crop_strawberry` x8; N1 (default); -; 160 / 35 / 0 | Sin cambio; **N2**; prerreq. `story_04_huerta` | `R+H` | `crop_strawberry` desbloquea en N1; sin `exp_crops` no hay parcelas (`QuestManager.cs:1380-1404`) |
| `quest_earn_coins.asset` | Camino a las Estrellas | EarnCoins (3) -> x500; N1 (default); -; 250 / 60 / 0 | Sin cambio de objetivo (solo ingresos por servicio, L2-03); **N2**; prerreq. `story_03_elena` | `R` | Contador genérico; evita solaparse con `quest_sofia_03` (N5) |
| `quest_elena_garden.asset` | Huerto en Flor | HarvestCrops (1) -> `crop_strawberry` x6; N1 (default); -; 180 / 40 / 5 | **Objetivo nuevo** `crop_choclo` x6; **N3**; prerreq. `quest_elena_03`; `merchantID = elena` | `R+H` | Duplica a `quest_harvest_strawberries` (D1). `crop_choclo` desbloquea en N1 y es coherente con la huerta de Elena |
| `quest_tomas_flour.asset` | El Secreto de la Molienda | CraftItems (6) -> `craft_flour` x3; N1 (default); -; 200 / 45 / 6 | Sin cambio; **N3**; prerreq. `quest_tomas_01`; `merchantID = tomas` | `R` | Requiere molino; se ubica tras la primera misión de Tomás |
| `quest_bruno_grill.asset` | Festín del Asador | CookDishes (0) -> `rec_completo_italiano` x4; N1 (default); -; 240 / 50 / 6 | **Objetivo nuevo** `rec_steak` x4; **N3**; prerreq. `quest_bruno_01`; `merchantID = bruno` | `R` | Duplica completos (D3) y el texto habla de hamburguesas a la parrilla (l. 17); `rec_steak` existe y desbloquea en N1; es la parrilla de Bruno |
| `quest_sofia_prestige.asset` | Villa de Prestigio | EarnCoins (3) -> x600; N1 (default); -; 300 / 70 / 12 | Sin cambio de objetivo (solo ingresos por servicio); **N6**; prerreq. `quest_sofia_03` | `R` | Continúa el arco de Sofía sin repetir su `_03` (x350) |
| `quest_marina_salmon.asset` | Frescura del Mar | CookDishes (0) -> `rec_salmon_grill` x2; **N9** (único campo L2, l. 28); -; 280 / 60 / 8 | Sin cambio; prerreq. **`quest_marina_03`** | `R` | `rec_salmon_grill` desbloquea en N9; el nivel 9 ya está en el asset |
| `quest_lucas_terrace.asset` | Brisa en la Terraza | UnlockExpansion (7) -> `exp_terrace` x1; N1 (default); -; 350 / 80 / 10 | **Retirar de la cola** (no borrar): queda completada automática si `exp_terrace` ya está comprada y nunca se ofrece | `R+D` | Duplica a `story_09_ampliar` (D2). El asset se conserva y sigue siendo icono del arco de Lucas (`MerchantQuestArcGenerator.cs:395`) |

---

## 5. Orden de comerciantes

El orden pedido coincide exactamente con los niveles de entrada ya serializados en los assets.

| Orden | Comerciante | `merchantID` | Entrada (Historia) | N de entrada | Arco (archivos) | Niveles del arco |
|---|---|---|---|---|---|---|
| 1 | Elena | `elena` | `story_03_elena.asset` | 1 | `quest_elena_01..03` | 1 / 2 / 2 |
| 2 | Tomás | `tomas` | `story_05_tomas.asset` | 2 | `quest_tomas_01..03` | 2 / 2 / 3 |
| 3 | Bruno | `bruno` | `story_07_bruno.asset` | 3 | `quest_bruno_01..03` | 3 / 3 / 4 |
| 4 | Sofía | `sofia` | `story_08_sofia.asset` | 4 | `quest_sofia_01..03` | 4 / 4 / 5 |
| 5 | Lucas | `lucas` | `story_10_lucas.asset` | 5 | `quest_lucas_01..03` | 5 / 5 / 6 |
| 6 | Marina | `marina` | `story_12_marina.asset` | 6 | `quest_marina_01..03` | 6 / 6 / 7 |
| 7 | Amelia | `amelia` | `story_13_amelia.asset` | 7 | `quest_amelia_01..03` | 7 / 8 / 8 |

**Aprobación pedida:** confirmar esta escalera (Elena N1 -> Tomás N2 -> Bruno N3 -> Sofía N4 -> Lucas N5 -> Marina N6 -> Amelia N7). Es la que ya usan los assets; no requiere cambios de datos.

---

## 6. Duplicados reales (con evidencia)

### D1 - `quest_harvest_strawberries` vs `quest_elena_garden` (frutillas)

- `quest_harvest_strawberries.asset:20`: `targetID: crop_strawberry`, `requiredAmount: 8` (l. 21).
- `quest_elena_garden.asset:20`: `targetID: crop_strawberry`, `requiredAmount: 6` (l. 21).
- Ambas son `HarvestCrops` y pueden estar activas a la vez (las dos entran a la cola 1+3; ninguna es de arco).
- **Acción propuesta:** fusionar. `quest_harvest_strawberries` conserva frutillas x8; `quest_elena_garden` pasa a `crop_choclo` x6 y se asigna a Elena. No se borra ningún asset.

### D2 - `story_09_ampliar` vs `quest_lucas_terrace` (`exp_terrace`)

- `story_09_ampliar.asset:20`: `targetID: exp_terrace`, `requiredAmount: 1` (l. 21), Historia N5.
- `quest_lucas_terrace.asset:20`: `targetID: exp_terrace`, `requiredAmount: 1` (l. 21), Secundaria N1 por defecto.
- La misma expansión se pide dos veces; la secundaria puede quedar imposible de cobrar si la Historia la consume primero (o duplicar el progreso).
- **Acción propuesta:** retirar `quest_lucas_terrace` de la cola, conservar el asset (es icono del arco de Lucas) y marcarlo completado si el jugador ya tiene la terraza. `story_09_ampliar` queda como única fuente.

### D3 - `rec_completo_italiano` en tres misiones

- `story_02_completo.asset:20`: `rec_completo_italiano` x3 (Historia Cap. 1).
- `quest_serve_burgers.asset:20`: `rec_completo_italiano` x5 (Secundaria).
- `quest_bruno_grill.asset:20`: `rec_completo_italiano` x4 (Secundaria).
- Además, los textos de las dos secundarias hablan de hamburguesas (`quest_serve_burgers.asset:17`, `quest_bruno_grill.asset:17`) y `AssetDatabasePopulator.cs:769-770` define `quest_serve_burgers` como `ServeCustomers` sobre `rec_burger`.
- **Acción propuesta:** `quest_serve_burgers` -> `rec_burger` x5; `quest_bruno_grill` -> `rec_steak` x4; `story_02_completo` conserva `rec_completo_italiano`. No se toca ninguna receta.

### D4 - Solapes del pool diario (no son arcos ni Historia)

- `daily_03_cook_completo.asset:20` (`rec_completo_italiano` x2) solapa con `story_02_completo`, `quest_serve_burgers` (hasta que se reasigne) y `quest_bruno_grill` (hasta que se reasigne).
- `daily_04_cook_pan_amasado.asset:20` (`rec_pan_amasado` x2) solapa con `quest_tomas_01.asset:20` (x1).
- `daily_06_cook_ensalada.asset:20` (`rec_ensalada_chilena` x2) solapa con `quest_elena_02.asset:20` (x1).
- **Propuesta (implementación, no asset):** al sortear las 3 diarias del día, excluir las que compartan `questType` + `targetID` con una misión activa (regla 5). Documentado; no se modifica el pool.

### Observación - mismo contador, distinto monto

`quest_earn_coins` (x500), `quest_sofia_03` (x350) y `quest_sofia_prestige` (x600) consumen el mismo evento `EarnCoins`. No son duplicados idénticos (montos distintos), pero progresan juntas si están activas a la vez. **Decisión del propietario:** ¿se permite o se serializan por prerrequisito? La propuesta de §4.2 las separa en N2, N5 y N6.

---

## 7. Ciudad bloqueada: qué depende y qué no

### 7.1 Evidencia

- `CityAccessConfig.mode` por defecto es `Bloqueada` (`CityAccessConfig.cs:40`) y no existe `Resources/Config/CityAccessConfig.asset` en el árbol: la instancia efectiva del lanzamiento queda bloqueada (`CityAccessConfig.cs:55-75`).
- Con la ciudad bloqueada, la app Misiones del teléfono muestra las ofertas de arco y aceptarlas dispara `StartMerchantMission` (`PhoneUIController.Missions.cs:501-507,519,528,538-539,587-598`; `QuestManager.AcceptArcQuest` en `QuestManager.cs:527-550`).
- La tienda del teléfono vende todos los `IngredientSO` con `buyPrice > 0` (`PhoneShopService.cs:50-64`; `IngredientSO.IsPurchasable` en `IngredientSO.cs:118`). Verificado `buyPrice` en `ing_lettuce` (10), `ing_apple` (12), `ing_salmon` (70) e `ing_carne_vacuno` (18).
- La actitud del arco final se elige desde `QuestUI` en el restaurante (`QuestUI.cs:476-483`), no solo por diálogo en la ciudad.
- Las expansiones (`exp_terrace`, `exp_crops`) son habitaciones interiores de `02_Restaurant` (R37), no de la ciudad.

### 7.2 Resultado por misión

- **28 misiones usan `T`** (7 entradas de Historia + 21 arcos): funcionan con la ciudad bloqueada únicamente por el canal teléfono. No se marcó ninguna con `X`.
- **15 misiones de Historia, 11 secundarias y 12 diarias** no necesitan comerciante presencial; todas son `R` o `R+H`.
- **7 hintText** de Historia mencionan al comerciante o su negocio (`story_03`, `story_05`, `story_07`, `story_08`, `story_10`, `story_12`, `story_13`); solo `story_03_elena` nombra una ubicación física ("bulevar norte", l. 17). Reescritos esos textos, la historia deja de mandar a la ciudad.

### 7.3 Riesgos de secuencia con la ciudad bloqueada (a decidir)

1. **Oferta de arco antes de la Historia de entrada.** `CheckArcOffer` (`QuestManager.cs:478-522`) valida orden del arco, actitud y nivel, pero **no** `prerequisiteQuestIDs`; `HandleQuestProgress` (`QuestManager.cs:1066-1105`) solo avanza misiones activas. Si se acepta `quest_elena_01` por el teléfono antes de aceptar `story_03_elena`, el evento `StartMerchantMission` se pierde y `story_03` puede quedar atascada.
   - **Propuesta:** que la oferta telefónica de `_01` exija la Historia de entrada **activa o completada** (no completada: el par es circular, §3).
2. **`story_04_huerta` y las cosechas requieren `exp_crops`.** `StoryQuestGenerator`/`QuestManager` no la excluyen de la Historia (`QuestManager.cs:1380-1384`), pero cuesta 300.000 según `ChileEconomyPrices.cs:111`. Si el jugador no la compra, la única Historia activa puede quedar bloqueada esperando el huerto.
   - **Propuesta:** revisar en `VDC-L3-02` o adelantar el desbloqueo del huerto; las diarias de cosecha ya se excluyen sin huerto (`QuestManager.cs:1401`).
3. **Narrativa presencial.** Con la ciudad bloqueada no hay compra en el puesto, diálogo con el comerciante ni stock del vendedor; el teléfono sustituye la aceptación pero no la conversación. Es una decisión de producto, no un cambio de asset.

---

## 8. Hallazgos (asset vs. borrador vs. código)

| # | Hallazgo | Evidencia |
|---|---|---|
| H1 | 11 secundarias sin campos L2 serializados | 10 archivos terminan en `unlockedFurnitureReward` (l. 27); `quest_marina_salmon.asset` termina en `requiredLevel: 9` (l. 28). Sin valor guardado, aplican los defaults de `QuestSO.cs:107,112,118` (`requiredLevel = 1`, sin prerrequisitos, categoría Secundaria) |
| H2 | `quest_serve_burgers` no coincide con su generador | Asset: CookDishes -> `rec_completo_italiano` (l. 18-20); generador: `ServeCustomers` / `rec_burger` (`AssetDatabasePopulator.cs:769-770`) |
| H3 | `quest_bruno_grill` no coincide con su texto | Texto "4 hamburguesas a la parrilla" (l. 17) vs. target `rec_completo_italiano` (l. 20) |
| H4 | El borrador 2026-12-15 decía `quest_amelia_02` N7 | Asset `requiredLevel: 8` (l. 35); `rec_cazuela_pollo` desbloquea en 8 (`rec_cazuela_pollo.asset:42`); generador `StoryQuestGenerator.cs:247` indica 8. El dato correcto es **N8** |
| H5 | `quest_marina_salmon` solo tiene nivel | `requiredLevel: 9` (l. 28), sin prerrequisito ni categoría; `rec_salmon_grill` desbloquea en 9 (`rec_salmon_grill.asset:33`) |
| H6 | El borrador decía que `quest_serve_burgers` pedía `rec_burger` | Hoy el asset pide `rec_completo_italiano`; se propone volver al `rec_burger` del generador |
| H7 | Orden de comerciantes inconsistente en comentarios/documentación del generador | `MerchantQuestArcGenerator.cs:10` lista "Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía"; `StoryQuestGenerator.cs:213-249` y los niveles de entrada usan Elena, Tomás, Bruno, Sofía, Lucas, Marina, Amelia. El generador de arcos no fija niveles, pero el comentario confunde |
| H8 | `story_05_tomas` no depende de `story_04_huerta` | Prerrequisito `quest_elena_01` (l. 36-37). Confirmar si la bifurcación de Cap. 2 es intencional |

---

## 9. Decisiones que pide el propietario

- [ ] Aprobar el orden de comerciantes: Elena N1 -> Tomás N2 -> Bruno N3 -> Sofía N4 -> Lucas N5 -> Marina N6 -> Amelia N7 (§5).
- [ ] Aprobar los niveles y prerrequisitos propuestos para las 11 secundarias generales (§4.2).
- [ ] Aprobar D1: `quest_elena_garden` -> `crop_choclo` x6.
- [ ] Aprobar D2: retirar `quest_lucas_terrace` de la cola (sin borrar el asset).
- [ ] Aprobar D3: `quest_serve_burgers` -> `rec_burger` x5 y `quest_bruno_grill` -> `rec_steak` x4.
- [ ] Aprobar la regla de exclusión de diarias solapadas (D4).
- [ ] Aprobar la regla de secuencia del teléfono: la oferta de `_01` exige la Historia de entrada activa o completada (§7.3).
- [ ] Confirmar el nombre del mentor (decisión §9.1 del plan; los assets usan "el mentor").
- [ ] Decidir si se reescriben los 7 `hintText` que mencionan a los comerciantes de la ciudad.
- [ ] Confirmar `quest_amelia_02` en N8 (H4).
- [ ] Recalibrar recompensas con `VDC-L3-02` (§5 del borrador anterior).

---

## 10. Criterios de aceptación de la implementación (para la revisión de Claude)

1. En partida nueva, tras el tutorial: 1 Historia activa y 0-2 secundarias; ninguna con objetivo inalcanzable al nivel del jugador.
2. Al subir de nivel entran a la cola las misiones desbloqueadas y se muestra un aviso.
3. Aceptar un arco por el teléfono avanza la Historia de entrada correspondiente (y no antes de que esa Historia esté activa).
4. Un save v16 con misiones a medias carga sin perder progreso ni cobros, y sin cobros dobles.
5. Tests EditMode nuevos en verde; la suite completa sin regresiones frente al baseline de `VDC-L0-02`.
6. Ninguna misión del lanzamiento exige entrar a `05_Vicuna` con `CityAccessConfig.mode = Bloqueada`.

---

## Anexo A - Misiones diarias (12 assets en `Daily/`, `category = Diaria`)

Todas tienen `merchantID` vacío, `prerequisiteQuestIDs: []` y `category: 2`. Se sortean 3 por día (`QuestManager.SelectDailyQuests`, `QuestManager.cs:1386-1426`).

| Archivo | Título | Tipo -> objetivo | N | Recompensa | Ciudad |
|---|---|---|---|---|---|
| `Daily/daily_01_serve_3.asset` | Servicio de la mañana | ServeCustomers (2) -> x3 | 1 | 1.500 / 25 / 2 | `R` |
| `Daily/daily_02_earn_5000.asset` | Caja en marcha | EarnCoins (3) -> x5.000 | 1 | 1.500 / 25 / 2 | `R` |
| `Daily/daily_03_cook_completo.asset` | Antojo de completos | CookDishes (0) -> `rec_completo_italiano` x2 | 1 | 1.800 / 30 / 2 | `R` |
| `Daily/daily_04_cook_pan_amasado.asset` | Pan calentito | CookDishes (0) -> `rec_pan_amasado` x2 | 1 | 1.800 / 30 / 2 | `R` |
| `Daily/daily_05_harvest_tomate.asset` | Cosecha de tomates | HarvestCrops (1) -> `crop_tomate` x3 | 1 | 1.600 / 25 / 2 | `R+H` (excluida sin huerto) |
| `Daily/daily_06_cook_ensalada.asset` | Frescura chilena | CookDishes (0) -> `rec_ensalada_chilena` x2 | 1 | 1.800 / 30 / 2 | `R` |
| `Daily/daily_07_serve_6.asset` | Comedor animado | ServeCustomers (2) -> x6 | 2 | 2.200 / 35 / 2 | `R` |
| `Daily/daily_08_cook_sopaipillas.asset` | Tarde de sopaipillas | CookDishes (0) -> `rec_sopaipillas` x3 | 3 | 2.400 / 35 / 2 | `R` |
| `Daily/daily_09_harvest_any.asset` | Manos a la tierra | HarvestCrops (1) -> cualquiera x4 | 2 | 2.000 / 30 / 2 | `R+H` (excluida sin huerto) |
| `Daily/daily_10_cook_ave_palta.asset` | Clásico de once | CookDishes (0) -> `rec_ave_palta` x2 | 3 | 2.800 / 40 / 2 | `R` |
| `Daily/daily_11_earn_15000.asset` | Buena recaudación | EarnCoins (3) -> x15.000 | 4 | 3.200 / 45 / 2 | `R` |
| `Daily/daily_12_serve_10.asset` | Salón lleno | ServeCustomers (2) -> x10 | 5 | 3.800 / 50 / 2 | `R` |

---

## Anexo B - Método

- Leídos los 59 `.asset` completos de `Resources/Quests` (uno por uno, no muestreados).
- Contraste con: `QuestSO.cs`, `QuestManager.cs`, `PhoneUIController.Missions.cs`, `PhoneShopService.cs`, `IngredientSO.cs`, `CityAccessConfig.cs`, `StoryQuestGenerator.cs`, `MerchantQuestArcGenerator.cs`, `AssetDatabasePopulator.cs`, `QuestUI.cs`, `ChileEconomyPrices.cs` y los `RecipeSO`/`CropSO`/`IngredientSO` citados.
- No se ejecutó Unity. No se modificó ningún asset de misión, código, escena, arte, `.meta`, save ni operación de Git.
