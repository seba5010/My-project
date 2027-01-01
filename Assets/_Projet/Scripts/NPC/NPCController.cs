using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.PlayerInput;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    public class NPCController : MonoBehaviour, IInteractable
    {
        [Header("NPC Data")]
        public NPCSO npcData;
        public VendorController vendorController;

        [Header("Visual Components")]
        public SpriteRenderer characterRenderer;
        public SpriteRenderer shadowRenderer;
        public GameObject talkIndicator;

        private VendorBuilding _parentBuilding;
        public VendorBuilding ParentBuilding
        {
            get
            {
                if (_parentBuilding == null)
                    _parentBuilding = GetComponentInParent<VendorBuilding>();
                return _parentBuilding;
            }
        }

        public string InteractionPrompt
        {
            get
            {
                if (ParentBuilding != null && !ParentBuilding.CanInteract)
                {
                    return $"🔒 Bloqueado (Nivel {ParentBuilding.unlockLevelRequirement})";
                }
                if (ParentBuilding != null)
                {
                    return (npcData != null) ? $"🏪 Entrar a tienda de {npcData.npcName}\n[Tocar]" : "🏪 Entrar a Tienda\n[Tocar]";
                }
                return (npcData != null) ? $"Hablar con {npcData.npcName}" : "Hablar con Comerciante";
            }
        }

        public bool CanInteract
        {
            get
            {
                if (ParentBuilding != null)
                {
                    return ParentBuilding.CanInteract;
                }
                return npcData != null;
            }
        }

        private void Awake()
        {
            if (vendorController == null)
            {
                vendorController = GetComponent<VendorController>();
                if (vendorController == null && npcData != null && npcData.vendorData != null)
                {
                    vendorController = gameObject.AddComponent<VendorController>();
                    vendorController.vendorData = npcData.vendorData;
                }
            }
        }

        private void Start()
        {
            UpdateVisuals();
        }

        public void UpdateVisuals()
        {
            if (npcData == null) return;

            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            Sprite worldSprite = npcData.GetWorldSprite();
            if (characterRenderer != null)
            {
                characterRenderer.sprite = worldSprite;
                characterRenderer.enabled = worldSprite != null;
                characterRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
            }

            if (npcData.GetAnimator() != null)
            {
                Animator anim = GetComponent<Animator>();
                if (anim == null) anim = gameObject.AddComponent<Animator>();
                anim.runtimeAnimatorController = npcData.GetAnimator();
                anim.enabled = worldSprite != null;
            }
            else
            {
                Animator anim = GetComponent<Animator>();
                if (anim != null) anim.enabled = false;
            }

            CalibrateScale();


            if (vendorController != null && npcData.vendorData != null)
            {
                vendorController.vendorData = npcData.vendorData;
            }
        }

        public void Interact()
        {
            if (ParentBuilding != null && !ParentBuilding.CanInteract)
            {
                if (!ParentBuilding.IsTradingOpen) ParentBuilding.ShowClosedFeedback();
                else ParentBuilding.ShowLockedFeedback();
                return;
            }

            // Si el NPC está ubicado en una fachada en la villa exterior,
            // entrar físicamente a su tienda interior.
            if (ParentBuilding != null)
            {
                ParentBuilding.EnterShopInterior();
                return;
            }

            OpenVendorInterface();
        }

        public void OpenVendorInterface()
        {
            if (ParentBuilding != null && !ParentBuilding.CanInteract)
            {
                if (!ParentBuilding.IsTradingOpen) ParentBuilding.ShowClosedFeedback();
                else ParentBuilding.ShowLockedFeedback();
                return;
            }
            if (npcData == null) return;

            if (NPCConversationDialogueUI.Instance != null)
            {
                NPCConversationDialogueUI.Instance.OpenForNPC(this);
            }
            else if (VendorUI.Instance != null)
            {
                VendorUI.Instance.OpenForNPC(this);
            }
            else
            {
                Debug.LogWarning($"[NPCController] VendorUI no encontrado en la escena. Abriendo MarketUI genérico.");
                if (MarketUI.Instance is var marketUIRef && marketUIRef != null) marketUIRef.Open();
            }
        }

        private void OnMouseDown()
        {
            // Evita que el mismo toque se procese aquí y otra vez en TouchInputManager.
            if (TouchInputManager.Instance != null && TouchInputManager.Instance.isActiveAndEnabled) return;

            if (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                Interact();
            }
        }

        private void LateUpdate()
        {
            CalibrateScale();
        }

        /// <summary>
        /// Calibra dinámicamente la escala del NPC para que su altura en unidades de mundo coincida
        /// con la escala humana canónica (~1.20 unidades, idéntica a PlayerAvatar_Chef y Worker_Tomas).
        /// </summary>
        private Sprite _lastCalibratedSprite;
        private float _lastCalibratedScale = -1f;

        public void CalibrateScale()
        {
            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (characterRenderer != null && characterRenderer.sprite != null)
            {
                if (_lastCalibratedSprite == characterRenderer.sprite &&
                    _lastCalibratedScale > 0.005f &&
                    Mathf.Abs(transform.localScale.y - _lastCalibratedScale) <= 0.001f)
                {
                    return;
                }

                float currentHeight = characterRenderer.sprite.rect.height / characterRenderer.sprite.pixelsPerUnit;
                if (currentHeight > 0.05f)
                {
                    float targetHeight = Characters.CharacterAppearanceController.TargetWorldHeight;
                    float desiredScale = targetHeight / currentHeight;
                    if (Mathf.Abs(transform.localScale.y - desiredScale) > desiredScale * 0.04f)
                    {
                        transform.localScale = new Vector3(desiredScale, desiredScale, 1f);
                    }
                    _lastCalibratedSprite = characterRenderer.sprite;
                    _lastCalibratedScale = transform.localScale.y;
                }
            }
        }

        public void EnsureWorldInteractionCollider(Vector2 worldSize, Vector2 worldOffset)
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            float sx = Mathf.Max(0.005f, Mathf.Abs(transform.localScale.x));
            float sy = Mathf.Max(0.005f, Mathf.Abs(transform.localScale.y));
            col.isTrigger = true;
            col.size = new Vector2(worldSize.x / sx, worldSize.y / sy);
            col.offset = new Vector2(worldOffset.x / sx, worldOffset.y / sy);
        }
    }
}
