# Villa del Chef - Character Narrative Integration

## Overview
This document integrates the character histories and stories into the actual game systems, extending the existing CharacterSO framework to support merchant NPCs, protagonist attitudes, and narrative progression.

## 1. CharacterSO Extensions

### 1.1 Add Narrative Fields
Extend CharacterSO to support narrative features:

```csharp
[Header("Narrative & Story")]
[Tooltip("Whether this character has an active story arc")]
public bool hasStoryArc = false;

[Tooltip("Current story chapter for this character (0 = no arc active)")]
public int currentStoryChapter = 0;

[Tooltip("Attitude preference for this character (if any)")]
public NarrativeAttitude preferredAttitude = NarrativeAttitude.Pragmatico;

[Tooltip("Relationship level with this character (0-10)")]
public int relationshipLevel = 0;

[Tooltip("Whether this character is a merchant NPC")]
public bool isMerchant = false;

[Tooltip("Merchant type if this is a merchant NPC")]
public MerchantType merchantType; // Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía

[Header("Story Progress")]
[Tooltip("Specific quest IDs related to this character's story")]
public List<string> relatedQuests = new List<string>();

[Tooltip("Dialogue modifiers specific to this character")]
public CharacterDialogueModifiers dialogueModifiers;
```

### 1.2 Add MerchantType Enum
```csharp
public enum MerchantType
{
    None,
    Elena,      // Verdulería
    Bruno,      // Carnicería
    Tomas,      // Panadería
    Marina,     // Pescadería
    Amelia,     // Hotel Terral & Spa
    Lucas,      // Quesería
    Sofia       // Especias y Condimentos
}
```

### 1.3 Add CharacterDialogueModifiers
```csharp
[Serializable]
public class CharacterDialogueModifiers
{
    [Tooltip("How pragmatico the character's dialogue is (0-1)")]
    [Range(0f, 1f)] public float pragmaticoWeight = 0.5f;
    
    [Tooltip("How curious the character's dialogue is (0-1)")]
    [Range(0f, 1f)] public float curiosoWeight = 0.5f;
    
    [Tooltip("How acogedor the character's dialogue is (0-1)")]
    [Range(0f, 1f)] public float acogedorWeight = 0.5f;
    
    [Tooltip("Whether the character remembers completed missions with the player")]
    public bool remembersCompletedMissions = true;
    
    [Tooltip("Custom greeting based on relationship level")]
    public string greetingAtLevel3 = "";
    
    [Tooltip("Custom greeting based on relationship level")]
    public string greetingAtLevel5 = "";
    
    [Tooltip("Custom farewell based on relationship level")]
    public string farewellAtLevel8 = "";
}
```

## 2. Merchant NPC Integration

### 2.1 Create Merchant CharacterSO Assets
Following the existing CharacterSO pattern, create assets for each merchant:

**Elena (Verdulería)**:
- characterID: "elena"
- displayName: "Elena"
- selectableAsPlayer: false
- selectableAsHelper: false
- canAppearAsCustomer: true
- isMerchant: true
- merchantType: MerchantType.Elena
- hasStoryArc: true
- currentStoryChapter: 0 (starts at beginning)
- preferredAttitude: NarrativeAttitude.Pragmatico (default, changes as story progresses)
- relationshipLevel: 0
- normalPreview: elena_rnormal sprite
- blackChefPreview: elena_rnchef sprite
- whiteChefPreview: elena_rbchef sprite
- normalMovementSprites: 64-frame spritesheet (movements_rnormal)
- blackChefAnimator: animator controller (movimientos_rnchef)
- whiteChefAnimator: animator controller (movimientos_rbchef)
- relatedQuests: ["Q_Elena_01", "Q_Elena_02", "Q_Elena_03"]
- dialogueModifiers: appropriate weights

**Bruno (Carnicería)**:
- Same structure with merchantType: MerchantType.Bruno
- relatedQuests: ["Q_Bruno_01", "Q_Bruno_02", "Q_Bruno_03"]

