# LANZ_SOLO_RESTAURANTE — Entrega para revisión

- **Fecha:** 2026-12-17
- **Agente:** subq-savant (SubQ Savant 1.4 Free, OpenCode)
- **Tarjeta:** LANZ_SOLO_RESTAURANTE
- **Estado:** ENTREGADA_PARA_REVISION
- **Base:** `Reports/L4_12/LANZ/AUDIT_SOLO_RESTAURANTE.md` (auditoría previa de DeepSeek)
- **Decisión del dueño (2026-12-17):** lanzar primero solo el restaurante; `05_Vicuna` queda bloqueada con aviso «Próximamente».

---

## 1. Archivos entregados

| Tipo | Archivo |
| :--- | :--- |
| Nuevo | `Assets/_Projet/Scripts/Core/CityAccessConfig.cs` |
| Editado | `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs` |
| Editado | `Assets/_Projet/Scripts/Managers/QuestManager.cs` |
| Editado | `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs` |
| Nuevo | `Assets/_Projet/Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs` |
| Nuevo | `Reports/L4_12/LANZ/LANZ_SOLO_RESTAURANTE.md` (este informe) |
| Append | `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada al final) |

Sin cambios en `SaveData.cs`, escenas `.unity`, arte, `.meta` existentes, `KitchenLayoutPlan.cs`, `KitchenFurniturePresentation.cs` ni `PlazaCompositionBuilder*.cs`. Sin operaciones Git ni borrados.

---

## 2. Qué se implementó

### 2.1 Acceso a la ciudad configurable sin tocar SaveData

`CityAccessConfig` es un `ScriptableObject` (`VillaDelChef.Core`) con:

- `CityAccessMode mode`: **Bloqueada** (0) / **PorNivel** (1) / **Abierta** (2).
- `int requiredLevel` (mínimo 1, por defecto 5) para `PorNivel`.
- `string blockedMessage` (por defecto: «La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!»).

Valores por defecto en código: **Bloqueada** con ese texto, de modo que la ciudad queda cerrada incluso si el asset no existe. El asset opcional se carga de `Resources/Config/CityAccessConfig` y puede crearse con `Create > Villa del Chef > Configuración de acceso a la ciudad` (sin editar escenas). El override de pruebas (`SetOverrideForTests`) permite probar los tres modos sin escribir en `Resources`.

APIs principales:

| API | Archivo:línea |
| :--- | :--- |
| `enum CityAccessMode` | `Assets/_Projet/Scripts/Core/CityAccessConfig.cs:11` |
| `class CityAccessConfig : ScriptableObject` | `CityAccessConfig.cs:33` |
| `ResourcesPath` / `DefaultBlockedMessage` | `CityAccessConfig.cs:35-36` |
| `mode`, `requiredLevel`, `blockedMessage` | `CityAccessConfig.cs:40-46` |
| `static CityAccessConfig Instance` | `CityAccessConfig.cs:55` |
| `bool IsCityAccessible(out string blockedReason)` | `CityAccessConfig.cs:86` |
| `static bool IsCityAccessAllowed(out string blockedReason)` | `CityAccessConfig.cs:108` |
| `static int GetCurrentPlayerLevel()` | `CityAccessConfig.cs:117` |
| `SetOverrideForTests` / `ClearOverrideForTests` / `InvalidateCache` | `CityAccessConfig.cs:136-151` |

`GetCurrentPlayerLevel()` usa el máximo entre `SaveData.level` y `ProgressionManager.CurrentLevel` (mismo criterio que `QuestManager.GetPlayerLevel`, por orden de carga no garantizado).

### 2.2 Puerta del restaurante

`RestaurantExitDoorTrigger` conserva intacta la API original y sus textos:

- `TutorialBlockedMessage` y `IsExitAllowedByTutorial()` siguen existiendo sin cambios (`RestaurantExitDoorTrigger.cs:19, 54`).
- Nueva `static bool IsCityAccessAllowed(out string blockedReason)` (`:76`): primero evalúa el tutorial (precedencia original) y después `CityAccessConfig`. Con la ciudad cerrada devuelve el aviso «Próximamente».
- `InteractionPrompt` (`:32`) y `TryExitToVicuna` (`:109`) usan el nuevo método; el feedback flotante y el sonido muestran el motivo real (`ShowBlockedFeedback(string)`, `:136`) conservando cooldown y color.

Con el modo por defecto (Bloqueada), después de completar o saltar el tutorial la puerta muestra «La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!» y no carga `05_Vicuna`. En `Abierta` el comportamiento es el de siempre.

### 2.3 Arcos de comerciantes por la app Misiones del teléfono (R12)

En `PhoneUIController.Missions.cs`, pestaña **Comerciantes**:

- `IsCityAccessLockedForPhone()` (`:502`) consulta `CityAccessConfig`.
- `CollectMerchantArcOffers()` (`:512`) recorre `QuestManager.allQuests` y **no duplica reglas**: usa `QuestManager.CanAcceptArcQuest` (orden del arco, actitud y nivel) y descarta los ya aceptados, exactamente como la tarjeta de `VendorUI`.
- `CreateMerchantArcOfferCard(QuestSO)` (`:539`) dibuja la oferta (`QuestOffer_<questID>`, botón `PillBtn_Aceptar`); al aceptar llama a `QuestManager.AcceptArcQuest`, que dispara `StartMerchantMission` (avanza `story_03_elena` y siguientes) y persiste el diario.
- La entrega/cobro ya existía: la tarjeta activa muestra el botón **Cobrar** cuando `IsReadyToClaim` (`PhoneUIController.Missions.cs:696-710`), también en la pestaña Comerciantes.
- Si la ciudad está abierta, no se muestran ofertas: se mantiene el flujo actual de aceptación en el puesto del mercader (`ArcQuest_OfferHidden_WhenCityOpen`).

### 2.4 Diarias de cosecha sin huerto

En `QuestManager`:

- `SelectDailyQuests(pool, playerLevel, seed, count)` se conserva con el mismo comportamiento (`QuestManager.cs:1321`).
- Nueva sobrecarga `SelectDailyQuests(..., int count, bool cropsExpansionUnlocked)` (`:1332`): con `false` excluye del sorteo las diarias `QuestType.HarvestCrops`.
- `IsHarvestDailyQuest(QuestSO)` (`:1377`) e `IsCropsExpansionUnlocked()` (`:1388`, consulta `ExpansionManager` y como respaldo `save.unlockedExpansions`).
- `EnsureDailyQuestsForDay` usa el estado real del huerto (`:1496`), así `daily_05_harvest_tomate` y `daily_09_harvest_any` no se sortean hasta comprar `exp_crops`.

`story_04_huerta` no se tocó: sigue exigiéndose por nivel como hasta ahora.

### 2.5 Otros caminos a 05_Vicuna

Se revisaron las referencias a `05_Vicuna`/`ExitRestaurantToVicuna`/`FastTravelStop`:

- El **único camino de entrada** desde el restaurante es `RestaurantExitDoorTrigger` → `ShopTransitionManager.ExitRestaurantToVicuna` (solo lo llama la puerta).
- `FastTravelStop` vive exclusivamente dentro de `05_Vicuna` (viaje intra-ciudad); su compuerta tutorial delega en `RestaurantExitDoorTrigger.IsExitAllowedByTutorial()` (`FastTravelStop.cs:71-74`), que se conserva. No se modifica para no romper `VicunaCity2026EditModeTests.cs:450-525` ni dejar atrapado a un jugador que ya estuviera en la ciudad.
- `PauseMenuUI` solo ofrece el retorno ciudad → restaurante. No se encontró atajo de teléfono ni de menú hacia la ciudad.

---

## 3. Tests EditMode creados

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs` (categoría `LANZ_SOLO_RESTAURANTE`, mock polimórfico R19 de `SaveManager`, sin tocar el save real).

