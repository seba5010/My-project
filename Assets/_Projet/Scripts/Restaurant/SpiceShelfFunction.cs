using System.Collections.Generic;
using System.Text;
using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Especiero bajo (Prop_SpiceShelf_Low): al interactuar entrega la pista del día de
    /// sustitución de ingredientes usando la API real de <see cref="RecipeSubstitutionService"/>.
    /// Si no hay sustituciones viables, muestra los condimentos canónicos del Lote 04
    /// que hay en despensa con su stock.
    ///
    /// Interacción: el mismo contrato IInteractable de las estaciones existentes
    /// (tap/toque sobre el collider o acción contextual del jugador). Sin halos de luz.
    /// </summary>
    public class SpiceShelfFunction : MonoBehaviour, IInteractable
    {
        public const float HintDurationSeconds = 3.5f;
        public const string HintPrefix = "Pista del día: ";
        public const string PantryPrefix = "Condimentos en despensa: ";
        public const string EmptyPantryMessage = "La despensa aún no tiene condimentos (Lote 04).";

        /// <summary>Condimentos canónicos del Lote 04 (blindados) que se consultan en despensa.</summary>
        public static readonly string[] PantryCondimentIDs =
        {
            "ing_sal", "ing_pimienta", "ing_oregano", "ing_merken", "ing_aji_polvo",
            "ing_chimichurri_frasco", "ing_aceite_oliva", "ing_mostaza", "ing_mayonesa", "ing_salsa_tomate"
        };

        public string InteractionPrompt => "Especiero: pista del día y condimentos";
        public bool CanInteract => true;

        public void Interact()
        {
            string hint = BuildDailyHint();
            // Mismo canal de avisos del HUD que usan los sistemas existentes (R14/R27).
            if (!HUDController.NotifyPlayer(hint, HintDurationSeconds))
            {
                var floating = FloatingTextManager.Instance;
                if (floating != null) floating.Show(hint, transform.position + Vector3.up, Color.white);
            }
            var audio = AudioManager.ExistingInstance;
            if (audio != null) audio.PlayTouchPop(0.3f);
        }

        /// <summary>
        /// Pista del día: recorre las recetas de forma determinista (semilla = día de juego)
        /// y devuelve la primera con sustituto viable. Sin sustituto, cae al stock de condimentos.
        /// </summary>
        public string BuildDailyHint()
        {
            int day = KitchenPropDailyState.CurrentDay;
            var substitution = RecipeSubstitutionService.Instance;
            var recipeManager = RecipeManager.Instance;

            if (substitution != null && recipeManager != null && recipeManager.allRecipes != null && recipeManager.allRecipes.Count > 0)
            {
                var originals = new List<RecipeSO>();
                foreach (var recipe in recipeManager.allRecipes)
                {
                    if (recipe != null) originals.Add(recipe);
                }
                originals.Sort((a, b) => string.CompareOrdinal(a.recipeID, b.recipeID));

                if (originals.Count > 0)
                {
                    int start = Mathf.Abs(day) % originals.Count;
                    for (int i = 0; i < originals.Count; i++)
                    {
                        RecipeSO original = originals[(start + i) % originals.Count];
                        RecipeSO substitute = substitution.GetBestSubstitute(original);
                        if (substitute != null) return FormatSubstitutionHint(original, substitute);
                    }
                }
            }

            return BuildCondimentStockLine();
        }

        public static string FormatSubstitutionHint(RecipeSO original, RecipeSO substitute)
        {
            if (original == null || substitute == null) return string.Empty;
            string from = string.IsNullOrWhiteSpace(original.recipeName) ? original.recipeID : original.recipeName;
            string to = string.IsNullOrWhiteSpace(substitute.recipeName) ? substitute.recipeID : substitute.recipeName;
            return $"{HintPrefix}{from} → {to}";
        }

        /// <summary>Stock de condimentos canónicos del Lote 04 presentes en despensa.</summary>
        public string BuildCondimentStockLine()
        {
            var inventory = InventoryManager.Instance;
            if (inventory == null) return EmptyPantryMessage;

            var entries = new List<KeyValuePair<string, int>>();
            foreach (string id in PantryCondimentIDs)
            {
                int count = inventory.GetItemCount(id);
                if (count <= 0) continue;
                entries.Add(new KeyValuePair<string, int>(DisplayNameFor(id), count));
            }
            return FormatCondimentStock(entries);
        }

        /// <summary>Formatea el stock ya resuelto (función pura, testeable sin escena).</summary>
        public static string FormatCondimentStock(IReadOnlyList<KeyValuePair<string, int>> entries)
        {
            if (entries == null || entries.Count == 0) return EmptyPantryMessage;
            var builder = new StringBuilder(PantryPrefix);
            for (int i = 0; i < entries.Count; i++)
            {
                if (i > 0) builder.Append(" · ");
                builder.Append(entries[i].Key).Append(" x").Append(entries[i].Value);
            }
            return builder.ToString();
        }

        private static string DisplayNameFor(string ingredientID)
        {
            IngredientSO ingredient = Resources.Load<IngredientSO>($"Ingredients/{ingredientID}");
            if (ingredient != null && !string.IsNullOrWhiteSpace(ingredient.ingredientName)) return ingredient.ingredientName;
            string readable = ingredientID.StartsWith("ing_") ? ingredientID.Substring(4) : ingredientID;
            readable = readable.Replace('_', ' ');
            return string.IsNullOrEmpty(readable) ? ingredientID : char.ToUpperInvariant(readable[0]) + readable.Substring(1);
        }
    }
}
