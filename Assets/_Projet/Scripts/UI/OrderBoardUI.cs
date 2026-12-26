using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Cooking;
using VillaDelChef.Workers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Save;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Pizarra de Comandas (OrderBoard) - Panel modal compacto HUD.
    /// ADR-ORDER-05: No pausa simulación, cierre inmediato (ESC/click fuera), no invade teléfono.
    /// Muestra lista de mesas con pedidos pendientes en tarjetas ordenadas por urgencia.
    /// Incluye panel de ayudantes con políticas y razones de bloqueo.
    /// </summary>
    public class OrderBoardUI : MonoBehaviour
    {
        public static OrderBoardUI Instance { get; private set; }

        [Header("UI References - Orders")]
        public GameObject panelRoot;
        public GameObject backdropRoot;             // Fondo semitransparente que no debe bloquear clics cuando está cerrado
        public RectTransform contentContainer;      // ScrollView Content
        public GameObject orderCardPrefab;          // Prefab OrderCard
        public Button closeButton;
        public Text titleText;
        public Text ordersCountText;
        public CanvasGroup panelCanvasGroup;
        public ScrollRect scrollRect;

        [Header("UI References - Workers")]
        public GameObject workersPanelRoot;         // Panel separado para ayudantes (opcional)
        public RectTransform workersContentContainer; // Contenedor de tarjetas de ayudante
        public GameObject workerCardPrefab;         // Prefab WorkerCard
        public Text workersCountText;
        public Toggle showWorkersToggle;            // Toggle para mostrar/ocultar panel ayudantes

        [Header("Visual Config - Orders")]
        public Color pendingColor = new Color(0.95f, 0.6f, 0.15f, 1f);    // Naranja - Pendiente
        public Color cookingColor = new Color(0.2f, 0.6f, 0.9f, 1f);      // Azul - Cocinando
        public Color readyColor = new Color(0.2f, 0.8f, 0.35f, 1f);       // Verde - Listo
        public Color deliveredColor = new Color(0.5f, 0.5f, 0.5f, 1f);    // Gris - Entregado
        public Color cancelledColor = new Color(0.85f, 0.25f, 0.2f, 1f);  // Rojo - Cancelado

        [Header("Visual Config - Workers")]
        public Color workerIdleColor = new Color(0.3f, 0.8f, 0.4f, 1f);    // Verde - Libre
        public Color workerBusyColor = new Color(0.2f, 0.6f, 0.9f, 1f);    // Azul - Ocupado
        public Color workerBlockedColor = new Color(0.9f, 0.3f, 0.2f, 1f); // Rojo - Bloqueado
        public Color workerWarningColor = new Color(0.95f, 0.6f, 0.15f, 1f); // Naranja - Advertencia

        [Header("Animation")]
        public float fadeInDuration = 0.15f;
        public float fadeOutDuration = 0.1f;

        // Estado
        private bool _isOpen = false;
        private float _targetAlpha = 0f;
        private readonly List<OrderCardUI> _activeCards = new List<OrderCardUI>();
        private readonly List<WorkerCardUI> _activeWorkerCards = new List<WorkerCardUI>();
        private bool _subscribed = false;
        private bool _workerSubscribed = false;
        private bool _showWorkersPanel = true;

        // Refresco de tarjetas acotado: 4 veces por segundo alcanza para que la
        // paciencia visible no se vea congelada sin reconstruir la UI cada frame.
        private const float CardRefreshInterval = 0.25f;
        private float _cardRefreshTimer;
        private int _lastWorkerCount = -1;
        private string _workerCountLabel;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                // No DontDestroyOnLoad - este UI vive en la escena de gameplay
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            ApplyClosedVisualState();

            SetupCloseButton();
        }

        private void Start()
        {
            // En la ruta programática, closeButton se asigna después de AddComponent,
            // por lo que Awake se ejecutó antes de que existiera la referencia.
            if (!_isOpen) ApplyClosedVisualState();
            SetupCloseButton();
            EnsureScrollMasks();
            SubscribeToService();
            ApplySafeArea();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (SaveManager.IsNonRestaurantGameplayScene(scene.name))
            {
                EscapeRouter.Unregister(this);
                _isOpen = false;
                _targetAlpha = 0f;
                ApplyClosedVisualState();
            }
        }

        private void ApplyClosedVisualState()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (backdropRoot != null) backdropRoot.SetActive(false);
            if (workersPanelRoot != null) workersPanelRoot.SetActive(false);
            if (panelCanvasGroup == null && panelRoot != null) panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
            if (panelCanvasGroup == null && panelRoot != null) panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }
            SetCanvasRaycasterEnabled(false);
        }

        private void SetCanvasRaycasterEnabled(bool enabled)
        {
            var raycaster = GetComponent<GraphicRaycaster>() ?? GetComponentInParent<GraphicRaycaster>(true);
            if (raycaster != null)
            {
                raycaster.enabled = enabled;
            }
        }

        private void OnDisable()
        {
            EscapeRouter.Unregister(this);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeFromService();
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
                    if (panelRoot != null) panelRoot.SetActive(false);
                    if (backdropRoot != null) backdropRoot.SetActive(false);
                    panelCanvasGroup.blocksRaycasts = false;
                    panelCanvasGroup.interactable = false;
                }
            }

            // Cerrar con ESC o botón B del gamepad
            if (_isOpen && EscapeRouter.TryConsume(EscapePriority.Panel, EscapeRouter.IsBackOrEscapePressedThisFrame()))
            {
                Close();
            }

            // Actualizar tarjetas de forma acotada (0.25 s) para los timers de paciencia
            if (_isOpen)
            {
                _cardRefreshTimer -= Time.unscaledDeltaTime;
                if (_cardRefreshTimer <= 0f)
                {
                    _cardRefreshTimer = CardRefreshInterval;
                    RefreshAllCards();
                    RefreshAllWorkerCards();
                }
            }
            else
            {
                _cardRefreshTimer = 0f;
            }
        }

        private void SubscribeToService()
        {
            if (_subscribed) return;
            
            if (OrderBoardService.Instance != null)
            {
                OrderBoardService.OnOrdersChanged += OnOrdersChanged;
                _subscribed = true;
            }
            else
            {
                // El servicio puede no estar listo aún, intentar en próximo frame
                StartCoroutine(DelayedSubscribe());
            }

            // Suscribir a eventos de trabajadores
            if (WorkerManager.Instance != null)
            {
                if (!_workerSubscribed)
                {
                    WorkerManager.OnWorkersChanged += OnWorkersChanged;
                    _workerSubscribed = true;
                }
            }
        }

        private System.Collections.IEnumerator DelayedSubscribe()
        {
            yield return null;
            SubscribeToService();
        }

        private void UnsubscribeFromService()
        {
            if (_subscribed)
            {
                OrderBoardService.OnOrdersChanged -= OnOrdersChanged;
                _subscribed = false;
            }
            if (_workerSubscribed)
            {
                WorkerManager.OnWorkersChanged -= OnWorkersChanged;
                _workerSubscribed = false;
            }
        }

        private void OnOrdersChanged()
        {
            if (_isOpen)
            {
                RebuildOrderList();
                RebuildWorkerList();
            }
        }

        private void OnWorkersChanged()
        {
            if (_isOpen)
            {
                RebuildWorkerList();
            }
        }

        public void SetupCloseButton()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
                closeButton.transform.SetAsLastSibling();
                UIFontHelper.SetupButton(closeButton);
                var btnText = closeButton.GetComponentInChildren<Text>();
                if (btnText != null) UIFontHelper.ApplyCozyStyle(btnText, 16, UIDesignTheme.ColorTextDark, true);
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

        private void EnsureScrollMasks()
        {
            EnsureScrollMask(scrollRect, contentContainer);
            if (workersContentContainer != null)
            {
                ScrollRect workersScroll = workersContentContainer.GetComponentInParent<ScrollRect>(true);
                EnsureScrollMask(workersScroll, workersContentContainer);
            }
        }

        private static void EnsureScrollMask(ScrollRect sr, RectTransform content)
        {
            RectTransform viewport = sr != null && sr.viewport != null
                ? sr.viewport
                : (content != null ? content.parent as RectTransform : null);
            if (viewport != null && viewport.GetComponent<RectMask2D>() == null && viewport.GetComponent<Mask>() == null)
            {
                viewport.gameObject.AddComponent<RectMask2D>();
            }
        }

        public static Vector2 CalculateResponsivePanelSize(Vector2 availableSize)
        {
            const float margin = 24f;
            return new Vector2(
                Mathf.Max(1f, Mathf.Min(520f, availableSize.x - margin)),
                Mathf.Max(1f, Mathf.Min(720f, availableSize.y - margin)));
        }

        /// <summary>
        /// Abre la pizarra de comandas.
        /// </summary>
        public void Open()
        {
            if (_isOpen) return;
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();

            _isOpen = true;
            _targetAlpha = 1f;
            _cardRefreshTimer = 0f;
            
            if (backdropRoot != null)
            {
                backdropRoot.SetActive(true);
                backdropRoot.transform.SetAsLastSibling();
            }
            ApplySafeArea();
            SetCanvasRaycasterEnabled(true);

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                if (panelCanvasGroup != null)
                {
                    panelCanvasGroup.alpha = 0f;
                    panelCanvasGroup.blocksRaycasts = true;
                    panelCanvasGroup.interactable = true;
                }
            }

            EscapeRouter.Register(this, Close);
            RebuildOrderList();
            RebuildWorkerList();
            
            // Mostrar/ocultar panel de ayudantes según toggle
            if (workersPanelRoot != null)
                workersPanelRoot.SetActive(_showWorkersPanel);
            if (showWorkersToggle != null)
                showWorkersToggle.isOn = _showWorkersPanel;

            // Asegurar que esté al frente
            if (panelRoot != null)
            {
                panelRoot.transform.SetAsLastSibling();
            }
            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
            EnsureScrollMasks();

            // Accesibilidad: anunciar apertura
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("Pizarra de Comandas", transform.position + Vector3.up, Color.white);
        }

        /// <summary>
        /// Cierra la pizarra de comandas.
        /// </summary>
        public void Close()
        {
            if (!_isOpen)
            {
                ApplyClosedVisualState();
                return;
            }
            
            _isOpen = false;
            _targetAlpha = 0f;
            EscapeRouter.Unregister(this);
            
            if (backdropRoot != null)
                backdropRoot.SetActive(false);

            if (panelRoot != null)
                panelRoot.SetActive(false);

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }

            SetCanvasRaycasterEnabled(false);

            // Ocultar panel de ayudantes también
            if (workersPanelRoot != null)
                workersPanelRoot.SetActive(false);
        }

        /// <summary>
        /// Alterna apertura/cierre.
        /// </summary>
        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        private void RebuildOrderList()
        {
            if (contentContainer == null || orderCardPrefab == null) return;

            // Limpiar tarjetas existentes inmediatamente para no dejar huérfanas en layout ni EditMode
            foreach (var card in _activeCards)
            {
                if (card != null)
                {
                    card.gameObject.SetActive(false);
                    card.transform.SetParent(null, false);
                    if (Application.isPlaying) Destroy(card.gameObject);
                    else DestroyImmediate(card.gameObject);
                }
            }
            _activeCards.Clear();

            // Obtener órdenes activas del servicio
            var orders = (OrderBoardService.Instance is var orderBoardServiceRef && orderBoardServiceRef != null ? orderBoardServiceRef.GetActiveOrders() : null);
            if (orders == null || orders.Count == 0)
            {
                if (ordersCountText != null) ordersCountText.text = "Sin comandas pendientes";
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentContainer);
                if (closeButton != null) closeButton.transform.SetAsLastSibling();
                return;
            }

            if (ordersCountText != null)
                ordersCountText.text = $"{orders.Count} comandas activas";

            // Crear tarjeta por cada orden
            foreach (var order in orders)
            {
                CreateOrderCard(order);
            }

            // Forzar rebuild del layout
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentContainer);
            
            // Scroll al inicio
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        private void CreateOrderCard(OrderBoardService.ActiveOrderInfo order)
        {
            GameObject cardGO = Instantiate(orderCardPrefab, contentContainer);
            if (!cardGO.activeSelf) cardGO.SetActive(true);
            var cardUI = cardGO.GetComponent<OrderCardUI>();
            
            if (cardUI == null)
            {
                cardUI = cardGO.AddComponent<OrderCardUI>();
            }

            cardUI.Initialize(order, this);
            _activeCards.Add(cardUI);
        }

        private void RefreshAllCards()
        {
            if (OrderBoardService.Instance != null)
            {
                var orders = OrderBoardService.Instance.GetActiveOrders();
                bool needsRebuild = orders.Count != _activeCards.Count;
                if (!needsRebuild)
                {
                    for (int i = 0; i < orders.Count; i++)
                    {
                        var card = _activeCards[i];
                        var info = card != null ? card.OrderInfo : null;
                        if (info == null || info.orderId != orders[i].orderId || info.state != orders[i].state || info.finishedDishSprite != orders[i].finishedDishSprite)
                        {
                            needsRebuild = true;
                            break;
                        }
                    }
                }
                if (needsRebuild)
                {
                    // Preservar posición de scroll: este rebuild lo dispara el refresco periódico (0.25s),
                    // no una acción explícita del usuario. RebuildOrderList() hace scroll al inicio.
                    float savedScrollPos = scrollRect != null ? scrollRect.verticalNormalizedPosition : 1f;
                    RebuildOrderList();
                    if (scrollRect != null)
                        scrollRect.verticalNormalizedPosition = savedScrollPos;
                    return;
                }
            }

            foreach (var card in _activeCards)
            {
                if (card != null)
                {
                    card.RefreshTimer();
                }
            }
        }

        /// <summary>
        /// Callback cuando se presiona "Ver mesa" en una tarjeta.
        /// Centra la cámara en la mesa sin teletransporte.
        /// </summary>
        public void OnViewTableClicked(Table table)
        {
            if (table == null) return;

            // Centrar cámara en la mesa suavemente
            if (CameraController2D.Instance != null)
            {
                Vector3 tableWorldPos = table.transform.position;
                CameraController2D.Instance.FocusOn(tableWorldPos);
            }

            // Feedback visual
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(table.name, table.transform.position + Vector3.up, Color.yellow);
            
            // Opcional: cerrar pizarra tras seleccionar mesa
            // Close();
        }

        /// <summary>
        /// Obtiene el color según el estado de la orden.
        /// </summary>
        public Color GetStateColor(OrderBoardService.OrderState state)
        {
            switch (state)
            {
                case OrderBoardService.OrderState.Pending: return pendingColor;
                case OrderBoardService.OrderState.Cooking: return cookingColor;
                case OrderBoardService.OrderState.Ready: return readyColor;
                case OrderBoardService.OrderState.Delivered: return deliveredColor;
                case OrderBoardService.OrderState.Cancelled: return cancelledColor;
                default: return Color.white;
            }
        }

        /// <summary>
        /// Obtiene el color según el estado del ayudante.
        /// </summary>
        public Color GetWorkerStateColor(WorkerState state, BlockReason blockReason)
        {
            if (blockReason != BlockReason.None && blockReason.IsCritical())
                return workerBlockedColor;
            if (blockReason != BlockReason.None && blockReason.IsTemporary())
                return workerWarningColor;
            
            switch (state)
            {
                case WorkerState.Idle: return workerIdleColor;
                case WorkerState.WaitingCounterSpace: return workerWarningColor;
                default: return workerBusyColor;
            }
        }

        /// <summary>
        /// Alterna la visibilidad del panel de ayudantes.
        /// </summary>
        public void ToggleWorkersPanel()
        {
            _showWorkersPanel = !_showWorkersPanel;
            if (workersPanelRoot != null)
                workersPanelRoot.SetActive(_showWorkersPanel && _isOpen);
            if (showWorkersToggle != null)
                showWorkersToggle.isOn = _showWorkersPanel;
        }

        /// <summary>
        /// Reconstruye la lista de ayudantes activos.
        /// </summary>
        private void RebuildWorkerList()
        {
            if (workersContentContainer == null || workerCardPrefab == null) return;

            // Limpiar tarjetas existentes inmediatamente
            foreach (var card in _activeWorkerCards)
            {
                if (card != null)
                {
                    card.gameObject.SetActive(false);
                    card.transform.SetParent(null, false);
                    if (Application.isPlaying) Destroy(card.gameObject);
                    else DestroyImmediate(card.gameObject);
                }
            }
            _activeWorkerCards.Clear();

            // Obtener ayudantes activos del WorkerManager
            var workers = (WorkerManager.Instance is var workerManagerRef && workerManagerRef != null ? workerManagerRef.activeWorkers : null);
            if (workers == null || workers.Count == 0)
            {
                UpdateWorkersEmptyState(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(workersContentContainer);
                if (closeButton != null) closeButton.transform.SetAsLastSibling();
                return;
            }

            UpdateWorkersEmptyState(false);

            // Crear tarjeta por cada ayudante
            foreach (var worker in workers)
            {
                if (worker != null)
                    CreateWorkerCard(worker);
            }

            // Forzar rebuild del layout
            LayoutRebuilder.ForceRebuildLayoutImmediate(workersContentContainer);
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void CreateWorkerCard(WorkerController worker)
        {
            GameObject cardGO = Instantiate(workerCardPrefab, workersContentContainer);
            var cardUI = cardGO.GetComponent<WorkerCardUI>();
            
            if (cardUI == null)
            {
                cardUI = cardGO.AddComponent<WorkerCardUI>();
            }

            cardUI.Initialize(worker, this);
            _activeWorkerCards.Add(cardUI);
        }

        private void RefreshAllWorkerCards()
        {
            foreach (var card in _activeWorkerCards)
            {
                if (card != null)
                {
                    card.RefreshDisplay();
                }
            }

            // Actualizar contador
            if (workersCountText != null)
            {
                int activeCount = _activeWorkerCards.Count;
                if (_lastWorkerCount != activeCount)
                {
                    _lastWorkerCount = activeCount;
                    _workerCountLabel = activeCount == 1 ? "1 ayudante activo" : $"{activeCount} ayudantes activos";
                }
                // El estado vacio tambien escribe en esta etiqueta.
                if (workersCountText.text != _workerCountLabel)
                    workersCountText.text = _workerCountLabel;
            }
        }

        private void UpdateWorkersEmptyState(bool isEmpty)
        {
            if (workersCountText != null)
            {
                workersCountText.text = isEmpty ? "Sin ayudantes contratados" : "";
            }
        }

        // Método llamado desde WorkerCardUI al cambiar política
        public void OnWorkerPolicyChanged(WorkerController worker, WorkerPolicySO newPolicy)
        {
            worker.ApplyPolicy(newPolicy);
            // Guardar en SaveData
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) != null && worker.workerData != null)
            {
                SaveManager.Instance.CurrentSave.workerPolicies[worker.workerData.workerID] = (newPolicy != null ? newPolicy.name : null) ?? "Equilibrado";
                SaveManager.Instance.MarkDirty();
            }
            RebuildWorkerList();
        }

        private WorkerPolicySO[] _cachedPolicies;

        // Método llamado para obtener políticas disponibles
        public WorkerPolicySO[] GetAvailablePolicies()
        {
            // Buscar todas las WorkerPolicySO en Resources
            if (_cachedPolicies == null || _cachedPolicies.Length == 0)
                _cachedPolicies = Resources.LoadAll<WorkerPolicySO>("Policies");
            return _cachedPolicies;
        }
    }

