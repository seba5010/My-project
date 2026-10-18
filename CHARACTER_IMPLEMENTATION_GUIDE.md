# Villa del Chef - Character History Implementation Guide

## Overview
This guide provides concrete steps for implementing the character histories and narratives documented in the project's design documents into the game's systems.

## 1. Current State Analysis

### What's Already Implemented
- **Character Asset System**: Fully functional with proper naming conventions (rnormal, rnchef, rbchef) and sprite sheet formats (4x16=64 frames)
- **Dynamic Character Roles**: Player/Helper/Customer exclusion system working
- **Merchant NPCs**: 7 official vendors with ScriptableObjects in Resources/NPC/
- **Quest System**: Basic QuestSO and QuestManager framework in place
- **Dialogue System**: Basic UI elements for character interactions

### Gaps Identified
1. **Narrative Content Integration**: The rich backstories from 10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md and 02_BIBLIA_NARRATIVA_Y_MISIONES.md are not yet connected to gameplay triggers
2. **Character-Specific Dialogue**: While attitudes (pragmatico, curioso, acogedor) are defined, specific dialogue lines for each character's history are missing
3. **Quest-to-History Mapping**: The 7 merchant story arcs need to be implemented as actual quest chains
4. **Reputation Integration**: Character history completion should affect merchant reputation
5. **Visual Storytelling**: Missing visual elements like memory fragments, notebook pages, or gallery displays

## 2. Implementation Roadmap

### Phase 1: Data Preparation (Immediate)
1. **Extract Quest Definitions**: Convert the JSON examples in 10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md into actual QuestSO assets
2. **Create Dialogue Database**: Implement a simple dialogue system (could be ScriptableObject-based) for character-specific lines
3. **Asset Preparation**: Create placeholder visual assets for story elements (notebook pages, memory fragments)

### Phase 2: System Integration (Short-term)
1. **Quest Trigger System**: Implement the triggers mentioned in the JSON examples:
   - vendor_catalog_open
   - successful_purchase  
   - paid_order
   - etc.
2. **Dialogue Display System**: Enhance existing UI to show character-specific dialogue based on:
   - Selected narrative attitude (pragmatico/curioso/acogedor)
   - Current quest state
   - Character role (player/helper/customer)
3. **Reward System Integration**: Connect quest completion to:
   - Reputation changes with specific merchants
   - Unlockable recipes/items
   - Visual rewards (notebook pages, gallery entries)

### Phase 3: Content Implementation (Medium-term)
1. **Implement 7 Merchant Arcs**: Create QuestSO assets for each of the 21 merchant missions (3 per merchant)
2. **Protagonist Attitude System**: Implement the three attitude options that affect dialogue without changing gameplay
3. **Helper Archetypes**: Implement the three helper archetypes (metodico, rapido, amable) as dialogue variants
4. **Story Progression Tracking**: Add storyChapter and related flags to SaveData

### Phase 4: Polish and Integration (Ongoing)
1. **Visual Storytelling**: Implement the "cuaderno sin portada" (notebook) UI to show collected story fragments
2. **Cross-Reference System**: Implement the relationship cruzada mentions between character arcs
3. **Localization System**: Prepare for Chilean Spanish dialogue with natural expressions
4. **Skip/Rewatch System**: Allow players to skip dialogues or rewatch story moments

## 3. Technical Implementation Details

### Quest System Enhancements
Extend QuestSO to include:
```csharp
public class QuestSO : ScriptableObject {
    public string storyId; // e.g., "Q_BRUNO_01"
    public string status; // PROPOSED_NOT_CANON, ACTIVE, COMPLETED
    public int chapterRequired;
    public string npcId; // References NPCSO
    public List<string> triggers; // vendor_catalog_open, etc.
    public List<string> prerequisites;
    public List<string> stateFlags;
    public string rewardTransactionId;
    public string failureFallback;
    public List<string> evidenceForQa;
    
    // New fields for narrative
    public List<DialogueEntry> dialogueEntries;
    public Sprite storyFragmentVisual; // For notebook display
    public AudioClip voiceLine; // Optional voice acting
}
```

