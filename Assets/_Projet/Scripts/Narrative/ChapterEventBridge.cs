using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using CoreGameEvents = VillaDelChef.Core.GameEvents;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Puente entre los eventos reales del juego (VillaDelChef.Core.GameEvents) y el bus
    /// narrativo que escuchan los capitulos (VillaDelChef.Narrative.GameEvents).
    ///
    /// Regla de oro: este componente SOLO traduce. No crea una segunda fuente de verdad,
    /// no altera economia, inventario ni progreso, y no inventa datos: si un evento real
    /// no ocurre, el capitulo simplemente no avanza.
    ///
    /// Se instancia desde RestaurantBootstrap junto a ChaptersInitializer.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChapterEventBridge : MonoBehaviour
    {
        public static ChapterEventBridge Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                Subscribe();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Subscribe()
        {
            CoreGameEvents.OnCoinsChanged += HandleCoinsChanged;
            CoreGameEvents.OnLevelUp += HandleLevelUp;
            CoreGameEvents.OnExperienceGained += HandleExperienceGained;
            CoreGameEvents.OnFrenzyModeChanged += HandleFrenzyChanged;
            CoreGameEvents.OnCustomerServed += HandleCustomerServed;
            CoreGameEvents.OnCustomerOrdered += HandleCustomerOrdered;
            CoreGameEvents.OnCustomerLeft += HandleCustomerLeft;
            CoreGameEvents.OnCookingStarted += HandleCookingStarted;
            CoreGameEvents.OnDishReady += HandleDishReady;
            CoreGameEvents.OnRecipeMasteryUpgraded += HandleMasteryUpgraded;
            CoreGameEvents.OnInventoryUpdated += HandleInventoryUpdated;
            CoreGameEvents.OnQuestCompleted += HandleQuestCompleted;
            CoreGameEvents.OnClockTick += HandleClockTick;
            CoreGameEvents.OnMealIntervalChanged += HandleMealIntervalChanged;
            CoreGameEvents.OnChapterUnlocked += HandleChapterUnlocked;
        }

        private void Unsubscribe()
        {
            CoreGameEvents.OnCoinsChanged -= HandleCoinsChanged;
            CoreGameEvents.OnLevelUp -= HandleLevelUp;
            CoreGameEvents.OnExperienceGained -= HandleExperienceGained;
            CoreGameEvents.OnFrenzyModeChanged -= HandleFrenzyChanged;
            CoreGameEvents.OnCustomerServed -= HandleCustomerServed;
            CoreGameEvents.OnCustomerOrdered -= HandleCustomerOrdered;
            CoreGameEvents.OnCustomerLeft -= HandleCustomerLeft;
            CoreGameEvents.OnCookingStarted -= HandleCookingStarted;
            CoreGameEvents.OnDishReady -= HandleDishReady;
            CoreGameEvents.OnRecipeMasteryUpgraded -= HandleMasteryUpgraded;
            CoreGameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            CoreGameEvents.OnQuestCompleted -= HandleQuestCompleted;
            CoreGameEvents.OnClockTick -= HandleClockTick;
            CoreGameEvents.OnMealIntervalChanged -= HandleMealIntervalChanged;
            CoreGameEvents.OnChapterUnlocked -= HandleChapterUnlocked;
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ traducciones

        private void HandleCoinsChanged(int currentCoins)
        {
            ChapterGameEvents.TriggerGoldChanged(currentCoins);
        }

        private void HandleLevelUp(int newLevel)
        {
            ChapterGameEvents.TriggerLevelUp(newLevel);
        }

        private void HandleExperienceGained(int amount)
        {
            ChapterGameEvents.TriggerExperienceGained(amount);
        }

        private void HandleFrenzyChanged(bool isActive, float duration)
        {
            ChapterGameEvents.TriggerFrenzyModeChanged(isActive, duration);
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            CustomerSO data = ResolveCustomerData(customer);
            if (data == null) return;
            ChapterGameEvents.TriggerCustomerServed(data);
            ChapterGameEvents.TriggerOrderServed(data, false);
            var servedController = customer as CustomerController;
            RecipeSO servedRecipe = servedController != null ? servedController.orderedDish : null;
            if (servedRecipe != null)
            {
                ChapterGameEvents.TriggerCustomerServedWithRecipe(data, servedRecipe);
                ChapterGameEvents.TriggerOrderCompletedWithResult(data, servedRecipe, satisfied);
            }
        }

        private void HandleCustomerOrdered(object customer)
        {
            CustomerSO data = ResolveCustomerData(customer);
            if (data == null) return;
            var controller = customer as CustomerController;
            RecipeSO recipe = controller != null ? controller.orderedDish : null;
            if (recipe != null)
            {
                ChapterGameEvents.TriggerOrderStarted(data, recipe);
            }
        }

        private void HandleCustomerLeft(object customer)
        {
            // Un cliente que abandona no genera pedido completado ni reseña.
            // Los capitulos reaccionan al evento de forma individual si lo necesitan.
        }

        private void HandleCookingStarted(object station, RecipeSO recipe)
        {
            if (recipe != null) ChapterGameEvents.TriggerRecipeStarted(recipe);
        }

        private void HandleDishReady(object dishInstance)
        {
            var dish = dishInstance as Cooking.DishInstance;
            if (dish != null && dish.recipeData != null)
            {
                ChapterGameEvents.TriggerRecipeCooked(dish.recipeData);
            }
        }

        private void HandleMasteryUpgraded(string recipeID, int newStars)
        {
            ChapterGameEvents.TriggerRecipeMasteryUpgraded(recipeID, newStars);
        }

        private void HandleInventoryUpdated(string itemID, int count)
        {
            var changes = new Dictionary<string, int> { { itemID, count } };
            ChapterGameEvents.TriggerInventoryChanged(changes);
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            if (quest == null) return;
            // Las misiones de comerciantes usan el bus de game's QuestSO, no el MissionSO de CH13.
            // CH13 gestiona su propio catalogo de misiones; no se mezclan.
        }

        private void HandleClockTick(int hour, int minute, string intervalName)
        {
            ChapterGameEvents.TriggerGameMinuteChanged(minute);
        }

        private void HandleMealIntervalChanged(string newIntervalName)
        {
            // La estacion narrativa se calcula de forma independiente en CH15 a partir de la
            // fecha del sistema; aqui solo se notifica el cambio de franja.
        }

        private void HandleChapterUnlocked(string chapterID, string chapterName)
        {
            ChapterGameEvents.TriggerChapterUnlocked(chapterID, chapterName);
        }

        /// <summary>
        /// Resuelve el CustomerSO a partir del objeto emitido por el juego.
        /// Acepta tanto un CustomerSO directo como un CustomerController (que expone customerData).
        /// </summary>
        private static CustomerSO ResolveCustomerData(object customer)
        {
            if (customer == null) return null;
            if (customer is CustomerSO data) return data;
            var controller = customer as CustomerController;
            return controller != null ? controller.customerData : null;
        }
    }
}
