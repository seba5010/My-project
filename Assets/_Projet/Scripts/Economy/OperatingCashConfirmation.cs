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
        public bool Blocked { get; private set; }
        public string Warning { get; private set; }

        public void Clear()
        {
            pending = null;
            Blocked = false;
            Warning = null;
        }

        public bool CanProceed(Object purchase, int cost, int coins, float duration = float.PositiveInfinity)
        {
            int balance = coins - cost;
            Blocked = false;
            if (cost > 0 && balance >= 0 && balance < CashFloor && !CanSupplyDish(balance))
            {
                Clear();
                Blocked = true;
                Warning = "Antes de comprar, reserva ingredientes o dinero para preparar un plato.";
                return false;
            }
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

        // Simula la retirada sin modificar inventario ni emitir eventos.
        internal static bool CanSupplyDish(int coins, string removed = null, int amount = 0)
        {
            var recipes = RecipeManager.Instance;
            var inventory = InventoryManager.Instance;
            if (recipes == null || inventory == null) return true;
            bool found = false;
            string lost = removed == null ? null : InventoryManager.NormalizeItemID(removed);
            foreach (var recipe in recipes.allRecipes)
            {
                if (!ProductionRecipeValidation.Valid(recipe) ||
                    !recipes.IsRecipeOrderable(recipe, includePreparedCounter: false)) continue;
                found = true;
                var needs = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var line in recipe.requiredIngredients)
                {
                    string id = InventoryManager.NormalizeItemID(line.ingredient.ingredientID);
                    needs.TryGetValue(id, out int count);
                    needs[id] = count + line.amount;
                }
                long total = 0;
                foreach (var line in recipe.requiredIngredients)
                {
                    string id = InventoryManager.NormalizeItemID(line.ingredient.ingredientID);
                    if (!needs.TryGetValue(id, out int count)) continue;
                    needs.Remove(id);
                    int missing = count - inventory.GetItemCount(id) + (id == lost ? amount : 0);
                    if (missing <= 0) continue;
                    if (!line.ingredient.IsPurchasable ||
                        !PhoneShopPricing.TryGetTotal(PhoneMerchantPricing.GetEffectiveUnitPrice(line.ingredient),
                            missing, PhoneDeliveryMode.Directo, out int price))
                    {
                        total = long.MaxValue;
                        break;
                    }
                    total += price;
                }
                if (total <= coins) return true;
            }
            return !found;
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
