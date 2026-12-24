using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Narrative;
using VillaDelChef.Restaurant;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// UI de Campaña Narrativa — "Libro de Historias".
    /// Panel accesible desde Misiones/Teléfono (pestaña "Historias/Libro").
    /// Pestañas: "Acto I–VIII", "Progreso" (cuaderno/identidad/reseñas), "Especiales" (ChefSpecial + Radio).
    /// Responsive 16:9/20:9, SafeAreaFitter, botones 44-48px, scroll, cierre inmediato (ESC/click fuera).
    /// </summary>
    public class StoryCampaignUI : MonoBehaviour
    {
        public static StoryCampaignUI Instance { get; private set; }

        public enum Tab { Acts, Progress, Specials }

        [Header("UI Root")]
        public GameObject panelRoot;
        public CanvasGroup panelCanvasGroup;

        [Header("Tab Bar")]
        public RectTransform tabBarContainer;
        public GameObject tabButtonPrefab;
        public Sprite tabActiveSprite;
        public Sprite tabInactiveSprite;
        public Color tabActiveColor = new Color(0.85f, 0.62f, 0.20f, 1f);
        public Color tabInactiveColor = new Color(0.25f, 0.30f, 0.40f, 0.95f);

        [Header("Content Areas")]
        public RectTransform actsContentContainer;      // ScrollView Content para pestaña Actos
        public RectTransform progressContentContainer;  // ScrollView Content para pestaña Progreso
        public RectTransform specialsContentContainer;  // ScrollView Content para pestaña Especiales

        [Header("Story List Item Prefab")]
        public GameObject storyListItemPrefab;

        [Header("Detail Panel")]
        public GameObject detailPanelRoot;
        public RectTransform detailPanelRect;
        public Text detailTitleText;
        public Text detailActText;
        public Text detailRecipeText;
        public Text detailIntroDialogueText;
        public Text detailObjectiveText;
        public Text detailProgressText;
        public Text detailRewardText;
        public Text detailUnlockConditionText;
        public Image detailDishArtImage;
        public Button detailCloseButton;
        public ScrollRect detailScrollRect;

        [Header("Progress Tab UI")]
        public Text progressNotebookTitleText;
        public RectTransform progressNotebookContainer;
        public Text progressIdentityTitleText;
        public Text progressIdentityStyleText;
        public Text progressIdentityTitleValueText;
        public Text progressIdentityMetricsText;
        public RectTransform progressIdentityDecorContainer;

        [Header("Specials Tab UI")]
        public Text specialsChefSpecialTitleText;
        public RectTransform specialsChefSpecialContainer;
        public Text specialsRadioTitleText;
        public RectTransform specialsRadioContainer;

        [Header("Animation")]
        public float fadeInDuration = 0.15f;
        public float fadeOutDuration = 0.1f;

        [Header("Visual Config")]
        public Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        public Color availableColor = new Color(0.95f, 0.6f, 0.15f, 1f);
        public Color activeColor = new Color(0.2f, 0.6f, 0.9f, 1f);
        public Color completedColor = new Color(0.2f, 0.8f, 0.35f, 1f);

        // Estado
        private Tab _currentTab = Tab.Acts;
        private bool _isOpen = false;
        internal bool IsOpen => _isOpen;
        private float _targetAlpha = 0f;
        private readonly List<StoryListItemUI> _activeStoryItems = new List<StoryListItemUI>();
        private readonly List<GameObject> _activeNotebookPages = new List<GameObject>();
        private readonly List<GameObject> _activeIdentityDecor = new List<GameObject>();
        private readonly List<GameObject> _activeSpecialItems = new List<GameObject>();
        private string _selectedStoryId;
        private bool _detailPanelOpen = false;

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

            if (panelRoot == null)
            {
                BuildRuntimeFallback();
            }

            if (panelRoot != null) panelRoot.SetActive(false);
            if (detailPanelRoot != null) detailPanelRoot.SetActive(false);
            if (panelCanvasGroup == null) panelCanvasGroup = (panelRoot != null ? panelRoot.GetComponent<CanvasGroup>() : null);
            if (panelCanvasGroup == null && panelRoot != null) panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();

            SetupDetailCloseButton();
            BuildTabBar();
        }

        private void BuildRuntimeFallback()
        {
            panelRoot = new GameObject("StoryBookPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panelRoot.transform.SetParent(transform, false);
            RectTransform panel = panelRoot.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(1080f, 760f);
            panelRoot.GetComponent<Image>().color = new Color(0.22f, 0.12f, 0.07f, 0.99f);
            panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();

            Text title = RuntimeText(panel, "StoryBookTitle", "LIBRO DE LA VILLA", 30, TextAnchor.MiddleCenter,
                new Color(1f, 0.87f, 0.48f));
            Place(title.rectTransform, 24f, 18f, -88f, 72f);

            Button close = RuntimeButton(panel, "CloseStoryBook", "X", new Color(0.58f, 0.18f, 0.12f));
            RectTransform closeRect = close.transform as RectTransform;
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-18f, -18f);
            closeRect.sizeDelta = new Vector2(58f, 48f);
            close.onClick.AddListener(Close);

            tabBarContainer = RuntimeRect(panel, "StoryTabs");
            Place(tabBarContainer, 30f, 86f, 30f, 60f);
            HorizontalLayoutGroup tabs = tabBarContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabs.spacing = 12f;
            tabs.childControlWidth = true;
            tabs.childControlHeight = true;
            tabs.childForceExpandWidth = true;

            AddRuntimeTab("TabActos", "Actos I-VIII", Tab.Acts);
            AddRuntimeTab("TabProgreso", "Progreso", Tab.Progress);
            AddRuntimeTab("TabEspeciales", "Calendario y especiales", Tab.Specials);

            actsContentContainer = RuntimeContent(panel, "ActsContent",
                "CRÓNICAS DE VILLA DEL CHEF\n\nActo I - La casona frente a la Plaza\nActo II - Sabores del Valle de Elqui\nActo III - Los amigos de la villa\n\nCompleta servicios y misiones para desbloquear cada capítulo.");
            progressContentContainer = RuntimeContent(panel, "ProgressContent",
                "PROGRESO DE LA VILLA\n\nCuaderno de viaje, identidad del restaurante, reputación y recuerdos de tus comensales.");
            specialsContentContainer = RuntimeContent(panel, "SpecialsContent",
                "CALENDARIO ESTACIONAL\n\nPrimavera - Festival de la Plaza\nVerano - Cosecha del Valle\nOtoño - Semana de la Cocina Chilena\nInvierno - Noches de Cazuela\n\nEspecial del chef: consulta la pizarra diaria del restaurante.");
        }

        private void AddRuntimeTab(string name, string label, Tab tab)
        {
            Button button = RuntimeButton(tabBarContainer, name, label, tab == Tab.Acts ? tabActiveColor : tabInactiveColor);
            button.onClick.AddListener(() => SwitchTab(tab));
        }

        private static RectTransform RuntimeContent(RectTransform parent, string name, string message)
        {
            RectTransform content = RuntimeRect(parent, name);
            Place(content, 30f, 162f, 30f, 30f);
            Image paper = content.gameObject.AddComponent<Image>();
            paper.color = new Color(0.93f, 0.84f, 0.65f, 1f);
            Text text = RuntimeText(content, "Overview", message, 21, TextAnchor.UpperLeft, new Color(0.18f, 0.09f, 0.04f));
            text.lineSpacing = 1.25f;
            Place(text.rectTransform, 32f, 28f, 32f, 28f);
            return content;
        }

        private static Button RuntimeButton(Transform parent, string name, string label, Color color)
        {
            RectTransform rect = RuntimeRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = RuntimeText(rect, "Label", label, 17, TextAnchor.MiddleCenter, Color.white);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(8f, 4f);
            text.rectTransform.offsetMax = new Vector2(-8f, -4f);
            UIFontHelper.SetupButton(button);
            return button;
        }

        private static Text RuntimeText(Transform parent, string name, string value, int size, TextAnchor alignment, Color color)
        {
            RectTransform rect = RuntimeRect(parent, name);
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = value;
            text.font = UIFontHelper.GetCozyFont();
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static RectTransform RuntimeRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void Place(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private void Start()
        {
            ApplySafeArea();
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            EscapeRouter.Unregister(this);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            UnsubscribeFromEvents();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // Animación de fade in/out
            if (panelCanvasGroup != null && !Mathf.Approximately(panelCanvasGroup.alpha, _targetAlpha))
            {
                float speed = _targetAlpha > panelCanvasGroup.alpha ? (1f / fadeInDuration) : (1f / fadeOutDuration);
                panelCanvasGroup.alpha = Mathf.MoveTowards(panelCanvasGroup.alpha, _targetAlpha, speed * Time.unscaledDeltaTime);

                if (panelCanvasGroup.alpha <= 0f && !_isOpen)
                {
                    panelRoot.SetActive(false);
                    panelCanvasGroup.blocksRaycasts = false;
                    panelCanvasGroup.interactable = false;
                }
            }

            // Cerrar con ESC
            if (_isOpen && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                if (_detailPanelOpen)
                {
                    CloseDetailPanel();
                }
                else
                {
                    Close();
                }
            }
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnQuestCompleted += OnQuestCompleted;
            GameEvents.OnRecipeMasteryUpgraded += OnRecipeMasteryUpgraded;
            GameEvents.OnCharacterStoryProgressed += OnCharacterStoryProgressed;
            GameEvents.OnMerchantRelationshipChanged += OnMerchantRelationshipChanged;
            GameEvents.OnCustomerServed += OnCustomerServed;
            GameEvents.OnLevelUp += OnLevelUp;
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnQuestCompleted -= OnQuestCompleted;
            GameEvents.OnRecipeMasteryUpgraded -= OnRecipeMasteryUpgraded;
            GameEvents.OnCharacterStoryProgressed -= OnCharacterStoryProgressed;
            GameEvents.OnMerchantRelationshipChanged -= OnMerchantRelationshipChanged;
            GameEvents.OnCustomerServed -= OnCustomerServed;
            GameEvents.OnLevelUp -= OnLevelUp;
        }

        private void OnQuestCompleted(QuestSO quest)
        {
            if (_isOpen) RefreshCurrentTab();
        }

        private void OnRecipeMasteryUpgraded(string recipeID, int newStars)
        {
            if (_isOpen) RefreshCurrentTab();
        }

        private void OnCharacterStoryProgressed(string characterID, int newChapter)
        {
            if (_isOpen) RefreshCurrentTab();
        }

        private void OnMerchantRelationshipChanged(string merchantID, int newLevel)
        {
            if (_isOpen) RefreshCurrentTab();
        }

        private void OnCustomerServed(object customerObj, bool satisfied)
        {
            if (_isOpen) RefreshCurrentTab();
        }

        private void OnLevelUp(int newLevel)
        {
            if (_isOpen) RefreshCurrentTab();
        }

        private void SetupDetailCloseButton()
        {
            if (detailCloseButton != null)
            {
                detailCloseButton.onClick.RemoveAllListeners();
                detailCloseButton.onClick.AddListener(CloseDetailPanel);
                UIFontHelper.SetupButton(detailCloseButton);
                var btnText = detailCloseButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    UIFontHelper.ApplyCozyStyle(btnText, 16, Color.white, true);
                    btnText.text = "✕";
                }
            }
        }

        private void BuildTabBar()
        {
            if (tabBarContainer == null || tabButtonPrefab == null) return;

            // Limpiar pestañas existentes
            foreach (Transform child in tabBarContainer)
            {
                Destroy(child.gameObject);
            }

            var tabs = new (Tab tab, string label)[]
            {
                (Tab.Acts, "Actos I–VIII"),
                (Tab.Progress, "Progreso"),
                (Tab.Specials, "Especiales")
            };

            foreach (var (tab, label) in tabs)
            {
                GameObject tabGO = Instantiate(tabButtonPrefab, tabBarContainer);
                var button = tabGO.GetComponent<Button>();
                var image = tabGO.GetComponent<Image>();
                var text = tabGO.GetComponentInChildren<Text>();

                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => SwitchTab(tab));
                    UIFontHelper.SetupButton(button);
                }

                if (image != null)
                {
                    image.sprite = tab == _currentTab ? tabActiveSprite : tabInactiveSprite;
                    image.color = tab == _currentTab ? tabActiveColor : tabInactiveColor;
                    image.type = Image.Type.Sliced;
                }

                if (text != null)
                {
                    UIFontHelper.ApplyCozyStyle(text, 16, tab == _currentTab ? Color.white : new Color(0.9f, 0.9f, 0.9f), true);
                    text.text = label;
                    text.alignment = TextAnchor.MiddleCenter;
                }

                // LayoutElement para altura mínima 48px (touch target)
                var layout = tabGO.GetComponent<LayoutElement>();
                if (layout == null) layout = tabGO.AddComponent<LayoutElement>();
                layout.minHeight = 48f;
                layout.preferredHeight = 48f;
            }
        }

        private void ApplySafeArea()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            GameObject safeAreaRoot = canvas != null ? canvas.gameObject : transform.root.gameObject;
            if (safeAreaRoot.GetComponent<SafeAreaFitter>() == null)
            {
                safeAreaRoot.AddComponent<SafeAreaFitter>();
            }

            if (panelRoot != null && panelRoot.transform is RectTransform panelRect)
            {
                RectTransform parentRect = panelRect.parent as RectTransform;
                Vector2 available = parentRect != null && parentRect.rect.width > 0f && parentRect.rect.height > 0f
                    ? parentRect.rect.size
                    : new Vector2(Screen.safeArea.width, Screen.safeArea.height);
                panelRect.sizeDelta = CalculateResponsivePanelSize(available);
            }
        }

        /// <summary>Solo para QA: indica si el libro está abierto sin exponer el estado editable.</summary>
        public bool IsOpenForTests => _isOpen;

        /// <summary>
        /// Resuelve el libro incluso si su GameObject quedó inactivo antes de
        /// ejecutar Awake (por ejemplo, una instancia autoral deshabilitada en
        /// la escena). El teléfono debe poder ofrecer la entrada a Misiones
        /// aunque el singleton estático todavía no se haya registrado.
        /// </summary>
        public static StoryCampaignUI ResolveInstance()
        {
            if (Instance != null)
            {
                if (!Instance.gameObject.activeSelf) Instance.gameObject.SetActive(true);
                return Instance;
            }
            StoryCampaignUI candidate = FindAnyObjectByType<StoryCampaignUI>(FindObjectsInactive.Include);
            if (candidate == null) return null;
            if (!candidate.gameObject.activeSelf) candidate.gameObject.SetActive(true);
            Instance = candidate;
            return candidate;
        }

        public static Vector2 CalculateResponsivePanelSize(Vector2 availableSize)
        {
            const float margin = 24f;
            return new Vector2(
                Mathf.Max(1f, Mathf.Min(600f, availableSize.x - margin)),
                Mathf.Max(1f, Mathf.Min(800f, availableSize.y - margin)));
        }

        /// <summary>
        /// Abre el Libro de Historias.
        /// </summary>
        public void Open()
        {
            if (_isOpen) return;
            ApplySafeArea();

            _isOpen = true;
            _targetAlpha = 1f;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.blocksRaycasts = true;
                panelCanvasGroup.interactable = true;
            }

            EscapeRouter.Register(this, Close);
            // Asegurar que esté al frente
            if (panelRoot != null)
            {
                panelRoot.transform.SetAsLastSibling();
            }

            SwitchTab(Tab.Acts);
            RefreshCurrentTab();

            // El propio panel ya comunica el contexto. No usar FloatingTextManager aquí:
            // este componente vive bajo un Canvas y su posición no es una coordenada del mundo.
        }

        /// <summary>
        /// Cierra el Libro de Historias.
        /// </summary>
        public void Close()
        {
            if (!_isOpen) return;

            _isOpen = false;
            _targetAlpha = 0f;
            EscapeRouter.Unregister(this);

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }

            CloseDetailPanel();
        }

        /// <summary>
        /// Alterna apertura/cierre.
        /// </summary>
        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        private void SwitchTab(Tab tab)
        {
            _currentTab = tab;

            // Actualizar visual de pestañas
            if (tabBarContainer != null)
            {
                for (int i = 0; i < tabBarContainer.childCount; i++)
                {
                    var child = tabBarContainer.GetChild(i);
                    var btn = child.GetComponent<Button>();
                    var img = child.GetComponent<Image>();
                    var txt = child.GetComponentInChildren<Text>();

                    bool isActive = (Tab)i == tab;
                    if (img != null)
                    {
                        img.sprite = isActive ? tabActiveSprite : tabInactiveSprite;
                        img.color = isActive ? tabActiveColor : tabInactiveColor;
                    }
                    if (txt != null)
                    {
                        UIFontHelper.ApplyCozyStyle(txt, 16, isActive ? Color.white : new Color(0.9f, 0.9f, 0.9f), true);
                    }
                }
            }

            // Mostrar/ocultar contenedores
            if (actsContentContainer != null) actsContentContainer.gameObject.SetActive(tab == Tab.Acts);
            if (progressContentContainer != null) progressContentContainer.gameObject.SetActive(tab == Tab.Progress);
            if (specialsContentContainer != null) specialsContentContainer.gameObject.SetActive(tab == Tab.Specials);

            if (detailPanelRoot != null) detailPanelRoot.SetActive(false);
            _detailPanelOpen = false;

            RefreshCurrentTab();
        }

        private void RefreshCurrentTab()
        {
            switch (_currentTab)
            {
                case Tab.Acts:
                    RefreshActsTab();
                    break;
                case Tab.Progress:
                    RefreshProgressTab();
                    break;
                case Tab.Specials:
                    RefreshSpecialsTab();
                    break;
            }
        }

        private void RefreshActsTab()
        {
            if (actsContentContainer == null || storyListItemPrefab == null) return;

            // Limpiar items existentes
            foreach (var item in _activeStoryItems)
            {
                if (item != null) Destroy(item.gameObject);
            }
            _activeStoryItems.Clear();

            if (StoryEpisodeService.Instance == null) return;

            var defs = StoryEpisodeLoader.GetDefinitions();
            var progressTracker = StoryProgressTracker.Instance;

            // Agrupar por acto
            var acts = new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

            foreach (var act in acts)
            {
                var episodes = StoryEpisodeLoader.GetEpisodesByAct(act);
                if (episodes.Count == 0) continue;

                // Header del acto
                CreateActHeader(act, episodes);

                // Items de historias
                foreach (var episode in episodes)
                {
                    CreateStoryListItem(episode);
                }
            }

            // Forzar rebuild del layout
            LayoutRebuilder.ForceRebuildLayoutImmediate(actsContentContainer);

            // Scroll al inicio
            var scrollRect = actsContentContainer.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void CreateActHeader(string act, List<StoryEpisodeDefinition> episodes)
        {
            if (actsContentContainer == null) return;

            GameObject headerGO = new GameObject($"ActHeader_{act}");
            headerGO.transform.SetParent(actsContentContainer, false);

            RectTransform rt = headerGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 44);

            Image bg = headerGO.AddComponent<Image>();
            bg.color = new Color(0.196f, 0.106f, 0.051f, 0.95f); // ColorWoodDark

            // Layout horizontal para título + progreso
            HorizontalLayoutGroup hlg = headerGO.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 12;
            hlg.padding = new RectOffset(16, 16, 4, 4);

            // Título del acto
            var firstEp = episodes.FirstOrDefault();
            string actTitle = firstEp != null ? firstEp.act_title : $"Acto {act}";

            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(headerGO.transform, false);
            Text titleText = titleGO.AddComponent<Text>();
            titleText.text = $"ACTO {act}: {actTitle}";
            UIFontHelper.ApplyCozyStyle(titleText, 20, new Color(1f, 0.94f, 0.78f), true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.raycastTarget = false;

            var titleLayout = titleGO.AddComponent<LayoutElement>();
            titleLayout.flexibleWidth = 1;

            // Progreso del acto
            var progress = (StoryProgressTracker.Instance is var storyProgressTrackerRef && storyProgressTrackerRef != null ? storyProgressTrackerRef.GetActProgress(act) : 0f);
            GameObject progressGO = new GameObject("Progress");
            progressGO.transform.SetParent(headerGO.transform, false);
            Text progressText = progressGO.AddComponent<Text>();
            progressText.text = $"{progress:F0}%";
            UIFontHelper.ApplyCozyStyle(progressText, 18, progress >= 100f ? Color.green : new Color(0.95f, 0.6f, 0.15f), true);
            progressText.alignment = TextAnchor.MiddleRight;
            progressText.raycastTarget = false;

            var progressLayout = progressGO.AddComponent<LayoutElement>();
            progressLayout.minWidth = 60;
            progressLayout.preferredWidth = 80;
        }

        private void CreateStoryListItem(StoryEpisodeDefinition episode)
        {
            if (actsContentContainer == null || storyListItemPrefab == null) return;

            GameObject itemGO = Instantiate(storyListItemPrefab, actsContentContainer);
            var itemUI = itemGO.GetComponent<StoryListItemUI>();

            if (itemUI == null)
            {
                itemUI = itemGO.AddComponent<StoryListItemUI>();
            }

            itemUI.Initialize(episode, this);
            _activeStoryItems.Add(itemUI);
        }

        private void RefreshProgressTab()
        {
            if (progressContentContainer == null) return;

            // Limpiar contenido anterior
            foreach (var go in _activeNotebookPages)
            {
                if (go != null) Destroy(go);
            }
            _activeNotebookPages.Clear();

            foreach (var go in _activeIdentityDecor)
            {
                if (go != null) Destroy(go);
            }
            _activeIdentityDecor.Clear();

            // 1. Cuaderno - Páginas desbloqueadas
            CreateNotebookSection();

            // 2. Identidad del Restaurante
            CreateIdentitySection();

            // 3. Reseñas (placeholder - se puede expandir)
            CreateReviewsSection();

            LayoutRebuilder.ForceRebuildLayoutImmediate(progressContentContainer);
        }

        private void CreateNotebookSection()
        {
            if (progressContentContainer == null || progressNotebookContainer == null) return;

            var notebook = NotebookService.Instance;
            if (notebook == null) return;

            var unlockedPages = notebook.GetUnlockedPages();

            if (progressNotebookTitleText != null)
            {
                progressNotebookTitleText.text = $"📓 Cuaderno de Viaje ({unlockedPages.Count}/5 páginas)";
                UIFontHelper.ApplyCozyStyle(progressNotebookTitleText, 20, new Color(1f, 0.94f, 0.78f), true);
            }

            foreach (var page in unlockedPages)
            {
                GameObject pageGO = new GameObject($"NotebookPage_{page.pageId}");
                pageGO.transform.SetParent(progressNotebookContainer, false);

                RectTransform rt = pageGO.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0, 120);

                Image bg = pageGO.AddComponent<Image>();
                bg.color = UIDesignTheme.ColorParchment;
                bg.type = Image.Type.Sliced;

                VerticalLayoutGroup vlg = pageGO.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                vlg.spacing = 6;
                vlg.padding = new RectOffset(16, 16, 12, 12);

                // Título
                GameObject titleGO = new GameObject("Title");
                titleGO.transform.SetParent(pageGO.transform, false);
                Text titleText = titleGO.AddComponent<Text>();
                titleText.text = page.title;
                UIFontHelper.ApplyCozyStyle(titleText, 18, UIDesignTheme.ColorTextDark, true);
                titleText.alignment = TextAnchor.MiddleLeft;
                titleText.raycastTarget = false;

                // Contenido
                GameObject contentGO = new GameObject("Content");
                contentGO.transform.SetParent(pageGO.transform, false);
                Text contentText = contentGO.AddComponent<Text>();
                contentText.text = page.content;
                UIFontHelper.ApplyCozyStyle(contentText, 14, new Color(0.2f, 0.15f, 0.1f), false);
                contentText.alignment = TextAnchor.UpperLeft;
                contentText.supportRichText = true;
                contentText.horizontalOverflow = HorizontalWrapMode.Wrap;
                contentText.verticalOverflow = VerticalWrapMode.Overflow;
                contentText.raycastTarget = false;

                var contentLayout = contentGO.AddComponent<LayoutElement>();
                contentLayout.flexibleHeight = 1;

                _activeNotebookPages.Add(pageGO);
            }

            if (unlockedPages.Count == 0)
            {
                GameObject emptyGO = new GameObject("EmptyState");
                emptyGO.transform.SetParent(progressNotebookContainer, false);
                Text emptyText = emptyGO.AddComponent<Text>();
                emptyText.text = "Aún no has desbloqueado ninguna página.\nCompleta historias, misiones y alcanza maestría para llenar tu cuaderno.";
                UIFontHelper.ApplyCozyStyle(emptyText, 16, UIDesignTheme.ColorTextDark, false);
                emptyText.alignment = TextAnchor.MiddleCenter;
                emptyText.raycastTarget = false;
                var emptyLayout = emptyGO.AddComponent<LayoutElement>();
                emptyLayout.minHeight = 100;
                _activeNotebookPages.Add(emptyGO);
            }
        }

        private void CreateIdentitySection()
        {
            if (progressIdentityTitleText == null || progressIdentityStyleText == null ||
                progressIdentityTitleValueText == null || progressIdentityMetricsText == null ||
                progressIdentityDecorContainer == null) return;

            var identity = (RestaurantIdentityEvaluator.Instance is var restaurantIdentityEvaluatorRef && restaurantIdentityEvaluatorRef != null ? restaurantIdentityEvaluatorRef.GetIdentity() : null);
            if (identity == null) return;

            progressIdentityTitleText.text = "🏷️ Identidad de la Casona";
            UIFontHelper.ApplyCozyStyle(progressIdentityTitleText, 20, new Color(1f, 0.94f, 0.78f), true);

            progressIdentityStyleText.text = $"Estilo: {identity.dominantStyle}";
            UIFontHelper.ApplyCozyStyle(progressIdentityStyleText, 16, UIDesignTheme.ColorAccentWarm, true);

            progressIdentityTitleValueText.text = $"«{identity.title}»";
            UIFontHelper.ApplyCozyStyle(progressIdentityTitleValueText, 18, UIDesignTheme.ColorTextDark, true);

            // Métricas
            string metricsText = "";
            foreach (var kvp in identity.metrics)
            {
                string label = kvp.Key switch
                {
                    "traditionalRecipesRatio" => "Tradicionales",
                    "fastRecipesRatio" => "Rápidas",
                    "gardenRecipesRatio" => "De Huerta",
                    "regionalRecipesRatio" => "Regionales",
                    "avgServiceTimeMinutes" => "Tiempo Prom.",
                    "tableCompletionRate" => "Completación",
                    "regularCustomerRate" => "Habituales",
                    "totalDishesServed" => "Platos Totales",
                    "uniqueRecipesServed" => "Variedad",
                    _ => kvp.Key
                };

                string value = kvp.Key.Contains("Ratio") || kvp.Key.Contains("Rate")
                    ? $"{kvp.Value:P0}"
                    : kvp.Value.ToString("F1");

                metricsText += $"{label}: {value}  |  ";
            }
            metricsText = metricsText.TrimEnd(' ', '|');

            progressIdentityMetricsText.text = metricsText;
            UIFontHelper.ApplyCozyStyle(progressIdentityMetricsText, 14, new Color(0.3f, 0.25f, 0.2f), false);
            progressIdentityMetricsText.supportRichText = true;

            // Decoraciones desbloqueadas
            foreach (var decorId in identity.unlockedDecorIds)
            {
                GameObject decorGO = new GameObject($"Decor_{decorId}");
                decorGO.transform.SetParent(progressIdentityDecorContainer, false);

                RectTransform rt = decorGO.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(100, 40);

                Image bg = decorGO.AddComponent<Image>();
                bg.color = UIDesignTheme.ColorParchment;

                Text decorText = decorGO.AddComponent<Text>();
                decorText.text = decorId.Replace("decor_", "").Replace("_", " ").ToUpper();
                UIFontHelper.ApplyCozyStyle(decorText, 14, UIDesignTheme.ColorTextDark, false);
                decorText.alignment = TextAnchor.MiddleCenter;
                decorText.resizeTextForBestFit = true;
                decorText.resizeTextMinSize = 14;
                decorText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14);
                decorText.raycastTarget = false;

                var layout = decorGO.AddComponent<LayoutElement>();
                layout.minWidth = 100;
                layout.preferredWidth = 100;

                _activeIdentityDecor.Add(decorGO);
            }

            // Asegurar HorizontalLayoutGroup en contenedor de decoraciones
            var hlg = progressIdentityDecorContainer.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null)
            {
                hlg = progressIdentityDecorContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = false;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                hlg.spacing = 8;
                hlg.padding = new RectOffset(8, 8, 8, 8);
            }
        }

        private void CreateReviewsSection()
        {
            // Placeholder para reseñas - se puede expandir con sistema de reseñas real
        }

        private void RefreshSpecialsTab()
        {
            if (specialsContentContainer == null) return;

            // Limpiar items anteriores
            foreach (var go in _activeSpecialItems)
            {
                if (go != null) Destroy(go);
            }
            _activeSpecialItems.Clear();

            // Chef Specials
            if (specialsChefSpecialTitleText != null)
            {
                specialsChefSpecialTitleText.text = "⭐ Especiales del Chef";
                UIFontHelper.ApplyCozyStyle(specialsChefSpecialTitleText, 20, new Color(1f, 0.94f, 0.78f), true);
            }

            CreateSpecialItem("Especial del Chef: Receta Secreta del Abuelo", "Desbloquea al alcanzar maestría 5★ en 3 recetas tradicionales", "Especial", true);

            // Radio Local
            if (specialsRadioTitleText != null)
            {
                specialsRadioTitleText.text = "📻 Radio Local Elquina";
                UIFontHelper.ApplyCozyStyle(specialsRadioTitleText, 20, new Color(1f, 0.94f, 0.78f), true);
            }

            CreateSpecialItem("Radio: Voces del Valle", "Entrevistas a comerciantes y vecinos de Vicuña", "Radio", false);
            CreateSpecialItem("Radio: Cocina en Vivo", "Consejos de cocina y secretos de recetas", "Radio", false);

            LayoutRebuilder.ForceRebuildLayoutImmediate(specialsContentContainer);
        }

        private void CreateSpecialItem(string title, string description, string type, bool locked)
        {
            if (specialsContentContainer == null) return;

            GameObject itemGO = new GameObject($"Special_{type}_{title}");
            itemGO.transform.SetParent(specialsContentContainer, false);

            RectTransform rt = itemGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 90);

            Image bg = itemGO.AddComponent<Image>();
            bg.color = locked ? new Color(0.3f, 0.3f, 0.35f, 0.9f) : UIDesignTheme.ColorParchment;
            bg.type = Image.Type.Sliced;

            VerticalLayoutGroup vlg = itemGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(16, 16, 12, 12);

            // Título + tipo
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(itemGO.transform, false);
            Text titleText = titleGO.AddComponent<Text>();
            titleText.text = $"{title}  <color=#888>[{type}]</color>";
            UIFontHelper.ApplyCozyStyle(titleText, 16, locked ? Color.gray : UIDesignTheme.ColorTextDark, true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.supportRichText = true;
            titleText.raycastTarget = false;

            // Descripción
            GameObject descGO = new GameObject("Description");
            descGO.transform.SetParent(itemGO.transform, false);
            Text descText = descGO.AddComponent<Text>();
            descText.text = description;
            UIFontHelper.ApplyCozyStyle(descText, 14, locked ? new Color(0.6f, 0.6f, 0.6f) : new Color(0.3f, 0.25f, 0.2f), false);
            descText.alignment = TextAnchor.UpperLeft;
            descText.raycastTarget = false;

            var descLayout = descGO.AddComponent<LayoutElement>();
            descLayout.flexibleHeight = 1;

            if (!locked)
            {
                // Botón de acción
                GameObject btnGO = new GameObject("ActionButton");
                btnGO.transform.SetParent(itemGO.transform, false);
                Button btn = btnGO.AddComponent<Button>();
                Image btnImg = btnGO.AddComponent<Image>();
                btnImg.color = UIDesignTheme.ColorAccentWarm;
                btnImg.type = Image.Type.Sliced;
                UIFontHelper.SetupButton(btn);

                GameObject btnTextGO = new GameObject("Text");
                btnTextGO.transform.SetParent(btnGO.transform, false);
                Text btnText = btnTextGO.AddComponent<Text>();
                btnText.text = "Escuchar";
                UIFontHelper.ApplyCozyStyle(btnText, 14, Color.white, true);
                btnText.alignment = TextAnchor.MiddleCenter;
                btnText.raycastTarget = false;

                var btnLayout = btnGO.AddComponent<LayoutElement>();
                btnLayout.minHeight = 44;
                btnLayout.preferredWidth = 120;
                btnLayout.minWidth = 120;
            }

            _activeSpecialItems.Add(itemGO);
        }

        /// <summary>
        /// Callback cuando se hace click en una historia de la lista.
        /// </summary>
        public void OnStoryItemClicked(string storyId)
        {
            _selectedStoryId = storyId;
            OpenDetailPanel(storyId);
        }

        private void OpenDetailPanel(string storyId)
        {
            if (detailPanelRoot == null || detailPanelRect == null) return;

            var service = StoryEpisodeService.Instance;
            var tracker = StoryProgressTracker.Instance;
            if (service == null || tracker == null) return;

            if (!service.TryGetEpisode(storyId, out var def)) return;

            var state = tracker.GetStoryProgress(storyId);
            var episodeState = new StoryEpisodeState();
            service.GetState(storyId, out episodeState);

            detailPanelRoot.SetActive(true);
            _detailPanelOpen = true;
            detailPanelRect.SetAsLastSibling();

            // Título
            if (detailTitleText != null)
            {
                detailTitleText.text = def.title;
                UIFontHelper.ApplyCozyStyle(detailTitleText, 24, UIDesignTheme.ColorTextDark, true);
            }

            // Acto
            if (detailActText != null)
            {
                detailActText.text = $"Acto {def.act} • Capítulo {def.chapter_index}";
                UIFontHelper.ApplyCozyStyle(detailActText, 14, UIDesignTheme.ColorAccentWarm, true);
            }

            // Receta
            if (detailRecipeText != null && def.recipe != null)
            {
                var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(def.recipe.recipe_id) : null);
                string recipeName = recipeSO != null ? recipeSO.recipeName : def.recipe.recipe_name;
                detailRecipeText.text = $"🍽 {recipeName} (Nivel {def.recipe.unlock_level}+)";
                UIFontHelper.ApplyCozyStyle(detailRecipeText, 16, UIDesignTheme.ColorTextDark, false);
            }

            // Diálogo de introducción
            if (detailIntroDialogueText != null && def.narrative != null)
            {
                detailIntroDialogueText.text = $"«{def.narrative.dialogue_order}»";
                UIFontHelper.ApplyCozyStyle(detailIntroDialogueText, 15, new Color(0.2f, 0.15f, 0.1f), false);
                detailIntroDialogueText.supportRichText = true;
            }

            // Objetivo
            if (detailObjectiveText != null && def.gameplay != null)
            {
                string objectives = def.gameplay.goals != null && def.gameplay.goals.Count > 0
                    ? string.Join("\n• ", def.gameplay.goals)
                    : "Sin objetivos definidos";
                detailObjectiveText.text = $"Objetivos:\n• {objectives}";
                UIFontHelper.ApplyCozyStyle(detailObjectiveText, 14, UIDesignTheme.ColorTextDark, false);
            }

            // Progreso
            if (detailProgressText != null)
            {
                string statusText = episodeState.status switch
                {
                    EpisodeStatus.NotStarted => "🔒 Bloqueada",
                    EpisodeStatus.Active => "▶️ En curso",
                    EpisodeStatus.Completed => episodeState.rewardClaimed ? "✅ Completada" : "✨ Completada (recompensa pendiente)",
                    EpisodeStatus.Failed => "❌ Fallida",
                    _ => "Desconocido"
                };
                detailProgressText.text = $"Estado: {statusText}\nProgreso: {state:F0}%";
                UIFontHelper.ApplyCozyStyle(detailProgressText, 14, GetStatusColor(episodeState.status), true);
            }

            // Recompensa narrativa
            if (detailRewardText != null && def.gameplay != null)
            {
                string rewards = def.gameplay.reward_plan != null && def.gameplay.reward_plan.Count > 0
                    ? string.Join("\n• ", def.gameplay.reward_plan)
                    : "Recompensa narrativa (diálogo, flag, página de cuaderno)";
                detailRewardText.text = $"Recompensas:\n• {rewards}";
                UIFontHelper.ApplyCozyStyle(detailRewardText, 14, UIDesignTheme.ColorWarning, false);
            }

            // Condición de desbloqueo
            if (detailUnlockConditionText != null)
            {
                string unlockReason;
                bool unlocked = tracker.IsStoryUnlocked(storyId, out unlockReason);
                detailUnlockConditionText.text = unlocked
                    ? "✅ Historia disponible"
                    : $"🔒 {unlockReason}";
                UIFontHelper.ApplyCozyStyle(detailUnlockConditionText, 14, unlocked ? Color.green : Color.gray, false);
            }

            // Arte del plato
            if (detailDishArtImage != null && def.recipe != null)
            {
                var recipeSO = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(def.recipe.recipe_id) : null);
                Sprite sprite = ((recipeSO != null ? recipeSO.finishedDishSprite : null) is var spriteRef && spriteRef != null ? spriteRef : (recipeSO != null ? recipeSO.icon : null));
                if (sprite != null)
                {
                    detailDishArtImage.sprite = sprite;
                    detailDishArtImage.preserveAspect = true;
                    detailDishArtImage.enabled = true;
                }
                else
                {
                    detailDishArtImage.enabled = false;
                }
            }

            // Scroll al inicio
            if (detailScrollRect != null)
            {
                detailScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void CloseDetailPanel()
        {
            if (detailPanelRoot != null)
            {
                detailPanelRoot.SetActive(false);
            }
            _detailPanelOpen = false;
            _selectedStoryId = null;
        }

        private Color GetStatusColor(EpisodeStatus status)
        {
            switch (status)
            {
                case EpisodeStatus.NotStarted: return lockedColor;
                case EpisodeStatus.Active: return activeColor;
                case EpisodeStatus.Completed: return completedColor;
                case EpisodeStatus.Failed: return new Color(0.85f, 0.25f, 0.2f, 1f);
                default: return Color.white;
            }
        }

        // ==================== STORY LIST ITEM UI ====================

        /// <summary>
        /// Item individual de la lista de historias.
        /// </summary>
        public class StoryListItemUI : MonoBehaviour
        {
            [Header("UI Elements")]
            public Text storyTitleText;
            public Text storyActText;
            public Text storyRecipeText;
            public Text storyStatusText;
            public Text storyProgressText;
            public Image statusIndicator;
            public Image dishArtImage;
            public Button selectButton;

            private StoryEpisodeDefinition _episode;
            private StoryCampaignUI _parentUI;

            public void Initialize(StoryEpisodeDefinition episode, StoryCampaignUI parentUI)
            {
                _episode = episode;
                _parentUI = parentUI;

                if (selectButton != null)
                {
                    selectButton.onClick.RemoveAllListeners();
                    selectButton.onClick.AddListener(() => _parentUI.OnStoryItemClicked(_episode.story_id));
                    UIFontHelper.SetupButton(selectButton);
                }

                RefreshDisplay();
            }

            public void RefreshDisplay()
            {
                if (_episode == null || _parentUI == null) return;

                var tracker = StoryProgressTracker.Instance;
                var service = StoryEpisodeService.Instance;

                bool unlocked = tracker != null && tracker.IsStoryUnlocked(_episode.story_id, out string unlockReason);
                float progress = tracker != null ? tracker.GetStoryProgress(_episode.story_id) : 0f;

                EpisodeStatus status = EpisodeStatus.NotStarted;
                StoryEpisodeState epState = null;
                if (service != null && service.GetState(_episode.story_id, out epState))
                {
                    status = epState.status;
                }

                // Título
                if (storyTitleText != null)
                {
                    storyTitleText.text = _episode.title;
                    UIFontHelper.ApplyCozyStyle(storyTitleText, 18, unlocked ? UIDesignTheme.ColorTextDark : Color.gray, true);
                }

                // Acto
                if (storyActText != null)
                {
                    storyActText.text = $"Acto {_episode.act} • Cap. {_episode.chapter_index}";
                    UIFontHelper.ApplyCozyStyle(storyActText, 14, new Color(0.4f, 0.35f, 0.3f), false);
                }

                // Receta
                if (storyRecipeText != null && _episode.recipe != null)
                {
                    var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(_episode.recipe.recipe_id) : null);
                    string recipeName = recipeSO != null ? recipeSO.recipeName : _episode.recipe.recipe_name;
                    storyRecipeText.text = $"🍽 {recipeName}";
                    UIFontHelper.ApplyCozyStyle(storyRecipeText, 14, UIDesignTheme.ColorTextDark, false);
                }

                // Estado y progreso
                if (storyStatusText != null)
                {
                    string statusText = status switch
                    {
                        EpisodeStatus.NotStarted => unlocked ? "Disponible" : "Bloqueada",
                        EpisodeStatus.Active => "En curso",
                        EpisodeStatus.Completed => epState != null && epState.rewardClaimed ? "Completada" : "Completada ★",
                        EpisodeStatus.Failed => "Fallida",
                        _ => "Desconocido"
                    };
                    storyStatusText.text = statusText;
                    UIFontHelper.ApplyCozyStyle(storyStatusText, 14, _parentUI.GetStatusColor(status), true);
                }

                if (storyProgressText != null)
                {
                    storyProgressText.text = $"{progress:F0}%";
                    UIFontHelper.ApplyCozyStyle(storyProgressText, 14, _parentUI.GetStatusColor(status), true);
                }

                // Indicador de color
                if (statusIndicator != null)
                {
                    statusIndicator.color = _parentUI.GetStatusColor(status);
                }

                // Arte del plato
                if (dishArtImage != null && _episode.recipe != null)
                {
                    var recipeSO = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(_episode.recipe.recipe_id) : null);
                    Sprite sprite = ((recipeSO != null ? recipeSO.finishedDishSprite : null) is var spriteRef && spriteRef != null ? spriteRef : (recipeSO != null ? recipeSO.icon : null));
                    if (sprite != null)
                    {
                        dishArtImage.sprite = sprite;
                        dishArtImage.preserveAspect = true;
                        dishArtImage.enabled = true;
                    }
                    else
                    {
                        dishArtImage.enabled = false;
                    }
                }

                // Interactibilidad
                if (selectButton != null)
                {
                    selectButton.interactable = unlocked || status == EpisodeStatus.Active || status == EpisodeStatus.Completed;
                }
            }
        }
    }
}
