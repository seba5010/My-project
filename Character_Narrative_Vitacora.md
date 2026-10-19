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
- ~~7 CharacterSO assets for merchants~~ → **✅ GENERATED** (19/10/2026) in `Resources/Characters/`; verified canonical on disk (`isMerchant: 1`, `relatedQuests = quest_<id>_01..03`, modifiers and previews linked).
- CharacterSpriteExtractionProfile assets (only if a custom layout is needed).
- ~~21 arc quests (`quest_<id>_01..03`)~~ → **✅ GENERATED** (19/10/2026) in `Resources/Quests/`: 21 created / 0 updated; idempotency rerun 0/0. Recipe rewards mapped to 21 existing dishes instead of creating 21 new recipe assets (see §12).
- ~~Relationship UI and story progress UI elements~~ → **✅ Implemented 19/10/2026** (§13.2): línea de vínculo + tarjeta de misión en `VendorUI`; selector de actitud y tarjetas enriquecidas en `QuestUI`.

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
| 7 merchant CharacterSO generated in Unity | ✅ Complete | Generated 19/10/2026; verified canonical in Unity batch (idempotent) — see §11 |
| Duplicate merchant generators | ✅ Resolved | `MerchantCharacterSOGenerator` is canonical; `MerchantCharacterAssetCreator` is now a deprecated wrapper without a menu item (2026-10-18) |
| 21-mission arcs (QuestSO generator) | ✅ Generated | Unity batch 19/10/2026: 21 created / 0 updated; rerun 0/0 — see §12 |
| QuestManager narrative persistence | ✅ Fixed | Loads relationships/chapters from save, lowercase ids (`elena`…), robust arc progress (19/10/2026) |
| Broken side quests | ✅ Repaired | `quest_marina_salmon` → `rec_salmon_grill`; `quest_serve_burgers` → CookDishes (both could never progress before) |
| Arc gating / acceptance from vendor | ✅ Implemented | Phase 3 (19/10/2026): `CanAcceptArcQuest`/`AcceptArcQuest`, order _01→_02→_03, attitude gate on final chapter, `isAccepted` in `QuestSaveData` — see §13.1 |
| Vendor narrative UI | ✅ Implemented | Phase 4: `VendorUI` attitude greeting, bond line (relationship/chapter), arc mission card with **Aceptar** — see §13.2 |
| Attitude selector + quest cards | ✅ Implemented | Phase 4: `QuestUI` attitude row (Pragmático/Curioso/Acogedor) + merchant/chapter line in cards — see §13.2 |
| Automated narrative QA | ✅ 20/20 | Phase 5: `MerchantNarrativeEditModeTests` (10 tests), full EditMode suite 20/20 in batch — see §13.3 |
| Chilean-Spanish attitude localization | ✅ Implemented | Phase 5: 21 lines (7 merchants × 3 attitudes); `[P]/[C]/[A]` placeholders removed — see §13.3 |

## 3. Implementation Roadmap (Summary)

### Phase 1: Core Infrastructure (Week 1)
- [x] Extend CharacterSO with narrative fields (hasStoryArc, currentStoryChapter, isMerchant, merchantType, relationshipLevel, preferredAttitude, relatedQuests, dialogueModifiers)
- [x] Create 7 merchant CharacterSO assets (generated 19/10/2026; verified canonical)
- [x] Extend PlayerController with playerAttitude tracking and attitude-affected dialogue methods
- [x] Update DialogueManager to integrate character dialogue modifications

### Phase 2: Mission Integration (Week 2-3)
- [x] Enhance QuestSO with merchant-related fields (merchantID, relationshipChange, isPartOfArc, parentArc, parentArcID, requiredAttitude)
- [x] Enhance QuestManager with merchant tracking (merchantRelationships, merchantStoryChapters, playerAttitude)
- [x] Enhance CompleteQuest() to apply merchant relationship changes and track arc progress
- [x] Enhance HandleQuestProgress() to recognize merchant-specific quest types
- [x] Create story progression events in GameEvents.cs

