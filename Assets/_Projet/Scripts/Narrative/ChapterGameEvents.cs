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
                    Debug.LogWarning($"[ChapterGameEvents] Excepcion aislada en suscriptor de {eventName}: {ex.Message}");
                }
            }
        }

        private static void SafeInvokeAction<T>(Action<T> evt, T arg, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T>)d)(arg));
        }

        private static void SafeInvokeAction<T1, T2>(Action<T1, T2> evt, T1 a1, T2 a2, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T1, T2>)d)(a1, a2));
        }

        private static void SafeInvokeAction<T1, T2, T3>(Action<T1, T2, T3> evt, T1 a1, T2 a2, T3 a3, string name)
        {
            if (evt == null) return;
            SafeInvoke(evt, name, d => ((Action<T1, T2, T3>)d)(a1, a2, a3));
        }

        // --- Ciclo de turno y economia ---
        public static event Action<int> OnGoldChanged;
        public static void TriggerGoldChanged(int newGold) => SafeInvokeAction(OnGoldChanged, newGold, nameof(OnGoldChanged));

        public static event Action<int> OnTipReceived;
        public static void TriggerTipReceived(int amount) => SafeInvokeAction(OnTipReceived, amount, nameof(OnTipReceived));

        public static event Action<int> OnGameMinuteChanged;
        public static void TriggerGameMinuteChanged(int minute) => SafeInvokeAction(OnGameMinuteChanged, minute, nameof(OnGameMinuteChanged));

        public static event Action<Chapter15_EventosEstacionales.EstaciónActual> OnGameTimeChanged;
        public static void TriggerGameTimeChanged(Chapter15_EventosEstacionales.EstaciónActual nuevaEstacion)
            => SafeInvokeAction(OnGameTimeChanged, nuevaEstacion, nameof(OnGameTimeChanged));

        public static event Action<int> OnLevelUp;
        public static void TriggerLevelUp(int nuevoNivel) => SafeInvokeAction(OnLevelUp, nuevoNivel, nameof(OnLevelUp));

        public static event Action<int> OnExperienceGained;
        public static void TriggerExperienceGained(int cantidad) => SafeInvokeAction(OnExperienceGained, cantidad, nameof(OnExperienceGained));

        public static event Action<bool, float> OnFrenzyModeChanged;
        public static void TriggerFrenzyModeChanged(bool isActive, float remainingTime)
            => SafeInvokeAction(OnFrenzyModeChanged, isActive, remainingTime, nameof(OnFrenzyModeChanged));

        // --- Inventario y proveedores ---
        public static event Action<Dictionary<string, int>> OnInventoryChanged;
        public static void TriggerInventoryChanged(Dictionary<string, int> changes)
            => SafeInvokeAction(OnInventoryChanged, changes, nameof(OnInventoryChanged));

        public static event Action<string, int> OnIngredientPurchased;
        public static void TriggerIngredientPurchased(string ingredientID, int amount)
            => SafeInvokeAction(OnIngredientPurchased, ingredientID, amount, nameof(OnIngredientPurchased));

        // --- Cocina ---
        public static event Action<RecipeSO> OnRecipeStarted;
        public static void TriggerRecipeStarted(RecipeSO recipe) => SafeInvokeAction(OnRecipeStarted, recipe, nameof(OnRecipeStarted));

        public static event Action<RecipeSO> OnRecipeCooked;
        public static void TriggerRecipeCooked(RecipeSO recipe) => SafeInvokeAction(OnRecipeCooked, recipe, nameof(OnRecipeCooked));

        public static event Action<string, int> OnRecipeMasteryUpgraded;
        public static void TriggerRecipeMasteryUpgraded(string recipeID, int newStars)
            => SafeInvokeAction(OnRecipeMasteryUpgraded, recipeID, newStars, nameof(OnRecipeMasteryUpgraded));

        // --- Clientes, pedidos y mesa ---
        public static event Action<CustomerSO> OnCustomerServed;
        public static void TriggerCustomerServed(CustomerSO customer) => SafeInvokeAction(OnCustomerServed, customer, nameof(OnCustomerServed));

        public static event Action<CustomerSO, RecipeSO> OnCustomerServedWithRecipe;
        public static void TriggerCustomerServedWithRecipe(CustomerSO customer, RecipeSO recipe)
            => SafeInvokeAction(OnCustomerServedWithRecipe, customer, recipe, nameof(OnCustomerServedWithRecipe));

        public static event Action<CustomerSO, RecipeSO, bool> OnOrderCompletedWithResult;
        public static void TriggerOrderCompletedWithResult(CustomerSO customer, RecipeSO recipe, bool success)
            => SafeInvokeAction(OnOrderCompletedWithResult, customer, recipe, success, nameof(OnOrderCompletedWithResult));
        public static event Action<CustomerSO, RecipeSO> OnOrderStarted;
        public static void TriggerOrderStarted(CustomerSO customer, RecipeSO recipe)
            => SafeInvokeAction(OnOrderStarted, customer, recipe, nameof(OnOrderStarted));

        public static event Action<CustomerSO, RecipeSO> OnOrderCompleted;
        public static void TriggerOrderCompleted(CustomerSO customer, RecipeSO recipe)
            => SafeInvokeAction(OnOrderCompleted, customer, recipe, nameof(OnOrderCompleted));

        public static event Action<CustomerSO, bool> OnOrderServed;
        public static void TriggerOrderServed(CustomerSO customer, bool wasHelper)
            => SafeInvokeAction(OnOrderServed, customer, wasHelper, nameof(OnOrderServed));

        // --- Comerciantes y misiones ---
        public static event Action<CustomerSO> OnMerchantHired;
        public static void TriggerMerchantHired(CustomerSO merchant) => SafeInvokeAction(OnMerchantHired, merchant, nameof(OnMerchantHired));

        public static event Action<MissionSO> OnMissionStarted;
        public static void TriggerMissionStarted(MissionSO mission) => SafeInvokeAction(OnMissionStarted, mission, nameof(OnMissionStarted));

        public static event Action<MissionSO, int> OnMissionCompleted;
        public static void TriggerMissionCompleted(MissionSO mission, int reward)
            => SafeInvokeAction(OnMissionCompleted, mission, reward, nameof(OnMissionCompleted));

        // --- Reseñas ---
        public static event Action<Chapter08_ResenasFeedback.ReseñaHistorial> OnReviewSubmitted;
        public static void TriggerReviewSubmitted(Chapter08_ResenasFeedback.ReseñaHistorial review)
            => SafeInvokeAction(OnReviewSubmitted, review, nameof(OnReviewSubmitted));

        // --- Campaña ---
        public static event Action<string, string> OnChapterUnlocked;
        public static void TriggerChapterUnlocked(string chapterID, string chapterName)
            => SafeInvokeAction(OnChapterUnlocked, chapterID, chapterName, nameof(OnChapterUnlocked));

        public static event Action<string, int> OnChapterProgress;
        public static void TriggerChapterProgress(string chapterID, int progress)
            => SafeInvokeAction(OnChapterProgress, chapterID, progress, nameof(OnChapterProgress));
    }
}