### Dialogue System
Create a DialogueEntry ScriptableObject:
```csharp
[CreateAssetMenu(fileName = "NewDialogueEntry", menuName = "Villa del Chef/Dialogue Entry")]
public class DialogueEntry : ScriptableObject {
    public string characterId; // e.g., "bruno", "elena"
    public string questId; // Which quest this belongs to
    public string stateFlag; // When this dialogue should show (started, purchaseCounted, etc.)
    public Dictionary<NarrativeAttitude, string> attitudeVariants; // pragmatico, curioso, acogedor
    public bool isPlayerSpeaking; // Whether this is player dialogue or NPC
    public Sprite characterPortrait; // Optional portrait display
}
```

### Narrative Attitude System
```csharp
public enum NarrativeAttitude {
    Pragmatico,
    Curioso,
    Acogedor
}

public class NarrativeAttitudeManager : MonoBehaviour {
    public static NarrativeAttitude CurrentAttitude { get; private set; }
    
    public static void SetAttitude(NarrativeAttitude attitude) {
        CurrentAttitude = attitude;
        // Save to SaveData
    }
    
    public static string GetLocalizedLine(string baseKey, NarrativeAttitude attitude) {
        // Look up attitude-specific variant
        // Fallback to base if variant missing
    }
}
```

### SaveData Extensions
Add to SaveData.cs:
```csharp
public int storyChapter; // 0-12
public List<string> completedStoryFlags; // e.g., ["Q_BRUNO_01_completed"]
public Dictionary<string, int> merchantReputation; // npcId -> reputation level
public List<StoryFragment> collectedFragments; // For notebook system
public NarrativeAttitude playerAttitude;
```

## 4. Specific Implementation Tasks by Character

### For Each of the 19 Friends (as Player/Helper/Customer):
1. **Verify Asset Completeness**: Ensure all three outfit variants exist and are properly named
2. **Animation Validation**: Confirm 64-frame sprite sheets follow the canonical mapping
3. **Attitude Dialogue**: Create 3-5 generic dialogue lines per attitude for common situations
   - Order taking
   - Complaint handling  
   - Praise giving
   - etc.

### For the 7 Merchant NPCs:
1. **Quest Chain Implementation**: Create 3 QuestSO assets per merchant following their documented arcs
2. **Trigger Implementation**: Hook into existing systems:
   - MarketUI for vendor_catalog_open triggers
   - EconomyManager for purchase triggers
   - CookingStation for preparation triggers
   - CustomerController for service completion triggers
3. **Reward Definition**: Define appropriate rewards that match the narrative:
   - Elena: Seed packets, vegetable discounts
   - Bruno: Meat cuts, cooking tips
   - Tomás: Bread recipes, timing bonuses
   - Marina: Fish preparations, seafood techniques
   - Amelia: Event decorations, timing extensions
   - Lucas: Cheese varieties, repair discounts
   - Sofía: Spice blends, quality bonuses

### For Storytelling Elements:
1. **Notebook System**: Implement UI to show collected story fragments with:
   - Visual representation of the notebook
   - Clickable entries to rewatch story moments
   - Progress tracking (X/12 chapters)
2. **Memory Fragments**: Create collectible items that unlock when story quests complete
3. **Gallery System**: Implement the "galería de recuerdos" mentioned for recognized restaurants

## 5. Validation and QA

### Automated Checks
1. **Quest Completeness**: Verify all 21 merchant quests have:
   - Proper triggers defined
   - Appropriate rewards
   - Clear completion conditions
2. **Dialogue Coverage**: Ensure each quest has dialogue for:
   - Quest start
   - Each major milestone
   - Quest completion
   - Failure states (if applicable)
