# Villa del Chef - Merchant Mission Integration Plan

## Overview
This plan details how to integrate the 7 merchant NPCs' 21 missions into the existing QuestSO/QuestManager system, connecting to recipe rewards, reputation, and narrative progression.

## 1. QuestSO Extensions

### 1.1 Add RestaurantQuestType
Extend QuestSO to support restaurant-specific quest types:

```csharp
public enum QuestType
{
    // Existing types...
    CookDishes,
    HarvestCrops,
    ServeCustomers,
    EarnCoins,
    BuyFurniture,
    CollectIngredients,
    CraftItems,
    UnlockExpansion,
    MasterRecipe,
    ReachRecipeStars,
    ReachTotalMasteryStars,
    
    // NEW: Restaurant-specific types
    BuyFromVendor,
    CookSpecificRecipe,
    HelpSpecificCharacter,
    SatisfyCustomerPatience,
    CollectTips,
    TableManagement,
    CheckIngredientQuality,
    MasterRecipeRestaurant,
    ExpandRestaurantRestaurant,
    BuildRelationship,
    CharacterStoryProgress
}
```

### 1.2 Add Merchant-Related Fields
Add to QuestSO class:
```csharp
[Header("Merchant Information")]
public string merchantID; // Which merchant this quest belongs to
public int relationshipChange; // Reputation change with merchant
public NarrativeAttitude requiredAttitude; // Optional attitude requirement
public bool isPartOfArc; // Whether this is part of a 3-mission chain
public string parentArcID; // If part of arc, the arc identifier
```

### 1.3 Example Quest SO Structure for Merchant Missions
```yaml
questID: Q_Elena_01
title: La caja justa
description: Cosecha 6 frutillas dulces de la huerta para los postres de la villa.
questType: BuyFromVendor
targetID: vegetable_mixed
requiredAmount: 3
rewardCoins: 100
rewardXP: 30
rewardReputation: 2
storySpeakerName: Elena
merchantID: elena
relationshipChange: 2
isPartOfArc: true
parentArcID: elena_arc
unlockedRecipeReward: {fileID: rec_vegetable_stew}
```

## 2. QuestManager Enhancements

### 2.1 Track Merchant Mission Progress
Add to QuestManager.cs:

```csharp
// Track which merchant missions are part of completed arcs
public Dictionary<string, int> merchantMissionArcProgress; // arcID -> completed missions count

// Track merchant relationships
public Dictionary<string, int> merchantRelationships; // merchantId -> relationship level

// Track player attitude
public NarrativeAttitude playerAttitude;

// Story chapter tracking
public int currentStoryChapter;
```

### 2.2 Handle Merchant Mission Completion
Enhance CompleteQuest method:

```csharp
private void CompleteQuest(ActiveQuest q)
{
    q.isCompleted = true;
    q.currentProgress = q.questData.requiredAmount;

    // Standard rewards
    if (EconomyManager.Instance != null)
    {
        EconomyManager.Instance.AddCoins(q.questData.rewardCoins);
        EconomyManager.Instance.AddExperience(q.questData.rewardXP);
        
        if (q.questData.rewardReputation > 0)
        {
            EconomyManager.Instance.ModifyReputation(q.questData.rewardReputation);
        }
        
        // Apply merchant relationship change
        if (!string.IsNullOrEmpty(q.questData.merchantID))
        {
            int currentRelationship = 0;
            if (merchantRelationships.TryGetValue(q.questData.merchantID, out currentRelationship))
            {
                merchantRelationships[q.questData.merchantID] = Mathf.Clamp(currentRelationship + q.questData.rewardReputation, 0, 10);
            }
            else
            {
                merchantRelationships[q.questData.merchantID] = q.questData.rewardReputation;
            }
        }
    }

    // Recipe unlock
    if (q.questData.unlockedRecipeReward != null && RecipeManager.Instance != null)
    {
        RecipeManager.Instance.UnlockRecipe(q.questData.unlockedRecipeReward.recipeID);
    }

    // Furniture unlock
    if (q.questData.unlockedFurnitureReward != null)
    {
        // Furniture instantiation logic
    }

    // Arc progress tracking
    if (q.questData.isPartOfArc && !string.IsNullOrEmpty(q.questData.parentArcID))
    {
        if (!merchantMissionArcProgress.ContainsKey(q.questData.parentArcID))
        {
            merchantMissionArcProgress[q.questData.parentArcID] = 0;
        }
        merchantMissionArcProgress[q.questData.parentArcID]++;
        
        // Check if arc is complete (3 missions)
        if (merchantMissionArcProgress[q.questData.parentArcID] >= 3)
        {
            CompleteMerchantArc(q.questData.parentArcID);
        }
    }

    Debug.Log($"[QuestManager] ¡Misión completada: {q.questData.title}!");
    GameEvents.TriggerQuestCompleted(q.questData);
}
```