### Phase 3: Vendor Systems (Week 3-4)
- [x] Implement vendor interaction for Elena (test case) — generalized to all 7 merchants via `VendorUI` (19/10/2026)
- [x] Implement vendor interaction for Bruno (test case) — covered by the same implementation
- [x] Map recipe rewards for all 21 missions (early unlocks of existing dishes; `MerchantQuestArcGenerator`)
- [x] Build relationship tracking system (0-10 scale per merchant) — tracking + save/load fixed 19/10/2026

### Phase 4: Story Progression (Week 4-5)
- [x] Implement story chapter progression (0→1→2→3) with mission completion — idempotent recompute in `CompleteQuest` + arc-completion bonus (19/10/2026)
- [ ] Create character appearance updates based on story state — deferred: requires new art (not requested; art golden rule)
- [x] Build relationship UI display — `VendorUI` bond line (❤ relación x/10) + mission cards in `QuestUI`
- [x] Build story progress UI display — chapter x/3 in `VendorUI` and quest cards

### Phase 5: Polish & QA (Week 5-6)
- [x] QA all 7 merchant characters — automated: `MerchantNarrativeEditModeTests` (7/7 identity + attitude lines); visual Play Mode left to root
- [x] Test attitude effects on all merchant dialogue — 21 authored variants, verified by test
- [x] Test relationship progression from 0 to 10 — clamping 0-10 tested; current sources reach 5 (3 missions + bonus); 6-10 reserved for future content (§13.4)
- [x] Test story chapter progression from 0 to 3 — tested (1, 2, 3 + idempotency)
- [x] Test save/load preserves all character narrative state — `isAccepted` JSON roundtrip + existing relationships/chapters/attitude persistence (§13.3)
- [x] Balance rewards and pacing — audited in §13.4 (missions 01→03: ~110→260 coins, +1 relationship each, +2 arc bonus)
- [x] Localize dialogue variations for Chilean Spanish — 21 Chilean lines; `[P]/[C]/[A]` placeholders removed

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

> **Automated coverage 19/10/2026:** `MerchantNarrativeEditModeTests` (EditMode, headless) covers asset integrity, gating (order + attitude), relationship/chapter progression and `isAccepted` persistence — **10/10 tests; full EditMode suite 20/20**. Visual/interactive items below remain for Play Mode QA (guide: `Documentation/QA/Narrativa/GUIA_QA_NARRATIVA_FASES345_20261019.md`).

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
1. ~~Run the canonical generators~~ — **DONE 19/10/2026** (§11).
2. ~~Implement Phases 3-5~~ — **DONE 19/10/2026**: vendor acceptance flow, relationship/chapter UI, attitude selector, automated QA and Chilean localization (§13).
3. Play Mode QA (only pending): use `Documentation/QA/Narrativa/GUIA_QA_NARRATIVA_FASES345_20261019.md` plus the two existing guides. **← next step (root/NVIDIA)**
4. Do **not** run the deprecated `MerchantCharacterAssetCreator`; it has no menu entry.

