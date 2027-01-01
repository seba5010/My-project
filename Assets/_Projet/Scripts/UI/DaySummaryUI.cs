using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// VDC-L3-03: Panel inferior de resumen del día al cerrar el restaurante.
    /// Anclado abajo-centro (nunca modal central, R14), con fondos no bloqueantes
    /// (<c>raycastTarget = false</c>), botón de cierre al frente (<c>SetAsLastSibling</c>),
    /// cierre con X, toque exterior y ESC, y tipografía mínima de 14 pt vía <see cref="UIFontHelper"/>.
    /// Muestra ingresos, clientes atendidos, propinas, estrellas del restaurante,
    /// misiones avanzadas, milagros usados y el objetivo de mañana.
    /// </summary>
    public class DaySummaryUI : MonoBehaviour
    {
        public static DaySummaryUI Instance { get; private set; }

        public const int MinFontSize = 14;
        private const string FallbackTomorrowText = "Preparar un nuevo día de servicio";

        [Header("Layout")]
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button outsideCloseButton;

        [Header("Fields")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text incomeText;
        [SerializeField] private Text customersServedText;
        [SerializeField] private Text tipsText;
        [SerializeField] private Text musicTipsText;
        [SerializeField] private Text otherBonusesText;
        [SerializeField] private Text purchaseExpensesText;
        [SerializeField] private Text angryCustomersText;
        [SerializeField] private Text miraclesUsedText;
        [SerializeField] private Text servedOrdersText;
        [SerializeField] private Text averageWaitText;
        [SerializeField] private Text starsText;
        [SerializeField] private Text questsProgressedText;
        [SerializeField] private Text casinoText;
        [SerializeField] private Text tomorrowObjectiveText;
        [SerializeField] private Text comingUpText;

        private RectTransform bodyRect;
        private RestaurantOperatingManager boundOperatingManager;
        private RestaurantOperatingState lastObservedState = RestaurantOperatingState.Closed;
        private ShiftSummary latestShiftSummary;
        private bool subscribedToShiftSummary;
        private bool hasObservedState;
        private bool openedInCurrentService;
        private int lastShownDay = -1;
        private bool uiBuilt;
        private float operatingManagerRetry;

        public bool IsVisible => panelRect != null && panelRect.gameObject.activeInHierarchy;
        public RectTransform PanelRect => panelRect;
        public Button CloseButton => closeButton;
        public Button OutsideCloseButton => outsideCloseButton;
        public Text TitleText => titleText;
        public Text IncomeText => incomeText;
        public Text CustomersServedText => customersServedText;
        public Text TipsText => tipsText;
        public Text MusicTipsText => musicTipsText;
        public Text OtherBonusesText => otherBonusesText;
        public Text PurchaseExpensesText => purchaseExpensesText;
        public Text AngryCustomersText => angryCustomersText;
        public Text MiraclesUsedText => miraclesUsedText;
        public Text ServedOrdersText => servedOrdersText;
        public Text AverageWaitText => averageWaitText;
        public Text StarsText => starsText;
        public Text QuestsProgressedText => questsProgressedText;
        public Text TomorrowObjectiveText => tomorrowObjectiveText;
        public Text ComingUpText => comingUpText;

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
            SubscribeToShiftSummary();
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
                // Reintento cada 1 s: el escaneo de escena es caro y no debe repetirse
                // en cada frame mientras el manager no exista.
                operatingManagerRetry -= Time.unscaledDeltaTime;
                if (operatingManagerRetry <= 0f)
                {
                    operatingManagerRetry = 1f;
                    TryAutoBindOperatingManager();
                }
            }

            if (!IsVisible) return;

            if (EscapeRouter.TryConsume(EscapePriority.Dialog))
            {
                Hide();
            }
        }

        /// <summary>
        /// Procesa ESC sobre el resumen visible: primero libera el foco de un campo de texto;
        /// si no lo hay, cierra el panel. Público para poder probarlo en EditMode.
        /// </summary>
        public void HandleEscapePressed()
        {
            if (!UIInputFocusGuard.HandleEscapeForTextFocus())
            {
                EscapeRouter.ConsumeEscape();
                Hide();
            }
        }

        private void OnDisable()
        {
            EscapeRouter.Unregister(this);
            UnsubscribeFromShiftSummary();
            DetachOperatingManager();
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            UnsubscribeFromShiftSummary();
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
            SubscribeToShiftSummary();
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

            // Catcher transparente de pantalla completa para cerrar con un toque exterior.
            // Va como primer hermano (detrás del panel) y solo está activo mientras el resumen se ve.
            GameObject outsideGo = new GameObject("OutsideCloseCatcher", typeof(RectTransform), typeof(Image), typeof(Button));
            outsideGo.transform.SetParent(transform, false);
            RectTransform outsideRt = outsideGo.GetComponent<RectTransform>();
            outsideRt.anchorMin = Vector2.zero;
            outsideRt.anchorMax = Vector2.one;
            outsideRt.pivot = new Vector2(0.5f, 0.5f);
            outsideRt.offsetMin = Vector2.zero;
            outsideRt.offsetMax = Vector2.zero;

            Image outsideImg = outsideGo.GetComponent<Image>();
            outsideImg.color = new Color(0f, 0f, 0f, 0f);
            outsideImg.raycastTarget = true;

            outsideCloseButton = outsideGo.GetComponent<Button>();
            outsideCloseButton.transition = Selectable.Transition.None;
            outsideCloseButton.targetGraphic = outsideImg;
            outsideCloseButton.onClick.RemoveListener(Hide);
            outsideCloseButton.onClick.AddListener(Hide);
            outsideGo.transform.SetSiblingIndex(0);
            outsideGo.SetActive(false);

            // Contenedor raíz del panel inferior (anclado abajo-centro, R14: nunca centro absoluto)
            GameObject panelGo = new GameObject("DaySummaryPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(transform, false);
            panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.sizeDelta = new Vector2(720f, 330f);
            panelRect.anchoredPosition = new Vector2(0f, 20f);

            Image outerBorder = panelGo.GetComponent<Image>();
            outerBorder.color = UIDesignTheme.ColorWoodDark;
            // El fondo del panel sí recibe raycast: un clic sobre el panel no debe
            // atravesarlo hasta el catcher exterior y cerrarlo.
            outerBorder.raycastTarget = true;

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

            // Contenedor de métricas (2 columnas x 5 filas en landscape/desktop, 1 columna x 10 filas en móvil vertical)
            GameObject bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(parchmentRect, false);
            bodyRect = bodyGo.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(18f, 96f);
            bodyRect.offsetMax = new Vector2(-18f, -52f);

            incomeText = CreateStatText("IncomeText", bodyRect, 0, 0);
            customersServedText = CreateStatText("CustomersServedText", bodyRect, 1, 0);
            tipsText = CreateStatText("TipsText", bodyRect, 0, 1);
            musicTipsText = CreateStatText("MusicTipsText", bodyRect, 1, 1);
            otherBonusesText = CreateStatText("OtherBonusesText", bodyRect, 0, 2);
            purchaseExpensesText = CreateStatText("PurchaseExpensesText", bodyRect, 1, 2);
            angryCustomersText = CreateStatText("AngryCustomersText", bodyRect, 0, 3);
            miraclesUsedText = CreateStatText("MiraclesUsedText", bodyRect, 1, 3);
            servedOrdersText = CreateStatText("ServedOrdersText", bodyRect, 0, 4);
            averageWaitText = CreateStatText("AverageWaitText", bodyRect, 1, 4);
            questsProgressedText = CreateStatText("QuestsProgressedText", bodyRect, 0, 5);
            starsText = CreateStatText("StarsText", bodyRect, 1, 5);
            casinoText = CreateStatText("CasinoText", bodyRect, 0, 6);
            casinoText.gameObject.SetActive(false);

            // Separador sutil antes de la línea "Mañana:"
            GameObject dividerGo = new GameObject("TomorrowDivider", typeof(RectTransform), typeof(Image));
            dividerGo.transform.SetParent(parchmentRect, false);
            RectTransform dividerRect = dividerGo.GetComponent<RectTransform>();
            dividerRect.anchorMin = new Vector2(0f, 0f);
            dividerRect.anchorMax = new Vector2(1f, 0f);
            dividerRect.pivot = new Vector2(0.5f, 0f);
            dividerRect.sizeDelta = new Vector2(-36f, 2f);
            dividerRect.anchoredPosition = new Vector2(0f, 88f);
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
            tomorrowRt.sizeDelta = new Vector2(-36f, 34f);
            tomorrowRt.anchoredPosition = new Vector2(0f, 50f);
            tomorrowObjectiveText.horizontalOverflow = HorizontalWrapMode.Wrap;
            // R28.4: Overflow para que Texto Grande no corte la 2ª línea.
            tomorrowObjectiveText.verticalOverflow = VerticalWrapMode.Overflow;

            // Línea "Viene: ..." con lo que se aproxima de cuentas/cuotas
            comingUpText = CreateStyledText("ComingUpText", parchmentRect,
                string.Empty, 15, UIDesignTheme.ColorTextDark, TextAnchor.MiddleLeft);
            RectTransform comingRt = comingUpText.rectTransform;
            comingRt.anchorMin = new Vector2(0f, 0f);
            comingRt.anchorMax = new Vector2(1f, 0f);
            comingRt.pivot = new Vector2(0.5f, 0f);
            comingRt.sizeDelta = new Vector2(-36f, 40f);
            comingRt.anchoredPosition = new Vector2(0f, 8f);
            comingUpText.horizontalOverflow = HorizontalWrapMode.Wrap;
            comingUpText.verticalOverflow = VerticalWrapMode.Overflow;
            comingUpText.gameObject.SetActive(false);

            // Botón cerrar (hijo directo de panelRect y siempre último hermano con SetAsLastSibling)
            GameObject closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(panelRect, false);
            RectTransform closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.sizeDelta = new Vector2(48f, 48f);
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
            openedInCurrentService = lastObservedState == RestaurantOperatingState.Open;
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
            openedInCurrentService = false;
        }

        /// <summary>Muestra el panel inferior actualizado con los contadores actuales del día.</summary>
        public void Show()
        {
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
            {
                PhoneUIController.Instance.ForceClosePhone();
            }
            if (CookStationUI.Instance != null && CookStationUI.IsVisible)
            {
                CookStationUI.Instance.Close();
            }

            EnsureUI();
            RefreshContent();

            if (outsideCloseButton != null)
            {
                outsideCloseButton.gameObject.SetActive(true);
            }

            if (panelRect != null)
            {
                RectTransform parentRect = panelRect.parent as RectTransform;
                float availableWidth = parentRect != null && parentRect.rect.width > 0f ? parentRect.rect.width : 720f;
                float availableHeight = parentRect != null && parentRect.rect.height > 0f ? parentRect.rect.height : 720f;
                ApplyResponsiveLayout(availableWidth, availableHeight);
                panelRect.gameObject.SetActive(true);
            }

            EscapeRouter.Register(this, Hide);

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        private void ApplyResponsiveLayout(float availableWidth, float availableHeight)
        {
            if (panelRect == null) return;

            float panelWidth = Mathf.Max(280f, Mathf.Min(720f, availableWidth - 32f));
            bool singleColumn = panelWidth < 560f;
            bool narrowOrMobile = Application.isMobilePlatform || availableWidth < 1100f;
            bool shortLandscape = availableHeight > 0f && availableHeight < 540f;

            float bottomY = (narrowOrMobile && !shortLandscape) ? 116f : 16f;
            if (!narrowOrMobile) bottomY = 20f;

            float desiredHeight = singleColumn ? 530f : 380f;
            float maxHeight = availableHeight > 0f ? Mathf.Max(220f, availableHeight - bottomY - 16f) : desiredHeight;
            float panelHeight = Mathf.Min(desiredHeight, maxHeight);

            panelRect.anchoredPosition = new Vector2(0f, bottomY);
            panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);

            var statsList = new System.Collections.Generic.List<Text>
            {
                incomeText,
                customersServedText,
                tipsText,
                musicTipsText,
                otherBonusesText,
                purchaseExpensesText,
                angryCustomersText,
                miraclesUsedText,
                servedOrdersText,
                averageWaitText,
                questsProgressedText,
                starsText
            };
            if (casinoText != null && casinoText.gameObject.activeSelf)
                statsList.Add(casinoText);

            Text[] orderedStats = statsList.ToArray();

            int totalRows = singleColumn ? orderedStats.Length : (orderedStats.Length + 1) / 2;
            float rowHeight = 1f / Mathf.Max(1, totalRows);

            for (int i = 0; i < orderedStats.Length; i++)
            {
                Text stat = orderedStats[i];
                if (stat == null) continue;

                int col = singleColumn ? 0 : (i % 2);
                int row = singleColumn ? i : (i / 2);

                RectTransform rt = stat.rectTransform;
                float xMin = singleColumn ? 0f : (col == 0 ? 0f : 0.52f);
                float xMax = singleColumn ? 1f : (col == 0 ? 0.48f : 1f);
                float yMax = 1f - (row * rowHeight);
                float yMin = yMax - rowHeight;

                rt.anchorMin = new Vector2(xMin, yMin);
                rt.anchorMax = new Vector2(xMax, yMax);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        /// <summary>Oculta el panel de resumen del día y su catcher de toque exterior.</summary>
        public void Hide()
        {
            EscapeRouter.Unregister(this);

            if (panelRect != null)
            {
                panelRect.gameObject.SetActive(false);
            }

            if (outsideCloseButton != null)
            {
                outsideCloseButton.gameObject.SetActive(false);
            }
        }

        /// <summary>Actualiza los campos visibles desde <see cref="DayStatsTracker"/> y <see cref="QuestManager"/>.</summary>
        public void RefreshContent()
        {
            EnsureUI();

            int income = Mathf.Max(0, DayStatsTracker.Income);
            int customersServed = Mathf.Max(0, DayStatsTracker.CustomersServed);
            int tips = Mathf.Max(0, DayStatsTracker.Tips);
            int musicTips = EconomyManager.Instance != null
                ? (int)Mathf.Clamp(EconomyManager.Instance.TotalMusicTips, 0, int.MaxValue)
                : 0;
            int otherBonuses = EconomyManager.Instance != null
                ? (int)Mathf.Clamp(EconomyManager.Instance.TotalOtherBonuses, 0, int.MaxValue)
                : 0;
            int purchaseExpenses = Mathf.Max(0, DayStatsTracker.PurchaseExpenses);
            int angryCustomers = Mathf.Max(0, DayStatsTracker.AngryCustomers);
            int miraclesUsed = Mathf.Max(0, DayStatsTracker.MiraclesUsed);
            int questsProgressed = Mathf.Max(0, DayStatsTracker.QuestsProgressed);
            ShiftSummary shiftSummary = ResolveShiftSummary();
            int servedOrders = shiftSummary != null ? shiftSummary.servedOrders : 0;
            float averageWaitSeconds = shiftSummary != null ? shiftSummary.averageWaitSeconds : 0f;
            string nextObjective = ResolveTomorrowObjective();

            if (incomeText != null)
                incomeText.text = $"Ingresos: {ChileanCurrency.Format(income)}";

            if (customersServedText != null)
                customersServedText.text = $"Clientes atendidos: {customersServed}";

            if (tipsText != null)
                tipsText.text = $"Propinas: {ChileanCurrency.Format(tips)}";

            if (musicTipsText != null)
                musicTipsText.text = $"Propina musical: {ChileanCurrency.Format(musicTips)}";

            if (otherBonusesText != null)
                otherBonusesText.text = $"Bonos: {ChileanCurrency.Format(otherBonuses)}";

            if (purchaseExpensesText != null)
                purchaseExpensesText.text = $"Gastos de compras: {ChileanCurrency.Format(purchaseExpenses)}";

            if (angryCustomersText != null)
                angryCustomersText.text = $"Se fueron enojados: {angryCustomers}";

            if (miraclesUsedText != null)
                miraclesUsedText.text = $"Milagros usados: {miraclesUsed}";

            if (servedOrdersText != null)
                servedOrdersText.text = FormatServedOrders(servedOrders);

            if (averageWaitText != null)
                averageWaitText.text = FormatAverageWait(averageWaitSeconds);

            if (starsText != null)
                starsText.text = FormatStars(ReputationMilestones.ReadCurrentStars());

            if (questsProgressedText != null)
                questsProgressedText.text = $"Misiones avanzadas: {questsProgressed}";

            if (casinoText != null)
            {
                var casinoLim = VillaDelChef.Casino.CasinoLimites.Actual;
                casinoLim.SincronizarDia();
                bool huboCasino = casinoLim.HuboJuegoHoy;
                casinoText.gameObject.SetActive(huboCasino);
                if (huboCasino)
                    casinoText.text = $"Casino: {ChileanCurrency.FormatGain(casinoLim.NetoHoy)}";
            }

            if (tomorrowObjectiveText != null)
                tomorrowObjectiveText.text = $"Mañana: {nextObjective}";

            if (comingUpText != null)
            {
                string comingUp = FormatComingUp();
                bool showComingUp = !string.IsNullOrEmpty(comingUp);
                comingUpText.text = comingUp;
                comingUpText.gameObject.SetActive(showComingUp);
            }

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        /// <summary>
        /// Formatea el total de pedidos atendidos del turno para el resumen del día.
        /// </summary>
        public static string FormatServedOrders(int servedOrders)
        {
            return $"Pedidos atendidos: {Mathf.Max(0, servedOrders)}";
        }

        /// <summary>
        /// Formatea la espera promedio del turno en segundos o minutos/segundos sin desbordes.
        /// </summary>
        public static string FormatAverageWait(float averageWaitSeconds)
        {
            if (float.IsNaN(averageWaitSeconds) || float.IsInfinity(averageWaitSeconds) || averageWaitSeconds <= 0f)
            {
                return "Espera promedio: 0 s";
            }

            int totalSeconds = Mathf.RoundToInt(averageWaitSeconds);
            if (totalSeconds < 60)
            {
                return $"Espera promedio: {totalSeconds} s";
            }

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"Espera promedio: {minutes}m {seconds:00}s";
        }

        /// <summary>
        /// Formatea las estrellas del restaurante (reputación, 0 a 5) para el resumen del día.
        /// </summary>
        public static string FormatStars(float stars)
        {
            float clamped = Mathf.Clamp(stars, 0f, ReputationMilestones.MaxStars);
            return $"Estrellas: {clamped:0.#}/{ReputationMilestones.MaxStars}";
        }

        /// <summary>
        /// Formatea la línea de lo que viene (luz, agua y gas + cuotas CTM) si el tutorial terminó.
        /// </summary>
        public static string FormatComingUp()
        {
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null || !save.tutorialCompleted) return string.Empty;

            int estimado = Presupuesto.EstimadoProximaBoleta;
            int dias = CuentasDelMes.DiasParaProximaBoleta;
            int cuotas = Presupuesto.CuotasProximos7Dias;

            string parteBoleta = estimado > 0
                ? $"luz, agua y gas en {(dias == 1 ? "1 día" : $"{dias} días")} (aprox. {ChileanCurrency.Format(estimado)})"
                : string.Empty;
            string parteCuotas = cuotas > 0
                ? (PrestamoSucursal.Cantidad > 0
                    ? $"cuotas de préstamos por {ChileanCurrency.Format(cuotas)}"
                    : $"cuotas CTM por {ChileanCurrency.Format(cuotas)}")
                : string.Empty;

            if (!string.IsNullOrEmpty(parteBoleta) && !string.IsNullOrEmpty(parteCuotas))
                return $"Viene: {parteBoleta} y {parteCuotas}.";
            if (!string.IsNullOrEmpty(parteBoleta))
                return $"Viene: {parteBoleta}.";
            if (!string.IsNullOrEmpty(parteCuotas))
                return $"Viene: {parteCuotas}.";
            return string.Empty;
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

            if (nextState == RestaurantOperatingState.Closed && wasActiveService && openedInCurrentService)
            {
                openedInCurrentService = false;
                if (WorldClockManager.Instance != null)
                {
                    int currentDay = Mathf.Max(1, (int)WorldClockManager.Instance.DayOfPlaythrough);
                    if (lastShownDay == currentDay)
                    {
                        return;
                    }
                    lastShownDay = currentDay;
                }
                Show();
            }
            else if (nextState == RestaurantOperatingState.Open)
            {
                openedInCurrentService = true;
                latestShiftSummary = null;
                if (IsVisible)
                {
                    Hide();
                }
            }
        }

        private void SubscribeToShiftSummary()
        {
            if (subscribedToShiftSummary) return;
            ShiftSummaryService.OnSummaryReady += HandleShiftSummaryReady;
            subscribedToShiftSummary = true;
        }

        private void UnsubscribeFromShiftSummary()
        {
            if (!subscribedToShiftSummary) return;
            ShiftSummaryService.OnSummaryReady -= HandleShiftSummaryReady;
            subscribedToShiftSummary = false;
        }

        private void HandleShiftSummaryReady(ShiftSummary summary)
        {
            latestShiftSummary = summary;
            if (IsVisible)
            {
                RefreshContent();
            }
        }

        private ShiftSummary ResolveShiftSummary()
        {
            if (ShiftSummaryService.Instance != null)
            {
                ShiftSummary snapshot = ShiftSummaryService.Instance.GetCurrentSummarySnapshot();
                if (snapshot != null)
                {
                    return snapshot;
                }
            }
            return latestShiftSummary;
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
            float rowHeight = 1f / 6f;
            float yMax = 1f - (row * rowHeight);
            float yMin = yMax - rowHeight;

            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            // R28.4: con Texto Grande las métricas pueden superar la fila; no truncar.
            txt.verticalOverflow = VerticalWrapMode.Overflow;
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
