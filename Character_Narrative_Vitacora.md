# Villa del Chef - Character Narrative Vitacora

## Document Purpose
This vitacora (log/journal) documents the character narrative integration work for Villa del Chef. It serves as a reference for other agents and team members to understand the current state, completed work, and next steps for implementing character stories and missions.

## Last Updated: 2026-10-19

## 1. Completed Work

### 1.1 Character Histories & Stories (CHARACTER_HISTORIES_AND_STORIES.md)
- **19 Friends characters** documented with personalities, backstories, and animation frame structures
- **7 merchant NPCs** with full 3-mission arcs (21 total missions):
  - Elena (Verdulería): Vegetable-focused, seasonal awareness, "once" planning
  - Bruno (Carnicería): Meat/hygiene, cold chain, rush decisions
  - Tomás (Panadería): Bread/batch system, time integration, quantity estimation
  - Marina (Pescadería): Fish preparation, processing order, menu creativity
  - Amelia (Hotel Terral & Spa): Capacity management, ingredient substitution, closing rituals
  - Lucas (Quesería): Furniture organization, orientation, non-irrevocable choices
  - Sofía (Especias): Order-person assignment, error recovery, feedback collection
- **Protagonist attitude system** (Pragmatico, Curioso, Acogedor) documented with effects on dialogue

### 1.2 Integration Plan (MERCHANT_MISSON_INTEGRATION_PLAN.md)
- 10-phase implementation roadmap (20+ weeks)
- QuestSO extensions (merchant fields, new quest types)
- QuestManager enhancements (merchant tracking, arc completion)
- Vendor trigger systems for all 7 merchants
- Recipe unlock mappings (21 missions → 21 recipes)
- Relationship system (0-10 scale per merchant)
- Save data extensions (relationships, attitude, story chapter)
- UI integration points and testing/QA procedures

### 1.3 Narrative Integration Guide (CHARACTER_NARRATIVE_INTEGRATION.md)
- CharacterSO extensions for narrative support
- Merchant NPC integration with CharacterSO assets
- Player attitude system integration with PlayerController
- Mission-character integration with QuestManager
- Story progression system with chapters 0-3
- Complete Elena example implementation
- Testing & QA procedures
- Files to create/modify list (15+ files)

### 1.4 Vitacora Itself (CHARACTER_NARRATIVE_VITACORA.md - Current Document)
- This document tracking all work and current state

## 2. Current System State

### 2.1 Existing Code That Was Extended
- **QuestSO.cs** — merchantID, relationshipChange, isPartOfArc, parentArc, parentArcID, requiredAttitude.
- **QuestManager.cs** — merchantRelationships, merchantStoryChapters, playerAttitude; CompleteQuest() applies relationship/arc progress; HandleQuestProgress() recognizes merchant quests.
- **SaveData.cs** — merchantRelationships, merchantStoryChapters, playerAttitude, phone orders/chat.
- **GameEvents.cs** — merchant mission started/completed and character story progressed events.
- **CharacterSO.cs** — hasStoryArc, currentStoryChapter, isMerchant, merchantType, relationshipLevel, preferredAttitude, relatedQuests, dialogueModifiers.
- **PlayerController.cs** — playerAttitude and attitude-affected dialogue.
- **DialogueManager.cs** — GetMerchantDialogue(), relationship/story chapter lookups and mission hooks.

### 2.2 Assets Still To Create
- 7 CharacterSO assets for merchants (elena, bruno, tomas, marina, amelia, lucas, sofia). Generator ready; must be executed once in Unity Editor.
- CharacterSpriteExtractionProfile assets (only if a custom layout is needed).
- 21 arc quests (`quest_<id>_01..03`): **authored** on 19/10/2026 via the `MerchantQuestArcGenerator` (pending: run it once in Unity Editor). Recipe rewards mapped to 21 existing dishes instead of creating 21 new recipe assets (see §12).
- Relationship UI and story progress UI elements.