### 2.3 Complete Merchant Arc
```csharp
private void CompleteMerchantArc(string arcID)
{
    // Grant arc-specific rewards
    // Unlock special recipe or item
    // Advance story chapter
    // Trigger narrative event
    
    currentStoryChapter++;
    GameEvents.TriggerStoryChapterProgressed(currentStoryChapter);
    
    // Maybe unlock a special recipe or furniture item unique to this arc
    Debug.Log($"[QuestManager] ¡Arc de misión completado: {arcID}!");
    GameEvents.TriggerMerchantArcCompleted(arcID);
}
```

### 2.4 Handle Quest Progress for Merchant Types
Enhance HandleQuestProgress to recognize merchant-specific types:

```csharp
private void HandleQuestProgress(QuestType type, string targetID, int amount)
{
    foreach (var q in activeQuests)
    {
        if (q.isCompleted || q.questData == null) continue;

        // Check if quest type matches
        bool typeMatch = q.questData.questType == type;
        
        // For merchant quests, also check merchantID if set
        bool merchantMatch = true;
        if (!string.IsNullOrEmpty(q.questData.merchantID))
        {
            // Need to determine which merchant is involved in the current action
            // This would come from the trigger context
            merchantMatch = CheckMerchantInvolvement(q.questData.merchantID);
        }

        if (typeMatch && merchantMatch)
        {
            // Handle progress
            if (q.questData.questType == QuestType.ReachRecipeStars || q.questData.questType == QuestType.ReachTotalMasteryStars)
            {
                q.currentProgress = Mathf.Max(q.currentProgress, amount);
            }
            else
            {
                q.currentProgress += amount;
            }

            if (q.currentProgress >= q.questData.requiredAmount)
            {
                CompleteQuest(q);
            }
        }
    }
    SyncToSave();
}
```

## 3. Vendor Trigger Systems

### 3.1 Merchant Stand Interaction
When player interacts with a merchant stand (Elena, Bruno, etc.), check for available missions:

```csharp
// In VendorInteraction.cs or similar
public void OnMerchantInteract(string merchantID)
{
    // Check for available missions for this merchant
    List<QuestSO> availableQuests = GetAvailableMerchantQuests(merchantID);
    
    // Show available missions in UI
    QuestUI.Instance.ShowAvailableMerchantMissions(availableQuests, merchantID);
}

private List<QuestSO> GetAvailableMerchantQuests(string merchantID)
{
    List<QuestSO> available = new List<QuestSO>();
    
    foreach (var quest in allQuests)
    {
        if (quest.merchantID == merchantID && !IsQuestCompleted(quest.questID))
        {
            // Check prerequisites
            if (CanAcceptQuest(quest))
            {
                available.Add(quest);
            }
        }
    }
    
    return available;
}
```

### 3.2 Trigger Specific Mission Types

**BuyFromVendor missions**: Trigger when player purchases from merchant
```csharp
// In VendorPurchase.cs
public void OnPurchaseFromMerchant(string merchantID, List<IngredientSO> ingredients)
{
    // Check if any active quests need this purchase
    foreach (var quest in activeQuests)
    {
        if (quest.questData.merchantID == merchantID && 
            quest.questData.questType == QuestType.BuyFromVendor && 
            !quest.isCompleted)
        {
            // Progress the quest
            quest.currentProgress++;
            QuestUI.Instance.UpdateQuestProgress(quest);
            
            if (quest.currentProgress >= quest.questData.requiredAmount)
            {
                CompleteQuest(quest);
            }
        }
    }
}
```