**Tomás (Panadería)**:
- Same structure with merchantType: MerchantType.Tomas
- relatedQuests: ["Q_Tomas_01", "Q_Tomas_02", "Q_Tomas_03"]

**Marina (Pescadería)**:
- Same structure with merchantType: MerchantType.Marina
- relatedQuests: ["Q_Marina_01", "Q_Marina_02", "Q_Marina_03"]

**Amelia (Hotel Terral & Spa)**:
- Same structure with merchantType: MerchantType.Amelia
- relatedQuests: ["Q_Amelia_01", "Q_Amelia_02", "Q_Amelia_03"]

**Lucas (Quesería)**:
- Same structure with merchantType: MerchantType.Lucas
- relatedQuests: ["Q_Lucas_01", "Q_Lucas_02", "Q_Lucas_03"]

**Sofía (Especias)**:
- Same structure with merchantType: MerchantType.Sofia
- relatedQuests: ["Q_Sofia_01", "Q_Sofia_02", "Q_Sofia_03"]

## 3. Player Attitude System Integration

### 3.1 PlayerController Extensions
Extend PlayerController to track and use the protagonist attitude:

```csharp
// Add to PlayerController.cs
[Header("Narrative Attitude")]
[Tooltip("The player's current narrative attitude affecting all dialogue")]
public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico; // Default

// Add method to get attitude-affected dialogue
public string GetAttitudeAffectedDialogue(string baseDialogue)
{
    switch (playerAttitude)
    {
        case NarrativeAttitude.Pragmatico:
            return ApplyPragmaticoFilter(baseDialogue);
        case NarrativeAttitude.Curioso:
            return ApplyCuriosoFilter(baseDialogue);
        case NarrativeAttitude.Acogedor:
            return ApplyAcogedorFilter(baseDialogue);
        default:
            return baseDialogue;
    }
}

// Add method to modify dialogue based on character's dialogue modifiers
public string GetCharacterDialogue(CharacterSO character, string baseDialogue)
{
    if (character == null || character.dialogueModifiers == null)
        return baseDialogue;
    
    // Apply character-specific modifiers based on player attitude
    float p = character.dialogueModifiers.pragmaticoWeight;
    float c = character.dialogueModifiers.curiosoWeight;
    float a = character.dialogueModifiers.acogedorWeight;
    
    // Blend based on weights
    float total = p + c + a;
    if (total <= 0) total = 1f;
    
    p /= total;
    c /= total;
    a /= total;
    
    // Apply base dialogue with character flavor
    string result = baseDialogue;
    
    // Add character-specific prefixes/suffixes
    if (character.isMerchant && character.relationshipLevel >= 3)
    {
        result = character.dialogueModifiers.greetingAtLevel3 + " " + result;
    }
    else if (character.isMerchant && character.relationshipLevel >= 5)
    {
        result = character.dialogueModifiers.greetingAtLevel5 + " " + result;
    }
    
    return result;
}
```

### 3.2 DialogueManager Integration
Integrate attitude system with existing dialogue:

```csharp
// In DialogueManager.cs or similar
public string GetDialogueForCharacter(CharacterSO character, string baseDialogue)
{
    // Start with base dialogue
    string dialogue = baseDialogue;
    
    // Apply player attitude modifications
    if (PlayerController.Instance != null)
    {
        dialogue = PlayerController.Instance.GetAttitudeAffectedDialogue(dialogue);
    }
    
    // Apply character-specific modifiers
    dialogue = PlayerController.Instance.GetCharacterDialogue(character, dialogue);
    
    // Apply relationship-based modifications
    if (character.relationshipLevel > 0)
    {
        // Add relationship-based flavor
        dialogue = ApplyRelationshipFlavor(dialogue, character.relationshipLevel);
    }
    
    return dialogue;
}
```

## 4. Mission-Character Integration

### 4.1 Quest Trigger Character Updates
When a merchant mission completes, update the character's story state:

