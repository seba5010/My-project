using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// VDC-L3-03: Panel inferior de resumen del día al cerrar el restaurante.
    /// Anclado abajo-centro (nunca modal central, R14), con fondos no bloqueantes
    /// (<c>raycastTarget = false</c>), botón de cierre al frente (<c>SetAsLastSibling</c>),
    /// cierre con ESC y tipografía mínima de 14 pt vía <see cref="UIFontHelper"/>.
    /// </summary>
    public class DaySummaryUI : MonoBehaviour
    {
        public static DaySummaryUI Instance { get; private set; }

        public const int MinFontSize = 14;
        private const string FallbackTomorrowText = "Preparar un nuevo día de servicio";

        [Header("Layout")]
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private Button closeButton;

        [Header("Fields")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text incomeText;
        [SerializeField] private Text customersServedText;
        [SerializeField] private Text tipsText;
        [SerializeField] private Text miraclesUsedText;
        [SerializeField] private Text questsProgressedText;
        [SerializeField] private Text tomorrowObjectiveText;

        private RestaurantOperatingManager boundOperatingManager;
        private RestaurantOperatingState lastObservedState = RestaurantOperatingState.Closed;
        private bool hasObservedState;
        private bool uiBuilt;

        public bool IsVisible => panelRect != null && panelRect.gameObject.activeSelf;
        public RectTransform PanelRect => panelRect;
        public Button CloseButton => closeButton;
        public Text TitleText => titleText;
        public Text IncomeText => incomeText;
        public Text CustomersServedText => customersServedText;
        public Text TipsText => tipsText;
        public Text MiraclesUsedText => miraclesUsedText;
        public Text QuestsProgressedText => questsProgressedText;
        public Text TomorrowObjectiveText => tomorrowObjectiveText;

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

            EnsureUI();
        }

        private void OnEnable()
        {
            EnsureUI();
            TryAutoBindOperatingManager();
        }

        private void Start()
        {
            EnsureUI();
            TryAutoBindOperatingManager();
        }

        private void Update()
        {
            if (boundOperatingManager == null)
            {
                TryAutoBindOperatingManager();
            }

            if (!IsVisible) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!UIInputFocusGuard.HandleEscapeForTextFocus())
                {
                    Hide();
                }
            }
        }

        private void OnDisable()
        {
            DetachOperatingManager();
        }

        private void OnDestroy()
        {
            DetachOperatingManager();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Construye la jerarquía uGUI del panel inferior si aún no existe.
        /// Idempotente y segura para EditMode y PlayMode.
        /// </summary>
        public void EnsureUI()
        {
            if (uiBuilt && panelRect != null && closeButton != null) return;

            Canvas targetCanvas = GetComponentInParent<Canvas>();
            if (targetCanvas == null || UICanvasHelper.IsWorldSpace(targetCanvas))
            {
                targetCanvas = UICanvasHelper.GetModalOverlayCanvas();
                if (targetCanvas != null && transform.parent != targetCanvas.transform)
                {
                    transform.SetParent(targetCanvas.transform, false);
                }
            }

            RectTransform selfRect = transform as RectTransform;
            if (selfRect == null)
            {
                selfRect = gameObject.AddComponent<RectTransform>();
            }
            selfRect.anchorMin = Vector2.zero;
            selfRect.anchorMax = Vector2.one;
            selfRect.pivot = new Vector2(0.5f, 0.5f);
            selfRect.offsetMin = Vector2.zero;
            selfRect.offsetMax = Vector2.zero;

            // Contenedor raíz del panel inferior (anclado abajo-centro, R14: nunca centro absoluto)
            GameObject panelGo = new GameObject("DaySummaryPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(transform, false);
            panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.sizeDelta = new Vector2(720f, 250f);
            panelRect.anchoredPosition = new Vector2(0f, 20f);

            Image outerBorder = panelGo.GetComponent<Image>();
            outerBorder.color = UIDesignTheme.ColorWoodDark;
            outerBorder.raycastTarget = false;

            // Marco madera interior
            GameObject frameGo = CreateBox("Frame", panelRect, UIDesignTheme.ColorWoodBase,
                new Vector2(6f, 6f), new Vector2(-6f, -6f));

            // Pergamino interior
            GameObject parchmentGo = CreateBox("Parchment", frameGo.GetComponent<RectTransform>(),
                UIDesignTheme.ColorParchment, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            RectTransform parchmentRect = parchmentGo.GetComponent<RectTransform>();

            // Franja de cabecera
            GameObject headerGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(parchmentRect, false);
            RectTransform headerRect = headerGo.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.sizeDelta = new Vector2(0f, 44f);
            headerRect.anchoredPosition = Vector2.zero;
            Image headerImg = headerGo.GetComponent<Image>();
            headerImg.color = UIDesignTheme.ColorWoodBase;
            headerImg.raycastTarget = false;

            // Título
            titleText = CreateStyledText("TitleText", headerRect, "Resumen del Día", 20,
                UIDesignTheme.ColorTextLight, TextAnchor.MiddleLeft);
            RectTransform titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(18f, 0f);
            titleRt.offsetMax = new Vector2(-64f, 0f);

            // Contenedor de métricas (2 columnas x 3 filas compactas)
            GameObject bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(parchmentRect, false);
            RectTransform bodyRect = bodyGo.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(18f, 54f);
            bodyRect.offsetMax = new Vector2(-18f, -52f);

            incomeText = CreateStatText("IncomeText", bodyRect, 0, 0);
            customersServedText = CreateStatText("CustomersServedText", bodyRect, 1, 0);
            tipsText = CreateStatText("TipsText", bodyRect, 0, 1);
            miraclesUsedText = CreateStatText("MiraclesUsedText", bodyRect, 1, 1);
            questsProgressedText = CreateStatText("QuestsProgressedText", bodyRect, 0, 2, spanFullWidth: true);

            // Separador sutil antes de la línea "Mañana:"
            GameObject dividerGo = new GameObject("TomorrowDivider", typeof(RectTransform), typeof(Image));
            dividerGo.transform.SetParent(parchmentRect, false);
            RectTransform dividerRect = dividerGo.GetComponent<RectTransform>();
            dividerRect.anchorMin = new Vector2(0f, 0f);
            dividerRect.anchorMax = new Vector2(1f, 0f);
            dividerRect.pivot = new Vector2(0.5f, 0f);
            dividerRect.sizeDelta = new Vector2(-36f, 2f);
            dividerRect.anchoredPosition = new Vector2(0f, 46f);
            Image dividerImg = dividerGo.GetComponent<Image>();
            dividerImg.color = UIDesignTheme.ColorParchmentDark;
            dividerImg.raycastTarget = false;

            // Línea "Mañana: <próximo objetivo>"
            tomorrowObjectiveText = CreateStyledText("TomorrowObjectiveText", parchmentRect,
                $"Mañana: {FallbackTomorrowText}", 15, UIDesignTheme.ColorWoodDark, TextAnchor.MiddleLeft);
            RectTransform tomorrowRt = tomorrowObjectiveText.rectTransform;
            tomorrowRt.anchorMin = new Vector2(0f, 0f);
            tomorrowRt.anchorMax = new Vector2(1f, 0f);
            tomorrowRt.pivot = new Vector2(0.5f, 0f);
            tomorrowRt.sizeDelta = new Vector2(-36f, 36f);
            tomorrowRt.anchoredPosition = new Vector2(0f, 8f);
            tomorrowObjectiveText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tomorrowObjectiveText.verticalOverflow = VerticalWrapMode.Truncate;

            // Botón cerrar (hijo directo de panelRect y siempre último hermano con SetAsLastSibling)
            GameObject closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(panelRect, false);
            RectTransform closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.sizeDelta = new Vector2(44f, 44f);
            closeRt.anchoredPosition = new Vector2(-10f, -10f);

            Image closeBg = closeGo.GetComponent<Image>();
            closeBg.color = UIDesignTheme.ColorDanger;
            closeBg.raycastTarget = true;

            Text closeLabel = CreateStyledText("Label", closeRt, "X", 18, UIDesignTheme.ColorTextLight, TextAnchor.MiddleCenter);
            RectTransform closeLabelRt = closeLabel.rectTransform;
            closeLabelRt.anchorMin = Vector2.zero;
            closeLabelRt.anchorMax = Vector2.one;
            closeLabelRt.offsetMin = Vector2.zero;
            closeLabelRt.offsetMax = Vector2.zero;

            closeButton = closeGo.GetComponent<Button>();
            closeButton.targetGraphic = closeBg;
            UIFontHelper.SetupButton(closeButton, 1.06f, 0.94f, playSound: true);
            closeButton.onClick.RemoveListener(Hide);
            closeButton.onClick.AddListener(Hide);
            closeButton.transform.SetAsLastSibling();

            // Oculto por defecto (Regla 4.6.1: sin bloqueadores activos por defecto)
            panelRect.gameObject.SetActive(false);
            uiBuilt = true;
        }

        /// <summary>
        /// Vincula el <see cref="RestaurantOperatingManager"/> para mostrar el resumen al cerrar.
        /// Idempotente; útil también para pruebas EditMode donde <c>Awake</c> no corre.
        /// </summary>
        public void AttachOperatingManager(RestaurantOperatingManager manager)
        {
            if (manager == null || manager == boundOperatingManager) return;

            DetachOperatingManager();
            boundOperatingManager = manager;
            lastObservedState = boundOperatingManager.State;
            hasObservedState = true;
            boundOperatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
        }

        /// <summary>Desuscribe el manager actual si existe.</summary>
        public void DetachOperatingManager()
        {
            if (boundOperatingManager != null)
            {
                boundOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
                boundOperatingManager = null;
            }
            hasObservedState = false;
        }

        /// <summary>Muestra el panel inferior actualizado con los contadores actuales del día.</summary>
        public void Show()
        {
            EnsureUI();
            RefreshContent();

            if (panelRect != null)
            {
                panelRect.gameObject.SetActive(true);
            }

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        /// <summary>Oculta el panel de resumen del día.</summary>
        public void Hide()
        {
            if (panelRect != null)
            {
                panelRect.gameObject.SetActive(false);
            }
        }

        /// <summary>Actualiza los 6 campos visibles desde <see cref="DayStatsTracker"/> y <see cref="QuestManager"/>.</summary>
        public void RefreshContent()
        {
            EnsureUI();

            int income = DayStatsTracker.Income;
            int customersServed = DayStatsTracker.CustomersServed;
            int tips = DayStatsTracker.Tips;
            int miraclesUsed = DayStatsTracker.MiraclesUsed;
            int questsProgressed = DayStatsTracker.QuestsProgressed;
            string nextObjective = ResolveTomorrowObjective();

            if (incomeText != null)
                incomeText.text = $"Ingresos: ${income}";

            if (customersServedText != null)
                customersServedText.text = $"Clientes atendidos: {customersServed}";

            if (tipsText != null)
                tipsText.text = $"Propinas: ${tips}";

            if (miraclesUsedText != null)
                miraclesUsedText.text = $"Milagros usados: {miraclesUsed}";

            if (questsProgressedText != null)
                questsProgressedText.text = $"Misiones avanzadas: {questsProgressed}";

            if (tomorrowObjectiveText != null)
                tomorrowObjectiveText.text = $"Mañana: {nextObjective}";

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        /// <summary>Resuelve el texto del próximo objetivo desde <see cref="QuestManager"/>.</summary>
        public static string ResolveTomorrowObjective()
        {
            QuestManager qm = QuestManager.Instance;
            if (qm == null)
            {
                qm = FindAnyObjectByType<QuestManager>();
            }

            QuestSO next = qm != null ? qm.GetNextObjective() : null;
            if (next != null)
            {
                if (!string.IsNullOrWhiteSpace(next.title)) return next.title.Trim();
                if (!string.IsNullOrWhiteSpace(next.description)) return next.description.Trim();
                if (!string.IsNullOrWhiteSpace(next.questID)) return next.questID.Trim();
            }

            return FallbackTomorrowText;
        }

        private void TryAutoBindOperatingManager()
        {
            RestaurantOperatingManager mgr = RestaurantOperatingManager.Instance;
            if (mgr == null)
            {
                mgr = FindAnyObjectByType<RestaurantOperatingManager>(FindObjectsInactive.Include);
            }
            if (mgr != null)
            {
                AttachOperatingManager(mgr);
            }
        }

        private void HandleOperatingPhaseChanged(RestaurantOperatingState nextState)
        {
            bool wasActiveService = hasObservedState &&
                (lastObservedState == RestaurantOperatingState.Open ||
                 lastObservedState == RestaurantOperatingState.Closing);

            lastObservedState = nextState;
            hasObservedState = true;

            if (nextState == RestaurantOperatingState.Closed && wasActiveService)
            {
                Show();
            }
            else if (nextState == RestaurantOperatingState.Open && IsVisible)
            {
                Hide();
            }
        }

        private static GameObject CreateBox(string name, RectTransform parent, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static Text CreateStatText(string name, RectTransform parent, int column, int row, bool spanFullWidth = false)
        {
            Text txt = CreateStyledText(name, parent, string.Empty, 16, UIDesignTheme.ColorTextDark, TextAnchor.MiddleLeft);
            RectTransform rt = txt.rectTransform;

            float xMin = spanFullWidth ? 0f : (column == 0 ? 0f : 0.52f);
            float xMax = spanFullWidth ? 1f : (column == 0 ? 0.48f : 1f);
            float rowHeight = 1f / 3f;
            float yMax = 1f - (row * rowHeight);
            float yMin = yMax - rowHeight;

            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return txt;
        }

        private static Text CreateStyledText(string name, RectTransform parent, string content, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.text = content;
            txt.alignment = alignment;
            int clampedSize = Mathf.Max(MinFontSize, fontSize);
            UIFontHelper.ApplyCozyStyle(txt, clampedSize, color, addShadow: true);
            txt.raycastTarget = false;
            return txt;
        }
    }
}
