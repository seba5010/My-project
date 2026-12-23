# VDC-L3-05 · Hitos de reputación conectados al tracker

- **Tarjeta:** VDC-L3-05 (P2) — Hitos de reputación (estrellas del restaurante) que desbloquean muebles o recetas, conectados al tracker de misiones.
- **Agente:** subq (SubQ Savant 1.4 Free) · **Fecha:** 2026-12-17 · **Estado:** ENTREGADA_PARA_REVISION
- **Alcance:** solo código C#, tests EditMode e informes. Sin Unity, sin compilación, sin escenas, sin arte, sin `.meta`, sin `SaveData.cs`, sin git.

## 1. Verificación previa (qué existía y qué faltaba)

Antes de escribir nada se auditó el árbol:

| Pieza | Estado previo | Acción |
|---|---|---|
| `Scripts/Progression/ReputationMilestones.cs` | Existía (entrega previa 2026-12-15, `ACEPTADA_TECNICA`): tabla de 5 hitos, conversión reputación→estrellas, cobro idempotente en PlayerPrefs, entrega de recetas/muebles. | Se conservó y se completó la conexión con el tracker. |
| `Scripts/Core/Editor/ReputationMilestonesEditModeTests.cs` | Existía con 4 pruebas (pasadas en `Reports/L4_12/pass39/editmode.xml`, categoría `VDC_L3_05_REPUTATION_MILESTONES`). | Se conservaron las 4 y se añadieron 8. |
| `RestaurantBootstrap.SetupMVP()` | Ya llamaba `ReputationMilestones.Initialize()` (solo escena del restaurante). | Sin cambios. |
| Estrellas en teléfono y resumen del día | Ya consumían `ReputationMilestones.ReadCurrentStars()` (`PhoneUIController.cs:601`, `DaySummaryUI.cs:385`). | Sin cambios. |
| Conexión real al tracker de misiones (`QuestHUDTrackerUI`) | **Ausente**: solo había suscripción a `GameEvents.OnReputationChanged` y un aviso genérico de HUD. | **Completada** (ver §3). |

No se duplicó ninguna pieza existente.

## 2. Archivos tocados

| Archivo | Tipo | Cambio |
|---|---|---|
| `Assets/_Projet/Scripts/Progression/ReputationMilestones.cs` | C# runtime | `BuildTrackerHint()` nuevo; `GrantReward` enruta el aviso al toast del tracker; mensaje con singular/plural correcto. |
| `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs` | C# runtime | `BuildReputationBadge()` e `ShowMilestoneToast(string)`; insignia de estrellas en la cabecera; sin misión activa el tracker anuncia el próximo hito. |
| `Assets/_Projet/Scripts/Core/Editor/ReputationMilestonesEditModeTests.cs` | C# tests | 8 pruebas nuevas (12 en total) con mock de `SaveManager` según R19. |
| `Reports/L4_12/AGY/VDC-L3-05.md` | Informe | Este documento. |
| `Assets/_Projet/Documentation/AI_SESSION_LOG.md` | Bitácora | Entrada agregada al final (solo agregar). |