### Following Sessions (content backlog)
1. Additional relationship sources so levels 6-10 are reachable (e.g. shop purchases, events) — §13.4.
2. Character appearance updates by story state — requires new art (explicit user request needed).
3. Optional: dedicated per-merchant relationship screen.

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
| 2026-10-19 | Executed both generators in Unity batch (headless): 7 merchant CharacterSO verified canonical, 21 arc quests created in `Resources/Quests`; idempotency rerun 0/0 | OpenCode |
| 2026-10-19 | Implemented Phases 3-5: arc acceptance gating (order + attitude), `isAccepted` persistence, vendor narrative UI (bond + mission card), QuestUI attitude selector + chapter info, 21 Chilean attitude lines, replaced `[P]/[C]/[A]` placeholders, 10 new EditMode tests (full suite 20/20) — see §13 | OpenCode |
| 2026-10-19 | Integration audit `VDC-INT-QA-001` delivered and **ACCEPTED by direction** (Codex 05:28Z: builds 0/0, full EditMode 22/22) — evidence in `Documentation/QA/Integracion/Agente1/20261019/`, see §14 | OpenCode |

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
| 7 merchant `CharacterSO` assets | ✅ | Generated 19/10/2026 (canonical: `isMerchant`, `hasStoryArc`, `relatedQuests` = arc IDs, modifiers/previews linked) |
| Canonical generator | ✅ | Wires `npc_<id>` / `portrait_<id>`, forces `canAppearAsCustomer=false` and `selectableAs*=false`; `relatedQuests` = the 3-mission arc per merchant: elena→`quest_elena_01..03`, bruno→`quest_bruno_01..03`, tomas→`quest_tomas_01..03`, marina→`quest_marina_01..03`, amelia→`quest_amelia_01..03`, lucas→`quest_lucas_01..03`, sofia→`quest_sofia_01..03` (updated 19/10/2026) |
| Duplicate generator | ✅ Resolved | `MerchantCharacterAssetCreator` is an obsolete wrapper with no `[MenuItem]`; only one menu entry remains |
| 21-mission arcs / recipe rewards | ✅ Generated | Unity batch 19/10/2026: 21 created / 0 updated in `Resources/Quests`; rerun 0/0. Rewards = 21 existing real dishes (early unlock). See §12 |
| QuestManager fix (persistence + keys) | ✅ | `LoadMerchantRelationshipsFromSave()` now called before init; lowercase `elena` keys; robust arc progress |
| Broken side quests repaired | ✅ | `quest_marina_salmon` → `rec_salmon_grill`; `quest_serve_burgers` → CookDishes |
| Relationship / Story UI | ✅ | Phase 4 (19/10/2026): `VendorUI` bond line (❤ relación x/10, 📖 capítulo x/3) + arc mission card with **Aceptar**; `QuestUI` attitude row + merchant/chapter line in cards (§13.2) |
| Run generators | ✅ | Unity batch headless: 19/10/2026 1.ª pasada (21 quests) y 2.ª pasada Fases 3-5 (7 modifiers con 21 líneas + 7 quests `_03` con gating) — idempotency verified |
| Play Mode QA (narrative) | ⏳ | Automated OK (20/20 EditMode, §13.3); visual/interactive verification pending root/NVIDIA; guides in `Documentation/QA/Narrativa/` (new guide for Phases 3-5) |

> Note (19/10/2026): `relatedQuests` follows the 3-mission arc IDs (`quest_<id>_01..03`), authored by `MerchantQuestArcGenerator`. Both generators were executed in Unity batch on 19/10/2026 (7 merchants canonical, 21 arcs created). Play Mode QA remains, guides in `Documentation/QA/Narrativa/`.

---

## 12. Arcos de 3 misiones — autoría 19/10/2026

**Generador canónico:** `Assets/_Projet/Scripts/Core/Editor/MerchantQuestArcGenerator.cs`
**Menú:** `Tools > Villa del Chef > Generar Quests de Arcos de Comerciantes`
**Destino:** `Assets/_Projet/Resources/Quests/quest_<id>_01..03.asset` (idempotente; **ejecutado 19/10/2026: 21 creados / 0 actualizados**; 2.ª pasada 0/0).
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
- **Gating**: ~~`QuestManager` carga todos los quests como activos al arrancar; actitud/relación/orden de misión aún no bloquean nada (fase futura).~~ → **implementado 19/10/2026** (§13.1): las 21 misiones de arco ya no se auto-activan; se aceptan desde el puesto del comerciante, en orden `_01→_02→_03`, y el capítulo final exige la actitud preferida del comerciante.
- **UI**: ~~`QuestUI` lista todas las activas sin filtros~~ → `QuestUI` lista las misiones activas (laterales + arcos aceptados) con línea de comerciante/capítulo, y `VendorUI` muestra vínculo + tarjeta de misión (§13.2).

---

## 13. Fases 3-5 implementadas — 19/10/2026

**Alcance:** interacción de vendedor con aceptación de misiones, progresión de historia + UI de relación, pulido/QA. Sin cambios de arte, escenas ni partidas. Sin commits.

### 13.1 Fase 3 — Gating y aceptación de misiones de arco

