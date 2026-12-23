# Auditoría de misiones N1–5 — Lanzamiento solo restaurante (`02_Restaurant` + `03_Prologue`)

- Alcance: niveles 1 a 5, Android y PC, con la ciudad cerrada. Solo lectura de código/assets; sin ejecutar Unity.
- Ciudad bloqueada por defecto: no existe `Resources/Config/CityAccessConfig.asset`, así que aplica `Bloqueada` (`Assets/_Projet/Scripts/Core/CityAccessConfig.cs:40`, `:63`).
- Canales verificados como **funcionales** en este alcance: aceptar arcos por teléfono (`PhoneUIController.Missions.cs:525`, `:645`), cobrarlos por teléfono (`PhoneUIController.Missions.cs:774`), `CollectIngredients` al recibir compras del teléfono (`PhoneShopService.cs:561`, con mapeo de variantes `:568`), y hornos: el industrial cubre recetas de horno (`ProductionContracts.cs:12`).

## Inventario N1–5 auditado

| Familia | Misiones |
|---|---|
| Historia (`story_*`) | 01 Abrir (N1), 02 Completo (N1), 03 Elena (N1), 04 Huerta (N2), 05 Tomás (N2), 06 Reputación (N3), 07 Bruno (N3), 08 Sofía (N4), 09 Terraza (N5), 10 Lucas (N5) |
| Arcos comerciante | Elena _01–_03 (N1/N2/N2), Tomás _01–_03 (N2/N2/N3), Bruno _01–_03 (N3/N3/N4), Sofía _01–_03 (N4/N4/N5), Lucas _01–_02 (N5/N5) |
| Historias restaurante (`quest_hist_*`) | _01 (N1), _02 (N1), _03 (N2), _04 (N2), _05 (N3), _06 (N3), _07 (N4), _08 (N4), _09 (N4), _10 (N5), _11 (N5) según `requiredLevel` declarado |
| Secundarias legacy | `quest_amelia_kitchen`, `quest_serve_burgers` (sin gate), `quest_earn_coins`/`quest_bake_pizzas`/`quest_bruno_grill` (N2), `quest_sofia_prestige`/`quest_tomas_flour` (N3), `quest_elena_garden`/`quest_harvest_strawberries` (`exp_crops`), `quest_lucas_terrace` (`exp_terrace`) |
| Diarias | _01 serve×3 (N1), _02 earn 5000 (N1), _03 completo×2 (N1), _04 pan×2 (N1), _05 cosecha tomate×3 (N1, gate huerta en sorteo), _06 ensalada×2 (N1), _07 serve×6 (N2), _09 cosecha×4 (N2, gate huerta), _08 sopaipillas×3 (N3), _10 ave-palta×2 (N3), _11 earn 15000 (N4), _12 serve×10 (N5) |

## Hallazgos (9)

### 1. CRÍTICA — Las secundarias legacy son invisibles en el teléfono, incobrables y bloquean los 3 cupos no-Historia para siempre

- Evidencia: las pestañas del teléfono solo muestran Historia/Comerciantes/Diarias/Hechas (`PhoneUIController.Missions.cs:77`, `:60`, `:70`, filtro `:118`); las legacy no declaran `category`/`isPartOfArc`/`merchantID` (el asset termina en la línea 27, p. ej. `quest_serve_burgers.asset:20`), así que valen los defaults `Secundaria`/`false`/`""` (`QuestSO.cs:120`, `:81`, `:71`) y no entran en ninguna pestaña.
- Evidencia: los únicos llamadores runtime de `CompleteQuest` son la tarjeta del teléfono (`PhoneUIController.Missions.cs:781`) y `QuestUI` (`QuestUI.cs:393`); pero el botón MISIONES abre el teléfono si existe (`HUDController.cs:112`) y el tracker también (`QuestHUDTrackerUI.cs:778`), aunque `02_Restaurant.unity:1139` sí serializa `QuestModal`. Las listas-para-cobrar siguen ocupando cupo (`QuestManager.cs:881`, llenado `:930`).
- Escenario (Android/PC, N1): `quest_amelia_kitchen` y `quest_serve_burgers` se autoactivan, se completan cocinando, quedan "listas" invisibles e incobrables, y desde N2 ninguna secundaria nueva (earn/pizzas/parrilla) entra jamás en la cola 1+3.
- Arreglo (2 líneas): incluir `QuestCategory.Secundaria` en `FilterMissionsForTab` (pestaña propia o dentro de Historia); y/o permitir cobrar desde `QuestHUDTrackerUI` cuando `IsReadyToClaim`.