```csharp
// In QuestManager.cs - after completing a merchant mission
private void UpdateMerchantCharacterStory(string merchantID, int missionIndex)
{
    // Find the CharacterSO for this merchant
    CharacterSO merchantChar = FindCharacterSOByMerchantID(merchantID);
    if (merchantChar == null) return;
    
    // Update story chapter
    merchantChar.currentStoryChapter = missionIndex; // 1, 2, or 3
    merchantChar.relationshipLevel++; // Increase relationship
    
    // Update attitude based on mission completion
    // ... logic based on mission type and attitude
    
    // Update related quests status
    foreach (var questID in merchantChar.relatedQuests)
    {
        // Mark quest as completed in the character's record
    }
    
    // Trigger story progression event
    GameEvents.TriggerCharacterStoryProgressed(merchantChar.characterID, missionIndex);
}
```

### 4.2 Character Appearance Updates
Update character appearance based on story progression:

```csharp
// In CharacterAppearanceController.cs or related system
public void UpdateCharacterStoryState(CharacterSO character, int storyChapter)
{
    if (!character.isMerchant) return;
    
    // Update visual elements based on story chapter
    switch (storyChapter)
    {
        case 0: // Beginning
            // Default appearance, no special markers
            break;
        case 1: // Mid-point
            // Add subtle visual indicator (e.g., small badge, changed accessory)
            break;
        case 2: // Almost complete
            // More noticeable indicator
            break;
        case 3: // Complete
            // Full story completion marker (special hat, badge, etc.)
            break;
    }
    
    // Update relationship meter UI if visible
    RelationshipUI.Instance?.UpdateRelationship(character.characterID, character.relationshipLevel);
}
```

## 5. Story Progression System

### 5.1 Story Chapter Management
```csharp
// In GameEvents.cs or dedicated StoryManager
public delegate void OnCharacterStoryProgressed(string characterID, int newChapter);
public static event OnCharacterStoryProgressed OnCharacterStoryProgressedEvent;

public static void TriggerCharacterStoryProgressed(string characterID, int newChapter)
{
    OnCharacterStoryProgressedEvent?.Invoke(characterID, newChapter);
}
```

### 5.2 Story Chapter UI
Update UI to show story progress:

```csharp
// In MainMenuUI.cs or similar
public void ShowCharacterStoryProgress(string characterID)
{
    CharacterSO character = CharacterDatabase.Instance.GetCharacter(characterID);
    if (character == null) return;
    
    int chapter = character.currentStoryChapter;
    string status = chapter switch
    {
        0 => "Sin historia activa",
        1 => "Parte 1 en progreso",
        2 => "Parte 2 en progreso",
        3 => "Historia completada",
        _ => "Desconocido"
    };
    
    // Display in UI
    StoryProgressText.text = $" {character.displayName}: {status}";
}
```

## 6. Complete Implementation Example: Elena

### 6.1 Elena CharacterSO Setup
```csharp
// Asset: Assets/_Projet/ScriptableObjects/Characters/elena.asset
// Fields populated:
// characterID: "elena"
// displayName: "Elena"
// isMerchant: true
// merchantType: MerchantType.Elena
// hasStoryArc: true
// relatedQuests: ["Q_Elena_01", "Q_Elena_02", "Q_Elena_03"]
// normalPreview: (sprite) elena_rnormal
// blackChefPreview: (sprite) elena_rnchef
// whiteChefPreview: (sprite) elena_rbchef
// normalMovementSprites: (64 sprites) movements_rnormal
// blackChefAnimator: (animator) movimientos_rnchef
// whiteChefAnimator: (animator) movimientos_rbchef
// dialogueModifiers: { pragmaticoWeight: 0.6f, curiosoWeight: 0.2f, acogedorWeight: 0.2f }
// greetingAtLevel3: "¡Hola! Veo que has traído verduras frescas"
// greetingAtLevel5: "¡Elena! Siempre es un placer verte. ¿Cómo van tus recetas?"
// farewellAtLevel8: "Hasta la próxima, que tus platos siempre sean exitosos"
```