### 2.3 Current Progress Status
| Component | Status | Notes |
|-----------|--------|-------|
| Character histories documented | ✅ Complete | 19 Friends + 7 merchants with 21 missions |
| Integration plan documented | ✅ Complete | 10-phase roadmap created |
| CharacterSO extensions designed | ✅ Complete | Narrative fields defined |
| Player attitude system designed | ✅ Complete | 3 attitudes affecting dialogue |
| Vendor trigger systems designed | ✅ Complete | All 7 merchants mapped |
| Recipe unlock mappings designed | ✅ Complete | 21 missions → 21 recipes |
| Relationship system designed | ✅ Complete | 0-10 scale, unlocks new missions |
| Save data extensions designed | ✅ Complete | Relationships, attitude, chapter |
| UI integration points identified | ✅ Complete | QuestUI, RelationshipUI, StoryProgressUI |
| Phase 1 code (CharacterSO, PlayerController, DialogueManager) | ✅ Implemented | Verified on disk 2026-10-18 — see §11 |
| Phase 2 code (QuestSO, QuestManager, SaveData, GameEvents) | ✅ Implemented | Verified on disk 2026-10-18 — see §11 |
| 7 merchant CharacterSO generated in Unity | ⏳ Pending | Run `Tools > Villa del Chef > Generar CharacterSO de Comerciantes` (idempotent) |
| Duplicate merchant generators | ✅ Resolved | `MerchantCharacterSOGenerator` is canonical; `MerchantCharacterAssetCreator` is now a deprecated wrapper without a menu item (2026-10-18) |
| 21-mission arcs (QuestSO generator) | ✅ Authored | `MerchantQuestArcGenerator` creates `quest_<id>_01..03` in `Resources/Quests` (19/10/2026; run in Unity pending) — see §12 |
| QuestManager narrative persistence | ✅ Fixed | Loads relationships/chapters from save, lowercase ids (`elena`…), robust arc progress (19/10/2026) |
| Broken side quests | ✅ Repaired | `quest_marina_salmon` → `rec_salmon_grill`; `quest_serve_burgers` → CookDishes (both could never progress before) |

## 3. Implementation Roadmap (Summary)

### Phase 1: Core Infrastructure (Week 1)
- [x] Extend CharacterSO with narrative fields (hasStoryArc, currentStoryChapter, isMerchant, merchantType, relationshipLevel, preferredAttitude, relatedQuests, dialogueModifiers)
- [ ] Create 7 merchant CharacterSO assets (generator ready; run it in Unity)
- [x] Extend PlayerController with playerAttitude tracking and attitude-affected dialogue methods
- [x] Update DialogueManager to integrate character dialogue modifications

### Phase 2: Mission Integration (Week 2-3)
- [x] Enhance QuestSO with merchant-related fields (merchantID, relationshipChange, isPartOfArc, parentArc, parentArcID, requiredAttitude)
- [x] Enhance QuestManager with merchant tracking (merchantRelationships, merchantStoryChapters, playerAttitude)
- [x] Enhance CompleteQuest() to apply merchant relationship changes and track arc progress
- [x] Enhance HandleQuestProgress() to recognize merchant-specific quest types
- [x] Create story progression events in GameEvents.cs

### Phase 3: Vendor Systems (Week 3-4)
- [ ] Implement vendor interaction for Elena (test case)
- [ ] Implement vendor interaction for Bruno (test case)
- [x] Map recipe rewards for all 21 missions (early unlocks of existing dishes; `MerchantQuestArcGenerator`)
- [x] Build relationship tracking system (0-10 scale per merchant) — tracking + save/load fixed 19/10/2026

### Phase 4: Story Progression (Week 4-5)
- [ ] Implement story chapter progression (0→1→2→3) with mission completion
- [ ] Create character appearance updates based on story state
- [ ] Build relationship UI display
- [ ] Build story progress UI display

### Phase 5: Polish & QA (Week 5-6)
- [ ] QA all 7 merchant characters
- [ ] Test attitude effects on all merchant dialogue
- [ ] Test relationship progression from 0 to 10
- [ ] Test story chapter progression from 0 to 3
- [ ] Test save/load preserves all character narrative state
- [ ] Balance rewards and pacing
- [ ] Localize dialogue variations for Chilean Spanish

## 4. Key Files and Their Roles

### Core Scripts to Modify
1. **CharacterSO.cs** - Add narrative fields (hasStoryArc, currentStoryChapter, isMerchant, merchantType, relationshipLevel, preferredAttitude, relatedQuests, dialogueModifiers)
2. **PlayerController.cs** - Add playerAttitude field, GetAttitudeAffectedDialogue(), GetCharacterDialogue()
3. **QuestManager.cs** - Add merchant tracking fields, enhance CompleteQuest() and HandleQuestProgress()
4. **SaveData.cs** - Add completedMerchantMissions, merchantRelationships, playerAttitude, storyChapter
5. **GameEvents.cs** - Add OnCharacterStoryProgressed event, OnMerchantMissionStarted/Completed events
6. **CharacterAppearanceController.cs** - Add UpdateCharacterStoryState() method
7. **DialogueManager.cs** - Integrate character dialogue modifications

