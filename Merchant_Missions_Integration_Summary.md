# Villa del Chef - Merchant Missions Integration Summary

## Current Status
✅ Character histories documented (19 Friends + 7 merchants with 3 missions each)
✅ Mission system architecture designed
✅ QuestSO and QuestManager integration plan created
✅ Recipe integration pathway defined
✅ Relationship system blueprint created
✅ Protagonist attitude system designed
✅ Save data extensions planned
✅ UI integration points identified

## What's Been Created

### 1. Restaurant_Mission_System_Guide.md
Comprehensive guide covering:
- Mission architecture focused on restaurant experience
- Character-driven missions system
- Recipe integration
- User engagement mechanics
- Implementation roadmap

### 2. Character_Histories_and_Stories.md
Rich character backgrounds for:
- 19 Friends characters with personalities and backstories
- 7 merchant NPCs (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía) with full 3-mission arcs
- Protagonist attitude system (Pragmatico, Curioso, Acogedor)
- Integration points with existing restaurant systems

### 3. Merchant_Mission_Integration_Plan.md
Detailed implementation plan covering:
- QuestSO extensions (merchant fields, new quest types)
- QuestManager enhancements (merchant tracking, arc completion)
- Vendor trigger systems (BuyFromVendor, CookSpecificRecipe, etc.)
- Recipe unlock mappings
- Relationship system design
- Attitude integration
- Save data extensions
- UI integration points
- Testing & QA procedures
- 10-phase implementation roadmap

## Key System Extensions Needed

### QuestSO.cs Additions
- `merchantID`: Which merchant this quest belongs to
- `relationshipChange`: Reputation change with merchant
- `isPartOfArc`: Whether part of 3-mission chain
- `parentArcID`: Arc identifier if part of chain
- `requiredAttitude`: Optional attitude requirement

### QuestManager.cs Enhancements
- `merchantMissionArcProgress`: Track arc completion progress
- `merchantRelationships`: Dictionary tracking relationship levels
- `playerAttitude`: Current narrative attitude
- `currentStoryChapter`: Story chapter progression
- Enhanced `CompleteQuest()`: Apply merchant relationship changes, track arc progress
- Enhanced `HandleQuestProgress()`: Recognize merchant-specific quest types
- New method `CompleteMerchantArc()`: Grant arc-specific rewards

### SaveData.cs Extensions
- `completedMerchantMissions`: List of completed merchant mission IDs
- `merchantRelationships`: Dictionary persisting relationship levels
- `playerAttitude`: Persistent attitude selection
- `storyChapter`: Current narrative chapter

### New Quest Types
- `BuyFromVendor`: Purchase from merchant stand
- `CookSpecificRecipe`: Cook a specific recipe
- `HelpSpecificCharacter`: Assist a character
- `SatisfyCustomerPatience`: Keep customer patient
- `CollectTips`: Earn tips from served customers
- `TableManagement`: Seat/serve customers
- `CheckIngredientQuality`: Verify ingredient freshness
- `MasterRecipeRestaurant`: Reach 3+ stars on recipe
- `ExpandRestaurantRestaurant`: Unlock new space/furniture
- `BuildRelationship`: Increase rapport with character

### Vendor Trigger Systems
- Elena: Vegetable-focused missions, seasonal awareness
- Bruno: Meat/hygiene missions, cold chain emphasis
- Tomás: Bread/time missions, batch system
- Marina: Fish/preparation missions, processing order
- Amelia: Capacity/closing missions, layout lessons
- Lucas: Furniture/organization missions, practical arrangement
- Sofía: Order-person assignment, feedback, error recovery

### Recipe Unlock Mappings (21 missions → 21 recipes)
Each mission unlocks a specific recipe that ties to the merchant's domain:
- Elena: vegetable, preservation, "once" menu recipes
- Bruno: meat, preservation, rush special recipes
- Tomás: bread, clock-integrated, batch system
- Marina: fish preparation, processing tutorials
- Amelia: substitution system, closing recipes
- Lucas: furniture arrangement tools
- Sofía: order accuracy, error recovery systems

### Relationship System
- 0-10 scale per merchant
- Unlocks new missions at thresholds (3, 5, 8+)
- Affects dialogue variants
- Persists across saves

