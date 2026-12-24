using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.Building
{
    [RequireComponent(typeof(Collider2D))]
    public class ExpansionSign : MonoBehaviour, IInteractable
    {
        [Header("Expansion Link")]
        public ExpansionSO expansionData;

        [Header("Visual Feedback")]
        public Sprite dedicatedSignSprite;
        public SpriteRenderer signRenderer;
        public SpriteRenderer floatingIcon;
        public ParticleSystem purchaseParticles;

        private Vector3 initialIconPos;
        private bool isPurchased = false;
        private bool hiddenForPhoneChannel;

        /// <summary>
        /// Partida del dueño 2026-12-24: las expansiones se compran desde la sección Expansiones
        /// del teléfono; los carteles de pie ya no se muestran en el comedor. El objeto se
        /// conserva (registro en ExpansionManager y arte intactos), solo se ocultan su render
        /// y su colisión al entrar en Play.
        /// </summary>
        public static bool HideSignsInPlayMode = true;

        public bool IsHiddenForPhoneChannel => hiddenForPhoneChannel;

        public void HideForPhoneChannel()
        {
            hiddenForPhoneChannel = true;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
        }

        private void Start()
        {
            if (signRenderer != null && dedicatedSignSprite != null)
            {
                signRenderer.sprite = dedicatedSignSprite;
            }

            if (floatingIcon != null)
            {
                initialIconPos = floatingIcon.transform.localPosition;
            }

            if (ExpansionManager.Instance != null)
            {
                ExpansionManager.Instance.RegisterSign(this);
            }

            if (Application.isPlaying && HideSignsInPlayMode) HideForPhoneChannel();
        }

        private void Update()
        {
            if (isPurchased) return;

            // Gentle bobbing animation for the floating notice/lock icon
            if (floatingIcon != null)
            {
                float offset = Mathf.Sin(Time.time * 2.5f) * 0.08f;
                floatingIcon.transform.localPosition = initialIconPos + new Vector3(0f, offset, 0f);
            }
        }

        #region IInteractable Implementation

        public bool CanInteract
        {
            get
            {
                if (isPurchased || hiddenForPhoneChannel) return false;
                if (expansionData == null) return true;
                // Compuerta única del catálogo: no abrir la UI de compra de expansiones
                // que todavía no están a la venta (ej. exp_kitchen sin sala interior).
                if (!ExpansionCatalogGate.IsSellable(expansionData.expansionID)) return false;
                if (ExpansionManager.Instance != null)
                {
                    return !ExpansionManager.Instance.IsExpansionUnlocked(expansionData.expansionID);
                }
                return true;
            }
        }

        public string InteractionPrompt => (expansionData != null) ? $"Expandir: {expansionData.displayName}" : "Desbloquear Terreno";

        public void Interact()
        {
            if (!CanInteract) return;

            ExpansionUI ui = Object.FindAnyObjectByType<ExpansionUI>(FindObjectsInactive.Include);
            if (ui != null)
            {
                ui.Open(expansionData);
            }
            else
            {
                Debug.LogWarning("[ExpansionSign] No se encontró ExpansionUI en la escena.");
            }
        }

        #endregion

        public void OnExpansionPurchased()
        {
            isPurchased = true;

            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }

            if (purchaseParticles != null)
            {
                purchaseParticles.Play();
            }

            // Animate scale shrink and disable
            StartCoroutine(DisappearRoutine());
        }

        private System.Collections.IEnumerator DisappearRoutine()
        {
            float elapsed = 0f;
            float duration = 0.5f;
            Vector3 startScale = transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