3. **Attitude Variants**: Check that key dialogue lines have all three attitude options

### Manual QA Focus Areas
1. **Natural Chilean Spanish**: Verify dialogue sounds authentic, not translated
2. **Non-Intrusive**: Ensure dialogues don't block core gameplay when unwanted
3. **Consistency**: Check that character personalities remain consistent across arcs
4. **Pacing**: Verify story delivery doesn't overwhelm early game

## 6. Dependencies and Blocking Issues

### Blocked On:
1. **Approval of Narrative Content**: The 10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md is marked "NO CANON, pendiente de aprobación"
2. **Asset Creation**: Visual assets for story elements (notebook, fragments, gallery)
3. **Voice Acting** (Optional): If voice lines are desired for key moments

### Can Proceed With:
1. **System Implementation**: Quest and dialogue systems can be built with placeholder content
2. **Technical Framework**: SaveData extensions, trigger systems, UI frameworks
3. **Placeholder Content**: Using existing systems to test integration

## 7. Recommended Next Steps

### Immediate (This Sprint)
1. **Meeting with Product Owner**: Review and get approval for 10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md as canon
2. **System Architecture Meeting**: Define exact QuestSO and DialogueEntry structures
3. **Prototype One Quest**: Implement Q_BRUNO_01 as a test case to validate the system

### Short-term (Next 2-4 Weeks)
1. **Implement Core Systems**: Quest triggers, dialogue display, attitude system
2. **Implement First Merchant Arc**: Complete Bruno's 3-quest chain as proof of concept
3. **Create Notebook UI Prototype**: Basic system for displaying story fragments

### Medium-term (1-2 Months)
1. **Implement All 7 Merchant Arcs**: 21 quests total
2. **Implement Protagonist Attitude System**: Full integration with dialogue
3. **Implement Helper Archetypes**: Dialogue variants for worker roles
4. **Integrate with Reputation and Progression Systems**

### Long-term (Ongoing)
1. **Polish and Localization**: Refine dialogue, add Chilean idioms, ensure authenticity
2. **Expand Storytelling**: Add more subtle narrative touches through environmental storytelling
3. **Community Feedback**: Implement system for player-chosen narrative directions

## 8. Success Metrics

### Quantitative
- % of narrative content implemented vs. designed
- Number of quests with full dialogue coverage
- Player completion rate of story chapters
- Reduction in hardcoded dialogue in favor of data-driven system

### Qualitative
- Player feedback on character connection and authenticity
- QA verification of natural Chilean Spanish delivery
- Reviewer confirmation that stories enhance rather than distract from gameplay
- Validation that narrative never blocks core systems

## 9. Appendix: Quick Reference

### Key Documents
- `10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md` - Main character histories and merchant arcs
- `02_BIBLIA_NARRATIVA_Y_MISIONES.md` - Narrative layer and mission structure  
- `CHARACTERS.md` - Asset conventions and character roles
- `AI_SESSION_LOG.md` - Ongoing technical work on character systems

### Key Systems to Modify/Extend
- `QuestSO.cs` / `QuestManager.cs` - Quest system
- `SaveData.cs` - Persistence
- `DialogueSystem.cs` (to be created) - Dialogue display
- `NarrativeAttitudeManager.cs` (to be created) - Attitude system
- `UI/QuestUI.cs` - Quest display
- `UI/DialogueUI.cs` (to be created) - Dialogue presentation
- `MarketUI.cs` - Vendor triggers
- `EconomyManager.cs` - Purchase triggers
- `CustomerController.cs` - Service triggers

### Key Characters to Implement
**Merchants (7)**:
- Elena (Verdulería)
- Bruno (Carnicería) 
- Tomás (Panadería)
- Marina (Pescadería)
- Amelia (Hotel & Spa)
- Lucas (Quesería)
- Sofía (Especias)

**Friends Pool (19)** - All can be Player/Helper/Customer with attitude-based dialogue