**CookSpecificRecipe missions**: Trigger when player completes a recipe cooking
```csharp
// In CookingStation.cs
public void OnRecipeCooked(RecipeSO recipe, int cookingTime)
{
    // Check active quests
    foreach (var quest in activeQuests)
    {
        if (quest.questData.questType == QuestType.CookSpecificRecipe && 
            quest.questData.targetID == recipe.recipeID && 
            !quest.isCompleted)
        {
            quest.currentProgress++;
            QuestUI.Instance.UpdateQuestProgress(quest);
            
            if (quest.currentProgress >= quest.questData.requiredAmount)
            {
                CompleteQuest(quest);
            }
        }
    }
}
```

## 4. Recipe Integration

### 4.1 Recipe Unlock Mappings
Create mappings from merchant missions to recipe unlocks:

```csharp
// In RecipeUnlockManager.cs
public void InitializeMissionRecipeMappings()
{
    // Elena missions
    recipeUnlockMappings["Q_Elena_01"] = "rec_vegetable_stew";
    recipeUnlockMappings["Q_Elena_02"] = "rec_vegetable_preservation";
    recipeUnlockMappings["Q_Elena_03"] = "rec_once_menu";
    
    // Bruno missions
    recipeUnlockMappings["Q_Bruno_01"] = "rec_meat_stew";
    recipeUnlockMappings["Q_Bruno_02"] = "rec_meat_preservation";
    recipeUnlockMappings["Q_Bruno_03"] = "rec_rush_special";
    
    // ... more mappings
}
```

### 4.2 Connect to Quest Completion
Ensure QuestManager already handles this (it does via unlockedRecipeReward field), but we can enhance:

```csharp
// In QuestManager.CompleteQuest - already handles this
if (q.questData.unlockedRecipeReward != null && RecipeManager.Instance != null)
{
    RecipeManager.Instance.UnlockRecipe(q.questData.unlockedRecipeReward.recipeID);
}
```

### 4.3 Recipe Mastery Connection
Connect mission completion to recipe mastery:

```csharp
// After recipe unlock, grant initial mastery
public void OnRecipeUnlocked(string recipeID, int initialStars = 1)
{
    // Add to player's recipe mastery tracking
    RecipeMasteryManager.Instance.AddRecipeMastery(recipeID, initialStars);
    
    // Maybe grant a small XP bonus
    EconomyManager.Instance.AddExperience(10);
}
```

## 5. Relationship System

### 5.1 Merchant Relationship Tracking
Track relationships separately from general reputation:

```csharp
// In SaveData.cs add:
public Dictionary<string, int> merchantRelationships; // "elena", "bruno", etc. -> 0-10

// In QuestManager, update after completion
private void UpdateMerchantRelationship(string merchantID, int change)
{
    if (merchantRelationships.ContainsKey(merchantID))
    {
        merchantRelationships[merchantID] = Mathf.Clamp(merchantRelationships[merchantID] + change, 0, 10);
    }
    else
    {
        merchantRelationships[merchantID] = Mathf.Clamp(change, 0, 10);
    }
    
    // Update UI
    RelationshipUI.Instance.UpdateRelationship(merchantID, merchantRelationships[merchantID]);
    
    // Unlock new missions based on relationship level
    UnlockMissionsByRelationship(merchantID);
}
```

### 5.2 Relationship-Based Mission Unlocking
```csharp
private void UnlockMissionsByRelationship(string merchantID)
{
    int currentLevel = merchantRelationships[merchantID];
    
    // Example unlock conditions
    if (currentLevel >= 3 && !hasUnlockedQ_Elena_03)
    {
        // Unlock third mission in arc
        QuestUI.Instance.AcceptQuest("Q_Elena_03");
    }
    
    if (currentLevel >= 5)
    {
        // Unlock special arc rewards
        // Maybe special recipe or furniture
    }
}
```

## 6. Protagonist Attitude Integration

### 6.1 Attitude Selection
Allow player to choose attitude at game start or via notebook:

```csharp
// In GameStartup.cs or similar
public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico; // Default

// In UI for attitude selection
public void SetAttitude(NarrativeAttitude newAttitude)
{
    playerAttitude = newAttitude;
    GameEvents.TriggerPlayerAttitudeChanged(newAttitude);
    
    // Save preference
    SaveManager.Instance.CurrentSave.playerAttitude = newAttitude;
    SaveManager.Instance.SaveGame();
}
```

### 6.2 Attitude Effects on Dialogue
Modify dialogue based on current attitude:

