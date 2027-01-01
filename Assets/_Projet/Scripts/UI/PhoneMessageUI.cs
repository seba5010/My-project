using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Narrative;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de Mensajes en el Teléfono de la Villa (pestaña "Mensajes").
    /// Muestra lista de mensajes ficticios offline, permite leer completo,
    /// marcar como leído, eliminar y aceptar encargos vinculados a misiones.
    /// Responsive 16:9/20:9, compatible con SafeAreaFitter.
    /// </summary>
    public class PhoneMessageUI : MonoBehaviour
    {
        public static PhoneMessageUI Instance { get; private set; }

        [Header("Referencias UI (auto-generadas si null)")]
        [SerializeField] private RectTransform messageListContainer;
        [SerializeField] private ScrollRect messageListScroll;
        [SerializeField] private RectTransform detailPanel;
        [SerializeField] private Text detailSenderText;
        [SerializeField] private Text detailDayText;
        [SerializeField] private Text detailFullText;
        [SerializeField] private Button markReadButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button acceptQuestButton;
        [SerializeField] private RectTransform emptyStatePanel;
        [SerializeField] private Text emptyStateText;

        private VillageMessageService _messageService;
        private List<VillageMessage> _currentMessages = new List<VillageMessage>();
        private VillageMessage? _selectedMessage = null;
        private Canvas _canvas;
        private CanvasScaler _canvasScaler;

        // Paleta de colores canónica (consistente con PhoneUIController)
        private static readonly Color PhoneBezelColor = new Color(0.10f, 0.12f, 0.15f, 1f);
        private static readonly Color ScreenCreamColor = new Color(0.98f, 0.965f, 0.94f, 1f);
        private static readonly Color CardBgLight = new Color(1f, 1f, 1f, 0.98f);
        private static readonly Color EmeraldGreen = new Color(0.08f, 0.43f, 0.24f, 1f);
        private static readonly Color EmeraldGreenHover = new Color(0.11f, 0.51f, 0.29f, 1f);
        private static readonly Color SageLight = new Color(0.86f, 0.96f, 0.88f, 1f);
        private static readonly Color SelectedCardBg = new Color(0.72f, 0.89f, 0.76f, 1f);
        private static readonly Color WarmAmber = new Color(0.92f, 0.62f, 0.18f, 1f);
        private static readonly Color GoldenTitle = new Color(0.48f, 0.28f, 0.09f, 1f);
        private static readonly Color DarkText = new Color(0.16f, 0.14f, 0.13f, 1f);
        private static readonly Color MutedText = new Color(0.34f, 0.32f, 0.29f, 1f);
        // R28: texto cálido oscuro y legible (>= 14 pt) sobre el panel crema.
        private static readonly Color EmptyStateTextColor = new Color(0.20f, 0.12f, 0.08f, 1f);
        private const string EmptyStateTitle = "Aún no tienes mensajes";
        private const string EmptyStateHint = "Tus clientes y amigos te escribirán aquí";
        private static readonly Color UnreadAccent = new Color(0.08f, 0.43f, 0.24f, 1f);
        private static readonly Color ReadAccent = new Color(0.50f, 0.48f, 0.45f, 1f);
        private static readonly Color DeleteRed = new Color(0.85f, 0.25f, 0.25f, 1f);

        private Font _uiFont;
        private Font _titleFont;
        private Sprite _cardSprite;
        private Sprite _pillActiveSprite;
        private Sprite _pillInactiveSprite;
        private Text _unreadBadgeText;
        private GameObject _unreadBadgeRoot;
        private RectTransform _listPanel;
        private Button _backToListButton;
        private Image _detailRoleIconImg;
        private bool _compactDetail;
        private bool _lastCompact;
        private bool _initialized;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                // No DontDestroyOnLoad: este componente vive en el PhoneCanvas que ya es persistente
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDisable()
        {
            // El telefono destruye el contenido con Destroy() diferido al cambiar
            // de pestana. Liberar la referencia aqui evita que la nueva instancia
            // se autodestruya por creer que aun existe otra.
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            EnsureInitialized();
            RefreshMessageList();
        }

        public bool EnsureInitialized()
        {
            if (_initialized && messageListContainer != null && detailPanel != null) return true;

            ResolverServicioMensajes();
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null) _canvasScaler = _canvas.GetComponent<CanvasScaler>();
            LoadResources();
            BuildUIIfNeeded();
            BindUnreadBadgeIfNeeded();
            BindPanelsIfNeeded();
            _lastCompact = IsCompactLayout();
            ApplyResponsiveVisibility();

            _initialized = messageListContainer != null && detailPanel != null && emptyStatePanel != null;
            return _initialized;
        }

        private void ResolverServicioMensajes()
        {
            if (_messageService != null) return;
            _messageService = VillageMessageService.Instance;
            if (_messageService == null)
                _messageService = FindAnyObjectByType<VillageMessageService>(FindObjectsInactive.Include);
        }

        private void BindUnreadBadgeIfNeeded()
        {
            if (_unreadBadgeText != null) return;
            foreach (Text text in GetComponentsInChildren<Text>(true))
            {
                if (text.name != "UnreadBadge") continue;
                _unreadBadgeText = text;
                _unreadBadgeRoot = text.gameObject;
                return;
            }
        }

        private void BindPanelsIfNeeded()
        {
            if (_listPanel == null)
            {
                Transform list = transform.Find("MessageSplitView/MessageListPanel");
                if (list != null) _listPanel = list as RectTransform;
            }
            if (detailPanel == null)
            {
                Transform detail = transform.Find("MessageSplitView/MessageDetailPanel");
                if (detail != null) detailPanel = detail as RectTransform;
            }
            if (_backToListButton == null && detailPanel != null)
            {
                Transform back = detailPanel.Find("BackToListButton");
                if (back != null) _backToListButton = back.GetComponent<Button>();
            }
        }

        private bool IsCompactLayout()
        {
            RectTransform root = transform as RectTransform;
            float width = root != null ? root.rect.width : 0f;
            float height = root != null ? root.rect.height : 0f;
            if (width <= 1f || height <= 1f)
            {
                width = Screen.width;
                height = Screen.height;
            }
            // 16:9 y 20:9 apaisados no tienen altura para lista + detalle.
            return width <= 0f || height <= width * 0.7f;
        }

        private void ApplyResponsiveVisibility()
        {
            if (!_initialized && (messageListContainer == null || detailPanel == null)) return;

            bool compact = IsCompactLayout();
            if (emptyStatePanel != null && emptyStatePanel.gameObject.activeSelf)
            {
                if (_listPanel != null) _listPanel.gameObject.SetActive(true);
                if (detailPanel != null) detailPanel.gameObject.SetActive(false);
                if (_backToListButton != null) _backToListButton.gameObject.SetActive(false);
                return;
            }

            if (_backToListButton != null)
                _backToListButton.gameObject.SetActive(compact && _compactDetail);
            if (_listPanel != null)
                _listPanel.gameObject.SetActive(!compact || !_compactDetail);
            if (detailPanel != null)
                detailPanel.gameObject.SetActive(!compact || _compactDetail);
        }

        private void ShowMessageList()
        {
            _compactDetail = false;
            ApplyResponsiveVisibility();
        }

        /// <summary>
        /// Si está mostrando el detalle de un mensaje en diseño compacto, vuelve a la lista
        /// y devuelve true para que PhoneUIController no salga de la app Mensajes.
        /// </summary>
        public bool TryNavigateBack()
        {
            if (!_compactDetail) return false;
            ShowMessageList();
            return true;
        }

        private bool _visibilidadPendiente;

        private void OnRectTransformDimensionsChange()
        {
            if (!_initialized) return;
            bool compact = IsCompactLayout();
            if (compact == _lastCompact) return;
            _lastCompact = compact;
            if (!compact) _compactDetail = false;
            // uGUI avisa el cambio de tamaño mientras arma el diseño; ahí no se puede prender ni apagar nada.
            _visibilidadPendiente = true;
        }

        private void Update()
        {
            if (!_visibilidadPendiente) return;
            _visibilidadPendiente = false;
            ApplyResponsiveVisibility();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LoadResources()
        {
            _uiFont = UIFontHelper.GetModernFont();
            _titleFont = UIFontHelper.GetCozyFont();

            _cardSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            _pillActiveSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_pill_active_9slice");
            _pillInactiveSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_pill_inactive_9slice");
        }

        private void BuildUIIfNeeded()
        {
            // Si los campos ya están asignados (prefab), no reconstruir
            if (messageListContainer != null && detailPanel != null) return;

            RectTransform root = GetComponent<RectTransform>();
            if (root == null) return;

            // Limpiar hijos previos
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                DestroyUiObject(root.GetChild(i).gameObject);
            }

            // --- CONTENEDOR PRINCIPAL (Split View: Lista | Detalle) ---
            var mainSplit = NewUIObject("MessageSplitView", root).GetComponent<RectTransform>();
            mainSplit.anchorMin = Vector2.zero;
            mainSplit.anchorMax = Vector2.one;
            mainSplit.offsetMin = Vector2.zero;
            mainSplit.offsetMax = Vector2.zero;

            var splitVlg = mainSplit.gameObject.AddComponent<VerticalLayoutGroup>();
            splitVlg.childAlignment = TextAnchor.UpperLeft;
            splitVlg.childControlWidth = true;
            splitVlg.childControlHeight = true;
            splitVlg.childForceExpandWidth = true;
            splitVlg.childForceExpandHeight = true;
            splitVlg.spacing = 8;
            splitVlg.padding = new RectOffset(8, 8, 8, 8);

            // ===== PANEL IZQUIERDO: LISTA DE MENSAJES (60% ancho) =====
            var listPanel = CreateCard("MessageListPanel", mainSplit);
            _listPanel = listPanel;
            var listLayout = listPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.childAlignment = TextAnchor.UpperCenter;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            listLayout.spacing = 6;
            listLayout.padding = new RectOffset(6, 6, 6, 6);

            LayoutElement listSize = listPanel.gameObject.AddComponent<LayoutElement>();
            listSize.flexibleWidth = 1;
            listSize.flexibleHeight = 1;
            listSize.minHeight = 180;

            // Header de la lista (sin repetir el título de la pantalla)
            var listHeader = NewUIObject("ListHeader", listPanel).GetComponent<RectTransform>();
            var headerLe = listHeader.gameObject.AddComponent<LayoutElement>();
            headerLe.minHeight = 34f;
            headerLe.preferredHeight = 34f;
            headerLe.flexibleWidth = 1f;
            headerLe.flexibleHeight = 0f; // sin esto la fila se estira y empuja la lista
            var headerLayout = listHeader.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;
            headerLayout.spacing = 8;
            headerLayout.padding = new RectOffset(18, 12, 4, 4);

            var inboxLabel = AddFullText(listHeader, "Bandeja", 16, TextAnchor.MiddleLeft, DarkText, true, font: _titleFont);
            var inboxLe = inboxLabel.gameObject.AddComponent<LayoutElement>();
            inboxLe.flexibleWidth = 1f;

            var badgeGo = NewUIObject("UnreadBadgeRoot", listHeader).GetComponent<RectTransform>();
            var badgeLe = badgeGo.gameObject.AddComponent<LayoutElement>();
            badgeLe.minWidth = badgeLe.preferredWidth = 34f;
            badgeLe.minHeight = badgeLe.preferredHeight = 28f;
            var badgeBg = badgeGo.gameObject.AddComponent<Image>();
            ApplySprite(badgeBg, _cardSprite, WarmAmber);
            badgeBg.type = Image.Type.Sliced;
            badgeBg.raycastTarget = false;
            var badgeOutline = badgeGo.gameObject.AddComponent<Outline>();
            badgeOutline.effectColor = new Color(0.38f, 0.25f, 0.14f, 0.45f);
            badgeOutline.effectDistance = new Vector2(1f, -1f);

            _unreadBadgeText = AddFullText(badgeGo, "0", 14, TextAnchor.MiddleCenter, DarkText, true);
            _unreadBadgeText.name = "UnreadBadge";
            StretchToParent(_unreadBadgeText.rectTransform);
            _unreadBadgeRoot = badgeGo.gameObject;

            // Scroll View para la lista
            var scrollView = NewUIObject("MessageScrollView", listPanel).GetComponent<RectTransform>();
            messageListScroll = scrollView.gameObject.AddComponent<ScrollRect>();
            messageListScroll.horizontal = false;
            messageListScroll.vertical = true;
            messageListScroll.movementType = ScrollRect.MovementType.Clamped;
            messageListScroll.scrollSensitivity = 40f;
            var scrollSize = scrollView.gameObject.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.minHeight = 120f;

            var scrollViewport = NewUIObject("Viewport", scrollView).GetComponent<RectTransform>();
            scrollViewport.anchorMin = Vector2.zero;
            scrollViewport.anchorMax = Vector2.one;
            scrollViewport.offsetMin = Vector2.zero;
            scrollViewport.offsetMax = Vector2.zero;
            scrollViewport.gameObject.AddComponent<RectMask2D>();
            messageListScroll.viewport = scrollViewport;

            messageListContainer = NewUIObject("MessageContainer", scrollViewport).GetComponent<RectTransform>();
            messageListContainer.anchorMin = new Vector2(0, 1);
            messageListContainer.anchorMax = new Vector2(1, 1);
            messageListContainer.pivot = new Vector2(0.5f, 1f);
            messageListContainer.offsetMin = Vector2.zero;
            messageListContainer.offsetMax = Vector2.zero;

            var containerVlg = messageListContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            containerVlg.childAlignment = TextAnchor.UpperCenter;
            containerVlg.childControlWidth = true;
            containerVlg.childControlHeight = true;
            containerVlg.childForceExpandWidth = true;
            containerVlg.childForceExpandHeight = false;
            containerVlg.spacing = 4;
            containerVlg.padding = new RectOffset(4, 4, 4, 4);

            var containerFitter = messageListContainer.gameObject.AddComponent<ContentSizeFitter>();
            containerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            messageListScroll.content = messageListContainer;

            // Empty state (R27: sin imágenes ni placeholders; R28: 14-16 pt mínimo legible)
            emptyStatePanel = NewUIObject("EmptyState", listPanel).GetComponent<RectTransform>();
            emptyStatePanel.anchorMin = Vector2.zero;
            emptyStatePanel.anchorMax = Vector2.one;
            emptyStatePanel.offsetMin = new Vector2(16, 16);
            emptyStatePanel.offsetMax = new Vector2(-16, -16);
            emptyStatePanel.gameObject.AddComponent<RectMask2D>();
            var emptyLayoutElement = emptyStatePanel.gameObject.AddComponent<LayoutElement>();
            emptyLayoutElement.minHeight = 120f;
            emptyLayoutElement.flexibleHeight = 1f;
            var emptyVlg = emptyStatePanel.gameObject.AddComponent<VerticalLayoutGroup>();
            emptyVlg.childAlignment = TextAnchor.MiddleCenter;
            emptyVlg.childControlWidth = true;
            emptyVlg.childControlHeight = true;
            emptyVlg.childForceExpandWidth = true;
            emptyVlg.childForceExpandHeight = false;
            emptyVlg.spacing = 6f;
            emptyVlg.padding = new RectOffset(12, 12, 12, 12);
            emptyStateText = AddFullText(emptyStatePanel, EmptyStateTitle, 16, TextAnchor.MiddleCenter, EmptyStateTextColor, true, font: _uiFont);
            emptyStateText.name = "EmptyStateTitle";
            AddFullText(emptyStatePanel, EmptyStateHint, 14, TextAnchor.MiddleCenter, EmptyStateTextColor, font: _uiFont).name = "EmptyStateHint";
            emptyStatePanel.gameObject.SetActive(false);

            // ===== PANEL DERECHO: DETALLE DEL MENSAJE (40% ancho) =====
            detailPanel = CreateCard("MessageDetailPanel", mainSplit);
            var detailLayout = detailPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            detailLayout.childAlignment = TextAnchor.UpperLeft;
            detailLayout.childControlWidth = true;
            detailLayout.childControlHeight = true;
            detailLayout.childForceExpandWidth = true;
            detailLayout.childForceExpandHeight = false;
            detailLayout.spacing = 10;
            detailLayout.padding = new RectOffset(12, 12, 12, 12);

            LayoutElement detailSize = detailPanel.gameObject.AddComponent<LayoutElement>();
            detailSize.flexibleWidth = 1;
            detailSize.flexibleHeight = 1;
            detailSize.minHeight = 220;

            // En 16:9/20:9 la lista y el detalle se muestran como vistas
            // secuenciales; este botón devuelve a la lista sin cerrar el teléfono.
            _backToListButton = CreateActionButton(detailPanel, "← Mensajes",
                new Color(0.38f, 0.34f, 0.30f, 1f), ShowMessageList);
            _backToListButton.name = "BackToListButton";
            LayoutElement backSize = _backToListButton.gameObject.AddComponent<LayoutElement>();
            backSize.minHeight = 40f;
            backSize.preferredHeight = 40f;
            _backToListButton.gameObject.SetActive(false);

            // Remitente
            var senderRow = NewUIObject("SenderRow", detailPanel).GetComponent<RectTransform>();
            var senderRowLe = senderRow.gameObject.AddComponent<LayoutElement>();
            senderRowLe.minHeight = 40f;
            senderRowLe.preferredHeight = -1f;
            senderRowLe.flexibleWidth = 1f;
            senderRowLe.flexibleHeight = 0f;
            var senderLayout = senderRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            senderLayout.childAlignment = TextAnchor.MiddleLeft;
            senderLayout.childControlWidth = true;
            senderLayout.childControlHeight = true;
            senderLayout.childForceExpandWidth = false;
            senderLayout.childForceExpandHeight = true;
            senderLayout.spacing = 8;

            // Icono / Retrato de rol
            var roleIcon = NewUIObject("RoleIcon", senderRow).GetComponent<RectTransform>();
            var roleIconLe = roleIcon.gameObject.AddComponent<LayoutElement>();
            roleIconLe.minWidth = 0f;
            roleIconLe.preferredWidth = 0f;
            roleIconLe.minHeight = 0f;
            roleIconLe.preferredHeight = 0f;
            _detailRoleIconImg = roleIcon.gameObject.AddComponent<Image>();
            _detailRoleIconImg.color = EmeraldGreen;
            // R27: sin retrato no se muestra un cuadro de color vacío.
            _detailRoleIconImg.enabled = false;
            _detailRoleIconImg.raycastTarget = false;
            roleIcon.name = "RoleIcon";
            roleIcon.gameObject.SetActive(false);

            detailSenderText = AddFullText(senderRow, "Selecciona un mensaje", 18, TextAnchor.MiddleLeft, DarkText, true, font: _titleFont);
            detailSenderText.name = "DetailSenderText";
            detailSenderText.resizeTextForBestFit = true;
            detailSenderText.resizeTextMinSize = 14;
            detailSenderText.resizeTextMaxSize = detailSenderText.fontSize;
            var senderTextLe = detailSenderText.gameObject.AddComponent<LayoutElement>();
            senderTextLe.flexibleWidth = 1f;
            senderTextLe.minWidth = 0f;

            // Día
            detailDayText = AddFullText(detailPanel, "Día 1", 14, TextAnchor.UpperLeft, MutedText, font: _uiFont);
            detailDayText.name = "DetailDayText";

            // Separador
            var separator = NewUIObject("Separator", detailPanel).GetComponent<RectTransform>();
            var sepLe = separator.gameObject.AddComponent<LayoutElement>();
            sepLe.minHeight = 2f;
            sepLe.preferredHeight = 2f;
            sepLe.flexibleWidth = 1f;
            var sepImg = separator.gameObject.AddComponent<Image>();
            sepImg.color = new Color(0.7f, 0.65f, 0.6f, 0.5f);
            sepImg.raycastTarget = false;

            // Texto completo (Scroll interno si es largo)
            var textScroll = NewUIObject("TextScroll", detailPanel).GetComponent<RectTransform>();
            var textScrollRect = textScroll.gameObject.AddComponent<ScrollRect>();
            textScrollRect.horizontal = false;
            textScrollRect.vertical = true;
            textScrollRect.movementType = ScrollRect.MovementType.Clamped;

            var textViewport = NewUIObject("TextViewport", textScroll).GetComponent<RectTransform>();
            textViewport.anchorMin = Vector2.zero;
            textViewport.anchorMax = Vector2.one;
            textViewport.offsetMin = Vector2.zero;
            textViewport.offsetMax = Vector2.zero;
            textViewport.gameObject.AddComponent<RectMask2D>();
            textScrollRect.viewport = textViewport;

            var textContainer = NewUIObject("TextContainer", textViewport).GetComponent<RectTransform>();
            textContainer.anchorMin = new Vector2(0, 1);
            textContainer.anchorMax = new Vector2(1, 1);
            textContainer.pivot = new Vector2(0.5f, 1f);
            textContainer.offsetMin = Vector2.zero;
            textContainer.offsetMax = Vector2.zero;
            var textVlg = textContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            textVlg.childAlignment = TextAnchor.UpperLeft;
            textVlg.childControlWidth = true;
            textVlg.childControlHeight = true;
            textVlg.childForceExpandWidth = true;
            textVlg.childForceExpandHeight = false;
            var textFitter = textContainer.gameObject.AddComponent<ContentSizeFitter>();
            textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            textScrollRect.content = textContainer;

            detailFullText = AddFullText(textContainer, "El contenido del mensaje aparecerá aquí al seleccionar uno de la lista.", 16, TextAnchor.UpperLeft, DarkText, font: _uiFont);
            detailFullText.name = "DetailFullText";

            LayoutElement textScrollSize = textScroll.gameObject.AddComponent<LayoutElement>();
            textScrollSize.flexibleHeight = 1;
            textScrollSize.minHeight = 120;

            // Botones de acción
            var buttonRow = NewUIObject("ActionButtons", detailPanel).GetComponent<RectTransform>();
            var buttonRowLe = buttonRow.gameObject.AddComponent<LayoutElement>();
            buttonRowLe.minHeight = 52f;
            buttonRowLe.preferredHeight = 52f;
            buttonRowLe.flexibleWidth = 1f;
            buttonRowLe.flexibleHeight = 0f;
            var btnLayout = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            btnLayout.childAlignment = TextAnchor.MiddleCenter;
            btnLayout.childControlWidth = true;
            btnLayout.childControlHeight = true;
            btnLayout.childForceExpandWidth = true;
            btnLayout.childForceExpandHeight = true;
            btnLayout.spacing = 8;
            btnLayout.padding = new RectOffset(4, 4, 4, 4);

            // Botón Marcar Leído
            markReadButton = CreateActionButton(buttonRow, "Marcar leído", EmeraldGreen, () => OnMarkReadClicked());
            markReadButton.name = "MarkReadButton";

            // Botón Eliminar
            deleteButton = CreateActionButton(buttonRow, "Eliminar", DeleteRed, () => OnDeleteClicked());
            deleteButton.name = "DeleteButton";

            // Botón Aceptar Encargo (inicialmente oculto)
            acceptQuestButton = CreateActionButton(buttonRow, "Aceptar encargo", WarmAmber, () => OnAcceptQuestClicked());
            acceptQuestButton.name = "AcceptQuestButton";
            acceptQuestButton.gameObject.SetActive(false);
        }

        private RectTransform CreateCard(string name, Transform parent)
        {
            var rt = NewUIObject(name, parent).GetComponent<RectTransform>();
            var img = rt.gameObject.AddComponent<Image>();
            ApplySprite(img, _cardSprite, CardBgLight);
            img.type = Image.Type.Sliced;
            return rt;
        }

        private Button CreateActionButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var btnObj = NewUIObject("Btn_" + label.Replace(" ", ""), parent).GetComponent<RectTransform>();
            var le = btnObj.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 44f;
            le.preferredHeight = 44f;
            le.flexibleWidth = 1f;
            var img = btnObj.gameObject.AddComponent<Image>();
            // La píldora trae 12 px transparentes arriba y abajo: a 44 de alto el fondo desaparecía.
            ApplySprite(img, _cardSprite, color);
            img.type = Image.Type.Sliced;
            ApplyButtonFrame(btnObj.gameObject, true);
            var btn = btnObj.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.65f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);
            var juice = btnObj.gameObject.AddComponent<JuicyButton>();
            juice.Configure(1.04f, 0.95f, true);
            var txt = AddFullText(btnObj, label, 15, TextAnchor.MiddleCenter, Color.white, true, font: _uiFont);
            StretchToParent(txt.rectTransform);
            txt.raycastTarget = false;
            var shadow = txt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(1f, -1f);
            return btn;
        }

        private void RefreshMessageList()
        {
            if (!EnsureInitialized()) return;

            ResolverServicioMensajes();

            // Sin servicio disponible (p. ej. escena sin VillageMessageService) se
            // muestra el estado vacío en lugar de dejar el panel en blanco.
            _currentMessages = _messageService != null
                ? (_messageService.GetMessagesForPhone() ?? new List<VillageMessage>())
                : new List<VillageMessage>();

            // Limpiar lista actual
            for (int i = messageListContainer.childCount - 1; i >= 0; i--)
            {
                DestroyUiObject(messageListContainer.GetChild(i).gameObject);
            }

            if (_currentMessages.Count == 0)
            {
                _compactDetail = false;
                // La lista vacía se oculta para que el estado vacío reciba todo el alto.
                if (messageListScroll != null) messageListScroll.gameObject.SetActive(false);
                emptyStatePanel.gameObject.SetActive(true);
                emptyStatePanel.SetAsLastSibling();
                detailPanel.gameObject.SetActive(false);
                UpdateUnreadBadge(0);
                ApplyResponsiveVisibility();
                return;
            }

            if (messageListScroll != null) messageListScroll.gameObject.SetActive(true);
            emptyStatePanel.gameObject.SetActive(false);
            detailPanel.gameObject.SetActive(true);

            int unreadCount = 0;
            foreach (var msg in _currentMessages)
            {
                CreateMessageListItem(msg);
                if (!msg.isRead) unreadCount++;
            }

            UpdateUnreadBadge(unreadCount);

            // En formato compacto se empieza por la lista; el detalle se abre
            // al tocar una fila. En formato ancho se conserva la auto-selección.
            bool compact = IsCompactLayout();
            string selectedId = _selectedMessage.HasValue ? _selectedMessage.Value.messageId : null;
            _selectedMessage = null;
            _compactDetail = false;
            if (messageListScroll != null) messageListScroll.verticalNormalizedPosition = 1f;
            if (!compact)
            {
                VillageMessage? toSelect = null;
                if (!string.IsNullOrEmpty(selectedId))
                {
                    foreach (var msg in _currentMessages)
                    {
                        if (msg.messageId == selectedId) { toSelect = msg; break; }
                    }
                }
                if (!toSelect.HasValue)
                {
                    foreach (var msg in _currentMessages)
                    {
                        if (!msg.isRead) { toSelect = msg; break; }
                    }
                }
                SelectMessage(toSelect ?? _currentMessages[0]);
            }
            else if (!string.IsNullOrEmpty(selectedId))
            {
                foreach (var msg in _currentMessages)
                {
                    if (msg.messageId == selectedId)
                    {
                        SelectMessage(msg);
                        break;
                    }
                }
            }
            ApplyResponsiveVisibility();
        }

        private void CreateMessageListItem(VillageMessage msg)
        {
            var itemObj = NewUIObject("MsgItem_" + msg.messageId, messageListContainer).GetComponent<RectTransform>();
            var itemLe = itemObj.gameObject.AddComponent<LayoutElement>();
            itemLe.minHeight = 74f;
            itemLe.preferredHeight = -1f;
            itemLe.flexibleWidth = 1f;
            itemLe.flexibleHeight = 0f;

            var cardImg = itemObj.gameObject.AddComponent<Image>();
            ApplySprite(cardImg, _cardSprite, msg.isRead ? CardBgLight : SageLight);
            cardImg.type = Image.Type.Sliced;

            var btn = itemObj.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardImg;
            btn.onClick.AddListener(() => SelectMessage(msg));
            var juice = itemObj.gameObject.AddComponent<JuicyButton>();
            juice.Configure(1.02f, 0.98f, true);

            var itemLayout = itemObj.gameObject.AddComponent<HorizontalLayoutGroup>();
            itemLayout.childAlignment = TextAnchor.MiddleLeft;
            itemLayout.childControlWidth = true;
            itemLayout.childControlHeight = true;
            itemLayout.childForceExpandWidth = false;
            itemLayout.childForceExpandHeight = true;
            itemLayout.spacing = 8;
            itemLayout.padding = new RectOffset(10, 10, 8, 8);

            // Indicador de estado (círculo: verde=no leído, gris=leído)
            var statusDot = NewUIObject("StatusDot", itemObj).GetComponent<RectTransform>();
            var dotImg = statusDot.gameObject.AddComponent<Image>();
            dotImg.color = msg.isRead ? ReadAccent : UnreadAccent;
            dotImg.raycastTarget = false;
            var dotLe = statusDot.gameObject.AddComponent<LayoutElement>();
            dotLe.minWidth = dotLe.preferredWidth = 12;
            dotLe.minHeight = dotLe.preferredHeight = 12;

            // Retrato del remitente (resolución canónica V8)
            Sprite senderPortrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(msg.senderFictionalName);
            if (senderPortrait != null)
            {
                var avObj = NewUIObject("SenderAvatar", itemObj).GetComponent<RectTransform>();
                var avImg = avObj.gameObject.AddComponent<Image>();
                avImg.sprite = senderPortrait;
                avImg.color = Color.white;
                avImg.preserveAspect = true;
                avImg.raycastTarget = false;
                var avLe = avObj.gameObject.AddComponent<LayoutElement>();
                avLe.minWidth = avLe.preferredWidth = 36;
                avLe.minHeight = avLe.preferredHeight = 36;
            }

            // Contenido del mensaje
            var contentCol = NewUIObject("Content", itemObj).GetComponent<RectTransform>();
            var contentColLe = contentCol.gameObject.AddComponent<LayoutElement>();
            contentColLe.flexibleWidth = 1f;
            contentColLe.minHeight = 52f;
            var contentLayout = contentCol.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.childAlignment = TextAnchor.MiddleLeft;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.spacing = 2;

            // Remitente + rol
            var senderRow = NewUIObject("SenderRow", contentCol).GetComponent<RectTransform>();
            var senderRowLe = senderRow.gameObject.AddComponent<LayoutElement>();
            senderRowLe.minHeight = 24f;
            senderRowLe.flexibleWidth = 1f;
            senderRowLe.flexibleHeight = 0f;
            var senderLayout = senderRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            senderLayout.childAlignment = TextAnchor.MiddleLeft;
            senderLayout.childControlWidth = true;
            senderLayout.childControlHeight = true;
            senderLayout.childForceExpandWidth = false;
            senderLayout.childForceExpandHeight = true;
            senderLayout.spacing = 6;

            string roleIconChar = msg.senderRole switch
            {
                SenderRole.Merchant => "🏪",
                SenderRole.Neighbor => "🏠",
                SenderRole.Friend => "👤",
                _ => "📩"
            };

            var nameText = AddFullText(senderRow, roleIconChar + " " + msg.senderFictionalName, 15, TextAnchor.MiddleLeft, DarkText, true, font: _uiFont);
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 14;
            nameText.resizeTextMaxSize = nameText.fontSize;
            var nameLe = nameText.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.minWidth = 0f;
            var dayText = AddFullText(senderRow, "Día " + msg.dayGenerated, 14, TextAnchor.MiddleRight, MutedText, font: _uiFont);
            dayText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dayText.verticalOverflow = VerticalWrapMode.Truncate;
            dayText.resizeTextForBestFit = true;
            dayText.resizeTextMinSize = 14;
            dayText.resizeTextMaxSize = dayText.fontSize;
            var dayLe = dayText.gameObject.AddComponent<LayoutElement>();
            dayLe.minWidth = 58f;
            dayLe.preferredWidth = 72f;
            dayLe.flexibleWidth = 0f;

            // Preview corto en lista; el texto completo se lee al abrir el mensaje.
            string safeText = msg.text ?? string.Empty;
            string preview = safeText.Length > 50 ? safeText.Substring(0, 47) + "..." : safeText;
            var previewText = AddFullText(contentCol, preview, 14, TextAnchor.UpperLeft, msg.isRead ? MutedText : DarkText, font: _uiFont);
            previewText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void SelectMessage(VillageMessage msg)
        {
            _selectedMessage = msg;
            _compactDetail = IsCompactLayout();

            // Actualizar visual de items en lista. Cada fila conserva su propio
            // estado leido/no leido; el seleccionado recibe un verde mas profundo.
            foreach (var message in _currentMessages)
            {
                Transform child = messageListContainer.Find("MsgItem_" + message.messageId);
                if (child == null) continue;
                bool isSelected = message.messageId == msg.messageId;
                var img = child.GetComponent<Image>();
                if (img != null)
                {
                    ApplySprite(img, _cardSprite, isSelected ? SelectedCardBg : (message.isRead ? CardBgLight : SageLight));
                }
            }

            // Actualizar panel de detalle
            if (detailSenderText != null)
                detailSenderText.text = GetRoleIcon(msg.senderRole) + " " + msg.senderFictionalName;
            if (_detailRoleIconImg != null)
            {
                Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(msg.senderFictionalName);
                bool hasPortrait = portrait != null;
                _detailRoleIconImg.sprite = portrait;
                _detailRoleIconImg.color = Color.white;
                _detailRoleIconImg.preserveAspect = true;
                _detailRoleIconImg.enabled = hasPortrait;
                LayoutElement iconLe = _detailRoleIconImg.GetComponent<LayoutElement>();
                if (iconLe != null)
                {
                    iconLe.minWidth = iconLe.preferredWidth = hasPortrait ? 36f : 0f;
                    iconLe.minHeight = iconLe.preferredHeight = hasPortrait ? 36f : 0f;
                }
                _detailRoleIconImg.gameObject.SetActive(hasPortrait);
            }
            if (detailDayText != null)
            {
                detailDayText.text = "Día " + msg.dayGenerated + (msg.isRead ? "  •  Leído" : "  •  No leído");
                detailDayText.color = msg.isRead ? MutedText : UnreadAccent;
            }
            if (detailFullText != null) detailFullText.text = msg.text;
            if (detailFullText != null)
            {
                ScrollRect textScroll = detailFullText.GetComponentInParent<ScrollRect>();
                if (textScroll != null && textScroll.gameObject.name == "TextScroll")
                    textScroll.verticalNormalizedPosition = 1f;
            }

            // Mostrar/ocultar botón de encargo
            bool hasQuest = !string.IsNullOrEmpty(msg.linkedQuestId);
            if (acceptQuestButton != null)
                acceptQuestButton.gameObject.SetActive(hasQuest && !msg.rewardClaimed && !QuestManager.TutorialBlocksOffers());

            // Actualizar textos de botones
            if (markReadButton != null)
            {
                Text label = markReadButton.GetComponentInChildren<Text>();
                if (label != null) label.text = msg.isRead ? "Ya leído" : "Marcar leído";
                markReadButton.interactable = !msg.isRead;
            }
            if (deleteButton != null) deleteButton.interactable = true;
            ApplyResponsiveVisibility();
        }

        private string GetRoleIcon(SenderRole role)
        {
            return role switch
            {
                SenderRole.Merchant => "🏪",
                SenderRole.Neighbor => "🏠",
                SenderRole.Friend => "👤",
                _ => "📩"
            };
        }

        private void UpdateUnreadBadge(int count)
        {
            BindUnreadBadgeIfNeeded();
            if (_unreadBadgeText == null) return;
            _unreadBadgeText.text = count.ToString();
            if (_unreadBadgeRoot != null) _unreadBadgeRoot.SetActive(count > 0);
        }

        private void OnMarkReadClicked()
        {
            ResolverServicioMensajes();
            if (!_selectedMessage.HasValue) return;
            if (_messageService == null)
            {
                ShowToast("No se pudo guardar el mensaje. Intenta de nuevo.");
                return;
            }
            _messageService.MarkAsRead(_selectedMessage.Value.messageId);
            RefreshMessageList();
        }

        private void OnDeleteClicked()
        {
            ResolverServicioMensajes();
            if (!_selectedMessage.HasValue) return;
            if (_messageService == null)
            {
                ShowToast("No se pudo borrar el mensaje. Intenta de nuevo.");
                return;
            }
            _messageService.DeleteMessage(_selectedMessage.Value.messageId);
            _selectedMessage = null;
            RefreshMessageList();
        }

        private void OnAcceptQuestClicked()
        {
            if (!_selectedMessage.HasValue || _messageService == null) return;

            var msg = _selectedMessage.Value;
            if (string.IsNullOrEmpty(msg.linkedQuestId)) return;

            // Aceptar la misión via QuestManager
            if (QuestManager.Instance != null)
            {
                var questSO = Resources.Load<QuestSO>("Quests/" + msg.linkedQuestId);
                if (questSO != null)
                {
                    if (QuestManager.Instance.AcceptArcQuest(questSO))
                    {
                        ShowToast($"Encargo aceptado: {questSO.title}");
                        _messageService.MarkQuestAccepted(msg.messageId);
                        RefreshMessageList();
                    }
                    else
                    {
                        QuestManager.Instance.CanAcceptArcQuest(questSO, out string reason);
                        ShowToast(string.IsNullOrEmpty(reason) ? "El encargo no se puede aceptar todavía." : reason);
                    }
                }
                else
                {
                    ShowToast("No se encontró la misión vinculada.");
                }
            }
        }

        private void ShowToast(string text)
        {
            // Usamos FloatingTextManager para mostrar toast
            if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(text, Vector3.up * 2f, DarkText);
        }

        /// <summary>
        /// Llamado desde PhoneUIController al cambiar a la pestaña Mensajes.
        /// </summary>
        public void OnTabSelected()
        {
            if (!EnsureInitialized()) return;
            RefreshMessageList();
        }

        private static void DestroyUiObject(GameObject target)
        {
            if (target == null) return;
            target.SetActive(false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        // ===== HELPERS UI (duplicados de PhoneUIController para independencia) =====

        private GameObject NewUIObject(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private Text AddLabel(RectTransform parent, string text, int fontSize, TextAnchor alignment, Color color, bool bold = false, int minHeight = 0, Font font = null)
        {
            var go = NewUIObject("Label", parent);
            var txt = go.AddComponent<Text>();
            txt.font = (font != null ? font : _uiFont);
            txt.text = text;
            int baseSize = Mathf.Max(14, fontSize);
            txt.fontSize = UIFontHelper.ScaleFontSize(baseSize, 14);
            txt.alignment = alignment;
            txt.color = color;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            if (minHeight > 0)
            {
                var le = go.AddComponent<LayoutElement>();
                le.minHeight = minHeight;
            }
            UIFontHelper.RegisterScaledText(txt, baseSize, 14);
            return txt;
        }

        private Text AddFullText(RectTransform parent, string text, int fontSize, TextAnchor alignment, Color color, bool bold = false, Font font = null)
        {
            var go = NewUIObject("Text", parent);
            var txt = go.AddComponent<Text>();
            txt.font = (font != null ? font : _uiFont);
            txt.text = text;
            int baseSize = Mathf.Max(14, fontSize);
            txt.fontSize = UIFontHelper.ScaleFontSize(baseSize, 14);
            txt.alignment = alignment;
            txt.color = color;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            UIFontHelper.RegisterScaledText(txt, baseSize, 14);
            return txt;
        }

        private void ApplySprite(Image img, Sprite sprite, Color color, bool disableIfMissing = false)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.color = color;
            // R27: los avatares/retratos se ocultan si no hay sprite; fondos, badges y
            // botones conservan su rectangulo de color como fallback cuando falta el asset.
            img.enabled = sprite != null || !disableIfMissing;
        }

        private static void StretchToParent(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void ApplyButtonFrame(GameObject target, bool strong)
        {
            if (target == null) return;
            var outline = target.GetComponent<Outline>();
            if (outline == null) outline = target.AddComponent<Outline>();
            outline.effectColor = new Color(0.38f, 0.25f, 0.14f, strong ? 0.80f : 0.50f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            outline.useGraphicAlpha = true;
            if (strong && target.GetComponent<Shadow>() == null)
            {
                var shadow = target.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.20f, 0.10f, 0.04f, 0.22f);
                shadow.effectDistance = new Vector2(0f, -2f);
                shadow.useGraphicAlpha = true;
            }
        }
    }
}