### New Assets to Create
1. **elena.asset** - CharacterSO for Elena (Verdulería)
2. **bruno.asset** - CharacterSO for Bruno (Carnicería)
3. **tomas.asset** - CharacterSO for Tomás (Panadería)
4. **marina.asset** - CharacterSO for Marina (Pescadería)
5. **amelia.asset** - CharacterSO for Amelia (Hotel Terral & Spa)
6. **lucas.asset** - CharacterSO for Lucas (Quesería)
7. **sofia.asset** - CharacterSO for Sofía (Especias y Condimentos)
8. **21 recipe assets** - Unlocked by merchant missions

### UI Components
1. **QuestUI.cs** - Display merchant mission info, relationship meters, story progress
2. **RelationshipUI.cs** - Show relationship levels per merchant, unlock indicators
3. **StoryProgressUI.cs** - Show current story chapter, progress bar for completed missions

## 5. Testing Checklist

### Functional Testing
- [ ] All 7 merchant CharacterSO assets load correctly
- [ ] Related quests display properly in QuestUI
- [ ] Relationship levels change after mission completion
- [ ] Story chapters progress correctly (0 → 1 → 2 → 3)
- [ ] Attitude modifications affect dialogue correctly (3 attitudes × 7 merchants = 21 combinations)
- [ ] Character appearance updates based on story state
- [ ] Save/load preserves all character narrative state

### Integration Testing
- [ ] Missions trigger correct character responses
- [ ] Relationship levels persist across saves
- [ ] Story chapters persist across saves
- [ ] Attitude changes affect all subsequent dialogue
- [ ] Non-merchant characters unaffected by changes
- [ ] Existing quest system still works correctly

### QA Checklist
- Verify Elena's vegetable-focused dialogue varies by attitude (Pragmatico/Curioso/Acogedor)
- Verify Bruno's meat/hygiene dialogue varies by attitude
- Verify all 7 merchants have unique dialogue flavors
- Test relationship progression from 0 to 10 with mission completions
- Test story chapter progression from 0 to 3 with mission completions
- Test attitude switching and its effects on all dialogue
- Verify UI displays all new information correctly (relationship meters, story chapter, mission availability)

## 6. Success Metrics

### Quantitative
- [ ] All 7 merchants have working CharacterSO assets
- [ ] Relationship levels change correctly after mission completion (target: consistent +1 per mission)
- [ ] Story chapters progress 0→1→2→3 with each mission completion in arc (target: 3 missions = 1 chapter advancement)
- [ ] Player attitude affects all merchant dialogue (target: 100% of merchant dialogues have attitude variants)
- [ ] Character appearance updates reflect story state (target: all 7 characters have visible story progression markers)
- [ ] Save/load preserves all character narrative state (target: 100% of test cases)

### Qualitative
- [ ] Merchant dialogue feels unique and consistent per character (target: QA rating "natural" or better)
- [ ] Relationship progression feels meaningful (not just grindy) (target: player feedback "feels meaningful")
- [ ] Story chapters have clear narrative progression (target: QA can describe story arc for each merchant)
- [ ] Player attitude choices have visible effects without being confusing (target: 90% of test players understand attitude effects)
- [ ] Overall integration feels natural within existing restaurant management loop (target: no disruption to core gameplay)

## 7. Next Immediate Steps

### This Session (Priority 1)
1. Run the canonical generator once in Unity Editor (`Tools > Villa del Chef > Generar CharacterSO de Comerciantes`) and check the console for 14 created/updated assets.
2. Play Mode QA: merchants load, dialogue varies by attitude/relationship, save/load persists relationship and chapters.
3. Do **not** run the deprecated `MerchantCharacterAssetCreator`; it has no menu entry.

### Next Session (Priority 2)
1. Run both generators once in Unity Editor (`Generar CharacterSO de Comerciantes`, `Generar Quests de Arcos de Comerciantes`) and run their QA guides (`Documentation/QA/Narrativa/`).
2. Wire vendor triggers for Elena and Bruno as the first playable cases.
3. Extend QuestUI and build RelationshipUI / StoryProgressUI.