| Test | Línea | Verifica |
| :--- | :--- | :--- |
| `ExitDoor_BlockedByCityAccess_EvenWhenTutorialCompleted` | `:134` | Con tutorial completo y modo Bloqueada: `IsCityAccessAllowed` falso, mensaje por defecto, prompt y `TryExitToVicuna` bloqueados con ese motivo. |
| `ExitDoor_ByLevel_OpensWhenPlayerReachesRequiredLevel` | `:164` | Modo PorNivel (nivel 3): bloqueada en nivel 2 con su texto, abierta en nivel 3. |
| `ExitDoor_OpenMode_KeepsOriginalTutorialGate` | `:184` | Modo Abierta permite salir, pero el tutorial incompleto sigue bloqueando primero con `TutorialBlockedMessage`. |
| `ArcQuest_CanBeAcceptedFromPhoneMissions_WhenCityLocked` | `:207` | Con ciudad bloqueada, la oferta de `quest_elena_01` aparece en Comerciantes, `quest_elena_02` no, y al pulsar Aceptar queda aceptada. |
| `ArcQuest_OfferHidden_WhenCityOpen` | `:239` | Con ciudad abierta no se muestran ofertas en el teléfono. |
| `HarvestDaily_NotDrawn_UntilCropsExpansionUnlocked` | `:259` | 40 semillas sin huerto: nunca se sortea una diaria de cosecha; con huerto el sorteo sí puede incluirla. |
| `EnsureDailyQuestsForDay_SkipsHarvestDailies_WhileCropsLocked` | `:292` | Integración real del sorteo diario: sin `exp_crops` no aparecen diarias de cosecha. |

