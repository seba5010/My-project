using System.Collections;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.Discovery
{
    /// <summary>Objeto de mapa investigable; no crea otro inventario, usa CollectFragment del Lote 01.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class SecretRecipeCache : MonoBehaviour, IInteractable
    {
        public SecretRecipeClueSO clue;
        [Min(0.5f)] public float interactionRadius = 2f;
        public bool hideAfterFinding = false;
        private Collider2D collider2D;
        private SpriteRenderer spriteRenderer;

        public string InteractionPrompt => clue == null ? "Examinar objeto" : "Investigar: " + clue.displayName;
        // Incluso bloqueado se puede inspeccionar para conocer la pista y el requisito.
        public bool CanInteract => isActiveAndEnabled && clue != null && !clue.AlreadyCollected();

        private void Awake()
        {
            collider2D = GetComponent<Collider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.sprite == null && clue != null && clue.worldSprite != null)
                spriteRenderer.sprite = clue.worldSprite;
        }
        private IEnumerator Start()
        {
            // El estado persistente puede cargar después del objeto de escena.
            while (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null)
                yield return null;
            ApplyCollectedState();
        }
        private void ApplyCollectedState()
        {
            if (clue == null || !clue.AlreadyCollected()) return;
            if (collider2D != null) collider2D.enabled = false;
            enabled = false;
            if (hideAfterFinding && spriteRenderer != null) spriteRenderer.enabled = false;
        }
        public void Interact()
        {
            if (!CanInteract || !WithinRange()) return;
            if (!clue.MeetsRequirements(out string reason)) { Feedback(reason); return; }
            var service = RecipeDiscoveryService.Instance;
            if (service == null) { Feedback("El recetario aún se está cargando."); return; }
            if (!service.CollectFragment(clue.recipeID, clue.fragmentID))
            { Feedback("No se pudo recoger esta hoja; revisa la receta y la partida."); return; }
            Feedback(string.IsNullOrEmpty(clue.discoveredText) ? "¡Fragmento obtenido!" : clue.discoveredText);
            VillaDelChef.Managers.ContextualTutorialManager.Instance?.TriggerDiscoveryTutorial();
            ApplyCollectedState();
        }
        private bool WithinRange()
        {
            PlayerController player = PlayerController.Instance;
            return player != null && Vector2.Distance(player.transform.position, transform.position) <= interactionRadius;
        }
        private void Feedback(string message)
        {
            Debug.Log("[SecretRecipeCache] " + message);
            VillaDelChef.UI.FloatingTextManager.Instance?.Show(message, transform.position + Vector3.up, new Color(1f,.84f,.40f));
        }
        // Compatible con el mouse del editor; en móvil sigue usando el sistema de interacción del personaje.
        private void OnMouseUpAsButton() { Interact(); }
    }
}