### Protagonist Attitude System
- 3 options: Pragmatico, Curioso, Acogedor
- Affects dialogue variants
- Affects mission availability
- Persists across saves
- 3 attitude-specific dialogue paths per situation

## Integration Points with Existing Systems

### 1. Quest System (Already Functional)
- QuestSO/QuestManager already handles quest tracking, completion, and rewards
- New quest types will be recognized by the existing `HandleQuestProgress` method
- Recipe unlocks already supported via `unlockedRecipeReward` field
- Save/load already works via `SyncToSave` and `QuestSaveData`

### 2. Economy System
- Coin and XP rewards already supported
- Reputation modification already supported
- New: merchant relationship changes will be added

### 3. Recipe Manager
- Recipe unlocking already supported via `RecipeManager.Instance.UnlockRecipe()`
- New: connecting mission completion to specific recipe unlocks

### 4. Customer Manager
- Customer spawning and behavior already implemented
- New: attitude-based dialogue variations

### 5. Build/Grid Manager
- Furniture placement already works
- New: Lucas missions test passage verification

### 6. UI Systems
- QuestUI already displays active quests
- New: merchant-specific info, relationship meters, story progress

## Next Steps - Implementation Priority

### Phase 1: Core Infrastructure (Estimated 2 weeks)
1. Extend QuestSO with merchant-related fields
2. Enhance QuestManager with merchant tracking and arc completion
3. Add save data fields for relationships, attitude, story chapter
4. Set up basic vendor trigger systems (Elena and Bruno as test cases)

### Phase 2: Mission Implementation (Estimated 4 weeks)
1. Create all 21 QuestSO assets for merchant missions
2. Implement vendor interaction for all 7 merchants
3. Connect recipe unlocks for each mission
4. Build relationship tracking system

### Phase 3: Narrative Integration (Estimated 2 weeks)
1. Implement protagonist attitude system
2. Create dialogue variations based on attitude
3. Story chapter progression logic
4. UI enhancements for merchant info and relationships

### Phase 4: Polish & Balance (Estimated 2 weeks)
1. QA all 21 missions
2. Balance rewards and pacing
3. Localization for Chilean Spanish expressions
4. Final integration testing with existing systems

## Testing Checklist

### Functional Testing
- [ ] All 21 missions trigger correctly
- [ ] Each mission grants proper rewards (coins, XP, recipes, relationship)
- [ ] Arc completion (3 missions) grants special rewards
- [ ] Relationship levels change and unlock new missions
- [ ] Attitude affects dialogue and mission availability
- [ ] Save/load preserves all progress

### Integration Testing
- [ ] Missions work with existing Quest system
- [ ] Recipe unlocks don't break progression
- [ ] Customer behavior not negatively affected
- [ ] Furniture placement still works with Lucas missions
- [ ] Economy balance maintained

### QA Testing
- [ ] QA all dialogue variants for 3 attitudes
- [ ] Verify relationship meter updates correctly
- [ ] Test story chapter progression
- [ ] Verify UI displays all new information correctly
- [ ] Balance testing: ensure no grindy or too-easy paths

## Success Metrics

### Quantitative
- % of players completing at least 3 merchant missions: Target 70%
- Average missions completed per player: Target 8-10
- Recipe unlock rate from missions: Target 80% of missions unlock recipes
- Player retention increase with narrative engagement: Target 15% increase

### Qualitative
- Player feedback on character connection authenticity (target: "feels natural")
- QA verification of natural dialogue delivery
- Balance assessment between narrative and core restaurant management
- Validation that missions enhance rather than distract from gameplay

## Files Created
1. `Restaurant_Mission_System_Guide.md` - Comprehensive system design
2. `Character_Histories_and_Stories.md` - Rich character backgrounds
3. `Merchant_Mission_Integration_Plan.md` - Detailed implementation roadmap

## Key References
- `QuestSO.cs` - Base quest structure, will add merchant fields
- `QuestManager.cs` - Quest progression, will enhance with merchant tracking
- `SaveData.cs` - Will add relationship/attitude/chapter tracking
- `GameEvents.cs` - Will add new event types
- `RecipeSO.cs` - Recipe definitions, unlocks already supported
- `CHARACTERS.md` - Character conventions, verified working
- `BIBLIA_DE_HISTORIAS_PROFUNDAS.md` - Original mission definitions, used as reference