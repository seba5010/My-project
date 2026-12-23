# Villa del Chef · Corrección de misiones 1 a 4

21 de diciembre de 2026. Referencias relativas a `Assets/_Projet/`. Se contrastó `AUDIT_MISIONES.md` con los scripts, el catálogo y la escena antes de editar.

## 1. Recetas automáticas y nivel

De las 20 historias de cocina, 17 piden descubrir una de cinco recetas automáticas. El evaluador solo considera los modos experimentales (`Scripts/Discovery/RecipeExperimentEvaluator.cs:98`). Se conservan el modo predeterminado y la progresión de nivel de `Scripts/ScriptableObjects/RecipeSO.cs:83` y `Scripts/Managers/RecipeManager.cs:133`.

- `Scripts/Cooking/CookingStation.cs:370` y `Scripts/Managers/QuestManager.cs:1184` registran las misiones ya aceptadas al terminar la cocción. La primera entrega de ese mismo plato acredita el objetivo una vez. El cobro sigue siendo manual. Se usan las entregas existentes del chef y del personal (`Scripts/Cooking/KitchenActor.cs:292` y `Scripts/Workers/WorkerController.cs:1161`).
- `Scripts/Managers/QuestManager.cs:1177` y `Scripts/Managers/QuestManager.cs:1198` separan descubrimiento experimental y entrega. El vínculo con el plato es temporal. Si se recarga la partida entre cocción y entrega, hay que cocinar otro plato. El progreso ya acreditado sí se guarda.
- `Scripts/Managers/QuestManager.cs:501`, `Scripts/Managers/QuestManager.cs:519` y `Scripts/UI/PhoneUIController.Missions.cs:540` aplican el mayor nivel entre misión y receta. El teléfono oculta la historia mientras falte nivel de receta. Conserva la vista previa si solo falta nivel de misión.
- `Scripts/Managers/QuestManager.cs:526` adapta la instrucción de las recetas automáticas al mostrarla en `Scripts/UI/PhoneUIController.Missions.cs:619`, `Scripts/UI/PhoneUIController.Missions.cs:696`, `Scripts/UI/PhoneUIController.cs:1405`, `Scripts/UI/QuestHUDTrackerUI.cs:560` y `Scripts/UI/QuestUI.cs:352`. Se conservan los textos originales de los assets.

## 2. Encargos y partidas adelantadas

La oferta y la aceptación comprueban los prerrequisitos completados mediante la misma regla que la cola (`Scripts/Managers/QuestManager.cs:572` y `Scripts/Managers/QuestManager.cs:778`). Cada primer encargo comparte el hito previo de la historia que pide iniciarlo. Solo cambió el campo `prerequisiteQuestIDs` de estos siete assets.

| Encargo en Resources/Quests | Hito previo | Generador en Scripts/Core/Editor |
| --- | --- | --- |
| `quest_elena_01.asset:37` | `story_02_completo` | `StoryQuestGenerator.cs:216` |
| `quest_tomas_01.asset:37` | `quest_elena_01` | `StoryQuestGenerator.cs:221` |
| `quest_bruno_01.asset:37` | `story_06_reputacion` | `StoryQuestGenerator.cs:226` |
| `quest_sofia_01.asset:37` | `story_07_bruno` | `StoryQuestGenerator.cs:231` |
| `quest_lucas_01.asset:37` | `story_09_ampliar` | `StoryQuestGenerator.cs:236` |
| `quest_marina_01.asset:37` | `story_11_maestria` | `StoryQuestGenerator.cs:241` |
| `quest_amelia_01.asset:37` | `story_12_marina` | `StoryQuestGenerator.cs:246` |

Al activar o restaurar una historia, un encargo objetivo ya aceptado o completado cuenta como iniciado sin repetir el evento ni pagar recompensas (`Scripts/Managers/QuestManager.cs:935`, `Scripts/Managers/QuestManager.cs:1156` y `Scripts/Managers/QuestManager.cs:1692`). También se reconocen compras únicas anteriores, incluida la terraza que da acceso a Lucas y el huerto que exige su tercer encargo (`Scripts/Managers/QuestManager.cs:606` y `Scripts/Managers/QuestManager.cs:1714`).

## 3. Aislamiento entre partidas

`Scripts/Managers/QuestManager.cs:194`, `Scripts/Managers/QuestManager.cs:245` y `Scripts/Managers/QuestManager.cs:1043` restauran relaciones, capítulos y actitud desde el guardado actual antes de cualquier sincronización de arcos o diarias. Los diccionarios ausentes se reconstruyen desde cero. Así la escritura de `Scripts/Managers/QuestManager.cs:2064` conserva los valores cargados.

## 4. Cupo de Historia y huerto

La sala empieza cerrada (`Scenes/02_Restaurant.unity:22183`). Sin `exp_crops`, la cola omite `story_04_huerta` y puede ofrecer `story_05_tomas` si se completó el primer encargo de Elena. Se conserva cualquier progreso aplazado en el guardado. La compra revisa la cola inmediatamente y respeta una historia en curso.

La condición y la restitución están en `Scripts/Managers/QuestManager.cs:760`, `Scripts/Managers/QuestManager.cs:913`, `Scripts/Managers/QuestManager.cs:1106`, `Scripts/Managers/QuestManager.cs:1220` y `Scripts/Managers/QuestManager.cs:2043`.

## Validación

- Roslyn compiló por separado `Assembly-CSharp` y `Assembly-CSharp-Editor` con las referencias locales de Bee. Ambos terminaron con código 0. Hubo cuatro advertencias en archivos ajenos a los cambios, en `Scripts/Core/RestaurantBootstrap.cs:882`, `Scripts/Managers/DayStatsTracker.cs:53` y `Scripts/Save/SaveData_CharacterAffinity.cs:19`.
- La revisión estática de 79 misiones no encontró ciclos entre prerrequisitos y objetivos de inicio. Se comprobó la coincidencia de los siete pares con el generador y que cada diff de asset modifica una sola línea.
- Se añadieron 15 casos EditMode en `Scripts/Core/Editor/QuestColumnEditModeTests.cs:510`, `:545`, `:572`, `:592`, `:629`, `:650` y `Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs:255`. Las pruebas inicializan los singleton y llaman a Start por reflexión cuando necesitan suscripciones. Se ajustaron dos pruebas de Elena en `Scripts/Core/Editor/MerchantNarrativeEditModeTests.cs:262` y `:307`.
- No se ejecutaron Unity ni las pruebas EditMode. Se mantuvieron intactos `QuestSO.cs`, las recetas, el arte y los archivos excluidos.
