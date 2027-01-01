using System.Collections;
using UnityEngine;
using VillaDelChef.Interaction;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Punto de entrada físico en la puerta de cada tienda comercial de la villa.
    /// Abre la puerta visualmente, espera un instante y carga la escena interior.
    /// </summary>
    public class ShopDoorTrigger : MonoBehaviour, IInteractable
    {
        [Header("Shop Identity")]
        public string shopID = "shop_elena";
        public string shopName = "Verdulería de Elena";
        public string npcID = "npc_elena";

        [Header("Door Presentation")]
        [Tooltip("Sprite de puerta cerrada visible en la fachada.")]
        public SpriteRenderer closedDoorVisual;
        [Tooltip("Sprite de puerta abierta que se muestra brevemente antes de entrar.")]
        public SpriteRenderer openDoorVisual;
        [Min(0f)] public float openDoorLeadTime = 0.25f;
        [Min(0.01f)] public float openDoorScaleTime = 0.14f;
        [Min(0f)] public float entryGraceSeconds = 0.6f;

        [Header("Return Position")]
        [Tooltip("Desplazamiento desde la puerta hacia la calle. Debe quedar fuera del trigger.")]
        public Vector3 returnOffset = new Vector3(0f, -1.6f, 0f);

        public string InteractionPrompt => $"Entrar a {shopName}\n[Tocar]";
        public bool CanInteract
        {
            get
            {
                VendorBuilding vendor = GetComponentInParent<VendorBuilding>();
                return !isTransitioning && !ShopTransitionManager.IsTransitioning &&
                       (vendor == null || vendor.CanInteract);
            }
        }

        private bool isTransitioning;
        private Vector3 closedDoorScale;
        private Coroutine entryRoutine;
        private Vector3? regresoFrente;
        private float enabledAtTime;

        private void OnEnable()
        {
            enabledAtTime = Time.time;
        }

        private void Awake()
        {
            if (closedDoorVisual != null)
            {
                closedDoorVisual.enabled = true;
            }
            if (openDoorVisual != null)
            {
                closedDoorScale = openDoorVisual.transform.localScale;
                openDoorVisual.enabled = false;
            }
        }

        public void Interact()
        {
            BeginEntry();
        }

        /// <summary>
        /// Usado por VendorBuilding para reutilizar exactamente la misma
        /// apertura visual y el mismo punto de retorno que la entrada automática.
        /// </summary>
        public void EnterFromInteraction()
        {
            BeginEntry();
        }

        /// <summary>Entrar por la puerta dibujada en la fachada: al salir se vuelve a ese mismo lugar.</summary>
        public void EnterFromFront(Vector3 regresoMundo)
        {
            if (entryRoutine != null || isTransitioning) return;
            regresoFrente = regresoMundo;
            BeginEntry();
            if (entryRoutine == null) regresoFrente = null;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (Time.time - enabledAtTime < entryGraceSeconds) return;
            if (collision != null && collision.CompareTag("Player"))
            {
                BeginEntry();
            }
        }

        private void BeginEntry()
        {
            if (isTransitioning || ShopTransitionManager.IsTransitioning) return;
            VendorBuilding vendor = GetComponentInParent<VendorBuilding>();
            if (vendor != null && !vendor.CanInteract)
            {
                if (!vendor.IsTradingOpen) vendor.ShowClosedFeedback();
                else if (!vendor.IsLevelUnlocked) vendor.ShowLockedFeedback();
                return;
            }
            if (entryRoutine != null) return;
            entryRoutine = StartCoroutine(OpenDoorAndEnter());
        }

        private IEnumerator OpenDoorAndEnter()
        {
            isTransitioning = true;
            yield return ShowOpenDoor();

            if (openDoorLeadTime > 0f)
            {
                yield return new WaitForSecondsRealtime(openDoorLeadTime);
            }

            Vector3 returnPosition = transform.parent != null
                ? transform.parent.position + returnOffset
                : transform.position + returnOffset;
            if (regresoFrente.HasValue) returnPosition = regresoFrente.Value;
            regresoFrente = null;
            bool started = ShopTransitionManager.EnterShop(shopID, shopName, npcID, returnPosition);
            if (!started)
            {
                ResetDoor();
            }

            entryRoutine = null;
        }

        private IEnumerator ShowOpenDoor()
        {
            if (closedDoorVisual != null) closedDoorVisual.enabled = false;
            if (openDoorVisual == null) yield break;

            openDoorVisual.enabled = true;
            Vector3 targetScale = closedDoorScale == Vector3.zero
                ? openDoorVisual.transform.localScale
                : closedDoorScale;

            if (openDoorScaleTime <= 0f)
            {
                openDoorVisual.transform.localScale = targetScale;
                yield break;
            }

            // La puerta se abre en horizontal, como una hoja que gira hacia la calle.
            float elapsed = 0f;
            while (elapsed < openDoorScaleTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / openDoorScaleTime);
                openDoorVisual.transform.localScale = new Vector3(
                    Mathf.Lerp(0.04f, targetScale.x, t),
                    targetScale.y,
                    targetScale.z);
                yield return null;
            }

            openDoorVisual.transform.localScale = targetScale;
        }

        private void ResetDoor()
        {
            isTransitioning = false;
            entryRoutine = null;
            if (closedDoorVisual != null) closedDoorVisual.enabled = true;
            if (openDoorVisual == null) return;
            openDoorVisual.enabled = false;
            if (closedDoorScale != Vector3.zero)
            {
                openDoorVisual.transform.localScale = closedDoorScale;
            }
        }
    }
}
