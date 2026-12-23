# Auditoría del Sistema de Misiones — Villa del Chef

- **Fecha**: 2026-12-21
- **Ámbito**: `QuestManager`, `QuestSO` en `Resources/Quests`, misiones de historia, encargos de comerciantes (arcos), app Misiones del teléfono (`PhoneUIController.ShowMissions`), reclamo de recompensas y persistencia.
- **Método**: auditoría estática de código C# y de assets (`.asset` YAML, escena `02_Restaurant.unity`). **No se ejecutó Unity ni se modificó ningún archivo del proyecto** (solo se crea este informe).
- **Objetivo**: detectar fallos funcionales concretos: misiones imposibles al inicio (ciudad `05_Vicuna` bloqueada, sin huerto), progreso que no cuenta o cuenta doble, recompensas cobrables dos veces, misiones no guardadas o perdidas al cargar.

---

## Resumen ejecutivo

| # | Severidad | Hallazgo | Evidencia principal |
|---|---|---|---|
| 1 | **Crítica** | 17 de 20 misiones `quest_hist_*` son imposibles de completar: piden "descubrir experimentando" recetas que son automáticas (`discoveryMode = 0`) | `QuestManager.cs:1115-1118`, `RecipeExperimentEvaluator.cs:96-99`, `quest_hist_*.asset` |
| 2 | **Crítica** | Las ofertas de arco ignoran `prerequisiteQuestIDs`; aceptar un encargo antes de tiempo bloquea **permanentemente** 7 misiones de historia (`story_03/05/07/08/10/12/13`). Además los prerrequisitos de esos 7 pares son circulares, por lo que la cadena solo funciona gracias a este bug | `QuestManager.cs:510-554`, `:575`, `:1121-1160`, `quest_elena_01.asset:36-37`, `story_03_elena.asset:36-37` |
| 3 | **Alta** | Al cargar partida se pueden sobrescribir relaciones, capítulos y actitud del jugador con los valores en memoria (vacíos o de la partida anterior) | `QuestManager.cs:170-171`, `:185`, `:1623`, `:1760`, `:1818`, `:1949-1951` |
| 4 | **Alta** | `story_04_huerta` ocupa el único cupo de Historia y exige cosechar 4 tomates con las 6 parcelas dentro de la sala bloqueada `exp_crops` (300.000 monedas, nivel 2, 1★; capital inicial 250.000) | `02_Restaurant.unity:22165-22183`, `QuestManager.cs:82`, `:843-886`, `:1483-1486`, `:1514`, `ChileEconomyPrices.cs:17,128` |
| 5 | **Media** | Las 20 `quest_hist_*` se ofrecen todas a la vez en el teléfono sin orden ni prerrequisitos; si no se aceptan antes de abrir la ciudad, quedan inalcanzables para siempre | `PhoneUIController.Missions.cs:525-545`, `QuestManager.cs:386`, `:820`, `:1013-1022` |
| 6 | **Baja** | `allQuests` carga duplicadas las 20 `quest_hist_*`; el conteo del arco `historias_restaurante` se infla a 40 y se otorga relación a un comerciante inexistente | `QuestManager.cs:165-166`, `:1196-1222` |
| 7 | **Baja** | 11 misiones legacy no-arc ocupan los 3 cupos secundarios; varias exigen expansiones bloqueadas o tienen textos desactualizados | `quest_harvest_strawberries.asset`, `quest_elena_garden.asset`, `quest_lucas_terrace.asset`, `quest_bake_pizzas.asset`, etc. |
| 8 | **Baja** | Textos/UI inconsistentes: `story_15` "en una noche" con contador acumulativo; etiqueta de bono diario fija `(3/3)`; diarias completadas aparecen en dos pestañas | `story_15_gran_cena.asset:17`, `PhoneUIController.Missions.cs:137-140,401` |

---

## Hallazgo 1 — 17 de 20 misiones `quest_hist_*` son imposibles de completar (Crítica)

**Archivos y líneas**
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1115-1118`
- `Assets/_Projet/Scripts/Discovery/RecipeExperimentEvaluator.cs:96-99`
- `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs:83` (valor por defecto `Automatico = 0`)
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:124,133,180,238`
- Assets: `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_{01,03,04,05,06,07,09,10,11,12,13,15,16,17,18,19,20}.asset`
- Recetas objetivo: `rec_humitas.asset`, `rec_completo_italiano.asset`, `rec_empanada_pino.asset`, `rec_cazuela_pollo.asset` (línea 47: `discoveryMode: 0`), `rec_churrasco_italiano.asset`

