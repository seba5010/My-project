using System.Collections.Generic;
using UnityEngine;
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

        private readonly List<GameObject> activeNoteItems = new List<GameObject>();
        private float lastUpdateTime = 0f;
        private float topOffset = 90f;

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
            // Actualización periódica ligera (cada 0.4s) para barras de paciencia y estado
            if (Time.time - lastUpdateTime > 0.4f)
            {
                lastUpdateTime = Time.time;
                RefreshNotes();
            }
        }

        private void RegisterEvents()
        {
            OrderBoardService.OnOrdersChanged += HandleOrdersChanged;
            GameEvents.OnOrderTaken += HandleOrderTaken;
        }

        private void UnregisterEvents()
        {
            OrderBoardService.OnOrdersChanged -= HandleOrdersChanged;
            GameEvents.OnOrderTaken -= HandleOrderTaken;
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
                woodClipSprite = Resources.Load<Sprite>("UI/Orders/ui_comanda_wood_clip")
                                 ?? Resources.Load<Sprite>("ui_comanda_wood_clip");
            }

            if (paperSlipSprite == null)
            {
                paperSlipSprite = Resources.Load<Sprite>("UI/Orders/ui_comanda_paper_slip")
                                  ?? Resources.Load<Sprite>("ui_comanda_paper_slip");
            }
        }

        public void EnsureLayout()
        {
            if (rootRect == null) rootRect = GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();

            // Anclar a la esquina superior derecha del HUD, bajo la barra de reloj/monedas
            ApplyResponsiveLayout(topOffset);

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
            headerRect.sizeDelta = new Vector2(0f, 32f);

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
            headerTitleText.text = "📋 COMANDAS";
            headerTitleText.alignment = TextAnchor.MiddleCenter;
            headerTitleText.font = UIFontHelper.GetCozyFont();
            headerTitleText.fontSize = 13;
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
            notesContainer.offsetMax = new Vector2(0f, -34f);

            VerticalLayoutGroup vlg = containerGO.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.spacing = 4f;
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
            rootRect.anchoredPosition = new Vector2(-16f, -this.topOffset);

            RectTransform parentRect = transform.parent as RectTransform;
            float availableWidth = parentRect != null ? parentRect.rect.width : 0f;
            float widgetWidth = availableWidth > 0f
                ? Mathf.Min(212f, Mathf.Max(160f, availableWidth - 32f))
                : 212f;
            rootRect.sizeDelta = new Vector2(widgetWidth, 320f);
        }

        /// <summary>
        /// Recopila todas las comandas activas (tanto de mesas como de OrderBoardService)
        /// y regenera las fichas de papel en la esquina superior derecha.
        /// </summary>
        public void RefreshNotes()
        {
            if (notesContainer == null) EnsureLayout();

            // 1. Limpiar fichas anteriores
            foreach (var item in activeNoteItems)
            {
                if (item != null) Destroy(item);
            }
            activeNoteItems.Clear();

            // 2. Obtener órdenes activas
            var activeOrders = new List<TableOrderEntry>();

            // A) Escanear mesas en el restaurante
            Table[] tables = Object.FindObjectsByType<Table>();
            foreach (var t in tables)
            {
                if (t == null) continue;

                // Comensales listos para ordenar (esperando que les tomen la comanda)
                if (t.HasPendingOrderToTake)
                {
                    var waitingCust = t.GetCustomerWaitingForOrderTaking();
                    if (waitingCust != null && waitingCust.orderedDish != null)
                    {
                        activeOrders.Add(new TableOrderEntry
                        {
                            table = t,
                            tableNumber = t.tableNumber > 0 ? t.tableNumber : 1,
                            recipe = waitingCust.orderedDish,
                            customer = waitingCust,
                            status = OrderSlipStatus.NeedsTaking,
                            patienceRatio = 1f
                        });
                    }
                }

                // Órdenes ya tomadas pendientes de servicio
                if (t.pendingDinerOrders != null)
                {
                    foreach (var order in t.pendingDinerOrders)
                    {
                        if (order != null && !order.isServed && order.recipe != null)
                        {
                            float ratio = 1f;
                            if (order.customer != null && order.customer.maxPatience > 0f)
                            {
                                ratio = Mathf.Clamp01(order.customer.currentPatience / order.customer.maxPatience);
                            }

                            activeOrders.Add(new TableOrderEntry
                            {
                                table = t,
                                tableNumber = t.tableNumber > 0 ? t.tableNumber : 1,
                                recipe = order.recipe,
                                customer = order.customer,
                                status = order.isDeliveryReserved ? OrderSlipStatus.Cooking : OrderSlipStatus.WaitingFood,
                                patienceRatio = ratio
                            });
                        }
                    }
                }
            }

            // Si no hay órdenes activas:
            if (activeOrders.Count == 0)
            {
                if (headerTitleText != null) headerTitleText.text = "📋 SIN PEDIDOS";
                return;
            }

            if (headerTitleText != null) headerTitleText.text = $"📋 COMANDAS ({activeOrders.Count})";

            // Limitar a 5 fichas visibles para no saturar verticalmente en pantallas móviles
            int displayCount = Mathf.Min(activeOrders.Count, 5);
            for (int i = 0; i < displayCount; i++)
            {
                CreateSlipItem(activeOrders[i]);
            }
        }

        private void CreateSlipItem(TableOrderEntry entry)
        {
            GameObject slipGO = new GameObject($"Slip_Table_{entry.tableNumber}", typeof(RectTransform), typeof(Image), typeof(Button));
            slipGO.transform.SetParent(notesContainer, false);
            activeNoteItems.Add(slipGO);

            RectTransform slipRect = slipGO.GetComponent<RectTransform>();
            slipRect.sizeDelta = new Vector2(208f, 54f);

            var slipLayout = slipGO.AddComponent<LayoutElement>();
            slipLayout.preferredWidth = 208f;
            slipLayout.preferredHeight = 54f;
            slipLayout.minHeight = 54f;
            slipLayout.flexibleWidth = 1f;

            Image slipBg = slipGO.GetComponent<Image>();
            slipBg.raycastTarget = true; // El slip completo es clickeable para enfocar la mesa
            if (paperSlipSprite != null)
            {
                slipBg.sprite = paperSlipSprite;
            }
            else
            {
                slipBg.color = new Color(0.96f, 0.93f, 0.86f, 0.98f);
            }

            // Click listener para centrar cámara en la mesa
            Button btn = slipGO.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            Table targetTable = entry.table;
            btn.onClick.AddListener(() =>
            {
                if (targetTable != null)
                {
                    CameraController2D.Instance?.PanToPosition(targetTable.transform.position);
                    FloatingTextManager.Instance?.Show($"Mesa #{entry.tableNumber}", targetTable.transform.position + Vector3.up * 0.8f, Color.yellow);
                }
            });

            // 1. Badge de Mesa: [Mesa #X]
            GameObject tableBadgeGO = new GameObject("TableBadge", typeof(RectTransform), typeof(Image));
            tableBadgeGO.transform.SetParent(slipGO.transform, false);
            RectTransform badgeRect = tableBadgeGO.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.5f);
            badgeRect.anchorMax = new Vector2(0f, 0.5f);
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(8f, 0f);
            badgeRect.sizeDelta = new Vector2(48f, 40f);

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
            btText.fontSize = 12;
            btText.fontStyle = FontStyle.Bold;
            btText.alignment = TextAnchor.MiddleCenter;
            btText.color = new Color(0.20f, 0.12f, 0.06f);
            btText.text = $"MESA\n#{entry.tableNumber}";

            // 2. Icono de Comida
            GameObject iconGO = new GameObject("DishIcon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(slipGO.transform, false);
            RectTransform iconRect = iconGO.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(60f, 0f);
            iconRect.sizeDelta = new Vector2(36f, 36f);

            Image iconImg = iconGO.GetComponent<Image>();
            iconImg.raycastTarget = false;
            Sprite dishSprite = entry.recipe != null ? (entry.recipe.finishedDishSprite ?? entry.recipe.icon) : null;
            if (dishSprite != null)
            {
                iconImg.sprite = dishSprite;
                iconImg.enabled = true;
            }
            else
            {
                iconImg.enabled = false;
            }

            // 3. Título y Estado
            GameObject textColumnGO = new GameObject("TextColumn", typeof(RectTransform));
            textColumnGO.transform.SetParent(slipGO.transform, false);
            RectTransform colRect = textColumnGO.GetComponent<RectTransform>();
            colRect.anchorMin = new Vector2(0f, 0f);
            colRect.anchorMax = new Vector2(1f, 1f);
            colRect.offsetMin = new Vector2(100f, 6f);
            colRect.offsetMax = new Vector2(-6f, -6f);

            GameObject titleLabelGO = new GameObject("RecipeTitle", typeof(RectTransform), typeof(Text));
            titleLabelGO.transform.SetParent(textColumnGO.transform, false);
            RectTransform tlRect = titleLabelGO.GetComponent<RectTransform>();
            tlRect.anchorMin = new Vector2(0f, 0.5f);
            tlRect.anchorMax = new Vector2(1f, 1f);
            tlRect.offsetMin = Vector2.zero;
            tlRect.offsetMax = Vector2.zero;

            Text tlText = titleLabelGO.GetComponent<Text>();
            tlText.raycastTarget = false;
            tlText.font = UIFontHelper.GetCozyFont();
            tlText.fontSize = 13;
            tlText.fontStyle = FontStyle.Bold;
            tlText.alignment = TextAnchor.MiddleLeft;
            tlText.color = new Color(0.20f, 0.12f, 0.06f);
            tlText.text = entry.recipe != null ? entry.recipe.recipeName : "Pedido";

            GameObject statusLabelGO = new GameObject("StatusLabel", typeof(RectTransform), typeof(Text));
            statusLabelGO.transform.SetParent(textColumnGO.transform, false);
            RectTransform slRect = statusLabelGO.GetComponent<RectTransform>();
            slRect.anchorMin = new Vector2(0f, 0f);
            slRect.anchorMax = new Vector2(1f, 0.5f);
            slRect.offsetMin = Vector2.zero;
            slRect.offsetMax = Vector2.zero;

            Text slText = statusLabelGO.GetComponent<Text>();
            slText.raycastTarget = false;
            slText.font = UIFontHelper.GetModernFont();
            slText.fontSize = 11;
            slText.alignment = TextAnchor.MiddleLeft;

            switch (entry.status)
            {
                case OrderSlipStatus.NeedsTaking:
                    slText.text = "📝 ¡Por Tomar!";
                    slText.color = new Color(0.85f, 0.40f, 0.05f);
                    break;
                case OrderSlipStatus.Cooking:
                    slText.text = "🍳 Cocinando...";
                    slText.color = new Color(0.20f, 0.55f, 0.20f);
                    break;
                case OrderSlipStatus.WaitingFood:
                default:
                    slText.text = "⏳ Marchando";
                    slText.color = new Color(0.40f, 0.40f, 0.40f);
                    break;
            }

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
            float pRatio = Mathf.Clamp01(entry.patienceRatio);
            barRect.sizeDelta = new Vector2(pRatio * 204f, 3f);
            barImg.color = Color.Lerp(Color.red, Color.green, pRatio);
        }

        public enum OrderSlipStatus
        {
            NeedsTaking,
            WaitingFood,
            Cooking,
            ReadyToServe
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
}
