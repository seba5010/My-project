using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class InventoryUI : MonoBehaviour
    {
        private static InventoryUI _instance;
        public static InventoryUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Transform itemsContainer;
        public Button closeButton;
        public Text emptyMessageText;

        public enum InventoryTab
        {
            Ingredientes,
            AlmacenObjetos
        }

        public InventoryTab currentTab = InventoryTab.Ingredientes;
        private Transform tabsContainer;
        private GameObject backdropRoot;
        private Image backdropImage;
        private bool ownsBackdrop;

        private static readonly Color TextoCafe = new Color(0.20f, 0.12f, 0.08f);
        private static readonly Color Pergamino = new Color(0.96f, 0.92f, 0.82f, 0.98f);
        private const string RutaPanelMadera = "UI/Panels/ui_wood_panel_9slice";
        private const string RutaPergamino = "UI/Panels/ui_parchment_9slice";
        private const string RutaBtnDanger = "UI/Buttons/ui_button_danger_9slice";
        private const string RutaBtnDangerAlt = "UI/Buttons/ui_btn_kitchen_danger";
        private const string RutaBtnPrimary = "UI/Buttons/ui_button_primary_9slice";
        private const string RutaBtnSecondary = "UI/Buttons/ui_button_secondary_9slice";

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

        private void OnEnable()
        {
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            EscapeRouter.Unregister(this);
            SetBackdropActive(false);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            if (ownsBackdrop && backdropRoot != null)
            {
                if (Application.isPlaying) Destroy(backdropRoot);
                else DestroyImmediate(backdropRoot);
                backdropRoot = null;
                backdropImage = null;
            }
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (IsOpen() && EscapeRouter.TryConsume(EscapePriority.Panel, IsEscapePressed()))
            {
                Close();
            }
        }

        private static bool IsEscapePressed()
        {
            return EscapeRouter.IsEscapePressedThisFrame() || UIInputFocusGuard.IsGamepadBackPressed();
        }

        public static bool IsBlockedByPhoneOrTutorial()
        {
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput) return true;
            TutorialUI tut = TutorialUI.Instance;
            if (tut == null || !tut.isActiveAndEnabled) return false;
            GameObject tutRoot = tut.panelRoot != null ? tut.panelRoot : tut.gameObject;
            return tutRoot != null && tutRoot.activeInHierarchy;
        }

        private void HandleInventoryUpdated(string id, int count)
        {
            if (IsOpen())
            {
                RefreshInventory();
            }
        }

        public void EnsureLayoutIntegrity()
        {
            if (panelRoot == null)
            {
                if (closeButton != null) closeButton.gameObject.SetActive(false);
                return;
            }
            Transform root = panelRoot.transform;
            ApplyCozyPanelStyle(root);

            // 1. Close Button top-right anchor
            if (closeButton == null)
            {
                closeButton = (root.Find("CloseBtn") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            }

            if (closeButton == null && IsOpen())
            {
                GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeBtnObj.transform.SetParent(root, false);
                closeButton = closeBtnObj.GetComponent<Button>();
                closeButton.onClick.AddListener(Close);
            }

            if (closeButton != null)
            {
                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null)
                {
                    closeRt.anchorMin = new Vector2(1f, 1f);
                    closeRt.anchorMax = new Vector2(1f, 1f);
                    closeRt.pivot = new Vector2(1f, 1f);
                    closeRt.sizeDelta = new Vector2(56f, 56f);
                    closeRt.anchoredPosition = new Vector2(-14f, -14f);
                }

                Image img = closeButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite == null)
                    {
                        img.sprite = (Resources.Load<Sprite>(RutaBtnDanger) is var spriteRef && spriteRef != null ? spriteRef
                                  : Resources.Load<Sprite>(RutaBtnDangerAlt));
                    }
                    if (img.sprite != null) { img.type = Image.Type.Sliced; img.color = Color.white; }
                    else { img.enabled = false; img.color = new Color(0.92f, 0.25f, 0.25f, 1f); }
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

            // 2. Title top-center
            Transform titleTr = root.Find("Title");
            if (titleTr != null)
            {
                RectTransform tRt = titleTr.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    tRt.anchorMin = new Vector2(0.5f, 1f);
                    tRt.anchorMax = new Vector2(0.5f, 1f);
                    tRt.pivot = new Vector2(0.5f, 1f);
                    tRt.sizeDelta = new Vector2(700f, 52f);
                    tRt.anchoredPosition = new Vector2(0f, -28f);
                }
                Text titleText = titleTr.GetComponent<Text>();
                if (titleText != null)
                {
                    titleText.alignment = TextAnchor.MiddleCenter;
                    UIFontHelper.ApplyCozyStyle(titleText, 30, TextoCafe, true);
                }
            }

            // 3. Empty message center
            if (emptyMessageText != null)
            {
                RectTransform emRt = emptyMessageText.rectTransform;
                emRt.anchorMin = new Vector2(0.08f, 0.2f);
                emRt.anchorMax = new Vector2(0.92f, 0.72f);
                emRt.pivot = new Vector2(0.5f, 0.5f);
                emRt.offsetMin = Vector2.zero;
                emRt.offsetMax = Vector2.zero;
                emRt.anchoredPosition = Vector2.zero;
                emptyMessageText.alignment = TextAnchor.MiddleCenter;
                emptyMessageText.raycastTarget = false;
                emptyMessageText.horizontalOverflow = HorizontalWrapMode.Wrap;
                emptyMessageText.verticalOverflow = VerticalWrapMode.Overflow;
                UIFontHelper.ApplyCozyStyle(emptyMessageText, 22, TextoCafe, true);
            }

            // 4. Inventory Tabs (Insumos vs Almacén)
            SetupInventoryTabs(root);

            // 5. Inventory Scroll
            Transform scrollTr = root.Find("InventoryScroll");
            if (scrollTr != null)
            {
                RectTransform sRT = scrollTr.GetComponent<RectTransform>();
                if (sRT != null)
                {
                    sRT.anchorMin = new Vector2(0.05f, 0.06f);
                    sRT.anchorMax = new Vector2(0.95f, 0.74f);
                    sRT.offsetMin = Vector2.zero;
                    sRT.offsetMax = Vector2.zero;
                }
            }

            // 6. Ensure ScrollRect, Viewport, and ContentSizeFitter
            if (itemsContainer != null)
            {
                ConfigureInventoryGrid();
            }

            EnsureBackdrop(root);
            SetBackdropActive(IsOpen());

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        private void ApplyCozyPanelStyle(Transform root)
        {
            RectTransform panelRt = root as RectTransform;
            if (panelRt != null)
            {
                panelRt.anchorMin = new Vector2(0.5f, 0.5f);
                panelRt.anchorMax = new Vector2(0.5f, 0.5f);
                panelRt.pivot = new Vector2(0.5f, 0.5f);
                panelRt.sizeDelta = new Vector2(1024f, 590f);
                panelRt.anchoredPosition = new Vector2(0f, -18f);
            }

            Image bg = root.GetComponent<Image>();
            if (bg == null) bg = panelRoot.GetComponent<Image>();
            Sprite wood = Resources.Load<Sprite>(RutaPanelMadera);
            if (bg != null)
            {
                if (wood != null)
                {
                    bg.sprite = wood;
                    bg.type = Image.Type.Sliced;
                    bg.color = Color.white;
                }
                else
                {
                    bg.color = Pergamino;
                }
            }

            Transform innerTr = root.Find("ParchmentInner");
            GameObject innerGo = innerTr != null ? innerTr.gameObject : new GameObject("ParchmentInner", typeof(RectTransform), typeof(Image));
            if (innerTr == null) innerGo.transform.SetParent(root, false);
            innerGo.transform.SetAsFirstSibling();
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(18f, 18f);
            innerRt.offsetMax = new Vector2(-18f, -18f);
            Image innerImg = innerGo.GetComponent<Image>();
            Sprite parchment = Resources.Load<Sprite>(RutaPergamino);
            if (parchment != null)
            {
                innerImg.sprite = parchment;
                innerImg.type = Image.Type.Sliced;
                innerImg.color = Color.white;
            }
            else
            {
                innerImg.color = Pergamino;
            }
            innerImg.raycastTarget = false;
        }

        private void ConfigureInventoryGrid()
        {
            if (itemsContainer == null) return;
            ProductCardLayout.ConfigureGrid(itemsContainer, new Vector2(300f, 180f + AltoNombreInventario));
            var grid = itemsContainer.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.cellSize = new Vector2(300f, 180f + AltoNombreInventario);
                grid.spacing = new Vector2(12f, 12f);
                grid.childAlignment = TextAnchor.UpperCenter;
            }
            RectTransform contentRt = itemsContainer as RectTransform;
            if (contentRt != null)
            {
                contentRt.anchorMin = new Vector2(0f, 1f);
                contentRt.anchorMax = new Vector2(1f, 1f);
                contentRt.pivot = new Vector2(0.5f, 1f);
                contentRt.anchoredPosition = new Vector2(0f, contentRt.anchoredPosition.y);
            }
            var scroll = itemsContainer.GetComponentInParent<ScrollRect>(true);
            if (scroll != null)
            {
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 35f;
                if (scroll.viewport != null && scroll.viewport.GetComponent<RectMask2D>() == null)
                    scroll.viewport.gameObject.AddComponent<RectMask2D>();
            }
        }

        private void EnsureBackdrop(Transform root)
        {
            if (root == null || root.parent == null) return;
            if (backdropRoot == null)
            {
                Transform existing = root.parent.Find("Inventory_Backdrop");
                if (existing != null)
                {
                    backdropRoot = existing.gameObject;
                    backdropImage = backdropRoot.GetComponent<Image>();
                }
                else
                {
                    backdropRoot = new GameObject("Inventory_Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
                    backdropRoot.transform.SetParent(root.parent, false);
                    RectTransform brt = backdropRoot.GetComponent<RectTransform>();
                    brt.anchorMin = Vector2.zero;
                    brt.anchorMax = Vector2.one;
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;

                    backdropImage = backdropRoot.GetComponent<Image>();
                    backdropImage.color = new Color(0f, 0f, 0f, 0.45f);
                    backdropImage.raycastTarget = false;

                    Button btn = backdropRoot.GetComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(Close);
                    ownsBackdrop = true;
                }
            }
        }

        private void SetBackdropActive(bool active)
        {
            if (backdropImage != null) backdropImage.raycastTarget = active;
            if (backdropRoot != null) backdropRoot.SetActive(active);
        }

        private void SetupInventoryTabs(Transform root)
        {
            if (tabsContainer != null) return;
            Transform existing = root.Find("InventoryTabs");
            if (existing != null)
            {
                tabsContainer = existing;
            }
            else
            {
                GameObject tabsGO = new GameObject("InventoryTabs");
                tabsGO.transform.SetParent(root, false);
                tabsContainer = tabsGO.transform;

                RectTransform trt = tabsGO.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.5f, 1f);
                trt.anchorMax = new Vector2(0.5f, 1f);
                trt.pivot = new Vector2(0.5f, 1f);
                trt.sizeDelta = new Vector2(620f, 52f);
                trt.anchoredPosition = new Vector2(0f, -86f);

                HorizontalLayoutGroup hlg = tabsGO.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 10;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                CreateInventoryTabButton("Tab_Insumos", "🍳 INSUMOS Y COMIDA", InventoryTab.Ingredientes);
                CreateInventoryTabButton("Tab_Almacen", "📦 ALMACÉN DE OBJETOS", InventoryTab.AlmacenObjetos);
            }

            RectTransform existingRt = tabsContainer as RectTransform;
            if (existingRt != null)
            {
                existingRt.anchorMin = new Vector2(0.5f, 1f);
                existingRt.anchorMax = new Vector2(0.5f, 1f);
                existingRt.pivot = new Vector2(0.5f, 1f);
                existingRt.sizeDelta = new Vector2(620f, 52f);
                existingRt.anchoredPosition = new Vector2(0f, -86f);
            }
        }

        private void CreateInventoryTabButton(string goName, string label, InventoryTab tab)
        {
            if (tabsContainer == null) return;
            GameObject btnGO = new GameObject(goName);
            btnGO.transform.SetParent(tabsContainer, false);

            Image img = btnGO.AddComponent<Image>();
            Sprite sprite = Resources.Load<Sprite>(tab == InventoryTab.Ingredientes ? RutaBtnPrimary : RutaBtnSecondary);
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; img.color = Color.white; }
            else img.color = (tab == currentTab) ? new Color(0.85f, 0.65f, 0.25f, 0.95f) : new Color(0.50f, 0.38f, 0.24f, 0.95f);

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = textGO.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 4f);
            trt.offsetMax = new Vector2(-8f, -4f);
            Text t = textGO.AddComponent<Text>();
            t.text = label;
            bool active = tab == currentTab;
            Color textColor = active ? TextoCafe : new Color(0.95f, 0.92f, 0.86f, 1f);
            UIFontHelper.ApplyCozyStyle(t, 20, textColor, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = UIFontHelper.ScaleFontSize(20);

            btn.onClick.AddListener(() =>
            {
                currentTab = tab;
                RefreshInventory();
            });
        }

        private void RefreshInventoryTabVisuals()
        {
            if (tabsContainer == null) return;
            for (int i = 0; i < tabsContainer.childCount; i++)
            {
                Transform child = tabsContainer.GetChild(i);
                Image img = child.GetComponent<Image>();
                Text txt = child.GetComponentInChildren<Text>();
                bool active = (i == 0 && currentTab == InventoryTab.Ingredientes) || (i == 1 && currentTab == InventoryTab.AlmacenObjetos);

                if (img != null)
                {
                    if (img.sprite != null) img.color = active ? Color.white : new Color(0.78f, 0.72f, 0.64f, 1f);
                    else img.color = active ? new Color(0.85f, 0.65f, 0.25f, 0.95f) : new Color(0.50f, 0.38f, 0.24f, 0.95f);
                }
                if (txt != null) txt.color = active ? TextoCafe : new Color(0.95f, 0.92f, 0.86f, 1f);
            }
        }

        public bool IsOpen()
        {
            // Panel hijo: el estado real lo dicta panelRoot, no el contenedor.
            if (panelRoot != null) return panelRoot.activeInHierarchy;
            return gameObject.activeInHierarchy;
        }

        public void Open()
        {
            if (!IsOpen() && (IsBlockedByPhoneOrTutorial() || CookStationUI.IsVisible)) return;
            if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy)
            {
                OrderBoardUI.Instance.Close();
            }
            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            EnsureLayoutIntegrity(); // con el panel ya abierto: asi siempre se crea el boton de cierre
            SetBackdropActive(true);
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            if (backdropRoot != null && root.parent != null)
            {
                backdropRoot.transform.SetAsLastSibling();
                root.SetAsLastSibling();
            }
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            EscapeRouter.Register(this, Close);
            RefreshInventory();
        }

        public void Close()
        {
            EscapeRouter.Unregister(this);
            SetBackdropActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen()) Close();
            else Open();
        }

        public void RefreshInventory()
        {
            if (itemsContainer == null) return;

            // P4: la destrucción de Unity es diferida; desactivar primero evita que el LayoutGroup
            // cuente las celdas viejas durante un frame (y en EditMode se destruyen al instante).
            var staleCards = new List<GameObject>();
            foreach (Transform child in itemsContainer) staleCards.Add(child.gameObject);
            foreach (var staleCard in staleCards)
            {
                staleCard.SetActive(false);
                if (Application.isPlaying) Destroy(staleCard);
                else DestroyImmediate(staleCard);
            }

            int populatedCount = 0;

            if (currentTab == InventoryTab.Ingredientes)
            {
                // Load all known ingredients (deduplicated by normalized ID to avoid alias duplicates like ing_meat / ing_carne_vacuno)
                IngredientSO[] allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
                if (InventoryManager.Instance != null && allIngredients != null)
                {
                    IReadOnlyDictionary<string, int> rawItems = InventoryManager.Instance.GetAllItems();
                    var selectedByNorm = new Dictionary<string, IngredientSO>();
                    foreach (var ing in allIngredients)
                    {
                        if (ing == null || string.IsNullOrWhiteSpace(ing.ingredientID)) continue;
                        string norm = InventoryManager.NormalizeItemID(ing.ingredientID);
                        if (string.IsNullOrEmpty(norm)) continue;
                        if (InventoryManager.Instance.GetItemCount(ing.ingredientID) <= 0) continue;

                        if (!selectedByNorm.ContainsKey(norm) || (rawItems != null && rawItems.ContainsKey(ing.ingredientID)))
                        {
                            selectedByNorm[norm] = ing;
                        }
                    }

                    foreach (var ing in selectedByNorm.Values)
                    {
                        int count = InventoryManager.Instance.GetItemCount(ing.ingredientID);
                        if (count > 0)
                        {
                            CreateItemCard(ing, count);
                            populatedCount++;
                        }
                    }
                }

                if (emptyMessageText != null)
                {
                    emptyMessageText.text = "🍳 No tienes ingredientes en la despensa.";
                    emptyMessageText.gameObject.SetActive(populatedCount == 0);
                }
            }
            else // AlmacenObjetos
            {
                var save = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.CurrentSave : null;
                List<string> storedIDs = save != null ? save.pendingFurnitureToPlace : null;
                if (storedIDs != null && storedIDs.Count > 0)
                {
                    Dictionary<string, int> counts = new Dictionary<string, int>();
                    foreach (var id in storedIDs)
                    {
                        if (string.IsNullOrEmpty(id)) continue;
                        if (!counts.ContainsKey(id)) counts[id] = 0;
                        counts[id]++;
                    }

                    foreach (var kvp in counts)
                    {
                        FurnitureSO furn = (Resources.Load<FurnitureSO>($"Furniture/{kvp.Key}") is var furnitureSORef && furnitureSORef != null ? furnitureSORef
                                         : Resources.Load<FurnitureSO>(kvp.Key));
                        if (furn != null)
                        {
                            CreateFurnitureCard(furn, kvp.Value);
                            populatedCount++;
                        }
                    }
                }

                if (emptyMessageText != null)
                {
                    emptyMessageText.text = "📦 Tu almacén de objetos está vacío.\n\nPuedes almacenar mesas, sillas, puertas, pisos o muros desde el modo construcción o comprarlos en las tiendas.";
                    emptyMessageText.gameObject.SetActive(populatedCount == 0);
                }
            }

            RefreshInventoryTabVisuals();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private static float AltoNombreInventario => Mathf.Ceil(UIFontHelper.ScaleFontSize(22) * 2.6f);

        private void CreateFurnitureCard(FurnitureSO furn, int count)
        {
            GameObject cardGO = new GameObject($"Slot_Furn_{furn.furnitureID}");
            cardGO.transform.SetParent(itemsContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, 180f + AltoNombreInventario);

            Image bg = cardGO.AddComponent<Image>();
            Sprite cardSprite = Resources.Load<Sprite>(RutaPergamino);
            if (cardSprite != null) { bg.sprite = cardSprite; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.98f, 0.93f, 1f); }
            else bg.color = new Color(0.95f, 0.91f, 0.82f, 0.98f);

            Outline outline = cardGO.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.30f, 0.16f, 0.35f);
            outline.effectDistance = new Vector2(1f, -1f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.5f, 1f);
            iconRT.anchorMax = new Vector2(0.5f, 1f);
            iconRT.pivot = new Vector2(0.5f, 1f);
            iconRT.sizeDelta = new Vector2(72f, 72f);
            iconRT.anchoredPosition = new Vector2(0f, -10f);
            Image iconImg = iconGO.AddComponent<Image>();
            Sprite icon = furn.shopIcon != null ? furn.shopIcon : furn.spriteFront;
            iconImg.sprite = icon;
            iconImg.enabled = icon != null; // R27: nunca placeholder blanco
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Name
            GameObject nameGO = new GameObject("Name", typeof(RectTransform));
            nameGO.transform.SetParent(cardGO.transform, false);
            RectTransform nameRT = nameGO.GetComponent<RectTransform>();
            nameRT.anchorMin = new Vector2(0.5f, 1f);
            nameRT.anchorMax = new Vector2(0.5f, 1f);
            nameRT.pivot = new Vector2(0.5f, 1f);
            nameRT.sizeDelta = new Vector2(262f, AltoNombreInventario);
            nameRT.anchoredPosition = new Vector2(0f, -86f);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = furn.furnitureName;
            UIFontHelper.ApplyCozyStyle(nameText, 22, TextoCafe, true);
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 16;
            nameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(22);
            nameText.raycastTarget = false;

            // Count badge
            GameObject badgeGO = new GameObject("CountBadge");
            badgeGO.transform.SetParent(cardGO.transform, false);
            RectTransform badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(0.5f, 1f);
            badgeRT.anchorMax = new Vector2(0.5f, 1f);
            badgeRT.pivot = new Vector2(0.5f, 1f);
            badgeRT.sizeDelta = new Vector2(262f, 36f);
            badgeRT.anchoredPosition = new Vector2(0f, -90f - AltoNombreInventario);
            Text countText = badgeGO.AddComponent<Text>();
            countText.text = $"x{count} en almacén";
            UIFontHelper.ApplyCozyStyle(countText, 20, TextoCafe, true);
            countText.alignment = TextAnchor.MiddleCenter;
            countText.raycastTarget = false;

            // Button Colocar
            GameObject btnGO = new GameObject("Btn_Colocar");
            btnGO.transform.SetParent(cardGO.transform, false);
            RectTransform btnRT = btnGO.AddComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0f);
            btnRT.anchorMax = new Vector2(0.5f, 0f);
            btnRT.pivot = new Vector2(0.5f, 0f);
            btnRT.sizeDelta = new Vector2(170f, 40f);
            btnRT.anchoredPosition = new Vector2(0f, 10f);
            Image btnImg = btnGO.AddComponent<Image>();
            Sprite btnSprite = Resources.Load<Sprite>(RutaBtnPrimary);
            if (btnSprite != null) { btnImg.sprite = btnSprite; btnImg.type = Image.Type.Sliced; btnImg.color = Color.white; }
            else btnImg.color = new Color(0.85f, 0.65f, 0.20f, 0.95f);
            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject btnTxtGO = new GameObject("Text");
            btnTxtGO.transform.SetParent(btnGO.transform, false);
            RectTransform btrt = btnTxtGO.AddComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero;
            btrt.anchorMax = Vector2.one;
            btrt.offsetMin = Vector2.zero;
            btrt.offsetMax = Vector2.zero;
            Text btnTxt = btnTxtGO.AddComponent<Text>();
            btnTxt.text = "🔨 COLOCAR";
            UIFontHelper.ApplyCozyStyle(btnTxt, 20, TextoCafe, true);
            btnTxt.alignment = TextAnchor.MiddleCenter;
            btnTxt.raycastTarget = false;

            btn.onClick.AddListener(() =>
            {
                Close();
                if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.SetBuildMode(true);
                if (BuildManager.Instance is var buildManagerRef2 && buildManagerRef2 != null) buildManagerRef2.SelectFurnitureToBuild(furn);
            });
        }

        private void CreateItemCard(IngredientSO ing, int count)
        {
            GameObject cardGO = new GameObject($"Slot_{ing.ingredientName}");
            cardGO.transform.SetParent(itemsContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, 180f + AltoNombreInventario);

            Image bg = cardGO.AddComponent<Image>();
            Sprite cardSprite = Resources.Load<Sprite>(RutaPergamino);
            if (cardSprite != null) { bg.sprite = cardSprite; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.98f, 0.93f, 1f); }
            else bg.color = new Color(0.95f, 0.91f, 0.82f, 0.98f);

            Outline outline = cardGO.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.30f, 0.16f, 0.35f);
            outline.effectDistance = new Vector2(1f, -1f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.5f, 1f);
            iconRT.anchorMax = new Vector2(0.5f, 1f);
            iconRT.pivot = new Vector2(0.5f, 1f);
            iconRT.sizeDelta = new Vector2(72f, 72f);
            iconRT.anchoredPosition = new Vector2(0f, -14f);
            Image iconImg = iconGO.AddComponent<Image>();
            Sprite icon = ing.icon;
            if (icon == null && !string.IsNullOrEmpty(ing.ingredientID))
            {
                IngredientSO canonical = Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID);
                if (canonical != null) icon = canonical.icon;
            }
            iconImg.sprite = icon;
            iconImg.enabled = icon != null; // R27: nunca placeholder blanco
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Name
            GameObject nameGO = new GameObject("Name", typeof(RectTransform));
            nameGO.transform.SetParent(cardGO.transform, false);
            RectTransform nameRT = nameGO.GetComponent<RectTransform>();
            nameRT.anchorMin = new Vector2(0.5f, 1f);
            nameRT.anchorMax = new Vector2(0.5f, 1f);
            nameRT.pivot = new Vector2(0.5f, 1f);
            nameRT.sizeDelta = new Vector2(262f, AltoNombreInventario);
            nameRT.anchoredPosition = new Vector2(0f, -92f);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = ing.ingredientName;
            UIFontHelper.ApplyCozyStyle(nameText, 22, TextoCafe, true);
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 16;
            nameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(22);
            nameText.raycastTarget = false;

            // Count badge (name + quantity together visually)
            GameObject badgeGO = new GameObject("CountBadge");
            badgeGO.transform.SetParent(cardGO.transform, false);
            RectTransform badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(0.5f, 0f);
            badgeRT.anchorMax = new Vector2(0.5f, 0f);
            badgeRT.pivot = new Vector2(0.5f, 0f);
            badgeRT.sizeDelta = new Vector2(180f, 40f);
            badgeRT.anchoredPosition = new Vector2(0f, 14f);
            Image badgeBg = badgeGO.AddComponent<Image>();
            badgeBg.color = new Color(0.92f, 0.84f, 0.66f, 0.95f);
            badgeBg.raycastTarget = false;
            // Un objeto admite un solo Graphic: el número va en un hijo, no junto al fondo.
            GameObject countGO = new GameObject("Count", typeof(RectTransform));
            countGO.transform.SetParent(badgeGO.transform, false);
            RectTransform countRT = countGO.GetComponent<RectTransform>();
            countRT.anchorMin = Vector2.zero;
            countRT.anchorMax = Vector2.one;
            countRT.offsetMin = countRT.offsetMax = Vector2.zero;
            Text countText = countGO.AddComponent<Text>();
            countText.text = $"x{count}";
            UIFontHelper.ApplyCozyStyle(countText, 22, TextoCafe, true);
            countText.alignment = TextAnchor.MiddleCenter;
            countText.raycastTarget = false;
        }
    }
}
