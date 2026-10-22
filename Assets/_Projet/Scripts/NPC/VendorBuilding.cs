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

        public string InteractionPrompt => $"🏪 {shopName}\n[Tocar para Comprar]";
        public bool CanInteract
        {
            get
            {
                if (VillaDelChef.Progression.ProgressionManager.Instance != null)
                {
                    return VillaDelChef.Progression.ProgressionManager.Instance.CurrentLevel >= unlockLevelRequirement;
                }
                return true;
            }
        }

        private void OnEnable()
        {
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

        public void ShowLockedFeedback()
        {
            int req = unlockLevelRequirement;
            FloatingTextManager.Instance?.Show($"🔒 Se desbloquea en Nivel {req}", transform.position + Vector3.up * 1.5f, Color.yellow);
            AudioManager.Instance?.PlayButtonClick();
        }

        public void RefreshUnlockState()
        {
            bool unlocked = CanInteract;
            Color tint = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.95f);
            if (stallRenderer != null) stallRenderer.color = tint;
            if (associatedNPC != null && associatedNPC.characterRenderer != null)
            {
                associatedNPC.characterRenderer.color = tint;
            }
            if (floatingSign != null)
            {
                var tm = floatingSign.GetComponentInChildren<TextMesh>();
                if (tm != null)
                {
                    string shortTitle = GetShortCategoryTitle();
                    string specialist = (npcData != null) ? npcData.npcName : "";
                    if (unlocked)
                    {
                        tm.text = string.IsNullOrEmpty(specialist) ? shortTitle : $"{shortTitle}\n{specialist}";
                        tm.color = new Color(0.25f, 0.15f, 0.08f, 1f);
                    }
                    else
                    {
                        tm.text = $"{shortTitle}\n[Nivel {unlockLevelRequirement}]";
                        tm.color = new Color(0.55f, 0.30f, 0.20f, 0.85f);
                    }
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
            if (!CanInteract)
            {
                ShowLockedFeedback();
                return;
            }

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
                VendorUI.Instance.OpenForNPC(associatedNPC);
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
            col.size = new Vector2(sizeX, sizeY + 0.5f);
            col.offset = new Vector2(0f, 0.25f);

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

        private void CreateFloatingSign()
        {
            if (floatingSign != null) return;

            floatingSign = new GameObject("Sign_Indicator");
            floatingSign.transform.SetParent(transform, false);
            floatingSign.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            floatingSign.transform.localScale = Vector3.one;

            // Wooden sign board graphic (Cartel casero de madera artesanal)
            Sprite signBoardSprite = Resources.Load<Sprite>("Exterior/sign_stall_wood");
#if UNITY_EDITOR
            if (signBoardSprite == null)
            {
                signBoardSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Exterior/sign_stall_wood.png")
                               ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Exterior/sign_wooden_rustic.png");
            }
#endif
            if (signBoardSprite != null)
            {
                SpriteRenderer signSR = floatingSign.AddComponent<SpriteRenderer>();
                signSR.sprite = signBoardSprite;
                signSR.sortingOrder = 24;
            }

            // Text on top of the wooden board
            GameObject textChild = new GameObject("SignText");
            textChild.transform.SetParent(floatingSign.transform, false);
            textChild.transform.localPosition = new Vector3(0f, 0.16f, -0.02f);

            TextMesh tm = textChild.AddComponent<TextMesh>();
            Font cozyFont = UIFontHelper.GetCozyFont();
            if (cozyFont != null)
            {
                tm.font = cozyFont;
            }
            tm.fontSize = 26;
            tm.characterSize = 0.016f; // Calibrado exactamente para el área interior de placa de 44x16 px
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.lineSpacing = 0.92f;
            tm.color = new Color(0.25f, 0.15f, 0.08f, 1f);

            MeshRenderer mr = textChild.GetComponent<MeshRenderer>();
            if (cozyFont != null && cozyFont.material != null)
            {
                mr.material = cozyFont.material;
            }
            mr.sortingOrder = 25;
            signTextMesh = tm;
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