### 6.2 Elena Interaction Flow
```
Player approaches Elena's stand → 
Dialogue shows with attitude modification →
Available missions based on relationship level →
Player completes mission → 
Relationship level increases →
Story chapter advances →
New missions unlock →
Dialogue changes based on new relationship level →
...
```

## 7. Testing & QA

### 7.1 Test All Merchant Characters
- [ ] Each merchant CharacterSO loads correctly
- [ ] Related quests display properly in QuestUI
- [ ] Relationship levels change after mission completion
- [ ] Story chapters progress correctly (0 → 1 → 2 → 3)
- [ ] Attitude modifications affect dialogue correctly
- [ ] Character appearance updates based on story state
- [ ] Dialogue modifiers work with all 3 player attitudes

### 7.2 Integration Testing
- [ ] Missions trigger correct character responses
- [ ] Save/load preserves character story state
- [ ] Relationship levels persist across saves
- [ ] Story chapters persist across saves
- [ ] Attitude changes affect all subsequent dialogue

### 7.3 QA Checklist
- Verify Elena's vegetable-focused dialogue varies by attitude
- Verify Bruno's meat/hygiene dialogue varies by attitude
- Verify all 7 merchants have unique dialogue flavors
- Test relationship progression from 0 to 10
- Test story chapter progression from 0 to 3
- Test attitude switching and its effects
- Test that non-merchant characters are unaffected

## 8. Files to Create/Modify

### Create:
1. `Assets/_Projet/ScriptableObjects/Characters/elena.asset` - Elena CharacterSO
2. `Assets/_Projet/ScriptableObjects/Characters/bruno.asset` - Bruno CharacterSO
3. `Assets/_Projet/ScriptableObjects/Characters/tomas.asset` - Tomás CharacterSO
4. `Assets/_Projet/ScriptableObjects/Characters/marina.asset` - Marina CharacterSO
5. `Assets/_Projet/ScriptableObjects/Characters/amelia.asset` - Amelia CharacterSO
6. `Assets/_Projet/ScriptableObjects/Characters/lucas.asset` - Lucas CharacterSO
7. `Assets/_Projet/ScriptableObjects/Characters/sofia.asset` - Sofía CharacterSO
8. `Assets/_Projet/ScriptableObjects/CharacterDialogueModifiers.cs` - Modifiers class (if not exists)
9. Update `PlayerController.cs` - Add attitude tracking and dialogue methods
10. Update `CharacterAppearanceController.cs` - Add story state update method
11. Update `DialogueManager.cs` - Integrate character dialogue modifications

### Modify:
1. `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs` - Add narrative fields
2. `Assets/_Projet/Scripts/Managers/QuestManager.cs` - Add merchant character story updates
3. `Assets/_Projet/Scripts/Core/GameEvents.cs` - Add story progression events
4. `Assets/_Projet/Scripts/Managers/RelationshipUI.cs` - (if exists) Add relationship display
5. Any UI that displays character information

## 9. Success Metrics

### Functional
- All 7 merchants have working CharacterSO assets
- Relationship levels change correctly after mission completion
- Story chapters progress 0→1→2→3 with each mission completion
- Player attitude affects all merchant dialogue
- Character appearance updates reflect story state
- Save/load preserves all character narrative state

### Qualitative
- Merchant dialogue feels unique and consistent per character
- Relationship progression feels meaningful (not just grindy)
- Story chapters have clear narrative progression
- Player attitude choices have visible effects without being confusing
- Overall integration feels natural within the existing restaurant management loop

## 10. Priority Implementation Order

1. **Week 1**: Extend CharacterSO with narrative fields, create 7 merchant CharacterSO assets
2. **Week 2**: Update PlayerController with attitude tracking, update DialogueManager with character modifications
3. **Week 3**: Update QuestManager with merchant character story updates, create story progression events
4. **Week 4**: QA all merchant characters, test attitude effects, test relationship/progression systems
5. **Week 5**: Polish, balance, localization of dialogue variations