**Escenario**
1. El jugador acepta cualquiera de las 17 misiones `quest_hist_*` de tipo `DescubrirRecetaExperimentando` (valor `questType: 16`, p. ej. `quest_hist_01` → `rec_humitas`).
2. La misión solo avanza cuando `RecipeExperimentService` resuelve un experimento con `outcome == Descubierta` y `evaluation.recipe.recipeID == targetID` (`QuestManager.cs:1115-1118`).
3. `RecipeExperimentEvaluator.Evaluate` descarta como candidatos toda receta cuyo `discoveryMode` no sea `Experimentacion (1)` o `ExperimentoOFragmentos (4)` (`RecipeExperimentEvaluator.cs:96-99`).
4. Las 5 recetas objetivo (`rec_humitas`, `rec_completo_italiano`, `rec_empanada_pino`, `rec_cazuela_pollo`, `rec_churrasco_italiano`) tienen `discoveryMode = 0` (`Automatico`). En 4 de ellas el campo ni siquiera está serializado y toma el valor por defecto; en `rec_cazuela_pollo.asset:47` está explícitamente en `0`.
5. Además, `RecipeManager` desbloquea automáticamente todas las recetas `Automatico` al alcanzar su `unlockLevel` (`RecipeManager.cs:124,133,180,238`), por lo que nunca pasan por el flujo de descubrimiento experimental.

**Impacto**
- Ninguna de las 17 misiones puede superar 0 de progreso jamás. Son misiones "zombi" que se pueden aceptar desde el teléfono, ocupan espacio en el diario activo y en la pestaña de Comerciantes, pero no se pueden completar ni cobrar.
- Solo 3 de las 20 (`quest_hist_02`, `quest_hist_08`, `quest_hist_14`) son completables, y únicamente porque son `CookDishes` sobre `prep_cocer_ing_choclo` / `prep_asar_ing_choclo`, que sí emiten progreso al cocinar (`CookingStation.cs:370`).
- Consecuencia indirecta: el arco `historias_restaurante` nunca puede cerrarse al 100% (20/20) en una partida legítima.
- Nota adicional: los niveles de las recetas no coinciden con los niveles de las misiones (p. ej. `quest_hist_01` es nivel 1 y apunta a `rec_humitas`, que tiene `unlockLevel: 10`; `quest_hist_04` nivel 2 → `rec_empanada_pino` nivel 6; `quest_hist_05` nivel 3 → `rec_cazuela_pollo` nivel 8; `quest_hist_06` nivel 3 → `rec_churrasco_italiano` nivel 4). Aunque se cambiara el modo de descubrimiento, el diseño de niveles seguiría siendo incoherente.

**Severidad**: Crítica.

---

## Hallazgo 2 — Ofertas de arco sin prerrequisitos + `StartMerchantMission` de un solo disparo: softlock de la cadena de historia (Crítica)

