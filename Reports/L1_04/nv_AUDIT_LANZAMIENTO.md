# AUDITORÍA QA — LANZAMIENTO SOLO RESTAURANTE (Villa del Chef)

## 1. Bloqueos y errores abiertos (citando informe y archivo:línea)

| # | Bloqueo / error | Fuente | Estado |
|---|-----------------|--------|--------|
| 1 | `story_03_elena` exige `StartMerchantMission → quest_elena_01`; solo aceptable en ciudad vía `NPCConversationDialogueUI.cs:424-440` y `VendorUI.cs:761-796`. Bloquea `story_05` a `story_15`. | AUDIT §2.1 | Abierto |
| 2 | Los 21 encargos de arco de mercaderes solo se aceptan en `05_Vicuna`; `QuestManager.LoadQuests` (`QuestManager.cs:918-927`) no carga arcos no aceptados en `activeQuests`, por lo que el canal del teléfono no los activa. | AUDIT §2.2 | Abierto |
| 3 | `rec_pastel_choclo_abuela` irrecolectable: `pastel_abue_02` y `pastel_abue_03` solo en `05_Vicuna`; `clue_04` depende de `quest_elena_03` (ciudad). | AUDIT §1.4 | Abierto |
| 4 | `exp_kitchen` no tiene `ExpansionSign` localizado en `02_Restaurant.unity`; posible legacy o faltante. | AUDIT §3.1 | Abierto |
| 5 | `story_04_huerta`, `daily_05_harvest_tomate`, `daily_09_harvest_any`, `quest_elena_garden`, `quest_harvest_strawberries` requieren huerto (`exp_crops`) bloqueado inicialmente. | AUDIT §2.3-2.4 | Abierto |
| 6 | `RestaurantExitDoorTrigger` permite salir sin completar tutorial si se salta (`TutorialUI.SkipBtn` → `CompleteTutorial()`). | AUDIT §4.1 | Abierto |
| 7 | `MissingReferenceException` en `QuestHUDTrackerUI.EnsureLayout` (`QuestHUDTrackerUI.cs:163`) al aceptar oferta de arco por teléfono si el tracker fue destruido (`?.` no protege objetos Unity destruidos). | REV_LANZ §2.2 | Corregido en LANZ1 (pendiente de ejecución de tests) |
| 8 | `CityAccessConfig.GetCurrentPlayerLevel` usaba `SaveManager.Instance`, que puede crear/cargar save como efecto lateral. | REV_LANZ §4.1 | Corregido a `ExistingInstance` |
| 9 | `PhoneUIController.Missions.cs:309-313` muestra «Visita a los comerciantes en la plaza…» con ciudad bloqueada. | REV_LANZ §4.3 | Abierto (texto inconsistente) |
| 10 | `story_03_elena.asset` sigue diciendo «Visita a Elena en la Verdulería…»; canal real es el teléfono. | REV_LANZ §4.4 | Abierto (contenido) |
| 11 | `RecipeDiscoveryWorldBootstrap.cs:165-170` usa `GameObject.Find`; no ve contenedores inactivos. | REV_LANZ §5.2 | Abierto |
| 12 | Posiciones nuevas de fragmentos `(-7.0, 2.75)` y `(7.0, -2.0)` no validadas visualmente en Play Mode. | LANZ2 §5.2 | Abierto |
| 13 | `SaveManager.Instance?.SaveGame()` y otros `?.` sobre `UnityEngine.Object` en `RestaurantExitDoorTrigger.cs:130-148`, `PhoneShopService.cs:510-522`, `TutorialManager.cs:236-240`. | REV_LANZ §3 | Riesgo latente (DEDUCIDO) |
| 14 | `crop_plot` a 2930 en `BuildUI` vs 50 en `vendor_sofia`; posible atajo no canónico de cosecha sin `exp_crops`. | AUDIT §1.5 | DEDUCIDO |

## 2. Contradicciones entre informes

| # | Contradicción | Resolución |
|---|---------------|------------|
| 1 | AUDIT dice que `PhoneMessageUI` puede aceptar arcos si el mensaje trae `linkedQuestId`, pero `QuestManager.LoadQuests` nunca carga arcos no aceptados, por lo que en la práctica no ocurre. | No es contradicción real: el candidato existe pero el canal no se activa. |
| 2 | AUDIT §4.1 dice que la puerta bloquea solo si el tutorial no está completo y que se puede saltar; LANZ1 implementa `CityAccessConfig` con modo `Bloqueada` por defecto, independiente del tutorial. | Complementarias: la puerta evalúa tutorial primero, luego ciudad (`RestaurantExitDoorTrigger.cs:76-91`). |
| 3 | AUDIT §2.2 dice que `CanAcceptArcQuest` no evalúa `prerequisiteQuestIDs`; REV_LANZ §4.3 lo confirma como observación sin cambio. | Coherente: se mantiene igual que `VendorUI`. |