```csharp
// In DialogueManager.cs
public string GetDialogue(string baseDialogue, NarrativeAttitude attitude)
{
    switch (attitude)
    {
        case NarrativeAttitude.Pragmatico:
            // Return pragmatic variant
            return GetPragmaticVariant(baseDialogue);
        case NarrativeAttitude.Curioso:
            // Return curious variant
            return GetCuriousVariant(baseDialogue);
        case NarrativeAttitude.Acogedor:
            // Return acogedor variant
            return GetAcogedorVariant(baseDialogue);
        default:
            return baseDialogue;
    }
}
```

### 6.3 Attitude Effects on Mission Availability
Some missions only available with specific attitudes:

```csharp
private bool CanAcceptQuest(QuestSO quest)
{
    // If quest requires specific attitude
    if (!string.IsNullOrEmpty(quest.requiredAttitude.ToString()))
    {
        return playerAttitude == quest.requiredAttitude;
    }
    
    // Regular acceptance check
    return true;
}
```

## 7. Save Data Integration

### 7.1 Extend SaveData.cs
Add to SaveData class:

```csharp
// Merchant missions completed
public List<string> completedMerchantMissions = new List<string>();

// Merchant relationships
public Dictionary<string, int> merchantRelationships = new Dictionary<string, int>();

// Player attitude
public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico;

// Story chapter
public int storyChapter = 0;

// Quest-specific save data (already exists)
public List<QuestSaveData> quests = new List<QuestSaveData>();
```

### 7.2 Load/Save Handling
Ensure QuestManager.LoadQuests properly loads the new data:

```csharp
// In QuestManager.LoadQuests - enhance to load new fields
private void LoadQuests()
{
    activeQuests.Clear();
    
    // Check save
    Dictionary<string, QuestSaveData> savedDict = new Dictionary<string, QuestSaveData>();
    if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
    {
        foreach (var q in SaveManager.Instance.CurrentSave.quests)
        {
            savedDict[q.questID] = q;
        }
        
        // Load merchant relationships
        merchantRelationships = SaveManager.Instance.CurrentSave.merchantRelationships;
        playerAttitude = SaveManager.Instance.CurrentSave.playerAttitude;
        storyChapter = SaveManager.Instance.CurrentSave.storyChapter;
    }
    
    // ... rest of existing load logic
}
```

## 8. UI Integration

### 8.1 Quest UI Enhancements
Update QuestUI.cs to display merchant mission information:

```csharp
// In QuestUI.cs - Show merchant-specific info
public void ShowMerchantMissionInfo(QuestSO quest)
{
    // Show merchant portrait
    // Show relationship meter
    // Show if part of arc
    // Show attitude requirements if any
}
```

### 8.2 Relationship UI
Create or update RelationshipUI.cs:

```csharp
// Show merchant relationship levels
// Unlock indicators for new missions
// Dialogue hints based on relationship level
```

### 8.3 Story Progress UI
Update to show current story chapter and progress:

```csharp
// In MainMenuUI or similar
public void ShowStoryProgress()
{
    // "Chapter " + currentStoryChapter + " of 12"
    // Progress bar for completed missions
}
```

## 9. Testing & QA

### 9.1 Test All 21 Missions
- Verify each mission triggers correctly
- Check rewards are granted properly
- Test arc completion (3 missions → special reward)
- Verify relationship changes persist

### 9.2 Test Attitude Variations
- Test with all 3 attitudes
- Verify dialogue variations
- Check mission availability differences

### 9.3 Test Save/Load
- Complete missions, save, reload
- Verify all progress persists
- Check relationships and attitude persist

### 9.4 Balance Testing
- Ensure reward pacing is appropriate
- Verify recipe unlocks don't break progression
- Check relationship growth feels meaningful but not grindy

## 10. Implementation Priority

### Phase 1: Core Infrastructure (Weeks 1-2)
1. Extend QuestSO with merchant fields
2. Enhance QuestManager with merchant tracking
3. Set up save data fields
4. Basic vendor trigger systems

### Phase 2: Mission Implementation (Weeks 3-6)
1. Create all 21 QuestSO assets for merchant missions
2. Implement vendor interaction systems
3. Connect recipe unlocks
4. Build relationship tracking

### Phase 3: Narrative Integration (Weeks 7-8)
1. Implement attitude system
2. Create dialogue variations
3. Story chapter progression
4. UI enhancements

### Phase 4: Polish & Balance (Weeks 9-10)
1. QA all missions
2. Balance rewards and pacing
3. Localization for Chilean Spanish
4. Final integration testing