### Following Sessions
- Continue through Phase 1-5 implementation roadmap
- QA at each stage
- Balance and polish

## 8. Agent Reference Notes

### For Other Agents Working on This System:
- **Start here**: Read Character_Narrative_Vitacora.md for current state and next steps
- **Key files to modify first**: CharacterSO.cs, PlayerController.cs, QuestManager.cs
- **Critical conventions**: PPU=16, FilterMode=Point, Compression=None for all sprites
- **Prohibition**: NUNCA modificar sprites existentes de Friends sin solicitud explícita
- **Merchant sprites**: New assets, can be created following pixel art standards
- **Dialogue**: Use Chilean Spanish expressions where appropriate (as established in project)
- **Relationships**: 0-10 scale, unlocks new missions at thresholds 3, 5, 8+
- **Story chapters**: 0=none active, 1=part 1, 2=part 2, 3=complete
- **Attitudes**: Pragmatico/Curioso/Acogedor, affects dialogue only, not gameplay

### Common Pitfalls to Avoid
- ❌ Don't modify existing Friend sprites without explicit request
- ❌ Don't assume 64-frame geometry without verification (check extraction profiles)
- ❌ Don't make attitude changes affect gameplay mechanics (should be dialogue only)
- ❌ Don't make relationship changes irreversible (should be 0-10 clamp, persist but not block content)
- ❌ Don't make story chapters irreversible (should progress forward but not prevent re-visiting)

### Quick Code Reference
```csharp
// CharacterSO - add these fields
public bool hasStoryArc = false;
public int currentStoryChapter = 0;
public bool isMerchant = false;
public MerchantType merchantType = MerchantType.None;
public int relationshipLevel = 0;
public NarrativeAttitude preferredAttitude = NarrativeAttitude.Pragmatico;
public List<string> relatedQuests = new List<string>();
public CharacterDialogueModifiers dialogueModifiers = new CharacterDialogueModifiers();

// PlayerController - add these fields/methods
public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico;
public string GetAttitudeAffectedDialogue(string baseDialogue) { ... }
public string GetCharacterDialogue(CharacterSO character, string baseDialogue) { ... }

// QuestManager - add these fields and enhance methods
public Dictionary<string, int> merchantMissionArcProgress; // arcID -> completed missions count
public Dictionary<string, int> merchantRelationships; // merchantId -> relationship level
public NarrativeAttitude playerAttitude;
public int currentStoryChapter;
 // In CompleteQuest(): apply merchant relationship changes, track arc progress
 // In HandleQuestProgress(): recognize merchant-specific quest types

// SaveData - add these fields
public List<string> completedMerchantMissions = new List<string>();
public Dictionary<string, int> merchantRelationships = new Dictionary<string, int>();
public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico;
public int storyChapter = 0;
```

## 9. Contact and Questions

For questions about this vitacora or the character narrative integration:
- Review the three main documents: CHARACTER_HISTORIES_AND_STORIES.md, MERCHANT_MISSION_INTEGRATION_PLAN.md, CHARACTER_NARRATIVE_INTEGRATION.md
- Check the AGENTS.md for project conventions and restrictions
- Consult CHARACTERS.md for Friend character conventions (verified working)
- Refer to BIBLIA_DE_HISTORIAS_PROFUNDAS.md for original mission definitions
- Check AI_SESSION_LOG.md for recent technical work context

## 10. Change Log

| Date | Change | Author |
|------|--------|--------|
| 2026-10-18 | Created vitacora documenting character narrative integration work | GitHub Copilot |
| 2026-10-18 | Created Character_Histories_and_Stories.md | GitHub Copilot |
| 2026-10-18 | Created Merchant_Mission_Integration_Plan.md | GitHub Copilot |
| 2026-10-18 | Created Character_Narrative_Integration.md | GitHub Copilot |
| 2026-10-18 | This vitacora created as reference for other agents | GitHub Copilot |
| 2026-10-18 | Verified Phase 1–2 implementation on disk; updated statuses and added §11 | OpenCode |
| 2026-10-18 | Consolidated merchant generators: `MerchantCharacterSOGenerator` canonical; `MerchantCharacterAssetCreator` deprecated wrapper without menu | OpenCode |
| 2026-10-19 | Authored 21-mission arcs (`MerchantQuestArcGenerator`), updated `relatedQuests`, fixed QuestManager narrative persistence/keys, repaired 2 broken side quests, added arcs QA guide and §12 | OpenCode |

