using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class VendorUI : MonoBehaviour
    {
        private static VendorUI _instance;
        public static VendorUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<VendorUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root Elements")]
        public GameObject panelRoot;
        public Button closeButton;

        [Header("NPC Header Elements")]
        public Image npcPortraitImage;
        public Text npcNameText;
        public Text npcRoleText;
        public Text dialogueText;
        public Text restockTimerText;

        [Header("Merchant Narrative (Fase 3-4)")]
        [Tooltip("Línea de vínculo: relación actual (0-10) y capítulo de historia (0-3). Se crea en runtime si falta.")]
        public Text merchantBondText;

        private string currentMerchantID = "";

        [Header("Catalog Container")]
        public Transform itemsContainer;
        public GameObject itemCardPrefab;

        private NPCController currentNPC;
        private VendorController currentVendor;
        private float timerTick = 0f;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnMerchantRelationshipChanged -= HandleMerchantRelationshipChanged;
            if (_instance == this) _instance = null;
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnMerchantRelationshipChanged += HandleMerchantRelationshipChanged;
        }

        private void HandleCoinsChanged(int coins)
        {
            if (IsOpen())
            {
                UpdateCatalogInteractability();
            }
        }

        private void HandleMerchantRelationshipChanged(string merchantID, int newLevel)
        {
            if (!IsOpen() || string.IsNullOrEmpty(currentMerchantID)) return;
            if (!string.Equals(merchantID, currentMerchantID, System.StringComparison.OrdinalIgnoreCase)) return;
            PopulateHeader();
            PopulateCatalog();
        }

        public void EnsureLayoutIntegrity()
        {
            if (panelRoot == null)
            {
                if (closeButton != null) closeButton.gameObject.SetActive(false);
                return;
            }
            Transform root = panelRoot.transform;

            // 0. Marco y fondo exterior de madera para la ventana modal
            Image rootImg = root.GetComponent<Image>();
            if (rootImg != null)
            {
                if (rootImg.sprite == null)
                {
                    rootImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef
                                  : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice"));
                }
                if (rootImg.sprite != null)
                {
                    rootImg.type = Image.Type.Sliced;
                }
                rootImg.color = new Color(0.25f, 0.18f, 0.13f, 0.98f);
            }

            // 1. Close Button top-right anchor
            if (closeButton == null)
            {
                closeButton = (root.Find("CloseBtn") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            }

            if (closeButton == null && panelRoot.activeInHierarchy)
            {
                GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeBtnObj.transform.SetParent(root, false);
                closeButton = closeBtnObj.GetComponent<Button>();
            }

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
                closeButton.interactable = true;
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);

                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null)
                {
                    closeRt.anchorMin = new Vector2(1f, 1f);
                    closeRt.anchorMax = new Vector2(1f, 1f);
                    closeRt.pivot = new Vector2(1f, 1f);
                    closeRt.sizeDelta = new Vector2(50f, 50f);
                    closeRt.anchoredPosition = new Vector2(-12f, -12f);
                }

                Image img = closeButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite == null)
                    {
                        img.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                  : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger"));
                    }
                    if (img.sprite != null) img.type = Image.Type.Sliced;
                    else img.enabled = false;
                    img.color = new Color(0.92f, 0.25f, 0.25f, 1f);
                    img.raycastTarget = true;
                }

                Text txt = closeButton.GetComponentInChildren<Text>();
                if (txt == null)
                {
                    GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
                    tObj.transform.SetParent(closeButton.transform, false);
                    RectTransform trt = tObj.GetComponent<RectTransform>();
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = Vector2.zero;
                    trt.offsetMax = Vector2.zero;
                    txt = tObj.GetComponent<Text>();
                    Shadow sh = tObj.GetComponent<Shadow>();
                    sh.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
                    sh.effectDistance = new Vector2(1.5f, -1.5f);
                }

                UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);
                if (txt != null)
                {
                    txt.text = "✕";
                    UIFontHelper.ApplyCozyStyle(txt, 22, Color.white, true);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }

            // 2. Portrait top-left con marco decorativo de madera
            Transform frameTr = root.Find("NpcPortraitBackdrop");
            if (frameTr == null)
            {
                GameObject fObj = new GameObject("NpcPortraitBackdrop", typeof(RectTransform), typeof(Image));
                fObj.transform.SetParent(root, false);
                frameTr = fObj.transform;
                frameTr.SetSiblingIndex(0);
            }
            if (frameTr != null)
            {
                RectTransform fRT = frameTr.GetComponent<RectTransform>();
                fRT.anchorMin = new Vector2(0f, 1f);
                fRT.anchorMax = new Vector2(0f, 1f);
                fRT.pivot = new Vector2(0f, 1f);
                fRT.sizeDelta = new Vector2(74f, 74f);
                fRT.anchoredPosition = new Vector2(21f, -13f);
                Image fImg = frameTr.GetComponent<Image>();
                fImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_wood") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                           : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
                if (fImg.sprite != null) fImg.type = Image.Type.Sliced;
                fImg.color = new Color(0.48f, 0.34f, 0.22f, 1f);
                fImg.raycastTarget = false;
            }

            if (npcPortraitImage == null)
            {
                Transform pTr = (root.Find("NpcPortrait") is var transformRef2 && transformRef2 != null ? transformRef2 : root.Find("Portrait"));
                if (pTr != null) npcPortraitImage = pTr.GetComponent<Image>();
            }
            if (npcPortraitImage == null)
            {
                GameObject pObj = new GameObject("NpcPortrait", typeof(RectTransform), typeof(Image));
                pObj.transform.SetParent(root, false);
                npcPortraitImage = pObj.GetComponent<Image>();
            }
            if (npcPortraitImage != null)
            {
                RectTransform vpRT = npcPortraitImage.rectTransform;
                vpRT.anchorMin = new Vector2(0f, 1f);
                vpRT.anchorMax = new Vector2(0f, 1f);
                vpRT.pivot = new Vector2(0f, 1f);
                vpRT.sizeDelta = new Vector2(68f, 68f);
                vpRT.anchoredPosition = new Vector2(24f, -16f);
                npcPortraitImage.preserveAspect = true;
                npcPortraitImage.color = Color.white;
                npcPortraitImage.raycastTarget = false;
            }

            // 3. Name & Role (beside portrait)
            if (npcNameText == null)
            {
                Transform nTr = (root.Find("NpcName") is var transformRef3 && transformRef3 != null ? transformRef3 : root.Find("NameText"));
                if (nTr != null) npcNameText = nTr.GetComponent<Text>();
            }
            if (npcNameText == null)
            {
                GameObject nObj = new GameObject("NpcName", typeof(RectTransform), typeof(Text));
                nObj.transform.SetParent(root, false);
                npcNameText = nObj.GetComponent<Text>();
            }
            if (npcNameText != null)
            {
                UIFontHelper.ApplyCozyStyle(npcNameText, 22, new Color(1f, 0.92f, 0.50f), true);
                RectTransform nRT = npcNameText.rectTransform;
                nRT.anchorMin = new Vector2(0f, 1f);
                nRT.anchorMax = new Vector2(0f, 1f);
                nRT.pivot = new Vector2(0f, 1f);
                nRT.anchoredPosition = new Vector2(105f, -14f);
                nRT.sizeDelta = new Vector2(260f, 30f);
                npcNameText.alignment = TextAnchor.MiddleLeft;
                npcNameText.raycastTarget = false;
            }

            if (npcRoleText == null)
            {
                Transform rTr = (root.Find("NpcRole") is var transformRef4 && transformRef4 != null ? transformRef4 : root.Find("RoleText"));
                if (rTr != null) npcRoleText = rTr.GetComponent<Text>();
            }
            if (npcRoleText == null)
            {
                GameObject rObj = new GameObject("NpcRole", typeof(RectTransform), typeof(Text));
                rObj.transform.SetParent(root, false);
                npcRoleText = rObj.GetComponent<Text>();
            }
            if (npcRoleText != null)
            {
                UIFontHelper.ApplyCozyStyle(npcRoleText, 14, new Color(0.85f, 0.90f, 0.95f), false);
                RectTransform rRT = npcRoleText.rectTransform;
                rRT.anchorMin = new Vector2(0f, 1f);
                rRT.anchorMax = new Vector2(0f, 1f);
                rRT.pivot = new Vector2(0f, 1f);
                rRT.anchoredPosition = new Vector2(105f, -44f);
                rRT.sizeDelta = new Vector2(260f, 22f);
                npcRoleText.alignment = TextAnchor.MiddleLeft;
                npcRoleText.raycastTarget = false;
            }

            // 4. Banner para Diálogo & Temporizador
            Transform bubbleTr = root.Find("DialogueBanner");
            if (bubbleTr == null)
            {
                GameObject bObj = new GameObject("DialogueBanner", typeof(RectTransform), typeof(Image));
                bObj.transform.SetParent(root, false);
                bubbleTr = bObj.transform;
                bubbleTr.SetSiblingIndex(1);
            }
            if (bubbleTr != null)
            {
                RectTransform bRT = bubbleTr.GetComponent<RectTransform>();
                bRT.anchorMin = new Vector2(0f, 1f);
                bRT.anchorMax = new Vector2(0f, 1f);
                bRT.pivot = new Vector2(0f, 1f);
                bRT.sizeDelta = new Vector2(414f, 86f);
                bRT.anchoredPosition = new Vector2(370f, -12f);
                Image bImg = bubbleTr.GetComponent<Image>();
                bImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                           : Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"));
                if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
                bImg.color = new Color(0.16f, 0.12f, 0.08f, 0.90f);
                bImg.raycastTarget = false;
            }

            if (dialogueText == null)
            {
                Transform dTr = (root.Find("DialogueText") is var transformRef5 && transformRef5 != null ? transformRef5 : root.Find("GreetingText"));
                if (dTr != null) dialogueText = dTr.GetComponent<Text>();
            }
            if (dialogueText == null)
            {
                GameObject dObj = new GameObject("DialogueText", typeof(RectTransform), typeof(Text));
                dObj.transform.SetParent(root, false);
                dialogueText = dObj.GetComponent<Text>();
            }
            if (dialogueText != null)
            {
                UIFontHelper.ApplyCozyStyle(dialogueText, 14, new Color(0.96f, 0.94f, 0.88f), false);
                // Los saludos de varios parrafos se desplazan sin cubrir el temporizador.
                var viewport = bubbleTr.Find("GreetingViewport")?.GetComponent<ScrollRect>();
                if (viewport == null)
                {
                    var view = new GameObject("GreetingViewport", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
                    view.transform.SetParent(bubbleTr, false);
                    viewport = view.GetComponent<ScrollRect>();
                }
                var viewRT = (RectTransform)viewport.transform;
                viewRT.anchorMin = viewRT.anchorMax = viewRT.pivot = Vector2.up;
                viewRT.anchoredPosition = new Vector2(10f, -4f);
                viewRT.sizeDelta = new Vector2(394f, 58f);
                RectTransform dRT = dialogueText.rectTransform;
                dRT.SetParent(viewRT, false);
                dRT.anchorMin = dRT.pivot = Vector2.up;
                dRT.anchorMax = Vector2.one;
                dRT.sizeDelta = dRT.anchoredPosition = Vector2.zero;
                dialogueText.alignment = TextAnchor.UpperLeft;
                dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
                dialogueText.verticalOverflow = VerticalWrapMode.Overflow;
                dialogueText.resizeTextForBestFit = false;
                dialogueText.raycastTarget = true;
                var fitter = dialogueText.GetComponent<ContentSizeFitter>();
                if (fitter == null) fitter = dialogueText.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                viewport.horizontal = false;
                viewport.movementType = ScrollRect.MovementType.Clamped;
                viewport.scrollSensitivity = 20f;
                viewport.content = dRT;
                viewport.StopMovement();
            }

            if (restockTimerText == null)
            {
                Transform tTr = (root.Find("RestockTimerText") is var transformRef6 && transformRef6 != null ? transformRef6 : root.Find("TimerText"));
                if (tTr != null) restockTimerText = tTr.GetComponent<Text>();
            }
            if (restockTimerText == null)
            {
                GameObject tObj = new GameObject("RestockTimerText", typeof(RectTransform), typeof(Text));
                tObj.transform.SetParent(root, false);
                restockTimerText = tObj.GetComponent<Text>();
            }
            if (restockTimerText != null)
            {
                UIFontHelper.ApplyCozyStyle(restockTimerText, 14, new Color(1f, 0.82f, 0.35f), true);
                RectTransform tRT = restockTimerText.rectTransform;
                tRT.anchorMin = new Vector2(0f, 1f);
                tRT.anchorMax = new Vector2(0f, 1f);
                tRT.pivot = new Vector2(0f, 1f);
                tRT.anchoredPosition = new Vector2(380f, -74f);
                tRT.sizeDelta = new Vector2(394f, 22f);
                restockTimerText.alignment = TextAnchor.MiddleLeft;
                FitVendorLabel(restockTimerText);
                restockTimerText.raycastTarget = false;
            }

            // 4b. Vínculo narrativo (relación + capítulo) bajo el rol del comerciante
            if (merchantBondText == null)
            {
                Transform bondTr = root.Find("MerchantBondText");
                if (bondTr != null) merchantBondText = bondTr.GetComponent<Text>();
            }
            if (merchantBondText == null)
            {
                GameObject bondObj = new GameObject("MerchantBondText", typeof(RectTransform), typeof(Text));
                bondObj.transform.SetParent(root, false);
                merchantBondText = bondObj.GetComponent<Text>();
            }

            if (merchantBondText != null)
            {
                RectTransform bRT = merchantBondText.rectTransform;
                bRT.anchorMin = new Vector2(0f, 1f);
                bRT.anchorMax = new Vector2(0f, 1f);
                bRT.pivot = new Vector2(0f, 1f);
                bRT.anchoredPosition = new Vector2(105f, -102f);
                bRT.sizeDelta = new Vector2(710f, 48f);
                merchantBondText.alignment = TextAnchor.MiddleLeft;
                merchantBondText.raycastTarget = false;
                UIFontHelper.ApplyCozyStyle(merchantBondText, 14, new Color(1f, 0.72f, 0.82f), true);
                FitVendorLabel(merchantBondText);
            }

            // 5. Scroll View below header (con máscara y margen para no solapar texto)
            Transform scrollTr = root.Find("VendorScroll");
            if (scrollTr == null)
            {
                GameObject sObj = new GameObject("VendorScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
                sObj.transform.SetParent(root, false);
                scrollTr = sObj.transform;
                Image sImg = sObj.GetComponent<Image>();
                sImg.color = new Color(0.10f, 0.08f, 0.06f, 0.55f);
            }

            RectTransform sRT = scrollTr.GetComponent<RectTransform>();
            if (sRT != null)
            {
                sRT.anchorMin = new Vector2(0.025f, 0.03f);
                sRT.anchorMax = new Vector2(0.975f, 0.72f);
                sRT.offsetMin = Vector2.zero;
                sRT.offsetMax = Vector2.zero;
            }

            ScrollRect scrollRect = scrollTr.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
            }

            if (itemsContainer == null)
            {
                Transform contentTr = scrollTr.Find("Content");
                if (contentTr == null)
                {
                    GameObject cObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                    cObj.transform.SetParent(scrollTr, false);
                    contentTr = cObj.transform;

                    VerticalLayoutGroup vlg = cObj.GetComponent<VerticalLayoutGroup>();
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = false;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;
                    vlg.spacing = 8f;
                    vlg.padding = new RectOffset(8, 8, 8, 8);

                    ContentSizeFitter csf = cObj.GetComponent<ContentSizeFitter>();
                    csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

                    RectTransform cRT = cObj.GetComponent<RectTransform>();
                    cRT.anchorMin = new Vector2(0f, 1f);
                    cRT.anchorMax = new Vector2(1f, 1f);
                    cRT.pivot = new Vector2(0.5f, 1f);
                    cRT.sizeDelta = new Vector2(0f, 0f);
                }
                itemsContainer = contentTr;
                if (scrollRect != null) scrollRect.content = itemsContainer as RectTransform;
            }

            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void Update()
        {
            if (IsOpen() && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Close();
                return;
            }

            if (IsOpen() && currentVendor != null && restockTimerText != null)
            {
                timerTick += Time.deltaTime;
                if (timerTick >= 1f)
                {
                    timerTick = 0f;
                    if (currentVendor is ChefMatiasVendorController)
                    {
                        int currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
                        int daysLeft = 7 - ((currentDay - 1) % 7);
                        if (daysLeft != lastRestockDaysLeft)
                        {
                            lastRestockDaysLeft = daysLeft;
                            restockTimerText.text = $"Rotación de recetas: faltan {daysLeft} días";
                        }
                    }
                    else
                    {
                        long remaining = currentVendor.GetRemainingRestockSeconds();
                        if (remaining != lastRestockSeconds)
                        {
                            lastRestockSeconds = remaining;
                            long minutes = remaining / 60;
                            long seconds = remaining % 60;
                            restockTimerText.text = $"Reabastecimiento en: {minutes:D2}:{seconds:D2}";
                        }
                    }
                }
            }
        }

        public bool IsOpen()
        {
            // panelRoot puede ser un hijo del GameObject que contiene este componente.
            // gameObject.activeSelf no representa el estado del panel y hacía que
            // el modal pareciera abierto estando cerrado.
            if (panelRoot != null) return panelRoot.activeInHierarchy;
            return gameObject.activeInHierarchy;
        }

        private int lastRestockDaysLeft = -1;
        private long lastRestockSeconds = long.MinValue;

        public void OpenForNPC(NPCController npc)
        {
            if (npc == null || npc.npcData == null) return;

            // Nunca dejar dos tiendas abiertas a la vez: un clic en un puesto no debe
            // apilar el mercado genérico detrás del catálogo del comerciante.
            if (MarketUI.Instance != null) MarketUI.Instance.Close();

            EnsureLayoutIntegrity();

            currentNPC = npc;
            currentVendor = npc.vendorController;
            lastRestockDaysLeft = -1;
            lastRestockSeconds = long.MinValue;
            if (currentVendor == null && npc.npcData.vendorData != null)
            {
                currentVendor = npc.gameObject.AddComponent<VendorController>();
                currentVendor.vendorData = npc.npcData.vendorData;
            }

            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);

            PopulateHeader();
            PopulateCatalog();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
            currentNPC = null;
            currentVendor = null;
            currentMerchantID = "";
            lastRestockDaysLeft = -1;
            lastRestockSeconds = long.MinValue;
        }

        /// <summary>
        /// Resuelve el merchantID canónico ("elena", "bruno", ...) del NPC abierto:
        /// characterReference → npcID ("npc_elena") → vendorID ("vendor_elena").
        /// </summary>
        private string ResolveMerchantID(NPCSO data)
        {
            if (data == null) return "";

            if (data.characterReference != null && !string.IsNullOrEmpty(data.characterReference.characterID))
            {
                return data.characterReference.characterID.ToLowerInvariant();
            }

            string npcID = data.npcID;
            if (!string.IsNullOrEmpty(npcID))
            {
                return (npcID.StartsWith("npc_") ? npcID.Substring(4) : npcID).ToLowerInvariant();
            }

            if (data.vendorData != null && !string.IsNullOrEmpty(data.vendorData.vendorID))
            {
                string vendorID = data.vendorData.vendorID;
                return (vendorID.StartsWith("vendor_") ? vendorID.Substring(7) : vendorID).ToLowerInvariant();
            }

            return "";
        }

        private void PopulateHeader()
        {
            if (currentNPC == null || currentNPC.npcData == null) return;

            var data = currentNPC.npcData;
            currentMerchantID = ResolveMerchantID(data);

            if (npcNameText != null) npcNameText.text = data.npcName;
            if (npcRoleText != null) npcRoleText.text = string.IsNullOrEmpty(data.roleTitle) ? "Comerciante de la Villa" : data.roleTitle;

            // Fase 3-5: saludo con línea autoral por actitud + saludos por relación (3/5/8)
            string greeting = data.greetingDialogue;
            int relationship = 0;
            int chapter = 0;
            if (!string.IsNullOrEmpty(currentMerchantID))
            {
                // VDC-L3-04: relación y capítulo desde la fuente única (QuestManager / guardado).
                relationship = MerchantBenefitsService.GetRelationshipLevel(currentMerchantID);
                chapter = MerchantBenefitsService.GetStoryChapter(currentMerchantID);

                if (DialogueManager.Instance != null)
                {
                    greeting = DialogueManager.Instance.GetMerchantDialogue(currentMerchantID, greeting, relationship);
                }
            }
            else if (currentVendor != null)
            {
                relationship = currentVendor.GetActiveRelationshipLevel();
            }

            if (currentVendor is ChefMatiasVendorController matias)
            {
                greeting = matias.GetCurrentDialogue();
                if (ContextualTutorialManager.Instance is var contextualTutorialManagerRef && contextualTutorialManagerRef != null) contextualTutorialManagerRef.TriggerChefMatiasTutorial();
            }

            if (dialogueText != null) dialogueText.text = greeting;

            // Vínculo narrativo y beneficio comercial (VDC-L3-04): relación, descuento y capítulo
            if (merchantBondText != null)
            {
                if (!string.IsNullOrEmpty(currentMerchantID))
                {
                    merchantBondText.gameObject.SetActive(true);
                    MerchantBenefitInfo benefit = MerchantBenefitsService.GetBenefitInfo(currentMerchantID);
                    string chapterLabel = chapter >= 3 ? "historia completa 💮" : $"capítulo {chapter}/3";
                    string relationshipLine = FormatRelationshipBenefitLine(relationship, benefit.discountPercent, chapterLabel);
                    string arcLine = MerchantBenefitsService.FormatArcBenefit(benefit);
                    merchantBondText.text = string.IsNullOrEmpty(arcLine) ? relationshipLine : relationshipLine + "\n" + arcLine;
                }
                else
                {
                    merchantBondText.gameObject.SetActive(false);
                }
            }

            if (npcPortraitImage != null)
            {
                if (data.portrait != null)
                {
                    npcPortraitImage.gameObject.SetActive(true);
                    npcPortraitImage.sprite = data.portrait;
                }
                else if (data.worldSprite != null)
                {
                    npcPortraitImage.gameObject.SetActive(true);
                    npcPortraitImage.sprite = data.worldSprite;
                }
                else
                {
                    Sprite vPortrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(data.npcID ?? data.npcName);
                    if (vPortrait != null)
                    {
                        npcPortraitImage.gameObject.SetActive(true);
                        npcPortraitImage.sprite = vPortrait;
                    }
                    else
                    {
                        npcPortraitImage.gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// VDC-L3-04: formatea la línea visible de relación y descuento en VendorUI.
        /// </summary>
        public static string FormatRelationshipBenefitLine(int relationshipLevel, int discountPercent, string chapterLabel = null)
        {
            int clampedLevel = Mathf.Max(0, relationshipLevel);
            int clampedDiscount = Mathf.Clamp(discountPercent, 0, VendorController.MaxRelationshipDiscountPercent);
            string baseLine = $"Relación: nivel {clampedLevel} - descuento {clampedDiscount}%";
            return string.IsNullOrEmpty(chapterLabel) ? baseLine : $"{baseLine}  ·  📖 {chapterLabel}";
        }

        /// <summary>
        /// VDC-L2-04: formatea el motivo de bloqueo de una misión de arco, asegurando el texto
        /// "Disponible en nivel N" cuando QuestManager.CanAcceptArcQuest bloquea por nivel.
        /// </summary>
        public static string FormatArcLockReason(QuestSO quest, string reason, out bool isLevelLocked)
        {
            isLevelLocked = !string.IsNullOrEmpty(reason)
                && reason.IndexOf("nivel", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (isLevelLocked && quest != null)
            {
                return $"Disponible en nivel {QuestManager.GetArcRequiredLevel(quest)}";
            }
            return string.IsNullOrEmpty(reason) ? "No disponible todavía." : reason;
        }

        public void PopulateCatalog()
        {
            if (itemsContainer == null) return;

            // Clear previous items
            for (int i = itemsContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = itemsContainer.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            // Fase 3: tarjeta narrativa del comerciante (primera posición del catálogo)
            CreateMerchantMissionCard();

            if (currentVendor == null || currentVendor.vendorData == null) return;

            var catalog = currentVendor.vendorData.catalog;
            if (catalog == null || catalog.Count == 0) return;

            foreach (var item in catalog)
            {
                if (item == null) continue;
                CreateItemRow(item);
            }
        }

        /// <summary>
        /// Tarjeta narrativa dentro del catálogo: siguiente misión del arco (con botón
        /// Aceptar), misión en curso con progreso, o requisito pendiente (orden/actitud).
        /// No se dibuja nada si el comerciante no tiene arco o ya lo completó.
        /// </summary>
        private static void FitVendorLabel(Text label)
        {
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = Mathf.Max(14, label.fontSize);
        }

        private void CreateMerchantMissionCard()
        {
            if (string.IsNullOrEmpty(currentMerchantID) || QuestManager.Instance == null) return;

            var questManager = QuestManager.Instance;
            var active = questManager.GetActiveArcQuest(currentMerchantID);
            var next = questManager.GetNextArcQuest(currentMerchantID);

            if (active == null && next == null) return; // arco completo o inexistente

            GameObject card = new GameObject("VendorMissionCard", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(itemsContainer, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(500, 96);
            LayoutElement mle = card.GetComponent<LayoutElement>();
            mle.minHeight = 96;
            mle.preferredHeight = 96;
            mle.flexibleHeight = 0;

            Image bg = card.GetComponent<Image>();
            bg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef
                     : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice"));
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.44f, 0.32f, 0.48f, 0.98f);

            QuestSO displayQuest = active != null ? active.questData : next;
            string prefix = active != null ? "📜 En curso" : "📜 Misión de arco";

            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(card.transform, false);
            Text titleT = titleObj.GetComponent<Text>();
            titleT.text = $"{prefix}: {displayQuest.title}";
            UIFontHelper.ApplyCozyStyle(titleT, 15, new Color(1f, 0.90f, 0.55f), true);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(0f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.sizeDelta = new Vector2(350f, 24f);
            titleRt.anchoredPosition = new Vector2(14f, -8f);
            titleT.alignment = TextAnchor.MiddleLeft;
            titleT.raycastTarget = false;

            string detail;
            bool canAccept = false;
            bool lockedByLevel = false;
            if (active != null)
            {
                detail = $"{active.currentProgress}/{active.questData.requiredAmount} · Recompensa {ChileanCurrency.Format(active.questData.rewardCoins)} · Relación +{active.relationshipChange}";
            }
            else if (questManager.CanAcceptArcQuest(next, out string reason))
            {
                canAccept = true;
                detail = $"Relación +{next.relationshipChange} · {ChileanCurrency.Format(next.rewardCoins)}\n{next.description}";
            }
            else
            {
                detail = FormatArcLockReason(next, reason, out lockedByLevel);
            }

            GameObject detailObj = new GameObject("Detail", typeof(RectTransform), typeof(Text));
            detailObj.transform.SetParent(card.transform, false);
            Text detailT = detailObj.GetComponent<Text>();
            detailT.text = detail;
            Color detailColor = lockedByLevel ? new Color(1f, 0.84f, 0.42f) : new Color(0.90f, 0.90f, 0.95f);
            UIFontHelper.ApplyCozyStyle(detailT, 14, detailColor, true);
            RectTransform detailRt = detailObj.GetComponent<RectTransform>();
            detailRt.anchorMin = new Vector2(0f, 0f);
            detailRt.anchorMax = new Vector2(0f, 0f);
            detailRt.pivot = new Vector2(0f, 0f);
            detailRt.sizeDelta = new Vector2(350f, 52f);
            detailRt.anchoredPosition = new Vector2(14f, 8f);
            detailT.alignment = TextAnchor.UpperLeft;
            detailT.raycastTarget = false;
            detailT.horizontalOverflow = HorizontalWrapMode.Wrap;
            float detailHeight = Mathf.Max(52f, Mathf.Ceil(detailT.preferredHeight) + 2f);
            detailRt.sizeDelta = new Vector2(350f, detailHeight);
            mle.minHeight = mle.preferredHeight = detailHeight + 44f;
            rt.sizeDelta = new Vector2(500f, mle.preferredHeight);

            if (canAccept)
            {
                GameObject btnObj = new GameObject("AcceptButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(card.transform, false);
                RectTransform btnRt = btnObj.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(1f, 0.5f);
                btnRt.anchorMax = new Vector2(1f, 0.5f);
                btnRt.sizeDelta = new Vector2(100f, 48f);
                btnRt.anchoredPosition = new Vector2(-60f, 0f);

                Image btnImg = btnObj.GetComponent<Image>();
                btnImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                             : Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice"));
                if (btnImg.sprite != null) btnImg.type = Image.Type.Sliced;
                btnImg.color = new Color(0.28f, 0.62f, 0.88f, 1f);

                Button acceptButton = btnObj.GetComponent<Button>();
                UIFontHelper.SetupButton(acceptButton, 1.08f, 0.92f);

                QuestSO questToAccept = next;
                acceptButton.onClick.AddListener(() =>
                {
                    if (QuestManager.Instance != null && QuestManager.Instance.AcceptArcQuest(questToAccept))
                    {
                        PopulateHeader();
                        PopulateCatalog();
                        if (QuestUI.Instance != null && QuestUI.Instance.IsOpen())
                        {
                            QuestUI.Instance.RefreshQuests();
                        }
                        if (QuestHUDTrackerUI.Instance != null)
                        {
                            QuestHUDTrackerUI.Instance.RefreshDisplay();
                        }
                    }
                });

                GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btnTxtObj.transform.SetParent(btnObj.transform, false);
                Text btnT = btnTxtObj.GetComponent<Text>();
                btnT.text = "Aceptar";
                UIFontHelper.ApplyCozyStyle(btnT, 15, Color.white, true);
                btnT.alignment = TextAnchor.MiddleCenter;
                btnT.raycastTarget = false;
                btnTxtObj.GetComponent<RectTransform>().sizeDelta = btnRt.sizeDelta;
            }
        }

        private void CreateItemRow(VendorItemEntry item)
        {
            GameObject cardObj = null;
            if (itemCardPrefab != null)
            {
                cardObj = Instantiate(itemCardPrefab, itemsContainer);
            }
            else
            {
                cardObj = BuildDefaultItemCard();
                cardObj.transform.SetParent(itemsContainer, false);
            }

            // Bind card data
            Transform iconTr = (cardObj.transform.Find("IconFrame/Icon") is var transformRef && transformRef != null ? transformRef
                            : cardObj.transform.Find("Icon"));
            Image iconImg = iconTr != null ? iconTr.GetComponent<Image>() : null;
            Text nameTxt = (cardObj.transform.Find("Name") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<Text>() : null);
            Text priceTxt = (cardObj.transform.Find("Price") is var transformRef3 && transformRef3 != null ? transformRef3.GetComponent<Text>() : null);
            Text stockTxt = (cardObj.transform.Find("Stock") is var transformRef4 && transformRef4 != null ? transformRef4.GetComponent<Text>() : null);
            Button buyBtn = (cardObj.transform.Find("BuyButton") is var transformRef5 && transformRef5 != null ? transformRef5.GetComponent<Button>() : null);

            bool purchasable = currentVendor != null && currentVendor.IsCatalogEntryPurchasable(item);

            // Resolución del icono (item.icon o fallback canónico por itemID)
            Sprite resolvedIcon = item.icon;
            if (resolvedIcon == null && !string.IsNullOrEmpty(item.itemID))
            {
                var ingSO = Resources.Load<IngredientSO>("Ingredients/" + item.itemID);
                if (ingSO != null) resolvedIcon = ingSO.icon;
                if (resolvedIcon == null)
                {
                    resolvedIcon = (Resources.Load<Sprite>("Art/Food/InUse/RawIngredients/" + item.itemID) is var spriteRef && spriteRef != null ? spriteRef
                                : (Resources.Load<Sprite>("Art/Food/InUse/PreparedDishes/" + item.itemID) is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                : Resources.Load<Sprite>("Food/" + item.itemID)));
                }
            }

            if (iconImg != null)
            {
                if (resolvedIcon != null)
                {
                    iconImg.sprite = resolvedIcon;
                    iconImg.color = Color.white;
                    iconImg.enabled = true;
                }
                else
                {
                    iconImg.enabled = false;
                }
            }
            bool isRecipe = !item.isInventoryItem && (Resources.Load<RecipeSO>($"Recipes/{item.itemID}") != null || (RecipeManager.Instance != null && RecipeManager.Instance.GetRecipeByID(item.itemID) != null));
            bool isRecipeOwned = isRecipe && RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(item.itemID);

            int effectivePrice = currentVendor != null ? currentVendor.GetEffectiveUnitPrice(item) : item.buyPrice;

            if (nameTxt != null) nameTxt.text = item.displayName;
            if (priceTxt != null) priceTxt.text = isRecipeOwned ? "✓ Aprendida" : purchasable ? ChileanCurrency.Format(effectivePrice) : "No disponible";

            int stock = currentVendor.GetStock(item.itemID);
            if (stockTxt != null) stockTxt.text = isRecipeOwned ? "En tu recetario" : $"Stock: {stock}/{item.maxStock}";

            if (buyBtn != null)
            {
                bool canAfford = EconomyManager.Instance == null || EconomyManager.Instance.HasCoins(effectivePrice);
                bool hasStock = stock > 0;
                buyBtn.interactable = !isRecipeOwned && purchasable && canAfford && hasStock;

                Text btnTxt = buyBtn.GetComponentInChildren<Text>();
                Image btnImg = buyBtn.GetComponent<Image>();
                if (btnTxt != null)
                {
                    if (isRecipeOwned)
                    {
                        btnTxt.text = "Aprendida";
                        if (btnImg != null) btnImg.color = new Color(0.40f, 0.45f, 0.50f, 0.70f);
                    }
                    else if (!hasStock)
                    {
                        btnTxt.text = "Agotado";
                        if (btnImg != null) btnImg.color = new Color(0.45f, 0.35f, 0.30f, 0.70f);
                    }
                    else if (!canAfford)
                    {
                        btnTxt.text = "Sin oro";
                        if (btnImg != null) btnImg.color = new Color(0.50f, 0.45f, 0.40f, 0.70f);
                    }
                    else
                    {
                        btnTxt.text = "Comprar";
                        if (btnImg != null) btnImg.color = new Color(0.24f, 0.68f, 0.32f, 1f);
                    }
                }

                buyBtn.onClick.RemoveAllListeners();
                buyBtn.onClick.AddListener(() =>
                {
                    if (purchasable && currentVendor != null && currentVendor.TryPurchaseItem(item, 1))
                    {
                        // Refresh stock display
                        int updatedStock = currentVendor.GetStock(item.itemID);
                        if (stockTxt != null) stockTxt.text = $"Stock: {updatedStock}/{item.maxStock}";
                        int currentEffectivePrice = currentVendor.GetEffectiveUnitPrice(item);
                        bool affordNow = EconomyManager.Instance == null || EconomyManager.Instance.HasCoins(currentEffectivePrice);
                        buyBtn.interactable = purchasable && affordNow && updatedStock > 0;
                        if (btnTxt != null)
                        {
                            if (updatedStock <= 0)
                            {
                                btnTxt.text = "Agotado";
                                if (btnImg != null) btnImg.color = new Color(0.45f, 0.35f, 0.30f, 0.70f);
                            }
                            else if (!affordNow)
                            {
                                btnTxt.text = "Sin oro";
                                if (btnImg != null) btnImg.color = new Color(0.50f, 0.45f, 0.40f, 0.70f);
                            }
                        }
                    }
                });
            }
        }

        private void UpdateCatalogInteractability()
        {
            if (itemsContainer == null || currentVendor == null || currentVendor.vendorData == null) return;

            int index = 0;
            var catalog = currentVendor.vendorData.catalog;
            foreach (Transform child in itemsContainer)
            {
                // La tarjeta narrativa (Fase 3) no es un artículo del catálogo
                if (child.name.StartsWith("VendorMissionCard")) continue;

                if (index < catalog.Count)
                {
                    var item = catalog[index];
                    int stock = currentVendor.GetStock(item.itemID);
                    Button buyBtn = (child.Find("BuyButton") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
                    Text stockTxt = (child.Find("Stock") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<Text>() : null);
                    Text btnTxt = buyBtn != null ? buyBtn.GetComponentInChildren<Text>() : null;
                    Image btnImg = buyBtn != null ? buyBtn.GetComponent<Image>() : null;

                    bool isRecipe = !item.isInventoryItem && (Resources.Load<RecipeSO>($"Recipes/{item.itemID}") != null || (RecipeManager.Instance != null && RecipeManager.Instance.GetRecipeByID(item.itemID) != null));
                    bool isRecipeOwned = isRecipe && RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(item.itemID);

                    if (stockTxt != null) stockTxt.text = isRecipeOwned ? "En tu recetario" : $"Stock disponible: {stock}/{item.maxStock}";
                    int effectivePrice = currentVendor.GetEffectiveUnitPrice(item);
                    Text priceTxt = (child.Find("Price") is var transformRef3 && transformRef3 != null ? transformRef3.GetComponent<Text>() : null);
                    if (priceTxt != null)
                    {
                        priceTxt.text = isRecipeOwned ? "✓ Aprendida" : currentVendor.IsCatalogEntryPurchasable(item) ? ChileanCurrency.Format(effectivePrice) : "No disponible";
                    }
                    if (buyBtn != null)
                    {
                        bool canAfford = EconomyManager.Instance == null || EconomyManager.Instance.HasCoins(effectivePrice);
                        buyBtn.interactable = !isRecipeOwned && currentVendor.IsCatalogEntryPurchasable(item) && canAfford && stock > 0;
                        if (btnTxt != null)
                        {
                            if (isRecipeOwned)
                            {
                                btnTxt.text = "Aprendida";
                                if (btnImg != null) btnImg.color = new Color(0.40f, 0.45f, 0.50f, 0.70f);
                            }
                            else if (stock <= 0)
                            {
                                btnTxt.text = "Agotado";
                                if (btnImg != null) btnImg.color = new Color(0.45f, 0.35f, 0.30f, 0.70f);
                            }
                            else if (!canAfford)
                            {
                                btnTxt.text = "Sin oro";
                                if (btnImg != null) btnImg.color = new Color(0.50f, 0.45f, 0.40f, 0.70f);
                            }
                            else
                            {
                                btnTxt.text = "Comprar";
                                if (btnImg != null) btnImg.color = new Color(0.24f, 0.68f, 0.32f, 1f);
                            }
                        }
                    }
                }
                index++;
            }
        }

        private GameObject BuildDefaultItemCard()
        {
            GameObject card = new GameObject("VendorItemCard", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(500, 80);

            LayoutElement le = card.GetComponent<LayoutElement>();
            le.minHeight = 80;
            le.preferredHeight = 80;
            le.flexibleHeight = 0;

            Image bg = card.GetComponent<Image>();
            bg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef
                     : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice"));
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.38f, 0.26f, 0.18f, 0.98f);

            // Pergamino interior
            GameObject parchObj = new GameObject("ParchmentInner", typeof(RectTransform), typeof(Image));
            parchObj.transform.SetParent(card.transform, false);
            RectTransform parchRt = parchObj.GetComponent<RectTransform>();
            parchRt.anchorMin = Vector2.zero;
            parchRt.anchorMax = Vector2.one;
            parchRt.offsetMin = new Vector2(4, 4);
            parchRt.offsetMax = new Vector2(-4, -4);
            Image parchImg = parchObj.GetComponent<Image>();
            parchImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                           : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice"));
            if (parchImg.sprite != null) parchImg.type = Image.Type.Sliced;
            parchImg.color = new Color(0.98f, 0.96f, 0.92f, 1f);
            parchImg.raycastTarget = false;

            // Placa/marco del Icono
            GameObject iconFrame = new GameObject("IconFrame", typeof(RectTransform), typeof(Image));
            iconFrame.transform.SetParent(card.transform, false);
            RectTransform ifRt = iconFrame.GetComponent<RectTransform>();
            ifRt.anchorMin = new Vector2(0, 0.5f);
            ifRt.anchorMax = new Vector2(0, 0.5f);
            ifRt.pivot = new Vector2(0f, 0.5f);
            ifRt.sizeDelta = new Vector2(58, 58);
            ifRt.anchoredPosition = new Vector2(16, 0);
            Image ifImg = iconFrame.GetComponent<Image>();
            ifImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_wood") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                        : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
            if (ifImg.sprite != null) ifImg.type = Image.Type.Sliced;
            ifImg.color = new Color(0.52f, 0.36f, 0.24f);
            ifImg.raycastTarget = false;

            // Placa interna oscura para dar contraste y relieve al sprite
            GameObject iconPlate = new GameObject("IconPlate", typeof(RectTransform), typeof(Image));
            iconPlate.transform.SetParent(iconFrame.transform, false);
            RectTransform plateRt = iconPlate.GetComponent<RectTransform>();
            plateRt.anchorMin = Vector2.zero;
            plateRt.anchorMax = Vector2.one;
            plateRt.offsetMin = new Vector2(3, 3);
            plateRt.offsetMax = new Vector2(-3, -3);
            Image plateImg = iconPlate.GetComponent<Image>();
            plateImg.color = new Color(0.18f, 0.14f, 0.11f, 0.65f);
            plateImg.raycastTarget = false;

            // Icon
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(iconFrame.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(4, 4);
            iconRt.offsetMax = new Vector2(-4, -4);
            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            // Name (con ancho amplio para nombres largos chilenos)
            GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(Text), typeof(Shadow));
            nameObj.transform.SetParent(card.transform, false);
            Text nameT = nameObj.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(nameT, 17, new Color(0.12f, 0.08f, 0.04f), true);
            RectTransform nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0, 0.5f);
            nameRt.anchorMax = new Vector2(0, 0.5f);
            nameRt.pivot = new Vector2(0f, 0.5f);
            nameRt.sizeDelta = new Vector2(400, 28);
            nameRt.anchoredPosition = new Vector2(86, 13);
            nameT.alignment = TextAnchor.MiddleLeft;
            nameT.raycastTarget = false;
            nameT.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Stock
            GameObject stockObj = new GameObject("Stock", typeof(RectTransform), typeof(Text));
            stockObj.transform.SetParent(card.transform, false);
            Text stockT = stockObj.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(stockT, 14, new Color(0.42f, 0.32f, 0.22f), false);
            RectTransform stockRt = stockObj.GetComponent<RectTransform>();
            stockRt.anchorMin = new Vector2(0, 0.5f);
            stockRt.anchorMax = new Vector2(0, 0.5f);
            stockRt.pivot = new Vector2(0f, 0.5f);
            stockRt.sizeDelta = new Vector2(400, 22);
            stockRt.anchoredPosition = new Vector2(86, -14);
            stockT.alignment = TextAnchor.MiddleLeft;
            FitVendorLabel(stockT);
            stockT.raycastTarget = false;

            // Price (dorado/ámbar con sombra)
            GameObject priceObj = new GameObject("Price", typeof(RectTransform), typeof(Text), typeof(Shadow));
            priceObj.transform.SetParent(card.transform, false);
            Text priceT = priceObj.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(priceT, 17, new Color(0.78f, 0.44f, 0.05f), true);
            RectTransform priceRt = priceObj.GetComponent<RectTransform>();
            priceRt.anchorMin = new Vector2(1, 0.5f);
            priceRt.anchorMax = new Vector2(1, 0.5f);
            priceRt.pivot = new Vector2(1f, 0.5f);
            priceRt.sizeDelta = new Vector2(130, 30);
            priceRt.anchoredPosition = new Vector2(-125, 0);
            priceT.alignment = TextAnchor.MiddleRight;
            priceT.raycastTarget = false;

            // Buy Button
            GameObject btnObj = new GameObject("BuyButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(card.transform, false);
            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1, 0.5f);
            btnRt.anchorMax = new Vector2(1, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.sizeDelta = new Vector2(100, 44);
            btnRt.anchoredPosition = new Vector2(-16, 0);

            Image btnImg = btnObj.GetComponent<Image>();
            btnImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                         : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/button_green_9slice"));
            if (btnImg.sprite != null) btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.24f, 0.68f, 0.32f, 1f);

            Button buyButton = btnObj.GetComponent<Button>();
            UIFontHelper.SetupButton(buyButton, 1.08f, 0.92f);

            GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            btnTxtObj.transform.SetParent(btnObj.transform, false);
            Text btnT = btnTxtObj.GetComponent<Text>();
            btnT.text = "Comprar";
            UIFontHelper.ApplyCozyStyle(btnT, 14, Color.white, true);
            btnT.alignment = TextAnchor.MiddleCenter;
            btnT.raycastTarget = false;
            btnTxtObj.GetComponent<RectTransform>().sizeDelta = btnRt.sizeDelta;

            return card;
        }
    }
}