### 2. ALTA — Los cierres de arco _03 de Elena/Tomás/Sofía son inaceptables: la actitud no se puede cambiar en el lanzamiento

- Evidencia: el gate compara actitud exigida (`QuestManager.cs:579`); por defecto es Pragmático (`QuestManager.cs:130`, `NarrativeAttitude.cs:15`). Exigen otra: `quest_elena_03.asset:33` (Curioso, N2), `quest_tomas_03.asset:33` (Acogedor, N3), `quest_sofia_03.asset:33` (Curioso, N5). El único llamador de `SetPlayerAttitude` en todo `Scripts/` es el selector de `QuestUI.cs:480`, inalcanzable con teléfono presente (`HUDController.cs:112`); el teléfono solo muestra la actitud en texto (`PhoneUIController.Missions.cs:271`).
- Escenario: jugador Pragmático para siempre; en "Comerciantes" ve "Requiere actitud: Curioso/Acogedor" (`PhoneUIController.Missions.cs:635`) sin ningún botón para cambiarla. Elena, Tomás y Sofía nunca cierran su arco en N1–5. (Bruno _03 exige Pragmático, `quest_bruno_03.asset:33`, y por eso sí pasa.)
- Arreglo (2 líneas): agregar en `PhoneUIController.Missions.cs` los 3 botones de actitud que llamen a `DialogueManager.SetPlayerAttitude` (`DialogueManager.cs:305`); o abrir `QuestUI` desde el teléfono.

### 3. MEDIA-ALTA — Seis historias del restaurante declaran nivel 1–5 pero su nivel efectivo es 6–10: nunca aparecen en N1–5

- Evidencia: en arcos manda `max(requiredLevel, receta.unlockLevel)` (`QuestManager.cs:504`) y las bloqueadas por receta ni se listan (`QuestManager.cs:522`, `PhoneUIController.Missions.cs:539`). Declarado vs. efectivo: _01 N1→10 (`quest_hist_01.asset:35` vs `rec_humitas.asset:33`), _04 N2→6 (`quest_hist_04.asset:35` vs `rec_empanada_pino.asset:33`), _05 N3→8 (`quest_hist_05.asset:35` vs `rec_cazuela_pollo.asset:42`), _07 N4→10 (humitas), _10 N5→6 y _11 N5→8. Además _06 declara N3 pero entra en N4 (`quest_hist_06.asset:35` vs `rec_churrasco_italiano.asset:37`).
- Escenario: en N1–5 el Libro/teléfono muestra huecos sin explicación; el jugador no puede saber que _01 aparecerá recién en N10.
- Arreglo (2 líneas): igualar `requiredLevel` de cada `quest_hist_*` al `unlockLevel` de su receta; y mostrar las hist bloqueadas con su nivel efectivo, como ya se hace con comerciantes (`PhoneUIController.Missions.cs:635`).

### 4. MEDIA — Las misiones `Descubrir*` de historias nunca cuentan por experimentación: solo cuentan cocinando y entregando después de aceptar

