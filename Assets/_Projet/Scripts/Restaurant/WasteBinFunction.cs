using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Papelera de residuos (Prop_WasteBin): al interactuar descarta de la despensa
    /// los ingredientes en estado Descompuesto y avisa cuántos se botaron.
    ///
    /// El estado Descompuesto se reconoce por IngredientSO.preservationState
    /// (PreservationState.Descompuesto) o por el ítem canónico de comida descompuesta
    /// que produce PreservationManager. Interacción: contrato IInteractable existente.
    /// </summary>
    public class WasteBinFunction : MonoBehaviour, IInteractable
    {
        public const string SpoiledIngredientID = "ing_comida_descompuesta";
        public const string NothingToDiscardMessage = "Nada que botar";
        public const float MessageDurationSeconds = 3f;

        public string InteractionPrompt => "Papelera: botar ingredientes descompuestos";
        public bool CanInteract => true;

        public void Interact()
        {
            var discarded = DiscardSpoiledFromInventory();
            int units = CountUnits(discarded);
            if (units <= 0)
            {
                HUDController.NotifyPlayer($"🧹 {NothingToDiscardMessage}", MessageDurationSeconds);
                return;
            }

            HUDController.NotifyPlayer($"🧹 Botaste {units} ingrediente(s) descompuesto(s) a la basura.", MessageDurationSeconds);
            var floating = FloatingTextManager.Instance;
            if (floating != null) floating.ShowSuccess($"-{units} descompuesto(s)", transform.position + Vector3.up);
            var audio = AudioManager.ExistingInstance;
            if (audio != null) audio.PlayTouchPop(0.3f);
        }

        /// <summary>Descarta de la despensa todo ítem descompuesto. Devuelve los descartados.</summary>
        public List<KeyValuePair<string, int>> DiscardSpoiledFromInventory()
        {
            var discarded = new List<KeyValuePair<string, int>>();
            var inventory = InventoryManager.Instance;
            if (inventory == null) return discarded;

            // Copia: RemoveItem modifica el diccionario vivo.
            var snapshot = new List<KeyValuePair<string, int>>(inventory.GetAllItems());
            foreach (var entry in snapshot)
            {
                if (entry.Value <= 0 || !IsSpoiledItem(entry.Key, ResolveIngredient(entry.Key))) continue;
                if (inventory.RemoveItem(entry.Key, entry.Value))
                {
                    discarded.Add(entry);
                }
            }
            return discarded;
        }

        public static int CountUnits(List<KeyValuePair<string, int>> entries)
        {
            if (entries == null) return 0;
            int total = 0;
            for (int i = 0; i < entries.Count; i++) total += Mathf.Max(0, entries[i].Value);
            return total;
        }

        /// <summary>
        /// ¿El ítem está descompuesto? Función pura: SO con estado Descompuesto,
        /// ítem canónico de comida descompuesta o alias normalizado.
        /// </summary>
        public static bool IsSpoiledItem(string itemID, IngredientSO ingredient)
        {
            if (ingredient != null && ingredient.preservationState == PreservationState.Descompuesto) return true;
            if (string.IsNullOrWhiteSpace(itemID)) return false;
            if (itemID == SpoiledIngredientID) return true;
            string normalized = InventoryManager.NormalizeItemID(itemID);
            return normalized == InventoryManager.NormalizeItemID(SpoiledIngredientID);
        }

        private static IngredientSO ResolveIngredient(string itemID)
        {
            if (string.IsNullOrWhiteSpace(itemID)) return null;
            IngredientSO ingredient = Resources.Load<IngredientSO>($"Ingredients/{itemID}");
            if (ingredient != null || itemID.StartsWith("ing_")) return ingredient;
            return Resources.Load<IngredientSO>($"Ingredients/ing_{itemID}");
        }
    }
}
