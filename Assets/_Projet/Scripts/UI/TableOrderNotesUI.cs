using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Widget de Comandas y Notas de Pedido en la esquina superior derecha del HUD.
    /// Muestra fichas de papel rústico con el número de mesa, miniatura del plato, nombre y estado.
    /// Cumple estrictamente con la Regla de Oro de UI: fondos decorativos con raycastTarget = false.
    /// </summary>
    public class TableOrderNotesUI : MonoBehaviour
    {
        public static TableOrderNotesUI Instance { get; private set; }

        [Header("Contenedores")]
        public RectTransform rootRect;
        public RectTransform notesContainer;
        public Image headerBoardImage;
        public Text headerTitleText;

        [Header("Sprites")]
        public Sprite woodClipSprite;
        public Sprite paperSlipSprite;

        [Header("Visibilidad")]
        public CanvasGroup canvasGroup;

        private sealed class Slip
        {
            public GameObject root;
            public Table table;
            public int number;
            public Text badge, title, status;
            public Image icon, bar, background;
        }

        private readonly List<Slip> slips = new List<Slip>();
        private readonly OrderedTableCache tableCache = new OrderedTableCache();
        private int orderCount;
        private int lastCount = -1;
        private string headerLabel;
        private float lastUpdateTime = 0f;
        private float topOffset = 90f;
        private bool eventsRegistered;
        private bool hiddenInCity;

        /// <summary>
        /// Indica si la tarjeta de comandas debe mostrarse en la escena dada.
        /// En escenas de ciudad (05_Vicuna, Ciudad_Base) se oculta completa.
        /// </summary>
        public static bool DebeMostrarse(string escena)
        {
            return !VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(escena);
        }

        // R28.4 / regla 22: piso tipográfico legible en móvil y geometría de ficha
        // calculada para que el texto de 14 pt nunca se trunque.
        public const int MinFontSize = 14;
        public const float SlipHeight = 78f;
        private const float SlipWidth = 260f;
        private const float SlipSpacing = 4f;
        private const float HeaderHeight = 34f;
        private const float WidgetWidth = 260f;
        private const int MaxVisibleSlips = 5;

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

        private void Start()
        {
            LoadSprites();
            EnsureLayout();
            RegisterEvents();
            RefreshNotes();
        }

        private void OnEnable()
        {
            RegisterEvents();
            RefreshNotes();
        }

        private void OnDisable()
        {
            UnregisterEvents();
        }

        private void OnDestroy()
        {
            UnregisterEvents();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (hiddenInCity) return;

            // Actualización periódica ligera (cada 0.4s) para barras de paciencia y estado
            if (Time.time - lastUpdateTime > 0.4f)
            {
                lastUpdateTime = Time.time;
                RefreshNotes();
            }
        }

        private void RegisterEvents()
        {
            if (eventsRegistered) return;
            OrderBoardService.OnOrdersChanged += HandleOrdersChanged;
            GameEvents.OnOrderTaken += HandleOrderTaken;
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            eventsRegistered = true;
        }

        private void UnregisterEvents()
        {
            if (!eventsRegistered) return;
            OrderBoardService.OnOrdersChanged -= HandleOrdersChanged;
            GameEvents.OnOrderTaken -= HandleOrderTaken;
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            eventsRegistered = false;
        }

        private void HandleActiveSceneChanged(Scene previousScene, Scene nextScene)
        {
            if (this == null) { UnregisterEvents(); return; }
            ActualizarVisibilidadPorEscena();
            if (!hiddenInCity) RefreshNotes();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (this == null) { UnregisterEvents(); return; }
            ActualizarVisibilidadPorEscena();
            if (!hiddenInCity) RefreshNotes();
        }

        public void ActualizarVisibilidadPorEscena()
        {
            bool visible = DebeMostrarse(SceneManager.GetActiveScene().name);
            hiddenInCity = !visible;

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        private void HandleOrdersChanged()
        {
            RefreshNotes();
        }

        private void HandleOrderTaken(object customer, object table, RecipeSO recipe)
        {
            RefreshNotes();
        }

        public void LoadSprites()
        {
            if (woodClipSprite == null)
            {
                woodClipSprite = (Resources.Load<Sprite>("UI/Orders/ui_comanda_wood_clip") is var spriteRef && spriteRef != null ? spriteRef
                                 : Resources.Load<Sprite>("ui_comanda_wood_clip"));
            }

            if (paperSlipSprite == null)
            {
                paperSlipSprite = (Resources.Load<Sprite>("UI/Orders/ui_comanda_paper_slip") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                  : Resources.Load<Sprite>("ui_comanda_paper_slip"));
            }
        }

        public void EnsureLayout()
        {
            if (rootRect == null) rootRect = GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Anclar a la esquina superior derecha del HUD, bajo la barra de reloj/monedas
            ApplyResponsiveLayout(topOffset);
            ActualizarVisibilidadPorEscena();

            // Cabecera: Tablilla de madera con clip
            Transform headerTrans = transform.Find("ComandaHeader");
            GameObject headerGO;
            if (headerTrans == null)
            {
                headerGO = new GameObject("ComandaHeader", typeof(RectTransform), typeof(Image));
                headerGO.transform.SetParent(transform, false);
            }
            else
            {
                headerGO = headerTrans.gameObject;
            }

            RectTransform headerRect = headerGO.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, HeaderHeight);

            headerBoardImage = headerGO.GetComponent<Image>();
            headerBoardImage.raycastTarget = false; // REGLA CRÍTICA: no bloquear raycasts
            if (woodClipSprite != null) headerBoardImage.sprite = woodClipSprite;
            else headerBoardImage.color = new Color(0.35f, 0.20f, 0.12f, 0.95f);

            // Título de cabecera
            Transform titleTrans = headerGO.transform.Find("TitleText");
            GameObject titleGO;
            if (titleTrans == null)
            {
                titleGO = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
                titleGO.transform.SetParent(headerGO.transform, false);
            }
            else
            {
                titleGO = titleTrans.gameObject;
            }

            RectTransform titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = new Vector2(8f, 2f);
            titleRect.offsetMax = new Vector2(-8f, -2f);

            headerTitleText = titleGO.GetComponent<Text>();
            headerTitleText.raycastTarget = false;
            headerTitleText.text = headerLabel ?? "📋 COMANDAS";
            headerTitleText.alignment = TextAnchor.MiddleCenter;
            headerTitleText.font = UIFontHelper.GetCozyFont();
            headerTitleText.fontSize = UIFontHelper.ScaleFontSize(15, MinFontSize);
            UIFontHelper.RegisterScaledText(headerTitleText, 15, MinFontSize);
            headerTitleText.verticalOverflow = VerticalWrapMode.Overflow;
            headerTitleText.fontStyle = FontStyle.Bold;
            headerTitleText.color = new Color(1f, 0.92f, 0.65f);

            // Contenedor de notas (Lista vertical)
            Transform containerTrans = transform.Find("NotesContainer");
            GameObject containerGO;
            if (containerTrans == null)
            {
                containerGO = new GameObject("NotesContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
                containerGO.transform.SetParent(transform, false);
            }
            else
            {
                containerGO = containerTrans.gameObject;
            }

            notesContainer = containerGO.GetComponent<RectTransform>();
            notesContainer.anchorMin = new Vector2(0f, 0f);
            notesContainer.anchorMax = new Vector2(1f, 1f);
            notesContainer.pivot = new Vector2(0.5f, 1f);
            notesContainer.offsetMin = new Vector2(0f, 0f);
            notesContainer.offsetMax = new Vector2(0f, -HeaderHeight);

            VerticalLayoutGroup vlg = containerGO.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.spacing = SlipSpacing;
        }

        /// <summary>
        /// Coloca el widget debajo de la barra superior. El offset se expresa
        /// en unidades del canvas del HUD y evita tapar los controles en móvil.
        /// </summary>
        public void ApplyResponsiveLayout(float topOffset)
        {
            this.topOffset = Mathf.Max(0f, topOffset);
            if (rootRect == null) rootRect = GetComponent<RectTransform>();
            if (rootRect == null) return;

            rootRect.anchorMin = rootRect.anchorMax = new Vector2(1f, 1f);
            rootRect.pivot = new Vector2(1f, 1f);
            RectTransform parentRect = transform.parent as RectTransform;
            float inset = 0f;
            Canvas canvas = parentRect != null ? parentRect.GetComponentInParent<Canvas>() : null;
            if (canvas != null && canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                var corners = new Vector3[4];
                parentRect.GetWorldCorners(corners);
                // Un canvas más ancho que la pantalla no es el de verdad (pruebas): ahí no hay margen que medir.
                if (corners[2].x <= Screen.width + 1f)
                    inset = MargenSeguroDerecho(corners[2].x, Screen.safeArea.xMax, canvas.rootCanvas.scaleFactor);
            }
            rootRect.anchoredPosition = new Vector2(-16f - inset, -this.topOffset);

            float availableWidth = parentRect != null ? parentRect.rect.width : 0f;
            float widgetWidth = availableWidth > 0f
                ? Mathf.Min(WidgetWidth, Mathf.Max(160f, availableWidth - 32f))
                : WidgetWidth;
            float widgetHeight = HeaderHeight + MaxVisibleSlips * (SlipHeight + SlipSpacing);
            rootRect.sizeDelta = new Vector2(widgetWidth, widgetHeight);
        }

        /// <summary>Lo que hay que correr hacia adentro para quedar en el área segura, en unidades del canvas.</summary>
        public static float MargenSeguroDerecho(float bordeDelPadre, float bordeSeguro, float escala) =>
            Mathf.Max(0f, bordeDelPadre - bordeSeguro) / Mathf.Max(0.01f, escala);

        /// <summary>Zona de la pantalla, en píxeles, que ocupan la cabecera y las comandas visibles.</summary>
        public bool TryGetScreenRect(out Rect area)
        {
            float used = HeaderHeight + Mathf.Min(orderCount, MaxVisibleSlips) * (SlipHeight + SlipSpacing);
            return TryGetScreenRect(rootRect, used, out area);
        }

        /// <summary>Rectángulo en píxeles de un panel del HUD, contando solo <paramref name="usedHeight"/> desde arriba.</summary>
        public static bool TryGetScreenRect(RectTransform panel, float usedHeight, out Rect area)
        {
            area = default;
            if (panel == null || !panel.gameObject.activeInHierarchy) return false;
            Canvas canvas = panel.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            canvas = canvas.rootCanvas;
            Camera view = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Rect local = panel.rect;
            float height = Mathf.Min(usedHeight, local.height);
            Vector2 low = RectTransformUtility.WorldToScreenPoint(view, panel.TransformPoint(new Vector3(local.xMin, local.yMax - height)));
            Vector2 high = RectTransformUtility.WorldToScreenPoint(view, panel.TransformPoint(new Vector3(local.xMax, local.yMax)));
            area = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
            return area.width > 1f && area.height > 1f;
        }

        /// <summary>
        /// Cuenta todas las comandas y reutiliza las fichas visibles de la esquina superior derecha.
        /// </summary>
        public void RefreshNotes()
        {
            if (notesContainer == null) EnsureLayout();

            orderCount = 0;
            for (int i = slips.Count - 1; i >= 0; --i)
            {
                var slip = slips[i];
                if (slip.root != null && slip.badge != null && slip.title != null && slip.status != null &&
                    slip.icon != null && slip.bar != null && slip.background != null) continue;
                if (slip.root != null)
                {
                    if (Application.isPlaying) Destroy(slip.root);
                    else DestroyImmediate(slip.root);
                }
                slips.RemoveAt(i);
            }

            HashSet<RecipeSO> missing = Economy.OrderShopping.Current.blocked;
            var tables = tableCache.GetTables();
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null) continue;

                // Comensales listos para ordenar (esperando que les tomen la comanda)
                if (t.HasPendingOrderToTake)
                {
                    var waitingCust = t.GetCustomerWaitingForOrderTaking();
                    if (waitingCust != null && waitingCust.orderedDish != null)
                    {
                        ShowOrder(t, waitingCust.orderedDish, OrderSlipStatus.NeedsTaking, 1f);
                    }
                }

                // Órdenes ya tomadas pendientes de servicio
                if (t.pendingDinerOrders != null)
                {
                    foreach (var order in t.pendingDinerOrders)
                    {
                        if (order != null && !order.isServed && order.recipe != null &&
                            order.customer != null && order.customer.isActiveAndEnabled &&
                            order.customer.currentState != Customers.CustomerState.Leaving &&
                            order.customer.assignedTable == t)
                        {
                            float ratio = 1f;
                            if (order.customer.maxPatience > 0f)
                            {
                                ratio = Mathf.Clamp01(order.customer.currentPatience / order.customer.maxPatience);
                            }

                            ShowOrder(t, order.recipe, order.isDeliveryReserved ? OrderSlipStatus.Cooking
                                : missing.Contains(order.recipe) ? OrderSlipStatus.NeedsShopping
                                : OrderSlipStatus.WaitingFood, ratio);
                        }
                    }
                }
            }

            for (int i = orderCount; i < slips.Count; i++)
            {
                slips[i].table = null;
                if (slips[i].root.activeSelf) slips[i].root.SetActive(false);
            }
            if (headerTitleText != null && lastCount != orderCount)
            {
                lastCount = orderCount;
                headerTitleText.text = headerLabel = orderCount == 0 ? "📋 SIN PEDIDOS" : $"📋 COMANDAS ({orderCount})";
            }
        }

        private void ShowOrder(Table table, RecipeSO recipe, OrderSlipStatus status, float ratio)
        {
            int index = orderCount++;
            if (index >= MaxVisibleSlips) return;
            int number = Mathf.Max(1, table.tableNumber);
            if (index == slips.Count)
                CreateSlipItem(new TableOrderEntry { table = table, tableNumber = number, recipe = recipe,
                    status = status, patienceRatio = ratio });
            else
                BindSlip(slips[index], table, number, recipe, status, ratio);
        }

        private void CreateSlipItem(TableOrderEntry entry)
        {
            GameObject slipGO = new GameObject("Slip", typeof(RectTransform), typeof(Image), typeof(Button));
            slipGO.transform.SetParent(notesContainer, false);
            var slip = new Slip { root = slipGO };
            slips.Add(slip);

            RectTransform slipRect = slipGO.GetComponent<RectTransform>();
            slipRect.sizeDelta = new Vector2(SlipWidth, SlipHeight);

            var slipLayout = slipGO.AddComponent<LayoutElement>();
            slipLayout.preferredWidth = SlipWidth;
            slipLayout.preferredHeight = SlipHeight;
            slipLayout.minHeight = SlipHeight;
            slipLayout.flexibleWidth = 1f;

            Image slipBg = slipGO.GetComponent<Image>();
            slipBg.raycastTarget = true; // El slip completo es clickeable para enfocar la mesa
            slip.background = slipBg;

            // Click listener para centrar cámara en la mesa
            Button btn = slipGO.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                Table targetTable = slip.table;
                if (targetTable != null)
                {
                    if (CameraController2D.Instance is var cameraController2DRef && cameraController2DRef != null) cameraController2DRef.PanToPosition(targetTable.transform.position);
                    if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"Mesa #{slip.number}", targetTable.transform.position + Vector3.up * 0.8f, Color.yellow);
                }
            });

            // 1. Badge de Mesa: [Mesa #X]
            GameObject tableBadgeGO = new GameObject("TableBadge", typeof(RectTransform), typeof(Image));
            tableBadgeGO.transform.SetParent(slipGO.transform, false);
            RectTransform badgeRect = tableBadgeGO.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.5f);
            badgeRect.anchorMax = new Vector2(0f, 0.5f);
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(4f, 0f);
            badgeRect.sizeDelta = new Vector2(44f, 44f);

            Image badgeImg = tableBadgeGO.GetComponent<Image>();
            badgeImg.raycastTarget = false;
            badgeImg.color = entry.status == OrderSlipStatus.NeedsTaking
                ? new Color(0.96f, 0.85f, 0.60f, 0.95f) // Dorado pergamino si espera toma de comanda
                : new Color(0.92f, 0.88f, 0.80f, 0.95f); // Pergamino rústico claro

            GameObject badgeTextGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            badgeTextGO.transform.SetParent(tableBadgeGO.transform, false);
            RectTransform btRect = badgeTextGO.GetComponent<RectTransform>();
            btRect.anchorMin = Vector2.zero;
            btRect.anchorMax = Vector2.one;
            btRect.offsetMin = Vector2.zero;
            btRect.offsetMax = Vector2.zero;

            Text btText = badgeTextGO.GetComponent<Text>();
            btText.raycastTarget = false;
            btText.font = UIFontHelper.GetCozyFont();
            btText.fontSize = UIFontHelper.ScaleFontSize(MinFontSize, MinFontSize);
            UIFontHelper.RegisterScaledText(btText, MinFontSize, MinFontSize);
            btText.fontStyle = FontStyle.Bold;
            btText.alignment = TextAnchor.MiddleCenter;
            btText.color = new Color(0.20f, 0.12f, 0.06f);
            slip.badge = btText;

            // 2. Icono de Comida
            GameObject iconGO = new GameObject("DishIcon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(slipGO.transform, false);
            RectTransform iconRect = iconGO.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(52f, 0f);
            iconRect.sizeDelta = new Vector2(30f, 30f);

            Image iconImg = iconGO.GetComponent<Image>();
            iconImg.raycastTarget = false;
            slip.icon = iconImg;

            // 3. Título y Estado
            GameObject textColumnGO = new GameObject("TextColumn", typeof(RectTransform));
            textColumnGO.transform.SetParent(slipGO.transform, false);
            RectTransform colRect = textColumnGO.GetComponent<RectTransform>();
            colRect.anchorMin = new Vector2(0f, 0f);
            colRect.anchorMax = new Vector2(1f, 1f);
            colRect.offsetMin = new Vector2(86f, 2f);
            colRect.offsetMax = new Vector2(-6f, -2f);

            GameObject titleLabelGO = new GameObject("RecipeTitle", typeof(RectTransform), typeof(Text));
            titleLabelGO.transform.SetParent(textColumnGO.transform, false);
            RectTransform tlRect = titleLabelGO.GetComponent<RectTransform>();
            tlRect.anchorMin = new Vector2(0f, 0.34f);
            tlRect.anchorMax = new Vector2(1f, 1f);
            tlRect.offsetMin = Vector2.zero;
            tlRect.offsetMax = Vector2.zero;

            Text tlText = titleLabelGO.GetComponent<Text>();
            tlText.raycastTarget = false;
            tlText.font = UIFontHelper.GetCozyFont();
            tlText.fontSize = UIFontHelper.ScaleFontSize(MinFontSize, MinFontSize);
            UIFontHelper.RegisterScaledText(tlText, MinFontSize, MinFontSize);
            tlText.fontStyle = FontStyle.Bold;
            tlText.alignment = TextAnchor.MiddleLeft;
            tlText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tlText.verticalOverflow = VerticalWrapMode.Overflow;
            tlText.color = new Color(0.20f, 0.12f, 0.06f);
            slip.title = tlText;

            GameObject statusLabelGO = new GameObject("StatusLabel", typeof(RectTransform), typeof(Text));
            statusLabelGO.transform.SetParent(textColumnGO.transform, false);
            RectTransform slRect = statusLabelGO.GetComponent<RectTransform>();
            slRect.anchorMin = new Vector2(0f, 0f);
            slRect.anchorMax = new Vector2(1f, 0.34f);
            slRect.offsetMin = Vector2.zero;
            slRect.offsetMax = Vector2.zero;

            Text slText = statusLabelGO.GetComponent<Text>();
            slText.raycastTarget = false;
            slText.font = UIFontHelper.GetModernFont();
            slText.fontSize = UIFontHelper.ScaleFontSize(MinFontSize, MinFontSize);
            UIFontHelper.RegisterScaledText(slText, MinFontSize, MinFontSize);
            slText.verticalOverflow = VerticalWrapMode.Overflow;
            slText.alignment = TextAnchor.MiddleLeft;

            slip.status = slText;

            // 4. Barra de Paciencia en la parte inferior de la comanda
            GameObject barGO = new GameObject("PatienceBar", typeof(RectTransform), typeof(Image));
            barGO.transform.SetParent(slipGO.transform, false);
            RectTransform barRect = barGO.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(0f, 0f);
            barRect.pivot = new Vector2(0f, 0f);
            barRect.anchoredPosition = new Vector2(2f, 2f);
            barRect.sizeDelta = new Vector2(0f, 3f);

            Image barImg = barGO.GetComponent<Image>();
            barImg.raycastTarget = false;
            slip.bar = barImg;
            BindSlip(slip, entry.table, entry.tableNumber, entry.recipe, entry.status, entry.patienceRatio);
        }

        private void BindSlip(Slip slip, Table table, int number, RecipeSO recipe, OrderSlipStatus status, float ratio)
        {
            slip.table = table;
            if (slip.number != number || string.IsNullOrEmpty(slip.badge.text))
            {
                slip.number = number;
                slip.root.name = $"Slip_Table_{number}";
                slip.badge.text = $"MESA\n#{number}";
            }
            if (!slip.root.activeSelf) slip.root.SetActive(true);
            slip.background.sprite = paperSlipSprite;
            slip.background.color = paperSlipSprite != null ? Color.white : new Color(0.96f, 0.93f, 0.86f, 0.98f);
            slip.icon.sprite = recipe != null ? (recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon) : null;
            slip.icon.enabled = slip.icon.sprite != null;
            slip.title.text = recipe != null ? recipe.recipeName : "Pedido";
            Text slText = slip.status;
            switch (status)
            {
                case OrderSlipStatus.NeedsTaking:
                    slText.text = "📝 ¡Por Tomar!";
                    slText.color = new Color(0.85f, 0.40f, 0.05f);
                    break;
                case OrderSlipStatus.Cooking:
                    slText.text = "🍳 Cocinando...";
                    slText.color = new Color(0.20f, 0.55f, 0.20f);
                    break;
                case OrderSlipStatus.NeedsShopping:
                    slText.text = "🛒 Faltan ingredientes";
                    slText.color = UIDesignTheme.ColorDanger;
                    break;
                case OrderSlipStatus.WaitingFood:
                default:
                    slText.text = "⏳ Marchando";
                    slText.color = new Color(0.40f, 0.40f, 0.40f);
                    break;
            }

            Image barImg = slip.bar;
            RectTransform barRect = barImg.rectTransform;
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = Vector2.zero;
            barRect.pivot = Vector2.zero;
            if (float.IsNaN(ratio) || float.IsInfinity(ratio)) ratio = 0f;
            float pRatio = Mathf.Clamp01(ratio);
            float slipWidth = slip.root != null && slip.root.transform is RectTransform slipRt && slipRt.rect.width > 0f
                ? slipRt.rect.width
                : SlipWidth;
            float maxBarWidth = Mathf.Max(0f, slipWidth - 4f);
            barRect.sizeDelta = new Vector2(pRatio * maxBarWidth, 3f);
            barImg.enabled = pRatio > 0.001f;
            barImg.color = Color.Lerp(Color.red, Color.green, pRatio);
        }

        public enum OrderSlipStatus
        {
            NeedsTaking,
            WaitingFood,
            Cooking,
            ReadyToServe,
            NeedsShopping
        }

        public class TableOrderEntry
        {
            public Table table;
            public int tableNumber;
            public RecipeSO recipe;
            public Customers.CustomerController customer;
            public OrderSlipStatus status;
            public float patienceRatio;
        }

        /// <summary>
        /// Asegura la instalación del widget de notas de comanda en el Canvas del HUD.
        /// </summary>
        public static TableOrderNotesUI EnsureInstalled(HUDController hud = null)
        {
            if (Instance != null) return Instance;

            Transform targetParent = null;
            if (hud != null) targetParent = hud.transform;
            else if (HUDController.Instance != null) targetParent = HUDController.Instance.transform;
            else
            {
                GameObject hudGO = GameObject.Find("HUD");
                if (hudGO != null) targetParent = hudGO.transform;
            }

            if (targetParent == null)
            {
                Canvas[] canvases = Object.FindObjectsByType<Canvas>();
                foreach (var c in canvases)
                {
                    if (c != null && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("World"))
                    {
                        targetParent = c.transform;
                        break;
                    }
                }
            }

            GameObject notesGO = new GameObject("TableOrderNotesWidget", typeof(RectTransform), typeof(TableOrderNotesUI));
            if (targetParent != null) notesGO.transform.SetParent(targetParent, false);

            var widget = notesGO.GetComponent<TableOrderNotesUI>();
            widget.EnsureLayout();
            return widget;
        }
    }

    // Conserva el orden de la consulta original para desempatar y limitar las fichas visibles.
    internal sealed class OrderedTableCache
    {
        private readonly List<Table> registered = new List<Table>();
        private Table[] ordered;

        internal IReadOnlyList<Table> GetTables()
        {
            if (!Application.isPlaying) return Object.FindObjectsByType<Table>();
            var active = Table.ActiveTables;
            // El respaldo del registro vacío ya hizo la consulta de escena.
            if (active is Table[] fallback)
            {
                registered.Clear();
                ordered = null;
                return fallback;
            }
            bool changed = ordered == null || registered.Count != active.Count;
            for (int i = 0; !changed && i < active.Count; i++)
                changed = registered[i] == null || registered[i] != active[i];
            if (!changed)
            {
                for (int i = 0; i < ordered.Length; i++)
                {
                    Table table = ordered[i];
                    if (table == null || !table.gameObject.activeInHierarchy) { changed = true; break; }
                }
            }
            if (changed)
            {
                ordered = new Table[active.Count];
                registered.Clear();
                for (int i = 0; i < active.Count; i++)
                {
                    Table table = active[i];
                    ordered[i] = table;
                    registered.Add(table);
                }
            }
            return ordered;
        }
    }
}
