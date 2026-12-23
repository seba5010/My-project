using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Economy
{
    // Una confirmación por comprador. Nunca reserva dinero ni modifica la despensa.
    internal sealed class OperatingCashConfirmation
    {
        private const int CashFloor = 10000;
        private Object pending;
        private int pendingCost, pendingBalance, warningFrame;
        private float expiresAt;
        public string Warning { get; private set; }

        public void Clear()
        {
            pending = null;
            Warning = null;
        }

        public bool CanProceed(Object purchase, int cost, int coins, float duration = float.PositiveInfinity)
        {
            int balance = coins - cost;
            if (cost > 0 && balance >= 0 && balance < CashFloor && MissingCheapestDish())
            {
                if (pending != purchase || pendingCost != cost || pendingBalance != balance ||
                    Time.unscaledTime >= expiresAt)
                {
                    pending = purchase;
                    pendingCost = cost;
                    pendingBalance = balance;
                    warningFrame = Time.frameCount;
                    expiresAt = Time.unscaledTime + duration;
                    Warning = $"Te quedarán {ChileanCurrency.Format(balance)}. Podrías no poder reponer ingredientes.";
                    return false;
                }
                // El mismo gesto puede llegar desde dos módulos de entrada.
                if (Time.frameCount == warningFrame) return false;
            }
            Clear();
            return true;
        }

        private static bool MissingCheapestDish()
        {
            var recipes = RecipeManager.Instance;
            var inventory = InventoryManager.Instance;
            if (recipes == null || inventory == null) return false;

            long cheapest = long.MaxValue;
            bool missing = false;
            foreach (var recipe in recipes.allRecipes)
            {
                // Un plato listo en el mostrador no habilita su estación para cocinar otro.
                if (!ProductionRecipeValidation.Valid(recipe) ||
                    !recipes.IsRecipeOrderable(recipe, includePreparedCounter: false)) continue;
                long cost = DirectCost(recipe);
                if (cost == long.MaxValue || cost > cheapest) continue;
                bool stocked = inventory.HasIngredients(recipe.requiredIngredients);
                // En empate basta con poder preparar una de las opciones más baratas.
                missing = cost < cheapest ? !stocked : missing && !stocked;
                cheapest = cost;
            }
            return missing;
        }

        private static long DirectCost(RecipeSO recipe)
        {
            long total = 0;
            foreach (var line in recipe.requiredIngredients)
            {
                if (!line.ingredient.IsPurchasable ||
                    !PhoneShopPricing.TryGetTotal(PhoneMerchantPricing.GetEffectiveUnitPrice(line.ingredient),
                        line.amount, PhoneDeliveryMode.Directo, out int price)) return long.MaxValue;
                total += price;
            }
            return total;
        }
    }
}
