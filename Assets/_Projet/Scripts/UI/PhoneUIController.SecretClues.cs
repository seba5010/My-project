using System;
using System.Linq;
using UnityEngine;
using VillaDelChef.Discovery;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public sealed partial class PhoneUIController
    {
        // Solo se invoca desde la pantalla del Recetario del Lote 02.
        private void ShowSecretRecipeWorldHints(RecipeSO recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID)) return;
            SecretRecipeClueSO[] found = Resources.LoadAll<SecretRecipeClueSO>("RecipeDiscovery/Clues")
                .Where(x => x != null && x.recipeID == recipe.recipeID)
                .OrderBy(x => x.fragmentID, StringComparer.Ordinal).ToArray();
            if (found.Length == 0) return;
            foreach (SecretRecipeClueSO clue in found)
            {
                string state = clue.AlreadyCollected() ? "✓ Fragmento encontrado" : "? Pista por descubrir";
                // Una receta secreta no revela sus ingredientes ni el nombre final.
                string location = !clue.AlreadyCollected() ? clue.publicHint : clue.discoveredText;
                AddInfoText(state + "\n" + location, 94);
            }
        }
    }
}