- Evidencia: todas sus recetas son `Automatico` (default `RecipeSO.cs:83`; explícito en `rec_cazuela_pollo.asset:47`), y el handler de experimento retorna sin contar para ese modo (`QuestManager.cs:1217`). El único camino es capturar el plato al terminar de cocinar (`CookingStation.cs:370`, `QuestManager.cs:1222`) y contar recién al entregarlo (`QuestManager.cs:1243`), aunque el texto promete "experimentando" (`quest_hist_01.asset:17`); el teléfono sí lo corrige a "Cocina y entrega" (`QuestManager.cs:544`).
- Escenario: el jugador experimenta en la cocina y no avanza; si cocinó el plato antes de aceptar la historia, esa unidad tampoco cuenta.
- Arreglo (2 líneas): poner `discoveryMode: Experimentacion` en las recetas objetivo de `quest_hist_*`; o cambiar sus descripciones a "cocina y entrega" y avisar que debe ser tras aceptar.

### 5. MEDIA — `story_04_huerta` queda saltada por `story_05` y `story_06` si el huerto aún no se compró (orden de desbloqueo roto)

- Evidencia: la huerta exige `exp_crops` (`QuestManager.cs:786`; si no, se salta en la cola `:922` y se difiere `:1142`), pero `story_05_tomas` solo exige `quest_elena_01` (`story_05_tomas.asset:36`) y `story_06` solo a `story_05`. Comprar el huerto cuesta nivel 2 + 30.000 + 1 estrella (`exp_crops.asset:25`).
- Escenario (N2): al cobrar `story_03` sin huerto, la única Historia activa pasa a ser Tomás (y luego Reputación en N3); la huerta aparece tarde, fuera de su orden narrativo 04→05→06.
- Arreglo (2 líneas): agregar `story_04_huerta` a `prerequisiteQuestIDs` de `story_05_tomas.asset:36` y de `story_06_reputacion.asset:36`; o bloquear 05/06 con el mismo gate de huerta en `MeetsLegacyRequirements`.

### 6. MEDIA — `daily_02_earn_5000` (N1) no cuenta las recompensas grandes del primer día y expira al cambiar de día

- Evidencia: exige ganar 5000 (`daily_02_earn_5000.asset:21`) desde N1 (`:35`), pero `EarnCoins` solo cuenta ingresos que no sean recompensa/reembolso/venta de mueble (`EconomyManager.cs:255`); las recompensas de misión se acreditan como `Recompensa` (`QuestManager.cs:1377`) y la del tutorial igual (`TutorialManager.cs:245`). Al cambiar de día las diarias se reemplazan (`QuestManager.cs:1943`) y el bono de racha exige las 3 (`QuestManager.cs:2049`).
- Escenario: el día 1 el jugador cobra 12.000 + 14.000 de `story_01`/`story_02` (`story_01_abrir.asset:22`, `story_02_completo.asset:22`) y sin embargo avanza 0/5000 en la diaria, que además puede salir sorteada el día 1.
- Arreglo (2 líneas): subir `daily_02_earn_5000.asset:35` a nivel 3–4 (como su gemela de 15000); o excluirla del sorteo del día 1 en `SelectDailyQuests` (`QuestManager.cs:1650`).

### 7. MEDIA-BAJA — `quest_tomas_02` exige el Hervidor, que no está en la cocina inicial y la misión no lo menciona

- Evidencia: pide 2× `craft_te` (`quest_tomas_02.asset:20`, N2 en `:35`, `hintText` vacío en `:41`); ese craft exige estación 11 = Hervidor (`craft_te.asset:23`, `CraftingRecipeSO.cs:19`) y el match estación-receta es exacto (`CraftingManager.cs:135`). No hay hervidor en el layout inicial canónico (AGENTS.md §2.13) ni referencias en `RestaurantBootstrap.cs`/`RestaurantSceneSetupEditor.cs`; comprarlo cuesta 2.280 y desbloquea en N1 (`station_hervidor.asset:43`, `:45`).
- Escenario (N2): se acepta el encargo, el té no aparece en ningún aparato colocado y el arco se detiene sin pista hasta que el jugador adivina que debe comprar un hervidor.
- Arreglo (2 líneas): completar `quest_tomas_02.asset:41` con "Compra y coloca un hervidor en Construir"; y/o incluir el hervidor en la cocina inicial del layout R15.