No se tocó ningún archivo de la lista de coordinación (`BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, `SuperficiesEditModeTests`, `HUDController`, `TableOrderNotesUI`, `EconomySimulator`, comerciantes, `Miracle*`, `Daily*`, `CustomerManager`, `Table.cs`, `CustomerPartyController`, `MainMenuAmbient*`, `Ambient*`, `RecipeDiscoveryWorldBootstrap`, `RestaurantSceneSetupEditor`, `DiningLayoutPlan`, `ExpansionManager`, `QAGeometrico*`) ni `QuestManager`.

## 3. Qué se completó

### 3.1 Conversión reputación → estrellas (sin ciudad)

`ReputationMilestones.StarsFromReputation(int)` = `clamp(reputación / 20, 0, 5)`; `ReadCurrentStars()` lee `EconomyManager.Reputation` y cae a `SaveData.reputation`. La reputación inicial del juego es 10 (0,5★), así que la primera estrella llega con 10 puntos más de reputación (unos 5 comensales servidos a +2 cada uno). Nada depende de `05_Vicuna`: el sistema vive en la escena del restaurante y en el HUD.

### 3.2 Tabla de hitos (recompensas ya existentes en `Resources`)

| Estrella | Recompensa | Tipo | `Resources` |
|---:|---|---|---|
| 1★ | `rec_empanada_pino` | Receta | `Recipes/rec_empanada_pino` |
| 2★ | `chair_cushion` | Mueble | `Furniture/chair_cushion` |
| 3★ | `rec_curanto_en_olla` | Receta | `Recipes/rec_curanto_en_olla` |
| 4★ | `table_round_wood` | Mueble | `Furniture/table_round_wood` |
| 5★ | `rec_dulce_papaya_elqui` | Receta | `Recipes/rec_dulce_papaya_elqui` |

Los `recipeID`/`furnitureID` de los assets coinciden con el nombre de archivo (verificado en los `.asset`).

### 3.3 Entrega de recompensas con canales existentes

- **Receta:** `RecipeManager.Instance.IsRecipeUnlocked` + `UnlockRecipe` (mismo canal que los comerciantes; `SyncToSave` es null-safe).
- **Mueble:** buzón durable `SaveData.pendingFurnitureToPlace` + `SaveManager.MarkDirty()` (el mismo que usa el comerciante de muebles y que consume `BuildManager`).
- **Idempotencia:** el hito se persiste como cobrado **antes** de entregar la recompensa; una entrega fallida no vuelve a cobrar.

### 3.4 Conexión con el tracker de misiones (`QuestHUDTrackerUI`)

- `BuildReputationBadge()` añade `★N/5` a la cabecera de la tarjeta "Próximo objetivo" (sin líneas nuevas ni cambios de layout; R14).
- Sin misión activa, la tarjeta muestra el próximo hito (`ReputationMilestones.BuildTrackerHint()`, p. ej. "Hito 2★: la Silla Acolchada Rubí") y conserva el acceso a la app Misiones del teléfono.
- `ShowMilestoneToast(string)` reutiliza el toast de esquina existente (anclas `(1,1)`, pivot `(1,1)`, sin raycasts, 2,5 s) para anunciar el hito cobrado; `ReputationMilestones.GrantReward` lo usa primero y solo cae a `HUDController.NotifyPlayer` si el tracker no está disponible.

### 3.5 Persistencia

Se usan únicamente campos existentes de `SaveData`:

- `reputation` (fuente de las estrellas),
- `unlockedRecipes` (persistencia de las recetas entregadas),
- `pendingFurnitureToPlace` (persistencia del mueble entregado hasta colocarlo).

**Campo faltante (descrito, no creado):** `SaveData` no tiene un campo para "hitos de reputación ya cobrados". Como está prohibido modificar `SaveData.cs`, ese estado se guarda en `PlayerPrefs` (`VDC_RepMilestones`, CSV de estrellas), igual patrón que otros flags del proyecto (`VDC_MiracleTaught`). Consecuencia conocida: los hitos cobrados son por dispositivo/perfil, no por ranura de partida. Si dirección quiere persistencia por ranura, hace falta un campo nuevo en `SaveData` con migración (fuera de esta tarjeta).

## 4. Ritmo (referencia VDC-L3-02)

Según `Reports/L4_12/AGY/VDC-L3-02.md` y su CSV, en el nivel 1 el techo modelado es **73,6 platos/h** con un solo cocinero y 60 % de eficiencia. Cada comensal servido da **+2 de reputación** por defecto (`CustomerSO.reputationReward`) y uno impaciente resta 3. Con 20 puntos por estrella:

- techo teórico: 73,6 × 2 = 147 rep/h ⇒ ~7,4★/h (imposible en la práctica: penalizaciones, espera y cocina real);
- estimación realista al 40–60 % del techo: 60–90 rep/h ⇒ **una estrella cada 13–20 min**, las cinco en ~1–1,5 h de servicio continuo.

La escalera queda dentro de la meta de retención "largo (1–3 sesiones)" del plan. `ReputationPerStar` es un valor de balance ajustable por dirección sin tocar código estructural.

## 5. Tests (EditMode, sin ejecutar)

`ReputationMilestonesEditModeTests` (categoría `VDC_L3_05_REPUTATION_MILESTONES`):

- Heredadas (4): `Crossing_From_1_8_To_3_1_Returns_Stars_Two_And_Three`, `Claimed_Milestones_Are_Not_Awarded_Twice`, `Reward_Ids_Exist_In_Resources`, `Milestone_Table_Covers_Stars_One_To_Five_Without_Duplicates`.
- Nuevas (8):
  1. `StarsFromReputation_ScalesAtTwentyPoints_AndClampsToFive` — 0, negativa, 10, 20, 50, 100 y 99.999.
  2. `Evaluate_RejectsInvalidOrDecreasingRanges_WithoutClaiming` — rango descendente, `NaN` e infinito no cobran ni persisten.
  3. `Notification_And_TrackerHint_DescribeTheNextMilestone` — singular/plural del aviso, pista del tracker 1★→2★ y estado máximo.
  4. `FurnitureMilestone_IsDeliveredToPendingFurnitureMailbox` — con mock R19: `chair_cushion` en el buzón y `MarkDirty`.
  5. `Initialize_SubscribesToReputationEvent_AndClaimsCrossedStars` — `OnReputationChanged` cobra el hito 1.
  6. `ReadCurrentStars_UsesEconomyManager_ThenSaveDataFallback` — ambas fuentes.
  7. `Tracker_ShowsMilestoneToast_InTheTopRightCorner` — toast de esquina, anclas (1,1) y sin raycasts.
  8. `Tracker_WithoutActiveQuest_ShowsNextReputationMilestone` — próximo hito, acceso a Misiones y barra en cero.

**Unity EditMode: NOT_RUN en esta sesión** (no hay Unity ni terminal disponibles; regla del brief). La última corrida registrada de las 4 heredadas fue verde (`pass39/editmode.xml`).

## 6. Supuestos

- "Estrellas del restaurante" = reputación convertida a estrellas; el teléfono y el resumen del día ya usan la misma fuente.
- El tracker de misiones canónico es `QuestHUDTrackerUI` (R14).
- Los hitos se cobran al cruzar el umbral por evento de reputación; no hay retro-cobro al cargar una partida con reputación ya alta (comportamiento heredado, intencional).
- `Initialize()` solo corre en la escena del restaurante (`RestaurantBootstrap.SetupMVP`), donde ocurre el servicio con comensales; no se movió para no alterar el bootstrap compartido.
- En EditMode `AddComponent` no ejecuta `Awake/Start`; los tests fijan los singletons por reflexión como el resto de la suite.

## 7. Pendientes

- Compilar (`Assembly-CSharp` y `Assembly-CSharp-Editor`) y correr la categoría `VDC_L3_05_REPUTATION_MILESTONES` en Unity 6000.6.2f1 (dirección).
- QA Play Mode: subir reputación cruzando un umbral y verificar insignia, toast de esquina, receta desbloqueada y mueble en el buzón.
- Decisión de dirección: si se quiere persistencia por ranura, agregar un campo a `SaveData` con migración (no se tocó).
- Sin commit ni push (no autorizado).
