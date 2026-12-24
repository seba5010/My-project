using System;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core
{
    public static class GameEvents
    {
        private static void SafeInvoke(Delegate eventDelegate, string eventName, Action<Delegate> invoker)
        {
            if (eventDelegate == null) return;
            Delegate[] listeners = eventDelegate.GetInvocationList();
            for (int i = 0; i < listeners.Length; i++)
            {
                Delegate d = listeners[i];
                if (d == null) continue;
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null)
                    {
                        continue;
                    }
                    invoker(d);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameEvents] Excepcion aislada en suscriptor de {eventName}: {ex.Message}");
                }
            }
        }

        internal static void SafeInvokeAction(Action evt, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action)d)());
        }

        internal static void SafeInvokeAction<T>(Action<T> evt, T arg, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T>)d)(arg));
        }

        internal static void SafeInvokeAction<T1, T2>(Action<T1, T2> evt, T1 a1, T2 a2, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T1, T2>)d)(a1, a2));
        }

        internal static void SafeInvokeAction<T1, T2, T3>(Action<T1, T2, T3> evt, T1 a1, T2 a2, T3 a3, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T1, T2, T3>)d)(a1, a2, a3));
        }

        internal static void SafeInvokeAction<T1, T2, T3, T4>(Action<T1, T2, T3, T4> evt, T1 a1, T2 a2, T3 a3, T4 a4, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T1, T2, T3, T4>)d)(a1, a2, a3, a4));
        }

        // Economy & Progression
        public static event Action<int> OnCoinsChanged;
        public static void TriggerCoinsChanged(int currentCoins) => SafeInvokeAction(OnCoinsChanged, currentCoins, nameof(OnCoinsChanged));

        public static event Action<int, int> OnExperienceChanged;
        public static void TriggerExperienceChanged(int currentXP, int currentLevel) => SafeInvokeAction(OnExperienceChanged, currentXP, currentLevel, nameof(OnExperienceChanged));

        public static event Action<int> OnExperienceGained;
        public static void TriggerExperienceGained(int amount) => SafeInvokeAction(OnExperienceGained, amount, nameof(OnExperienceGained));

        public static event Action<int> OnLevelUp;
        public static void TriggerLevelUp(int newLevel) => SafeInvokeAction(OnLevelUp, newLevel, nameof(OnLevelUp));

        public static event Action<int> OnReputationChanged;
        public static void TriggerReputationChanged(int reputation) => SafeInvokeAction(OnReputationChanged, reputation, nameof(OnReputationChanged));

        // Inventory
        public static event Action<string, int> OnInventoryUpdated;
        public static void TriggerInventoryUpdated(string itemID, int count) => SafeInvokeAction(OnInventoryUpdated, itemID, count, nameof(OnInventoryUpdated));

        // El pedido conserva el ID solicitado, incluso si viaja congelado o sigue en camino.
        public static event Action<string, int> OnPhoneShopPurchased;
        public static void TriggerPhoneShopPurchased(string itemID, int quantity) => SafeInvokeAction(OnPhoneShopPurchased, itemID, quantity, nameof(OnPhoneShopPurchased));

        // ID real en inventario tras guardar la entrega directa o el retiro del buzón.
        public static event Action<string, int> OnPhoneShopDelivered;
        public static void TriggerPhoneShopDelivered(string itemID, int quantity) => SafeInvokeAction(OnPhoneShopDelivered, itemID, quantity, nameof(OnPhoneShopDelivered));

        // Phone Shop (FIX_TEST_TUTORIAL: el paquete solo llega al inventario al reclamarlo en el buzón)
        public static event Action<string, int> OnPhoneShopParcelClaimed;
        public static void TriggerPhoneShopParcelClaimed(string itemID, int quantity) => SafeInvokeAction(OnPhoneShopParcelClaimed, itemID, quantity, nameof(OnPhoneShopParcelClaimed));

        // Cooking & Kitchen
        public static event Action<object, RecipeSO> OnCookingStarted;
        public static void TriggerCookingStarted(object station, RecipeSO recipe) => SafeInvokeAction(OnCookingStarted, station, recipe, nameof(OnCookingStarted));

        public static event Action<object> OnDishReady;
        public static void TriggerDishReady(object dishInstance) => SafeInvokeAction(OnDishReady, dishInstance, nameof(OnDishReady));

        public static event Action<object> OnDishBurnt;
        public static void TriggerDishBurnt(object station) => SafeInvokeAction(OnDishBurnt, station, nameof(OnDishBurnt));

        // La entrega se acepta antes de comer y pagar. El autor puede irse durante la comida.
        public static event Action<CustomerSO, Workers.WorkerController> OnDishAccepted;
        public static void TriggerDishAccepted(CustomerSO customer, Workers.WorkerController server)
            => SafeInvokeAction(OnDishAccepted, customer, server, nameof(OnDishAccepted));

        public static event Action<object, object> OnDishDelivered;
        public static void TriggerDishDelivered(object dishInstance, object table) => SafeInvokeAction(OnDishDelivered, dishInstance, table, nameof(OnDishDelivered));

        // Farming
        public static event Action<object, CropSO> OnCropPlanted;
        public static void TriggerCropPlanted(object plot, CropSO crop) => SafeInvokeAction(OnCropPlanted, plot, crop, nameof(OnCropPlanted));

        public static event Action<object, CropSO, int> OnCropHarvested;
        public static void TriggerCropHarvested(object plot, CropSO crop, int amount) => SafeInvokeAction(OnCropHarvested, plot, crop, amount, nameof(OnCropHarvested));

        // Crafting
        public static event Action<object, CraftingRecipeSO> OnCraftStarted;
        public static void TriggerCraftStarted(object station, CraftingRecipeSO recipe) => SafeInvokeAction(OnCraftStarted, station, recipe, nameof(OnCraftStarted));

        public static event Action<object, CraftingRecipeSO> OnCraftCompleted;
        public static void TriggerCraftCompleted(object station, CraftingRecipeSO recipe) => SafeInvokeAction(OnCraftCompleted, station, recipe, nameof(OnCraftCompleted));

        public static event Action<object, CraftingRecipeSO, int> OnCraftCollected;
        public static void TriggerCraftCollected(object station, CraftingRecipeSO recipe, int amount) => SafeInvokeAction(OnCraftCollected, station, recipe, amount, nameof(OnCraftCollected));

        // Customers
        public static event Action<object> OnCustomerArrived;
        public static void TriggerCustomerArrived(object customer) => SafeInvokeAction(OnCustomerArrived, customer, nameof(OnCustomerArrived));

        public static event Action<object> OnCustomerOrdered;
        public static void TriggerCustomerOrdered(object customer) => SafeInvokeAction(OnCustomerOrdered, customer, nameof(OnCustomerOrdered));

        public static event Action<object, object, RecipeSO> OnOrderTaken;
        public static void TriggerOrderTaken(object customer, object table, RecipeSO recipe) => SafeInvokeAction(OnOrderTaken, customer, table, recipe, nameof(OnOrderTaken));

        public static event Action<object, bool> OnCustomerServed;
        public static void TriggerCustomerServed(object customer, bool satisfied) => SafeInvokeAction(OnCustomerServed, customer, satisfied, nameof(OnCustomerServed));

        public static event Action<object> OnCustomerLeft;
        public static void TriggerCustomerLeft(object customer) => SafeInvokeAction(OnCustomerLeft, customer, nameof(OnCustomerLeft));

        // Build Mode & Furniture
        public static event Action<bool> OnBuildModeToggled;
        public static void TriggerBuildModeToggled(bool isBuildMode) => SafeInvokeAction(OnBuildModeToggled, isBuildMode, nameof(OnBuildModeToggled));

        public static event Action<FurnitureSO, Vector2Int> OnFurniturePlaced;
        public static void TriggerFurniturePlaced(FurnitureSO furniture, Vector2Int position) => SafeInvokeAction(OnFurniturePlaced, furniture, position, nameof(OnFurniturePlaced));

        public static event Action<FurnitureSO> OnFurnitureSold;
        public static void TriggerFurnitureSold(FurnitureSO furniture) => SafeInvokeAction(OnFurnitureSold, furniture, nameof(OnFurnitureSold));

        // Quests
        public static event Action<QuestSO> OnQuestCompleted;
        public static void TriggerQuestCompleted(QuestSO quest) => SafeInvokeAction(OnQuestCompleted, quest, nameof(OnQuestCompleted));

        public static event Action<QuestType, string, int> OnQuestProgressMade;
        public static event Action<QuestType, string, int, string> OnQuestProgressMadeWithOrigin;

        public static void TriggerQuestProgressMade(QuestType type, string targetID, int amount)
            => TriggerQuestProgressMade(type, targetID, amount, null);

        public static void TriggerQuestProgressMade(QuestType type, string targetID, int amount, string originID)
        {
            SafeInvokeAction(OnQuestProgressMadeWithOrigin, type, targetID, amount, originID, nameof(OnQuestProgressMadeWithOrigin));
            SafeInvokeAction(OnQuestProgressMade, type, targetID, amount, nameof(OnQuestProgressMade));
        }

        public static event Action<QuestSO> OnQuestReadyToClaim;
        public static void TriggerQuestReadyToClaim(QuestSO quest) => SafeInvokeAction(OnQuestReadyToClaim, quest, nameof(OnQuestReadyToClaim));

        // Expansions
        public static event Action<ExpansionSO> OnExpansionUnlocked;
        public static void TriggerExpansionUnlocked(ExpansionSO expansion) => SafeInvokeAction(OnExpansionUnlocked, expansion, nameof(OnExpansionUnlocked));

        // Frenzy Mode
        public static event Action<bool, float> OnFrenzyModeChanged;
        public static void TriggerFrenzyModeChanged(bool isActive, float duration) => SafeInvokeAction(OnFrenzyModeChanged, isActive, duration, nameof(OnFrenzyModeChanged));

        // Food Preservation & Hygiene System
        public static event Action<string, string, int> OnFoodWashed;
        public static void TriggerFoodWashed(string rawItemID, string washedItemID, int amount) => SafeInvokeAction(OnFoodWashed, rawItemID, washedItemID, amount, nameof(OnFoodWashed));

        public static event Action<string, string, int> OnFoodFrozen;
        public static void TriggerFoodFrozen(string itemID, string frozenItemID, int amount) => SafeInvokeAction(OnFoodFrozen, itemID, frozenItemID, amount, nameof(OnFoodFrozen));

        public static event Action<string, string, int> OnFoodThawed;
        public static void TriggerFoodThawed(string frozenItemID, string thawedItemID, int amount) => SafeInvokeAction(OnFoodThawed, frozenItemID, thawedItemID, amount, nameof(OnFoodThawed));

        public static event Action<string, int> OnFoodSpoiled;
        public static void TriggerFoodSpoiled(string itemID, int amount) => SafeInvokeAction(OnFoodSpoiled, itemID, amount, nameof(OnFoodSpoiled));

        public static event Action OnColdStorageUpdated;
        public static void TriggerColdStorageUpdated() => SafeInvokeAction(OnColdStorageUpdated, nameof(OnColdStorageUpdated));

        // Microwave & Prepared Dish Reheating
        public static event Action<Save.StoredPreparedDishEntry> OnDishStoredInCold;
        public static void TriggerDishStoredInCold(Save.StoredPreparedDishEntry dish) => SafeInvokeAction(OnDishStoredInCold, dish, nameof(OnDishStoredInCold));

        public static event Action<RecipeSO, bool> OnDishReheated;
        public static void TriggerDishReheated(RecipeSO recipe, bool fromFrozen) => SafeInvokeAction(OnDishReheated, recipe, fromFrozen, nameof(OnDishReheated));

        public static event Action<string, string> OnFoodDefrostedInMicrowave;
        public static void TriggerFoodDefrostedInMicrowave(string frozenID, string thawedID) => SafeInvokeAction(OnFoodDefrostedInMicrowave, frozenID, thawedID, nameof(OnFoodDefrostedInMicrowave));

        // Recipe Mastery
        public static event Action<string, int> OnRecipeMasteryUpgraded;
        public static void TriggerRecipeMasteryUpgraded(string recipeID, int newStars) => SafeInvokeAction(OnRecipeMasteryUpgraded, recipeID, newStars, nameof(OnRecipeMasteryUpgraded));

        public static event Action<string> OnProductionBatchRecorded;
        public static void TriggerProductionBatchRecorded(string recipeID) => SafeInvokeAction(OnProductionBatchRecorded, recipeID, nameof(OnProductionBatchRecorded));

        // World Clock & Day-Night System
        public static event Action<int, int, string> OnClockTick;
        public static void TriggerClockTick(int hour, int minute, string intervalName) => SafeInvokeAction(OnClockTick, hour, minute, intervalName, nameof(OnClockTick));

        public static event Action<string> OnMealIntervalChanged;
        public static void TriggerMealIntervalChanged(string newIntervalName) => SafeInvokeAction(OnMealIntervalChanged, newIntervalName, nameof(OnMealIntervalChanged));

        public static event Action<int> OnNewDay;
        public static void TriggerNewDay(int newDay) => SafeInvokeAction(OnNewDay, newDay, nameof(OnNewDay));

        // Farming & Compost Fertilization
        public static event Action<object> OnCropFertilized;
        public static void TriggerCropFertilized(object cropPlot) => SafeInvokeAction(OnCropFertilized, cropPlot, nameof(OnCropFertilized));

        // Character Story & Merchant Missions
        public static event Action<string, int> OnCharacterStoryProgressed;
        public static void TriggerCharacterStoryProgressed(string characterID, int newChapter) => SafeInvokeAction(OnCharacterStoryProgressed, characterID, newChapter, nameof(OnCharacterStoryProgressed));

        public static event Action<string, string> OnMerchantMissionStarted;
        public static void TriggerMerchantMissionStarted(string merchantID, string missionID) => SafeInvokeAction(OnMerchantMissionStarted, merchantID, missionID, nameof(OnMerchantMissionStarted));

        public static event Action<string, string> OnMerchantMissionCompleted;
        public static void TriggerMerchantMissionCompleted(string merchantID, string missionID) => SafeInvokeAction(OnMerchantMissionCompleted, merchantID, missionID, nameof(OnMerchantMissionCompleted));

        public static event Action<string, int> OnMerchantRelationshipChanged;
        public static void TriggerMerchantRelationshipChanged(string merchantID, int newLevel) => SafeInvokeAction(OnMerchantRelationshipChanged, merchantID, newLevel, nameof(OnMerchantRelationshipChanged));

        public static event Action<string, string, int> OnMerchantMissionProgress;
        public static void TriggerMerchantMissionProgress(string merchantID, string missionID, int progressPercentage) => SafeInvokeAction(OnMerchantMissionProgress, merchantID, missionID, progressPercentage, nameof(OnMerchantMissionProgress));

        public static event Action<string, int> OnMerchantRelationshipModified;
        public static void TriggerMerchantRelationshipModified(string merchantID, int newLevel) => SafeInvokeAction(OnMerchantRelationshipModified, merchantID, newLevel, nameof(OnMerchantRelationshipModified));

        // Chapters & Campaign
        public static event Action<string, string> OnChapterUnlocked;
        public static void TriggerChapterUnlocked(string chapterID, string chapterName)
        {
            SafeInvokeAction(OnChapterUnlocked, chapterID, chapterName, nameof(OnChapterUnlocked));
            try { ChapterEvents.TriggerChapterUnlocked(chapterID, chapterName); }
            catch (Exception ex) { Debug.LogWarning($"[GameEvents] Excepcion en ChapterEvents.TriggerChapterUnlocked: {ex.Message}"); }
        }

        public static event Action<RecipeSO> OnRecipeCooked;
        public static void TriggerRecipeCooked(RecipeSO recipe)
        {
            SafeInvokeAction(OnRecipeCooked, recipe, nameof(OnRecipeCooked));
            try { ChapterEvents.TriggerRecipeCooked(recipe); }
            catch (Exception ex) { Debug.LogWarning($"[GameEvents] Excepcion en ChapterEvents.TriggerRecipeCooked: {ex.Message}"); }
        }
    }
}