---

## 11. Verified State — Static Audit 2026-10-18

Verification done by reading files and building both csproj with `dotnet build` (0 errors). Unity Play Mode was **not** run; runtime behavior still needs QA by root/NVIDIA.

| Item | Status | Evidence |
|---|---|---|
| `CharacterSO` narrative fields | ✅ | `ScriptableObjects/CharacterSO.cs` |
| `QuestSO` merchant fields | ✅ | `ScriptableObjects/QuestSO.cs` (merchantID, relationshipChange, isPartOfArc, parentArc, parentArcID, requiredAttitude) |
| `QuestManager` merchant tracking | ✅ | merchantRelationships, merchantStoryChapters, playerAttitude, StartMerchantMission, SaveData sync |
| `GameEvents` | ✅ | Merchant mission / story progressed events |
| `DialogueManager` | ✅ | GetMerchantDialogue, GetRelationshipWithMerchant, GetStoryChapterForMerchant, mission hooks |
| `SaveData` | ✅ | merchantRelationships, merchantStoryChapters, playerAttitude |
| 7 merchant `CharacterSO` assets | ⏳ | Not generated yet; generator ready |
| Canonical generator | ✅ | Wires `npc_<id>` / `portrait_<id>`, forces `canAppearAsCustomer=false` and `selectableAs*=false`; `relatedQuests` = the 3-mission arc per merchant: elena→`quest_elena_01..03`, bruno→`quest_bruno_01..03`, tomas→`quest_tomas_01..03`, marina→`quest_marina_01..03`, amelia→`quest_amelia_01..03`, lucas→`quest_lucas_01..03`, sofia→`quest_sofia_01..03` (updated 19/10/2026) |
| Duplicate generator | ✅ Resolved | `MerchantCharacterAssetCreator` is an obsolete wrapper with no `[MenuItem]`; only one menu entry remains |
| 21-mission arcs / recipe rewards | ✅ Authored / ⏳ Unity run | `MerchantQuestArcGenerator` → 21 `quest_<id>_01..03`; rewards = 21 existing real dishes (early unlock). See §12 |
| QuestManager fix (persistence + keys) | ✅ | `LoadMerchantRelationshipsFromSave()` now called before init; lowercase `elena` keys; robust arc progress |
| Broken side quests repaired | ✅ | `quest_marina_salmon` → `rec_salmon_grill`; `quest_serve_burgers` → CookDishes |
| Relationship / Story UI | ⏳ | Not implemented |
| Run generators + Play Mode QA | ⏳ | Requires Unity; guides in `Documentation/QA/Narrativa/` |

> Note (19/10/2026): `relatedQuests` now points to the 3-mission arc IDs (`quest_<id>_01..03`), authored by `MerchantQuestArcGenerator`. Run both generators once in Unity and QA them with the guides in `Documentation/QA/Narrativa/`.

---

## 12. Arcos de 3 misiones — autoría 19/10/2026

**Generador canónico:** `Assets/_Projet/Scripts/Core/Editor/MerchantQuestArcGenerator.cs`
**Menú:** `Tools > Villa del Chef > Generar Quests de Arcos de Comerciantes`
**Destino:** `Assets/_Projet/Resources/Quests/quest_<id>_01..03.asset` (idempotente; ejecución en Unity pendiente).
**Guía de QA:** `Documentation/QA/Narrativa/GUIA_QA_ARCOS_COMERCIANTES_20261018.md`

Los objetivos usan únicamente tipos con disparador real en código (`CollectIngredients`, `CookDishes`, `CraftItems`, `BuyFurniture`, `UnlockExpansion`, `ServeCustomers`, `EarnCoins`) y targets verificados en disco. Las recompensas de receta son **21 platos reales existentes** y se conceden como desbloqueo temprano (`RecipeManager.UnlockRecipe`). Todas las misiones: `merchantID` = comerciante, `relationshipChange = 1`, `isPartOfArc = true`, `parentArcID` = comerciante, `parentArc` solo en `_01`.