**Archivos y líneas**
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:510-554` (`CheckArcOffer` no revisa `prerequisiteQuestIDs`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:559-582` (`AcceptArcQuest` emite `StartMerchantMission` una sola vez en `:575`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1121-1160` (`HandleQuestProgress` solo recorre `activeQuests`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:406-414` (`IsArcQuestAccepted` devuelve `true` aunque la misión ya esté completada)
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:525-545` y `:596-650` (oferta y aceptación desde el teléfono)
- `Assets/_Projet/Scripts/UI/VendorUI.cs:695-790` (tarjeta de misión del comerciante)
- Assets: `quest_elena_01.asset:36-37`, `quest_tomas_01.asset:36-37`, `quest_bruno_01.asset:37`, `quest_sofia_01.asset:37`, `quest_lucas_01.asset:37`, `quest_marina_01.asset:37`, `quest_amelia_01.asset:37`; `story_03_elena.asset:37`, `story_05_tomas.asset:37`, `story_07_bruno.asset:37`, `story_08_sofia.asset:37`, `story_10_lucas.asset:37`, `story_12_marina.asset:37`, `story_13_amelia.asset:37`

**Escenario A — Softlock por aceptar temprano**
1. Con la ciudad bloqueada (`CityAccessConfig` por defecto), el teléfono muestra todas las ofertas de arco cuyo `CheckArcOffer` sea verdadero o solo estén bloqueadas por nivel (`PhoneUIController.Missions.cs:530-540`).
2. `CheckArcOffer` valida orden dentro del arco, actitud y nivel, pero **no** valida `prerequisiteQuestIDs` (compárese con `AreUnlockRequirementsMet`, `QuestManager.cs:729-737`, que sí lo hace para la cola 1+3).
3. Desde el día 1 y nivel 1, el jugador puede aceptar `quest_elena_01` (nivel 1) aunque `story_03_elena` todavía no exista en el diario. Lo mismo ocurre con:
   - `quest_tomas_01` (nivel 2) antes de `story_05_tomas`
   - `quest_bruno_01` (nivel 3) antes de `story_07_bruno`
   - `quest_sofia_01` (nivel 4) antes de `story_08_sofia`
   - `quest_lucas_01` (nivel 5) antes de `story_10_lucas`
   - `quest_marina_01` (nivel 6) antes de `story_12_marina`
   - `quest_amelia_01` (nivel 7) antes de `story_13_amelia`
4. Al aceptar, `AcceptArcQuest` emite `StartMerchantMission` una única vez (`:575`). `HandleQuestProgress` solo actualiza misiones que ya están en `activeQuests` (`:1125-1128`); no existe sincronización retroactiva para `StartMerchantMission` (solo `SyncCompletedMerchantArcProgress` para `CompleteMerchantMission`, `:1593-1625`).
5. Cuando más tarde la misión de historia correspondiente (`story_03_elena`, etc., tipo `StartMerchantMission` con `targetID: quest_elena_01`, `requiredAmount: 1`) entra al diario, arranca en 0/1. El jugador no puede reaceptar `quest_elena_01` porque `IsArcQuestAccepted` devuelve `true` mientras siga en `activeQuests` (incluso si ya está completada, `:406-414` y `:520-524`), y no hay ningún otro emisor del evento `StartMerchantMission` para ese `questID`.
6. Resultado: `story_03_elena` queda en 0/1 para siempre. Como las siguientes misiones de historia dependen de ella (`story_04` depende de `story_03`, `story_06` de `story_05`, etc.), **toda la cadena de historia queda bloqueada de forma permanente** en la partida.

**Escenario B — Prerrequisitos circulares que ocultan el problema**
- Los 7 pares están definidos en espejo:
  - `story_03_elena` (objetivo: iniciar `quest_elena_01`) tiene como prerrequisito `story_02_completo`; pero `quest_elena_01` tiene como prerrequisito `story_03_elena`.
  - `story_05_tomas` (objetivo: iniciar `quest_tomas_01`) tiene como prerrequisito `quest_elena_01`; `quest_tomas_01` tiene como prerrequisito `story_05_tomas`.
  - Igual para `story_07` ↔ `quest_bruno_01`, `story_08` ↔ `quest_sofia_01`, `story_10` ↔ `quest_lucas_01`, `story_12` ↔ `quest_marina_01`, `story_13` ↔ `quest_amelia_01`.
- Es decir: si se corrigiera `CheckArcOffer` para respetar `prerequisiteQuestIDs` sin corregir antes los assets, esas 7 misiones de arco nunca podrían aceptarse mientras su misión de historia esté activa (y la misión de historia no puede completarse sin aceptarlas), produciendo un deadlock total de la historia. La cadena solo avanza hoy porque `CheckArcOffer` ignora los prerrequisitos.
- **Corrección sugerida**: quitar el prerrequisito inverso en el primer encargo de cada arco (p. ej. `quest_elena_01` sin prerrequisito o con `story_02_completo`), y hacer que las misiones `StartMerchantMission` se resuelvan contra el estado real (`IsQuestCompleted`/`IsArcQuestAccepted` del objetivo) o que `AcceptArcQuest` sincronice cualquier misión activa cuyo `targetID` coincida.

**Impacto**
- Softlock permanente de la historia principal por una acción aparentemente inocua (aceptar un encargo desde el teléfono). Alta probabilidad de ocurrencia porque el teléfono ofrece los encargos desde el día 1 y no indica que estén "adelantados".
- Además, el jugador puede aceptar y completar arcos completos de comerciantes (Elena, Tomás, Bruno, Sofía, Lucas, Marina, Amelia) antes de tiempo, saltándose la progresión narrativa prevista y recibiendo recompensas/relaciones de forma anticipada.

**Severidad**: Crítica.

---

## Hallazgo 3 — Sobrescritura de relaciones, capítulos y actitud al cargar partida (Alta)

**Archivos y líneas**
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:161-181` (`Start`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:185` (`HandleSaveLoaded`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:187-199` (`ReloadQuestsFromSave`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:235-250` (`LoadMerchantRelationshipsFromSave`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1593-1625` (`SyncCompletedMerchantArcProgress` llama a `SyncToSave` en `:1623`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1758-1762` y `:1818` (`EnsureDailyQuests` llama a `SyncToSave`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1920-1954` (`SyncToSave` sobrescribe `merchantRelationships`, `merchantStoryChapters` y `playerAttitude` en `:1949-1951`)

**Escenario A — Arranque de escena**
1. `QuestManager.Start` ejecuta primero `ReloadQuestsFromSave()` (`:170`) y recién después `LoadMerchantRelationshipsFromSave()` (`:171`).
2. `ReloadQuestsFromSave` puede invocar `SyncToSave()` antes de que se carguen las relaciones:
   - `LoadQuests` → `FillAvailableQuestSlots` → `SyncCompletedMerchantArcProgress` (`:882`, `:1623`) si hay una misión `CompleteMerchantMission` activa (`story_14_arcos`) con progreso pendiente de sincronizar respecto a arcos ya cerrados;
   - `EnsureDailyQuests` cuando toca regenerar diarias (día nuevo) o cuando los IDs de diarias están vacíos/inconsistentes (`:1760`, `:1818`).
3. En ese momento los campos en memoria `merchantRelationships`, `merchantStoryChapters` y `playerAttitude` aún tienen sus valores por defecto (diccionarios vacíos, actitud inicial), porque `LoadMerchantRelationshipsFromSave` todavía no se ejecutó.
4. `SyncToSave` escribe esos valores vacíos/default sobre `CurrentSave.merchantRelationships`, `CurrentSave.merchantStoryChapters` y `CurrentSave.playerAttitude` (`:1949-1951`) y marca el guardado como sucio (`MarkDirty`).
5. Al guardarse la partida, se pierden todas las relaciones y capítulos de comerciantes acumulados (y la actitud narrativa elegida).

**Escenario B — Cargar partida dentro de la misma sesión**
1. `HandleSaveLoaded` (`:185`) solo llama a `ReloadQuestsFromSave()`. **Nunca** llama a `LoadMerchantRelationshipsFromSave()`.
2. Si el jugador carga una partida distinta (menú de pausa/menú principal) cuyas relaciones/actitud difieren de las de la partida actual en memoria, los diccionarios en memoria siguen siendo los de la partida anterior.
3. Cualquier `SyncToSave` posterior (por ejemplo `EnsureDailyQuests` al cambiar de día, `SyncCompletedMerchantArcProgress`, `HandleQuestProgress`, `AcceptArcQuest`, `CompleteQuest`) escribe las relaciones de la partida anterior en la partida recién cargada, corrompiendo ambas.

**Impacto**
- Pérdida silenciosa de progreso de relaciones con comerciantes (que afecta descuentos, beneficios y diálogos), del capítulo narrativo (`merchantStoryChapters`) y de la actitud del jugador (`playerAttitude`), que a su vez condiciona la aceptación de los capítulos finales de los arcos (`QuestManager.cs:539-543`).
- Es un fallo intermitente y difícil de reproducir porque depende de si `EnsureDailyQuests` o `SyncCompletedMerchantArcProgress` disparan `SyncToSave` durante la carga.

**Severidad**: Alta.

---

## Hallazgo 4 — `story_04_huerta` bloquea el único cupo de Historia exigiendo comprar `exp_crops` (Alta)

**Archivos y líneas**
- `Assets/_Projet/Resources/Quests/story_04_huerta.asset:18-21,35-39` (`questType: 1` = `HarvestCrops`, `targetID: crop_tomate`, `requiredAmount: 4`, `requiredLevel: 2`, prerrequisito `story_03_elena`, capítulo 2, `sortOrder: 4`)
- `Assets/_Projet/Resources/Quests/story_05_tomas.asset:36-40` (capítulo 2, `sortOrder: 5`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:82-83` (`MaxActiveHistoriaQuests = 1`, `MaxActiveNonHistoriaQuests = 3`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:785-809` (conteo de cupos), `:843-886` (`FillAvailableQuestSlots`), `:770-783` (orden por capítulo y `sortOrder`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1482-1486` y `:1514` (las diarias de cosecha se excluyen sin `exp_crops`, pero la historia no)
- `Assets/_Projet/Scenes/02_Restaurant.unity:22110,22165-22183` (`Room_Huerto` con `isUnlocked: 0` y los renderers de las 6 `CropPlot` en `hiddenWhileLocked`)
- `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:17` (`InitialWorkingCapital = 250000`) y `:128` (`exp_crops:300000`)

**Escenario**
1. El jugador completa `story_02_completo` y luego `story_03_elena` (al aceptar `quest_elena_01`).
2. `CompleteQuest` llama a `FillAvailableQuestSlots` (`QuestManager.cs:1259`). Al alcanzar nivel 2, los candidatos de Historia elegibles son `story_04_huerta` (cap. 2, `sortOrder: 4`) y, si `quest_elena_01` ya está completada, `story_05_tomas` (cap. 2, `sortOrder: 5`). Solo hay **un** cupo de Historia (`MaxActiveHistoriaQuests = 1`), y el orden de selección pone a `story_04_huerta` primero.
3. `story_04_huerta` exige `HarvestCrops crop_tomate ×4`. Las 6 parcelas de cultivo de `02_Restaurant.unity` (`CropPlot_West_Row2_1..3`, `CropPlot_8_17`, `CropPlot_13_17`, `CropPlot_18_17`) están dentro de `Room_Huerto`, bloqueada (`isUnlocked: 0`) y con sus renderers ocultos (`hiddenWhileLocked`) hasta comprar la expansión `exp_crops`.
4. `exp_crops` cuesta 300.000 monedas según la sobrescritura de `ChileEconomyPrices.ApplyToLoadedResources` (`ChileEconomyPrices.cs:128`, aplicada en runtime en `:361-366,407-408`), requiere nivel 2 y 1 estrella de maestría. El capital inicial es 250.000 monedas (`ChileEconomyPrices.cs:17`), por lo que no es comprable al inicio sin un largo periodo de acumulación.
5. Mientras `story_04_huerta` ocupe el único cupo de Historia, ninguna otra misión de Historia (en particular `story_05_tomas` y toda la cadena posterior) puede activarse.
6. El propio código reconoce que las diarias de cosecha son incompletables sin `exp_crops` y las excluye del sorteo (`QuestManager.cs:1482-1486,1514`), pero deja `story_04_huerta` en la cola obligatoria de Historia.

**Impacto**
- Bloqueo prolongado de la cadena de historia principal hasta comprar la expansión del huerto (300.000 monedas), contradiciendo el tratamiento que sí se da a las diarias de cosecha.
- En una partida nueva con capital inicial 250.000, el jugador no puede avanzar de `story_03` a `story_05` sin dedicar una cantidad considerable de tiempo a reunir 300.000 monedas.
- Adicionalmente, `story_05_tomas` tiene como prerrequisito `quest_elena_01` en lugar de `story_04_huerta`, por lo que la única razón por la que `story_04` bloquea es la ocupación del cupo único de Historia, no la cadena de prerrequisitos. Si se ampliara el cupo o se reordenara, `story_05` podría adelantarse a `story_04`.

**Severidad**: Alta.

---

## Hallazgo 5 — Las 20 `quest_hist_*` se ofrecen simultáneamente y quedan inalcanzables al abrir la ciudad (Media)

**Archivos y líneas**
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_01..20.asset` (`isPartOfArc: 1`, `merchantID:` vacío, `parentArcID: historias_restaurante`, `prerequisiteQuestIDs: []`, `requiresSpecificAttitude: 0`)
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:525-545` (`CollectMerchantArcOffers`)
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:530` (devuelve vacío si la ciudad no está bloqueada)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:383-401` (`GetArcQuestsOrdered("")` devuelve lista vacía)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:811-841` (`CollectEligibleQueuedQuests` excluye `isPartOfArc` en `:820`)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1013-1022` (restauración de arcos solo si fueron aceptados)

**Escenario**
1. Con la ciudad bloqueada (estado inicial por `CityAccessConfig`), la app Misiones del teléfono recolecta todas las misiones `isPartOfArc` cuyo `CheckArcOffer` sea verdadero o solo estén bloqueadas por nivel (`PhoneUIController.Missions.cs:533-540`).
2. Las 20 `quest_hist_*` tienen `merchantID` vacío y `parentArcID: historias_restaurante`. `CheckArcOffer` llama a `GetArcQuestsOrdered("")`, que devuelve una lista vacía (`QuestManager.cs:386`), por lo que no se aplica ningún orden de arco. Como tampoco tienen prerrequisitos ni actitud, **todas las que cumplen el nivel se ofrecen a la vez** (hasta 20 tarjetas), incluidas las 17 imposibles del Hallazgo 1.
3. Si el jugador no acepta una `quest_hist_*` mientras la ciudad está bloqueada, al abrirse el acceso a la ciudad `CollectMerchantArcOffers` deja de mostrar ofertas (`:530`) y esas misiones no aparecen en ningún otro canal: al ser `isPartOfArc`, la cola 1+3 las excluye (`QuestManager.cs:820`) y no tienen comerciante asignado que las ofrezca en `VendorUI`.
4. Resultado: las misiones de historia del restaurante no aceptadas a tiempo se pierden permanentemente (salvo que se restaure una partida previa).

**Impacto**
- Sobrecarga de la pestaña de ofertas con hasta 20 tarjetas, 17 de ellas imposibles.
- Pérdida definitiva de contenido (recompensas, relatos) si el jugador abre la ciudad antes de aceptarlas todas.
- Inconsistencia de diseño: la historia del restaurante depende de un canal (teléfono) que solo existe mientras la ciudad está bloqueada.

**Severidad**: Media.

---

## Hallazgo 6 — `allQuests` duplica las 20 `quest_hist_*` e infla el conteo del arco (Baja)

**Archivos y líneas**
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:165-166`:
  - `Resources.LoadAll<QuestSO>("Quests")` ya carga recursivamente las subcarpetas (`Daily/`, `HistoriasRestaurante/`).
  - `allQuests.AddRange(Resources.LoadAll<QuestSO>("Quests/HistoriasRestaurante"))` vuelve a añadir las 20 `quest_hist_*`.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1196-1212` (conteo de `totalInArc`/`completedInArc` recorriendo `allQuests` sin deduplicar)
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1222` (`AddMerchantRelationship(arcKey, 2)` con `arcKey = "historias_restaurante"`)

**Escenario**
1. Al iniciar, `allQuests` contiene 20 entradas duplicadas de cada `quest_hist_*` (40 entradas de `historias_restaurante`).
2. Al completar una `quest_hist_*`, `CompleteQuest` cuenta `totalInArc = 40` y `completedInArc` también duplicado. La condición `completedInArc >= totalInArc` sigue siendo correcta cuando se completan las 20 (40 >= 40), por lo que el cierre no se rompe, pero los logs intermedios muestran "Progreso en arco historias_restaurante: X/3" con clamp y el total real es 40 en lugar de 20.
3. Al cerrar el arco se ejecuta `AddMerchantRelationship("historias_restaurante", 2)`, insertando una clave que no corresponde a ningún comerciante real en `merchantRelationships` (se guarda en el save y se sincroniza con `SyncToSave`).
4. Otros consumidores sí deduplican por `questID` (`LoadQuests` en `:1000`, `CollectMerchantArcOffers` en `:537`, `SelectDailyQuests` en `:1516`), por lo que el impacto funcional directo es limitado.

**Impacto**
- Conteos y logs incorrectos; datos basura (`historias_restaurante`) en `merchantRelationships`; riesgo de que futuros consumidores de `allQuests` que no dedupliquen (como el conteo de arcos) produzcan efectos duplicados.
- Corrección simple: eliminar el `AddRange` de `:166` o deduplicar `allQuests` por `questID` tras la carga.

**Severidad**: Baja.

---

## Hallazgo 7 — 11 misiones legacy no-arc ocupan los cupos secundarios (Baja)

**Archivos y líneas**
- Assets en `Assets/_Projet/Resources/Quests/`: `quest_amelia_kitchen`, `quest_bake_pizzas`, `quest_bruno_grill`, `quest_earn_coins`, `quest_elena_garden`, `quest_harvest_strawberries`, `quest_lucas_terrace`, `quest_marina_salmon`, `quest_serve_burgers`, `quest_sofia_prestige`, `quest_tomas_flour` (todos sin `isPartOfArc`, sin `category` → `Secundaria` por defecto en `QuestSO.cs:120`, `requiredLevel = 1` por defecto en `QuestSO.cs:109`).
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:811-886` (cola 1+3 y cupo de 3 no-Historia)

**Escenario**
1. Al inicio de partida, la cola de misiones no-Historia (`MaxActiveNonHistoriaQuests = 3`) se llena con las primeras misiones legacy ordenadas por capítulo/sortOrder/ID: `quest_amelia_kitchen` (`rec_fries ×5`), `quest_bake_pizzas` (`rec_pizza ×3`) y `quest_bruno_grill` (`rec_completo_italiano ×4`, cuya descripción habla de "4 hamburguesas a la parrilla").
2. Otras legacy de la misma cola son incompletables o muy costosas al inicio:
   - `quest_harvest_strawberries` (`crop_strawberry ×8`) y `quest_elena_garden` (`crop_strawberry ×6`): requieren huerto bloqueado `exp_crops`; además sus descripciones mencionan "tu huerta exterior", concepto obsoleto tras la separación R37 (huerto interior).
   - `quest_lucas_terrace`: exige `UnlockExpansion exp_terrace` (359.100 monedas según `ChileEconomyPrices.cs:129`) y tiene `requiredLevel = 1`.
   - `quest_tomas_flour`: `CraftItems craft_flour ×3` (requiere molino y elaboración).
3. Aunque los cupos secundarios rotan al completar las misiones fáciles (`quest_earn_coins`, `quest_sofia_prestige`, etc.), las legacy difíciles quedan en la cola y pueden volver a ocupar cupos más adelante.

**Impacto**
- Ruido y desalineación con el diseño actual (misiones antiguas de humo/"placeholder" que no pertenecen a la cola principal ni a arcos). No bloquean la historia porque los cupos son independientes del cupo de Historia, pero sí pueden confundir al jugador y mezclar objetivos imposibles al inicio.

**Severidad**: Baja.

---

## Hallazgo 8 — Inconsistencias menores de textos y UI (Baja)

1. **`story_15_gran_cena` — texto "en una noche" con progreso acumulativo**
   - `Assets/_Projet/Resources/Quests/story_15_gran_cena.asset:17`: `description: 'La gran cena de la villa: atiende 40 clientes en una noche.'`, `requiredAmount: 40`, `questType: 2` (`ServeCustomers`).
   - `QuestManager.cs:1121-1160` suma progreso de forma acumulativa y `HandleNewDay` (`:1823-1827`) solo regenera diarias; no existe un contador diario ni reinicio de `ServeCustomers` para esta misión.
   - Escenario: el jugador atiende 15 clientes el día 1 y 25 el día 2; la misión se completa igualmente, contradiciendo "en una noche".
   - Severidad: Baja (texto vs. mecánica).

2. **Etiqueta fija del bono diario**
   - `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:401`: `$"Bono del día ({totalToday}/{totalToday}): +{...}"` muestra siempre `3/3` sin relación con el progreso real (`completedToday/totalToday` se muestra aparte en la barra y en la línea de racha).
   - Severidad: Baja (cosmético).

3. **Diarias completadas duplicadas entre pestañas**
   - `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:137-140`: la pestaña `Diarias` incluye las diarias completadas (`IsDailyMission(q)` sin filtrar `!q.isCompleted`), mientras que `Hechas` (`:141-144`) también las lista. Una diaria cobrada hoy aparece en ambas pestañas.
   - Severidad: Baja (cosmético).

4. **Descripciones legacy erróneas**
   - `quest_serve_burgers.asset:17-20`: dice "Sirve 5 hamburguesas" pero `targetID: rec_completo_italiano`.
   - `quest_bruno_grill.asset:17-20`: dice "Asa 4 hamburguesas a la parrilla" pero `targetID: rec_completo_italiano`.
   - Severidad: Baja (texto).

---

## Controles verificados sin hallazgo (evidencia de descarte)

- **Doble cobro de recompensas**: `CompleteQuest` (`QuestManager.cs:1169-1174`) rechaza si `q.isCompleted` o si `!IsReadyToClaim(q)`; marca `isCompleted = true` antes de emitir eventos y llama a `SyncToSave()` antes de los eventos de presentación (`:1261-1268`). No se encontró ruta de doble cobro.
- **Persistencia de la lista de misiones**: `SaveData_Serialization.cs` implementa `ISerializationCallbackReceiver` y sincroniza diccionarios con listas serializables; no se pierde la lista `quests` ni `merchantRelationships` por falta de serialización de `Dictionary` (el problema real es la sobrescritura del Hallazgo 3).
- **Racha diaria**: `TryAdvanceDailyStreak` (`QuestManager.cs:1870-1918`) está protegido por `dailyBonusClaimedToday` y `dailyCompletedQuestIDs`; al cambiar de día se limpian IDs, completadas y flag de bono (`:1780-1783`); en el mismo día con IDs vacíos se regenera sin borrar el bono (`:1768-1771`).
- **Progreso de misiones de cocina/compra/recolección**: `CookingStation.cs:370` emite `CookDishes` (incluidas recetas `prep_*`); `CraftingStation.cs:237,257` emite `CraftItems`; `ApplianceWorkstation.cs:271` emite `CraftItems` en la rama correspondiente; `CropPlot.cs:244` emite `HarvestCrops`; `VendorController.cs:449` emite `CollectIngredients`; `BuildManager.cs:768,1617` emite `BuyFurniture`; `EconomyManager.AddCoins` emite `EarnCoins` salvo recompensas/reembolsos/venta de muebles; `RecipeMasteryManager.cs:355-360` emite los tipos de maestría; `ExpansionManager.cs:210` emite `UnlockExpansion`.
- **Acumulación de progreso**: `HandleQuestProgress` (`QuestManager.cs:1137-1144`) limita el progreso aditivo a `requiredAmount` para todos los tipos excepto maestría (que usa `Mathf.Max`), evitando sobreconteo por encima del objetivo.
- **Ciudad bloqueada**: `CityAccessConfig` por defecto `Bloqueada`, sin asset de configuración que la abra; las diarias ligadas a la ciudad se excluyen del sorteo (`QuestManager.cs:1515`).

---

## Anexo — Inventario de `quest_hist_*`

| Quest | Nivel | Tipo | Objetivo | ¿Completable? |
|---|---|---|---|---|
| `quest_hist_01` | 1 | DescubrirRecetaExperimentando | `rec_humitas` | No (receta `Automatico`, `unlockLevel 10`) |
| `quest_hist_02` | 1 | CookDishes | `prep_cocer_ing_choclo` | Sí |
| `quest_hist_03` | 2 | DescubrirRecetaExperimentando | `rec_completo_italiano` | No (`Automatico`) |
| `quest_hist_04` | 2 | DescubrirRecetaExperimentando | `rec_empanada_pino` | No (`Automatico`, `unlockLevel 6`) |
| `quest_hist_05` | 3 | DescubrirRecetaExperimentando | `rec_cazuela_pollo` | No (`discoveryMode: 0`, `unlockLevel 8`) |
| `quest_hist_06` | 3 | DescubrirRecetaExperimentando | `rec_churrasco_italiano` | No (`Automatico`, `unlockLevel 4`) |
| `quest_hist_07` | 4 | DescubrirRecetaExperimentando | `rec_humitas` | No |
| `quest_hist_08` | 4 | CookDishes | `prep_cocer_ing_choclo` | Sí |
| `quest_hist_09` | 4 | DescubrirRecetaExperimentando | `rec_completo_italiano` | No |
| `quest_hist_10` | 5 | DescubrirRecetaExperimentando | `rec_empanada_pino` | No |
| `quest_hist_11` | 5 | DescubrirRecetaExperimentando | `rec_cazuela_pollo` | No |
| `quest_hist_12` | 6 | DescubrirRecetaExperimentando | `rec_churrasco_italiano` | No |
| `quest_hist_13` | 6 | DescubrirRecetaExperimentando | `rec_humitas` | No |
| `quest_hist_14` | 6 | CookDishes | `prep_asar_ing_choclo` | Sí |
| `quest_hist_15` | 7 | DescubrirRecetaExperimentando | `rec_completo_italiano` | No |
| `quest_hist_16` | 7 | DescubrirRecetaExperimentando | `rec_empanada_pino` | No |
| `quest_hist_17` | 7 | DescubrirRecetaExperimentando | `rec_cazuela_pollo` | No |
| `quest_hist_18` | 8 | DescubrirRecetaExperimentando | `rec_churrasco_italiano` | No |
| `quest_hist_19` | 8 | DescubrirRecetaExperimentando | `rec_humitas` | No |
| `quest_hist_20` | 9 | DescubrirRecetaExperimentando | `rec_completo_italiano` | No |

Recetas experimentales reales en `Resources/Recipes` (únicas con `discoveryMode` 1/4): `rec_cabrito_al_jugo`, `rec_churrasca_queso_cabra`, `rec_dulce_papaya_elqui`, `rec_empanada_secreta_elqui` (`discoveryMode: 1`); `rec_pastel_choclo_abuela` (`discoveryMode: 2`, no elegible para `DescubrirRecetaExperimentando` por el filtro 1/4).