### 8. BAJA — `quest_lucas_02` se completa sola al aceptarse: el mesón inicial ya está colocado

- Evidencia: pide colocar `kitchen_worktop` (`quest_lucas_02.asset:20`), pero al aceptar se sincronizan hitos previos (`QuestManager.cs:619`) y basta que exista un worktop colocado para dar progreso 1 (`QuestManager.cs:1760`, detección `:1729`); el layout inicial ya trae mesones (AGENTS.md §2.13).
- Escenario (N5): aceptar el encargo lo deja listo para cobrar al instante, sin colocar nada; la recompensa se cobra "gratis".
- Arreglo (2 líneas): exigir en `HasPlacedWorktop` una instancia colocada después de aceptar la misión (guardar su `instanceID`); o aceptar el retroactivo como diseño y cambiar la descripción a "deja instalado 1 mesón".

### 9. BAJA — Antes de tiempo por el teléfono: historias aceptables durante el tutorial y textos que prometen visitar tiendas inexistentes

- Evidencia: `story_01_abrir` sí está bloqueada durante el tutorial (`QuestManager.cs:765`), pero `CheckArcOffer` no tiene gate de tutorial (`QuestManager.cs:550`) ni lo tienen las ofertas del teléfono (`PhoneUIController.Missions.cs:525`); el teléfono ya se usa dentro del tutorial (`TutorialManager.cs:121`). Así, `quest_hist_02` (Cook `prep_cocer_ing_choclo`, N1) es aceptable antes de que exista `story_01`. Además, `story_03_elena.asset:17` dice "Visita a Elena en la Verdulería del bulevar norte" y análogas (05/07/08/10), pero en este lanzamiento se cumplen aceptando por teléfono (`QuestManager.cs:623`), sin salir del restaurante.
- Escenario: un jugador nuevo puede aceptar una historia de cocina a mitad del tutorial, y las descripciones de historia describen visitas físicas imposibles con la ciudad cerrada.
- Arreglo (2 líneas): agregar el gate de tutorial de `QuestManager.cs:765` también en `CheckArcOffer`/`CollectMerchantArcOffers`; y reescribir las descripciones de `story_03/05/07/08/10` a "acepta el encargo desde Misiones del teléfono".

## Verificado sin hallazgo en N1–5 (descartado tras revisar)

- Cobrar por teléfono y aceptar arcos sin ciudad: funcionan (`PhoneUIController.Missions.cs:645`, `:781`); `CompleteQuest` exige estar lista (`QuestManager.cs:1309`) y persiste antes de notificar (`QuestManager.cs:1401`).
- Recetas de horno (pan amasado, hallulla, pizza): el horno industrial inicial las cubre (`ProductionContracts.cs:13`), así que `quest_tomas_01/03`, `quest_bake_pizzas` y `daily_04` no están bloqueadas por el horno de barro (gate `exp_crops` en `BuildManager.cs:420`).
- `CollectIngredients` de Elena/Bruno por teléfono: la entrega notifica con mapeo de variantes (`PhoneShopService.cs:568`, `:581`).
- Recompensas-receta de los arcos N1–5: ninguna es `hiddenInV1` (mapeo GUID→receta en `Resources/Quests/quest_elena_01.asset:26` y siguientes; ocultas solo son apple_pie/burger/cazuela/hotdog/mote_con_huesillos/pastel_de_choclo), por lo que no hay desbloqueo vacío ni en el resumen de cobro (`PhoneUIController.Missions.cs:460`).
- Diarias de cosecha sin huerto: el sorteo las excluye si `exp_crops` no está comprada (`QuestManager.cs:1651`, `:1959`); `story_04_huerta` está diferida sin perder progreso (`QuestManager.cs:1142`).
- `quest_bruno_03` exige actitud Pragmático (`quest_bruno_03.asset:33`), que es la de defecto: no sufre el problema del hallazgo 2.

