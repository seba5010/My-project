using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Widget de Seguimiento Activo de Misiones en el HUD (VDC-L2-07 + VDC-L2-08).
    /// Muestra siempre el próximo objetivo en la esquina superior derecha (R14),
    /// se refresca por eventos de QuestManager sin Update por frame, y presenta un
    /// toast de esquina de 2.5 s al cobrar recompensas sin usar modales centrales.
    /// </summary>
    public class QuestHUDTrackerUI : MonoBehaviour
    {
        public static QuestHUDTrackerUI Instance { get; private set; }

        public const float MaxCardWidth = 440f;
        public const float CardHeight = 132f;
        public const float RewardToastDurationSeconds = 2.5f;
        public const int MaxQueuedToasts = 8;
        private const float ToastHeight = 64f;
        private const float HorizontalMargin = 16f;
        private const int MinFontSize = 14;

        [Header("UI References")]
        public RectTransform trackerCard;
        public CanvasGroup trackerCanvasGroup;
        public Text headerText;
        public Text titleText;
        public Text progressText;
        public Slider progressBar;
        public Image progressFill;
        public Button cardButton;
        public Button viewButton;
        public Text viewButtonText;

        [Header("Reward Toast (L2-08)")]
        public RectTransform rewardToastPanel;
        public CanvasGroup rewardToastCanvasGroup;
        public Text rewardToastText;

        private float topOffset = 98f;
        private Coroutine toastHideCoroutine;
        private bool eventsSubscribed;
        private readonly System.Collections.Generic.Queue<string> rewardToastQueue = new System.Collections.Generic.Queue<string>();

        public int QueuedToastCount => rewardToastQueue.Count;

        public bool IsVisible =>
            trackerCard != null &&
            trackerCard.gameObject.activeInHierarchy &&
            (trackerCanvasGroup == null || trackerCanvasGroup.alpha > 0.01f);

        public bool IsRewardToastVisible =>
            rewardToastPanel != null &&
            rewardToastPanel.gameObject.activeInHierarchy &&
            (rewardToastCanvasGroup == null || rewardToastCanvasGroup.alpha > 0.01f);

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
        }

        private void OnEnable()
        {
            SubscribeToEvents();
            RefreshDisplay();
        }

        private void Start()
        {
            LevelUpModalUI.Install(this);
            RefreshDisplay();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
            HideRewardToast();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            StopToastCoroutine();
            rewardToastQueue.Clear();
            if (Instance == this) Instance = null;
        }

        private void SubscribeToEvents()
        {
            if (eventsSubscribed) return;
            eventsSubscribed = true;

            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
            QuestManager.OnQuestsChanged += HandleQuestsChanged;
            QuestManager.OnQuestRewardClaimed -= HandleQuestRewardClaimed;
            QuestManager.OnQuestRewardClaimed += HandleQuestRewardClaimed;

            GameEvents.OnQuestProgressMade -= HandleQuestProgress;
            GameEvents.OnQuestProgressMade += HandleQuestProgress;
            GameEvents.OnQuestCompleted -= HandleQuestCompleted;
            GameEvents.OnQuestCompleted += HandleQuestCompleted;
            GameEvents.OnQuestReadyToClaim -= HandleQuestReadyToClaim;
            GameEvents.OnQuestReadyToClaim += HandleQuestReadyToClaim;
            GameEvents.OnMerchantMissionStarted -= HandleMissionStarted;
            GameEvents.OnMerchantMissionStarted += HandleMissionStarted;
        }

        private void UnsubscribeFromEvents()
        {
            if (!eventsSubscribed) return;
            eventsSubscribed = false;

            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
            QuestManager.OnQuestRewardClaimed -= HandleQuestRewardClaimed;

            GameEvents.OnQuestProgressMade -= HandleQuestProgress;
            GameEvents.OnQuestCompleted -= HandleQuestCompleted;
            GameEvents.OnQuestReadyToClaim -= HandleQuestReadyToClaim;
            GameEvents.OnMerchantMissionStarted -= HandleMissionStarted;
        }

        public static QuestHUDTrackerUI EnsureInstalled(HUDController hud = null)
        {
            if (Instance != null) return Instance;

            var existing = UnityEngine.Object.FindAnyObjectByType<QuestHUDTrackerUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.RefreshDisplay();
                return existing;
            }

            Transform parent = hud != null ? hud.transform : null;
            if (parent == null)
            {
                Canvas mainCanvas = UICanvasHelper.FindInterfaceCanvas();
                if (mainCanvas != null) parent = mainCanvas.transform;
            }

            GameObject go = new GameObject("QuestHUDTrackerUI", typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            var comp = go.AddComponent<QuestHUDTrackerUI>();
            Instance = comp;
            comp.RefreshDisplay();
            return comp;
        }

        public void EnsureLayout()
        {
            // El contenedor raíz cubre el HUD completo para anclar la tarjeta y el toast
            // en la esquina superior derecha (R14) sin quedar centrados.
            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            if (trackerCard == null)
            {
                BuildTrackerCard();
            }

            if (rewardToastPanel == null)
            {
                BuildRewardToast();
            }

            ApplyResponsiveLayout(topOffset);

            // L4-12: en EditMode (y si el HUD instala el tracker antes de su OnEnable) no corren
            // OnEnable/Start, y sin suscripción el toast de cobro (L2-08) nunca aparecía.
            // SubscribeToEvents es idempotente; solo se engancha si el componente está activo
            // para respetar el ciclo OnEnable/OnDisable.
            if (enabled && gameObject.activeInHierarchy)
            {
                SubscribeToEvents();
            }
        }

        private void BuildTrackerCard()
        {
            var cardGO = new GameObject("TrackerCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
            cardGO.transform.SetParent(transform, false);
            trackerCard = (RectTransform)cardGO.transform;
            trackerCard.anchorMin = Vector2.one;
            trackerCard.anchorMax = Vector2.one;
            trackerCard.pivot = Vector2.one;
            trackerCard.sizeDelta = new Vector2(380f, CardHeight);
            trackerCard.anchoredPosition = new Vector2(-HorizontalMargin, -this.topOffset);

            trackerCanvasGroup = cardGO.GetComponent<CanvasGroup>();
            SetCanvasGroupVisible(trackerCanvasGroup, false);

            var bg = cardGO.GetComponent<Image>();
            bg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef && spriteRef != null ? spriteRef
                     : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice"));
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.98f, 0.96f, 0.92f, 0.96f);
            bg.raycastTarget = false;

            // Conserva Button en TrackerCard para compatibilidad; la interacción táctil
            // principal se canaliza por el botón explícito "Misiones" (fondos raycastTarget=false).
            cardButton = cardGO.GetComponent<Button>();
            cardButton.targetGraphic = bg;
            cardButton.onClick.AddListener(OnCardClicked);
            UIFontHelper.SetupButton(cardButton, 1.02f, 0.98f);
            // L4-12: SetupButton fuerza raycastTarget = true en el targetGraphic; el fondo de la
            // tarjeta debe quedar en false (R14/R27, regla 4.6.1) para no tapar el mundo ni el HUD.
            // El toque se canaliza por el botón explícito "Misiones".
            bg.raycastTarget = false;

            // Borde ornamental de madera
            var borderGO = new GameObject("WoodBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGO.transform.SetParent(trackerCard, false);
            var bRt = (RectTransform)borderGO.transform;
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(-2f, -2f);
            bRt.offsetMax = new Vector2(2f, 2f);
            var bImg = borderGO.GetComponent<Image>();
            bImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                       : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice"));
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.fillCenter = false; // solo el marco: el centro tapaba el pergamino
            bImg.pixelsPerUnitMultiplier = 3.5f; // marco fino
            bImg.color = new Color(0.60f, 0.42f, 0.28f, 0.90f);
            bImg.raycastTarget = false;
            borderGO.transform.SetAsFirstSibling();

            // Icono de pergamino
            var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            iconGO.transform.SetParent(trackerCard, false);
            var iconRt = (RectTransform)iconGO.transform;
            iconRt.anchorMin = new Vector2(0f, 1f);
            iconRt.anchorMax = new Vector2(0f, 1f);
            iconRt.pivot = new Vector2(0f, 1f);
            iconRt.sizeDelta = new Vector2(28f, 28f);
            iconRt.anchoredPosition = new Vector2(12f, -12f);
            var iconText = iconGO.GetComponent<Text>();
            iconText.text = "📜";
            UIFontHelper.ApplyCozyStyle(iconText, 20, new Color(0.30f, 0.20f, 0.12f), false);
            iconText.alignment = TextAnchor.MiddleCenter;
            iconText.raycastTarget = false;

            // Header "HISTORIA" / "MISIÓN ACTIVA" / "¡RECOMPENSA LISTA!"
            var headGO = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));
            headGO.transform.SetParent(trackerCard, false);
            var headRt = (RectTransform)headGO.transform;
            headRt.anchorMin = new Vector2(0f, 1f);
            headRt.anchorMax = new Vector2(1f, 1f);
            headRt.pivot = new Vector2(0f, 1f);
            headRt.offsetMin = new Vector2(44f, -36f);
            headRt.offsetMax = new Vector2(-12f, -14f);
            headerText = headGO.GetComponent<Text>();
            headerText.text = "MISIÓN ACTIVA";
            UIFontHelper.ApplyCozyStyle(headerText, MinFontSize, new Color(0.72f, 0.42f, 0.08f), true);
            headerText.alignment = TextAnchor.MiddleLeft;
            headerText.raycastTarget = false;

            // Título de la Misión
            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleGO.transform.SetParent(trackerCard, false);
            var titleRt = (RectTransform)titleGO.transform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.offsetMin = new Vector2(44f, -60f);
            titleRt.offsetMax = new Vector2(-12f, -34f);
            titleText = titleGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(titleText, 16, new Color(0.18f, 0.12f, 0.08f), false);
            UIFontHelper.ApplyShadow(titleText, new Color(0.95f, 0.90f, 0.82f, 0.80f), new Vector2(1f, -1f));
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            // R28.4: con Texto Grande el título puede ocupar una 2ª línea; no truncar.
            titleText.verticalOverflow = VerticalWrapMode.Overflow;
            titleText.raycastTarget = false;

            // Descripción corta + progreso / "Lista para cobrar"
            var progGO = new GameObject("ProgressText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            progGO.transform.SetParent(trackerCard, false);
            var progRt = (RectTransform)progGO.transform;
            progRt.anchorMin = new Vector2(0f, 1f);
            progRt.anchorMax = new Vector2(1f, 1f);
            progRt.pivot = new Vector2(0f, 1f);
            progRt.offsetMin = new Vector2(44f, -91f);
            progRt.offsetMax = new Vector2(-12f, -56f);
            progressText = progGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(progressText, MinFontSize, new Color(0.28f, 0.20f, 0.14f), false);
            progressText.alignment = TextAnchor.MiddleLeft;
            progressText.horizontalOverflow = HorizontalWrapMode.Wrap;
            // R28.4: la descripción puede envolver a 2 líneas al escalar; no truncar.
            progressText.verticalOverflow = VerticalWrapMode.Overflow;
            progressText.raycastTarget = false;

            // Barra de progreso anclada estrictamente a Vector2.zero (R28.3)
            var sliderGO = new GameObject("ProgressBar", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(trackerCard, false);
            var sRt = (RectTransform)sliderGO.transform;
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.zero;
            sRt.pivot = Vector2.zero;
            sRt.anchoredPosition = new Vector2(44f, 16f);
            sRt.sizeDelta = new Vector2(222f, 14f);

            progressBar = sliderGO.GetComponent<Slider>();
            progressBar.interactable = false;
            progressBar.transition = Selectable.Transition.None;

            var bgBarGO = new GameObject("Bg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgBarGO.transform.SetParent(sliderGO.transform, false);
            var bgRt = (RectTransform)bgBarGO.transform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.pivot = Vector2.zero;
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            var bImg2 = bgBarGO.GetComponent<Image>();
            bImg2.color = new Color(0.82f, 0.78f, 0.72f);
            bImg2.raycastTarget = false;

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGO.transform, false);
            var faRt = (RectTransform)fillArea.transform;
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.pivot = Vector2.zero;
            faRt.offsetMin = faRt.offsetMax = Vector2.zero;

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGO.transform.SetParent(fillArea.transform, false);
            var fRt = (RectTransform)fillGO.transform;
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.pivot = Vector2.zero;
            fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            progressFill = fillGO.GetComponent<Image>();
            progressFill.color = new Color(0.22f, 0.68f, 0.32f);
            progressFill.raycastTarget = false;

            progressBar.fillRect = fRt;
            progressBar.minValue = 0f;
            progressBar.maxValue = 1f;

            // Botón explícito "Misiones" que abre PhoneUIController.ShowMissions
            var viewBtnGO = new GameObject("ViewButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            viewBtnGO.transform.SetParent(trackerCard, false);
            var viewRt = (RectTransform)viewBtnGO.transform;
            viewRt.anchorMin = new Vector2(1f, 0f);
            viewRt.anchorMax = new Vector2(1f, 0f);
            viewRt.pivot = new Vector2(1f, 0f);
            viewRt.anchoredPosition = new Vector2(-12f, 10f);
            viewRt.sizeDelta = new Vector2(90f, 30f);

            var viewImg = viewBtnGO.GetComponent<Image>();
            viewImg.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_wood_9slice");
            if (viewImg.sprite != null) viewImg.type = Image.Type.Sliced;
            viewImg.color = new Color(0.24f, 0.56f, 0.28f, 0.98f);
            viewImg.raycastTarget = true;

            viewButton = viewBtnGO.GetComponent<Button>();
            viewButton.targetGraphic = viewImg;
            viewButton.onClick.AddListener(OnCardClicked);
            UIFontHelper.SetupButton(viewButton, 1.04f, 0.96f);

            var viewTextGO = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            viewTextGO.transform.SetParent(viewBtnGO.transform, false);
            var viewTextRt = (RectTransform)viewTextGO.transform;
            viewTextRt.anchorMin = Vector2.zero;
            viewTextRt.anchorMax = Vector2.one;
            viewTextRt.offsetMin = Vector2.zero;
            viewTextRt.offsetMax = Vector2.zero;
            viewButtonText = viewTextGO.GetComponent<Text>();
            viewButtonText.text = "Misiones";
            UIFontHelper.ApplyCozyStyle(viewButtonText, MinFontSize, Color.white, true);
            viewButtonText.alignment = TextAnchor.MiddleCenter;
            viewButtonText.raycastTarget = false;
        }

        private void BuildRewardToast()
        {
            var toastGO = new GameObject("RewardToast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            toastGO.transform.SetParent(transform, false);
            rewardToastPanel = (RectTransform)toastGO.transform;
            // Visible sobre el teléfono (850), sin GraphicRaycaster.
            var toastCanvas = toastGO.AddComponent<Canvas>();
            toastCanvas.overrideSorting = true;
            toastCanvas.sortingOrder = 851;
            rewardToastPanel.anchorMin = Vector2.one;
            rewardToastPanel.anchorMax = Vector2.one;
            rewardToastPanel.pivot = Vector2.one;
            rewardToastPanel.sizeDelta = new Vector2(380f, ToastHeight);
            rewardToastPanel.anchoredPosition = new Vector2(-HorizontalMargin, -(this.topOffset + CardHeight + 8f));

            rewardToastCanvasGroup = toastGO.GetComponent<CanvasGroup>();
            SetCanvasGroupVisible(rewardToastCanvasGroup, false);

            var bg = toastGO.GetComponent<Image>();
            bg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef && spriteRef != null ? spriteRef
                     : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice"));
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.enabled = bg.sprite != null;
            bg.color = new Color(1.0f, 0.95f, 0.80f, 0.97f);
            bg.raycastTarget = false;

            var borderGO = new GameObject("WoodBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGO.transform.SetParent(rewardToastPanel, false);
            var bRt = (RectTransform)borderGO.transform;
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(-2f, -2f);
            bRt.offsetMax = new Vector2(2f, 2f);
            var bImg = borderGO.GetComponent<Image>();
            bImg.sprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                       : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice"));
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.fillCenter = false; // solo el marco: el centro tapaba el pergamino
            bImg.pixelsPerUnitMultiplier = 3.5f; // marco fino
            bImg.color = new Color(0.82f, 0.56f, 0.14f, 0.95f);
            bImg.raycastTarget = false;
            borderGO.transform.SetAsFirstSibling();
            bImg.enabled = bImg.sprite != null;

            var coin = new GameObject("Coin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            coin.transform.SetParent(rewardToastPanel, false);
            coin.sprite = Resources.Load<Sprite>("UI/Icons/ui_icon_coin_3d");
            coin.enabled = coin.sprite != null;
            coin.raycastTarget = false;
            coin.preserveAspect = true;
            coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coin.rectTransform.anchoredPosition = new Vector2(30f, 0f);
            coin.rectTransform.sizeDelta = new Vector2(32f, 32f);

            var textGO = new GameObject("RewardToastText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textGO.transform.SetParent(rewardToastPanel, false);
            var textRt = (RectTransform)textGO.transform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(coin.enabled ? 54f : 14f, 8f);
            textRt.offsetMax = new Vector2(-14f, -8f);
            rewardToastText = textGO.GetComponent<Text>();
            rewardToastText.text = string.Empty;
            UIFontHelper.ApplyCozyStyle(rewardToastText, MinFontSize, new Color(0.20f, 0.12f, 0.06f), false);
            rewardToastText.alignment = TextAnchor.MiddleLeft;
            rewardToastText.resizeTextForBestFit = true;
            rewardToastText.resizeTextMinSize = MinFontSize;
            // Sincronizado con VDC_TextScale: BestFit no debe neutralizar Texto Grande.
            rewardToastText.resizeTextMaxSize = Mathf.Max(16, UIFontHelper.ScaleFontSize(MinFontSize));
            rewardToastText.horizontalOverflow = HorizontalWrapMode.Wrap;
            rewardToastText.verticalOverflow = VerticalWrapMode.Truncate;
            rewardToastText.raycastTarget = false;
        }

        /// <summary>
        /// Coloca la tarjeta y el toast en la esquina superior derecha (R14) debajo
        /// de la barra superior. El offset se expresa en unidades del canvas del HUD.
        /// </summary>
        public void ApplyResponsiveLayout(float topOffset)
        {
            this.topOffset = Mathf.Max(0f, topOffset);

            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            float availableWidth = rootRect != null ? rootRect.rect.width : 0f;
            float cardWidth = availableWidth > 0f
                ? Mathf.Min(MaxCardWidth, Mathf.Max(260f, availableWidth - (HorizontalMargin * 2f)))
                : 380f;

            if (trackerCard != null)
            {
                trackerCard.anchorMin = Vector2.one;
                trackerCard.anchorMax = Vector2.one;
                trackerCard.pivot = Vector2.one;
                trackerCard.sizeDelta = new Vector2(cardWidth, CardHeight);
                trackerCard.anchoredPosition = new Vector2(-HorizontalMargin, -this.topOffset);
            }

            if (progressBar != null)
            {
                var sRt = progressBar.GetComponent<RectTransform>();
                if (sRt != null)
                {
                    sRt.anchorMin = Vector2.zero;
                    sRt.anchorMax = Vector2.zero;
                    sRt.pivot = Vector2.zero;
                    sRt.anchoredPosition = new Vector2(44f, 16f);
                    float barWidth = Mathf.Max(80f, cardWidth - 44f - 114f);
                    sRt.sizeDelta = new Vector2(barWidth, 14f);
                }
            }

            if (rewardToastPanel != null)
            {
                rewardToastPanel.anchorMin = Vector2.one;
                rewardToastPanel.anchorMax = Vector2.one;
                rewardToastPanel.pivot = Vector2.one;
                rewardToastPanel.sizeDelta = new Vector2(cardWidth, ToastHeight);
                rewardToastPanel.anchoredPosition = new Vector2(-HorizontalMargin, -(this.topOffset + CardHeight + 8f));
            }
        }

        public void RefreshDisplay()
        {
            EnsureLayout();

            ActiveQuest primaryQuest = SelectPrimaryActiveQuest();
            SetTrackerVisible(true);
            if (primaryQuest == null)
            {
                // VDC-L3-05: sin misión activa, el tracker anuncia el próximo hito de reputación.
                headerText.text = "PRÓXIMO OBJETIVO · " + BuildReputationBadge();
                titleText.text = TruncateShortDescription(ReputationMilestones.BuildTrackerHint(), 40);
                progressText.text = "Misiones: abre la app para revisar encargos.";
                progressBar.value = 0f;
                return;
            }

            var qData = primaryQuest.questData;
            if (titleText != null)
            {
                titleText.text = string.IsNullOrEmpty(qData.title) ? "Misión en curso" : qData.title;
            }

            int current = primaryQuest.currentProgress;
            int required = Mathf.Max(1, qData.requiredAmount);
            float ratio = Mathf.Clamp01((float)current / required);
            bool readyToClaim = QuestManager.Instance.IsReadyToClaim(primaryQuest);

            if (headerText != null)
            {
                string headerLabel = readyToClaim ? "PRÓXIMO OBJETIVO · COBRAR" : "PRÓXIMO OBJETIVO";
                headerText.text = headerLabel + " · " + BuildReputationBadge();
                headerText.color = readyToClaim
                    ? new Color(0.85f, 0.55f, 0.08f)
                    : new Color(0.72f, 0.42f, 0.08f);
            }

            if (progressText != null)
            {
                if (readyToClaim)
                {
                    progressText.text = "Lista para cobrar · Abre MISIONES";
                }
                else
                {
                    string description = QuestManager.GetObjectiveText(qData, preferHint: true);
                    if (string.IsNullOrEmpty(description)) description = "Completa el objetivo";
                    string target = ResolveTargetLabel(qData);
                    if (!string.IsNullOrEmpty(target) && description.IndexOf(target, System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        description += " · " + target;
                    }
                    description = TruncateShortDescription(description, 52);
                    progressText.text = $"{description}  <b><color=#1B5E20>({current}/{required})</color></b>";
                }
            }

            if (progressBar != null)
            {
                progressBar.value = ratio;
            }

            if (progressFill != null)
            {
                progressFill.color = (readyToClaim || ratio >= 1f)
                    ? new Color(0.96f, 0.74f, 0.18f) // Dorado completo
                    : new Color(0.22f, 0.68f, 0.32f); // Verde progreso
            }
        }

        /// <summary>
        /// Insignia compacta de estrellas de reputación del restaurante (VDC-L3-05),
        /// visible en la cabecera del tracker sin añadir líneas ni romper el layout.
        /// </summary>
        public static string BuildReputationBadge()
        {
            float stars = ReputationMilestones.ReadCurrentStars();
            return "★" + stars.ToString("0.#") + "/" + ReputationMilestones.MaxStars;
        }

        /// <summary>
        /// Muestra un toast de esquina durante 2.5 s al cobrar una misión (VDC-L2-08)
        /// y reproduce PlayCoin. Nunca abre un modal central.
        /// </summary>
        public void ShowRewardClaimedToast(QuestSO quest)
        {
            if (quest == null) return;
            EnsureLayout();

            string questTitle = string.IsNullOrEmpty(quest.title) ? "Misión" : quest.title;
            string message = $"+{ChileanCurrency.Format(quest.rewardCoins)} oro   +{quest.rewardXP} XP\nMisión completada: {TruncateShortDescription(questTitle, 32)}";

            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();

            EnqueueOrShowRewardToast(message);
        }

        /// <summary>
        /// Muestra en el toast de esquina (R14) el aviso de un hito de reputación cobrado
        /// (VDC-L3-05). Devuelve false si el tracker aún no puede mostrarlo.
        /// </summary>
        public bool ShowMilestoneToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return false;
            EnsureLayout();
            if (rewardToastText == null) return false;

            EnqueueOrShowRewardToast(message);
            return true;
        }

        private void EnqueueOrShowRewardToast(string message)
        {
            if (IsRewardToastVisible)
            {
                while (rewardToastQueue.Count >= MaxQueuedToasts)
                {
                    rewardToastQueue.Dequeue();
                }
                rewardToastQueue.Enqueue(message);
                return;
            }

            DisplayRewardToastImmediate(message);
        }

        private void DisplayRewardToastImmediate(string message)
        {
            if (rewardToastText != null)
            {
                rewardToastText.text = message;
            }
            SetCanvasGroupVisible(rewardToastCanvasGroup, true, interactive: false);

            StopToastCoroutine();
            if (Application.isPlaying && isActiveAndEnabled)
            {
                toastHideCoroutine = StartCoroutine(HideRewardToastAfterDelay(RewardToastDurationSeconds));
            }
        }

        public void HideRewardToast()
        {
            StopToastCoroutine();
            rewardToastQueue.Clear();
            SetCanvasGroupVisible(rewardToastCanvasGroup, false, interactive: false);
        }

        private IEnumerator HideRewardToastAfterDelay(float seconds)
        {
            float remaining = seconds;
            while (remaining > 0f)
            {
                if (!PauseMenuUI.IsPaused && Time.timeScale > 0.001f)
                {
                    remaining -= Time.unscaledDeltaTime;
                }
                yield return null;
            }

            if (rewardToastQueue.Count > 0)
            {
                string nextMessage = rewardToastQueue.Dequeue();
                if (rewardToastText != null)
                {
                    rewardToastText.text = nextMessage;
                }
                SetCanvasGroupVisible(rewardToastCanvasGroup, true, interactive: false);
                toastHideCoroutine = StartCoroutine(HideRewardToastAfterDelay(RewardToastDurationSeconds));
                yield break;
            }

            SetCanvasGroupVisible(rewardToastCanvasGroup, false, interactive: false);
            toastHideCoroutine = null;
        }

        private void StopToastCoroutine()
        {
            if (toastHideCoroutine != null)
            {
                StopCoroutine(toastHideCoroutine);
                toastHideCoroutine = null;
            }
        }

        private void SetTrackerVisible(bool visible)
        {
            if (trackerCard == null) return;
            if (trackerCanvasGroup == null)
            {
                trackerCanvasGroup = (trackerCard.GetComponent<CanvasGroup>() is var canvasGroupRef && canvasGroupRef != null ? canvasGroupRef
                    : trackerCard.gameObject.AddComponent<CanvasGroup>());
            }

            bool wasVisible = trackerCanvasGroup.alpha > 0.01f;
            SetCanvasGroupVisible(trackerCanvasGroup, visible, interactive: visible);

            if (wasVisible != visible)
            {
                if (HUDController.Instance is var hUDControllerRef && hUDControllerRef != null) hUDControllerRef.RefreshResponsiveLayout();
            }
        }

        private static void SetCanvasGroupVisible(CanvasGroup group, bool visible, bool interactive = false)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible && interactive;
            group.blocksRaycasts = visible && interactive;
        }

        private static string TruncateShortDescription(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxChars) return text ?? string.Empty;
            return text.Substring(0, maxChars - 1).TrimEnd() + "…";
        }

        private static string ResolveTargetLabel(QuestSO quest)
        {
            return ResolveQuestTargetLabel(quest);
        }

        /// <summary>
        /// Resuelve el nombre legible del objetivo (receta o ingrediente) de una misión.
        /// Compartido con el widget Próximo objetivo del teléfono (VDC-PH-03).
        /// </summary>
        public static string ResolveQuestTargetLabel(QuestSO quest)
        {
            if (quest == null || string.IsNullOrEmpty(quest.targetID)) return "";

            switch (quest.questType)
            {
                case QuestType.CookDishes:
                case QuestType.ServeCustomers:
                case QuestType.MasterRecipe:
                case QuestType.ReachRecipeStars:
                    RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + quest.targetID);
                    return recipe != null ? recipe.recipeName : "";

                case QuestType.HarvestCrops:
                case QuestType.CollectIngredients:
                    IngredientSO ingredient = Resources.Load<IngredientSO>("Ingredients/" + quest.targetID);
                    return ingredient != null ? ingredient.ingredientName : "";

                default:
                    return "";
            }
        }

        // El teléfono y el HUD comparten la prioridad definida en QuestManager.
        public static ActiveQuest SelectPrimaryActiveQuest(QuestManager manager = null)
        {
            QuestManager source = manager != null ? manager : QuestManager.Instance;
            if (source == null) return null;
            var pinned = source.GetPinnedQuest();
            if (pinned != null) return pinned;
            QuestSO objective = source.GetNextObjective();
            if (objective == null) return null;
            ActiveQuest primary = null;
            ActiveQuest readySecondary = null;
            foreach (var quest in source.activeQuests)
            {
                if (quest == null || !quest.isAccepted || quest.isCompleted || quest.questData == null) continue;
                if (quest.questData == objective) primary = quest;
                if (readySecondary == null && source.IsReadyToClaim(quest) &&
                    QuestManager.GetEffectiveCategory(quest.questData) == QuestCategory.Secundaria)
                    readySecondary = quest;
            }
            return source.IsReadyToClaim(primary) ? primary : readySecondary ?? primary;
        }

        private void HandleQuestsChanged()
        {
            RefreshDisplay();
        }

        private void HandleQuestRewardClaimed(QuestSO quest)
        {
            ShowRewardClaimedToast(quest);
            RefreshDisplay();
        }

        private void HandleQuestProgress(QuestType type, string target, int amount)
        {
            RefreshDisplay();
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            RefreshDisplay();
        }

        private void HandleQuestReadyToClaim(QuestSO quest)
        {
            RefreshDisplay();
        }

        private void HandleMissionStarted(string merchantID, string missionID)
        {
            RefreshDisplay();
        }

        private void OnCardClicked()
        {
            PhoneUIController phone = PhoneUIController.Instance;
            if (phone == null) phone = PhoneUIController.EnsureInstalled();
            if (phone != null) phone.OpenTrackedMission(SelectPrimaryActiveQuest());
        }
    }
}