---

## 4. Verificación

- **Compilación:** `NOT_RUN` en esta sesión (sin terminal ni Unity). Revisión estática de firmas y usos; Codex compila y revisa después.
- **Tests EditMode:** `NOT_RUN` por el mismo motivo. Los 7 tests quedan listos para que se ejecute la suite en la sesión licenciada de Unity.
- Verificación estática de que no se tocaron archivos prohibidos (listado de la sección 1).

---

## 5. Supuestos

1. El bloqueo por tutorial mantiene precedencia sobre el aviso de ciudad para conservar textos y pruebas existentes (`SceneSplitR1EditModeTests.cs:216-248`); el aviso «Próximamente» aparece al completar o saltar el tutorial.
2. El canal telefónico de arcos se deriva de `CityAccessConfig` (no del estado del tutorial): con la ciudad cerrada, la pestaña Comerciantes ofrece el siguiente encargo aceptable de cada arco.
3. Se reutiliza `CanAcceptArcQuest`/`AcceptArcQuest` tal cual, incluida su semántica actual (por ejemplo, no evalúa `prerequisiteQuestIDs`, igual que `VendorUI`).
4. El nivel para `PorNivel` es el máximo entre guardado y `ProgressionManager`.
5. `requiredLevel` por defecto es 5 (no se usa mientras el modo por defecto sea Bloqueada).
6. Sin asset en `Resources/Config`, la configuración por defecto en código ya cumple «Bloqueada» con el texto pedido.

---

## 6. Pendientes / notas para revisión

1. **Asset opcional de configuración:** para ajustar modo/nivel/texto en el Inspector hay que crear `Resources/Config/CityAccessConfig` desde el menú de Create. No se creó el `.asset` para no inventar GUID/`.meta`; los valores por defecto ya aplican.
2. **Saves antiguos con `currentSceneName = 05_Vicuna`:** podrían arrancar dentro de la ciudad (ruta de guardado, no de puerta). Se dejó intacta porque `SceneSplitR1EditModeTests.cs:250-282` fija ese comportamiento y los tests de ciudad son intocables; el jugador puede volver con el atajo «Volver al restaurante» del menú de pausa. Requiere decisión de dirección.
3. **Diaria de cosecha ya sorteada en un save previo:** el sorteo nuevo la excluye, pero un save que ya la tenga en `dailyQuestIDs` la conserva ese día (se redibuja al día siguiente). No se mutó el guardado.
4. **Texto de `story_03_elena`:** sigue diciendo «Visita a Elena en la Verdulería…»; con la ciudad cerrada el canal real es el teléfono. Ajustable en `Resources/Quests/story_03_elena.asset` si dirección lo aprueba (no se tocó).
5. **Arte:** esta entrega no genera ni modifica PNG; no se requieren imágenes nuevas.
6. Ejecutar la suite EditMode completa y confirmar que los tests existentes de ciudad, teléfono y diarias siguen verdes.
