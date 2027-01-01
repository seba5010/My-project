using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Componente modular y reutilizable para representar los puestos y locales físicos
    /// de los comerciantes especializados de la villa en el mundo 2D.
    /// </summary>
    public class VendorBuilding : MonoBehaviour, IInteractable
    {
        [Header("Shop Identity")]
        public string shopID = "shop_default";
        public string shopName = "Puesto Comercial";
        public NPCSO npcData;
        public int unlockLevelRequirement = 1;

        [Header("Grid & Footprint")]
        public Vector2Int gridPosition;
        public int sizeX = 3;
        public int sizeY = 2;

        [Header("Visual Components")]
        public SpriteRenderer stallRenderer;
        public NPCController associatedNPC;
        public GameObject floatingSign;
        public TextMesh signTextMesh;

        [Header("Door Entry")]
        [Tooltip("Disparador de proximidad de la puerta. Si falta, se busca en los hijos.")]
        public ShopDoorTrigger doorTrigger;
        [HideInInspector] public Vector2 cityStreetNormal;

        public string InteractionPrompt => IsTradingOpen ? $"🏪 {shopName}\n[Tocar para Entrar]" : $"🏪 {shopName}\n[Cerrado por horario]";
        public bool IsLevelUnlocked => VillaDelChef.Progression.ProgressionManager.Instance == null ||
            VillaDelChef.Progression.ProgressionManager.Instance.CurrentLevel >= unlockLevelRequirement;
        public bool IsTradingOpen => GetComponent<VendorScheduleController>() == null ||
            GetComponent<VendorScheduleController>().IsTradingOpen;
        public bool CanInteract => IsLevelUnlocked && IsTradingOpen;


        private void OnEnable()
        {
            // Existing scene objects receive the schedule without requiring a scene rewrite.
            if (Application.isPlaying && GetComponent<VendorScheduleController>() == null)
                gameObject.AddComponent<VendorScheduleController>();
            if (Application.isPlaying && stallRenderer != null && stallRenderer.sprite != null &&
                stallRenderer.sprite.bounds.size.y >= 3f)
                ConfigureStorefrontColliders();
            RefreshUnlockState();
            GameEvents.OnLevelUp += HandleLevelUp;
        }

        private void OnDisable()
        {
            GameEvents.OnLevelUp -= HandleLevelUp;
        }

        private void HandleLevelUp(int newLevel)
        {
            RefreshUnlockState();
        }

        public void ShowClosedFeedback()
        {
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"🏪 {shopName}: cerrado por horario", transform.position + Vector3.up * 1.5f,
                new Color(0.2f, 0.3f, 0.35f));
        }

        public void ShowLockedFeedback()
        {
            int req = unlockLevelRequirement;
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"🔒 Se desbloquea en Nivel {req}", transform.position + Vector3.up * 1.5f, Color.yellow);
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
        }

        public void RefreshUnlockState()
        {
            bool unlocked = IsLevelUnlocked;
            Color tint = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.95f);
            if (stallRenderer != null) stallRenderer.color = tint;
            if (associatedNPC != null && associatedNPC.characterRenderer != null)
            {
                associatedNPC.characterRenderer.color = tint;
            }
            if (floatingSign != null)
            {
                SpriteRenderer signSR = floatingSign.GetComponent<SpriteRenderer>();
                if (signSR != null)
                {
                    signSR.color = tint;
                }
                var tm = floatingSign.GetComponentInChildren<TextMesh>();
                if (tm != null)
                {
                    // El letrero pixel art autónomo ya exhibe el título, nombre e icono del rubro
                    tm.text = "";
                }
            }
        }

        private string GetShortCategoryTitle()
        {
            if (shopID.Contains("condimento") || shopID.Contains("amaro")) return "Especias";
            if (shopID.Contains("bruno")) return "Carnicería";
            if (shopID.Contains("elena")) return "Huerto";
            if (shopID.Contains("tomas")) return "Panadería";
            if (shopID.Contains("lucas")) return "Carpintería";
            if (shopID.Contains("marina")) return "Pescadería";
            if (shopID.Contains("sofia")) return "Quesería";
            if (shopID.Contains("amelia")) return "Bazar";
            return "Puesto";
        }

        public void Interact()
        {
            if (!IsTradingOpen) { ShowClosedFeedback(); return; }
            if (!IsLevelUnlocked)
            {
                ShowLockedFeedback();
                return;
            }

            // Permite ingresar a la tienda interior en 04_ShopInterior
            EnterShopInterior();
        }

        public void EnterShopInterior()
        {
            if (doorTrigger == null)
            {
                doorTrigger = GetComponentInChildren<ShopDoorTrigger>(true);
            }

            if (doorTrigger != null)
            {
                doorTrigger.EnterFromInteraction();
                return;
            }

            string npcId = (associatedNPC != null ? (associatedNPC.npcData != null ? associatedNPC.npcData.npcID : null) : null) ?? (npcData != null ? npcData.npcID : "npc_elena");
            Vector3 exteriorPos = transform.position + new Vector3(0f, -1.6f, 0f);
            ShopTransitionManager.EnterShop(shopID, shopName, npcId, exteriorPos);
        }

        public void OpenQuickTrade()
        {
            if (associatedNPC != null && associatedNPC.npcData != null)
            {
                associatedNPC.OpenVendorInterface();
            }
            else if (VendorUI.Instance != null && npcData != null)
            {
                if (associatedNPC == null)
                {
                    associatedNPC = gameObject.GetComponent<NPCController>();
                    if (associatedNPC == null) associatedNPC = gameObject.AddComponent<NPCController>();
                    associatedNPC.npcData = npcData;
                }
                associatedNPC.OpenVendorInterface();
            }
            else if (MarketUI.Instance != null)
            {
                MarketUI.Instance.Open();
            }
        }

        public void Setup(string id, string name, NPCSO npc, Vector2Int gridPos, Sprite stallSprite, int minLevel = 1)
        {
            shopID = id;
            shopName = name;
            npcData = npc;
            gridPosition = gridPos;
            unlockLevelRequirement = minLevel;

            if (stallRenderer == null)
            {
                stallRenderer = GetComponent<SpriteRenderer>();
                if (stallRenderer == null)
                {
                    stallRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }
            if (stallSprite != null) stallRenderer.sprite = stallSprite;
            stallRenderer.sortingOrder = 5;

            // Box collider for 2D interaction
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider2D>();
            }
            Bounds visualBounds = stallRenderer != null && stallRenderer.sprite != null
                ? stallRenderer.sprite.bounds
                : new Bounds(Vector3.zero, new Vector3(sizeX, sizeY, 0f));

            if (visualBounds.size.y >= 3.0f)
            {
                ConfigureStorefrontColliders();
            }
            else
            {
                // Puesto de feria o carrito bajo: colisionador en la base del mostrador
                float colliderWidth = Mathf.Min(sizeX * 0.78f, visualBounds.size.x * 0.82f);
                float colliderHeight = Mathf.Min(0.72f, visualBounds.size.y * 0.22f);
                col.size = new Vector2(Mathf.Max(0.8f, colliderWidth), Mathf.Max(0.35f, colliderHeight));
                col.offset = new Vector2(visualBounds.center.x,
                    visualBounds.min.y + col.size.y * 0.5f + 0.06f);
            }

            // Register occupancy in GridManager using a static GridObject so furniture cannot be placed on top and footprint unregisters cleanly
            GridObject gridObj = GetComponent<GridObject>();
            if (gridObj == null)
            {
                gridObj = gameObject.AddComponent<GridObject>();
            }
            gridObj.SetupStatic(gridPosition, sizeX, sizeY, true);

            // Spawn or configure NPC character attached to building
            if (npcData != null && associatedNPC == null)
            {
                GameObject npcGO = new GameObject($"NPC_{npcData.npcName}");
                npcGO.transform.SetParent(transform, false);
                npcGO.transform.localPosition = new Vector3(-0.6f, -0.5f, 0f);

                SpriteRenderer npcSR = npcGO.AddComponent<SpriteRenderer>();
                npcSR.sortingOrder = 7;
                Sprite worldSpr = npcData.GetWorldSprite();
                npcSR.sprite = worldSpr;
                if (worldSpr != null)
                {
                    float currentHeight = worldSpr.rect.height / worldSpr.pixelsPerUnit;
                    if (currentHeight > 0.05f)
                    {
                        float scale = Characters.CharacterAppearanceController.TargetWorldHeight / currentHeight;
                        npcGO.transform.localScale = new Vector3(scale, scale, 1f);
                    }
                }

                BoxCollider2D npcCol = npcGO.AddComponent<BoxCollider2D>();
                float sx = Mathf.Max(0.005f, Mathf.Abs(npcGO.transform.localScale.x));
                float sy = Mathf.Max(0.005f, Mathf.Abs(npcGO.transform.localScale.y));
                npcCol.size = new Vector2(0.8f / sx, 1.2f / sy);
                npcCol.isTrigger = true;

                associatedNPC = npcGO.AddComponent<NPCController>();
                associatedNPC.npcData = npcData;
                associatedNPC.characterRenderer = npcSR;
            }

            // Setup floating 3D text / sign
            CreateFloatingSign();
            RefreshUnlockState();
        }

        /// <summary>Returns the doorway region in facade-local world units.</summary>
        public Bounds GetDoorOpeningBounds()
        {
            Bounds facade = stallRenderer != null && stallRenderer.sprite != null
                ? stallRenderer.sprite.bounds
                : new Bounds(Vector3.zero, new Vector3(4f, 5f, 0f));

            const float leftFraction = 0.625f;
            const float rightFraction = 0.925f;
            const float bottomFraction = 0.225f;
            const float topFraction = 0.8125f;
            float left = facade.min.x + facade.size.x * leftFraction;
            float right = facade.min.x + facade.size.x * rightFraction;
            float bottom = facade.min.y + facade.size.y * bottomFraction;
            float top = facade.min.y + facade.size.y * topFraction;
            return new Bounds(
                new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f),
                new Vector3(right - left, top - bottom, 0f));
        }

        /// <summary>Blocks the facade walls while leaving the actual doorway open.</summary>
        public void ConfigureStorefrontColliders()
        {
            if (stallRenderer == null) stallRenderer = GetComponent<SpriteRenderer>();
            if (stallRenderer == null || stallRenderer.sprite == null) return;

            // En el damero la puerta es un trigger en el borde inferior de la puerta dibujada de la fachada.
            // La raíz conserva la caja sólida R21 y se apaga cualquier dibujo duplicado de puerta.
            if (cityStreetNormal != Vector2.zero)
            {
                foreach (string segment in new[] { "FacadeBlock_Left", "FacadeBlock_Right", "FacadeBlock_Lintel" })
                {
                    var legacy = transform.Find(segment);
                    if (legacy != null) legacy.gameObject.SetActive(false);
                }
                Bounds cityOpening = GetDoorOpeningBounds();
                EnsureDoorTrigger(cityOpening);
                doorTrigger.transform.localPosition = new Vector3(cityOpening.center.x, 0f, 0f);
                doorTrigger.returnOffset = new Vector3(cityOpening.center.x, -1.25f, 0f);
                var trigger = doorTrigger.GetComponent<BoxCollider2D>();
                trigger.size = new Vector2(Mathf.Min(cityOpening.size.x, 1.2f), 0.9f);
                trigger.offset = new Vector2(0f, -0.45f);
                DisableDuplicateDoorVisuals(doorTrigger);
                return;
            }

            Bounds facade = stallRenderer.sprite.bounds;
            if (facade.size.y < 3f)
            {
                BoxCollider2D stallCollider = GetComponent<BoxCollider2D>();
                if (stallCollider == null) stallCollider = gameObject.AddComponent<BoxCollider2D>();
                float width = Mathf.Min(sizeX * 0.78f, facade.size.x * 0.82f);
                float height = Mathf.Min(0.72f, facade.size.y * 0.22f);
                stallCollider.enabled = true;
                stallCollider.isTrigger = false;
                stallCollider.size = new Vector2(Mathf.Max(0.8f, width), Mathf.Max(0.35f, height));
                stallCollider.offset = new Vector2(facade.center.x,
                    facade.min.y + stallCollider.size.y * 0.5f + 0.06f);
                return;
            }

            // Desactivar siempre el colisionador monolítico raíz para no bloquear el vano de la puerta
            BoxCollider2D facadeCollider = GetComponent<BoxCollider2D>();
            if (facadeCollider != null)
            {
                facadeCollider.enabled = false;
            }

            Bounds opening = GetDoorOpeningBounds();
            float leftEdge = facade.min.x;
            float rightEdge = facade.max.x;
            float openingLeft = opening.min.x;
            float openingRight = opening.max.x;
            float openingTop = opening.max.y;

            SetFacadeBlocker("FacadeBlock_Left", (leftEdge + openingLeft) * 0.5f,
                facade.center.y, openingLeft - leftEdge, facade.size.y);
            SetFacadeBlocker("FacadeBlock_Right", (openingRight + rightEdge) * 0.5f,
                facade.center.y, rightEdge - openingRight, facade.size.y);
            SetFacadeBlocker("FacadeBlock_Lintel", opening.center.x,
                (openingTop + facade.max.y) * 0.5f, opening.size.x, facade.max.y - openingTop);

            EnsureDoorTrigger(opening);
        }

        private static void DisableDuplicateDoorVisuals(ShopDoorTrigger door)
        {
            if (door == null) return;
            if (door.closedDoorVisual != null)
            {
                door.closedDoorVisual.enabled = false;
                door.closedDoorVisual = null;
            }
            if (door.openDoorVisual != null)
            {
                door.openDoorVisual.enabled = false;
                door.openDoorVisual = null;
            }
            foreach (SpriteRenderer sr in door.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr != null) sr.enabled = false;
            }
        }

        private void SetFacadeBlocker(string objectName, float x, float y, float width, float height)
        {
            Transform child = transform.Find(objectName);
            GameObject segment = child != null ? child.gameObject : new GameObject(objectName);
            if (child == null) segment.transform.SetParent(transform, false);
            segment.transform.localPosition = new Vector3(x, y, 0f);
            segment.transform.localRotation = Quaternion.identity;
            segment.transform.localScale = Vector3.one;

            if (segment.GetComponent<StorefrontCollisionSegment>() == null)
                segment.AddComponent<StorefrontCollisionSegment>();
            BoxCollider2D collider = segment.GetComponent<BoxCollider2D>();
            if (collider == null) collider = segment.AddComponent<BoxCollider2D>();
            collider.enabled = width > 0.05f && height > 0.05f;
            collider.isTrigger = false;
            collider.offset = Vector2.zero;
            collider.size = new Vector2(Mathf.Max(0.05f, width), Mathf.Max(0.05f, height));
        }

        private void EnsureDoorTrigger(Bounds opening)
        {
            if (doorTrigger == null) doorTrigger = GetComponentInChildren<ShopDoorTrigger>(true);
            if (doorTrigger == null)
            {
                GameObject door = new GameObject("Entrada_Tienda");
                door.transform.SetParent(transform, false);
                doorTrigger = door.AddComponent<ShopDoorTrigger>();
            }

            doorTrigger.shopID = shopID;
            doorTrigger.shopName = shopName;
            doorTrigger.npcID = associatedNPC != null && associatedNPC.npcData != null
                ? associatedNPC.npcData.npcID
                : (npcData != null ? npcData.npcID : "npc_elena");
            doorTrigger.returnOffset = new Vector3(opening.center.x, opening.min.y - 1.25f, 0f);
            doorTrigger.transform.localPosition = new Vector3(
                opening.center.x,
                opening.min.y + Mathf.Min(0.55f, opening.size.y * 0.22f),
                0f);
            doorTrigger.transform.localRotation = Quaternion.identity;
            doorTrigger.transform.localScale = Vector3.one;

            BoxCollider2D triggerCollider = doorTrigger.GetComponent<BoxCollider2D>();
            if (triggerCollider == null) triggerCollider = doorTrigger.gameObject.AddComponent<BoxCollider2D>();
            triggerCollider.enabled = true;
            triggerCollider.isTrigger = true;
            triggerCollider.offset = new Vector2(0f, -0.2f);
            triggerCollider.size = new Vector2(Mathf.Max(1.4f, opening.size.x), 1.6f);
        }

        public Sprite GetDedicatedSignSprite()
        {
            string lowerId = (shopID ?? "").ToLowerInvariant();
            string path = null;
            if (lowerId.Contains("marina")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_marina.png";
            else if (lowerId.Contains("bruno")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_bruno.png";
            else if (lowerId.Contains("elena")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_elena.png";
            else if (lowerId.Contains("tomas")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_tomas.png";
            else if (lowerId.Contains("amelia")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_amelia.png";
            else if (lowerId.Contains("lucas")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_lucas.png";
            else if (lowerId.Contains("sofia")) path = "Assets/_Projet/Art/Exterior/Signs/sign_stall_sofia.png";

#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(path))
            {
                Sprite s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) return s;
            }
#endif
            return (Resources.Load<Sprite>("Exterior/sign_stall_wood") is var spriteRef && spriteRef != null ? spriteRef
                : Resources.Load<Sprite>("Exterior/sign_wooden_rustic"));
        }

        private void CreateFloatingSign()
        {
            if (floatingSign != null) return;

            floatingSign = new GameObject("Sign_Indicator");
            floatingSign.transform.SetParent(transform, false);
            floatingSign.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            floatingSign.transform.localScale = Vector3.one;

            SpriteRenderer signSR = floatingSign.AddComponent<SpriteRenderer>();
            signSR.sprite = GetDedicatedSignSprite();
            signSR.sortingOrder = 24;
        }


        private void OnMouseDown()
        {
            // TouchInputManager ya procesa el mismo clic en HandleTap. Con ambos activos
            // un solo toque abría la tienda dos veces (MarketUI + VendorUI).
            if (TouchInputManager.Instance != null && TouchInputManager.Instance.isActiveAndEnabled) return;

            if (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                Interact();
            }
        }
    }
}
