using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Adjuntar a una hoja/papel oculto del mapa con Collider2D. Usa la interfaz existente.
    /// La recogida es persistente e idempotente; no entrega recetas duplicadas.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class RecipeFragmentInteractable : MonoBehaviour, IInteractable
    {
        public string recipeID = "rec_empanada_secreta_elqui";
        public string fragmentID = "fragmento_elqui_01";
        public float touchDistance = 2f;
        public string InteractionPrompt => "📜 Recoger fragmento de receta";
        public bool CanInteract => !AlreadyCollected() && RecipeManager.Instance != null;

        private void Start() { if (AlreadyCollected()) gameObject.SetActive(false); }

        public void Interact()
        {
            if (!CanInteract || !IsPlayerNearby()) return;
            var manager = RecipeDiscoveryService.Instance;
            if (manager == null) return;
            if (manager.CollectFragment(recipeID, fragmentID)) gameObject.SetActive(false);
        }

        private bool AlreadyCollected()
        {
            var entries = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.discoveredRecipeFragments : null);
            if (entries == null) return false;
            var r = entries.Find(e => e != null && e.recipeID == recipeID);
            return r != null && r.collectedFragmentIDs != null && r.collectedFragmentIDs.Contains(fragmentID);
        }

        private bool IsPlayerNearby()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<VillaDelChef.Characters.PlayerController>();
            return player != null && Vector2.Distance(player.transform.position, transform.position) <= Mathf.Max(0.5f, touchDistance);
        }

        private void OnMouseUpAsButton() { Interact(); }
    }
}
