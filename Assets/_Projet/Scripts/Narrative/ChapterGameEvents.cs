using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Bus de eventos narrativos para los capitulos de campana (CH01-CH24).
    ///
    /// Existe separado de <see cref="VillaDelChef.Core.GameEvents"/> porque el juego real
    /// expone eventos de grano grueso (OnCustomerServed con object, por ejemplo) mientras que
    /// los capitulos necesitan contratos tipados y estables (CustomerSO, RecipeSO, MissionSO).
    ///
    /// Este bus NO es una segunda fuente de verdad: <see cref="ChapterEventBridge"/> traduce
    /// los eventos reales del juego hacia aqui. Los capitulos solo escuchan.
    ///
    /// Nota de resolucion de nombres: al estar los capitulos dentro de namespace
    /// VillaDelChef.Narrative, el compilador resuelve GameEvents a esta clase y no a la de
    /// VillaDelChef.Core, sin necesidad de reescribir los capitulos.
    /// </summary>
    public static class ChapterGameEvents
    {
        // --- Ciclo de turno y economia ---
        public static event Action<int> OnGoldChanged;
        public static void TriggerGoldChanged(int newGold) => OnGoldChanged?.Invoke(newGold);

        public static event Action<int> OnTipReceived;
        public static void TriggerTipReceived(int amount) => OnTipReceived?.Invoke(amount);

        public static event Action<int> OnGameMinuteChanged;
        public static void TriggerGameMinuteChanged(int minute) => OnGameMinuteChanged?.Invoke(minute);

        public static event Action<Chapter15_EventosEstacionales.EstaciónActual> OnGameTimeChanged;
        public static void TriggerGameTimeChanged(Chapter15_EventosEstacionales.EstaciónActual nuevaEstacion)
            => OnGameTimeChanged?.Invoke(nuevaEstacion);

        public static event Action<int> OnLevelUp;
        public static void TriggerLevelUp(int nuevoNivel) => OnLevelUp?.Invoke(nuevoNivel);

        public static event Action<int> OnExperienceGained;
        public static void TriggerExperienceGained(int cantidad) => OnExperienceGained?.Invoke(cantidad);

        public static event Action<bool, float> OnFrenzyModeChanged;
        public static void TriggerFrenzyModeChanged(bool isActive, float remainingTime)
            => OnFrenzyModeChanged?.Invoke(isActive, remainingTime);

        // --- Inventario y proveedores ---
        public static event Action<Dictionary<string, int>> OnInventoryChanged;
        public static void TriggerInventoryChanged(Dictionary<string, int> changes)
            => OnInventoryChanged?.Invoke(changes);

        public static event Action<string, int> OnIngredientPurchased;
        public static void TriggerIngredientPurchased(string ingredientID, int amount)
            => OnIngredientPurchased?.Invoke(ingredientID, amount);

        // --- Cocina ---
        public static event Action<RecipeSO> OnRecipeStarted;
        public static void TriggerRecipeStarted(RecipeSO recipe) => OnRecipeStarted?.Invoke(recipe);

        public static event Action<RecipeSO> OnRecipeCooked;
        public static void TriggerRecipeCooked(RecipeSO recipe) => OnRecipeCooked?.Invoke(recipe);

        public static event Action<string, int> OnRecipeMasteryUpgraded;
        public static void TriggerRecipeMasteryUpgraded(string recipeID, int newStars)
            => OnRecipeMasteryUpgraded?.Invoke(recipeID, newStars);

        // --- Clientes, pedidos y mesa ---
        public static event Action<CustomerSO> OnCustomerServed;
        public static void TriggerCustomerServed(CustomerSO customer) => OnCustomerServed?.Invoke(customer);

        public static event Action<CustomerSO, RecipeSO> OnCustomerServedWithRecipe;
        public static void TriggerCustomerServedWithRecipe(CustomerSO customer, RecipeSO recipe)
            => OnCustomerServedWithRecipe?.Invoke(customer, recipe);

        public static event Action<CustomerSO, RecipeSO, bool> OnOrderCompletedWithResult;
        public static void TriggerOrderCompletedWithResult(CustomerSO customer, RecipeSO recipe, bool success)
            => OnOrderCompletedWithResult?.Invoke(customer, recipe, success);
        public static event Action<CustomerSO, RecipeSO> OnOrderStarted;
        public static void TriggerOrderStarted(CustomerSO customer, RecipeSO recipe)
            => OnOrderStarted?.Invoke(customer, recipe);

        public static event Action<CustomerSO, RecipeSO> OnOrderCompleted;
        public static void TriggerOrderCompleted(CustomerSO customer, RecipeSO recipe)
            => OnOrderCompleted?.Invoke(customer, recipe);

        public static event Action<CustomerSO, bool> OnOrderServed;
        public static void TriggerOrderServed(CustomerSO customer, bool wasHelper)
            => OnOrderServed?.Invoke(customer, wasHelper);

        // --- Comerciantes y misiones ---
        public static event Action<CustomerSO> OnMerchantHired;
        public static void TriggerMerchantHired(CustomerSO merchant) => OnMerchantHired?.Invoke(merchant);

        public static event Action<MissionSO> OnMissionStarted;
        public static void TriggerMissionStarted(MissionSO mission) => OnMissionStarted?.Invoke(mission);

        public static event Action<MissionSO, int> OnMissionCompleted;
        public static void TriggerMissionCompleted(MissionSO mission, int reward)
            => OnMissionCompleted?.Invoke(mission, reward);

        // --- Reseñas ---
        public static event Action<Chapter08_ResenasFeedback.ReseñaHistorial> OnReviewSubmitted;
        public static void TriggerReviewSubmitted(Chapter08_ResenasFeedback.ReseñaHistorial review)
            => OnReviewSubmitted?.Invoke(review);

        // --- Campaña ---
        public static event Action<string, string> OnChapterUnlocked;
        public static void TriggerChapterUnlocked(string chapterID, string chapterName)
            => OnChapterUnlocked?.Invoke(chapterID, chapterName);

        public static event Action<string, int> OnChapterProgress;
        public static void TriggerChapterProgress(string chapterID, int progress)
            => OnChapterProgress?.Invoke(chapterID, progress);
    }
}
