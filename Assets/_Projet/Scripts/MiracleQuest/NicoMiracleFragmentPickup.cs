using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Interaction;

namespace VillaDelChef.MiracleQuest
{
    /// <summary>
    /// Add this to the pickup root. Assign quest-exclusive art as a child VisualRoot.
    /// No quest-exclusive collider, glow, UI marker, particle or audio must live outside this root.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class NicoMiracleFragmentPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string fragmentID = "nico_frag_rojo";
        [SerializeField] private string displayName = "Fragmento del Valle";
        [Min(.5f)] [SerializeField] private float interactionRadius = 2.2f;
        [Tooltip("Child containing ALL mission-specific sprite renderers / glows / indicators")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private SpriteRenderer[] additionalRenderers;
        [SerializeField] private Collider2D[] additionalColliders;
        private Collider2D pickupCollider;
        private NicoMiracleFragmentWorldGate gate;
        private bool visible;

        public string FragmentID => fragmentID;
        public string InteractionPrompt => CanInteract ? "Investigar: " + displayName : string.Empty;
        public bool CanInteract => visible && gate != null && gate.HasAcceptedActiveQuest() &&
                                   !gate.IsCollected(fragmentID) && isActiveAndEnabled;

        private void Awake()
        {
            pickupCollider = GetComponent<Collider2D>();
            SetWorldVisible(false);  // Fail closed even if gate initialized later.
        }

        public void Bind(NicoMiracleFragmentWorldGate owner) { gate = owner; }

        public void SetWorldVisible(bool show)
        {
            visible = show;
            if (pickupCollider == null) pickupCollider = GetComponent<Collider2D>();
            if (visualRoot != null && visualRoot != gameObject) visualRoot.SetActive(show);
            foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite != null) sprite.enabled = show;
            if (additionalRenderers != null)
                foreach (SpriteRenderer sprite in additionalRenderers) if (sprite != null) sprite.enabled = show;
            if (pickupCollider != null) pickupCollider.enabled = show;
            if (additionalColliders != null)
                foreach (Collider2D c in additionalColliders) if (c != null) c.enabled = show;
            if (!show)
            {
                foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true))
                    if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                foreach (AudioSource audio in GetComponentsInChildren<AudioSource>(true))
                    if (audio != null) audio.Stop();
            }
        }

        public void Interact()
        {
            if (!CanInteract) return;
            PlayerController player = PlayerController.Instance;
            if (player == null || Vector2.Distance(player.transform.position, transform.position) > interactionRadius)
                return;
            if (!gate.TryCollect(this)) return;
            Debug.Log("[NicoMiracleFragmentPickup] Hallazgo guardado: " + fragmentID);
        }

        private void OnMouseUpAsButton() { Interact(); } // Editor mouse; mobile IInteractable still applies.
    }
}