| Comerciante | Quest ID | Título | Objetivo | Recompensa |
|---|---|---|---|---|
| Elena | `quest_elena_01` | La caja justa | `ing_lettuce` ×3 | `rec_ensalada_chilena` |
| Elena | `quest_elena_02` | Antes de que se eche a perder | `rec_ensalada_chilena` ×1 | `rec_humitas` |
| Elena | `quest_elena_03` | La lista compartida | `ing_apple` ×3 | `rec_kuchen_de_manzana` |
| Bruno | `quest_bruno_01` | Corte y cuenta | `ing_carne_vacuno` ×2 | `rec_chacarero` |
| Bruno | `quest_bruno_02` | La cadena de frío | `craft_congelar_vacuno` ×1 | `rec_carbonada` |
| Bruno | `quest_bruno_03` | El pedido difícil | `rec_churrasco_italiano` ×1 | `rec_lomito_italiano` |
| Tomás | `quest_tomas_01` | La primera hornada | `rec_pan_amasado` ×1 | `rec_dobladitas` |
| Tomás | `quest_tomas_02` | Una once con horario | `craft_te` ×2 | `rec_roscas` |
| Tomás | `quest_tomas_03` | Promesas anotadas | `rec_hallulla` ×3 | `rec_queque_chocolate` |
| Marina | `quest_marina_01` | Dos maneras correctas | `ing_salmon` ×2 | `rec_pescado_frito` |
| Marina | `quest_marina_02` | Preparar antes de prender | `craft_salsa_tartara` ×1 | `rec_caldillo_de_congrio` |
| Marina | `quest_marina_03` | La versión del barrio | `rec_pescado_frito` ×2 | `rec_paila_marina` |
| Amelia | `quest_amelia_01` | Listo el espacio | `table_round` ×1 | `rec_arroz_con_leche` |
| Amelia | `quest_amelia_02` | Se acabó el ingrediente | `rec_cazuela_pollo` ×1 | `rec_leche_asada` |
| Amelia | `quest_amelia_03` | Que quede tiempo para conversar | 5 clientes atendidos | `rec_mote_con_huesillos` |
| Lucas | `quest_lucas_01` | La mesa atravesada | `table_bistro_small` ×1 | `rec_sopaipillas` |
| Lucas | `quest_lucas_02` | Cada cosa a su escala | `kitchen_worktop` ×1 | `rec_empanada_queso` |
| Lucas | `quest_lucas_03` | Una mejora con sentido | `exp_crops` ×1 | `rec_empanada_pino` |
| Sofía | `quest_sofia_01` | El pedido no es un número | 3 clientes atendidos | `rec_pebre` |
| Sofía | `quest_sofia_02` | Un error recuperable | `craft_chimichurri` ×1 | `rec_milcao` |
| Sofía | `quest_sofia_03` | Lo que se ve al final | 350 monedas ganadas | `rec_tomatican` |

### 12.1 Correcciones de integración aplicadas (mismo lote)

- `QuestManager.Start()` ahora llama a `LoadMerchantRelationshipsFromSave()` **antes** de `InitializeMerchantRelationships()`: las relaciones y capítulos por comerciante persisten entre partidas (antes se perdían en cada arranque).
- Claves canónicas en minúscula en `merchantRelationships` / `merchantStoryChapters` (`elena`, `bruno`, …) para coincidir con `CharacterSO.characterID`, `QuestSO.merchantID` y `parentArcID`; `NormalizeMerchantKeys` migra partidas antiguas capitalizadas.
- Progreso de arco robusto: si el arco no está pre-registrado, se inicializa en 0 y avanza (antes el capítulo no subía).
- Relación de comerciante: se crea la entrada si falta (antes se descartaba silenciosamente).

### 12.2 Quests laterales reparadas (estaban incompletables)

- `quest_marina_salmon`: `targetID` `rec_salmon` (inexistente) → `rec_salmon_grill`.
- `quest_serve_burgers`: tipo `ServeCustomers` con target de receta (el trigger de servicio emite target vacío) → tipo `CookDishes` (0), conserva `rec_burger` ×5. Ambas se conservan como contenido lateral independiente.

### 12.3 Decisiones y pendientes declarados

- **21 recetas nuevas**: no se crearon; las 21 recompensas se mapearon a platos reales existentes (decisión de contenido registrada). Variantes exclusivas por misión = trabajo de contenido futuro.
- **Gating**: `QuestManager` carga todos los quests como activos al arrancar; actitud/relación/orden de misión aún no bloquean nada (fase futura).
- **UI**: `QuestUI` lista todas las activas sin filtros (32 tarjetas tras esta entrega).

---

*This vitacora is intended to be a living document. Update it as work progresses to keep all team members informed of the current state and next steps.*