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
            FloatingTextManager.Instance?.Show($"🏪 {shopName}: cerrado por horario", transform.position + Vector3.up * 1.5f,
                new Color(0.2f, 0.3f, 0.35f));
        }

        public void ShowLockedFeedback()
        {
            int req = unlockLevelRequirement;
            FloatingTextManager.Instance?.Show($"🔒 Se desbloquea en Nivel {req}", transform.position + Vector3.up * 1.5f, Color.yellow);
            AudioManager.Instance?.PlayButtonClick();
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
            if (shopID.Contains("sofia")) return "Botánica";
            if (shopID.Contains("amelia")) return "Equipamiento";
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
            string npcId = associatedNPC?.npcData?.npcID ?? (npcData != null ? npcData.npcID : "npc_elena");
            Vector3 exteriorPos = transform.position + new Vector3(0f, -1.2f, 0f);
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
                // Edificio / local comercial completo: el colisionador cubre la fachada sólida
                // para impedir que el jugador o NPCs atraviesen la estructura física.
                col.size = new Vector2(visualBounds.size.x, visualBounds.size.y);
                col.offset = new Vector2(visualBounds.center.x, visualBounds.center.y);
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
                npcCol.size = new Vector2(0.8f, 1.2f);

                associatedNPC = npcGO.AddComponent<NPCController>();
                associatedNPC.npcData = npcData;
                associatedNPC.characterRenderer = npcSR;
            }

            // Setup floating 3D text / sign
            CreateFloatingSign();
            RefreshUnlockState();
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
            return Resources.Load<Sprite>("Exterior/sign_stall_wood")
                ?? Resources.Load<Sprite>("Exterior/sign_wooden_rustic");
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
