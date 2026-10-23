using System;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core
{
    public static class GameEvents
    {
        // Economy & Progression
        public static event Action<int> OnCoinsChanged;
        public static void TriggerCoinsChanged(int currentCoins) => OnCoinsChanged?.Invoke(currentCoins);

        public static event Action<int, int> OnExperienceChanged;
        public static void TriggerExperienceChanged(int currentXP, int currentLevel) => OnExperienceChanged?.Invoke(currentXP, currentLevel);

        public static event Action<int> OnExperienceGained;
        public static void TriggerExperienceGained(int amount) => OnExperienceGained?.Invoke(amount);

        public static event Action<int> OnLevelUp;
        public static void TriggerLevelUp(int newLevel) => OnLevelUp?.Invoke(newLevel);

        public static event Action<int> OnReputationChanged;
        public static void TriggerReputationChanged(int reputation) => OnReputationChanged?.Invoke(reputation);

        // Inventory
        public static event Action<string, int> OnInventoryUpdated;
        public static void TriggerInventoryUpdated(string itemID, int count) => OnInventoryUpdated?.Invoke(itemID, count);

        // Cooking & Kitchen
        public static event Action<object, RecipeSO> OnCookingStarted;
        public static void TriggerCookingStarted(object station, RecipeSO recipe) => OnCookingStarted?.Invoke(station, recipe);

        public static event Action<object> OnDishReady;
        public static void TriggerDishReady(object dishInstance) => OnDishReady?.Invoke(dishInstance);

        public static event Action<object, object> OnDishDelivered;
        public static void TriggerDishDelivered(object dishInstance, object table) => OnDishDelivered?.Invoke(dishInstance, table);

        // Farming
        public static event Action<object, CropSO> OnCropPlanted;
        public static void TriggerCropPlanted(object plot, CropSO crop) => OnCropPlanted?.Invoke(plot, crop);

        public static event Action<object, CropSO, int> OnCropHarvested;
        public static void TriggerCropHarvested(object plot, CropSO crop, int amount) => OnCropHarvested?.Invoke(plot, crop, amount);

        // Crafting
        public static event Action<object, CraftingRecipeSO> OnCraftStarted;
        public static void TriggerCraftStarted(object station, CraftingRecipeSO recipe) => OnCraftStarted?.Invoke(station, recipe);

        public static event Action<object, CraftingRecipeSO> OnCraftCompleted;
        public static void TriggerCraftCompleted(object station, CraftingRecipeSO recipe) => OnCraftCompleted?.Invoke(station, recipe);

        public static event Action<object, CraftingRecipeSO, int> OnCraftCollected;
        public static void TriggerCraftCollected(object station, CraftingRecipeSO recipe, int amount) => OnCraftCollected?.Invoke(station, recipe, amount);

        // Customers
        public static event Action<object> OnCustomerArrived;
        public static void TriggerCustomerArrived(object customer) => OnCustomerArrived?.Invoke(customer);

        public static event Action<object> OnCustomerOrdered;
        public static void TriggerCustomerOrdered(object customer) => OnCustomerOrdered?.Invoke(customer);

        public static event Action<object, object, RecipeSO> OnOrderTaken;
        public static void TriggerOrderTaken(object customer, object table, RecipeSO recipe) => OnOrderTaken?.Invoke(customer, table, recipe);

        public static event Action<object, bool> OnCustomerServed;
        public static void TriggerCustomerServed(object customer, bool satisfied) => OnCustomerServed?.Invoke(customer, satisfied);

        public static event Action<object> OnCustomerLeft;
        public static void TriggerCustomerLeft(object customer) => OnCustomerLeft?.Invoke(customer);

        // Build Mode & Furniture
        public static event Action<bool> OnBuildModeToggled;
        public static void TriggerBuildModeToggled(bool isBuildMode) => OnBuildModeToggled?.Invoke(isBuildMode);

        public static event Action<FurnitureSO, Vector2Int> OnFurniturePlaced;
        public static void TriggerFurniturePlaced(FurnitureSO furniture, Vector2Int position) => OnFurniturePlaced?.Invoke(furniture, position);

        public static event Action<FurnitureSO> OnFurnitureSold;
        public static void TriggerFurnitureSold(FurnitureSO furniture) => OnFurnitureSold?.Invoke(furniture);

        // Quests
        public static event Action<QuestSO> OnQuestCompleted;
        public static void TriggerQuestCompleted(QuestSO quest) => OnQuestCompleted?.Invoke(quest);

        public static event Action<QuestType, string, int> OnQuestProgressMade;
        public static void TriggerQuestProgressMade(QuestType type, string targetID, int amount) => OnQuestProgressMade?.Invoke(type, targetID, amount);

        /// <summary>
        /// Se dispara cuando una misión alcanza su objetivo y queda lista para que el
        /// jugador reclame la recompensa desde el HUD o el teléfono. La recompensa
        /// todavía no ha sido acreditada en este punto.
        /// </summary>
        public static event Action<QuestSO> OnQuestReadyToClaim;
        public static void TriggerQuestReadyToClaim(QuestSO quest) => OnQuestReadyToClaim?.Invoke(quest);

        // Expansions
        public static event Action<ExpansionSO> OnExpansionUnlocked;
        public static void TriggerExpansionUnlocked(ExpansionSO expansion) => OnExpansionUnlocked?.Invoke(expansion);

        // Frenzy Mode (Idea 2)
        public static event Action<bool, float> OnFrenzyModeChanged; // (isActive, duration)
        public static void TriggerFrenzyModeChanged(bool isActive, float duration) => OnFrenzyModeChanged?.Invoke(isActive, duration);

        // Food Preservation & Hygiene System
        public static event Action<string, string, int> OnFoodWashed;
        public static void TriggerFoodWashed(string rawItemID, string washedItemID, int amount) => OnFoodWashed?.Invoke(rawItemID, washedItemID, amount);

        public static event Action<string, string, int> OnFoodFrozen;
        public static void TriggerFoodFrozen(string itemID, string frozenItemID, int amount) => OnFoodFrozen?.Invoke(itemID, frozenItemID, amount);

        public static event Action<string, string, int> OnFoodThawed;
        public static void TriggerFoodThawed(string frozenItemID, string thawedItemID, int amount) => OnFoodThawed?.Invoke(frozenItemID, thawedItemID, amount);

        public static event Action<string, int> OnFoodSpoiled;
        public static void TriggerFoodSpoiled(string itemID, int amount) => OnFoodSpoiled?.Invoke(itemID, amount);

        public static event Action OnColdStorageUpdated;
        public static void TriggerColdStorageUpdated() => OnColdStorageUpdated?.Invoke();

        // Microwave & Prepared Dish Reheating
        public static event Action<Save.StoredPreparedDishEntry> OnDishStoredInCold;
        public static void TriggerDishStoredInCold(Save.StoredPreparedDishEntry dish) => OnDishStoredInCold?.Invoke(dish);

        public static event Action<RecipeSO, bool> OnDishReheated;
        public static void TriggerDishReheated(RecipeSO recipe, bool fromFrozen) => OnDishReheated?.Invoke(recipe, fromFrozen);

        public static event Action<string, string> OnFoodDefrostedInMicrowave;
        public static void TriggerFoodDefrostedInMicrowave(string frozenID, string thawedID) => OnFoodDefrostedInMicrowave?.Invoke(frozenID, thawedID);

        // Recipe Mastery
        public static event Action<string, int> OnRecipeMasteryUpgraded; // (recipeID, newStars)
        public static void TriggerRecipeMasteryUpgraded(string recipeID, int newStars) => OnRecipeMasteryUpgraded?.Invoke(recipeID, newStars);

        // World Clock & Day-Night System
        public static event Action<int, int, string> OnClockTick; // (hour, minute, intervalName)
        public static void TriggerClockTick(int hour, int minute, string intervalName) => OnClockTick?.Invoke(hour, minute, intervalName);

        public static event Action<string> OnMealIntervalChanged; // (newIntervalName)
        public static void TriggerMealIntervalChanged(string newIntervalName) => OnMealIntervalChanged?.Invoke(newIntervalName);

        // Farming & Compost Fertilization
        public static event Action<object> OnCropFertilized; // (cropPlot)
        public static void TriggerCropFertilized(object cropPlot) => OnCropFertilized?.Invoke(cropPlot);

        // Character Story & Merchant Missions
        public static event Action<string, int> OnCharacterStoryProgressed; // (characterID, newChapter)
        public static void TriggerCharacterStoryProgressed(string characterID, int newChapter) => OnCharacterStoryProgressed?.Invoke(characterID, newChapter);

        public static event Action<string, string> OnMerchantMissionStarted; // (merchantID, missionID)
        public static void TriggerMerchantMissionStarted(string merchantID, string missionID) => OnMerchantMissionStarted?.Invoke(merchantID, missionID);

        public static event Action<string, string> OnMerchantMissionCompleted; // (merchantID, missionID)
        public static void TriggerMerchantMissionCompleted(string merchantID, string missionID) => OnMerchantMissionCompleted?.Invoke(merchantID, missionID);

        public static event Action<string, int> OnMerchantRelationshipChanged; // (merchantID, newLevel)
        public static void TriggerMerchantRelationshipChanged(string merchantID, int newLevel) => OnMerchantRelationshipChanged?.Invoke(merchantID, newLevel);

        // Merchant Mission Tracking (new)
        public static event Action<string, string, int> OnMerchantMissionProgress; // (merchantID, missionID, progressPercentage)
        public static void TriggerMerchantMissionProgress(string merchantID, string missionID, int progressPercentage) => OnMerchantMissionProgress?.Invoke(merchantID, missionID, progressPercentage);

        public static event Action<string, int> OnMerchantRelationshipModified; // (merchantID, newLevel) - alias for TriggerMerchantRelationshipChanged
        public static void TriggerMerchantRelationshipModified(string merchantID, int newLevel) => OnMerchantRelationshipModified?.Invoke(merchantID, newLevel);

        // Chapters & Campaign
        public static event Action<string, string> OnChapterUnlocked; // (chapterID, chapterName)
        public static void TriggerChapterUnlocked(string chapterID, string chapterName)
        {
            OnChapterUnlocked?.Invoke(chapterID, chapterName);
            ChapterEvents.TriggerChapterUnlocked(chapterID, chapterName);
        }

        public static event Action<RecipeSO> OnRecipeCooked; // receta cocinada
        public static void TriggerRecipeCooked(RecipeSO recipe)
        {
            OnRecipeCooked?.Invoke(recipe);
            ChapterEvents.TriggerRecipeCooked(recipe);
        }
    }
}