## 3. Recorrido del jugador (15 pasos) — solo restaurante hasta nivel 5

| Paso | Acción | Estado | Justificación |
|------|--------|--------|---------------|
| 1 | Nueva partida, tutorial paso 0 (cosecha o compra por teléfono) | Cubierto | LANZ2 permite avance por compra si `exp_crops` bloqueado; tutorial saltable. |
| 2 | Comprar ingredientes por teléfono | Cubierto | `PhoneShopService.cs:50-64` vende todo con `buyPrice > 0`. |
| 3 | Colocar estaciones y cocinar platos básicos | Cubierto | `BuildUI.cs:82-87` expone todos los `FurnitureSO`. |
| 4 | Servir clientes y completar `story_01`, `story_02` | Cubierto | No dependen de ciudad. |
| 5 | Llegar a `story_03_elena` | **Roto** | Exige `quest_elena_01`, solo aceptable en ciudad (AUDIT §2.1). |
| 6 | Intentar salir por la puerta | Bloqueado | `RestaurantExitDoorTrigger` muestra «Próximamente» (LANZ1). |
| 7 | Aceptar `quest_elena_01` por teléfono (pestaña Comerciantes) | Cubierto | LANZ1 implementa `CollectMerchantArcOffers` (`PhoneUIController.Missions.cs:512`). |
| 8 | Completar `quest_elena_01` y avanzar historia | Cubierto | `AcceptArcQuest` dispara `StartMerchantMission`. |
| 9 | Desbloquear `exp_crops` (nivel 2, 30 000, 1★) | Cubierto | Comprable en restaurante (`ExpansionManager.cs:91-131`). |
| 10 | Completar `story_04_huerta` y diarias de cosecha | Cubierto | Con huerto desbloqueado, `daily_05`/`daily_09` sorteables. |
| 11 | Llegar a `story_05_tomas` | Cubierto | `quest_tomas_01` aceptable por teléfono. |
| 12 | Llegar a `story_07_bruno` | Cubierto | `quest_bruno_01` aceptable por teléfono. |
| 13 | Llegar a `story_08_sofia` | Cubierto | `quest_sofia_01` aceptable por teléfono. |
| 14 | Llegar a `story_10_lucas` | Cubierto | `quest_lucas_01` aceptable por teléfono. |
| 15 | Alcanzar nivel 5 | Cubierto | Cocina interior, misiones y diarias suficientes. |

**Nota:** pasos 5 y 6 estaban rotos antes de LANZ1/LANZ2; con las entregas aplicadas, el recorrido es viable hasta nivel 5 sin ciudad.

## 4. Top 10 tareas pendientes priorizadas

| Prioridad | Tarea | Archivo / informe |
|-----------|-------|-------------------|
| 1 | Ejecutar suite EditMode completa y verificar `LanzSoloRestauranteEditModeTests` (7→8 tests) y `Lanz2EditModeTests` (7/7). | `Reports/L4_12/pass33/` |
| 2 | Validar visualmente en Play Mode posiciones de fragmentos `(-7.0, 2.75)` y `(7.0, -2.0)` y mensaje de tutorial por compra. | LANZ2 §5.2 |
| 3 | Crear asset `Resources/Config/CityAccessConfig` si se quiere ajustar modo/nivel/texto en Inspector. | LANZ1 §6.1 |
| 4 | Corregir texto de pestaña Comerciantes cuando ciudad bloqueada (`PhoneUIController.Missions.cs:309-313`). | REV_LANZ §4.3 |
| 5 | Actualizar `story_03_elena.asset` para reflejar canal telefónico en lugar de Verdulería. | REV_LANZ §4.4 |
| 6 | Revisar `exp_kitchen` sin `ExpansionSign` en `02_Restaurant.unity` (¿legacy o faltante?). | AUDIT §3.1 |
| 7 | Convertir `?.` sobre `UnityEngine.Object` a `if (X.Instance != null)` en `RestaurantExitDoorTrigger.cs`, `PhoneShopService.cs`, `TutorialManager.cs`. | REV_LANZ §3 |
| 8 | Verificar que `GameObject.Find` en `RecipeDiscoveryWorldBootstrap.cs:165-170` no duplique contenedores inactivos. | REV_LANZ §5.2 |
| 9 | Decidir comportamiento de saves antiguos con `currentSceneName = 05_Vicuna`. | REV_LANZ §4.5 |
| 10 | Conservar `editmode.xml` de cada pasada de tests dentro del repo. | REV_LANZ §1 |