- `QuestSO.requiresSpecificAttitude` (opt-in): solo el capítulo final `_03` de cada arco exige `requiredAttitude` = actitud preferida del comerciante (Elena/Sofía=Curioso, Bruno/Marina/Lucas=Pragmático, Tomás/Amelia=Acogedor). Las misiones `_01`/`_02` quedan libres.
- `SaveData.QuestSaveData.isAccepted`: nueva marca; **migración**: entradas guardadas con `isCompleted` o `currentProgress > 0` se consideran aceptadas (las partidas previas no pierden progreso).
- `QuestManager`: `CanAcceptArcQuest` (orden + actitud), `AcceptArcQuest`, `TryAcceptNextArcQuest`, `GetNextArcQuest`, `GetActiveArcQuest`, `IsArcQuestAccepted`, `IsQuestCompleted`, `GetMerchantRelationship`, `GetMerchantStoryChapter`, `AddMerchantRelationship` (saturado 0-10, dispara `GameEvents.OnMerchantRelationshipChanged`). `LoadQuests` ya no auto-activa los arcos.
- Interacción en el mundo: los puestos (`NPCController`/`VendorBuilding`/`MerchantStall` → `VendorUI`) — el jugador acepta la misión desde el mostrador de su comerciante.

### 13.2 Fase 4 — Progresión de historia y UI

- `CompleteQuest`: recálculo **idempotente** del capítulo (0-3) desde las misiones completadas (no depende del orden histórico de guardado); el cierre de arco otorga bono de relación +2 (una sola vez). Se corrigió además el chequeo de arco-completo (antes contaba solo misiones activas → falsos positivos con gating).
- `VendorUI`: saludo autoral por actitud + saludos por relación (3/5/8); línea de vínculo `❤ Relación x/10 · 📖 capítulo x/3`; **tarjeta de misión** en el catálogo con botón `Aceptar`, estado en curso (progreso) o requisito pendiente (orden/actitud). Resolución de `merchantID` desde `characterReference → npcID → vendorID`.
- `QuestUI`: fila de actitud (Pragmático/Curioso/Acogedor) bajo el título — el jugador cambia su voz narrativa en cualquier momento; tarjetas con `Comerciante · Relación +1 · Historia x/3`; el scroll se ajusta por código (sin editar escena) para alojar la fila.
- `DialogueManager.LateUpdate`: restaura la actitud guardada en `PlayerController` al arrancar (antes se perdía visualmente al cargar partida; una elección explícita del jugador manda).

### 13.3 Fase 5 — QA automatizado, localización y balance

- **Tests EditMode** (`Scripts/Core/Editor/MerchantNarrativeEditModeTests.cs`, 10 tests): integridad de los 7 CharacterSO + líneas de actitud; canonicalidad de los 21 quests; gating (orden + actitud); `LoadQuests` bloquea arcos sin partida; flujo completo de Elena (aceptar→completar ×3 → relación 5, capítulo 3, idempotencia); saturación 0-10; roundtrip JSON de `isAccepted`.
- **Ejecución headless** (`-runTests -testPlatform EditMode`): **10/10 APROBADOS**; suite EditMode completa **20/20** (sin regresiones).
- **Localización es-CL**: 21 líneas por comerciante×actitud en `CharacterDialogueModifiers` (autoradas en `MerchantCharacterSOGenerator`); se eliminaron los marcadores de depuración `[P]/[C]/[A]` de `PlayerController.GetAttitudeAffectedDialogue` (ahora selecciona la línea autoral; sin línea, conserva el texto base).
- **Balance auditado**: misiones por comerciante ~110/160-240/240-260 monedas, +1 relación por misión, +2 al cerrar el arco. Recompensas de receta ya existentes (desbloqueo temprano).

### 13.4 Decisiones y límites declarados