/// <summary>
/// Tarjeta individual de un ayudante en la Pizarra de Comandas.
/// Muestra: nombre, política actual, estado, razón de bloqueo, botón cambiar política.
/// </summary>
public class WorkerCardUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Text workerNameText;
    public Text workerStateText;
    public Text blockReasonText;
    public Image blockReasonIndicator;
    public Dropdown policyDropdown;
    public Button viewWorkerButton;
    public Image stateColorIndicator;

    [Header("Visual")]
    public Color textColorNormal = new Color(0.15f, 0.1f, 0.05f, 1f);
    public Color textColorWarning = new Color(0.85f, 0.3f, 0.15f, 1f);

    private WorkerController _worker;
    private OrderBoardUI _boardUI;
    private string _lastWorkerName;
    private string _lastPolicyName;
    private bool _hasLastState;
    private WorkerState _lastState;
    private bool _hasLastBlockReason;
    private BlockReason _lastBlockReason;
    private string _lastBlockContext;
    private WorkerPolicySO _lastPolicy;

    public void Initialize(WorkerController worker, OrderBoardUI boardUI)
    {
        _worker = worker;
        _boardUI = boardUI;

        SetupPolicyDropdown();
        SetupViewButton();
        RefreshDisplay();
    }

    private void SetupPolicyDropdown()
    {
        if (policyDropdown != null)
        {
            policyDropdown.onValueChanged.RemoveAllListeners();
            
            var policies = _boardUI.GetAvailablePolicies();
            policyDropdown.ClearOptions();
            
            var options = new List<Dropdown.OptionData>();
            int selectedIndex = 0;
            for (int i = 0; i < policies.Length; i++)
            {
                options.Add(new Dropdown.OptionData(policies[i].policyName));
                if (policies[i] == _worker.workerPolicy)
                    selectedIndex = i;
            }
            
            policyDropdown.AddOptions(options);
            policyDropdown.value = selectedIndex;
            policyDropdown.onValueChanged.AddListener(OnPolicyChanged);
            
            if (policyDropdown.captionText != null) UIFontHelper.ApplyCozyStyle(policyDropdown.captionText, 14, textColorNormal, false);
        }
    }

    private void OnPolicyChanged(int index)
    {
        var policies = _boardUI.GetAvailablePolicies();
        if (index >= 0 && index < policies.Length)
        {
            _boardUI.OnWorkerPolicyChanged(_worker, policies[index]);
        }
    }

    private void SetupViewButton()
    {
        if (viewWorkerButton != null)
        {
            viewWorkerButton.onClick.RemoveAllListeners();
            viewWorkerButton.onClick.AddListener(OnViewWorkerClicked);
            UIFontHelper.SetupButton(viewWorkerButton, 1.05f, 0.95f);
            
            var btnText = viewWorkerButton.GetComponentInChildren<Text>();
            if (btnText != null) 
            {
                btnText.alignment = TextAnchor.MiddleCenter;
                var rt = btnText.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                UIFontHelper.ApplyCozyStyle(btnText, 14, textColorNormal, true);
                btnText.text = "Ver ayudante";
            }
            
            var layoutElement = viewWorkerButton.GetComponent<LayoutElement>();
            if (layoutElement == null) layoutElement = viewWorkerButton.gameObject.AddComponent<LayoutElement>();
            layoutElement.minHeight = 36f;
            layoutElement.preferredHeight = 36f;
        }
    }

    private void OnViewWorkerClicked()
    {
        if (_worker != null && CameraController2D.Instance != null)
        {
            CameraController2D.Instance.FocusOn(_worker.transform.position);
            if (WorkerController.ShowHelperBubbles)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"{(_worker.workerData != null ? _worker.workerData.workerName : null) ?? "Ayudante"}", _worker.transform.position + Vector3.up, Color.cyan);
            }
        }
    }

    public void RefreshDisplay()
    {
        if (_worker == null) return;

        // Nombre del ayudante
        if (workerNameText != null)
        {
            string policyName = (_worker.workerPolicy != null ? _worker.workerPolicy.policyName : null) ?? "Equilibrado";
            string workerName = (_worker.workerData != null ? _worker.workerData.workerName : null) ?? "Ayudante";
            if (_lastWorkerName != workerName || _lastPolicyName != policyName)
            {
                _lastWorkerName = workerName;
                _lastPolicyName = policyName;
                workerNameText.alignment = TextAnchor.MiddleLeft;
                workerNameText.text = $"{workerName} [{policyName}]";
                UIFontHelper.ApplyCozyStyle(workerNameText, 15, textColorNormal, true);
            }
        }

        // Estado actual
        if (workerStateText != null)
        {
            if (!_hasLastState || _lastState != _worker.currentState)
            {
                _hasLastState = true;
                _lastState = _worker.currentState;
                workerStateText.alignment = TextAnchor.MiddleLeft;
                workerStateText.text = GetStateText(_worker.currentState);
                UIFontHelper.ApplyCozyStyle(workerStateText, 14, textColorNormal, false);
            }
        }

        // Razón de bloqueo
        if (blockReasonText != null)
        {
            BlockReason blockReason = _worker.currentBlockReason;
            string context = _worker.currentBlockContext;
            if (!_hasLastBlockReason || _lastBlockReason != blockReason || _lastBlockContext != context)
            {
                _hasLastBlockReason = true;
                _lastBlockReason = blockReason;
                _lastBlockContext = context;
                blockReasonText.alignment = TextAnchor.MiddleLeft;
                blockReasonText.text = _worker.GetBlockReasonText();

                Color reasonColor = blockReason == BlockReason.None ? textColorNormal : textColorWarning;
                UIFontHelper.ApplyCozyStyle(blockReasonText, 14, reasonColor, false);
            }
        }

        // Indicador de color por razón de bloqueo
        if (blockReasonIndicator != null)
        {
            blockReasonIndicator.color = _worker.GetBlockReasonColor();
        }

        // Indicador de color por estado
        if (stateColorIndicator != null && _boardUI != null)
        {
            stateColorIndicator.color = _boardUI.GetWorkerStateColor(_worker.currentState, _worker.currentBlockReason);
        }

        // Actualizar dropdown si cambió la política
        if (policyDropdown != null && _worker.workerPolicy != null && _lastPolicy != _worker.workerPolicy)
        {
            _lastPolicy = _worker.workerPolicy;
            var policies = _boardUI.GetAvailablePolicies();
            for (int i = 0; i < policies.Length; i++)
            {
                if (policies[i] == _worker.workerPolicy && policyDropdown.value != i)
                {
                    policyDropdown.SetValueWithoutNotify(i); // con aviso rehacía la lista mientras se recorre
                    break;
                }
            }
        }
    }

    private string GetStateText(WorkerState state)
    {
        switch (state)
        {
            case WorkerState.Idle: return "Esperando";
            case WorkerState.WalkingToCounter: return "Yendo al mostrador";
            case WorkerState.PickingDish: return "Recogiendo plato";
            case WorkerState.DeliveringToTable: return "Entregando a mesa";
            case WorkerState.SearchingDirtyTable: return "Buscando mesa sucia";
            case WorkerState.WalkingToDirtyTable: return "Yendo a mesa sucia";
            case WorkerState.Cleaning: return "Limpiando";
            case WorkerState.ReturningDish: return "Devolviendo plato";
            case WorkerState.WaitingCounterSpace: return "Esperando espacio";
            case WorkerState.ReturningToIdle: return "Volviendo a base";
            default: return "Desconocido";
        }
    }

    private void OnDestroy()
    {
        if (viewWorkerButton != null)
        {
            viewWorkerButton.onClick.RemoveListener(OnViewWorkerClicked);
        }
        if (policyDropdown != null)
        {
            policyDropdown.onValueChanged.RemoveListener(OnPolicyChanged);
        }
    }
}
}
