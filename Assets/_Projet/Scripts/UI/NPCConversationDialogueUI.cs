using System;
using System.Collections;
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
    /// <summary>
    /// Recuadro de Diálogo/Chat inferior estilo Cozy RPG para interacción con comerciantes y personajes.
    /// Provee contexto narrativo para misiones de arco, saludos por actitud y opciones interactivas.
    /// </summary>
    public class NPCConversationDialogueUI : MonoBehaviour
    {
        public static NPCConversationDialogueUI Instance { get; private set; }

        [Header("UI Structure")]
        public GameObject panelRoot;
        public RectTransform dialogueBox;
        public Image portraitImage;
        public Text nameText;
        public Text roleText;
        public Text dialogueText;
        public Button acceptQuestButton;
        public Text acceptQuestButtonText;
        public Button openShopButton;
        public Text openShopButtonText;
        public Button closeButton;

        private NPCController currentNPC;
        private VendorBuilding currentBuilding;
        private QuestSO pendingQuest;
        private Coroutine typewriterRoutine;
        private string fullDialogueString = "";
        private bool isTyping = false;
        private int openedFrame = -1;
        private int lastAdvanceFrame = -1;
        private float lastAdvanceUnscaledTime = -10f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureLayout();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsOpen() || PauseMenuUI.IsPaused || UIInputFocusGuard.IsTextInputFocused)
            {
                return;
            }
            if (openedFrame == Time.frameCount)
            {
                return;
            }

            bool backPressed = EscapeRouter.TryConsume(EscapePriority.Dialog, EscapeRouter.IsBackOrEscapePressedThisFrame());
            if (backPressed)
            {
                Close();
            }
        }

        public static NPCConversationDialogueUI EnsureInstalled(HUDController hud = null)
        {
            if (Instance != null) return Instance;

            var existing = UnityEngine.Object.FindAnyObjectByType<NPCConversationDialogueUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            Transform parent = hud != null ? hud.transform : null;
            if (parent == null)
            {
                Canvas mainCanvas = UICanvasHelper.FindInterfaceCanvas();
                if (mainCanvas != null) parent = mainCanvas.transform;
            }

            GameObject go = new GameObject("NPCConversationDialogueUI", typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            var comp = go.AddComponent<NPCConversationDialogueUI>();
            Instance = comp;
            comp.EnsureLayout();
            return comp;
        }

        public void EnsureLayout()
        {
            if (panelRoot != null) return;

            panelRoot = new GameObject("DialoguePanelRoot", typeof(RectTransform));
            panelRoot.transform.SetParent(transform, false);
            RectTransform rootRt = panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Fondo semitransparente que captura toques para avanzar o cerrar
            var backdrop = new GameObject("TouchBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            backdrop.transform.SetParent(panelRoot.transform, false);
            var backRt = (RectTransform)backdrop.transform;
            backRt.anchorMin = Vector2.zero;
            backRt.anchorMax = Vector2.one;
            backRt.offsetMin = backRt.offsetMax = Vector2.zero;
            var backImg = backdrop.GetComponent<Image>();
            backImg.color = new Color(0, 0, 0, 0.35f);
            var backBtn = backdrop.GetComponent<Button>();
            backBtn.onClick.AddListener(OnBackdropClicked);

            // Recuadro de diálogo anclado en la parte inferior
            var boxGO = new GameObject("DialogueBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            boxGO.transform.SetParent(panelRoot.transform, false);
            dialogueBox = (RectTransform)boxGO.transform;
            dialogueBox.anchorMin = new Vector2(0.5f, 0f);
            dialogueBox.anchorMax = new Vector2(0.5f, 0f);
            dialogueBox.pivot = new Vector2(0.5f, 0f);
            dialogueBox.sizeDelta = new Vector2(880, 244);
            dialogueBox.anchoredPosition = new Vector2(0, 24);

            var boxImg = boxGO.GetComponent<Image>();
            boxImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef
                         : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice"));
            if (boxImg.sprite != null) boxImg.type = Image.Type.Sliced;
            boxImg.color = new Color(0.96f, 0.94f, 0.90f, 0.98f);
            boxImg.raycastTarget = true;
            var boxBtn = boxGO.GetComponent<Button>();
            boxBtn.transition = Selectable.Transition.None;
            boxBtn.onClick.AddListener(OnBackdropClicked);

            // Pergamino interior para contraste y calidez
            var parchmentGO = new GameObject("ParchmentInner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            parchmentGO.transform.SetParent(dialogueBox, false);
            var parchRt = (RectTransform)parchmentGO.transform;
            parchRt.anchorMin = Vector2.zero;
            parchRt.anchorMax = Vector2.one;
            parchRt.offsetMin = new Vector2(10, 10);
            parchRt.offsetMax = new Vector2(-10, -10);
            var parchImg = parchmentGO.GetComponent<Image>();
            parchImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                           : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice"));
            if (parchImg.sprite != null) parchImg.type = Image.Type.Sliced;
            parchImg.color = new Color(0.98f, 0.96f, 0.92f, 1f);
            parchImg.raycastTarget = false;

            // Retrato a la izquierda en marco
            var portraitFrameGO = new GameObject("PortraitFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            portraitFrameGO.transform.SetParent(dialogueBox, false);
            var portFrameRt = (RectTransform)portraitFrameGO.transform;
            portFrameRt.anchorMin = new Vector2(0, 0.5f);
            portFrameRt.anchorMax = new Vector2(0, 0.5f);
            portFrameRt.pivot = new Vector2(0.5f, 0.5f);
            portFrameRt.sizeDelta = new Vector2(110, 110);
            portFrameRt.anchoredPosition = new Vector2(85, 10);
            var frameImg = portraitFrameGO.GetComponent<Image>();
            frameImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_wood") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                           : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
            if (frameImg.sprite != null) frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.75f, 0.60f, 0.45f);

            var portraitGO = new GameObject("PortraitImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            portraitGO.transform.SetParent(portraitFrameGO.transform, false);
            var portRt = (RectTransform)portraitGO.transform;
            portRt.anchorMin = Vector2.zero;
            portRt.anchorMax = Vector2.one;
            portRt.offsetMin = new Vector2(6, 6);
            portRt.offsetMax = new Vector2(-6, -6);
            portraitImage = portraitGO.GetComponent<Image>();
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;
            portraitImage.enabled = portraitImage.sprite != null;

            // Nombre del personaje
            var nameGO = new GameObject("NameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));
            nameGO.transform.SetParent(dialogueBox, false);
            var nameRt = (RectTransform)nameGO.transform;
            nameRt.anchorMin = new Vector2(0, 1);
            nameRt.anchorMax = new Vector2(0, 1);
            nameRt.pivot = new Vector2(0, 1);
            nameRt.sizeDelta = new Vector2(640, 34);
            nameRt.anchoredPosition = new Vector2(160, -16);
            nameText = nameGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(nameText, 22, new Color(0.35f, 0.20f, 0.10f), true);
            nameText.alignment = TextAnchor.MiddleLeft;

            // Rol y Relación
            var roleGO = new GameObject("RoleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            roleGO.transform.SetParent(dialogueBox, false);
            var roleRt = (RectTransform)roleGO.transform;
            roleRt.anchorMin = new Vector2(0, 1);
            roleRt.anchorMax = new Vector2(0, 1);
            roleRt.pivot = new Vector2(0, 1);
            roleRt.sizeDelta = new Vector2(640, 28);
            roleRt.anchoredPosition = new Vector2(160, -50);
            roleText = roleGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(roleText, 16, new Color(0.65f, 0.40f, 0.25f), false);
            roleText.alignment = TextAnchor.MiddleLeft;

            // Texto de Diálogo
            var textGO = new GameObject("DialogueText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textGO.transform.SetParent(dialogueBox, false);
            var textRt = (RectTransform)textGO.transform;
            textRt.anchorMin = new Vector2(0, 0);
            textRt.anchorMax = new Vector2(1, 1);
            textRt.pivot = new Vector2(0, 1);
            textRt.offsetMin = new Vector2(160, 66);
            textRt.offsetMax = new Vector2(-28, -80);
            dialogueText = textGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(dialogueText, 17, new Color(0.18f, 0.14f, 0.10f), false);
            dialogueText.alignment = TextAnchor.UpperLeft;
            dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogueText.lineSpacing = 1.15f;
            dialogueText.resizeTextForBestFit = true;
            dialogueText.resizeTextMinSize = 16;
            dialogueText.resizeTextMaxSize = Mathf.Max(16, dialogueText.fontSize);

            // Botón de Aceptar Misión (verde cozy)
            var acceptGO = CreateButton(dialogueBox, "AcceptQuestBtn", new Vector2(-340, 32), new Vector2(210, 50),
                (Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice") is var spriteRef4 && spriteRef4 != null ? spriteRef4 : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/button_green_9slice")),
                new Color(0.28f, 0.72f, 0.32f), "📜 Aceptar Misión", OnAcceptQuestClicked);
            acceptQuestButton = acceptGO.GetComponent<Button>();
            acceptQuestButtonText = acceptGO.GetComponentInChildren<Text>();

            // Botón de Ver Tienda (dorado/azul cozy)
            var shopGO = CreateButton(dialogueBox, "OpenShopBtn", new Vector2(-125, 32), new Vector2(190, 50),
                (Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") is var spriteRef5 && spriteRef5 != null ? spriteRef5 : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_primary")),
                new Color(0.22f, 0.55f, 0.82f), "🏪 Ver Tienda", OnOpenShopClicked);
            openShopButton = shopGO.GetComponent<Button>();
            openShopButtonText = shopGO.GetComponentInChildren<Text>();

            // Botón Cerrar (✕)
            var closeGO = CreateButton(dialogueBox, "CloseBtn", new Vector2(-28, -28), new Vector2(50, 50),
                (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef6 && spriteRef6 != null ? spriteRef6 : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger")),
                new Color(0.90f, 0.25f, 0.22f), "✕", Close);
            var cRt = closeGO.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(1, 1);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            closeButton = closeGO.GetComponent<Button>();
            closeGO.transform.SetAsLastSibling();

            // Mantener oculto por defecto para no bloquear raycasts de la interfaz ni del mundo
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private GameObject CreateButton(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Sprite sprite, Color tint, string label, UnityEngine.Events.UnityAction action)
        {
            var btnGO = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);
            var rt = (RectTransform)btnGO.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            var img = btnGO.GetComponent<Image>();
            img.sprite = sprite;
            if (sprite != null) img.type = Image.Type.Sliced;
            img.color = tint;
            img.raycastTarget = true;

            var btn = btnGO.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(action);
            UIFontHelper.SetupButton(btn, 1.06f, 0.94f);

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));
            txtGO.transform.SetParent(btnGO.transform, false);
            var txtRt = (RectTransform)txtGO.transform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = txtRt.offsetMax = Vector2.zero;

            var t = txtGO.GetComponent<Text>();
            t.text = label;
            UIFontHelper.ApplyCozyStyle(t, 16, UIDesignTheme.ColorTextDark, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;

            return btnGO;
        }

        public void OpenForNPC(NPCController npc)
        {
            if (npc == null || npc.npcData == null) return;
            currentNPC = npc;
            currentBuilding = npc.ParentBuilding;
            EnsureLayout();

            var data = npc.npcData;
            string merchantID = ResolveMerchantID(data);

            if (nameText != null) nameText.text = data.npcName;
            if (portraitImage != null)
            {
                Sprite p = data.portrait != null ? data.portrait : data.worldSprite;
                if (p == null)
                {
                    p = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(data.npcID ?? data.npcName);
                }
                portraitImage.sprite = p;
                portraitImage.enabled = portraitImage.sprite != null;
            }

            int relationship = 0;
            int chapter = 0;
            if (!string.IsNullOrEmpty(merchantID) && QuestManager.Instance != null)
            {
                relationship = QuestManager.Instance.GetMerchantRelationship(merchantID);
                chapter = QuestManager.Instance.GetMerchantStoryChapter(merchantID);
            }

            if (roleText != null)
            {
                string role = string.IsNullOrEmpty(data.roleTitle) ? "Comerciante de la Villa" : data.roleTitle;
                roleText.text = $"{role}  ·  ❤ {relationship}/10  ·  Cap. {chapter}/3";
            }

            // Contexto narrativo de la misión
            pendingQuest = null;
            ActiveQuest activeQuest = null;
            if (!string.IsNullOrEmpty(merchantID) && QuestManager.Instance != null)
            {
                activeQuest = QuestManager.Instance.GetActiveArcQuest(merchantID);
                if (activeQuest == null)
                {
                    pendingQuest = QuestManager.Instance.GetNextArcQuest(merchantID);
                }
            }

            string spokenText;
            if (activeQuest != null)
            {
                spokenText = GetActiveQuestDialogue(data, activeQuest);
                if (acceptQuestButton != null) acceptQuestButton.gameObject.SetActive(false);
            }
            else if (pendingQuest != null && QuestManager.Instance != null && QuestManager.Instance.CanAcceptArcQuest(pendingQuest, out _))
            {
                spokenText = GetOfferQuestDialogue(data, pendingQuest);
                if (acceptQuestButton != null)
                {
                    acceptQuestButton.gameObject.SetActive(true);
                    if (acceptQuestButtonText != null) acceptQuestButtonText.text = "📜 Aceptar Misión";
                }
            }
            else
            {
                spokenText = DialogueManager.Instance != null
                    ? DialogueManager.Instance.GetMerchantDialogue(merchantID, data.greetingDialogue, relationship)
                    : data.greetingDialogue;
                if (acceptQuestButton != null) acceptQuestButton.gameObject.SetActive(false);
            }

            // Tienda disponible si tiene catálogo
            bool hasShop = data.vendorData != null && data.vendorData.catalog != null && data.vendorData.catalog.Count > 0;
            if (openShopButton != null)
            {
                openShopButton.gameObject.SetActive(hasShop);
            }

            openedFrame = Time.frameCount;
            lastAdvanceUnscaledTime = Time.unscaledTime;
            panelRoot.SetActive(true);
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            StartTypewriter(spokenText);
        }

        private string GetOfferQuestDialogue(NPCSO npc, QuestSO quest)
        {
            if (quest == null) return npc.greetingDialogue;

            if (npc.npcName.Contains("Lucas", StringComparison.OrdinalIgnoreCase))
            {
                return $"¡Qué tal, Chef! En la villa todos elogian tu sazón, pero tus comensales necesitan comodidad. {QuestManager.GetObjectiveText(quest)} Si lo haces, ¡te daré buena recompensa en madera y monedas!";
            }
            if (npc.npcName.Contains("Elena", StringComparison.OrdinalIgnoreCase))
            {
                return $"¡Hola, vecino! Mis hortalizas frescas esperan lucirse en tus platos. {QuestManager.GetObjectiveText(quest)} ¿Me echas una mano con eso?";
            }
            if (npc.npcName.Contains("Bruno", StringComparison.OrdinalIgnoreCase))
            {
                return $"Directo al grano, chef: {QuestManager.GetObjectiveText(quest)} Cumple con ello y tendremos un trato muy provechoso.";
            }

            return $"¡Hola Chef! Tengo una propuesta para ti: {QuestManager.GetObjectiveText(quest)} ¿Aceptas el encargo?";
        }

        private string GetActiveQuestDialogue(NPCSO npc, ActiveQuest active)
        {
            if (active == null || active.questData == null) return npc.greetingDialogue;
            return $"¿Cómo va el encargo, chef? Llevas {active.currentProgress} de {active.questData.requiredAmount}. {QuestManager.GetObjectiveText(active.questData)} ¡Sé que harás un excelente trabajo!";
        }

        private void StartTypewriter(string text)
        {
            if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
            fullDialogueString = text;
            typewriterRoutine = StartCoroutine(TypewriterRoutine(text));
        }

        private IEnumerator TypewriterRoutine(string text)
        {
            isTyping = true;
            if (dialogueText != null) dialogueText.text = "";
            for (int i = 0; i < text.Length; i++)
            {
                if (dialogueText != null) dialogueText.text += text[i];
                if (text[i] == '.' || text[i] == '!' || text[i] == '?')
                    yield return new WaitForSeconds(0.04f);
                else
                    yield return new WaitForSeconds(0.012f);
            }
            isTyping = false;
            typewriterRoutine = null;
        }

        private void OnBackdropClicked()
        {
            if (openedFrame == Time.frameCount ||
                lastAdvanceFrame == Time.frameCount ||
                (Time.unscaledTime - lastAdvanceUnscaledTime) < 0.12f)
            {
                return;
            }

            lastAdvanceFrame = Time.frameCount;
            lastAdvanceUnscaledTime = Time.unscaledTime;

            if (isTyping)
            {
                // Completar texto instantáneamente
                if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
                if (dialogueText != null) dialogueText.text = fullDialogueString;
                isTyping = false;
                typewriterRoutine = null;
            }
            else
            {
                Close();
            }
        }

        private void OnAcceptQuestClicked()
        {
            if (pendingQuest != null && QuestManager.Instance != null)
            {
                if (QuestManager.Instance.AcceptArcQuest(pendingQuest))
                {
                    if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayLevelUp();
                    if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowSuccess($"¡Misión aceptada: {pendingQuest.title}!", dialogueBox.position + Vector3.up * 1.5f);
                    if (QuestHUDTrackerUI.Instance != null)
                    {
                        QuestHUDTrackerUI.Instance.RefreshDisplay();
                    }
                    if (acceptQuestButton != null) acceptQuestButton.gameObject.SetActive(false);
                    StartTypewriter("¡Excelente! Te deseo el mayor de los éxitos. Vuelve a verme cuando lo logres.");
                }
            }
        }

        private void OnOpenShopClicked()
        {
            Close();
            if (currentNPC != null && VendorUI.Instance != null)
            {
                VendorUI.Instance.OpenForNPC(currentNPC);
            }
        }

        public void Close()
        {
            if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
            isTyping = false;
            typewriterRoutine = null;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public bool IsOpen() => panelRoot != null && panelRoot.activeInHierarchy;

        private static string ResolveMerchantID(NPCSO data)
        {
            if (data == null) return "";
            if (!string.IsNullOrEmpty(data.npcID)) return data.npcID.ToLowerInvariant();
            if (data.characterReference != null && !string.IsNullOrEmpty(data.characterReference.characterID))
                return data.characterReference.characterID.ToLowerInvariant();
            if (data.npcName.IndexOf("elena", StringComparison.OrdinalIgnoreCase) >= 0) return "elena";
            if (data.npcName.IndexOf("bruno", StringComparison.OrdinalIgnoreCase) >= 0) return "bruno";
            if (data.npcName.IndexOf("tomas", StringComparison.OrdinalIgnoreCase) >= 0 || data.npcName.IndexOf("tomás", StringComparison.OrdinalIgnoreCase) >= 0) return "tomas";
            if (data.npcName.IndexOf("marina", StringComparison.OrdinalIgnoreCase) >= 0) return "marina";
            if (data.npcName.IndexOf("amelia", StringComparison.OrdinalIgnoreCase) >= 0) return "amelia";
            if (data.npcName.IndexOf("lucas", StringComparison.OrdinalIgnoreCase) >= 0) return "lucas";
            if (data.npcName.IndexOf("sofia", StringComparison.OrdinalIgnoreCase) >= 0 || data.npcName.IndexOf("sofía", StringComparison.OrdinalIgnoreCase) >= 0) return "sofia";
            return data.npcName.ToLowerInvariant();
        }
    }
}