- **Relación 0-10**: las fuentes actuales suman 5 por comerciante (3 misiones + bono de arco). Los niveles 6-10 quedan reservados a contenido futuro (compras/eventos); los saludos de nivel 3 y 5 ya son alcanzables hoy.
- **Actitud del capítulo final**: el `_03` exige la actitud preferida; el selector de `QuestUI` permite cambiarla sin costo (diseño intencional: la voz se elige, no se bloquea).
- **Apariencia por historia**: no implementada (requiere arte nuevo; regla de oro sin solicitud).
- **QA Play Mode**: pendiente de root/NVIDIA — guía nueva `Documentation/QA/Narrativa/GUIA_QA_NARRATIVA_FASES345_20261019.md`.
- **Persistencia**: `isAccepted` se persiste en el guardado normal de quests; la migración conserva progreso previo. Partidas que ya tenían arcos completados conservan capítulo 3 (sin bono retroactivo).

---

## 14. Estado de integración — Auditoría VDC-INT-QA-001 (19/10/2026)

**Ejecutó:** OpenCode (integrador/QA Unity). **Estado:** ✅ **`ACEPTADA`** por dirección — `VDC-INT-QA-001 | CODEX DIRECCION/QA | REVISION` del 19/10 05:28:10Z (evidencia repetida: builds 0/0; EditMode **22/22** PASS, exit 0; sin regresiones dentro del alcance automatizado). Commit/push: NO realizado.

| Criterio | Resultado |
|---|---|
| Lote auditado `58d56227..73258301` | 73 archivos (22 M + 51 A + 0 D), 100 % clasificados con propietario/propósito |
| Compilación `dotnet build` runtime/editor | **0 errores / 0 advertencias** (exit 0, ambos) |
| Unity EditMode completa (6000.6.2f1, headless, este worktree) | **20/20 PASS** (0 failed, 0 skipped); incluye roundtrip JSON de `isAccepted` |
| Congelados ajenos / escenas / prefabs / arte en el lote | 0 intersecciones / 0 cambios |
| Pares `.asset`/`.meta` | `Resources/Quests` 32/32 (21/21 arcos); 202/202 C# con meta |
| Fallos bloqueantes | **Ninguno** |

- **Hallazgos C3** (ajenos al lote; propuestos a `VDC-CLEAN-001`): `02_Restaurant.unity.bak` trackeado en `Scenes/`; duplicación funcional `TestVicunaQA.cs`; `AmbientCharacterSystemTest.cs` (+143/−96) sin atribución reciente en bitácora.
- **Alerta (protocolo §7):** al cierre se detectaron cambios externos ajenos al lote, posteriores a la corrida 20/20 y sin reserva visible: `Scripts/Customers/CustomerController.cs` (271+/71−) y `Scripts/Core/Editor/CustomerOrderBubbleTests.cs` (+`.meta`), guardados 19/10 02:25:06 local. Dirección debe confirmar autor y exigir su verificación propia antes de integrarlos.
- **Evidencia:** `Assets/_Projet/Documentation/QA/Integracion/Agente1/20261019/` — `manifiesto_archivos.md`, `hallazgos.md` (H-01…H-05 + Anexo A), `resultado_editmode.md`, `editmode_full.xml`, `unity_editmode_full.log`, `compilacion_*.log` + verificaciones de estructura. Bitácora: entradas `VDC-INT-QA-001` RESERVA / ENTREGA_PARA_REVISION / NOTA_DE_CIERRE en `AI_SESSION_LOG.md`.
- **Límites:** Play Mode, 59 pruebas ambientales (→ `VDC-QA-AMBIENT-001`), Android y migración de save real: NOT_RUN.
- **Despacho vigente (`VDC-DIR-20261019-02`, Codex 05:29Z):** Agente 1 → `VDC-BUG-CUST-001-VISUAL` (QA visual del bocadillo de pedido: 3 Friends caminando/sentados, capturas 16:9 y 20:9, sin cambios de producto); Agente 2 → `VDC-WRK-QA-001` (diagnóstico del ayudante real). Compilación base reutilizable `VDC-COMP-20261019-01` (0/0 y 22/22). Un solo proceso Unity por clon. La QA Play Mode de narrativa (guía `GUIA_QA_NARRATIVA_FASES345_20261019.md`) sigue para root/NVIDIA.

---

*This vitacora is intended to be a living document. Update it as work progresses to keep all team members informed of the current state and next steps.*